[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [string]$ProjectPath,
    [switch]$WithoutZString
)

$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'My project'
$target = (Resolve-Path -LiteralPath $ProjectPath).Path
$assets = Join-Path $target 'Assets'
$packages = Join-Path $target 'Packages'
$manifestPath = Join-Path $packages 'manifest.json'
$versionPath = Join-Path $target 'ProjectSettings/ProjectVersion.txt'
$frameworkPath = Join-Path $assets 'FrameWork'

if (!(Test-Path -LiteralPath $assets -PathType Container) -or
    !(Test-Path -LiteralPath $manifestPath -PathType Leaf) -or
    !(Test-Path -LiteralPath $versionPath -PathType Leaf)) {
    throw "Choose a Unity project root containing Assets, Packages/manifest.json and ProjectSettings/ProjectVersion.txt."
}

if ((Test-Path -LiteralPath $frameworkPath) -or (Test-Path -LiteralPath "$frameworkPath.meta")) {
    throw "The target already contains Assets/FrameWork. Import into a project without that folder."
}

if (Test-Path -LiteralPath (Join-Path $target 'Temp/UnityLockfile')) {
    throw "Close the target project in Unity before importing FrameWork."
}

$unityVersion = (Get-Content -LiteralPath $versionPath -Raw)
if ($unityVersion -notmatch '(?m)^m_EditorVersion: (2022\.3\.|6000\.)') {
    throw "The importer provides dependency defaults for Unity 2022.3 and Unity 6 projects."
}

$isUnity6 = $unityVersion -match '(?m)^m_EditorVersion: 6000\.'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($null -eq $manifest.dependencies) {
    throw "The target manifest needs a dependencies object."
}

$primeTween = 'com.kyrylokuzyk.primetween'
$uniTask = 'com.cysharp.unitask'
$zString = 'com.cysharp.zstring'
$archive = 'com.kyrylokuzyk.primetween.tgz'
$defaultDependencies = [ordered]@{
    $primeTween = "file:../LocalPackages/$archive"
    $zString = 'https://github.com/Cysharp/ZString.git?path=src/ZString.Unity/Assets/Scripts/ZString#b9c1d8a8a10d37f344b63384d3c44ed814fda1d7'
    $uniTask = 'https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#a77a1b4a89824fb6df293099de3060daf2a432c1'
    'com.unity.ugui' = $(if ($isUnity6) { '2.0.0' } else { '1.0.0' })
    'com.unity.test-framework' = $(if ($isUnity6) { '1.6.0' } else { '1.1.33' })
}
if ($WithoutZString) { $defaultDependencies.Remove($zString) }
if (!$isUnity6) {
    $defaultDependencies['com.unity.textmeshpro'] = '3.0.7'
}

# Packages co the da duoc nhung trong Packages ma khong co muc trong manifest.
$embedded = @{}
foreach ($folder in Get-ChildItem -LiteralPath $packages -Directory) {
    $packageJson = Join-Path $folder.FullName 'package.json'
    if (Test-Path -LiteralPath $packageJson -PathType Leaf) {
        $package = Get-Content -LiteralPath $packageJson -Raw | ConvertFrom-Json
        if ($package.name) { $embedded[$package.name] = $true }
    }
}

# Kiem tra va tranh cai hai ban cua cung mot assembly, ke ca plugin cu nam trong Assets.
$dependencyAssemblies = @{ $primeTween = 'PrimeTween.Runtime'; $uniTask = 'UniTask'; $zString = 'ZString' }
$assetAssemblies = @{}
foreach ($file in Get-ChildItem -LiteralPath $assets -Recurse -File -Filter '*.asmdef') {
    $definition = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    if ($definition.name) { $assetAssemblies[$definition.name] = $file.FullName }
}
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $source 'Assets/FrameWork') -Recurse -File -Filter '*.asmdef') {
    $definition = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    if ($assetAssemblies.ContainsKey($definition.name)) {
        throw "Target already contains assembly '$($definition.name)' at $($assetAssemblies[$definition.name])."
    }
}

$added = @()
foreach ($id in $defaultDependencies.Keys) {
    if ($manifest.dependencies.PSObject.Properties[$id] -or $embedded.ContainsKey($id)) {
        continue
    }
    if ($dependencyAssemblies.ContainsKey($id) -and $assetAssemblies.ContainsKey($dependencyAssemblies[$id])) {
        continue
    }
    $manifest.dependencies | Add-Member -NotePropertyName $id -NotePropertyValue $defaultDependencies[$id]
    $added += $id
}

$sourceArchive = Join-Path $source "LocalPackages/$archive"
$targetArchive = Join-Path $target "LocalPackages/$archive"
if ($added -contains $primeTween -and (Test-Path -LiteralPath $targetArchive)) {
    if ((Get-FileHash -LiteralPath $targetArchive).Hash -ne (Get-FileHash -LiteralPath $sourceArchive).Hash) {
        throw "The target already has a different PrimeTween archive at $targetArchive."
    }
}

if (!$PSCmdlet.ShouldProcess($target, "Copy FrameWork assets and add missing packages: $($added -join ', ')")) {
    return
}

# ZString needs Unsafe. Avoid duplicate managed assemblies in projects that already ship it.
$copyOptions = @{}
if ($WithoutZString -or (Get-ChildItem -LiteralPath $assets,$packages -Recurse -File -Filter System.Runtime.CompilerServices.Unsafe.dll | Select-Object -First 1)) {
    $copyOptions.Exclude = @("System.Runtime.CompilerServices.Unsafe.dll", "System.Runtime.CompilerServices.Unsafe.dll.meta")
}

# Stage on the target volume. Publish the manifest last using an atomic replacement.
$stage = Join-Path $target ('.framework-' + [Guid]::NewGuid().ToString('N'))
$stagedAssets = Join-Path $stage 'FrameWork'
$stagedManifest = Join-Path $stage 'manifest.json'
$stagedArchive = Join-Path $stage $archive
$publishArchive = $added -contains $primeTween -and !(Test-Path -LiteralPath $targetArchive)
$assetsMoved = $metaMoved = $archiveMoved = $false
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    Copy-Item -Path (Join-Path $source 'Assets/FrameWork') -Destination $stagedAssets -Recurse @copyOptions
    Copy-Item -LiteralPath (Join-Path $source 'Assets/FrameWork.meta') -Destination "$stagedAssets.meta"
    if ($added.Count -gt 0) {
        $json = ($manifest | ConvertTo-Json -Depth 100) + [Environment]::NewLine
        [IO.File]::WriteAllText($stagedManifest, $json, (New-Object System.Text.UTF8Encoding($false)))
    }
    if ($publishArchive) {
        Copy-Item -LiteralPath $sourceArchive -Destination $stagedArchive
        New-Item -ItemType Directory -Path (Split-Path -Parent $targetArchive) -Force | Out-Null
        [IO.File]::Move($stagedArchive, $targetArchive)
        $archiveMoved = $true
    }
    [IO.Directory]::Move($stagedAssets, $frameworkPath)
    $assetsMoved = $true
    [IO.File]::Move("$stagedAssets.meta", "$frameworkPath.meta")
    $metaMoved = $true
    if ($added.Count -gt 0) {
        [IO.File]::Replace($stagedManifest, $manifestPath, (Join-Path $stage 'original.json'))
    }
}
catch {
    if ($metaMoved) { [IO.File]::Move("$frameworkPath.meta", "$stagedAssets.meta") }
    if ($assetsMoved) { [IO.Directory]::Move($frameworkPath, $stagedAssets) }
    if ($archiveMoved) { [IO.File]::Move($targetArchive, $stagedArchive) }
    throw
}
finally {
    if ((Resolve-Path -LiteralPath $stage).Path -eq $stage -and (Split-Path -Parent $stage) -eq $target) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
Write-Output "FrameWork imported. Open Unity to resolve packages and import TMP Essential Resources if needed."
