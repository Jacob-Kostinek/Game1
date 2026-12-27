# Phase 5 Regression Check

Status: code audit done; play-test reported complete by the developer on 2026-12-27 with no issues reported.

## A. Code audit (done by reading the code; nothing was run)

Checked and found consistent:
- **Shortcuts do not collide.** Pages: I (Inventory), C and B (Character), Tab (sidebar), Escape (close page). Movement: W A S D and arrow keys. Dev: F2 money, F3 XP, F4 weapon, F5 save, F6 rarity simulation, F7 loot, F9 delete save. Fire: left mouse button.
- **Old temporary panels are only referenced by each other**, so they can be deleted safely (see D).
- **Combat pause** goes through `CombatPause` (counted), is released when the navigation object is disabled, and Coming Soon pages never pause combat.
- **Pages never fire the weapon**: `UiToolkitPointerGate` reports the pointer over the interface and `WeaponController` checks `UiPointer.IsOverUi`.
- **Reload safety**: `ReloadLastSave` reads and checks the save file before touching the live game. A missing, unreadable or newer-version save changes nothing and reports an error. If applying a save fails part-way, saving is switched off so the file on disk is not overwritten by a half-loaded game.
- **Save honesty**: `SaveNow` returns the real result. The page shows "Game saved." only after the verified write succeeded, and shows the error otherwise. Autosave and backups are unchanged.
- **Delete Save** and its confirmation exist only under `UNITY_EDITOR || DEBUG`.
- Save format is unchanged (version 2).

Known limitations (not bugs in 5.5, but worth knowing):
- A reload restores money, XP, character training, weapons, equipment and locks. It does not touch health, position, enemies or loot lying on the ground (these are not saved). Loot picked up after a reload belongs to the new, unsaved state.
- Sort order and selection on the inventory page are not saved.
- Settings has no real options yet (nothing to configure).
- The DevTools object is tagged EditorOnly, so F-keys do not exist in builds (untag for build tests, re-tag before release).

## B. Play-test checklist (developer runs this in the Editor)

Do these in order. Note anything that fails.

**Navigation and pausing**
1. Open every page from the sidebar: Inventory & Equipment, Character, Save, Settings. Each opens, shows its title, and closes with X and with Escape.
2. Marketplace, Research, Robots and Statistics show a "Soon" badge, open to a "Coming Soon" page, and never say "locked".
3. While a normal page is open, enemies, bullets, spawning and player movement are paused. Close it and everything resumes where it was. While a Coming Soon page is open, combat keeps running.
4. Tab collapses and expands the sidebar; collapsed icons show tooltips (Soon badge hidden when collapsed).
5. Shortcuts: I, C and B open and close their pages; pressing a page key while another page is open switches to it. Clicking inside any page never fires the weapon.
6. (Optional) Tick "Starts Locked" on one entry: it is greyed with its hint as a tooltip and cannot open. Untick it afterwards.

**Inventory, equipment, selling, locking**
7. Press F7 / Shift+F7 for drops and pick them up. They appear in the inventory page with rarity colors and roll quality.
8. Sort by each chip, then click the same chip to reverse.
9. Equip a weapon (also with a full inventory of 50). The old weapon returns to the list. Fire it: effective DPS matches the Character page.
10. Lock and unlock a weapon, including the equipped one. A locked weapon cannot be sold. Locks survive equip and unequip.
11. Sell a Common weapon (one click) and an Epic or better (two clicks). Selecting another weapon or closing the page cancels the confirmation. Money updates in the HUD.

**Character training**
12. Buy Damage Training and Rapid Fire (F2 for money). Cost grows 25% per level, bonus +5% per level. Buttons disable when you cannot afford them. Stats, money and DPS refresh immediately.

**Saving and loading**
13. Save page: last save time and version are shown. Press Save Now: "Game saved." and the time updates.
14. Make progress (buy something, sell something, pick up a weapon) WITHOUT saving. Press Reload Last Save: a warning explains that progress is discarded. Cancel changes nothing. Confirm: money, upgrades, inventory, equipment and locks return to the last saved state.
15. Stop Play mode and start again: everything loads. F5 saves, and F9 deletes the save (Delete Save on the page asks for confirmation first, and the page says saving is off until restart).
16. Failure honesty (optional): make `save.json` unreadable in the save folder and press Reload Last Save. An error is shown and your current game is unchanged.
17. Delete Save does not exist in a Windows build without Development Build.

**General**
18. Resize the Game window: all pages scale. The Console shows no errors.

## C. Result

Fill in after testing:
- [x] Developer reported Task 5.5 and the regression check done (no issues reported)
- Issues found: none reported

## D. Cleanup list (safe to delete in Unity once the checks pass)

`DebugUpgradeShop.cs`, `DebugInventoryPanel.cs`, `UiTheme.cs`, `DebugHealthLabel.cs`, `DebugRespawnLabel.cs`, `DebugMoneyLabel.cs`, `DebugLevelLabel.cs` (in `Scripts/UI`) and `Scripts/Weapons/WeaponConfig.cs`. Nothing else references them.
