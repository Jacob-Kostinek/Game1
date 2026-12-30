# Roadmap

Status key: [ ] not started · [~] in progress · [x] done
Full detail: GAME_DESIGN.md section 51. Each phase is split into small tasks; one task at a time.

- [x] Phase 1 — Project foundation (completed 2026-12-26)
- [x] Phase 2 — Core combat prototype (completed 2026-12-26)
  - [x] 2.1 Movement, camera, aiming
  - [x] 2.2 Pistol shooting and a damageable target
  - [x] 2.3 One enemy type that chases and attacks; player health
  - [x] 2.4 Player death/respawn (5s) and continuous enemy respawning
  - [x] 2.5 Money rewards and a basic money display
  - [x] 2.6 Permanent character training upgrades (Damage Training, Rapid Fire) and a temporary shop
  - [x] 2.7 Basic saving (versioned JSON)
- [x] Phase 3 — Economy and saving (completed 2026-12-26)
  - [x] Money, enemy rewards, purchasing, character training upgrades, persistent save data (done during Phase 2 tasks 2.5-2.7)
  - [x] 3.1 Basic character experience and levels (XP from kills, level curve in a config asset)
- [x] Phase 4 — Inventory, equipment, and loot (completed 2026-12-27)
  - [x] 4.1 Weapon definitions and weapon instances (id, rarity, item level, rolled stats); three starter weapon types
  - [x] 4.2 Loot: enemy drop tables, rarity rolls, world pickups, simple inventory list
  - [x] 4.3 Equipping a weapon (primary slot) so the player's shooting uses the equipped instance
  - [x] 4.4 Selling items for money; item locking
  - [x] 4.5 Saving inventory and equipped items
- [x] Phase 5 — Hybrid interface (UI Toolkit; completed 2026-12-27)
  - [x] 5.1 UI foundation and combat HUD (PanelSettings, shared theme stylesheet, health / money / level bars)
  - [x] 5.2 Collapsible sidebar navigation and page switching (combat view stays playable)
  - [x] 5.3 Inventory and equipment screen (replaces the temporary I panel)
  - [x] 5.4 Character training and statistics screen (replaces the temporary B shop)
  - [x] 5.5 Remaining management page shells (settings, save management, placeholders for future pages)
- [x] Phase 6 — Automated shooting range (completed 2026-12-27; director decisions in DECISIONS.md)
  - [x] 6.1 Production simulation core (targets, expected-value production calculator, ranking, dev tools)
  - [x] 6.2 Facility and ownership (unlock, lanes, robots, armor, saving v3)
  - [x] 6.3 Robot weapon assignment
  - [x] 6.4 Passive income runtime
  - [x] 6.5 Offline production
  - [x] 6.6 Range management page
  - [x] 6.7A Shooting Range UI and quality-of-life (split panel, tabs, pinned overview)
  - [x] 6.7B Facility upgrades + shared comparison styles + inventory UI fixes
  - [x] 6.8 Visual shooting range (Range View tab)
  - [x] Phase 6 regression check (Docs/PHASE6_REGRESSION.md, confirmed by the director 2026-12-27)
- [ ] Visual development milestone (APPROVED 2026-12-27, Docs/VISUAL_MILESTONE_PROPOSAL.md; V1 scope Docs/V1_PROPOSAL.md approved) (after Phase 6): visual identity, graphical style, reusable UI theme, first polished arena, replace placeholders. Temporary interfaces stay simple until then.
  - [x] V1.1 Foundation: perf overlay + baseline recorder, capture tool + contact sheets, Visual Profiles, Stylized/Outline shaders, Style Lab shell (confirmed done by the director 2026-12-27)
  - [ ] V1.2 Style Lab content: Grassland + Facility test environments, placeholder characters/weapons/effects, stress presets, point/spot lights (IMPLEMENTED 2026-12-27, awaiting the director's Editor test, screenshots and performance reports)
  - [x] Faceted Natural profile experiment (IMPLEMENTED 2026-12-27, awaiting visual comparison)
  - [x] V1.3 UI boards, icons, fonts, P1/P2 palettes, rarity readability, dimension palette boards (IMPLEMENTED and REVIEWED 2026-12-27; P2 + Duotone + Barlow Condensed/Barlow approved; layout/perf tests outstanding, see VISUAL_TESTS_OUTSTANDING.md)
  - [x] V1.4 Camera Lab (implemented as an isolated lab, closeout done; director's manual testing satisfied 2026-12-28; formal reports/benchmarks NOT reviewed; production camera unchanged)
  - [x] V1.5 Final style guide: Docs/STYLE_GUIDE.md (delivered 2026-12-28, awaiting the director's review)
  - [~] V2 Technical Foundation (APPROVED 2026-12-28, Docs/V2_PROPOSAL.md; one subtask at a time, order: V2.0, V2.1, V2.4, V2.5, V2.2, V2.3, V2.6, V2.7)
    - [x] V2.0 Housekeeping (approved by the director 2026-12-28; see Docs/DEV_TOOLS.md)
    - [x] V2.1 Production Visual Foundation (approved 2026-12-28; see Docs/V2_1_VISUAL_FOUNDATION.md)
    - [x] V2.4 Camera Adoption (approved 2026-12-28; see Docs/V2_4_CAMERA_ADOPTION.md)
    - [~] V2.5 Chest Aiming and Projectile Collision (IMPLEMENTED + compiled; defaults decided 2026-12-28: chest 1.0 m, Flat At Muzzle Height; obstacle collision, accuracy and performance tests OUTSTANDING, to be done with the V2.2 kit; see Docs/V2_5_AIMING_COLLISION.md)
    - [x] V2.2 Asset Pipeline CLOSED by the director 2026-12-29 (smoke test, kit generation, prefabs, collision of player and ordinary bullets VERIFIED by the director 2026-12-29; close-out preview tests remaining, see Docs/V2_2_ASSET_PIPELINE_TESTS.md; originally APPROVED 2026-12-28 and IMPLEMENTED; NOT yet compiled in Unity, NOT run in Blender; entire milestone to be tested together before V2.3; see Docs/ASSET_PIPELINE.md, ASSET_STANDARDS.md, V2_2_ASSET_PIPELINE_TESTS.md)
    - [x] V2.3 Production Player and Swarmer Models (CLOSED by the director 2026-12-29: "all of them ran successfully and V2.3 is done"; implemented in one pass; see Docs/V2_3_CHARACTERS.md, V2_3_TESTS.md)
    - [~] V2.6 Presentation Services (EXPANDED by the director 2026-12-29 and IMPLEMENTED in one pass; NOT yet compiled or run in Unity. Pooled effects service, weapon presentation (Pistol/SMG/AR), enemy/obstacle/ground impacts, enemy death, floating damage numbers with 5 display modes, rarity loot presentation, separate persistent VisualPreferences file, Settings page controls, screen shake, reduced flashes/motion, dev diagnostics + self-tests. See Docs/V2_6_PRESENTATION.md, V2_6_TESTS.md)
    - [x] V2.7 Performance Validation and Technical Closeout (CLOSED by the director 2026-12-29 ("V2.7 looks good"); compiled, self-tests pass, damage numbers/benchmark tools reviewed; no benchmark numbers were handed over, so PERFORMANCE_BASELINE.md stays NOT MEASURED. Originally IMPLEMENTED 2026-12-29 in one pass together with the V2.6 damage-number timing fix; NOT compiled or run; NO measured results yet. Dev benchmark tool, scenarios, reports and comparison, cleanup/reload check, regression runner, release-safe frame logger. See Docs/V2_7_PERFORMANCE.md, V2_7_TESTS.md. V3 does not start until the director reviews the results)
  - [x] V3 Production UI Overhaul (CLOSED by the director 2026-12-29 ("V3 looks good"). Implemented in one pass; the director compiled it and reported two compile/warning fixes and two visual fixes (tabs, XP bar), all fixed. The itemised checks in Docs/V3_TESTS.md were NOT individually reported, so they stay unverified; V3 performance is unmeasured. See Docs/V3_UI.md)
  - [x] V4+V5 Character, Enemy and Weapon Visuals (combined milestone, CLOSED by the director 2026-12-29: "V4 and V5 look good" - qualitative approval only; the itemised tests in Docs/V4_V5_TESTS.md and all performance numbers were not individually reported and stay unverified: Docs/V4_V5_VISUALS.md)
  - [x] V6+V7+V8 Environments, Facilities and Visual Polish + revision (combined final visual milestone, CLOSED by the director 2026-12-29: "The V6-V8 revision looks good" - qualitative approval only; the itemised tests in Docs/V6_V8_TESTS.md and all performance numbers were not individually reported and stay unverified: Docs/V6_V8_ENVIRONMENTS.md). The Visual Development Milestone is closed.
- [x] Phase 7 — Character progression and RPG systems (APPROVED by the director 2026-12-29: "Phase 7 looks good" - QUALITATIVE approval only; the itemised tests in PHASE7_TESTS.md, save migration tests and all performance numbers were not individually reported and stay UNVERIFIED. Originally STARTED 2026-12-29, one development pass: unified statistics engine, character levels to 120, 12 attributes, critical hits, defense, regeneration, 30 planned skills (12 active), ~50 talents, respecs, rarity weighting, automation bonuses, Character / Skills / Talents pages, save version 4 with migration, developer tools, balancing report and arena farming simulator. IMPLEMENTED, NOT yet compiled or run in Unity; see Docs/PHASE7_PROGRESSION.md, PHASE7_TESTS.md)
- [x] UI density and layout refinement (APPROVED qualitatively by the director 2026-12-29; itemised tests stay UNVERIFIED) -- original note: (director request 2026-12-29, between Phase 8 and its review: scale 75-150 %, density Compact/Standard/Comfortable, compact upgrade rows, split-panel Arenas, slim scrollbars, global compaction. IMPLEMENTED, NOT compiled or looked at; see Docs/UI_DENSITY.md, UI_DENSITY_TESTS.md)
- [x] Phase 8 (APPROVED qualitatively by the director 2026-12-29: "looks good". Itemised regression tests, save migration tests and performance benchmarks were NOT reported and stay UNVERIFIED) — Dimensions, arenas, enemies, bosses and arena progression (STARTED 2026-12-29 by the director, one pass: 8 dimensions (Grasslands playable), 8 arenas with fixed stats, species/classifications, special spawns, population and 7 upgrades, mastery, 8 bosses, Boss Hunting and Arena Mastery skills, Dimensions/Arenas/Bosses pages, save v5. IMPLEMENTED, NOT compiled, run or measured; see Docs/PHASE8_WORLD.md, PHASE8_TESTS.md. Phase 9 does not start until the director reviews Phase 8)
- [~] Phase 9 — Crafting, Salvaging, Research and Industrial Automation (STARTED 2026-12-29, one pass; see Docs/PHASE9_INDUSTRY.md. Written, NOT compiled, run or measured)
- [ ] Phase 10 — Extended progression
- [ ] Phase 11 — Content, balancing, and polish
- [ ] Phase 12 — Steam preparation and release
- [ ] Phase 13 — Potential multiplayer expansion

## Postponed (still planned, not removed)
Talents, most skills, mining, manufacturing, research, mercenaries, pets, collections, mastery systems, additional bosses, controller support, multiplayer.

## Vertical slice goal (after Phase 2)
Basic inventory, a few weapons, loot drops, one automated robot, passive income, a range-management screen, offline income, and a second arena unlock.


## Camera and combat follow-up tasks (updated 2026-12-28; none started, each needs its own approval)
- Enemy navigation around environmental obstacles (director-confirmed 2026-12-29 as a future gameplay improvement, NOT in V2.2): enemies should navigate intelligently around obstacles, with exceptions for enemy types designed to fly, teleport, phase through objects or destroy obstacles (per-enemy movement capability). Today enemies walk in straight lines through walls. The asset standards already record blocksMovement/height/footprint per asset so a navigation layer can use them.
- Production camera adoption: C1 Tactical + wheel zoom 0.75x-1.5x + ground ring (= V2.4).
- Chest aiming adoption in production (= V2.5; compare flat vs aimed projectiles first; chest height) with the validation tests in CAMERA_DIRECTION.md.
- Production projectile collision: first valid enemy or blocking obstacle, extensible for future weapon mechanics (not implemented).
- Settings page "Camera & Combat" section, persistence of preferences (with the future Settings phase); reticle customisation deferred to that stage.
- Future visual development task: proper dither- or alpha-based environmental prop fading (replaces the lab stand-in).
- Collider aiming is no longer planned for adoption (optional lab experiment only).

- Phase 10 — Extended progression, equipment, pets, collections, achievements, endgame: IMPLEMENTED (uncompiled, untested). Phase 11 not started.

- UI/UX overhaul: implemented, awaiting compile/review (`UI_OVERHAUL.md`). Phase 11 not started.

## Phase 11 - World expansion (code written, not verified)
Done in code: 8 dimensions playable, 71 arenas, 29 bosses, graphics/controls settings, HUD fix. Still open before Phase 12: playtest balance, enemy/boss/item/pet models, page restyles, audio, benchmarks, navigation fix. See `PHASE11_WORLD_EXPANSION.md`.
