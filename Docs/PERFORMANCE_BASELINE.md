# Performance baseline

STATUS: **NOT MEASURED YET.** No number below exists until the director runs the recorder (Shift+Home). Nothing may be quoted from this file as a result before then.

## Targets (preliminary, director 2026-12-27)
1920x1080 at a stable 60 FPS (support higher refresh rates where practical); 1280x720 minimum resolution; preliminary minimum GPU GTX 1050 Ti equivalent; preliminary recommended GPU GTX 1660 equivalent; minimum RAM 8 GB (16 GB recommended). A 60-enemy swarm must be supportable. These are not final Steam requirements.

## Dev PC (director, 2026-12-27)
- CPU: Intel Core i7-14650HX
- GPU: NVIDIA GeForce RTX 5060 Laptop GPU
- RAM: 16 GB
- OS: Windows
This laptop is **significantly more powerful than the preliminary minimum and recommended targets**. Results measured here do NOT represent a GTX 1050 Ti or GTX 1660 class machine, and the system requirements stay PRELIMINARY until the project has been measured on weaker hardware.

## How to measure
1. Prefer a Development Build; the Editor adds overhead (note which you used).
2. Player Settings > Other Settings > enable "Frame Timing Stats" for GPU/CPU time.
3. Scenarios: (a) Arena idle; (b) Arena with ~60 enemies (temporarily raise Max Alive in `Data/EnemySpawnerConfig.asset`, do NOT commit); (c) Shooting Range > Range View with 10 lanes; (d) Style Lab (V1.2): for each environment (Grassland, Facility), each load preset (Light, Normal, Heavy, Extreme, Stress) and each style (1/2/3). In the lab use the panel button "Reset + settle 3 s + freeze" only for screenshots; for performance recordings leave the simulation RUNNING so effects, AI and animation are measured.
4. Press Shift+Home, wait ~32 s; the report is written to `StyleLab/Baselines/`.

## Results
| Date | Scenario | Build | Style | Avg ms | p99 ms | CPU ms | GPU ms | Draw calls | Report file |
|---|---|---|---|---|---|---|---|---|---|
| (none) | | | | | | | | | |

## V1.2 measurement plan (requested from the director)
Run these in a Development Build if possible (Editor numbers are indicative only), 1920x1080, VSync as you normally play, and send the `.md` reports (they include the lab load, style, environment and hardware):
1. Grassland and Facility, preset **Heavy** (60 enemies), styles A, B and C: 6 reports.
2. Facility, preset **Extreme**, style B (worst expected case: dark scene with point/spot lights + bloom): 1 report.
3. Either environment, preset **Stress**, style A: 1 report (finds the breaking point, not a target).
4. Optional: the same Heavy runs at 1280x720.
Also note the pool-cap line in each report ("dropped spawns"): if it is above 0 the effect caps were hit, which is expected in Extreme/Stress.
Damage numbers in the lab are drawn with IMGUI, so their CPU cost is an UPPER BOUND compared with the final implementation. Point/spot lights are only used in the Facility.


## V1.3 additions (nothing measured yet)
Outstanding measurements (unverified; NO numbers exist): the V1.2 plan above, plus
- Faceted Natural (key 4) vs Plain (0) and Faceted Clean (1): Grassland and Facility, preset Heavy, one 30 s baseline each (Shift+Home).
- Palette boards: Home overlay screenshot for Inferno, Cyberworld and Automation Facility (point lights + bloom are the expected worst cases) and one 30 s baseline for Cyberworld.
- UI boards: Home overlay with the Inventory (120 cards) and Shooting Range (80 robots + 60 weapon cards) pages at 1920x1080 and 1280x720; note any hitch when switching palettes (the whole page is rebuilt on each switch, so that hitch is not representative of final UI).


## V1.4 Camera Lab measurements (none taken yet)
Wider/farther cameras show more enemies, shadows and effects. Planned (single camera, split view OFF, one 30 s baseline each, camera report F12 saved alongside): C0 vs C3 vs C2 in Facility Extreme; the director's preferred preset(s) in Grassland Heavy and Facility Stress; 2560x1440 and 21:9 for the preferred preset. Enemies in view are recorded in the camera report; frame times come from the baseline recorder. No result is claimed until these are run.


## Update 2026-12-28
C1 Tactical (65 deg, 20, FOV 45) is the intended default camera, so any camera measurements should use C1 first (single camera, split view off). Still nothing measured; formal benchmarks were not requested by the director for the lab and remain required when the camera is adopted in production (1080p, 720p, 1440p, 21:9; Grassland Heavy and Facility Extreme/Stress; compare against the current camera because the wider view shows more enemies).


## V2.7 (2026-12-29): measurement tools exist, results table below is still EMPTY
Tools: see Docs/V2_7_PERFORMANCE.md (Insert panel, suites Standard / DamageNumbers / VisualSettings / Soak / CleanupAndReload / Regression, release frame log `-ifFrameLog`). Fill the table only with numbers from `Benchmarks/Results/*_suite_*.md` reported by the director, with runtime kind (Editor or Development build), resolution and equipped weapon.

| Scenario | Runtime | Res | avg ms | p99 ms | 1% low FPS | draw calls | GC KB/frame | Status |
|---|---|---|---|---|---|---|---|---|
| Idle | - | - | - | - | - | - | - | NOT MEASURED |
| CombatLight | - | - | - | - | - | - | - | NOT MEASURED |
| CombatDense | - | - | - | - | - | - | - | NOT MEASURED |
| CombatExtreme | - | - | - | - | - | - | - | NOT MEASURED |
| FireStress | - | - | - | - | - | - | - | NOT MEASURED |
| CollisionStress | - | - | - | - | - | - | - | NOT MEASURED |
| Soak10min | - | - | - | - | - | - | - | NOT MEASURED |

## V2.6 additions to measure in V2.7 (nothing measured yet)
Frame time and allocation with: 100-300 enemies and an SMG at its highest rate (Shift+F12 stress as a worst case for impacts/numbers); 60 visible loot visuals of mixed rarity; Combined vs All damage numbers; particle density 100% vs 50%; the number of draw calls added by the four shared particle systems, up to 48 trails and up to 60 loot visuals (each loot visual is up to about 10 small meshes, not batched); UI Toolkit cost of 40 live damage-number labels. Defaults to tune from the results: `EffectLimits` in `PresentationLibrary`.

## V6-V8 (2026-12-29)
NOT MEASURED. New benchmark suite **Environments** (and **Full**) cover Grasslands combat, dense combat, high fire rate, large loot quantities, environment effects on/off, a full 24-lane Range View, and the Range View together with combat. Use Docs/V6_V8_TESTS.md section E. 60 FPS at 1080p remains a target only.

## V6-V8 revision (2026-12-29)
Still NOT MEASURED. Design points only: minimap is one reused 200-320 px texture redrawn at 10 Hz by default with clustered markers; spawn effects use two shared capped particle systems; small decoration is distance-culled at 4 Hz; spawn searches are bounded (24 + 12 attempts, at most 8 spawns per frame). New benchmark scenarios exist to measure these; run them and record the numbers here.

---
## Phase 7 considerations (NOT MEASURED)
No numbers were measured for Phase 7. Added runtime work: a cached stat lookup per shot (invalidated only when progression changes), one crit roll per shot, a once-per-second skill XP aggregation, a 0.25 s sidebar badge refresh, and the progression pages only build their UI when opened. Compare with the benchmark panel (Insert) on the same machine before and after before drawing any conclusion.

---
## Phase 8 considerations (NOT MEASURED)
No numbers measured. Design: one director Update for all enemies; flow field recomputed at most 5 Hz on a 2 m grid; separation staggered every third frame with zero allocation; pooled projectiles (150) and telegraphs (64); gradual spawning (4 per frame). Enemies are Instantiate/Destroy (not pooled). Technical population limit 400 is unverified; 500/1,000 are experimental. Measure with the population override at 10/25/50/100/250/350.

## Phase 11 (NOT MEASURED)
No measurements taken. Larger arenas (108-146 m half-size) and populations up to 400 are untested; benchmarks for the eight dimensions are still to be extended and run by the owner.
