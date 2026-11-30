#!/usr/bin/env pwsh
#Requires -Version 7.4

<#
.SYNOPSIS
  Pester 5 tests for scripts/Write-BuildFacts.ps1: the $null conventions of the reader functions, and the
  PASS/SKIP lines the script writes to the Information stream.

.DESCRIPTION
  Dot-loads the script's classes, variables, and functions (parsed from the file, so the main flow does not run)
  to test the $null conventions: an absent directory yields $null, an empty one yields $null. Then runs the
  script end to end into a temporary -OutputPath and asserts the Information stream lines, byte for byte.

  Run with:  Invoke-Pester -Path tests/Write-BuildFacts.Tests.ps1
#>

BeforeAll {
    $script:scriptPath = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..' 'scripts' 'Write-BuildFacts.ps1')).Path
    $script:repoRoot   = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path

    # Dot-load the script's reader functions (and the classes and script-scope variables they use) from the file,
    # without running the main flow: parse it, and execute each class, function, and top-level assignment the
    # readers depend on.
    # The AST node types, looked up as Type objects (a [type] literal of them does not resolve in the Pester runspace).
    # PowerShell 7.6 renamed AssignStatementAst to AssignmentStatementAst and ClassTypeDefinitionAst to TypeDefinitionAst,
    # so each is found by its current name first, then its former one.
    $parserAssembly = [System.Management.Automation.Language.Parser].Assembly
    $findType = { param([string[]]$Names) foreach ($name in $Names) { $type = $parserAssembly.GetType("System.Management.Automation.Language.$name"); if ($type) { return $type } } throw "none of $($Names -join ', ') resolved" }
    $script:classType    = & $findType @('TypeDefinitionAst', 'ClassTypeDefinitionAst')
    $script:functionType = & $findType @('FunctionDefinitionAst')
    $script:assignType   = & $findType @('AssignmentStatementAst', 'AssignStatementAst')
    $script:variableType = & $findType @('VariableExpressionAst')

    $wantedVariables = @('languageByExtension', 'generatedOrVendored', 'nonBlankLine', 'conditionCoverage', 'mergeMax', 'mergeFirstOrTrue')
    $tokens = $null; $parseErrors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($script:scriptPath, [ref]$tokens, [ref]$parseErrors)
    if ($parseErrors.Count -gt 0) { throw "scripts/Write-BuildFacts.ps1 does not parse: $($parseErrors[0])" }

    # The matched nodes go into a throwaway .ps1 that is dot-sourced: a class defined through Invoke-Expression
    # would vanish with its scope, and dot-sourcing keeps the classes and functions in this session, with the
    # script-scope variables they use ($generatedOrVendored, the merge policies, ...) defined beside them.
    # The parser reports a class's methods and constructor as FunctionDefinitionAst nodes too; only the
    # script's own functions start with the 'function' keyword, so the extent text of a class member is left out.
    $nodes = $ast.FindAll({
            param($s)
            if ($classType.IsInstanceOfType($s)) { return $true }
            if ($functionType.IsInstanceOfType($s)) { return $s.Extent.Text -match '^\s*function\b' }
            if ($assignType.IsInstanceOfType($s) -and $variableType.IsInstanceOfType($s.Left)) {
                return $wantedVariables -contains $s.Left.VariablePath.UserPath
            }
            return $false
        }, $true)
    $functionsFile = Join-Path ([System.IO.Path]::GetTempPath()) ("build-facts-functions-" + [guid]::NewGuid().ToString('N') + '.ps1')
    Set-Content -LiteralPath $functionsFile -Value ($nodes | ForEach-Object { $_.Extent.Text })
    . $functionsFile
    Remove-Item -LiteralPath $functionsFile -Force

    # A throwaway workspace for the end-to-end runs and the empty-input reader calls.
    $script:work = New-Item -ItemType Directory -Path (Join-Path ([System.IO.Path]::GetTempPath()) ("build-facts-test-" + [guid]::NewGuid().ToString('N')))

    # The script resolves its paths through the provider; the expected SKIP lines use the same form.
    $script:resolve = { param([string]$Path) $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path) }

    # The script's Information stream lines, byte for byte.
    function Invoke-BuildFactsLog {
        param([hashtable]$Parameters)

        $log = @(& $script:scriptPath @Parameters 6>&1 | ForEach-Object { $_.MessageData })
        if ($log.Count -eq 0) { throw 'the script wrote no Information lines' }
        $log
    }
}

AfterAll {
    if ($script:work -and (Test-Path -LiteralPath $script:work.FullName)) {
        Remove-Item -LiteralPath $script:work.FullName -Recurse -Force
    }
}

Describe 'Write-BuildFacts.ps1 reader functions' {
    It 'Get-TestFact: an absent directory yields $null' {
        $absent = Join-Path $script:work.FullName 'TestResults-absent'
        Get-TestFact -Directory $absent | Should -Be $null
    }

    It 'Get-TestFact: a directory with no *.trx yields $null' {
        $empty = Join-Path $script:work.FullName 'TestResults-empty'
        New-Item -ItemType Directory -Path $empty | Out-Null
        Get-TestFact -Directory $empty | Should -Be $null
    }

    It 'Read-CoberturaFile: an absent directory yields $null' {
        $absent = Join-Path $script:work.FullName 'coverage-absent'
        Read-CoberturaFile -Directory $absent | Should -Be $null
    }

    It 'Read-CoberturaFile: a directory with no *.cobertura.xml yields $null' {
        $empty = Join-Path $script:work.FullName 'coverage-empty'
        New-Item -ItemType Directory -Path $empty | Out-Null
        Read-CoberturaFile -Directory $empty | Should -Be $null
    }

    It 'Get-CodeFact: a repo with no tracked counted-language files yields $null' {
        $repo = Join-Path $script:work.FullName 'repo-no-counted'
        New-Item -ItemType Directory -Path $repo | Out-Null
        Set-Content -LiteralPath (Join-Path $repo 'notes.txt') -Value 'not a counted language'
        Push-Location $repo
        try {
            git init -q .
            git add notes.txt
        }
        finally { Pop-Location }

        # The arguments the script itself passes: a counted-language map, the generated/vendored filter, the
        # non-blank-line match. The file tracked here (.txt) is of no counted language.
        $languageByExtension = @{ '.cs' = 'C#'; '.ps1' = 'PowerShell'; '.md' = 'Markdown' }
        $generatedOrVendored = [regex]::new('(^|/)(bin|obj|node_modules)/')
        $nonBlankLine = [regex]::new('(?m)^[^\S\n]*\S')

        Get-CodeFact -Root $repo -LanguageByExtension $languageByExtension -GeneratedOrVendored $generatedOrVendored -NonBlankLine $nonBlankLine | Should -Be $null
    }
}

Describe 'Write-BuildFacts.ps1 PASS/SKIP Information lines' {
    It 'PASS code, SKIP tests for an absent TestResults directory, SKIP coverage reports without a Cobertura file - exact lines' {
        $outputPath = Join-Path $script:work.FullName 'build-facts.json'
        $testResults = Join-Path $script:work.FullName 'TestResults'   # deliberately not created
        $coverage    = Join-Path $script:work.FullName 'coverage'
        New-Item -ItemType Directory -Path $coverage | Out-Null

        $log = Invoke-BuildFactsLog @{
            RepoRoot        = $script:repoRoot
            OutputPath      = $outputPath
            TestResultsPath = $testResults
            CoveragePath    = $coverage
        }

        $log | Should -Contain 'PASS code'
        $log | Should -Contain ('SKIP tests: no *.trx under ' + (& $script:resolve $testResults) + ' (dotnet test --logger trx writes it)')
        $log | Should -Contain ('SKIP coverage reports: no *.cobertura.xml under ' + (& $script:resolve $coverage) + ' (dotnet test --collect:"XPlat Code Coverage" writes it)')
    }

    It 'PASS coverage reports when a Cobertura file is present' {
        $outputPath = Join-Path $script:work.FullName 'build-facts.json'
        $testResults = Join-Path $script:work.FullName 'TestResults2'  # deliberately not created
        $coverage    = Join-Path $script:work.FullName 'coverage2'
        New-Item -ItemType Directory -Path $coverage | Out-Null
        Set-Content -LiteralPath (Join-Path $coverage 'coverage.cobertura.xml') -Value '<coverage line-rate="0" branch-rate="0"><packages/></coverage>'

        $log = Invoke-BuildFactsLog @{
            RepoRoot        = $script:repoRoot
            OutputPath      = $outputPath
            TestResultsPath = $testResults
            CoveragePath    = $coverage
        }

        $log | Should -Contain 'PASS code'
        $log | Should -Contain 'PASS coverage reports'
    }
}
