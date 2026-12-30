using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;

namespace InfinityForge.Extended
{
    public enum PetAbility { Scavenger = 0, Striker, Collector, Fortune }
    public enum PetSource { Drop = 0, BossDrop, Reward, Shop }

    public sealed class PetDef
    {
        public string id, name, description, rewardKey, dropFrom;   // dropFrom = species name or boss id
        public Rarity rarity; public PetSource source; public int arenaIndex;       // arena where it can be found / unlocked
        public double dropChance;                                                    // per qualifying kill
        public StatId stat; public BonusKind kind; public double baseValue; public PetAbility ability;
        public UnityEngine.Color color; public int shape;                           // procedural model parameters
        public double CraftMoney { get { return 2000d * Math.Pow(6d, (int)rarity) * (1 + arenaIndex); } }
        public long CraftEssence { get { return 40L * (1 + (long)rarity * (int)rarity) * (1 + arenaIndex / 2); } }   // Monster Essence
        public bool Craftable { get { return source != PetSource.Reward; } }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PetConfig
    {
        public const int BaseLevelCap = 50, EvolutionLevelCap = 25, MaxEvolution = 2, MaxEnhancement = 10;
        public static readonly int[] SlotUnlockLevel = { 1, 20, 50, 80 };          // character level for slot 1..4
        public static readonly double[] EvolutionPotency = { 1d, 1.5d, 2.1d };
        public const double LevelPotency = 0.03d, EnhancePotency = 0.04d;
        public static double XpToNext(int level) { return 100d * Math.Pow(1.12d, level - 1); }
        public static long EnhanceEssence(int toRank) { return 5L * toRank * toRank; }
        public static long EvolveEssence(int toTier) { return 150L * toTier * toTier; }
        public static double EvolveMoney(int toTier, Rarity r) { return 50000d * Math.Pow(8d, toTier - 1) * (1 + (int)r); }
        public static long EssenceForDuplicate(Rarity r) { return 5L * (1L + (int)r * (int)r); }
        // ability numbers (per potency)
        public const double ScavengerChance = 0.06d, FortuneChance = 0.05d, StrikerFractionOfDps = 0.04d, StrikerInterval = 1.6d, StrikerCap = 1.0d, CollectorRadius = 5d;
        public const double KillXpNormal = 1d;
    }

    public sealed class PetInstance
    {
        public string id, speciesId; public int level = 1, enhancement, evolution; public double xp;
        public PetDef Def { get { PetCatalog.TryGet(speciesId, out PetDef d); return d; } }
        public int LevelCap { get { return PetConfig.BaseLevelCap + evolution * PetConfig.EvolutionLevelCap; } }
        public double Potency
        {
            get
            {
                double beast = 1d + 0.003d * ExtendedRuntime.SkillLevel("beast_mastery");
                return (1d + PetConfig.LevelPotency * (level - 1)) * (1d + PetConfig.EnhancePotency * enhancement) * PetConfig.EvolutionPotency[Math.Min(evolution, 2)] * beast;
            }
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PetCatalog
    {
        private static List<PetDef> list; private static Dictionary<string, PetDef> byId;
        public static IReadOnlyList<PetDef> All { get { Ensure(); return list; } }
        public static bool TryGet(string id, out PetDef d) { Ensure(); d = null; return id != null && byId.TryGetValue(id, out d); }

        private static void P(string id, string name, Rarity r, PetSource src, int arena, string from, double chance, StatId st, BonusKind k, double v, PetAbility ab, string desc, float cr, float cg, float cb, int shape, string reward = null)
        {
            var d = new PetDef { id = id, name = name, rarity = r, source = src, arenaIndex = arena, dropFrom = from, dropChance = chance, stat = st, kind = k, baseValue = v, ability = ab, description = desc, rewardKey = reward, color = new UnityEngine.Color(cr, cg, cb), shape = shape };
            list.Add(d); byId[id] = d;
        }

        private static void DimPet(string id, string name, Rarity r, PetSource src, string dimensionId, string from, double chance, StatId st, BonusKind k, double v, PetAbility ab, string desc, float cr, float cg, float cb, int shape, int unused = 0)
        {
            var arenas = InfinityForge.World.WorldCatalog.ArenasOf(dimensionId);
            int arena = arenas.Count > 0 ? arenas[0].index : 8;
            if (src == PetSource.BossDrop && InfinityForge.World.BossCatalog.TryGet(from, out InfinityForge.World.BossData bd) && InfinityForge.World.WorldCatalog.TryArena(bd.arenaId, out InfinityForge.World.ArenaData ba)) arena = ba.index;
            P(id, name, r, src, arena, from, chance, st, k, v, ab, desc, cr, cg, cb, shape);
        }

        private static void Ensure()
        {
            if (list != null) return;
            list = new List<PetDef>(); byId = new Dictionary<string, PetDef>();
            Rarity C = Rarity.Common, U = Rarity.Uncommon, R = Rarity.Rare, E = Rarity.Epic, L = Rarity.Legendary, M = Rarity.Mythic, D = Rarity.Divine;
            PetSource dr = PetSource.Drop, bs = PetSource.BossDrop;
            // id, name, rarity, source, arena, dropFrom, chance, stat, kind, value, ability, description, colour, shape
            P("meadow_mite", "Meadow Mite", C, dr, 0, "Swarmer", 1d / 700d, StatId.CombatMoney, BonusKind.Additive, 0.010, PetAbility.Scavenger, "A tiny scrapper that picks up bits of ore.", .62f, .78f, .35f, 0);
            P("field_skit", "Field Skit", C, dr, 0, "Skitter", 1d / 900d, StatId.MoveSpeed, BonusKind.Additive, 0.010, PetAbility.Collector, "Darts after loot you leave behind.", .80f, .70f, .30f, 1);
            P("bog_spit", "Bog Spit", C, dr, 0, "Spitter", 1d / 900d, StatId.CharacterXp, BonusKind.Additive, 0.010, PetAbility.Fortune, "Spits out the occasional extra coin.", .40f, .75f, .55f, 2);
            P("grub_brute", "Grub Brute", C, dr, 0, "Brute", 1d / 1200d, StatId.MaxHealth, BonusKind.Flat, 10, PetAbility.Striker, "Small, stubborn and surprisingly strong.", .60f, .50f, .35f, 3);
            P("ruin_rat", "Ruin Rat", U, dr, 2, "Swarmer", 1d / 1000d, StatId.EquipmentDropChance, BonusKind.Additive, 0.015, PetAbility.Scavenger, "Knows where the old things are hidden.", .62f, .62f, .58f, 0);
            P("vine_sprite", "Vine Sprite", U, dr, 1, "Skitter", 1d / 1000d, StatId.MaterialCollection, BonusKind.Additive, 0.015, PetAbility.Collector, "A tangle of living vines.", .30f, .72f, .30f, 1);
            P("stone_pup", "Stone Pup", U, dr, 2, "Brute", 1d / 1100d, StatId.Defense, BonusKind.Flat, 2, PetAbility.Striker, "Carved from a fallen pillar.", .55f, .55f, .52f, 3);
            P("moss_beetle", "Moss Beetle", U, dr, 3, "Spitter", 1d / 1100d, StatId.HealthRegen, BonusKind.Flat, 0.1, PetAbility.Fortune, "Heals scratches with moss.", .25f, .55f, .30f, 2);
            P("grove_wisp", "Grove Wisp", R, dr, 4, "Elder", 1d / 1200d, StatId.SkillXp, BonusKind.Additive, 0.020, PetAbility.Collector, "A drifting light from the standing stones.", .50f, .90f, .80f, 4);
            P("elder_hound", "Elder Hound", R, dr, 4, "Elder", 1d / 1500d, StatId.WeaponDamage, BonusKind.Additive, 0.015, PetAbility.Striker, "Fights alongside its elder.", .45f, .65f, .55f, 3);
            P("wild_boar", "Wild Boar", R, dr, 3, "Brute", 1d / 1500d, StatId.MaxHealth, BonusKind.Additive, 0.020, PetAbility.Scavenger, "Roots out buried scrap.", .55f, .38f, .28f, 3);
            P("crystal_cub", "Crystal Cub", R, dr, 4, "Spitter", 1d / 1500d, StatId.RarityWeighting, BonusKind.Flat, 0.010, PetAbility.Fortune, "Attracts shiny things.", .55f, .80f, .95f, 4);
            P("corrupt_fox", "Corrupt Fox", E, dr, 5, "Skitter", 1d / 1800d, StatId.CritChance, BonusKind.Points, 0.005, PetAbility.Striker, "Quick, cruel and cunning.", .55f, .25f, .62f, 1);
            P("thorn_stag", "Thorn Stag", E, dr, 5, "Brute", 1d / 2000d, StatId.AttackSpeed, BonusKind.Additive, 0.010, PetAbility.Collector, "Antlers of dead branches.", .40f, .30f, .28f, 3);
            P("ember_owl", "Ember Owl", E, dr, 5, "Elder", 1d / 2200d, StatId.CritDamage, BonusKind.Flat, 0.03, PetAbility.Fortune, "Watches every weak point.", .95f, .55f, .20f, 4);
            P("guardian_pup", "Guardian Pup", E, dr, 6, "Colossus", 1d / 1500d, StatId.Defense, BonusKind.Flat, 6, PetAbility.Striker, "Raised in the fortified domain.", .60f, .60f, .70f, 3);
            P("colossus_cub", "Colossus Cub", L, dr, 6, "Colossus", 1d / 2500d, StatId.MaxHealth, BonusKind.Additive, 0.030, PetAbility.Striker, "Already bigger than it looks.", .50f, .50f, .55f, 5);
            P("heart_sprout", "Heart Sprout", L, dr, 7, "Elder", 1d / 3000d, StatId.AutomationProduction, BonusKind.Additive, 0.030, PetAbility.Collector, "Grows where the heart of the land beats.", .35f, .85f, .45f, 4);
            P("grand_drake", "Grand Drake", L, dr, 7, "Colossus", 1d / 3500d, StatId.WeaponDamage, BonusKind.Additive, 0.025, PetAbility.Striker, "A young drake of the grasslands.", .85f, .35f, .25f, 5);
            P("swarm_queenling", "Swarm Queenling", L, bs, 0, "swarmer_king", 0.08, StatId.CombatMoney, BonusKind.Additive, 0.030, PetAbility.Fortune, "Child of the Swarmer King.", .90f, .80f, .30f, 0);
            P("broodling", "Broodling", M, bs, 1, "broodmother", 0.06, StatId.CharacterXp, BonusKind.Additive, 0.030, PetAbility.Scavenger, "Hatched from the Broodmother's nest.", .75f, .25f, .45f, 0);
            P("sentinel_orb", "Sentinel Orb", M, bs, 2, "ruin_sentinel", 0.05, StatId.Defense, BonusKind.Flat, 10, PetAbility.Striker, "A loose piece of the ruin sentinel.", .60f, .70f, .85f, 4);
            P("behemoth_calf", "Behemoth Calf", M, bs, 3, "wildwood_behemoth", 0.05, StatId.MaxHealth, BonusKind.Additive, 0.050, PetAbility.Collector, "Gentle, enormous, loyal.", .35f, .55f, .30f, 5);
            P("ancient_spirit", "Ancient Spirit", M, bs, 4, "ancient_elder", 0.04, StatId.SkillXp, BonusKind.Additive, 0.040, PetAbility.Fortune, "Whispers old lessons.", .80f, .90f, .95f, 4);
            P("corrupted_phoenix", "Corrupted Phoenix", D, bs, 5, "corrupted_guardian", 0.03, StatId.WeaponDamage, BonusKind.Additive, 0.040, PetAbility.Striker, "Reborn from the corrupted forest.", .75f, .20f, .75f, 6);
            P("colossus_titan", "Colossus Titan", D, bs, 6, "grand_colossus", 0.03, StatId.MaxHealth, BonusKind.Additive, 0.060, PetAbility.Striker, "Miniature of the grand colossus.", .85f, .85f, .90f, 5);
            P("wild_heart_spirit", "Spirit of the Wild", D, bs, 7, "heart_of_the_wild", 0.03, StatId.CritChance, BonusKind.Points, 0.020, PetAbility.Fortune, "The heart of the wild, tamed.", .30f, .95f, .55f, 6);
            // ---- Phase 11: one species-drop pet and one ruler pet per new dimension (arena index = the dimension's first arena) ----
            DimPet("scrap_pup", "Scrap Pup", E, dr, "wasteland", "Brute", 1d / 2200d, StatId.MaterialCollection, BonusKind.Additive, 0.03, PetAbility.Collector, "Built from scrap, loyal anyway.", .62f, .46f, .30f, 3);
            DimPet("tyrant_cog", "Tyrant Cog", M, bs, "wasteland", "scrap_tyrant", 0.04, StatId.MaxHealth, BonusKind.Additive, 0.07, PetAbility.Striker, "A living gear from the Scrap Tyrant.", .70f, .55f, .30f, 4, 5);
            DimPet("dune_scarab", "Dune Scarab", E, dr, "forgotten_sands", "Skitter", 1d / 2400d, StatId.CombatMoney, BonusKind.Additive, 0.04, PetAbility.Fortune, "Collects coins like crumbs.", .85f, .72f, .35f, 1);
            DimPet("sovereign_sphinx", "Sandstorm Sprite", M, bs, "forgotten_sands", "sandstorm_sovereign", 0.04, StatId.CritChance, BonusKind.Points, 0.025, PetAbility.Striker, "A small whirl of golden sand.", .90f, .78f, .40f, 4, 5);
            DimPet("frost_fox", "Frost Fox", L, dr, "frozen_realm", "Spitter", 1d / 2600d, StatId.Defense, BonusKind.Flat, 25, PetAbility.Striker, "Leaves tiny paw prints of ice.", .70f, .88f, .98f, 1);
            DimPet("winter_heart", "Heart of Winter", D, bs, "frozen_realm", "eternal_winter", 0.03, StatId.MaxHealth, BonusKind.Additive, 0.08, PetAbility.Collector, "A drifting crystal of the Eternal Winter.", .60f, .85f, 1f, 4, 6);
            DimPet("cinder_imp", "Cinder Imp", L, dr, "inferno", "Elder", 1d / 2800d, StatId.WeaponDamage, BonusKind.Additive, 0.03, PetAbility.Striker, "Mischievous and warm.", .98f, .45f, .15f, 0);
            DimPet("ember_lord_spark", "Spark of Embers", D, bs, "inferno", "lord_of_embers", 0.03, StatId.CritDamage, BonusKind.Flat, 0.12, PetAbility.Fortune, "A living ember of the Lord of Embers.", 1f, .55f, .15f, 6, 7);
            DimPet("byte_hound", "Byte Hound", L, dr, "cyberworld", "Swarmer", 1d / 3000d, StatId.AutomationProduction, BonusKind.Additive, 0.04, PetAbility.Collector, "Sniffs out loose data.", .25f, .85f, .90f, 3);
            DimPet("architect_node", "Architect Node", D, bs, "cyberworld", "core_architect", 0.03, StatId.ResearchSpeed, BonusKind.Additive, 0.08, PetAbility.Fortune, "A floating node of the Core Architect.", .30f, .95f, 1f, 4, 8);
            DimPet("void_wisp", "Void Wisp", L, dr, "void", "Skitter", 1d / 3200d, StatId.CritChance, BonusKind.Points, 0.03, PetAbility.Striker, "A shy flicker between worlds.", .60f, .40f, .85f, 4);
            DimPet("voidmaw_pup", "Voidmaw Pup", D, bs, "void", "voidmaw", 0.03, StatId.WeaponDamage, BonusKind.Additive, 0.06, PetAbility.Striker, "Tiny maw, endless appetite.", .45f, .25f, .75f, 6, 9);
            DimPet("halo_lamb", "Halo Lamb", L, dr, "celestial_realm", "Elder", 1d / 3500d, StatId.CharacterXp, BonusKind.Additive, 0.05, PetAbility.Fortune, "Soft light follows it everywhere.", .98f, .92f, .65f, 2);
            DimPet("apex_seraphim", "Apex Seraph", D, bs, "celestial_realm", "apex_of_the_heavens", 0.03, StatId.RarityWeighting, BonusKind.Flat, 0.03, PetAbility.Fortune, "A radiant fragment of the Apex.", 1f, .90f, .50f, 6, 10);
            P("trophy_hound", "Trophy Hound", L, PetSource.Reward, 0, null, 0, StatId.CombatMoney, BonusKind.Additive, 0.025, PetAbility.Scavenger, "Reward: complete the Slayer achievement chain.", .95f, .80f, .20f, 3, "achievement:slay_1m");
            P("collector_cat", "Collector Cat", E, PetSource.Reward, 0, null, 0, StatId.EquipmentDropChance, BonusKind.Additive, 0.040, PetAbility.Collector, "Reward: reach 50% overall collection progress.", .90f, .60f, .85f, 1, "collection:50");
            P("challenge_wolf", "Challenge Wolf", E, PetSource.Reward, 0, null, 0, StatId.AttackSpeed, BonusKind.Additive, 0.015, PetAbility.Striker, "Reward: clear the Veteran tier of any challenge category.", .45f, .55f, .90f, 3, "challenge:veteran");
            P("shop_pup", "Shop Pup", U, PetSource.Shop, 0, null, 0, StatId.CharacterXp, BonusKind.Additive, 0.015, PetAbility.Fortune, "Available in the Shop.", .85f, .85f, .55f, 3, "shop:shop_pup");
        }
    }

    /// <summary>Owned pets, essence, active slots, XP. Passive bonuses via the stat engine (source Pet, additive pool capped).</summary>
    public sealed class PetState : IBonusProvider
    {
        private readonly List<PetInstance> pets = new List<PetInstance>();
        private readonly HashSet<string> discovered = new HashSet<string>();
        private readonly HashSet<string> activeIds = new HashSet<string>();
        private readonly List<string> activeOrder = new List<string>();
        public long Essence;
        public event Action Changed;
        public IReadOnlyList<PetInstance> Pets { get { return pets; } }
        public IReadOnlyList<string> ActiveIds { get { return activeOrder; } }
        public int UnlockedSlots
        {
            get
            {
                int lvl = ProgressionRuntime.CharacterLevelValue, n = 0;
                for (int i = 0; i < PetConfig.SlotUnlockLevel.Length; i++) if (lvl >= PetConfig.SlotUnlockLevel[i]) n++;
                return Math.Max(1, n);
            }
        }
        public bool IsDiscovered(string speciesId) { return discovered.Contains(speciesId); }
        public bool Owns(string speciesId) { foreach (PetInstance p in pets) if (p.speciesId == speciesId) return true; return false; }
        public PetInstance Find(string id) { foreach (PetInstance p in pets) if (p.id == id) return p; return null; }
        public bool IsActive(string id) { return activeIds.Contains(id); }
        public int DiscoveredCount { get { return discovered.Count; } }
        public void RaiseChanged() { Changed?.Invoke(); }

        /// <summary>Adds a pet. A duplicate species is kept as its own instance only when it is the first; otherwise it converts to Pet Essence (never silently deleted).</summary>
        public bool Grant(string speciesId, out bool wasDuplicate, out long essenceGained)
        {
            wasDuplicate = false; essenceGained = 0;
            if (!PetCatalog.TryGet(speciesId, out PetDef def)) return false;
            discovered.Add(speciesId);
            if (Owns(speciesId)) { wasDuplicate = true; essenceGained = PetConfig.EssenceForDuplicate(def.rarity); Essence += essenceGained; Changed?.Invoke(); return true; }
            pets.Add(new PetInstance { id = Guid.NewGuid().ToString("N"), speciesId = speciesId });
            ExtendedRuntime.Add("pets_found", 1);
            Changed?.Invoke(); return true;
        }

        public void MarkDiscovered(string speciesId) { if (PetCatalog.TryGet(speciesId, out _)) discovered.Add(speciesId); }

        public bool Activate(string id, out string reason)
        {
            reason = null; PetInstance p = Find(id);
            if (p == null) { reason = "Unknown pet."; return false; }
            if (activeIds.Contains(id)) { reason = "Already active."; return false; }
            if (activeOrder.Count >= UnlockedSlots) { reason = "All pet slots are in use."; return false; }
            activeIds.Add(id); activeOrder.Add(id); Invalidate(); return true;
        }
        public bool Deactivate(string id) { if (!activeIds.Remove(id)) return false; activeOrder.Remove(id); Invalidate(); return true; }
        public void TrimSlots() { while (activeOrder.Count > UnlockedSlots) { activeIds.Remove(activeOrder[activeOrder.Count - 1]); activeOrder.RemoveAt(activeOrder.Count - 1); } }
        private void Invalidate() { ProgressionRuntime.NotifyBonusesChanged(); Changed?.Invoke(); }

        public bool TryEnhance(string id, out string reason)
        {
            reason = null; PetInstance p = Find(id);
            if (p == null) { reason = "Unknown pet."; return false; }
            if (p.enhancement >= PetConfig.MaxEnhancement) { reason = "Fully enhanced."; return false; }
            long cost = PetConfig.EnhanceEssence(p.enhancement + 1);
            if (Essence < cost) { reason = "Needs " + cost + " Pet Essence."; return false; }
            Essence -= cost; p.enhancement++; Invalidate(); return true;
        }

        public bool TryEvolve(string id, out string reason)
        {
            reason = null; PetInstance p = Find(id); PetDef d = p != null ? p.Def : null;
            if (p == null || d == null) { reason = "Unknown pet."; return false; }
            if (p.evolution >= PetConfig.MaxEvolution) { reason = "Fully evolved."; return false; }
            if (p.level < p.LevelCap) { reason = "Reach level " + p.LevelCap + " first."; return false; }
            int to = p.evolution + 1; long ess = PetConfig.EvolveEssence(to); double money = PetConfig.EvolveMoney(to, d.rarity);
            if (Essence < ess) { reason = "Needs " + ess + " Pet Essence."; return false; }
            if (!ExtendedRuntime.TrySpendMoney(money)) { reason = "Not enough money."; return false; }
            Essence -= ess; p.evolution = to; Invalidate(); return true;
        }

        /// <summary>Pets earn XP only from real kill events while ACTIVE; inactive pets keep their progress untouched.</summary>
        public void AddXpToActive(double amount)
        {
            if (amount <= 0d || activeOrder.Count == 0) return;
            double mult = 1d + 0.005d * ExtendedRuntime.SkillLevel("pet_training");
            bool leveled = false;
            for (int i = 0; i < activeOrder.Count; i++)
            {
                PetInstance p = Find(activeOrder[i]); if (p == null || p.level >= p.LevelCap) continue;
                p.xp += amount * mult;
                while (p.level < p.LevelCap && p.xp >= PetConfig.XpToNext(p.level)) { p.xp -= PetConfig.XpToNext(p.level); p.level++; leveled = true; }
                if (p.level >= p.LevelCap) p.xp = 0d;
            }
            ProgressionRuntime.GrantSkillXp("pet_training", amount * 0.5d, amount);
            if (leveled) Invalidate();
        }

        public void Collect(List<StatBonus> into)
        {
            var sums = new Dictionary<int, double>();
            foreach (string id in activeOrder)
            {
                PetInstance p = Find(id); PetDef d = p != null ? p.Def : null; if (d == null) continue;
                double v = d.baseValue * p.Potency;
                if (d.kind == BonusKind.Flat) into.Add(new StatBonus(d.stat, d.kind, v, BonusSource.Pet, d.name));
                else { int key = ((int)d.stat << 8) | (int)d.kind; sums.TryGetValue(key, out double cur); sums[key] = cur + v; }
            }
            foreach (var kv in sums) into.Add(new StatBonus((StatId)(kv.Key >> 8), (BonusKind)(kv.Key & 0xFF), Math.Min(kv.Value, GearConfig.AdditiveCap(BonusSource.Pet, (StatId)(kv.Key >> 8))), BonusSource.Pet, "Active pets"));
        }

        /// <summary>Total ability power of a kind from active pets (potency-weighted).</summary>
        public double AbilityPower(PetAbility a)
        {
            double t = 0d;
            foreach (string id in activeOrder) { PetInstance p = Find(id); if (p != null && p.Def != null && p.Def.ability == a) t += p.Potency * (1d + (int)p.Def.rarity * 0.25d); }
            return t;
        }

        public void ClearAll() { pets.Clear(); discovered.Clear(); activeIds.Clear(); activeOrder.Clear(); Essence = 0; }
        public void RestorePet(PetInstance p, bool active) { pets.Add(p); discovered.Add(p.speciesId); if (active && !activeIds.Contains(p.id)) { activeIds.Add(p.id); activeOrder.Add(p.id); } }
    }
}
