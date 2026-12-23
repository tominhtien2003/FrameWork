#requires -Version 7
# Isolated fixture. Never use the project's game scripts or Library as scratch space.
$ErrorActionPreference='Stop'
$installer=Split-Path $PSScriptRoot
$temp=Join-Path ([IO.Path]::GetTempPath()) ('context-fixture-'+[guid]::NewGuid().ToString('N'))
$tools="$temp/Assets/FrameWork/Tools/Installer"
$cs="$temp/Assets/Probe.cs"
$log="$temp/probe.log"
$count=0
function Assert-Context([bool]$condition,[string]$reason){
    if(!$condition){throw $reason}
    $script:count++
}
function Read-Probe {
    @(& "$tools/Context.ps1" -Source Assets/Probe.cs -Member Rent @args) -join [Environment]::NewLine
}
try {
    [void][IO.Directory]::CreateDirectory($tools)
    Copy-Item "$installer/Context.ps1" $tools
    $code=@'
public partial class Example {
    int value = 1;
    public int Rent() => Rent(value);
    public int Rent(int x) { /* } */ return x + 2; }
    public int Other() => 17;
    void OnDisable() {}
}
'@
    [IO.File]::WriteAllText($cs,$code)
    $cold=Read-Probe
    Assert-Context ($cold.Contains('Rent()') -and $cold.Contains('Rent(int x)') -and !$cold.Contains('Other()')) 'Overloads or filtering'
    Assert-Context ($cold.Contains('OnDisable:') -and $cold.Contains('value:') -and $cold.Contains('Partial type')) 'Related lifecycle'
    $sha=[regex]::Match($cold,'SHA256 ([0-9A-F]{64})').Groups[1].Value
    Assert-Context ($sha.Length -eq 64 -and (Read-Probe -ExpectedHash $sha) -ceq $cold) 'Handoff'
    Assert-Context ((Read-Probe -NoCache) -ceq $cold) 'Bypass'
    Assert-Context ((Read-Probe -Full) -ceq $code) 'Full'
    $cache=Get-ChildItem "$temp/Library/FrameWorkContext" -File
    Assert-Context (@($cache).Count -eq 1) 'Missing index'
    Assert-Context (((Read-Probe -Verbose 4>&1) -join '|') -match 'cache hit') 'Warm cache'
    [IO.File]::WriteAllText($cache.FullName,'{broken')
    Assert-Context ((Read-Probe) -ceq $cold) 'Corrupt cache'
    Assert-Context (((Read-Probe -Verbose 4>&1) -join '|') -match 'cache hit') 'Cache repair'
    $date=[IO.File]::GetLastWriteTimeUtc($cs)
    [IO.File]::WriteAllText($cs,$code.Replace('x + 2','x + 9'))
    [IO.File]::SetLastWriteTimeUtc($cs,$date)
    $failed=$false
    try { Read-Probe -ExpectedHash $sha } catch { $failed=$_.Exception.Message.StartsWith('WAIT:') }
    Assert-Context $failed 'Stale handoff'
    Assert-Context ((Read-Probe).Contains('x + 9')) 'Same size and time'
    [IO.File]::WriteAllText($cs,"#if EXAMPLE"+[Environment]::NewLine+$code+[Environment]::NewLine+'#endif')
    Assert-Context ((Read-Probe).Contains('#if EXAMPLE')) 'Conditional compilation'
    [IO.File]::WriteAllText($cs,'class Broken {')
    Assert-Context ((Read-Probe).Contains('class Broken')) 'Parse fallback'
    $failed=$false
    try { & "$tools/Context.ps1" -Source '../Probe.cs' } catch { $failed=$true }
    Assert-Context $failed 'Traversal'
    $raw=@('build','warning CS1','warning CS1','error CS2','FAILED')
    $raw|Set-Content $log
    $summary=(& "$installer/Report.ps1" $log) -join '|'
    Assert-Context ($summary.Contains('x2 warning CS1') -and $summary.Contains('error CS2') -and $summary.Contains('FAILED')) 'Log'
    Assert-Context (!(Compare-Object $raw (& "$installer/Report.ps1" $log -Full))) 'Raw log'
    "Context PASS ($count)"
} finally {
    if((Split-Path $temp) -eq [IO.Path]::GetTempPath().TrimEnd('\','/') -and (Split-Path $temp -Leaf) -match '^context-fixture-[a-f0-9]{32}$' -and (Test-Path $temp) -and !(Get-Item $temp).LinkType){
        Remove-Item -LiteralPath $temp -Recurse -Force
    }
}
