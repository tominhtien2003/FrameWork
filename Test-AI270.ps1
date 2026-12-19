#requires -Version 7.0
# Read-only routing benchmark except the Knowledge sync performed by Assist.
param([Parameter(Mandatory)][string]$ProjectPath,[switch]$Agent)
$ErrorActionPreference='Stop'
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
$framework = if (Test-Path "$project/Assets/FrameWork") { "$project/Assets/FrameWork" } else { "$project/Packages/com.framework.game" }
$tools = "$framework/Tools/Installer"
$sets = [ordered]@{Cases=50; Holdout=20; Unseen=50}
$data = foreach ($name in $sets.Keys) {
    $cases = @(Get-Content -LiteralPath "$PSScriptRoot/Test-AI270$name.json" -Raw | ConvertFrom-Json)
    if ($cases.Count -ne $sets[$name] -or @($cases.task | Sort-Object -Unique).Count -ne $cases.Count) {throw "Invalid $name"}
    $n = 0
    foreach ($case in $cases) {
        $n++
        if (!$case.expected.Count -or !$case.task) {throw "Missing expectation $name $n"}
        [pscustomobject]@{set=$name; id=$n; task=$case.task; expected=$case.expected}
    }
}
$intent = @{}
if ($Agent) {
    $data = @($data | Where-Object set -eq 'Unseen')
    $choices = Get-Content "$PSScriptRoot/AI270Semantic.json" -Raw | ConvertFrom-Json
    foreach ($choice in $choices) {
        $intent.Add($data[$choice.id-1].task, $choice.types)
    }
    if ($intent.Count -ne $data.Count) {throw 'Incomplete agent plans'}
}
$plans = @(& "$tools/Assist.ps1" -Task $data.task -IntentByTask $intent -Json | ForEach-Object { ConvertFrom-Json $_ })
if ($plans.Count -ne $data.Count) {throw 'Missing plans'}
for ($i=0; $i -lt $plans.Count; $i++) {
    $p=$plans[$i]
    $c=$data[$i]
    if ($p.task -cne $c.task -or $p.gate -ne 'WAIT' -or $p.modules.Count -gt 4) {throw "Invalid plan $i"}
    $actual=@($p.modules | ForEach-Object module)
    $missing=@($c.expected | Where-Object { $_ -notin $actual })
    $api=@($p.modules | ForEach-Object api | Where-Object { $_ })
    foreach ($a in $api) {
        if (!(Test-Path -LiteralPath "$framework/$($a.source)" -PathType Leaf)) {throw "Missing $($a.source)"}
    }
    [pscustomobject]@{set=$(if($Agent){'Agent'}else{$c.set}); unresolved=$p.unresolved; id=$c.id; task=$c.task; expected=$c.expected; actual=$actual; missing=$missing;
        covered=($missing.Count -eq 0); first=($actual.Count -gt 0 -and $actual[0] -in $c.expected);
        exact=($missing.Count -eq 0 -and $actual.Count -eq $c.expected.Count);
        types=@($api | ForEach-Object type | Sort-Object -Unique);
        guarded=@($api | Where-Object { $_.requires -and $_.requires -ne 'Editor' } | ForEach-Object type);
        reuse=$p.reuse; level=$p.level; gate=$p.gate}
}
