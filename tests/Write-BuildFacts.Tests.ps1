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
    # without running the main flow: parse it, and execute every class, every top-level assignment, and every
    # function definition it holds, so a class or variable the script gains later is picked up without editing
    # this loader.
    # The AST node types, looked up as Type objects (a [type] literal of them does not resolve in the Pester runspace).
    # PowerShell 7.6 renamed AssignStatementAst to AssignmentStatementAst and ClassTypeDefinitionAst to TypeDefinitionAst,
    # so each is found by its current name first, then its former one.
    $parserAssembly = [System.Management.Automation.Language.Parser].Assembly
    $findType = { param([string[]]$Names) foreach ($name in $Names) { $type = $parserAssembly.GetType("System.Management.Automation.Language.$name"); if ($type) { return $type } } throw "none of $($Names -join ', ') resolved" }
    $script:classType    = & $findType @('TypeDefinitionAst', 'ClassTypeDefinitionAst')
    $script:functionType = & $findType @('FunctionDefinitionAst')
    $script:assignType   = & $findType @('AssignmentStatementAst', 'AssignStatementAst')
    $script:variableType = & $findType @('VariableExpressionAst')
    $script:bodyType     = & $findType @('ScriptBlockAst')
    $script:namedBlockType = & $findType @('NamedBlockAst')

    $tokens = $null; $parseErrors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($script:scriptPath, [ref]$tokens, [ref]$parseErrors)
    if ($parseErrors.Count -gt 0) { throw "scripts/Write-BuildFacts.ps1 does not parse: $($parseErrors[0])" }

    # The file body, as a ScriptBlockAst: this parser's ParseFile returns the body ScriptBlockAst directly,
    # while an older parser wraps it in a FileAst whose Body is the ScriptBlockAst.
    if ($script:bodyType.IsInstanceOfType($ast)) { $script:body = $ast } else { $script:body = $ast.Body }

    # The matched nodes go into a throwaway .ps1 that is dot-sourced: a class defined through Invoke-Expression
    # would vanish with its scope, and dot-sourcing keeps the classes and functions in this session, with the
    # script-scope variables they use ($generatedOrVendored, the merge policies, ...) defined beside them.
    # The parser reports a class's methods and constructor as FunctionDefinitionAst nodes too; only the
    # script's own functions start with the 'function' keyword, so the extent text of a class member is left out.
    $nodes = $ast.FindAll({
            param($s)
            if ($classType.IsInstanceOfType($s)) { return $true }
            if ($functionType.IsInstanceOfType($s)) { return $s.Extent.Text -match '^\s*function\b' }
            # A top-level assignment: a variable assignment that is a direct statement of the file body - whose
            # parent is the body itself or the body's unnamed block, never a block nested in a function, class
            # member, or statement. An assignment to $null (as in `$null = & $coberturaOnce`) invokes a command;
            # it is a statement, not state, and is left out.
            if ($assignType.IsInstanceOfType($s) -and $variableType.IsInstanceOfType($s.Left) -and $s.Left.VariablePath.UserPath -ne 'null') {
                if ($script:bodyType.IsInstanceOfType($s.Parent)) { return $s.Parent -eq $script:body }
                return $script:namedBlockType.IsInstanceOfType($s.Parent) -and $script:bodyType.IsInstanceOfType($s.Parent.Parent) -and $s.Parent.Parent -eq $script:body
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

    # The fixture trx for the TestRun shape tests: one passed test, the run finishing at the Times/@finish instant,
    # the tests having run from My.Tests.dll. Set here (not in a Describe body) so the It blocks see it.
    $script:trxFixture = @'
<?xml version="1.0" encoding="utf-8"?>
<TestRun id="1" name="run" runUser="u" xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
  <Times creation="2024-01-01T00:00:00.000Z" start="2024-01-01T00:00:01.000Z" finish="2024-01-01T00:00:02.000Z"/>
  <Results>
    <UnitTestResult executionId="1" testId="1" testName="t" computerName="c" duration="00:00:01" startTime="2024-01-01T00:00:01.000Z" endTime="2024-01-01T00:00:02.000Z" testType="13cdc9d9-ddb5-4fa4-a97d-d965ccfc6d4b" outcome="Passed" testListId="1" relativeResultsDirectory="1">
      <Output><StdOut>t</StdOut></Output>
    </UnitTestResult>
  </Results>
  <TestDefinitions>
    <UnitTest name="t" storage="C:\Tests\My.Tests.dll" id="1">
      <Execution id="1"/>
      <TestMethod codeBase="file:///C:/Tests/My.Tests.dll" adapterTypeId="13cdc9d9-ddb5-4fa4-a97d-d965ccfc6d4b"/>
      <CodeBase>C:\Tests\My.Tests.dll</CodeBase>
    </UnitTest>
  </TestDefinitions>
  <ResultSummary outcome="Passed">
    <Counters total="1" executed="1" passed="1" failed="0" error="0" timeout="0" aborted="0" inconclusive="0" notRunnable="0" notExecuted="0" disconnected="0" warning="0" completed="0" inProgress="0"/>
  </ResultSummary>
</TestRun>
'@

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

    It 'Read-TestResultFile: a trx with ResultSummary Counters yields a TestRunFacts with Assembly, Finished and Passed' {
        $dir = Join-Path $script:work.FullName 'testrun-readers'
        New-Item -ItemType Directory -Path $dir | Out-Null
        $trxPath = Join-Path $dir 'run.trx'
        Set-Content -LiteralPath $trxPath -Value $script:trxFixture

        $result = Read-TestResultFile -File (Get-Item -LiteralPath $trxPath)

        $result | Should -BeOfType [TestRunFacts]
        $result.Assembly | Should -Be 'My.Tests.dll'
        $result.Finished | Should -BeOfType [datetimeoffset]
        $result.Finished | Should -Be ([datetimeoffset]::Parse('2024-01-01T00:00:02.000Z', [System.Globalization.CultureInfo]::InvariantCulture))
        $result.Passed | Should -Be 1
    }

    It 'Read-TestResultFile: a trx with no Counters node yields $null' {
        $dir = Join-Path $script:work.FullName 'testrun-no-counters'
        New-Item -ItemType Directory -Path $dir | Out-Null
        $trxPath = Join-Path $dir 'run-no-counters.trx'
        Set-Content -LiteralPath $trxPath -Value @'
<?xml version="1.0" encoding="utf-8"?>
<TestRun id="1" name="run" runUser="u" xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
  <Times creation="2024-01-01T00:00:00.000Z" start="2024-01-01T00:00:01.000Z" finish="2024-01-01T00:00:02.000Z"/>
  <ResultSummary outcome="Passed"/>
</TestRun>
'@

        Read-TestResultFile -File (Get-Item -LiteralPath $trxPath) | Should -Be $null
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

Describe 'Write-BuildFacts.ps1 Cobertura result shape' {
    It 'Read-CoberturaFile returns a [CoberturaFacts] whose type has exactly the typed members Coverage ([CoverageCounts]) and Complexity ([ComplexityCounts])' {
        # The same fixture Cobertura XML the golden test writes: two methods of complexity 3 and 7; three lines,
        # the second uncovered, the first two with condition coverage (1/2 and 0/2), so four branches, one covered.
        $dir = Join-Path $script:work.FullName 'coverage-shape'
        New-Item -ItemType Directory -Path $dir | Out-Null
        Set-Content -LiteralPath (Join-Path $dir 'coverage.cobertura.xml') -Value @'
<?xml version="1.0" encoding="utf-8"?>
<coverage line-rate="0.6667" branch-rate="0.25" version="1.9" timestamp="1">
  <packages>
    <package name="P">
      <classes>
        <class name="C" filename="src/C.cs">
          <methods>
            <method name="M1" signature="()" complexity="3"/>
            <method name="M2" signature="()" complexity="7"/>
          </methods>
          <lines>
            <line number="1" hits="1" condition-coverage="50% (1/2)"/>
            <line number="2" hits="0" condition-coverage="0% (0/2)"/>
            <line number="3" hits="2"/>
          </lines>
        </class>
      </classes>
    </package>
  </packages>
</coverage>
'@

        $cobertura = Read-CoberturaFile -Directory $dir

        # The result is a [CoberturaFacts].
        $cobertura | Should -BeOfType [CoberturaFacts]

        # Its type has exactly the typed members Coverage and Complexity.
        $members = [CoberturaFacts].GetProperties() | ForEach-Object { $_.Name }
        $members | Should -Be @('Coverage', 'Complexity')

        # Coverage is a [CoverageCounts] with the int members Lines, LinesCovered, Branches, BranchesCovered.
        $cobertura.Coverage | Should -BeOfType [CoverageCounts]
        $coverageMembers = [CoverageCounts].GetProperties() | ForEach-Object { $_.Name }
        $coverageMembers | Should -Be @('Lines', 'LinesCovered', 'Branches', 'BranchesCovered')
        # Pester 6's Should -Be does not compare System.Type objects, so the CLR type is asserted by its FullName.
        [CoverageCounts].GetProperty('Lines').PropertyType.FullName | Should -Be 'System.Int32'
        [CoverageCounts].GetProperty('LinesCovered').PropertyType.FullName | Should -Be 'System.Int32'
        [CoverageCounts].GetProperty('Branches').PropertyType.FullName | Should -Be 'System.Int32'
        [CoverageCounts].GetProperty('BranchesCovered').PropertyType.FullName | Should -Be 'System.Int32'
        $cobertura.Coverage.Lines | Should -Be 3
        $cobertura.Coverage.LinesCovered | Should -Be 2
        $cobertura.Coverage.Branches | Should -Be 4
        $cobertura.Coverage.BranchesCovered | Should -Be 1

        # Complexity is a [ComplexityCounts] with the int[] member MethodComplexities.
        $cobertura.Complexity | Should -BeOfType [ComplexityCounts]
        $complexityMembers = [ComplexityCounts].GetProperties() | ForEach-Object { $_.Name }
        $complexityMembers | Should -Be @('MethodComplexities')
        [ComplexityCounts].GetProperty('MethodComplexities').PropertyType.FullName | Should -Be 'System.Int32[]'
        $cobertura.Complexity.MethodComplexities | Should -Be @(3, 7)
    }

    It 'the old flat members no longer exist on CoberturaFacts' {
        foreach ($name in @('Lines', 'LinesCovered', 'Branches', 'BranchesCovered', 'MethodComplexities')) {
            [CoberturaFacts].GetProperty($name) | Should -Be $null
        }
    }

    It 'the merge totals holder [CoverageTotals] has exactly the four typed dictionary members LineHits, BranchesCovered, BranchesTotal, Complexity' {
        # Its type has exactly the four dictionary members, in this order.
        $members = [CoverageTotals].GetProperties() | ForEach-Object { $_.Name }
        $members | Should -Be @('LineHits', 'BranchesCovered', 'BranchesTotal', 'Complexity')

        # Each member is the typed dictionary the merge folds into: a [System.Collections.Generic.Dictionary[[K],[V]]]
        # keyed by LineKey (MethodKey for Complexity) and valued by the kind of count it holds.
        # Pester 6's Should -Be does not compare System.Type objects, so each generic argument is asserted by its
        # Name (the key value-object) or FullName (the CLR value type), never by the dictionary's own FullName (it
        # names the runspace assembly the PowerShell class lives in).
        $openDictionaryName = [System.Collections.Generic.Dictionary[[object], [object]]].GetGenericTypeDefinition().FullName
        foreach ($name in @('LineHits', 'BranchesCovered', 'BranchesTotal')) {
            $propertyType = [CoverageTotals].GetProperty($name).PropertyType
            $propertyType.IsGenericType | Should -Be $true
            $propertyType.GetGenericTypeDefinition().FullName | Should -Be $openDictionaryName
            $propertyType.GetGenericArguments()[0].Name | Should -Be 'LineKey'
        }
        [CoverageTotals].GetProperty('LineHits').PropertyType.GetGenericArguments()[1].Name | Should -Be 'Boolean'
        [CoverageTotals].GetProperty('BranchesCovered').PropertyType.GetGenericArguments()[1].FullName | Should -Be 'System.Int32'
        [CoverageTotals].GetProperty('BranchesTotal').PropertyType.GetGenericArguments()[1].FullName | Should -Be 'System.Int32'
        $complexityType = [CoverageTotals].GetProperty('Complexity').PropertyType
        $complexityType.IsGenericType | Should -Be $true
        $complexityType.GetGenericTypeDefinition().FullName | Should -Be $openDictionaryName
        $complexityType.GetGenericArguments()[0].Name | Should -Be 'MethodKey'
        $complexityType.GetGenericArguments()[1].FullName | Should -Be 'System.Int32'

        # The constructor leaves every dictionary empty: nothing is folded in yet.
        $totals = [CoverageTotals]::new()
        $totals.LineHits.Count | Should -Be 0
        $totals.BranchesCovered.Count | Should -Be 0
        $totals.BranchesTotal.Count | Should -Be 0
        $totals.Complexity.Count | Should -Be 0
    }

    It 'Get-CoverageFact reads $Cobertura.Coverage' {
        $cobertura = [CoberturaFacts]::new(
            [CoverageCounts]::new(3, 2, 4, 1),
            [ComplexityCounts]::new(@(3, 7)))
        $coverageFact = Get-CoverageFact -Cobertura $cobertura
        $coverageFact.linePercent | Should -Be 66.7
        $coverageFact.branchPercent | Should -Be 25.0
    }

    It 'Get-ComplexityFact reads $Cobertura.Complexity' {
        $cobertura = [CoberturaFacts]::new(
            [CoverageCounts]::new(3, 2, 4, 1),
            [ComplexityCounts]::new(@(3, 7)))
        $complexityFact = Get-ComplexityFact -Cobertura $cobertura
        $complexityFact.average | Should -Be 5.0
        $complexityFact.max | Should -Be 7
        $complexityFact.methods | Should -Be 2
    }
}

Describe 'Write-BuildFacts.ps1 CoverageTotals merge policy' {
    # The class is dot-loaded by the BeforeAll AST loader, as are the script-scope merge policies $mergeFirstOrTrue
    # and $mergeMax, so the totals are constructed the way the script constructs them.
    It 'AddLine keeps first-or-true per LineKey: false then true stores true, true then false stores true, a fresh key stores its value' {
        $totals = [CoverageTotals]::new($mergeFirstOrTrue, $mergeMax)

        $falseThenTrue = [LineKey]::new('src/C.cs', 'C', '1')
        $totals.AddLine($falseThenTrue, $false) | Out-Null
        $totals.AddLine($falseThenTrue, $true) | Out-Null
        $totals.LineHits[$falseThenTrue] | Should -Be $true

        $trueThenFalse = [LineKey]::new('src/C.cs', 'C', '2')
        $totals.AddLine($trueThenFalse, $true) | Out-Null
        $totals.AddLine($trueThenFalse, $false) | Out-Null
        $totals.LineHits[$trueThenFalse] | Should -Be $true

        # A key folded once stores the hit as-is, either way.
        $freshHit = [LineKey]::new('src/C.cs', 'C', '3')
        $totals.AddLine($freshHit, $true) | Out-Null
        $totals.LineHits[$freshHit] | Should -Be $true
        $freshMiss = [LineKey]::new('src/C.cs', 'C', '4')
        $totals.AddLine($freshMiss, $false) | Out-Null
        $totals.LineHits[$freshMiss] | Should -Be $false
    }

    It 'AddBranches keeps the per-key max on both branch dictionaries: (1,2) then (0,4) stores covered 1 and total 4, (4,5) then (2,3) stores covered 4 and total 5' {
        $totals = [CoverageTotals]::new($mergeFirstOrTrue, $mergeMax)

        $first = [LineKey]::new('src/C.cs', 'C', '1')
        $totals.AddBranches($first, 1, 2) | Out-Null
        $totals.AddBranches($first, 0, 4) | Out-Null
        $totals.BranchesCovered[$first] | Should -Be 1
        $totals.BranchesTotal[$first] | Should -Be 4

        $second = [LineKey]::new('src/C.cs', 'C', '2')
        $totals.AddBranches($second, 4, 5) | Out-Null
        $totals.AddBranches($second, 2, 3) | Out-Null
        $totals.BranchesCovered[$second] | Should -Be 4
        $totals.BranchesTotal[$second] | Should -Be 5
    }

    It 'AddComplexity keeps the per-key max per MethodKey: 3 then 7 stores 7, 7 then 3 stores 7, a fresh key stores its value' {
        $totals = [CoverageTotals]::new($mergeFirstOrTrue, $mergeMax)

        $threeThenSeven = [MethodKey]::new('src/C.cs', 'C', 'M1', '()')
        $totals.AddComplexity($threeThenSeven, 3) | Out-Null
        $totals.AddComplexity($threeThenSeven, 7) | Out-Null
        $totals.Complexity[$threeThenSeven] | Should -Be 7

        $sevenThenThree = [MethodKey]::new('src/C.cs', 'C', 'M2', '()')
        $totals.AddComplexity($sevenThenThree, 7) | Out-Null
        $totals.AddComplexity($sevenThenThree, 3) | Out-Null
        $totals.Complexity[$sevenThenThree] | Should -Be 7

        $fresh = [MethodKey]::new('src/C.cs', 'C', 'M3', '()')
        $totals.AddComplexity($fresh, 5) | Out-Null
        $totals.Complexity[$fresh] | Should -Be 5
    }

    It 'the four dictionaries are the typed generic dictionaries LineHits [Dictionary[[LineKey], bool]], BranchesCovered and BranchesTotal [Dictionary[[LineKey], int]], Complexity [Dictionary[[MethodKey], int]]' {
        # A constructed generic's FullName names each argument with its assembly: the key value objects live in
        # the runspace assembly (never asserted exactly, as the member-shape test documents) and the CLR value
        # types in System.Private.CoreLib (its version moves with the runtime), so each FullName is matched on the
        # fixed parts: the open Dictionary`2 prefix, the key by Name, the value by its CLR name.
        [CoverageTotals].GetProperty('LineHits').PropertyType.FullName |
            Should -Match '^System\.Collections\.Generic\.Dictionary`2\[\[LineKey, .*\],\[System\.Boolean, .*\]\]$'
        [CoverageTotals].GetProperty('BranchesCovered').PropertyType.FullName |
            Should -Match '^System\.Collections\.Generic\.Dictionary`2\[\[LineKey, .*\],\[System\.Int32, .*\]\]$'
        [CoverageTotals].GetProperty('BranchesTotal').PropertyType.FullName |
            Should -Match '^System\.Collections\.Generic\.Dictionary`2\[\[LineKey, .*\],\[System\.Int32, .*\]\]$'
        [CoverageTotals].GetProperty('Complexity').PropertyType.FullName |
            Should -Match '^System\.Collections\.Generic\.Dictionary`2\[\[MethodKey, .*\],\[System\.Int32, .*\]\]$'
    }
}

Describe 'Write-BuildFacts.ps1 TestRun result shape' {
    It 'Read-TestResultFile returns a [TestRunFacts] whose type has exactly the typed members Assembly ([string]), Finished ([datetimeoffset]) and Passed ([int])' {
        $dir = Join-Path $script:work.FullName 'testrun-shape'
        New-Item -ItemType Directory -Path $dir | Out-Null
        Set-Content -LiteralPath (Join-Path $dir 'run.trx') -Value $script:trxFixture

        $result = Read-TestResultFile -File (Get-ChildItem -LiteralPath $dir -Filter '*.trx' | Select-Object -First 1)

        # The result is a [TestRunFacts].
        $result | Should -BeOfType [TestRunFacts]

        # Its type has exactly the typed members Assembly, Finished, Passed.
        $members = [TestRunFacts].GetProperties() | ForEach-Object { $_.Name }
        $members | Should -Be @('Assembly', 'Finished', 'Passed')
        # Pester 6's Should -Be does not compare System.Type objects, so the CLR type is asserted by its FullName.
        [TestRunFacts].GetProperty('Assembly').PropertyType.FullName | Should -Be 'System.String'
        [TestRunFacts].GetProperty('Finished').PropertyType.FullName | Should -Be 'System.DateTimeOffset'
        [TestRunFacts].GetProperty('Passed').PropertyType.FullName | Should -Be 'System.Int32'

        # The members hold the run's values.
        $result.Assembly | Should -Be 'My.Tests.dll'
        $result.Finished | Should -Be ([datetimeoffset]::Parse('2024-01-01T00:00:02.000Z', [System.Globalization.CultureInfo]::InvariantCulture))
        $result.Passed | Should -Be 1
    }

    It 'Get-TestFact derives its unit total from TestRunFacts' {
        $dir = Join-Path $script:work.FullName 'testrun-fact'
        New-Item -ItemType Directory -Path $dir | Out-Null
        Set-Content -LiteralPath (Join-Path $dir 'run.trx') -Value $script:trxFixture

        $fact = Get-TestFact -Directory $dir

        $fact.unit | Should -Be 1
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
