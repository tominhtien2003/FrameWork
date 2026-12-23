#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Position=0)][string[]]$Task = @(),
    [string[]]$Paths = @(),
    [string]$ProposedType,
    [string[]]$Intent = @(),
    [hashtable]$IntentByTask = @{},
    [ValidateSet('Summary','Compact','Full')][string]$Detail='Compact',
    [switch]$Json,
    [switch]$Map
)
$ErrorActionPreference = 'Stop'
$fw = (Resolve-Path "$PSScriptRoot/../..").Path
$project = (Resolve-Path "$fw/../..").Path
$knowledge = Join-Path $project '.ai/Framework/Knowledge'
if (!('FrameWork.Installer.FrameworkKnowledge' -as [type])) { Add-Type -Path "$PSScriptRoot/Editor/FrameworkKnowledge.cs" }
if (!('FrameWork.Installer.ProductionWorkflow' -as [type])) { Add-Type -Path "$PSScriptRoot/Editor/ProductionWorkflow.cs" }
[FrameWork.Installer.FrameworkKnowledge]::Build($fw,$knowledge)

# Build one read-only snapshot for the whole batch. Never emit bodies of game scripts or player data.
$game = @(Get-ChildItem -LiteralPath "$project/Assets" -File -Recurse | Where-Object {
    $_.Extension -in '.cs','.prefab','.asset','.unity','.asmdef' -and
    !$_.FullName.StartsWith($fw + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -and
    $_.FullName -notmatch '[/\\](ThirdParty|Plugins)[/\\]' -and !($_.Attributes -band [IO.FileAttributes]::ReparsePoint)
} | ForEach-Object {
    $symbols = @()
    if ($_.Extension -eq '.cs') {
        $symbols = @([regex]::Matches([IO.File]::ReadAllText($_.FullName),'\b[A-Za-z_]\w*\b').Value | Sort-Object -Unique)
    }
    [pscustomobject]@{test=$_.FullName -match '[/\\]Tests[/\\]|Tests?\.cs$'; name=$_.BaseName; path=[IO.Path]::GetRelativePath($project,$_.FullName).Replace('\','/'); symbols=$symbols}
} | Sort-Object path)
$examples = @(Select-String -LiteralPath "$PSScriptRoot/NativeExamples.cs.txt" -Pattern 'public void (\w+)\(')
$gameTests = @($game | Where-Object test)
$game = @($game | Where-Object { !$_.test })
$registry = @{}
foreach ($line in Get-Content -LiteralPath "$knowledge/INDEX.md") {
    if (!$line.StartsWith('- ')) { continue }
    $file,$words,$names = $line.Substring(2).Split('|')
    $file = $file.Trim()
    $card = Get-Content -LiteralPath "$knowledge/$file"
    $contracts = @{}
    $sources = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach ($row in $card) {
        if ($row -cmatch '^- (.+\.cs) #[0-9a-f]{12} (.+)$') {
            $sourcePath = $Matches[1]
            foreach ($symbol in $Matches[2].Split(' ')) {
                [void]$sources.TryAdd($symbol,$sourcePath)
            }
        }
        if ($row.StartsWith('- @')) {
            $type,$terms,$rule = $row.Substring(3).Split('|')
            $contracts[$type]=@{terms=$terms; rule=$rule}
        }
    }
    $apis = foreach ($type in $names.Trim().Split(',', [StringSplitOptions]::RemoveEmptyEntries)) {
        if (!$sources.ContainsKey($type)) { continue }
        $path = $sources[$type]
        $contract = $contracts[$type]
        [pscustomobject]@{type=$type; source=$path; terms=$contract.terms; constraint=$contract.rule}
    }
    $registry[$file]=[pscustomobject]@{module=$file.Substring(0,$file.Length-3); page=$file; guide=$(if ($card[3] -notlike "- *"){$card[3]}); api=@($apis);
        assets=@($card | Where-Object { $_ -match '^- .*\.(prefab|unity|asset)$' } | ForEach-Object {$_.Substring(2)});
        tests=@($card | Where-Object {$_ -match '^- (?:.*/)?Tests/.*\.cs$'} | ForEach-Object {$_.Substring(2)})}
}
if ($Map) {
    [ordered]@{framework=[IO.Path]::GetRelativePath($project,$fw); modules=@($registry.Values | Sort-Object module); game=@($game | ForEach-Object path);
        services=@($game | Where-Object name -Match '(Manager|Service|Controller)$' | ForEach-Object path)} | ConvertTo-Json -Depth 8
    return
}
if (!$Task.Count) {throw 'Supply a task or use -Map.'}
$impact = if ($Paths.Count) { & "$PSScriptRoot/Impact.ps1" -Paths $Paths }
$guards = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
foreach ($query in $Task) {
    # Agent-proposed public types are candidates, never evidence. Do not trust unavailable or ambiguous names.
    $requested = if ($IntentByTask.ContainsKey($query)) { $IntentByTask[$query] } else { $Intent }
    $pinned = @()
    $unknown = @()
    $resolved = @()
    foreach ($name in $requested) {
        $owners = @($registry.Values | Where-Object { $_.api.type -ccontains $name })
        if ($owners.Count -ne 1) { $unknown += $name; continue }
        $resolved += $name
        $pinned += $owners[0].page
    }
    $level = [FrameWork.Installer.ProductionWorkflow]::Select("$query $resolved",$Paths)
    $limit = if ($level -eq 'Quick') {1} else {4}
    $pages = @(($pinned + [FrameWork.Installer.FrameworkKnowledge]::Find($knowledge,"$query $ProposedType")) | Select-Object -Unique -First $limit)
    $suggestions = foreach ($page in $pages) {
        $entry = $registry[$page]
        $ranked = foreach ($a in $entry.api) {
            $score=[FrameWork.Installer.FrameworkKnowledge]::Match("$query $ProposedType","$($a.type),$($a.terms)")
            if ($a.type -cin $resolved) { $score = 100000 - [array]::IndexOf($resolved,$a.type) }
            if ($score -gt 0 -or $a.constraint) { [pscustomobject]@{score=$score; api=$a} }
        }
        $best = @($ranked | Sort-Object @{Expression='score';Descending=$true},@{Expression={$_.api.type}} | Select-Object -First 2)
        $choices = @(foreach ($item in $best) {
            if (!$item.score -and ($best[0].score -or $best.Count -gt 1)) {continue}
            $a=$item.api
            if (!$guards.ContainsKey($a.source)) {
                $guards[$a.source] = Get-Content -LiteralPath "$fw/$($a.source)" -First 1
            }
            $guard=$guards[$a.source]
            $example = $examples | Where-Object { $_.Matches[0].Groups[1].Value.Split('_') -ccontains $a.type } | Select-Object -First 1
            [ordered]@{example=$(if($example){"Tools/Installer/NativeExamples.cs.txt:$($example.LineNumber)"}); type=$a.type; source=$a.source; contract=$a.constraint; match=$(if ($a.type -cin $resolved){'agent'}elseif ($item.score){'intent'}else{'module'});
                requires=$(if($guard -match '^#if (.+)'){$Matches[1]}elseif($a.source -match '/Editor/'){'Editor'}else{''})}
        })
        $testPaths = foreach ($test in $gameTests) {
            if ($test.path.EndsWith('.cs') -and ($choices | Where-Object { $_.type -cin $test.symbols } | Select-Object -First 1)) { $test.path }
        }
        [pscustomobject]@{module=$entry.module; page=$page; api=$choices; guidance=$entry.guide;
            prefab=@($entry.assets | Select-Object -First 2); testCandidates=@((@($testPaths) + $entry.tests) | Where-Object { $_ } | Select-Object -Unique -First 3)}
    }
    $types = @($suggestions | ForEach-Object {$_.api} | ForEach-Object {$_.type})
    $reuse = @($game | Where-Object {
        $g=$_
        ($ProposedType -and $g.name -eq $ProposedType) -or
        [FrameWork.Installer.FrameworkKnowledge]::Match($query,$g.name) -gt 0 -or
        ($types | Where-Object {$_ -cin $g.symbols} | Select-Object -First 1)
    } | Select-Object -First 6 -ExpandProperty path)
    $conflict = $ProposedType -and (($game | Where-Object { $_.name -eq $ProposedType -or $_.symbols -ccontains $ProposedType }) -or
        ($registry.Values.api.type -ccontains $ProposedType))
    $decision = if ($conflict) {'CONFLICT'} elseif ($reuse.Count) {'REVIEW_GAME'} elseif ($pages.Count) {'REVIEW_FRAMEWORK'} else {'UNMAPPED'}
    $result = [pscustomobject]@{task=$query; level=$level; reuse=$decision; unresolved=$unknown; game=$reuse; modules=@($suggestions); impact=$impact;
        gate='WAIT'; next=$(if ($conflict){'Inspect existing type before adding code.'}elseif (!$pages.Count){'Search game and source. Do not assume support.'}else{'Check signatures and defines, run related tests, review failure paths.'})}
    $skills = [FrameWork.Installer.FrameworkKnowledge]::Skills($PSScriptRoot,$project,$query)
    $result | Add-Member NoteProperty skills $skills
    if ($Json) { $result | ConvertTo-Json -Compress -Depth 9 }
    else {
        "$level | $decision | WAIT"
        if ($Detail -eq 'Summary' -and $level -ne 'Production' -and !$unknown.Count -and $decision -eq 'REVIEW_FRAMEWORK') {
            foreach ($m in $suggestions) {
                $names = @(foreach ($api in $m.api) {
                    if ($api.requires) { "$($api.type) [$($api.requires)]" } else { $api.type }
                })
                (@($m.module) + $names) -join ' '
            }
            $impact
            continue
        }
        $skills
        if ($unknown.Count) { "Unresolved: $unknown. Inspect the installed sources." }
        $reuse
        $shown = [Collections.Generic.HashSet[string]]::new()
        foreach ($m in $suggestions) {
            if ($Detail -eq 'Compact' -and $level -ne 'Production') {
                $m.module
                foreach ($api in $m.api) {
                    $label = if ([IO.Path]::GetFileNameWithoutExtension($api.source) -cne $api.type) { $api.type }
                    @($label,$api.source,$api.requires,$api.contract).Where({$_}) -join ' '
                }
                if (!$m.api.Count) { $m.guidance }
                continue
            }
            ".ai/Framework/Knowledge/$($m.page)"
            foreach ($api in $m.api) { "  $($api.type) [$($api.match)] $($api.source) $($api.requires) $($api.contract) $($api.example)" }
            if (!$m.api.Count) { $m.guidance }
            foreach ($path in $m.prefab) { if ($shown.Add($path)) { $path } }
            foreach ($path in $m.testCandidates) {
                if ($shown.Add($path)) { $path; break }
            }
        }
        $impact
        if ($decision -ne 'REVIEW_FRAMEWORK') { $result.next }
    }
}
