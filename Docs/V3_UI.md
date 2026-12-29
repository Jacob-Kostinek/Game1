# V3 Production UI Overhaul (implemented 2026-12-29; NOT compiled or run in Unity; performance unmeasured)

Goal: one cohesive production interface (P2 palette, Barlow / Barlow Condensed, duotone icons) with a reusable component kit, ready for future systems. **No gameplay, balance, economy, save, camera or automation change.**

## What changed
| Area | Change |
|---|---|
| Theme | `Assets/Game/UI/USS/Theme.uss` re-based on P2 tokens (`--color-*`, sizes 16/18/40 px, Barlow fonts via `-unity-font`). Old class names kept, so every page picks up the new look; new component classes are in the section "V3 component library" at the bottom. Hard-coded colours were mapped to tokens. |
| Icons | `Scripts/UI/Kit/UiIcons.cs`: 40 original duotone icons drawn with Painter2D (text-defined shapes). Add an icon = add one `case`. |
| Kit | `Scripts/UI/Kit/UiKit.cs`: buttons (primary / secondary / danger / ghost / icon), chips, cards, section headers, empty + locked states, key-value rows, search field, `UiTabs`, `CurrencyDisplay`, `UpgradeCard`, tooltip helper. Sliders / toggles / dropdowns are the UI Toolkit controls, styled by the theme. |
| Navigation | New page list (Gameplay: Combat, Dimensions, Arenas, Bosses; Character: Character, Inventory & Equipment, Skills, Talents, Pets; Economy: Shop, Crafting, Salvaging; Automation: Shooting Range, Mining, Manufacturing, Research; Progress: Statistics, Bestiary, Collections, Achievements; General: Settings, Save Management). Only Combat, Character, Inventory, Shooting Range, Settings, Save open real pages; all others show **Coming Soon** (badge, dimmed, no functional buttons). `NavigationConfig.EffectivePages` merges the list with the asset **without editing the asset** (old ids `marketplace` and `robots` are hidden). Selected indicator = left accent bar + selected fill; lock icon for locked pages; collapsed mode shows icons + tooltips; list scrolls. Keyboard: existing shortcuts, Tab, Esc, **PageUp / PageDown** (while a page is open) cycle available pages. Arrow keys are NOT used (they move the player). Typing in a search box suppresses shortcuts (`UiTextFocus`). |
| HUD | `Hud.uxml` + `HudView`: top-left level badge, health, XP; top-right money (+ passive income when a facility exists); bottom-left equipped weapon (rarity colour, item level, base DPS); respawn panel upper-centre. Centre stays clear. Moves with the sidebar state. Hidden while a combat-pausing page is open (unchanged). |
| Notifications | `UiOverlay` (runtime object, own UIDocument, no scene edit): toasts for level-up, loot (rare+ prominent, commons aggregated), inventory full (new one-way event `PresentationEvents.InventoryFull`), save completion, purchases, training upgrades, sales, equip, insufficient funds, errors. `NotificationQueue` rules: same key merges (count/amount add up), max 4 visible, low priority dropped first, higher priority lasts longer. Presentation only. |
| Dialog | `UiOverlay.Confirm(...)`: modal confirmation (Esc / Cancel / click outside closes). Used for Save > Reload and developer Delete. If it cannot be shown, the destructive action is NOT performed. Sale confirmation on the Inventory page is unchanged (two-click). |
| Tooltips | `TooltipController`: rich text (`<color=#4ADE80>`), clamps right and bottom (flips above the pointer), `TooltipController.Current` for kit components. |
| Inventory | Search (all words, name + rarity), rarity / weapon-type / lock filters, existing sort chips, "Showing x of y", virtualized `ListView` (62 px rows, only visible rows exist), lock icon, long names ellipsised (full name in tooltip), empty states (no weapons / no matches + Clear filters), scroll position and selection kept across refreshes. Details, comparison (absolute + %), Equip / Lock / Sell and sale confirmation unchanged. |
| Character | Cards are the reusable `UpgradeCard` (level, current bonus, next-level bonus in green, cost, "Need N more", tooltip with exact now/next values), stacked layout when narrow. Labelled as character training (not equipment). Costs untouched. |
| Shooting Range | Same page and rules; tabs now use the shared tab style (pinned overview strip is the Overview), purchases raise notifications, disabled purchase buttons explain why in a tooltip. Projected-income comparisons were already present and use the existing calculators. |
| Settings | Tabs: Graphics, Visual Effects, Combat Presentation, Camera, Accessibility, Controls (read-only reference), Save Management (opens that page). Only implemented settings. Audio / Gameplay placeholders removed. Persistence still `visual_preferences.json`. |
| Dev | `Ctrl+F1` panel (`DevUiTools`): sample/burst notifications, dialog, fill inventory, huge money. Switches saving off for the session. `UiSelfTest` (queue rules, filters, page list, icons) is part of the regression suite (Ctrl+F8). |

## Files
New: `Scripts/UI/Kit/{UiIcons,UiKit,UiTextFocus,InventoryViewFilter}.cs`, `Scripts/UI/Notifications/{NotificationQueue,UiOverlay}.cs`, `Scripts/UI/Dev/{DevUiTools,UiSelfTest}.cs`, `Docs/V3_UI.md`, `Docs/V3_TESTS.md`.
Modified: `UI/USS/Theme.uss`, `UI/UXML/{Hud,Navigation,InventoryPage,ShootingRangePage}.uxml`, `Scripts/UI/{HudView,InventoryPageView,CharacterPageView,SettingsPageView,SavePageView,ShootingRangePageView}.cs`, `Scripts/UI/Navigation/{NavigationConfig,NavigationController,NavigationView,PageHost,TooltipController}.cs`, `Scripts/Loot/LootPickup.cs` (raises full-inventory + item name; behaviour unchanged), `Scripts/Presentation/PresentationEvents.cs` (`LootEvent.label`, `InventoryFull`), `Scripts/Benchmarks/RegressionSuite.cs`.

## Unity setup
None required: no scene or asset edits. Open the project, let it compile. Optional: on the NavigationConfig asset use the context menu "Add Missing Default Pages" to write the new pages into the asset (not needed; the runtime merge does it).

## Design decisions
- Reuse the existing class names and architecture (PageHost, NavigationController, page views) instead of a new framework; restyle by tokens.
- Runtime-created overlay for notifications/dialog (like PresentationRoot) so no scene serialization changes.
- Notifications are presentation only: gameplay raises one-way events, never reads UI.
- Virtualization with `ListView` for the only unbounded list (inventory). Other lists (robots, targets, upgrades) are bounded by facility limits and still rebuild on change (selection/scroll preserved as before).
- Coming-soon pages are visible but inert (no functional buttons) so the final navigation structure is visible without implying features.

## Known limitations / not done
- Nothing was compiled, run or looked at: layout, colours, font rendering of the Barlow files through USS `-unity-font`, ListView row height, dropdown popup styling and Painter2D icons are all UNVERIFIED.
- The Range page keeps its existing structure (pinned overview + 4 tabs); it was restyled and wired to notifications, not rebuilt; robot lists with very many robots are not virtualized.
- Slider / toggle / dropdown skins rely on selectors for the built-in UI Toolkit controls; they may need small tweaks after first look.
- No per-setting reset (one reset for all visual settings, as before); no key rebinding (read-only controls list).
- HUD weapon shows level + BASE DPS only (no ammo/abilities exist).
- Performance: no measurement; V2.7 benchmark numbers are still outstanding (`PERFORMANCE_BASELINE.md` unchanged, NOT MEASURED).
