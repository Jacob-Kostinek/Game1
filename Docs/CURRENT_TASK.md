# Current Task

## Objective
Phase 3, Task 3.1 — Basic character experience and levels.

## Scope (only this)
- `LevelCurveConfig` (ScriptableObject): XP needed for each level via a formula (base XP, growth per level) and a max level; values editable without code.
- Plain C# `CharacterLevel` rule: `long` XP, current level, XP into the level, `AddXp`, a `LevelUp` event, and no hard-coded numbers.
- Enemies give XP on death (`EnemyConfig.xpReward`, Grunt = 5 as a starting value).
- Temporary on-screen level / XP readout (IMGUI), numbers through `NumberFormatter`.
- XP and level persist in the save file (SaveData version stays 1 unless the shape needs migration; add a migration step if it does).
- Dev tool: hotkey to add XP (Editor/debug only).

## Out of scope
Stat points, level-based stat bonuses, skills, talents, weapon mastery (Phase 7). Levels do nothing mechanically yet.

## Acceptance criteria
- Killing enemies raises XP and levels using the configured curve; the readout updates.
- XP and level survive restarting Play Mode.
- Existing saves (money, upgrades) still load.
- No Console errors; docs updated.

## Done recently
- Phase 2 complete (movement, shooting, enemies, death/respawn, money, character training, saving).
- Shop panel no longer blocks movement (2026-12-26).

## Known notes
- Also worth doing soon: a Windows build test of saving (Application.persistentDataPath).
