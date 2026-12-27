# Current Task

## Objective
Phase 2, Task 2.6 — Permanent character training upgrades and a temporary shop.

## Scope (only this)
- `CharacterUpgradeDefinition` assets: permanent id, name, stat, base cost, cost growth (1.25), bonus per level, max level.
- Plain C# `CharacterUpgrades` rule: levels by id, next cost, purchase via the Wallet, additive multipliers.
- Two upgrades (preliminary values, all in assets):
  - Damage Training: 2,500 base cost, +5% damage per level.
  - Rapid Fire: 5,000 base cost, +5% fire rate per level.
- Character multipliers apply to whichever weapon is equipped (not weapon-specific).
- Temporary shop panel (IMGUI) toggled with B.

## Out of scope
Per-weapon upgrades (later: attached to weapon instances, cheaper, ~250 start), applying character upgrades to robots (they must NOT apply automatically), saving of upgrade levels (Task 2.7), inventory, loot, final UI.

## Acceptance criteria
- Buying deducts money, raises the level, and the next cost follows 2,500 -> 3,125 -> 3,906 ...
- Damage and fire rate noticeably increase after buying; cannot buy without enough money.
- While the shop is open the player cannot move or shoot; closing it restores control.
- All values come from assets. No Console errors; docs updated.

## Done recently
- Task 2.5 — money (2026-12-26). See CHANGELOG.md.

## Known notes
- Upgrade levels are not saved yet (Task 2.7).
- Test with the F2 dev hotkey (adds 1,000 money).
