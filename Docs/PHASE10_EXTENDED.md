# Phase 10 — Extended Progression, Equipment, Pets, Collections, Achievements and Endgame

**Status: IMPLEMENTED, NOT COMPILED, NOT RUN.** Nothing in Phase 10 has been compiled in Unity or executed. Every number below is either a design constant read from the code,
a *calculated estimate* (arithmetic on those constants), or *provisional balance*. Nothing is a measured or verified result. `PERFORMANCE_BASELINE.md` remains NOT MEASURED.

Code: `Assets/Game/Scripts/Phase10/` (namespace `InfinityForge.Extended`), UI: `Assets/Game/Scripts/UI/IndustryPagesView.{ExtCommon,Equipment,Pets,Meta,Shop,Statistics}.cs`.

## 1. Architecture overview

| Piece | File | Role |
|---|---|---|
| `GearData.cs` | slots, types, catalog, math, generator | Pure data and formulas. `GearConfig` holds every tunable constant. |
| `GearStore` | `GearStore.cs` | Inventory list + 10-slot equipped array; `IBonusProvider`. Shares capacity with `WeaponInventory`. |
| `GearService` | `GearService.cs` | Equip, unequip, lock, sell, salvage, enhance, secondary weapon, pet activation, deterministic pet crafting. The UI only calls this. |
| `PetState` | `Pets.cs` | Pet storage, essence, activation, enhancement, evolution, XP. `IBonusProvider`. |
| `MasteryState`, `CollectionState`, `AchievementState`, `TitleState` | `Meta.cs` | Bestiary mastery, collections, achievements, titles. |
| `ConsumableState`, `ShopState`, `ChallengeRuntime`, `EndgameState` | `Systems.cs` | Consumables, shop, challenges, endgame milestones. |
| `ExtendedRuntime` | `ExtendedRuntime.cs` | Hub: lazy stores, counters (lifetime and session), `Metric(key)`, provider registration, kill hooks. |
| `ExtendedBinder` / `PetFollower` / `ExtendedHud` | `ExtendedPlay.cs` | Scene glue: weapon switch key, timers, pet abilities and models, HUD indicator and challenge tracker. |
| `ExtendedSave` | `ExtendedSave.cs` | Save section `extended` (save version 7). |

All stores are lazily created static properties (no static field initialisers that `AutoStaticsCleanup` could reset). Every new static catalog class is `[NoAutoStaticsCleanup]`.

## 2. Equipment (sections 2–8)

* **Ten slots:** Primary Weapon, Secondary Weapon, Helmet, Chestplate, Gloves, Leggings, Boots, Amulet, Ring 1, Ring 2 (`GearSlot`). Weapons stay `WeaponInstance` objects in `WeaponInventory` (ids, rarity, level, enhancement, rolls untouched). Armour and accessories are `GearInstance` objects in `GearStore`. A given item lives in exactly one place (inventory list, one equipped slot, or a robot).
* **Capacity:** `WeaponInventory.IsFull` counts gear through `ExtraCountSource`, so weapons and gear share one capacity (base 50, +5 per shop expansion, max 30 expansions = 200 slots). Materials have no limit.
* **Secondary weapon:** `EquipmentSlots.SecondaryWeapon`, `SecondaryActive`, `ActiveWeapon`. Switch key default **Q**, configurable on the Equipment > Weapons tab (cycles through keys that nothing else uses; reserved keys are rejected). HUD shows the active weapon. Only `ActiveWeapon` feeds weapon stats. Switching goes through the same fire-rate limiter in `WeaponController`, so it cannot skip a cooldown. Both equipped weapons are protected from selling, salvaging and robot assignment (`IsEquipped`).
* **Armour:** 5 pieces × standard types plus 6 sets of 5 pieces. 7 rarities, item level, rolled extra lines, enhancement (cap 15, +5 % per rank), sell, salvage, lock.
* **Accessories:** 6 amulets and 8 rings, each with a fixed trade-off line. Two independent ring instances.
* **Sets:** Explorer, Vanguard, Berserker, Industrial Engineer, Treasure Hunter, Crystal Guardian. Bonuses at 2/3/5 pieces, all applied through the stat engine (`BonusSource.SetBonus`). The Equipment > Sets tab shows name, count, each bonus (active or not) and the next requirement.
* **Item value formula** (`GearMath.Value`): `baseValue × levelFactor × rarityFactor × rollFactor × enhanceFactor`
  * Flat lines: level factor `1 + 0.05 × (ilvl − 1)`, rarity factor `{1, 1.5, 2.3, 3.4, 5, 7.5, 11}[rarity]`.
  * Additive / Points lines (percent-style): level factor `1 + 0.5 × (levelFactor_flat − 1)`, rarity factor `1 + 0.55 × (rarityFlat − 1)`. These grow more slowly so percentages cannot run away.
  * Roll factor `0.8 + 0.4 × quality`; enhance factor `1 + 0.05 × rank`.
* **Caps:** the sum of Additive lines of one source on one stat is capped (`GearConfig.AdditiveCap`): Armour/Accessory 60 %, Set 50 %, Pet 40 %, Collection/Achievement/Consumable 30 %, Endgame 25 %. Defense, Health Regeneration and Rarity Weighting have base 0, so their bonuses are *Flat* (Additive on a zero base would do nothing).
* **Calculated estimate (not a measurement):** a Legendary chestplate, item level 60, roll quality 0.5, enhancement +10, with a Flat base line of 100: `100 × 3.95 × 5.0 × 1.0 × 1.5 = 2962.5`. An Additive base line of 0.02 on the same piece: `0.02 × 2.475 × 3.2 × 1.0 × 1.5 = 0.2376` (+23.8 %, before the 60 % per-source cap).
* **Loot:** `GearLoot` diverts an *already successful* weapon drop into gear using configurable category weights (weapon 55 / armour 33 / accessory 12). Total drop rate is therefore unchanged; rarity, ilvl and rolls are separate rolls. Deterministic alternatives: Shop (fixed-rarity Common pieces), crafting pets with materials, salvage yields.
* **Equipment page:** Overview (slots, character figure, bonuses, active sets), Armour and accessories (virtualized list, filters by type/rarity/set/locked/search, sort, details with comparison against the equipped piece, equip / equip as Ring 2 / lock / enhance / sell / salvage with disabled-reason tooltips), Sets, Weapons (primary, secondary, swap, switch key).

## 3. Pets (sections 9–14)

* **31 species**: 4 common, 4 uncommon, 4 rare, 4 epic, 4 legendary, boss pets (one per Grasslands boss), reward pets (Trophy Hound, Collector Cat, Challenge Wolf), and the purchasable Shop Pup. Stable string ids, separate storage in `PetState`.
* **Abilities (real effects):** Scavenger (extra money chance 6 % per ability power), Striker (small shots at nearby enemies, damage = 4 % of your DPS per power, total capped at +100 % of your DPS), Collector (picks up drops within 5 m — Auto Collection stays the stronger automation), Fortune (drop-chance bonus).
* **Progression:** level cap 50, +25 per evolution (max 2 evolutions). Potency = `(1 + 0.03 × (level − 1)) × (1 + 0.04 × enhancement) × evolutionPotency[0,1.5,2.1] × (1 + 0.003 × Beast Mastery level)`. XP only for active pets from real kills; Pet Training skill adds 0.5 % pet XP per level.
* **Slots:** 1 / 2 / 3 / 4 at character level 1 / 20 / 50 / 80.
* **Duplicates** convert into Pet Essence (`5 × (1 + rarity²)`). Pets never duplicate kill rewards. Pets are cheap followers (smoothed follow, no pathfinding); the visual toggle on the Pets page hides the models without changing bonuses.
* **Crafting alternative:** every non-reward pet can be crafted with Monster Essence + money once its arena is unlocked (and boss defeated for boss pets).
* **Pets page:** Overview, Collection (undiscovered species inspectable without being marked discovered), Active, Training, Enhancement, Evolution.
* **Skills activated:** Pet Training and Beast Mastery (now 23 active / 7 locked skills; `ProgressionSelfTest` updated).

## 4. Bestiary and mastery (15–17)

17 entries (6 species, elite / rare / mini-boss classes, 8 bosses). Kill counts are derived from the real saved arena statistics and boss completions (nothing fabricated for earlier history). Milestone thresholds: species 10 … 1,000,000 (15 steps), classes 5 … 10,000, bosses 1 … 1,000. Rewards cycle damage / money / material collection / equipment drop chance / pet chance, **against that enemy only**, except the capped (25 %) global material bonus. Normal enemies never scale with the player.

## 5. Collections, achievements, titles (18–24)

* **Collections:** 11 categories (weapons, armour, accessories, sets, pets, materials, enemies, bosses, arenas, titles, challenges). Entries come from definitions × rarity; discovery is permanent; milestones at 25/50/75/100 % each give a category-specific permanent bonus; no placeholder entries (undiscovered names are hidden except the rarity).
* **Achievements:** ~60 chains and ~270 achievements (the self-test requires 200–300). Chain tiers unlock in order, reward paid exactly once (money, materials from tier 3, a small stat bonus: +0.2 % per tier, +0.6 % final, capped). No daily or login achievements. Stable ids (`<chain>_<tier>`) are suitable for future Steam mapping. Evaluation is batched (~1 s, only when something changed).
* **Titles:** cosmetic only; unlocked by achievements, mastery, collections, challenges, endgame, or bought (cosmetic).

## 6. Statistics (25–27)

Tabs: Overview, Combat, Economy, Equipment, Arenas, Skills, Industry, Pets, Challenges, Lifetime, Current Session. Lifetime values come from the saved counters. **Farming efficiency is measured**: the arena director's rolling five-minute window, shown only after 60 s of combat; recorded per-arena rates are labelled as recorded. No graphs from invented samples. The Session tab only lists counters changed since the game started.

## 7. Shop, expansions, consumables (28–31)

* Shop categories: Weapons, Armour, Accessories, Materials, Consumables, Expansions, Pets, Cosmetics. Stable offer ids (`weapon:<id>`, `armor:<type>`, …). Detail panel states what is **fixed** and what is **randomised**. Real money is never involved.
* **Anti-loop pricing:** buy price ≥ 6 × the sale value of the same item (`ShopBuyMultiplier`); shop gear is Common only; basic materials only; the self-test checks the armour offers.
* **Expansion:** +5 slots, cost `2000 × 1.55^owned`, max 30. The page shows current capacity, capacity after the next purchase, count / max, maximum capacity and the cost.
* **Consumables (8 tonics):** temporary bonuses through the stat engine (`BonusSource.Consumable`). Time basis: **gameplay time only** (paused, menus and offline time do not drain them). Re-using an active one refreshes its duration; effects never stack with themselves. Disabled in challenges that forbid them.

## 8. Challenges (32–34)

18 challenges in Survival, Time Trial, Horde, Boss Rush, Damage Trial, Endurance and Restricted Combat, four fixed tiers (Rookie ×1, Veteran ×1.6, Elite ×2.5, Master ×4). Targets are fixed from arena data, never from your stats. Rules: start only in the challenge arena; dying, leaving the arena or time-out fails; loadout locked while running; per-challenge restrictions (pets, consumables, automation, secondary weapon). First clear of a tier pays its full reward once, repeats pay 10 %; records and clear flags are saved, so reloading cannot repeat a first-clear reward. The Challenges page has start / travel / abort / result banner, and a compact HUD tracker (toggle on the page).

## 9. Endgame (35–37)

8 milestones (Fully Geared, Set Master, Beast Tamer, Enemy Scholar, Grand Collector, Industrialist, Veteran Challenger, Grasslands Champion) with permanent small stat bonuses (≤ 3 % each, capped by `BonusSource.Endgame`). The suggestions panel is not a quest log: it lists real conditions (unspent attribute / talent points, empty pet or equipment slots, nearest mastery or collection milestone, next arena to unlock, challenges with an uncleared first tier, a nearly full inventory). Titles can be selected there. There is no prestige, reset or ascension anywhere.

## 10. Stat integration (38)

Providers registered with the existing `StatEngine`: Gear (Armor, Accessory, SetBonus), Pets (Pet), Mastery, Collections, Achievements, Consumables, Endgame, Titles (appended `BonusSource` values SetBonus, Mastery, Endgame, Title). `NotifyBonusesChanged()` invalidates the cache; every provider returns cached/summed lists. Range robots keep their own stats and never receive player combat bonuses. Online and offline simulations use the same stat results.

## 11. Save (43)

`SaveData.CurrentVersion` 6 → **7**. Migration `case 6` creates `extended { version: 1, legacyInit: true }`; `SaveService` already writes a `.premigration-v6` backup first. With `legacyInit`, achievements, endgame and collections initialise **silently** (no retroactive reward payout, nothing invented) from reliable statistics; mastery derives from real kills. Unknown gear, pets, weapons and titles are preserved and written back. The secondary weapon restores with a duplicate-id guard. Idempotent: importing twice yields the same state.

## 12. Dev tools (44)

`Ctrl+F6` (`ExtendedDevTools`, `UNITY_EDITOR || DEBUG`): test states Fresh / Early / Mid / Late / Endgame, large inventory (+250 gear), large pet collection, grant gear / sets / pets / essence / consumables / money, simulate kills (writes to the real arena stats for mastery testing), evaluate achievements twice (second must unlock 0), discover all collections, start / abort challenges, stat-source inspection, migration info, run the Phase 10 self-test. Every changing button calls `GameSaveController.BlockSavingForThisSession`, so test data never reaches a real save.

## 13. Visual assets (40) — what is and is not done

* **Done (procedural, original, no purchase, no download):** the Equipment page character figure (painted shapes coloured by equipped rarity); pet followers (procedural primitive models with per-species colour and shape).
* **NOT done:** armour is **not yet visible on the 3D player model** in the arena, and there are no dedicated Blender models for armour, accessories or pets. The `GearDef.visual` field is reserved for that. This is outstanding work, not a finished feature. See §15 for the Blender plan.
* No external assets were downloaded or bought. `ASSET_LICENSES.md` records this.

## 14. Known limitations

* Gear pickups on the ground are not persisted (they expire after 600 s and are lost on quit); weapons follow the existing drop pickup behaviour.
* Kills made by pet Striker shots do not feed weapon-specific skill XP.
* The material mastery bonus is global (capped 25 %), not per material.
* Armour is not shown on the 3D player (see §13).
* Challenge "best result" mixes seconds and damage depending on the kind.
* Representative balance below is provisional; nothing was playtested.

## 15. Blender plan for visible armour (not implemented)

Extend the V4/V5 Blender pipeline: model five modular armour parts (helmet, chest, gloves, legs, boots) in one shared armature-compatible rest pose with the Chr_Player part sockets used by the pipeline, export as separate meshes sharing materials with a rarity-tint vertex colour channel, and add a `PlayerArmorVisuals` component that enables the part for each occupied slot. Parts must not move weapon sockets, aiming IK, the death animation, the camera fade or projectile collision (visual-only, no colliders).

## 16. Provisional balance and Phase 11

All constants live in `GearConfig`, `PetConfig`, `MasteryState` constants, `ConsumableState.Defs`, `ShopState`, `ChallengeCatalog.Tiers`, `EndgameState.Defs` and `AchievementState.Chain` calls, so Phase 11 can retune without structural change. The 500–1000+ hour target is a design intent only; it has **not** been verified by playtime.
