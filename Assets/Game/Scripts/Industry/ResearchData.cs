using System;
using System.Collections.Generic;
using InfinityForge.Progression;

namespace InfinityForge.Industry
{
    public enum ResearchBranch { CombatTechnology = 0, IndustrialEngineering, Robotics, EconomicDevelopment, AutomationTechnology, DimensionalScience }

    public sealed class ResearchEffect
    {
        public bool isStat; public StatId stat; public BonusKind kind; public double perRank; public string text;
    }

    public sealed class ResearchPrereq { public string id; public int rank; }

    /// <summary>One research technology as data. The tree is scalable: positions are computed from prerequisites, so adding nodes needs no layout work.</summary>
    public sealed class ResearchNode
    {
        public string id, name, description, icon = "research";
        public ResearchBranch branch;
        public int tier = 1, maxRank = 1;
        public List<ResearchPrereq> prereqs = new List<ResearchPrereq>();
        public List<ResearchEffect> effects = new List<ResearchEffect>();
        public List<Cost> extraMaterials = new List<Cost>();      // rank-1 amounts of special materials (grow with rank)
        public List<Req> requirements = new List<Req>();          // skill / arena / boss gates beyond prerequisites
        public double moneyScale = 1d, dataScale = 1d, timeScale = 1d;
        public bool available = true; public string unavailableText;
        public int column, row;                                    // computed UI position
        public int BranchInvestmentRequired;                      // ranks already invested in the branch

        public string EffectText(int rank)
        {
            if (effects.Count == 0) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < effects.Count; i++)
            {
                ResearchEffect e = effects[i];
                if (i > 0) sb.Append(", ");
                if (e.isStat) sb.Append(StatInfo.Name(e.stat)).Append(' ').Append(Fmt(e.stat, e.kind, e.perRank * rank));
                else sb.Append(e.text);
            }
            return sb.ToString();
        }

        public static string Fmt(StatId s, BonusKind k, double v)
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            bool pct = k == BonusKind.Additive || StatInfo.DisplayOf(s) == StatInfo.Display.Percent;
            return pct ? "+" + (v * 100d).ToString("0.##", c) + "%" : "+" + v.ToString("0.##", c);
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ResearchCatalog
    {
        public const double CostGrowth = 1.55, TimeGrowth = 1.35;
        private static List<ResearchNode> store; private static Dictionary<string, ResearchNode> byId;
        public static IReadOnlyList<ResearchNode> All { get { Ensure(); return store; } }
        public static ResearchNode Get(string id) { Ensure(); if (id == null) return null; byId.TryGetValue(id, out ResearchNode n); return n; }
        public static List<ResearchNode> Of(ResearchBranch b) { Ensure(); var l = new List<ResearchNode>(); for (int i = 0; i < store.Count; i++) if (store[i].branch == b) l.Add(store[i]); return l; }
        public static string BranchName(ResearchBranch b)
        {
            switch (b) { case ResearchBranch.CombatTechnology: return "Combat Technology"; case ResearchBranch.IndustrialEngineering: return "Industrial Engineering"; case ResearchBranch.Robotics: return "Robotics";
                case ResearchBranch.EconomicDevelopment: return "Economic Development"; case ResearchBranch.AutomationTechnology: return "Automation Technology"; default: return "Dimensional Science"; }
        }

        /// <summary>Cost of researching <paramref name="rank"/> (1-based) of a node. Money and Research Data are derived from the node tier and a growth curve; special materials come from the node.</summary>
        public static void CostFor(ResearchNode n, int rank, List<Cost> into, out double money)
        {
            into.Clear();
            double g = Math.Pow(CostGrowth, Math.Max(0, rank - 1));
            money = Math.Round(1500d * Math.Pow(4.2d, n.tier - 1) * n.moneyScale * g);
            into.Add(new Cost("research_data", Math.Max(1L, (long)Math.Round(12d * Math.Pow(2.3d, n.tier - 1) * n.dataScale * g))));
            for (int i = 0; i < n.extraMaterials.Count; i++) into.Add(new Cost(n.extraMaterials[i].id, Math.Max(1L, (long)Math.Round(n.extraMaterials[i].amount * Math.Pow(1.4d, rank - 1)))));
        }

        public static double DurationFor(ResearchNode n, int rank) { return Math.Round(45d * Math.Pow(2.4d, n.tier - 1) * n.timeScale * Math.Pow(TimeGrowth, Math.Max(0, rank - 1))); }

        private static void Ensure()
        {
            if (store != null && byId != null) return;
            store = new List<ResearchNode>(); byId = new Dictionary<string, ResearchNode>();
            Build();
            // computed positions: column = longest prerequisite chain, row = order inside that column
            var depth = new Dictionary<string, int>();
            foreach (ResearchNode n in store) Depth(n, depth);
            foreach (ResearchBranch b in Enum.GetValues(typeof(ResearchBranch)))
            {
                var rows = new Dictionary<int, int>();
                foreach (ResearchNode n in store) if (n.branch == b) { n.column = depth[n.id]; rows.TryGetValue(n.column, out int r); n.row = r; rows[n.column] = r + 1; }
            }
        }
        private static int Depth(ResearchNode n, Dictionary<string, int> d)
        {
            if (d.TryGetValue(n.id, out int v)) return v;
            int best = 0;
            for (int i = 0; i < n.prereqs.Count; i++) { ResearchNode p = byId.ContainsKey(n.prereqs[i].id) ? byId[n.prereqs[i].id] : null; if (p != null) best = Math.Max(best, Depth(p, d) + 1); }
            d[n.id] = best; return best;
        }

        // N(id, name, branch, tier, maxRank, "prereq:rank prereq:rank", description)
        private static ResearchNode N(string id, string name, ResearchBranch b, int tier, int max, string prereqs, string desc)
        {
            var n = new ResearchNode { id = id, name = name, branch = b, tier = tier, maxRank = max, description = desc };
            if (!string.IsNullOrEmpty(prereqs))
                foreach (string p in prereqs.Split(' ')) { string[] a = p.Split(':'); n.prereqs.Add(new ResearchPrereq { id = a[0], rank = a.Length > 1 ? int.Parse(a[1]) : 1 }); }
            store.Add(n); byId[id] = n; return n;
        }
        private static ResearchNode S(this ResearchNode n, StatId s, BonusKind k, double perRank) { n.effects.Add(new ResearchEffect { isStat = true, stat = s, kind = k, perRank = perRank }); return n; }
        private static ResearchNode F(this ResearchNode n, string text) { n.effects.Add(new ResearchEffect { text = text }); return n; }
        private static ResearchNode Mat(this ResearchNode n, string id, long amount) { n.extraMaterials.Add(new Cost(id, amount)); return n; }
        private static ResearchNode Scale(this ResearchNode n, double money, double data, double time) { n.moneyScale = money; n.dataScale = data; n.timeScale = time; return n; }
        private static ResearchNode Soon(this ResearchNode n, string why) { n.available = false; n.unavailableText = why; return n; }
        private static ResearchNode Need(this ResearchNode n, Req r) { n.requirements.Add(r); return n; }

        private static void Build()
        {
            const BonusKind A = BonusKind.Additive, F_ = BonusKind.Flat;
            var CT = ResearchBranch.CombatTechnology; var IE = ResearchBranch.IndustrialEngineering; var RB = ResearchBranch.Robotics; var EC = ResearchBranch.EconomicDevelopment; var AT = ResearchBranch.AutomationTechnology; var DS = ResearchBranch.DimensionalScience;

            // ---------------- Combat Technology (10)
            N("ct_ballistics", "Ballistics", CT, 1, 10, "", "Better ammunition handling.").S(StatId.WeaponDamage, A, 0.02);
            N("ct_rapid_cycling", "Rapid Cycling", CT, 1, 10, "ct_ballistics:1", "Faster action cycling.").S(StatId.AttackSpeed, A, 0.015);
            N("ct_targeting_optics", "Targeting Optics", CT, 2, 10, "ct_ballistics:2", "Sights tuned for vital spots.").S(StatId.CritChance, F_, 0.005);
            N("ct_critical_tuning", "Critical Tuning", CT, 3, 10, "ct_targeting_optics:3", "Rounds that hit harder when they hit true.").S(StatId.CritDamage, F_, 0.04);
            N("ct_reinforced_plating", "Reinforced Plating", CT, 2, 10, "ct_ballistics:1", "Layered plating for the character.").S(StatId.MaxHealth, A, 0.02);
            N("ct_precision_smithing", "Precision Smithing", CT, 3, 1, "ct_ballistics:3", "Allows enhancing equipment to ranks 11-15.").F("Enhancement ranks 11-15").Mat("behemoth_core", 4);
            N("ct_masterwork_tempering", "Masterwork Tempering", CT, 5, 1, "ct_precision_smithing:1", "Allows enhancing equipment to ranks 16-20.").F("Enhancement ranks 16-20").Mat("ancient_essence", 4);
            N("ct_legendary_forging", "Legendary Forging", CT, 7, 1, "ct_masterwork_tempering:1", "Allows enhancing equipment to ranks 21-25.").F("Enhancement ranks 21-25").Mat("colossus_core", 4);
            N("ct_enhancement_economy", "Enhancement Economy", CT, 4, 10, "ct_precision_smithing:1", "Cheaper enhancement.").S(StatId.EnhancementEfficiency, F_, 0.02);
            N("ct_advanced_weapon_assembly", "Advanced Weapon Assembly", CT, 4, 1, "ct_precision_smithing:1", "Unlocks the Advanced Weapon Components recipe.").F("Recipe: Advanced Weapon Components").Mat("sentinel_fragment", 3);

            // ---------------- Industrial Engineering (11)
            N("ie_basic_logistics", "Basic Logistics", IE, 1, 10, "", "Better hauling from every operation.").S(StatId.MiningProduction, A, 0.03);
            N("ie_improved_drills", "Improved Drills", IE, 2, 1, "ie_basic_logistics:1", "Unlocks Pneumatic drills.").F("Pneumatic drills");
            N("ie_deep_mining", "Deep Mining", IE, 4, 1, "ie_improved_drills:1", "Unlocks Hydraulic drills and the Crystal Cave deposit.").F("Hydraulic drills, Crystal Cave").Mat("sentinel_fragment", 3);
            N("ie_arcane_drilling", "Arcane Drilling", IE, 6, 1, "ie_deep_mining:1", "Unlocks Arcane drills.").F("Arcane drills").Mat("corrupted_crystal", 3);
            N("ie_steel_smelting", "Steel Smelting", IE, 2, 1, "ie_basic_logistics:2", "Unlocks steel recipes.").F("Recipes: Steel Ingot, Steel Plate, Weapon Components, Machine Parts").Mat("swarmer_core", 3);
            N("ie_circuit_assembly", "Circuit Assembly", IE, 3, 1, "ie_steel_smelting:1", "Unlocks Circuit Boards.").F("Recipe: Circuit Boards");
            N("ie_essence_refining", "Essence Refining", IE, 3, 1, "ie_steel_smelting:1", "Unlocks the Refinery essence recipe.").F("Recipe: Refined Essence").Mat("broodmother_essence", 3);
            N("ie_crystal_refining", "Crystal Refining", IE, 5, 1, "ie_essence_refining:1 ie_deep_mining:1", "Unlocks crystal refining.").F("Recipe: Refined Crystal");
            N("ie_precision_machining", "Precision Machining", IE, 5, 1, "ie_circuit_assembly:1 ie_crystal_refining:1", "Unlocks Precision Components.").F("Recipe: Precision Components");
            N("ie_manufacturing_flow", "Manufacturing Flow", IE, 3, 10, "ie_steel_smelting:1", "Smoother machine feeding.").S(StatId.ManufacturingSpeed, A, 0.04);
            N("ie_material_handling", "Material Handling", IE, 2, 10, "ie_basic_logistics:1", "Pick up more from every fallen enemy.").S(StatId.MaterialCollection, A, 0.03);

            // ---------------- Robotics (10)
            N("rb_servo_calibration", "Servo Calibration", RB, 1, 10, "", "Faster robot servos.").S(StatId.RobotFireRate, A, 0.02);
            N("rb_targeting_firmware", "Targeting Firmware", RB, 2, 10, "rb_servo_calibration:1", "Sharper robot aim.").S(StatId.RobotAccuracy, BonusKind.Points, 0.5);
            N("rb_robot_assembly", "Robot Assembly", RB, 4, 1, "rb_servo_calibration:2", "Unlocks Robot Components.").F("Recipe: Robot Components");
            N("rb_efficient_actuators", "Efficient Actuators", RB, 3, 10, "rb_robot_assembly:1", "Less waste in facility machinery.").S(StatId.AutomationProduction, A, 0.02);
            N("rb_magnet_coils", "Magnet Coils", RB, 3, 5, "rb_servo_calibration:1", "Stronger loot magnet coils.").F("+1.5 m loot magnet radius per rank");
            N("rb_gyro_stabilizers", "Gyro Stabilizers", RB, 4, 5, "rb_targeting_firmware:3", "Steadier robot aim.").S(StatId.RobotAccuracy, BonusKind.Points, 0.4);
            N("rb_robot_swarm", "Robot Swarm Tactics", RB, 5, 5, "rb_efficient_actuators:3", "Coordinated robots.").S(StatId.RobotFireRate, A, 0.03);
            N("rb_overclocked_servos", "Overclocked Servos", RB, 6, 5, "rb_robot_swarm:3", "Pushing servos past spec.").S(StatId.RobotFireRate, A, 0.03);
            N("rb_mass_fabrication", "Mass Fabrication", RB, 5, 5, "rb_robot_assembly:1", "Machine lines tuned for robot parts.").S(StatId.ManufacturingSpeed, A, 0.02);
            N("rb_drone_overwatch", "Drone Overwatch", RB, 7, 5, "rb_robot_swarm:2", "Aerial spotters help the range.").S(StatId.TargetRewards, F_, 0.03);

            // ---------------- Economic Development (10)
            N("ec_market_analysis", "Market Analysis", EC, 1, 10, "", "Know what buyers want.").S(StatId.SellValue, A, 0.02);
            N("ec_bounty_network", "Bounty Network", EC, 1, 10, "ec_market_analysis:1", "Better paid kills.").S(StatId.CombatMoney, A, 0.02);
            N("ec_target_contracts", "Target Contracts", EC, 2, 10, "ec_market_analysis:2", "Better paid range targets.").S(StatId.TargetRewards, F_, 0.03);
            N("ec_scholarship", "Scholarship Fund", EC, 2, 10, "ec_market_analysis:1", "Faster learning.").S(StatId.SkillXp, A, 0.02);
            N("ec_bulk_procurement", "Bulk Procurement", EC, 3, 5, "ec_bounty_network:2", "Cheaper training.").S(StatId.TrainingDiscount, F_, 0.01);
            N("ec_craft_guild", "Crafting Guild", EC, 3, 10, "ec_market_analysis:3", "Cheaper crafting.").S(StatId.CraftingEfficiency, F_, 0.02);
            N("ec_salvage_trade", "Salvage Trade", EC, 2, 10, "ec_market_analysis:1", "Better scrap prices.").S(StatId.SalvageYield, A, 0.03);
            N("ec_rarity_scouting", "Rarity Scouting", EC, 4, 5, "ec_bounty_network:3", "Scouts find better equipment.").S(StatId.RarityWeighting, F_, 0.01);
            N("ec_efficient_contracts", "Efficient Contracts", EC, 4, 5, "ec_bounty_network:5", "Renegotiated kill bounties.").S(StatId.CombatMoney, A, 0.03);
            N("ec_diplomatic_trade", "Diplomatic Trade", EC, 5, 5, "ec_market_analysis:10", "Preferred trading partners.").S(StatId.SellValue, A, 0.03);

            // ---------------- Automation Technology (11)
            N("at_control_systems", "Control Systems", AT, 1, 10, "", "Better facility control.").S(StatId.AutomationProduction, A, 0.02);
            N("at_research_stations", "Research Stations", AT, 3, 3, "at_control_systems:1", "Each rank adds one simultaneous research station.").F("+1 research station per rank").Scale(2d, 2d, 1d);
            N("at_research_speed", "Research Methodology", AT, 2, 10, "at_control_systems:1", "Faster research.").S(StatId.ResearchSpeed, A, 0.04);
            N("at_remote_ops_1", "Remote Operations I", AT, 2, 1, "at_control_systems:1", "Facilities keep working while you are away for up to 24 hours.").F("Offline cap 24 h");
            N("at_remote_ops_2", "Remote Operations II", AT, 3, 1, "at_remote_ops_1:1", "Offline cap 48 hours.").F("Offline cap 48 h");
            N("at_remote_ops_3", "Remote Operations III", AT, 4, 1, "at_remote_ops_2:1", "Offline cap 72 hours.").F("Offline cap 72 h");
            N("at_remote_ops_4", "Remote Operations IV", AT, 6, 1, "at_remote_ops_3:1", "Offline cap 7 days.").F("Offline cap 7 days");
            N("at_remote_ops_5", "Remote Operations V", AT, 7, 1, "at_remote_ops_4:1", "Offline cap 14 days.").F("Offline cap 14 days");
            N("at_advanced_data_processing", "Advanced Data Processing", AT, 4, 1, "at_research_speed:2", "Unlocks the advanced Research Data recipe.").F("Recipe: Research Data (advanced)");
            N("at_filter_logic", "Filter Logic", AT, 4, 1, "at_control_systems:3", "Unlocks roll quality and item level filters for automation rules.").F("Advanced automation filters");
            N("at_expanded_floorplan", "Expanded Floorplan", AT, 4, 4, "at_control_systems:2", "Each rank allows two more machines.").F("+2 machine capacity per rank");

            // ---------------- Dimensional Science (8 functional + 3 not yet available)
            N("ds_field_survey", "Field Survey", DS, 1, 10, "", "Better knowledge of where equipment falls.").S(StatId.EquipmentDropChance, A, 0.02);
            N("ds_resource_survey", "Resource Survey", DS, 2, 10, "ds_field_survey:1", "Better knowledge of where materials fall.").S(StatId.MaterialCollection, A, 0.03);
            N("ds_arcane_theory", "Arcane Theory", DS, 4, 5, "ds_resource_survey:2", "Understanding crystals improves mining.").S(StatId.MiningProduction, A, 0.02).Mat("arcane_crystal", 20);
            N("ds_environmental_hardening", "Environmental Hardening", DS, 3, 10, "ds_field_survey:2", "Gear adapted to harsh environments.").S(StatId.Defense, A, 0.02);
            N("ds_salvage_resonance", "Salvage Resonance", DS, 3, 5, "ds_resource_survey:1", "Resonant disassembly recovers more.").S(StatId.SalvageYield, A, 0.02);
            N("ds_drop_calibration", "Drop Calibration", DS, 4, 5, "ds_field_survey:3", "Calibrated loot detectors.").S(StatId.RarityWeighting, F_, 0.01);
            N("ds_regenerative_fields", "Regenerative Fields", DS, 4, 5, "ds_environmental_hardening:2", "Faster recovery.").S(StatId.HealthRegen, A, 0.04);
            N("ds_crit_resonance", "Critical Resonance", DS, 5, 5, "ds_environmental_hardening:3", "Resonant rounds.").S(StatId.CritDamage, F_, 0.04);
            N("ds_wasteland_survey", "Wasteland Survey", DS, 8, 1, "ds_arcane_theory:1", "Survey the next dimension.").Soon("Needs the Wasteland dimension (not playable yet).");
            N("ds_portal_theory", "Portal Theory", DS, 8, 1, "ds_wasteland_survey:1", "Stabilise travel between dimensions.").Soon("Needs the Wasteland dimension (not playable yet).");
            N("ds_pocket_dimension", "Pocket Dimension", DS, 8, 1, "ds_portal_theory:1", "Store materials outside normal space.").Soon("Needs more dimensions (not playable yet).");
        }
    }

    /// <summary>Feeds completed research into the Phase 7 stat engine exactly once (source = Research).</summary>
    public sealed class ResearchProvider : IBonusProvider
    {
        public void Collect(List<StatBonus> into)
        {
            ResearchState rs = IndustryRuntime.Research;
            foreach (var kv in rs.ranks)
            {
                ResearchNode n = ResearchCatalog.Get(kv.Key);
                if (n == null || kv.Value <= 0) continue;
                for (int i = 0; i < n.effects.Count; i++)
                {
                    ResearchEffect e = n.effects[i];
                    if (!e.isStat) continue;
                    into.Add(new StatBonus(e.stat, e.kind, e.perRank * Math.Min(kv.Value, n.maxRank), BonusSource.Research, n.name));
                }
            }
        }
    }
}
