using System;
using System.Collections.Generic;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Industry
{
    /// <summary>All Phase 9 tuning numbers in one place. These are DESIGN VALUES, not measured or play-tested; the balancing simulator reports on them.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustryConfig
    {
        // enhancement
        public const int EnhancementCap = 25;
        public const double EnhancementDamagePerRank = 0.08;       // compounded: damage x 1.08^rank (rank 25 = x6.85)
        public const double EnhancementMoneyBase = 400d, EnhancementMoneyGrowth = 1.42;
        public static readonly double[] RarityCostFactor = { 1d, 2d, 4d, 9d, 20d, 45d, 100d };
        public const double EnhancementScrapRefund = 0.30;          // share of the Metal Scrap spent that salvage returns (never money, fragments, components)
        // salvage
        public static readonly double[] SalvageScrapRarityFactor = { 1d, 1.5d, 2.5d, 4d, 7d, 12d, 20d };
        public const double SalvageBaseScrap = 2d, SalvageScrapPerLevel = 0.15d;
        // caps for cost-reduction stats (they can never make anything free)
        public const double MaxCraftDiscount = 0.40, MaxEnhanceDiscount = 0.40;
        // offline
        public const double DefaultOfflineCapHours = 12d;
        public static readonly double[] OfflineCapTiersHours = { 12d, 24d, 48d, 72d, 168d, 336d };
        public const double MaxMachineEfficiency = 1.5;            // efficiency never creates resources: it is a throughput multiplier, capped here
        // automation
        public const double MagnetBaseRadius = 4d, MagnetRadiusPerRank = 1.5d, MagnetMaxRank = 6;
        public const int ActivityLogSize = 100;
        public const double SaveSanityMax = 1e18;
    }

    public static class EnhancementMath
    {
        public static int ClampRank(int r) { return Mathf.Clamp(r, 0, IndustryConfig.EnhancementCap); }
        public static double DamageMultiplier(int rank) { return rank <= 0 ? 1d : Math.Pow(1d + IndustryConfig.EnhancementDamagePerRank, ClampRank(rank)); }

        /// <summary>Cost of going from rank-1 to rank (rank 1..cap). Costs are explicit data derived from one formula so the UI, tests and simulator agree.</summary>
        public static void CostFor(Rarity rarity, int rank, List<Cost> into, out double money)
        {
            into.Clear(); money = 0d;
            rank = ClampRank(rank); if (rank < 1) return;
            double f = IndustryConfig.RarityCostFactor[Mathf.Clamp((int)rarity, 0, 6)];
            money = Math.Round(IndustryConfig.EnhancementMoneyBase * Math.Pow(IndustryConfig.EnhancementMoneyGrowth, rank - 1) * Math.Sqrt(f));
            into.Add(new Cost("metal_scrap", (long)Math.Ceiling(4d * rank * Math.Sqrt(f))));
            if (rank >= 3) into.Add(new Cost("weapon_components", (long)Math.Ceiling((rank - 1) * 0.8 * Math.Sqrt(f))));
            if (rank >= 11) into.Add(new Cost("advanced_weapon_components", (long)Math.Ceiling((rank - 10) * 0.7)));
            if (rank >= 6) into.Add(new Cost(MaterialCatalog.FragmentFor(rarity), (long)(rank - 4)));
            if (rank >= 16) into.Add(new Cost(BossMaterialForRank(rank), (long)(rank - 14)));
        }

        public static string BossMaterialForRank(int rank)
        {
            if (rank >= 24) return "heart_of_the_wild";
            if (rank >= 22) return "colossus_core";
            if (rank >= 20) return "corrupted_crystal";
            if (rank >= 18) return "ancient_essence";
            return "behemoth_core";
        }

        /// <summary>Smithing level required for a rank (ranks 1..10 need none). Research gates are in IndustryRuntime.EnhancementGate.</summary>
        public static int SmithingLevelFor(int rank) { return rank <= 10 ? 0 : (rank - 10) * 6; }
        public static string ResearchFor(int rank) { return rank <= 10 ? null : rank <= 15 ? "ct_precision_smithing" : rank <= 20 ? "ct_masterwork_tempering" : "ct_legendary_forging"; }
    }

    public static class SalvageMath
    {
        /// <summary>Raw (un-bonused) salvage yield of one weapon. Deterministic: no random failure. Bonuses (skill, research) are applied once on top by the service.</summary>
        public static void BaseYield(WeaponInstance w, List<KeyValuePair<string, double>> into)
        {
            into.Clear();
            int r = (int)w.Rarity;
            double scrap = (IndustryConfig.SalvageBaseScrap + w.ItemLevel * IndustryConfig.SalvageScrapPerLevel) * IndustryConfig.SalvageScrapRarityFactor[r];
            // roll quality: a perfect roll is worth up to +20 % scrap (the weapon was better made)
            scrap *= 1d + 0.2d * (w.DamageRollQuality + w.FireRateRollQuality) * 0.5d;
            into.Add(new KeyValuePair<string, double>("metal_scrap", scrap));
            double frag = 1d + w.ItemLevel / 25d;
            into.Add(new KeyValuePair<string, double>(MaterialCatalog.FragmentFor(w.Rarity), frag));
            if (r >= 2) into.Add(new KeyValuePair<string, double>("monster_essence", r - 1d));
            // enhancement refund: only Metal Scrap, only a limited share, so enhance->salvage can never be a profit loop
            if (w.EnhancementRank > 0) into.Add(new KeyValuePair<string, double>("metal_scrap", EnhancementScrapRecovered(w)));
        }

        /// <summary>The Metal Scrap returned for a weapon's enhancement ranks (before bonuses). Same value BaseYield adds; exposed so the Salvaging page can show it separately.</summary>
        public static double EnhancementScrapRecovered(WeaponInstance w)
        {
            if (w == null || w.EnhancementRank <= 0) return 0d;
            double spent = 0d; var tmp = new List<Cost>();
            for (int k = 1; k <= w.EnhancementRank; k++) { EnhancementMath.CostFor(w.Rarity, k, tmp, out _); for (int i = 0; i < tmp.Count; i++) if (tmp[i].id == "metal_scrap") spent += tmp[i].amount; }
            return spent * IndustryConfig.EnhancementScrapRefund;
        }
    }

    // ------------------------------------------------------------------------------------------------ requirements

    public enum ReqKind { Skill = 0, Research, Blueprint, Arena, Boss, Facility, CharacterLevel }

    public sealed class Req
    {
        public ReqKind kind; public string id; public int level;
        public Req(ReqKind k, string id, int level = 1) { kind = k; this.id = id; this.level = level; }
    }

    // ------------------------------------------------------------------------------------------------ recipes (shared by crafting and manufacturing)

    public enum RecipeKind { Manual = 0, Machine }

    public sealed class RecipeDef
    {
        public string id, name, description, category;
        public RecipeKind kind;
        public string machineType;                    // Machine kind: Smelter, Press, WireMill, Assembler, Refinery, ResearchProcessor
        public Cost[] inputs = new Cost[0];
        public Cost[] outputs = new Cost[0];
        public double money;
        public double seconds;                        // Machine kind: base cycle time. Manual crafting is immediate.
        public List<Req> requirements = new List<Req>();
        public WeaponCategory? weaponCategory;       // weapon crafts
        public Rarity weaponRarity;
        public string blueprintId;                    // optional convenience mirror of a Blueprint requirement
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RecipeCatalog
    {
        private static List<RecipeDef> listStore; private static Dictionary<string, RecipeDef> byIdStore;
        public static IReadOnlyList<RecipeDef> All { get { Ensure(); return listStore; } }
        public static bool TryGet(string id, out RecipeDef r) { Ensure(); r = null; return id != null && byIdStore.TryGetValue(id, out r); }
        public static RecipeDef Get(string id) { TryGet(id, out RecipeDef r); return r; }

        public static List<RecipeDef> Of(RecipeKind kind, string machineType = null)
        {
            Ensure(); var l = new List<RecipeDef>();
            for (int i = 0; i < listStore.Count; i++) if (listStore[i].kind == kind && (machineType == null || listStore[i].machineType == machineType)) l.Add(listStore[i]);
            return l;
        }

        private static Cost C(string id, long n) { return new Cost(id, n); }

        private static void Ensure()
        {
            if (listStore != null && byIdStore != null) return;
            listStore = new List<RecipeDef>(); byIdStore = new Dictionary<string, RecipeDef>();

            // ---- machine recipes (manufacturing chains). Every input is itself a mined, dropped or manufactured material; the chain is acyclic by tier. ----
            M("smelt_iron", "Iron Ingot", "Smelter", 4d, new[] { C("iron_ore", 2), C("coal", 1) }, new[] { C("iron_ingot", 1) });
            M("smelt_copper", "Copper Ingot", "Smelter", 4d, new[] { C("copper_ore", 2), C("coal", 1) }, new[] { C("copper_ingot", 1) });
            M("smelt_steel", "Steel Ingot", "Smelter", 8d, new[] { C("iron_ingot", 2), C("coal", 2) }, new[] { C("steel_ingot", 1) }, new Req(ReqKind.Research, "ie_steel_smelting"));
            M("press_iron_plate", "Iron Plate", "Press", 5d, new[] { C("iron_ingot", 2) }, new[] { C("iron_plate", 1) });
            M("press_steel_plate", "Steel Plate", "Press", 8d, new[] { C("steel_ingot", 2) }, new[] { C("steel_plate", 1) }, new Req(ReqKind.Research, "ie_steel_smelting"));
            M("press_wood", "Processed Wood", "Press", 3d, new[] { C("wood", 2) }, new[] { C("processed_wood", 1) });
            M("draw_wire", "Copper Wire", "WireMill", 4d, new[] { C("copper_ingot", 1) }, new[] { C("copper_wire", 2) });
            M("asm_mechanical", "Mechanical Components", "Assembler", 10d, new[] { C("iron_plate", 2), C("iron_ingot", 1) }, new[] { C("mechanical_components", 2) });
            M("asm_electrical", "Electrical Components", "Assembler", 10d, new[] { C("copper_wire", 2), C("iron_plate", 1) }, new[] { C("electrical_components", 2) });
            M("asm_weapon", "Weapon Components", "Assembler", 15d, new[] { C("steel_plate", 2), C("mechanical_components", 1) }, new[] { C("weapon_components", 1) }, new Req(ReqKind.Research, "ie_steel_smelting"));
            M("asm_circuit", "Circuit Boards", "Assembler", 15d, new[] { C("copper_wire", 4), C("electrical_components", 1) }, new[] { C("circuit_boards", 1) }, new Req(ReqKind.Research, "ie_circuit_assembly"));
            M("asm_machine_parts", "Machine Parts", "Assembler", 20d, new[] { C("steel_plate", 2), C("mechanical_components", 2) }, new[] { C("machine_parts", 1) }, new Req(ReqKind.Research, "ie_steel_smelting"));
            M("asm_precision", "Precision Components", "Assembler", 30d, new[] { C("steel_plate", 2), C("electrical_components", 2), C("refined_essence", 1) }, new[] { C("precision_components", 1) }, new Req(ReqKind.Research, "ie_precision_machining"));
            M("asm_robot", "Robot Components", "Assembler", 30d, new[] { C("circuit_boards", 1), C("machine_parts", 1), C("electrical_components", 1) }, new[] { C("robot_components", 1) }, new Req(ReqKind.Research, "rb_robot_assembly"));
            M("asm_adv_weapon", "Advanced Weapon Components", "Assembler", 40d, new[] { C("weapon_components", 2), C("refined_crystal", 1), C("precision_components", 1) }, new[] { C("advanced_weapon_components", 1) }, new Req(ReqKind.Research, "ct_advanced_weapon_assembly"));
            M("ref_essence", "Refined Essence", "Refinery", 10d, new[] { C("monster_essence", 3), C("coal", 1) }, new[] { C("refined_essence", 1) }, new Req(ReqKind.Research, "ie_essence_refining"));
            M("ref_crystal", "Refined Crystal", "Refinery", 15d, new[] { C("arcane_crystal", 3), C("coal", 1) }, new[] { C("refined_crystal", 1) }, new Req(ReqKind.Research, "ie_crystal_refining"));
            // Phase 11: per-dimension refining (no research gate: the raw materials only exist once you have reached the dimension)
            foreach (string[] dm in InfinityForge.World.WorldExpansion.DimMaterials)
                M("ref_" + dm[5], "Refined " + dm[6], "Refinery", 20d, new[] { C(dm[1], 3), C(dm[3], 1), C("coal", 1) }, new[] { C(dm[5], 1) });
            M("proc_research_basic", "Research Data", "ResearchProcessor", 12d, new[] { C("electrical_components", 1), C("copper_wire", 1) }, new[] { C("research_data", 2) });
            M("proc_research_adv", "Research Data (advanced)", "ResearchProcessor", 20d, new[] { C("circuit_boards", 1), C("refined_essence", 1) }, new[] { C("research_data", 8) }, new Req(ReqKind.Research, "at_advanced_data_processing"));

            // ---- fragment conversion (manual crafting): lower fragments up. Never down, so there is no conversion loop. ----
            for (int i = 0; i < 6; i++)
            {
                string from = MaterialCatalog.FragmentIds[i], to = MaterialCatalog.FragmentIds[i + 1];
                var r = new RecipeDef { id = "convert_" + to, name = MaterialCatalog.NameOf(to) + " (convert)", category = "Fragments", kind = RecipeKind.Manual,
                    description = "Combine lower fragments into one of the next rarity.", inputs = new[] { C(from, 5) }, outputs = new[] { C(to, 1) }, money = Math.Round(50d * Math.Pow(3.5, i)) };
                r.requirements.Add(new Req(ReqKind.Blueprint, "bp_fragment_conversion"));
                if (i >= 3) r.requirements.Add(new Req(ReqKind.Skill, "crafting", 10 * (i - 2)));
                Add(r);
            }

            // ---- Phase 11 dimension forging: refined dimension materials become fragments of a high rarity (one direction only, so it cannot be looped) ----
            foreach (string[] dm in InfinityForge.World.WorldExpansion.DimMaterials)
            {
                int fr = int.Parse(dm[7]);
                var fg = new RecipeDef { id = "forge_" + dm[5], name = dm[6] + " (forge fragments)", category = "Fragments", kind = RecipeKind.Manual,
                    description = "Forge " + dm[6] + " into " + MaterialCatalog.NameOf(MaterialCatalog.FragmentIds[fr]) + "s.", inputs = new[] { C(dm[5], 4) }, outputs = new[] { C(MaterialCatalog.FragmentIds[fr], 3) }, money = Math.Round(50d * Math.Pow(3.5, fr)) };
                fg.requirements.Add(new Req(ReqKind.Blueprint, "bp_fragment_conversion"));
                Add(fg);
            }

            // ---- Phase 11 trophies: exclusive boss materials can be broken down into fragments of a high rarity (one direction only) ----
            foreach (InfinityForge.World.WorldExpansion.Trophy t in InfinityForge.World.WorldExpansion.Trophies())
            {
                int tr = Math.Min(5, 2 + (t.tier - 9) / 8);   // Rare .. Legendary: trophies are a boost, never a shortcut to Mythic/Divine
                var tf = new RecipeDef { id = "trophy_break_" + t.materialId, name = t.name + " (break down)", category = "Fragments", kind = RecipeKind.Manual,
                    description = "Break a boss trophy down into fragments.", inputs = new[] { C(t.materialId, 1) }, outputs = new[] { C(MaterialCatalog.FragmentIds[tr], 6) }, money = 0d };
                Add(tf);
            }

            // ---- weapon crafting: Pistol / SMG / Assault Rifle x 7 rarities. Deterministic requirements; the damage and fire rate rolls are still random. ----
            WeaponCategory[] cats = { WeaponCategory.Pistol, WeaponCategory.Smg, WeaponCategory.AssaultRifle };
            string[] catName = { "Pistol", "SMG", "Assault Rifle" }, catBp = { "bp_pistol", "bp_smg", "bp_assault_rifle" };
            for (int c = 0; c < 3; c++)
                for (int ri = 0; ri < 7; ri++)
                {
                    Rarity rar = (Rarity)ri; var ins = new List<Cost>();
                    ins.Add(C("metal_scrap", (long)(10 * Math.Pow(1.9, ri) * (1 + c * 0.5))));
                    ins.Add(C("iron_plate", 2 + ri * 2 + c * 2));
                    if (ri >= 1) ins.Add(C(MaterialCatalog.FragmentFor(rar), 6 + 5 * ri));
                    if (ri >= 2) ins.Add(C("weapon_components", 1 + 2 * (ri - 1)));
                    if (ri >= 4) ins.Add(C("advanced_weapon_components", ri - 3));
                    if (ri >= 4) ins.Add(C(ri == 4 ? "ancient_essence" : ri == 5 ? "colossus_core" : "heart_of_the_wild", ri == 4 ? 4 : ri == 5 ? 4 : 3));
                    var r = new RecipeDef { id = "craft_" + catBp[c].Substring(3) + "_" + rar.ToString().ToLowerInvariant(), name = rar + " " + catName[c], category = catName[c], kind = RecipeKind.Manual,
                        description = "Craft a " + rar + " " + catName[c] + ". The item level is chosen when crafting (up to your progression limit); damage and fire rate are rolled.",
                        inputs = ins.ToArray(), outputs = new Cost[0], money = Math.Round(150d * Math.Pow(4.2, ri) * (1 + c * 0.6)), weaponCategory = cats[c], weaponRarity = rar, blueprintId = catBp[c] };
                    r.requirements.Add(new Req(ReqKind.Blueprint, catBp[c]));
                    if (ri >= 2) r.requirements.Add(new Req(ReqKind.Blueprint, "bp_rarity_" + (ri == 2 ? "rare" : ri == 3 ? "epic" : ri == 4 ? "legendary" : ri == 5 ? "mythic" : "divine")));
                    if (ri >= 1) r.requirements.Add(new Req(ReqKind.Skill, "crafting", 8 * ri));
                    Add(r);
                }
        }

        private static void M(string id, string name, string machine, double seconds, Cost[] ins, Cost[] outs, Req req = null)
        {
            var r = new RecipeDef { id = id, name = name, kind = RecipeKind.Machine, machineType = machine, seconds = seconds, inputs = ins, outputs = outs, category = machine,
                description = "Produces " + name + " in a " + machine + "." };
            if (req != null) r.requirements.Add(req);
            Add(r);
        }
        private static void Add(RecipeDef r) { listStore.Add(r); byIdStore[r.id] = r; }
    }

    // ------------------------------------------------------------------------------------------------ blueprints

    public sealed class BlueprintDef
    {
        public string id, name, description, source;
        public string bossId;                  // unlocked by the FIRST CLEAR of this boss (null = none)
        public string researchId;              // or by this research
        public bool startsUnlocked;
        public List<string> recipeIds = new List<string>();
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BlueprintCatalog
    {
        private static List<BlueprintDef> listStore; private static Dictionary<string, BlueprintDef> byIdStore;
        public static IReadOnlyList<BlueprintDef> All { get { Ensure(); return listStore; } }
        public static bool TryGet(string id, out BlueprintDef b) { Ensure(); b = null; return id != null && byIdStore.TryGetValue(id, out b); }

        private static void Ensure()
        {
            if (listStore != null && byIdStore != null) return;
            listStore = new List<BlueprintDef>(); byIdStore = new Dictionary<string, BlueprintDef>();
            B("bp_pistol", "Pistol Schematic", "Craft pistols.", "Known from the start.", true, null, null);
            B("bp_fragment_conversion", "Fragment Conversion", "Combine lower fragments into higher ones.", "Known from the start.", true, null, null);
            B("bp_smg", "SMG Schematic", "Craft submachine guns.", "First clear: Swarmer King.", false, "swarmer_king", null);
            B("bp_rarity_rare", "Rare Tempering", "Craft Rare equipment.", "First clear: Broodmother.", false, "broodmother", null);
            B("bp_assault_rifle", "Assault Rifle Schematic", "Craft assault rifles.", "First clear: Ruin Sentinel.", false, "ruin_sentinel", null);
            B("bp_rarity_epic", "Epic Tempering", "Craft Epic equipment.", "First clear: Wildwood Behemoth.", false, "wildwood_behemoth", null);
            B("bp_rarity_legendary", "Legendary Tempering", "Craft Legendary equipment.", "First clear: Ancient Elder.", false, "ancient_elder", null);
            B("bp_rarity_mythic", "Mythic Tempering", "Craft Mythic equipment.", "First clear: Grand Colossus.", false, "grand_colossus", null);
            B("bp_rarity_divine", "Divine Tempering", "Craft Divine equipment.", "First clear: Heart of the Wild.", false, "heart_of_the_wild", null);
            // Uncommon needs no blueprint (the recipe list above only demands a crafting level for it).
        }

        private static void B(string id, string name, string desc, string source, bool start, string boss, string research)
        {
            var b = new BlueprintDef { id = id, name = name, description = desc, source = source, startsUnlocked = start, bossId = boss, researchId = research };
            foreach (RecipeDef r in RecipeCatalog.All) foreach (Req q in r.requirements) if (q.kind == ReqKind.Blueprint && q.id == id) { b.recipeIds.Add(r.id); break; }
            listStore.Add(b); byIdStore[id] = b;
        }
    }

    // ------------------------------------------------------------------------------------------------ material drops

    public sealed class DropRule
    {
        public string materialId;
        public int minArena, maxArena = 99;            // arena index range (0 = Greenfields .. 7)
        public double normal, elite, rare, miniboss;   // chance per kill by classification (boss drops are separate and guaranteed)
        public double minQty = 1, maxQty = 1;
        public double qtyPerArena;                     // quantity grows by this fraction per arena index (fixed table, not player strength)
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DropTables
    {
        private static List<DropRule> store;
        public static IReadOnlyList<DropRule> Rules { get { if (store == null) Build(); return store; } }

        private static void R(string id, int minA, int maxA, double n, double e, double r, double m, double q0, double q1, double grow = 0.25)
            => store.Add(new DropRule { materialId = id, minArena = minA, maxArena = maxA, normal = n, elite = e, rare = r, miniboss = m, minQty = q0, maxQty = q1, qtyPerArena = grow });

        private static void Build()
        {
            store = new List<DropRule>();
            R("metal_scrap", 0, 99, 0.16, 0.50, 0.80, 1.00, 1, 2);
            R("wood", 0, 3, 0.08, 0.15, 0.20, 0.30, 1, 2);
            R("iron_ore", 0, 4, 0.07, 0.20, 0.30, 0.50, 1, 2);
            R("copper_ore", 1, 5, 0.05, 0.15, 0.25, 0.40, 1, 2);
            R("coal", 0, 4, 0.05, 0.12, 0.20, 0.30, 1, 2);
            R("monster_essence", 1, 99, 0.06, 0.35, 0.60, 1.00, 1, 2);
            R("arcane_crystal", 2, 99, 0.00, 0.25, 0.50, 1.00, 1, 1);
            R("arcane_crystal", 4, 99, 0.02, 0.25, 0.50, 1.00, 1, 2);
            // Phase 11: per-dimension resources. Arena index ranges come from the world catalog (a dimension's arenas plus the next nine, so they stay useful one step later).
            foreach (string[] m in InfinityForge.World.WorldExpansion.DimMaterials)
            {
                var arenas = InfinityForge.World.WorldCatalog.ArenasOf(m[0]);
                if (arenas.Count == 0) continue;
                int first = arenas[0].index, last = arenas[arenas.Count - 1].index + 9;
                R(m[1], first, last, 0.06, 0.22, 0.35, 0.60, 1, 2, 0.05);
                R(m[3], first + 1, last, 0.02, 0.15, 0.30, 0.60, 1, 1, 0.05);
            }
        }

        public static double Chance(DropRule r, InfinityForge.World.Classification c)
        {
            switch (c)
            {
                case InfinityForge.World.Classification.Normal: return r.normal;
                case InfinityForge.World.Classification.Elite: return r.elite;
                case InfinityForge.World.Classification.Rare: return r.rare;
                case InfinityForge.World.Classification.Miniboss: return r.miniboss;
                default: return 0d;
            }
        }

        /// <summary>The guaranteed boss material of a boss: material id, quantity for the first clear and for a repeat.</summary>
        public static bool BossDrop(string bossId, out string material, out double first, out double repeat)
        {
            first = 5d; repeat = 2d;
            switch (bossId)
            {
                case "swarmer_king": material = "swarmer_core"; return true;
                case "broodmother": material = "broodmother_essence"; return true;
                case "ruin_sentinel": material = "sentinel_fragment"; return true;
                case "wildwood_behemoth": material = "behemoth_core"; return true;
                case "ancient_elder": material = "ancient_essence"; return true;
                case "corrupted_guardian": material = "corrupted_crystal"; return true;
                case "grand_colossus": material = "colossus_core"; return true;
                case "heart_of_the_wild": material = "heart_of_the_wild"; first = 3d; repeat = 1d; return true;
                default:
                    if (InfinityForge.World.WorldExpansion.TryTrophy(bossId, out InfinityForge.World.WorldExpansion.Trophy t))
                    {
                        material = t.materialId;
                        bool ruler = InfinityForge.World.BossCatalog.TryGet(bossId, out InfinityForge.World.BossData bd) && bd.dimensionBoss;
                        if (ruler) { first = 3d; repeat = 1d; }
                        return true;
                    }
                    material = null; return false;
            }
        }
    }
}
