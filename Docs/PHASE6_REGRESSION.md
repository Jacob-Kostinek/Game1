# Phase 6 regression check (after Task 6.8)

RESULT: confirmed passed by the director on 2026-12-27 (all ten self-tests green; sections A and C verified). Phase 6 is closed.

Honest status: no Unity or C# compiler is available to the assistant. Section A was checked by reading the changes and searching the code. Sections B and C are for the Editor. Self-tests run at Play start (expect 10 green lines) and on Ctrl+F8.

## A. Verified by inspection (assistant)
- Task 6.8 changed no production, offline, saving, upgrade, facility, wallet or weapon code. `git diff` of the task: one ADDED read-only function in RangeProjection (`Evaluate`, 10 lines, 0 removed), small additions to the page view, one line in DevRangeHotkeys, USS and UXML additions.
- The Range View code (`Scripts/RangeView`, `UI/RangeViewTab`) contains none of: Wallet, Earn, Deposit, Spend, TryBuy, TryUnlock, TryAssign, TrySelect, Settle, RangeProduction, OfflineProduction, SaveData, GameSaveController, Statistics, Lifetime. Nothing in the economy, saving or production code references the view. So the view can neither pay nor double-pay.
- The view creates no save data (nothing serialized except its settings on the page component, which are not game saves).
- Brace and #if balance checks pass for every script (a compile is still needed).

## B. Self-tests (Editor, automatic)
Production, Facility, SaveMigration, RobotWeapon, RangeProduction, Offline, RangeProjection, FacilityUpgrades, StatComparison, RangeView. All ten lines green.

## C. Manual regression (Editor)
1. Unlock and purchases: level 10 + 25,000; buy lane, robot, target unlock; failures cost nothing.
2. Weapons: assign / swap / unassign robot weapons; the inventory and equipped weapon stay consistent; nothing duplicated or lost.
3. Targets: change a robot's target (Paper / Wooden / Steel); locked targets cannot be chosen.
4. Online income: with the Range View tab OPEN for 60 s and with it CLOSED for 60 s, money gained equals passive income x 60 (within the 0.25 s display rounding). Compare lifetime earnings for both minutes: identical rate.
5. Offline: F11 simulate 1 h away; payout equals income per hour; same with the tab open or closed.
6. Upgrades: buy each once; Range View shows the new look (faster kills with fire rate, fewer misses with accuracy, shorter respawn); income numbers agree everywhere.
7. Capacity: buy Lane Capacity, then lanes beyond 10: Range View shows Previous / Next and "Lanes 11-N of N"; switching groups works; the first 10 lanes are still there.
8. Save and load: save, quit, relaunch; facility, upgrades, weapons, lanes persist; load an older v3 save; the Range View needs nothing from the save.
9. UI: all four tabs, Escape, narrow window (< 1000 px stacks the picture above the lane list), Inventory untouched.
10. Visual performance: many lanes (use dev tools) and a very fast weapon: frame rate stays steady; in the Hierarchy there are about 10 lanes' worth of objects under "RangeView (cosmetic)", not one per owned lane. Close the tab: the camera and objects stop (the object is inactive).
11. No duplicate income: watch the money counter while the picture shoots; it rises only by passive income (smooth), never in jumps per shot or per destroyed target.
