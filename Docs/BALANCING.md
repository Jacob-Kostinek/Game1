# Balancing

> Placeholder. No balancing values are final or implemented yet.

## Rules
- All balancing values are data-driven and live in ScriptableObjects or config, never in code.
- Three profiles: Development, Playtesting, Production.

## Data to centralize
Enemy stats, money rewards, XP requirements, loot probabilities, weapon stats, arena unlock costs, facility upgrade costs, robot production rates, skill progression, research requirements, offline production.

## Preliminary economy targets (set by the game director, 2026-12-26)
The production economy must be significantly grindier than development. Numbers are preliminary; revisit as systems are added.
- Grunt kill reward: 10 money (EnemyConfig.moneyReward).
- First minor upgrade: about 250 money. Significant weapon upgrades: 1,000+ money.
- Repeatable upgrades: cost grows by about 25% per level (multiplier 1.25), configurable.
- Rewards, upgrade costs and cost scaling live in settings assets, never in code.
- Development/testing: cheaper upgrades and developer tools (e.g. F2 adds money) so testing does not require grinding.

## Character training (Task 2.6, preliminary, revised 2026-12-26)
Supersedes the earlier 250 / 1,000 placeholder, which now belongs to future per-weapon upgrades.
- Damage Training: base cost 2,500, +5% damage per level.
- Rapid Fire: base cost 5,000, +5% fire rate per level.
- Cost growth 1.25x per level (2,500; 3,125; 3,906; ...), rounded to whole money. Bonuses add within an upgrade; the stat multiplier is 1 + total bonus.
- Grunt reward stays 10 money (about 250 kills for the first Damage Training level).
- Per-weapon upgrades (later): cheaper (basic damage upgrades from about 250), cost scales with item level, rarity and upgrade level.
- Testing: use the F2 dev hotkey (adds 1,000 money) until balancing profiles exist.

## Character XP curve (Task 3.1, preliminary)
- XP from level L to L+1 = 100 * 1.12^(L-1), max level 100 (LevelCurveConfig).
- Grunt gives 5 XP (about 20 kills for level 2). Production values will be far grindier; revisit with the economy simulation tools.

## Open questions / targets
- Time to first robot unlock for testing: a few minutes (Development profile). Production target: roughly 1–3 hours.
- Skill XP totals for maxing all skills need to be decided (see DECISIONS.md).
- Inflation control: limit how multipliers stack.

## Future
Economy simulation tools to estimate progression time and find imbalances.

## Weapon rarity and item level (Task 4.1, preliminary)
Rolled stat = definition base x item level multiplier x rarity roll multiplier. Everything is in `WeaponGenerationConfig`.

| Rarity | Drop weight (%) | Roll multiplier range |
|---|---:|---|
| Common | 60 | 0.80 - 1.00 |
| Uncommon | 25 | 0.90 - 1.15 |
| Rare | 10 | 1.00 - 1.30 |
| Epic | 4 | 1.15 - 1.50 |
| Legendary | 0.9 | 1.30 - 1.75 |
| Mythic | 0.099 | 1.50 - 2.10 |
| Divine | 0.001 | 1.75 - 2.60 |

- Item level: damage x1.10 per level above 1; fire rate x1.01 per level. Fire rate roll strength 0.25 (fire rate varies a quarter as much as damage).
- Rule: a Common at item level 10 (damage x2.36, worst roll 0.80 = x1.89) beats a Legendary at item level 1 (best roll x1.75). Keep it that way when tuning.
- Rule: a good roll of one rarity can beat a bad roll of the next (ranges overlap).
- Starter weapon values to try: Pistol 10 dmg / 4 per s, SMG 5 / 10, Assault Rifle 14 / 6. Pistol is the only weapon the player starts with.
- Drop weights apply when an equipment drop happens; actual drop chance per kill comes in Task 4.2 and later arena loot tables. Required progression must not depend on very rare drops (design doc: consider deterministic fragments/crafting).

## Drops (Task 4.2, preliminary)
- Grunt: 5% weapon drop chance per kill (about 1 per 20 kills), item level 1, equal weights for Pistol / SMG / Assault Rifle, rarity from the weapon generation weights.
- Inventory capacity 50. Uncollected pickups expire after 600 s (configurable, 0 = never).
- Production drop rates will be lower and arena specific. Use the F7 dev key to test.

## Weapon sell values (Task 4.4, preliminary, director-approved)
| Rarity | Base sell value (item level 1) |
|---|---:|
| Common | 10 |
| Uncommon | 30 |
| Rare | 100 |
| Epic | 500 |
| Legendary | 5,000 |
| Mythic | 50,000 |
| Divine | 1,000,000 |

- Item level multiplier: x1.15 per level above 1 (configurable). Weapon damage grows x1.10 per level, so value outpaces power on purpose; rebalance later.
- Sales of Epic and above need a confirmation click (configurable).
- Rebalance from real drop rates, combat speed and income. Roll quality and upgrades may influence value later.

## Shooting range production (Task 6.1, preliminary, director-approved values)
Targets (all configurable in the Target Catalog asset):
| Target | Health | Reward | Respawn | Unlock |
|---|---:|---:|---:|---:|
| Paper | 50 | 2 | 2 s | free |
| Wooden | 250 | 15 | 3 s | 10,000 |
| Steel | 1,000 | 100 | 5 s | 50,000 |

Model (one robot, one target; expected values):
- hits = ceil(target health / damage per shot); overkill = hits x damage - health (wasted).
- shots fired = hits / accuracy; time to kill = shots fired / fire rate; cycle = time to kill + respawn.
- money per second = reward / cycle. Online and offline production use this same number.
- Robots use the weapon's BASE stats. Permanent character training does not apply to robots.

Findings with the preliminary values (60% accuracy, average rolls, money per hour per robot, from an independent reference model):
- Level 1 weapons: Paper 1.6k to 2.3k/h, Wooden 3.7k to 6.3k/h, Steel 7.0k to 13.2k/h. The 25,000 unlock repays in roughly 15 hours with Paper only (about 1.6k/h); Steel (another 50,000) earns 7k to 13k/h at item level 1.
- Steel is the best target for EVERY weapon (Pistol, SMG and Assault Rifle at item levels 1 to 100). Reason: reward per health rises with tier (0.04, 0.06, 0.10 money per hp) and so does reward per respawn second (1, 5, 20), so no weapon prefers a lower tier. Whole shots and overkill reduce income by a few percent to 50% for one-shot kills, but never change the order.
- Income per lane saturates at about reward / respawn (1, 5 and 20 money per second, 3.6k, 18k and 72k per hour) once a weapon kills a target in one shot (around item level 50 for an average Common weapon on Steel). After that only reward, respawn and lane/robot upgrades, or new target tiers, increase income.
- The director wants higher tiers NOT to be better for every weapon. See the options in the Task 6.1 report (retune rewards, or add a per-target hook such as armor later). No values were changed in 6.1.
- Crossover rule for retuning: target A beats target B above an effective DPS of D* = (R_b H_a - R_a H_b) / (R_a S_b - R_b S_a) (R reward, H health, S respawn seconds, effective DPS = damage x fire rate x accuracy, ignoring whole-shot effects). A crossover only exists when the lower tier has the higher reward per health and the higher tier has the higher reward per respawn second.
- Use F8 (equipped weapon) and Shift+F8 (benchmark) to see real numbers.

## Shooting range facility and armor (Task 6.2, preliminary, director-approved)
- Unlock level 10 / 25,000. Extra lane 50,000, extra robot 25,000, each x1.5 per additional purchase, independent scaling. Lane costs: 50,000, 75,000, 112,500, 168,750, 253,125, 379,688, 569,531, 854,297, 1,281,445. Robot costs: 25,000, 37,500, 56,250, 84,375, 126,563, 189,844, 284,766, 427,148, 640,723. Initial maximum 10 lanes / 10 robots. Basic Training Bot accuracy 60%.
- Armor: Paper 0, Wooden 5, Steel 20. Without armor Steel was best for every weapon. With armor (60% accuracy): 6.5 dmg x 10/s -> Paper 0.600, Wooden 0.486, Steel 0.583 money/s (Paper best); 20 dmg x 4/s -> 0.615 / 1.488 / 0.237 (Wooden best); 100 dmg x 4/s -> 0.828 / 3.529 / 9.600 (Steel best).
- Honest finding: armor varies the best target mainly for early weapons (item levels ~1-20). Damage grows x1.10 per item level, so Steel dominates again later, Paper is almost never best, and the minimum-1 damage rule can make Steel poor for weak weapons. To be rebalanced later (director aware).

## Passive income (Task 6.4, preliminary)
- Income per robot = expected money per second from the production calculator (see Task 6.1/6.2). 60% robot accuracy. Whole money is paid about every second. Payout interval (1 s) and the per-gap cap (60 s) are code constants for now.
- Early reference (10 damage, 4 shots/s, 60% accuracy): Paper +0.49/s, Wooden +0.63/s per robot.

## Offline production (Task 6.5, preliminary, director-approved)
- Cap 12 h (default), efficiency 100%, same rate as online. Example (10 damage, 4 shots/s, 60% accuracy, Paper, one robot): +0.49/s -> about 21,000 money for a full 12 h. Future capacity steps: 24 h, 48 h, 72 h, 7 d, 14 d, 30 d (permanent upgrades, not built).

## Shooting Range page (Task 6.6)
- No new balance values. The page only displays projections from the existing calculator (robot accuracy 60%, target armor).

## Facility upgrades (Task 6.7B, approved values, implemented)
| Upgrade | Base cost | Effect per level | Cost scaling | Initial max level |
|---|---|---|---|---|
| Target Rewards | 15,000 | +5% base reward | x1.25 | 50 |
| Faster Respawn | 10,000 | -2% base respawn time | x1.25 | 25 |
| Robot Accuracy | 5,000 | +1 percentage point (60% start, 95% cap) | x1.25 | 35 |
| Robot Fire Rate | 7,500 | +5% base fire rate | x1.25 | 50 |
| Lane Capacity | 100,000 | +5 maximum lanes | x1.5 | 8 |
| Robot Capacity | 75,000 | +5 maximum robots | x1.5 | 8 |
Additive bonuses. Preliminary, to be tuned after playtesting. No facility-wide weapon damage upgrade.
Safety limits (config): robot accuracy cap 95%; respawn time never below 10% of base. Accuracy +1 point per level from 60% reaches the cap exactly at level 35. At max levels: rewards x3.5, respawn x0.5, fire rate x3.5, +40 lanes, +40 robots (on top of 10 / 10).

---
## Phase 7 - Character progression balance (CALCULATED, not measured)
Full formulas: `PHASE7_PROGRESSION.md`. All numbers live in `ProgressionBalance` (optionally overridden by `Resources/ProgressionConfig`), so every value below can be tuned without code changes.

**Attribute scaling (per point):** Power +1.5% damage, Vitality +5 HP, Defense +2 rating, Agility +0.5% move speed, Dexterity +0.75% attack speed, Precision +0.25 pp crit, Ferocity +1.5 pp crit damage, Luck +1% rarity bonus, Fortune +2% combat money, Intelligence +1% character XP, Engineering +1.5% production, Recovery +0.1 HP/s.

**Total at level 120:** 595 attribute points, 119 talent points. All in Power = +892% damage (x9.9). All in Dexterity = +446% attack speed before the soft cap (the soft cap turns x5.46 into about x3.3). All in Precision = 5% + 148.75% -> capped at 100% crit chance after about 380 points.

**Stacking:** attributes, training, skills, skill milestones and talents are separate pools that MULTIPLY with each other; bonuses inside one pool add. Major talents are each a separate multiplier layer. Any build that stacks all pools can therefore be far above the sum of its parts; this is intentional ("become extremely powerful") and is what Phase 8 arena tables must be sized against.

**XP curve:** anchors L10 1,500 ... L120 500M (see PHASE7_PROGRESSION). XP per level is monotonic (about 60 at level 1, 424 at level 10).

**Skill curves:** `baseXp x 1.075^(L-1)`; cumulative for a 100-base skill (calculated) L20 3.9k, L50 45k, L100 1.7M, L120 7.3M. Per level the main bonus is +0.5% (Agility +0.3%, Recovery +0.01 HP/s); milestones add 5% steps (x2 at 50 and 100, x3 at 120). A skill at 120 gives about +59.5% from levels and +85% from milestones before talents.

**Crit / Defense / Rarity:** base crit 5% x1.5; reduction D/(D+100) capped 80%; rarity formula and probability tables in PHASE7_PROGRESSION section 8 (extreme example: 1000 bonus still leaves Common at 14% and Divine at 0.168%).

**Respec:** 250 x L^2 (attributes), 500 x L^2 (talents), free up to level 5, does not grow per respec.

**Training effectiveness at high level (evaluation):** training is +5% per level in its own pool. It multiplies with attributes and talents, so a character with 40 Damage Training levels has x3 damage from training alone, which is large compared with the early game. Its relative value shrinks only if its max level stays small while the other pools grow into the hundreds of percent. Not measured: review in play, and consider raising the per-level value or the level cap instead of changing existing saves.

**Aspirational pacing (0 - 1,000+ hours; a design target, NOT measured):**
| Hours | Expected state |
|---|---|
| 0-2 | Levels 1-15, first weapons, first Shooting Range robots, first attribute choices |
| 2-10 | Levels 15-30, first talents and skill milestones, arenas 1-2 |
| 10-40 | Levels 30-50, build identity, arena 3-4, Automation talents |
| 40-120 | Levels 50-75, major talents, arena 5-6, many skills 40-70 |
| 120-300 | Levels 75-95, arena 7, strong specialisation |
| 300-600 | Levels 95-110, arena 8 pushes, skills 80-100 |
| 600-1000+ | Level 120 approach, skill milestones 100-120, perfecting builds, farming old arenas for specific upgrades |

**Phase 8 arena philosophy (not implemented):** normal-arena enemies have fixed, arena-specific stats. Illustrative (arena: health / damage per hit / money per kill): 1: 100 / 5 / 10 ... 8: 500,000 / 3,000 / 15,000. `ProgressionSimulator.ArenaReport()` interpolates arenas 2-7 as an example only.

**Tool:** Ctrl+F3 -> Reports writes the balancing report (levels 1/10/25/50/75/100/120 for the builds Balanced, Max damage, Crit, Attack speed, Survival, Movement, Money, Automation, Loot) with FLAG lines for broken or insignificant combinations. Its weapon, training and skill-level inputs are ASSUMPTIONS listed at the top of the report.

**Open balance concerns:** see PHASE7_PROGRESSION section 14.

---
## Phase 8 balancing
Arena anchors (HP/damage/money) are in PHASE8_WORLD.md section 2. Upgrade costs, special-spawn rates and boss multipliers are design values; `WorldSimulator` (Ctrl+F4 -> Reports) calculates time to kill, income, upgrade payback and boss fight length and flags outliers. NOT measured, no report generated yet. Mastery needs about 855k normal-kill equivalents for level 120 (calculated).

## Phase 10 provisional balance
All values are provisional and unverified; see `PHASE10_EXTENDED.md` sections 2, 3, 7, 8 for formulas and the tunable constants. Worked example (calculated estimate only): Legendary chestplate, ilvl 60, +10: Flat line 100 -> 2962.5; Additive line 0.02 -> +23.8%.

## Phase 11 arena numbers (PROVISIONAL, NOT PLAYTESTED)
Enemy health ratio per arena = max(1.3, 1.1^(item level step) x 1.07); damage, money and XP use exponents 0.8 / 0.92 / 0.92; unlock cost = money per kill x 100,000. Tables: `PHASE11_WORLD_EXPANSION.md` section 5 and the in-game report. Design target hours per dimension are targets, not measurements. Rarity probabilities unchanged.

## Phase 11 progression model and the 270 item-level cap (block 3)

**Problem found by reading the formulas.** Weapon damage grows x1.10 per item level (item level 270 is about 1.3e11 times item level 1) and enemy health in the 63 new arenas tracks that. Armour health and defence grew only +5 % per item level, linearly (x14.5 at item level 270). Enemy damage at the old exponent 0.8 reached 53 billion per hit in the last arena. No combination of armour, attributes and talents can survive that, so survivability and offence were not coherent. Damage reduction is also capped at 80 %, so defence cannot close the gap (it saturates near 400 defence); only health can.

**Changes (all values in code constants, tunable):**
| Setting | Before | After | Where |
|---|---|---|---|
| Flat gear stats (health, defence) per item level | +5 % linear at every level | unchanged up to item level 100; x1.045 per item level above 100 | `GearConfig.FlatGeometricFrom/Growth`, `GearMath.Level` |
| Percentage-style gear lines | sqrt-damped linear | unchanged (now explicitly `GearMath.LinearLevel`) | `GearMath.Value` |
| Enemy damage exponent in new arenas | 0.8 (then 0.25 in block 2) | 0.30 | `WorldExpansion.DamageExponent` |

Existing items (item level at most 100 before this phase) are not changed at all: their values are identical, so saves and current progression are preserved. Only new items above item level 100 benefit.

**Before / after examples (celestial_realm_12, item level 270):**
* Enemy damage per hit: 53.3 billion (exponent 0.8) -> 553 thousand (0.25) -> 1.57 million (0.30).
* Chestplate health, Epic, mid roll, no enhancement: 70 x 14.5 x 3.4 = 3.4 thousand (linear) -> 70 x 5.95 x 1.045^170 x 3.4 = about 2.5 million (geometric).
* Hits survived with a complete same-rarity armour set (armour health only, all 80 % damage reduction, no attributes, talents or percentage bonuses): Rare 11, Epic 17, Mythic 37 at the last arena; at the first new arena (wasteland_1, item level 103) Rare 3, Epic 5, Mythic 11. A new arena therefore feels dangerous on arrival with gear from the previous dimension, becomes comfortable with gear from its own drops, and an Epic set at the last arena is about as dangerous as an Epic set was at the first. These numbers come from a Python check of the formulas, not from play.

**Intended feel.** The numbers say: arrive underpowered (3 to 5 hits), farm better gear and enhancement in the same or earlier arenas, become safe (10+ hits) and eventually overpower older arenas. Difficulty is meant to come increasingly from composition, population, attack patterns and bosses rather than from health pools; see the boss mechanics in `PHASE11_WORLD_EXPANSION.md`.

**Simulator.** `ProgressionModel` (World/Dev) runs five strategies (Balanced, Combat, Economy, Automation, Survival) for 1,000 hours with seeded luck, reporting level, arena, weapon and armour item level and rarity, enhancement, DPS, effective health and income at 15 min, 30 min, 1, 5, 10, 25, 50, 100, 250, 500, 750 and 1,000 h, plus automatic findings (level cap reached, all arenas unlocked, no survivable arena, stagnation, overflow). It is appended to the existing balancing report (Dev menu / `WorldSimulator.WriteReports`). It is NOT run yet: results must be produced in the Editor and read critically. Assumptions are listed at the top of its report and in its source.

**Known gaps in the model.** Crafting, salvaging, mining and manufacturing are not simulated item by item (passive income is a fraction of active income); pets are a flat damage ramp; arena prerequisites other than level and unlock cost are ignored; offline progress is not modelled (it is capped by existing offline rules). Treat all outputs as estimates.
