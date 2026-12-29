# V2.2 Asset Pipeline - detailed proposal (APPROVED 2026-12-28 and implemented; see ASSET_PIPELINE.md for what exists now)

Written 2026-12-28. Inputs: director's V2.2 brief (Blender 5.3.1, Windows, `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`), STYLE_GUIDE.md, existing project (LFS rules for .blend/.fbx/.png already in `.gitattributes`; Models/Textures/Animations folders empty; shared material library `Materials/Visual/`; Dev scenes guarded by ReleaseBuildGuard).

## 0. Honest constraints
- Claude cannot run Blender, Unity or HLSL. The tools run on the director's PC (Unity menu, or one command). Blender scripts are untested until run; Blender 5.3 API details cannot be verified from here. Therefore the first subtask is a tiny smoke test, scripts use a minimal, stable API surface (bpy.data, bmesh, a few ops), every run writes a log + JSON report, and the Unity side validates the result automatically (bounds, triangles, names, materials).
- No Blender in this workspace and no network: nothing is downloaded or installed by Claude.

## 1. Folder structure
```
SourceAssets/                      (outside Assets/: never imported, never in builds)
  Blender/
    lib/if_common.py               shared helpers (scene reset, materials, naming, pivots, validation, FBX export, sidecar JSON)
    scripts/env_kit.py             one script per kit/asset family (generates several related assets)
    scripts/smoke_test.py          environment check
    blend/<Category>/<Name>.blend  editable sources (Git LFS)
  blender_path.local.txt           optional, git-ignored (portable path override)
  README.md
Assets/Game/
  Models/Generated/<Category>/<Name>.fbx  + <Name>.asset.json (sidecar: bounds, pivot, tris, collider spec, material roles)   GENERATED, overwritten in place (same GUID)
  Materials/Visual/IF_Env_*.mat    shared material library (by role)
  Prefabs/Environment/<Name>.prefab        created once, then yours (never silently overwritten)
  Scenes/Dev/AssetPreview.unity            development only
Logs/blender/                      (git-ignored) run logs
```
`.gitignore` additions: `*.blend1` and `*.blend@` anywhere, `/Logs/`, `SourceAssets/blender_path.local.txt`.

## 2. Blender automation
- Run: `blender.exe -b --factory-startup --python SourceAssets/Blender/scripts/<script>.py -- --out <dir> [--only Name]` (background, no UI, no user add-ons, deterministic).
- Path resolution (never hard-coded in project files): env var `IF_BLENDER` -> Unity EditorPrefs (set via `Tools > Infinity Forge > Assets > Set Blender path`) -> `SourceAssets/blender_path.local.txt` -> newest `C:\Program Files\Blender Foundation\Blender *\blender.exe`. Your path is only a detected default on your PC.
- Scripts use Python stdlib + bpy only. No pip packages.
- Two entry points: Unity menu (generate + import + validate in one click) and a plain command (`SourceAssets/generate.ps1 -Script env_kit`) for Blender-only runs.

## 3. Python script architecture
- `if_common.py`: `reset_scene()`, `get_material(role)` (role colours from the P2 palette tokens in STYLE_GUIDE; flat colour, no textures), `mesh_from_bmesh()` (flat shading, no auto-smooth API), `set_pivot_base_center()`, `bevel_edges()`, `validate(obj, budget)`, `export_fbx(objs, path)`, `write_sidecar(...)`, `save_blend(...)`, `log()`.
- Each asset = a function `build_<name>() -> AssetSpec` (name, category, objects, collider spec, tri budget). `env_kit.py` loops over the specs, builds, validates, saves `.blend`, exports FBX + sidecar. Seeds are fixed so output is reproducible.
- Failure policy: any validation failure (over budget, wrong scale, missing material, non-manifold when required) exits non-zero and the Unity tool shows the report; nothing is half-imported.

## 4. Unity import automation (`Editor/AssetPipeline/`)
- `BlenderRunner` (process, log capture, progress), `AssetImportRules` (ModelImporter preset applied only to `Models/Generated/`), `KitPrefabBuilder`, `AssetValidator`, menu `Tools > Infinity Forge > Assets > Generate environment kit (Blender)`, `... Rebuild prefab for selected`, `... Validate generated assets`.
- Import settings: scale factor 1 (1 unit = 1 m), no animation/rig for static props, no cameras/lights, normals imported (flat), mesh compression off for tiny meshes, read/write off, generate colliders off (we use simple primitives), materials: external remap by role name to `Materials/Visual/IF_Env_*` (created from the profile palette if missing, with URP Lit fallback via StyleMaterialFactory), no embedded textures or duplicate materials.
- Prefabs: root = pivot at base centre, child mesh, colliders from the sidecar (boxes/capsule/convex hull). Created only if missing; "Rebuild prefab" is explicit. Re-exporting an FBX keeps its GUID, so existing prefab and scene references survive; manual prefab edits are never overwritten silently. Renaming an asset is a deliberate migration (documented), not an automatic one.

## 5. Naming (summary; full tables go into `Docs/ASSET_STANDARDS.md`)
- Source/FBX: `Category_Name_Variant` e.g. `Env_Wall_Short_4m`. Mesh object: same name + `_LOD0`. Collision hull (when needed): `UCX_<Name>` style `<Name>_COL`. Materials: `IF_<Group>_<Role>` e.g. `IF_Env_Stone`. Attachment empties: `ATT_Muzzle`, `ATT_Hand_R`, `ATT_Back`, `ATT_Head`... Armature `Armature`, bones `root, pelvis, spine_01...`; animations `<Rig>_<Action>` e.g. `Player_Run_Fwd`. Prefabs: asset name. All names ASCII, no spaces.
- Standards also defined (documented, not all implemented): 1 unit = 1 m; Blender Z-up -> Unity Y-up via exporter axes (forward -Z, up Y, apply transforms; validated by the Unity-side bounds check); pivot at base centre for props, feet for characters; forward +Z; weapon/equipment attachments by `ATT_` empties; one material slot per role; LOD naming `_LOD0/_LOD1`.

## 6. Proposed budgets (preliminary, to be confirmed by measurement in V2.7)
| Asset | Triangles | Notes |
|---|---|---|
| Small prop (crate, pillar, rock) | 100-300 | |
| Wall/modular piece | 150-500 | |
| Large structure (building) | 1,500-4,000 | |
| Swarmer-class enemy | 400-1,200 | V2.3 |
| Player | 3,000-6,000 | V2.3 |
| Boss | up to 10,000 | |
| Weapon | 300-1,500 | |
Textures: none for the kit (flat colour materials). Future: shared palette/trim textures 256-512 px, characters 512, hero assets up to 1024 only with approval; no per-object unique textures by default. Materials: one shared library by role, no per-object duplicates. Colliders: boxes/capsules; convex hull <= 32 tris only if boxes are not enough; no concave mesh colliders. LOD: convention supported, none generated for the kit.

## 7. Git LFS
Already tracked: .blend, .fbx, .png, .jpg, .tga, .psd, audio. Add nothing new now. Please confirm `git lfs version` works and run `git lfs install` once. `.blend` and generated FBX are LFS; sidecar JSON, scripts, prefabs, materials stay normal Git. Blender backup files are ignored.

## 8. Initial environmental kit (original, low-poly, Faceted Natural friendly; stone/wood/metal roles; modular on a 2 m grid)
All pivots at base centre, forward +Z. Designed for C1: bevelled top edges and chunky colour-blocked trims catch light from above; fine detail only where the top-down view sees it.
1. ShortWall 4 x 0.6 x **1.25 m** (taller than the 1.0 m chest-height bullets so it really blocks them), capstone + 2 trim bands.
2. TallWall 4 x 0.8 x 3.0 m.
3. WallSection modular 4 x 0.8 x 3.0 m with pilasters (snaps to 2 m grid, tiles with itself).
4. WallCorner L, 0.8 m thick, two 2 m arms.
5. WallDoorway 4 m module with a 2.0 x 2.4 m opening (player and enemy are 1.0 m wide, so they pass); collision = left box, right box, lintel box.
6. Pillar 1 x 1 x 3.0 m, base and cap.
7. Crate 1.2 m cube (wood roles, corner brackets); stackable.
8. Rock 1.6 x 1.4 m irregular faceted, 2 seeded variants (RockA/RockB), convex-box collider.
Rule: any blocker must exceed 1.0 m + bullet radius; lower props are visual only (no collider) unless deliberately designed as non-blocking cover.

## 9. Asset preview and collision test scene (development only)
- `Assets/Game/Scenes/Dev/AssetPreview.unity`, built from a COPY of Arena by an editor tool (so it contains the real player, weapon, FollowCamera C1, projectile system, Enemy prefab, visuals), then the kit layouts are added: showcase row (scale vs player), shooting lane (wall then enemies behind), doorway lane, pillar field, cover cluster, enemy group behind cover. Rebuilt on demand from the menu.
- Dev controller (`#if UNITY_EDITOR || DEBUG`): free orbit/fly inspection camera toggle and back to C1; layout selector; spawn static or active enemy groups (existing Enemy prefab; static ones have only their EnemyController disabled in the preview); 1 m grid, height rulers (1.0 m chest line, player 2 m); stats overlay (triangles, bounds, materials); shot-line preview using the real `ProjectileHitQuery` to show what the next shot would hit (diagnostic only; no verification claimed).
- Safety: in `Scenes/Dev` (ReleaseBuildGuard blocks release builds that include it), all scripts guarded, not in Build Settings.
- Known existing limitation, documented not changed: enemies have no navigation (straight-line chase with a kinematic body) and do NOT collide with walls, so active enemies walk through obstacles; the player collides via CharacterController. Bullets are blocked. Navigation is a future task.

## 10. Software / dependencies
Blender 5.3.1 (installed), Git LFS, nothing else. No Unity packages, no pip packages.

## 11. Steps for you
1. Approve (or change) this proposal.
2. Run `git lfs version`; once: `git lfs install`.
3. After subtask A: run the Unity menu (or the .ps1), paste the report/log back.
4. Review assets in Unity and the preview scene; give artistic feedback.

## 12. Proposed subtasks (one at a time, each needs your approval)
- **A. Pipeline smoke test:** Blender path config, `smoke_test.py` (version, builds a 1 m cube with a material, saves .blend, exports FBX), runner + Unity import + bounds check. Proves Blender 5.3.1 -> FBX -> Unity before any real asset exists.
- **B. Standards + library:** `ASSET_STANDARDS.md`, `if_common.py`, import rules, material library, sidecar, validator, prefab builder, ASSET_LICENSES/README/.gitignore updates.
- **C. Environmental kit:** the 8 assets with budgets, collision specs and prefabs; your art review and revisions.
- **D. Preview + collision scene:** AssetPreview scene and dev controller; your obstacle collision tests (completes the outstanding V2.5 obstacle item only after you actually run them).
- **E. Closeout:** docs, test list, regeneration/refinement workflow notes, git commands.

## 13. Not in V2.2
Player/Swarmer models (V2.3), rigs/animations beyond the documented standard, textures/atlases, LOD generation, navigation changes, balance/economy/saves/UI/camera/audio changes, placing kit pieces into the production Arena (can be a later approved step).
