# V6 + V7 + V8 test checklist (all UNVERIFIED until you report them)

## A. Generate and build (Unity, once)
1. Open Unity, let it compile. Paste the Console (errors) back if there are any.
2. Tools > Infinity Forge > Assets > Pipeline: run the smoke test if the window offers it, then **3f Generate Grasslands kit** and **3g Generate facility, robot and targets** (Blender is started by the pipeline as before), then **4 Build missing prefabs + validate**. Expect 0 validation errors. Prefabs appear in `Assets/Game/Prefabs/Environment`, `Facility`, `Robots`, `Targets`.
3. Tools > Infinity Forge > Environment > **Build Grasslands arena (V6)** (it opens Arena.unity and saves it).
4. Tools > Infinity Forge > Environment > **Create and assign Range facility kit (V7)**.
5. F8 with Ctrl (regression suite): expect Environments (V6-V8) and Audio (V6-V8) PASS.

## B. Grasslands (Play the Arena)
- [ ] Arena reads as green grasslands: colour patches, dirt paths, trees, bushes, flowers, rocks, ruins, landmarks; nothing industrial.
- [ ] Start area: glowing respawn circle under the spawn, signpost, planting; nothing blocks the spawn.
- [ ] Sections look different (grove, standing stones, ruined hall, meadow with the well, south groves).
- [ ] Cliffs (N, E, W) and the hedge (S) close the arena; you cannot walk out; no invisible walls anywhere.
- [ ] Decorative pieces (grass, flowers, platform, steps, paths) never block you or bullets.
- [ ] Low pieces (stump, logs, low wall, fallen pillar, rock C): block walking, bullets pass over them.
- [ ] Solid pieces (trunks, standing stones, boulders, well, cairn, monolith, walls): block walking and bullets.
- [ ] Walk behind a tree/arch/monolith with the Tactical camera: the canopy/structure shrinks away and returns; the player stays visible.
- [ ] Player, enemies, enemy attacks, projectiles, damage numbers, loot and the ground ring are all readable on the grass.
- [ ] Enemies spawn (never inside a tree, rock or wall). Note any enemy that snags on an obstacle (known limitation).
- [ ] Trees sway only a little near you; pollen drifts. Settings > Visual Effects > Environment effects 0 stops both; Reduced motion stops both.
- [ ] Combat, loot drops, XP, money behave exactly as before.

## C. Shooting Range (open Shooting Range > Range View)
- [ ] The lane shows the industrial floor, pad ring (cyan when a robot is there, dark when empty), dividers, back wall, side walls, trusses (not blocking robots), machinery bay, console, weapon rack, dust motes, spinning generator fan.
- [ ] Robot shows its real assigned weapon; rarity look is preserved; arms raise to aim; recoil on each shot; head scans when idle; bowed head and dark light with no weapon; amber while the target respawns.
- [ ] Targets: Paper, Wood and Steel look different; hits wobble; destroyed targets topple; they stand up on respawn.
- [ ] Unassigned weapons appear on the rack (max 4); the expansion bay shows only when more lanes can be bought and you are on the last page.
- [ ] Pagination (more than 10 lanes), zoom, Reset view and the lane list still work; no walking required.
- [ ] Income and offline production are unchanged; opening/closing the Range View changes nothing.
- [ ] If the facility looks too dark/bright: adjust the lights in `Assets/Game/Data/Environment/RangeFacilityKit.asset` (Light Intensity) and report.

## D. Audio
- [ ] Settings > Audio: Master, Combat, Interface, Ambient sliders change loudness live and persist after restart; Reset works.
- [ ] Shots (pistol, SMG, rifle differ), impacts, enemy death, damage taken, loot pickup, rare loot, level-up, UI click/hover, inventory-full warning.
- [ ] Hold fire with a fast weapon: sound stays clean (no pile-up or clipping).
- [ ] Grasslands wind/birds loop without a click; the facility hum fades in while the Range View is open and out when closed.

## E. Performance (not measured)
Benchmarks: hold Insert for the panel, choose suite **Environments** (Grass combat light/dense/fire stress, loot heavy, environment effects on and off, full 24-lane Range View, Range View plus combat), then **Full**. Results go to the usual benchmark folder; send me the summary. 60 FPS at 1080p is a target, not a result. Also run Soak10min once. If the Range scenarios warn that the facility kit is not assigned, repeat step A4.

## F. Git
```
git add -A
git commit -m "V6+V7+V8: Grasslands arena, Shooting Range facility, robot and targets, environment effects, audio foundation, benchmarks"
```
(Generated FBX/blend/prefab/material/scene assets are part of the commit once step A has run; captures and benchmark outputs stay out of Git.)

## G. Revision: larger arena, minimap, spawning (all unverified)
Setup: (1) let Unity compile, paste errors; (2) optional: re-run Blender kit 3f, delete Env_Tree_Stump / Env_Rock_C prefabs, then "4 Build missing prefabs + validate"; (3) Tools > Infinity Forge > Environment > Build Grasslands arena (V6); read the Console log for size and open percentage (expect 150 x 150 and 80-98.5%); (4) Ctrl+F8 regression suite: expect Map, Spawning, Environments, Audio all PASS.
Checklist:
1. Arena is about twice as wide and long; camera and player look the same size; enemy count and respawn pace feel unchanged.
2. Open areas, clusters at the edges, landmarks, dirt paths, a few ruins; arena not empty.
3. Walk through grass, flowers, small bushes, stumps, small rocks: no snagging. Large trees, boulders, ruins, boundary: blocked. Shots pass small decoration, hit large.
4. Minimap under the currency panel: boundary, terrain, obstacles, landmarks, player arrow with aim line, enemies, loot colours by rarity, respawn marker. Crowds merge into clusters.
5. Settings > Minimap: enable, size, opacity, zoom, enemies, loot, min rarity, landmarks; changes apply live; restart keeps them; reset works; progression saves unaffected.
6. M opens the expanded map, zoom with wheel / +/-, Esc or M closes; clicking in it does not fire; M ignored while typing in a text field.
7. Spawns: mostly appear outside the view; zoom out fully, stand in a corner, stand at an edge: enemies keep spawning, no stall. In-view spawns rise with dust and are harmless for about 0.8 s.
8. Benchmark panel (Environments suite): run Arena_Spread, Map_*, SpawnEffects; record numbers in PERFORMANCE_BASELINE.md.
9. Re-run Ctrl+F8 and check the Audio suite passes after the EnemyCritical fix.
