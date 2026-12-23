#requires -Version 7
# Run each revision in a fresh pwsh process. Use only disposable output folders.
param([Parameter(Mandatory)][string]$ProjectPath,[Parameter(Mandatory)][string]$Output,
      [string]$Docs=$PSScriptRoot,[switch]$Levels)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath $ProjectPath).Path
$fw=if(Test-Path "$project/Assets/FrameWork"){"$project/Assets/FrameWork"}else{"$project/Packages/com.framework.game"}
$tools="$fw/Tools/Installer"
if(Test-Path -LiteralPath $Output){throw 'Choose a fresh output directory.'}
[void][IO.Directory]::CreateDirectory($Output)
function Save-Sample($name,$items) {
    ConvertTo-Json -InputObject @($items) -Depth 12 -Compress | Set-Content -LiteralPath "$Output/$name.json"
}
$entry=if(Test-Path "$Docs/.ai/START.md"){'.ai/START.md'}else{'FRAMEWORK_OVERVIEW.md'}
Save-Sample startup ((Get-Content "$Docs/AGENTS.md" -Raw)+"`n"+(Get-Content "$Docs/$entry" -Raw))
$all=foreach($file in 'Test-AI270Cases','Test-AI270Holdout','Test-AI270Unseen','Test-ContextHoldout'){
    Get-Content "$PSScriptRoot/$file.json" -Raw | ConvertFrom-Json
}
if ($all.Count -ne 220 -or @($all.task|Sort-Object -Unique).Count -ne 220) { throw 'Expected 220 distinct tasks' }
$plans=@(& "$tools/Assist.ps1" -Task $all.task -Json | ConvertFrom-Json)
if ($plans.Count -ne 220) {throw 'Missing plans'}
Save-Sample plans $plans
$results=for($i=0;$i -lt $plans.Count;$i++){
    $p=$plans[$i]
    if($p.task -cne $all[$i].task -or $p.gate -ne 'WAIT'){throw "Plan mismatch $i"}
    $got=@($p.modules | ForEach-Object module)
    $missing=@($all[$i].expected | Where-Object {$_ -notin $got})
    [pscustomobject]@{covered=(!$missing.Count); exact=(!$missing.Count -and $got.Count -eq $all[$i].expected.Count)}
}
foreach($set in 'original','holdout'){
    $ix=if($set -eq 'original'){0..119}else{120..219}
    $r=$results[$ix]
    "$set exact=$(@($r|Where-Object exact).Count)/$($ix.Count) covered=$(@($r|Where-Object covered).Count)"
}
function Measure-AssistOutput([string]$name,[hashtable]$options){
    $lines=& "$tools/Assist.ps1" -Task $all.task @options
    $samples=($lines -join "`n") -split '(?m)\n(?=(?:Quick|Standard|Production) \| )'
    if($samples.Count -ne 220){throw "Unexpected output count $($samples.Count)"}
    Save-Sample "$name-original" $samples[0..119]
    Save-Sample "$name-holdout" $samples[120..219]
}
Measure-AssistOutput default @{}
if($Levels){Measure-AssistOutput summary @{Detail='Summary'}}
$members=[ordered]@{
    'Movement/MovementController.cs'='MoveTo'
    'Pool/PoolManager.cs'='TrimInactive'
    'ObjectPlacement/PlacementBoard.cs'='TrySetBlocked'
    'AudioManager/AudioManager.cs'='Crossfade'
    'GameTime/GameClock.cs'='OfflineSince'
    'Foundation/SaveService.cs'='ImportLegacy'
    'Feedback/Feedback.cs'='TryPlay'
    'Targeting/TargetScanner.cs'='TryFindBest'
}
$bodies=foreach($file in $members.Keys){
    if($Levels) { (& "$tools/Context.ps1" -Source $file -Member $members[$file]) -join "`n" }
    else { [IO.File]::ReadAllText("$fw/$file") }
}
Save-Sample source $bodies
