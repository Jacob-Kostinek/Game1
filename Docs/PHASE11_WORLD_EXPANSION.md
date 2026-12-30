# Phase 11 - World Expansion, Visual Overhaul, Balancing and Polish

**Status: WRITTEN, NOT COMPILED, NOT RUN.** Nothing in this phase has been compiled in Unity, executed in Blender (the Blender kit was only run through its pure-Python `--dry-run`, which builds and validates all 322 meshes without Blender), played, benchmarked or measured. Every number below is a design value or a value calculated from definitions, never a measurement. Phase 12 / Steam integration, multiplayer, monetisation and prestige were NOT started (and there is no prestige, ascension or forced reset anywhere).

## 1. What changed (by milestone section)

| Spec section | Result |
|---|---|
| 1-2 Review / identity | Existing systems reviewed; nothing removed; no reset mechanic added. |
| 3-4 Design system / sidebar | Existing UI kit kept. HUD safe-area fix (see 3). Sidebar collapse mode and per-page restyle of every page NOT redone (see 13 Known limitations). |
| 5 Combat HUD | Root cause of the clipped bottom-left weapon panel fixed; optional HUD components with settings (see 3). Boss bars / enemy bars already existed (Phase 8). New mockup elements not added (journal, quest panel, collapsible combat-info panel). |
| 6-7 Character / Skills / Talents | Not restyled in this pass (no gameplay change). Armour is still not drawn on the 3D player. |
| 8 Economy pages | Unchanged (they already read authoritative values). |
| 9 Pets | Not redone; no new pet models. |
| 10 Progression pages | Statistics labels fixed (see 4). Other pages as in the UI overhaul. |
| 11 World expansion | 63 new arenas in 7 dimensions, 21 new bosses (see 5-6). |
| 12-13 Environment kits / layout | 7 dimension kits written as a Blender script (322 assets, not generated). Layout generator unchanged. Obstacle-stuck enemies: NOT investigated (see 13). |
| 14 Enemies / bosses | Dimension enemy variants are names only (see 7); every dimension has 3 bosses incl. a ruler with phases. |
| 15 Item/resource models | NOT done (loot and material pickups still use the existing placeholder shapes). |
| 16 World selection UI | New Dimensions page (list + detail), Arenas page now dimension-aware. |
| 17-18 Effects / audio | Crit-only text fixed. Audio untouched (existing pool of 20 voices with per-sound limits stays). No music exists. |
| 19 Settings | Graphics section, HUD options and full key rebinding added (see 8). |
| 20-22 Balance / simulator / exploits | Arena numbers defined, progression report added, audit notes (see 9). |
| 23 Save | No save-format change (see 10). |
| 24-26 Performance / responsive / dev tools | Dev tools extended; benchmarks NOT extended; responsive passes NOT run. |
| 27 Text cleanup | Statistics counters and arena/dimension text. Not a full audit. |

## 2. Preserved
All 8 Grasslands arenas, their ids, boss ids, stats, unlock rules and mastery are untouched (the spec's target of 5 Grasslands arenas is a *target*; nothing is deleted, so Grasslands keeps 8). Final totals: **71 arenas** (8 + 6 + 7 + 8 + 9 + 10 + 11 + 12; the spec's 68-arena target counted Grasslands as 5) and **29 bosses**.

## 3. HUD / sidebar root cause
The Phase 10 weapon card and effects strip were absolutely positioned at `left:24px`, ignoring the sidebar, so the sidebar covered them. Fix: both live in one flex column (`hud-bl-stack`) and `HudView.ApplySafeInset()` measures the sidebar's real right edge (+16 px) and applies it to `hud-bl-stack` and `hud-top-left` every visibility update, with the class offsets kept as a fallback. Optional components (weapon lines, effects strip, challenge tracker) have Interface-tab toggles stored in `ui_preferences.json`.

## 4. Statistics labels
`IndustryPagesView.CounterName` maps counters to player-facing names ("kills_session" -> "Enemies defeated", "money_kills" -> "Money earned from defeated enemies", "pet_assisted_kills" -> "Kills assisted by pets" ...). Every known counter is listed even at zero. Lifetime shows true lifetime totals (from arena statistics); Session shows only this play session. No history is invented.

## 5. Dimensions and arenas
Definitions: `World/WorldExpansion.cs` (data tables; stable ids `<dimension>_<n>`), registered by `WorldCatalog.Ensure`. Rules:
* Dimension entry: defeat the previous dimension's ruler (`BossDefeated`, also the first arena's requirement) + level + unlock cost. Each later arena: level, kills in the previous arena, the previous arena's boss, and every third arena a mastery level. Nothing requires a rare drop. Permanent return to any unlocked arena (existing travel).
* Enemy health rises with the weapon damage growth of the item levels the arena drops (+10 % per item level, `HP ratio = max(1.3, 1.1^(item level step) x 1.07)`); damage, money and XP follow with exponents 0.8 / 0.92 / 0.92 (the same relationships the Grasslands arenas already have). Unlock cost = money per kill x 100,000 (as Grasslands). Size 108-146 m half-width, population start 50-60 / max 350-400, respawn 2 s.
* Item levels: new arenas drop up to item level 270; **`WeaponGenerationConfig.maxItemLevel` raised from 100 to 270** (asset and code default). Existing items are unaffected.
* Difficulty selection: the existing system is unchanged (no new difficulty modes).
* Species mix shifts from melee-heavy to the full roster across a dimension.

### Wasteland (6 arenas, design target 5-10 h)

Enemy variants (Swarmer / Skitter / Spitter / Brute / Elder / Colossus):  Scrap Crawler, Rust Skitter, Slag Spitter, Scrap Brute, Foundry Elder, Wreck Colossus 

| # | Arena id | Name | Rec. level | Item levels | Enemy HP | Damage | Money/kill | XP/kill | Unlock cost | Boss |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | wasteland_1 | Rustfields | 88 | 83-103 | 712K | 3.34K | 20.8K | 10.4K | 2.08B |  |
| 2 | wasteland_2 | Scrap Sprawl | 89 | 87-107 | 1.12M | 3.82K | 31.4K | 15.7K | 3.14B | Scrap Marauder |
| 3 | wasteland_3 | Broken Highway | 90 | 92-112 | 1.92M | 4.49K | 51.8K | 25.9K | 5.18B |  |
| 4 | wasteland_4 | Foundry Ruins | 91 | 96-116 | 3.01M | 5.14K | 78.3K | 39.1K | 7.83B | Foundry Overseer |
| 5 | wasteland_5 | Dust Basin | 92 | 101-121 | 5.19M | 6.05K | 129K | 64.6K | 12.9B |  |
| 6 | wasteland_6 | Heart of the Wastes | 93 | 105-125 | 8.13M | 6.93K | 195K | 97.6K | 19.5B | The Scrap Tyrant (ruler) |

### Forgotten Sands (7 arenas, design target 15-30 h)

Enemy variants (Swarmer / Skitter / Spitter / Brute / Elder / Colossus):  Sand Crawler, Dune Skitter, Scarab Spitter, Sandstone Brute, Tomb Elder, Obelisk Colossus 

| # | Arena id | Name | Rec. level | Item levels | Enemy HP | Damage | Money/kill | XP/kill | Unlock cost | Boss |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | forgotten_sands_1 | Dune Edge | 94 | 108-128 | 11.6M | 7.7K | 270K | 135K | 27B |  |
| 2 | forgotten_sands_2 | Sunken Caravan Road | 95 | 112-132 | 18.1M | 8.81K | 408K | 204K | 40.8B | Dune Stalker |
| 3 | forgotten_sands_3 | Obelisk Fields | 96 | 115-135 | 25.8M | 9.8K | 565K | 283K | 56.5B |  |
| 4 | forgotten_sands_4 | Buried Courtyard | 96 | 119-139 | 40.5M | 11.2K | 854K | 427K | 85.4B |  |
| 5 | forgotten_sands_5 | Sandstone Labyrinth | 97 | 123-143 | 63.4M | 12.8K | 1.29M | 646K | 129B | Obelisk Warden |
| 6 | forgotten_sands_6 | Sun Temple Steps | 98 | 126-146 | 90.3M | 14.3K | 1.79M | 894K | 179B |  |
| 7 | forgotten_sands_7 | Heart of the Sands | 99 | 130-150 | 141M | 16.3K | 2.7M | 1.35M | 270B | Sandstorm Sovereign (ruler) |

### Frozen Realm (8 arenas, design target 40-60 h)

Enemy variants (Swarmer / Skitter / Spitter / Brute / Elder / Colossus):  Frost Crawler, Ice Skitter, Shard Spitter, Glacier Brute, Rime Elder, Ice Colossus 

| # | Arena id | Name | Rec. level | Item levels | Enemy HP | Damage | Money/kill | XP/kill | Unlock cost | Boss |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | frozen_realm_1 | Snowfields | 100 | 133-153 | 201M | 18.1K | 3.74M | 1.87M | 374B |  |
| 2 | frozen_realm_2 | Frostwood | 101 | 136-156 | 287M | 20.2K | 5.18M | 2.59M | 518B |  |
| 3 | frozen_realm_3 | Glacier Shelf | 101 | 139-159 | 409M | 22.4K | 7.17M | 3.58M | 717B | Frost Howler |
| 4 | frozen_realm_4 | Crystal Caverns | 102 | 142-162 | 582M | 24.9K | 9.92M | 4.96M | 992B |  |
| 5 | frozen_realm_5 | Frozen Lake | 102 | 146-166 | 912M | 28.5K | 15M | 7.5M | 1.5T |  |
| 6 | frozen_realm_6 | Howling Ridge | 103 | 149-169 | 1.3B | 31.7K | 20.8M | 10.4M | 2.08T | Glacier Titan |
| 7 | frozen_realm_7 | Rimewatch Ruins | 103 | 152-172 | 1.85B | 35.3K | 28.7M | 14.4M | 2.87T |  |
| 8 | frozen_realm_8 | Heart of the Frost | 104 | 155-175 | 2.63B | 39.2K | 39.8M | 19.9M | 3.98T | The Eternal Winter (ruler) |

### Inferno (9 arenas, design target 80-120 h)

Enemy variants (Swarmer / Skitter / Spitter / Brute / Elder / Colossus):  Ember Crawler, Cinder Skitter, Magma Spitter, Obsidian Brute, Ashen Elder, Magma Colossus 

| # | Arena id | Name | Rec. level | Item levels | Enemy HP | Damage | Money/kill | XP/kill | Unlock cost | Boss |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | inferno_1 | Ashen Plains | 105 | 158-178 | 3.75B | 43.6K | 55.1M | 27.6M | 5.51T |  |
| 2 | inferno_2 | Cinder Fields | 106 | 161-181 | 5.34B | 48.5K | 76.3M | 38.1M | 7.63T |  |
| 3 | inferno_3 | Obsidian Flats | 106 | 164-184 | 7.61B | 53.9K | 106M | 52.8M | 10.6T | Cinder Hulk |
| 4 | inferno_4 | Magma Banks | 106 | 166-186 | 9.89B | 58.3K | 134M | 67.2M | 13.4T |  |
| 5 | inferno_5 | Scorched Quarry | 107 | 169-189 | 14.1B | 64.9K | 186M | 93.1M | 18.6T |  |
| 6 | inferno_6 | Ember Basilica | 108 | 172-192 | 20.1B | 72.1K | 258M | 129M | 25.8T | Magma Weaver |
| 7 | inferno_7 | Ashfall Caldera | 108 | 174-194 | 26.1B | 78K | 328M | 164M | 32.8T |  |
| 8 | inferno_8 | Molten Gate | 108 | 177-197 | 37.1B | 86.8K | 454M | 227M | 45.4T |  |
| 9 | inferno_9 | Heart of the Inferno | 109 | 180-200 | 52.9B | 96.5K | 629M | 314M | 62.9T | Lord of Embers (ruler) |

### Cyberworld (10 arenas, design target 150-200 h)

Enemy variants (Swarmer / Skitter / Spitter / Brute / Elder / Colossus):  Drone Crawler, Spark Skitter, Pulse Spitter, Bulk Frame, Relay Elder, Siege Colossus 

| # | Arena id | Name | Rec. level | Item levels | Enemy HP | Damage | Money/kill | XP/kill | Unlock cost | Boss |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | cyberworld_1 | Data Plaza | 110 | 183-203 | 75.3B | 107K | 870M | 435M | 87T |  |
| 2 | cyberworld_2 | Neon Avenue | 110 | 185-205 | 97.9B | 116K | 1.11B | 554M | 111T |  |
| 3 | cyberworld_3 | Circuit Yards | 111 | 188-208 | 139B | 129K | 1.53B | 767M | 153T | Rogue Sentinel |
| 4 | cyberworld_4 | Conduit Sprawl | 111 | 190-210 | 181B | 140K | 1.95B | 976M | 195T |  |
| 5 | cyberworld_5 | Server Canyons | 111 | 193-213 | 258B | 155K | 2.7B | 1.35B | 270T |  |
| 6 | cyberworld_6 | Hologram Gardens | 112 | 195-215 | 336B | 168K | 3.44B | 1.72B | 344T |  |
| 7 | cyberworld_7 | Reactor Plaza | 112 | 198-218 | 478B | 187K | 4.77B | 2.38B | 477T | Overclocked Swarmlord |
| 8 | cyberworld_8 | Relay Towers | 112 | 200-220 | 621B | 202K | 6.07B | 3.03B | 607T |  |
| 9 | cyberworld_9 | Mainframe Gate | 113 | 203-223 | 885B | 225K | 8.4B | 4.2B | 840T |  |
| 10 | cyberworld_10 | Core of the Grid | 113 | 205-225 | 1.15T | 243K | 10.7B | 5.35B | 1.07Qa | The Core Architect (ruler) |

### Void (11 arenas, design target 250-350 h)

Enemy variants (Swarmer / Skitter / Spitter / Brute / Elder / Colossus):  Void Crawler, Rift Skitter, Gloom Spitter, Husk Brute, Umbral Elder, Void Colossus 

| # | Arena id | Name | Rec. level | Item levels | Enemy HP | Damage | Money/kill | XP/kill | Unlock cost | Boss |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | void_1 | Fractured Shore | 114 | 208-228 | 1.64T | 270K | 14.8B | 7.4B | 1.48Qa |  |
| 2 | void_2 | Drift Fields | 114 | 210-230 | 2.13T | 292K | 18.8B | 9.42B | 1.88Qa |  |
| 3 | void_3 | Shardfall | 115 | 211-231 | 2.77T | 316K | 24B | 12B | 2.4Qa |  |
| 4 | void_4 | Gloam Terraces | 115 | 213-233 | 3.6T | 342K | 30.5B | 15.3B | 3.05Qa | Rift Stalker |
| 5 | void_5 | Silent Spires | 115 | 215-235 | 4.68T | 370K | 38.9B | 19.4B | 3.89Qa |  |
| 6 | void_6 | Rift Crossing | 116 | 216-236 | 6.08T | 401K | 49.5B | 24.7B | 4.95Qa |  |
| 7 | void_7 | Hollow Orbit | 116 | 218-238 | 7.91T | 433K | 63B | 31.5B | 6.3Qa |  |
| 8 | void_8 | Umbral Cathedral | 116 | 220-240 | 10.3T | 469K | 80.2B | 40.1B | 8.02Qa | Shard Colossus |
| 9 | void_9 | Echoing Depths | 116 | 222-242 | 13.4T | 507K | 102B | 51B | 10.2Qa |  |
| 10 | void_10 | Event Horizon | 117 | 223-243 | 17.4T | 549K | 130B | 65B | 13Qa |  |
| 11 | void_11 | Heart of the Void | 117 | 225-245 | 22.6T | 594K | 165B | 82.7B | 16.5Qa | The Voidmaw (ruler) |

### Celestial Realm (12 arenas, design target 500+ h)

Enemy variants (Swarmer / Skitter / Spitter / Brute / Elder / Colossus):  Radiant Crawler, Gilded Skitter, Halo Spitter, Marble Brute, Choir Elder, Gilded Colossus 

| # | Arena id | Name | Rec. level | Item levels | Enemy HP | Damage | Money/kill | XP/kill | Unlock cost | Boss |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | celestial_realm_1 | Cloudgate | 118 | 228-248 | 32.2T | 660K | 229B | 114B | 22.9Qa |  |
| 2 | celestial_realm_2 | Radiant Steps | 118 | 230-250 | 41.8T | 714K | 292B | 146B | 29.2Qa |  |
| 3 | celestial_realm_3 | Gilded Court | 118 | 232-252 | 54.4T | 773K | 371B | 186B | 37.1Qa |  |
| 4 | celestial_realm_4 | Sunlit Cloister | 119 | 234-254 | 70.7T | 836K | 472B | 236B | 47.2Qa | Radiant Warden |
| 5 | celestial_realm_5 | Halo Gardens | 119 | 236-256 | 91.9T | 904K | 601B | 301B | 60.1Qa |  |
| 6 | celestial_realm_6 | Marble Atrium | 119 | 238-258 | 119T | 978K | 766B | 383B | 76.6Qa |  |
| 7 | celestial_realm_7 | Skybridge | 119 | 240-260 | 155T | 1.06M | 975B | 487B | 97.5Qa |  |
| 8 | celestial_realm_8 | Choir Hall | 119 | 242-262 | 202T | 1.15M | 1.24T | 620B | 124Qa | Gilded Sentinel |
| 9 | celestial_realm_9 | Aurora Terrace | 119 | 244-264 | 262T | 1.24M | 1.58T | 790B | 158Qa |  |
| 10 | celestial_realm_10 | Zenith Colonnade | 120 | 246-266 | 341T | 1.34M | 2.01T | 1.01T | 201Qa |  |
| 11 | celestial_realm_11 | Throne Approach | 120 | 248-268 | 443T | 1.45M | 2.56T | 1.28T | 256Qa |  |
| 12 | celestial_realm_12 | Apex of the Heavens | 120 | 250-270 | 576T | 1.57M | 3.26T | 1.63T | 326Qa | The Apex of the Heavens (ruler) |


(Values above are CALCULATED from the formulas for this document; the authoritative list is the Dev tools report "Write Phase 8 balancing report", which now appends a "PHASE 11 PROGRESSION TABLE" built from the live definitions.)

## 6. Bosses
Three per new dimension (arena indexes in `bossAt`): two arena bosses (2-3 phases) and the dimension ruler (4 phases, 900x health multiplier scaled +8 % per dimension, first-clear 5 guaranteed drops, first/repeat reward multipliers as the Heart of the Wild). Models reuse the six species models at boss scale (new boss meshes are NOT made). Moves come from the existing set (slam, fan, charge, summon, nova, shockwaves) with telegraphs from `BossController`. **Boss material drops (exclusive loot per boss) are not wired**: the existing boss-material table only knows the Grasslands bosses; new bosses give first-clear/repeat money, XP, mastery and guaranteed gear drops only.

## 7. Enemy variants
`WorldExpansion.EnemyName(dimension, species)` gives each dimension its own names for the six archetypes (basic, fast, ranged, heavy, support, stomper): e.g. Wasteland "Scrap Crawler / Rust Skitter / Slag Spitter / Scrap Brute / Foundry Elder / Wreck Colossus". They are shown on the Dimensions page. **In the world the models are still the six base creatures**: distinct silhouettes per dimension are NOT made. Each dimension has all six archetypes (>= 4), but they look the same as Grasslands.

## 8. Settings
* Graphics (`graphics_preferences.json`, `GraphicsApplier`): resolution, window mode, VSync, FPS limit, quality preset, shadow quality, render scale, MSAA, post-processing, environment detail (decor cull distance). URP asset values are restored on quit so the project asset is not rewritten.
* Controls (`controls_preferences.json`, `KeyBindings`): rebind movement (WASD), weapon switch, map, page shortcuts; conflict detection, per-action reset, reset all, Escape cancels; gameplay and shortcuts ignore input while capturing. Arrow keys, Escape, F-keys and dev combinations are not rebindable.
* HUD options. Existing interface/density/audio/effects/camera/map/accessibility settings kept.
* Not implemented (so not shown): music volume (no music exists), notification preferences, number-format options, separate text scaling (Interface scale does that).

## 9. Balance audit and exploit notes
* Design targets (NOT measurements): Grasslands start, Wasteland 5-10 h, Sands 15-30 h, Frozen 40-60 h, Inferno 80-120 h, Cyberworld 150-200 h, Void 250-350 h, Celestial 500 h+. Enemy health across the 63 new arenas grows from about 7.1e5 (Wasteland 1) to about 5.8e14 (Celestial 12) and tracks gear growth by construction; whether that matches the character's other multipliers (talents, upgrades, skills) is UNKNOWN until played, so **all new arena numbers are provisional**.
* Rarity probabilities unchanged (conditional on equipment drops).
* The economy simulator was NOT extended with a full-game 1000 h run; the report contains only derived rows (growth ratio, kills to pay unlock). Reward duplication / buy-sell loop audit was a code read of the new paths only: new arenas reuse the existing reward, unlock (one-time, requirement-gated) and boss-claim paths, so no new duplication paths were added. No exploit testing was run.

## 10. Save compatibility
No save version change: arena/boss progress is stored by id in existing dictionaries (`WorldRuntime.Progress(id)` creates entries on demand), settings are in separate files. Existing saves load unchanged; new arenas simply start locked. **Save Management page review (autosave "disabled" and dev info in the screenshot): NOT investigated** - likely the dev-tool save block (`GameSaveController.BlockSavingForThisSession`) from an earlier dev action in that session; confirm by restarting without opening dev tools.

## 11. Blender / assets
`SourceAssets/Blender/lib/kit_dims.py` + `scripts/dims_kit.py`: 7 dimensions x 46 pieces (names `Env_<Key>_<Piece>`, keys Wasteland / Sands / Frozen / Inferno / Cyber / Void / Celestial). Each piece reuses a Grasslands builder (trees become dead trunks, pines, monoliths, pillars or stone spires depending on the dimension), re-coloured with 15 palette roles per dimension (`IF_Env_<Key>_<Slot>`; Glow/Accent emissive where noted) and the same collision classes and tags. `scripts/export_dim_palettes.py` generated `Editor/AssetPipeline/DimensionMaterials.cs` (hooked into `EnvMaterialLibrary`). Pure-Python run: `python scripts/dims_kit.py --dry-run` built and validated all 322 assets OK (executed). Blender run and Unity import: NOT done. All original procedural assets (see ASSET_LICENSES.md); nothing downloaded.
At runtime `ArenaEnvironmentBuilder` maps each layout piece to the dimension kit (`WorldExpansion.RemapKit`); **a missing prefab is skipped, so until the kit is generated the new arenas are a tinted floor with atmosphere only**. `DimensionAtmosphere` tints ambient light, fog and background per dimension and restores Grasslands' values.

## 12. Exact steps for you
1. Open Unity, let it compile. Paste any Console errors back to me.
2. Blender kit: Unity menu **Tools > Infinity Forge > Assets > Pipeline > 3h Generate dimension kits (Phase 11...)** (needs the smoke check from step 3a/3b to have passed as before). It writes 322 prefabs + materials under the existing environment folders.
3. **Infinity Forge > Phase 8 > Create or Update World Registry** (collects the new prefabs).
4. Press **Ctrl+F8** (regression suite): the new row "Phase 11 world, controls and statistics" must pass.
5. Dev tools (Ctrl+F4 world tools, Arenas tab): pick a dimension, "Unlock all arenas in this dimension", Travel; walk each new arena. Reports tab: "Write Phase 8 balancing report" (now includes the Phase 11 table).
6. Settings > Graphics and Controls: change a value, restart, confirm it persisted; rebind a key and confirm nothing fires while rebinding.
7. Check the HUD at 1280x720, 1920x1080, 2560x1440: the bottom-left weapon card must sit right of the sidebar.

## 13. Known limitations / remaining work
Not done in this pass, in order of importance: playtest-based balance; new boss and enemy models (silhouettes); item and material model families + thumbnails; pet models; armour on the 3D player; stuck-on-obstacle enemy navigation (not investigated); Character/Inventory/Skills/Talents/economy page restyles from the mockups, sidebar collapse mode, HUD journal/quest/collapsible panel; audio additions and music; save-page review; benchmarks for 8 dimensions; responsive test passes; boss exclusive materials; notification/number-format settings; Statistics "kills vs session" only partly re-labelled elsewhere.

## 14. Independent decisions
Kept Grasslands at 8 arenas; made arena health follow gear growth; raised the item-level cap to 270; dimension kits reuse Grasslands geometry rather than new bespoke models; enemy variants as names only; sidebar-aware HUD measured at runtime; key bindings in their own file.

## 15. Tests
Written (not run): `World/Dev/Phase11SelfTest.cs` (registered in the regression suite), updated `WorldSelfTest` (71 arenas, per-dimension counts, 29 bosses, ruler per dimension). Executed: Python dry-run of all 322 Blender assets; static brace/paren balance of the new C# files. Manual checklist: section 12.

## 16. Git
```
git add -A
git commit -m "Phase 11: world expansion (7 dimensions, 63 arenas, 21 bosses), dimension kits, HUD safe area, graphics + controls settings, statistics labels"
```


## Addendum: enemy damage exponent (blocks 2 and 3)
Block 2 lowered the exponent 0.8 -> 0.25; block 3 settled on 0.30 together with geometric flat-gear growth (see `BALANCING.md`, "Phase 11 progression model"). The Damage column above is recomputed for 0.30 (celestial_realm_12: 1.57M per hit instead of 53.3B at 0.8). Existing Grasslands arenas are unchanged.

## Addendum 2: drops, gear, pets, models (block 2)
See `PHASE11_CHECKLIST.md` for status of every item. New data: `WorldExpansion.DimMaterials` (2 raw + 1 refined per dimension), 21 trophies (`WorldExpansion.Trophies`), 7 sets in `GearData` (`DimSet`), 14 pets in `Pets.cs` (`DimPet`). Fragment recipes: refined dimension material 4 -> 3 fragments (Rare / Rare / Epic / Epic / Legendary / Legendary / Mythic by dimension); trophy 1 -> 6 fragments (Rare to Legendary). All one-directional. Models: `lib/kit_chr_dims.py` (42 dimension creatures + 21 boss models), generated through menu 3i; if a model is missing the game falls back to the dimension model and then the Grasslands model.

## Block 3 addendum: bosses
Reusable moves (BossMove): Slam, Fan, Charge, Summon, Nova, Shockwaves, Meteors (five ground zones on and around you), Spiral (rotating projectile stream), Barrage (three aimed bursts), Cross (four rotating lines), Leap (telegraphed landing), Barrier (shield until its adds die, then a vulnerability window). Each new boss has its own ordered move list per phase (WorldExpansion.Identity); tier 2 bosses and rulers enrage near the end (faster, shorter pauses, more damage). The Bosses page lists each boss's moves. Not verified: readability from the normal camera and difficulty.
