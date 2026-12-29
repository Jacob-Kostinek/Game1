# V3 tests (all UNVERIFIED until the director reports)

## 0. Compile
Open Unity, wait for compile. Report any Console error / warning from `Scripts/UI/**`. Press **Ctrl+F8**: expect "REGRESSION: all self-tests passed" incl. `PASS UI (V3)`.
Likely first-look issues: USS warnings for unknown properties, fonts not applied (text still default font), missing icons.

## 1. Look and feel (1920x1080, then every size in section 9)
- Dark navy panels, blue accents, gold money, green better / red worse. Headings condensed (Barlow Condensed), body Barlow.
- Sidebar: icons for every page, categories (GAMEPLAY ... GENERAL), selected page has a blue left bar. Coming-soon pages dimmed with "Soon" badge; click one: Coming Soon page with icon.
- Collapse with Tab / the arrow button: icons only, tooltips with the page name and shortcut. Click a category heading (expanded) to fold it.
- PageUp / PageDown while a page is open: moves between Character, Inventory, Shooting Range, Settings, Save (skipping Coming Soon). Arrow keys still only move the player.

## 2. HUD
- Level badge + health + XP top left (right of sidebar), money top right (gold coin), weapon bottom left in its rarity colour with level and base DPS. Centre clear.
- Collapse/expand the sidebar: HUD groups follow. Take damage until death: "You were defeated / Respawning in N" appears upper-centre.
- Open any page: HUD hides. Close it: returns.
- With a Shooting Range bought: "Passive income +x/s" under the money.

## 3. Notifications
- Level up: large "Level N" toast. Pick up commons: single "Items picked up - N weapons" line that grows. Rare+ loot: toast with the weapon name in rarity colour.
- Fill the inventory (Ctrl+F1 > Fill) then walk over loot: "Inventory full" at most every ~4 s.
- F5 save: "Game saved". Buy things on Range / Character: toasts; try with no money: "Not enough money".
- Ctrl+F1 > burst buttons: never more than 4 toasts; 60 pickups = one line; important ones stay longer.
- Toasts never block mouse clicks.

## 4. Inventory & Equipment (I)
- Search "rare", "pistol", a level word; rarity / type / lock dropdowns; combine; "Showing x of y" appears; "No weapons match" + Clear filters.
- Typing letters in search (e.g. g, i, c, tab) does NOT open pages or collapse the sidebar. Esc still closes the page.
- Sort chips still work (click twice reverses). Selection and scroll position survive equip / lock / filter / refresh.
- Equipped card readable; details: stat table with absolute + % change, DPS banner, Equip, Lock/Unlock, Sell, high-rarity two-click sale confirmation, sell hint. Sold toast shows money.
- Full inventory (Ctrl+F1 > Fill to capacity): list scrolls smoothly, no overlapping headers, capacity label correct. Empty inventory: "No weapons yet" state.
- Long names: ellipsis in rows, full name in tooltip.

## 5. Character (C / B)
- Level, XP bar, stats, equipped weapon, base vs effective DPS unchanged numbers vs before.
- Training cards: level, current bonus, next level (green), cost, "Need N more"; Upgrade enabled only when affordable; purchase toast; maxed state. Narrow window: columns stack.

## 6. Shooting Range (G)
- Locked state shows level/cost; buy. Overview tiles, tabs Robots / Upgrades / Expansion / Range View (underlined tab style). Robot select, weapon assignment with projected income change, targets, upgrades with projected effect: numbers unchanged vs V2.5/V2.6 behaviour.
- Buy lane / robot / upgrade: toasts; disabled buttons explain why in tooltips.

## 7. Settings and Save
- Settings tabs: Graphics, Visual Effects, Combat Presentation, Camera, Accessibility, Controls, Save Management. Controls change visuals live; reset button on Accessibility tab; persistence across restart; Save Management tab opens that page.
- Save page: Save Now (toast), Reload Last Save opens the modal dialog (Esc / Cancel closes; Confirm reloads), developer Delete in Editor only. Closing the page closes the dialog. In a release build there is no delete / path row.

## 8. Combat input blocking
Click buttons / list rows / dialog in every page and over the sidebar: weapon must NOT fire. Page open: arena paused, passive production continues (money keeps rising with a range).

## 9. Responsive checklist (Game view: set each resolution; also resize the window)
1280x720, 1920x1080, 2560x1440, 16:10 (1920x1200), 21:9 (2560x1080 / 3440x1440), sidebar expanded and collapsed, empty and full inventory, long names, very large money (Ctrl+F1 +1e18), many robots/lanes (dev range hotkeys F10/F11), narrow inventory (< 1000 px page width stacks the panels).
Check for: overlap, clipped text, unreachable buttons, horizontal scrolling, broken scroll views, tooltips off-screen (move the mouse to the right/bottom edges).

## 10. Regression
Combat, damage numbers (immediate first hit), loot visuals, camera (C1, wheel zoom, ground ring), save/load round trip, offline welcome panel, benchmark panel (Insert) still opens, Ctrl+F8 passes.

## Outstanding from earlier milestones (unchanged)
V2.7 benchmark numbers were never handed over: `PERFORMANCE_BASELINE.md` stays NOT MEASURED and the V2.7 suites (Docs/V2_7_TESTS.md) must still be run. Any 60 FPS statement for V3 is unverified.
