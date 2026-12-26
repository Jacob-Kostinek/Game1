# Changelog

## 2026-12-26 — Phase 2, Task 2.1: movement, camera, aiming
- Added `PlayerController` (WASD/arrow movement via Input System, mouse aiming on a ground plane), `MovementMath` (diagonal-safe velocity), `PlayerMovementConfig` (ScriptableObject: move speed, gravity) and `FollowCamera` in Assets/Game/Scripts/Player (namespace `InfinityForge.Player`).
- Arena scene: added Floor plane, Player capsule (CharacterController) with a nose cube, camera follow.
- Verified by the game director in Play Mode: movement and aiming work.

## 2026-12-26 — Phase 1: foundation
- Created Unity 6000.7.0f1 URP project (Universal 3D template).
- Initialized Git with Git LFS and a Unity .gitignore; pushed to private GitHub repository.
- Added `com.unity.pipeline` 1.2.0 and project-local `unity-pipeline` skill for Claude Code.
- Added project documentation (CLAUDE.md, README.md, Docs/*) and the Assets/Game folder skeleton.
- Added scenes `Bootstrap` (build index 0) and `Arena` (renamed template SampleScene) in Assets/Game/Scenes.
- Added `Bootstrap.cs` (Assets/Game/Scripts/Core): loads the Arena scene on start.
- Verified: Play Mode works (Bootstrap -> Arena, no Console errors) and a Windows build succeeds and runs.
- No gameplay code exists yet.
