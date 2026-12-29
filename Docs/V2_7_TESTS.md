# V2.7 tests (all UNVERIFIED until the director reports)

## A. Compile and self-test
1. Open Unity, wait for compile. Paste any Console errors/warnings back.
2. Press Play (Arena). Console shows the self-test lines; Ctrl+F8 re-runs them. Expect "REGRESSION: all self-tests passed" and "Benchmark self-test: all N checks passed", and the presentation test including the `combine:` checks.

## B. Damage number timing (the V2.6 feedback)
1. Settings > Combat Presentation > Damage numbers = Combined. Shoot one enemy: the number must appear in the same moment the bullet lands (not after a delay). Note any remaining delay and the distance to the enemy.
2. Hold fire on one enemy: the number grows (running total) for about 0.2 s, then a new number starts. It keeps rising/fading while it grows.
3. All: every hit has its own number at once. Minimal: smaller, shorter, no numbers for damage you take. Critical only: nothing today (no crits). Disabled: nothing.
4. No flash of a number at the top-left corner of the screen.
5. Optional: create the library asset (menu Presentation) and change `Damage Timing` windows; values clamp.

## C. Run the benchmarks (Play Mode first, then a Development Build)
1. Equip your usual weapon (F4 generates one). Close other heavy programs. Set the Game view to 1920x1080 (Editor) or use 1080p in the build.
2. Enable Player Settings > Frame Timing Stats if you want GPU/CPU ms.
3. **Insert**, choose **Standard**, **Enter**. Do not touch input for about 4 minutes. Then **DamageNumbers**, **VisualSettings**. Then **CleanupAndReload**, then **Regression**. (Or **Full**.)
4. Restart Play Mode between suites if anything looks wrong.
5. Run each suite twice and compare (Editor menu: Compare two results) to see the run-to-run spread.
6. Report back: the `*_suite_*.md` files, plus any scenario marked INVALID.
7. Soak: run **Soak10min** once; later **Soak60min** while away. Look at the Windows table: memory and p95 should be flat.

## D. Development vs release build
1. Build a Development Build and a normal (release) build of the same commit.
2. Dev build: run Standard (Insert) and note results (the tool is only in dev builds).
3. Release build: start with the launch option `-ifFrameLog 30` (Steam: Properties > Launch options; or a shortcut), play 5 minutes of dense combat (the dev stress keys do not exist in release builds, so just fight a lot of enemies), quit. Read `frame_log.csv` in `%USERPROFILE%\AppData\LocalLow\<company>\<product>\`.
4. Confirm in the release build: no Insert panel, no F-key dev tools, no benchmark objects (`ReleaseBuildGuard` strips DevTools).

## E. Manual regression checklist (existing gameplay)
Shooting and damage, enemy chase/attack, player death and respawn, loot drops and pickup, equipping, inventory, character upgrades, shooting range/robots/offline income, save and load (restart and verify), settings page controls and persistence, camera zoom and aim, pause behaviour (damage numbers and effects frozen), no new Console errors.

## F. Closeout items still needing a human
Aim accuracy at C1 (formal), flat vs aimed bullet path preference, enemy density readability at 1280x720 and 1920x1080, a weaker machine if available (720p, lower settings).
