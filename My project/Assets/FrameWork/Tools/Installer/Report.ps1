#requires -Version 7.0
# Summarize a saved build/test log or patch without rewriting the evidence.
param([Parameter(Mandatory)][string]$LogPath,[switch]$Full)
$ErrorActionPreference='Stop'
$file=Get-Item -LiteralPath $LogPath
if ($Full) { Get-Content -LiteralPath $file.FullName; return }
$freq=[ordered]@{}
$line=0
foreach ($raw in [IO.File]::ReadLines($file.FullName)) {
    $line++
    if ($raw -notmatch '^(diff --git |@@ )|\b(error\w*|fatal|fail(?:ure|ed)?|assertion|warning\w*|\w*exception|aborting|passed|skipped|wait)\b') { continue }
    $key=$raw.Trim()
    if (!$freq.Contains($key)) { $freq[$key]=[pscustomobject]@{first=$line;count=0} }
    $freq[$key].count++
}
"Summary only | $line lines | $($file.FullName)"
foreach($key in $freq.Keys) { "L$($freq[$key].first) x$($freq[$key].count) $key" }
if (!$freq.Count) { 'No recognized markers. Inspect original.' }
