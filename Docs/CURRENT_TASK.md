# Current Task

## Objective
Phase 2, Task 2.7 — Basic saving (versioned JSON with backups).

## Scope (only this)
- `SaveData` (plain C# class) with a `version` field: money, character upgrade levels (by permanent id), and the time of the last save.
- `SaveService` (plain C#): write to a temp file then swap it in, keep rotating backups (e.g. 3), load with fallback to the newest valid backup if the main file is corrupt, and a migration hook for older versions.
- Newtonsoft JSON (`com.unity.nuget.newtonsoft-json`) for serialization.
- A `GameSaveController` (MonoBehaviour) that loads on start, autosaves on an interval (setting in a config asset) and on quit, and applies/collects the Wallet and CharacterUpgrades state.
- Dev tools (Editor/development only): a hotkey to force save, and one to delete the save file.

## Out of scope
Offline progression (later), inventory/equipment saving, cloud saves, a save-slot UI.

## Acceptance criteria
- Money and character upgrade levels survive quitting and restarting Play Mode and a Windows build.
- A corrupted main save falls back to a backup instead of crashing or wiping progress.
- The save file contains a version number; no existing progression is ever discarded silently.
- No Console errors; docs updated.

## Done recently
- Task 2.6 — character training upgrades (2026-12-26). See CHANGELOG.md.

## Known notes
- Saves go to Application.persistentDataPath.
