# Phase 10 — Test checklist

**None of the following has been executed.** The self-test and dev tools were written but never compiled or run. A line is only a PASS once you run it in the Editor.

## A. Compile and automated
1. Open Unity, let it compile; paste any Console errors back (expect some: the whole phase is uncompiled).
2. Run the regression suite (Ctrl+F8). New line: "Extended progression (Phase 10)". Also confirm the Phase 7 progression test (23 active skills) and the save migration test (v6 → v7) pass.
3. `Ctrl+F6` → "Run Phase 10 self-test".

## B. Save and migration
4. Load an existing v6 save: a `.premigration-v6` backup appears, the game loads, gear/pets are empty, achievements initialise without a reward flood.
5. Save, quit, reload: all Phase 10 state identical (gear, equipped slots, secondary weapon, pets and active pets, essence, collection, titles, shop purchases, expansions, challenge clears).

## C. Equipment
6. Open Equipment (U). All ten slots show; clicking a slot opens the right tab.
7. Equip a ring twice: they occupy Ring 1 and Ring 2. Unequip, lock, enhance, sell, salvage: tooltips explain disabled buttons. Locked and equipped pieces cannot be sold or salvaged.
8. Equip five pieces of a set: bonuses at 2, 3, 5 appear in Character stats and in `Ctrl+F6` → "Stat sources".
9. Equip a secondary weapon; press Q: HUD indicator switches; rapid switching never fires faster than the weapon's rate. Change the key on the Weapons tab; try to bind a reserved key (it must be refused).
10. Fill inventory: weapons and gear share the capacity; picking up at full capacity behaves like weapons do.

## D. Loot
11. Farm Greenfields for a while: weapons and gear both drop; total drops per kill feel unchanged versus before. (Not measured by me.)

## E. Pets
12. Grant pets via dev tools; activate up to your slot count; check followers, abilities, XP growth only while active, evolution and enhancement with essence, duplicate → essence.
13. Toggle pet models off: bonuses remain.

## F. Bestiary, collections, achievements
14. Bestiary shows real kill counts; milestone reached → one notification only. Undiscovered entries show "Unknown enemy".
15. Collections: pick up a new item → entry appears; milestone reward once.
16. Achievements: dev "Evaluate" then "Evaluate again" → second unlocks 0 and pays nothing. Reload: no repeated rewards.

## G. Statistics, shop, consumables
17. Statistics tabs: values match the Character/Arenas pages; farming efficiency says "not enough data" until 60 s of combat.
18. Shop: buy weapon / armour / expansion; capacity grows by 5; price rises; buying then selling never profits. Use a tonic: remaining time drains only while playing; re-use refreshes.

## H. Challenges
19. Start a Rookie challenge in the right arena; leave arena / die → fail; clear → reward once; clear again → 10 %. Reload mid-challenge: it is not resumed and no reward is duplicated.
20. Pets/consumables/automation are disabled where the rules say so.

## I. Endgame, UI, performance
21. Endgame page shows milestones live and sensible suggestions; select a title.
22. At 1920×1080 every detail panel shows its actions without scrolling; check Compact/Standard/Comfortable densities and small resolutions.
23. Large inventory and large pet collection dev states: lists scroll smoothly (virtualized). **Performance is not measured; run the Phase 9 benchmark tools and record numbers in `PERFORMANCE_BASELINE.md` if you want them.**
