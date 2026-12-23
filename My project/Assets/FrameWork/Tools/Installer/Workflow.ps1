#requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Task,
    [string[]]$Paths = @(),
    [hashtable]$Evidence = @{},
    [string[]]$TestResults = @(),
    [string[]]$RequiredTests = @(),
    [datetime]$StartedUtc,
    [switch]$Production,
    [ValidateRange(1,3)][int]$LoopRound
)
$ErrorActionPreference = 'Stop'
if (!('FrameWork.Installer.ProductionWorkflow' -as [type])) { Add-Type -Path "$PSScriptRoot/Editor/ProductionWorkflow.cs" }
if ($Paths.Count) { & "$PSScriptRoot/Impact.ps1" -Paths $Paths }
$level = [FrameWork.Installer.ProductionWorkflow]::Select($Task, $Paths)
if ($Production) { $level = 'Production' }
$gates = [FrameWork.Installer.ProductionWorkflow]::Gates($level)
$items = [Collections.Generic.Dictionary[string,string]]::new()
foreach ($key in $Evidence.Keys) {
    if ($key -cnotin $gates) { throw "Unknown gate for $level - $key" }
    $items.Add($key, [string]$Evidence[$key])
}
if ($items.ContainsKey('Test') -and $items['Test'] -notmatch '^FAIL(:|$)') {
    throw 'Use NUnit -TestResults for Test evidence.'
}
if ($TestResults.Count) {
    $seen = [Collections.Generic.HashSet[string]]::new()
    if ('Test' -notin $gates -or $items.ContainsKey('Test')) { throw 'Supply XML only for an empty Test gate.' }
    $status = if ($RequiredTests.Count -and $StartedUtc) { 'PASS' } else { 'WAIT' }
    $reports = foreach ($path in $TestResults) {
        $xml = [xml](Get-Content -LiteralPath $path -Raw)
        $run = $xml.DocumentElement
        if ($run.LocalName -ne 'test-run') { throw "Expected NUnit test-run in $path" }
        if ($StartedUtc -and $status -ne 'FAIL') {
            $start = [DateTimeOffset]::MinValue
            if (![DateTimeOffset]::TryParse($run.'start-time',[ref]$start) -or
                $start.UtcDateTime -lt $StartedUtc.ToUniversalTime().AddSeconds(-1)) { $status = 'WAIT' }
        }
        $cases = $xml.SelectNodes('//test-case')
        foreach ($case in $cases) { [void]$seen.Add([string]$case.fullname) }
        $passed = $xml.SelectNodes('//test-case[@result="Passed"]').Count
        if ($run.result -eq 'Failed' -or [int]$run.failed -gt 0 -or $xml.SelectSingleNode('//test-case[@result="Failed"]')) {
            $status = 'FAIL'
        } elseif ($status -ne 'FAIL' -and ($run.result -ne 'Passed' -or !$passed -or
            $passed -ne $cases.Count -or $passed -ne [int]$run.total -or $passed -ne [int]$run.passed)) {
            $status = 'WAIT'
        }
        "$([IO.Path]::GetFileName($path)) $passed/$($cases.Count)"
    }
    $missing = @($RequiredTests | Where-Object { [string]::IsNullOrWhiteSpace($_) -or !$seen.Contains($_) })
    if ($missing.Count -and $status -ne 'FAIL') { $status = 'WAIT' }
    $items.Add('Test', "$status" + ': ' + ($reports -join ', ') + $(if ($missing.Count) { " missing: $($missing -join ', ')" }))
}
[FrameWork.Installer.ProductionWorkflow]::Report($level, $items)
if ($LoopRound) {
    $state = [FrameWork.Installer.ProductionWorkflow]::Evaluate($level,$items)
    $next = switch ($state) {
        PASS { 'STOP. Record evidence and remaining device checks.' }
        WAIT { 'Collect missing evidence. Do not retry unchanged.' }
        FAIL {
            if ($LoopRound -eq 3) { 'STOP. Record blocker and failing case in .ai/TASKS.md.' }
            else { "Inspect first failure, fix its cause, rerun affected tests with -LoopRound $($LoopRound+1)." }
        }
    }
    "Unity loop $LoopRound/3 $state | $next"
}
