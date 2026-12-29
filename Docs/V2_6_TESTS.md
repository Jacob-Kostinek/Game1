# V2.6 Test Checklist (everything UNVERIFIED until you report it)

## Setup
1. Let Unity compile. Paste any Console errors/warnings.
2. Optional: `Tools > Infinity Forge > Presentation > Create editable Presentation Library`.
3. Play the Arena. The Console should show "Presentation self-test: all N checks passed." (also Ctrl+F8 for the full suite).
No scene or prefab setup is needed (services create themselves).

## A. Weapons and impacts
- [ ] Pistol, SMG and Assault Rifle (F4 generates weapons) each show a different muzzle flash and trail; trails are short/thin; SMG stays readable at full rate.
- [ ] Hits on enemies show red sparks; obstacle hits (kit walls, AssetPreview) show pale sparks and dust.
- [ ] Press F9 (Aimed bullet path) and fire at a floor collider if present: ground impact dust. Or use Ctrl+F12.
- [ ] Enemy death plays a burst; Ctrl+F12 showcase plays every effect once and 7 loot visuals (stay 30 s).

## B. Damage numbers
- [ ] Numbers show the real damage (compare with the Console "took N damage" lines).
- [ ] Settings > Combat Presentation > Damage numbers: All / Combined / Critical only (nothing, no crits exist) / Minimal / Disabled all behave as described.
- [ ] Size and opacity sliders apply instantly. Large values read as 1,234 / 2.50M. Numbers are Barlow Condensed and never block mouse clicks/firing.
- [ ] Dense: Shift+F12 stress mode; numbers stay capped (F12 overlay: active <= 40) and readable.

## C. Loot
- [ ] Real drops (F7 dev loot, or kill enemies): rarity colours unchanged; Common subtle; Legendary/Mythic/Divine unmistakable (beam height, rings, crystals, pulse).
- [ ] With colour ignored (e.g. look at silhouette), higher rarities still differ. Collecting plays a burst and removes the visual. Loot intensity 0 leaves only the cube.
- [ ] Drop/pickup rules, rates and stats unchanged.

## D. Preferences and Settings page
- [ ] Settings shows Graphics, Visual Effects, Combat Presentation, Camera, Accessibility. Every control changes the game immediately.
- [ ] Particle density 0 = no sparks/puffs; muzzle/trail/impact/death/loot intensity 0 turn those off.
- [ ] Camera: default zoom, wheel zoom off, ground indicator visible/opacity/size. Defaults are the approved C1 (100%, ring 50%, 2.4 m).
- [ ] Close and restart Play (or the game): values persist. `Tools > Infinity Forge > Presentation > Show visual preferences file` opens the JSON. Edit it to garbage: next start uses defaults and keeps `.invalid`. Delete it: defaults.
- [ ] Reset button restores defaults. The character save file is untouched (check F5 save/load still works).

## E. Accessibility and shake
- [ ] Screen shake at 100% is subtle with rapid fire; 0 = none. Reduced motion = no shake, numbers do not drift, loot still. Reduced flashes = dim, rare muzzle flashes, no hit flashes.
- [ ] Taking damage from enemies gives a small shake (at 0 and with reduced motion: none).

## F. Pause and scenes
- [ ] Open a page that pauses combat: particles and numbers freeze/hide and resume afterwards. Leaving the Arena scene leaves nothing behind.

## G. Dense combat (functional, not performance)
- Spawn many enemies (EnemySpawner config) and hold fire with the SMG; also Shift+F12 stress mode and a pile of drops (F7 repeatedly).
- F12 overlay: counts stay under the caps; skipped/recycled counters rise instead of lag spikes; no errors.
- Gameplay results (kills, drops, damage, money/xp) must be identical with every effect setting at 0 and at 100%.

## H. Release safety
- [ ] A Development Build works; a non-development build contains no F12 overlay or self-test (code is `#if UNITY_EDITOR || DEBUG`).

## Not measured (V2.7)
Frame time, allocation, draw calls and GPU cost under load; weaker hardware; particle and label cost.

## Update 2026-12-29 (V2.7)
Damage number checks changed: the first hit appears at once in every mode; Combined updates the same number for 0.2 s. Re-test with Docs/V2_7_TESTS.md section B.
