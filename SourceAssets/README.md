# SourceAssets

Everything that is **not** imported by Unity directly lives here: Blender scripts, `.blend` sources, pipeline config.
Unity only sees the exported FBX files in `Assets/Game/Models/Generated/`.

```
SourceAssets/
  blender_common.ps1        shared helper (finds Blender)
  generate.ps1              run a generation script (default: environmental kit)
  smoke_test.ps1            run the pipeline smoke test
  blender_path.local.txt    OPTIONAL, git-ignored: one line = full path to blender.exe
  Blender/
    pipeline_config.json    export settings (axes, scale, folders) shared by every script
    catalog.json            generated list of all assets (id, tris, size, paths)
    lib/                    if_geo.py (pure geometry), if_pipeline.py (pipeline core), if_bpy.py (Blender adapter), kit_env.py (kit definitions)
    scripts/                smoke_test.py, env_kit.py (entry points run by Blender)
    tests/                  run_tests.py (plain Python), preview_sheet.py (matplotlib contact sheet, dev aid)
    blend/<Category>/       generated .blend sources (Git LFS)
```

Full documentation: `Docs/ASSET_PIPELINE.md` (how to run) and `Docs/ASSET_STANDARDS.md` (rules).

Quick start (PowerShell, project root):

```
powershell -File SourceAssets\smoke_test.ps1       # then Unity: Tools > Infinity Forge > Assets > Pipeline > 2 Validate smoke test result
powershell -File SourceAssets\generate.ps1         # whole environmental kit (needs the smoke test to have passed)
```

Or just use the Unity menu `Tools > Infinity Forge > Assets > Pipeline` (no PowerShell needed).
