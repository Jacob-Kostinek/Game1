using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.World
{
    // ================================================================================================================================
    // Phase 11 world expansion: the seven dimensions after Grasslands (Wasteland ... Celestial Realm), 63 new arenas and 21 new bosses.
    // Everything is data-driven from the tables below; ids are STABLE (saves refer to them). All numbers are design anchors, not measurements.
    // Arena ids: "<dimension>_<n>" (e.g. wasteland_1). Existing Grasslands content is untouched.
    // ================================================================================================================================

    /// <summary>Visual identity of one dimension: ground colour, atmosphere and the prefix of its environment-kit prefabs (Env_&lt;Key&gt;_...).</summary>
    public sealed class DimensionStyle
    {
        public string id, key;
        public Color ground, ambient, fogColor, background;
        public float fogDensity;
        public string[] enemyNames;                // display names of the 6 species variants in this dimension (Swarmer..Colossus)
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class WorldExpansion
    {
        // dimension table ---------------------------------------------------------------------------------------------------------
        private sealed class Dim
        {
            public string id, name, desc, key;
            public int rgbR, rgbG, rgbB;
            public int recFrom, recTo, ilvlFrom, ilvlTo;
            public double entryRatio, growth;
            public string[] arenas;            // "Name|description"
            public int[] bossAt;               // arena indexes (0-based) of the three bosses; the last one is the dimension boss
            public string[] bosses;            // "id|Name|species|mechanics hint"
            public string[] sitePool;          // Grasslands-vocabulary piece ids (remapped to the dimension kit when built)
            public string[] enemyNames;
            public float[] ground, ambient, fog, bg; public float fogDensity;
        }

        private static Dim[] dimsStore;
        private static Dim[] Dims { get { return dimsStore ?? (dimsStore = BuildDims()); } }
        private static Dictionary<string, DimensionStyle> stylesStore;

        private static Dim[] BuildDims()
        {
            return new[]
            {
                new Dim { id = "wasteland", name = "Wasteland", key = "Wasteland", desc = "A scorched, broken world of rusted ruins, scrap heaps and dead machines.", rgbR = 70, rgbG = 52, rgbB = 38,
                    recFrom = 88, recTo = 93, ilvlFrom = 103, ilvlTo = 125, entryRatio = 2.0, growth = 2.3, bossAt = new[] { 1, 3, 5 },
                    arenas = new[] {
                        "Rustfields|Flat dust plains scattered with rusted machinery. A forgiving first step out of Grasslands.",
                        "Scrap Sprawl|Mountains of scrap form natural lanes. Skitters dart between the heaps.",
                        "Broken Highway|A collapsed road with wrecks to fight around. Spitters hold the high ground.",
                        "Foundry Ruins|Cold furnaces and rusted gantries. Brutes smash through the walkways.",
                        "Dust Basin|A wide sunken basin swept by dust. Elders keep the horde together.",
                        "Heart of the Wastes|The great scrapyard at the centre of the dimension, patrolled by every kind of enemy." },
                    bosses = new[] {
                        "scrap_marauder|Scrap Marauder|Brute|Slams and charges through the scrap lanes, then calls Swarmers.",
                        "foundry_overseer|Foundry Overseer|Colossus|Heavy slams, expanding rings and shockwaves. Its summoned Brutes appear in the last phase.",
                        "scrap_tyrant|The Scrap Tyrant|Colossus|Ruler of the Wasteland. Four phases using slams, charges, projectile fans, rings and shockwaves." },
                    sitePool = new[] { "Env_Rock_Cluster", "Env_Boulder_Large", "Env_Ruin_Wall_Broken_A", "Env_Ruin_Pillar_Broken_A", "Env_Landmark_Cairn", "Env_Tree_Dead", "Env_Ruin_Pillar_Fallen", "Env_Rock_D" },
                    enemyNames = new[] { "Scrap Crawler", "Rust Skitter", "Slag Spitter", "Scrap Brute", "Foundry Elder", "Wreck Colossus" },
                    ground = new[] { .27f, .21f, .16f }, ambient = new[] { .36f, .30f, .24f }, fog = new[] { .46f, .37f, .28f }, bg = new[] { .40f, .32f, .25f }, fogDensity = 0.004f },
                new Dim { id = "forgotten_sands", name = "Forgotten Sands", key = "Sands", desc = "Endless dunes hiding buried temples, obelisks and sunken halls.", rgbR = 216, rgbG = 178, rgbB = 96,
                    recFrom = 94, recTo = 99, ilvlFrom = 128, ilvlTo = 150, entryRatio = 2.0, growth = 2.2, bossAt = new[] { 1, 4, 6 },
                    arenas = new[] {
                        "Dune Edge|Low dunes and wind-carved stone. Easy footing, constant sand haze.",
                        "Sunken Caravan Road|The remains of an old trade road. Skitters ambush from behind the wrecks.",
                        "Obelisk Fields|Rows of leaning obelisks make clear lanes. Spitters hide between them.",
                        "Buried Courtyard|Sandstone walls rise from the dunes. Brutes guard the gates.",
                        "Sandstone Labyrinth|Wide stone corridors and open squares. Elders reinforce every group.",
                        "Sun Temple Steps|Huge steps and platforms. Colossi walk the terraces.",
                        "Heart of the Sands|A vast sunken temple court at the centre of the dimension." },
                    bosses = new[] {
                        "dune_stalker|Dune Stalker|Skitter|Fast charges and projectile fans while hatching Skitters.",
                        "obelisk_warden|Obelisk Warden|Colossus|Slams, rings and travelling shockwaves between the obelisks.",
                        "sandstorm_sovereign|Sandstorm Sovereign|Colossus|Ruler of the Forgotten Sands. Four phases of rings, fans, charges and shockwaves." },
                    sitePool = new[] { "Env_Ruin_Wall_Broken_A", "Env_Ruin_Wall_Broken_B", "Env_Landmark_Monolith", "Env_Ruin_Arch", "Env_Ruin_Pillar_Broken_A", "Env_Ruin_Platform", "Env_Boulder_Large", "Env_Rock_Cluster" },
                    enemyNames = new[] { "Sand Crawler", "Dune Skitter", "Scarab Spitter", "Sandstone Brute", "Tomb Elder", "Obelisk Colossus" },
                    ground = new[] { .74f, .62f, .38f }, ambient = new[] { .58f, .50f, .36f }, fog = new[] { .78f, .66f, .44f }, bg = new[] { .72f, .62f, .44f }, fogDensity = 0.004f },
                new Dim { id = "frozen_realm", name = "Frozen Realm", key = "Frozen", desc = "A frozen world of ice crystals, snowdrifts and howling wind.", rgbR = 130, rgbG = 190, rgbB = 235,
                    recFrom = 100, recTo = 104, ilvlFrom = 153, ilvlTo = 175, entryRatio = 2.0, growth = 2.1, bossAt = new[] { 2, 5, 7 },
                    arenas = new[] {
                        "Snowfields|Open snow and sparse frozen trees. A calm start with long sight lines.",
                        "Frostwood|Frozen pines and drifts. Skitters weave between the trunks.",
                        "Glacier Shelf|Wide ice sheets split by crevasses. Spitters fire across the ice.",
                        "Crystal Caverns|Open caves lit by ice crystals. Brutes smash through the pillars.",
                        "Frozen Lake|A huge frozen lake ringed by cliffs. Elders strengthen the pack.",
                        "Howling Ridge|Wind-scoured ridges with natural lanes. Colossi walk the crests.",
                        "Rimewatch Ruins|Ancient ice-covered fortifications.",
                        "Heart of the Frost|The frozen centre of the dimension, ringed by towering ice spires." },
                    bosses = new[] {
                        "frost_howler|Frost Howler|Spitter|Fans of ice shards while Skitters swarm in.",
                        "glacier_titan|Glacier Titan|Colossus|Slow, massive slams and shockwaves that run across the ice.",
                        "eternal_winter|The Eternal Winter|Elder|Ruler of the Frozen Realm. Four phases of rings, fans, charges and summons." },
                    sitePool = new[] { "Env_Tree_Pine", "Env_Tree_Dead", "Env_Boulder_Large", "Env_Rock_Cluster", "Env_Landmark_Monolith", "Env_Rock_D", "Env_Ruin_Pillar_Broken_A", "Env_Tree_Birch" },
                    enemyNames = new[] { "Frost Crawler", "Ice Skitter", "Shard Spitter", "Glacier Brute", "Rime Elder", "Ice Colossus" },
                    ground = new[] { .76f, .86f, .93f }, ambient = new[] { .52f, .62f, .74f }, fog = new[] { .68f, .80f, .90f }, bg = new[] { .66f, .78f, .88f }, fogDensity = 0.005f },
                new Dim { id = "inferno", name = "Inferno", key = "Inferno", desc = "Rivers of fire, black obsidian and burning stone.", rgbR = 230, rgbG = 90, rgbB = 40,
                    recFrom = 105, recTo = 109, ilvlFrom = 178, ilvlTo = 200, entryRatio = 2.0, growth = 2.0, bossAt = new[] { 2, 5, 8 },
                    arenas = new[] {
                        "Ashen Plains|Grey ash and glowing cracks. Open ground with clear lanes.",
                        "Cinder Fields|Smouldering fields scattered with charred stone.",
                        "Obsidian Flats|Glass-black plains with sharp ridges. Spitters hold the ridges.",
                        "Magma Banks|Lava channels bound the arena. Skitters run the banks.",
                        "Scorched Quarry|Cut stone terraces. Brutes charge down the steps.",
                        "Ember Basilica|Broken halls of black stone. Elders reinforce the horde.",
                        "Ashfall Caldera|A wide caldera ringed by volcanic cliffs.",
                        "Molten Gate|Colossal gates of fused stone. Colossi guard the passes.",
                        "Heart of the Inferno|The burning centre of the dimension." },
                    bosses = new[] {
                        "cinder_hulk|Cinder Hulk|Brute|Charges across the ash and slams. Watch the red circles.",
                        "magma_weaver|Magma Weaver|Elder|Fans of fire, expanding rings and shields. Its Skitter adds are quick.",
                        "lord_of_embers|Lord of Embers|Colossus|Ruler of the Inferno. Four phases using every move." },
                    sitePool = new[] { "Env_Rock_Cluster", "Env_Boulder_Large", "Env_Ruin_Pillar_Broken_A", "Env_Landmark_Monolith", "Env_Ruin_Wall_Broken_A", "Env_Tree_Dead", "Env_Rock_D", "Env_Ruin_Arch" },
                    enemyNames = new[] { "Ember Crawler", "Cinder Skitter", "Magma Spitter", "Obsidian Brute", "Ashen Elder", "Magma Colossus" },
                    ground = new[] { .16f, .12f, .11f }, ambient = new[] { .42f, .24f, .18f }, fog = new[] { .36f, .17f, .10f }, bg = new[] { .24f, .11f, .08f }, fogDensity = 0.006f },
                new Dim { id = "cyberworld", name = "Cyberworld", key = "Cyber", desc = "A neon grid of machines, conduits and light.", rgbR = 60, rgbG = 220, rgbB = 230,
                    recFrom = 110, recTo = 113, ilvlFrom = 203, ilvlTo = 225, entryRatio = 2.0, growth = 1.95, bossAt = new[] { 2, 6, 9 },
                    arenas = new[] {
                        "Data Plaza|A lit plaza of flat panels. Clear lanes and wide sight lines.",
                        "Neon Avenue|Long streets of glowing lines. Skitters sprint down the avenues.",
                        "Circuit Yards|Low machine blocks form cover. Spitters fire from the blocks.",
                        "Conduit Sprawl|Pipes and cables run across the floor. Brutes patrol the junctions.",
                        "Server Canyons|Tall rack walls bound open canyons.",
                        "Hologram Gardens|Light-sculpted plants and platforms. Elders hold the centre.",
                        "Reactor Plaza|A circular reactor court with clear approach lanes.",
                        "Relay Towers|Tall relay pylons create landmarks. Colossi stride between them.",
                        "Mainframe Gate|A huge gate of light and metal.",
                        "Core of the Grid|The glowing centre of the dimension." },
                    bosses = new[] {
                        "rogue_sentinel|Rogue Sentinel|Spitter|Fans of bolts and sweeping rings.",
                        "overclocked_swarmlord|Overclocked Swarmlord|Swarmer|Fast charges with waves of Swarmers.",
                        "core_architect|The Core Architect|Colossus|Ruler of the Cyberworld. Four phases of shields, fans, rings and shockwaves." },
                    sitePool = new[] { "Env_Ruin_Pillar_Broken_A", "Env_Ruin_Platform", "Env_Landmark_Monolith", "Env_Ruin_Arch", "Env_Rock_Cluster", "Env_Ruin_Wall_Broken_A", "Env_Ruin_Steps", "Env_Boulder_Large" },
                    enemyNames = new[] { "Drone Crawler", "Spark Skitter", "Pulse Spitter", "Bulk Frame", "Relay Elder", "Siege Colossus" },
                    ground = new[] { .08f, .11f, .15f }, ambient = new[] { .20f, .30f, .38f }, fog = new[] { .06f, .14f, .20f }, bg = new[] { .05f, .09f, .14f }, fogDensity = 0.005f },
                new Dim { id = "void", name = "Void", key = "Void", desc = "Fractured islands of stone drifting in the dark.", rgbR = 120, rgbG = 70, rgbB = 190,
                    recFrom = 114, recTo = 117, ilvlFrom = 228, ilvlTo = 245, entryRatio = 2.0, growth = 1.9, bossAt = new[] { 3, 7, 10 },
                    arenas = new[] {
                        "Fractured Shore|The edge of the void: broken rock and a pale horizon.",
                        "Drift Fields|Wide stone shelves among slow floating debris.",
                        "Shardfall|Splintered crystals lie across the arena.",
                        "Gloam Terraces|Dark stepped terraces. Skitters flicker between steps.",
                        "Silent Spires|Tall rock spires create landmarks. Spitters hold the spires.",
                        "Rift Crossing|A cracked plain split by glowing rifts.",
                        "Hollow Orbit|A ring of drifting islets around an open centre. Elders hold the ring.",
                        "Umbral Cathedral|Ruined arches of dark stone. Brutes guard the nave.",
                        "Echoing Depths|A deep basin of echoing stone.",
                        "Event Horizon|Stone ring platforms around a dark centre. Colossi stride the rim.",
                        "Heart of the Void|The still centre of the dimension." },
                    bosses = new[] {
                        "rift_stalker|Rift Stalker|Skitter|Blinks across the arena with charges and fans.",
                        "shard_colossus|Shard Colossus|Colossus|Slams and rings of shards.",
                        "voidmaw|The Voidmaw|Elder|Ruler of the Void. Four phases of shields, fans, rings and summons." },
                    sitePool = new[] { "Env_Boulder_Large", "Env_Rock_Cluster", "Env_Ruin_Pillar_Fallen", "Env_Ruin_Platform", "Env_Landmark_Monolith", "Env_Ruin_Pillar_Broken_A", "Env_Rock_D", "Env_Ruin_Arch" },
                    enemyNames = new[] { "Void Crawler", "Rift Skitter", "Gloom Spitter", "Husk Brute", "Umbral Elder", "Void Colossus" },
                    ground = new[] { .14f, .10f, .20f }, ambient = new[] { .26f, .20f, .38f }, fog = new[] { .12f, .08f, .20f }, bg = new[] { .06f, .04f, .11f }, fogDensity = 0.006f },
                new Dim { id = "celestial_realm", name = "Celestial Realm", key = "Celestial", desc = "Golden halls, pale stone and radiant light above the clouds.", rgbR = 250, rgbG = 220, rgbB = 120,
                    recFrom = 118, recTo = 120, ilvlFrom = 248, ilvlTo = 270, entryRatio = 2.0, growth = 1.85, bossAt = new[] { 3, 7, 11 },
                    arenas = new[] {
                        "Cloudgate|A bright landing above the clouds with wide marble lanes.",
                        "Radiant Steps|Broad stairs and platforms of white stone.",
                        "Gilded Court|Open courts with golden pillars. Skitters run the colonnades.",
                        "Sunlit Cloister|Arched walkways around open lawns of light.",
                        "Halo Gardens|Floating gardens of pale stone. Spitters hold the terraces.",
                        "Marble Atrium|A grand atrium of white pillars.",
                        "Skybridge|Wide bridges between floating halls.",
                        "Choir Hall|A long hall of arches. Elders reinforce the horde.",
                        "Aurora Terrace|Open terraces under shifting light.",
                        "Zenith Colonnade|Tall colonnades give clear landmarks. Colossi walk the avenues.",
                        "Throne Approach|The final approach to the apex of the dimension.",
                        "Apex of the Heavens|The radiant summit of the final dimension." },
                    bosses = new[] {
                        "radiant_warden|Radiant Warden|Elder|Shields, rings of light and fans of bolts.",
                        "gilded_sentinel|Gilded Sentinel|Colossus|Slow, huge slams and shockwaves across the marble.",
                        "apex_of_the_heavens|The Apex of the Heavens|Colossus|Ruler of the Celestial Realm. The final four-phase encounter, using every move." },
                    sitePool = new[] { "Env_Ruin_Pillar_Broken_A", "Env_Ruin_Arch", "Env_Ruin_Platform", "Env_Landmark_Monolith", "Env_Ruin_Steps", "Env_Ruin_Wall_Broken_A", "Env_Landmark_Well", "Env_Boulder_Large" },
                    enemyNames = new[] { "Radiant Crawler", "Gilded Skitter", "Halo Spitter", "Marble Brute", "Choir Elder", "Gilded Colossus" },
                    ground = new[] { .90f, .86f, .72f }, ambient = new[] { .68f, .64f, .52f }, fog = new[] { .92f, .88f, .74f }, bg = new[] { .86f, .82f, .70f }, fogDensity = 0.003f },
            };
        }

        /// <summary>Design target for how long a dimension should take, in hours of play (a target to balance towards, NOT a measurement).</summary>
        public static string TargetHours(string dimensionId)
        {
            switch (dimensionId)
            {
                case "grasslands": return "Starting dimension";
                case "wasteland": return "about 5-10 h";
                case "forgotten_sands": return "about 15-30 h";
                case "frozen_realm": return "about 40-60 h";
                case "inferno": return "about 80-120 h";
                case "cyberworld": return "about 150-200 h";
                case "void": return "about 250-350 h";
                case "celestial_realm": return "500 h and beyond";
                default: return "-";
            }
        }

        /// <summary>One exclusive trophy material per new boss: material id, display name, boss id/name, dimension key and tier. Used by MaterialCatalog and DropTables.</summary>
        public struct Trophy { public string materialId, name, bossId, bossName, dimensionId; public int tier; public Color color; }

        public static List<Trophy> Trophies()
        {
            string[] suffix = { "Core", "Relic", "Shard", "Ember", "Chip", "Sliver", "Halo" };
            var list = new List<Trophy>();
            int tier = 9, di = 0;
            foreach (Dim d in Dims)
            {
                Color c = C(d.ground, 1.9f);
                for (int b = 0; b < 3; b++, tier++)
                {
                    string[] f = d.bosses[b].Split('|');
                    string nm = f[1].StartsWith("The ") ? f[1].Substring(4) : f[1];
                    list.Add(new Trophy { materialId = "trophy_" + f[0], name = nm + " " + suffix[di], bossId = f[0], bossName = f[1], dimensionId = d.id, tier = tier, color = c });
                }
                di++;
            }
            return list;
        }

        public static bool TryTrophy(string bossId, out Trophy trophy)
        {
            foreach (Trophy t in Trophies()) if (t.bossId == bossId) { trophy = t; return true; }
            trophy = default(Trophy); return false;
        }

        /// <summary>Per-dimension resources: two raw drops, one refined material and the fragment rarity (0-6) the dimension forging recipe produces.</summary>
        public static readonly string[][] DimMaterials =
        {
            new[] { "wasteland", "rust_alloy", "Rust Alloy", "scrap_wiring", "Scrap Wiring", "forged_scrap", "Forged Scrap", "2" },
            new[] { "forgotten_sands", "sunstone", "Sunstone", "dune_glass", "Dune Glass", "tempered_glass", "Tempered Glass", "2" },
            new[] { "frozen_realm", "frost_crystal", "Frost Crystal", "glacial_ice", "Glacial Ice", "cold_core", "Cold Core", "3" },
            new[] { "inferno", "obsidian_shard", "Obsidian Shard", "ember_ore", "Ember Ore", "molten_alloy", "Molten Alloy", "3" },
            new[] { "cyberworld", "data_core", "Data Core", "neon_filament", "Neon Filament", "quantum_lattice", "Quantum Lattice", "4" },
            new[] { "void", "void_shard", "Void Shard", "dark_matter", "Dark Matter", "stabilised_void", "Stabilised Void", "4" },
            new[] { "celestial_realm", "radiant_gold", "Radiant Gold", "starlight_dust", "Starlight Dust", "celestial_alloy", "Celestial Alloy", "5" },
        };

        /// <summary>Key used in model names (Chr_&lt;Key&gt;_&lt;Species&gt;) for a dimension id; null for Grasslands.</summary>
        public static string ModelKey(string dimensionId)
        {
            switch (dimensionId)
            {
                case "wasteland": return "Wasteland"; case "forgotten_sands": return "Sands"; case "frozen_realm": return "Frozen"; case "inferno": return "Inferno";
                case "cyberworld": return "Cyber"; case "void": return "Void"; case "celestial_realm": return "Celestial"; default: return null;
            }
        }

        private static string MoveText(BossMove m)
        {
            switch (m)
            {
                case BossMove.Slam: return "ground slam"; case BossMove.Fan: return "projectile fan"; case BossMove.Charge: return "charge"; case BossMove.Summon: return "summons";
                case BossMove.Nova: return "expanding ring"; case BossMove.Shockwaves: return "shockwaves"; case BossMove.Meteors: return "falling zones on you";
                case BossMove.Spiral: return "spiral stream"; case BossMove.Barrage: return "aimed bursts"; case BossMove.Cross: return "four-way lines";
                case BossMove.Leap: return "leap"; default: return "barrier (kill its adds to break it)";
            }
        }

        /// <summary>Model asset name of a new boss (Chr_Boss&lt;Key&gt;&lt;1..3&gt;_&lt;Species&gt;), or null for Grasslands bosses.</summary>
        public static string BossModelName(string bossId)
        {
            if (string.IsNullOrEmpty(bossId)) return null;
            foreach (Dim d in Dims)
                for (int b = 0; b < d.bosses.Length; b++)
                {
                    string[] f = d.bosses[b].Split('|');
                    if (f[0] == bossId) return "Chr_Boss" + ModelKey(d.id) + (b + 1) + "_" + f[2];
                }
            return null;
        }

        /// <summary>Enemy damage grows with (health ratio) to this power. Weapons grow 10 % per item level; flat armour stats grow x1.045 per item level above 100 (GearConfig.FlatGeometricGrowth). Tuned together, see Docs/BALANCING.md.</summary>
        public const double DamageExponent = 0.30d;

        public static int NewArenaCount { get { int n = 0; foreach (Dim d in Dims) n += d.arenas.Length; return n; } }
        public static int NewBossCount { get { return Dims.Length * 3; } }

        private static Color C(float[] f, float mul = 1f) { return new Color(Mathf.Clamp01(f[0] * mul), Mathf.Clamp01(f[1] * mul), Mathf.Clamp01(f[2] * mul)); }

        // ----------------------------------------------------------------------------------------------------------------- catalog build

        /// <summary>Registers the seven expansion dimensions and their arenas (called by WorldCatalog.Ensure after Grasslands).</summary>
        public static void Build()
        {
            int prevIl = 100; double hp = 500000d, dmg = 3000d, money = 15000d, xp = 7500d;
            string prevBoss = "heart_of_the_wild", prevDim = WorldCatalog.GrasslandsId;
            int global = 0;
            foreach (Dim d in Dims)
            {
                var dim = new DimensionData { id = d.id, name = d.name, description = d.desc, playable = true, color = new Color(d.rgbR / 255f, d.rgbG / 255f, d.rgbB / 255f),
                    bossId = d.bosses[d.bosses.Length - 1].Split('|')[0], lockedText = "Defeat the ruler of the previous dimension to enter." };
                dim.requirements.Add(new Requirement(ReqKind.BossDefeated, prevBoss, 1));
                var list = new List<ArenaData>();
                int n = d.arenas.Length;
                for (int i = 0; i < n; i++, global++)
                {
                    float t0 = n > 1 ? (float)i / (n - 1) : 1f;
                    int il = Mathf.RoundToInt(Mathf.Lerp(d.ilvlFrom, d.ilvlTo, t0));
                    // enemy health tracks the item-level growth of weapons (+10 % damage per item level) with a small margin, so each step up is a real step up
                    double ratio = Math.Max(1.3d, Math.Pow(1.10d, il - prevIl) * 1.07d);
                    prevIl = il;
                    hp *= ratio; dmg *= Math.Pow(ratio, DamageExponent); money *= Math.Pow(ratio, 0.92); xp *= Math.Pow(ratio, 0.92);
                    float t = n > 1 ? (float)i / (n - 1) : 1f;
                    int rec = Mathf.RoundToInt(Mathf.Lerp(d.recFrom, d.recTo, t));
                    int ilMax = Mathf.RoundToInt(Mathf.Lerp(d.ilvlFrom, d.ilvlTo, t));
                    string[] nd = d.arenas[i].Split('|');
                    string arenaId = d.id + "_" + (i + 1);
                    var a = new ArenaData { id = arenaId, name = nd[0], description = nd[1], halfSize = Mathf.Min(150f, 108f + global * 0.65f),
                        enemyHealth = Math.Round(hp), enemyDamage = Math.Round(dmg), moneyPerKill = Math.Round(money), xpPerKill = Math.Round(xp), dropChance = 0.05,
                        itemLevelMin = Math.Max(1, ilMax - 20), itemLevelMax = ilMax, startPopulation = Mathf.Min(60, 50 + global / 6), maxPopulation = Mathf.Min(400, 350 + global),
                        respawnSeconds = 2.0f, unlockCost = Math.Round(money * 100000d), recommendedLevel = rec, speciesWeights = Weights(t, global) };
                    // requirements: level, previous arena (or the previous dimension's ruler for the first arena), a boss when the previous arena had one, mastery every third arena
                    a.requirements.Add(new Requirement(ReqKind.CharacterLevel, null, Math.Max(1, rec - 4)));
                    if (i == 0) a.requirements.Add(new Requirement(ReqKind.BossDefeated, prevBoss, 1));
                    else
                    {
                        ArenaData prev = list[i - 1];
                        a.requirements.Add(new Requirement(ReqKind.ArenaKills, prev.id, 400 + 60 * i));
                        if (prev.bossId != null) a.requirements.Add(new Requirement(ReqKind.BossDefeated, prev.bossId, 1));
                        if (i % 3 == 0) a.requirements.Add(new Requirement(ReqKind.ArenaMastery, prev.id, 8 + i));
                    }
                    a.theme = MakeTheme(d, i, global);
                    for (int b = 0; b < 3; b++) if (d.bossAt[b] == i) a.bossId = d.bosses[b].Split('|')[0];
                    list.Add(a);
                }
                WorldCatalog.Register(dim, list);
                prevBoss = dim.bossId; prevDim = d.id;
            }
            if (string.IsNullOrEmpty(prevDim)) return;
        }

        private static ArenaTheme MakeTheme(Dim d, int i, int global)
        {
            // rotate through the dimension's site pool so every arena of a dimension has a different mix (weights stay deterministic)
            int len = d.sitePool.Length, take = 6;
            var pieces = new string[take]; var weights = new int[take];
            for (int k = 0; k < take; k++) { pieces[k] = d.sitePool[(i * 2 + k) % len]; weights[k] = 4 - (k % 3); }
            return new ArenaTheme { seed = 3000 + global * 17, ground = C(d.ground, 0.92f + 0.04f * (i % 4)), sitePieces = pieces, siteWeights = weights,
                siteCount = 9 + (i % 4) + global / 12,   // later arenas are bigger (up to 150 m half size), so they get more sites to stay above the "nearly empty" limit
                 piecesPerSite = 6 + (i % 2), treeRemap = null, flavour = d.desc };
        }

        // species mix: simple melee early, every archetype later (never more than ~30 % of one support/ranged type)
        private static double[] Weights(float t, int global)
        {
            double[] w = { 34 - 16 * t, 22 - 4 * t, 16 + 2 * t, 12 + 8 * t, 8 + 6 * t, 8 + 8 * t };
            double s = 0; for (int i = 0; i < 6; i++) s += w[i];
            for (int i = 0; i < 6; i++) w[i] = Math.Round(w[i] * 100d / s, 1);
            return w;
        }

        // ----------------------------------------------------------------------------------------------------------------- styles / variants

        public static DimensionStyle StyleOf(string dimensionId)
        {
            if (stylesStore == null) stylesStore = new Dictionary<string, DimensionStyle>();
            if (stylesStore.TryGetValue(dimensionId ?? "", out DimensionStyle s)) return s;
            foreach (Dim d in Dims)
                if (d.id == dimensionId)
                {
                    s = new DimensionStyle { id = d.id, key = d.key, ground = C(d.ground), ambient = C(d.ambient), fogColor = C(d.fog), background = C(d.bg), fogDensity = d.fogDensity, enemyNames = d.enemyNames };
                    stylesStore[d.id] = s; return s;
                }
            return null;
        }

        /// <summary>Player-facing name of a species in a dimension ("Scrap Crawler" for a Swarmer in the Wasteland). Grasslands and unknown dimensions use the base name.</summary>
        public static string EnemyName(string dimensionId, SpeciesId species)
        {
            DimensionStyle s = StyleOf(dimensionId);
            return s != null && s.enemyNames != null && (int)species < s.enemyNames.Length ? s.enemyNames[(int)species] : Species.Get(species).name;
        }

        /// <summary>Maps a Grasslands-vocabulary kit id to the dimension's own kit id (Env_Tree_OakA in Inferno becomes Env_Inferno_Tree_A). Grasslands ids are returned unchanged.</summary>
        public static string RemapKit(string dimensionId, string id)
        {
            DimensionStyle s = StyleOf(dimensionId);
            if (s == null || string.IsNullOrEmpty(id) || !id.StartsWith("Env_")) return id;
            string rest = id.Substring(4);
            switch (rest)
            {
                case "Tree_OakA": rest = "Tree_A"; break;
                case "Tree_OakB": rest = "Tree_B"; break;
                case "Tree_OakC": rest = "Tree_C"; break;
                case "Tree_Autumn": rest = "Tree_D"; break;
                case "Tree_Birch": rest = "Tree_E"; break;
                case "Tree_Pine": rest = "Tree_F"; break;
                case "Bush_A": rest = "Plant_A"; break;
                case "Bush_B": rest = "Plant_B"; break;
                case "Bush_Flowering": rest = "Plant_C"; break;
                case "Grass_A": rest = "Tuft_A"; break;
                case "Grass_B": rest = "Tuft_B"; break;
                case "Grass_Tall": rest = "Tuft_Tall"; break;
                case "Flowers_A": rest = "Accent_A"; break;
                case "Flowers_B": rest = "Accent_B"; break;
                case "Flowers_C": rest = "Accent_C"; break;
                case "Boundary_Cliff_6m": rest = "Boundary_Tall_6m"; break;
                case "Boundary_Hedge_4m": rest = "Boundary_Low_4m"; break;
                case "Ground_GrassLight": rest = "Ground_Light"; break;
                case "Ground_GrassDark": rest = "Ground_Dark"; break;
            }
            return "Env_" + s.key + "_" + rest;
        }

        /// <summary>Every kit id a dimension's arenas can ask for (used by the Blender scripts' checklist, the registry check and the self-test).</summary>
        public static List<string> KitIds(string dimensionId)
        {
            var set = new SortedSet<string>();
            foreach (ArenaData a in WorldCatalog.ArenasOf(dimensionId))
            {
                // the base layout vocabulary + this arena's site pieces
                foreach (string v in BaseVocabulary) set.Add(RemapKit(dimensionId, v));
                if (a.theme != null && a.theme.sitePieces != null) foreach (string p in a.theme.sitePieces) set.Add(RemapKit(dimensionId, p));
            }
            return new List<string>(set);
        }

        public static readonly string[] BaseVocabulary =
        {
            "Env_Tree_OakA","Env_Tree_OakB","Env_Tree_OakC","Env_Tree_Autumn","Env_Tree_Birch","Env_Tree_Pine","Env_Tree_Dead","Env_Tree_Stump",
            "Env_Bush_A","Env_Bush_B","Env_Bush_Flowering","Env_Grass_A","Env_Grass_B","Env_Grass_Tall","Env_Flowers_A","Env_Flowers_B","Env_Flowers_C",
            "Env_Rock_C","Env_Rock_D","Env_Rock_E","Env_Rock_F","Env_Rock_Cluster","Env_Boulder_Large","Env_Log_Fallen_A","Env_Log_Fallen_B",
            "Env_Ruin_Wall_Broken_A","Env_Ruin_Wall_Broken_B","Env_Ruin_Pillar_Broken_A","Env_Ruin_Pillar_Broken_B","Env_Ruin_Pillar_Fallen","Env_Ruin_Arch","Env_Ruin_Platform","Env_Ruin_Steps",
            "Env_Landmark_Monolith","Env_Landmark_Cairn","Env_Landmark_Signpost","Env_Landmark_Well","Env_Landmark_RespawnCircle",
            "Env_Boundary_Cliff_6m","Env_Boundary_Hedge_4m","Env_Ground_GrassLight","Env_Ground_GrassDark","Env_Ground_Dirt_A","Env_Ground_Dirt_B","Env_Path_Straight_4m","Env_Path_Bend_90"
        };

        // ----------------------------------------------------------------------------------------------------------------- bosses

        internal static void AddBosses(Action<BossData> add)
        {
            int ordinal = 0;
            foreach (Dim d in Dims)
            {
                for (int b = 0; b < 3; b++, ordinal++)
                {
                    string[] f = d.bosses[b].Split('|');
                    SpeciesId model = (SpeciesId)Enum.Parse(typeof(SpeciesId), f[2]);
                    string arenaId = d.id + "_" + (d.bossAt[b] + 1);
                    bool ruler = b == 2;
                    double dimScale = 1d + 0.08d * Array.IndexOf(Dims, d);
                    var boss = new BossData { id = f[0], name = f[1], arenaId = arenaId, description = f[3], dimensionBoss = ruler, model = model,
                        scale = ruler ? 3.4f : 2.8f + 0.3f * b, hpMultiplier = Math.Round((b == 0 ? 160d : b == 1 ? 260d : 900d) * dimScale), damageMultiplier = b == 0 ? 2.0 : b == 1 ? 2.6 : 3.5,
                        speed = model == SpeciesId.Skitter ? 3.6f : model == SpeciesId.Colossus ? 2.0f : 2.5f, summonCap = ruler ? 10 : 6, mechanics = f[3] };
                    if (ruler)
                    {
                        boss.firstClearMoneyMultiplier = 2500; boss.firstClearXpMultiplier = 2500; boss.repeatMoneyMultiplier = 250; boss.repeatXpMultiplier = 250;
                        boss.firstClearDrops = 5; boss.repeatDrops = 2; boss.firstClearRarityBonus = 2.0; boss.repeatRarityBonus = 0.8;
                        boss.masteryXpFirst = 5000; boss.masteryXpRepeat = 600; boss.bossHuntingXpFirst = 2000; boss.bossHuntingXpRepeat = 250;
                    }
                    boss.phases.AddRange(BossCatalog.ExpansionPhases(b, model, ordinal, f[0]));
                    if (b >= 1) boss.enrageAtFraction = ruler ? 0.15 : 0.12;           // champions of tier 2 and rulers enrage near the end of the fight
                    var seen = new List<string>(); foreach (BossPhase ph in boss.phases) foreach (BossMove mv in ph.moves) if (!seen.Contains(MoveText(mv))) seen.Add(MoveText(mv));
                    boss.mechanics = f[3] + " Moves: " + string.Join(", ", seen) + "." + (boss.enrageAtFraction > 0d ? " Enrages at " + (int)(boss.enrageAtFraction * 100) + "% health." : "");
                    add(boss);
                }
            }
        }
    }

    public static partial class BossCatalog
    {
        /// <summary>Phase 11 boss identities: one row per new boss, phases separated by '|', moves by ','. Only moves the boss can show are listed, so each fight reads differently.</summary>
        private static Dictionary<string, string> identityStore;
        private static Dictionary<string, string> Identity { get { return identityStore ?? (identityStore = BuildIdentity()); } }
        private static Dictionary<string, string> BuildIdentity()
        {
            return new Dictionary<string, string>
            {
            // Wasteland: junkyard brawlers, falling scrap, forge lines
            { "scrap_marauder", "Charge,Slam,Barrage|Charge,Barrage,Summon,Slam" },
            { "foundry_overseer", "Slam,Cross,Shockwaves|Barrier,Cross,Slam|Cross,Shockwaves,Slam,Meteors" },
            { "scrap_tyrant", "Slam,Barrage,Meteors|Charge,Cross,Summon|Barrier,Meteors,Cross,Charge|Meteors,Cross,Barrage,Charge,Shockwaves" },
            // Forgotten Sands: fast stalkers, obelisk lines, sandstorm spirals
            { "dune_stalker", "Leap,Fan,Charge|Leap,Charge,Summon,Barrage" },
            { "obelisk_warden", "Cross,Shockwaves,Nova|Barrier,Cross,Nova|Cross,Shockwaves,Meteors,Slam" },
            { "sandstorm_sovereign", "Spiral,Fan,Leap|Meteors,Spiral,Summon|Barrier,Spiral,Meteors,Leap|Spiral,Meteors,Leap,Cross,Nova" },
            // Frozen Realm: ice shard fans, slow crushing slams, hail and blizzard spirals
            { "frost_howler", "Fan,Barrage,Summon|Barrage,Fan,Summon,Nova" },
            { "glacier_titan", "Slam,Shockwaves,Cross|Slam,Barrier,Shockwaves|Shockwaves,Cross,Slam,Nova" },
            { "eternal_winter", "Fan,Spiral,Nova|Meteors,Spiral,Summon|Barrier,Meteors,Nova,Spiral|Spiral,Meteors,Nova,Fan,Cross" },
            // Inferno: charging brutes, lava weavers, firestorms
            { "cinder_hulk", "Charge,Slam,Leap|Charge,Leap,Summon,Slam" },
            { "magma_weaver", "Fan,Meteors,Nova|Barrier,Fan,Meteors|Meteors,Nova,Spiral,Fan" },
            { "lord_of_embers", "Slam,Meteors,Charge|Leap,Meteors,Summon|Barrier,Spiral,Meteors,Leap|Meteors,Spiral,Leap,Cross,Charge,Nova" },
            // Cyberworld: precise aimed bursts, grid lines, drone swarms, firewall barriers
            { "rogue_sentinel", "Barrage,Cross,Fan|Barrage,Cross,Summon,Barrage" },
            { "overclocked_swarmlord", "Charge,Summon,Barrage|Charge,Summon,Summon,Barrage|Barrier,Charge,Barrage,Summon" },
            { "core_architect", "Cross,Barrage,Fan|Barrier,Cross,Spiral|Cross,Barrage,Spiral,Meteors|Cross,Barrage,Spiral,Barrier,Meteors" },
            // Void: blinks, shard rings, collapsing space
            { "rift_stalker", "Leap,Fan,Barrage|Leap,Leap,Charge,Summon" },
            { "shard_colossus", "Slam,Nova,Shockwaves|Meteors,Nova,Slam|Meteors,Nova,Shockwaves,Cross" },
            { "voidmaw", "Spiral,Leap,Nova|Meteors,Spiral,Summon|Barrier,Leap,Meteors,Nova|Spiral,Leap,Meteors,Nova,Cross,Barrage" },
            // Celestial Realm: light rings, gilded slams, judgement
            { "radiant_warden", "Nova,Fan,Barrage|Barrier,Nova,Fan|Nova,Spiral,Fan,Meteors" },
            { "gilded_sentinel", "Slam,Cross,Shockwaves|Slam,Barrier,Cross|Shockwaves,Cross,Meteors,Slam" },
            { "apex_of_the_heavens", "Slam,Fan,Nova|Meteors,Cross,Summon|Barrier,Spiral,Meteors,Cross|Leap,Spiral,Meteors,Nova,Cross|Slam,Charge,Fan,Nova,Shockwaves,Meteors,Spiral,Cross,Leap" },
            };
        }

        internal static List<BossPhase> ExpansionPhases(int tier, SpeciesId model, int ordinal, string bossId)
        {
            if (bossId != null && Identity.TryGetValue(bossId, out string spec)) return IdentityPhases(spec, tier, model);
            return ExpansionPhases(tier, model, ordinal);
        }

        private static List<BossPhase> IdentityPhases(string spec, int tier, SpeciesId model)
        {
            string[] phases = spec.Split('|');
            SpeciesId adds = model == SpeciesId.Colossus ? SpeciesId.Brute : model == SpeciesId.Elder ? SpeciesId.Skitter : model;
            var list = new List<BossPhase>();
            for (int i = 0; i < phases.Length; i++)
            {
                string[] names = phases[i].Split(',');
                var moves = new BossMove[names.Length];
                for (int k = 0; k < names.Length; k++) moves[k] = (BossMove)System.Enum.Parse(typeof(BossMove), names[k]);
                double at = i == 0 ? 1.0 : 1.0 - (double)i / phases.Length * 0.85;           // 2 phases: 1, 0.575 .. 5 phases: 1, 0.83, 0.66, 0.49, 0.32
                float interval = Mathf.Max(1.8f, 3.4f - 0.3f * tier - 0.25f * i);
                SpeciesId sp = i == phases.Length - 1 && tier == 2 ? SpeciesId.Elder : adds;
                list.Add(P(at, interval, i > 0, sp, i == 0 ? 0 : 2 + tier + i / 2, moves));
            }
            return list;
        }

        internal static List<BossPhase> ExpansionPhases(int tier, SpeciesId model, int ordinal)
        {
            BossMove[][] signature =
            {
                new[] { BossMove.Slam, BossMove.Charge }, new[] { BossMove.Fan, BossMove.Summon }, new[] { BossMove.Nova, BossMove.Slam },
                new[] { BossMove.Charge, BossMove.Fan }, new[] { BossMove.Shockwaves, BossMove.Nova }, new[] { BossMove.Slam, BossMove.Shockwaves },
            };
            BossMove[] sig = signature[ordinal % signature.Length];
            SpeciesId adds = model == SpeciesId.Colossus ? SpeciesId.Brute : model == SpeciesId.Elder ? SpeciesId.Skitter : model;
            var l = new List<BossPhase>();
            if (tier == 0)
            {
                l.Add(P(1.0, 3.4f, false, adds, 0, sig));
                l.Add(P(0.5, 3.0f, true, adds, 3, sig[0], BossMove.Summon, sig[1]));
            }
            else if (tier == 1)
            {
                l.Add(P(1.0, 3.2f, false, adds, 0, sig));
                l.Add(P(0.66, 2.9f, true, adds, 3, sig[1], BossMove.Nova, BossMove.Summon));
                l.Add(P(0.33, 2.6f, true, adds, 4, sig[0], sig[1], BossMove.Shockwaves));
            }
            else
            {
                l.Add(P(1.0, 3.0f, false, SpeciesId.Swarmer, 0, BossMove.Slam, BossMove.Fan));
                l.Add(P(0.75, 2.8f, true, SpeciesId.Brute, 2, BossMove.Charge, BossMove.Nova, BossMove.Summon));
                l.Add(P(0.5, 2.4f, true, SpeciesId.Elder, 1, BossMove.Fan, BossMove.Nova, BossMove.Shockwaves, BossMove.Summon));
                l.Add(P(0.25, 2.0f, true, SpeciesId.Colossus, 1, BossMove.Slam, BossMove.Charge, BossMove.Fan, BossMove.Nova, BossMove.Shockwaves));
            }
            return l;
        }

        private static void AddExpansionBosses() { WorldExpansion.AddBosses(Add); }
    }
}
