#!/usr/bin/env pwsh
#Requires -Version 7.4

<#
.SYNOPSIS
  Writes build-facts.json.

.DESCRIPTION
  The Build workflow calls this after it has published the site and written version.json, and the file lands next to
  index.html, in the artifact dashboard-site: the zip release and the image release both carry it. A dashboard reads
  it as it reads an app's /_build (buildPath of the topology) and shows it as the "Code" card.

  Facts and where they come from:
    version     the parameter (the Build passes MAJOR.MINOR.run_number, the number version.json holds)
    commit, commitUrl, buildUrl   the parameters, then the environment of GitHub Actions (GITHUB_SHA,
                GITHUB_SERVER_URL, GITHUB_REPOSITORY, GITHUB_RUN_ID); null without them, as in a local run
    builtAt     the parameter, then now
    code        tracked source files of this checkout (git ls-files), non-blank lines per language
    tests       trx files of the test run (dotnet test --logger trx): the tests that passed, as "unit". The
                dashboard has unit tests only, so the file names no other kind
    coverage    Cobertura files of the same run (--collect:"XPlat Code Coverage"), merged per line
    complexity  the complexity attribute coverlet writes on every method of those Cobertura files
    crap        null: the build has no CRAP report and no threshold to hold a score against
    analysis    null: the build does not run Qodana

  Coverage and complexity leave out what the build generates (files under obj/, *.g.cs), as the lines of code do.

  Every section is optional: an input that is missing or unreadable makes its section null, with a SKIP line that
  says why, and the script goes on. It fails only when the checkout is not a Git repository or the file cannot be
  written.

.PARAMETER OutputPath
  The file to write. Default: publish/wwwroot/build-facts.json under RepoRoot. Its folder must exist: the site is
  published first.

.PARAMETER RepoRoot
  The checkout to count the code of. Default: the parent directory of this script's directory.

.PARAMETER Version
  The version of the build (MAJOR.MINOR.run_number). Null without one.

.PARAMETER Commit
  The full SHA the build was made from. Default: $env:GITHUB_SHA.

.PARAMETER ServerUrl
  The address of GitHub, for the links. Default: $env:GITHUB_SERVER_URL, then https://github.com.

.PARAMETER Repository
  owner/name on GitHub, for the links. Default: $env:GITHUB_REPOSITORY.

.PARAMETER RunId
  The ID of the Build workflow run, for buildUrl. Default: $env:GITHUB_RUN_ID.

.PARAMETER BuiltAt
  When the build finished (any format [datetimeoffset] parses). Default: now.

.PARAMETER TestResultsPath
  The directory with the test run's trx files, at any depth. Default: TestResults under RepoRoot.

.PARAMETER CoveragePath
  The directory with the test run's Cobertura files (*.cobertura.xml), at any depth. Default: TestResultsPath.

.EXAMPLE
  pwsh -NoProfile -File scripts/Write-BuildFacts.ps1
  The facts of the working copy, after dotnet publish: the code, and the tests and coverage when TestResults has them.

.EXAMPLE
  pwsh -NoProfile -File scripts/Write-BuildFacts.ps1 -Version 1.0.42 -TestResultsPath TestResults -OutputPath publish/wwwroot/build-facts.json
  What the Build workflow runs.
#>
[CmdletBinding()]
param(
    [string]$OutputPath = '',
    [string]$RepoRoot = '',
    [string]$Version = '',
    [string]$Commit = '',
    [string]$ServerUrl = '',
    [string]$Repository = '',
    [string]$RunId = '',
    [string]$BuiltAt = '',
    [string]$TestResultsPath = '',
    [string]$CoveragePath = ''
)

# The shared base for LineKey and MethodKey: value-object equality over an ordered list of string parts,
# ordinal comparison, HashCode.Combine-equivalent ordering.
class ValueObjectBase {
    [string[]] $Parts

    [bool] Equals([object]$obj) {
        if ($null -eq $obj) { return $false }
        if ($obj.GetType() -ne $this.GetType()) { return $false }
        $otherParts = $obj.Parts
        if ($null -eq $otherParts -or $otherParts.Length -ne $this.Parts.Length) { return $false }
        for ($i = 0; $i -lt $this.Parts.Length; $i++) {
            if (-not [string]::Equals($this.Parts[$i], $otherParts[$i], [StringComparison]::Ordinal)) { return $false }
        }
        return $true
    }

    [int] GetHashCode() {
        $hash = [System.HashCode]::new()
        foreach ($part in $this.Parts) { $hash.Add($part) }
        return $hash.ToHashCode()
    }
}

# The key of a merged coverage line. LineKey inherits value semantics from ValueObjectBase: equality and
# hashing come from its Parts (File, Class, Line), so it carries no hand-written Equals or GetHashCode.
class LineKey : ValueObjectBase {
    [string]$File
    [string]$Class
    [string]$Line

    LineKey([string]$file, [string]$className, [string]$line) {
        $this.Parts = @($file, $className, $line)
        $this.File = $file
        $this.Class = $className
        $this.Line = $line
    }
}

# The key of a merged method's complexity. Named replacement for the tuple dictionary key: MethodKey inherits
# value semantics from ValueObjectBase, so equality and hashing come from its Parts (File, Class, Name, Signature)
# and it carries no hand-written Equals or GetHashCode.
class MethodKey : ValueObjectBase {
    [string]$File
    [string]$Class
    [string]$Name
    [string]$Signature

    MethodKey([string]$file, [string]$className, [string]$name, [string]$signature) {
        $this.Parts = @($file, $className, $name, $signature)
        $this.File = $file
        $this.Class = $className
        $this.Name = $name
        $this.Signature = $signature
    }
}

# The value objects of one Cobertura merge, replacing the mixed hashtable Read-CoberturaFile used to return:
# the bag is now two coherent shapes, CoverageCounts and ComplexityCounts, and CoberturaFacts holds exactly
# those two, so a reader reaches a count by a named member of the value object it belongs to, never by a
# primitive key of one merged bag.

class CoverageCounts {
    [int]$Lines
    [int]$LinesCovered
    [int]$Branches
    [int]$BranchesCovered

    CoverageCounts([int]$lines, [int]$linesCovered, [int]$branches, [int]$branchesCovered) {
        $this.Lines = $lines
        $this.LinesCovered = $linesCovered
        $this.Branches = $branches
        $this.BranchesCovered = $branchesCovered
    }
}

class ComplexityCounts {
    [int[]]$MethodComplexities

    ComplexityCounts([int[]]$methodComplexities) {
        $this.MethodComplexities = $methodComplexities
    }
}

class CoberturaFacts {
    [CoverageCounts]$Coverage
    [ComplexityCounts]$Complexity

    CoberturaFacts([CoverageCounts]$coverage, [ComplexityCounts]$complexity) {
        $this.Coverage = $coverage
        $this.Complexity = $complexity
    }
}

# The value object one parsed trx file holds: the assembly the tests ran from, the time the run finished, and the
# tests that passed - the named, typed replacement for the hashtable Read-TestResultFile used to return.
class TestRunFacts {
    [string]$Assembly
    [datetimeoffset]$Finished
    [int]$Passed

    TestRunFacts([string]$assembly, [datetimeoffset]$finished, [int]$passed) {
        $this.Assembly = $assembly
        $this.Finished = $finished
        $this.Passed = $passed
    }
}

# The running per-assembly totals of a trx merge: TestRunTotals holds the per-assembly dictionary by name, and its
# typed Add method applies the merge policy internally - latest-wins for runs of the same assembly (the run that
# finished later counts) - so Get-TestFact calls the policy on the totals object, not an inline comparison.
class TestRunTotals {
    [System.Collections.Generic.Dictionary[[string], [TestRunFacts]]]$ByAssembly

    TestRunTotals() {
        $this.ByAssembly = [System.Collections.Generic.Dictionary[[string], [TestRunFacts]]]::new()
    }

    # latest-wins: a key that is not present yet is stored as-is; when it is, the run that finished later wins,
    # a folder holding two runs of the same assembly counting the later one.
    [void] Add([TestRunFacts]$result) {
        $known = $null
        if (-not $this.ByAssembly.TryGetValue($result.Assembly, [ref]$known)) { $this.ByAssembly[$result.Assembly] = $result; return }
        if ($result.Finished -gt $known.Finished) { $this.ByAssembly[$result.Assembly] = $result }
    }
}


Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$PSNativeCommandArgumentPassing = 'Standard'
$ProgressPreference = 'SilentlyContinue'

# Languages counted as code, by file extension.
$languageByExtension = @{
    '.cs' = 'C#'; '.csx' = 'C#'
    '.razor' = 'Razor'; '.cshtml' = 'Razor'
    '.ts' = 'TypeScript'; '.tsx' = 'TypeScript'
    '.js' = 'JavaScript'; '.jsx' = 'JavaScript'; '.mjs' = 'JavaScript'; '.cjs' = 'JavaScript'
    '.css' = 'CSS'; '.scss' = 'CSS'; '.sass' = 'CSS'; '.less' = 'CSS'
    '.html' = 'HTML'; '.htm' = 'HTML'
    '.sql' = 'SQL'
    '.ps1' = 'PowerShell'; '.psm1' = 'PowerShell'; '.psd1' = 'PowerShell'
    '.sh' = 'Shell'; '.bash' = 'Shell'
    '.py' = 'Python'
    '.yml' = 'YAML'; '.yaml' = 'YAML'
    '.bicep' = 'Bicep'
    '.md' = 'Markdown'
}

# Not written by hand: build output, packages, vendored libraries, minified and generated files.
$generatedOrVendored = [regex]::new(
    '(^|/)(bin|obj|node_modules|generated)/|(^|/)wwwroot/lib/|\.min\.[^/]+$|\.designer\.cs$|\.g(\.i)?\.cs$|modelsnapshot\.cs$',
    [System.Text.RegularExpressions.RegexOptions]'IgnoreCase, CultureInvariant')

# One match per line that has anything but white space.
$nonBlankLine = [regex]::new('(?m)^[^\S\n]*\S', [System.Text.RegularExpressions.RegexOptions]::CultureInvariant)

# The covered and total counts in a Cobertura condition-coverage attribute, as "(covered/total)".
$conditionCoverage = [regex]::new('\((\d+)/(\d+)\)')

# A line of the log, for the person who reads the step's output; the facts themselves go to the file.
function Write-LogLine {
    param([string]$Message)

    Write-Information -MessageData $Message -InformationAction Continue
}

function Read-XmlFile {
    param([string]$Path)

    # No DTD is fetched or expanded, whatever the file declares.
    $settings = [System.Xml.XmlReaderSettings]::new()
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Ignore
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($Path, $settings)
    try {
        $document = [System.Xml.XmlDocument]::new()
        $document.XmlResolver = $null
        $document.Load($reader)
        return $document
    }
    finally {
        $reader.Dispose()
    }
}

function Get-Integer {
    param([string]$Text)

    return [int]::Parse($Text, [System.Globalization.CultureInfo]::InvariantCulture)
}

# The non-blank lines of a file: the lines that carry anything but white space.
function Count-NonBlankLines {
    param([string]$Path, [regex]$NonBlankLine)

    return $NonBlankLine.Matches([System.IO.File]::ReadAllText($Path)).Count
}

# The tracked source files, as objects with their full path and their language: what Git tracks, minus what the
# build generates and vendors and what has no counted extension, of which only the files that are on disk remain.
function Get-TrackedSourceFiles {
    param([string]$Root, [hashtable]$LanguageByExtension, [regex]$GeneratedOrVendored)

    $tracked = git -C $Root -c core.quotepath=false ls-files
    foreach ($relativePath in $tracked) {
        if ($GeneratedOrVendored.IsMatch($relativePath)) { continue }
        $language = $LanguageByExtension[[System.IO.Path]::GetExtension($relativePath)]
        if (-not $language) { continue }
        $path = Join-Path $Root $relativePath
        if (Test-Path -LiteralPath $path -PathType Leaf) { [PSCustomObject]@{ path = $path; language = $language } }
    }
}

function New-CodeFact {
    param([hashtable]$ByLanguage)

    if ($ByLanguage.Count -eq 0) { return $null }

    # Largest first; the name decides between equals, so the order never depends on the machine.
    $languages = @(
        $ByLanguage.GetEnumerator() |
            Sort-Object -Property @{ Expression = { $_.Value.lines }; Descending = $true }, @{ Expression = { $_.Key } } |
            ForEach-Object { [ordered]@{ name = $_.Key; lines = $_.Value.lines; files = $_.Value.files } }
    )
    return [ordered]@{
        linesOfCode = [int]($languages | ForEach-Object { $_.lines } | Measure-Object -Sum).Sum
        files       = [int]($languages | ForEach-Object { $_.files } | Measure-Object -Sum).Sum
        languages   = $languages
    }
}

function Get-CodeFact {
    param([string]$Root, [hashtable]$LanguageByExtension, [regex]$GeneratedOrVendored, [regex]$NonBlankLine)

    $byLanguage = @{}
    foreach ($file in Get-TrackedSourceFiles -Root $Root -LanguageByExtension $LanguageByExtension -GeneratedOrVendored $GeneratedOrVendored) {
        if (-not $byLanguage.ContainsKey($file.language)) { $byLanguage[$file.language] = @{ lines = 0; files = 0 } }
        $byLanguage[$file.language].lines += Count-NonBlankLines -Path $file.path -NonBlankLine $NonBlankLine
        $byLanguage[$file.language].files += 1
    }

    New-CodeFact -ByLanguage $byLanguage
}

function Read-TestResultFile {
    param([System.IO.FileInfo]$File)

    $document = Read-XmlFile -Path $File.FullName
    $run = "/*[local-name()='TestRun']"
    $counters = $document.SelectSingleNode("$run/*[local-name()='ResultSummary']/*[local-name()='Counters']")
    if ($null -eq $counters) { return $null }

    # The assembly the tests ran from names the run: a folder that holds two runs of it counts the later one.
    $testMethod = $document.SelectSingleNode("//*[local-name()='UnitTest']/*[local-name()='TestMethod']")
    $assembly = if ($null -ne $testMethod) { [System.IO.Path]::GetFileName($testMethod.GetAttribute('codeBase')) } else { '' }
    $times = $document.SelectSingleNode("$run/*[local-name()='Times']")
    $finished = [datetimeoffset]$File.LastWriteTimeUtc
    if ($null -ne $times -and $times.GetAttribute('finish')) {
        $finished = [datetimeoffset]::Parse($times.GetAttribute('finish'), [System.Globalization.CultureInfo]::InvariantCulture)
    }

    return [TestRunFacts]::new($assembly, $finished, (Get-Integer -Text $counters.GetAttribute('passed')))
}

function Get-TestFact {
    param([string]$Directory)

    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) { return $null }

    $totals = [TestRunTotals]::new()
    foreach ($file in Get-ChildItem -LiteralPath $Directory -Recurse -File -Filter '*.trx' | Sort-Object -Property FullName) {
        $result = Read-TestResultFile -File $file
        if ($null -eq $result) { continue }
        $totals.Add($result)
    }

    if ($totals.ByAssembly.Count -eq 0) { return $null }

    # The dashboard's tests are unit tests, all of them: no browser, no network, no database. The kinds an app
    # also has (integration, acceptance) are left out, not zero: the card then says "<n> unit" and claims no more.
    return [ordered]@{
        unit = [int]($totals.ByAssembly.Values | ForEach-Object { $_.Passed } | Measure-Object -Sum).Sum
    }
}

# The running totals of a Cobertura merge: the named class CoberturaTotals holds the per-line and per-method
# dictionaries by name, and its typed Add* methods apply the merge policies internally - first-or-true for
# line hits (a line counts once, covered when any report hit it), max for branch counts and complexity
# (the per-key maximum wins) - so the merge functions call the policy on the totals object, not a scriptblock.
class CoberturaTotals {
    [System.Collections.Generic.Dictionary[[LineKey], bool]]$LineHits
    [System.Collections.Generic.Dictionary[[LineKey], int]]$BranchesCovered
    [System.Collections.Generic.Dictionary[[LineKey], int]]$BranchesTotal
    [System.Collections.Generic.Dictionary[[MethodKey], int]]$Complexity

    CoberturaTotals() {
        $this.LineHits        = [System.Collections.Generic.Dictionary[[LineKey], bool]]::new()
        $this.BranchesCovered = [System.Collections.Generic.Dictionary[[LineKey], int]]::new()
        $this.BranchesTotal   = [System.Collections.Generic.Dictionary[[LineKey], int]]::new()
        $this.Complexity      = [System.Collections.Generic.Dictionary[[MethodKey], int]]::new()
    }

    # first-or-true: a key that is not present yet is stored as-is; when it is, the value becomes true when
    # any incoming value was true, a line counting once, covered when any report hit it.
    [void] AddLine([LineKey]$key, [bool]$hit) {
        $known = $false
        if (-not $this.LineHits.TryGetValue($key, [ref]$known)) { $this.LineHits[$key] = $hit; return }
        $this.LineHits[$key] = if ($hit) { $true } else { $known }
    }

    # max: a key that is not present yet is stored as-is; when it is, the per-key maximum wins, a line's
    # branch counts counting as many as the report that covered most of them.
    [void] AddBranches([LineKey]$key, [int]$covered, [int]$total) {
        $knownCovered = 0
        if ($this.BranchesCovered.TryGetValue($key, [ref]$knownCovered)) { if ($covered -gt $knownCovered) { $this.BranchesCovered[$key] = $covered } }
        else { $this.BranchesCovered[$key] = $covered }
        $knownTotal = 0
        if ($this.BranchesTotal.TryGetValue($key, [ref]$knownTotal)) { if ($total -gt $knownTotal) { $this.BranchesTotal[$key] = $total } }
        else { $this.BranchesTotal[$key] = $total }
    }

    # max: a key that is not present yet is stored as-is; when it is, the per-key maximum wins, a method in
    # more than one report counting as complex as its most complex report.
    [void] AddComplexity([MethodKey]$key, [int]$complexity) {
        $known = 0
        if ($this.Complexity.TryGetValue($key, [ref]$known)) { if ($complexity -gt $known) { $this.Complexity[$key] = $complexity } }
        else { $this.Complexity[$key] = $complexity }
    }
}

function Merge-CoberturaLines {
    param( $class, [string]$fileName, [string]$className, [CoberturaTotals]$Totals )

    foreach ($line in $class.SelectNodes('lines/line')) {
        # The key is a LineKey: its parts (File, Class, Line) replace the position-only tuple parts,
        # so the file, class, and line are read by name rather than by their order in the tuple.
        # A line counts once, covered when any report hit it (first-or-true); of a line's branches, as many
        # count as the report that covered most of them, the per-key maximum (max).
        $key = [LineKey]::new($fileName, $className, $line.GetAttribute('number'))
        $hit = (Get-Integer -Text $line.GetAttribute('hits')) -gt 0
        $Totals.AddLine($key, $hit)

        $match = $conditionCoverage.Match($line.GetAttribute('condition-coverage'))
        if (-not $match.Success) { continue }
        $Totals.AddBranches($key, (Get-Integer -Text $match.Groups[1].Value), (Get-Integer -Text $match.Groups[2].Value))
    }
}

function Merge-CoberturaMethods {
    param( $class, [string]$fileName, [string]$className, [CoberturaTotals]$Totals )

    foreach ($method in $class.SelectNodes('methods/method')) {
        $value = $method.GetAttribute('complexity')
        if (-not $value) { continue }
        # The key is a MethodKey: its parts (File, Class, Name, Signature) key the complexity of each
        # method; of a method's complexity, the per-key maximum wins (max), so a method in more than one report
        # counts as complex as its most complex report.
        $methodKey = [MethodKey]::new($fileName, $className, $method.GetAttribute('name'), $method.GetAttribute('signature'))
        $Totals.AddComplexity($methodKey, (Get-Integer -Text $value))
    }
}

function Merge-CoberturaClass {
    param( $class, [CoberturaTotals]$Totals, [regex]$GeneratedOrVendored )

    # The key is the file's parts as a value object, never a '|'-joined string: a class name that contains '|' is
    # one part, and it can no longer read as a different file/class pair.
    # What the build generates (the JSON source generator's files under obj/) is nobody's code to test.
    $fileName = $class.GetAttribute('filename').Replace('\', '/')
    if ($GeneratedOrVendored.IsMatch($fileName)) { return }
    $className = $class.GetAttribute('name')

    Merge-CoberturaLines -class $class -fileName $fileName -className $className -Totals $Totals
    Merge-CoberturaMethods -class $class -fileName $fileName -className $className -Totals $Totals
}

function Merge-CoverageReport {
    param( [string]$Path, [CoberturaTotals]$Totals, [regex]$GeneratedOrVendored )

    # One Cobertura file: walk its classes and fold their lines, branches, and complexity into the running totals.
    $document = Read-XmlFile -Path $Path
    foreach ($class in $document.SelectNodes('//class')) {
        Merge-CoberturaClass -class $class -Totals $Totals -GeneratedOrVendored $GeneratedOrVendored
    }
}

function Read-CoberturaFile {
    param([string]$Directory)

    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) { return $null }
    $files = @(Get-ChildItem -LiteralPath $Directory -Recurse -File -Filter '*.cobertura.xml' | Sort-Object -Property FullName)
    if ($files.Count -eq 0) { return $null }

    # The test run leaves the same report twice (the collector's file and the copy attached to the trx), and a
    # second test project would instrument the same assembly again. A line counts once, covered when any report
    # hit it; of a line's branches, as many count as the report that covered most of them.
    $totals = [CoberturaTotals]::new()

    foreach ($file in $files) {
        Merge-CoverageReport -Path $file.FullName -Totals $totals -GeneratedOrVendored $generatedOrVendored
    }

    return [CoberturaFacts]::new(
        [CoverageCounts]::new(
            $totals.LineHits.Count,
            @($totals.LineHits.Values | Where-Object { $_ }).Count,
            [int]($totals.BranchesTotal.Values | Measure-Object -Sum).Sum,
            [int]($totals.BranchesCovered.Values | Measure-Object -Sum).Sum),
        [ComplexityCounts]::new(@($totals.Complexity.Values)))
}

function Get-CoverageFact {
    param($Cobertura)

    if ($null -eq $Cobertura -or $Cobertura.Coverage.Lines -eq 0) { return $null }
    return [ordered]@{
        linePercent   = [Math]::Round(100.0 * $Cobertura.Coverage.LinesCovered / $Cobertura.Coverage.Lines, 1)
        branchPercent = if ($Cobertura.Coverage.Branches -gt 0) { [Math]::Round(100.0 * $Cobertura.Coverage.BranchesCovered / $Cobertura.Coverage.Branches, 1) } else { $null }
    }
}

function Get-ComplexityFact {
    param($Cobertura)

    if ($null -eq $Cobertura -or $Cobertura.Complexity.MethodComplexities.Count -eq 0) { return $null }
    $measured = $Cobertura.Complexity.MethodComplexities | Measure-Object -Average -Maximum
    return [ordered]@{
        average = [Math]::Round([double]$measured.Average, 1)
        max     = [int]$measured.Maximum
        methods = [int]$measured.Count
    }
}

Write-LogLine '==> Build facts'

$RepoRoot = if ($RepoRoot) { (Resolve-Path -LiteralPath $RepoRoot).Path } else { (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path }
if (-not $Commit) { $Commit = $env:GITHUB_SHA }
if (-not $ServerUrl) { $ServerUrl = if ($env:GITHUB_SERVER_URL) { $env:GITHUB_SERVER_URL } else { 'https://github.com' } }
if (-not $Repository) { $Repository = $env:GITHUB_REPOSITORY }
if (-not $RunId) { $RunId = $env:GITHUB_RUN_ID }

$resolve = { param([string]$Path) $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path) }
$OutputPath = if ($OutputPath) { & $resolve $OutputPath } else { Join-Path -Path $RepoRoot -ChildPath 'publish/wwwroot/build-facts.json' }
$TestResultsPath = if ($TestResultsPath) { & $resolve $TestResultsPath } else { Join-Path $RepoRoot 'TestResults' }
$CoveragePath = if ($CoveragePath) { & $resolve $CoveragePath } else { $TestResultsPath }

# The code is counted over the files Git tracks: without a repository there is nothing to say what the code is.
$PSNativeCommandUseErrorActionPreference = $false
$inside = if (Get-Command git -ErrorAction SilentlyContinue) { git -C $RepoRoot rev-parse --is-inside-work-tree 2>$null }
$PSNativeCommandUseErrorActionPreference = $true
if ("$inside".Trim() -ne 'true') {
    Write-LogLine "FAIL $RepoRoot is not a checkout of a Git repository (or git is not installed)"
    exit 1
}

$outputDirectory = Split-Path -Parent $OutputPath
if (-not (Test-Path -LiteralPath $outputDirectory -PathType Container)) {
    Write-LogLine "FAIL the folder $outputDirectory does not exist: publish the site first (dotnet publish src/Dashboard -c Release -o publish)"
    exit 1
}

$builtAtTime = if ($BuiltAt) {
    [datetimeoffset]::Parse($BuiltAt, [System.Globalization.CultureInfo]::InvariantCulture, [System.Globalization.DateTimeStyles]::AssumeUniversal)
}
else {
    [datetimeoffset]::UtcNow
}

Write-LogLine '==> Sections'
$github = if ($Repository) { "$($ServerUrl.TrimEnd('/'))/$Repository" } else { '' }
$commitUrl = if ($github -and $Commit) { "$github/commit/$Commit" } else { '' }
$buildUrl = if ($github -and $RunId) { "$github/actions/runs/$RunId" } else { '' }

# The one place a section is read and its outcome reported: the read runs once, and whether it threw, came back
# $null or empty, or produced a value, the same lines go to the log, once, with the same words. $value is what the
# section holds when the read succeeded, or $null when it skipped or failed, so the caller stores it as is.
function Read-FactSection {
    param([string]$Name, [string]$Missing, [scriptblock]$Read)

    try {
        $value = & $Read
    }
    catch {
        $message = $_.Exception.Message
        if ($env:GITHUB_ACTIONS -eq 'true') {
            Write-LogLine "::warning title=Build facts::The section '$Name' could not be read: $message"
        }

        Write-LogLine "SKIP $($Name): $message"
        return $null
    }

    if ($null -eq $value -or ($value -is [string] -and [string]::IsNullOrEmpty($value))) {
        Write-LogLine "SKIP $($Name): $Missing"
        return $null
    }

    Write-LogLine "PASS $($Name)"
    $value
}

# One Cobertura merge, read once, feeds the coverage and the complexity sections: the two specs both call in, and
# the read, and the report's line, happen once, for both. A report that is missing or unreadable makes the cached
# value null, with a line that says why; the sections that need it then skip, and the build goes on.
# The memo lives in script scope: the scriptblock creates a child scope of its own, so without the $script:
# prefix the second call would re-read. The read-or-report line is the one Read-FactSection owns, as its own
# section, 'coverage reports', named and missing-line of its own.
$script:cobertura = $null
$script:coberturaRead = $false
$coberturaOnce = {
    if ($script:coberturaRead) { return $script:cobertura }
    $script:coberturaRead = $true

    $script:cobertura = Read-FactSection -Name 'coverage reports' -Missing "no *.cobertura.xml under $CoveragePath (dotnet test --collect:`"XPlat Code Coverage`" writes it)" -Read {
        Read-CoberturaFile -Directory $CoveragePath
    }
    $script:cobertura
}

# The facts, in the order they go into the file: each spec reads its value, and a value that is missing, empty, or
# unreadable is null in the file and a SKIP line in the log that says why; the build goes on.
$factSpecs = @(
    [PSCustomObject]@{ name = 'version'; missing = 'no -Version'; read = { $Version } }
    [PSCustomObject]@{ name = 'commit'; missing = 'no -Commit and no GITHUB_SHA'; read = { $Commit } }
    [PSCustomObject]@{ name = 'commitUrl'; missing = 'no commit, or no -Repository and no GITHUB_REPOSITORY'; read = { $commitUrl } }
    [PSCustomObject]@{ name = 'builtAt'; missing = 'builtAt is always present'; read = { $builtAtTime.UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ssZ', [System.Globalization.CultureInfo]::InvariantCulture) } }
    [PSCustomObject]@{ name = 'buildUrl'; missing = 'no -RunId and no GITHUB_RUN_ID, or no -Repository and no GITHUB_REPOSITORY'; read = { $buildUrl } }
    [PSCustomObject]@{ name = 'code'; missing = "no tracked file of a counted language under $RepoRoot"; read = {
        Get-CodeFact -Root $RepoRoot -LanguageByExtension $languageByExtension -GeneratedOrVendored $generatedOrVendored -NonBlankLine $nonBlankLine
    } }
    [PSCustomObject]@{ name = 'tests'; missing = "no *.trx under $TestResultsPath (dotnet test --logger trx writes it)"; read = {
        Get-TestFact -Directory $TestResultsPath
    } }
    [PSCustomObject]@{ name = 'coverage'; missing = 'no coverage report'; read = { Get-CoverageFact -Cobertura (& $coberturaOnce) } }
    [PSCustomObject]@{ name = 'complexity'; missing = 'no coverage report: coverlet writes the complexity of every method there'; read = {
        Get-ComplexityFact -Cobertura (& $coberturaOnce)
    } }
    [PSCustomObject]@{ name = 'crap'; missing = 'the build has no CRAP report and no threshold'; read = { $null } }
    [PSCustomObject]@{ name = 'analysis'; missing = 'the build does not run Qodana'; read = { $null } }
)

# The coverage reports are read here, before the sections, so their log line lands where the old script's did
# (right after '==> Sections'); the memo then serves the coverage and complexity sections without re-logging.
$null = & $coberturaOnce

$facts = [ordered]@{}
foreach ($spec in $factSpecs) {
    $facts[$spec.name] = Read-FactSection -Name $spec.name -Missing $spec.missing -Read $spec.read
}

$json = $facts | ConvertTo-Json -Depth 8
try {
    [System.IO.File]::WriteAllText($OutputPath, "$json`n", [System.Text.UTF8Encoding]::new($false))
}
catch {
    Write-LogLine "FAIL $OutputPath could not be written: $($_.Exception.Message)"
    exit 1
}

# The facts are already in the file the dashboard reads; the log keeps the SKIP/PASS/FAIL lines only, so a rerun of the
# same scenario logs byte-identically (builtAt moves with the clock, the file is the record of the value it held).
Write-LogLine "==> $OutputPath"
