# Current Task

## Objective
Phase 2, Task 2.1 — Player movement, camera, and aiming.

## Scope (only this)
- Add a player object in the Arena scene (placeholder capsule is fine).
- WASD movement using the new Input System.
- Angled top-down camera that follows the player.
- Mouse aiming: the player faces the mouse position on the ground plane.
- Movement speed lives in a data asset (ScriptableObject), not hard-coded.

## Out of scope
Shooting, enemies, health, money, saving, UI beyond a debug label if needed.

## Acceptance criteria
- Press Play from Bootstrap: Arena loads and the player moves with WASD and faces the mouse.
- Diagonal movement is not faster than straight movement.
- No Console errors or warnings introduced.
- A Windows build still runs.
- Docs updated (ARCHITECTURE implemented section, CHANGELOG).

## Previous task
Phase 1 — Project foundation: complete (2026-12-26). See CHANGELOG.md.

## Known notes
- Template sample content in the Arena scene and Assets/Settings is left as-is for now. Clean up when convenient.
