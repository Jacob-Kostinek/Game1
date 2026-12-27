# Current Task

## Objective
Phase 4, Task 4.1 — Weapon data foundation (approved by the game director).

## Scope
- `Rarity` (7 tiers), `WeaponCategory`, `WeaponDefinition` assets (Pistol, SMG, Assault Rifle), `WeaponGenerationConfig` (rarity weights, roll ranges, item level growth).
- `WeaponInstance` (unique id, rarity, item level, rolled damage and fire rate, roll qualities) and `WeaponGenerator`.
- Dev tools: F4 generates one weapon; F6 / Shift+F6 simulate 100,000 / 1,000,000 rarity rolls and log a summary.

## Out of scope
Inventory, enemy drops, equipping, selling, saving weapons, upgrades per weapon, elemental, crits, magazine/reload, robots, arena loot tables.

## Acceptance criteria
- Compiles without errors or warnings.
- F4 logs weapons with varying rarity and stats. With "Force Rarity" on, Epic and Legendary of the same type and level show overlapping stats.
- Simulation of 1,000,000 rolls matches expected percentages (Common ~60%, Divine ~0 to 10 hits).
- Higher item level clearly raises damage; a Common at a high level beats a Legendary at level 1.
- The game still plays exactly as before.

## Known notes
- Windows build save test still pending.
