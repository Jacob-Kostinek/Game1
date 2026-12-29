# V2.3 Test Checklist (all UNVERIFIED until reported)

Unity steps, in order:
1. Let Unity compile; paste any Console errors.
2. `Tools > Infinity Forge > Assets > Pipeline`: **1 Run smoke test** (extended; must pass, check Smoke_Parts lines in the Console).
3. **3d Generate characters**, then **4 Build missing prefabs + validate**. Expect prefabs `Chr_Player`, `Chr_Swarmer` in `Assets/Game/Prefabs/Characters/`; validation: no errors.
4. `Tools > Infinity Forge > Assets > Characters > Adopt both` (Swarmer into Enemy.prefab, Player in Arena; Arena is saved).
5. Optional: rebuild the AssetPreview scene (Pipeline menu 6) to see both models beside the 1.8 m pole.

Checks:
- [ ] Smoke test passes incl. Smoke_Parts; characters generate; validation has no errors.
- [ ] Player and Swarmer look right from the game camera at 1280x720 and 1920x1080 (silhouette, colour contrast to grass).
- [ ] Player faces the aim direction; legs swing when walking, idle breathing when still; limbs rotate about joints (not about the centre).
- [ ] Swarmers readable in a group (spawn 20+); different phases; attack lunge visible.
- [ ] Bullets still leave from the muzzle height as before; bullets hit Swarmers where they look (hitbox vs model note); player/enemy movement and damage unchanged.
- [ ] Pause freezes animation. Revert menu items restore the capsules.
- [ ] Git: `.blend` and FBX under LFS; no `Logs/` content committed.
Deferred to V2.7: frame time with many animated enemies, aim accuracy.
