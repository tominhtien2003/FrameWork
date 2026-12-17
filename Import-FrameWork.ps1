[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [string]$ProjectPath,
    [switch]$WithoutZString,
    [string]$Modules = 'Full',
    [switch]$Update,
    [switch]$ReplaceModules,
    [switch]$EnableBackends,
    [switch]$EmbeddedPackage
)

$ErrorActionPreference = 'Stop'
if ($ReplaceModules -and !$Update) { throw 'ReplaceModules requires -Update.' }
$source = Join-Path $PSScriptRoot 'My project'
$target = (Resolve-Path -LiteralPath $ProjectPath).Path
$assets = Join-Path $target 'Assets'
$packages = Join-Path $target 'Packages'
$manifestPath = Join-Path $packages 'manifest.json'
$versionPath = Join-Path $target 'ProjectSettings/ProjectVersion.txt'
$frameworkPath = Join-Path $assets 'FrameWork'
$packageRoot = Join-Path $packages 'com.framework.game'
if ($EmbeddedPackage) {
    if (Test-Path -LiteralPath $frameworkPath) { throw 'Assets installation already exists.' }
    $frameworkPath = $packageRoot
} elseif (Test-Path -LiteralPath $packageRoot) { throw 'Embedded installation already exists.' }

if (!(Test-Path -LiteralPath $assets -PathType Container) -or
    !(Test-Path -LiteralPath $manifestPath -PathType Leaf) -or
    !(Test-Path -LiteralPath $versionPath -PathType Leaf)) {
    throw "Choose a Unity project root containing Assets, Packages/manifest.json and ProjectSettings/ProjectVersion.txt."
}

$frameworkSource = Join-Path $source 'Assets/FrameWork'
if ($target -eq $source) { throw "Choose a different project." }
$catalog = Get-Content -LiteralPath "$frameworkSource/Tools/Installer/Modules.json" -Raw | ConvertFrom-Json
$version = $catalog.version
$indexPath = Join-Path $frameworkPath '.framework-install.json'
$groups = @($catalog.groups.id)
$requested = @($Modules.Split(',') | ForEach-Object { $_.Trim() })
$full = $requested -contains 'Full'
foreach ($id in $requested) {
    if ($id -ne 'Full' -and $groups -notcontains $id) { throw "Unknown module: $id" }
}
if ($full) { $requested = $groups }
if ($EmbeddedPackage) { $full = $false } # package consumers do not import repository tests
for ($i=0; $i -lt $requested.Count; $i++) {
    $group = $catalog.groups | Where-Object id -EQ $requested[$i]
    if (!$group) { throw "Unknown dependency" }
    foreach ($dep in $group.requires) { if ($requested -notcontains $dep) { $requested += $dep } }
}
$selected = @($groups | Where-Object { $requested -contains $_ })
function Get-FrameworkGroup([string]$path) {
    $top = ($path.Split('/')[0] -replace '\.meta$', '')
    foreach ($group in $catalog.groups) { if ($group.folders -contains $top) { return $group.id } }
    return 'Base'
}
$sourceFiles = @{}
$externalUnsafe = 0
$installedUnsafe = 0
foreach ($dll in Get-ChildItem -LiteralPath $assets,$packages -Recurse -File -Filter System.Runtime.CompilerServices.Unsafe.dll) {
    if ($dll.FullName.StartsWith($frameworkPath + '\', [StringComparison]::OrdinalIgnoreCase)) { $installedUnsafe++ }
    else { $externalUnsafe++ }
}
if ($externalUnsafe -gt 1) { throw 'Multiple external System.Runtime.CompilerServices.Unsafe.dll files. Resolve the duplicate before importing.' }
if ($Update -and !$ReplaceModules -and ($installedUnsafe + $externalUnsafe) -gt 1) {
    throw 'Duplicate System.Runtime.CompilerServices.Unsafe.dll. Preview -Update -ReplaceModules with all modules to keep before applying.'
}
$skipUnsafe = $WithoutZString -or $externalUnsafe -gt 0
$sourceFolders = @()
foreach ($file in Get-ChildItem -LiteralPath $frameworkSource -Recurse -Force) {
    if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Linked source: $($file.FullName)" }
    $rel = $file.FullName.Substring($frameworkSource.Length + 1).Replace('\','/')
    if ($skipUnsafe -and $rel -match 'System\.Runtime\.CompilerServices\.Unsafe\.dll(\.meta)?$') { continue }
    if ($rel -notmatch '^Tools(\.meta)?$|^Tools/Installer(\.meta|/|$)' -and $selected -notcontains (Get-FrameworkGroup $rel)) { continue }
    if (!$full -and $rel -match '(^|/)Tests(\.meta|/|$)') { continue }
    if ($file.PSIsContainer) { $sourceFolders += $rel }
    else { $sourceFiles[$rel] = $file.FullName }
}
$hashes = @{}
$installed = @{}
if ($Update) {
    if (!(Test-Path -LiteralPath $indexPath -PathType Leaf) -or (!$EmbeddedPackage -and !(Test-Path -LiteralPath "$frameworkPath.meta"))) {
        throw "Missing installer index. Cannot safely overwrite an unmanaged copy."
    }
    if ((Get-Item -LiteralPath $frameworkPath).LinkType -or (Get-ChildItem -LiteralPath $frameworkPath -Force -Recurse -Attributes ReparsePoint | Select-Object -First 1)) {
        throw "Update does not follow linked files or directories."
    }
    $previous = Get-Content -LiteralPath $indexPath -Raw | ConvertFrom-Json
    foreach ($prop in $previous.hashes.PSObject.Properties) { $hashes[$prop.Name] = $prop.Value }
    foreach ($prop in $previous.modules.PSObject.Properties) { $installed[$prop.Name] = $prop.Value }
    if ($EmbeddedPackage -and (Get-FileHash -LiteralPath "$frameworkPath/package.json").Hash -ne $hashes['package.json']) {
        throw "Locally changed package.json"
    }
    foreach ($rel in $sourceFiles.Keys) {
        $existing = Join-Path $frameworkPath $rel
        if ((Test-Path -LiteralPath $existing) -and (!$hashes.ContainsKey($rel) -or (Get-FileHash -LiteralPath $existing).Hash -ne $hashes[$rel])) {
            throw "Locally changed or unmanaged file: $rel. Merge it before updating."
        }
    }
    if ($ReplaceModules) {
        $seen = 0
        foreach ($entry in Get-ChildItem -LiteralPath $frameworkPath -Recurse -Force -File) {
            if ($entry.FullName -eq $indexPath) { continue }
            $rel = $entry.FullName.Substring($frameworkPath.Length + 1).Replace('\','/')
            if (!$hashes.ContainsKey($rel) -or (Get-FileHash -LiteralPath $entry.FullName).Hash -ne $hashes[$rel]) {
                throw "Locally changed or unmanaged file: $rel. Merge it before replacing modules."
            }
            $seen++
        }
        if ($seen -ne $hashes.Count) { throw 'Missing managed files. Restore them before replacing modules.' }
        $removed = @($installed.Keys | Where-Object { $selected -notcontains $_ })
        Write-Output "Replace installed set. Removed modules: $($removed -join ', '). Only Full (Assets) includes repository tests."
        $installed = @{}
        $hashes = @{}
    }
}
elseif ((Test-Path -LiteralPath $frameworkPath) -or (Test-Path -LiteralPath "$frameworkPath.meta")) {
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

if (!$full) { $defaultDependencies.Remove('com.unity.test-framework') }
$requiredPackages = @($catalog.groups | Where-Object { $selected -contains $_.id } | ForEach-Object { $_.packages })
foreach ($packageId in $uniTask,$primeTween,'com.unity.ugui') {
    if ($requiredPackages -notcontains $packageId) { $defaultDependencies.Remove($packageId) }
}
foreach ($packageId in $requiredPackages) {
    if (!$defaultDependencies.Contains($packageId)) { throw "Unknown package default: $packageId" }
}
if ($selected -notcontains 'Base') {
    $defaultDependencies.Remove($zString)
    $defaultDependencies.Remove('com.unity.ugui')
    $defaultDependencies.Remove('com.unity.textmeshpro')
}
Write-Output "FrameWork $version | $($selected -join ', ') | update=$Update | backend defines=$EnableBackends"
foreach ($id in $defaultDependencies.Keys) {
    $current = $manifest.dependencies.PSObject.Properties[$id]
    if ($current -and $current.Value -ne $defaultDependencies[$id]) {
        Write-Warning "Keeping $id version $($current.Value). Tested default: $($defaultDependencies[$id])"
    }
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
foreach ($dll in Get-ChildItem -LiteralPath $assets,$packages -Recurse -File -Filter '*.dll') {
    try { $name = [Reflection.AssemblyName]::GetAssemblyName($dll.FullName).Name }
    catch [System.BadImageFormatException] { continue }
    if (@($defaultDependencies.Keys | Where-Object { $dependencyAssemblies[$_] -eq $name }).Count) {
        throw "Managed dependency '$name' already exists at $($dll.FullName). Resolve the DLL/package conflict before import."
    }
}
foreach ($file in Get-ChildItem -LiteralPath $assets,$packages -Recurse -File -Filter '*.asmdef') {
    if ($Update -and $file.FullName.StartsWith($frameworkPath + '\', [StringComparison]::OrdinalIgnoreCase)) { continue }
    $definition = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    if ($definition.name) { $assetAssemblies[$definition.name] = $file.FullName }
}
foreach ($rel in $sourceFiles.Keys) {
    if (!$rel.EndsWith('.asmdef')) { continue }
    $file = Get-Item -LiteralPath $sourceFiles[$rel]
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

$sourceGuids = @{}
if (!$Update -and !$EmbeddedPackage) {
    $rootGuid = Select-String -LiteralPath "$frameworkSource.meta" -Pattern '^guid: (\w+)' | Select-Object -First 1
    $sourceGuids[$rootGuid.Matches[0].Groups[1].Value] = 'FrameWork.meta'
}
foreach ($rel in $sourceFiles.Keys) {
    if ($rel.EndsWith('.meta') -and (Get-Content -LiteralPath $sourceFiles[$rel] -TotalCount 3) -match '^guid: ') {
        $match = Select-String -LiteralPath $sourceFiles[$rel] -Pattern '^guid: (\w+)' | Select-Object -First 1
        if ($match) { $sourceGuids[$match.Matches[0].Groups[1].Value] = $rel }
    }
}
foreach ($meta in Get-ChildItem -LiteralPath $assets,$packages -Filter '*.meta' -File -Recurse) {
    if ($Update -and $meta.FullName.StartsWith($frameworkPath + '\', [StringComparison]::OrdinalIgnoreCase)) { continue }
    foreach ($line in Get-Content -LiteralPath $meta.FullName -TotalCount 3) {
        if ($line -match '^guid: (\w+)' -and $sourceGuids.ContainsKey($Matches[1])) { throw "Duplicate asset GUID at $($meta.FullName)." }
    }
}
if (!$PSCmdlet.ShouldProcess($target, "Copy FrameWork assets and add missing packages: $($added -join ', ')")) {
    return
}

# Stage on the target volume. Publish the manifest last using an atomic replacement.
$stage = Join-Path $target ('.framework-' + [Guid]::NewGuid().ToString('N'))
$stagedAssets = Join-Path $stage 'FrameWork'
$stagedManifest = Join-Path $stage 'manifest.json'
$stagedArchive = Join-Path $stage $archive
$publishArchive = $added -contains $primeTween -and !(Test-Path -LiteralPath $targetArchive)
$backedUp = $assetsMoved = $metaMoved = $archiveMoved = $false
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    if ($Update -and !$ReplaceModules) { Copy-Item -LiteralPath $frameworkPath -Destination $stagedAssets -Recurse -Force }
    else {
        New-Item -ItemType Directory -Path $stagedAssets | Out-Null
        Copy-Item -LiteralPath (Join-Path $source 'Assets/FrameWork.meta') -Destination "$stagedAssets.meta"
    }
    foreach ($folder in $sourceFolders) { [IO.Directory]::CreateDirectory((Join-Path $stagedAssets $folder)) | Out-Null }
    foreach ($rel in $sourceFiles.Keys) {
        $dest = Join-Path $stagedAssets $rel
        [IO.File]::Copy($sourceFiles[$rel], $dest, $true)
        if ($EnableBackends -and $rel.EndsWith('.asmdef')) {
            $def = Get-Content -LiteralPath $dest -Raw | ConvertFrom-Json
            $symbols = @()
            if ($def.references -contains 'UniTask') { $symbols += @{name=$uniTask;expression='';define='UNITASK'} }
            if ($def.references -contains 'PrimeTween.Runtime') { $symbols += @{name=$primeTween;expression='';define='PRIME_TWEEN'} }
            if ($symbols.Count) {
                if ($def.versionDefines) { $symbols += @($def.versionDefines) }
                $def | Add-Member -Force -NotePropertyName versionDefines -NotePropertyValue $symbols
                [IO.File]::WriteAllText($dest, ($def | ConvertTo-Json -Depth 20))
            }
        }
        $hashes[$rel] = (Get-FileHash -LiteralPath $dest).Hash
    }
    if ($EmbeddedPackage) {
        $descriptor = @{name='com.framework.game';version=$version;displayName='Game FrameWork';unity='2022.3'}
        [IO.File]::WriteAllText("$stagedAssets/package.json", ($descriptor | ConvertTo-Json))
        $hashes['package.json'] = (Get-FileHash -LiteralPath "$stagedAssets/package.json").Hash
    }
    foreach ($id in $selected) { $installed[$id] = $version }
    $index = @{modules=$installed;hashes=$hashes}
    [IO.File]::WriteAllText((Join-Path $stagedAssets '.framework-install.json'), ($index | ConvertTo-Json -Depth 5))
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
    if ($Update) {
        $backup = Join-Path $target ('.framework-backup-' + [Guid]::NewGuid().ToString('N'))
        [IO.Directory]::Move($frameworkPath, $backup)
        $backedUp = $true
    }
    [IO.Directory]::Move($stagedAssets, $frameworkPath)
    $assetsMoved = $true
    if (!$Update -and !$EmbeddedPackage) { [IO.File]::Move("$stagedAssets.meta", "$frameworkPath.meta"); $metaMoved = $true }

    if ($added.Count -gt 0) {
        [IO.File]::Replace($stagedManifest, $manifestPath, (Join-Path $stage 'original.json'))
    }
}
catch {
    if ($metaMoved) { [IO.File]::Move("$frameworkPath.meta", "$stagedAssets.meta") }
    if ($assetsMoved) { [IO.Directory]::Move($frameworkPath, $stagedAssets) }
    if ($backedUp) { [IO.Directory]::Move($backup, $frameworkPath) }
    if ($archiveMoved) { [IO.File]::Move($targetArchive, $stagedArchive) }
    throw
}
finally {
    if ((Resolve-Path -LiteralPath $stage).Path -eq $stage -and (Split-Path -Parent $stage) -eq $target) {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
if ($backedUp) { Write-Output "Previous assets: $backup" }
Write-Output "FrameWork imported. Open Unity to resolve packages and import TMP Essential Resources if needed."
