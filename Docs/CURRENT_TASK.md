# Current Task

## Objective
Visual Development Milestone: **Faceted Natural experiment and V1.3 (UI boards, icons, fonts, P1/P2 palettes, dimension palette boards)** are implemented (2026-12-27) and await compile, font download, screenshots and the director's review. V1.2 functional tests, screenshots and performance reports are still outstanding. V1.4 is NOT started (needs approval). Phase 7 is not started.

## What V1.3 added
See Docs/STYLE_LAB.md (Faceted Natural, UI boards, palette boards) and Docs/VISUAL_DIRECTION.md. Fonts must be downloaded by the director.

## What V1.2 added
See Docs/STYLE_LAB.md: runtime-built Grassland and Facility, procedural Player/Swarmer/Brute/Spitter, Pistol/SMG/Assault Rifle, pooled effects, mock damage numbers, loot beams for 7 rarities, stress presets, camera modes (gameplay/rarity row/inspect), lab panel (F1), point/spot lights in the Stylized shader, fair-comparison tools. No gameplay, economy, save or existing scene/asset changed.

## Honest status
V1.2 could not be compiled or run by Claude (no Unity, no C# or shader compiler); only brace/#if balance was checked. The first Unity import is the first compile; expect fix-up iterations. No performance numbers exist yet.

## Housekeeping still open (director)
Delete obsolete scripts (DebugUpgradeShop, DebugInventoryPanel, UiTheme, DebugHealthLabel / RespawnLabel / MoneyLabel / LevelLabel, WeaponConfig); set Company / Product names; untag DevTools for build tests and re-tag before release; assign a Base Material (Unlit) to the Range View settings before the first build; supply dev PC specs and the installed Blender version.

## Note
If UI text ever disappears in Play mode, restart the Unity Editor (font atlas glitch seen 2026-12-27; not a project bug).
