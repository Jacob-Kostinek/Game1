# Current Task

## Objective
Phase 2, Task 2.5 — Money rewards and a basic money display.

## Scope (only this)
- A `Wallet` rule class (plain C#, `double` money) with Add / TrySpend and a Changed event; no floating-point equality checks.
- Enemies pay a money reward on death; the reward amount lives in `EnemyConfig`.
- Money is shown on screen (temporary IMGUI label, same as health).
- Number formatting goes through one central `NumberFormatter` utility (simple for now: 1,234 / 1.23K / 1.23M).

## Out of scope
Shop/upgrades (2.6), saving (2.7), loot, XP.

## Acceptance criteria
- Killing an enemy increases the displayed money by the configured reward.
- Dying does not reduce money.
- Money values display through the central formatter.
- No Console errors; docs updated.

## Done recently
- Task 2.4 — death, respawn, enemy respawning (2026-12-26). See CHANGELOG.md.

## Known notes
- Money is not saved yet (Task 2.7).
