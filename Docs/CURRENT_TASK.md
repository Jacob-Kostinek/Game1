# Current Task

## Objective
Phase 2, Task 2.3 — One enemy type that chases and attacks the player; player health.

## Scope (only this)
- Enemy chases the player and attacks when close (melee, damage over a cooldown), stats in an `EnemyConfig` ScriptableObject.
- Enemy has health (`Damageable`) and dies when shot.
- Player has health (`Damageable`) and takes damage from the enemy.
- Simple on-screen health readout for the player (temporary, minimal).

## Out of scope
Player death/respawn (Task 2.4), enemy respawning (2.4), money (2.5), loot, multiple enemy types, advanced AI/NavMesh.

## Acceptance criteria
- An enemy moves toward the player and damages them at the configured rate when in range.
- Shooting the enemy kills it after the configured number of hits.
- Player health decreases and is visible; the game does not crash or error at 0 health (death handling comes in 2.4).
- All enemy numbers come from the config asset.
- No Console errors; docs updated.

## Done recently
- Task 2.2 — pistol shooting (2026-12-26). See CHANGELOG.md.

## Known notes
- Template sample content is left as-is for now.
