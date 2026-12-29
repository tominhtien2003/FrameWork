$ErrorActionPreference = 'Stop'
$setup = Join-Path $PSScriptRoot 'Setup.ps1'
$name = '.ai-setup-test-' + [guid]::NewGuid().ToString('N')
$root = Join-Path $PSScriptRoot $name

function Get-SetupSnapshot([string]$dir, [switch]$All) {
    $entries = foreach ($file in Get-ChildItem -LiteralPath $dir -Force -Recurse) {
        $path = [IO.Path]::GetRelativePath($dir, $file.FullName).Replace('\','/')
        if (!$All -and $path -notmatch '^(\.ai/|\.agents/|\.codex/|AGENTS\.md$|\.editorconfig$|ProjectSettings/)') { continue }
        if ($file.PSIsContainer) { "$path/" }
        else { "$path $((Get-FileHash -LiteralPath $file.FullName).Hash)" }
    }
    ($entries | Sort-Object) -join "`n"
}

function Assert-SetupFiles([string]$dir) {
    $roles = foreach ($file in Get-ChildItem -LiteralPath "$dir/.codex/agents" -Filter '*.toml' -File) {
        $body = Get-Content -LiteralPath $file.FullName -Raw
        if ($body -notmatch '(?m)^\s*name\s*=\s*"([^"]+)"') { throw "Missing role in $file" }
        $Matches[1]
    }
    if ($roles.Count -ne 19 -or ($roles | Sort-Object -Unique).Count -ne 19) { throw "Unexpected roles: $roles" }
    foreach ($id in 'model3d_lead','model3d_modeler','model3d_surface','model3d_delivery') {
        if ($id -notin $roles) { throw "Missing model desk role $id" }
    }
    foreach ($memory in 'PROJECT','ARCHITECTURE','CONVENTIONS','DECISIONS','PROGRESS','TASKS','BUGS','LESSONS') {
        if (!(Test-Path -LiteralPath "$dir/.ai/$memory.md" -PathType Leaf)) { throw "Missing $memory.md" }
    }
    foreach ($path in '.ai/Framework/Knowledge/INDEX.md','.editorconfig','AGENTS.md') {
        if (!(Get-Item -LiteralPath "$dir/$path" -Force).Length) { throw "Empty $path" }
    }
    if (@(Get-ChildItem -LiteralPath "$dir/.ai/Framework/CodingRules" -Filter '*.md' -File).Count -ne 12) {
        throw 'Expected 12 coding rules'
    }
    $guide = Get-Content -LiteralPath "$dir/AGENTS.md" -Raw
    if (!$guide.Contains('Quick') -or [regex]::Matches($guide, 'FRAMEWORK_AGENTS_START').Count -ne 1) {
        throw 'Missing or duplicate agent routing'
    }
    if ([regex]::Matches($guide, 'FRAMEWORK_MODEL3D_START').Count -ne 1 -or
        [regex]::Matches($guide, 'FRAMEWORK_MODEL3D_END').Count -ne 1 -or
        !$guide.Contains('model3d_lead')) { throw 'Missing or duplicate model desk routing' }
    foreach ($source in Get-ChildItem -LiteralPath "$PSScriptRoot/.agents/skills/lam-viec-3d-framework" -File -Recurse) {
        $key = [IO.Path]::GetRelativePath($PSScriptRoot,$source.FullName)
        if ([IO.File]::ReadAllText((Join-Path $dir $key)) -cne [IO.File]::ReadAllText($source.FullName)) {
            throw "Model desk skill mismatch: $key"
        }
    }
}

New-Item -ItemType Directory -Path $root | Out-Null
try {
    foreach ($fixture in 'Fresh','Existing','InvalidMarker','InvalidConfig') {
        $dir = Join-Path $root $fixture
        New-Item -ItemType Directory -Path "$dir/Assets","$dir/Packages","$dir/ProjectSettings" -Force | Out-Null
        '{"dependencies":{}}' | Set-Content "$dir/Packages/manifest.json"
        'm_EditorVersion: 6000.3.29f1' | Set-Content "$dir/ProjectSettings/ProjectVersion.txt"
        if ($fixture -in 'InvalidMarker','InvalidConfig') {
            if ($fixture -eq 'InvalidMarker') {
                '<!-- FRAMEWORK_AGENTS_START -->' | Set-Content "$dir/AGENTS.md"
            } else {
                '{"version":99}' | Set-Content "$dir/ProjectSettings/FrameWorkCoding.json"
            }
            $before = Get-SetupSnapshot $dir -All
            $rejected = $false
            try { & $setup -ProjectPath $dir -Confirm:$false }
            catch { $rejected = $true }
            if ((Get-SetupSnapshot $dir -All) -cne $before) { throw "Setup wrote files before rejecting $fixture" }
            if (!$rejected) { throw "Setup accepted $fixture" }
            continue
        }
        $originals = @{}
        if ($fixture -eq 'Existing') {
            New-Item -ItemType Directory -Path "$dir/.ai/Framework/CodingRules","$dir/.codex/agents" -Force | Out-Null
            'Keep project instructions' | Set-Content "$dir/AGENTS.md"
            "root = true`n[*]`nindent_size = 3" | Set-Content "$dir/.editorconfig"
            New-Item -ItemType Directory "$dir/.agents/skills/unity-game-uiux/references" -Force | Out-Null
            $originals = @{
                '.agents/skills/unity-game-uiux/references/review.md' = 'Keep custom review'
                '.codex/config.toml' = 'model_reasoning_effort = "medium"'
                'ProjectSettings/FrameWorkCoding.json' = '{"version":1,"reuse":true,"custom":"Keep custom standard 241"}'
                '.ai/Framework/CodingRules/PERFORMANCE.md' = 'Preserve project performance rules'
                '.ai/PROJECT.md' = 'Keep project memory'
                '.codex/agents/qa-engineer.toml' = "name = `"qa_engineer`"`ndescription = `"Custom QA`"`ndeveloper_instructions = `"Keep QA`""
                '.codex/agents/my-builder.toml' = "name = `"build_engineer`"`ndescription = `"Custom build`"`ndeveloper_instructions = `"Keep build`""
            }
            foreach ($path in $originals.Keys) { Set-Content -LiteralPath "$dir/$path" -Value $originals[$path] -NoNewline }
        }
        $before = Get-SetupSnapshot $dir -All
        & $setup -ProjectPath $dir -WhatIf -Confirm:$false
        if ((Get-SetupSnapshot $dir -All) -cne $before) { throw "Preview modified $fixture" }
        & $setup -ProjectPath $dir -Confirm:$false
        Assert-SetupFiles $dir
        foreach ($source in Get-ChildItem "$PSScriptRoot/Skills/unity-game-uiux" -Recurse -File) {
            $relative = [IO.Path]::GetRelativePath("$PSScriptRoot/Skills", $source.FullName).Replace('\','/')
            $key = ".agents/skills/$relative"
            if (!$originals.ContainsKey($key) -and [IO.File]::ReadAllText("$dir/$key") -cne [IO.File]::ReadAllText($source.FullName)) {
                throw "Skill mismatch $key"
            }
        }
        if ($fixture -eq 'Existing' -and !(Get-Content "$dir/.ai/Framework/CodingRules/CODING_STANDARDS.md" -Raw).Contains('Keep custom standard 241')) {
            throw 'Generated coding standards omitted project custom text'
        }
        foreach ($path in $originals.Keys) {
            if ((Get-Content -LiteralPath "$dir/$path" -Raw) -cne $originals[$path]) { throw "Modified $path" }
        }
        if ($fixture -eq 'Existing' -and !(Get-Content "$dir/AGENTS.md" -Raw).Contains('Keep project instructions')) {
            throw 'Lost original instructions'
        }
        if ($fixture -eq 'Existing' -and !(Get-Content "$dir/.editorconfig" -Raw).Contains('indent_size = 3')) {
            throw 'Lost existing editor configuration'
        }
        $installed = Get-SetupSnapshot $dir
        & $setup -ProjectPath $dir -Confirm:$false
        Assert-SetupFiles $dir
        if ((Get-SetupSnapshot $dir) -cne $installed) { throw "Repeated setup changed $fixture AI files" }
    }
    Write-Output 'AI setup regression passed'
}
finally {
    if ((Resolve-Path -LiteralPath $root).Path -eq (Join-Path $PSScriptRoot $name) -and
        !(Get-Item -LiteralPath $root -Force).LinkType) {
        Remove-Item -LiteralPath $root -Recurse -Force
    }
}
