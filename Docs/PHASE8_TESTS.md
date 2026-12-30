# Phase 8 Tests

All items are UNVERIFIED until the director runs them. Nothing has been compiled or executed. Do not tick an item without actually doing it. Performance is NOT MEASURED.

## A. Compile and automatic tests
- [ ] Project compiles; paste any Console errors.
- [ ] Menu Infinity Forge > Phase 8 > Create or Update World Registry runs without errors.
- [ ] Ctrl+F8 regression suite: "World (Phase 8)", "Progression (Phase 7)" and "Save migration" PASS.
- [ ] Ctrl+F4 -> Reports: self-test passes; balancing report writes a file.

## B. Save
- [ ] Load an existing v4 save: migrates to v5, `.premigration-v4` backup exists, Greenfields is current, money/levels unchanged.
- [ ] Save, quit, reload: unlocked arenas, upgrades, mastery, boss progress and selected population persist.
- [ ] Dev grants block saving (message shown).

## C. Pages
- [ ] Dimensions page: Grasslands playable, other seven locked.
- [ ] Arenas page: list/compare, unlock requirements with progress, unlock spends money, tabs Overview/Population/Upgrades/Mastery/Statistics/Enemies and Loot.
- [ ] Bosses page lists 8 bosses with requirements.

## D. Travel and arenas
- [ ] Travel to an unlocked arena; loot confirmation appears when loot is on the ground; stash restored on return.
- [ ] Each arena: size, ground tint, themed layout, player spawn, no stuck spawns, minimap rebinds.
- [ ] Enemies navigate around obstacles without freezing; no enemy spawns inside obstacles.

## E. Enemies
- [ ] Species behaviours: Skitter zigzag, Spitter ranged, Brute slam telegraph, Elder aura ring and buff, Colossus stomp.
- [ ] Telegraphs show before damage; projectiles damage once.
- [ ] Elite/rare/miniboss rings, health bars, minimap markers, bonus rewards.
- [ ] Specials appear only after kills (not on arrival or when raising population).

## F. Population and upgrades
- [ ] Population slider 1..capacity; lowering then raising does not skip respawn delays.
- [ ] Each upgrade buys, charges the right cost, takes effect; max rank disables the button.

## G. Bosses
- [ ] Boss starts only with the requirements met; normal enemies removed silently.
- [ ] Phases, shields, vulnerability windows, summons capped.
- [ ] Dying or abandoning gives no rewards and resets; victory gives first-clear rewards once and smaller repeat rewards.
- [ ] Heart of the Wild marks Grasslands complete.

## H. Skills
- [ ] Boss Hunting gains XP only from bosses/minibosses; Arena Mastery gains XP from mastery.

## I. Performance (to MEASURE; record in PERFORMANCE_BASELINE.md)
- [ ] Population benchmark with the dev override at 10/25/50/100/250/350 (500 and 1,000 experimental, not supported): record frame time and memory; check no GC spikes during boss fights.
