# Run from the Unity project or repository root. No paths prints every edge.
#requires -Version 7.0
param([string[]]$Paths = @())
$ErrorActionPreference = 'Stop'
if (!('FrameWork.Installer.DependencyGraph' -as [type])) {
    Add-Type -Path "$PSScriptRoot/Editor/DependencyGraph.cs"
}
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$graph = [FrameWork.Installer.DependencyGraph]::new($root)
foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.asm*') {
    if ($file.Extension -notin '.asmdef','.asmref') { continue }
    $data = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    $def = [FrameWork.Installer.DependencyGraph+Definition]::new()
    foreach ($field in 'name','reference','references','optionalUnityReferences','includePlatforms') {
        if ($data.$field) { $def.$field = $data.$field }
    }
    $guid = ''
    if (Test-Path -LiteralPath "$file.meta") {
        $match = Select-String -LiteralPath "$file.meta" -Pattern '^guid:\s*(\w+)'
        if ($match) { $guid = $match.Matches[0].Groups[1].Value }
    }
    $graph.Add($file.FullName, $def, $guid)
}
$inputs = foreach ($path in $Paths) {
    if ($path -match '[/\\]|\.(cs|asmdef|asmref)(\.meta)?$') {
        $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path)
    } else { $path }
}
$graph.Report([string[]]@($inputs | Where-Object { $_ }))
