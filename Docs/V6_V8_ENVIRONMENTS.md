# V6 + V7 + V8: Environments, Facilities and Visual Polish

Status: implemented in one pass on 2026-12-29. NOT generated in Blender, NOT compiled and NOT run in Unity yet. Nothing here is measured. The Python side of the Blender pipeline passes its tests (87 assets). Phase 7 has not been started.

## 1. What was built

### Grasslands (V6, first dimension, Faceted Natural)
- `Env_*` kit of 46 original assets (`SourceAssets/Blender/lib/kit_gras.py`, script `scripts/gras_kit.py`): trees (OakA/B/C, Autumn, Birch, Pine, Dead, Stump), bushes (A, B, Flowering), grass tufts (A, B, Tall), flowers (A, B, C), rocks (C low slab, D standing stone, E/F small, Cluster, Boulder), fallen logs, ruins (broken walls A/B, broken pillars A/B, fallen pillar, arch, platform, steps), landmarks (Monolith with soft emissive runes, Cairn, Signpost, Well, Respawn Circle), boundaries (Cliff 6 m, Hedge 4 m), ground pieces (grass light/dark patches, dirt patches, straight and bent dirt path).
- Production arena layout (`GrasslandsLayout`, deterministic, seed 6801), built into `Arena.unity` by the editor tool (`GrasslandsArenaBuilder`). Sections: Start (respawn circle at PlayerSpawn, signpost, planting), Central Ruins (low pieces only), Old Grove (NW), Standing Stones (NE), Ruined Hall (W), Meadow with the old well (E), South-West and South-East groves, North Edge; dirt paths join them; cliffs close the north, east and west sides and a hedge closes the south, with a ring of trees and rocks beyond as scenery; an outer non-colliding ground plane under the scenery. The 50 x 50 m playable floor, the Floor collider, the Player, EnemySpawner settings, loot, UI and everything else are unchanged.
- Light: the scene's `SceneVisuals` profile is `Arena_FacetedNatural` (set via the Grasslands `EnvironmentDefinition`).

### Shooting Range facility (V7, Industrial Moody)
- `Fac_*`, `Rbt_*`, `Tgt_*` kit of 21 original assets (`kit_fac.py`, `fac_kit.py`): lane floor tile, lane pad (Pad + emissive Ring), lane divider, expansion bay, back/side walls, truss with lamp, pipe run, cable bundle, generator (spinning fan), compressor, console, weapon rack (4 slots), crate, barrel, hazard strip, plain floor, Basic Training Bot, and the three targets Paper, Wood, Steel.
- The cosmetic `RangeViewScene` now builds each pooled lane from the kit when a `RangeFacilityKit` asset is assigned (fallback: the old primitive look, so nothing breaks). Added: lane floor + pad ring (cyan = occupied, dark = empty), dividers, hazard strips, back and side walls, trusses in front of the pads and behind the targets (never over the lanes, so they cannot hide robots), up to two real point lights, machinery bay (generator, compressor, crates, barrel), console, weapon rack showing the player's unassigned weapons (max 4), expansion bay when more lanes can still be bought (last page only), dust motes (ambient particles), spinning generator fan.
- Pagination, zoom, the lane list and the management UI are unchanged. The scene still only reads the facility; no rewards, income or offline production are computed here.

### Robot and targets (V8)
- `Rbt_TrainingBot`: base with treads, torso, sensor head, two arms, back battery, status light, weapon mount (`ATT_WeaponMount`). The robot holds the real model of its assigned weapon (rarity look preserved) on the mount.
- Animation (`RangeRobotRig`, procedural): idle head scan, arms raise to aim (Ready 50 percent, waiting on respawn 85 percent, shooting 100 percent), recoil kick of arms/torso/weapon on each visual shot, bowed head when the robot has no weapon (inactive), status light green (shooting) / amber (armed, waiting or no target) / dark (inactive).
- Targets: Paper (board on a frame), Wood (post with a wooden board), Steel (heavy plate); the target type mapped from the authoritative target (`TargetLook.Classify`). Animation: hit wobble (steel most), topples backwards when destroyed, stands up when it respawns. Purely cosmetic and driven by the existing `LaneCycle` visual clock.

### Environmental effects
- `EnvironmentRuntime` (auto-created, hidden, survives scenes) binds the player and camera and owns: `OcclusionFader` (tall scenery steps out of the camera's way), `SwayManager` (trees sway, only those within 18 to 30 m of the player), `AmbientEffects` (one pooled particle system with a hard cap that follows the player: pollen in the Grasslands, dust and sparks in the facility).
- New visual preference `environmentEffects` (0 to 1, default 1) in the Visual Effects tab. Reduced motion turns off sway and ambient particles and makes the fade instant. Particle density also scales the ambient rate.

### Audio foundation
- `Scripts/Audio`: `ProceduralAudio` (all sounds are synthesised from noise and tones with fixed seeds: no external audio, no licences, nothing downloaded), `AudioService` (auto-created; pool of 20 sources, per-sound minimum gap and voice cap via `AudioLimiter`, so rapid fire cannot overwhelm), `AudioPreferences` + store (`audio_preferences.json`, separate from the character save and from the visual preferences).
- Sounds: pistol / SMG / rifle shots, impacts on enemy / obstacle / ground, critical accent, enemy death, player damage, loot pickup, rare loot (drop and pickup), inventory full, level up, UI click and hover, Grasslands ambience (wind and birds), Range ambience (hum and machine pulse, fades in while the Range View is shown).
- Settings > Audio tab: Master, Combat SFX, Interface SFX, Ambient (all functional). No Music slider: the game has no music tracks yet (documented in the tab).

## 2. Collision classes (decided once, enforced by the Blender tests and the prefab builder)
| Class | Colliders | Meaning | Examples |
|---|---|---|---|
| Decorative | none | blocks nothing | grass, flowers, bushes, small rocks E/F, platforms, steps, paths, ground patches, signpost, respawn circle |
| Low | collider top below 0.88 m | blocks movement, projectiles fly over (projectile band is 0.88 to 1.12 m) | stump, fallen logs, rock C, broken wall B, broken pillar B, fallen pillar |
| Solid | reaches the projectile band | blocks movement and projectiles | tree trunks, standing stones, boulders, wall A, pillar A, arch legs, well, cairn, monolith, cliffs, hedges |
- Trees have two parts: `Trunk` (thin box collider) and `Canopy` (no collider). Boundaries are visible cliffs and hedges; there are no invisible walls.
- `GeneratedAssetInfo.collisionClass` is written onto each prefab; the builder warns when a prefab disagrees with the layout assumption; the validator errors when tags and colliders disagree.

## 3. Camera readability
- Tall pieces tagged `fadeable` (trees, arch, monolith) get a `Fadeable` component. `OcclusionFader` tests ten times a second whether the line camera-to-player passes the object and shrinks its canopy (or lowers the structure) smoothly; the colliders stay untouched, so gameplay is identical whether faded or not. The shader is opaque, so this uses scale instead of transparency (decision recorded).
- Tall grass is excluded from the central combat area (radius 13 m); trunks and solids are kept out of that area by the layout validator.

## 4. Enemies and navigation (limits)
- No enemy AI change. Enemies still chase in a straight line. Solid pieces are kept in the outer sections and perimeter; the only change is that the spawner rejects a spawn point that overlaps a collider (placement only).
- Known limitation: an enemy chasing the player across a solid obstacle (tree trunk, ruin wall) can snag on it until the player moves. Real navigation is a later, separate task.

## 5. Future dimensions
`EnvironmentDefinition` (ScriptableObject: visual profile, ambient particle style, wind, ambience id) + the same Blender pipeline (one `*_kit.py` per dimension reusing `if_geo`/`if_pipeline`) + the same runtime services. Wasteland, Forgotten Sands, Frozen Realm, Inferno, Cyberworld, Void and Celestial Realm will each add an asset kit script, a layout class like `GrasslandsLayout`, one definition asset and (optionally) an ambience; the fader, sway, ambient effects, collision classes, builder pattern and audio are reused unchanged. Only Grasslands is complete now.

## 6. Performance design (nothing measured)
Shared materials per role (`IF_Env_*`, `IF_Fac_*`, `IF_Rbt_*`, `IF_Tgt_*`), static batching for non-moving props, prefab-per-asset pooling in the Range View, no per-frame allocations in the new runtime code, sway/fade work only near the player or ten times a second, one capped particle system, at most two real lights in the facility, trusses and walls are low-poly kit meshes. LOD groups and GPU-instancing toggles are NOT implemented; the Range View and the arena are small scenes and the first benchmark run decides whether they are needed. Targets (60 FPS at 1080p) are goals, not results.

## 7. Files
New Blender: `lib/kit_gras.py`, `lib/kit_fac.py`, `scripts/gras_kit.py`, `scripts/fac_kit.py`; changed `lib/if_geo.py`, `lib/if_pipeline.py`, `pipeline_config.json`, `tests/run_tests.py`.
New Unity runtime: `Scripts/Environment/{Fadeable,OcclusionFader,VegetationSway,SwayManager,EnvironmentDefinition,EnvironmentRoot,AmbientEffects,EnvironmentRuntime,GrasslandsLayout,EnvironmentSelfTest}.cs`; `Scripts/RangeView/{RangeFacilityKit,RangeRobotRig,RangeFacilityVisuals}.cs`; `Scripts/Audio/{AudioPreferences,SoundTable,ProceduralAudio,AudioContext,AudioService,AudioSelfTest}.cs`; `Scripts/Benchmarks/RangeViewBenchmarkRig.cs`.
New editor: `Scripts/Editor/{GrasslandsArenaBuilder,RangeFacilityKitTools}.cs`.
Modified: `GeneratedAssetInfo.cs` (collision class), `EnvMaterialLibrary`, `KitPrefabBuilder`, `AssetValidator`, `AssetPipelineMenu` (3f, 3g), `EnemySpawner` (spawn clearance), `EnemyController` (read-only `Config`), `VisualPreferences` (`environmentEffects`), `SettingsPageView` (Environment effects slider, Audio tab), `RangeViewScene`, `RangeViewSettings`, `RangeViewTab`, `ShootingRangePageView`, `BenchmarkScenarios`, `ArenaBenchmark`, `BenchmarkSelfTest`, `RegressionSuite`.

## 8. Not done / honest limits
- Nothing has been compiled, generated, run or measured. Expect a few compile or visual-tuning rounds (prefab scales, light intensity, camera framing of the Range room, footprint radii in `GrasslandsLayout.TryGetInfo`).
- No LOD groups, no GPU-instancing toggles, no distance simplification beyond the sway/fade ranges.
- No music (no tracks). Ambience is procedural and simple; it can be replaced by licensed recordings later.
- Consistency pass: limited to the systems touched here (settings, loot/level sounds, Range View). A full visual comparison of every screen needs your eyes in the Editor.
- Audio sources are 2D with a simple distance volume; no spatialisation.

## 9. Revision: larger arena, minimap, spawn presentation
- Arena 150 x 150 m (was 50 x 50); data in `Arena_Grasslands.asset`. Other arenas: create another `ArenaDefinition` and layout.
- Open combat space target 80-97%, enforced by `GrasslandsLayout.Validate` when the arena is built (log reports the percentage).
- Collision: Stump and Rock_C decorative; see ASSET_PIPELINE.md.
- Minimap and map: `Scripts/Maps`; settings in Settings > Minimap; M opens the arena map (Esc / M closes; map input never fires weapons).
- Spawning: see DECISIONS.md for the activation timing change. Known limits: enemies still walk straight at the player and can snag on large solids; spawn effect is simple; tab bar in Settings has one more tab.
