# V2.2 Test Checklist (director)

## STATUS (updated 2026-12-29)
### VERIFIED by the director (manual testing in Unity, 2026-12-29)
- [x] Unity compiles the pipeline (after fixing 10 warnings: deprecated `FindObjectsSortMode`, statics cleanup attribute).
- [x] Smoke test: first run found two real problems, both fixed and re-run: (1) export rotated 180 degrees about Y, fixed with `axis_forward: "Z"` in `pipeline_config.json`; (2) my winding check was wrong for non-convex shapes, replaced by a signed-volume check. **Smoke test now PASSES** (Blender 5.3.1, scale, orientation, winding, import settings).
- [x] Full environmental kit generation and Unity import succeed; prefabs are created and work.
- [x] The generated assets look good in Unity.
- [x] The player cannot walk through the obstacles (CharacterController collision).
- [x] Ordinary bullets do not pass through blocking obstacles (this closes the V2.5 "obstacle collision, basic case" test for blocking obstacles).
- [x] Observed and accepted: enemies still walk through obstacles (known limitation, navigation deferred, see ROADMAP).

### Close-out checklist (remaining, UNVERIFIED until you tick it)
Use the AssetPreview scene (`6 Build AssetPreview scene`, Play, numpad 1-9 or the on-screen panel; equip a weapon first).
- [ ] **Scene safety:** Console shows the "saving ... switched off" message; autosave/Save Now fail with that reason; the dev delete-save key is refused; after leaving Play your money/level/weapons are unchanged (reopen Arena and compare).
- [ ] **Low obstacle clearance (area 4):** bullets fly over `Env_Wall_Low_4m` and hit the enemies behind it; the player is still blocked by the wall; the shot line is green.
- [ ] **Doorway (area 6):** the aligned enemy is hit through the opening; the off-axis enemies behind the wall are not; shot line agrees.
- [ ] **Enemies behind cover (areas 2, 3, 5, 8):** short wall, tall wall, crate, pillar, rocks, section walls protect the static enemies behind them; enemies in the open are hit.
- [ ] **Regeneration keeps references:** put a kit prefab in a scene, note its FBX `.meta` GUID, run `3c`/`generate.ps1 -Assets Env_Crate_1p2m -Force` (or change a script value and regenerate); afterwards the scene instance still shows the mesh and materials, the `.meta` GUID is unchanged, Git shows no `.meta` change for the FBX, and the existing prefab was not overwritten.
- [ ] **Protection:** edit one `.blend` in Blender and save; plain regeneration reports SKIPPED_MANUAL and leaves it untouched.
- [ ] **Reset and release safety:** `Numpad .` rebuilds the test area without leaving Play Mode; `Tools > Infinity Forge > Dev > Check release safety (V2.0)` passes and AssetPreview is not in Build Settings.
- [ ] **Git:** `git lfs version` works on your machine; before committing, `git check-attr filter -- SourceAssets/Blender/blend/Env/Env_Crate_1p2m.blend Assets/Game/Models/Generated/Env/Env_Crate_1p2m.fbx` prints `filter: lfs` for both; after committing, `git lfs ls-files` lists the 10 `.blend` and 10 `.fbx` files.

### Deferred to later milestones (NOT part of closing V2.2; stay UNVERIFIED)
- Projectile performance (60+ enemies, high fire rates) and formal aim-accuracy measurements at C1: V2.7 Production Baseline (`PERFORMANCE_BASELINE.md`), together with weaker-hardware validation.
- Enemy navigation around obstacles: future gameplay milestone (ROADMAP).

---
Original checklist below (kept for reference; the status block above is authoritative).

**Nothing below was run by the assistant.** The assistant cannot run Blender or Unity. Tick items only after doing them; anything not ticked stays UNVERIFIED in `VISUAL_TESTS_OUTSTANDING.md`. Report the Console text of any failure.

## A. Setup
- [ ] Unity compiles with no errors (paste Console warnings/errors if any). Menu `Tools > Infinity Forge > Assets > Pipeline` exists.
- [ ] `git lfs version` works; `git lfs install` done.
- [ ] `Python tests`: `python SourceAssets\Blender\tests\run_tests.py` prints "All pipeline tests passed" (only if Python is installed; optional).

## B. Smoke test
- [ ] `1 Run smoke test` finds Blender 5.3.1 (Console prints the path and its source).
- [ ] Blender part finishes OK; `Logs/blender/smoke_blender.json` shows all checks ok.
- [ ] Unity validation says "SMOKE TEST PASSED". If it fails, read the diagnosis (scale/orientation/mirror/winding) and report it.
- [ ] `smoke_test.ps1` route works the same (PowerShell 5.1: `powershell -ExecutionPolicy Bypass -File SourceAssets\smoke_test.ps1`).
- [ ] With `Logs/blender/smoke_passed.json` deleted, "3 Generate" refuses and explains (gate).

## C. Kit generation
- [ ] `3 Generate environmental kit` completes; 10 FBX + 10 sidecars + 10 `.blend` exist; `env_kit_latest.json` shows no ERROR.
- [ ] Prefabs exist in `Assets/Game/Prefabs/Environment/`; materials `IF_Env_*` exist in `Materials/Visual`.
- [ ] `5 Validate all generated assets`: 0 errors (list the warnings).
- [ ] Dragging each prefab into a scene: correct size (wall 4 m long), sits on the ground, looks like weathered stone/wood/rock with subtle moss, not magenta, flat-shaded faces, no inside-out faces.
- [ ] Re-running generation with nothing changed does not change the FBX GUIDs (`.meta` files unchanged in Git).
- [ ] Edit one `.blend` in Blender, save, re-run generation: that asset is reported SKIPPED_MANUAL and untouched; `3b` re-exports it with your edit; `-Force` backs it up.
- [ ] Break a script on purpose (e.g. typo in `kit_env.py`): generation fails and the old FBX remains.

## D. AssetPreview scene
- [ ] `6 Build AssetPreview scene` creates `Scenes/Dev/AssetPreview.unity`; it is not in Build Settings.
- [ ] Play: areas 1-9 reachable (numpad or on-screen panel); inspection camera works; reset (`.`) rebuilds without leaving Play Mode.
- [ ] Short wall, tall wall, crate, pillar, rocks block bullets (bullets stop, enemies behind are not hit). Shot line agrees with what real bullets do.
- [ ] Low wall: bullets fly **over** it and hit enemies behind it; the player is still stopped by the wall.
- [ ] Doorway: aligned enemy hit through the opening; off-axis enemies behind the wall protected.
- [ ] Player cannot walk through any kit piece (CharacterController); slalom area passable.
- [ ] Shooting while moving and while zooming (mouse wheel) still behaves.
- [ ] Static enemies stay; active enemies chase and (known limitation) walk through walls.
- [ ] Your real save is unchanged after the session (saving blocked message in Console).
- [ ] Scale row: the 1.8 m pole next to the player capsule looks right; 1.0 m marker matches bullet height.

## E. Release safety
- [ ] `Tools > Infinity Forge > Dev > Check release safety (V2.0)` still passes; a release build including `Scenes/Dev/AssetPreview` is blocked.

## F. Still outstanding from V2.5 (to be done in the preview scene)
- [ ] Obstacle collision, accuracy measurements, projectile performance (`VISUAL_TESTS_OUTSTANDING.md`).
