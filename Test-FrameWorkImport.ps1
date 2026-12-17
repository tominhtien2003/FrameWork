$ErrorActionPreference = 'Stop'
$name = '.import-test-' + [Guid]::NewGuid().ToString('N')
$root = Join-Path $PSScriptRoot $name
$script = Join-Path $PSScriptRoot 'Import-FrameWork.ps1'
function Assert-ImportRejected([scriptblock]$action, [string]$reason) {
    try { & $action }
    catch {
        if ($_.Exception.Message -like "*$reason*") { return }
        throw
    }
    throw "Expected rejection: $reason"
}
New-Item -ItemType Directory -Path $root | Out-Null
try {
    foreach ($dir in 'Assets','Packages','ProjectSettings') {
        New-Item -ItemType Directory -Path "$root/$dir" | Out-Null
    }
    '{"dependencies":{}}' | Set-Content "$root/Packages/manifest.json"
    'm_EditorVersion: 6000.3.29f1' | Set-Content "$root/ProjectSettings/ProjectVersion.txt"
    $dest = "$root/Assets/FrameWork"
    & $script $root -Modules Foundation -WhatIf
    if (Test-Path $dest) { throw 'Preview wrote assets' }
    Copy-Item "$PSScriptRoot/My project/Assets/FrameWork.meta" "$root/Assets/Conflict.meta"
    Assert-ImportRejected { & $script $root -Modules Foundation } 'Duplicate asset GUID'
    'guid: 00000000000000000000000000000001' | Set-Content "$root/Assets/Conflict.meta"
    & $script $root -Modules Foundation
    if (!(Test-Path "$dest/Foundation/FrameWork.Foundation.asmdef") -or (Test-Path "$dest/Stats")) { throw 'Selection failed' }
    Assert-ImportRejected { & $script $root -Modules Foundation } 'already contains'
    & $script $root -Modules Gameplay -Update -EnableBackends
    if (!(Test-Path "$dest/Foundation") -or !(Test-Path "$dest/Stats")) { throw 'Update lost modules' }
    if (!(Select-String -Path "$dest/HFSM/FrameWork.Gameplay.asmdef" -Pattern PRIME_TWEEN)) { throw 'Missing define' }
    $local = "$dest/Foundation/README.md"
    Assert-ImportRejected { & $script $root -Modules Foundation -ReplaceModules } 'requires -Update'
    'custom' | Set-Content "$dest/Stats/custom.txt"
    Assert-ImportRejected { & $script $root -Modules Foundation -Update -ReplaceModules } 'unmanaged file'
    Move-Item -LiteralPath "$dest/Stats/custom.txt" -Destination "$root/custom.txt"
    & $script $root -Modules Foundation -Update -ReplaceModules -WhatIf
    if (!(Test-Path "$dest/Stats")) { throw 'Preview removed Gameplay' }
    & $script $root -Modules Foundation -Update -ReplaceModules
    $index = Get-Content "$dest/.framework-install.json" -Raw | ConvertFrom-Json
    if ((Test-Path "$dest/Stats") -or $index.modules.Gameplay -or !$index.modules.Foundation -or
        !(Test-Path "$root/.framework-backup-*/Stats")) { throw 'ReplaceModules or backup failed' }
    Add-Content $local 'local edit'
    Assert-ImportRejected { & $script $root -Modules Gameplay -Update -ReplaceModules } 'Locally changed'
    $hash = (Get-FileHash $local).Hash
    Assert-ImportRejected { & $script $root -Modules Foundation -Update } 'Locally changed'
    if ($hash -ne (Get-FileHash $local).Hash) { throw 'Update changed local file' }
    Assert-ImportRejected { & $script $root -EmbeddedPackage } 'Assets installation'
    $probe = "$root/Embedded"
    New-Item -ItemType Directory -Path "$probe/Assets","$probe/Packages" -Force | Out-Null
    Copy-Item "$root/ProjectSettings" $probe -Recurse
    '{"dependencies":{}}' | Set-Content "$probe/Packages/manifest.json"
    & $script $probe -EmbeddedPackage -Modules Foundation
    & $script $probe -EmbeddedPackage -Modules Foundation -Update
    $pkg = "$probe/Packages/com.framework.game"
    if ((Get-Content "$pkg/package.json" -Raw | ConvertFrom-Json).name -ne 'com.framework.game' -or
        !(Test-Path "$pkg/Tools/Installer/Modules.json") -or (Test-Path "$pkg/Tools/Installer/Tests")) { throw 'Package layout' }
    $game = "$root/Game"
    New-Item -ItemType Directory -Path "$game/Assets/Plugins","$game/Packages" -Force | Out-Null
    Copy-Item "$root/ProjectSettings" $game -Recurse
    Copy-Item "$PSScriptRoot/My project/Assets/FrameWork/Plugins/Unsafe/*.dll*" "$game/Assets/Plugins"
    '{"dependencies":{"com.cysharp.unitask":"file:../existing-task","com.kyrylokuzyk.primetween":"file:../existing-tween"}}' | Set-Content "$game/Packages/manifest.json"
    'player-data' | Set-Content "$game/Assets/profile.txt"
    & $script $game -Modules Integrations -WithoutZString
    $deps = (Get-Content "$game/Packages/manifest.json" -Raw | ConvertFrom-Json).dependencies
    if ($deps.'com.cysharp.unitask' -ne 'file:../existing-task' -or $deps.'com.kyrylokuzyk.primetween' -ne 'file:../existing-tween' -or
        (Get-Content "$game/Assets/profile.txt") -ne 'player-data' -or
        @(Get-ChildItem "$game/Assets" -Recurse -Filter System.Runtime.CompilerServices.Unsafe.dll).Count -ne 1) { throw 'Reuse regression' }
    Assert-ImportRejected { & $script $game -Update -Modules Invalid } 'Unknown module'
    $dll = 'System.Runtime.CompilerServices.Unsafe.dll'
    & $script $probe -EmbeddedPackage -Update -Modules Base
    if (!(Test-Path "$pkg/Plugins/Unsafe/$dll")) { throw 'Missing bundled Unsafe DLL' }
    Copy-Item "$pkg/Plugins/Unsafe/$dll" "$probe/Assets/$dll"
    Assert-ImportRejected { & $script $probe -EmbeddedPackage -Update -Modules Base } 'Duplicate System.Runtime'
    if (!(Test-Path "$pkg/Plugins/Unsafe/$dll")) { throw 'Rejected update modified installed DLL' }
    & $script $probe -EmbeddedPackage -Update -ReplaceModules -Modules 'Base,Foundation'
    if ((Test-Path "$pkg/Plugins/Unsafe/$dll") -or (Test-Path "$pkg/Plugins/Unsafe/$dll.meta") -or
        !(Test-Path "$probe/Assets/$dll")) { throw 'Unsafe replacement regression' }
    Copy-Item "$probe/Assets/$dll" "$probe/Packages/$dll"
    Assert-ImportRejected { & $script $probe -EmbeddedPackage -Update -ReplaceModules -Modules Base } 'Multiple external'
    Write-Output 'Installer regression passed'
}
finally {
    if ((Resolve-Path -LiteralPath $root).Path -eq (Join-Path $PSScriptRoot $name) -and !(Get-Item -LiteralPath $root).LinkType) {
        Remove-Item -LiteralPath $root -Recurse -Force
    }
}
