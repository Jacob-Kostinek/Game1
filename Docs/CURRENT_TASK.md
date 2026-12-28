# Current Task

## Objective
Visual Development Milestone, step **V1.1 (Foundation, baseline, capture tools, shaders, profiles)**. Implemented 2026-12-27; awaiting the director's compile/Editor test and approval. V1.2 has NOT started. Phase 7 is not started.

## What V1.1 added
Scripts/StyleLab (profiles, applier, intensity, material factory, perf overlay + baseline recorder, capture, lab controller), Scripts/Editor/StyleLabBuilder (menu builds the Style Lab shell scene), Shaders/Stylized (IF/Stylized, IF/Outline), Tools/StyleLab/make_contact_sheet.py. See Docs/STYLE_LAB.md. No gameplay, economy, save or existing scene/asset was changed.

## Honest status
Nothing here could be compiled or run on the development machine used by Claude (no Unity, no C# or shader compiler). The first Unity import is the first compile; expect fix-up iterations. No performance numbers exist yet (Docs/PERFORMANCE_BASELINE.md is a template).

## Housekeeping still open (director)
Delete obsolete scripts (DebugUpgradeShop, DebugInventoryPanel, UiTheme, DebugHealthLabel / RespawnLabel / MoneyLabel / LevelLabel, WeaponConfig); set Company / Product names; untag DevTools for build tests and re-tag before release; assign a Base Material (Unlit) to the Range View settings before the first build; supply dev PC specs and the installed Blender version.

## Note
If UI text ever disappears in Play mode, restart the Unity Editor (font atlas glitch seen 2026-12-27; not a project bug).
