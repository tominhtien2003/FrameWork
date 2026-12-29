# Delivery and local measurement

Choose a new scratch revision; never open the only copy of a user file with auto-execution enabled. For a .blend review, run the following in PowerShell (substitute installation and input). Append mesh names after "--" if the scene also contains proxy/high-poly/other objects. The helper only reports JSON to stdout, does not save any file, and never contacts a service.

```powershell
# Use an explicitly authorized install, not a hardcoded engine version.
$blender = $env:BLENDER_EXE
if (!$blender) { $blender = (Get-Command blender -ErrorAction SilentlyContinue).Source }
if (!$blender) {
    $roots = @("$env:LOCALAPPDATA/Programs/Blender Foundation", "$env:ProgramFiles/Blender Foundation")
    $candidates = @(foreach ($dir in $roots) {
        if (Test-Path -LiteralPath $dir) {
            Get-ChildItem -LiteralPath $dir -Directory |
                ForEach-Object { Join-Path $_.FullName 'blender.exe' } |
                Where-Object { Test-Path -LiteralPath $_ -PathType Leaf }
        }
    })
    if ($candidates.Count -ne 1) { throw 'Set BLENDER_EXE to the authorized local Blender executable.' }
    $blender = $candidates[0]
}
& $blender --version # verify actual version before selecting operators
$qa = Join-Path $PWD ".agents/skills/lam-viec-3d-framework/scripts/measure_model.py" # từ gốc project
& $blender -b --factory-startup --disable-autoexec 'D:\3D_Work\draft.blend' --python-exit-code 7 --python $qa -- --objects Hull Handle
# Final exchange file: imports into a fresh scene (in memory), checks the actual bytes delivered.
& $blender -b --factory-startup --disable-autoexec --python-exit-code 7 --python $qa -- --import-file 'D:\3D_Work\export\prop.fbx'
```

Use actual authorized paths and CODEX_HOME when configured. Current setup machine uses Blender 5.2.6 LTS; on other machines confirm version and operator capabilities. A successful report is **measurement, not art approval**. Compare dimensions, triangle count, material assignment/UV availability and expected exclusions against brief + source. Importers may rename objects or split material-bound meshes; compare semantic groups, not blind identical counts. Check normals/degeneracy, UV overlap and texture availability separately. Inspect a material view, clay/wire view, front, side and 3/4; compare old vs new revision at matched scale. If skinned, test bind pose, named clips/morphs separately; record what was not verified. No overwrite of .blend/.fbx; never auto-import into a live Unity project.
