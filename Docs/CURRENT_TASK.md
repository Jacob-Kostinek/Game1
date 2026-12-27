# Current Task

## Objective
Phase 4, Task 4.2 — Loot drops and a simple inventory (approved by the game director; code written, awaiting verification).

## Scope
- `LootTableConfig` (ScriptableObject): per enemy, equipment drop chance per kill (Grunt: 5% preliminary), which weapon definitions can drop (weights), item level (Grunt: 1, Arena 1).
- `Inventory` (plain C#): list of `WeaponInstance`, add/remove/find by id, capacity limit (configurable, 50 preliminary), `Changed` event. `PlayerInventory` wrapper.
- Drop: on enemy death, roll drop chance, generate a weapon with the existing `WeaponGenerator`, spawn a simple world pickup (colored cube by rarity) at the death position.
- Pickup: walk near to auto collect (pickup radius configurable). If the inventory is full the pickup stays on the ground.
- Temporary IMGUI inventory list (I key, does not block movement) showing rarity color, name, item level, damage, fire rate.

## Out of scope
Equipping (4.3), selling/locking (4.4), saving items (4.5; inventory resets on restart for now), auto loot, filters, sorting, salvaging, other item types.

## Acceptance criteria (draft)
- Killing Grunts sometimes drops weapons; walking over them adds them to the list.
- Rarity colors match the config; drop rate is configurable per enemy.
- Full inventory leaves pickups on the ground.
- No Console errors; existing features unchanged.
