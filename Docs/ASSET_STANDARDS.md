# Asset Standards (V2.2)

Rules every 3D asset of Infinity Forge follows, generated or hand made. The pipeline checks most of them automatically (`Docs/ASSET_PIPELINE.md`).
Status: **written with V2.2; the numbers marked "guideline" are targets, not hard limits. None of this has been verified in Unity/Blender yet (see `VISUAL_TESTS_OUTSTANDING.md`).**

## 1. Folders
| What | Where |
|---|---|
| Blender scripts / config / libraries | `SourceAssets/Blender/` (outside `Assets/`) |
| `.blend` sources | `SourceAssets/Blender/blend/<Category>/<Name>.blend` (Git LFS) |
| Backups of replaced `.blend` | `SourceAssets/Blender/blend/_backup/<Category>/` (git-ignored) |
| Exported FBX + JSON sidecar | `Assets/Game/Models/Generated/<Category>/<Name>.fbx` and `<Name>.asset.json` |
| Hand-made imported models (future) | `Assets/Game/Models/Hand/<Category>/` |
| Shared kit materials | `Assets/Game/Materials/Visual/IF_<Group>_<Role>.mat` |
| Prefabs | `Assets/Game/Prefabs/<Environment|Characters|Weapons|...>/<Name>.prefab` |
| Logs and reports (not committed) | `Logs/blender/` |

## 2. Naming
- Asset: `Category_Name_Variant`, PascalCase parts, e.g. `Env_Wall_Short_4m`, `Env_Rock_A`, later `Chr_Swarmer`, `Wpn_Pistol_Basic`. Dimensions in the name only when modular (`_4m`).
- Stable asset id (in the sidecar): lower case `category.name`, e.g. `env.wall_short_4m`. It never changes even if the display name does.
- Materials: `IF_<Group>_<Role>` (`IF_Env_Stone`, `IF_Env_Moss`). Colours live in Unity; Blender only carries the role name.
- Attachment points (future): empties named `ATT_<Name>` (`ATT_Muzzle`, `ATT_HandR`).
- Rigs (future): armature `<Rig>_Armature`, bones `Hips`, `Spine`, `Head`, `Arm_L`, ... ; animation clips `<Rig>_<Action>` (`Swarmer_Walk`). No spaces, no accents.
- LODs (future): `<Name>_LOD0`, `<Name>_LOD1` as children of one prefab with an LODGroup.

## 3. Units, axes, pivots
- **1 Unity unit = 1 metre.** Blender scene unit scale 1.0, metric. Export scale 1.0 (`FBX_SCALE_UNITS`). A 4 m wall is 4.0 in Unity.
- **Unity axes at authoring time:** X right, Y up, Z forward. The pipeline maps Unity (x, y, z) to Blender (x, z, y) and the exporter converts back (`axis_forward -Z`, `axis_up Y`, settings in `pipeline_config.json`), reversing face winding for the handedness change.
- **Forward = +Z.** Anything with a front (characters, doorways' approach, weapons) faces +Z at rotation 0.
- **Pivot:** props and modular pieces = base centre at ground level (y = 0); characters = between the feet; wall corner = the post centre; weapons = grip. A piece's lowest point sits on y = 0 (validator warns otherwise).
- **Modular grid:** 4 m wall length, 2 m sub-grid (pilasters), 0.6 m wall thickness, 1.2 m crate. Pieces snap end-to-end on the 4 m grid.

## 4. Collision and navigation
- Collision uses **simple primitive colliders** (BoxColliders for the kit), defined in the generation script and written into the sidecar and the prefab. No MeshColliders on props.
- Colliders must stay inside the visual mesh (tolerance 8 cm). One box is preferred; doorways use three.
- **Projectile rule (V2.5):** the default projectile flies at 1.0 m with radius 0.12 m, so it occupies 0.88-1.12 m. A blocker is something taller than **1.12 m**. Anything lower (`Env_Wall_Low_4m`, 0.55 m) is deliberately *under* that band: flat projectiles pass over it. The sidecar records `chestBandBlocked`.
- **Movement:** `blocksMovement` + `height` + `footprint` (2D rectangles on the ground) are in every sidecar `nav` block. A future navigation system can build its obstacle map from these without re-reading meshes. **No navigation exists today: enemies walk in straight lines through obstacles** (see ROADMAP "Enemy navigation around environmental obstacles").

## 5. Polygon budgets (guidelines, violations are WARNINGS)
| Asset type | Triangles |
|---|---|
| Small props (crate, rock) | 100-300 |
| Wall / modular pieces | 150-500 |
| Large structures | 1,500-4,000 |
| Swarmer | 400-1,200 |
| Weapons | 300-1,500 |
| Player | 3,000-6,000 |
| Bosses | up to 10,000 |
Exceeding a budget is allowed with a reason; the validator reports it and nothing blocks. Prefer fewer triangles plus a good silhouette; the style is flat-shaded Faceted Natural.

## 6. Materials and textures
- Kit assets use **no textures**: flat colours through shared `IF_Env_*` materials, so everything batches. Blender faces carry only the role name; Unity assigns the shared material by slot order (sidecar `materials` list).
- Future textures: shared atlases 256-512 px; characters 512; hero assets up to 1024 only with approval. No texture is added without being listed in `ASSET_LICENSES.md`.
- Max 6 material slots per asset (warning above).
- Smooth shading is off: faceted look = flat normals.

## 7. Unity import settings (enforced by `GeneratedAssetImporter` for everything under `Models/Generated`)
Global Scale 1, Use File Scale on, no cameras/lights/animation/blend shapes, **materials not imported**, no mesh compression, normals imported, tangents none, not readable (except the smoke marker), no auto colliders, no mesh optimisation/welding.

## 8. Prefabs
- Root object named like the asset, `BoxCollider`s on the root, the FBX as a nested child "Model" with shared materials, `GeneratedAssetInfo` on the root, Batching Static.
- A prefab is created only if missing. Existing prefabs are never overwritten silently; "Rebuild" is an explicit, confirmed command with a backup. `GeneratedAssetInfo.maintenance = ManuallyMaintained` protects a prefab you refined by hand.

## 9. Generated versus manually maintained
- **Generated:** script produces `.blend`, FBX, sidecar. Regenerating is safe and repeatable (deterministic seeds).
- **Manually edited:** if you change a generated `.blend` in Blender, the pipeline notices (hash differs from the catalog) and **skips** that asset ("SKIPPED_MANUAL") unless you choose: *Export from .blend* (keep your edits, re-export) or *Force* (back up your edited `.blend`, then regenerate).

## 10. Source storage, Git, licensing
- `.blend`, `.fbx`, `.png`, ... are Git LFS (see `.gitattributes`). Run `git lfs install` once per machine.
- All assets are original (generated by project scripts) unless logged in `ASSET_LICENSES.md` first. No purchases without approval; every download needs the link sent and confirmed first.
- Do not copy another game's models or distinctive designs.

## Characters (V2.3)
- Category `Chr`, prefabs in `Assets/Game/Prefabs/Characters/`, origin at the feet, +Z forward, Y up, scale 1, no colliders (gameplay colliders stay on the gameplay object).
- Multi-part: each moving part is its own object, origin = joint pivot, no baked rotation/scale. Part names: Torso, Head, ArmR/L, LegR/L (Player); Body, Head, LegFR/FL/BR/BL, Tail (Swarmer).
- Attachment points `ATT_<Name>` (sidecar `attachments`, built as child objects): Muzzle, HandR/L, Back, HeadTop, ShoulderR/L, Chest, HipR/L (Player); Mouth, Back, HeadTop, Core (Swarmer). Equipment attaches to these, not to meshes.
- Budgets: Player 3,000-6,000 tris (1,140 used, stylistic choice, note only); Swarmer 400-1,200. Up to 10 material roles (`IF_Chr_*`); at most 6 per part.
- Animation: procedural (`ProceduralCharacterAnimator`), no Animator/skin yet.

## Weapons (V4/V5)
Category `Wpn` (prefabs in `Prefabs/Weapons`). Origin = centre of the right-hand grip, barrel +Z. Required parts: `Body`, `Magazine`, `DecorFins`, `DecorCrest`, `DecorHalo`. Required attachments: `ATT_Muzzle`, `ATT_GripR`, `ATT_GripL`, `ATT_Eject`, `ATT_Sight`, `ATT_Top`. Rarity-tinted roles: `IF_Wpn_Accent`, `IF_Wpn_Glow` (everything else fixed). Triangle budget 300-1900 including decoration. Weapon prefabs are never static.
