# Current Task

## Objective
Phase 4, Task 4.3 — Equipping a primary weapon (approved with clarifications; code written, awaiting verification).

## Scope
- `PlayerEquipment` (plain C# `EquipmentSlots` + MonoBehaviour wrapper): one Primary Weapon slot holding a `WeaponInstance`.
- Starter weapon: a new game gives a fixed Common Pistol (item level 1, average rolls: quality 0.5), already equipped.
- Equipping from the I panel (click to select, then press the Equip button; a comparison of selected vs equipped is shown): the equipped weapon moves back into the inventory, the clicked one moves into the slot. The equipped weapon is NOT in the inventory list (so it can never be sold or given to a robot while equipped). The panel shows the equipped weapon at the top.
- `WeaponController` fires using the equipped instance: damage and fire rate = rolled values x character training multipliers; bullet speed, range and bullet prefab come from the weapon's definition (adds `bulletPrefab` to `WeaponDefinition`).
- The old prototype `WeaponConfig` is retired (kept in the project, unused).

## Out of scope
Secondary weapon and armor slots, selling and locking (4.4), saving equipment (4.5; starter pistol is recreated each run until then), weapon upgrades, robots.

## Acceptance criteria (draft)
- Game starts with the starter Pistol equipped and shooting like before.
- Equipping an SMG visibly changes fire rate and damage; training bonuses still apply on top.
- Swapping returns the old weapon to the inventory; works even when the inventory is full.
- No Console errors.
