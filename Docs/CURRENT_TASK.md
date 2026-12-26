# Current Task

## Objective
Phase 2, Task 2.2 — Pistol shooting (hold-to-fire) and a target to damage.

## Scope (only this)
- Pistol with hold-to-fire (left mouse button), fire rate, damage, range and bullet speed in a ScriptableObject (`WeaponConfig`).
- Projectiles that travel in `AimDirection`, hit things, and disappear.
- A reusable plain-C# `Health` rule class plus a `Damageable` MonoBehaviour wrapper.
- One stationary placeholder target (cube) that takes damage and is destroyed at 0 health.

## Out of scope
Enemy movement/attacks, player health UI, reloading, loot, money, saving.

## Acceptance criteria
- Holding the left mouse button fires at the configured rate toward the mouse.
- Bullets damage the target; target dies after the configured number of hits.
- All weapon numbers come from the config asset.
- No Console errors; docs updated.

## Done recently
- Task 2.1 — movement, camera, aiming (2026-12-26). See CHANGELOG.md.

## Known notes
- Template sample content is left as-is for now.
