# Phase 7 - Character Progression and RPG Systems

STATUS: APPROVED QUALITATIVELY by the director (2026-12-29, "Phase 7 looks good"); compiled and visually tested by the director. Itemised tests, save-migration tests and performance numbers were NOT individually reported and stay UNVERIFIED. (Originally: IMPLEMENTED, NOT YET COMPILED OR RUN.) Written without access to Unity, so the Unity Editor is the first compile. Nothing in this document is a measured result. Every number marked "calculated" comes from the formulas below, not from play. See `PHASE7_TESTS.md` for what still has to be verified.

Philosophy (permanent): start weak, grind for meaningful upgrades, become extremely powerful, meet harder arenas, return to older arenas when needed, never reset or invalidate earned progression. The grind comes from earning power, not from making power meaningless. There is no prestige, ascension, rebirth or mandatory reset anywhere.

## 1. Where things live (Assets/Game/Scripts)
| Area | Files |
|---|---|
| Balance numbers | `Progression/ProgressionBalance.cs` (plain class + optional `ProgressionConfig` asset at `Resources/ProgressionConfig`) |
| Character XP curve | `Progression/CharacterXpCurve.cs` (`CharacterXpCurve`, `LegacyLevelCurve` for migration only) |
| Stat engine | `Progression/Stats/` (`StatTypes`, `StatMath`, `StatEngine`, `TrainingProvider`) |
| Attributes | `Progression/AttributeAllocation.cs` |
| Skills | `Progression/Skills/` (`SkillDefinition` = catalog, `SkillState`, `SkillXpSources`) |
| Talents | `Progression/Talents/` (`TalentDefinition` = catalog, `TalentState`) |
| Hub / binding | `Progression/ProgressionRuntime.cs`, `ProgressionBinder.cs` (auto-created) |
| Dev tools | `Progression/Dev/ProgressionDevTools.cs`, `ProgressionSimulator.cs` (`UNITY_EDITOR || DEBUG`) |
| Self-test | `Progression/ProgressionSelfTest.cs` (in the regression suite as "Progression (Phase 7)") |
| UI | `UI/ProgressionPagesView*.cs`, `UI/Navigation/*`, `UI/InventoryPageView.cs`, `UI/USS/Theme.uss` |

## 2. Character levels and XP
- Maximum level 120. Each level gives 5 attribute points and 1 talent point. Level 120 = 595 attribute points and 119 talent points.
- Points are DERIVED from the level: `(min(level, cap) - 1) x perLevel`. Only the allocations are saved. Old characters therefore receive their points retroactively and nothing can be granted twice.
- XP anchors (cumulative, exact): L10 1,500; L20 12,000; L30 50,000; L40 175,000; L50 500,000; L60 1.5M; L70 4M; L80 10M; L90 25M; L100 75M; L110 200M; L120 500M. Between anchors the XP needed per level is a monotonic geometric interpolation (solved by bisection). XP above the cap is kept.
- If the cap is raised later nothing is invalidated: the tail grows 6% per level.

## 3. The 12 attributes (per point)
| Attribute | Effect | Cap / diminishing |
|---|---|---|
| Power | +1.5% weapon damage (additive pool) | none |
| Vitality | +5 maximum health | none |
| Defense | +2 defense rating | reduction = D/(D+100), max 80% |
| Agility | +0.5% movement speed | soft cap (linear to x1.5, then towards x2.5) |
| Dexterity | +0.75% attack speed | soft cap (linear to x2.0, then towards x4.0), hard 60 shots/s |
| Precision | +0.25 percentage points crit chance | 100% |
| Ferocity | +1.5 pp crit damage (+0.015 on the multiplier) | multiplier ceiling 50 (safety only) |
| Luck | +1% rarity weighting bonus B | softened: Beff = B / (1 + B/2) |
| Fortune | +2% combat money | none (finite guard 1e12) |
| Intelligence | +1% character XP | none |
| Engineering | +1.5% automation production | none |
| Recovery | +0.1 health/s | at most 20% of max health per second |

Fortune affects combat money only. Intelligence affects character XP only. Luck changes rarity weighting only, never the drop chance. Allocation UI: pending allocations, +1/+5/+10/Max, confirm/cancel, current -> projected preview with cap warnings.

## 4. Stat calculation order (one engine for everything)
Per stat, per weapon category (pistol 0, SMG 1, assault rifle 2, or -1 for "any"):
1. `base + Flat`
2. `x product over BonusSource pools of (1 + sum of Additive in that pool)` (attributes, training, skills, skill milestones, talents are separate pools, so they multiply with each other, while bonuses inside one pool add)
3. `x product over layers of (1 + sum of Multiplier in that layer)` (every major talent is its own layer)
4. `+ Points` (percentage-point style stats such as crit chance)
5. Caps and soft caps: crit chance 0..100%, crit multiplier 1..50, move speed and attack speed soft caps (`StatMath.Soft`), regeneration <= 20% max health/s, training discount <= 25%, finite guard 1e12. `WeaponController.EffectiveFor` also limits shots/s to 60.

Every provider lists each bonus exactly once and the result is cached per category until a provider changes (`Invalidate`). Combat, the Character page, weapon comparison, previews (`GetWith`), skills and automation all read this one engine, so nothing is applied twice. Training (Damage Training, Rapid Fire) is now a provider of the engine instead of a separate multiplier; its numbers are unchanged.

## 5. Combat formulas
- Critical hits: base 5% chance, x1.5 damage. ONE roll per fired shot (`WeaponController.Fire`); the result travels with the bullet so damage numbers, VFX and audio show a crit exactly when damage was increased. Shooting Range robots never use the player's crit.
- Defense: `reduction = D / (D + 100)`, at most 80%. Examples (calculated): D=50 -> 33.3%; D=100 -> 50%; D=400 -> 80% (cap). Effective health = max health / (1 - reduction).
- Regeneration only runs while the player is alive and the game is not paused. Changing Vitality or respeccing never heals: `Health.SetMax` keeps the current absolute value (clamped to the new maximum).
- Money and XP are not capped. Luck and rarity: see section 8.

## 6. Skills (30 planned, 12 active)
Active: Combat, Slayer, Pistol Mastery, SMG Mastery, Assault Rifle Mastery, Endurance, Defense, Agility, Recovery, Trading, Engineering, Robotics. 18 future skills (Boss Hunting, Shotgun Mastery, Sniper Mastery ...) are visible, locked, give no XP and are saved safely.
- Level cap 120. XP per level = `baseXp x 1.075^(level-1)`. Cumulative XP for a 100-base skill (calculated): L10 1.2k, L20 3.9k, L30 9.5k, L50 45k, L75 280k, L100 1.7M, L120 7.3M.
- Per-level bonuses add to the Skill pool; milestones at 5, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120 (weights 1,1,1,1,1,2,1,1,1,1,2,1,3 x a unit) add to the SkillMilestone pool.
- XP sources (real, authoritative events only):
  - Combat / weapon mastery: damage actually removed from an enemy's health (no overkill, nothing on dead targets).
  - Slayer: kills. Endurance: seconds with enemies engaged within 5 s of combat and the player alive.
  - Defense: damage actually taken after reduction. Agility: real displacement while engaged (walking into walls gives nothing).
  - Recovery: health actually regenerated. Trading: real equipment sales, more for rarer items.
  - Engineering and Robotics: settled production only (productive seconds / robot-seconds). Offline XP comes from the same settled offline seconds.
- Skill bonuses never boost skill XP; only talents (Dedication, Mentor, Scholar ...) do.

## 7. Talents
5 branches (Combat, Survival, Economy, Automation, Discovery) x 10 nodes (Combat has 11) = 51 nodes. Minor nodes cost 1 point per rank. Major nodes (tier 3-4) cost 2 per rank and get their own multiplier layer. Prerequisites are in the same branch and an earlier tier; required character level rises with the tier. Total cost of all ranks exceeds the 119 points, so choices matter. No talent grants auto-fire, auto-loot or auto-target. Branch contents:
- Combat: Sharpened Rounds, Trigger Discipline, Keen Eye, Brutal Impact, Rapid Cycling, Pistol/SMG/Rifle Focus, Focused Fire, Overwhelming Force (major), Perfect Execution (major).
- Survival: Toughness, Hardened Skin, Swift Feet, Second Wind, Iron Will, Fleet Footed, Regeneration Mastery, Bulwark, Juggernaut (major), Unbreakable (major).
- Economy: Bounty Hunter, Haggler, Frugal Training, Scavenger Pay, Merchant, Bulk Discount, Pay Dirt, Master Trader, Golden Touch (major), Tycoon (major).
- Automation: Efficient Systems, Target Analysis, Precision Calibration, Overclock, Bounty Protocols, Automation Mastery, Servo Tuning, Logistics, Factory Floor (major), Machine Dominion (major).
- Discovery: Quick Learner, Dedication, Treasure Sense, Lucky Streak, Mentor, Scavenger Instinct, Fortune's Favor, Scholar, Prospector (major), Omniscient (major).
The Talents page (T) shows the tree per branch with pending ranks as a preview; removing a pending rank is refused if another pending rank depends on it.

## 8. Rarity weighting
Base probabilities with no bonus: Common 60%, Uncommon 25%, Rare 10%, Epic 4%, Legendary 0.9%, Mythic 0.099%, Divine 0.001%.
Formula: `w'_i = w_i x (1 + Beff)^i`, `Beff = B / (1 + B / 2)`, probabilities = w' normalised. i is the rarity rank (Common 0 ... Divine 6). Example results (calculated, percent):

| B | Common | Uncommon | Rare | Epic | Legendary | Mythic | Divine |
|---|---|---|---|---|---|---|---|
| 0 | 60 | 25 | 10 | 4 | 0.9 | 0.099 | 0.001 |
| 0.5 | 46.31 | 27.01 | 15.13 | 8.47 | 2.67 | 0.411 | 0.0058 |
| 1 | 38.41 | 26.67 | 17.78 | 11.86 | 4.45 | 0.815 | 0.0137 |
| 3 | 25.83 | 23.68 | 20.84 | 18.34 | 9.08 | 2.196 | 0.0488 |
| 5.95 (595 Luck) | 20.56 | 21.39 | 21.36 | 21.33 | 11.99 | 3.292 | 0.083 |
| 1000 (extreme) | 13.97 | 17.44 | 20.91 | 25.05 | 16.89 | 5.566 | 0.168 |

Even an absurd Luck value cannot remove Common or turn Divine into a common drop (about 168x the base chance at most), and Luck never increases how often equipment drops.

## 9. Automation integration
The player's combat bonuses (damage, crit, attack speed, mastery) never affect robots. Only automation stats do: Engineering attribute, Engineering/Robotics skills and the Automation talents. `ProductionModifiers` carries one authoritative `ProductionMultiplier`: payout = reward x RewardMultiplier x ProductionMultiplier. When any bonus changes, the facility raises `Changed`, `RangeProduction` first accrues production at the OLD rate and only then switches to the new one, so a bonus is never applied retroactively. Offline settlement uses the same calculation with the bonuses at the time of settlement, and its Engineering/Robotics XP is granted after payment, once.

## 10. Respecs
Attribute respec cost = 250 x level^2, talent respec cost = 500 x level^2 (money). At or below level 5 it is free. The cost does NOT grow with the number of respecs. Examples (calculated): L10 25,000 / 50,000; L50 625,000 / 1,250,000; L100 2.5M / 5M; L120 3.6M / 7.2M. A confirmation is required; unconfirmed (pending) allocations are corrected for free with cancel or minus.

## 11. Weapon comparison
The Inventory banner compares the selected weapon with the equipped one through `WeaponController.EffectiveFor(stats, category)` for EACH weapon's own type, so a pistol is never judged with rifle mastery. It shows base DPS, effective DPS without crits, and expected DPS including crit chance and damage (`StatMath.ExpectedCritFactor`).

## 12. Save format v4 and migration
- `CurrentVersion = 4`. New `progression` section: `xpCurveVersion`, attributes by NAME, talent ranks by id, skills list (id, xp, milestone, lifetime), and a `migration` record. Unknown attribute names, talent ids and skill ids are preserved or ignored safely, never crash.
- Migration 3 -> 4 (and 1/2 -> 4 through the chain): the old character curve (100 x 1.12^(L-1)) is much cheaper than the new one. To keep every character at the level it already had, saved `totalXp` is RAISED to the new curve's cumulative XP for that level when it is lower (never lowered). Example: an old level-63 character with about 1.0M XP becomes about 2.18M XP and stays level 63, with the XP bar at the start of level 63. XP that is already enough is returned unchanged.
- A copy of the old file is written once to `<save>.premigration-v<oldversion>` before it is rewritten. Because points are derived from the level, there is no reward that could be granted twice.
- An imported allocation that spends more than earned (corrupt or edited file) is reset and the points are returned; nothing is silently kept.

## 13. Preview and UI summary
Character page tabs: Overview, Attributes (allocation with previews), Training, Detailed Statistics (every stat with its sources). Skills page (K) and Talents page (T). The sidebar shows unspent attribute points on Character and unspent talent points on Talents. Notifications: character level up, skill level up and milestones.

## 14. Balance observations and concerns (calculated, to be reviewed)
- 595 points in Power = x9.9 weapon damage from attributes alone, and sources multiply with each other. Damage is deliberately uncapped; the arena table (Phase 8) is what must keep up.
- Defense reaches the 80% cap at 400 rating (200 points): extra points past that are wasted (the UI warns).
- Milestone bonuses (about 85% per skill unit) are larger than per-level bonuses for several skills: reaching milestones matters more than single levels.
- Skill level 120 needs millions of XP; it is a long-term goal by design. Not verified in play.
- Training +5% per level is small next to attribute totals at high character levels; consider it a cheap early boost (see BALANCING.md).
- Shots/s is capped at 60 for safety, which attack speed will almost never reach because of the soft cap.

## 15. Phase 8 arena philosophy (documented, NOT implemented)
Normal-arena enemies have FIXED, arena-specific stats. The player is weak at first and strong later; harder arenas ask for more power, and old arenas stay available. Illustrative table (arena: enemy health / damage per hit / money per kill): 1: 100 / 5 / 10; 2: 400 / 15 / 40 (illustrative); ... 8: 500,000 / 3,000 / 15,000. Only arenas 1 and 8 are the director's numbers; the rest are interpolated in `ProgressionSimulator.Arenas()` and are to be replaced.
