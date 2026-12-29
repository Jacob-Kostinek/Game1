# V2.7 Performance Validation and Technical Closeout

STATUS: tools IMPLEMENTED (2026-12-29), NOT compiled or run in Unity. **No performance number exists yet.** Nothing in this document is a measured result; the results tables stay empty until the director runs the benchmarks and reports back.

## 1. Damage number timing fix (V2.6 feedback)

Director report: the floating number appeared about 1-2 s after the hit.

**Root cause found by reading the code (not measured):** in V2.6 the default mode (Combined) held every hit in an aggregator and showed it only after a 0.35 s window (Minimal: 1.0 s). A number also was not placed until the next `Update`, and the overlay was created lazily on the first hit. The bullet's own travel time (gameplay, unchanged) adds to what the player sees between pressing fire and seeing a number. The observed 1-2 s is more than 0.35 s plus one frame; it is likely the sum of the hold, the bullet's flight to a distant enemy and the first-hit overlay creation, but this was not measured, so please re-test (see V2_7_TESTS.md).

**New behaviour (all modes show the first hit in the same frame as the confirmed hit):**

| Mode | Behaviour |
|---|---|
| All | One number per hit, at once. If 40 are alive the oldest is recycled. If 6 numbers were already created this frame, the hit is folded into that target's live number when its window is open, otherwise counted as skipped. Nothing is queued, so nothing appears late. |
| Combined | First hit shows at once. Later hits on the same target within the aggregation window update that same number with the running total (it keeps floating and fading). After the window a new number starts. Damage taken by the player is combined separately. |
| Critical only | Only critical hits, each at once (no critical hits exist in combat yet, so nothing shows today). |
| Minimal | Damage dealt only, smaller and shorter, first hit at once, per-target window 0.5 s. |
| Disabled | Nothing. |

- Windows are data: `PresentationLibrary.damageTiming` (`combinedWindowSeconds` default **0.2**, clamped 0.05-1.0; `minimalWindowSeconds` default **0.5**, clamped 0.05-2.0). They are separate from how long a number stays on screen (`DamageNumberStyle.duration`).
- The label is positioned in the same frame it is created and stays hidden until positioned (no flash at the top-left). The overlay is created at scene start, not on the first hit.
- A critical joining a normal number upgrades it to the critical style.
- Pooling, the 40-number cap, the per-frame cap, pause freeze, accessibility settings and the damage values are unchanged. Projectile speed and balance untouched.
- Code: `DamageCombiner` (plain C#, covered by `PresentationSelfTest`) and `DamageNumbers`.

## 2. What V2.7 adds

All benchmark code is dev-only (`UNITY_EDITOR || DEBUG`) and compiled out of release builds, except `ReleaseFrameLogger` (inert unless started with `-ifFrameLog`).

| Piece | Where | What it does |
|---|---|---|
| Arena benchmark tool | `Scripts/Benchmarks/ArenaBenchmark.cs` | Panel (Insert), runs suites of repeatable scenarios in the real Arena, writes reports. |
| Scenarios and suites | `BenchmarkScenarios.cs` | Idle, CombatLight, CombatDense, CombatExtreme, FireStress, CollisionStress, damage number variants, visual-setting variants, soaks, cleanup/reload, regression. |
| Maths and reports | `BenchmarkData.cs` | Frame statistics (avg, median, p95, p99, max, % over 16.7/33.3/50 ms), JSON/markdown reports, comparison between two runs, environment-difference warnings. |
| Cleanup and reload check | `ArenaBenchmark.RunCleanup` | Load, remove everything, verify the presentation pools are empty and bullets gone, reload the scene 3 times, verify one presentation service, one overlay, empty pools, preferences unchanged. |
| Regression runner | `RegressionSuite.cs` | Runs every existing self-test plus the benchmark self-test in one call (also behind Ctrl+F8 and Play start). |
| Self-test | `BenchmarkSelfTest.cs` | Maths, comparison, JSON round trip, scenario sanity. |
| Release-safe frame logger | `ReleaseFrameLogger.cs` | With `-ifFrameLog [seconds]` appends frame statistics windows to `frame_log.csv` in the persistent data folder, in any build. |
| Editor menu | `Tools > Infinity Forge > Benchmarks` | Open results folder, compare two results, run all self-tests. |
| Hooks (dev only) | `PlayerController.DevSetAimOverride`, `WeaponController.DevForceTrigger/DevFireOnce`, `EnemySpawner.EnemyPrefab/Config` | Let the tool aim and fire repeatably without the mouse and spawn the real enemy prefab. No effect unless the tool calls them. |

### How a run works
1. Press **Insert** in the Arena (Play Mode or a Development Build), choose a suite with Up/Down, press **Enter**. **End** aborts.
2. At the first run the tool: **blocks saving for this Play session** (kills and loot would otherwise alter your save), disables the production `EnemySpawner`, removes the scene's enemies, blocks player input (do not touch mouse/keyboard).
3. Per scenario: sets the visual preferences in memory only (always starting from the **default** preferences, so your own settings do not change results; nothing is written to `visual_preferences.json`), seeds the random generators, spawns the real enemy prefab on a seeded ring around the stationary player (replacing deaths at once), sweeps the aim point round the player, fires the equipped weapon (real trigger for CombatLight, otherwise synthetic shots through the normal `Fire` path at the scenario's rate), keeps the player alive.
4. Warm-up (3 s), then a forced GC outside the measured window, then 30 s measured (soaks: 10 or 60 min with 30 s windows).
5. Console info and warnings are suppressed during runs (errors always shown) because `Damageable` logs every hit in Editor/dev builds; the `Visual_ConsoleLogsOn` run measures that cost explicitly.
6. After the suite: **restart Play Mode before normal play** (the arena population was replaced and saving is blocked).

### Scenarios
| Scenario | Enemies | Shots/s | Purpose |
|---|---|---|---|
| Idle | 0 | 0 | scene floor |
| CombatLight | 10 | real weapon | normal play |
| CombatDense | 60 | 15 | dense, SMG class |
| CombatExtreme | 150 | 40 | limit finding |
| FireStress | 20 | 60 | high fire rate, many live bullets/trails |
| CollisionStress | 120 packed 4-9 m | 40 | swept collision against many colliders |
| Numbers_All / Combined / Disabled | 100 | 30 | damage number cost and aggregation |
| Visual_Defaults / ParticlesHalf / ParticlesOff / NumbersDisabled / PresentationMinimal / ConsoleLogsOn | 150 | 40 | cost of each visual setting and of logging |
| Soak10min / Soak60min | 60 | 12 | memory growth, slowdown, GC over time |
| CleanupAndReload | 60 | 20 | pools return to empty; scene reload does not accumulate |
| Regression | - | - | all self-tests |

Suites: Standard, DamageNumbers, VisualSettings, Soak10min, Soak60min, CleanupAndReload, Regression, Full (everything except the soaks, about 10 minutes).

### What is measured per run
Frame time (avg, median, p95, p99 = 1% low, worst, % of frames over 16.7/33.3/50 ms), CPU and GPU frame time (needs Player Settings > Frame Timing Stats), draw calls, SetPass calls, batches, triangles, vertices, GC allocation per frame (KB and count), garbage collections, total and GC memory at start/end, enemies, live bullets, pickups, tool shots, player deaths, damage numbers (shown/merged/skipped/recycled/active max), effects (played/skipped/recycled/culled/active max), loot visuals, console message counts, environment (Unity, GPU, CPU, RAM, resolution, quality, VSync, Editor or dev build) and the visual settings used.
Live bullet and pickup counts need a scene scan once per second; the scan's own time is measured and subtracted from that frame.

### Reports
`Benchmarks/Results/` (git-ignored): `<stamp>_<scenario>.json|md|csv` (csv per frame for runs up to 2 minutes), `<stamp>_suite_<suite>.md` summary table. Each report is automatically compared with the previous valid run of the same scenario, runtime kind, GPU and resolution; differences in environment make the comparison say "Not like-for-like". Copy a result you want to keep into `Docs/` or a committed `Benchmarks/Baselines/` folder.
A run is marked INVALID if the player died, the enemy count stayed under half the target, or the frame buffer overflowed. Results are still written.

## 3. Optimizations made (only low-risk, reasoned, NOT measured)
1. `Damageable.TakeDamage`: the per-hit debug log (string interpolation plus Console write) now runs only when `Debug.isDebugBuild` (Editor and Development Builds, as before). **Reasoning:** release builds were building a string and writing a log line for every hit for no benefit; gameplay is identical. Effect size unmeasured; the `Visual_ConsoleLogsOn` scenario measures what logging costs in dev builds.
No other optimization was made: there is no measured evidence yet. Candidates, to be decided from measurements and **not done** (they would be architectural or gameplay-adjacent and need discussion): pooling bullets (currently Instantiate/Destroy per shot), pooling enemies, a lower Particle cap, per-frame label updates for damage numbers, `FindObjectsByType` use in `EnemyController.Start` per spawned enemy.

## 4. Remaining closeout items carried from earlier milestones
See `VISUAL_TESTS_OUTSTANDING.md`: formal aim accuracy at C1, aimed-path vs flat-path comparison, weaker-hardware validation, enemy-density readability, and the V2.2/V2.3/V2.6 manual items. The benchmark covers performance parts of these; the human-judgement parts stay manual checklists in `V2_7_TESTS.md`.

## 5. Known limitations
- Nothing here was compiled or run. Expect compile fixes after the first Console output.
- Editor numbers include Editor overhead and are only comparable with other Editor runs; use a Development Build for the baseline and `-ifFrameLog` for release-build comparison.
- GPU/CPU frame timing may show n/a unless Frame Timing Stats is enabled and the driver supports it. ProfilerRecorder counters may be unavailable in some builds (shown as n/a).
- Kill counts, loot and effects vary slightly with frame timing even with fixed seeds; compare several runs and look at the spread, not one number.
- Enemy navigation is still straight-line (deferred), so enemies pile up around the player; that is part of the scenario.
- The benchmark uses the player's equipped weapon, so results depend on it. Equip the same weapon (the report does not yet record which one) and note it.
- Only the author's hardware class is covered; weaker hardware (GTX 1050 Ti / 1660, 720p) is still untested.
