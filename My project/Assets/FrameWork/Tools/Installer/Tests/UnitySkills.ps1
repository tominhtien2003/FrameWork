#requires -Version 7.0
# Offline regression suite. The NUnit fixtures exercise Workflow only, never game code.
$ErrorActionPreference = 'Stop'
$installer = Split-Path $PSScriptRoot -Parent
if (!('FrameWork.Installer.FrameworkKnowledge' -as [type])) {
    Add-Type -Path "$installer/Editor/FrameworkKnowledge.cs"
}
$project = Join-Path ([IO.Path]::GetTempPath()) ("fw-skills-" + [guid]::NewGuid().ToString('N'))
$settings = Join-Path $project 'ProjectSettings'
$config = Join-Path $settings 'FrameWorkSkills.txt'
$count = 0
function Assert-Route([string]$query, [string]$include, [string]$exclude, [int]$limit = 3) {
    $lines = [FrameWork.Installer.FrameworkKnowledge]::Skills($installer,$project,$query)
    $ids = @($lines | ForEach-Object { ($_ -split ': ',2)[0] })
    if ($ids.Count -gt $limit -or ($ids | Group-Object | Where-Object Count -gt 1) -or
        ($include -and $include -cnotin $ids) -or ($exclude -and $exclude -cin $ids)) {
        throw "Route '$query' returned [$ids], expected +$include -$exclude, limit $limit"
    }
    $script:count++
}
function Assert-Gate([string]$expected, [string[]]$required, [string[]]$files) {
    $evidence = @{Acceptance='PASS: criteria defined'; Review='PASS: diff checked'}
    $report = & "$installer/Workflow.ps1" -Task 'implement gameplay' -Evidence $evidence -StartedUtc $start -RequiredTests $required -TestResults $files
    if ($report -cnotmatch "^Standard · $expected\b" -or $report -cnotmatch "- Test = $expected\b") {
        throw "Expected $expected for [$required] from [$files], got $report"
    }
    $script:count++
}
function New-TestReport([string]$name, [datetime]$time, [string]$result = 'Passed') {
    $path = Join-Path $project "$name.xml"
    $passed = [int]($result -eq 'Passed')
    $failed = [int]($result -eq 'Failed')
    Set-Content -LiteralPath $path -Value @"
<test-run result="$result" start-time="$($time.ToString('o'))" total="1" passed="$passed" failed="$failed">
  <test-case fullname="Fixture.$name" result="$result" />
</test-run>
"@
    return $path
}
try {
    [void][IO.Directory]::CreateDirectory($settings)
    $start = [datetime]::UtcNow.AddMinutes(-1)
    $ok = New-TestReport 'One' $start
    $more = New-TestReport 'Two' $start
    $old = New-TestReport 'Old' $start.AddMinutes(-1)
    $bad = New-TestReport 'Bad' $start 'Failed'
    Assert-Gate PASS @('Fixture.One','Fixture.Two') @($ok,$more)
    Assert-Gate WAIT @('Fixture.One','Fixture.Two') @($ok)
    Assert-Gate WAIT @('Fixture.Old') @($old)
    Assert-Gate WAIT @() @($ok)
    foreach ($round in 1..3) {
        $report = & "$installer/Workflow.ps1" -Task 'implement gameplay' -LoopRound $round -Evidence @{Test='FAIL: fixture'}
        $expected = if ($round -eq 3) { 'STOP' } else { "LoopRound $($round+1)" }
        if ($report[-1] -notmatch $expected) { throw "Unexpected loop action $report" }
        $count++
    }
    Assert-Gate FAIL @('Fixture.Missing') @($bad,$old)

    Assert-Route 'xyzxyzxyz' -limit 0
    Assert-Route 'enemy bị kẹt' 'unity-navmesh'
    Assert-Route 'enemy bi ket' 'unity-navmesh'
    Assert-Route 'APK quá nặng' 'unity-build-size'
    Assert-Route 'Đổi tên field' 'unity-csharp-scripting'
    Assert-Route 'Rigidbody' 'unity-physics'
    Assert-Route 'Animator' 'unity-animation'
    Assert-Route 'ScriptableObject' 'unity-scriptableobjects'
    Assert-Route 'Build Android bị lỗi' 'unity-build-pipeline'
    Assert-Route 'NPC mất mục tiêu' 'game-ai'
    Assert-Route 'đánh quái chưa đã tay' 'game-feel'
    Assert-Route 'nhân vật di chuyển bị giật' 'physics-tuning'
    Assert-Route 'thiết kế màn' 'level-design'
    Assert-Route 'nhạc nền' 'audio-design'
    Assert-Route 'tạo map ngẫu nhiên' 'procedural-gen'
    Assert-Route 'outline' 'shader-programming'
    Assert-Route 'mất dữ liệu' 'save-systems'
    Assert-Route 'safe area' 'game-ui-ux'
    Assert-Route 'APK quá nặng, enemy bị kẹt, Rigidbody, Animator, Shader, NavMesh, IL2CPP, raycast'
    Assert-Route 'Input System PlayerInput' -exclude 'unity-input-system'
    Assert-Route 'Tilemap' -exclude 'unity-tilemap-2d'
    Set-Content -LiteralPath $config -Value @('+unity-input-system','-unity-navmesh','+unity-tilemap-2d')
    Assert-Route 'Tilemap' 'unity-tilemap-2d'
    Assert-Route 'Input System PlayerInput' 'unity-input-system'
    Assert-Route 'enemy bị kẹt' -exclude 'unity-navmesh'
    Set-Content -LiteralPath $config -Value '-unity-input-system'
    Assert-Route 'Input System PlayerInput' -exclude 'unity-input-system'
    Assert-Route 'enemy bị kẹt' 'unity-navmesh'
    "UnitySkills PASS ($count assertions)"
} finally {
    foreach ($file in @($config,"$project/One.xml","$project/Two.xml","$project/Old.xml","$project/Bad.xml")) {
        [IO.File]::Delete($file)
    }
    if ([IO.Directory]::Exists($settings)) { [IO.Directory]::Delete($settings) }
    if ([IO.Directory]::Exists($project)) { [IO.Directory]::Delete($project) }
}
