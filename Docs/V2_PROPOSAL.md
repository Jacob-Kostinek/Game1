# V2 - Technical Foundation (APPROVED 2026-12-28; implemented one subtask at a time)

## Approved scope and order (director, 2026-12-28)
Milestone approved with **one subtask at a time, each with testing and an approval checkpoint** (the milestone approval is not permission to build everything at once). Task identifiers are kept; the implementation order is:
1. V2.0 Housekeeping  2. V2.1 Production Visual Foundation  3. V2.4 Camera Adoption  4. V2.5 Chest Aiming and Projectile Collision  5. V2.2 Asset Pipeline  6. V2.3 First Asset Slice (Player + Swarmer)  7. V2.6 Presentation Services  8. V2.7 Production Baseline.
Reason for the order: the production camera and aiming direction should be settled before detailed models are built, since the camera perspective influences character, weapon, enemy, animation and environment design. Dependency note: V2.4/V2.5 do not need V2.1, but V2.4's ground ring and the Faceted Natural arena look benefit from V2.1 first; V2.2/V2.3 need V2.1 (shaders/materials). Nothing found that requires a different order. V2.2 starts only after the director confirms the Blender version. A Development Build with a Range View material is needed for V2.7 (open item: assign an Unlit base material to the Range View settings before the first build).
Director refinements: V2.5 must compare flat muzzle-height projectiles against 3D projectiles aimed at the chest-plane point before choosing the production bullet path, keep projectile collision reliable at high speeds and low frame rates, and preserve all weapon stats, damage, fire rate, reload, rewards and balance. V2.4 ground ring defaults: cyan, 50% opacity, 2.4 m; camera controls must not interfere with menus, inventory scrolling, weapon controls or other UI. V2.3: Player (distinctive silhouette, weapon/equipment attachment points, future visible equipment progression) and Swarmer (Grasslands-appropriate, readable in groups, efficient animation, future variants). V2.6: pooled projectile/impact/muzzle/damage-number visuals, centralised intensity, density limits, distance simplification, accessibility, effects independent of gameplay math. V2.7: weaker-hardware validation stays outstanding; 1080p60 primary goal. Restrictions: no economy/progression/automation/save/dimension/weapon-mechanic/UI-redesign/Settings-page/audio/multiplayer changes; permanent progression philosophy unchanged (no prestige, rebirth, ascension or resets).

# Original proposal text (2026-12-28)


Purpose: move from visual experimentation to production. V2 prepares the real game (not the labs) for production-quality assets and for the camera, aiming and projectile direction approved in STYLE_GUIDE.md. It replaces the original milestone's "V2 Technical art foundation" and re-plans the rest of that milestone afterwards.

## Principles
- Each step is a small, approval-sized task: I write code/docs, give exact Editor steps and a test list, you test, then approve the next step.
- Unchanged unless a step explicitly says so and you approve it: combat balance, weapon statistics, economy, automation, progression, save formats, production UI. Gameplay logic stays separate from presentation.
- Dev-only code (labs, overlay, capture, baselines) stays dev-only (`#if UNITY_EDITOR || DEBUG`) and is not expanded for new experiments.
- Honest verification: I cannot run Unity or Blender; your Editor is the first compile and every measurement comes from you. Nothing is claimed verified until you report it.

## Proposed steps
**V2.0 Housekeeping (small, optional first).** Items you already listed: delete obsolete scripts (`DebugUpgradeShop`, `DebugInventoryPanel`, `UiTheme`, `DebugHealthLabel/RespawnLabel/MoneyLabel/LevelLabel`, `WeaponConfig`, after I re-check references), set Company/Product names, re-check the DevTools tag before release builds, assign the Unlit Base Material to the Range View settings. Needs delete permission again.

**V2.1 Production visual foundation.** Promote the approved rendering pieces out of the `StyleLab` namespace into production folders: `InfinityForge/Stylized` + `Outline` shaders, `VisualProfile`, `ProfileApplier`, `VisualIntensity`, `StyleMaterialFactory`; shared material library; URP asset / quality settings review (Forward+, shadows tuned for the C1 view). Apply the Faceted Natural profile to the existing Arena as a proof, with the URP Lit fallback. Gate: Arena renders correctly, all existing self-tests and the Phase 5/6 regression checks still pass, no gameplay change.

**V2.2 Asset pipeline.** Folder structure (`Assets/Game/Art/...`), naming rules, import presets, per-asset-type budgets (triangles, materials, textures), the shared palette / vertex-colour approach, scale and pivot conventions, ASSET_LICENSES workflow, and the Blender pipeline: Python generation scripts under `Tools/Blender`, export to FBX or glTF, Unity import automation. **Needs your installed Blender version first.** Gate: one test prop goes Blender -> Unity -> prefab with correct scale, pivot, material and budget.

**V2.3 First production asset vertical slice.** Player + Swarmer built with the pipeline, replacing their placeholders in the Arena (rigging/animation kept simple: procedural idle/walk motion as in the lab unless you want more). They become the quality benchmark; Brute, Spitter, weapons and loot follow in later steps. Gate: your screenshot review at 1280x720 and 1920x1080, frame-time check.

**V2.4 Production camera adoption (separate approval).** C1 Tactical (65 deg, 20, FOV 45), wheel zoom 0.75x-1.5x and the player ground ring in the real follow camera; values held in data so the future Settings can expose them. Camera behaviour only; aiming unchanged in this step. Gate: your play test plus a frame-time comparison old vs new camera.

**V2.5 Chest aiming + projectile collision (separate approval).** Production aiming moves to the chest plane; projectiles hit the first valid enemy or blocking obstacle through a hit query that returns all intersections sorted by distance (extension point for future piercing, ricochet, explosive, area, chain and energy weapons; none implemented). You decide the open items: flat vs aimed bullet path and chest height. No balance or weapon-stat change; obstacle collision conventions defined for environment assets. Gate: self-tests for the hit query, the validation list in CAMERA_DIRECTION.md (moving, zooming, sizes, groups, obstacles, screen edges), regression of combat, loot and range income.

**V2.6 Presentation services.** Pooled effects service and central `VisualIntensity` available to production systems, the data path for damage numbers (not the full system), and the data model for camera/visual preferences. No Settings page and no new save fields unless you approve a separate preferences file; the Camera & Combat Settings section stays a later stage.

**V2.7 Production performance baseline.** Measure the production scenes in a Development Build (Arena with 60 enemies, Range View with 10 lanes, Facility) at 1080p/720p/1440p/21:9 with the recorder, recorded in PERFORMANCE_BASELINE.md. Plan for weaker hardware (your dev PC is far above the GTX 1050 Ti / 1660 targets): I will ask whether you have a weaker machine to test on.

## Suggested order
V2.0 -> V2.1 -> V2.2 -> V2.3 (assets unblocked) and, in parallel only if you wish, V2.4 -> V2.5 (camera and aiming are independent of art). V2.6 and V2.7 after V2.3. You may instead choose camera/aiming first; the steps do not depend on each other beyond V2.1 -> V2.3.

## Non-goals (not in V2)
Settings page, applying P2/Barlow/Duotone to the production UI (a dedicated UI stage), additional dimensions, new weapon mechanics, aim assist, damage-number or loot-effect production systems, audio, multiplayer, any balance/economy/progression/save change.

## Risks and mitigations
- Combat regressions from V2.5: small steps, self-tests, the existing regression checklists, default behaviour documented before change.
- Pipeline surprises without Blender access on my side: scripts + your Blender run + screenshots loop; one test prop first.
- Performance: the wider C1 view shows more enemies/shadows/effects; measure before and after (V2.4/V2.7), effects stay capped.
- Scope creep into labs: no new lab features; decisions come from production play.

## Decisions I need from you
1. Approve V2 as a whole, or only some steps?
2. Order: assets first (V2.1-V2.3) or camera/aiming first (V2.4/V2.5), or both interleaved?
3. Installed Blender version (and whether it is installed on the dev PC).
4. First production assets: Player + Swarmer (recommended)?
5. Do you have a weaker PC for performance checks?
6. Include V2.0 housekeeping now?
