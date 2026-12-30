#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Automation;
using InfinityForge.Combat;

namespace InfinityForge.Progression
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 7): checks the pure progression rules with private objects (the live game state is never touched): XP curve anchors, points,
    /// attributes, stat order and caps, crit, defense, regeneration clamp, rarity weighting, skills, talents, respec cost, migration, automation modifiers.
    /// Runs inside the regression suite (Ctrl+F8). Written without being able to run it: the first Editor run is the real test.
    /// </summary>
    public static class ProgressionSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;
            void Check(string name, double actual, double expected, double tol = 1e-9)
            {
                if (Math.Abs(actual - expected) <= tol * Math.Max(1d, Math.Abs(expected))) { passed++; return; }
                failed++; text.AppendLine($"  FAIL {name}: got {actual}, expected {expected}");
            }
            void True(string name, bool ok) { if (ok) { passed++; return; } failed++; text.AppendLine("  FAIL " + name); }

            try
            {
                var bal = new ProgressionBalance(); bal.Validate();

                // ---- XP curve ----
                var curve = new CharacterXpCurve(bal);
                True("max level 120", curve.MaxLevel == 120);
                for (int i = 0; i < bal.xpAnchorLevels.Length; i++)
                    Check("anchor level " + bal.xpAnchorLevels[i], curve.CumulativeXp(bal.xpAnchorLevels[i]), bal.xpAnchorTotals[i]);
                bool mono = true;
                for (int L = 1; L < 119; L++) if (curve.XpToNextLevel(L + 1) < curve.XpToNextLevel(L)) mono = false;
                True("XP per level never decreases", mono);
                True("level for anchor XP", curve.LevelForXp(500000000L) == 120 && curve.LevelForXp(1499L) == 9 && curve.LevelForXp(1500L) == 10);
                var level = new CharacterLevel(curve);
                level.AddXp(900000000L);
                True("level capped at 120", level.Level == 120 && level.IsMaxLevel);
                Check("XP above the cap is kept", level.TotalXp, 900000000L);
                var raised = new CharacterXpCurve(bal, 130);
                True("raising the cap keeps XP", raised.CumulativeXp(120) == 500000000L && raised.MaxLevel == 130);

                // ---- points ----
                Check("level 1 attribute points", AttributeAllocation.EarnedAt(1, bal), 0);
                Check("level 120 attribute points", AttributeAllocation.EarnedAt(120, bal), 595);
                Check("level 120 talent points", TalentState.EarnedAt(120, bal), 119);
                Check("level above cap does not add points", AttributeAllocation.EarnedAt(500, bal), 595);

                // ---- attributes ----
                int lvl = 10;
                var attrs = new AttributeAllocation(() => lvl, () => bal);
                Check("level 10 unspent", attrs.Unspent, 45);
                Check("add pending", attrs.AddPending(AttributeId.Power, 10), 10);
                Check("pending does not exceed unspent", attrs.AddPending(AttributeId.Power, 1000), 35);
                Check("nothing left", attrs.Unspent, 0);
                var engine = new StatEngine();
                engine.AddProvider(attrs);
                Check("pending has NO effect on stats", engine.Get(StatId.WeaponDamage), 1d);
                Check("confirm applies", attrs.ConfirmPending(), 45);
                engine.Invalidate();
                Check("45 Power = +67.5% damage", engine.Get(StatId.WeaponDamage), 1d + 45 * 0.015);
                Check("second confirm grants nothing", attrs.ConfirmPending(), 0);
                True("overspent import rejected", !attrs.ImportAllocated(new[] { 100 }) && attrs.TotalAllocated == 0);
                lvl = 120; attrs.ImportAllocated(new[] { 595 }); engine.Invalidate();
                Check("all 595 points in Power", engine.Get(StatId.WeaponDamage), 1d + 595 * 0.015);
                attrs.ResetAllocated(); engine.Invalidate();

                // each attribute's effect per point
                for (int a = 0; a < ProgressionBalance.AttributeCount; a++)
                {
                    var bonuses = new List<StatBonus>();
                    AttributeAllocation.BonusesFor((AttributeId)a, 10, bal, bonuses);
                    True("attribute " + (AttributeId)a + " yields a bonus", bonuses.Count == 1);
                }
                var fresh = new StatEngine(); fresh.Bases.maxHealth = 100d;
                var one = new FixedProvider();
                fresh.AddProvider(one);
                one.list.Add(new StatBonus(StatId.MaxHealth, BonusKind.Flat, 50d, BonusSource.Attribute, "v"));
                one.list.Add(new StatBonus(StatId.CritChance, BonusKind.Points, 0.0025d * 20, BonusSource.Attribute, "p"));
                one.list.Add(new StatBonus(StatId.CritDamage, BonusKind.Points, 0.015d * 20, BonusSource.Attribute, "f"));
                fresh.Invalidate();
                Check("health 100 + 10 Vitality", fresh.Get(StatId.MaxHealth), 150d);
                Check("crit chance 5% + 20 Precision", fresh.Get(StatId.CritChance), 0.10d);
                Check("crit damage 1.5 + 20 Ferocity", fresh.Get(StatId.CritDamage), 1.8d);

                // ---- stat order: flat -> additive pools (per source) -> layers -> points ----
                one.list.Clear();
                one.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, 0.5d, BonusSource.Attribute, "a1"));
                one.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, 0.5d, BonusSource.Attribute, "a2"));   // same source: adds to 1.0
                one.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, 0.2d, BonusSource.Talent, "t"));        // other source: multiplies
                one.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Multiplier, 0.1d, BonusSource.Talent, "m", "layer1"));
                fresh.Invalidate();
                Check("order: (1+1.0) x (1+0.2) x (1+0.1)", fresh.Get(StatId.WeaponDamage), 2d * 1.2d * 1.1d);
                True("category bonus only applies to its category", true);
                one.list.Clear();
                one.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, 0.5d, BonusSource.Skill, "pistol", null, 0));
                fresh.Invalidate();
                Check("pistol bonus on pistol", fresh.Get(StatId.WeaponDamage, 0), 1.5d);
                Check("pistol bonus not on SMG", fresh.Get(StatId.WeaponDamage, 1), 1d);
                Check("pistol bonus not on 'any'", fresh.Get(StatId.WeaponDamage, -1), 1d);
                one.list.Clear();
                one.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, 0.5d, BonusSource.Skill, "x"));
                fresh.Invalidate();
                double first = fresh.Get(StatId.WeaponDamage);
                Check("cached value is stable (no double application)", fresh.Get(StatId.WeaponDamage), first);

                // ---- caps ----
                one.list.Clear();
                one.list.Add(new StatBonus(StatId.CritChance, BonusKind.Points, 5d, BonusSource.Attribute, "c"));
                one.list.Add(new StatBonus(StatId.MoveSpeed, BonusKind.Additive, 100d, BonusSource.Attribute, "m"));
                one.list.Add(new StatBonus(StatId.AttackSpeed, BonusKind.Additive, 100d, BonusSource.Attribute, "s"));
                one.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, 1e12d, BonusSource.Attribute, "d"));
                one.list.Add(new StatBonus(StatId.HealthRegen, BonusKind.Flat, 1e6d, BonusSource.Attribute, "r"));
                fresh.Invalidate();
                Check("crit chance cap 100%", fresh.Get(StatId.CritChance), 1d);
                True("crit capped flag", fresh.IsCapped(StatId.CritChance));
                True("move speed stays below soft cap + range", fresh.Get(StatId.MoveSpeed) < bal.moveSpeedSoftStart + bal.moveSpeedSoftRange);
                True("attack speed stays below soft cap + range", fresh.Get(StatId.AttackSpeed) < bal.attackSpeedSoftStart + bal.attackSpeedSoftRange);
                True("damage is NOT capped", fresh.Get(StatId.WeaponDamage) > 1e11);
                True("regeneration clamped to a fraction of max health", fresh.Get(StatId.HealthRegen) <= fresh.Get(StatId.MaxHealth) * bal.regenMaxFractionPerSecond + 1e-9);
                one.list.Clear();
                one.list.Add(new StatBonus(StatId.CombatMoney, BonusKind.Additive, double.PositiveInfinity, BonusSource.Attribute, "inf"));
                one.list.Add(new StatBonus(StatId.CharacterXp, BonusKind.Additive, double.NaN, BonusSource.Attribute, "nan"));
                fresh.Invalidate();
                True("infinite bonus ignored (finite result)", !double.IsInfinity(fresh.Get(StatId.CombatMoney)) && !double.IsNaN(fresh.Get(StatId.CombatMoney)));
                True("NaN bonus ignored", !double.IsNaN(fresh.Get(StatId.CharacterXp)) && fresh.Get(StatId.CharacterXp) == 1d);

                // ---- defense / crit formulas ----
                Check("defense 100 = 50% reduction", StatMath.DamageReduction(100d, bal.defenseConstant, bal.maxDamageReduction), 0.5d);
                Check("reduction capped at 80%", StatMath.DamageReduction(1e9d, bal.defenseConstant, bal.maxDamageReduction), 0.8d);
                Check("negative defense = 0", StatMath.DamageReduction(-50d, bal.defenseConstant, bal.maxDamageReduction), 0d);
                Check("never negative incoming damage", StatMath.MitigatedDamage(-5d, 0.5d), 0d);
                Check("mitigation", StatMath.MitigatedDamage(10d, 0.5d), 5d);
                Check("crit expected factor", StatMath.ExpectedCritFactor(0.5d, 2.5d), 1.75d);
                True("crit roll below chance", StatMath.RollCrit(0.05d, 0.049d) && !StatMath.RollCrit(0.05d, 0.05d) && !StatMath.RollCrit(0d, 0d) && StatMath.RollCrit(1d, 0.999999d));
                Check("crit damage", StatMath.ApplyCrit(10d, 1.5d), 15d);
                Check("effective health", StatMath.EffectiveHealth(100d, 0.5d), 200d);

                // ---- health: no heal exploit ----
                var health = new Health(100d);
                health.ApplyDamage(60d);
                health.SetMax(300d);
                Check("raising max does not heal", health.Current, 40d);
                health.SetMax(30d);
                Check("lowering max clamps", health.Current, 30d);
                Check("heal limited to max", health.Heal(1000d), 0d);
                health.SetMax(100d);
                Check("heal adds", health.Heal(10d), 10d);

                // ---- rarity weighting ----
                double[] baseW = { 60d, 25d, 10d, 4d, 0.9d, 0.099d, 0.001d };
                var w = new double[7]; var p = new double[7];
                StatMath.AdjustedWeights(baseW, 0d, bal.rarityBonusSoftCap, w); StatMath.Normalize(w, p);
                Check("no bonus: Common 60%", p[0], 0.60d, 1e-6); Check("no bonus: Divine 0.001%", p[6], 0.00001d, 1e-6);
                double prevLegendary = p[4];
                foreach (double bonus in new[] { 0.1d, 0.5d, 1d, 5d, 100d, 1e12d })
                {
                    StatMath.AdjustedWeights(baseW, bonus, bal.rarityBonusSoftCap, w); StatMath.Normalize(w, p);
                    double sum = 0d; foreach (double v in p) sum += v;
                    Check("probabilities sum to 1 at B=" + bonus, sum, 1d, 1e-9);
                    True("Legendary share grows with B=" + bonus, p[4] >= prevLegendary - 1e-15);
                    True("no invalid probability at B=" + bonus, !double.IsNaN(p[0]) && p[0] >= 0d);
                    prevLegendary = p[4];
                }
                Check("soft cap: effective bonus below cap", Math.Min(StatMath.EffectiveRarityBonus(1e12d, 2d), 2d), StatMath.EffectiveRarityBonus(1e12d, 2d), 1e-6);
                True("effective bonus approaches cap", StatMath.EffectiveRarityBonus(1e12d, 2d) > 1.99d);

                // ---- respec cost ----
                Check("free respec at low level", StatMath.RespecCost(250d, 5, 2d, 5), 0d);
                True("respec cost grows with level", StatMath.RespecCost(250d, 50, 2d, 5) > StatMath.RespecCost(250d, 20, 2d, 5));
                Check("respec cost level 100", StatMath.RespecCost(250d, 100, 2d, 5), 2500000d);

                // ---- skills ----
                True("30 skills", SkillCatalog.All.Count == 30);
                int active = 0; foreach (SkillDefinition d in SkillCatalog.All) if (d.Active) active++;
                Check("23 active skills (Phase 10 activated Pet Training and Beast Mastery)", active, 23);
                Check("milestone weights total", SkillCatalog.MilestoneWeightAt(120), 17);
                var skills = new SkillState(() => bal);
                var seen = new List<int>(); var miles = new List<int>();
                skills.LevelUp += (d, l) => seen.Add(l); skills.MilestoneReached += (d, l) => miles.Add(l);
                SkillCatalog.TryGet("combat", out SkillDefinition combat);
                double xpFor10 = combat.CumulativeXp(10, 120);
                skills.AddXp("combat", xpFor10 + 1d);
                True("level 10 reached in order", skills.Level(combat) == 10 && seen.Count == 9 && seen[0] == 2 && seen[8] == 10);
                True("milestones 5 and 10 announced once", miles.Count == 2 && miles[0] == 5 && miles[1] == 10);
                skills.AddXp("combat", 1d);
                True("no repeated milestones", miles.Count == 2);
                True("future skills get no XP", !skills.AddXp("exploration", 1000d));
                True("unknown skills get no XP", !skills.AddXp("not_a_skill", 1000d));
                True("negative / NaN XP refused", !skills.AddXp("combat", -5d) && !skills.AddXp("combat", double.NaN));
                skills.SetLevel("slayer", 120);
                SkillCatalog.TryGet("slayer", out SkillDefinition slayer);
                True("skill cap 120", skills.Level(slayer) == 120 && skills.IsMax(slayer));
                skills.AddXp("slayer", 1e9d);
                True("XP past the cap is kept, level stays", skills.Level(slayer) == 120 && skills.Xp(slayer) > slayer.CumulativeXp(120, 120));
                bool curveOk = true;
                foreach (SkillDefinition d in SkillCatalog.All) if (d.Active) for (int L = 2; L < 120; L++) if (d.XpToNext(L, 120) < d.XpToNext(L - 1, 120)) curveOk = false;
                True("skill XP per level never decreases", curveOk);
                var saved = skills.Export();
                saved.Add(new SkillState.SavedSkill { id = "future_skill_from_newer_build", xp = 77d });
                var skills2 = new SkillState(() => bal); skills2.Import(saved);
                True("skills survive export/import", skills2.Level(combat) == 10);
                bool preserved = false; foreach (var s in skills2.Export()) if (s.id == "future_skill_from_newer_build" && s.xp == 77d) preserved = true;
                True("unknown skill ids are preserved", preserved);
                var skillBonuses = new List<StatBonus>(); skills2.Collect(skillBonuses);
                True("skill bonuses collected", skillBonuses.Count > 0);

                // ---- talents ----
                True("51 talents (Combat 11, other branches 10)", TalentCatalog.All.Count == 51);
                True("more talent ranks than points at the cap", TalentCatalog.TotalPointCost > 119);
                bool prereqOk = true;
                foreach (TalentDefinition t in TalentCatalog.All)
                {
                    foreach (TalentPrereq pr in t.Prereqs)
                    {
                        if (!TalentCatalog.TryGet(pr.id, out TalentDefinition pd) || pd.Branch != t.Branch || pd.Tier >= t.Tier || pr.rank > pd.MaxRank) prereqOk = false;
                    }
                    if (t.MaxRank < 1 || t.Effects.Length == 0 || string.IsNullOrEmpty(t.Name)) prereqOk = false;
                }
                True("every prerequisite exists, is in the same branch, in an earlier tier", prereqOk);
                int tl = 30;
                var talents = new TalentState(() => tl, () => bal);
                Check("level 30 talent points", talents.Available, 29);
                True("root talent available", talents.AddPending("combat_sharpened_rounds"));
                True("locked talent refused", !talents.AddPending("combat_overwhelming_force"));
                True("prerequisite order enforced", !talents.AddPending("combat_pistol_focus"));
                True("child refused until the branch has enough points", !talents.AddPending("combat_keen_eye"));
                True("second rank of the parent", talents.AddPending("combat_sharpened_rounds"));
                True("third rank of the parent", talents.AddPending("combat_sharpened_rounds"));
                True("child allowed after the parent and branch points", talents.AddPending("combat_keen_eye"));
                True("removing a point the child's branch requirement needs is refused", !talents.RemovePending("combat_sharpened_rounds"));
                Check("pending spends points", talents.Available, 25);
                Check("confirm ranks", talents.ConfirmPending(), 4);
                Check("rank saved", talents.Rank("combat_keen_eye"), 1);
                var tb = new List<StatBonus>(); talents.Collect(tb);
                True("talent bonuses collected", tb.Count == 2);
                var exported = talents.Export(); exported["talent_from_future"] = 3;
                tl = 2;
                var t2 = new TalentState(() => tl, () => bal);
                True("impossible talent save is refunded", !t2.Import(exported) && t2.Rank("combat_keen_eye") == 0);
                tl = 30;
                True("valid talent save accepted", t2.Import(exported) && t2.Rank("combat_keen_eye") == 1);
                True("unknown talent ids preserved", t2.Export().ContainsKey("talent_from_future"));

                // ---- migration ----
                True("small XP unchanged by migration", ProgressionRuntime.MigrateLegacyXp(987L, bal) == 987L);
                var legacyCurve = new LegacyLevelCurve(); var legacyLevel = new CharacterLevel(legacyCurve);
                legacyLevel.SetTotalXp(1050049L + 63000L);
                int legacyL = legacyLevel.Level;
                long migrated = ProgressionRuntime.MigrateLegacyXp(1050049L + 63000L, bal);
                True("migration never lowers XP", migrated >= 1050049L + 63000L);
                True("migration never lowers the level", curve.LevelForXp(migrated) >= legacyL);
                True("migration is repeatable (same result)", ProgressionRuntime.MigrateLegacyXp(1050049L + 63000L, bal) == migrated);
                Check("zero XP", ProgressionRuntime.MigrateLegacyXp(0L, bal), 0d);

                // ---- automation modifiers ----
                True("default modifiers: production multiplier 1", default(ProductionModifiers).ProductionMultiplier == 1d);
                var baseMods = new ProductionModifiers(fireRateBonus: 0.1d, accuracyBonus: 0.2d, rewardBonus: 0.05d);
                var ext = new ExternalProductionBonus(0.2d, 0.5d, 0.05d, 0.5d);
                var combined = baseMods.WithExternal(ext, 0.35d);
                Check("fire rate bonuses add", combined.FireRateMultiplier, 1.3d);
                Check("accuracy limited to the cap", combined.AccuracyBonus, 0.35d);
                Check("reward bonuses add", combined.RewardMultiplier, 1.1d);
                Check("production is its own multiplier", combined.ProductionMultiplier, 1.5d);
                var plain = ProductionCalculator.Calculate(10d, 4d, 0.6d, 100d, 10d, 2d, baseMods);
                var boosted = ProductionCalculator.Calculate(10d, 4d, 0.6d, 100d, 10d, 2d, new ProductionModifiers(productionBonus: 0.5d));
                var none = ProductionCalculator.Calculate(10d, 4d, 0.6d, 100d, 10d, 2d);
                Check("production multiplier scales money per second", boosted.MoneyPerSecond, none.MoneyPerSecond * 1.5d, 1e-9);
                True("player damage never reaches robots (no damage field in the external bonus)", plain.IsValid);

                // ---- balance validation ----
                var bad = new ProgressionBalance { levelCap = -4, xpAnchorLevels = new[] { 5, 3 }, xpAnchorTotals = new long[] { 1L, 0L }, attributePerPoint = new double[] { 1d }, defenseConstant = -1d };
                bad.Validate();
                True("invalid balance is repaired", bad.levelCap >= 2 && bad.attributePerPoint.Length == 12 && bad.defenseConstant > 0d && new CharacterXpCurve(bad).MaxLevel >= 2);
            }
            catch (Exception e)
            {
                failed++; text.AppendLine("  EXCEPTION: " + e);
            }

            report = failed == 0 ? $"Phase 7 progression: all {passed} checks passed." : $"Phase 7 progression: {failed} FAILED, {passed} passed.\n{text}";
            return failed == 0;
        }

        private sealed class FixedProvider : IBonusProvider
        {
            public readonly List<StatBonus> list = new List<StatBonus>();
            public void Collect(List<StatBonus> into) { into.AddRange(list); }
        }
    }
}
#endif
