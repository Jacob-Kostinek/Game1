using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using InfinityForge.World;

namespace InfinityForge.Extended
{
    // ================================================================================================================ titles

    public sealed class TitleDef { public string id, name, source; }

    public sealed class TitleState
    {
        private readonly HashSet<string> unlocked = new HashSet<string>();
        private readonly Dictionary<string, TitleDef> defs = new Dictionary<string, TitleDef>();
        public string Selected;
        public event Action Changed;
        public int UnlockedCount { get { return unlocked.Count; } }
        public IEnumerable<TitleDef> All { get { return defs.Values; } }
        public void Define(string id, string name, string source) { if (!defs.ContainsKey(id)) defs[id] = new TitleDef { id = id, name = name, source = source }; }
        public bool IsUnlocked(string id) { return unlocked.Contains(id); }
        public bool Unlock(string id) { if (!defs.ContainsKey(id) || !unlocked.Add(id)) return false; Changed?.Invoke(); return true; }
        public void Restore(string id) { if (defs.ContainsKey(id)) unlocked.Add(id); }
        public bool Select(string id) { if (id != null && !unlocked.Contains(id)) return false; Selected = id; Changed?.Invoke(); return true; }
        public string SelectedName { get { return Selected != null && defs.TryGetValue(Selected, out TitleDef d) ? d.name : null; } }
        public string NameOf(string id) { return defs.TryGetValue(id, out TitleDef d) ? d.name : id; }
        public IEnumerable<string> UnlockedIds { get { return unlocked; } }
        public void ClearAll() { unlocked.Clear(); Selected = null; }
    }

    // ================================================================================================================ bestiary + mastery

    public enum MasteryRewardKind { Damage = 0, Money, Material, DropChance, PetChance }

    public sealed class BestiaryEntry
    {
        public string id, name, kind, icon, description;     // kind: "species" | "class" | "boss"
        public int speciesIndex = -1; public Classification cls; public string bossId, arenaId;
        public long[] thresholds;
    }

    /// <summary>Permanent enemy entries. Kill counts come from the REAL saved arena statistics (never fabricated). Bonuses are fixed per milestone and enemy-specific except Material (global, small).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MasteryState : IBonusProvider
    {
        public static readonly long[] StandardThresholds = { 10, 50, 100, 250, 500, 1000, 2500, 5000, 10000, 25000, 50000, 100000, 250000, 500000, 1000000 };
        public static readonly long[] ClassThresholds = { 5, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000 };
        public static readonly long[] BossThresholds = { 1, 3, 5, 10, 25, 50, 100, 250, 500, 1000 };
        public const double DamagePerMilestone = 0.015d, MoneyPerMilestone = 0.02d, MaterialPerMilestone = 0.01d, DropPerMilestone = 0.015d, PetPerMilestone = 0.10d, DamageCap = 1d, MaterialCap = 0.25d;

        private List<BestiaryEntry> entries;
        private readonly Dictionary<string, long> kills = new Dictionary<string, long>();
        private readonly Dictionary<string, int> announced = new Dictionary<string, int>();
        private readonly double[] speciesDamage = new double[6], speciesMoney = new double[6], speciesDrop = new double[6], speciesPet = new double[6];
        private readonly double[] classDamage = new double[6], classMoney = new double[6], classDrop = new double[6];
        private readonly Dictionary<string, double> bossDamage = new Dictionary<string, double>();
        private double materialTotal; private int totalMilestones;
        public event Action Changed;

        public IReadOnlyList<BestiaryEntry> Entries { get { Ensure(); return entries; } }
        public int TotalMilestones { get { return totalMilestones; } }

        private void Ensure()
        {
            if (entries != null) return;
            entries = new List<BestiaryEntry>();
            for (int i = 0; i < 6; i++)
            {
                SpeciesDef s = Species.Get((SpeciesId)i);
                entries.Add(new BestiaryEntry { id = "species_" + s.id.ToString().ToLowerInvariant(), name = s.name, kind = "species", icon = "target", speciesIndex = i, thresholds = StandardThresholds, description = s.description });
            }
            foreach (Classification c in new[] { Classification.Elite, Classification.Rare, Classification.Miniboss })
            {
                ClassDef cd = Classes.Get(c);
                entries.Add(new BestiaryEntry { id = "class_" + c.ToString().ToLowerInvariant(), name = cd.name + " enemies", kind = "class", icon = cd.icon, cls = c, thresholds = ClassThresholds, description = "Stronger variants of normal enemies, found in every arena." });
            }
            foreach (BossData b in BossCatalog.All)
                entries.Add(new BestiaryEntry { id = "boss_" + b.id, name = b.name, kind = "boss", icon = "bosses", bossId = b.id, arenaId = b.arenaId, thresholds = BossThresholds, description = b.description });
        }

        public long Kills(BestiaryEntry e) { return kills.TryGetValue(e.id, out long k) ? k : 0L; }
        public bool Discovered(BestiaryEntry e) { return Kills(e) > 0; }
        public int Milestones(BestiaryEntry e) { long k = Kills(e); int n = 0; for (int i = 0; i < e.thresholds.Length; i++) if (k >= e.thresholds[i]) n++; return n; }
        public long NextThreshold(BestiaryEntry e) { long k = Kills(e); for (int i = 0; i < e.thresholds.Length; i++) if (k < e.thresholds[i]) return e.thresholds[i]; return 0L; }
        public static MasteryRewardKind RewardAt(int index) { return (MasteryRewardKind)(index % 5); }
        public static string RewardText(int index)
        {
            switch (RewardAt(index))
            {
                case MasteryRewardKind.Damage: return "+" + (DamagePerMilestone * 100d) + "% damage against this enemy";
                case MasteryRewardKind.Money: return "+" + (MoneyPerMilestone * 100d) + "% money from this enemy";
                case MasteryRewardKind.Material: return "+" + (MaterialPerMilestone * 100d) + "% material collection";
                case MasteryRewardKind.DropChance: return "+" + (DropPerMilestone * 100d) + "% equipment drop chance from this enemy";
                default: return "+" + (PetPerMilestone * 100d) + "% pet drop chance from this enemy";
            }
        }
        public static string TitleFor(BestiaryEntry e, int milestoneCount) { return milestoneCount >= e.thresholds.Length ? "mastery_" + e.id : null; }

        /// <summary>Recomputes kill counts from the real arena statistics and boss completions; announces each new milestone exactly once.</summary>
        public void Refresh(bool announce)
        {
            Ensure();
            long[] species = new long[6], byClass = new long[6];
            foreach (ArenaData a in WorldCatalog.Arenas)
            {
                SavedArenaStats s = WorldRuntime.Progress(a.id).stats;
                for (int i = 0; i < 6; i++) { species[i] += s.killsBySpecies[i]; byClass[i] += s.kills[i]; }
            }
            Array.Clear(speciesDamage, 0, 6); Array.Clear(speciesMoney, 0, 6); Array.Clear(speciesDrop, 0, 6); Array.Clear(speciesPet, 0, 6);
            Array.Clear(classDamage, 0, 6); Array.Clear(classMoney, 0, 6); Array.Clear(classDrop, 0, 6);
            bossDamage.Clear(); materialTotal = 0d; totalMilestones = 0;
            foreach (BestiaryEntry e in entries)
            {
                long k = e.kind == "species" ? species[e.speciesIndex] : e.kind == "class" ? byClass[(int)e.cls] : WorldRuntime.BossState(e.bossId).completions;
                kills[e.id] = k;
                int m = 0; for (int i = 0; i < e.thresholds.Length; i++) if (k >= e.thresholds[i]) m++;
                totalMilestones += m;
                for (int i = 0; i < m; i++)
                {
                    switch (RewardAt(i))
                    {
                        case MasteryRewardKind.Damage: if (e.kind == "species") speciesDamage[e.speciesIndex] += DamagePerMilestone; else if (e.kind == "class") classDamage[(int)e.cls] += DamagePerMilestone; else bossDamage[e.bossId] = (bossDamage.TryGetValue(e.bossId, out double bd) ? bd : 0d) + DamagePerMilestone; break;
                        case MasteryRewardKind.Money: if (e.kind == "species") speciesMoney[e.speciesIndex] += MoneyPerMilestone; else if (e.kind == "class") classMoney[(int)e.cls] += MoneyPerMilestone; break;
                        case MasteryRewardKind.Material: materialTotal += MaterialPerMilestone; break;
                        case MasteryRewardKind.DropChance: if (e.kind == "species") speciesDrop[e.speciesIndex] += DropPerMilestone; else if (e.kind == "class") classDrop[(int)e.cls] += DropPerMilestone; break;
                        case MasteryRewardKind.PetChance: if (e.kind == "species") speciesPet[e.speciesIndex] += PetPerMilestone; break;
                    }
                }
                announced.TryGetValue(e.id, out int old);
                if (m > old)
                {
                    announced[e.id] = m;
                    if (announce) ExtendedEvents.RaiseMasteryMilestone(e, m);
                    if (m >= e.thresholds.Length) ExtendedRuntime.Titles.Unlock("mastery_" + e.id);
                }
            }
            Changed?.Invoke();
        }

        /// <summary>Marks all currently reached milestones as already announced (used after load/migration so nothing is announced or rewarded twice).</summary>
        public void SilentSync() { Refresh(false); }

        public double DamageScale(SpeciesId s, Classification c, string bossId)
        {
            double bonus = 0d;
            if (bossId != null) bonus = bossDamage.TryGetValue(bossId, out double b) ? b : 0d;
            else { bonus = speciesDamage[(int)s]; if (c == Classification.Elite || c == Classification.Rare || c == Classification.Miniboss) bonus += classDamage[(int)c]; }
            return 1d + Math.Min(DamageCap, bonus);
        }
        public double MoneyScale(SpeciesId s, Classification c) { double b = speciesMoney[(int)s]; if ((int)c >= 1 && (int)c <= 3) b += classMoney[(int)c]; return 1d + Math.Min(1d, b); }
        public double DropScale(SpeciesId s, Classification c) { double b = speciesDrop[(int)s]; if ((int)c >= 1 && (int)c <= 3) b += classDrop[(int)c]; return 1d + Math.Min(1d, b); }
        public double PetChanceScale(SpeciesId s) { return 1d + Math.Min(2d, speciesPet[(int)s]); }

        public void Collect(List<StatBonus> into)
        {
            if (entries == null) return;
            if (materialTotal > 0d) into.Add(new StatBonus(StatId.MaterialCollection, BonusKind.Additive, Math.Min(MaterialCap, materialTotal), BonusSource.Mastery, "Bestiary mastery"));
        }

        public IReadOnlyDictionary<string, int> Announced { get { return announced; } }
        public void RestoreAnnounced(string id, int n) { announced[id] = Math.Max(0, n); }
        public void ClearAll() { announced.Clear(); kills.Clear(); }
    }

    // ================================================================================================================ collections

    public sealed class CollectionCategory { public string id, name, icon; public StatId rewardStat; public BonusKind rewardKind; public double[] rewardValues; }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CollectionState : IBonusProvider
    {
        public static readonly double[] Milestones = { 0.25d, 0.50d, 0.75d, 1.00d };
        private readonly HashSet<string> discovered = new HashSet<string>();
        private readonly Dictionary<string, int> claimed = new Dictionary<string, int>();
        private List<CollectionCategory> cats;
        public event Action Changed;

        public IReadOnlyList<CollectionCategory> Categories
        {
            get
            {
                if (cats != null) return cats;
                cats = new List<CollectionCategory>();
                C("weapons", "Weapons", "weapon", StatId.WeaponDamage, 0.005); C("armor", "Armour", "shield", StatId.MaxHealth, 0.01); C("accessories", "Accessories", "star", StatId.CombatMoney, 0.01);
                C("sets", "Equipment sets", "equipment", StatId.Defense, 0.0, BonusKind.Flat, 4); C("pets", "Pets", "pets", StatId.CharacterXp, 0.01); C("materials", "Materials", "materials", StatId.MaterialCollection, 0.01);
                C("enemies", "Enemies", "bestiary", StatId.WeaponDamage, 0.005); C("bosses", "Bosses", "bosses", StatId.CritDamage, 0.0, BonusKind.Flat, 0.04); C("arenas", "Arenas", "arenas", StatId.EquipmentDropChance, 0.01);
                C("titles", "Titles", "achievements", StatId.SkillXp, 0.01); C("challenges", "Challenge tiers", "target", StatId.AttackSpeed, 0.005);
                return cats;
            }
        }
        private void C(string id, string name, string icon, StatId stat, double perMilestone, BonusKind kind = BonusKind.Additive, double flatPer = 0d)
        {
            double v = kind == BonusKind.Flat ? flatPer : perMilestone;
            cats.Add(new CollectionCategory { id = id, name = name, icon = icon, rewardStat = stat, rewardKind = kind, rewardValues = new[] { v, v, v, v * 2d } });
        }

        public bool Discover(string key) { if (discovered.Add(key)) { return true; } return false; }
        public bool Has(string key) { return discovered.Contains(key); }
        public int DiscoveredCount { get { return discovered.Count; } }
        public IEnumerable<string> Keys { get { return discovered; } }
        public void Restore(string key) { discovered.Add(key); }
        public void ClearAll() { discovered.Clear(); claimed.Clear(); }
        public void RaiseChanged() { Changed?.Invoke(); }

        /// <summary>All entries of a category (key, display name). Only real, obtainable content is listed, so completion % never includes placeholders.</summary>
        public List<KeyValuePair<string, string>> EntriesOf(string cat)
        {
            var list = new List<KeyValuePair<string, string>>();
            switch (cat)
            {
                case "weapons":
                    if (ExtendedRuntime.WeaponCatalog != null) foreach (WeaponDefinition d in ExtendedRuntime.WeaponCatalog.definitions) for (int r = 0; r < 7; r++) list.Add(Pair("w:" + d.id + ":" + r, ((Rarity)r) + " " + d.displayName)); break;
                case "armor": foreach (GearDef d in GearCatalog.All) if (GearCatalog.IsArmor(d.type)) for (int r = 0; r < 7; r++) list.Add(Pair("g:" + d.id + ":" + r, ((Rarity)r) + " " + d.name)); break;
                case "accessories": foreach (GearDef d in GearCatalog.All) if (!GearCatalog.IsArmor(d.type)) for (int r = 0; r < 7; r++) list.Add(Pair("g:" + d.id + ":" + r, ((Rarity)r) + " " + d.name)); break;
                case "sets": foreach (GearSetDef s in GearCatalog.Sets) list.Add(Pair("set:" + s.id, s.name + " (all 5 pieces)")); break;
                case "pets": foreach (PetDef p in PetCatalog.All) list.Add(Pair("pet:" + p.id, p.name)); break;
                case "materials": foreach (InfinityForge.Industry.MaterialDef m in InfinityForge.Industry.MaterialCatalog.All) list.Add(Pair("mat:" + m.id, m.name)); break;
                case "enemies": foreach (BestiaryEntry e in ExtendedRuntime.Mastery.Entries) if (e.kind != "boss") list.Add(Pair("be:" + e.id, e.name)); break;
                case "bosses": foreach (BestiaryEntry e in ExtendedRuntime.Mastery.Entries) if (e.kind == "boss") list.Add(Pair("be:" + e.id, e.name)); break;
                case "arenas": foreach (ArenaData a in WorldCatalog.Arenas) list.Add(Pair("arena:" + a.id, a.name)); break;
                case "titles": foreach (TitleDef t in ExtendedRuntime.Titles.All) list.Add(Pair("title:" + t.id, t.name)); break;
                case "challenges": foreach (ChallengeDef c in ChallengeCatalog.All) for (int t = 0; t < ChallengeCatalog.Tiers.Length; t++) list.Add(Pair("ch:" + c.id + ":" + t, c.name + " – " + ChallengeCatalog.Tiers[t].name)); break;
            }
            return list;
        }
        private static KeyValuePair<string, string> Pair(string k, string n) { return new KeyValuePair<string, string>(k, n); }

        public void Progress(string cat, out int have, out int total)
        {
            have = 0; total = 0;
            foreach (var kv in EntriesOf(cat)) { total++; if (discovered.Contains(kv.Key)) have++; }
        }

        public double Overall()
        {
            int h = 0, t = 0;
            foreach (CollectionCategory c in Categories) { Progress(c.id, out int hh, out int tt); h += hh; t += tt; }
            return t > 0 ? (double)h / t : 0d;
        }

        public int ReachedMilestones(string cat)
        {
            Progress(cat, out int have, out int total);
            if (total == 0) return 0;
            double f = (double)have / total; int n = 0;
            for (int i = 0; i < Milestones.Length; i++) if (f + 1e-9 >= Milestones[i]) n++;
            return n;
        }

        /// <summary>Called when discoveries changed: records newly reached milestones once (permanent) and grants one-time titles.</summary>
        public void EvaluateMilestones()
        {
            foreach (CollectionCategory c in Categories)
            {
                int m = ReachedMilestones(c.id); claimed.TryGetValue(c.id, out int old);
                if (m > old) { claimed[c.id] = m; ExtendedEvents.RaiseCollectionMilestone(c, m); if (m >= 4) ExtendedRuntime.Titles.Unlock("collection_" + c.id); }
            }
            Changed?.Invoke();
        }

        public int Claimed(string cat) { return claimed.TryGetValue(cat, out int n) ? n : 0; }
        public void RestoreClaimed(string cat, int n) { claimed[cat] = n; }

        public void Collect(List<StatBonus> into)
        {
            var sums = new Dictionary<int, double>();
            foreach (CollectionCategory c in Categories)
            {
                int n = Math.Min(Claimed(c.id), 4); double v = 0d; for (int i = 0; i < n; i++) v += c.rewardValues[i];
                if (v == 0d) continue;
                if (c.rewardKind == BonusKind.Flat) { into.Add(new StatBonus(c.rewardStat, BonusKind.Flat, v, BonusSource.Collection, c.name)); continue; }
                int key = (int)c.rewardStat; sums.TryGetValue(key, out double cur); sums[key] = cur + v;
            }
            foreach (var kv in sums) into.Add(new StatBonus((StatId)kv.Key, BonusKind.Additive, Math.Min(kv.Value, GearConfig.AdditiveCap(BonusSource.Collection, (StatId)kv.Key)), BonusSource.Collection, "Collections"));
        }
    }

    // ================================================================================================================ achievements

    public sealed class AchievementDef
    {
        public string id, chainId, name, description, category, metric, title;
        public double target; public int tier, tiers; public double rewardMoney; public string rewardMaterial; public long rewardMaterialAmount;
        public StatId stat; public double statValue; public string rewardPet;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AchievementState : IBonusProvider
    {
        private readonly List<AchievementDef> list = new List<AchievementDef>();
        private readonly Dictionary<string, AchievementDef> byId = new Dictionary<string, AchievementDef>();
        private readonly Dictionary<string, List<AchievementDef>> chains = new Dictionary<string, List<AchievementDef>>();
        private readonly HashSet<string> unlocked = new HashSet<string>();
        private readonly List<string> recent = new List<string>();
        public event Action Changed;
        private bool built;

        public IReadOnlyList<AchievementDef> All { get { Build(); return list; } }
        public IReadOnlyDictionary<string, List<AchievementDef>> Chains { get { Build(); return chains; } }
        public int UnlockedCount { get { return unlocked.Count; } }
        public bool IsUnlocked(string id) { return unlocked.Contains(id); }
        public IReadOnlyList<string> Recent { get { return recent; } }
        public IEnumerable<string> UnlockedIds { get { return unlocked; } }
        public void Restore(string id) { unlocked.Add(id); }
        public void ClearAll() { unlocked.Clear(); recent.Clear(); }

        private static readonly StatId[] RewardStats = { StatId.WeaponDamage, StatId.CombatMoney, StatId.CharacterXp, StatId.SkillXp, StatId.MaxHealth, StatId.MaterialCollection, StatId.EquipmentDropChance, StatId.AutomationProduction };

        private int chainIndex;
        private void Chain(string id, string name, string desc, string category, string metric, double[] targets, string finalTitle = null, string finalPet = null)
        {
            var thisChain = new List<AchievementDef>();
            StatId stat = RewardStats[chainIndex++ % RewardStats.Length];
            for (int t = 0; t < targets.Length; t++)
            {
                bool last = t == targets.Length - 1;
                var a = new AchievementDef
                {
                    id = id + "_" + (t + 1), chainId = id, name = name + (targets.Length > 1 ? " " + Roman(t + 1) : ""), category = category, metric = metric, target = targets[t], tier = t, tiers = targets.Length,
                    description = desc.Replace("{n}", Fmt(targets[t])),
                    rewardMoney = Math.Round(400d * Math.Pow(5d, t) * (1 + chainIndex % 3)), stat = stat, statValue = last ? 0.006d : 0.002d,
                    title = last ? finalTitle : null, rewardPet = last ? finalPet : null
                };
                if (t >= 2) { a.rewardMaterial = t >= 4 ? "refined_essence" : "monster_essence"; a.rewardMaterialAmount = 10L * (t - 1); }
                list.Add(a); byId[a.id] = a; thisChain.Add(a);
            }
            chains[id] = thisChain;
        }

        public static string Fmt(double v) { return InfinityForge.UI.UiFormat.Number(v); }
        private static string Roman(int n) { string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII", "XIII" }; return n < r.Length ? r[n] : n.ToString(); }

        private void Build()
        {
            if (built) return; built = true; chainIndex = 0;
            Chain("slay", "Enemy Slayer", "Defeat {n} enemies.", "Kills", "kills_total", new double[] { 100, 1000, 10000, 100000, 1000000 }, "title_slayer");
            Chain("slay_elite", "Elite Hunter", "Defeat {n} elite enemies.", "Kills", "kills_elite", new double[] { 10, 100, 1000, 10000 }, "title_elite_hunter");
            Chain("slay_rare", "Rare Hunter", "Defeat {n} rare enemies.", "Kills", "kills_rare", new double[] { 5, 50, 500, 5000 }, "title_rare_hunter");
            Chain("slay_mini", "Miniboss Breaker", "Defeat {n} minibosses.", "Kills", "kills_miniboss", new double[] { 5, 50, 500 }, "title_miniboss_breaker");
            Chain("boss_clear", "Boss Hunter", "Defeat {n} different bosses.", "Bosses", "bosses_defeated", new double[] { 1, 2, 4, 6, 8 }, "title_boss_hunter");
            Chain("boss_repeat", "Boss Farmer", "Complete {n} boss encounters.", "Bosses", "boss_clears_total", new double[] { 1, 10, 50, 250, 1000 });
            Chain("damage", "Damage Dealer", "Deal {n} total damage.", "Combat", "dmg_dealt", new double[] { 1e4, 1e6, 1e8, 1e10, 1e12, 1e14, 1e16 }, "title_destroyer");
            Chain("hit", "Heavy Hitter", "Land a single hit of {n} damage.", "Combat", "highest_hit", new double[] { 100, 1e4, 1e6, 1e8, 1e10, 1e12 });
            Chain("crit", "Critical Mind", "Land {n} critical hits.", "Combat", "crits", new double[] { 100, 1000, 10000, 100000, 1000000 });
            Chain("deaths", "Learning Experience", "Be defeated {n} times.", "Combat", "deaths", new double[] { 1, 10, 50, 250 });
            Chain("taken", "Thick Skin", "Take {n} total damage.", "Combat", "damage_taken", new double[] { 1e3, 1e5, 1e7, 1e9, 1e11 });
            Chain("level", "Rising Hero", "Reach character level {n}.", "Character", "character_level", new double[] { 5, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120 }, "title_max_level");
            Chain("skills_total", "Well Trained", "Reach a total of {n} skill levels.", "Skills", "skill_levels_total", new double[] { 10, 50, 100, 250, 500, 1000, 1500 });
            Chain("skills_10", "Jack of Trades", "Raise {n} skills to level 10.", "Skills", "skills_at_10", new double[] { 1, 5, 10, 15, 20 });
            Chain("skills_50", "Master of Many", "Raise {n} skills to level 50.", "Skills", "skills_at_50", new double[] { 1, 5, 10, 21 }, "title_master");
            Chain("arenas", "Explorer", "Unlock {n} arenas.", "Arenas", "arenas_unlocked", new double[] { 2, 4, 6, 8 }, "title_explorer");
            Chain("arena_mastery", "Arena Veteran", "Reach a total of {n} arena mastery levels.", "Arenas", "arena_mastery_total", new double[] { 10, 50, 100, 200 });
            foreach (ArenaData a in WorldCatalog.Arenas)
                Chain("arena_" + a.id, a.name + " Regular", "Defeat {n} enemies in " + a.name + ".", "Arenas", "arena_kills:" + a.id, new double[] { 100, 1000, 10000 });
            Chain("dimension", "Grasslands Conqueror", "Defeat the Heart of the Wild.", "Dimensions", "boss:heart_of_the_wild", new double[] { 1 }, "title_grasslands");
            Chain("gear_found", "Gear Collector", "Find {n} pieces of armour or accessories.", "Equipment", "gear_found", new double[] { 1, 10, 50, 250, 1000, 5000 });
            Chain("rare_epic", "Epic Finds", "Find {n} Epic or better gear pieces.", "Equipment", "gear_rarity_3", new double[] { 1, 10, 100 });
            Chain("rare_leg", "Legendary Finds", "Find {n} Legendary or better gear pieces.", "Equipment", "gear_rarity_4", new double[] { 1, 10, 50 });
            Chain("rare_myth", "Mythic Finds", "Find {n} Mythic or better gear pieces.", "Equipment", "gear_rarity_5", new double[] { 1, 5, 25 });
            Chain("rare_div", "Divine Finds", "Find {n} Divine gear pieces.", "Equipment", "gear_rarity_6", new double[] { 1, 3, 10 }, "title_divine");
            Chain("slots", "Fully Equipped", "Have {n} equipment slots filled.", "Equipment", "equipped_slots", new double[] { 1, 4, 8, 10 });
            Chain("set_pieces", "Set Builder", "Wear {n} pieces of the same set.", "Equipment", "set_pieces_max", new double[] { 2, 3, 5 });
            Chain("sets_done", "Set Collector", "Own all five pieces of {n} sets.", "Equipment", "sets_complete", new double[] { 1, 3, 6 });
            Chain("weapons_found", "Arms Dealer", "Find {n} weapons.", "Equipment", "weapons_found", new double[] { 10, 100, 1000, 10000 });
            Chain("gear_enhance", "Gear Smith", "Enhance armour or accessories {n} times.", "Enhancement", "gear_enhancements", new double[] { 1, 10, 100, 1000, 10000 });
            Chain("enhance_rank", "Perfectionist", "Enhance a gear piece to rank {n}.", "Enhancement", "gear_rank_max", new double[] { 1, 5, 10, 15 });
            Chain("enhance_weapon", "Weapon Smith", "Enhance weapons {n} times.", "Enhancement", "ind:enhancements", new double[] { 1, 10, 100, 1000, 10000 });
            Chain("salvage", "Salvager", "Salvage {n} weapons.", "Salvaging", "ind:salvaged_weapons", new double[] { 1, 10, 100, 1000, 10000 });
            Chain("gear_salvage", "Gear Breaker", "Salvage {n} armour or accessory pieces.", "Salvaging", "gear_salvaged", new double[] { 1, 10, 100, 1000 });
            Chain("pets_owned", "Pet Collector", "Own {n} different pets.", "Pets", "pets_owned", new double[] { 1, 5, 10, 20, 31 }, "title_beastmaster");
            Chain("pet_level", "Pet Trainer", "Raise a pet to level {n}.", "Pets", "pet_level_max", new double[] { 10, 25, 50, 75, 100 });
            Chain("pet_evolve", "Evolution", "Evolve pets {n} times.", "Pets", "pet_evolutions", new double[] { 1, 3, 10 });
            Chain("mining", "Prospector", "Mine {n} units of ore.", "Mining", "ind:mined_units", new double[] { 100, 1000, 10000, 100000, 1000000, 10000000 });
            Chain("drills", "Drill Operator", "Buy {n} drills.", "Mining", "ind:drills_purchased", new double[] { 1, 5, 20, 50 });
            Chain("cycles", "Factory Floor", "Complete {n} machine cycles.", "Manufacturing", "ind:machine_cycles", new double[] { 10, 100, 1000, 10000, 100000 }, "title_engineer");
            Chain("machines", "Machinist", "Buy {n} machines.", "Manufacturing", "ind:machines_purchased", new double[] { 1, 5, 20, 50 });
            Chain("research", "Researcher", "Complete {n} research projects.", "Research", "ind:research_completed", new double[] { 1, 5, 10, 20, 40 });
            Chain("facility_up", "Facility Upgrader", "Buy {n} facility upgrades.", "Automation", "ind:facility_upgrades_purchased", new double[] { 1, 10, 50, 200 });
            Chain("auto_sold", "Hands-Free Trader", "Auto-sell {n} weapons.", "Automation", "ind:auto_sold", new double[] { 10, 100, 1000, 10000 });
            Chain("auto_collect", "Hands-Free Looter", "Auto-collect {n} weapons.", "Automation", "ind:auto_collected_weapons", new double[] { 10, 100, 1000, 10000 });
            Chain("money_earned", "Money Maker", "Earn {n} money from combat.", "Money", "money_earned", new double[] { 1e3, 1e5, 1e7, 1e9, 1e12, 1e15, 1e18 }, "title_tycoon");
            Chain("money_held", "Deep Pockets", "Hold {n} money at once.", "Money", "money_held", new double[] { 1e4, 1e6, 1e8, 1e10, 1e13, 1e16 });
            Chain("collections", "Completionist", "Reach {n}% overall collection progress.", "Collections", "collection_percent", new double[] { 10, 25, 50, 75, 100 }, "title_completionist");
            Chain("bestiary", "Naturalist", "Discover {n} bestiary entries.", "Collections", "bestiary_discovered", new double[] { 1, 5, 10, 17 });
            Chain("mastery", "Enemy Scholar", "Reach {n} enemy mastery milestones.", "Collections", "mastery_milestones", new double[] { 1, 10, 25, 50, 100 });
            Chain("challenges", "Challenger", "Complete {n} challenges.", "Challenges", "challenges_completed", new double[] { 1, 5, 10, 25, 50 }, "title_challenger");
            Chain("endgame", "Endgame Path", "Complete {n} endgame milestones.", "Endgame", "endgame_milestones", new double[] { 1, 3, 5, 8 }, "title_endgame");
            Chain("titles", "Title Holder", "Unlock {n} titles.", "Endgame", "titles_unlocked", new double[] { 1, 5, 10, 20 });
            Chain("consumables", "Prepared", "Use {n} consumables.", "Economy", "consumables_used", new double[] { 1, 10, 50, 250 });
            Chain("shop", "Regular Customer", "Make {n} purchases in the shop.", "Economy", "shop_purchases", new double[] { 1, 10, 50, 250 });
            Chain("expansions", "More Room", "Buy {n} inventory expansions.", "Economy", "expansions_bought", new double[] { 1, 5, 10, 20 });
            Chain("playtime", "Dedicated", "Spend {n} hours in the arenas.", "Combat", "active_hours", new double[] { 1, 10, 50, 100, 500, 1000 }, "title_dedicated");
            Chain("achievements", "Achiever", "Unlock {n} achievements.", "Endgame", "achievements_unlocked", new double[] { 10, 50, 100, 200 });
            Chain("pet_kills", "Beast Master", "Defeat {n} enemies with an active pet.", "Pets", "pet_assisted_kills", new double[] { 100, 1000, 10000, 100000 });
        }

        public double ProgressOf(AchievementDef a) { return ExtendedRuntime.Metric(a.metric); }

        /// <summary>Evaluates every chain (called at most about once a second, only when something changed). Each tier unlocks and pays exactly once.</summary>
        public int Evaluate(bool grantRewards)
        {
            Build(); int n = 0;
            foreach (var kv in chains)
            {
                List<AchievementDef> ch = kv.Value; AchievementDef first = null;
                for (int i = 0; i < ch.Count; i++) if (!unlocked.Contains(ch[i].id)) { first = ch[i]; break; }
                if (first == null) continue;
                double v = ExtendedRuntime.Metric(first.metric);
                for (int i = 0; i < ch.Count; i++)
                {
                    AchievementDef a = ch[i];
                    if (unlocked.Contains(a.id)) continue;
                    if (v + 1e-9 < a.target) break;
                    unlocked.Add(a.id); n++; recent.Insert(0, a.id); if (recent.Count > 12) recent.RemoveAt(recent.Count - 1);
                    if (a.title != null) ExtendedRuntime.Titles.Unlock(a.title);
                    if (grantRewards) ExtendedRuntime.GrantAchievementReward(a);
                    ExtendedEvents.RaiseAchievement(a, grantRewards);
                }
            }
            if (n > 0) { ProgressionRuntime.NotifyBonusesChanged(); Changed?.Invoke(); }
            return n;
        }

        public void Collect(List<StatBonus> into)
        {
            Build();
            var sums = new Dictionary<int, double>();
            foreach (AchievementDef a in list) if (unlocked.Contains(a.id) && a.statValue > 0d) { int k = (int)a.stat; sums.TryGetValue(k, out double c); sums[k] = c + a.statValue; }
            foreach (var kv in sums) into.Add(new StatBonus((StatId)kv.Key, BonusKind.Additive, Math.Min(kv.Value, GearConfig.AdditiveCap(BonusSource.Achievement, (StatId)kv.Key)), BonusSource.Achievement, "Achievements"));
        }
    }

    /// <summary>Static events for the presentation layer only (notifications). Subscribers must unsubscribe in OnDisable.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ExtendedEvents
    {
        public static event Action<AchievementDef, bool> Achievement;
        public static event Action<BestiaryEntry, int> MasteryMilestone;
        public static event Action<CollectionCategory, int> CollectionMilestone;
        public static event Action Changed;
        public static void RaiseAchievement(AchievementDef a, bool paid) { Achievement?.Invoke(a, paid); }
        public static void RaiseMasteryMilestone(BestiaryEntry e, int n) { MasteryMilestone?.Invoke(e, n); }
        public static void RaiseCollectionMilestone(CollectionCategory c, int n) { CollectionMilestone?.Invoke(c, n); }
        public static void RaiseChanged() { Changed?.Invoke(); }
    }
}
