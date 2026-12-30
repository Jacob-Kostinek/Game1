# Changelog

## 2026-12-29 - Phase 8 and UI refinements approved (qualitative); Phase 9 started
- Director approval recorded. Tests, migration tests and benchmarks stay UNVERIFIED. Phase 9 entries follow once implemented.

## 2026-12-29 - Adaptive layout pass (NOT compiled, run or looked at)
- Character Attributes / Detailed Statistics, inventory weapon details and robot details now spread into spare height (capped); Attributes point summary reworked; robot production tiles added; large weapon preview 800 x 450 with sphere-based auto framing.
- Talent tree rewritten for layout: contained node text, rank segments, MAJOR tag and cost line, computed node size and centred tree, boundary-anchored connectors, scroll fallback. No gameplay values changed. See Docs/UI_DENSITY.md sections 8 and 9.

## 2026-12-29 - Global UI density and layout refinement (NOT compiled, run or looked at)
- New interface preferences (scale 75-150 %, density Compact/Standard/Comfortable; defaults 100 % and Compact) in `ui_preferences.json`, applied live through `UiLayout`; Settings > Interface tab with reset.
- Reusable compact upgrade row (`UiUpgradeRow`); Arenas page rebuilt as a split panel with summary tiles and all seven upgrades as compact rows; Dimensions and Bosses in two columns; duplicate capacity upgrade removed from the Population tab.
- Slim dark scrollbars everywhere; density-driven compaction of buttons, tabs, cards, rows, bars, sidebar, settings and dialogs. No gameplay values changed. See Docs/UI_DENSITY.md, UI_DENSITY_TESTS.md.
- Also this session: fixes to the Phase 8 enemy spawn flood (static initializer in a MonoBehaviour), arena list clipping, popup layout, "Open arenas" button, enemy health bar colour.

## 2026-12-29 - Phase 8: dimensions, arenas, enemies, bosses, arena progression (NOT compiled, run or measured)
- New `Scripts/World`: data-driven dimensions/arenas/bosses, `ArenaDirector`, species and classifications, special spawns, population and 7 upgrades, mastery, statistics, runtime themed environments, flow-field navigation, pooled projectiles/telegraphs, boss state machine, Ctrl+F4 dev panel, self-test, balancing simulator (`WorldSimulator`).
- New pages: Dimensions, Arenas, Bosses. Skills Boss Hunting and Arena Mastery activated (14 active). Save version 5 with v4 migration. Five procedural sounds. Editor menu "Phase 8 > Create or Update World Registry".
- Phase 7 approved qualitatively; tests/migration/performance remain unverified.

## 2026-12-29 - Visual Development Milestone closed (qualitative approval); Phase 7 started
- V6-V8 revision approved by the director ("looks good"); roadmap, current task and decisions updated. Tests and performance numbers remain unverified. Phase 7 entry follows below once implemented.

## 2026-12-29 - V6-V8 revision: larger arena, simpler decoration, minimap, spawn presentation (NOT compiled, generated or run; nothing measured)
- Arena: 50 x 50 m (2,500 m2) -> 150 x 150 m (22,500 m2, 9x). Size comes from the new `ArenaDefinition` asset (`Arena_Grasslands.asset`, half-width / half-depth / centre / player spawn), not from constants. Layout generator, validator, builder, spawner, minimap, benchmarks and respawn all read it.
- Decoration: boundary-weighted scatter, clusters, landmarks, wobbly dirt paths; target 80-97% open combat space (validated at build time, 1 m grid).
- Collision: Stump and Rock_C are now decoration only. Small decoration never blocks movement; large trees, boulders, ruins and boundary pieces still do. Projectile architecture unchanged.
- Minimap: new `Scripts/Maps` (data-driven raster into one reused texture, pooled markers, clustering, marker limits, configurable Hz). Compact map in the HUD under the currency panel; expanded arena map on M. Settings > Minimap tab; separate `map_preferences.json`.
- Spawning: prefers positions outside the camera view (real camera), min player distance, solid/unreachable checks, bounded attempts, safe relaxed fallback. In-view spawns rise out of the ground with dust and grass blades and are held for 0.8 s (configurable). Off-camera spawns behave exactly as before.
- Future dimensions: `SpawnStyle` / `SpawnTier` data (Wasteland, Sands, Ice, Inferno, Cyber, Void, Celestial); only Grasslands implemented; elite/boss scale prepared, no gameplay.
- Benchmarks: Environments suite gained Arena_Spread, Map_Off / Compact / Expanded / CrowdCompact / LootCompact and SpawnEffects.
- Follow-up after first test: default arena enlarged to 150 x 150 m (75 m half-size, minimap window 160 m at zoom 1), a lighter scatter (first tried 0.3), then raised again on request: scatter factor 0.55 (about 70% of the first revision per m2), all 16 edge clusters, 100 perimeter pieces; edge clusters are clamped inside the floor (fixes the North Edge West validation failure). An untouched 50 m `Arena_Grasslands.asset` is upgraded to 75 m by the builder. Open-space ceiling raised to 98.5%.
- Collision (on request): only grass and flowers are walk-through; stumps, bushes, small rocks and logs block movement (projectiles still pass over them); signposts block fully. Minimap self-test now sizes its background check from the arena.
- Fix: the Environments self-test (run at Play start by the dev hotkeys) overwrote the live arena bounds and left the 25 m fallback active, so the minimap and the spawner used a 50 x 50 m arena; it now restores the real arena.
- Fix: audio self-test envelope check silenced all note sounds (EnemyCritical).
- Unchanged: models, weapons, animation, combat, balance, loot, economy, progression, inventory, saves, camera.

## 2026-12-29 - V6+V7+V8 Environments, Facilities and Visual Polish (implemented in one pass; NOT generated, compiled or run; nothing measured)
- Blender: `kit_gras.py` (46 Grasslands assets), `kit_fac.py` (21 facility / robot / target assets), new roles and materials, `Env/Fac/Rbt/Tgt` prefab folders, collision-class tests; pipeline tests pass in Python (87 assets).
- Unity runtime: `Scripts/Environment` (Fadeable, OcclusionFader, VegetationSway, SwayManager, AmbientEffects, EnvironmentRuntime, EnvironmentDefinition, GrasslandsLayout, self-test), new visual preference `environmentEffects`, spawn clearance check in `EnemySpawner` (placement only).
- Editor: `GrasslandsArenaBuilder` (deterministic Grasslands arena), `RangeFacilityKitTools`, pipeline menu 3f / 3g, collision-class checks in the validator.
- Range View: kit-based lanes, room dressing, Training Bot with weapon model and animation, three target models with topple/respawn, weapon rack, expansion bay, ambient dust; primitive fallback kept; still purely cosmetic.
- Audio foundation: procedural sounds, pooled `AudioService` with limits, separate `audio_preferences.json`, Settings > Audio tab.
- Benchmarks: new Environments suite (Grasslands combat, loot heavy, environment effects on/off, full Range View), included in Full.
- Gameplay, balance, AI, loot, economy, saves, camera and aiming: unchanged. Docs: V6_V8_ENVIRONMENTS.md, V6_V8_TESTS.md.


## 2026-12-29 - V4+V5 closed (qualitative approval only)
Director: "V4 and V5 look good, and I approve closing the combined milestone." No itemised test or performance measurement was reported, so none is marked verified. V6+V7+V8 combined into one final visual milestone (see below once implemented).

## V4+V5 review fixes (2026-12-29)
- Inventory: better/worse changes are now coloured green/red (inline colour in `StatComparison.SetKind`, so no other style rule can override it); equal stays grey. The text still carries the sign.
- Weapon thumbnails: the preview stage removed the previous model with a deferred `Destroy`, so thumbnails rendered in the same frame drew several weapons on top of each other (oversized pistol, decoration on a Common). The model is now deactivated before destroying. Framing also uses a shared minimum size, so a pistol is drawn smaller than a rifle.
- Inventory layout: the equipped card is compact (thumbnail, name and Lock on one row, smaller stat row) so the weapon list gets more rows. Layout only, no gameplay change.
- Not verified in the Editor yet.

## 2026-12-29 - V4+V5 Character, Enemy and Weapon Visuals (implemented in one pass; NOT compiled, generated or run; nothing measured)
- Blender: new `kit_wpn.py` / `wpn_kit.py` (Pistol, SMG, Assault Rifle with Magazine + 3 rarity decoration parts + muzzle/grip/eject/sight/top attachments); `Chr_Player` rebuilt with posable two-bone arms, richer armor and 15 attachment points; `Chr_Swarmer` glow seams; five enemy archetype previews (Skitter, Spitter, Brute, Elder, Colossus); helpers `scaled`, `ring`; `AssetSpec(ground_pivot)`; `Wpn -> Weapons` prefab folder; pipeline tests extended (20 assets pass in Python).
- Unity: `WeaponVisualCatalog` + `RarityVisualProfile` (data), `PlayerWeaponVisuals` (shows the actually equipped weapon, switching, recoil, visual muzzle), `CharacterArmIK`, `WeaponVisualRig`, `RarityMaterials`, `WeaponPreviewService` (cached thumbnails + rotatable preview), `CorpseEffects`, animator upgrade (strafe-aware legs, hit flinch, down/get-up), Ctrl+F2 `DevVisualsShowcase`, `WeaponVisualsSelfTest`, editor setup/adoption tools.
- Integration: muzzle flash from the weapon barrel (`ShotEvent.visualMuzzle`, presentation only; gameplay bullet origin unchanged), V3 Inventory thumbnails + rotatable preview, Range View robots show their weapon model, loot pickups show weapon models.
- Gameplay, balance, saves, loot tables, AI, camera and aiming: unchanged. Hardware performance: unmeasured.

## 2026-12-29 - V3 closed
- Director reviewed V3 ("looks good") and closed it. Fixes after first compile: `UiOverlay` stylesheet copy (`VisualElementStyleSheetSet` is not enumerable), unsupported `:last-child` and `:focus-within` USS selectors removed, tab buttons reset to flat underlined style, HUD XP bar height. The itemised tests in V3_TESTS.md were not reported one by one and remain unverified; performance unmeasured; V2.7 benchmark numbers still outstanding.

## 2026-12-29 - V3 Production UI Overhaul (implemented in one pass; NOT compiled or run in Unity; nothing measured)
- New theme tokens (P2 palette, Barlow / Barlow Condensed) in `Theme.uss`; reusable component kit (`Scripts/UI/Kit`), production icon set, tabs, upgrade card, search field, empty/locked states.
- Navigation: full page list (Gameplay/Character/Economy/Automation/Progress/General), icons, selected bar, lock indicators, PageUp/PageDown cycling; future pages are inert Coming Soon. `NavigationConfig.EffectivePages` merges with the asset without editing it.
- HUD redesign; notification system (`UiOverlay`, `NotificationQueue`) and modal confirmation dialog; rich tooltips with bottom/right clamping.
- Inventory: search, rarity/type/lock filters, virtualized list. Character: reusable upgrade cards. Shooting Range: shared tab style, notifications, tooltips. Settings: tabbed groups. Save: modal confirmations.
- Presentation-only gameplay hooks: `LootEvent.label`, `PresentationEvents.InventoryFull` (raised by `LootPickup` while the inventory is full).
- Dev: Ctrl+F1 UI test panel, `UiSelfTest` in the regression suite. Docs: V3_UI.md, V3_TESTS.md.
- Unchanged: combat, balance, loot rates, economy, progression, training costs, inventory/equipment rules, automation formulas, offline income, save formats, camera. V2.7 benchmark numbers still outstanding.

## 2026-12-29 - V2.7 closed
- Director reviewed V2.7 ("looks good"); V2.6 and the damage number timing fix confirmed good. Compile fixes: `BenchmarkReport` static field (UAL0010/0013), `PresentationLibrary` moved into its own file with the existing asset re-pointed (missing-script warning), `stats p99` rounding, and the V2.5 `aimed mode points at the chest point` self-test assumption (aim point is 10.0045 m away, not 10 m). The remaining Console warning is the expected presentation self-test listener exception.
- Benchmark results are not recorded in the docs yet; run the suites whenever hardware numbers are wanted (Docs/V2_7_TESTS.md).

## 2026-12-29 - V2.7 Performance Validation and Technical Closeout (implemented in one pass; NOT compiled or run in Unity; nothing measured)
- Damage number timing fix (V2.6 feedback): the first hit is shown in the same frame (all modes); Combined/Minimal now update the existing number within a configurable window (`PresentationLibrary.damageTiming`, defaults 0.2 s / 0.5 s) instead of holding hits back; positioned on creation (no top-left flash); overlay created at scene start. `DamageAggregator` replaced by `DamageCombiner`; self-test updated; diagnostics show merged/skipped.
- New `Scripts/Benchmarks/` (dev only): Arena benchmark tool (Insert panel), scenarios/suites, JSON + markdown + CSV reports in the git-ignored `Benchmarks/Results/`, automatic like-for-like comparison, cleanup/scene-reload check, `RegressionSuite` (all self-tests; used by Ctrl+F8), `BenchmarkSelfTest`. `ReleaseFrameLogger` (all builds, inert unless `-ifFrameLog`). Editor menu `Tools > Infinity Forge > Benchmarks`.
- Dev-only hooks: `PlayerController.DevSetAimOverride`, `WeaponController.DevForceTrigger/DevFireOnce`; read-only `EnemySpawner.EnemyPrefab/Config`.
- Optimization: `Damageable` per-hit log only when `Debug.isDebugBuild` (no per-hit string/log in release builds). No gameplay change.
- Unchanged: damage, balance, hit detection, fire rates, loot, economy, progression, inventory, equipment, automation, save formats, art.

## 2026-12-29 - V2.6 Presentation Services (expanded scope, implemented in one pass; NOT compiled or run in Unity)
- New `Scripts/Presentation/`: `EffectsService` (shared pooled particle systems, pooled trails, per-kind budgets, distance/off-screen reduction, pause handling, scene cleanup), `EffectDefinitions` (data-driven weapon/surface/death/damage-number styles + limits, optional `PresentationLibrary` asset), `DamageNumbers` (pooled UI Toolkit labels, Barlow Condensed Bold, All/Combined/Critical only/Minimal/Disabled, aggregation, overflow merge), `LootPresentation` (7 rarity styles: beam, rings, halo, shards, embers, pulse; pooled, capped), `ScreenShake`, `VisualPreferences` + `VisualPreferencesStore` (own JSON file, versioned, clamped, safe on missing/invalid files), `PresentationEvents` (one-way gameplay -> presentation notifications), `PresentationRoot` (runtime bootstrap, no scene setup), dev-only `PresentationDiagnostics` and `PresentationSelfTest`.
- Gameplay hooks (notification only, no behaviour change): `Damageable.TakeDamage` raises the damage actually applied; `Bullet` raises impacts and carries its weapon label; `WeaponController.Fire` raises the shot; `LootSpawner`/`LootPickup` attach loot visuals and raise drop/collect; `FollowCamera` adds the shake offset and exposes `WheelZoomEnabled`.
- Settings page: new Graphics, Visual Effects, Combat Presentation, Camera and Accessibility sections with working controls and a reset button (`SettingsPageView`, `Theme.uss`).
- Editor menu `Tools > Infinity Forge > Presentation` (optional editable library asset, show/delete preferences file). Ctrl+F8 self-test includes the presentation tests.
- Unchanged: weapon stats, damage, hit detection, fire rate, loot rates, economy, progression, inventory, equipment, automation, character save format, audio.


## 2026-12-29 - V2.3 closed
- Smoke test fixes: `bakeAxisConversion = true` in `GeneratedAssetImporter` (identity part rotations, unmirrored meshes); `mirror_node_locations` option added but kept `false`. Director ran smoke test, character generation and prefab build successfully and closed V2.3.

## 2026-12-29 - V2.3 Production Player and Swarmer Models (implemented in one pass; NOT compiled in Unity, NOT run in Blender)
- Pipeline extended for multi-part assets: parts with pivots at joints, `ATT_*` attachment points stored in the sidecar, character materials `IF_Chr_*` (Visor and Swarmer eye emissive), smoke test schema 2 (`Smoke_Parts`). **The old smoke pass no longer unlocks generation: re-run the smoke test first.**
- New original assets `Chr_Player` (1,140 tris) and `Chr_Swarmer` (about 730 tris) from `SourceAssets/Blender/lib/kit_chr.py`, script `chr_kit.py`; prefabs in `Assets/Game/Prefabs/Characters/`.
- New `ProceduralCharacterAnimator` (idle breathing, walk swing/bob/lean from measured speed, attack lunge, paused with CombatPause, frozen when off-screen). Rig set up by `CharacterRigBuilder`.
- New `CharacterAdoptionTools` (menu `Tools > Infinity Forge > Assets > Characters`): adds the model as a visual child and hides the placeholder capsule renderer; fully revertible.
- `EnemyController.Attacked` event (presentation hook only). AssetPreview scale row shows both models.
- No gameplay, collider, balance, economy, save, camera or weapon change. See `V2_3_CHARACTERS.md`, `V2_3_TESTS.md`.


## 2026-12-29 - V2.2 testing fixes and director results
- Console warnings fixed (deprecated `FindObjectsSortMode` in `AssetPreviewController`/`AssetPreviewBuilder`; `[NoAutoStaticsCleanup]` on `EnvMaterialLibrary`).
- Smoke test found and fixed: FBX export rotated 180 degrees about Y (`pipeline_config.json` `axis_forward` `-Z` -> `Z`); the smoke winding check now uses signed volume (the old bounds-centre test was wrong for non-convex shapes). Diagnosis text for 180-degree rotation added.
- Save safety: `GameSaveController.BlockSavingForThisSession` now also disables the dev delete-save command (`DeleteSaveAndSuppress`), and `AssetPreviewController` blocks saving in `Awake`. Dev-only (`UNITY_EDITOR || DEBUG`); normal game behaviour unchanged.
- `.gitignore`: `SourceAssets/Blender/blend/_Smoke/` ignored.
- Director verified: smoke test, kit generation/import, prefabs, appearance, player collision, ordinary-bullet blocking. Enemies walking through obstacles confirmed as known deferred limitation. Docs updated; close-out checklist in `V2_2_ASSET_PIPELINE_TESTS.md`.

## 2026-12-28 - V2.2 Asset Pipeline (implemented in one pass; NOT compiled in Unity, NOT run in Blender)
- **Blender side** (`SourceAssets/`): `Blender/lib/if_geo.py` (pure-Python geometry), `if_pipeline.py` (staging, validation, sidecars, catalog, protection of edited `.blend`, rollback, smoke gate), `if_bpy.py` (only `bpy` adapter), `kit_env.py` (10 environmental assets), `scripts/smoke_test.py`, `scripts/env_kit.py`, `pipeline_config.json`, `tests/run_tests.py` (fake-adapter tests, passing in plain Python), PowerShell `generate.ps1`, `smoke_test.ps1`, `blender_common.ps1`, `README.md`.
- **Unity editor tools** (`Scripts/Editor/AssetPipeline/`): `PipelineCore` (paths, Blender resolver, runner, sidecar models), `GeneratedAssetImporter` (enforced import settings), `EnvMaterialLibrary` (`IF_Env_*`), `KitPrefabBuilder`, `AssetValidator`, `AssetPipelineActions`, menu + window `Tools > Infinity Forge > Assets > Pipeline`, `AssetPreviewBuilder`.
- **Runtime/dev code:** `Environment/GeneratedAssetInfo.cs` (metadata component, namespace `InfinityForge.EnvironmentKit`), `Environment/Dev/AssetPreviewController.cs` (dev only). Small non-behavioural API additions: `WeaponController.GetShotPreview/MuzzleHeight/MuzzleDistance` (Fire now uses GetShotPreview, same maths), `Bullet.Radius`, `GameSaveController.BlockSavingForThisSession` (dev guard).
- Docs: `ASSET_STANDARDS.md`, `ASSET_PIPELINE.md`, `V2_2_ASSET_PIPELINE_TESTS.md`; `.gitignore` additions; ROADMAP item "Enemy navigation around environmental obstacles".
- No gameplay, economy, progression, automation, inventory, equipment, save format, production UI, camera, audio or balance change. V2.3 not started.

## 2026-12-28 - V2.2 proposal and V2.5 decisions (docs only)
- Recorded the director's V2.5 defaults and the correction that the Arena Cube has no collider; added V2.5 outstanding tests. New `V2_2_PROPOSAL.md`. No code change.

## 2026-12-28 - V2.5 Chest Aiming and Projectile Collision (implemented, not built or tested in Unity)
- `PlayerController`: aim plane = ground + Chest Height (default 1.0); new `AimPoint`, `GroundY`, `ChestHeight`.
- `WeaponController`: `Bullet Path` (Flat At Muzzle Height default / Aimed At Chest Point), `Muzzle Height`, `Min Aimed Distance`, pure `ComputeDirection`. Dev key F9 toggles the path (DevRangeHotkeys).
- New `Weapons/ProjectileHitQuery.cs` (all hits sorted, start-overlap aware, owner/trigger/dead filtering); `Bullet` uses it, sweeps from the muzzle origin on its first frame. Damage, speed, range, fire rate unchanged.
- New `Weapons/ProjectileCollisionSelfTest.cs` (registered in the existing self-test run). Docs: `V2_5_AIMING_COLLISION.md`.

## 2026-12-28 - V2.4 Camera Adoption (implemented, not built or tested in Unity)
- `Player/FollowCamera.cs` rewritten: approved C1 Tactical (pitch 65, distance 20, FOV 45), rigid follow, mouse-wheel zoom as distance multiplier 0.75x-1.5x (0.05 per notch, smoothed). Wheel ignored over interface (`UiPointer`), while combat is paused by a page (`CombatPause`) and when the window is unfocused. `Use Legacy Camera` checkbox restores the old fixed camera (offset 0,14,-9). Zoom is not saved yet.
- New `Player/PlayerGroundRing.cs`: cyan, 50% opacity, 2.4 m ring on the ground (public colour/opacity/size/visible + reset for the future settings page). New editor tool `Editor/CameraAdoptionTools.cs` (menu `Tools > Infinity Forge > Camera > Add/Remove player ground ring ... (V2.4)`) creates `Materials/Visual/IF_GroundRing.mat` and adds the component.
- Aiming unchanged (still flat plane at player height through the active camera = V2.5). No Settings page, no gameplay, economy, save or UI change.

## 2026-12-28 - V2.1 Production Visual Foundation (implemented, not built or tested in Unity)
- Promoted `VisualProfile`, `ProfileApplier`, `VisualIntensity`, `StyleMaterialFactory` from `Scripts/StyleLab/` (namespace `InfinityForge.StyleLab`) to `Scripts/Visual/` (namespace `InfinityForge.Visual`); files moved with their .meta files (GUIDs kept, so existing profile assets and lab scenes keep their references). Lab/Editor files got `using InfinityForge.Visual;`. Runtime volume renamed "Visual Profile Volume (runtime)".
- New `Scripts/Visual/SceneVisuals.cs`: production component that applies a scene's `VisualProfile` (data-driven, per scene/dimension); does nothing (plain URP Lit look) when no profile is set or the InfinityForge shaders are unavailable.
- New `Scripts/Editor/VisualFoundationTools.cs`: menu `Tools > Infinity Forge > Visual > Apply production visual foundation to Arena (V2.1)` (creates `Data/Visual/Production/Arena_FacetedNatural.asset` from D_FacetedNatural, shared material library `Materials/Visual/IF_*.mat`, assigns them to Floor/Cube/Player/Enemy/Bullet/pickups, adds a `Visuals` object) and `... Revert Arena to plain URP Lit (V2.1)`.
- URP review: `PC_RPAsset` shadow distance 50 -> 40 and cascades 4 -> 2 (matches the C1 view and the existing PC quality level; NOT measured). Forward+ already active. SSAO feature in `PC_Renderer` is active and was left unchanged (decision needs measurements, V2.7).
- Fixed 2 CS0618 warnings in the new tool (uses `FindAnyObjectByType`).
- Docs: new `V2_1_VISUAL_FOUNDATION.md`; ARCHITECTURE, DECISIONS, ROADMAP, CURRENT_TASK. No gameplay, economy, progression, automation, save, UI, camera or aiming change.

## 2026-12-28 - V2.0 Housekeeping (implemented, not built or tested in Unity)
- Dev-tool compile guard: a trial change to `DEVELOPMENT_BUILD` caused 50 UAC0009 deprecation warnings in Unity 6.7 and was reverted; guards remain `UNITY_EDITOR || DEBUG` (no net change in the 47 files).
- New `Editor/ReleaseBuildGuard.cs`: strips `DevTools` scene objects from non-development builds, blocks release builds containing `Scenes/Dev` scenes, menu `Tools > Infinity Forge > Dev > Check release safety (V2.0)`.
- Removed `Scripts/Weapons/WeaponConfig.cs` (+ meta), unreferenced. Company name verified as Infinity Forge Games; product name unchanged.
- Docs: new DEV_TOOLS.md; V2_PROPOSAL marked approved with the revised order; ROADMAP, DECISIONS, ARCHITECTURE, CURRENT_TASK updated. No gameplay, economy, progression, automation, save or UI change.

## 2026-12-28 - V1.5 Style guide (docs only)
- Added `STYLE_GUIDE.md` (approved / preliminary / open / unverified decisions) and `V2_PROPOSAL.md`. Rewrote `CAMERA_DIRECTION.md` (Chest aiming preferred, projectile collision separate). Reconciled DECISIONS (superseded markers + final entry), ROADMAP, VISUAL_DIRECTION, VISUAL_TESTS_OUTSTANDING (qualitative feedback recorded, nothing marked verified), CAMERA_LAB, STYLE_LAB, proposals, PERFORMANCE_BASELINE, GAME_DESIGN pointer. No code change.

## 2026-12-28 - V1.4 closeout (implemented, untested in Unity)
- Camera Lab: obstacle collision (`LabShotQuery.cs`: LabObstacle, LabRayHit, LabShotOutcome, LabCoverLayout; `LabSimulation.RaycastShot`, `Obstacles`, `SetLayout`), layouts (rings, two lines, dense group, cover), per-shot outcomes in reports, guided collider-aim test (`CameraLabGuidedTest.cs`, key M), ground ring options (opacity, size, colour, reset). Key T now cycles layouts.
- Fonts: deleted Rajdhani, Chakra Petch, Titillium Web (files, OFL texts, metas); UI Boards font list reduced to the approved pairing + Unity default; ASSET_LICENSES, STYLE_LAB, VISUAL_DIRECTION, README updated.
- Docs: Faceted Natural preliminarily approved (not mandatory), CAMERA_LAB.md, DECISIONS, ROADMAP, VISUAL_TESTS_OUTSTANDING, CURRENT_TASK. No production camera, aiming, combat, economy, automation, progression, save or UI change.

## 2026-12-28 - Camera direction recorded (docs only)
- Added CAMERA_DIRECTION.md (C1 Tactical preferred default, future Camera & Combat settings, aiming conditions); DECISIONS/ROADMAP updated; V1_5_PROPOSAL.md written. No code, camera or gameplay change.

## 2026-12-28 - V1.4 Camera Lab (implemented, untested in Unity)
- New `Scripts/StyleLab/CameraLab/`: `CameraProfile` (CameraSettings, CameraProfile asset, 7 presets), `CameraLabRig` (damping, look-ahead, zoom, banded dynamic zoom, shake, yaw), `CameraLabAim` + `LabCollision` (plane/collider aim, assist experiment, cylinder ray tests), `AimRecorder` (per-shot records, Markdown/CSV reports), `CameraLabStage` (scene logic, panel, split view, aspect override, visibility aids, reports).
- `LabSimulation` gained opt-in manual aiming (manual fire, analytic shot resolution, static target layout, enemy accessors, `LabShot` results); default behaviour of the Style Lab unchanged. `CaptureTool` renders the full frame when the camera rect is letterboxed/split; baseline reports embed the Camera Lab setup.
- Builder menu "Build Camera Lab scene (V1.4)" creates `Assets/Game/Data/Camera/C0..C6` and `Scenes/Dev/CameraLab.unity`. Docs: CAMERA_LAB.md, V1_4_PROPOSAL status, DECISIONS, ROADMAP. No production camera, aiming, combat, economy, save or UI change.

## 2026-12-27 - V1.3 review fixes and approvals (docs only after the fixes)
- Fixed: UI boards scene lacked its PanelSettings reference (editor fallback + serialized assignment); `PaletteBoards.cs` renamed to `PaletteBoardStage.cs` (script file name must match class); helper MonoBehaviours moved to their own files; static-field warnings silenced.
- Added candidate fonts (SIL OFL) to `Assets/Game/StyleLab/Resources/Fonts`.
- Recorded director approvals (P2, Duotone, Barlow Condensed + Barlow, palette boards), typography roles and UI/environment direction; new VISUAL_TESTS_OUTSTANDING.md; V1.4 proposal written (Docs/V1_4_PROPOSAL.md), nothing implemented. No production change.

## 2026-12-27 - Faceted Natural + V1.3 UI boards and palette boards (implemented, untested in Unity)
- Faceted Natural (profile 4): `_IF_SMOOTH` local keyword + `_IF_SmoothCharacters`, `_Special` outline flag + `_IF_OutlineSpecialStrength`; new `VisualProfile` fields (`smoothCharacters`, `specialOutlineStrength`, `environmentEffectIntensity`); selected-target special outline in the lab; tracers/flashes toned down; Industrial Moody bloom 0.5; style keys 0-4, environment 5/6, camera 7/8/9; menu "Reset visual profiles A-D to defaults".
- V1.3 UI boards (`Scripts/StyleLab/UIBoards/`): `BoardTheme` (P1/P2 palettes, font pairings, contrast math), `IconLibrary` (original icons, Painter2D + SVG export), `BoardKit`, `BoardPages` (components, icons, fonts, cards, Inventory and Shooting Range mockups with mock data), `UIBoardsStage` (keys, side-by-side, frame sizes, UI capture). Menus: Build UI boards scene, Export icon SVGs.
- V1.3 palette boards: `PaletteBoards.cs` (9 boards, per-board VisualProfile assets in Data/Visual/Dimensions, particles, swatch overlay) and menu "Build palette boards scene".
- Docs: STYLE_LAB, new VISUAL_DIRECTION, DECISIONS, ROADMAP, ARCHITECTURE, CURRENT_TASK, ASSET_LICENSES (fonts pending), PERFORMANCE_BASELINE. No gameplay, economy, save or production UI changed.

## 2026-12-27 - V1.2 Style Lab content (implemented, untested in Unity)
- Added runtime-built Style Lab content in `Scripts/StyleLab/`: `LabBuild` (meshes/materials/parts), `LabModels` (Player, Swarmer, Brute, Spitter, Pistol, SMG, Assault Rifle with cosmetic animation), `LabEnvironments` (Grassland, Facility), `LabEffects` (pooled muzzle flash, tracers, spit, hit sparks, death bursts, IMGUI mock damage numbers), `LabLoot` (7 rarity loot visuals), `LabSimulation` (deterministic fixed-step mock combat, presets, showcase and inspect pedestal), `StyleLabStage` (environment/preset/camera control and lab panel).
- `InfinityForge/Stylized` now supports point and spot lights (`_IF_AddLightStrength`, profile field `additionalLightStrength`); emission is a multi_compile variant for runtime-created materials.
- `ProfileApplier`: environment base look + "same lighting for all styles" option; `StyleLabController.SetLabels`; baseline reports include the lab load.
- Builder menu is now "Build Style Lab scene (V1.2)" and also creates three shader reference materials in Assets/Game/Materials/StyleLab.
- Docs: STYLE_LAB, PERFORMANCE_BASELINE (dev PC specs, measurement plan), DECISIONS, ROADMAP, ARCHITECTURE. No gameplay, economy, save or existing asset changed.

## 2026-12-27 - V1.1 Visual foundation (implemented, untested in Unity)
- Added `Scripts/StyleLab/`: `VisualProfile`, `VisualIntensity`, `ProfileApplier`, `StyleMaterialFactory`, `StyleLabController`, `DevVisualTools` (performance overlay + 30 s baseline recorder), `CaptureTool` (PNG capture 1920x1080 / 1280x720).
- Added shaders `InfinityForge/Stylized` and `InfinityForge/Outline` (Assets/Game/Shaders/Stylized) derived from URP 17.7 Simple Lit, with URP Lit fallback in code.
- Added Editor menu Tools > Infinity Forge > Style Lab > Build Style Lab shell (V1.1) (`Scripts/Editor/StyleLabBuilder.cs`).
- Added `Tools/StyleLab/make_contact_sheet.py`, `StyleLab/Baselines/` (committed), `.gitignore` entries for captures and contact sheets.
- Docs: STYLE_LAB.md, PERFORMANCE_BASELINE.md (template, not measured), DECISIONS (V1 decisions), ROADMAP, ARCHITECTURE.
- No gameplay, economy, save or existing asset changed. Dev tools run in Editor/development builds only.

## 2026-12-27 — Inventory & Equipment layout bug fix (done)
Root cause: UI Toolkit gives every flex item `flex-shrink: 1` by default. The inventory's left column (equipped card, "Owned weapons" header, sort chips, weapon list) and the page itself (title row above the page content) held items that could all shrink, and the weapon list's natural height (up to 50 rows) dwarfs everything else, so the layout engine squeezed the equipped card, header and chips (their text then overflowed visibly and overlapped) and even the page title row. Nothing clipped the overflow. A second contributor: the equipped name used a "wrap" class meant for a horizontal row (flex-basis 0) inside a vertical card, which can collapse its height.
- Page shell: `.page-header` never shrinks (own 48 px row); `.page-content` sizes from the panel (flex-basis 0, min-height 0); `.page-panel` clips overflow so a page can never paint over the sidebar. This protects every page.
- Inventory: equipped card, list header and sort chips are `no-shrink`; the weapon list has flex-basis 0, grows into what is left and has a 140 px minimum, so only the list scrolls and the sections above it never compress. The left column has a minimum width of 340 px and clips overflow.
- Equipped card rebuilt in the requested order: "CURRENTLY EQUIPPED", weapon name in rarity colour (wraps if long, own row), four small cells in two rows (Item level, Roll quality, Base DPS, Effective DPS with training), Lock / Unlock button.
- Owned weapons header: heading left (wraps), capacity right (never shrinks). Chips: no shrink, no text wrap, wrap onto further rows with even spacing. Weapon rows: no shrink, long names and subtitles wrap, quality never squeezed.
- Right panel unchanged. Gameplay logic unchanged (only `RefreshEquipped` text and the new `equipped-dps` label).

## 2026-12-27 — Phase 6, Task 6.8: Range View tab, the visual shooting range (done; Phase 6 closed)
- New fourth tab **Range View** on the Shooting Range page (Robots, Upgrades, Expansion stay). A small angled overhead 3D range is drawn inside the page by its own camera into a texture shown in the page. Mouse wheel over the picture, Zoom - / Zoom + and Reset view change the zoom. No walkable arena.
- Lanes: up to **10 at a time** (`Visible Lanes` in the page's Range View Settings, 1-24). More lanes get **Previous / Next** buttons and the page shows "Lanes 11-14 of 14". Every lane is on exactly one group; nothing is permanently hidden. Objects are pooled per group (about 10 robots / targets at most), never per owned lane.
- Placeholder primitives: lane floor, robot (pad, body, head), weapon (coloured by rarity), target. Paper (cream), Wooden (brown) and Steel (blue-grey) look different. Empty lanes show an empty pad. Robots without a weapon stand idle (dim, no weapon, no shooting). A lane list beside the picture names each lane's weapon, target and expected income.
- Cosmetic effects: muzzle flash, tracer, hit flash, misses that fly past the target, a health bar, the target shrinking away when destroyed and popping back when it respawns. The rhythm follows the production formula (time to kill, respawn time, accuracy, fire rate) and therefore shows facility upgrades, but with limits (`Max Visual Shots Per Second` 8, minimum drawn kill 0.4 s and respawn 0.25 s, at most 3 tracers per lane per frame) so extremely fast weapons stay cheap and readable.
- **Cosmetic only, by construction:** the only change to the economy code is one new read-only function `RangeProjection.Evaluate` (the same calculator call `Income` makes). The view code never references wallet, production, offline production, saving or purchases (checked by search; see Docs/PHASE6_REGRESSION.md). Opening or closing the tab cannot change income. Nothing is saved.
- Drawing only happens while the tab is visible on an open page of an unlocked facility: otherwise the camera is off, nothing ticks and the picture memory is freed.
- Built far below the arena (World Offset 0, -5000, 0) so the game camera never sees it. Optional `Base Material` (an Unlit material) in the settings for builds; the Editor finds URP Unlit by name.
- New `RangeViewSelfTest` (Play start and Ctrl+F8; now 10 self-test lines): paging, target looks, capped visual parameters, the shoot / destroy / respawn cycle with hand-computed values, and that driving the view changes no money or facility state.

## 2026-12-27 — Phase 6, Task 6.7B: facility upgrades, shared comparison styles, inventory UI fixes (done)
**Facility upgrades (Upgrades tab)**
- Six permanent, data-driven upgrades (`UpgradeDefinition` list on the Shooting Range Config; right-click the asset > Reset Upgrades To Defaults restores the agreed values): Target Rewards (15,000, +5% per level, max 50), Faster Respawn (10,000, -2% respawn time per level, max 25), Robot Accuracy (5,000, +1 percentage point per level, max 35, never above the 95% cap), Robot Fire Rate (7,500, +5% per level, max 50), Lane Capacity (100,000, +5 maximum lanes per level, max 8), Robot Capacity (75,000, +5 maximum robots per level, max 8). Performance upgrades scale x1.25 per level, capacity upgrades x1.5. Bonuses are additive relative to base values (never compounding). No facility-wide weapon damage upgrade.
- Safety limits (config): accuracy cap 95%, respawn time never below 10% of its base value. Invalid config numbers are repaired (negative cost, scaling below 1, NaN, duplicates).
- Capacity upgrades are independent: they raise the MAXIMUM only; no lane or robot is added. `ShootingRangeFacility.MaxLanes / MaxRobots` = configured base + upgrades; purchases, previews and the page use them.
- Rules: `FacilityUpgrades` (plain C#) holds levels, costs and effects; `ShootingRangeFacility.TryBuyUpgrade` checks everything, spends money last and raises `Changed` AFTER applying the level, so `RangeProduction` first pays the elapsed time at the OLD rate (settling) and then switches rate. Failures cost nothing and change nothing. New `RangeResult.UnknownUpgrade` / `AtMaxLevel`.
- One income formula everywhere: `RangeProjection.Income(weapon, facility, target)` (base accuracy + the facility's `Modifiers`) is used by online production, offline production (it uses the production rate), the weapon picker and the target selector, and the upgrade preview. Character training is never part of it.
- Upgrades tab: a card per upgrade with level / max, current effect, next level's effect, next cost (gold), Buy button and the disabled reason, and for performance upgrades the facility income before and after with the difference and percentage (no percentage when income is 0). Cards update in place; previews are recomputed only when the facility changes.
- Saving (still version 3): optional `upgrades` list of `{id, level}` inside the shooting range section. Older saves start at 0. Levels above a lowered config maximum are KEPT (they keep working, safety limits still apply, only buying more is blocked); levels of upgrades missing from the config are kept and written back; negative levels become 0, duplicate ids keep the higher level, absurd values are clamped to 100,000.
- New `FacilityUpgradesSelfTest` (Play start and Ctrl+F8): default values, cost scaling, insufficient money, maximum levels, accuracy cap and respawn minimum, independent capacity, hand-computed income per upgrade, settling at the old rate, online/offline/picker/target consistency, preview, and save round trips.

**Shared comparison styles (all pages)**
- `StatComparison` (pure rules) decides better / worse / same and writes signed text with numbers and percentage ("+6/s  +12.5%"); zero current values have no percentage (no division). Colour follows whether the change is BENEFICIAL: pass `lowerIsBetter` for stats like respawn time. Theme.uss defines the meaning of colour once: `delta--better` (green), `delta--worse` (red), `delta--same` (neutral grey), `text--money` (gold), blue for selected / active navigation, rarity colours stay separate (from the config). New `StatComparisonSelfTest`.
- Applied to: Inventory comparisons, Shooting Range weapon picker, target projections (income), facility upgrades, character training cards ("Next level" green, costs gold). `UiColors.Readable` lightens very dark rarity colours (e.g. Common) for text and borders only.

**Inventory UI (layout preserved: list left, details right)**
- Comparison table gains a CHANGE column: sign, number and percent, green / red / grey. A prominent BASE DPS banner compares selected vs equipped; a line below shows the same with your character training (effective), so base and effective are never mixed.
- Fixed the overlapping equipped-weapon header (name wraps, quality stays on the right), long names wrap, explanatory text wraps (`.text` now wraps by default), better chip spacing, Common rarity readable.
- Selection survives actions: after Equip the previously equipped weapon is selected (comparison carries on), after Sell the neighbouring weapon is selected; sorting and list scroll were already kept. The right panel scrolls; below about 1000 UI pixels the page stacks (list above, details below).
- Sidebar labels wrap between words (flexible label width, sidebar 300 px), so "Marketplace" and "Inventory & Equipment" read properly.

Not in this task: advanced inventory filtering, bulk actions, weapon upgrades, new equipment slots, automatic optimization, final graphics.

## 2026-12-27 — Phase 6, Task 6.7A: Shooting Range UI and quality of life (done)
- **Split-panel Robots tab:** robot list on the left, the selected robot on the right. Clicking a robot selects it (highlighted). Change/Assign Weapon opens the weapon picker in the right panel, Select Target opens the target selector there, and with neither open the right panel shows the robot's weapon and target details. Both panels scroll independently, nothing needs scrolling to the bottom of the page. The selected robot and its current weapon stay pinned at the top of the right panel while you compare replacements. The list's scroll position, the picker's scroll position, the selected robot, the open picker and the sort choice are all kept after assigning, replacing, unassigning or changing targets. The first robot is selected automatically on wide windows.
- **Narrow windows:** below about 1000 UI pixels wide the list uses the full width and the right panel becomes a drawer over it (open it by clicking a robot).
- **Escape:** closes an open picker first, then the drawer, then the page (`NavigationController.RegisterEscapeHandler`; pages register handlers for their inner layers).
- **Tabs:** Robots / Upgrades / Expansion. Upgrades is a placeholder until 6.7B. Lane and robot purchasing moved to Expansion (cost, capacity, empty lanes, robots without a weapon, disabled reason).
- **Pinned overview** (does not scroll away): money, passive income per second and per hour, lifetime earnings (and the offline part), lanes and robots current/max (with empty lanes and robots without a weapon), producing robots.
- **Compact robot rows:** two lines each (robot, lane, income / weapon, target, accuracy), so many more are visible; empty lanes are thin muted rows.
- **Income changes** in the weapon picker are green (more), red (less) or grey (same) next to the numbers; a weapon on a robot with zero income shows "new income" instead of a percentage.
- **Readability:** the sidebar and the page panel are fully opaque; the combat HUD (health, money, weapon) is hidden while a management page that pauses combat is open, so it never overlaps (the range page shows money itself). Sidebar labels wrap instead of being cut off (20 px). Weapon row names, new row classes and tiles all set explicit light text colours on dark backgrounds.
- Unchanged: all rules, sorting, ownership, assignment, production and saving. Only the UI layer, `NavigationController` (escape handlers), `HudView` (hide while a page is open) and Theme.uss changed. The rebuild policy is the same: wallet ticks never rebuild lists; only facility/inventory/lock/equipment changes do.
- Known limit: the robot list is rebuilt as a whole when the facility changes. That is fine for tens of robots; for hundreds the list should move to a virtualized `ListView` (note for the later robot-roster work).

## 2026-12-27 — Phase 6, Task 6.6: Shooting Range management page (done, verified)
- New page `shooting_range` (Automation category, shortcut **G**; the future Robots roster page stays separate). Arena combat pauses while it is open; passive production keeps running. `ShootingRangePageView` + `ShootingRangePage.uxml` + a few `.range-*` classes in Theme.uss.
- Locked state: explains the level and cost requirement with a Buy button (enabled only when level and money allow).
- Facility overview: income/s, estimated income/hour, lifetime range earnings, lifetime offline earnings, lanes and robots (current / maximum), producing robots, robots without a weapon, empty lanes (a lane with no robot is clearly different from a robot without a weapon).
- Purchases: Buy Lane / Buy Robot show their next cost and capacity; they are disabled with a written reason (not enough money, maximum capacity, no free lane) and refresh immediately.
- Robot cards: lane, robot name/type, accuracy, weapon name, rarity colour, item level, roll quality, lock status, target, income/s, and Assign / Change Weapon / Unassign / Select Target. A robot without a weapon says it produces no income.
- Weapon picker: default order is projected income (highest first), plus the existing sorts (Rarity, Item level, Roll quality, Base DPS, Inventory order). Every weapon shows its projected income on the robot's current target; when replacing, also the difference and percentage (a zero current income shows "new income" instead of a percentage). The equipped weapon and weapons on other robots are never offered. Assigning goes through `PlayerShootingRange.TryAssignWeapon` (atomic replacement, ownership, locks and inventory capacity rules unchanged).
- Target selector: name, health, armor, reward, respawn, locked/unlocked with unlock cost, projected income with the robot's weapon, current target marked, and the most profitable UNLOCKED target for that weapon highlighted. Selection is always manual.
- Plain C# `RangeProjection` holds all projection logic (income via the existing `ProductionCalculator` with robot accuracy and target armor, change/percent, ranking, best target, overview counts, purchase previews). It is read-only and never touches production state. `RangeProjectionSelfTest` runs at Play start and on Ctrl+F8.
- Performance: the overview and purchase buttons are updated in place 4 times a second; the robot cards and picker are rebuilt only when the facility, inventory, locks or equipment actually change (wallet ticks alone never rebuild). Selected robot, open picker, sort choice and scroll positions are preserved.
- `NavigationConfig`: default `shooting_range` page has shortcut G; "Add Missing Default Pages" sets G on an existing shooting range page only if it has no shortcut.
- Not in this task: facility upgrades, physical visuals, automatic assignment / target optimization / bulk management (future progression unlocks).

## 2026-12-27 — Phase 6, Task 6.5: offline production (done)
- `RangeProduction.SettleOffline()`: on game start, pays production for the time the game was closed: elapsed UTC time since the saved settle timestamp, limited by the offline cap (default 12 h, `offlineCapHours` on the Shooting Range Config; efficiency `offlineEfficiency` default 100%), at the same rate and calculator as online production. Negative or zero elapsed time, no baseline timestamp, a locked facility and robots without weapons earn nothing. The timestamp is always moved to "now", so a second call pays nothing more. Fractions are kept and saved.
- Only at game start: `GameSaveController.LoadGame` runs it once. Reload Last Save never pays offline income. If saving is switched off nothing is paid.
- Save protection: right after the payout the game saves, so wallet, remainder, lifetime statistics and the new timestamp are committed together through the existing safe save (temp file, verify, backups). `OfflineAwardSession.Committed` is false until a save succeeds; failed or throwing saves leave the payout in memory and the normal autosave/quit save commits it. A crash before the commit reloads the old save (old wallet + old timestamp belong together), so the time is paid once, never twice. Backup recovery behaves the same way (each save file carries its own wallet and timestamp).
- Welcome-back panel (`OfflineWelcomeView`, UI Toolkit, shared theme, built in code on the HUD's UIDocument): time away, production time (capped), average production, one line per source (Shooting Range), total earned, a cap-reached note, and "Progress saved" / "Could not save yet". Shown only for absences of 10 s or more with money earned; shorter absences still earn. Dismissing it pays nothing. Expandable: sources are listed from `OfflineSummary`. `UiFormat.Duration` added; a few `.offline-*` classes in Theme.uss.
- Statistics: `LifetimeOfflineEarnings` (part of `LifetimeEarnings`, never counted twice) saved in `statistics.lifetimeOfflineEarnings` (optional; older saves have 0). Still version 3.
- Dev tools: F11 simulates 1 hour away, Shift+F11 12 hours, Ctrl+F11 30 hours (shows the cap); it rewinds the settle timestamp and runs the same startup payout + save. Editor/development builds only. New `OfflineProductionSelfTest` at Play start and Ctrl+F8.
- Heads-up: the first start after this update pays offline income for the time since your last 6.4 save (up to the cap).
- Not in this task: offline capacity upgrades (24 h ... 30 days), the management page, facility upgrades, visuals. No prestige or resets are tied to offline production.

## 2026-12-27 — Phase 6, Task 6.4: passive income runtime (done, verified)
- `RangeProduction` (plain C#): income per second = sum of every armed robot's expected income from the existing `ProductionCalculator` (the weapon's own rolled damage and fire rate, robot accuracy, the robot's target). Character training is never applied. Robots without a weapon (or on a locked target) produce nothing.
- Time: a monotonic, unscaled clock (`Time.unscaledTimeAsDouble`); income = rate x ACTUAL elapsed time, so it is frame-rate independent. It runs from `PlayerShootingRange.Update`, so combat pauses, open pages and the character being dead/respawning do not stop it. One gap is capped at 60 s; negative, NaN, infinite or backwards time pays nothing (longer gaps are the business of offline production, 6.5).
- Settling: when the facility changes (weapon assigned/replaced/unassigned, target selected, robot bought, state restored) the time since the last accrual is paid at the PREVIOUS rate before the new rate applies.
- Payout: about once per second, in whole money units; the fractional remainder stays pending. `Flush()` pays all whole units and is called before every save, so the saved wallet already contains everything earned.
- Saving (still version 3, optional fields): `production {remainder, lastSettledUnixSeconds}` and `statistics {lifetimeEarnings}` inside the shooting range section. Older v3 saves start at zero. Loading restarts the runtime clock, so nothing is paid for the gap and nothing is paid twice; the UTC timestamp is kept for offline production. Invalid numbers load as 0.
- `RangeStatistics` holds lifetime shooting range earnings (more statistics later). `IPassiveIncomeSource` lets the HUD add up every automation facility (only the range exists).
- HUD: a small "Passive income  +2.45/s" line under Money, hidden until the range is bought. Uses the shared money style and `UiFormat` (large numbers). `Hud.uxml` and `Theme.uss` got one label / one class.
- Dev tools: F10 now prints income per second, pending money, lifetime range earnings and each robot's income per second. New `RangeProductionSelfTest` runs at Play start and on Ctrl+F8.
- Not in this task: offline production, facility upgrades, the management page, visuals.

## 2026-12-27 — Phase 6, Task 6.3: robot weapon assignment (done, verified)
- `ShootingRangeFacility.TryAssignWeapon / TryUnassignWeapon` (free). Assigning moves a weapon from the inventory onto a robot; the weapon object keeps its id, rarity, item level, rolls, roll quality and lock (locks follow the weapon id). The equipped weapon cannot be assigned directly; a weapon on a robot cannot be assigned again. Locked weapons can be assigned and unassigned.
- Replacing is one atomic step (`WeaponInventory.TrySwap`): the old weapon takes the new one's inventory slot, so it works with a full inventory. Unassigning needs a free slot, otherwise `InventoryFull` and nothing changes. A damaged state (the same id already in the inventory) is refused with `DuplicateWeaponId` and nothing changes. New `RangeResult` values: WeaponNotFound, WeaponIsEquipped, WeaponAlreadyAssigned, RobotHasNoWeapon, InventoryFull, DuplicateWeaponId.
- Assigned weapons are not in the inventory list and do not use inventory capacity. They stay owned. `WeaponSeller` refuses them (`SellResult.Assigned`, wired through `PlayerWeaponTrading`). Character training is not applied to robots (the dev preview uses the weapon's own rolled stats).
- Saving: optional `weapon` field on each saved robot inside the existing version 3 format (no version bump; older v3 saves have none and load fine). On load, robot weapons are validated like inventory weapons and share one set of loaded ids: a weapon with an unknown type, bad numbers or a duplicate id is NOT given to a robot but kept in `preservedWeapons` and written back on the next save. Locks of weapons on robots are kept.
- Dev tools: Shift+F9 assigns the first inventory weapon to the first robot without one (or replaces the first robot's weapon), Ctrl+Shift+F9 unassigns the first robot's weapon, F10 shows each robot's weapon with a money/s PREVIEW from the 6.1 calculator (no income is paid). Plain F9 still deletes the save but now only with no Shift/Ctrl/Alt held. New `RobotWeaponSelfTest` runs at Play start and on Ctrl+F8.
- Not in this task: passive income, offline production, the management page, automatic assignment/optimization, an "All Owned Weapons" view.

## 2026-12-27 — Phase 6, Task 6.2: facility and ownership (done, verified)
- Shooting range facility rules (`ShootingRangeFacility`, plain C#): unlock (character level 10 + 25,000), lanes, Basic Training Bots, permanent facility-wide target unlocks, per-robot target selection. Each robot needs its own lane; empty lanes are allowed; robots start without a weapon and default to Paper. Lane and robot cost scaling are independent (base x1.5 per additional purchase, first additional at base cost, rounded away from zero). Initial capacity 10 lanes / 10 robots (configurable facility capacities, not game-wide limits). Every purchase checks everything first and spends last, so a failed request changes nothing. Lanes and robots have stable unique ids.
- `ShootingRangeConfig` (asset, all values configurable), `RangeSettings` (validated, clamped), `PlayerShootingRange` (Player component: wallet, character level, target catalog).
- Target armor: optional flat `armor` on targets (Paper 0, Wooden 5, Steel 20). Effective damage per hit = weapon damage - armor, minimum 1 for a valid hit (a weapon dealing under 1 keeps its own damage). `ProductionResult` gains `DamageBeforeArmor` / `ArmorReductionPerHit`. Existing Target Catalog assets: right-click > "Apply Default Armor".
- Saving v3: `SaveData.shootingRange` (null = locked / older save). Migration 2 -> 3 only bumps the version; existing players keep all progression and start with the range locked. Facility, lanes, robots, unlocked targets and selected targets persist; loading never charges money. If the saved facility cannot be restored, saving is switched off so the file is never overwritten. A failing startup load also switches saving off.
- Navigation: `shooting_range` page (placeholder until 6.6) is Locked below the required level with the reason "Requires character level 10 (you are level N)"; `PageAvailabilityHub` + `CompositePageAvailability` route availability per page.
- Dev tools: F10 facility report, Shift+F10 buy next step, Ctrl+F10 unlock next target, Ctrl+Shift+F10 cycle first robot's target (Editor/dev builds only). Self-tests (start of Play and Ctrl+F8): `ProductionSelfTest` (now with armor), `ShootingRangeSelfTest`, `SaveMigrationSelfTest`.
- Not in this task: weapon assignment, passive income, offline production, facility upgrades, visuals.

## 2026-12-27 — Phase 6, Task 6.1: production simulation core (done, verified)
- `Scripts/Automation`: `TargetDefinition` (id, name, health, reward, respawn, unlock cost) and `TargetCatalog` (asset; "Add Default Targets" creates Paper 50 hp / 2 / 2 s / free, Wooden 250 / 15 / 3 s / 10,000, Steel 1,000 / 100 / 5 s / 50,000).
- `ProductionCalculator`: expected-value production of one robot on one target: whole hits to kill (ceil, with a floating point guard), overkill, shots fired = hits / accuracy, time to kill = shots / fire rate, cycle = time to kill + respawn, money per second = reward / cycle. `ProductionResult` (with `MoneyOver(seconds)`, linear in time so online and offline use the same rate), `ProductionModifiers` (hook for facility upgrades, robot bonuses, weapon upgrades; default changes nothing; character training is not part of it), `TargetRanking` (best target for a weapon and robot).
- Dev tools: `ProductionSelfTest` (43 checks against hand-computed values, runs when play starts and on Ctrl+F8), `DevRangeHotkeys` (F8 table for the equipped weapon, Shift+F8 benchmark of all weapons, rarities and item levels).
- No saving, scenes or UI yet (Tasks 6.2 onward).

## 2026-12-27 — Phase 5, Task 5.5: settings, save management and page states (done, verified; Phase 5 complete)
- Save management page (`SavePage.uxml`, `SavePageView`): last successful save time and save format version, automatic saving status, Save Now, Reload Last Save (confirmation that warns about discarded progress), Delete Save (Editor and development builds only, with confirmation). Results come from the real operation: failures show an error, never a success message.
- `GameSaveController`: `SaveNow()`, `ReloadLastSave()` and `DeleteSaveAndSuppress()` return a `SaveActionResult`; new `LastSaveUnixSeconds`, `LastSaveVersion`, `SavingBlocked`, `StateChanged`. Reload reads and checks the save file BEFORE changing the live game; if the file cannot be read nothing changes. A reload that fails part-way switches saving off so the file is never overwritten by a half-loaded game. Save format unchanged (v2). F5 and F9 still work (F5 now reports failures).
- New helpers for reload: `WeaponInventory.Clear`, `ItemLocks.Clear`, `CharacterUpgrades.ResetAll`, `PlayerEquipment.ResetToStarter`.
- Settings page (`SettingsPage.uxml`, `SettingsPageView`) with reusable `SettingsRow` / `SettingsSection`: Audio, Video and Gameplay say "coming later" (nothing to configure yet); Controls lists the shortcuts as a read-only reference.
- Three page states: Available, Locked (real progression requirement, `startsLocked`) and Coming Soon (`comingSoon`, `comingSoonText`). Coming Soon pages show a "Soon" badge, open a shared Coming Soon page, never pause combat and cannot be unlocked. Default pages added: Marketplace, Research, Robots, Statistics (Coming Soon) and Save. `NavigationConfig` context menu "Add Missing Default Pages" updates an existing asset.
- Phase 5 regression audit and play-test checklist: `Docs/PHASE5_REGRESSION.md`.

## 2026-12-27 — Phase 5, Task 5.4: character training and statistics page (done, verified)
- New UI Toolkit page `CharacterPage.uxml` + `CharacterPageView` (presentation only) replacing the temporary IMGUI B shop (`DebugUpgradeShop`, remove its component).
- Statistics: level, XP bar and XP to next level, health, money, damage and fire rate multipliers, equipped weapon, base weapon DPS and DPS with training (shown separately).
- Training: upgrade cards generated from the upgrade definitions (name, description, level, current and next-level bonus, cost, Buy). Disabled when unaffordable or maxed; refreshes right after buying and when money changes. Clearly labelled as permanent character upgrades, not weapon upgrades. Purchase logic, costs and scaling unchanged.
- `CharacterUpgradeDefinition.description` (optional; an automatic description is used when empty). `WeaponController.DamageMultiplier` / `FireRateMultiplier` are now public so the UI reuses the real calculation.
- `PageDefinition.alternateShortcut`: a page can have a second key. Character page: C and B. Page content scrolls itself.
- Bulk buying (x5, x10, x100, Max), categories, new upgrade types and weapon upgrades are intentionally not implemented.

## 2026-12-27 — Phase 5, Task 5.3: inventory and equipment page (done, verified)
- New UI Toolkit page `InventoryPage.uxml` + `InventoryPageView` (presentation only) replacing the temporary IMGUI I panel: equipped card (base DPS and DPS with training, shown separately), owned-weapon list with capacity, rarity-colored rows with `[L]` and roll quality %, sort chips, details with roll quality bar, comparison table (green/red with +/- differences), sell value, Equip / Lock / Sell buttons (disabled when unavailable, confirmation for Epic+).
- Plain rules added: `InventorySorter` (display-only sorting: Newest, Rarity, Level, DPS, Roll, Value; ascending/descending; stable, never changes the inventory), `SaleConfirmation`, `WeaponRollQuality` (average of damage and fire rate roll quality, within the weapon's rarity).
- Reusable UI parts: `WeaponListRow`, `UiFormat`, shared styles for cards, buttons, chips, rows and stat tables in `Theme.uss`.
- `PageHost`: the page content area is a plain container; each page layout fills it and scrolls itself. Inventory shortcut `I` is set in the navigation data. `DebugInventoryPanel` is no longer used (remove its component from the Player).

## 2026-12-27 — Phase 5, Task 5.2: sidebar navigation, page switching, combat pause, tooltips (verified by the game director)
- Navigation (data-driven): `NavigationConfig` (list of `PageDefinition`: id, name, category, icon text, shortcut, UXML content, combat behavior, locked flag and hint), `NavigationState` (plain rules), `NavigationController` (keys: Tab collapses, Escape closes the page, optional page shortcuts), `NavigationView` (scrolling sidebar by category, foldable sections, active highlight, locked buttons), `PageHost` (shows the open page; raises PageOpened/PageClosed for page code), `Navigation.uxml`, more styles in `Theme.uss`.
- `IPageAvailability` / `DataPageAvailability`: where future unlock rules plug in; locked pages are greyed and explain why in a tooltip.
- `TooltipController`: reusable `Register(element, () => text)` tooltip.
- `CombatPause` (Core): pauses arena combat without Time.timeScale. Player movement and shooting (`PlayerController.InputEnabled`), `EnemyController`, `EnemySpawner` (pending spawns are pushed back by the paused time) and `Bullet` respect it. Production, saving and the UI keep running. Each page chooses PauseCombat (default) or ContinueCombat.
- HUD moved right (left: 300px) and the temporary I panel moved right (x=330) to clear the sidebar. The B and I panels keep working and use no navigation keys.

## 2026-12-27 — Cleanup
- The old prototype `Pistol` WeaponConfig asset is no longer used (weapons come from WeaponDefinition assets since 4.3) and can be deleted. Leftover cleanup list: `WeaponConfig.cs`, the four IMGUI HUD label scripts (`DebugHealthLabel`, `DebugRespawnLabel`, `DebugMoneyLabel`, `DebugLevelLabel`).

## 2026-12-27 — Phase 5, Task 5.1: UI foundation and combat HUD (verified by the game director)
- UI Toolkit adopted as the primary UI technology. Added `Assets/Game/UI/USS/Theme.uss` (shared colors, sizes, spacing, bars, panels) and `Assets/Game/UI/UXML/Hud.uxml`.
- Added UI scripts: `HudView` (health bar, level/XP bar, money, equipped weapon with rarity color, respawn countdown; reads gameplay state, changes nothing), `StatBarView` (reusable bar), `UiToolkitSetup` (applies the theme to any document, makes display-only layers non-interactive), `UiToolkitPointerGate` (tells gameplay when the mouse is over clickable UI, so it never fires the weapon).
- The old IMGUI labels (`DebugHealthLabel`, `DebugRespawnLabel`, `DebugMoneyLabel`, `DebugLevelLabel`) are replaced by the HUD; remove their components from the Player. The script files are removed in a later task. The B shop and I inventory panels remain until 5.3 and 5.4.

## 2026-12-27 — Phase 4, Task 4.5: saving inventory, equipment and locks (verified by the game director; Phase 4 complete)
- Save version 2 (`SaveData.CurrentVersion = 2`): `inventoryWeapons`, `equippedWeapon`, `lockedWeaponIds`, `preservedWeapons`. `SaveMigration` upgrades version 1 files (no data lost; the new fields start empty, the starter pistol is used).
- Added Saving: `SavedWeapon` (exact rolled values, rarity as its permanent number), `WeaponSaveMapper` (convert and validate).
- `GameSaveController` captures and restores weapons, the equipped weapon and locks. Entries that cannot be loaded (unknown type or rarity, bad numbers, duplicate id, no room) are kept in `preservedWeapons` and written back on every save, and retried on each load. Locks are saved only for weapons that still exist.
- Ground pickups are not saved.

## 2026-12-27 — Fix: pink loot pickups in Windows builds
- Cause: runtime-created primitive cubes use Unity's built-in default material, whose shader is not available to a URP build (magenta). The editor hid this.
- `LootSpawner` now takes a `Pickup Material` (URP Lit asset) and applies the rarity color with a `MaterialPropertyBlock` (no per-pickup materials). Logs a warning if the material is missing.
- Verified in a Windows build by the game director: gameplay, loot, equipping, selling and locking work.

## 2026-12-27 — Phase 4, Task 4.4: selling and locking (verified by the game director)
- Added Inventory: `SellValueConfig` (base sell value per rarity, item level growth 1.15, confirmation threshold Epic), `ItemLocks` (locked weapon ids, independent of where the weapon is), `WeaponSeller` (the single sell rule: refuses equipped and locked weapons, removes before paying), `PlayerWeaponTrading` (scene wrapper). `PlayerInventory.Locks`.
- Reworked temporary `DebugInventoryPanel`: Equip / Lock / Sell buttons, sell value display, `[L]` marker, confirmation click for Epic+ (reset on selection change or closing the panel). Button clicks are queued and applied in `Update` so the list never changes mid-draw.
- Lock state is not saved yet (Task 4.5). No salvaging, bulk or automatic selling.

## 2026-12-27 — Phase 4, Task 4.3: equipping a primary weapon (verified by the game director)
- Added Inventory: `EquipmentSlots` (primary weapon slot, separate from the inventory list), `WeaponEquipper` (swap rule, works with a full inventory, rolls back on failure), `PlayerEquipment` (starter weapon: Common item level 1, average-roll Pistol; caches base stats).
- Added Weapons: `WeaponStats` (base vs effective stats, Dps = damage x fire rate, `WithMultipliers` returns a new value), `WeaponComparison` (Better/Worse/Same). `WeaponGenerator.GenerateWithQualities`. `WeaponDefinition.bulletPrefab`.
- `WeaponController` now fires the equipped weapon: base stats x character training, recalculated every frame. The fire rate limiter stays on the controller, so swapping cannot reset the cooldown. `WeaponConfig` is retired (unused).
- Reworked temporary `DebugInventoryPanel`: select a weapon, comparison table (green/red), Equip button, scaled with screen height. Added `UiTheme` (shared colors and scale).
- Equipment is not saved yet (Task 4.5).

## 2026-12-26 — Phase 4, Task 4.2: loot drops and simple inventory (verified by the game director)
- Added Loot: `LootTableConfig` (drop chance 5%, item level, weapon weights), `LootSpawner` (one per scene; rolls drops, makes cube pickups), `LootPickup` (collect by walking near; expires after 600 s by default).
- Added Inventory: `InventoryConfig` (capacity 50), `WeaponInventory` (plain C#), `PlayerInventory`.
- Added Weapons: `WeaponCatalog` (all definitions + generation config; id lookup and rarity colors).
- Added temporary `DebugInventoryPanel` (I key) and dev-only `DevLootHotkey` (F7 drop one, Shift+F7 drop ten).
- `EnemyConfig.lootTable`; `EnemyController` asks the `LootSpawner` for a drop on death.
- `UiPointer` reworked so several panels can report the mouse being over them (`ReportOver()`); `DebugUpgradeShop` updated. Inventory is NOT saved yet (Task 4.5).

## 2026-12-26 — Phase 4, Task 4.1: weapon data foundation (verified by the game director)
- Added Weapons: `Rarity` (7 tiers, permanent ints), `WeaponCategory`, `WeaponDefinition` (ScriptableObject per weapon type), `WeaponGenerationConfig` (rarity table: drop weights, roll ranges, colors; item level growth), `WeaponInstance` (immutable rolled weapon with GUID), `WeaponGenerator` (plain C#, injectable `IRandomSource`).
- Added Utilities: `IRandomSource`, `SystemRandomSource`.
- Dev-only: `DevWeaponHotkeys` (F4 one weapon; F6 100k rarity rolls; Shift+F6 1M) and `RarityRollSimulator` (summary only, no instances).
- No gameplay change: combat still uses the existing Pistol WeaponConfig. No drops, inventory or equipping yet.

## 2026-12-26 — Phase 3, Task 3.1: character XP and levels
- Added Progression: `ILevelCurve`, `LevelCurveConfig` (baseXp 100, growth 1.12, max level 100 — preliminary), `CharacterLevel` (plain C#; total XP is saved, level derived), `PlayerCharacterLevel`.
- `EnemyConfig.xpReward` (Grunt 5); `EnemyController` grants XP on death.
- `SaveData.totalXp` added (save version stays 1; older saves load with 0 XP). `GameSaveController` saves/loads it.
- Added temporary `DebugLevelLabel` and dev-only `DevXpHotkey` (F3).
- Assets: LevelCurveConfig; Player has PlayerCharacterLevel + DebugLevelLabel; Grunt xpReward 5. Verified by the game director (XP, levels and save/load work).

## 2026-12-26 — Phase 2, Task 2.7: saving
- Added `com.unity.nuget.newtonsoft-json` 3.2.1 to Packages/manifest.json.
- Added Saving: `SaveData` (version 1), `SaveMigration`, `SaveService`, `SaveConfig`, `GameSaveController`, dev-only `DevSaveHotkeys`.
- `Wallet.SetBalance` added for loading.
- Assets: SaveConfig; Player has GameSaveController; DevTools has DevSaveHotkeys. Verified by the game director.
- Dev tool symbols changed from the deprecated `DEVELOPMENT_BUILD` to `DEBUG`; `SaveData` no longer marked `[Serializable]`.
- Shop panel no longer blocks movement: new `UiPointer` (Utilities) stops the weapon firing while the mouse is over the panel.

## 2026-12-26 — Phase 2, Task 2.6: character training upgrades
- Added Progression: `CharacterStat`, `CharacterUpgradeDefinition`, `CharacterUpgrades`, `PlayerCharacterUpgrades`.
- `WeaponController` applies character damage and fire-rate multipliers to any equipped weapon.
- `PlayerController` input is now blocked via `BlockInput`/`UnblockInput` (replaces the `InputEnabled` setter); `PlayerDeathHandler` updated.
- Added temporary `DebugUpgradeShop` (B key).
- Assets: DamageTraining and RapidFire character upgrade definitions; Player has PlayerCharacterUpgrades + DebugUpgradeShop. The Editor wiring was done by Claude Code through the Unity plugin; verified by the game director in Play Mode.

## 2026-12-26 — Phase 2, Task 2.5: money
- Added `Wallet`, `PlayerWallet` (Economy), `NumberFormatter` (Utilities), `DebugMoneyLabel` (temporary UI), `DevMoneyHotkey` (F2, dev only).
- `EnemyConfig.moneyReward` (10); `EnemyController` pays the reward to the player's wallet on death.
- Assets: Player has PlayerWallet + DebugMoneyLabel; a `DevTools` object (tag EditorOnly) with DevMoneyHotkey.
- Verified by the game director in Play Mode. Money is not saved yet.

## 2026-12-26 — Phase 2, Task 2.4: death, respawn, enemy respawning
- Added `PlayerDeathHandler` + `RespawnConfig` (Player): input disabled on death, respawn after configured delay (5s) at a spawn point with full health; no progression loss.
- `PlayerController.InputEnabled` added; `WeaponController` respects it; `Health.RestoreFull()` added.
- Added `EnemySpawner` + `EnemySpawnerConfig` (Enemies): keeps N enemies alive (3), replacement delay (2s), min distance from player, rectangular spawn area.
- Added `DebugRespawnLabel` (temporary IMGUI countdown). Replaced deprecated `FindFirstObjectByType` with `FindAnyObjectByType`.
- Assets: RespawnConfig, EnemySpawnerConfig, PlayerSpawn and EnemySpawner objects in Arena.
- Verified by the game director in Play Mode.

## 2026-12-26 — Phase 2, Task 2.3: enemy and player health
- Added Enemies: `EnemyConfig` (ScriptableObject: health, speed, melee damage, attack rate, range) and `EnemyController` (kinematic Rigidbody; walks straight at the player, faces it, melee attacks) in Assets/Game/Scripts/Enemies (namespace `InfinityForge.Enemies`).
- `Damageable` can now be initialized with a max health from a config and ignores damage once dead.
- Added `DebugHealthLabel` (temporary IMGUI health readout, Assets/Game/Scripts/UI).
- Assets: Grunt EnemyConfig, EnemyRed material, Enemy prefab; Player has a Damageable (100 health, not destroyed on death).
- Verified by the game director in Play Mode. Player death handling is not implemented yet (Task 2.4).

## 2026-12-26 — Phase 2, Task 2.2: pistol shooting
- Added Combat: `Health` (plain C# rule, double values) and `Damageable` (scene wrapper) in Assets/Game/Scripts/Combat (namespace `InfinityForge.Combat`).
- Added Weapons: `WeaponConfig` (ScriptableObject: damage, shots per second, bullet speed, range, bullet prefab), `Bullet` (self-moving projectile with sphere sweep), `WeaponController` (hold left mouse to fire), `FireRateLimiter` (pure rule) in Assets/Game/Scripts/Weapons (namespace `InfinityForge.Weapons`).
- Assets: Pistol WeaponConfig, Bullet prefab, a stationary Target cube in Arena.
- Verified by the game director in Play Mode: hold-to-fire, bullets travel, target dies after 3 hits.

## 2026-12-26 — Phase 2, Task 2.1: movement, camera, aiming
- Added `PlayerController` (WASD/arrow movement via Input System, mouse aiming on a ground plane), `MovementMath` (diagonal-safe velocity), `PlayerMovementConfig` (ScriptableObject: move speed, gravity) and `FollowCamera` in Assets/Game/Scripts/Player (namespace `InfinityForge.Player`).
- Arena scene: added Floor plane, Player capsule (CharacterController) with a nose cube, camera follow.
- Verified by the game director in Play Mode: movement and aiming work.

## 2026-12-26 — Phase 1: foundation
- Created Unity 6000.7.0f1 URP project (Universal 3D template).
- Initialized Git with Git LFS and a Unity .gitignore; pushed to private GitHub repository.
- Added `com.unity.pipeline` 1.2.0 and project-local `unity-pipeline` skill for Claude Code.
- Added project documentation (CLAUDE.md, README.md, Docs/*) and the Assets/Game folder skeleton.
- Added scenes `Bootstrap` (build index 0) and `Arena` (renamed template SampleScene) in Assets/Game/Scenes.
- Added `Bootstrap.cs` (Assets/Game/Scripts/Core): loads the Arena scene on start.
- Verified: Play Mode works (Bootstrap -> Arena, no Console errors) and a Windows build succeeds and runs.
- No gameplay code exists yet.

---
## Phase 7 - Character progression and RPG systems (IMPLEMENTED, NOT compiled or run)
See `PHASE7_PROGRESSION.md`. Added: stat engine, 12 attributes, level cap 120 with new XP curve, crits, defense, regeneration, rarity weighting, 12 active + 18 locked skills, 51 talents, respecs, Character tabs, Skills and Talents pages, point badges, unified weapon comparison, save v4 with backup and migration, automation integration, dev panel (Ctrl+F3), balancing report and arena simulator, regression test "Progression (Phase 7)". Unverified: everything runtime (see `PHASE7_TESTS.md`).

- Phase 9 (uncompiled): industry pages (Materials, Salvaging, Crafting, Mining, Manufacturing, Research, Automation), offline Industry summary, Ctrl+F9 dev tools, IndustrySelfTest, balancing report, navigation entries.

## Phase 9.1 - Industrial UI and Usability Refinement (IMPLEMENTED, NOT compiled or run)
See `PHASE9_1_UI.md`. Build-once pages with live bindings (fixes the Materials scroll lag/jump), procedural material icon catalog, rewritten Materials/Crafting/Salvaging/Mining/Manufacturing/Research/Automation pages, locked-facility screens with procedural previews, production chain view, auto-collect wording fix, default bulk salvage rarity Common, Automatic Reload hidden, dev presets and two new self-tests.

## Phase 10 — Extended Progression, Equipment, Pets, Collections, Achievements and Endgame (implemented, NOT compiled or run)
- New: ten-slot equipment (armour, accessories, six sets, secondary weapon with switch key), 31 pets, bestiary mastery, 11 collection categories, ~270 achievements, titles, statistics page, shop, inventory expansions, consumables, 18 challenges, endgame milestones.
- New pages: Equipment, Pets, Bestiary, Collections, Achievements, Statistics, Shop, Challenges, Endgame (IndustryPagesView partials).
- Save version 6 -> 7 with migration (`extended` section). Dev tools Ctrl+F6. Self-test `ExtendedSelfTest` in the regression suite.
- Not done: armour visible on the 3D player; Blender assets for armour/pets. See `PHASE10_EXTENDED.md` section 13.

## UI/UX overhaul (written, not compiled)
New `UiCards` component library; rebuilt Equipment, Pets, Shop, Collections, Achievements (tracking), Challenges (survival 0 s display fixed), Milestones (renamed from Endgame, title picker), Statistics overview, Bestiary detail; HUD effects strip and achievement tracker; nav accent/Pets badge; `UiOverhaulSelfTest`. See `UI_OVERHAUL.md`.

## Phase 11 (written, not compiled or run)
- World: 7 new playable dimensions, 63 arenas (71 total), 21 bosses (29 total), dimension atmosphere, `WorldExpansion.cs`, Dimensions page redesign, dimension-aware Arenas page. Item-level cap 100 -> 270.
- HUD bottom-left clipping fixed at layout level; optional HUD components; graphics settings; key rebinding; statistics labels.
- Blender: `kit_dims.py` (322 dimension pieces, dry-run verified), generated `DimensionMaterials.cs`, menu 3h.
- Tests: `Phase11SelfTest`, updated `WorldSelfTest`, progression report. Details and gaps: `PHASE11_WORLD_EXPANSION.md`.

### Phase 11 block 3 (written, not compiled or run)
- Bosses: 6 new reusable moves, enrage, barrier + vulnerability window, per-boss move lists for the 21 new bosses, self-test.
- Audio: 7 new sound effects, 7 per-dimension ambience loops; ambient particle styles per dimension.
- Items: Blender item kit (54 models), Unity material/menu 3j, ItemModels + ItemPreviewService, pet models in the arena and pet portraits.
- UI: scroll-position memory, Materials grid layout fix, tile/row/bar/node containment CSS, tooltip placement, procedural dimension landscapes.
- Balance: geometric gear growth above item level 100, damage exponent 0.30, ProgressionModel simulator.
- Tools: benchmark suite "Dimensions", UiLayoutAudit (Ctrl+F10), recipe-cycle exploit test.
- Fix: boss completion text no longer says Wasteland is not playable.
