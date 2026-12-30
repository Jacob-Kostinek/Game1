# UI Density and Layout Refinement

STATUS: IMPLEMENTED, NOT COMPILED, NOT RUN IN UNITY, NOT VISUALLY CHECKED. Written without access to Unity; the Editor is the first compile and the first look. Nothing here is a measured or observed result. See `UI_DENSITY_TESTS.md`.

Purpose: make the production UI an information-dense PC incremental-RPG interface (many upgrades, skills, facilities and arenas to manage) instead of oversized mobile-style cards. This is a layout and usability refinement only: the P2 dark industrial theme, palette, Barlow / Barlow Condensed, duotone icons, rarity colours, component architecture and ALL gameplay are unchanged (costs, effects, enemy stats, populations, progression, skills, talents, production, equipment and saves are not touched).

## 1. What was added
| Piece | File | Notes |
|---|---|---|
| Interface preferences | `Scripts/UI/Kit/UiPreferences.cs` | `UiPreferences` (scale 75/85/90/100/110/125/150 %, density Compact/Standard/Comfortable) and `UiPreferencesStore`. Own file `ui_preferences.json` in `persistentDataPath`, never the character save. Defaults: 100 %, Compact. Invalid files fall back to defaults (broken file kept as `.invalid`); a hand-edited scale snaps to the nearest option. |
| Applier | `Scripts/UI/Kit/UiLayout.cs`, `UiLayoutRunner.cs` | Every themed document registers its root (`UiToolkitSetup.ApplyTheme`, `UiOverlay`); the density class (`density--compact` / `--standard` / `--comfortable`) is put on each root and re-applied when the preference changes. Scale = PanelSettings reference resolution (1920 x 1080 divided by the scale); original values are restored when the game stops, so the project asset is never left changed. |
| Settings controls | `SettingsPageView.cs` | New first tab "Interface": scale dropdown, density dropdown, reset button. Changes apply immediately (live preview) and are saved at once. |
| Compact upgrade row | `Scripts/UI/Kit/UiUpgradeRow.cs` | `UpgradeRowData` + `UiUpgradeRow.Create`: icon, name, rank / max, current -> next, effective improvement, cost (green accent when affordable, red cost when not), Buy button, MAX indicator; the description is a hover tooltip. Reusable for skills, research, mining, manufacturing, crafting. |
| Styles | `UI/USS/Theme.uss` (new section at the end) | Slim dark scrollbars, density blocks, `wp-*` (split panel, tiles, compact cards) and `upg-*` (upgrade rows) classes. |
| Self-test | `UiLayoutSelfTest.cs` | Registered in the regression suite (Ctrl+F8): clamping, scale maths, parsing, defaults. |

## 2. Density versus scale
- **Density** changes spacing, padding, row heights and component layout (and nudges text by a step or two: Compact body 16 / small 14, Standard 18 / 16 as before, Comfortable 19 / 17). It is NOT done by shrinking fonts alone.
- **Standard** is the pre-density look (no overrides). **Compact** (default) tightens buttons (28 px), tabs, cards, rows, bars, sidebar items (34 px), dialogs. **Comfortable** is roomier than before.
- **Scale** resizes everything uniformly through the panel reference resolution. The sidebar widths and the HUD offsets stay in panel units, so they scale with it and do not collide.
- Both can be combined freely; the page layouts use flexible widths with minimum widths and scroll rather than shrink text.

## 3. Refined pages
Global (all pages through shared classes): page padding, header, title, buttons, tabs, chips, cards, key/value rows, stat rows, bars, skill rows, weapon rows, range tiles and upgrades, settings rows, save cards, dialogs, sidebar. Redesigned (layout, not just spacing): **Arenas** (split panel), **Dimensions** (two-column wrap), **Bosses** (two-column wrap), **Settings** (Interface tab). Character, Attributes, Training, Detailed Statistics, Inventory, Skills, Talents, Shooting Range and Save get the global compaction only; their structure was left alone (no talent tree layout change, no gameplay change).

## 4. Arenas page
Top bar: Arenas / Compare switch, one-line hint (full text in a tooltip), money. Left panel: the selected dimension (Grasslands) with unlocked count, then the arena list: one line each with number, name, "Boss" tick when its boss is defeated, and Current / mastery level / Locked. Right panel (one scroll area only, the rest stays pinned): arena name, state chip, size, the one action (Travel here, or Unlock with the cost and a tooltip saying what is missing), a grid of summary tiles (population, respawn, HP, damage, money, XP, mastery, lifetime kills), the management tabs (Overview, Population, Upgrades, Mastery, Statistics, Enemies and Loot) and the tab content. A locked arena shows its requirements and enemy information instead of the tabs. The big arena card repeated above every tab is gone. **Upgrades tab:** all seven upgrades as 42 px rows (about 320 px with the header), so they should fit on one screen at 1920 x 1080 in Compact; this is by calculation, not yet seen. The Population tab no longer repeats the capacity upgrade. Preserved: population slider, upgrades with real before-and-after values, mastery, statistics, enemies, loot, requirements, travel (with the loot confirmation), comparison table.

## 5. Scrollbars
All ScrollViews: 10 px wide, dark neutral track, subtle thumb (lighter on hover and drag), arrow buttons hidden. This also styles the sidebar scrollbar. The bright blue slider style is kept for real sliders.

## 6. Responsive approach
Percent and flex widths with `min-width` (tiles 104 px, columns 300 px, content area 0), wrapping grids, and a single scroll container per page. At small resolutions the page scrolls rather than text shrinking. Test resolutions are listed in `UI_DENSITY_TESTS.md`; none has been tried yet.

## 7. Known limitations
Not compiled or looked at. Fixed-size elements remain in some older pages (the talent tree canvas uses fixed node positions, the HUD uses fixed offsets); at 150 % scale on small windows those may need scrolling. The class `density--standard` is only a marker (no overrides) except for the new Arenas components. Unity's scrollbar element names are assumed from the default theme; if a part of the default scrollbar still shows, the selector names in the scrollbar section of `Theme.uss` need adjusting. Scale uses the panel reference resolution and assumes the project's `GamePanelSettings` stays on Scale With Screen Size (it also handles Constant Pixel Size). Tooltips inside popups do not follow the density class.


## 8. Adaptive layout pass (2026-12-29, second refinement; NOT compiled, NOT looked at)
Compact had made some detail pages top-heavy with empty space underneath. Rule now: dense lists and upgrade tables stay compact; detail panels, stat tables, previews and small control groups spread into spare height, up to a cap, and fall back to the compact minimum (then scroll) when the space is not there.
- **Mechanism:** the page's scroll content container grows to the viewport; containers on the path carry `flex-grow`; rows `flex-grow: 1` with `min-height` / `max-height` (Theme.uss, "Fill the page" and "Adaptive spacing refinement"). Density classes still set the minimums; scale changes the available space, so the same rules apply at every scale and resolution.
- **Attributes:** rows 36 to 58 px, wider buttons with more gap, larger names (18 px) and descriptions (16 px), point summary as available / allocated / earned (+ pending), both columns end at the same height, projected stats rows 30 to 50 px. All twelve attributes plus the projected list are designed to show without scrolling at 1920 x 1080 in Compact.
- **Inventory weapon details:** preview takes the spare height (min 210 px), separated sections, table rows 30 to 44 px, Equip / Lock / Sell 34 to 36 px. The large preview render texture is 800 x 450 (was 640 x 360; one texture, rendered only on selection or drag, thumbnails unchanged). Framing: for the large preview the camera distance is derived from the model's bounding sphere and the horizontal field of view, so the weapon is as large as possible at any rotation without clipping or stretching (never moves further away than before).
- **Robot details:** a row of production tiles (Income, Accuracy, Weapon DPS, Target health, Target reward, Respawn), then Weapon and Target sections as two aligned panels with 30 to 48 px rows; action buttons have more spacing.
- **Talent tree:** see section 9.
- **Not reviewed by eye:** Overview, Training, Skills, Settings, Save, Dimensions, Bosses and the Range Robots/Expansion tabs only have the earlier compact pass. Tell us which still look top-heavy.

## 9. Talent tree
- **Bug cause:** nodes were a fixed 132 x 74 box with `justify-content: space-between` and the rank line carried the point cost ("Rank 0/5 . 2 pts each (+1)"). A two-line name plus a long rank line was taller/wider than the box, and nothing clipped it.
- **Fix (structural):** every node is a column that clips (`overflow: hidden`); optional meta line (MAJOR, "N pts / rank"), the wrapping name, a one-line rank ("Rank 0 / 5", pending as "(+1)"), and a row of rank segments (one per rank, hidden above 10 ranks). Node size is the same for the whole branch and computed by `LayoutTalentTree()` from the viewport (width 132 to 184, height 88 to 112, gaps 14 to 34 / 20 to 40), the tree is centred, and the canvas grows beyond the viewport only if the minimum does not fit (scroll / pan fallback kept). It re-lays out when the area changes.
- **Connectors:** from the bottom edge of the prerequisite to the top edge of the dependent talent, horizontal run in the gap above it, so lines never cross node text; locked nodes use colours instead of opacity so lines do not show through.
- **States:** locked (dim colours), available (accent border), partially purchased (green border and filled segments), maxed (gold), major (rounder corners and MAJOR tag), selected (blue border), pending ranks (outlined segments, "(+n)").
- Applies to all five branches (same code).


## 10. Inventory weapon details: no scrolling, pinned actions (NOT compiled, NOT looked at)
General rule adopted: large collections scroll; an individual item's detail panel shows its complete information and primary actions at once whenever the window allows.
- **Structure** (`InventoryPage.uxml`): `details` = `details-scroll` (header, 3D preview, roll quality, slim DPS line, comparison table) + `details-footer` OUTSIDE the scroll (sell value, Equip, Lock / Unlock, Sell, sell hint). The actions cannot scroll away.
- **Adaptive preview:** `InventoryPageView.FitPreview()` sets the preview height = viewport height minus everything else, clamped to 110 to 380 px. It re-runs when the panel's geometry changes and after each selection. The scroll view only scrolls when even the 110 px minimum cannot fit (small window, big scale). Drag-to-rotate and the sphere-based framing are unchanged.
- **DPS comparison consolidated:** the tall banner is now one line (title + base DPS difference, same calculation and colours). Effective DPS (no crits) and Expected DPS (with crits) became rows of the comparison table with equipped / selected / change columns, using the same `WeaponController.EffectiveFor` and `StatMath.ExpectedCritFactor` calls as before. The long explanations are tooltips (banner, Effective DPS row, Expected DPS row). No calculation changed.
- **Left panel:** unchanged: equipped weapon, capacity, search, filters and sorting stay above the list; only the weapon list scrolls.
- **Robot details:** header summary and action buttons are already outside the scrolling area; the production tiles and the Weapon / Target panels were sized to fit one robot without scrolling (section 8). Needs your eye at 1920 x 1080 and smaller.

## 11. Progress bars (shared component; NOT compiled, NOT looked at)
- **Problem:** the XP text lived inside a 16 px bar as an absolutely positioned label, so in compact rows it was clipped vertically and fought with the fill colour.
- **Fix in the shared component** (`StatBarView`): the label is moved out of the bar and placed directly above it, right-aligned (`.bar-label`); the Skills page passes the name / level row as the host, so a skill card does not get taller (name, XP text, level on one line, then a 12 px bar). "x / y" progress labels get the percentage appended ("116.8 / 330 XP  (35.4%)"). The bar is a clean 12 px (compact) / 14 px (standard) / 16 px (comfortable) track.
- **Applied to:** Character XP, Skills XP (all skill rows), arena mastery XP and dimension / boss progress bars built by `WorldPagesView.Bar`, and any future bar using `StatBarView`. Weapon roll quality is a text-free slim bar (its value is already in the row above it).
- **Exception:** bars with class `bar--inside` (HUD health and HUD XP) keep centred, shadowed text inside the bar at a height that fits it (24 / 22 px). There is no HUD boss health bar in the game yet (known limitation); when it is added it should use `bar--inside`. Enemy and boss health in the world are in-world meshes and were not touched.
- **States:** zero progress (empty track, no minimum fill), partial (at least 3 px visible), full (XP fills turn gold via `bar--full`), maximum level (label "Maximum level", bar full, no percentage). No XP rule, requirement or save data changed.
