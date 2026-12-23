#requires -Version 7.0
# Read selected C# declarations from the current checkout. The cache contains offsets, not source.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Source,
    [string]$Member,
    [switch]$Full,
    [switch]$NoCache,
    [string]$ExpectedHash
)
$ErrorActionPreference='Stop'
$fw=(Resolve-Path "$PSScriptRoot/../..").Path
$project=(Resolve-Path "$fw/../..").Path
$root=if ($Source -match '^(Assets|Packages)[\\/]') { $project } else { $fw }
if ($Source -notmatch '\.cs$' -or $Source -match '(^|[\\/])\.\.([\\/]|$)|:|^[\\/]') { throw 'Use a relative .cs path.' }
$file=$root
foreach($part in ($Source -split '[\\/]')) {
    $file=Join-Path $file $part
    if ((Get-Item -LiteralPath $file -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked source.' }
}
$relative=[IO.Path]::GetRelativePath($project,$file).Replace('\','/')
if ($relative -notmatch '^(Assets|Packages)/') { throw 'Source outside project code.' }
$text=[IO.File]::ReadAllText($file)
function Get-ContextDigest([string]$Value) {
    $sha=[Security.Cryptography.SHA256]::Create()
    try { [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Value))).Replace('-','') }
    finally { $sha.Dispose() }
}
$hash=Get-ContextDigest $text
if ($ExpectedHash -and $ExpectedHash -ine $hash) { throw 'WAIT: source changed. Discard shared findings and re-read.' }
if ($Full -or !$Member) { $text; return }
if ($Member -notmatch '^[a-zA-Z_]\w*$') { throw 'Supply one member name, without parentheses.' }
function Get-ContextIndex {
    $tree=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text)
    if ($tree.GetDiagnostics().Where({$_.Severity -eq 'Error'},'First').Count) { throw 'Syntax error' }
    $nodes=@($tree.GetRoot().DescendantNodes() | Where-Object {
        $_ -is [Microsoft.CodeAnalysis.CSharp.Syntax.MemberDeclarationSyntax] -and
        $_.Parent -is [Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax]
    })
    foreach($node in $nodes) {
        $field=$node -is [Microsoft.CodeAnalysis.CSharp.Syntax.BaseFieldDeclarationSyntax]
        $names=if($field) { $node.Declaration.Variables | ForEach-Object { $_.Identifier.ValueText } }
               elseif ($node.Identifier) { $node.Identifier.ValueText }
        foreach($name in $names) {
            if(!$name){continue}
            $span=$node.GetLocation().GetLineSpan()
            [pscustomobject]@{name=$name;owner=$node.Parent.Identifier.ValueText;line=$span.StartLinePosition.Line+1;
                start=$node.Span.Start;length=$node.Span.Length;field=$field}
        }
    }
}
# No source is evaluated. Corrupt entries or an unavailable Library simply trigger a rebuild.
$cache=$null
$index=$null
if(!$NoCache){
    try {
        $folder=$project
        foreach($part in 'Library','FrameWorkContext') {
            $folder=Join-Path $folder $part
            if (Test-Path -LiteralPath $folder) {
                if ((Get-Item -LiteralPath $folder -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked cache' }
            } else { [void][IO.Directory]::CreateDirectory($folder) }
        }
        $version=(Get-FileHash -LiteralPath $PSCommandPath).Hash + $PSVersionTable.PSVersion.ToString()
        $candidate=Join-Path $folder ((Get-ContextDigest $relative)+'.json')
        if ((Test-Path -LiteralPath $candidate) -and ((Get-Item -LiteralPath $candidate -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Linked cache' }
        $cache=$candidate
        if (Test-Path -LiteralPath $cache) {
            $saved=[IO.File]::ReadAllText($cache) | ConvertFrom-Json
            if ($saved.key -ceq (Get-ContextDigest ($version+$hash+$saved.payload))) {
                $index=@($saved.payload | ConvertFrom-Json)
                Write-Verbose 'Context cache hit'
            }
        }
    } catch { Write-Verbose 'Cache unavailable or invalid. Rebuilding.'; $index=$null }
}
if (!$index) {
    try {
        Add-Type -AssemblyName Microsoft.CodeAnalysis.CSharp
        $index=@(Get-ContextIndex)
    } catch { Write-Verbose $_.Exception.Message; 'Full source: parser unavailable or syntax error.'; $text; return }
    if($cache) {
        $tmp=$cache+'.'+[guid]::NewGuid().ToString('N')
        try {
            $payload=ConvertTo-Json -InputObject $index -Compress
            $data=@{key=Get-ContextDigest ($version+$hash+$payload);payload=$payload} | ConvertTo-Json -Compress
            [IO.File]::WriteAllText($tmp,$data)
            [IO.File]::Move($tmp,$cache,$true)
        } catch { Write-Verbose 'Cache write skipped.' }
        finally { if([IO.File]::Exists($tmp)){ [IO.File]::Delete($tmp) } }
    }
}
$targets=@($index | Where-Object name -CEQ $Member)
if (!$targets.Count -or $text -match '(?m)^\s*#\s*(if|else|elif)\b') {
    'Full source: member missing or conditional code. Check active defines.'
    $text
    return
}
"$relative | SHA256 $hash"
$body=foreach($row in $targets) {
    $piece=$text.Substring($row.start,$row.length)
    "$($row.owner).$Member L$($row.line)"
    $piece
}
$body
$symbols=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach($token in [regex]::Matches(($body -join ' '),'\b\w+\b')){[void]$symbols.Add($token.Value)}
$related=foreach($r in $index) {
    if ($r.name -ceq $Member -or $r.owner -cnotin $targets.owner) {continue}
    if ($symbols.Contains($r.name) -or $r.name -cin 'Awake','OnEnable','OnDisable','OnDestroy','Dispose','Reset','OnSpawn','OnDespawn'){
        "$($r.name):$($r.line)"
    }
}
if ($related) { 'Related '+($related -join ' ') }
if($text -match '\bpartial\s+(class|struct|record)\b') { 'Partial type: inspect other declarations.' }
