# Current Task

## Objective
Phase 4, Task 4.4 — Selling weapons and item locking (approved with clarifications; code written, awaiting verification).

## Scope
- `ItemLocks` (locked weapon ids), `SellValueConfig` (values per rarity, level growth, confirmation threshold), `WeaponSeller` (sell rule), `PlayerWeaponTrading` wrapper.
- Temporary panel: Equip, Lock/Unlock and Sell buttons, sell value shown before selling, `[L]` marker, Lock/Unlock also for the equipped weapon, confirmation for Epic+.

## Out of scope
Salvaging, crafting, marketplace, automatic or bulk selling, roll quality or upgrade influence on value, saving lock state (4.5).

## Acceptance criteria
- Sell value shown; selling adds money and removes the weapon.
- Locked weapons cannot be sold; the equipped weapon cannot be sold.
- Lock survives equipping and unequipping.
- Epic+ needs a second click; selecting another weapon or closing the panel cancels it.
- No Console errors.
