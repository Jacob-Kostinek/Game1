# Phase 11 progress checklist (resume file)

Legend: [x] implemented in code (NOT compiled/run unless stated), [~] partial, [ ] not started, [L] needs your local Unity/Blender verification.
Updated at the end of each work block. Detail: PHASE11_WORLD_EXPANSION.md.

## Block 1 (first pass)
- [x] 7 dimensions / 63 arenas / 21 bosses data, atmosphere, Dimensions page, Arenas page per dimension
- [x] HUD safe area, optional HUD parts, graphics settings, key rebinding, statistics labels
- [x] Blender env kits (322 pieces, python dry-run executed OK)

## Block 2 (this block) - see bottom for status as it progresses

## Block 2 status (all UNCOMPILED / UNRUN; nothing measured)
Legend as above. "Code" = written and brace-balance checked only. Python Blender dry-runs were EXECUTED (geometry + validation, no Blender).

### Done in code
- [x] Save Management: autosave "Off" was the dev-session lock (benchmark/dev tools block saving for the session; your save file is untouched). Text now reads "Paused this session (developer tools in use...)".
- [x] Enemy anti-stuck navigation (ArenaEnemy.TrackProgress: flow-field fallback + nudge to nearest walkable cell; obstacle probe radius 1.1).
- [x] Boss exclusive materials: 21 trophies (one per new boss), only dropped by that boss; break-down recipes (trophy -> 6 Rare..Legendary fragments).
- [x] Dimension resources: 14 raw materials, 7 refined (Refinery recipes), forge recipes (4 refined -> 3 fragments, Rare..Mythic by dimension), drop rules by dimension arena range, icons mapped.
- [x] 7 dimension armour sets (35 pieces) that drop from the dimension's first arena upward; 14 dimension pets (7 species drops, 7 ruler drops).
- [x] Enemy damage exponent lowered 0.8 -> 0.25 (WorldExpansion.DamageExponent); tables in PHASE11_WORLD_EXPANSION.md recomputed; survivability diagnostic added to the progression report.
- [x] Blender scripts: 42 dimension enemy variants + 21 unique boss models (kit_chr_dims.py, scripts/chr_dims_kit.py; dry run RESULT OK 63 assets). Unity: menu 3i, rig layout, character materials, registry list, ArenaEnemy picks boss model > dimension model > Grasslands model.
- [x] Material piles on the ground use low-poly shape meshes (MaterialPileMeshes) instead of cubes.
- [x] Modular armour on the player (PlayerArmorVisuals): helmet/chest/gloves/legs/boots shells follow animated parts; set colour + 4 set silhouettes.
- [x] Phase11SelfTest: +3 tests (dimension drops/recipes, boss trophies/models, sets/pets).
- [x] Sidebar: collapsed icon-only mode existed (84 px, tooltips, nav badges); HUD already measures the sidebar inset. No new work needed beyond the checks in the testing list.

### Partial / not done
- [~] Ore/material models: ground piles done in code; no Blender ore-node or loot models were made (mining visuals still icons).
- [~] Equipment/accessory/pet models: pets and armour are procedural primitives, no Blender models; accessories (rings/amulets) have no body visual.
- [~] UI redesign of the management pages: not redone in this block (the earlier Comprehensive UI Overhaul stands). Needs your screenshots after compile to target real layout problems.
- [ ] Boss mechanics beyond the existing phase/move system; extra arena hazards; new enemy behaviours (species stay 6, per-dimension names/models/colours only).
- [ ] Audio additions (no music, no new sounds), environmental effects per dimension, loot presentation upgrades.
- [ ] Item-level cap review: only a survivability diagnostic and the damage exponent change. Weapon 1.10^ilvl vs gear +5 % per ilvl vs level cap 120 still need local data (use the progression report).
- [ ] Simulator extension to estimate fresh -> endgame progression; benchmark extension for 8 dimensions; responsive-UI test utilities.
- [ ] Exploit audit beyond the recipe checks made here (fragment sources capped at Mythic/Legendary; one-directional recipes).

### Local verification needed (user)
1. Open Unity, let it compile; paste the Console errors back.
2. Window menu: Infinity Forge > Assets > Pipeline > 3h Generate dimension kits, then 3i Generate dimension enemies (needs Blender configured as before), then Infinity Forge > Phase 8 > Create or Update World Registry.
3. Run Ctrl+F8 regression suite; read Phase 11 lines.
4. Play: Wasteland arena visuals, enemy models per dimension, boss models, loot piles, armour visuals (check offsets), drops of dimension materials, Save page text.

## Block 3 status (consolidated pass; ALL UNCOMPILED since the last clean compile, NOTHING run, NOTHING measured)
Status words: Implemented = written in code, brace-balance checked only. Local verification = needs your Unity / Blender. Python Blender dry runs were executed (geometry + validation, no Blender).

| Area | Status | Notes |
|---|---|---|
| 1 Management UI overhaul: bug fixes | Implemented, local verification | Grid tiles grow with content (no icon/name/qty overlap); Materials grid width re-laid out on viewport geometry + first layout pass (distortion after navigating away); scroll offsets of every Industry/Phase-10 page survive structural rebuilds and page navigation (SaveScroll/RestoreScroll in IndustryPagesView; reset on tab switch); tooltips never cover the pointer, hide on wheel; bar labels: left text shrinks, number never; node/row text clipped with ellipsis (Theme.uss "PHASE 11 hardening" section). I could not look at the pages: root causes are from reading code, not from screenshots. |
| 1 Management UI overhaul: layout/artwork | Partially implemented | Dimension landscapes (DimensionArt, procedural illustration) on the Dimensions cards/detail and a per-arena strip on the Arenas page; pet cards show a rendered 3D pet portrait (ItemPreviewService) when the pet models exist. NOT redone: character preview/equipment thumbnails on Character/Equipment (rings/amulets), per-page redesigns of Skills, Talents, Shop, Research, Automation, Statistics, Settings, Save beyond earlier phases. Not done is not hidden: the earlier UI overhaul stands for those pages. |
| 2 Visual assets | Implemented in Blender scripts (dry run OK 54 assets), local verification | kit_items.py: 9 ore deposits, 6 material forms (tinted at runtime), 22 boss trophies, 7 pet shapes, ring/amulet, 4 mining and 4 manufacturing equipment models. Unity: ItemMaterials, menu 3j, ItemModels (tinting + cache), ItemPreviewService. Pets use the new models in the arena when generated (fallback: old primitives). NOT wired: ore deposits in the Mining facility view (still Painter2D), trophy models on the Bosses page, equipment thumbnails for rings/amulets, enemy/boss portraits, per-material models in the Materials page (icons stay). Armour shells unchanged (offsets still unverified). |
| 3 Dimension / arena presentation | Partially implemented | Per-dimension ambient particles (7 styles, existing pooled system), per-dimension procedural ambience loops (7), landscape illustrations. NOT done: boss-arena-specific lighting, minimap tint per dimension, extra landmark pieces beyond the existing 322-piece kits. |
| 4 Unique boss mechanics | Implemented, local verification | 6 new reusable moves (Meteors, Spiral, Barrage, Cross, Leap, Barrier) + enrage + barrier vulnerability window; 21 bosses each have their own move list (Identity table), Bosses page text lists the moves; self-test checks distinct sets and phase order. Grasslands bosses: only Heart of the Wild gets enrage; their move sets are unchanged. Readability from the normal camera is NOT verified. |
| 5 Audio / presentation | Partially implemented | New sounds: boss enrage/barrier/leap/barrage, achievement, pet strike, material pickup; 7 dimension ambience loops (cross-faded). Existing sounds already covered weapons, impacts, deaths, loot, craft, research, level up, UI. NOT done: music, per-weapon-class variants beyond 3, pet idle sounds, facility ambience beyond the Range hum, animation/VFX upgrades. |
| 6 Balance | Implemented, NOT playtested | Gear value growth geometric above item level 100 (unchanged up to 100, so existing saves keep their values), enemy damage exponent 0.30. Details and before/after in BALANCING.md. |
| 7 Simulator | Implemented, NOT RUN | World/Dev/ProgressionModel.cs (5 strategies, 12 checkpoints, seeded). It is a model with stated assumptions, not a playtest. Run it from the World dev tools report and read the Findings block. |
| 8 Exploit audit | Partially done | Code read: boss first-clear (one payment per encounter, flag set in RegisterBossDefeat), salvage/sell protection (equipped/locked/robot), trophy recipes one-directional. Added automated test: no recipe cycle returns >= 1x. Fixed a stale boss text. NOT audited: offline settlement duplication, automation settlement, stat stacking across 20 bonus sources (no new finding, no proof). |
| 9 Performance / responsive tools | Implemented, NOT RUN | Benchmark suite "Dimensions" (atmosphere + particles per dimension), UiLayoutAudit (Ctrl+F10: pages x scales x density, overlap/clipping candidates). Nothing measured: PERFORMANCE_BASELINE.md stays NOT MEASURED. Enemy-model cost per dimension, boss fights, 71-arena transitions, pooling/subscription review: NOT done. |
| 10 Checklist | This table | |

### What you need to do locally (exact steps)
1. Open Unity, wait for compile, paste the Console errors. 
2. Tools > Infinity Forge > Assets > Pipeline: 3h (dimension kits), 3i (dimension enemies, already done), NEW 3j (item models); then 4 Build missing prefabs + validate; then Infinity Forge > Phase 8 > Create or Update World Registry (so pets can find Item_Pet_*).
3. Ctrl+F8 regression suite; expect the two earlier failures fixed, new Phase 11 tests (boss moves, recipe cycles) to pass; paste any FAIL.
4. Ctrl+F10 (UI layout audit) then open persistentDataPath/ui_layout_audit.txt and send me the candidates.
5. Benchmarks: run suite "Dimensions" (Tools menu as before).
6. Run the progression report from the World dev tools and send ProgressionModel output.
7. Play: Materials grid/scroll, tooltips, pets in the arena, boss moves in Wasteland+, dimension ambience.
