# Run with pwsh -NoProfile -File <path>/Knowledge.ps1 "task"
param([string]$Task = '')
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path "$PSScriptRoot/../..").Path
$project = (Resolve-Path "$source/../..").Path
$output = Join-Path $project '.ai/Framework/Knowledge'
Add-Type -Path "$PSScriptRoot/Editor/FrameworkKnowledge.cs"
[FrameWork.Installer.FrameworkKnowledge]::Build($source, $output)
if ($Task) {
    $pages = [FrameWork.Installer.FrameworkKnowledge]::Find($output, $Task)
    foreach ($page in $pages) { Join-Path $output $page }
    if (!$pages) { Write-Output "No match. Search $output/INDEX.md or source." }
} else { Join-Path $output 'INDEX.md' }
