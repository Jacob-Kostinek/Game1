# Current Task

## Objective
Phase 2, Task 2.6 — A simple upgrade shop for weapon stats.

## Scope (only this)
- `UpgradeDefinition` ScriptableObjects: id, name, which stat it improves, base cost, cost growth per level (default 1.25), bonus per level, optional max level.
- Plain C# `UpgradeState` rule: current level per upgrade id, cost of next level, `TryPurchase(wallet)`.
- Two starter upgrades (all numbers in assets, preliminary):
  - Damage Training (minor): base cost 250, +10% pistol damage per level.
  - Rapid Fire (significant): base cost 1,000, +10% fire rate per level.
- `WeaponController` applies upgrade bonuses on top of the WeaponConfig values.
- Temporary shop panel (IMGUI), toggled with the B key, listing upgrades, level, cost and a Buy button.

## Out of scope
Permanent saving of upgrade levels (2.7), inventory, loot, new weapons, final UI.

## Acceptance criteria
- Buying deducts money, raises the level, and increases the cost by the configured growth (250, 313, 391, ...).
- Damage/fire rate visibly change after purchase (enemies die in fewer hits / faster fire).
- Cannot buy without enough money; money never goes negative.
- All costs and bonuses come from assets. No Console errors; docs updated.

## Done recently
- Task 2.5 — money (2026-12-26). See CHANGELOG.md.

## Known notes
- Upgrade levels are not saved yet (Task 2.7).
