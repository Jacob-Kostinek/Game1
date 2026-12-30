using System;
using System.Collections.Generic;

namespace InfinityForge.Progression
{
    public enum SkillCategory { Combat = 0, Weapons, Survival, Economy, Automation, Gathering, Crafting, Exploration, Companions }

    /// <summary>
    /// Data for one skill. Skills are code-defined tables with STABLE ids (never rename an id); the save stores only id -> XP, so adding a skill later
    /// needs no save-format change. Future skills exist as locked entries (Active = false) and never receive XP until their system exists.
    /// </summary>
    public sealed class SkillDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public string Icon;
        public SkillCategory Category;
        public bool Active;
        public string XpSource;          // plain text shown in the UI
        public string UnlockHint;        // for locked skills
        public double BaseXp = 100d;     // XP from level 1 to 2
        public double Growth = 1.075d;   // XP per level grows by this factor each level
        public BonusSpec LevelBonus;     // value = per level; stat/kind/category as in BonusSpec
        public BonusSpec MilestoneBonus; // value = the unit; the total for a milestone = unit x weight (see SkillCatalog.MilestoneWeights)
        public string ContextBonusText;  // Phase 8: bonuses that are not engine stats (shown in the UI instead of the per-level line)
        public bool HasLevelBonus;
        public bool HasMilestoneBonus;

        private double[] cumulative;

        /// <summary>Total XP needed to reach <paramref name="level"/> (level 1 = 0). The table is built once per definition from BaseXp/Growth and the cap.</summary>
        public double CumulativeXp(int level, int cap)
        {
            EnsureTable(cap);
            if (level <= 1) return 0d;
            if (level >= cumulative.Length) return cumulative[cumulative.Length - 1];
            return cumulative[level];
        }

        public double XpToNext(int level, int cap)
        {
            if (level >= cap) return 0d;
            return Math.Round(BaseXp * Math.Pow(Growth, Math.Max(0, level - 1)));
        }

        public int LevelForXp(double xp, int cap)
        {
            EnsureTable(cap);
            int lo = 1, hi = cap;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (xp >= cumulative[mid]) lo = mid; else hi = mid - 1;
            }
            return lo;
        }

        private void EnsureTable(int cap)
        {
            if (cumulative != null && cumulative.Length == cap + 1) return;
            cumulative = new double[cap + 1];
            for (int L = 2; L <= cap; L++) cumulative[L] = cumulative[L - 1] + XpToNext(L - 1, cap);
        }
    }

    /// <summary>All 30 planned skills (23 active, 7 locked; Pet Training and Beast Mastery activated in Phase 10; Boss Hunting and Arena Mastery activated in Phase 8, seven gathering and crafting skills in Phase 9) plus the milestone schedule.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SkillCatalog
    {
        public static readonly int[] MilestoneLevels = { 5, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120 };
        /// <summary>Weight x unit = the milestone bonus (5% / 10% / 15% for a unit of 5%). Milestones at 50 and 100 are double, 120 is triple.</summary>
        public static readonly double[] MilestoneWeights = { 1, 1, 1, 1, 1, 2, 1, 1, 1, 1, 2, 1, 3 };

        private static List<SkillDefinition> list;
        private static Dictionary<string, SkillDefinition> byId;

        public static IReadOnlyList<SkillDefinition> All { get { Ensure(); return list; } }
        public static bool TryGet(string id, out SkillDefinition def) { Ensure(); return byId.TryGetValue(id ?? "", out def); }

        /// <summary>Sum of milestone weights reached at the given level.</summary>
        public static double MilestoneWeightAt(int level)
        {
            double w = 0d;
            for (int i = 0; i < MilestoneLevels.Length; i++) if (level >= MilestoneLevels[i]) w += MilestoneWeights[i];
            return w;
        }

        public static int NextMilestone(int level)
        {
            for (int i = 0; i < MilestoneLevels.Length; i++) if (MilestoneLevels[i] > level) return MilestoneLevels[i];
            return 0;
        }

        private static void Ensure()
        {
            if (list != null) return;
            list = new List<SkillDefinition>(32);
            byId = new Dictionary<string, SkillDefinition>(32);

            // ---------------- ACTIVE (12 from Phase 7, +2 from Phase 8 below) ----------------
            Add(Active("combat", "Combat", "Hitting enemies makes every weapon hit harder.", "combat", SkillCategory.Combat,
                "Damage dealt to enemies (share of enemy health removed, overkill ignored).", 120d, 1.075d,
                new BonusSpec(StatId.WeaponDamage, BonusKind.Additive, 0.005d), new BonusSpec(StatId.WeaponDamage, BonusKind.Additive, 0.04d)));
            Add(Active("slayer", "Slayer", "Killing enemies teaches you where the money is.", "combat", SkillCategory.Combat,
                "Enemy kills.", 80d, 1.075d,
                new BonusSpec(StatId.CombatMoney, BonusKind.Additive, 0.005d), new BonusSpec(StatId.CombatMoney, BonusKind.Additive, 0.03d)));
            Add(Active("pistol_mastery", "Pistol Mastery", "Damage dealt with pistols raises pistol damage; milestones add pistol attack speed.", "weapon", SkillCategory.Weapons,
                "Damage dealt with a pistol.", 100d, 1.075d,
                new BonusSpec(StatId.WeaponDamage, BonusKind.Additive, 0.005d, 0), new BonusSpec(StatId.AttackSpeed, BonusKind.Additive, 0.02d, 0)));
            Add(Active("smg_mastery", "SMG Mastery", "Damage dealt with submachine guns raises SMG damage; milestones add SMG attack speed.", "weapon", SkillCategory.Weapons,
                "Damage dealt with an SMG.", 100d, 1.075d,
                new BonusSpec(StatId.WeaponDamage, BonusKind.Additive, 0.005d, 1), new BonusSpec(StatId.AttackSpeed, BonusKind.Additive, 0.02d, 1)));
            Add(Active("assault_rifle_mastery", "Assault Rifle Mastery", "Damage dealt with assault rifles raises rifle damage; milestones add rifle attack speed.", "weapon", SkillCategory.Weapons,
                "Damage dealt with an assault rifle.", 100d, 1.075d,
                new BonusSpec(StatId.WeaponDamage, BonusKind.Additive, 0.005d, 2), new BonusSpec(StatId.AttackSpeed, BonusKind.Additive, 0.02d, 2)));
            Add(Active("endurance", "Endurance", "Surviving fights makes you tougher.", "heart", SkillCategory.Survival,
                "Time spent in combat with enemies nearby and the character alive.", 100d, 1.075d,
                new BonusSpec(StatId.MaxHealth, BonusKind.Additive, 0.005d), new BonusSpec(StatId.MaxHealth, BonusKind.Additive, 0.04d)));
            Add(Active("defense", "Defense", "Taking hits hardens you.", "shield", SkillCategory.Survival,
                "Damage taken (after reduction, capped by your health).", 100d, 1.075d,
                new BonusSpec(StatId.Defense, BonusKind.Additive, 0.005d), new BonusSpec(StatId.Defense, BonusKind.Additive, 0.04d)));
            Add(Active("agility", "Agility", "Running makes you faster.", "speed", SkillCategory.Survival,
                "Distance moved on foot while enemies are present (walking into walls gives nothing).", 100d, 1.075d,
                new BonusSpec(StatId.MoveSpeed, BonusKind.Additive, 0.003d), new BonusSpec(StatId.MoveSpeed, BonusKind.Additive, 0.02d)));
            Add(Active("recovery", "Recovery", "Recovering from damage speeds up healing.", "heal", SkillCategory.Survival,
                "Health actually regenerated.", 100d, 1.075d,
                new BonusSpec(StatId.HealthRegen, BonusKind.Additive, 0.01d), new BonusSpec(StatId.HealthRegen, BonusKind.Additive, 0.05d)));
            Add(Active("trading", "Trading", "Selling equipment raises what you get for it.", "coin", SkillCategory.Economy,
                "Equipment you really sell (more for rarer items).", 80d, 1.075d,
                new BonusSpec(StatId.SellValue, BonusKind.Additive, 0.005d), new BonusSpec(StatId.SellValue, BonusKind.Additive, 0.04d)));
            Add(Active("engineering", "Engineering", "Running the Shooting Range facility improves production.", "gear", SkillCategory.Automation,
                "Productive facility time (online and offline, from real settled production).", 100d, 1.075d,
                new BonusSpec(StatId.AutomationProduction, BonusKind.Additive, 0.005d), new BonusSpec(StatId.AutomationProduction, BonusKind.Additive, 0.04d)));
            Add(Active("robotics", "Robotics", "Productive robots become faster.", "robot", SkillCategory.Automation,
                "Robot-seconds of real production (online and offline).", 100d, 1.075d,
                new BonusSpec(StatId.RobotFireRate, BonusKind.Additive, 0.004d), new BonusSpec(StatId.RobotAccuracy, BonusKind.Points, 0.004d)));

            // Phase 8: activated. Boss Hunting's bonus is a CONTEXT bonus (damage against bosses and minibosses only, applied by the boss encounter), not a global stat.
            var bossHunting = Active("boss_hunting", "Boss Hunting", "Completing boss encounters makes you better at fighting bosses and minibosses.", "burst", SkillCategory.Combat,
                "Completed boss encounters (more for the first clear) and defeated minibosses.", 100d, 1.075d,
                new BonusSpec(StatId.WeaponDamage, BonusKind.Additive, 0d), new BonusSpec(StatId.WeaponDamage, BonusKind.Additive, 0d));
            bossHunting.HasLevelBonus = false; bossHunting.HasMilestoneBonus = false;
            bossHunting.ContextBonusText = "+0.4% damage against bosses and minibosses per level, plus milestone bonuses. Only applies against bosses and minibosses.";
            Add(bossHunting);
            Add(Active("salvaging", "Salvaging", "Salvaging equipment recovers more materials.", "gear", SkillCategory.Gathering,
                "Equipment you really salvage (more for rarer items).", 100d, 1.075d,
                new BonusSpec(StatId.SalvageYield, BonusKind.Additive, 0.005d), new BonusSpec(StatId.SalvageYield, BonusKind.Additive, 0.04d)));
            Add(Active("scavenging", "Scavenging", "Picking up materials from fallen enemies yields more.", "target", SkillCategory.Gathering,
                "Material units really picked up from combat drops.", 100d, 1.075d,
                new BonusSpec(StatId.MaterialCollection, BonusKind.Additive, 0.004d), new BonusSpec(StatId.MaterialCollection, BonusKind.Additive, 0.03d)));
            Add(Active("mining", "Mining", "Mining operations produce more.", "gear", SkillCategory.Gathering,
                "Units really mined (online and from settled offline production).", 100d, 1.075d,
                new BonusSpec(StatId.MiningProduction, BonusKind.Additive, 0.005d), new BonusSpec(StatId.MiningProduction, BonusKind.Additive, 0.04d)));
            Add(Active("crafting", "Crafting", "Crafting costs fewer materials and money.", "gear", SkillCategory.Crafting,
                "Items you really craft.", 100d, 1.075d,
                new BonusSpec(StatId.CraftingEfficiency, BonusKind.Additive, 0.003d), new BonusSpec(StatId.CraftingEfficiency, BonusKind.Additive, 0.02d)));
            Add(Active("smithing", "Smithing", "Enhancing equipment costs less.", "gear", SkillCategory.Crafting,
                "Successful enhancement steps.", 100d, 1.075d,
                new BonusSpec(StatId.EnhancementEfficiency, BonusKind.Additive, 0.003d), new BonusSpec(StatId.EnhancementEfficiency, BonusKind.Additive, 0.02d)));
            Add(Active("manufacturing", "Manufacturing", "Machines work faster.", "gear", SkillCategory.Crafting,
                "Completed machine cycles (online and settled offline).", 100d, 1.075d,
                new BonusSpec(StatId.ManufacturingSpeed, BonusKind.Additive, 0.004d), new BonusSpec(StatId.ManufacturingSpeed, BonusKind.Additive, 0.03d)));
            Add(Active("research", "Research", "Research completes faster.", "gear", SkillCategory.Crafting,
                "Research time really spent on active research.", 100d, 1.075d,
                new BonusSpec(StatId.ResearchSpeed, BonusKind.Additive, 0.004d), new BonusSpec(StatId.ResearchSpeed, BonusKind.Additive, 0.03d)));
            Add(Active("arena_mastery", "Arena Mastery", "Every point of arena mastery you earn also trains this global skill.", "target", SkillCategory.Exploration,
                "Arena mastery XP earned from kills, elites, rares, minibosses and bosses in any arena.", 100d, 1.075d,
                new BonusSpec(StatId.CombatMoney, BonusKind.Additive, 0.002d), new BonusSpec(StatId.CombatMoney, BonusKind.Additive, 0.02d)));

            // ---------------- FUTURE (16) - locked, no XP until their systems exist ----------------
            Future("shotgun_mastery", "Shotgun Mastery", SkillCategory.Weapons, "Needs shotgun weapons.");
            Future("sniper_mastery", "Sniper Mastery", SkillCategory.Weapons, "Needs sniper weapons.");
            Future("heavy_weapons_mastery", "Heavy Weapons Mastery", SkillCategory.Weapons, "Needs heavy weapons.");
            Future("energy_weapons_mastery", "Energy Weapons Mastery", SkillCategory.Weapons, "Needs energy weapons.");
            Future("extraction", "Extraction", SkillCategory.Gathering, "Needs resource extraction (Phase 9).");
            Future("exploration", "Exploration", SkillCategory.Exploration, "Needs additional arenas (Phase 8).");
            Future("dimensional_mastery", "Dimensional Mastery", SkillCategory.Exploration, "Needs dimensions (Phase 8).");
            // Phase 10: activated. Both are CONTEXT skills: their effects are applied by the pet system (PetState/PetInstance.Potency), not as global stats.
            var petTraining = Active("pet_training", "Pet Training", "Training your active pets makes them level faster.", "pets", SkillCategory.Companions,
                "Pet experience earned by active pets from real kills (not from menus or swapping).", 100d, 1.075d,
                new BonusSpec(StatId.CharacterXp, BonusKind.Additive, 0d), new BonusSpec(StatId.CharacterXp, BonusKind.Additive, 0d));
            petTraining.HasLevelBonus = false; petTraining.HasMilestoneBonus = false;
            petTraining.ContextBonusText = "+0.5% pet experience per level. Only affects pets.";
            Add(petTraining);
            var beastMastery = Active("beast_mastery", "Beast Mastery", "Fighting alongside pets strengthens the bond and their passive bonuses.", "pets", SkillCategory.Companions,
                "Kills and boss encounters while at least one pet is active.", 100d, 1.075d,
                new BonusSpec(StatId.CharacterXp, BonusKind.Additive, 0d), new BonusSpec(StatId.CharacterXp, BonusKind.Additive, 0d));
            beastMastery.HasLevelBonus = false; beastMastery.HasMilestoneBonus = false;
            beastMastery.ContextBonusText = "+0.3% strength of all active pet bonuses per level. Only affects pets.";
            Add(beastMastery);
        }

        private static SkillDefinition Active(string id, string name, string desc, string icon, SkillCategory cat, string source, double baseXp, double growth, BonusSpec level, BonusSpec milestone)
        {
            return new SkillDefinition { Id = id, Name = name, Description = desc, Icon = icon, Category = cat, Active = true, XpSource = source, BaseXp = baseXp, Growth = growth,
                LevelBonus = level, MilestoneBonus = milestone, HasLevelBonus = true, HasMilestoneBonus = true };
        }

        private static void Future(string id, string name, SkillCategory cat, string hint)
        {
            Add(new SkillDefinition { Id = id, Name = name, Description = "Locked. This skill arrives with a later system.", Icon = "lock", Category = cat, Active = false, UnlockHint = hint, XpSource = "None yet." });
        }

        private static void Add(SkillDefinition d) { list.Add(d); byId[d.Id] = d; }
    }
}
