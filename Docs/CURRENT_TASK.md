# Current Task

## Objective
Phase 4, Task 4.5 — Saving inventory, equipped weapon and locks (approved; code written, awaiting verification).

## Scope
- Save version 2. `SaveData` gains: list of saved weapons (id, definition id, rarity as its permanent number, item level, rolled damage and fire rate, roll qualities), the equipped weapon's id, and the list of locked weapon ids. `SaveMigration` upgrades version 1 files (they load with the starter pistol and an empty inventory) and old saves keep money, upgrades and XP.
- Weapons are saved with their exact rolled values, so later config changes never alter owned weapons. Unknown weapon types or ranks in a save are skipped with a warning and kept in a separate "unreadable items" backup so nothing is silently lost.
- Loading restores: inventory (respecting capacity), equipped weapon (or the starter pistol if none), locks (only for weapons that exist). Duplicate ids are rejected.
- The equipped weapon is stored separately from the inventory list; a weapon can never exist in both.
- F9 dev tool still deletes saves. Existing autosave, backups and quit-save keep working.

## Out of scope
Cloud saves, encryption, new item types, loot pickups on the ground (not saved), robots.

## Acceptance criteria (draft)
- Collect weapons, equip one, lock one, restart Play Mode: everything is restored exactly (same ids, rarities, stats).
- A version 1 save from before this task still loads and then upgrades.
- Corrupt or odd weapon entries do not crash loading.
