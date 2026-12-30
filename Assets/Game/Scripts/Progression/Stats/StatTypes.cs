using System;

namespace InfinityForge.Progression
{
    /// <summary>Every calculated character statistic. Values are internal (not saved). Add new stats at the end.</summary>
    public enum StatId
    {
        WeaponDamage = 0,       // multiplier applied to the weapon's own damage (1 = unchanged)
        AttackSpeed,            // multiplier applied to the weapon's shots per second
        CritChance,             // 0..1
        CritDamage,             // damage multiplier of a critical hit (1.5 = +50%)
        MaxHealth,              // absolute
        Defense,                // rating (not a percentage)
        HealthRegen,            // health per second
        MoveSpeed,              // multiplier
        CombatMoney,            // multiplier on money earned from kills
        CharacterXp,            // multiplier on character XP from kills
        SkillXp,                // multiplier on skill XP gains (talents only: skill bonuses never boost skill XP)
        SellValue,              // multiplier on equipment sale value
        EquipmentDropChance,    // multiplier on the chance that a kill drops equipment
        RarityWeighting,        // bonus B (0 = none) used by the rarity weighting formula
        AutomationProduction,   // facility-wide multiplier on Shooting Range money production
        RobotAccuracy,          // percentage points added to robot hit chance (before the facility cap)
        RobotFireRate,          // additive bonus to robot fire rate (0.1 = +10%), joins the facility upgrade bonus
        TargetRewards,          // additive bonus to target rewards (0.1 = +10%), joins the facility upgrade bonus
        TrainingDiscount,       // fraction taken off permanent training costs (capped)
        // Phase 9 (appended: existing numeric values never change)
        SalvageYield,           // multiplier on salvage material yield
        MaterialCollection,     // multiplier on material quantities picked up from combat drops
        MiningProduction,       // multiplier on mining output
        CraftingEfficiency,     // fraction taken off crafting costs (capped by IndustryConfig.MaxCraftDiscount)
        EnhancementEfficiency,  // fraction taken off enhancement costs (capped by IndustryConfig.MaxEnhanceDiscount)
        ManufacturingSpeed,     // multiplier on machine speed
        ResearchSpeed           // multiplier on research speed
    }

    public static class StatInfo
    {
        public const int Count = 26;

        public static string Name(StatId id)
        {
            switch (id)
            {
                case StatId.WeaponDamage: return "Weapon damage";
                case StatId.AttackSpeed: return "Attack speed";
                case StatId.CritChance: return "Critical chance";
                case StatId.CritDamage: return "Critical damage";
                case StatId.MaxHealth: return "Maximum health";
                case StatId.Defense: return "Defense rating";
                case StatId.HealthRegen: return "Health regeneration";
                case StatId.MoveSpeed: return "Movement speed";
                case StatId.CombatMoney: return "Combat money";
                case StatId.CharacterXp: return "Character XP";
                case StatId.SkillXp: return "Skill XP";
                case StatId.SellValue: return "Equipment sale value";
                case StatId.EquipmentDropChance: return "Equipment drop chance";
                case StatId.RarityWeighting: return "Rarity weighting bonus";
                case StatId.AutomationProduction: return "Automation production";
                case StatId.RobotAccuracy: return "Robot accuracy";
                case StatId.RobotFireRate: return "Robot fire rate";
                case StatId.TargetRewards: return "Target rewards";
                case StatId.TrainingDiscount: return "Training discount";
                case StatId.SalvageYield: return "Salvage yield";
                case StatId.MaterialCollection: return "Material collection";
                case StatId.MiningProduction: return "Mining production";
                case StatId.CraftingEfficiency: return "Crafting cost reduction";
                case StatId.EnhancementEfficiency: return "Enhancement cost reduction";
                case StatId.ManufacturingSpeed: return "Manufacturing speed";
                case StatId.ResearchSpeed: return "Research speed";
                default: return id.ToString();
            }
        }

        /// <summary>How the final value is shown: Multiplier = "x1.25", Percent = "+25%"-style bonus over 1, Points = percentage value, Flat = plain number.</summary>
        public enum Display { Multiplier, BonusPercent, Percent, Flat, Rate }

        public static Display DisplayOf(StatId id)
        {
            switch (id)
            {
                case StatId.WeaponDamage: case StatId.AttackSpeed: case StatId.MoveSpeed: case StatId.CombatMoney: case StatId.CharacterXp:
                case StatId.SkillXp: case StatId.SellValue: case StatId.EquipmentDropChance: case StatId.AutomationProduction:
                case StatId.SalvageYield: case StatId.MaterialCollection: case StatId.MiningProduction: case StatId.ManufacturingSpeed: case StatId.ResearchSpeed:
                    return Display.BonusPercent;
                case StatId.CritChance: case StatId.RobotAccuracy: case StatId.TrainingDiscount: case StatId.CraftingEfficiency: case StatId.EnhancementEfficiency: case StatId.RobotFireRate: case StatId.TargetRewards:
                    return Display.Percent;
                case StatId.CritDamage: return Display.Multiplier;
                case StatId.HealthRegen: return Display.Rate;
                case StatId.RarityWeighting: return Display.Percent;
                default: return Display.Flat;
            }
        }

        /// <summary>Human text for a final stat value, e.g. "+25.0%" (a x1.25 multiplier), "6.25%", "x1.50", "125", "2.5 /s".</summary>
        public static string Format(StatId id, double value)
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            switch (DisplayOf(id))
            {
                case Display.BonusPercent: return ((value - 1d) * 100d >= 0d ? "+" : "") + ((value - 1d) * 100d).ToString("0.##", c) + "%";
                case Display.Percent: return (value * 100d).ToString("0.##", c) + "%";
                case Display.Multiplier: return "x" + value.ToString("0.###", c);
                case Display.Rate: return value.ToString("0.##", c) + " /s";
                default: return value >= 1000d ? value.ToString("N0", c) : value.ToString("0.##", c);
            }
        }
    }

    /// <summary>Where a bonus comes from. Additive bonuses of one source add together; different sources MULTIPLY (see StatEngine).</summary>
    public enum BonusSource
    {
        Attribute = 0, Training, Skill, SkillMilestone, Talent,
        // reserved for future systems (the engine already accepts them through StatInputs.extra)
        Weapon, Armor, Accessory, Pet, Research, Collection, Achievement, Buff, Consumable, Dimension, ArenaMastery, Enhancement,
        // Phase 10 (appended)
        SetBonus, Mastery, Endgame, Title
    }

    /// <summary>
    /// Flat = added to the base before multipliers. Additive = a fraction (0.05 = +5%) added to the pool of its SOURCE; each pool then multiplies.
    /// Multiplier = a standalone multiplier layer (1 + sum of the bonuses sharing the layer name). Points = added after all multipliers (percentage points / flat result bonus).
    /// </summary>
    public enum BonusKind { Flat = 0, Additive = 1, Multiplier = 2, Points = 3 }

    /// <summary>One bonus as data (used by skill and talent definitions). category -1 = applies to every weapon.</summary>
    public readonly struct BonusSpec
    {
        public readonly StatId stat;
        public readonly BonusKind kind;
        public readonly double value;
        public readonly int category;

        public BonusSpec(StatId stat, BonusKind kind, double value, int category = -1)
        {
            this.stat = stat; this.kind = kind; this.value = value; this.category = category;
        }
    }

    /// <summary>One collected bonus, ready to evaluate.</summary>
    public struct StatBonus
    {
        public StatId stat;
        public BonusKind kind;
        public double value;
        public BonusSource source;
        public string name;      // shown in "bonus sources"
        public string layer;     // Multiplier kind: layer key
        public int category;     // -1 = any weapon

        public StatBonus(StatId stat, BonusKind kind, double value, BonusSource source, string name, string layer = null, int category = -1)
        {
            this.stat = stat; this.kind = kind; this.value = value; this.source = source; this.name = name; this.layer = layer; this.category = category;
        }
    }
}
