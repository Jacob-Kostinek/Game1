# Current Task

## Objective
Phase 5, Task 5.4 — Character training and statistics page (approved; code written, awaiting verification).

## Proposed scope
- New UI Toolkit page `CharacterPage.uxml` + `CharacterPageView` (presentation only) on the existing "character" navigation entry; replaces the temporary IMGUI B shop (`DebugUpgradeShop`).
- Training section: one card per `CharacterUpgradeDefinition` (name, level, total bonus, next-level bonus, cost, Buy button disabled when unaffordable or maxed). Uses existing `CharacterUpgrades.TryPurchase` and `Wallet`; costs and numbers via `NumberFormatter`. Shows money. Cards are generated from data, so new upgrades appear automatically.
- Statistics section (read-only): character level, XP progress and XP to next level, damage and fire-rate multipliers, equipped weapon base DPS vs DPS with training, current money.
- Tooltips on stats and upgrades; shared styles from `Theme.uss`.
- Shortcut: C and B both open and close the page (set in navigation data). Page pauses arena combat (default).

## Out of scope
Per-weapon upgrades, robot upgrades, respec, new stats or new upgrade types, lifetime statistics (kills, playtime), skill trees.

## Acceptance criteria
- Buying works exactly like the old B shop (cost growth 25%, +5% per level), the wallet and HUD update immediately, and the weapon's effective DPS changes.
- Buttons are disabled when unaffordable; money changes while the page is open refresh the buttons.
- Saving and loading keep levels. No Console errors. B shop removed.
