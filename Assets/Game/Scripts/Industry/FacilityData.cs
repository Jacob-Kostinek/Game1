using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Industry
{
    /// <summary>A purchasable level-based upgrade (mining and manufacturing). Cost of rank r (1-based) = baseMoney * growth^(r-1) plus materials scaled the same way.</summary>
    public sealed class FacilityUpgradeDef
    {
        public string id, name, description, facility;
        public int maxRank; public double perRank;      // effect per rank (fraction)
        public double baseMoney, growth; public Cost[] baseMaterials = new Cost[0];
        public Req[] requirements = new Req[0];

        public void CostOf(int rank, List<Cost> into, out double money)
        {
            into.Clear(); double g = Math.Pow(growth, Math.Max(0, rank - 1));
            money = Math.Round(baseMoney * g);
            for (int i = 0; i < baseMaterials.Length; i++) into.Add(new Cost(baseMaterials[i].id, Math.Max(1L, (long)Math.Round(baseMaterials[i].amount * Math.Pow(1.25, rank - 1)))));
        }

        /// <summary>True cumulative cost of buying <paramref name="count"/> ranks starting from the next rank (not cost x count).</summary>
        public bool CumulativeCost(int ownedRank, int count, List<Cost> into, out double money)
        {
            into.Clear(); money = 0d; var one = new List<Cost>(); var sums = new Dictionary<string, long>();
            if (count < 1 || ownedRank + count > maxRank) return false;
            for (int r = ownedRank + 1; r <= ownedRank + count; r++)
            {
                CostOf(r, one, out double m); money += m;
                for (int i = 0; i < one.Count; i++) { sums.TryGetValue(one[i].id, out long v); sums[one[i].id] = v + one[i].amount; }
            }
            foreach (var kv in sums) into.Add(new Cost(kv.Key, kv.Value));
            return true;
        }
    }

    public sealed class DepositDef { public string id, name, materialId, description; public double rateFactor = 1d; public Req[] requirements = new Req[0]; }
    public sealed class DrillDef { public int tier; public string name; public double rate; public Req[] requirements = new Req[0]; public double money; public Cost[] materials = new Cost[0]; }
    public sealed class MachineTypeDef { public string id, name, description; public Req[] requirements = new Req[0]; }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FacilityCatalog
    {
        private static Cost C(string id, long n) { return new Cost(id, n); }

        // ---- unlock requirements and costs of the facilities themselves. Acyclic: Mining -> Manufacturing -> Laboratory.
        public static readonly Req[] MiningReq = { new Req(ReqKind.Arena, "overgrown_fields") };
        public static readonly double MiningMoney = 25000d; public static readonly Cost[] MiningMaterials = { C("metal_scrap", 30), C("wood", 20) };
        public static readonly Req[] ManufacturingReq = { new Req(ReqKind.Facility, "mining"), new Req(ReqKind.Arena, "forgotten_ruins") };
        public static readonly double ManufacturingMoney = 250000d; public static readonly Cost[] ManufacturingMaterials = { C("iron_ore", 150), C("stone", 100), C("metal_scrap", 100) };
        public static readonly Req[] LabReq = { new Req(ReqKind.Facility, "manufacturing"), new Req(ReqKind.CharacterLevel, null, 30) };
        public static readonly double LabMoney = 1000000d; public static readonly Cost[] LabMaterials = { C("electrical_components", 25), C("iron_plate", 30) };

        public static readonly DepositDef[] Deposits =
        {
            new DepositDef { id = "iron_vein", name = "Iron Vein", materialId = "iron_ore", rateFactor = 1.0, description = "Iron-rich rock." },
            new DepositDef { id = "coal_seam", name = "Coal Seam", materialId = "coal", rateFactor = 1.0, description = "Fuel for smelting." },
            new DepositDef { id = "lumber_stand", name = "Lumber Stand", materialId = "wood", rateFactor = 1.2, description = "Fast-growing timber (renewable)." },
            new DepositDef { id = "stone_quarry", name = "Stone Quarry", materialId = "stone", rateFactor = 1.2, description = "Plain building stone." },
            new DepositDef { id = "copper_vein", name = "Copper Vein", materialId = "copper_ore", rateFactor = 0.9, description = "Copper-bearing rock.", requirements = new[] { new Req(ReqKind.Arena, "overgrown_fields") } },
            new DepositDef { id = "crystal_cave", name = "Crystal Cave", materialId = "arcane_crystal", rateFactor = 0.25, description = "A deep cave of humming crystal.", requirements = new[] { new Req(ReqKind.Research, "ie_deep_mining"), new Req(ReqKind.Arena, "wildwood") } },
        };

        public static readonly DrillDef[] Drills =
        {
            new DrillDef { tier = 1, name = "Basic Drill", rate = 0.25 },
            new DrillDef { tier = 2, name = "Pneumatic Drill", rate = 0.6, money = 40000d, materials = new[] { C("iron_ore", 60), C("stone", 40) }, requirements = new[] { new Req(ReqKind.Research, "ie_improved_drills") } },
            new DrillDef { tier = 3, name = "Hydraulic Drill", rate = 1.5, money = 600000d, materials = new[] { C("iron_plate", 40), C("mechanical_components", 20) }, requirements = new[] { new Req(ReqKind.Research, "ie_deep_mining") } },
            new DrillDef { tier = 4, name = "Arcane Drill", rate = 4.0, money = 20000000d, materials = new[] { C("refined_crystal", 15), C("machine_parts", 10) }, requirements = new[] { new Req(ReqKind.Research, "ie_arcane_drilling") } },
        };
        public static DepositDef Deposit(string id) { for (int i = 0; i < Deposits.Length; i++) if (Deposits[i].id == id) return Deposits[i]; return null; }
        public static DrillDef Drill(int tier) { return Drills[Mathf.Clamp(tier, 1, 4) - 1]; }

        public static void MiningSlotCost(int slotNumber, List<Cost> into, out double money)
        {
            into.Clear(); money = Math.Round(8000d * Math.Pow(2.6, slotNumber - 2));
            into.Add(C("stone", 20L * (slotNumber - 1))); into.Add(C("wood", 10L * (slotNumber - 1)));
            if (slotNumber >= 6) into.Add(C("iron_plate", 10L * (slotNumber - 5)));
        }

        public static readonly FacilityUpgradeDef[] MiningUpgrades =
        {
            new FacilityUpgradeDef { id = "mine_speed", facility = "mining", name = "Drill Speed", description = "Every drill runs faster.", maxRank = 25, perRank = 0.08, baseMoney = 5000, growth = 1.55, baseMaterials = new[] { C("stone", 10) } },
            new FacilityUpgradeDef { id = "mine_yield", facility = "mining", name = "Ore Yield", description = "More material from every bore.", maxRank = 25, perRank = 0.06, baseMoney = 7000, growth = 1.6, baseMaterials = new[] { C("iron_ore", 10) } },
            new FacilityUpgradeDef { id = "mine_efficiency", facility = "mining", name = "Drill Efficiency", description = "Less downtime between bores (multiplies output; no inputs exist so it cannot create anything the drills would not).", maxRank = 20, perRank = 0.015, baseMoney = 12000, growth = 1.7, baseMaterials = new[] { C("wood", 15) } },
            new FacilityUpgradeDef { id = "mine_global", facility = "mining", name = "Site Management", description = "Facility-wide production bonus.", maxRank = 15, perRank = 0.04, baseMoney = 40000, growth = 1.9, baseMaterials = new[] { C("metal_scrap", 30) }, requirements = new[] { new Req(ReqKind.Skill, "mining", 5) } },
        };

        public static readonly FacilityUpgradeDef[] ManufacturingUpgrades =
        {
            new FacilityUpgradeDef { id = "man_speed", facility = "manufacturing", name = "Machine Speed", description = "Every machine cycles faster.", maxRank = 25, perRank = 0.07, baseMoney = 30000, growth = 1.6, baseMaterials = new[] { C("iron_plate", 6) } },
            new FacilityUpgradeDef { id = "man_efficiency", facility = "manufacturing", name = "Input Efficiency", description = "Machines use up to 25 % fewer inputs (deterministic carry: the average saving is exact, never more than the cap).", maxRank = 25, perRank = 0.01, baseMoney = 60000, growth = 1.65, baseMaterials = new[] { C("copper_wire", 12) } },
        };

        public static readonly FacilityUpgradeDef[] LabUpgrades =
        {
            new FacilityUpgradeDef { id = "lab_speed", facility = "research", name = "Laboratory Speed", description = "Every research station works faster.", maxRank = 20, perRank = 0.05, baseMoney = 100000, growth = 1.6, baseMaterials = new[] { C("research_data", 10) } },
        };

        public static FacilityUpgradeDef FindUpgrade(string id)
        {
            foreach (var u in MiningUpgrades) if (u.id == id) return u;
            foreach (var u in ManufacturingUpgrades) if (u.id == id) return u;
            foreach (var u in LabUpgrades) if (u.id == id) return u;
            return null;
        }

        public static readonly MachineTypeDef[] MachineTypes =
        {
            new MachineTypeDef { id = "Smelter", name = "Smelter", description = "Smelts ore into ingots." },
            new MachineTypeDef { id = "Press", name = "Press", description = "Presses ingots and wood into plates and boards." },
            new MachineTypeDef { id = "WireMill", name = "Wire Mill", description = "Draws copper into wire." },
            new MachineTypeDef { id = "Assembler", name = "Assembler", description = "Builds components.", requirements = new[] { new Req(ReqKind.Arena, "forgotten_ruins") } },
            new MachineTypeDef { id = "Refinery", name = "Refinery", description = "Refines essence and crystal.", requirements = new[] { new Req(ReqKind.Research, "ie_essence_refining") } },
            new MachineTypeDef { id = "ResearchProcessor", name = "Research Processor", description = "Turns components into Research Data.", requirements = new[] { new Req(ReqKind.Facility, "research") } },
        };
        public static MachineTypeDef MachineType(string id) { for (int i = 0; i < MachineTypes.Length; i++) if (MachineTypes[i].id == id) return MachineTypes[i]; return null; }

        public static readonly double[] MachineTierSpeed = { 1d, 1.8d, 3.2d };
        public static void MachineBuyCost(int ownedCount, List<Cost> into, out double money)
        {
            into.Clear(); money = Math.Round(25000d * Math.Pow(2.3, ownedCount));
            into.Add(C("stone", 20 + 10L * ownedCount)); into.Add(C("iron_ore", 30 + 15L * ownedCount));
        }
        public static void MachineSlotCost(int extraSlots, List<Cost> into, out double money)
        {
            into.Clear(); money = Math.Round(100000d * Math.Pow(2.8, extraSlots)); into.Add(C("iron_plate", 20L * (extraSlots + 1)));
        }
        public static void MachineTierCost(int toTier, List<Cost> into, out double money)
        {
            into.Clear(); money = toTier == 2 ? 150000d : 3000000d;
            if (toTier == 2) { into.Add(C("iron_plate", 25)); into.Add(C("mechanical_components", 10)); } else { into.Add(C("steel_plate", 40)); into.Add(C("machine_parts", 15)); }
        }

        public static readonly string[] AutomationIds = { "loot_magnet", "auto_fire", "auto_reload", "auto_collect", "auto_target", "auto_sell", "auto_salvage", "auto_move", "full_farming" };
    }
}
