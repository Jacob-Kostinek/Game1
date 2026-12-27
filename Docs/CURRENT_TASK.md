# Current Task

## Objective
Phase 5, Task 5.3 — Inventory and equipment page (approved with additions; code written, awaiting verification).

## Scope
- UI Toolkit inventory page replacing the IMGUI I panel: equipped card, weapon list with roll quality and capacity, sorting, details and comparison, Equip/Lock/Sell with the existing safety rules and Epic+ confirmation, tooltips, `I` shortcut.

## Out of scope
Filtering, searching, bulk actions, automatic loot management, armor/accessories/secondary weapons, upgrades, salvaging, robot assignment, item icons.

## Acceptance criteria
- All actions of the old panel work: select, compare, equip (also when full), lock/unlock (also the equipped weapon), sell with confirmation; confirmation resets on selection change or closing.
- Buttons are disabled when unavailable; the page updates immediately after equip, sell, lock, unlock and when loot is picked up.
- Sorting changes only the displayed order; roll quality shows in list and details.
- `I` opens and closes the page; arena combat pauses; no Console errors; saving unchanged.
