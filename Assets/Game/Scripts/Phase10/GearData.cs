using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;

namespace InfinityForge.Extended
{
    /// <summary>The ten equipment slots. The two weapon slots hold WeaponInstance objects (EquipmentSlots); the other eight hold GearInstance objects (GearRuntime).</summary>
    public enum GearSlot { PrimaryWeapon = 0, SecondaryWeapon, Helmet, Chestplate, Gloves, Leggings, Boots, Amulet, Ring1, Ring2 }

    public enum GearType { Helmet = 0, Chestplate, Gloves, Leggings, Boots, Amulet, Ring }

    /// <summary>One stat line of a piece of gear. The value is the item-level-1, rank-0 value; GearMath scales it. Negative values are trade-offs.</summary>
    [Serializable] public struct GearLine
    {
        public StatId stat; public BonusKind kind; public double baseValue;
        public GearLine(StatId stat, BonusKind kind, double baseValue) { this.stat = stat; this.kind = kind; this.baseValue = baseValue; }
    }

    public sealed class GearDef
    {
        public string id, name, description, setId, visual;
        public GearType type;
        public GearLine[] primary = new GearLine[0];     // always present on every instance
        public GearLine[] pool = new GearLine[0];        // random extra lines are picked from here
        public GearLine[] tradeoff = new GearLine[0];    // fixed drawbacks (accessories)
        public int minArena, maxArena = 99;              // arena index range where it can drop
    }

    public sealed class SetBonusDef { public int pieces; public string text; public BonusSpec[] bonuses; }

    public sealed class GearSetDef
    {
        public string id, name, description; public UnityEngine.Color color; public int minArena, maxArena;
        public List<SetBonusDef> bonuses = new List<SetBonusDef>();
        public List<string> pieceIds = new List<string>();
    }

    /// <summary>All tunable gear numbers in one place (provisional; Phase 11 balances them).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GearConfig
    {
        public static readonly double[] RarityMultiplier = { 1d, 1.5d, 2.3d, 3.4d, 5.0d, 7.5d, 11d };
        public static readonly int[] LineCount = { 2, 2, 3, 3, 4, 4, 5 };           // primary + random pool lines
        public const double LevelGrowth = 0.05d;                                     // +5 % per item level above 1
        /// <summary>Phase 11: FLAT gear stats (health, defence) keep growing linearly up to this item level (existing items are unchanged) and then geometrically.
        /// Weapons grow 10 % per item level, so without this armour health could not follow enemy damage in the 270-item-level world.</summary>
        public const int FlatGeometricFrom = 100; public const double FlatGeometricGrowth = 1.045d;
        public const double RollMin = 0.8d, RollMax = 1.2d;                          // roll quality 0..1 maps to x0.8 .. x1.2
        public const int EnhancementCap = 15; public const double EnhancementPerRank = 0.05d;
        public static readonly double[] SellBase = { 8d, 24d, 80d, 400d, 4000d, 40000d, 800000d };
        public const double SellLevelGrowth = 0.05d;
        public const double ShopBuyMultiplier = 6d;                                  // buying costs at least 6x the sale value, so buy-and-sell can never profit
        public const double EnhancementSalvageRefund = 0.30d;
        /// <summary>Per-source cap on the SUM of additive bonuses to one stat (each source is its own multiplicative pool in the stat engine).</summary>
        public static double AdditiveCap(BonusSource source, StatId stat)
        {
            switch (source)
            {
                case BonusSource.Armor: return 0.60d;
                case BonusSource.Accessory: return 0.60d;
                case BonusSource.SetBonus: return 0.50d;
                case BonusSource.Pet: return 0.40d;
                case BonusSource.Collection: return 0.30d;
                case BonusSource.Achievement: return 0.30d;
                case BonusSource.Consumable: return 0.30d;
                case BonusSource.Endgame: return 0.25d;
                default: return 1d;
            }
        }
    }

    public static class GearMath
    {
        public static double Rarity(InfinityForge.Weapons.Rarity r) { return GearConfig.RarityMultiplier[Math.Max(0, Math.Min(6, (int)r))]; }
        /// <summary>Linear level factor (+5 % per item level). Used for percentage-style lines and by Level() below the geometric threshold.</summary>
        public static double LinearLevel(int itemLevel) { return 1d + GearConfig.LevelGrowth * Math.Max(0, itemLevel - 1); }
        /// <summary>Level factor of FLAT lines: linear up to FlatGeometricFrom, then x1.045 per item level (item levels 1..100 are exactly as before).</summary>
        public static double Level(int itemLevel)
        {
            if (itemLevel <= GearConfig.FlatGeometricFrom) return LinearLevel(itemLevel);
            return LinearLevel(GearConfig.FlatGeometricFrom) * Math.Pow(GearConfig.FlatGeometricGrowth, itemLevel - GearConfig.FlatGeometricFrom);
        }
        public static double Roll(double q) { return GearConfig.RollMin + (GearConfig.RollMax - GearConfig.RollMin) * Math.Max(0d, Math.Min(1d, q)); }
        public static double Enhance(int rank) { return 1d + GearConfig.EnhancementPerRank * Math.Max(0, Math.Min(GearConfig.EnhancementCap, rank)); }

        /// <summary>Final value of a line. Percent-style kinds (Additive, Points) scale less with level so they cannot run away: level growth is square-rooted for them.</summary>
        public static double Value(GearLine l, InfinityForge.Weapons.Rarity rarity, int itemLevel, double roll, int rank)
        {
            double lvl = l.kind == BonusKind.Flat ? Level(itemLevel) : 1d + (LinearLevel(itemLevel) - 1d) * 0.5d;
            double rar = l.kind == BonusKind.Flat ? Rarity(rarity) : 1d + (Rarity(rarity) - 1d) * 0.55d;
            return l.baseValue * lvl * rar * Roll(roll) * Enhance(rank);
        }

        public static double SellValue(InfinityForge.Weapons.Rarity r, int level) { return GearConfig.SellBase[(int)r] * (1d + GearConfig.SellLevelGrowth * Math.Max(0, level - 1)); }

        public static double EnhanceMoney(InfinityForge.Weapons.Rarity r, int toRank) { return 300d * Math.Pow(1.42d, toRank - 1) * (1d + (int)r * 1.2d); }
        public static long EnhanceScrap(InfinityForge.Weapons.Rarity r, int toRank) { return 6L * toRank * (1 + (int)r); }
    }

    public sealed class GearInstance
    {
        public string Id { get; }
        public string DefinitionId { get; }
        public InfinityForge.Weapons.Rarity Rarity { get; }
        public int ItemLevel { get; }
        public double RollQuality { get; }
        public int EnhancementRank { get; private set; }
        public GearLine[] Lines { get; }           // the lines this instance rolled (base values)

        public GearInstance(string id, string definitionId, InfinityForge.Weapons.Rarity rarity, int itemLevel, double roll, GearLine[] lines, int rank = 0)
        {
            Id = id; DefinitionId = definitionId; Rarity = rarity; ItemLevel = Math.Max(1, itemLevel); RollQuality = Math.Max(0d, Math.Min(1d, roll)); Lines = lines ?? new GearLine[0];
            EnhancementRank = Math.Max(0, Math.Min(GearConfig.EnhancementCap, rank));
        }
        public void SetEnhancementRank(int r) { EnhancementRank = Math.Max(0, Math.Min(GearConfig.EnhancementCap, r)); }
        public GearDef Definition { get { GearCatalog.TryGet(DefinitionId, out GearDef d); return d; } }
        public GearType Type { get { GearDef d = Definition; return d != null ? d.type : GearType.Helmet; } }
        public double LineValue(int i) { return GearMath.Value(Lines[i], Rarity, ItemLevel, RollQuality, EnhancementRank); }
        public double SellValue { get { return GearMath.SellValue(Rarity, ItemLevel); } }
        public string SetId { get { GearDef d = Definition; return d != null ? d.setId : null; } }
        public string DisplayName { get { GearDef d = Definition; return d != null ? d.name : DefinitionId; } }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GearCatalog
    {
        private static List<GearDef> list; private static Dictionary<string, GearDef> byId; private static List<GearSetDef> sets; private static Dictionary<string, GearSetDef> setById;
        public static IReadOnlyList<GearDef> All { get { Ensure(); return list; } }
        public static IReadOnlyList<GearSetDef> Sets { get { Ensure(); return sets; } }
        public static bool TryGet(string id, out GearDef d) { Ensure(); d = null; return id != null && byId.TryGetValue(id, out d); }
        public static bool TryGetSet(string id, out GearSetDef s) { Ensure(); s = null; return id != null && setById.TryGetValue(id, out s); }

        public static string TypeName(GearType t)
        {
            switch (t) { case GearType.Chestplate: return "Chestplate"; default: return t.ToString(); }
        }
        public static bool IsArmor(GearType t) { return t != GearType.Amulet && t != GearType.Ring; }
        public static string TypeIcon(GearType t) { return t == GearType.Amulet || t == GearType.Ring ? "star" : "shield"; }

        private static GearLine L(StatId s, BonusKind k, double v) { return new GearLine(s, k, v); }

        private static readonly GearLine[] HelmetPool = { L(StatId.CritChance, BonusKind.Points, 0.01), L(StatId.CharacterXp, BonusKind.Additive, 0.03), L(StatId.RarityWeighting, BonusKind.Flat, 0.02), L(StatId.SkillXp, BonusKind.Additive, 0.03) };
        private static readonly GearLine[] ChestPool = { L(StatId.HealthRegen, BonusKind.Flat, 0.4), L(StatId.MaxHealth, BonusKind.Additive, 0.03), L(StatId.Defense, BonusKind.Flat, 5), L(StatId.CombatMoney, BonusKind.Additive, 0.02) };
        private static readonly GearLine[] GlovePool = { L(StatId.CritChance, BonusKind.Points, 0.01), L(StatId.CritDamage, BonusKind.Flat, 0.06), L(StatId.Defense, BonusKind.Flat, 3), L(StatId.WeaponDamage, BonusKind.Additive, 0.02) };
        private static readonly GearLine[] LegPool = { L(StatId.MoveSpeed, BonusKind.Additive, 0.02), L(StatId.HealthRegen, BonusKind.Flat, 0.3), L(StatId.MaterialCollection, BonusKind.Additive, 0.03), L(StatId.MaxHealth, BonusKind.Additive, 0.02) };
        private static readonly GearLine[] BootPool = { L(StatId.MaxHealth, BonusKind.Flat, 20), L(StatId.AttackSpeed, BonusKind.Additive, 0.015), L(StatId.EquipmentDropChance, BonusKind.Additive, 0.03), L(StatId.HealthRegen, BonusKind.Flat, 0.2) };
        private static readonly GearLine[] AmuletPool = { L(StatId.CritDamage, BonusKind.Flat, 0.08), L(StatId.CharacterXp, BonusKind.Additive, 0.04), L(StatId.SkillXp, BonusKind.Additive, 0.04), L(StatId.CombatMoney, BonusKind.Additive, 0.04),
            L(StatId.RarityWeighting, BonusKind.Flat, 0.03), L(StatId.MaterialCollection, BonusKind.Additive, 0.04), L(StatId.AutomationProduction, BonusKind.Additive, 0.04), L(StatId.HealthRegen, BonusKind.Flat, 0.3), L(StatId.EquipmentDropChance, BonusKind.Additive, 0.04) };
        private static readonly GearLine[] RingPool = { L(StatId.CritChance, BonusKind.Points, 0.012), L(StatId.WeaponDamage, BonusKind.Additive, 0.02), L(StatId.AttackSpeed, BonusKind.Additive, 0.015), L(StatId.CombatMoney, BonusKind.Additive, 0.025), L(StatId.CharacterXp, BonusKind.Additive, 0.025),
            L(StatId.MoveSpeed, BonusKind.Additive, 0.02), L(StatId.AutomationProduction, BonusKind.Additive, 0.025), L(StatId.MaxHealth, BonusKind.Flat, 18), L(StatId.EquipmentDropChance, BonusKind.Additive, 0.025) };

        private static GearLine[] Primary(GearType t)
        {
            switch (t)
            {
                case GearType.Helmet: return new[] { L(StatId.MaxHealth, BonusKind.Flat, 30), L(StatId.Defense, BonusKind.Flat, 6) };
                case GearType.Chestplate: return new[] { L(StatId.MaxHealth, BonusKind.Flat, 70), L(StatId.Defense, BonusKind.Flat, 12) };
                case GearType.Gloves: return new[] { L(StatId.WeaponDamage, BonusKind.Additive, 0.03), L(StatId.AttackSpeed, BonusKind.Additive, 0.02) };
                case GearType.Leggings: return new[] { L(StatId.MaxHealth, BonusKind.Flat, 45), L(StatId.Defense, BonusKind.Flat, 8) };
                case GearType.Boots: return new[] { L(StatId.MoveSpeed, BonusKind.Additive, 0.04), L(StatId.Defense, BonusKind.Flat, 3) };
                default: return new GearLine[0];
            }
        }
        private static GearLine[] PoolOf(GearType t)
        {
            switch (t) { case GearType.Helmet: return HelmetPool; case GearType.Chestplate: return ChestPool; case GearType.Gloves: return GlovePool; case GearType.Leggings: return LegPool; case GearType.Boots: return BootPool; case GearType.Amulet: return AmuletPool; default: return RingPool; }
        }

        private static void Ensure()
        {
            if (list != null) return;
            list = new List<GearDef>(); byId = new Dictionary<string, GearDef>(); sets = new List<GearSetDef>(); setById = new Dictionary<string, GearSetDef>();

            // ---- sets (only dimensions that are playable today: the 8 Grasslands arenas, index 0..7) ----
            Set("explorer", "Explorer", "Light gear for travellers who farm everywhere.", 0.45f, 0.80f, 0.95f, 0, 3,
                B(2, "Movement speed +6%", S(StatId.MoveSpeed, BonusKind.Additive, 0.06)), B(3, "Material collection +10%", S(StatId.MaterialCollection, BonusKind.Additive, 0.10)),
                B(5, "Equipment drop chance +15%, movement speed +6%", S(StatId.EquipmentDropChance, BonusKind.Additive, 0.15), S(StatId.MoveSpeed, BonusKind.Additive, 0.06)));
            Set("vanguard", "Vanguard", "Heavy plating for those who hold the line.", 0.55f, 0.65f, 0.95f, 1, 4,
                B(2, "Defense rating +25", S(StatId.Defense, BonusKind.Flat, 25)), B(3, "Maximum health +10%", S(StatId.MaxHealth, BonusKind.Additive, 0.10)),
                B(5, "Defense rating +40, health regeneration +1/s", S(StatId.Defense, BonusKind.Flat, 40), S(StatId.HealthRegen, BonusKind.Flat, 1d)));
            Set("berserker", "Berserker", "Offensive gear that trades safety for damage.", 0.95f, 0.30f, 0.25f, 2, 5,
                B(2, "Weapon damage +6%", S(StatId.WeaponDamage, BonusKind.Additive, 0.06)), B(3, "Attack speed +8%", S(StatId.AttackSpeed, BonusKind.Additive, 0.08)),
                B(5, "Critical damage +0.4, weapon damage +10%", S(StatId.CritDamage, BonusKind.Flat, 0.4), S(StatId.WeaponDamage, BonusKind.Additive, 0.10)));
            Set("industrial_engineer", "Industrial Engineer", "Protective work gear that improves your facilities.", 0.95f, 0.70f, 0.20f, 3, 6,
                B(2, "Mining production +8%", S(StatId.MiningProduction, BonusKind.Additive, 0.08)), B(3, "Manufacturing speed +8%", S(StatId.ManufacturingSpeed, BonusKind.Additive, 0.08)),
                B(5, "Automation production +15%, research speed +10%", S(StatId.AutomationProduction, BonusKind.Additive, 0.15), S(StatId.ResearchSpeed, BonusKind.Additive, 0.10)));
            Set("treasure_hunter", "Treasure Hunter", "Gear for people who live off loot.", 0.95f, 0.80f, 0.25f, 4, 7,
                B(2, "Combat money +8%", S(StatId.CombatMoney, BonusKind.Additive, 0.08)), B(3, "Rarity weighting +0.05", S(StatId.RarityWeighting, BonusKind.Flat, 0.05)),
                B(5, "Equipment drop chance +20%, combat money +10%", S(StatId.EquipmentDropChance, BonusKind.Additive, 0.20), S(StatId.CombatMoney, BonusKind.Additive, 0.10)));
            Set("crystal_guardian", "Crystal Guardian", "Crystal-studded armour from the deepest grove.", 0.55f, 0.35f, 0.95f, 5, 7,
                B(2, "Maximum health +8%", S(StatId.MaxHealth, BonusKind.Additive, 0.08)), B(3, "Defense rating +30", S(StatId.Defense, BonusKind.Flat, 30)),
                B(5, "Critical chance +8 points, weapon damage +8%, maximum health +10%", S(StatId.CritChance, BonusKind.Points, 0.08), S(StatId.WeaponDamage, BonusKind.Additive, 0.08), S(StatId.MaxHealth, BonusKind.Additive, 0.10)));

            // ---- Phase 11 dimension sets: each drops from the first arena of its dimension onwards (the standard armour and all accessories still drop everywhere) ----
            DimSet("scrap_wanderer", "Scrap Wanderer", "Patched-together armour from the wastes.", .62f, .45f, .30f, "wasteland",
                B(2, "Defense rating +60", S(StatId.Defense, BonusKind.Flat, 60)), B(3, "Material collection +12%", S(StatId.MaterialCollection, BonusKind.Additive, 0.12)),
                B(5, "Maximum health +12%, health regeneration +3/s", S(StatId.MaxHealth, BonusKind.Additive, 0.12), S(StatId.HealthRegen, BonusKind.Flat, 3d)));
            DimSet("dune_strider", "Dune Strider", "Light wrappings for crossing the dunes.", .85f, .70f, .38f, "forgotten_sands",
                B(2, "Movement speed +8%", S(StatId.MoveSpeed, BonusKind.Additive, 0.08)), B(3, "Combat money +10%", S(StatId.CombatMoney, BonusKind.Additive, 0.10)),
                B(5, "Critical damage +0.5, movement speed +8%", S(StatId.CritDamage, BonusKind.Flat, 0.5), S(StatId.MoveSpeed, BonusKind.Additive, 0.08)));
            DimSet("frostguard", "Frostguard", "Thick plates rimed with ice.", .55f, .78f, .92f, "frozen_realm",
                B(2, "Defense rating +90", S(StatId.Defense, BonusKind.Flat, 90)), B(3, "Maximum health +12%", S(StatId.MaxHealth, BonusKind.Additive, 0.12)),
                B(5, "Defense rating +120, health regeneration +3/s", S(StatId.Defense, BonusKind.Flat, 120), S(StatId.HealthRegen, BonusKind.Flat, 3d)));
            DimSet("emberforged", "Emberforged", "Armour quenched in lava.", .95f, .42f, .18f, "inferno",
                B(2, "Weapon damage +8%", S(StatId.WeaponDamage, BonusKind.Additive, 0.08)), B(3, "Attack speed +10%", S(StatId.AttackSpeed, BonusKind.Additive, 0.10)),
                B(5, "Critical damage +0.6, weapon damage +12%", S(StatId.CritDamage, BonusKind.Flat, 0.6), S(StatId.WeaponDamage, BonusKind.Additive, 0.12)));
            DimSet("circuit_runner", "Circuit Runner", "Conductive plating that speeds up your facilities.", .25f, .85f, .90f, "cyberworld",
                B(2, "Automation production +10%", S(StatId.AutomationProduction, BonusKind.Additive, 0.10)), B(3, "Research speed +10%", S(StatId.ResearchSpeed, BonusKind.Additive, 0.10)),
                B(5, "Manufacturing speed +15%, mining production +15%", S(StatId.ManufacturingSpeed, BonusKind.Additive, 0.15), S(StatId.MiningProduction, BonusKind.Additive, 0.15)));
            DimSet("voidwalker", "Voidwalker", "Dark plates that bend the light.", .55f, .35f, .80f, "void",
                B(2, "Critical chance +6 points", S(StatId.CritChance, BonusKind.Points, 0.06)), B(3, "Critical damage +0.3", S(StatId.CritDamage, BonusKind.Flat, 0.3)),
                B(5, "Critical chance +10 points, weapon damage +10%, movement speed +6%", S(StatId.CritChance, BonusKind.Points, 0.10), S(StatId.WeaponDamage, BonusKind.Additive, 0.10), S(StatId.MoveSpeed, BonusKind.Additive, 0.06)));
            DimSet("radiant_regalia", "Radiant Regalia", "Gilded armour of the highest realm.", .98f, .88f, .50f, "celestial_realm",
                B(2, "Rarity weighting +0.06", S(StatId.RarityWeighting, BonusKind.Flat, 0.06)), B(3, "Equipment drop chance +20%", S(StatId.EquipmentDropChance, BonusKind.Additive, 0.20)),
                B(5, "Character XP +15%, skill XP +15%, combat money +12%", S(StatId.CharacterXp, BonusKind.Additive, 0.15), S(StatId.SkillXp, BonusKind.Additive, 0.15), S(StatId.CombatMoney, BonusKind.Additive, 0.12)));

            // ---- set armour: 5 pieces per set ----
            foreach (GearSetDef set in sets)
                foreach (GearType t in new[] { GearType.Helmet, GearType.Chestplate, GearType.Gloves, GearType.Leggings, GearType.Boots })
                {
                    string id = set.id + "_" + t.ToString().ToLowerInvariant();
                    Add(new GearDef { id = id, name = set.name + " " + TypeName(t), type = t, setId = set.id, minArena = set.minArena, maxArena = set.maxArena, visual = set.id, description = set.name + " set piece." });
                    set.pieceIds.Add(id);
                }
            // ---- standard (non-set) armour: drops in every arena, so non-set gear is never useless ----
            foreach (GearType t in new[] { GearType.Helmet, GearType.Chestplate, GearType.Gloves, GearType.Leggings, GearType.Boots })
                Add(new GearDef { id = "standard_" + t.ToString().ToLowerInvariant(), name = "Standard " + TypeName(t), type = t, visual = "standard", description = "Plain, reliable armour." });

            // ---- amulets and rings: each has a specialty and a trade-off ----
            Acc("amulet_vigor", "Amulet of Vigor", GearType.Amulet, "Toughness at the cost of speed.", new[] { L(StatId.MaxHealth, BonusKind.Flat, 40), L(StatId.HealthRegen, BonusKind.Flat, 0.5) }, new[] { L(StatId.MoveSpeed, BonusKind.Additive, -0.02) }, 0, 99);
            Acc("amulet_fury", "Amulet of Fury", GearType.Amulet, "Raw damage, fragile body.", new[] { L(StatId.WeaponDamage, BonusKind.Additive, 0.05), L(StatId.CritDamage, BonusKind.Flat, 0.1) }, new[] { L(StatId.MaxHealth, BonusKind.Additive, -0.04) }, 1, 99);
            Acc("amulet_scholar", "Amulet of the Scholar", GearType.Amulet, "Learn faster, hit softer.", new[] { L(StatId.CharacterXp, BonusKind.Additive, 0.06), L(StatId.SkillXp, BonusKind.Additive, 0.06) }, new[] { L(StatId.WeaponDamage, BonusKind.Additive, -0.03) }, 0, 99);
            Acc("amulet_prospector", "Prospector's Amulet", GearType.Amulet, "Better yields, slower feet.", new[] { L(StatId.MaterialCollection, BonusKind.Additive, 0.06), L(StatId.MiningProduction, BonusKind.Additive, 0.05) }, new[] { L(StatId.MoveSpeed, BonusKind.Additive, -0.03) }, 2, 99);
            Acc("amulet_automaton", "Automaton Amulet", GearType.Amulet, "Boosts facility output, weakens you.", new[] { L(StatId.AutomationProduction, BonusKind.Additive, 0.07), L(StatId.ManufacturingSpeed, BonusKind.Additive, 0.04) }, new[] { L(StatId.CritChance, BonusKind.Points, -0.02) }, 3, 99);
            Acc("amulet_fortune", "Amulet of Fortune", GearType.Amulet, "Luck of the draw.", new[] { L(StatId.RarityWeighting, BonusKind.Flat, 0.06), L(StatId.EquipmentDropChance, BonusKind.Additive, 0.06) }, new[] { L(StatId.Defense, BonusKind.Flat, -4) }, 2, 99);
            Acc("ring_precision", "Ring of Precision", GearType.Ring, "Sharper eyes.", new[] { L(StatId.CritChance, BonusKind.Points, 0.02) }, new[] { L(StatId.AttackSpeed, BonusKind.Additive, -0.01) }, 0, 99);
            Acc("ring_might", "Ring of Might", GearType.Ring, "Harder hits.", new[] { L(StatId.WeaponDamage, BonusKind.Additive, 0.04) }, new[] { L(StatId.MaxHealth, BonusKind.Additive, -0.03) }, 0, 99);
            Acc("ring_haste", "Ring of Haste", GearType.Ring, "Faster trigger finger.", new[] { L(StatId.AttackSpeed, BonusKind.Additive, 0.03) }, new[] { L(StatId.Defense, BonusKind.Flat, -4) }, 1, 99);
            Acc("ring_fortune", "Ring of Fortune", GearType.Ring, "Money follows you.", new[] { L(StatId.CombatMoney, BonusKind.Additive, 0.05) }, new[] { L(StatId.MoveSpeed, BonusKind.Additive, -0.02) }, 1, 99);
            Acc("ring_insight", "Ring of Insight", GearType.Ring, "Experience comes quicker.", new[] { L(StatId.CharacterXp, BonusKind.Additive, 0.05) }, new[] { L(StatId.CombatMoney, BonusKind.Additive, -0.02) }, 0, 99);
            Acc("ring_vitality", "Ring of Vitality", GearType.Ring, "Endurance.", new[] { L(StatId.MaxHealth, BonusKind.Flat, 30), L(StatId.HealthRegen, BonusKind.Flat, 0.3) }, new[] { L(StatId.WeaponDamage, BonusKind.Additive, -0.02) }, 0, 99);
            Acc("ring_industry", "Ring of Industry", GearType.Ring, "Faster facilities.", new[] { L(StatId.AutomationProduction, BonusKind.Additive, 0.04), L(StatId.MaterialCollection, BonusKind.Additive, 0.03) }, new[] { L(StatId.CritDamage, BonusKind.Flat, -0.05) }, 3, 99);
            Acc("ring_swiftness", "Ring of Swiftness", GearType.Ring, "Light on your feet.", new[] { L(StatId.MoveSpeed, BonusKind.Additive, 0.04) }, new[] { L(StatId.Defense, BonusKind.Flat, -3) }, 0, 99);
        }

        private static BonusSpec S(StatId s, BonusKind k, double v) { return new BonusSpec(s, k, v); }
        private static SetBonusDef B(int pieces, string text, params BonusSpec[] bonuses) { return new SetBonusDef { pieces = pieces, text = text, bonuses = bonuses }; }
        private static void Set(string id, string name, string desc, float r, float g, float b, int minArena, int maxArena, params SetBonusDef[] bonuses)
        {
            var s = new GearSetDef { id = id, name = name, description = desc, color = new UnityEngine.Color(r, g, b), minArena = minArena, maxArena = maxArena };
            s.bonuses.AddRange(bonuses); sets.Add(s); setById[id] = s;
        }
        private static void Add(GearDef d) { d.primary = Primary(d.type); d.pool = PoolOf(d.type); list.Add(d); byId[d.id] = d; }
        private static void DimSet(string id, string name, string desc, float r, float g, float b, string dimensionId, params SetBonusDef[] bonuses)
        {
            int first = InfinityForge.World.WorldCatalog.ArenasOf(dimensionId).Count > 0 ? InfinityForge.World.WorldCatalog.ArenasOf(dimensionId)[0].index : 8;
            Set(id, name, desc, r, g, b, first, 99, bonuses);
        }
        private static void Acc(string id, string name, GearType t, string desc, GearLine[] primary, GearLine[] tradeoff, int minArena, int maxArena)
        {
            var d = new GearDef { id = id, name = name, type = t, description = desc, primary = primary, tradeoff = tradeoff, pool = PoolOf(t), minArena = minArena, maxArena = maxArena, visual = "accessory" };
            list.Add(d); byId[d.id] = d;
        }
    }

    /// <summary>Creates gear. Overall drop chance, category, type, set, rarity, item level and rolls are SEPARATE steps (see GearLoot).</summary>
    public static class GearGenerator
    {
        public static GearInstance Generate(GearDef def, InfinityForge.Weapons.Rarity rarity, int itemLevel, double roll, IRandomSource rng)
        {
            int wanted = GearConfig.LineCount[(int)rarity];
            var lines = new List<GearLine>(def.primary);
            var pool = new List<GearLine>(def.pool);
            // remove pool entries that duplicate a primary stat so a piece never lists the same stat twice
            for (int i = pool.Count - 1; i >= 0; i--) foreach (GearLine p in def.primary) if (p.stat == pool[i].stat && p.kind == pool[i].kind) { pool.RemoveAt(i); break; }
            while (lines.Count < wanted && pool.Count > 0)
            {
                int k = Math.Min(pool.Count - 1, (int)(rng.NextDouble() * pool.Count));
                lines.Add(pool[k]); pool.RemoveAt(k);
            }
            lines.AddRange(def.tradeoff);
            return new GearInstance(Guid.NewGuid().ToString("N"), def.id, rarity, itemLevel, roll, lines.ToArray());
        }
        public static GearInstance GenerateRandom(GearDef def, InfinityForge.Weapons.Rarity rarity, int itemLevel, IRandomSource rng) { return Generate(def, rarity, itemLevel, rng.NextDouble(), rng); }
    }
}
