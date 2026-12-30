# Comprehensive UI/UX Overhaul

STATUS: WRITTEN, NOT COMPILED, NOT RUN, NOT MEASURED. Nothing below is verified until you compile in Unity, paste Console output, run Ctrl+F8 and work through the checklist. `PERFORMANCE_BASELINE.md` is still NOT MEASURED.

## Shared component library (`UI/Kit/UiCards.cs`, `uc-*` classes at the end of `Theme.uss`)
`RarityBadge` (name + 7 pips, never colour-only), `IconTile`, `SlotTile`, `StatCard`, `Bar` (marks for 25/50/75/100%), `LabeledBar`, `Expandable`, `RewardChip`, `Mark`, `Pill`, `ItemCard`, and `CardGrid<T>` (virtualized ListView of rows, N cards per row, columns from width). New procedural icons in `UiIcons`: helmet, chestplate, gloves, leggings, boots, amulet, ring, pet, trophy, check, timer, horde, survival, restricted, track.

## Pages
- **Equipment**: 5 + preview + 5 loadout, set banner, set cards with piece tiles, 2/3/5 checklist and progress bar, bonus stat cards.
- **Pets**: card grid with rarity borders, locked "Undiscovered" cards (rarity still shown), detail panel.
- **Shop**: item cards with weapon thumbnails/category icons, affordability colouring, detail panel.
- **Collections**: category list with icons/%, milestone chips at 25/50/75/100, search/sort/filter, virtualized grid, source text in detail.
- **Achievements**: category chips, status filter, search, chains as expandable cards (current tier prominent, previous/upcoming tiers listed), restrained gold for completed, overall completion, recently unlocked, nearly done, Track/Untrack (max 3) shown on the combat HUD. IDs, requirements, rewards and one-time payout logic are untouched.
- **Challenges**: grouped by category with icons, four tier cards with distinct colours/cleared marks, restriction pills, arena requirement and unlock reason, records (attempts, completions, best), start/travel button, tracker toggle, result banner. **Bug fixed (display only)**: survival challenges no longer show a time limit of 0 seconds; they show "Limit: none" and "Survive N". Difficulty, requirements, rewards and rules unchanged.
- **Milestones** (was "Endgame"; internal id `endgame` kept, so saves are unaffected): progress bar per requirement, reward chips, completed/in-progress filter; **Titles** tab (unlocked + locked with acquisition text, equip/remove); **Suggestions** tab with icons and Go buttons (optional).
- **Statistics > Overview**: stat cards plus completion bars (Arenas, Bestiary, Achievements, Collections, Pets, Milestones).
- **Bestiary** detail: icon, lifetime kills, "x / y mastery milestones", next-milestone bar and reward, earned/pending bonus checklist.
- **HUD**: active-effects strip (icon, name, time) and tracked-achievement tracker (`ExtendedHud`). Both rebuild only when their set changes; times update at 4 Hz.
- **Navigation**: left accent on the active page, category separators, "Milestones" rename, a Pets badge only when a pet is waiting for a free slot (existing Character/Talents point badges kept).

Pages not rebuilt (they already worked): Character, Inventory, Skills, Talents, Dimensions, Arenas, Bosses, Materials, Crafting, Salvaging, Range, Mining, Manufacturing, Research, Automation, Settings, Save.

## Preferences and saves
Tracked achievements live in `ui_preferences.json` (`trackedAchievements`), not the game save. Old files simply load with an empty list (JsonUtility tolerates missing fields). Game save format is unchanged (still v7).

## Assets
No external assets, no downloads, nothing purchased. All new art is procedural `UiIcons` shapes; existing weapon thumbnails and material icons are reused. See `ASSET_LICENSES.md`.

## Tests (written, not run)
`UiOverhaulSelfTest` (registered in the regression suite, Ctrl+F8): icons exist, rarity badge not colour-only, tracked achievements bounded/de-duplicated, preferences default, survival targets, `CardGrid` accepts 5000 items (prints a one-off timing when run; not a pass criterion).

## Manual checklist (you)
1. Compile; paste Console errors. 2. Ctrl+F8. 3. Visit every page at 1280x720, 1920x1080, 2560x1440, 3840x2160 and ultrawide; confirm detail panels show primary actions without scrolling at 1920x1080. 4. Equipment loadout, set card progress, Pets grid (locked cards), Shop cards, Collections grid scroll/filter/search. 5. Track 3 achievements, confirm a 4th is refused, tracker shows on HUD, Untrack removes it, restart keeps selection. 6. Start a survival challenge: no "0 seconds" anywhere. 7. Milestones: Titles equip/remove, locked titles show how to earn them; Suggestions Go buttons navigate. 8. Statistics completion bars; Bestiary detail. 9. Use a consumable: effect chip appears with a countdown. 10. Nav clicks never fire the weapon; combat pauses as before.

## Known limitations
Not compiled. Phase 10 items still outstanding (armour not drawn on the 3D player, no Blender armour/pet models, balance unverified). Reduced-motion: no new animations were added, so nothing to honour yet. Large-dataset benchmark beyond the self-test timing line, and repeated-navigation benchmark, are NOT implemented as separate dev tools. Remaining pages were not restyled.
