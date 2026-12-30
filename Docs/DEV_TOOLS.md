# Developer tools and release safety (V2.0)

## What counts as a developer tool
- Cheat/test hotkeys on the `DevTools` object in Arena.unity: `DevMoneyHotkey` (F2), `DevXpHotkey`, `DevLootHotkey`, `DevWeaponHotkeys`, `DevSaveHotkeys`, `DevRangeHotkeys`, `DevRangeFacilityHotkeys` (`Scripts/Utilities/Dev*.cs`).
- The ten self-tests (`*SelfTest.cs` in Automation, RangeView, Saving, UI).
- Style Lab, UI/Palette boards, Camera Lab, performance overlay (Home), baseline recorder (Shift+Home), capture tool (End) under `Scripts/StyleLab`, plus the Editor builders and `Scenes/Dev/*` scenes.

## How they are kept out of releases (three layers)
1. **Compile-time:** every dev script is wrapped in `#if UNITY_EDITOR || DEBUG`. `DEBUG` is the managed code variant symbol Unity 6.7 recommends (`DEVELOPMENT_BUILD` as a preprocessor directive is deprecated here: warning UAC0009, so a brief switch to it on 2026-12-28 was reverted). `DEBUG` is defined in the Editor and in builds using the Debug code optimization (the default for Development Builds) and is not defined in Release code optimization builds. A release build therefore contains none of this code. 47 files. Note: a Development Build switched to Release code optimization would also lack the dev tools (they would simply not be there, which is safe).
2. **Scene objects:** `Editor/ReleaseBuildGuard.cs` removes every scene object named `DevTools` from the scenes of a non-development build (only the built copy; the scene asset on disk is untouched). Development Builds keep it, so build tests with the hotkeys still work. **You no longer need to untag/re-tag DevTools by hand** (it is currently Untagged in Arena.unity and that is fine).
3. **Build blocking:** a non-development build fails with a clear message if a scene under `Scenes/Dev/` is enabled in Build Settings.
`ReleaseBuildGuard` itself decides by the build's Development flag (BuildOptions.Development), not by the symbol. Dev scenes are not in Build Settings today (only Bootstrap and Arena are enabled).

## Check without building
`Tools > Infinity Forge > Dev > Check release safety (V2.0)` logs the enabled build scenes, whether they contain a `DevTools` object (and that it will be stripped), the project scripting define symbols, and any problem found.

## Known limits
- Verified only by reading and static checks: nothing has been built yet. Expected results are listed in the V2.0 test list; your first release build is the real test.
- Files under `Assets/Game/StyleLab/Resources/` (the Barlow fonts) are in a `Resources` folder, which Unity always includes in builds, including release. They are small and licensed (OFL) and will move to the production UI font location in the UI stage.
- The save folder is `LocalLow/Infinity Forge Games/Game1` (Unity derives it from company and product name). **Changing the product name later moves the save folder**; the save system would then need a one-time migration or a pinned path. Keep the name until the official game name is final, then handle it deliberately.

## Removed in V2.0
- `Scripts/Weapons/WeaponConfig.cs` (+ .meta): the old prototype pistol data class. Nothing in code, scenes, prefabs or assets referenced it (no script GUID matches), weapons have come from `WeaponDefinition` assets since Task 4.3. The other listed scripts (`DebugUpgradeShop`, `DebugInventoryPanel`, `UiTheme`, `DebugHealthLabel`, `DebugRespawnLabel`, `DebugMoneyLabel`, `DebugLevelLabel`) were already gone from the project; nothing referenced them.


## AssetPreview (V2.2)
Dev scene `Scenes/Dev/AssetPreview.unity` + `AssetPreviewController` (compiled only under `UNITY_EDITOR || DEBUG`, lives under a `DevTools` object, scene blocked from release builds by ReleaseBuildGuard). Saving is blocked while it runs. Keys and panel: Docs/ASSET_PIPELINE.md.

## Presentation tools (V2.6, `UNITY_EDITOR || DEBUG`)
In the Arena: F12 overlay (effects, pools, damage numbers, loot visuals, shake, preferences status); Ctrl+F12 showcase (all effects and one loot visual per rarity, kept 30 s); Shift+F12 synthetic stress mode (about 300 impacts/s and numbers); Alt+F12 reset counters. `PresentationSelfTest` runs when play starts and with Ctrl+F8. Editor menu `Tools > Infinity Forge > Presentation`. Compiled out of release builds with the other dev tools; no object needs removing.

## Benchmark tools (V2.7, `UNITY_EDITOR || DEBUG`)
- **Insert**: show/hide the benchmark panel (Arena only). Up/Down choose a suite, Enter runs it, End aborts. Runs block saving for the Play session and replace the arena population: restart Play Mode afterwards.
- **Ctrl+F8** now runs `RegressionSuite` (all self-tests incl. the benchmark maths).
- Editor menu `Tools > Infinity Forge > Benchmarks`: open results folder, compare two results, run all self-tests.
- Results: `Benchmarks/Results/` (git-ignored). `ReleaseFrameLogger` (all builds) activates only with the command-line option `-ifFrameLog [seconds]` and writes `frame_log.csv` to the persistent data folder.
- Hotkeys in use now: F2-F12 (see above), Home/Shift+Home (style lab), Insert/Up/Down/Enter/End (benchmark panel while open).

## UI test tools (V3, `UNITY_EDITOR || DEBUG`)
**Ctrl+F1** opens a panel: sample / burst notifications, confirmation dialog, fill inventory (to capacity or +25), money +1e6 / +1e12 / +1e18. The first inventory or money change switches saving OFF for the Play session. `UiSelfTest` runs with Ctrl+F8 (`PASS UI (V3)`). Compiled out of release builds.

## Visuals showcase (V4/V5, `UNITY_EDITOR || DEBUG`)
**Ctrl+F2** opens the character / enemy / weapon visuals panel: any weapon type in any rarity in the player's hands (visual only), rarity auto-cycle, recoil kick, kill-player (down pose), enemy archetype dummies (Editor only), lighting presets, preview cache clear, render counters. `WeaponVisualsSelfTest` runs with Ctrl+F8 (`PASS Weapon visuals (V4/V5)`). Editor menus: Tools > Infinity Forge > Characters and Weapons (create/repair weapon visual data, rebuild Player prefab) and Assets > Pipeline > 3e Generate weapons.

## Environment tools (V6-V8, `UNITY_EDITOR`)
- Tools > Infinity Forge > Environment: Build Grasslands arena (V6), Remove Grasslands arena, Validate Grasslands layout, Create environment definitions, Create and assign Range facility kit (V7).
- Pipeline window / menu: 3f Generate Grasslands kit, 3g Generate facility, robot and targets.
- Benchmark panel (Insert): new suite **Environments**; part of **Full**. Self-tests: Environments and Audio entries in the regression suite (Ctrl+F8).

## V6-V8 revision (2026-12-29)
- Ctrl+F8 regression suite now also runs "Map (V6-V8 revision)" and "Spawning (V6-V8 revision)".
- Benchmark panel (Environments suite): Arena_Spread, Map_Off, Map_Compact, Map_Expanded, Map_CrowdCompact, Map_LootCompact, SpawnEffects. Map scenarios override the minimap in memory only and restore it afterwards.
- Player hotkey M opens the arena map (not a dev tool).

---
## Phase 7 dev tools (UNITY_EDITOR || DEBUG only)
- **Ctrl+F3** opens the progression panel (`Progression/Dev/ProgressionDevTools.cs`). Tabs: Grant (set level 10-120, add XP, set/grant skill levels/XP, free attribute/talent reset), Stats (inspect any stat with its bonus sources, all stats, crit test with 100k synthetic rolls, defense test, regeneration info), Rarity (current odds, example odds), Reports (Phase 7 self-test, save migration self-test, balancing report, arena farming simulator).
- Every button that CHANGES progression blocks saving for the rest of the session (`BlockSavingForThisSession`), so test grants never reach your real save. Restart to play normally. Levels are only raised, never lowered.
- Offline skill XP test: use the existing `DevSimulateOffline` BEFORE using any grant button (it needs saving to be unblocked).
- Reports are written to `Application.persistentDataPath/ProgressionReports/` (outside Git).
- F3 (plain) still adds XP; Ctrl+F3 no longer does.
- Not implemented as separate buttons: loading prepared early/mid/late builds (use Grant level buttons plus the simulator's build list) and a save-migration file loader (use a copied v3 save and the `.premigration-v3` backup; see PHASE7_TESTS section G).

---
## Phase 8 dev tools (UNITY_EDITOR || DEBUG only)
- **Ctrl+F4** opens the world panel (`World/Dev/WorldDevTools.cs`): Arenas (unlock/travel), Spawn (specials, minibosses, population override for benchmarks), Progress (mastery, boss defeats), Inspect, Reports (self-test, balancing report via `WorldSimulator`). Any change blocks saving for the session. F4 alone still gives a weapon (ignored when Ctrl is held).
- Reports go to `persistentDataPath/ProgressionReports/` (outside Git). Calculated from assumptions, not measured.

---
## UI density self-test
Ctrl+F8 (regression suite) now includes "UI layout (density)": preference clamping, scale maths, parsing and defaults (`UiLayoutSelfTest`). Written, not yet run.

## Phase 10 dev tools (Ctrl+F6)
Editor/debug only. Test states, grant gear/sets/pets/essence/consumables/money, simulate kills, evaluate achievements, challenges, stat-source and migration inspection, self-test. Every changing action blocks saving for the session. See `PHASE10_EXTENDED.md` section 12.
