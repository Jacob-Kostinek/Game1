# Asset Pipeline (V2.2)

Status: **implemented, never run in Blender or Unity by the developer assistant.** Pure-Python parts (geometry, budgets, sidecars, protection logic) were tested with a fake Blender adapter (`python SourceAssets/Blender/tests/run_tests.py`). Everything Blender-/Unity-specific is unverified until the director runs the checklist in `V2_2_ASSET_PIPELINE_TESTS.md`.

## How it works
```
SourceAssets/Blender/lib/kit_env.py  (asset definitions: pure Python geometry, deterministic)
        |  run inside Blender (background mode) by scripts/env_kit.py
        v
SourceAssets/Blender/blend/Env/<Name>.blend   +   Assets/Game/Models/Generated/Env/<Name>.fbx  +  <Name>.asset.json (sidecar)
        |  Unity imports the FBX (GeneratedAssetImporter enforces the import settings)
        v
Unity menu: materials (IF_Env_*), prefabs (BoxColliders + GeneratedAssetInfo), validation report
```
The geometry is written in plain Python in Unity axes, so it can be tested without Blender; a thin adapter (`lib/if_bpy.py`) is the only code that touches `bpy`.

## Blender path (never hard-coded)
Resolution order: parameter `-BlenderPath` -> environment variable `IF_BLENDER` -> Unity setting (`Tools > Infinity Forge > Assets > Pipeline > Set Blender path...`, stored in your Unity preferences) -> `SourceAssets\blender_path.local.txt` (git-ignored, one line) -> newest `C:\Program Files\Blender Foundation\Blender *\blender.exe`. Your install (Blender 5.3.1, `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`) is found automatically.

## Step 1: smoke test (mandatory first)
It builds one small asymmetric marker (1 m cube, a "nose" toward +Z, an "ear" toward +X), exports `.blend` + FBX + sidecar to `Assets/Game/Models/Generated/_Smoke/`, records Blender environment checks (`Logs/blender/smoke_blender.json`), and Unity then checks scale, orientation, handedness, winding, material slots and import settings.

- Unity (recommended): `Tools > Infinity Forge > Assets > Pipeline > 1 Run smoke test`.
- PowerShell alternative (project root): `powershell -ExecutionPolicy Bypass -File SourceAssets\smoke_test.ps1`, then Unity `... > 2 Validate smoke test result`.
- Pass: `Logs/blender/smoke_passed.json` is written (`passed: true`, Blender version). **Full generation is refused until it exists and matches the installed Blender version.** Fail: the Console says exactly what is wrong (e.g. "forward flipped: change axis_forward in pipeline_config.json").

## Step 2: generate the environmental kit
- Unity: `... > 3 Generate environmental kit`. It runs Blender, imports the FBX files, creates missing materials, builds missing prefabs, then validates everything.
- PowerShell: `powershell -ExecutionPolicy Bypass -File SourceAssets\generate.ps1` (add `-Assets Env_Crate_1p2m,Env_Pillar`, `-List`, `-DryRun`, `-Force`, `-ExportFromBlend`, `-BlenderPath <exe>`), then Unity `... > 4 Build missing prefabs + materials, then validate`.
- Output: `Logs/blender/env_kit_latest.json` (per asset status OK / WARN / ERROR / SKIPPED_MANUAL, tris, size, warnings) and a timestamped log, plus the full Blender console log `Logs/blender/blender_console_*.log`.

The kit (10 assets): `Env_Wall_Short_4m` (1.25 m, blocks), `Env_Wall_Tall_4m` (ruined, ~2.4 m), `Env_Wall_Section_4m`, `Env_Wall_Corner`, `Env_Wall_Doorway_4m` (2.0 x 2.4 m opening), `Env_Wall_Low_4m` (0.55 m, projectiles pass over), `Env_Pillar`, `Env_Crate_1p2m`, `Env_Rock_A`, `Env_Rock_B`. Weathered stone, wood, rock, subtle moss; shared flat materials.

## Safety rules the pipeline follows
- **Nothing is replaced before it is validated.** Assets are built and exported into `SourceAssets/_staging/<time>/`, checked (geometry, size vs nominal, colliders, files), and only then promoted. If anything fails, the previous `.blend`, FBX and sidecar stay untouched (they are restored if a promote step fails half-way).
- **FBX is overwritten in place**, so Unity keeps the `.meta` GUID and prefab/scene references survive.
- **Edited .blend files are protected:** a `.blend` whose hash differs from the catalog is skipped (`SKIPPED_MANUAL`). Use `Export from .blend` (3b / `-ExportFromBlend`) to keep your edits, or `Force` (3c / `-Force`) to back up your edit to `blend/_backup/` and regenerate.
- **Prefabs are never overwritten by generation.** Only "Rebuild selected prefab(s)" (explicit, confirmed, backup in `Logs/prefab_backups`, keeps the GUID) touches an existing prefab, and never one marked `ManuallyMaintained`.
- Budget overruns are warnings, never blockers.

## Regenerate or modify a single asset
1. *Change the script* (`lib/kit_env.py`, e.g. wall height or seed) then `generate.ps1 -Assets Env_Wall_Short_4m` (or the Unity window, "Generate" with the name filled in). Because the .blend is unmodified it regenerates. Run "Rebuild selected prefab" afterwards if collider sizes changed (the validator reports "prefab out of date").
2. *Refine in Blender by hand:* open `SourceAssets/Blender/blend/Env/<Name>.blend`, edit the mesh inside its collection, save, then Unity `3b Re-export hand-edited .blend files` (or `generate.ps1 -Assets <Name> -ExportFromBlend`). Optionally set the prefab's `Maintenance` to `ManuallyMaintained`.
3. *Throw away hand edits:* `-Force` (edited .blend is copied to `blend/_backup/`).

## Validation (Unity: `5 Validate all generated assets`)
Checks per asset: sidecar readable, FBX/`.blend` present, Unity import succeeded, import scale, shared materials exist, triangle count versus sidecar and budget, submesh count versus material count, **bounds versus the expected size/centre with a diagnosis** (100x scale, rotated 90 degrees, mirrored, pivot offset), collider presence and containment, prefab freshness (collider count + hash). Result: Console (errors red, warnings yellow) and `Logs/blender/validation_report.txt`.

## AssetPreview scene
`6 Build AssetPreview scene` copies the Arena to `Assets/Game/Scenes/Dev/AssetPreview.unity` (real player, weapon, camera, projectiles), removes the spawner and placeholder cube, and adds `DevTools/AssetPreview` (`AssetPreviewController`). It is a dev scene: **not in Build Settings**, and `ReleaseBuildGuard` blocks release builds that include it; the controller is compiled only under `UNITY_EDITOR || DEBUG`.
Inside Play Mode (saving is blocked for the session so your real save is never written):
| Key (numpad) | Action |
|---|---|
| 1-9 | Teleport to test area: 1 open range, 2 short wall, 3 tall wall, 4 low obstacle, 5 crate/pillar/rocks, 6 doorway (aligned + off-axis), 7 slalom (player collision), 8 enemy groups, 9 scale/inspection row |
| 0 | Inspection camera (RMB orbit, MMB pan, wheel zoom, Home focus); player input is blocked meanwhile |
| . | Reset: rebuilds targets and obstacles, removes bullets (no Play Mode restart) |
| + | Enemies static (default) / active (they chase; **no navigation: they walk through walls**) |
| * | Grid + rulers (1.0 m chest height, 1.8 m player height) |
| - | Shot-line preview: shows where a shot would stop, using `ProjectileHitQuery` with the real shot origin, direction, range and bullet radius |
| / | Help and stats overlay |
| NumEnter | Collider wire boxes |
The on-screen panel has the same controls (clicks on the panel do not fire the weapon). Hover an asset to see id, triangles, size, materials, blocking flags. Equip a weapon first (an empty player cannot shoot and the shot line says so). The shot line is a diagnostic reading the same query the bullets use; it approximates the first-frame sweep, so confirm with real shots.

## Troubleshooting
- "Blender was not found": set the path (see above).
- Python errors: open the newest `Logs/blender/blender_console_*.log`; the first `Traceback` is the cause. Blender API differences are handled defensively (unknown FBX options are skipped and logged), but the first Blender 5.3.1 run is unverified.
- Smoke test reports "rotated/mirrored/forward flipped": adjust `fbx` values in `SourceAssets/Blender/pipeline_config.json` (never inside scripts) and rerun.
- FBX imported but prefab missing: run step 4. Prefab colliders out of date: "Rebuild selected prefab(s)".
- Unity shows no new assets: `Assets > Refresh` (the tools do it automatically).

## Characters and schema 2 (V2.3)
- `chr_kit.py` generates `Chr_Player` and `Chr_Swarmer` (menu `Assets > Pipeline > 3d Generate characters`). Sidecars carry `parts` (pivot, materials, tris) and `attachments`.
- The smoke test now also builds/validates `Smoke_Parts` (pivots, per-part materials, union bounds, winding) and writes `smokeSchema 2`; an older pass does not unlock generation.
- Prefab builder assigns materials per part, creates `ATT_*` children, adds and configures the animator (`CharacterRigBuilder`) for assets tagged `procedural-animation`. Validator checks pivots/rotation/scale/submeshes per part and attachment presence.
- Adoption: `Tools > Infinity Forge > Assets > Characters` (adopt/revert Player in Arena, Swarmer in Enemy.prefab).

## V6-V8 additions
- New kits: `gras_kit` (category Env, 46 assets) and `fac_kit` (categories Fac, Rbt, Tgt, 21 assets, all `visual-only`). Menu 3f / 3g. Prefab folders: Environment, Facility, Robots, Targets.
- Sidecar tags drive prefab behaviour: `fadeable` adds `Fadeable`, `sway` adds `VegetationSway` (needs a `Canopy` part), `visual-only` / `fadeable` / `sway` prefabs are never static; collision class tags (`decorative`, `low`, `blocks-chest-projectiles`) are checked against the colliders by the Python tests and the Unity validator.
- A new dimension adds one `*_kit.py` (reusing `if_geo`, `if_pipeline`, `kit_env` helpers), registers its roles in `if_geo.ROLE_COLORS` and `EnvMaterialLibrary`, and gets one menu entry.

## V6-V8 revision (2026-12-29)
Env_Tree_Stump and Env_Rock_C are now decoration-only (no collider) in `kit_gras.py`. Prefabs generated before this change keep their old colliders ("Build missing prefabs" never touches existing prefabs); `GrasslandsArenaBuilder` disables the colliders on placed instances and counts them as `collisionOverrides`. Delete the two prefabs before rebuilding to refresh them.

## Collision revision (2026-12-29)
`kit_gras.py`: Env_Tree_Stump, Env_Bush_A/B/Flowering, Env_Rock_C/E/F now have low colliders (tag `low`, under 0.88 m); Env_Landmark_Signpost has a thin solid post collider. Grass and flowers stay collider-free. Regenerate kit 3f, delete those prefabs and run "Build missing prefabs" for proper prefabs; until then the arena builder adds a simple capsule collider to placed instances of older collider-less prefabs (the log counts them).

## Collision revision 2 (2026-12-29)
`kit_gras.py`: bushes and Rock_C/E/F are decoration only again (no collider); Env_Tree_Stump keeps its low collider; the signpost keeps its post collider. Prefabs generated after the previous revision carry colliders on bushes and small rocks: regenerate kit 3f and delete those prefabs, or the arena builder switches the colliders off on placed instances (the log counts them). Stump and signpost prefabs from before need a collider: the builder adds a capsule to instances that lack one.
