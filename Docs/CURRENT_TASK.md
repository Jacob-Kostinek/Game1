# Current Task

## Objective
Phase 2, Task 2.4 — Player death and respawn; continuous enemy respawning.

## Scope (only this)
- When the player's health reaches 0: player controls and shooting are disabled, then after ~5 seconds (configurable) the player respawns at a safe spawn point with full health.
- Player keeps all permanent progression on death (nothing exists yet to lose; do not add any loss).
- A spawner keeps a target number of enemies alive in the arena: when one dies, a new one spawns after a short delay at a random spawn point away from the player.
- Spawner and respawn values come from config assets.

## Out of scope
Money rewards (2.5), shop (2.6), saving (2.7), multiple enemy types, arena unlocking.

## Acceptance criteria
- Dying disables movement/shooting and shows a simple "Respawning in N" message.
- After the configured delay the player is back at the spawn point at full health and enemies resume.
- Killing enemies causes replacements to appear indefinitely, up to the configured alive count.
- All new numbers come from config assets. No Console errors; docs updated.

## Done recently
- Task 2.3 — enemy and player health (2026-12-26). See CHANGELOG.md.

## Known notes
- Template sample content is left as-is for now.
