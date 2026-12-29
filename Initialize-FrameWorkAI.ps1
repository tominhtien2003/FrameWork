# These functions run under Setup.ps1. Only append to the guide and agent registry.
function Get-FrameworkAIPath([string]$Root, [string]$Key) {
    $path = $Root
    foreach ($part in $Key.Split('/')) {
        if (!$part -or $part -in '.', '..' -or $part -match '[\\:]') { throw "Invalid path $Key" }
        if ([IO.File]::Exists($path)) { throw "Expected directory: $path" }
        $path = [IO.Path]::Combine($path,$part)
        $item = Get-Item -Force -LiteralPath $path -ErrorAction SilentlyContinue
        if ($item -and ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw "Linked AI path: $Key" }
    }
    return $path
}

function New-FrameworkAIPlan([string]$Root,[string]$Tools) {
    if (!('FrameWork.Installer.Hub+CodingConfig' -as [type])) {
        $files = 'AgentCatalog','CodingConfig','CodingDocuments','CodingPresets','CodingStandards','EditorRules','FrameworkKnowledge' |
            ForEach-Object { "$Tools/Editor/$_.cs" }
        Add-Type -LiteralPath $files
    }
    $plan = [ordered]@{}
    function Add-FrameworkText([string]$Key,[string]$Text,[switch]$Append) {
        $path = Get-FrameworkAIPath $Root $Key
        if ([IO.Directory]::Exists($path)) { throw "Expected file: $Key" }
        $before = $null
        if ([IO.File]::Exists($path)) {
            if (!$Append) { return }
            $before = [IO.File]::ReadAllBytes($path)
            # Retain the original bytes (including a UTF-8 BOM and trailing whitespace).
            $utf8 = [Text.UTF8Encoding]::new($false,$true)
            $oldText = $utf8.GetString($before)
            if ($oldText.Contains([char]0)) { throw "Expected UTF-8: $Key" }
            $separator = if (!$oldText -or $oldText.EndsWith("`n")) { '' } else { "`n" }
            $Text = $oldText + $separator + $Text
        }
        $plan[$Key] = @{ Before=$before; Text=$Text }
    }

    $configKey = 'ProjectSettings/FrameWorkCoding.json'
    $config = [FrameWork.Installer.Hub+CodingConfig]::new()
    $configFile = Get-FrameworkAIPath $Root $configKey
    if ([IO.File]::Exists($configFile)) {
        $data = [IO.File]::ReadAllText($configFile) | ConvertFrom-Json -AsHashtable
        if ($data.version -ne 1) { throw 'Unsupported FrameWorkCoding.json. Original preserved.' }
        foreach ($field in $config.GetType().GetFields()) {
            if ($data.Contains($field.Name)) { $config.($field.Name) = $data[$field.Name] }
        }
    }
    $config.Validate()
    Add-FrameworkText $configKey ($config | ConvertTo-Json)
    Add-FrameworkText '.editorconfig' ([FrameWork.Installer.Hub]::MergeEditorConfig('', $config))
    foreach ($rule in [FrameWork.Installer.Hub]::Rules($config).GetEnumerator()) {
        Add-FrameworkText ('.ai/Framework/' + $rule.Key) $rule.Value
    }
    $unity = [IO.File]::ReadAllLines("$Root/ProjectSettings/ProjectVersion.txt")[0]
    foreach ($key in 'PROJECT','ARCHITECTURE','CONVENTIONS','DECISIONS','PROGRESS','TASKS','BUGS','LESSONS') {
        $body = switch ($key) {
            PROJECT { "Unity project $([IO.Path]::GetFileName($Root))`n$unity`nMục tiêu game: TBD" }
            CONVENTIONS { 'Đọc AGENTS.md và quy tắc liên quan trong .ai/Framework/CodingRules/.' }
            ARCHITECTURE { 'FrameWork dùng chung. Tra module trong .ai/Framework/Knowledge/. Kiến trúc game: TBD' }
            default { 'TBD' }
        }
        Add-FrameworkText ".ai/$key.md" "# $key`n`n$body`n"
    }

    # Ship only the skill, never the source game's UI notes.
    $skill = 'unity-game-uiux'
    $files = 'SKILL.md','agents/openai.yaml','references/visual-design.md',
        'references/mobile-layout.md','references/game-feel.md','references/performance.md','references/review.md'
    foreach ($file in $files) {
        $text = [IO.File]::ReadAllText("$PSScriptRoot/Skills/$skill/$file")
        Add-FrameworkText ".agents/skills/$skill/$file" $text
    }

    $registry = 'ProjectSettings/FrameWorkAgents.txt'
    $index = Get-FrameworkAIPath $Root $registry
    $known = @{}
    if ([IO.File]::Exists($index)) {
        foreach ($row in [IO.File]::ReadAllLines($index)) {
            if (!$row.Trim()) { continue }
            if ($row.Trim() -cnotmatch '^([a-z_]+) [0-9A-F]{64}$' -or $known.ContainsKey($Matches[1])) {
                throw 'Invalid FrameWorkAgents.txt. Original preserved.'
            }
            $known[$Matches[1]] = $true
        }
    }
    $roles = @{}
    $folder = Get-FrameworkAIPath $Root '.codex/agents'
    if ([IO.Directory]::Exists($folder)) {
        foreach ($file in Get-ChildItem -LiteralPath $folder -Filter '*.toml' -File -Force) {
            $path = Get-FrameworkAIPath $Root ".codex/agents/$($file.Name)"
            if ([IO.File]::ReadAllText($path) -match '(?m)^\s*["'']?name["'']?\s*=\s*["'']([^"'']+)["'']') {
                $roles[$Matches[1]] = $file.Name
            }
        }
    }
    $rows = @()
    foreach ($id in [FrameWork.Installer.Hub]::AgentNames) {
        $name = [FrameWork.Installer.Hub]::AgentFile($id)
        $path = Get-FrameworkAIPath $Root ".codex/agents/$name"
        if ($roles.ContainsKey($id) -or [IO.File]::Exists($path)) {
            if ($roles[$id] -ne $name) { Write-Warning "Preserved local role or filename: $id" }
            continue
        }
        $text = [IO.File]::ReadAllText("$Tools/Agents/$name.txt").Replace("`r`n","`n")
        if (!$text.StartsWith('name = "' + $id + '"')) { throw "Invalid template: $name" }
        Add-FrameworkText ".codex/agents/$name" $text
        if (!$known.ContainsKey($id)) {
            $sha = [Security.Cryptography.SHA256]::Create()
            try { $hash = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($text))).Replace('-','') }
            finally { $sha.Dispose() }
            $rows += "$id $hash"
        }
    }
    if ($rows.Count) { Add-FrameworkText $registry (($rows -join "`n") + "`n") -Append }
    # Portable model desk; separate from the managed 15-role registry (IDs include digits).
    # Canonical sources live alongside this installer at the framework root.
    foreach ($id in 'model3d_lead','model3d_modeler','model3d_surface','model3d_delivery') {
        $name = "$id.toml"
        $key = ".codex/agents/$name"
        $path = Get-FrameworkAIPath $Root $key
        $text = [IO.File]::ReadAllText((Get-FrameworkAIPath $PSScriptRoot $key))
        if (!$text.StartsWith('name = "' + $id + '"')) { throw "Invalid template: $name" }
        if ($roles.ContainsKey($id)) {
            Write-Verbose "Preserved local model desk role: $id"
            continue
        }
        if ([IO.File]::Exists($path)) { throw "Conflicting model desk role path: $key" }
        Add-FrameworkText $key $text
    }
    foreach ($file in 'SKILL.md','references/routes.md','references/delivery.md','references/sources.md',
        'references/LICENSE-arjun988.txt','references/LICENSE-EL4CTEO.txt','references/lead-rule.md',
        'references/project-routing.md','scripts/measure_model.py') {
        $key = ".agents/skills/lam-viec-3d-framework/$file"
        Add-FrameworkText $key ([IO.File]::ReadAllText((Get-FrameworkAIPath $PSScriptRoot $key)))
    }

    $guide = Get-FrameworkAIPath $Root 'AGENTS.md'
    $old = if ([IO.File]::Exists($guide)) { [IO.File]::ReadAllText($guide) } else { '' }
    $blocks = @()
    $ranges = @()
    foreach ($tag in 'FRAMEWORK_AGENTS','FRAMEWORK_RULES','FRAMEWORK_MEMORY','FRAMEWORK_NATIVE','FRAMEWORK_MODEL3D') {
        $start = "<!-- $($tag)_START -->"
        $end = "<!-- $($tag)_END -->"
        if ($old.Contains($start) -or $old.Contains($end)) {
            if ($old.IndexOf($start) -lt 0 -or $old.IndexOf($end) -lt $old.IndexOf($start) -or
                $old.LastIndexOf($start) -ne $old.IndexOf($start) -or $old.LastIndexOf($end) -ne $old.IndexOf($end)) {
                throw "Invalid $tag markers. AGENTS.md preserved."
            }
            $a = $old.IndexOf($start)
            $b = $old.IndexOf($end)
            foreach ($range in $ranges) {
                if ($a -lt $range.End -and $b -gt $range.Start) { throw 'Overlapping AGENTS.md markers.' }
            }
            $ranges += @{ Start=$a; End=$b }
            continue
        }
        $body = switch ($tag) {
            FRAMEWORK_AGENTS { "## Điều phối agent game`n`n" + [IO.File]::ReadAllText("$Tools/Agents/Delegation.txt").TrimEnd() }
            FRAMEWORK_MODEL3D { [IO.File]::ReadAllText((Get-FrameworkAIPath $PSScriptRoot '.agents/skills/lam-viec-3d-framework/references/lead-rule.md')).TrimEnd() }
            FRAMEWORK_NATIVE { [IO.File]::ReadAllText("$Tools/Agents/Native.txt").TrimEnd() }
            FRAMEWORK_RULES { 'Ưu tiên quy tắc riêng của game. Đọc .ai/Framework/CodingRules/CODING_STANDARDS.md và chỉ mở quy tắc liên quan. Tôn trọng ProjectSettings/FrameWorkCoding.json.' }
            FRAMEWORK_MEMORY { 'Đầu phiên đọc .ai/PROJECT.md và mục mới nhất trong .ai/PROGRESS.md. Đọc TASKS.md khi tiếp tục việc cũ. Tìm một nơi gọi tương tự, kiểm tra API thật. Rà diff, chạy test sát thay đổi trước, mở rộng theo rủi ro. Chỉ đọc đoạn log có nguyên nhân. Cập nhật tiến độ và file bộ nhớ liên quan sau việc có ý nghĩa. Chỉ lưu thông tin đã xác minh, không chép source, log hoặc bí mật.' }
        }
        if ($tag -eq 'FRAMEWORK_MEMORY' -and $old.Contains('<!-- FRAMEWORK_AGENTS_START -->') -and !$old.Contains('Quick')) {
            $body += "`nLead tự chọn Quick cho việc nhỏ, Standard cho tính năng, Production cho lưu dữ liệu, thưởng và phát hành. Dùng Workflow.ps1 để tổng hợp bằng chứng. Tra Knowledge.ps1 theo nhiệm vụ, chỉ đọc phần cần thiết."
        }
        $blocks += "$start`n$body`n$end"
    }
    if ($blocks.Count) {
        $nl = if ($old.Contains("`r`n")) { "`r`n" } else { "`n" }
        $extra = (($blocks -join "`n`n") + "`n").Replace("`r`n","`n").Replace("`n",$nl)
        Add-FrameworkText 'AGENTS.md' $extra -Append
    }
    Add-FrameworkText 'GEMINI.md' "Đọc AGENTS.md ở gốc game và làm theo hướng dẫn FrameWork. Dùng .ai/Framework/Knowledge/INDEX.md nếu không có PowerShell 7.`n"
    return $plan
}

function Install-FrameworkAIPlan([string]$Root,[string]$Framework,$Plan) {
    $knowledge = Get-FrameworkAIPath $Root '.ai/Framework/Knowledge'
    $stage = Join-Path $Root ('.ai-stage-' + [guid]::NewGuid().ToString('N'))
    $done = [Collections.Generic.Stack[string]]::new()
    [IO.Directory]::CreateDirectory($stage) | Out-Null
    try {
        [FrameWork.Installer.FrameworkKnowledge]::Build($Framework, "$stage/Knowledge")
        foreach ($page in Get-ChildItem -LiteralPath "$stage/Knowledge" -Filter '*.md' -File) {
            $key = ".ai/Framework/Knowledge/$($page.Name)"
            $path = Get-FrameworkAIPath $Root $key
            $before = $null
            $text = [IO.File]::ReadAllText($page.FullName)
            if ([IO.File]::Exists($path)) {
                $before = [IO.File]::ReadAllBytes($path)
                $current = [Text.Encoding]::UTF8.GetString($before).Replace("`r`n","`n")
                if ($current -ceq $text) { continue }
                if (![FrameWork.Installer.FrameworkKnowledge]::Owned($current)) {
                    Write-Warning "Preserved edited page: $key"
                    continue
                }
            }
            $Plan[$key] = @{Before=$before; Text=$text}
        }
        foreach ($key in $Plan.Keys) {
            $path = Get-FrameworkAIPath $Root $key
            $entry = $Plan[$key]
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
            $temp = Join-Path $stage ([guid]::NewGuid().ToString('N'))
            [IO.File]::WriteAllText($temp,$entry.Text)
            if ($null -eq $entry.Before) { [IO.File]::Move($temp,$path) }
            else {
                if (![Linq.Enumerable]::SequenceEqual([IO.File]::ReadAllBytes($path), $entry.Before)) { throw "Changed during install: $key" }
                $backup = "$stage/$([IO.Path]::GetFileName($path)).bak"
                [IO.File]::Replace($temp,$path,$backup)
            }
            $done.Push($key)
        }
        Write-Output "AI: $($done.Count) file. Knowledge: $knowledge"
    }
    catch {
        while ($done.Count) {
            $key = $done.Pop()
            $path = Get-FrameworkAIPath $Root $key
            if (![IO.File]::Exists($path) -or ![Linq.Enumerable]::SequenceEqual([IO.File]::ReadAllBytes($path),[Text.Encoding]::UTF8.GetBytes($Plan[$key].Text))) { continue }
            if ($null -eq $Plan[$key].Before) { [IO.File]::Delete($path) }
            else { [IO.File]::WriteAllBytes($path,$Plan[$key].Before) }
        }
        throw
    }
    finally {
        if ((Resolve-Path -LiteralPath $stage).Path -eq $stage -and !(Get-Item -LiteralPath $stage).LinkType) {
            Remove-Item -LiteralPath $stage -Recurse -Force
        }
    }
}
