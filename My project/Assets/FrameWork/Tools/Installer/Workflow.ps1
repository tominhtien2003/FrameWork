#requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Task,
    [string[]]$Paths = @(),
    [hashtable]$Evidence = @{},
    [string[]]$TestResults = @(),
    [switch]$Production
)
$ErrorActionPreference = 'Stop'
Add-Type -Path "$PSScriptRoot/Editor/ProductionWorkflow.cs"
$level = [FrameWork.Installer.ProductionWorkflow]::Select($Task, $Paths)
if ($Production) { $level = 'Production' }
$gates = [FrameWork.Installer.ProductionWorkflow]::Gates($level)
$items = [Collections.Generic.Dictionary[string,string]]::new()
foreach ($key in $Evidence.Keys) {
    if ($key -cnotin $gates) { throw "Unknown gate for $level - $key" }
    $items.Add($key, [string]$Evidence[$key])
}
if ($TestResults.Count) {
    if ('Test' -notin $gates -or $items.ContainsKey('Test')) { throw 'Supply XML only for an empty Test gate.' }
    $status = 'PASS'
    $reports = foreach ($path in $TestResults) {
        $xml = [xml](Get-Content -LiteralPath $path -Raw)
        $run = $xml.DocumentElement
        if ($run.LocalName -ne 'test-run') { throw "Expected NUnit test-run in $path" }
        $cases = $xml.SelectNodes('//test-case')
        $passed = $xml.SelectNodes('//test-case[@result="Passed"]').Count
        if ($run.result -eq 'Failed' -or [int]$run.failed -gt 0 -or $xml.SelectSingleNode('//test-case[@result="Failed"]')) {
            $status = 'FAIL'
        } elseif ($status -ne 'FAIL' -and ($run.result -ne 'Passed' -or !$passed -or
            $passed -ne $cases.Count -or $passed -ne [int]$run.total -or $passed -ne [int]$run.passed)) {
            $status = 'WAIT'
        }
        "$([IO.Path]::GetFileName($path)) $passed/$($cases.Count)"
    }
    $items.Add('Test', "$status" + ': ' + ($reports -join ', '))
}
[FrameWork.Installer.ProductionWorkflow]::Report($level, $items)
