# Phase 8 - Dimensions, Arenas, Enemies, Bosses and Arena Progression

STATUS: IMPLEMENTED, NOT COMPILED, NOT RUN, NOT MEASURED. Written without access to Unity; the Unity Editor is the first compile. Every number below is a design value or a calculation from the formulas, never a measurement. See `PHASE8_TESTS.md` for what still has to be verified.

Philosophy (permanent): enemy statistics are FIXED per arena and never scale to the player. Players start weak, grind, become strong, move to harder arenas and may return to old ones. No prestige, no reset. No auto-loot, no auto-fire, no silent loot destruction.

## 1. Architecture (`Assets/Game/Scripts/World`)
| File | Role |
|---|---|
| `WorldData.cs` | Data: species, classifications, requirements, arenas, dimensions, `WorldCatalog` (8 dimensions, 8 Grasslands arenas; add data to extend). |
| `BossData.cs` | Boss definitions (phases, moves, rewards), `BossCatalog` (8 bosses). |
| `ArenaRules.cs` | Pure rules: upgrade table/costs/effects, capacity, respawn, special-spawn probabilities, species picking, mastery curve. `WorldTuning` holds tunables. |
| `WorldState.cs` / `WorldStats.cs` | `WorldRuntime`: unlocks, requirement evaluation, upgrades, selected population, mastery, boss progress, rolling statistics, save export/import. |
| `ArenaDirector.cs` | One runtime director: population budget, replacement spawns, special rolls, rewards, travel, boss start/abandon, auras, stats feed. |
| `ArenaEnemy.cs`, `BossController.cs`, `CombatFx.cs` | Enemy behaviours and attacks, boss state machine, pooled projectiles/telegraphs. |
| `NavGrid.cs` | 2 m flow-field navigation and spatial grid. |
| `ArenaEnvironmentBuilder.cs`, `ThemedLayout.cs`, `Phase8Registry.cs` | Runtime arena environments from the existing Environment kit (no scene loading). |
| `Dev/WorldSelfTest.cs`, `WorldDevTools.cs`, `WorldSimulator.cs` | Self-test, Ctrl+F4 panel, balancing report. |
| `UI/WorldPagesView*.cs` | Dimensions, Arenas and Bosses pages. |

Dimension architecture: data-driven `DimensionData` (Grasslands playable; Wasteland, Forgotten Sands, Frozen Realm, Inferno, Cyberworld, Void, Celestial Realm are locked presentation only, no gameplay). Arenas are built at runtime inside the single Arena scene: Greenfields uses the baked environment, other arenas generate a themed layout (Greenfields generator without the 8 hand-authored sites plus themed clusters, validated for open space). Arena size is configurable per arena (`halfSize`).

## 2. Arenas (fixed stats, never auto-scaled)
| # | Arena | Size | Rec. lv | HP | Dmg/hit | Money/kill | XP/kill | Item lv | Pop start/max | Respawn | Unlock cost |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Greenfields | 150 m | 1 | 30 | 5 | 10 | 5 | 1-8 | 10/100 | 2.0 s | free |
| 2 | Overgrown Fields | 156 m | 6 | 300 | 12 | 25 | 12 | 8-20 | 15/125 | 2.0 s | 1,500 |
| 3 | Forgotten Ruins | 164 m | 16 | 1,000 | 30 | 65 | 32 | 18-32 | 20/150 | 2.0 s | 20,000 |
| 4 | Wildwood | 172 m | 26 | 3,500 | 75 | 175 | 88 | 28-44 | 25/175 | 2.0 s | 250,000 |
| 5 | Ancient Grove | 180 m | 38 | 12,000 | 180 | 500 | 250 | 40-58 | 30/200 | 2.0 s | 1.5M |
| 6 | Corrupted Forest | 190 m | 52 | 45,000 | 450 | 1,500 | 750 | 52-72 | 35/250 | 2.0 s | 15M |
| 7 | Guardian's Domain | 200 m | 68 | 150,000 | 1,200 | 5,000 | 2,500 | 66-88 | 40/300 | 2.0 s | 150M |
| 8 | Heart of Grasslands | 210 m | 85 | 500,000 | 3,000 | 15,000 | 7,500 | 80-100 | 50/350 | 2.0 s | 1.5B |

Deviation (documented): the spec's baseline said 100 x 100 m; the approved Greenfields arena is 150 m and is kept. Greenfields keeps its existing 30 HP / 5 dmg / 10 money / 5 XP / 5% drop balance instead of the 100 / 5 / 10 anchor. XP per kill = 0.5 x money. Recommended strength is advisory only (DPS = enemy HP / 2.5, effective health = damage x 30).

Unlock requirements (all must hold; shown with progress on the Arenas page): Overgrown: level 5, 200 Greenfields kills. Ruins: level 15, 400 Overgrown kills, Swarmer King defeated. Wildwood: level 25, 600 Ruins kills, Combat skill 10. Grove: level 38, Wildwood Behemoth defeated, Wildwood mastery 10. Corrupted: level 52, 800 Grove kills, Boss Hunting 5. Guardian's Domain: level 68, Corrupted Guardian defeated, Corrupted mastery 15, Arena Mastery skill 10. Heart: level 85, Grand Colossus defeated, Guardian's mastery 20.

Travel: any unlocked arena from the Arenas page. Uncollected loot is stashed per arena in memory (cap 150, restored on return, lost on quit) with a confirmation. Enemies, projectiles and telegraphs are cleared; no rewards for despawned enemies. Environments other than Greenfields need the registry (see Setup); without it they are floor-only.

## 3. Species and classifications
Species multipliers (HP / damage / money / XP / speed): Swarmer 1/1/1/1/3.0; Skitter 0.45/0.6/0.8/0.8/6.2 (zigzag); Spitter 0.7/0.9/1.3/1.3/2.6 (ranged, windup 0.55 s, max 30% of population); Brute 3.5/2.4/3/3/1.9 (melee slam, windup 0.75 s); Elder 2/0.5/3/3/2.0 (aura radius 9: +20% damage, +15% speed, non-stacking, max 8%); Colossus 12/4/9/9/1.5 (stomp radius 6, windup 1.1 s, max 6%). Per-arena species weights are in `WorldData.cs`.

Classifications (HP / damage / money / XP / loot / mastery / scale): Normal 1 each; Elite x5 / x1.5 / x4 / x4 / x3 / x5 / 1.25; Rare x15 / x2 / x12 / x12 / x8 / x20 / 1.4; Miniboss x50 / x3 / x40 / x40 / x20 / x100 / 1.7 (own budget). Normal, Elite and Rare share the population budget.

Special spawns roll ONLY for replacement spawns created by a death, never on the initial fill, arena entry or population increases (anti-reroll). Elite base 4% (cap 15%), rare base 0.5% (cap 2%, max 2 alive, 45 s cooldown), elites capped at about 20% of the population, miniboss 0.4% per eligible spawn (max 1 alive, 240 s cooldown). Specials are removed without rewards when travelling; cooldowns are session-only.

## 4. Population, respawn and upgrades
Capacity = start + 5 x Population ranks, capped by the arena maximum and the technical safety limit (default 400, UNVERIFIED). The player selects 1..capacity. Lowering the target banks pending respawns (raising it again cannot skip an owed delay); living enemies are not despawned for reward. Spawns are gradual (at most 4 per frame). The spawn presentation (V6-V8) is reused; spawn positions use the existing off-camera logic.

Upgrades per arena (cost = money per kill x 25 x factor, geometric so the last rank costs `last` x the first): Population (factor 1, last x1000, +5 enemies/rank), Respawn Speed (1.2, x400, 20 ranks, -3% delay, floor 0.25 s), Elite Frequency (2, x150, 10 ranks, x(1+0.15r)), Rare Frequency (3, x150, 10, x(1+0.12r)), Reward (2, x600, 25, +4% money), Loot (2, x600, 20, +5% drop chance), Experience (1.5, x600, 25, +4% XP). At the 400 limit arenas 7-8 have fewer Population ranks than their maximum would allow.

## 5. Mastery and skills
Arena Mastery caps at level 120, XP per level 50 x 1.06^(L-1) (about 855k normal-kill equivalents in total); +0.2% money/XP/loot per level plus a milestone every 10 levels (+2%, rotating money/XP/loot). Mastery XP also feeds the Arena Mastery skill 1:1. Newly active skills: **Boss Hunting** (+0.4% damage vs bosses/minibosses per level plus milestone bonuses; XP only from completed boss encounters and minibosses) and **Arena Mastery** (+0.2% combat money per level). There are now 14 active and 16 future skills.

## 6. Bosses
One per arena, entered from the Bosses page (arena unlocked and 25 kills there). The encounter silently removes normal enemies and pauses spawning; player death or abandoning resets it with no rewards; refill resumes 4 s after a win. HP = arena enemy HP x [120, 200, 260, 320, 380, 440, 520, 900]; damage x [2.0, 1.6, 2.2, 2.4, 1.8, 2.5, 3.0, 3.5]. Bosses: Swarmer King, Broodmother, Ruin Sentinel, Wildwood Behemoth, Ancient Elder, Corrupted Guardian, Grand Colossus, Heart of the Wild. 2-4 phases; moves: Slam, Fan, Charge, Summon, Nova, Shockwaves; phase changes give a 1.5 s shield (x0.15 damage taken); heavy moves leave a 2.5 s vulnerability window (x1.5). Summons give no rewards and are capped. Rewards: first clear money x800 / XP x800 (Heart x2500) with 3 guaranteed drops (Heart 5) and extra rarity; repeats money x120 / XP x120 with 1 drop; mastery XP 1000 first / 200 repeat. Defeating Heart of the Wild marks Grasslands complete (Wasteland unlock prepared, not playable).

## 7. Navigation and performance architecture
`NavGrid`: 2 m cells, 8-neighbour BFS flow field from the player cell recomputed at most 5 times per second, no corner cutting, line-of-sight test; built one frame after travel by probing colliders. `SpatialGrid`: zero-allocation separation staggered every third frame. One director `Update` drives all enemies (no per-enemy Update). Projectiles (150) and telegraphs (64) are pooled; when a pool is full new ones are dropped. Limitations: enemies are Instantiate/Destroy, not pooled; the 2 m grid is coarse; the technical limit 400 is a guess; benchmark populations 500 and 1,000 are experimental and NOT supported.

## 8. Save format (version 5)
`SaveData.world` (`SavedWorld`): current arena, unlocked arenas, per-arena statistics/mastery/upgrades/selected population, boss progress. v4 -> v5 migration adds Greenfields unlocked, current arena `greenfields` and empty bosses; a `.premigration-v4` backup is written. Import repairs invalid values, keeps unknown ids and falls back to Greenfields. Session-only: loot stash, cooldowns, special-spawn state. Dev actions block saving.

## 9. Balancing report
Dev panel (Ctrl+F4 -> Reports) writes `Phase8_BalancingReport.txt` to `persistentDataPath/ProgressionReports/` using `WorldSimulator`: time to kill, hits to die, money/s, upgrade payback, population growth, boss fight length and equipment scaling for early/mid/late builds, with FLAG lines. It is an ESTIMATE from the Phase 7 reference weapons and stated assumptions (accuracy 80%, travel 1.5 s, boss uptime 60%), not measured play. No results have been generated yet.

## 10. Unity setup
1. Let Unity compile; fix and paste any errors.
2. Menu **Infinity Forge > Phase 8 > Create or Update World Registry** once: creates `Assets/Game/Resources/Phase8Registry.asset` and the materials `Materials/Phase8/Phase8_Telegraph.mat` and `Phase8_Projectile.mat`. Re-run after adding kit prefabs. No Blender work is needed.
3. Open the Arena scene and play. Without the registry arenas are floor-only and the base enemy model is used.

## 11. Known limitations
Floor tint may not show with the IF stylized shader. The loot stash is lost on quit. No dedicated HUD boss bar (boss health shows on the world bar plus notifications). Minimap shows elite/rare/miniboss/boss markers; no landmark or loot-rarity markers were added. Non-Grasslands dimensions are presentation only. Audio is synthesised (`ProceduralAudio`): EnemyShoot, EnemySlam, BossRoar, BossPhase, WorldUnlock; reduced motion/flash preferences are respected for the buff pulse and aura ring.
