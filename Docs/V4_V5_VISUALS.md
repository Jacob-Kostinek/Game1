# V4 + V5: Character, Enemy and Weapon Visuals

Status: IMPLEMENTED in one pass on 2026-12-29. **Nothing was compiled, run, generated in Blender or looked at.** The Python pipeline tests (`python SourceAssets/Blender/tests/run_tests.py`, 20 assets) were run and pass; every Unity/C# file and every visual result is unverified until the director's compile and review. Performance is unmeasured.
V6 has NOT been started. V7 owns the Shooting Range environment/robot redesign.

## 1. What the milestone delivers

| Area | Result |
|---|---|
| Player | New `Chr_Player` (about 2000 triangles, 2.03 m): helmet with wrap visor + crest, layered pauldrons, chest/abdomen plates, belt + pouches, thigh/knee/shin armor, boots, backpack module with energy cells and canisters, antenna. Two-bone arms with gloves. 15 attachment points. |
| Held weapons | The ACTUAL equipped weapon is shown in the player's hands (`PlayerWeaponVisuals`): follows `PlayerEquipment.Changed`, so it always matches the equipped `WeaponInstance` (swaps, inventory equip, dev F4, save load). Arms are posed by a two-bone IK (`CharacterArmIK`) so the gloves hold the weapon's grips: one-handed pistol, two-handed SMG / rifle. The old placeholder block (child `Cube` of the Player) is hidden. |
| Weapons | `Wpn_Pistol`, `Wpn_SMG`, `Wpn_AssaultRifle`: original sci-fi "arc weapon" designs, 570 / 654 / 786 triangles including all decoration. Parts: Body, Magazine (separate for a future reload), DecorFins / DecorCrest / DecorHalo (rarity decoration). Attachments: `ATT_Muzzle`, `ATT_GripR`, `ATT_GripL`, `ATT_Eject`, `ATT_Sight`, `ATT_Top`. |
| Rarity | `RarityVisualProfile` x7 (data in `WeaponVisualCatalog`): the two tinted material roles (accent, glow) get shared per-rarity materials from the Weapon Catalog's tier colour; decoration level 0-3 (fins, crest, halo rings); halo spin for Mythic/Divine. No per-weapon x per-rarity model. No effect on stats or drops. |
| Animation | Player: strafe/back-pedal-aware legs (move direction relative to aim), lean, idle breathing, hit flinch, draw animation on weapon switch, visual-only recoil (arms follow through IK), down pose + get-up synchronised with `PlayerDeathHandler.IsRespawning`. Enemies: walk, attack lunge, hit flinch, death copy (pooled, capped) that tips over and sinks. |
| Enemies | `Chr_Swarmer` improved (glow seams). Reusable creature foundation with five archetype previews (same rig layout): `Chr_Skitter` (small-fast), `Chr_Spitter` (ranged), `Chr_Brute` (heavy), `Chr_Elder` (elite), `Chr_Colossus` (boss). Only the Swarmer has gameplay; the others are dev previews. |
| Muzzle | Muzzle flash comes from the weapon model's barrel (`ShotEvent.visualMuzzle`); trails still follow the real projectile; bullets keep the authoritative spawn. |
| Inventory | V3 Inventory page: cached thumbnails in every row and on the equipped card, large rotatable preview (drag) in the details panel, rarity tinted. |
| Range | Range View robots hold the real model of their assigned weapon (rarity look, updates on assign/change/remove; falls back to the old gun block without data). |
| Loot | Pickups show the weapon model (simplified) on the unchanged invisible-cube anchor; V2.6 beams, rings, particles stay. |
| Dev | `Ctrl+F2` visuals showcase (see section 8); `WeaponVisualsSelfTest` in the regression suite (Ctrl+F8). |

## 2. Gameplay is untouched (checked by reading, not by running)

Not modified: damage, fire rate, projectile speed/range, aim (`PlayerController`), the flat bullet path and swept collision, `WeaponController` firing rules (only the *presentation event* gained optional fields), enemy AI/stats, `EnemyController`, loot tables/probabilities, inventory rules, saves, economy, range production, camera, V3 UI behaviour. `LootSpawner` still creates the same invisible-cube pickup with the same `LootPickup`; only a child model was added.

**Visual muzzle vs authoritative muzzle.** Bullets still start where `WeaponController.GetShotPreview` says (1.0 m high, 1.0 m ahead of the player centre, approved V2.5). `ShotEvent.muzzle` is that point and is never changed. `ShotEvent.visualMuzzle` (+ `hasVisualMuzzle`) is the weapon model's barrel, used ONLY for the muzzle flash. Per-weapon hand offsets were chosen so the visual barrel ends about 0.95-1.1 m in front of the player, close to the real spawn, but a small gap (some centimetres) between flash and bullet start is expected and by design.

## 3. Blender pipeline (expanded V2.2/V2.3)

New/changed files in `SourceAssets/Blender`:
- `lib/kit_wpn.py` (new): the three weapons. Authoring convention: ORIGIN = centre of the right-hand grip, barrel along +Z.
- `scripts/wpn_kit.py` (new): `pipe.run_kit("wpn_kit", ...)`.
- `lib/kit_chr.py`: player rebuilt (parts Torso, Head, ArmUpperR/L, ArmLowerR/L, LegR/L); `Chr_Swarmer` glow seams; five archetype builders (`_variant`: Swarmer body plan scaled + per-archetype extras, same part names).
- `lib/if_geo.py`: roles `IF_Wpn_Body/Dark/Grip/Accent/Glow`, `IF_Chr_SwarmerMoss/Glow`; helpers `scaled()`, `ring()`.
- `lib/if_pipeline.py`: `AssetSpec(ground_pivot=...)` (weapons are not on the ground).
- `pipeline_config.json`: category folder `Wpn -> Weapons`.
- `tests/run_tests.py`: weapon, player, archetype checks (budgets, closed meshes, attachments, rarity roles, determinism, pipeline run with the fake adapter).
Stable asset ids: `chr.player`, `chr.swarmer`, `chr.skitter`, `chr.brute`, `chr.spitter`, `chr.elder`, `chr.colossus`, `wpn.pistol`, `wpn.smg`, `wpn.assaultrifle`. Hand-edited `.blend` protection, backup, rollback, smoke gate and Git LFS rules are the V2.2 mechanisms, unchanged.

Triangle budgets (checked by the Python tests): player 3000-6000 (now about 1960), weapons 300-1900 (570/654/786), archetypes 400-1800. Materials: weapons use 5 roles shared by all weapons; characters share the IF_Chr_* set; no per-asset material duplication.

## 4. Unity architecture

```
WeaponVisualCatalog (ScriptableObject, Assets/Game/Data)
 |- entries[]: WeaponVisualEntry { weaponId, category, prefab, positionOffset, rotationOffset, twoHanded,
 |                                 recoilKick/Pitch/PerShot/Recovery, flashScale, lootScale, previewZoom }
 '- rarityProfiles[7]: RarityVisualProfile { accentTint, glowIntensity, glowWhiten, decorLevel, haloSpin }

Player (scene)  -> PlayerWeaponVisuals -> spawns Wpn_* prefab under CharacterArmIK.WeaponMount (ATT_WeaponMount, child of the Torso part)
                                       -> WeaponVisualRig (finds grips/muzzle/decor, applies rarity via shared RarityMaterials)
Chr_Player prefab -> ProceduralCharacterAnimator (bob/lean/strafe/hit/down) + CharacterArmIK (arms follow the grips)
Enemy prefab      -> ProceduralCharacterAnimator (+ CorpseEffects on death)
UI / Range / Loot -> WeaponPreviewService (one hidden stage, cached thumbnails + one large RT), WeaponVisualRig, RarityMaterials
```
- Adding a weapon type = generate its prefab with the kit + one `WeaponVisualEntry` (no code).
- Equipment slots for future gear: attachment points exist (`ATT_WeaponBack`, `ATT_HolsterR/L`, `ATT_Back`, `ATT_HeadTop`, `ATT_Visor`, `ATT_ShoulderR/L`, `ATT_Chest`, `ATT_HipR/L`) and are parented to the part they follow, but no equipment gameplay was implemented.
- Future reload/dodge/ability: the magazine is its own part (`WeaponVisualRig.Magazine`), the animator already has a hit and a down layer, and the weapon pose is composed in one place (`PlayerWeaponVisuals.ApplyPose`).

Files (new): `Scripts/Weapons/Visuals/{RarityVisualProfile,WeaponVisualCatalog,RarityMaterials,WeaponVisualRig,PlayerWeaponVisuals,WeaponPreviewService,WeaponVisualsSelfTest}.cs`, `Scripts/Characters/{CharacterArmIK,CorpseEffects}.cs`, `Scripts/Characters/Dev/DevVisualsShowcase.cs`, `Scripts/Editor/AssetPipeline/WeaponVisualSetup.cs`.
Files (modified): `ProceduralCharacterAnimator.cs`, `CharacterRigBuilder.cs`, `CharacterAdoptionTools.cs`, `KitPrefabBuilder.cs`, `EnvMaterialLibrary.cs`, `AssetPipelineMenu.cs`, `Presentation/{PresentationEvents,EffectsService}.cs`, `Weapons/WeaponController.cs` (presentation event fields only), `Loot/LootSpawner.cs`, `RangeView/RangeViewScene.cs`, `UI/{RangeViewTab,ShootingRangePageView,InventoryPageView}.cs`, `UXML/InventoryPage.uxml`, `USS/Theme.uss`, `Benchmarks/RegressionSuite.cs`.

## 5. Animation details

- **Aim independent of movement.** The player root already turns toward the mouse; the animator measures its velocity in the character's LOCAL space: forward/back drives leg cycle direction and body lean, sideways drives roll lean. Moving left while aiming right shows a strafe, not a moonwalk.
- **Arms.** `CharacterArmIK` (LateUpdate, order 100) places each elbow with a two-bone solution (pole = down/outward) so the glove marker reaches the target: right glove = weapon `ATT_GripR`, left glove = `ATT_GripL` for two-handed weapons, otherwise the relaxed rest pose that follows the torso. Reach is clamped, so a too-far target stretches instead of breaking.
- **Recoil.** `PlayerWeaponVisuals` adds `recoilPerShot` per `PresentationEvents.Shot`, decays exponentially; weapon translates back and pitches up; arms follow. Fully visual; it never changes the shot.
- **Weapon switching.** 0.22 s draw (weapon rises from slightly lowered/pitched). Old model destroyed, new one built; rarity applied; no placeholder alongside.
- **Death / respawn.** While `PlayerDeathHandler.IsRespawning` the character model tips backwards about the feet (0.45 s), then stands up (0.5 s) after respawn. The weapon stays attached.
- **Enemies.** Walk/idle/attack lunge (existing), hit flinch on `Health.Damaged`, death copy via `CorpseEffects` (pool, max 24 alive, only when on screen, no colliders/scripts).
- Animation is skipped when off screen and frozen under `CombatPause`; nothing touches movement speed, fire rate, damage, hitboxes or AI.

## 6. Rarity visual profiles (defaults)

| Rarity | Accent tint | Glow x | Decoration |
|---|---|---|---|
| Common | 0.20 | 0.6 | none |
| Uncommon | 0.45 | 0.9 | none |
| Rare | 0.65 | 1.3 | none |
| Epic | 0.80 | 1.7 | side fins |
| Legendary | 0.90 | 2.1 | + top crest |
| Mythic | 1.00 | 2.5 | + muzzle halo (slow spin) |
| Divine | 1.00 | 3.0 (whiter) | + faster halo spin |
Colours come from the Weapon Catalog rarity tier. Glow is capped at 3.5 in code; tune values in the `WeaponVisualCatalog` asset (then Ctrl+F2 > "Clear preview cache").

## 7. Inventory previews, range, loot

- Inventory: `WeaponPreviewService` owns one hidden stage far away from the arena with a camera that is disabled and only renders on request. Thumbnails (192x120) are rendered once per (type x rarity) into cached `Texture2D`s (max 21 with today's data). The large preview (640x360) is one reused RenderTexture re-rendered only while dragging or when the selection changes. No live camera per row. Filters, sort, selection, comparison and equipment rules are untouched.
- Range View: each robot's cube gun is replaced by the assigned weapon's model (`RangeViewScene.ApplyWeaponModel`); recoil follows the existing kick; the old block is the fallback. Production, ownership, offline income and robot calculations are not touched. Robot bodies/environment are unchanged (V7).
- Loot: model lies on the ground at `lootScale`, rarity-tinted, shadows off. Beams/rings/particles/accessibility of V2.6 unchanged.

## 8. Dev preview (Ctrl+F2 in the Arena)

Weapon type buttons, 7 rarity buttons, auto-cycle, recoil kick, "show the equipped weapon again", kill-player (down/get-up), enemy archetype row (Editor only: loads prefabs from the project; dummies walk back and forth, attack, flinch, die), 4 lighting presets (restored on close), render/cache counters. The displayed weapon is visual-only; it never changes the equipped weapon or stats. Existing `AssetPreview` scene is unchanged (environment kit).

## 9. Known limitations / honest notes

- Rigid, unskinned part animation (same as V2.3): no cloth, no finger articulation; gloves are blocks. The IK roll is minimal-rotation, so gloves may twist slightly on extreme poses.
- The reachable weapon length is limited by the player's arm length (about 0.82 m): grips were placed to stay inside it; very long future weapons need a larger `positionOffset` or a different grip.
- Weapon decoration parts are separate renderers (5 per weapon). Cheap for one held weapon and thumbnails; with hundreds of loot pickups on screen this is the first thing to measure.
- Preview thumbnails use the scene's directional light plus a fill light; look depends on scene lighting. Alpha background may render opaque dark depending on URP settings.
- Enemy archetypes other than the Swarmer have no gameplay, no config, no prefab wiring beyond the generated model prefab.
- Archetype dummies in the dev tool need the Editor.
- Enemy navigation around obstacles remains deferred; audio out of scope.
- Hardware performance: NOT measured. V2.7 benchmark numbers are still outstanding.
