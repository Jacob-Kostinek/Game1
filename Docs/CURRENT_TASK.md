# Current Task

## Objective
Phase 5, Task 5.1 — UI foundation and combat HUD (approved; code written, awaiting verification).

## Scope
- UI Toolkit foundation: `Theme.uss` (shared look), `Hud.uxml`, a PanelSettings asset (scale with screen size, 1920x1080), `UiToolkitSetup`, `StatBarView`, `UiToolkitPointerGate`.
- Combat HUD (`HudView`): health bar, level and XP bar, money, equipped weapon (rarity color), respawn countdown.
- Remove the old IMGUI health, respawn, money and level labels from the Player.

## Out of scope
Sidebar and navigation (5.2), inventory screen (5.3), training screen (5.4), other pages (5.5), tooltips, final art.

## Acceptance criteria
- HUD shows live health, XP/level, money, equipped weapon and respawn countdown.
- It scales correctly when the window is resized (including Game view aspect changes).
- The HUD does not block shooting or movement; B and I panels still work.
- No Console errors; saving and gameplay unchanged.
