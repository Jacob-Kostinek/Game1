# Performance baseline

STATUS: **NOT MEASURED YET.** No number below exists until the director runs the recorder (Shift+Home). Nothing may be quoted from this file as a result before then.

## Targets (preliminary, director 2026-12-27)
1920x1080 primary, 1280x720 minimum, stable 60 FPS; min GTX 1050 Ti class, recommended GTX 1660 class; 8 GB min / 16 GB recommended RAM. 60-enemy swarm must be supportable.

## Dev PC
(director to provide: CPU, GPU, RAM, OS)

## How to measure
1. Prefer a Development Build; the Editor adds overhead (note which you used).
2. Player Settings > Other Settings > enable "Frame Timing Stats" for GPU/CPU time.
3. Scenarios: (a) Arena idle; (b) Arena with ~60 enemies (temporarily raise Max Alive in `Data/EnemySpawnerConfig.asset`, do NOT commit); (c) Shooting Range > Range View with 10 lanes; (d) Style Lab per style (1/2/3).
4. Press Shift+Home, wait ~32 s; the report is written to `StyleLab/Baselines/`.

## Results
| Date | Scenario | Build | Style | Avg ms | p99 ms | CPU ms | GPU ms | Draw calls | Report file |
|---|---|---|---|---|---|---|---|---|---|
| (none) | | | | | | | | | |
