#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess, ConfirmImpact='Medium')]
param([string]$ProjectPath)
$ErrorActionPreference = 'Stop'
if (!$ProjectPath) { $ProjectPath = Read-Host 'Đóng Unity rồi nhập đường dẫn project game' }
$ProjectPath = $ProjectPath.Trim().Trim('"')
if (!$ProjectPath) { throw 'Thiếu đường dẫn project.' }
$target = (Resolve-Path -LiteralPath $ProjectPath).Path
$source = (Resolve-Path -LiteralPath "$PSScriptRoot/My project").Path
if ($target -eq $source -or !$target -or !(Test-Path -LiteralPath "$target/Assets" -PathType Container) -or
    !(Test-Path -LiteralPath "$target/Packages/manifest.json" -PathType Leaf) -or
    !(Test-Path -LiteralPath "$target/ProjectSettings/ProjectVersion.txt" -PathType Leaf)) { throw 'Chọn gốc project Unity đích.' }
if (Test-Path -LiteralPath "$target/Temp/UnityLockfile") { throw 'Đóng Unity trước khi cài.' }
. "$PSScriptRoot/Initialize-FrameWorkAI.ps1"
foreach ($key in 'Assets','Packages','ProjectSettings','.ai/Framework/Knowledge','.codex/agents') {
    $path = Get-FrameworkAIPath $target $key
    if ([IO.File]::Exists($path)) { throw "Expected directory: $key" }
}
$tools = "$source/Assets/FrameWork/Tools/Installer"
$version = (Get-Content -LiteralPath "$tools/Modules.json" -Raw | ConvertFrom-Json).version
$importer = "$PSScriptRoot/Import-FrameWork.ps1"
$arguments = @{ ProjectPath=$target; Modules='Integrations' }
$framework = "$target/Assets/FrameWork"
if (Test-Path -LiteralPath "$target/Packages/com.framework.game") {
    if (Test-Path -LiteralPath $framework) { throw 'Trùng bản Assets và UPM.' }
    $framework = "$target/Packages/com.framework.game"
    $arguments.EmbeddedPackage = $true
}
$install = $true
if (Test-Path -LiteralPath $framework) {
    $layout = if ($arguments.EmbeddedPackage) { 'Packages/com.framework.game' } else { 'Assets/FrameWork' }
    $index = Get-FrameworkAIPath $target "$layout/.framework-install.json"
    if (!(Test-Path -LiteralPath $index -PathType Leaf)) { throw 'Không ghi đè bản FrameWork không có chỉ mục cài đặt.' }
    $installed = Get-Content -LiteralPath $index -Raw | ConvertFrom-Json -AsHashtable
    if (!$installed.modules.Count -or !$installed.hashes.Count) { throw 'Invalid installer index.' }
    $versions = @($installed.modules.Values | ForEach-Object { [version]$_ })
    if ($versions.Where({ $_ -gt [version]$version })) { throw 'Không tự hạ cấp FrameWork.' }
    $install = $versions.Where({ $_ -lt [version]$version }).Count -gt 0
    if (!$install) {
        foreach ($file in $installed.hashes.Keys) {
            if (![IO.File]::Exists([IO.Path]::Combine($framework,$file))) { $install = $true; break }
        }
    }
    $arguments.Update = $true
    $arguments.Modules = $installed.modules.Keys -join ','
    if ($installed.hashes.Keys -match '^Tests/') { $arguments.Modules = 'Full' }
    $arguments.WithoutZString = $true
    $arguments.EnableBackends = [bool](Get-ChildItem -LiteralPath $framework -Filter '*.asmdef' -File -Recurse |
        Select-String -Pattern '"define"\s*:\s*"(UNITASK|PRIME_TWEEN)"' | Select-Object -First 1)
}
if ($install) { & $importer @arguments -WhatIf }
$plan = New-FrameworkAIPlan -Root $target -Tools $tools
Write-Output "FrameWork $version | AI Setup | $($plan.Count) file mới hoặc bổ sung. Giữ cấu hình và bộ nhớ cũ."
if (!$PSCmdlet.ShouldProcess($target, 'Install FrameWork + AI')) { return }
if ($install) { & $importer @arguments -Confirm:$false }
Install-FrameworkAIPlan -Root $target -Framework $framework -Plan $plan
Write-Output 'Đã cài FrameWork và AI. Mở Unity và phiên Codex mới tại gốc project game.'
