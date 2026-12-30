# Phase 7 Tests

STATUS: Phase 7 approved qualitatively by the director 2026-12-29; individual items below were not reported and stay UNVERIFIED unless ticked.

All items are UNVERIFIED until the director runs them. Nothing below has been compiled or executed. Do not tick an item without actually doing it.

## A. Compile and automatic tests
- [ ] Open the project; the Console shows no compile errors. Paste any errors back.
- [ ] Ctrl+F8 (regression suite): "Progression (Phase 7)" and "Save migration" both PASS.
- [ ] Ctrl+F3 -> Reports -> "Self-test (Phase 7)" passes.

## B. Character and attributes
- [ ] Character page (C): tabs Overview / Attributes / Training / Detailed Statistics work, the old Training page content is intact.
- [ ] Attributes tab: +1/+5/+10/Max, Confirm, Cancel, preview text shows current -> projected; cap warnings for Defense above 400.
- [ ] Vitality increases max health but does not heal; respec does not heal.
- [ ] Respec: confirmation prompt, cost = 250 x level^2 (free up to level 5), cost unchanged after repeated respecs.
- [ ] Sidebar badge shows unspent points on Character and Talents.

## C. Combat
- [ ] Crits show larger damage numbers + VFX/audio; one roll per shot; Shooting Range robots never crit.
- [ ] Defense reduces damage taken; regeneration works only while alive and not paused.
- [ ] Power, Dexterity and Agility visibly change damage, fire rate and speed.

## D. Economy and loot
- [ ] Fortune raises combat money only; Intelligence raises character XP only.
- [ ] Luck changes rarity odds (Ctrl+F3 -> Rarity) without changing how often weapons drop.

## E. Skills and talents
- [ ] Skills page (K): the 12 active skills gain XP from their real actions; no XP on dead targets, no Agility XP when walking into a wall, no Endurance XP when idle.
- [ ] Future skills are locked and give nothing.
- [ ] Talents page (T): prerequisites, pending preview, confirm/cancel, major nodes cost 2, branch respec.
- [ ] Inventory comparison banner shows base / effective / expected DPS per weapon type.

## F. Automation
- [ ] Engineering attribute / skill / talents raise Shooting Range production; combat bonuses do not.
- [ ] Changing a bonus does not pay retroactively (watch the income rate right after confirming).
- [ ] Ctrl+F3 grants block saving; DO THE OFFLINE TEST FIRST: `DevSimulateOffline` (existing dev tool) while saving is not blocked, then check Engineering/Robotics XP rose once.

## G. Save and migration (back up your save folder first)
- [ ] Load an existing v3 save: it loads, its level is unchanged, a `.premigration-v3` file appears once.
- [ ] Old level-63 style character: level still 63, XP raised (about 2.18M for level 63), unspent points appear.
- [ ] Save, quit, reload: attributes, talents, skills identical.
- [ ] Loading again does not repeat the migration or add rewards.

## H. Reports (calculated, not measured)
- [ ] Ctrl+F3 -> Reports -> Balancing report and Arena simulator write text files (`Application.persistentDataPath/ProgressionReports`). Review the FLAG lines.

## I. Performance (NOT MEASURED)
Run the existing benchmark panel (Insert) before and after Phase 7 on the same machine. Phase 7 adds a cached stat lookup in the firing path, a once-per-second skill aggregation and a 0.25 s sidebar badge refresh. No cost has been measured. `PERFORMANCE_BASELINE.md` stays NOT MEASURED.
