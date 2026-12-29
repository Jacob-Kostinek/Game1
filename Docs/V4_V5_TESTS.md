# V4 + V5 tests (all UNVERIFIED until the director reports)

Mark nothing as passed until you actually ran it. Report failures with the Console text or a screenshot.

## A. Generate and import (Blender + Unity)
1. Unity: **Tools > Infinity Forge > Assets > Pipeline > 1 Run smoke test** (only if the pipeline says it is needed).
2. **3d Generate characters (Player + enemies)** with *Force regenerate* for `Chr_Player` (the old V2.3 player `.blend` is replaced; a backup goes to `SourceAssets/Blender/blend/_backup`). Use the pipeline window: Assets = `Chr_Player,Chr_Swarmer,Chr_Skitter,Chr_Brute,Chr_Spitter,Chr_Elder,Chr_Colossus`, tick Force.
3. **3e Generate weapons** (Wpn_Pistol, Wpn_SMG, Wpn_AssaultRifle).
4. **4 Build missing prefabs + materials, then validate.** Expect new prefabs in `Prefabs/Characters` and `Prefabs/Weapons`, new materials `IF_Wpn_*`, `IF_Chr_SwarmerMoss/Glow`. Report validation warnings.
5. **Tools > Infinity Forge > Characters and Weapons > Rebuild Player prefab for V4/V5** (the old `Chr_Player.prefab` has the old part layout; this keeps its GUID).
6. **Tools > Infinity Forge > Assets > Characters > Adopt both** (replaces the old player visual in Arena, hides the placeholder block, adds `PlayerWeaponVisuals`, creates `Assets/Game/Data/WeaponVisualCatalog.asset`, wires the Loot spawner). Save the scene.
7. Console: no errors. Python (optional): `python SourceAssets/Blender/tests/run_tests.py` -> "All pipeline tests passed (20 assets checked)."

## B. Held weapon (the priority)
- Press Play: the player model is the new armored explorer holding the starter Pistol in one hand, no grey block in front of the player.
- Left glove rests; right glove is on the pistol grip.
- Press F4 until a SMG and an Assault Rifle drop/appear (or F7 loot, pick up, equip in the Inventory page): the model changes to match; two-handed grip on the foregrip/handguard; gloves stay on the weapon while moving, firing, rotating.
- Equip each type from the Inventory page; swap back and forth quickly: always exactly one model, the correct one, plus the short draw animation.
- F5 save, stop, Play again: the saved equipped weapon is the one shown.
- Aim with the mouse in a circle while holding WASD in another direction: legs react to the real movement direction (backwards = reverse cycle, sideways = strafe lean), upper body always faces the aim.
- Shoot (hold left mouse): recoil kick visible, arms follow, muzzle flash comes out of the barrel, trails and impacts unchanged; hit detection unchanged (shoot enemies at close, mid, long range; shoot a wall at the muzzle: bullets must still hit as in V2.5).
- Report the flash-to-bullet gap you see (expected: small).
- Adjust a weapon's pose: select `WeaponVisualCatalog` > entries > `positionOffset` / `rotationOffset` / `twoHanded` / recoil values; stop/Play to see it.

## C. Rarity
- Ctrl+F2: choose each weapon type and each of the 7 rarities (and "Cycle all 7"): colours match the inventory rarity colours, glow increases without blinding, decoration appears at Epic (fins), Legendary (crest), Mythic (halo), Divine (faster halo). Report anything too bright / too plain.
- Stats shown in the Inventory page do not change when you use the dev preview.

## D. Animations
- Player: idle breathing, walk, movement in all 8 directions while aiming one way, hit flinch when an enemy hits you, death (Ctrl+F2 > Kill player or let enemies kill you): falls backwards with the weapon attached, stands up after the respawn delay, can shoot and move again.
- Enemies: walk, attack lunge, flinch when shot, a falling copy on death (about 1 s), loot/XP/money drop exactly as before. Kill 30+ quickly: no stutter you can notice, no leftover bodies.
- Ctrl+F2 > Spawn archetype row: six models read as different silhouettes/scales (Skitter small, Spitter with sac, Swarmer, Brute heavy, Elder maned, Colossus huge). Try All: attack / hit / death.
- Compare readability of player vs enemies in a dense fight (player blue/orange with cyan glow; enemies red-brown with orange/green glow).

## E. UI
- Inventory page: thumbnails in every row (correct weapon, correct rarity colour), equipped card picture, large preview in the details panel; drag it left/right to rotate; selection change resets the angle. Search, filters, sorting, locks, equip/sell unchanged. Scroll a full inventory (F-key fill in Ctrl+F1): scrolling stays smooth.
- Shooting Range > Range View: robots with a weapon show that weapon's model in the right rarity; assign/change/remove updates it; empty robots show no weapon.
- Loot: drop several rarities: weapon models on the ground with the V2.6 beams/rings; pick-up rules unchanged; inventory-full notice unchanged.

## F. Regression
- Ctrl+F8: all self-tests pass including `PASS Weapon visuals (V4/V5)`.
- Run the V2.5 aiming/collision checks (F9 bullet path) and compare with before.
- Save/load, offline income, range production: behave as before.

## G. Performance (NOT measured by Claude)
1. Development Build, 1920x1080, same machine as the V2.7 baseline. Use the V2.7 benchmark (Shift+F8 / Insert panel) in the Arena: the production player + Swarmer visuals are part of every run. Save results and report them; they are the first V4/V5 numbers.
2. Extra checks: stand next to a loot pile of 50+ weapon pickups (Ctrl+F1 dev tools / F7), 100+ enemies (benchmark spawn scenarios), rapid fire with the SMG; watch Frame Time in the presentation overlay (F12).
3. Memory: open the Inventory page with a full inventory once; thumbnails cache is at most 21 images (3 types x 7 rarities).
4. Still outstanding from V2.7: the benchmark numbers in `Docs/PERFORMANCE_BASELINE.md` (NOT MEASURED).
