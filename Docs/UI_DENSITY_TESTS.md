# UI Density Tests

All items are UNVERIFIED until the director runs them. Nothing has been compiled, run or looked at. Do not tick an item without actually doing it.

## A. Compile and automatic tests
- [ ] No compile errors (paste any Console errors).
- [ ] Ctrl+F8: "UI layout (density)" PASS, other suites still PASS.

## B. Settings > Interface
- [ ] First tab "Interface": scale dropdown (75/85/90/100/110/125/150 %), density dropdown (Compact/Standard/Comfortable), reset button.
- [ ] Changing either applies immediately (menus and HUD).
- [ ] Defaults on a fresh install: 100 %, Compact. Restart the game: the choice persists. Reset button returns to 100 % / Compact.
- [ ] `ui_preferences.json` appears next to `visual_preferences.json`; the character save is unchanged.
- [ ] Stop Play mode: `GamePanelSettings.asset` is not left modified (check Version Control / the Inspector).

## C. Arenas page
- [ ] Split panel: arena list left (one line each, Current / mastery / Locked, Boss tick), details right.
- [ ] Only the right content area scrolls; header, tiles and tabs stay visible. No horizontal scrollbar, no overlap.
- [ ] Upgrades tab at 1920 x 1080 Compact: all seven upgrades visible at once without scrolling.
- [ ] Each row shows icon, name, rank, current -> next, improvement, cost, Buy; hover shows the description; unaffordable rows show a red cost and a disabled Buy; a maxed row shows MAX.
- [ ] Costs and effects are unchanged from before (compare with PHASE8_WORLD.md).
- [ ] Population tab has no duplicate capacity upgrade. Mastery, Statistics, Enemies and Loot tabs work.
- [ ] Locked arena: requirements and Unlock button (disabled with a tooltip when something is missing). Travel and the loot confirmation work. Compare tab works.

## D. Other pages (Compact, then Standard and Comfortable)
- [ ] Character (Overview, Attributes, Training, Detailed Statistics), Inventory and Equipment, Skills, Talents (tree usable, nodes readable), Shooting Range, Dimensions, Bosses, Settings, Save: nothing clipped or overlapping, buttons reachable.
- [ ] Sidebar: tighter items and headings, collapsing still works, scrollbar is dark and slim.

## E. Scrollbars
- [ ] Every scroll area has a slim dark scrollbar with a subtle thumb and a lighter hover; no bright blue scrollbar and no arrow buttons.

## F. Scale and resolution matrix
Try 1280 x 720, 1366 x 768, 1920 x 1080, 2560 x 1440, 3840 x 2160 and an ultrawide window, each at scales 75 %, 100 %, 150 % and densities Compact / Standard / Comfortable. Check: no overlapping controls, no clipped text, purchase buttons reachable, tooltips work, talent tree usable, no excessive horizontal scrolling. Record failures here.


## G. Adaptive layout pass (second refinement). Nothing below has been executed; all need your Editor
Executed so far (static only): brace/parenthesis balance of every edited C# and USS file. No compile, no run.
- [ ] Attributes at 1920 x 1080, Compact, 100%: all twelve rows plus the projected stats visible, no vertical scrollbar; both panels end at the same height; Confirm / Cancel / Respec work; pending preview numbers unchanged.
- [ ] Attributes at 1280 x 720 and 150% scale: rows fall back to compact minimums and scroll instead of clipping.
- [ ] Inventory: preview is large and not stretched; drag-to-rotate works; pistol, SMG, rifle at several rarities frame fully at every angle (nothing cut off); comparison table, Equip / Lock / Sell all visible at 1920 x 1080; list density unchanged.
- [ ] Robot details: six production tiles show correct values (compare with the old summary line: income, accuracy, DPS, target health, reward, respawn); Weapon / Target panels aligned; no scrolling for one robot; assign / unassign / target selection unchanged.
- [ ] Talents, each of the five branches: every node shows name, "Rank n / max", segments, cost line where cost > 1, MAJOR tag where major; none overflows; long names (Regeneration Mastery, Overwhelming Force, Perfect Execution) wrap inside the node; lines meet node edges; tree is centred and visible without scrolling at 1920 x 1080 default; at smaller windows it scrolls / pans.
- [ ] Talent states: locked, available, partially purchased, maxed, major, selected, pending (+n) are visually distinct; click selects, double-click adds, right-click removes pending.
- [ ] Standard and Comfortable density, scales 75 / 100 / 150 %, resolutions 1280 x 720, 1366 x 768, 1920 x 1080, 2560 x 1440, 3840 x 2160, ultrawide: no text or control outside its container; rows do not become absurdly tall.


## H. Inventory details (all unexecuted; need your Editor)
- [ ] 1920 x 1080, Compact, 100%: select a weapon; preview, name, rarity, item level, lock status, roll quality, base / effective / expected DPS rows, statistics table, sell value, Equip, Lock / Unlock, Sell are ALL visible with no scrollbar in the right panel.
- [ ] Preview grows when the window is taller and shrinks (down to about 110 px) when shorter; the weapon stays framed; drag-to-rotate works; no flicker or resize loop when selecting weapons quickly.
- [ ] Effective and Expected DPS rows: numbers equal the old banner lines for the same weapons (compare before / after with a pistol, SMG and rifle); colours green / red / grey correct; with nothing equipped the equipped column shows "-".
- [ ] Tooltips on the DPS line and on the two new rows show the explanations.
- [ ] Equip, Lock, Sell, confirm-sale click, locked-weapon sell block and the sell hint behave as before.
- [ ] Left panel: equipped card, capacity, search, filters and sort stay fixed; only the list scrolls (try many weapons).
- [ ] 1280 x 720 and 150% scale: the details scroll (preview at minimum) but the three action buttons stay pinned.
- [ ] Standard and Comfortable density: nothing clipped.

## I. Progress bars (unexecuted; need your Editor)
- [ ] Skills page: each row shows name, XP text with percentage, level, then a clean bar; no clipped or overlapping text; row height not larger than before.
- [ ] Character page XP bar, arena mastery bar, dimension / boss progress bars: text above, right-aligned, fully visible.
- [ ] States: a new skill at 0 XP (empty bar, "0 / N XP (0%)"), partial, a level-up moment, a maxed skill ("Maximum level", full gold bar), a locked skill (hint text, empty bar).
- [ ] HUD health and XP: text inside, centred, readable at 0%, 50% and 100% fill and at low health; at 75%, 100%, 150% scale and Compact / Standard / Comfortable.
- [ ] Weapon roll quality bar still fills correctly.
