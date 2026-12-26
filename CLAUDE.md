# CLAUDE.md — Project Instructions

Hybrid incremental RPG / looter-shooter / automation game for Windows PC (Steam). Developer: Infinity Forge Games. Game name: TBD.
Unity 6.7 LTS (6000.7.0f1), URP, C#. Single-player first. Permanent progression only.

## Read first
- `Docs/CURRENT_TASK.md` — the one objective being worked on now
- `Docs/ROADMAP.md` — phases and status
- `Docs/ARCHITECTURE.md` — conventions and system responsibilities
- `Docs/DECISIONS.md` — approved decisions (override the design doc where they differ)
- `Docs/GAME_DESIGN.md` — full long-term vision (large; read only the sections you need)

## Hard rules
1. Work on ONE objective at a time. Stop when it is done.
2. Never introduce prestige, ascension, rebirth, or any mandatory progression reset.
3. Do not silently change approved gameplay requirements. Ask first.
4. Inspect existing files before editing. Do not invent files, classes, or scenes.
5. Do not rewrite working systems without a reason.
6. Keep balancing values data-driven (ScriptableObjects / config), never hard-coded.
7. Gameplay rules in plain C# classes; MonoBehaviours only for Unity-specific behavior and presentation.
8. Large values: `double` for money/damage/health/production, `long` for XP and counts. Never compare floating-point values for equality in economy logic. Format numbers in one central place.
9. Saves are versioned JSON with backups; never break existing player saves.
10. Developer/cheat tools must be excluded from release builds.
11. Do not claim code is tested unless it was actually run. Report known bugs and unfinished work.
12. Only one AI assistant modifies project files at a time. Update the docs when finishing a task.
13. Do not describe planned features as implemented.

## Workflow
- Commit after each working step (Git). Large binary assets use Git LFS.
- Update `Docs/CURRENT_TASK.md`, `Docs/CHANGELOG.md` and other docs at the end of each task.
- Unity skills: use the Unity plugin skills (e.g. `/unity:`) and the `unity-pipeline` skill for live Editor control (`unity status`).
