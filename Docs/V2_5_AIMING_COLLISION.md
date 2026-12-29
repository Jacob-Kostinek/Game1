# V2.5 Chest Aiming and Projectile Collision

Status: IMPLEMENTED 2026-12-28 and compiled by the director; production defaults DECIDED 2026-12-28 (below). Obstacle collision, formal accuracy measurements and projectile performance are NOT verified.

## Director's decisions (2026-12-28)
- Chest-plane aiming, chest height **1.0 m**.
- Production bullet path **Flat At Muzzle Height**; muzzle height stays configurable; the **Aimed At Chest Point** path is preserved for future experimentation (F9 / Inspector).
- Ordinary projectiles stop at the first valid enemy or blocking obstacle.
- **Correction (Claude):** the Arena "Cube" has no collider (Transform + MeshFilter + MeshRenderer only), so the V2.5 test item "bullets stop at the Cube" could not work; there is no blocking obstacle in the production Arena. Obstacle collision will be tested with the V2.2 environmental kit in the asset preview scene.
- Design note for assets: with flat bullets at 1.0 m, blockers must be clearly taller than 1.0 m + bullet radius (short wall 1.25 m); anything lower does not stop chest-height bullets.

## Aiming
- The cursor ray is cast onto the **chest plane**: ground height + `Chest Height` (PlayerController, default 1.0 m; the old code used the player's centre, also 1.0 m, so aim feels the same).
- `PlayerController.AimPoint` (3D point on the plane), `GroundY` and `ChestHeight` are exposed. The player still turns toward the flat direction.

## Bullet path: the open decision (flat vs aimed) - you decide
`WeaponController` has `Bullet Path`, `Muzzle Height` (default 1.0) and `Min Aimed Distance`. Press **F9** in Play Mode (dev builds) to switch live; the Console prints the mode.
- **Flat At Muzzle Height (default, current behaviour):** bullets fly horizontally at muzzle height.
- **Aimed At Chest Point:** bullets fly in 3D from the muzzle to the chest-plane point; flat fallback when the point is closer than 1.5 m or behind the muzzle.
With Muzzle Height = Chest Height (1.0) both are identical. They differ only when the muzzle is higher or lower than the chest plane, which will happen with the real player model (V2.3). Analytic comparison (geometry only, not measured in play), muzzle 1.3 m, chest plane 1.0 m, enemies 2 m tall:
- Flat: bullet height stays 1.3 m, hits any enemy at any distance within range (0-2 m body).
- Aimed: descends 0.3 m over the muzzle-to-cursor distance and keeps descending past the cursor point. Floor reached after about 4.3x that distance: cursor 3 m away -> about 9 m, 5 m -> about 17 m, 10 m -> about 39 m. Targets behind the cursor point can be missed and shots stop at the floor before the weapon's range (35-50 m).
Recommendation (not a decision): keep **Flat** with the chest-plane cursor; it is predictable, range is unchanged and enemies are tall enough. Try F9 with Muzzle Height 1.3 and 0.7 to judge for yourself. The chest height value (1.0) is also yours to confirm.

## Collision
- `ProjectileHitQuery` (Weapons): swept-sphere query that returns ALL valid hits sorted by distance, plus colliders the start point already overlaps (a plain SphereCast skips those). Ordinary bullets use hit 0 = first valid enemy or blocking obstacle. Piercing/ricochet/explosive/area/chain/energy weapons can later walk the list; none implemented.
- `Bullet` sweeps the whole path of every frame (speed x frame time), so high speed and low FPS cannot tunnel. The first sweep starts at the player's muzzle origin, so an enemy touching the muzzle is hit.
- Valid hit = solid (non-trigger) collider, not the shooter's, not a dead Damageable. A dying enemy (destroyed at end of frame) no longer swallows bullets fired the same frame; damage per bullet is unchanged.
- **Environment convention:** anything that should block bullets needs a normal (non-trigger) collider; anything that should not (grass, decals, pickup zones, sensors) has no collider or a trigger collider. Layers are not used yet (everything is Default).
- Floor: with Flat bullets the floor is never touched; in Aimed mode a descending bullet stops on the floor collider.

## Unchanged
Weapon stats, damage, fire rate, rewards, balance, economy, saves, UI, camera. No new weapon mechanics.

## Tests (self-test + play)
Self-test `ProjectileCollisionSelfTest` (Play Mode start, Ctrl+F8): ordering, wall blocks enemy, owner ignored, trigger ignored, dead enemy skipped, start-inside-collider, sweep from origin, thin plate at 50 m per step, empty path, direction maths (flat, aimed, close and behind fallbacks, equal heights). It logs one "took 1000 damage" line for the dead-enemy check.
Play checklist: see the final report. Formal accuracy/performance measurements remain unverified (VISUAL_TESTS_OUTSTANDING.md, PERFORMANCE_BASELINE.md).

## Known limitations
- Per bullet per frame: one overlap check + one sphere cast against all colliders (60 enemies + bullets): cost unmeasured; pooling and layer masks come with V2.6/V2.7.
- Concave mesh colliders are supported for casts but not for the exact start-overlap contact point (uses the start point).
- Aim assist and reticle remain deferred.


## Update 2026-12-29
Director confirmed with the V2.2 kit: ordinary bullets do not pass through blocking obstacles (basic case VERIFIED). Still UNVERIFIED: low-obstacle pass-over, doorway edge cases, groups, shooting while moving/zooming, formal accuracy and projectile performance (performance and accuracy deferred to V2.7).
