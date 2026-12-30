# Decisions

Decisions here are approved by the game director and override GAME_DESIGN.md where they differ.

## Technical (approved)
- Unity 6.7 LTS with URP; plain C# for rules, MonoBehaviours for presentation; centralized bootstrap; ScriptableObjects for static data; separate runtime instances for owned equipment; event-driven UI; versioned JSON saves with backups; background simulation for automated facilities; single-player before multiplayer; Git; one task at a time.
- `double` for large incremental values and `long` for XP/kill counts as the initial approach. Document precision limits; no floating-point equality in economy validation; re-evaluate exact integer or other representation as the economy develops.

## Controls and automation
- Hold-to-fire is available from the beginning.
- Player starts with manual movement and aiming.
- Auto reload, auto target, auto loot collection, auto movement and fully automated combat are unlockable progression features.
- Accessibility options are separate from progression-based automation.
- Controller support is postponed.

## Player death
- Respawn after about 5 seconds at a safe location.
- Keep money, equipment, experience, skills, research, facilities and all permanent progression.
- Temporary combat buffs may be lost. A boss encounter may reset on death.
- Automated facilities keep running.

## Offline progression
- Start with a 12-hour maximum, configurable.
- Later, permanent upgrades raise capacity: 12h, 24h, 48h, 72h, 7 days, 14 days (preliminary, configurable).
- Offline production respects resource requirements, storage capacity, efficiency and other restrictions.

## Development process
- Flexible pace, no release deadline.
- Developer testing tools added incrementally, excluded from release builds.
- Balancing profiles: Development, Playtesting, Production.
- Only one AI assistant edits project files at a time.

## Economy (preliminary, 2026-12-26)
- Grunt pays 10 money. First minor upgrade ~250; significant weapon upgrades 1,000+; repeatable upgrades +25% cost per level. All configurable. See BALANCING.md.
- Developer tools are built in the Editor/development builds only (compiled out with #if and objects tagged EditorOnly).

## Progression systems: character vs weapon upgrades (2026-12-26)
- **Permanent character upgrades** (training) are character-wide, benefit every weapon the player equips, are expensive, and do NOT automatically apply to robots.
- **Individual weapon upgrades** (later task) belong to a specific weapon instance, are cheaper (basic weapon damage upgrades start around 250), and travel with the weapon, including when it is assigned to an automated shooting robot. Their cost will scale with item level, rarity and existing upgrade level.
- The current Pistol is only the first prototype weapon, not the player's permanent weapon.
- Character training, weapon upgrades, marketplace, skills, talents, research, automation and arena/dimension progression are separate but interconnected systems.
- Task 2.6 implements character training: Damage Training and Rapid Fire. Bonuses are additive within each upgrade; costs scale 25% per level.

## Permanent rule
- No prestige, ascension, rebirth, or mandatory progression resets. Permanent long-term progression is a fundamental requirement.

## Open questions
- Skill XP totals and time to max all skills.
- How multipliers stack to prevent inflation.
- Manual vs automated farming balance (first clears and exclusive drops stay manual).
- Game name.

## Weapons and loot (2026-12-26)
- Rarity and item level are separate progression factors. Item level is the main power driver (exponential), rarity adds a smaller bounded multiplier. A high level Common from an advanced arena can outperform a low level Legendary.
- Roll ranges of adjacent rarities overlap.
- Rolled stats are permanently attached to the weapon instance and stay separate from character bonuses and future per-weapon upgrades.
- The player starts with only the basic Pistol. SMG and Assault Rifle come from drops or the marketplace later.
- Initial weapon types: Pistol, SMG, Assault Rifle. More added later.
- Bulk rarity simulation (100k / 1M rolls) is a dev tool, to verify rare drop rates.

## Equipment and interface (2026-12-27)
- The player starts with a fixed basic Common Pistol (item level 1, average rolls). The primary weapon slot is separate from the inventory.
- Weapon swapping works with a full inventory, keeps each weapon's id and rolled stats, cannot bypass the shooting cooldown, duplicate items, or stack character bonuses.
- Inventory UI: select a weapon, then press a separate Equip button. A comparison shows name, rarity, item level, damage, fire rate, base DPS (damage x fire rate for now), bullet speed and range, with green/red for better/worse.
- Base weapon stats stay separate from effective stats; character bonuses are calculated dynamically.
- Interface principles and a dedicated visual development milestone after Phase 6 (see ARCHITECTURE.md, ROADMAP.md). Temporary interfaces are not polished before then.

## Selling and locking (2026-12-27)
- Lock state follows the weapon's unique id for its lifetime, is separate from the rolled stats, and is unaffected by equipping. Locked weapons must be protected from manual, automatic and bulk selling, salvaging and accidental destruction; locking never blocks equipping, upgrading or robot assignment.
- Selling shows the value first, refuses locked and equipped weapons, prevents duplicate transactions, and needs confirmation for Epic and higher (configurable). Pending confirmation resets when the selection changes or the inventory closes.
- Selling is one part of the economy; salvaging for materials and robot assignment for passive income come later.

## Build lessons
- Anything created at runtime must reference its materials from an asset (a scene, prefab or settings asset), never rely on built-in default materials: they work in the Editor but turn pink in a URP build.

## Interface technology (2026-12-27)
- UI Toolkit is the primary UI technology for all HUD and management screens. World-space elements may use other Unity UI technologies.
- Phase 5 requirements: gameplay logic separate from presentation; shared stylesheets and reusable components; centralized colors, rarity colors, typography and spacing; different resolutions and aspect ratios; UI never triggers combat actions by accident; keyboard shortcuts keep working; expandable navigation; large-number-compatible displays; reusable tooltips where appropriate.
- Management pages must not stop future passive income or automation. Combat behavior per page is decided later.
- Future systems (skills, talents, pets, marketplace, crafting, salvaging, automation, research, collections, ...) are NOT built in Phase 5, only the navigation architecture is made expandable.

## Navigation and combat behavior (2026-12-27)
- Combat continues normally when only the sidebar is visible. Opening a management page pauses arena combat by default (player, shooting, enemies, spawning, bullets), configurable per page. No global Time.timeScale pause: passive income and automation always keep running.
- Players who unlock automatic combat should later be able to keep farming while managing other pages (use `ContinueCombat` for those pages).
- Pages may be locked behind progression later; the navigation supports locked pages, disabled buttons and unlock-hint tooltips. Requirements are not implemented yet.
- Tab collapses the sidebar, Escape closes the current page.

## Inventory page (2026-12-27)
- The inventory page shows name, rarity, item level, overall roll quality, lock status, damage, fire rate, base DPS, bullet speed, range and sell value. Basic sorting (rarity, item level, base DPS, roll quality, sell value, recently acquired; ascending and descending) is included now; filtering, searching, bulk actions and automatic loot management come later.
- The inventory page pauses arena combat (page default) while production keeps running.

## Character page (2026-12-27)
- Permanent character training is presented as expensive, long-term, character-wide upgrades, clearly separate from (cheaper) future per-weapon upgrades.
- Character stats shown: level, XP, health, money, damage and fire rate multipliers, base and effective weapon DPS. Base weapon stats and effective player stats are shown separately.
- C and B both open and close the character page. Bulk purchase options and upgrade categories are planned for later.

## Save management and page states (2026-12-27)
- Player progression is permanent and can take thousands of hours, so save actions never report success they did not achieve, reload only changes the game after the save file was read successfully, and a reload that fails part-way turns saving off to protect the file.
- Reload warns that progress since the last save is discarded and requires confirmation. Delete Save exists only in the Editor and development builds and also requires confirmation.
- Pages have three states: Available, Locked (real progression requirement) and Coming Soon (not implemented yet; never looks unlockable, never pauses combat).
- Settings only contain things that work. Audio, Video and Gameplay stay "coming later" until there is something to configure.

## Shooting range (2026-12-27, director-approved)
- Unlock: character level 10 and a one-time 25,000 money cost; gives one lane and one Basic Training Bot (no weapon). Paper Target available immediately. All requirements configurable.
- Targets (preliminary): Paper 50 hp / 2 money / 2 s / free; Wooden 250 / 15 / 3 s / 10,000; Steel 1,000 / 100 / 5 s / 50,000. Higher tiers should not be automatically best for every weapon.
- Production: expected value per robot using weapon damage, fire rate, robot accuracy, target health, reward and respawn, with whole shots and overkill. Expandable for reload, critical hits, weapon upgrades, robot bonuses and facility upgrades. Online and offline use the same calculation.
- Each active robot needs its own lane and weapon; robots without a weapon produce nothing. A weapon is in one ownership location at a time (inventory, equipped or robot). Ids, rarity, rolls and locks are preserved; assigned weapons cannot be sold or double-assigned; a full inventory must not lose weapons.
- Character training never affects robots. Individual weapon upgrades will.
- Preliminary expansion costs: extra Basic Training Bot 25,000; extra lane 50,000; accuracy upgrade 5,000; fire rate 7,500; target reward 15,000; target respawn 10,000. Costs, scaling, bonuses and max levels configurable.
- Offline: configurable 12 h cap (upgradeable later); passive production independent of combat and UI, continues while the character is dead; no duplicate offline payouts; settle accrued production before changing weapons, targets or production upgrades; save timestamps and awarded income consistently.
- The visual range is optional and separate: visual bullets and destroyed targets never award money; the whole facility is manageable from the interface.
- Out of scope for Phase 6: energy, maintenance fees, weapon durability, more robot tiers, robot mastery, mining, crafting, research.

## Shooting range facility and ownership (Task 6.2, director-approved 2026-12-27)
- Config: level 10, unlock 25,000, 1 starting lane, 1 starting robot, Basic Training Bot accuracy 60%, extra robot base 25,000, extra lane base 50,000, cost multiplier 1.5 per additional purchase (lane and robot scaling independent), initial max 10 lanes and 10 robots. Maxes are initial facility capacities, not permanent game-wide limits; all values configurable.
- Armor: optional flat armor on targets; effective damage per hit = weapon damage - armor, minimum 1 for a valid weapon hit.
- Ownership: each robot needs its own lane; empty lanes allowed; robots start without weapons and default to Paper; target unlocks are permanent and shared by the facility; robots pick any unlocked target independently; no duplicate facility or target purchases; failed purchases never deduct money or change state; lane and robot ids are stable and persist.
- Navigation: the page shows the level requirement before level 10; from level 10 the purchase interface is reachable even when the player cannot afford 25,000; the facility stays locked until bought.
- Saving: version 3; v2 saves migrate without losing progression and start with the range locked; loading never recharges; failed or invalid migrations never overwrite valid backups.
- Dev tools (F10 family) exist only in the Editor and development builds.

## Robot weapon assignment (Task 6.3, director-approved 2026-12-27)
- Assigned weapons disappear from the regular inventory list and do not count toward inventory capacity; they stay owned and will be shown on the Shooting Range management page (6.6). A later "All Owned Weapons" view (weapons and their locations) is possible; not built.
- One ownership location at a time. Assigning, replacing and unassigning are free. Equipped weapons cannot be assigned directly. Locked weapons can be assigned/unassigned. Id, rarity, item level, rolls, roll quality and lock are preserved. Assigned weapons cannot be sold, salvaged or given to a second robot.
- Unassigning without a replacement needs a free inventory slot. Replacing works with a full inventory (atomic swap); nothing is ever lost or duplicated.
- Personal character training never affects robot production; future per-weapon upgrades will.
- Retrieving weapons from a locked facility is not needed (a bought facility cannot become locked).
- Saving: optional per-robot `weapon` inside version 3; weapon ids stay unique across inventory, equipment and robots; invalid or duplicate saved weapons are preserved aside.
- Later (not built): comparing potential income between weapons and targets on the management page; unlockable automatic weapon assignment and target optimization.

## Passive income runtime (Task 6.4, director-approved 2026-12-27)
- Income is credited in batches about every second (whole money units; fractions are carried and saved), computed from actual elapsed time on a monotonic unscaled clock, independent of frame rate. Uses the existing production calculator.
- Passive income continues during combat, other pages, paused arena combat, and character death/respawn. Character training never affects robots; future per-weapon upgrades will.
- Pending production is settled before any production-affecting change (weapon, target, robot purchase, future facility upgrades), at the previous rate.
- UTC timestamps are kept for offline production, which is NOT awarded until Task 6.5.
- HUD shows "Passive income +x/s" only once the range is bought; it will later show the combined income of all automation facilities.
- Lifetime shooting range earnings are tracked and saved; further statistics (per robot, offline, kills, total automation) come later.

## Offline production (Task 6.5, director-approved 2026-12-27)
- Default cap 12 h (configurable), efficiency 100% (configurable), same calculator and rate as online. Negative elapsed time pays nothing; locked facilities and unarmed robots earn nothing; Reload Last Save never pays offline income; fractional remainders are preserved.
- Absences under 10 s still earn; only the welcome-back panel is skipped. The panel is small and dismissible, shows time away, production time after the cap, total earned, average rate, Shooting Range earnings and whether the cap was reached; it is skipped if nothing was earned; dismissing it never pays. It is built to list more facilities, resources, crafting and research summaries later.
- Lifetime offline shooting range earnings are tracked and are part of (not added to) lifetime range earnings.
- A payout is only final once a save containing wallet, remainder, statistics and timestamp succeeded; crashes, failed saves, repeated initialization, reloads and backup recovery cannot duplicate it.
- Future (not built): permanent offline capacity upgrades (12 h default, then 24 h, 48 h, 72 h, 7 d, 14 d, 30 d). No prestige, ascension or resets with offline production.

## Shooting Range management page (Task 6.6, director-approved 2026-12-27)
- Shortcut G, Automation category, separate from the future Robots roster page. Arena combat pauses while open; passive production continues.
- The page shows overview, purchases with reasons, robot cards, a weapon picker (default: projected income, highest first, with income change and percentage; zero current income handled without dividing by zero) and a manual target selector with the best unlocked target highlighted. No automatic changes.
- All projections use the existing production calculator (robot accuracy and armor) and never modify production state. Rules stay in plain C# / `PlayerShootingRange`; the UI only presents.
- Future (not built): automatic weapon assignment, automatic target optimization, bulk robot management and facility-wide optimization will be permanent progression / research unlocks.

## Shooting Range UI layout (Task 6.7A, director-approved 2026-12-27)
- The Robots tab is a split panel (list left, contextual panel right, independent scrolling, drawer on narrow windows). Internal tabs: Robots, Upgrades, Expansion. Purchasing lives in Expansion; the overview stays pinned on top.
- Escape order: open picker, then drawer, then the page. While a management page that pauses combat is open, the combat HUD is hidden and panels are opaque.
- These are functional UI improvements; the dedicated visual development milestone after Phase 6 remains.

## Facility upgrades (Task 6.7B, approved 2026-12-27, built)
- Permanent, data-driven, no resets. Additive (not compounding) bonuses relative to base values. Production is settled at the old rate before an upgrade applies. Applies equally to online income, offline income and weapon/target comparisons. Character training stays independent of robots. No facility-wide weapon damage upgrade (per-weapon upgrades come later).
- Preliminary values: Target Rewards base 15,000, +5% rewards/level, max 50. Faster Respawn base 10,000, -2% respawn/level, max 25. Robot Accuracy base 5,000, +1 percentage point/level, from 60% to a 95% cap, max 35. Robot Fire Rate base 7,500, +5% fire rate/level, max 50. Lane Capacity base 100,000, +5 max lanes/level, max 8. Robot Capacity base 75,000, +5 max robots/level, max 8. Capacity upgrades are independent and do not add lanes or robots by themselves.
- Cost scaling 1.25x per purchased level for performance upgrades, 1.5x for capacity upgrades. All costs, effects, scaling and max levels are configurable; safe minimum respawn time and accuracy limits are enforced.
- Saving: optional section inside version 3, older saves start at level 0; saved levels above a changed config limit are preserved, not silently destroyed.
- Safe limits chosen: accuracy cap 95% and a minimum respawn time of 10% of base (both configurable).
- The purchase lives in the facility (not the UI) and raises Changed after applying, which makes production settle at the old rate first.
- Not included: energy, maintenance fees, durability, robot mastery, research, more robot tiers, automatic optimization.

## Shared UI meaning of colour (director-approved 2026-12-27)
- Green = beneficial change, red = detrimental change, neutral grey = unchanged, gold = money, blue = selected items and active navigation. Defined once in Theme.uss (`delta--better/worse/same`, `text--money`, accent). Colour follows whether a change is BENEFICIAL (respawn time: lower is green); text always also carries signs and numbers. Rarity colours are separate and are lightened for readability only when too dark.
- Inventory keeps its two-panel layout. Not added: advanced filtering, bulk actions, weapon upgrades, new slots, automatic optimization.

## Tooling notes
- Windows Build Support (Mono) is not listed as a module for 6000.7.0f1. Confirmed 2026-12-26: a standard Windows build succeeds and runs without installing any module (Mono is built in). CoreCLR (experimental) is not used. IL2CPP can be added later for release if wanted.

## Range View (Task 6.8, director-approved 2026-12-27)
- Internal fourth tab on the Shooting Range page, angled overhead camera, basic zoom, no walkable arena. Up to 10 lanes per group (configurable), Previous / Next beyond that.
- Entirely cosmetic: never earns, settles or changes anything; online and offline production keep using the one economic simulation. No new save data. Visual objects update only while the tab is visible. Pooled per group, not per owned lane.
- Visual code lives in its own folder (`Scripts/RangeView`) and namespace; the UI part (`UI/RangeViewTab`) only displays.
- Future (NOT built): walkable / expanding facilities, better robot models and animation, facility environments, clicking a robot to open its details, advanced robot tiers, industrial complexes.
- The visual development milestone is proposed after Phase 6 closes and before Phase 7.

## Visual Development Milestone: approved art direction (director, 2026-12-27)
- Overall proposal approved (Docs/VISUAL_MILESTONE_PROPOSAL.md). Phase 6 complete.
- D1 Mood: stylized low-poly 3D sci-fi fantasy hybrid. Dark sci-fi industrial for the management UI, shooting range, robots and automation facilities. Combat arenas / dimensions are NOT all dark: each dimension eventually gets its own identity inside one consistent art style (reference list only, none built yet): Grasslands, Wasteland, Forgotten Sands, Frozen Realm, Inferno, Cyberworld, Void, Celestial Realm. Unlocking a dimension should feel like entering a different world.
- D2 Assets: hybrid. Prioritise original procedural Blender models, Unity-generated assets, modular low-poly environments, shared materials and palettes, original UI icons and effects, reusable generation scripts (source files and scripts preserved). Commercially licensed assets only when appropriate; NEVER purchase without the director's approval; everything logged in ASSET_LICENSES.md and legal for a commercial Steam release.
- D3 Camera: keep the current camera (offset 0, 14, -9; pitch about 57 degrees; FOV 60) as the starting point. V1 tests alternatives; the gameplay camera is NOT changed until the director approves the comparison. Priorities: combat visibility, enemy readability, mouse aiming accuracy, environment visibility, large groups.
- D4 Outlines / rim light approved, subtle, only for: player, enemies, important interactables, rare loot, selected objects. Avoid excess outlines, bloom, flashing, clutter; the game stays readable with many enemies, projectiles, loot and damage numbers.
- D5 Audio: separate task after V6, with distinct weapon / enemy / hit / death / loot / rare-loot / UI / ambience / music / machinery sounds and configurable volumes. None in V1.
- D6 Shooting Range restyle approved for this milestone (robots, weapons, targets, lanes, industrial floor, lighting, muzzle flashes, hit effects, facility structures). The Range View stays a read-only cosmetic simulation, modular for future expansion; no walkable facilities and no new automation gameplay.
- D7 References (inspiration only, never copied): Risk of Rain 2, The Ascent, Gunfire Reborn, Satisfactory.
- UI: keep the dark management interface, professional consistent theme. Preliminary palette (to be evaluated in V1): background #0F131B, panels #1C2430, borders #344152, accent #3B82F6, currency #F4C542, text #F1F5F9, secondary text #94A3B8, positive #4ADE80, negative #F87171. Preserve rarity colours, shared comparison styles, split-panel layouts, sorting, selection, scrolling and all quality-of-life behaviour. Usability beats looks.
- Performance and scalability (grind-heavy game): object pooling, reusable materials, efficient rendering, configurable effects, limits; measured baselines before and after visual changes. Prepare for extremely fast weapons, large enemy groups, much loot, big damage numbers, hundreds of robots, many facilities, large inventories.
- Accessibility (design for, do not build yet): screen shake, damage number visibility, particle intensity, reduced flashing, bloom intensity, UI scaling, colour accessibility. Every effect system gets one central intensity control point.
- Process: one task at a time, inspect before modifying, gameplay logic separate from presentation, economy and saves untouched, exact Editor instructions, real test results and limits reported, wait for approval. The first polished arena is the quality benchmark for future content.



## V1 decisions (director, 2026-12-27, approval of Docs/V1_PROPOSAL.md)
- Style (PRELIMINARY, final decision only after the Style Lab comparison of all three): Faceted Clean (A) as primary foundation; Industrial Moody (B) for automation facilities and suitable dimensions; selective Toon Bold (C) for character silhouettes, important objects, rare loot, selection indicators. Visual Profile system approved (each dimension its own atmosphere, one consistent art style). Avoid a generic "Unity low-poly demo" look; establish an original identity.
- Characters (preliminary): player = stylized dimensional explorer (futuristic tech, armor, adventure equipment); Swarmer small/fast/recognizable; Brute large/heavy/intimidating; Spitter recognizable ranged with distinct projectile effects. Equipment/armor visible on the player eventually (not implemented).
- Blender: V1 is independent of Blender; the Blender pipeline is established in V2; the director verifies the installed Blender version before then.
- Performance targets (PRELIMINARY, not final Steam requirements): primary 1920x1080, minimum 1280x720, stable 60 FPS (higher refresh where practical); minimum GPU GTX 1050 Ti class, recommended GTX 1660 class; minimum RAM 8 GB, recommended 16 GB. The director supplies actual dev PC specs. 60-enemy swarm approved; stress-test counts (enemies, projectiles, loot, damage numbers) must be configurable. Measure frame time (not only average FPS), CPU and GPU time, draw calls, memory and other Profiler data where available. Never claim unmeasured results.
- Test environments: Grassland (bright, colourful, natural) and Facility (dark industrial, robotics, emissive accents). (Built in V1.2.)
- Shaders: custom Stylized + Outline shaders approved with URP Lit fallback; keep them understandable/maintainable; a shader failure must never break the playable game; custom rendering features isolated from gameplay; no needless shader complexity before the final style is chosen.
- Captures: PNG capture system + contact sheets; kept out of Git in a designated development folder; filenames carry style, camera preset, scenario and resolution; 1280x720 and 1920x1080; consistent camera positions/scene conditions.
- UI/fonts/icons (V1.3): original SVG icons; commercially usable open-licence fonts; prefer adjusted palette P2 for accessibility but show P1 and P2 side by side before finalizing. Compare typography, buttons, navigation, selected/hovered states, progress bars, scrollbars, tooltips, positive/negative comparisons, currency values, disabled controls and all seven weapon rarities. Preserve existing rarity definitions while evaluating readability. Rarer loot should look increasingly distinctive; Divine should eventually feel exceptional, not just another text colour. Document licences/redistribution for every external font, package and asset in Docs/ASSET_LICENSES.md.
- Camera (V1.4): test all five presets; the gameplay camera is not changed until compared; evaluate real aiming behaviour and combat visibility, not only theoretical aim error.
- Accessibility: architecture-ready only (central VisualIntensity: reduced flashing, bloom, screen shake, particle density, damage-number visibility, outline strength, UI scale, colour mode). No settings UI yet.
- Scope: the Style Lab stays isolated from production gameplay and saves. No change to combat balance, character progression, weapon/enemy stats, economy, automation production, save formats or existing gameplay behaviour. The existing game stays playable throughout.

## V1.1 implementation decisions (2026-12-27)
- Style switching uses GLOBAL shader properties (`_IF_Faceting`, `_IF_ToonBands`, `_IF_RimStrength`, `_IF_EmissionScale`, `_IF_OutlineWidth`, `_IF_OutlineStrength`). Every IF material follows the active Visual Profile without being edited, and with no applier running the shaders fall back to neutral values.
- `InfinityForge/Stylized` is URP 17.7 "Simple Lit" (Unity Companion License, shipped with the package) with three marked edits (full include paths, faceted normals, stylized lighting). ShadowCaster/DepthOnly/DepthNormals passes are URP's own. Main light + ambient only in V1.1 (no additional point/spot lights yet).
- No existing gameplay material is switched to the new shaders in V1.1.
- Dev tooling (perf overlay, baseline recorder, capture) starts itself in any scene but only in the Editor and development builds (`#if UNITY_EDITOR || DEBUG`).


## V1.2 decisions (director approval 2026-12-27)
- Environments: Grassland and Facility, same art style but distinct identities; test environments only, not arenas. Characters: Player, Swarmer, Brute, Spitter as preliminary procedural models (silhouette first, readable at the 16.6 m gameplay distance). Weapons: Pistol, SMG, Assault Rifle. Effects: muzzle flash, tracer, hit spark, death burst, loot beam, mock damage numbers. All seven rarities shown in both environments.
- Stress presets Light/Normal/Heavy/Extreme/Stress (10-300 enemies, 25-600 projectiles, 10-200 loot) are testing scenarios, not gameplay requirements; effects are pooled and capped; no visual effect is allowed to sacrifice performance just to show everything.
- Point and spot lights added to InfinityForge/Stylized (profile field Additional Light Strength; 0 = main light + ambient only); URP Lit fallback kept.
- Fair comparison: seeded RNG, fixed 60 Hz sim step, Reset/settle/freeze; "same lighting for all styles" default ON.
- All V1.2 content isolated from the playable game; existing gameplay models are not replaced.
- Dev PC recorded (i7-14650HX, RTX 5060 Laptop, 16 GB, Windows) as far stronger than the preliminary minimums; system requirements stay preliminary until weaker hardware is tested.
- Damage numbers in the lab use IMGUI (upper-bound CPU cost); the real implementation comes in V5.


## 2026-12-27 - Faceted Natural and V1.3 decisions
- **Faceted Natural is a profile, not a shader** (keyword `_IF_SMOOTH` + `_Special` outline property on the existing shaders). Rationale: reuses all lab systems, Faceted Clean unchanged. Status: experiment (SUPERSEDED 2026-12-28: preliminarily approved for natural environments, not mandatory for the whole game).
- **Reserved outlines:** ordinary outline strength 0 in the new profile; the selected auto-target uses the special outline. Occluded-character x-ray outline deferred.
- **Ordinary tracers toned down** and Industrial Moody bloom 0.9 -> 0.5 after combat feedback. Effect limits are visual only (documented in VISUAL_DIRECTION.md).
- **UI boards built at runtime in UI Toolkit** from role-based theme builders (no USS assets), so P1/P2 and font pairings can be shown side by side; icons are original code-defined shapes that can also be exported as SVG; fonts are loaded from `Resources/Fonts` and fall back to the default font.
- **Preferred UI palette: P2** (stronger borders, 6.1:1 accent text, 5.17:1 button text); P1 kept for comparison. Rarity data colours unchanged; text-adjusted tints are a display-only layer.
- **Dimension palette boards use `style = Custom` VisualProfiles** with `environmentEffectIntensity`; nine boards are vignettes, not environments. All values preliminary; final visual decisions in V1.5.
- Comparison markers in the UI boards are ASCII (^ v =) because glyph coverage of the candidate fonts is unverified.


## 2026-12-27 - V1.3 review approvals (director)
- UI palette **P2**, icon style **Duotone**, font pairing **Barlow Condensed + Barlow**, dimension palette boards approved as preliminary. Typography roles and UI/environment direction recorded in VISUAL_DIRECTION.md.
- Faceted Natural verdict remains open pending visual comparisons. (SUPERSEDED 2026-12-28: preliminarily approved for natural environments.)
- The new theme is **not** applied to production UI yet (dedicated UI development stage). Unselected fonts are removed in V1.5.
- Outstanding layout/visual/performance tests are tracked in VISUAL_TESTS_OUTSTANDING.md.
- Production gameplay camera is **not** changed by V1.4; changes only after the director has tested and approved lab settings.


## 2026-12-28 - V1.4 Camera Lab approvals and decisions
- Approved: seven presets as listed, optional aim assist experiment (OFF by default; accessibility assist stays separate from future progression-based auto-targeting/automation), yaw rotation as test only, player zoom range 0.75x-1.5x.
- Camera values are tunable in the lab (pitch, distance, FOV, ortho size, zoom, zoom speed, damping, look-ahead, dynamic zoom, shake) with reset-to-preset. Production player-facing camera settings are NOT implemented yet (future Settings work).
- Camera profile data (`CameraProfile`) exists in the lab as the architecture candidate: recommended per dimension/arena/boss room/facility, never forcing ordinary play; player preferences win. Not wired into the game; keep it small.
- Dynamic zoom must be banded with hysteresis and slow smoothing (no constant zooming); shake is capped and scaled by the accessibility multiplier; off-screen indicators are grouped by direction.
- Camera tests are run single-camera for performance (split view is visual only).
- Production gameplay camera and aiming remain unchanged until the director approves specific numbers.


## 2026-12-28 - Camera direction after Camera Lab review
- Preferred default gameplay camera: **C1 Tactical** (65 deg, distance 20, FOV 45), wheel zoom 0.75x-1.5x, subtle player ground ring. Collider-based aiming is the preferred candidate pending tests (SUPERSEDED 2026-12-28: Chest aiming is preferred). Full text: CAMERA_DIRECTION.md.
- Extra camera features are optional player settings, not defaults. Future "Camera & Combat" settings section (+ Advanced Camera Settings, reset to default, persistence) is recorded, not built.
- Visual/camera settings never touch gameplay math; gameplay-affecting aim assist stays distinct from visual settings and from unlockable automation.
- Production camera, aiming and Settings are unchanged. Applying C1 to production, collider aiming and the Settings page are separate future tasks needing their own approval.


## 2026-12-28 - V1.4 closeout and visual direction decisions
- Obstacle collision in the Camera Lab approved and implemented: ordinary projectiles hit the first valid enemy or blocking obstacle. The query returns all hits sorted so future weapon mechanics (armour penetration, piercing, ricochet, explosive, area, chain, special energy) can be added later without redesign. None are implemented.
- Guided collider-aim test approved (C1 Tactical + Collider). Collider aiming remains the preferred candidate until verified. (SUPERSEDED 2026-12-28: Chest aiming is preferred; the guided test stays available in the lab.)
- Ground ring customisation (enable, opacity, size, colour, reset) approved, kept simple. Reticle customisation deferred to the Settings stage. Prop fading stays the temporary lab stand-in; dither/alpha prop fading is a future visual development task.
- Unselected fonts (Rajdhani, Chakra Petch, Titillium Web) deleted; UI Boards font comparison reduced to the approved pairing + Unity default; Barlow files and licences preserved. Typography stays Barlow Condensed + Barlow.
- **Faceted Natural: preliminarily approved for Grasslands and other appropriate natural environments. It is not the mandatory rendering style for the whole game.** Industrial Moody remains an important direction for automation facilities and suitable dimensions. Each dimension gets its own lighting, shading, materials, atmosphere and environment design; exact rendering parameters keep evolving during production asset development.
- Foundation: clean stylized low-poly 3D, natural character/enemy appearances, detailed intentionally designed environments, minimal outlines, controlled bloom, readable combat effects, distinct environmental identities, consistent quality.
- V1.5 scope approved (STYLE_GUIDE.md, after director feedback on the closeout). After V1.5, a V2 Technical Foundation proposal is presented for approval. Transition from visual experimentation to production-quality assets; do not expand the experimental labs beyond what production decisions need.


## 2026-12-28 - V1.4 final decisions and V1.5 start (director)
- **Camera final:** C1 Tactical (65 deg, distance 20, FOV 45) is the intended default production camera; wheel zoom 0.75x-1.5x; ground ring enabled with the existing defaults; other presets/experiments preserved for future customisation.
- **Aiming changed:** **Chest aiming is the preferred default**, replacing Collider aiming as preferred after trying both. Collider aiming stays an optional lab experiment. Open: production bullet path (flat vs aimed) and chest height.
- **Projectile collision is separate from aiming:** ordinary projectiles hit the first valid enemy or blocking obstacle; the architecture stays open for piercing, ricochet, explosive, area, chain and special energy weapons (none implemented).
- Future Camera & Combat settings plan preserved (including reticle and ground ring customisation, off-screen indicators, prop fading, advanced camera, optional aim assist, reset, persistence). Most extra features optional.
- The Camera Lab is considered complete (manual testing: works well, satisfied with appearance and functionality); it is not expanded further. No formal aim accuracy measurements, guided reports or performance benchmarks have been reviewed, so none are recorded as verified.
- **V1.5 approved and delivered as `Docs/STYLE_GUIDE.md`**, the single authority for visual direction; conflicting statements in older documents are marked superseded. The V2 Technical Foundation proposal (`Docs/V2_PROPOSAL.md`) awaits approval; nothing in it is started.


## 2026-12-28 - V2 Technical Foundation approved (director)
- Whole V2 milestone approved, implemented ONE subtask at a time with testing and approval checkpoints. Order: V2.0, V2.1, V2.4, V2.5, V2.2, V2.3, V2.6, V2.7 (task identifiers unchanged). Camera and aiming come before detailed models because the camera perspective influences model, animation and environment design. Details in V2_PROPOSAL.md.
- First production assets: Player + Swarmer. V2.4 ground ring defaults: cyan, 50% opacity, 2.4 m. V2.5: compare flat vs 3D chest-aimed projectiles before choosing; reliable collision at high speed/low frame rate; no weapon/balance change. V2.6: effect reductions never affect gameplay. Weaker-hardware validation stays outstanding; 1080p60 is the primary goal.
- Restrictions unchanged: no economy, progression, automation, save-format, dimension, weapon-mechanic, full UI redesign, full Settings page, audio or multiplayer work in V2; no prestige/rebirth/ascension/resets ever.

## 2026-12-28 - V2.0 Housekeeping decisions
- Dev-tool guard symbol stays `UNITY_EDITOR || DEBUG` in 47 files. A trial switch to `DEVELOPMENT_BUILD` was reverted the same day: Unity 6.7 deprecates that directive (warning UAC0009) and recommends `DEBUG` / `UNITY_ENABLE_CHECKS` / `UNITY_INCLUDE_INSTRUMENTATION`.
- `Editor/ReleaseBuildGuard.cs`: scene objects named `DevTools` are stripped from non-development builds automatically; release builds are blocked if a `Scenes/Dev` scene is enabled. The manual untag/re-tag routine is retired.
- `WeaponConfig.cs` removed (unreferenced; replaced by `WeaponDefinition` in Task 4.3). The other previously listed obsolete scripts were already absent.
- Company name already "Infinity Forge Games" (since Task 3.1); product name stays the working title "Game1". Renaming the product later changes the save folder; handle deliberately (DEV_TOOLS.md).

## 2026-12-28 - V2.1 Production Visual Foundation decisions
- The visual system is production code: `InfinityForge.Visual` (`Scripts/Visual/`). Labs depend on it, not the reverse. Shaders stay in `Shaders/Stylized/`.
- Looks are data: one `VisualProfile` per scene/dimension, applied by `SceneVisuals`. No single rendering profile is forced on every environment; Faceted Natural is the Arena proof and the natural-environment default candidate, Industrial Moody stays the candidate for facilities/appropriate dimensions.
- Arena uses its own copy of D_FacetedNatural (`Data/Visual/Production/Arena_FacetedNatural.asset`), so lab tweaking never changes the game.
- Safe fallback: missing profile or unsupported shader => plain URP Lit look; a revert menu restores the original materials.
- URP: shadow distance 40 and 2 cascades on `PC_RPAsset` (unmeasured, C1 camera reaches 30 m at 1.5x zoom). SSAO left as is until measured.

## 2026-12-28 - V2.4 Camera Adoption decisions
- Production camera = C1 Tactical (65 deg / 20 m / FOV 45), rigid follow (no damping, look-ahead, dynamic zoom or shake yet), wheel zoom 0.75x-1.5x. Zoom is session-only until the Camera & Combat Settings page exists.
- Wheel input never zooms while the pointer is over UI or a combat-pausing page is open; a legacy-camera checkbox is the one-click rollback.
- Ground ring is a production component with approved defaults and a public API; the reticle, aim assist and persistence stay deferred.



## 2026-12-28 - V2.5 decisions (flat vs aimed still OPEN for the director)
- Aiming uses the chest plane (ground + 1.0 m). Both bullet paths are implemented and switchable (F9); default stays Flat At Muzzle Height (= previous behaviour) until the director chooses. Chest height 1.0 awaits confirmation.
- One hit query (`ProjectileHitQuery`) is the extension point for future weapon behaviours; ordinary bullets take the first valid hit; dead enemies are not valid hits.
- Obstacle convention: blocking = solid collider; non-blocking = no collider or trigger.

## 2026-12-28 - V2.5 decisions made by the director
- Chest height 1.0 m; production bullet path = Flat At Muzzle Height; muzzle height configurable; aimed path kept for experiments; ordinary projectiles stop at the first valid enemy or blocking obstacle.
- Obstacle collision, accuracy and projectile performance stay UNVERIFIED until tested (obstacle tests use the V2.2 kit; the Arena Cube has no collider).
- Blender 5.3.1 (Windows, winget) is the asset tool; its executable path must be configurable, never hard-coded.



## 2026-12-28 - V2.2 Asset Pipeline decisions
- Original assets generated by project scripts; geometry defined in pure Python (testable without Blender) with a thin bpy adapter; Blender path configurable (never hard-coded).
- Unity axes at authoring time; exporter settings live in `pipeline_config.json`; a gated smoke test (asymmetric marker, bounds + winding checks in Unity) must pass before full generation.
- FBX overwritten in place (GUIDs kept); edited `.blend` and existing prefabs are never silently overwritten; rebuilds are explicit and confirmed; failures keep the previous asset.
- Collision = simple BoxColliders; blockers are taller than 1.12 m (projectile band 1.0 m +/- 0.12 m); the low wall is intentionally a non-blocker for flat projectiles.
- Triangle budgets are guidelines (warnings). Kit materials are shared flat colours, no textures.
- No navigation system in V2.2: enemies still walk through obstacles (documented; ROADMAP item added).
- AssetPreview is a dev-only scene copy of the Arena, never in Build Settings, saving blocked while it runs.


## 2026-12-29 - decisions by the director
- Enemy navigation stays OUT of V2.2. Future improvement: enemies navigate around obstacles, except types designed to fly, teleport, phase through objects or destroy obstacles.
- Performance and formal aim-accuracy validation are deferred to the Production Baseline milestone (V2.7).
- Future milestones are implemented in one development pass after approval, without separate approval of internal subtasks, unless a significant technical blocker or design decision needs the director.
- Smoke-test findings recorded: FBX export needs `axis_forward: "Z"` (Blender 5.3.1) to land with +Z forward in Unity.

## 2026-12-29 - V2.3 decisions
- Characters are multi-part meshes with pivots at joints, animated procedurally in Unity (no skinning/Animator, no blind rigging without Blender access). Skinned rigs can replace them later behind the same prefab/attachment names.
- Attachment points are `ATT_*` child objects created from the sidecar (not FBX empties). Player muzzle `ATT_Muzzle` = (0, 1.0, 1.0), equal to the current bullet spawn convention.
- Character prefabs are visual-only. The gameplay colliders stay on Player/Enemy and are unchanged (no balance change). The Swarmer model is sized to fill the unchanged capsule (r 0.5) at the 1.0 m projectile height, so it is larger than the lab's 0.75 m Swarmer. OPEN for the director: shrink visuals and collider together later as a deliberate balance decision.
- The Player carries a clearly labelled placeholder blaster (`WeaponPlaceholder`) until the weapons milestone.
- V2.3 smoke finding (2026-12-29): with `axis_forward "Z"` the Smoke_Parts import showed node rotation (0,180,0) and part locations mirrored in X/Z (mesh data was fine). Fix: `ModelImporter.bakeAxisConversion = true` (removes the node rotation and un-mirrors the part meshes). A first attempt, `mirror_node_locations: true`, was wrong once the axis conversion was baked (arm landed at x -0.5), so it stays `false` (option kept in `if_bpy.py`) in `GeneratedAssetImporter`. Single-origin assets (the Env kit) are unaffected by the location change; their re-import with baked axis conversion preserves world geometry (re-check one wall prefab visually).

## 2026-12-29 - V2.6 decisions
- Workflow: complete milestones are implemented in one pass, including both backend and visible frontend where practical (director).
- Presentation is one-way: gameplay raises `PresentationEvents` (damage actually applied, shots, impacts, loot); presentation never writes to gameplay and a failing listener is caught. Effects can be reduced or skipped, results never change.
- Effects use shared ParticleSystems with per-particle `Emit` (no per-effect objects), pooled trails, and a logical per-kind `EffectBudget` (recycle oldest when nearly finished, else skip). Hard particle caps per system.
- Damage numbers are UI Toolkit labels on a display-only overlay (Barlow Condensed Bold from `Resources/Fonts`), not world TextMesh: font, colour, size and opacity are style-driven and the count is capped. Numbers show only damage actually applied by `Damageable`; critical is supported by the data but no critical hits exist yet, so Critical-only shows nothing today.
- Visual/accessibility preferences live in their own file `visual_preferences.json` (persistentDataPath), never in the character save; invalid files are kept as `.invalid` and defaults used.
- Screen shake is position-only, capped (weapons 0.30 trauma, events 0.55), disabled by Reduced Motion; it nudges the camera by at most a few centimetres at normal fire, which shifts the mouse aim point negligibly.
- Bullets are still instantiated and destroyed (gameplay object lifecycle untouched); pooling projectiles is a separate, gameplay-adjacent change left for later.
- Ground impacts occur when a bullet hits a surface whose normal points up; the Arena has no ground collider and bullets fly flat, so they appear in the Aimed bullet path mode or on floors with colliders (Ctrl+F12 showcase plays all kinds).

## 2026-12-29 - V2.7 decisions
- Director feedback on V2.6: damage numbers must appear immediately. Root cause by code reading: Combined (default) held hits for 0.35 s, Minimal for 1.0 s; labels were placed one frame late; overlay created on first hit. Not measured. New rule: the first hit is always shown at once; combining updates the visible number; aggregation window (0.2 s / 0.5 s, `PresentationLibrary.damageTiming`) is separate from the display duration.
- Benchmarks drive the real game (real enemy prefab, real weapon fire path, fixed seeds, stationary player, fixed aim sweep) instead of a synthetic scene, so results describe production code. They start from default visual preferences (never the player's saved ones), never write preferences, and block saving for the Play session. After a suite, Play Mode must be restarted.
- Console logging is suppressed (errors still shown) during runs because `Damageable` logs every hit in Editor/dev builds; a dedicated scenario measures logging separately. Reports always state whether logging was on.
- Reports include the environment and visual settings, and comparisons warn when runs are not like-for-like. Editor runs are only compared with Editor runs.
- Release-build validation uses a command-line-activated frame logger (`-ifFrameLog`) rather than shipping dev tooling.
- No architectural optimization (bullet pooling, enemy pooling, particle redesign) is done without measurements and discussion. The only change made: `Damageable` per-hit log restricted to `Debug.isDebugBuild`.

## 2026-12-29 - V3 decisions
- Production UI keeps the existing architecture (PageHost, NavigationController, page views) and class names; the visual change is a token rewrite of `Theme.uss` plus a small component kit. No new UI framework.
- Notifications and the confirmation dialog live in a runtime-created `UiOverlay` (no scene edit). Gameplay only raises one-way events; UI never changes gameplay. Two events were added: item name on `LootEvent` and `InventoryFull`.
- Navigation list is data: `NavigationConfig.EffectivePages` merges the V3 list with the asset in memory (no asset write, no scene change). Retired ids `marketplace` / `robots` are hidden. Future pages are inert Coming Soon pages.
- Keyboard: PageUp/PageDown cycle pages (arrow keys belong to player movement). Shortcuts are ignored while a text box has focus.
- Destructive save actions use the modal dialog; if the dialog cannot be shown the action is not performed.
- Only the inventory list is virtualized (the only unbounded list). Range lists stay as they are (bounded by facility caps); revisit if V2.7 benchmarks or many-robot tests show a cost.
- Dev UI tools block saving for the session when they change inventory or money.

## 2026-12-29 - V4+V5 decisions
- The weapon is NOT part of the character model any more: weapons are separate kit assets attached at `ATT_WeaponMount` and chosen from data (`WeaponVisualCatalog`), so new weapon types need only a prefab and an entry.
- Arms are posed by a small two-bone IK solver on the existing rigid-part model (no skinning, no Animator): it keeps the one-hand/two-hand pose correct for any weapon and follows recoil for free.
- Visual muzzle and authoritative projectile origin are separate on purpose: `ShotEvent.visualMuzzle` (flash only) vs `ShotEvent.muzzle` (gameplay). Gameplay shot rules are unchanged.
- Rarity looks use per-rarity SHARED materials for two tinted roles plus optional decoration parts, driven by the existing rarity tier colours; no per-weapon x rarity models, no per-instance materials, no MaterialPropertyBlocks.
- UI weapon art uses one hidden stage, an on-demand camera and cached thumbnails (no camera per row).
- Enemy deaths use a pooled, script-free copy of the model (gameplay still destroys the enemy at once), so no AI/loot/XP timing changed.
- Enemy archetypes beyond the Swarmer are dev previews only (no config, stats or AI).

## V6-V8 decisions (2026-12-29)
- Camera occlusion is solved by shrinking tall scenery (canopy scale / structure height) instead of transparency, because the stylized shader is opaque; colliders are never touched.
- Collision classes: decorative / low (top below 0.88 m, projectiles pass) / solid. Visible natural boundaries only, no invisible walls.
- Enemy AI is unchanged: solids stay in the perimeter and outer sections, the centre holds only decorative or low pieces; the spawner rejects overlapping spawn points. Navigation remains deferred.
- Range View stays cosmetic and read-only; the kit is optional with a primitive fallback.
- All audio is procedural and original (no external audio, no licences). No music control until music exists. Audio settings live in their own file.
- One shared runtime service set per concern for all future dimensions; each dimension only adds an asset kit, a layout and a definition asset.

## V6-V8 revision decisions (2026-12-29)
- Arena size is data (`ArenaDefinition`), default 150 x 150 m; the Tactical camera and player scale are unchanged; enemy population, spawn rate, rewards and difficulty are NOT increased automatically.
- Enemies spawn in a ring around the player (min 10 / max 42 m by default config) so travel time does not grow with the larger arena.
- Small decoration (rocks, stumps, grass, flowers, small bushes) has no movement collision; large trees, boulders, ruins and boundaries do. Existing prefabs keep old colliders; the builder disables them on placed instances.
- Minimap is a CPU raster in one texture (no second camera). Map preferences live in `map_preferences.json`, separate from progression saves.
- Activation timing change: an enemy spawned inside the camera view is inactive for `visibleSpawnDelaySeconds` (0.8 s) while it rises from the ground. Off-camera spawns are unchanged. Set the value to 0 to restore the old behaviour.

## Collision revision (2026-12-29, supersedes the earlier "small decoration has no collision" rule)
Only grass and flowers can be walked through. Bushes, tree stumps, small rocks (Rock_C/E/F) and logs block movement (class Low: projectiles fly over them); signposts, large trees, boulders, ruins and boundaries block movement and chest-height projectiles. Small rocks/stumps/bushes are scattered only near the edges, so combat areas stay open.

## Collision revision 2 (2026-12-29, supersedes the previous collision revision)
Bushes and small rocks (Rock_C/E/F) are walk-through again, as are grass and flowers. Stumps and logs block movement (Low, projectiles pass); signposts, large trees, boulders, Rock_D, Rock_Cluster, ruins and boundaries block.

## Collision revision 3 (2026-12-29)
Env_Rock_C (the 1.8 m flat boulder-sized slab) blocks movement again (Low; projectiles pass). Only the tiny rocks Rock_E and Rock_F, bushes, grass and flowers are walk-through.

## Visual milestone closure (2026-12-29)
The director closed the Visual Development Milestone on qualitative approval ("The V6-V8 revision looks good"). No itemised test or performance number was reported, so none is marked verified. The Grasslands arena in the current build is 150 x 150 m (configurable via ArenaDefinition; the 100 x 100 m figure in earlier notes was superseded during testing).

---
## Phase 7 decisions
- Points are derived from the level (no stored point balance), so migration cannot double-grant and old characters get their points retroactively.
- One cached stat engine; training moved into it. Pools multiply with each other, bonuses within a pool add; major talents are separate layers.
- Legacy characters keep their levels: XP is raised to the new curve, never lowered; a `.premigration-v<N>` backup is written once.
- Luck affects rarity weighting only (softened bonus), never the drop chance. Fortune = money, Intelligence = character XP.
- Skill XP comes only from real authoritative events (applied damage, real distance, settled production).
- Skills and Talents are real pages (K, T); the Character page is restructured at runtime into tabs.
- Progression config is optional (`Resources/ProgressionConfig`); code defaults make the game work with no Unity setup.
- Phase 8 not started; arenas are only documented.

---
## Phase 7 approval (2026-12-29)
The director approved Phase 7 qualitatively ("Phase 7 looks good"). No itemised test, save-migration test or performance number was reported, so none is marked verified.

## Phase 8 decisions
- Enemy stats are fixed per arena, never scaled to the player. Greenfields keeps its approved 150 m size and 30/5/10 balance (deviation from the 100 m / 100-HP anchor, documented).
- One runtime `ArenaDirector` drives all enemies; arenas are built at runtime in the single Arena scene (no scene loading).
- Special spawns roll only for death-triggered replacements (anti-reroll); specials give no rewards when despawned by travel.
- Lowering the population target banks pending respawns; no admin-despawn rewards.
- Uncollected loot is stashed per arena in memory only (no auto-loot, no silent destruction without a confirmation).
- Save version 5 adds the `world` section; v4 migrates with a `.premigration-v4` backup.
- Boss Hunting is a context-only bonus; XP only from completed encounters.
- The technical population limit (400) is an unverified guess; 500/1,000 benchmark populations are experimental.
- Phase 9 not started.

---
## UI density decisions (2026-12-29)
- Density is a CSS class on each themed document root (Compact default, Standard = previous look, Comfortable); scale is the PanelSettings reference resolution. Both live in their own `ui_preferences.json`.
- Panel settings are restored when the game stops so the project asset is not modified.
- One scroll area per management page; headers, summaries and tabs stay pinned.
- Upgrade presentation is one reusable component (`UiUpgradeRow`) with descriptions in tooltips; calculations come from the existing rule functions.
- No gameplay value, cost, effect or save format changed. Phase 9 not started.

---
## Phase 9 decisions (2026-12-29)
- Phase 8 and UI refinements approved qualitatively; unperformed tests are not marked verified.

## Phase 10 decisions
- Gear is a separate `GearInstance` type in `GearStore`; weapons keep `WeaponInstance`. They share capacity and `ItemLocks`; each instance lives in exactly one place.
- Gear drops divert already-successful weapon drops (category weights), so total drop rate is unchanged.
- Defense / regeneration / rarity weighting bonuses are Flat because their base is 0.
- Per-source additive caps (`GearConfig.AdditiveCap`) instead of a global cap; each source is its own multiplicative pool in the stat engine.
- Shop buy price is at least 6x sale value; shop gear is Common only.
- Consumable time basis is gameplay time only.
- Historic achievements/collections initialise silently on migration (no retroactive reward payout).
- Challenge targets are fixed from arena data; first clear pays full, repeats 10 %.

## UI overhaul decisions
- "Endgame" is renamed "Milestones" in the UI only; page id `endgame` and save data unchanged.
- Achievement tracking is a UI preference (`ui_preferences.json`), max 3, not part of the game save.
- Shared virtualized `CardGrid<T>` for all collection-style pages; no external assets.

## Phase 11 decisions
- Grasslands keeps its 8 arenas; the spec's 5 was a target and nothing is deleted (total 71 arenas).
- Expansion enemy health follows weapon damage growth per item level (x1.07 margin); item-level cap raised to 270.
- New dimensions reuse Grasslands piece geometry re-coloured per dimension (original, procedural); bespoke models are future work.
- Key bindings, graphics and HUD options live in separate settings files, never the character save; no save version bump.
