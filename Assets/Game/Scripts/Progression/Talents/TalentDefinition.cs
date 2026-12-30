using System;
using System.Collections.Generic;

namespace InfinityForge.Progression
{
    public enum TalentBranch { Combat = 0, Survival, Economy, Automation, Discovery }

    public readonly struct TalentPrereq
    {
        public readonly string id; public readonly int rank;
        public TalentPrereq(string id, int rank) { this.id = id; this.rank = rank; }
    }

    /// <summary>One talent node. Ids are permanent. Effects apply per purchased rank. Major talents each get their own multiplier layer.</summary>
    public sealed class TalentDefinition
    {
        public string Id, Name, Description, Icon;
        public TalentBranch Branch;
        public int MaxRank, CostPerRank = 1, RequiredLevel, RequiredBranchPoints;
        public int Tier, Column;               // UI position (tier 0 = top row)
        public bool Major;
        public TalentPrereq[] Prereqs = Array.Empty<TalentPrereq>();
        public BonusSpec[] Effects = Array.Empty<BonusSpec>();   // value per rank
    }

    /// <summary>The initial talent tree: 5 branches, 51 functional nodes (Combat 11, the others 10). No auto-fire, auto-loot or auto-target talents exist by design.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TalentCatalog
    {
        private static List<TalentDefinition> list;
        private static Dictionary<string, TalentDefinition> byId;

        public static IReadOnlyList<TalentDefinition> All { get { Ensure(); return list; } }
        public static bool TryGet(string id, out TalentDefinition d) { Ensure(); return byId.TryGetValue(id ?? "", out d); }

        public static int TotalPointCost { get { Ensure(); int t = 0; for (int i = 0; i < list.Count; i++) t += list[i].MaxRank * list[i].CostPerRank; return t; } }

        public static string BranchName(TalentBranch b)
        {
            switch (b)
            {
                case TalentBranch.Combat: return "Combat";
                case TalentBranch.Survival: return "Survival";
                case TalentBranch.Economy: return "Economy";
                case TalentBranch.Automation: return "Automation";
                default: return "Discovery";
            }
        }

        private static void Ensure()
        {
            if (list != null) return;
            list = new List<TalentDefinition>(52);
            byId = new Dictionary<string, TalentDefinition>(52);

            // ===== COMBAT: damage, attack speed, crit, crit damage, weapon mastery =====
            T("combat_sharpened_rounds", "Sharpened Rounds", TalentBranch.Combat, 0, 1, 5, 1, 2, 0, "", "weapon", E(StatId.WeaponDamage, BonusKind.Additive, 0.04));
            T("combat_trigger_discipline", "Trigger Discipline", TalentBranch.Combat, 0, 3, 5, 1, 2, 0, "", "speed", E(StatId.AttackSpeed, BonusKind.Additive, 0.03));
            T("combat_keen_eye", "Keen Eye", TalentBranch.Combat, 1, 0, 5, 1, 4, 3, "combat_sharpened_rounds:1", "target", E(StatId.CritChance, BonusKind.Points, 0.015));
            T("combat_brutal_impact", "Brutal Impact", TalentBranch.Combat, 1, 2, 5, 1, 4, 3, "combat_sharpened_rounds:1", "burst", E(StatId.CritDamage, BonusKind.Points, 0.06));
            T("combat_rapid_cycling", "Rapid Cycling", TalentBranch.Combat, 1, 4, 5, 1, 4, 3, "combat_trigger_discipline:1", "speed", E(StatId.AttackSpeed, BonusKind.Additive, 0.03));
            T("combat_pistol_focus", "Pistol Focus", TalentBranch.Combat, 2, 0, 3, 1, 8, 8, "combat_keen_eye:2", "weapon", E(StatId.WeaponDamage, BonusKind.Additive, 0.06, 0));
            T("combat_smg_focus", "SMG Focus", TalentBranch.Combat, 2, 2, 3, 1, 8, 8, "combat_brutal_impact:2", "weapon", E(StatId.WeaponDamage, BonusKind.Additive, 0.06, 1));
            T("combat_rifle_focus", "Rifle Focus", TalentBranch.Combat, 2, 4, 3, 1, 8, 8, "combat_rapid_cycling:2", "weapon", E(StatId.WeaponDamage, BonusKind.Additive, 0.06, 2));
            T("combat_focused_fire", "Focused Fire", TalentBranch.Combat, 3, 2, 4, 1, 15, 14, "combat_brutal_impact:3", "weapon", E(StatId.WeaponDamage, BonusKind.Additive, 0.05));
            Major("combat_overwhelming_force", "Overwhelming Force", TalentBranch.Combat, 4, 1, 2, 2, 30, 24, "combat_focused_fire:2", "burst", E(StatId.WeaponDamage, BonusKind.Multiplier, 0.12));
            Major("combat_perfect_execution", "Perfect Execution", TalentBranch.Combat, 4, 3, 2, 2, 30, 24, "combat_focused_fire:2", "target", E(StatId.CritDamage, BonusKind.Points, 0.25), E(StatId.CritChance, BonusKind.Points, 0.03));

            // ===== SURVIVAL: health, defense, regeneration, movement =====
            T("surv_toughness", "Toughness", TalentBranch.Survival, 0, 1, 5, 1, 2, 0, "", "heart", E(StatId.MaxHealth, BonusKind.Additive, 0.04));
            T("surv_hardened_skin", "Hardened Skin", TalentBranch.Survival, 0, 3, 5, 1, 2, 0, "", "shield", E(StatId.Defense, BonusKind.Additive, 0.05));
            T("surv_swift_feet", "Swift Feet", TalentBranch.Survival, 1, 0, 5, 1, 4, 3, "surv_toughness:1", "speed", E(StatId.MoveSpeed, BonusKind.Additive, 0.02));
            T("surv_second_wind", "Second Wind", TalentBranch.Survival, 1, 2, 5, 1, 4, 3, "surv_toughness:2", "heal", E(StatId.HealthRegen, BonusKind.Flat, 0.3));
            T("surv_iron_will", "Iron Will", TalentBranch.Survival, 1, 4, 5, 1, 4, 3, "surv_hardened_skin:1", "heart", E(StatId.MaxHealth, BonusKind.Additive, 0.04));
            T("surv_fleet_footed", "Fleet Footed", TalentBranch.Survival, 2, 0, 3, 1, 8, 8, "surv_swift_feet:3", "speed", E(StatId.MoveSpeed, BonusKind.Additive, 0.02));
            T("surv_regeneration_mastery", "Regeneration Mastery", TalentBranch.Survival, 2, 2, 3, 1, 8, 8, "surv_second_wind:3", "heal", E(StatId.HealthRegen, BonusKind.Additive, 0.10));
            T("surv_bulwark", "Bulwark", TalentBranch.Survival, 2, 4, 4, 1, 8, 8, "surv_iron_will:2", "shield", E(StatId.Defense, BonusKind.Additive, 0.06));
            Major("surv_juggernaut", "Juggernaut", TalentBranch.Survival, 3, 3, 2, 2, 25, 18, "surv_bulwark:2", "heart", E(StatId.MaxHealth, BonusKind.Multiplier, 0.15));
            Major("surv_unbreakable", "Unbreakable", TalentBranch.Survival, 4, 2, 2, 2, 40, 28, "surv_juggernaut:1,surv_regeneration_mastery:1", "shield", E(StatId.Defense, BonusKind.Multiplier, 0.20));

            // ===== ECONOMY: combat money, selling, safe discounts =====
            T("eco_bounty_hunter", "Bounty Hunter", TalentBranch.Economy, 0, 1, 5, 1, 2, 0, "", "coin", E(StatId.CombatMoney, BonusKind.Additive, 0.04));
            T("eco_haggler", "Haggler", TalentBranch.Economy, 0, 3, 5, 1, 2, 0, "", "coin", E(StatId.SellValue, BonusKind.Additive, 0.04));
            T("eco_frugal_training", "Frugal Training", TalentBranch.Economy, 1, 0, 5, 1, 4, 3, "eco_bounty_hunter:1", "coin", E(StatId.TrainingDiscount, BonusKind.Flat, 0.02));
            T("eco_scavenger_pay", "Scavenger Pay", TalentBranch.Economy, 1, 2, 5, 1, 4, 3, "eco_bounty_hunter:2", "coin", E(StatId.CombatMoney, BonusKind.Additive, 0.04));
            T("eco_merchant", "Merchant", TalentBranch.Economy, 1, 4, 5, 1, 4, 3, "eco_haggler:2", "coin", E(StatId.SellValue, BonusKind.Additive, 0.04));
            T("eco_bulk_discount", "Bulk Discount", TalentBranch.Economy, 2, 0, 3, 1, 8, 8, "eco_frugal_training:3", "coin", E(StatId.TrainingDiscount, BonusKind.Flat, 0.03));
            T("eco_pay_dirt", "Pay Dirt", TalentBranch.Economy, 2, 2, 4, 1, 8, 8, "eco_scavenger_pay:3", "coin", E(StatId.CombatMoney, BonusKind.Additive, 0.05));
            T("eco_master_trader", "Master Trader", TalentBranch.Economy, 2, 4, 4, 1, 8, 8, "eco_merchant:3", "coin", E(StatId.SellValue, BonusKind.Additive, 0.05));
            Major("eco_golden_touch", "Golden Touch", TalentBranch.Economy, 3, 2, 2, 2, 25, 18, "eco_pay_dirt:2", "coin", E(StatId.CombatMoney, BonusKind.Multiplier, 0.12));
            Major("eco_tycoon", "Tycoon", TalentBranch.Economy, 4, 3, 2, 2, 40, 28, "eco_golden_touch:1,eco_master_trader:2", "coin", E(StatId.SellValue, BonusKind.Multiplier, 0.15));

            // ===== AUTOMATION: facility production, robot accuracy/effectiveness, target rewards =====
            T("auto_efficient_systems", "Efficient Systems", TalentBranch.Automation, 0, 1, 5, 1, 2, 0, "", "gear", E(StatId.AutomationProduction, BonusKind.Additive, 0.04));
            T("auto_target_analysis", "Target Analysis", TalentBranch.Automation, 0, 3, 5, 1, 2, 0, "", "target", E(StatId.TargetRewards, BonusKind.Flat, 0.03));
            T("auto_precision_calibration", "Precision Calibration", TalentBranch.Automation, 1, 0, 5, 1, 4, 3, "auto_efficient_systems:1", "target", E(StatId.RobotAccuracy, BonusKind.Points, 0.01));
            T("auto_overclock", "Overclock", TalentBranch.Automation, 1, 2, 5, 1, 4, 3, "auto_efficient_systems:2", "speed", E(StatId.RobotFireRate, BonusKind.Flat, 0.03));
            T("auto_bounty_protocols", "Bounty Protocols", TalentBranch.Automation, 1, 4, 4, 1, 4, 3, "auto_target_analysis:2", "coin", E(StatId.TargetRewards, BonusKind.Flat, 0.04));
            T("auto_automation_mastery", "Automation Mastery", TalentBranch.Automation, 2, 0, 5, 1, 8, 8, "auto_precision_calibration:2", "gear", E(StatId.AutomationProduction, BonusKind.Additive, 0.04));
            T("auto_servo_tuning", "Servo Tuning", TalentBranch.Automation, 2, 2, 4, 1, 8, 8, "auto_overclock:2", "robot", E(StatId.RobotAccuracy, BonusKind.Points, 0.01));
            T("auto_logistics", "Logistics", TalentBranch.Automation, 2, 4, 4, 1, 8, 8, "auto_bounty_protocols:2", "gear", E(StatId.AutomationProduction, BonusKind.Additive, 0.05));
            Major("auto_factory_floor", "Factory Floor", TalentBranch.Automation, 3, 1, 2, 2, 25, 18, "auto_automation_mastery:2", "gear", E(StatId.AutomationProduction, BonusKind.Multiplier, 0.12));
            Major("auto_machine_dominion", "Machine Dominion", TalentBranch.Automation, 4, 2, 2, 2, 40, 28, "auto_factory_floor:1,auto_servo_tuning:2", "robot", E(StatId.AutomationProduction, BonusKind.Multiplier, 0.15), E(StatId.RobotFireRate, BonusKind.Flat, 0.10));

            // ===== DISCOVERY: character XP, skill XP, drop chance, rarity weighting =====
            T("disc_quick_learner", "Quick Learner", TalentBranch.Discovery, 0, 1, 5, 1, 2, 0, "", "star", E(StatId.CharacterXp, BonusKind.Additive, 0.04));
            T("disc_dedication", "Dedication", TalentBranch.Discovery, 0, 3, 5, 1, 2, 0, "", "star", E(StatId.SkillXp, BonusKind.Additive, 0.04));
            T("disc_treasure_sense", "Treasure Sense", TalentBranch.Discovery, 1, 0, 5, 1, 4, 3, "disc_quick_learner:1", "chest", E(StatId.EquipmentDropChance, BonusKind.Additive, 0.03));
            T("disc_lucky_streak", "Lucky Streak", TalentBranch.Discovery, 1, 2, 5, 1, 4, 3, "disc_quick_learner:1", "clover", E(StatId.RarityWeighting, BonusKind.Flat, 0.03));
            T("disc_mentor", "Mentor", TalentBranch.Discovery, 1, 4, 5, 1, 4, 3, "disc_dedication:2", "star", E(StatId.CharacterXp, BonusKind.Additive, 0.04));
            T("disc_scavenger_instinct", "Scavenger Instinct", TalentBranch.Discovery, 2, 0, 4, 1, 8, 8, "disc_treasure_sense:3", "chest", E(StatId.EquipmentDropChance, BonusKind.Additive, 0.04));
            T("disc_fortunes_favor", "Fortune's Favor", TalentBranch.Discovery, 2, 2, 4, 1, 8, 8, "disc_lucky_streak:3", "clover", E(StatId.RarityWeighting, BonusKind.Flat, 0.04));
            T("disc_scholar", "Scholar", TalentBranch.Discovery, 2, 4, 4, 1, 8, 8, "disc_mentor:3", "star", E(StatId.SkillXp, BonusKind.Additive, 0.05));
            Major("disc_prospector", "Prospector", TalentBranch.Discovery, 3, 1, 2, 2, 25, 18, "disc_scavenger_instinct:2", "chest", E(StatId.EquipmentDropChance, BonusKind.Multiplier, 0.12));
            Major("disc_omniscient", "Omniscient", TalentBranch.Discovery, 4, 2, 2, 2, 40, 28, "disc_scholar:2,disc_fortunes_favor:2", "star", E(StatId.CharacterXp, BonusKind.Multiplier, 0.10), E(StatId.SkillXp, BonusKind.Multiplier, 0.10));
        }

        private static BonusSpec E(StatId stat, BonusKind kind, double value, int category = -1) => new BonusSpec(stat, kind, value, category);

        private static void T(string id, string name, TalentBranch branch, int tier, int col, int max, int cost, int reqLevel, int reqBranch, string prereqs, string icon, params BonusSpec[] effects)
        {
            var d = new TalentDefinition { Id = id, Name = name, Branch = branch, Tier = tier, Column = col, MaxRank = max, CostPerRank = cost, RequiredLevel = reqLevel,
                RequiredBranchPoints = reqBranch, Icon = icon, Effects = effects, Prereqs = ParsePrereqs(prereqs) };
            d.Description = DescribeEffects(effects);
            list.Add(d); byId[id] = d;
        }

        private static void Major(string id, string name, TalentBranch branch, int tier, int col, int max, int cost, int reqLevel, int reqBranch, string prereqs, string icon, params BonusSpec[] effects)
        {
            T(id, name, branch, tier, col, max, cost, reqLevel, reqBranch, prereqs, icon, effects);
            list[list.Count - 1].Major = true;
        }

        private static TalentPrereq[] ParsePrereqs(string s)
        {
            if (string.IsNullOrEmpty(s)) return Array.Empty<TalentPrereq>();
            string[] parts = s.Split(',');
            var result = new TalentPrereq[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string[] kv = parts[i].Split(':');
                result[i] = new TalentPrereq(kv[0], kv.Length > 1 ? int.Parse(kv[1]) : 1);
            }
            return result;
        }

        /// <summary>Text for one rank, e.g. "+4% weapon damage".</summary>
        public static string DescribeEffects(BonusSpec[] effects)
        {
            var parts = new List<string>();
            for (int i = 0; i < effects.Length; i++) parts.Add(DescribeBonus(effects[i]));
            return string.Join(", ", parts) + " per rank";
        }

        public static string DescribeBonus(BonusSpec e)
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            string weapon = e.category == 0 ? " (pistols)" : e.category == 1 ? " (SMGs)" : e.category == 2 ? " (assault rifles)" : string.Empty;
            string name = StatInfo.Name(e.stat).ToLowerInvariant();
            switch (e.kind)
            {
                case BonusKind.Points: return "+" + (e.value * 100d).ToString("0.##", c) + " percentage points " + name + weapon;
                case BonusKind.Flat:
                    if (e.stat == StatId.HealthRegen) return "+" + e.value.ToString("0.##", c) + " health per second";
                    return "+" + (e.value * 100d).ToString("0.##", c) + "% " + name + weapon;
                case BonusKind.Multiplier: return "+" + (e.value * 100d).ToString("0.##", c) + "% " + name + " (separate multiplier)" + weapon;
                default: return "+" + (e.value * 100d).ToString("0.##", c) + "% " + name + weapon;
            }
        }
    }
}
