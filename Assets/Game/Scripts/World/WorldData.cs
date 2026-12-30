using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.World
{
    // ================================================================================================================================
    // Phase 8 definitions. Everything here is plain code-defined data with STABLE ids (never rename an id: saves refer to them).
    // Numbers are balance anchors, documented in Docs/PHASE8_WORLD.md and Docs/BALANCING.md; no value here is a measured result.
    // ================================================================================================================================

    public enum Classification { Normal = 0, Elite, Rare, Miniboss, ArenaBoss, DimensionBoss }
    public enum SpeciesId { Swarmer = 0, Skitter, Spitter, Brute, Elder, Colossus }
    public enum Behavior { Melee = 0, Skirmisher, Ranged, Heavy, Support, Stomper }

    /// <summary>One enemy species. Multipliers apply to the arena's FIXED base statistics (they never depend on the player).</summary>
    public sealed class SpeciesDef
    {
        public SpeciesId id; public string name, description, modelPrefab;
        public Behavior behavior;
        public double hp = 1, damage = 1, money = 1, xp = 1;
        public float speed = 3f, attackRange = 1.6f, attackInterval = 1f, windup = 0f, preferredDistance = 0f, radius = 0f, scale = 1f;
        public int maxShareOfPopulationPercent = 100;      // support-heavy and ranged-heavy rooms stay playable
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Species
    {
        private static SpeciesDef[] all;
        public static SpeciesDef[] All { get { if (all == null) Build(); return all; } }
        public static SpeciesDef Get(SpeciesId id) { return All[(int)id]; }

        private static void Build()
        {
            all = new[]
            {
                new SpeciesDef { id = SpeciesId.Swarmer, name = "Swarmer", modelPrefab = "Chr_Swarmer", behavior = Behavior.Melee, hp = 1.0, damage = 1.0, money = 1.0, xp = 1.0, speed = 3.0f, attackRange = 1.6f, attackInterval = 1.0f,
                    description = "Basic melee enemy. Weak alone, dangerous in groups." },
                new SpeciesDef { id = SpeciesId.Skitter, name = "Skitter", modelPrefab = "Chr_Skitter", behavior = Behavior.Skirmisher, hp = 0.45, damage = 0.6, money = 0.8, xp = 0.8, speed = 6.2f, attackRange = 1.4f, attackInterval = 0.55f, scale = 0.95f,
                    description = "Fast and fragile. Weaves from side to side and bites quickly." },
                new SpeciesDef { id = SpeciesId.Spitter, name = "Spitter", modelPrefab = "Chr_Spitter", behavior = Behavior.Ranged, hp = 0.7, damage = 0.9, money = 1.3, xp = 1.3, speed = 2.6f, attackRange = 14f, attackInterval = 2.4f, windup = 0.55f, preferredDistance = 9f, maxShareOfPopulationPercent = 30,
                    description = "Keeps its distance and spits slow, dodgeable projectiles after a visible wind-up." },
                new SpeciesDef { id = SpeciesId.Brute, name = "Brute", modelPrefab = "Chr_Brute", behavior = Behavior.Heavy, hp = 3.5, damage = 2.4, money = 3.0, xp = 3.0, speed = 1.9f, attackRange = 2.6f, attackInterval = 2.6f, windup = 0.75f, radius = 2.8f, scale = 1.15f,
                    description = "Slow tank. Its heavy swing is announced by a ground telegraph." },
                new SpeciesDef { id = SpeciesId.Elder, name = "Elder", modelPrefab = "Chr_Elder", behavior = Behavior.Support, hp = 2.0, damage = 0.5, money = 3.0, xp = 3.0, speed = 2.0f, attackRange = 1.8f, attackInterval = 1.6f, radius = 9f, preferredDistance = 6f, maxShareOfPopulationPercent = 8,
                    description = "Support. A pulsing ring marks its aura: nearby enemies deal more damage and move faster (the bonus never stacks)." },
                new SpeciesDef { id = SpeciesId.Colossus, name = "Colossus", modelPrefab = "Chr_Colossus", behavior = Behavior.Stomper, hp = 12.0, damage = 4.0, money = 9.0, xp = 9.0, speed = 1.5f, attackRange = 5.5f, attackInterval = 4.2f, windup = 1.1f, radius = 6f, scale = 1.35f, maxShareOfPopulationPercent = 6,
                    description = "Enormous and slow. Its stomp hits a wide circle after a long, clear wind-up." },
            };
        }
    }

    /// <summary>How a classification changes the species statistics. Not every multiplier applies to every statistic.</summary>
    public sealed class ClassDef
    {
        public Classification id; public string name, icon;
        public double hp = 1, damage = 1, speed = 1, money = 1, xp = 1, loot = 1, mastery = 1;
        public float scale = 1f;
        public Maps.MapMarkerKind marker = Maps.MapMarkerKind.Enemy;
        public bool sharesPopulation = true;
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Classes
    {
        private static ClassDef[] all;
        public static ClassDef Get(Classification c) { if (all == null) Build(); return all[(int)c]; }
        private static void Build()
        {
            all = new[]
            {
                new ClassDef { id = Classification.Normal, name = "Normal", icon = "target" },
                new ClassDef { id = Classification.Elite, name = "Elite", icon = "star", hp = 5, damage = 1.5, speed = 1.0, money = 4, xp = 4, loot = 3, mastery = 5, scale = 1.25f, marker = Maps.MapMarkerKind.EliteEnemy },
                new ClassDef { id = Classification.Rare, name = "Rare", icon = "clover", hp = 15, damage = 2.0, speed = 1.1, money = 12, xp = 12, loot = 8, mastery = 20, scale = 1.4f, marker = Maps.MapMarkerKind.RareEnemy },
                new ClassDef { id = Classification.Miniboss, name = "Miniboss", icon = "burst", hp = 50, damage = 3.0, speed = 1.0, money = 40, xp = 40, loot = 20, mastery = 100, scale = 1.7f, marker = Maps.MapMarkerKind.Miniboss, sharesPopulation = false },
                new ClassDef { id = Classification.ArenaBoss, name = "Arena Boss", icon = "heart", marker = Maps.MapMarkerKind.Boss, sharesPopulation = false },
                new ClassDef { id = Classification.DimensionBoss, name = "Dimension Boss", icon = "heart", marker = Maps.MapMarkerKind.Boss, sharesPopulation = false },
            };
        }
    }

    // ---------------------------------------------------------------------------------------------------------------- requirements

    public enum ReqKind { CharacterLevel = 0, ArenaKills, BossDefeated, SkillLevel, ArenaMastery,
        // reserved for later systems; evaluating them reports "not available yet" and never silently passes
        Material, Research, Equipment }

    [Serializable]
    public struct Requirement
    {
        public ReqKind kind; public string target; public double amount;
        public Requirement(ReqKind kind, string target, double amount) { this.kind = kind; this.target = target; this.amount = amount; }
    }

    // ---------------------------------------------------------------------------------------------------------------- arenas

    public sealed class ArenaTheme
    {
        public int seed;
        public Color ground = new Color(0.30f, 0.52f, 0.24f);
        public string[] sitePieces = new string[0];        // kit ids used for the hand-placed clusters
        public int[] siteWeights = new int[0];
        public int siteCount = 10, piecesPerSite = 7;
        public string treeRemap;                            // when set every tree id on the edges becomes this one
        public string flavour;
    }

    public sealed class ArenaData
    {
        public string id, dimensionId, name, description, bossId;
        public int index;
        public float halfSize;
        public double enemyHealth, enemyDamage, moneyPerKill, xpPerKill;
        public double dropChance;
        public int itemLevelMin, itemLevelMax;
        public int startPopulation, maxPopulation;
        public float respawnSeconds;
        public double[] speciesWeights = new double[6];
        public double unlockCost;
        public List<Requirement> requirements = new List<Requirement>();
        public int recommendedLevel;
        public ArenaTheme theme;

        public double RecommendedDps { get { return enemyHealth / 2.5d; } }          // advisory: kill a normal enemy in about 2.5 s
        public double RecommendedEffectiveHealth { get { return enemyDamage * 30d; } }  // advisory: survive about 30 hits

        public double CostUnit { get { return moneyPerKill * 25d; } }
        public bool IsFirst { get { return index == 0; } }
    }

    public sealed class DimensionData
    {
        public string id, name, description, bossId;
        public bool playable;
        public Color color;
        public string icon = "dimensions";
        public List<string> arenaIds = new List<string>();
        public List<Requirement> requirements = new List<Requirement>();
        public string lockedText;
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class WorldCatalog
    {
        public const string GrasslandsId = "grasslands";
        public const string FirstArenaId = "greenfields";

        // Stores are created by Ensure (never by a field initializer) so the catalog stays valid after the automatic statics cleanup.
        private static List<DimensionData> dimensionsStore;
        private static List<ArenaData> arenasStore;
        private static Dictionary<string, ArenaData> arenaByIdStore;
        private static Dictionary<string, DimensionData> dimByIdStore;
        private static List<DimensionData> dimensions { get { return dimensionsStore ?? (dimensionsStore = new List<DimensionData>()); } }
        private static List<ArenaData> arenas { get { return arenasStore ?? (arenasStore = new List<ArenaData>()); } }
        private static Dictionary<string, ArenaData> arenaById { get { return arenaByIdStore ?? (arenaByIdStore = new Dictionary<string, ArenaData>()); } }
        private static Dictionary<string, DimensionData> dimById { get { return dimByIdStore ?? (dimByIdStore = new Dictionary<string, DimensionData>()); } }
        private static bool built;

        public static IReadOnlyList<DimensionData> Dimensions { get { Ensure(); return dimensions; } }
        public static IReadOnlyList<ArenaData> Arenas { get { Ensure(); return arenas; } }
        public static bool TryArena(string id, out ArenaData a) { Ensure(); a = null; return id != null && arenaById.TryGetValue(id, out a); }
        public static bool TryDimension(string id, out DimensionData d) { Ensure(); d = null; return id != null && dimById.TryGetValue(id, out d); }
        public static ArenaData Arena(int index) { Ensure(); return arenas[Mathf.Clamp(index, 0, arenas.Count - 1)]; }
        public static ArenaData First { get { Ensure(); return arenas[0]; } }
        public static List<ArenaData> ArenasOf(string dimensionId)
        {
            Ensure();
            var list = new List<ArenaData>();
            for (int i = 0; i < arenas.Count; i++) if (arenas[i].dimensionId == dimensionId) list.Add(arenas[i]);
            return list;
        }

        /// <summary>Adds a dimension after release: ship its definitions and arenas through this method (see Docs/PHASE8_WORLD.md).</summary>
        public static void Register(DimensionData d, IEnumerable<ArenaData> newArenas)
        {
            Ensure();
            if (d == null || string.IsNullOrEmpty(d.id) || dimById.ContainsKey(d.id)) return;
            dimensions.Add(d); dimById[d.id] = d;
            if (newArenas == null) return;
            foreach (ArenaData a in newArenas)
            {
                if (a == null || string.IsNullOrEmpty(a.id) || arenaById.ContainsKey(a.id)) continue;
                a.dimensionId = d.id; a.index = arenas.Count;
                arenas.Add(a); arenaById[a.id] = a; d.arenaIds.Add(a.id);
            }
        }

        private static void Ensure()
        {
            if (built && arenasStore != null && arenasStore.Count > 0) return;
            built = true;
            dimensionsStore = new List<DimensionData>(); arenasStore = new List<ArenaData>(); arenaByIdStore = new Dictionary<string, ArenaData>(); dimByIdStore = new Dictionary<string, DimensionData>();
            BuildGrasslands();
            string[][] future =
            {
                new[] { "wasteland", "Wasteland", "A scorched, broken world of rusted ruins.", "70,52,38" },
                new[] { "forgotten_sands", "Forgotten Sands", "Endless dunes hiding buried temples.", "216,178,96" },
                new[] { "frozen_realm", "Frozen Realm", "A frozen world of ice and howling wind.", "130,190,235" },
                new[] { "inferno", "Inferno", "Rivers of fire and burning stone.", "230,90,40" },
                new[] { "cyberworld", "Cyberworld", "A neon grid of machines and light.", "60,220,230" },
                new[] { "void", "Void", "Fractured islands drifting in the dark.", "120,70,190" },
                new[] { "celestial_realm", "Celestial Realm", "Golden halls above the clouds.", "250,220,120" },
            };
            for (int i = 0; i < future.Length; i++)
            {
                string[] c = future[i]; string[] rgb = c[3].Split(',');
                var d = new DimensionData { id = c[0], name = c[1], description = c[2], playable = false,
                    color = new Color(int.Parse(rgb[0]) / 255f, int.Parse(rgb[1]) / 255f, int.Parse(rgb[2]) / 255f),
                    lockedText = "Gameplay for this dimension is not available yet." };
                if (i == 0) d.requirements.Add(new Requirement(ReqKind.BossDefeated, "heart_of_the_wild", 1));
                dimensions.Add(d); dimById[d.id] = d;
            }
        }

        private static void BuildGrasslands()
        {
            var g = new DimensionData { id = GrasslandsId, name = "Grasslands", playable = true, color = new Color(0.36f, 0.68f, 0.30f), bossId = "heart_of_the_wild",
                description = "The first dimension: rolling fields, old ruins and deep forests, ruled by the Heart of the Wild." };
            dimensions.Add(g); dimById[g.id] = g;

            // name, id, description, halfSize, hp, dmg, money, xp, drop%, ilvl min/max, pop start/max, respawn, cost, recLevel, species weights (Swarmer, Skitter, Spitter, Brute, Elder, Colossus)
            AddArena("greenfields", "Greenfields", "Open grasslands. A gentle place to start, and a good place to keep farming.", 75, 30, 5, 10, 5, 0.05, 1, 8, 10, 100, 2.0f, 0, 1,
                new double[] { 100, 0, 0, 0, 0, 0 }, null, new Color(0.30f, 0.52f, 0.24f));
            AddArena("overgrown_fields", "Overgrown Fields", "Thick vegetation and winding natural paths. Skitters dart through the grass.", 78, 300, 12, 25, 12, 0.05, 8, 20, 15, 125, 2.0f, 1500, 6,
                new double[] { 70, 30, 0, 0, 0, 0 }, new[] { new Requirement(ReqKind.CharacterLevel, null, 5), new Requirement(ReqKind.ArenaKills, "greenfields", 200) }, new Color(0.40f, 0.58f, 0.22f));
            AddArena("forgotten_ruins", "Forgotten Ruins", "Ancient structures and broken walls. Spitters hold the high ground.", 82, 1000, 30, 65, 32, 0.05, 18, 32, 20, 150, 2.0f, 20000, 16,
                new double[] { 45, 30, 25, 0, 0, 0 }, new[] { new Requirement(ReqKind.CharacterLevel, null, 15), new Requirement(ReqKind.ArenaKills, "overgrown_fields", 400), new Requirement(ReqKind.BossDefeated, "swarmer_king", 1) }, new Color(0.46f, 0.50f, 0.42f));
            AddArena("wildwood", "Wildwood", "A dense forest. Brutes crash through the undergrowth.", 86, 3500, 75, 175, 88, 0.05, 28, 44, 25, 175, 2.0f, 250000, 26,
                new double[] { 35, 25, 20, 20, 0, 0 }, new[] { new Requirement(ReqKind.CharacterLevel, null, 25), new Requirement(ReqKind.ArenaKills, "forgotten_ruins", 600), new Requirement(ReqKind.SkillLevel, "combat", 10) }, new Color(0.20f, 0.40f, 0.20f));
            AddArena("ancient_grove", "Ancient Grove", "A mystical grove of standing stones. Elders strengthen the horde.", 90, 12000, 180, 500, 250, 0.05, 40, 58, 30, 200, 2.0f, 1500000, 38,
                new double[] { 30, 22, 18, 18, 12, 0 }, new[] { new Requirement(ReqKind.CharacterLevel, null, 38), new Requirement(ReqKind.BossDefeated, "wildwood_behemoth", 1), new Requirement(ReqKind.ArenaMastery, "wildwood", 10) }, new Color(0.24f, 0.50f, 0.42f));
            AddArena("corrupted_forest", "Corrupted Forest", "Dead trees and sickly ground. Everything here fights harder.", 95, 45000, 450, 1500, 750, 0.05, 52, 72, 35, 250, 2.0f, 15000000, 52,
                new double[] { 25, 22, 18, 16, 10, 9 }, new[] { new Requirement(ReqKind.CharacterLevel, null, 52), new Requirement(ReqKind.ArenaKills, "ancient_grove", 800), new Requirement(ReqKind.SkillLevel, "boss_hunting", 5) }, new Color(0.30f, 0.22f, 0.36f));
            AddArena("guardians_domain", "Guardian's Domain", "A fortified ancient site. Colossi guard the walls.", 100, 150000, 1200, 5000, 2500, 0.05, 66, 88, 40, 300, 2.0f, 150000000, 68,
                new double[] { 20, 18, 18, 18, 14, 12 }, new[] { new Requirement(ReqKind.CharacterLevel, null, 68), new Requirement(ReqKind.BossDefeated, "corrupted_guardian", 1), new Requirement(ReqKind.ArenaMastery, "corrupted_forest", 15), new Requirement(ReqKind.SkillLevel, "arena_mastery", 10) }, new Color(0.42f, 0.42f, 0.40f));
            AddArena("heart_of_grasslands", "Heart of Grasslands", "The living centre of the dimension, full of ancient landmarks and every kind of enemy.", 105, 500000, 3000, 15000, 7500, 0.05, 80, 100, 50, 350, 2.0f, 1500000000, 85,
                new double[] { 17, 17, 17, 17, 16, 16 }, new[] { new Requirement(ReqKind.CharacterLevel, null, 85), new Requirement(ReqKind.BossDefeated, "grand_colossus", 1), new Requirement(ReqKind.ArenaMastery, "guardians_domain", 20) }, new Color(0.28f, 0.58f, 0.34f));

            string[] bosses = { "swarmer_king", "broodmother", "ruin_sentinel", "wildwood_behemoth", "ancient_elder", "corrupted_guardian", "grand_colossus", "heart_of_the_wild" };
            for (int i = 0; i < arenas.Count && i < bosses.Length; i++) arenas[i].bossId = bosses[i];

            // themes (environment). Greenfields keeps its hand-authored layout (theme seed = the original one).
            Theme(1, 2002, new[] { "Env_Bush_A", "Env_Bush_B", "Env_Bush_Flowering", "Env_Log_Fallen_A", "Env_Log_Fallen_B", "Env_Tree_Birch", "Env_Rock_C" }, new[] { 4, 4, 4, 2, 2, 2, 1 }, 12, 6, null, "Tall vegetation, flowers and fallen logs along the natural paths.");
            Theme(2, 2003, new[] { "Env_Ruin_Wall_Broken_A", "Env_Ruin_Wall_Broken_B", "Env_Ruin_Pillar_Broken_A", "Env_Ruin_Pillar_Broken_B", "Env_Ruin_Pillar_Fallen", "Env_Ruin_Arch", "Env_Rock_D", "Env_Landmark_Cairn" }, new[] { 4, 3, 3, 3, 2, 1, 2, 1 }, 10, 7, null, "Broken walls, arches and pillars across the whole field.");
            Theme(3, 2004, new[] { "Env_Tree_OakA", "Env_Tree_OakB", "Env_Tree_OakC", "Env_Tree_Pine", "Env_Tree_Birch", "Env_Log_Fallen_A", "Env_Bush_A", "Env_Rock_D" }, new[] { 4, 3, 3, 4, 3, 2, 2, 1 }, 12, 6, null, "A real forest: tree clusters with open clearings between them.");
            Theme(4, 2005, new[] { "Env_Landmark_Monolith", "Env_Landmark_Cairn", "Env_Tree_Autumn", "Env_Bush_Flowering", "Env_Rock_Cluster", "Env_Boulder_Large", "Env_Tree_OakA" }, new[] { 3, 3, 4, 3, 2, 2, 2 }, 10, 6, null, "Standing stones and glowing flowers among old trees.");
            Theme(5, 2006, new[] { "Env_Tree_Dead", "Env_Tree_Dead", "Env_Tree_Stump", "Env_Log_Fallen_A", "Env_Rock_D", "Env_Boulder_Large", "Env_Rock_Cluster" }, new[] { 6, 3, 3, 2, 2, 1, 1 }, 12, 6, "Env_Tree_Dead", "Dead trees and dark, sickly ground.");
            Theme(6, 2007, new[] { "Env_Ruin_Wall_Broken_A", "Env_Ruin_Arch", "Env_Ruin_Pillar_Broken_A", "Env_Ruin_Platform", "Env_Landmark_Monolith", "Env_Boulder_Large", "Env_Ruin_Steps" }, new[] { 4, 2, 4, 2, 2, 2, 1 }, 10, 7, null, "Fortified walls and arches around open courtyards.");
            Theme(7, 2008, new[] { "Env_Landmark_Monolith", "Env_Landmark_Well", "Env_Ruin_Arch", "Env_Tree_OakA", "Env_Tree_Autumn", "Env_Boulder_Large", "Env_Landmark_Cairn", "Env_Ruin_Pillar_Broken_A" }, new[] { 3, 2, 2, 3, 3, 2, 2, 2 }, 11, 7, null, "Major landmarks: monoliths, a well, arches and great trees.");
        }

        private static void Theme(int index, int seed, string[] pieces, int[] weights, int sites, int perSite, string remap, string flavour)
        {
            ArenaTheme t = arenas[index].theme;
            t.seed = seed; t.sitePieces = pieces; t.siteWeights = weights; t.siteCount = sites; t.piecesPerSite = perSite; t.treeRemap = remap; t.flavour = flavour;
        }

        private static void AddArena(string id, string name, string desc, float half, double hp, double dmg, double money, double xp, double drop, int lvMin, int lvMax,
            int popStart, int popMax, float respawn, double cost, int recLevel, double[] weights, Requirement[] reqs, Color ground)
        {
            var a = new ArenaData { id = id, name = name, description = desc, halfSize = half, enemyHealth = hp, enemyDamage = dmg, moneyPerKill = money, xpPerKill = xp, dropChance = drop,
                itemLevelMin = lvMin, itemLevelMax = lvMax, startPopulation = popStart, maxPopulation = popMax, respawnSeconds = respawn, unlockCost = cost, recommendedLevel = recLevel,
                speciesWeights = weights, dimensionId = GrasslandsId, index = arenas.Count, theme = new ArenaTheme { ground = ground } };
            if (reqs != null) a.requirements.AddRange(reqs);
            arenas.Add(a); arenaById[id] = a; dimById[GrasslandsId].arenaIds.Add(id);
        }
    }
}
