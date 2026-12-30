using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using UnityEngine;

namespace InfinityForge.Industry
{
    public enum NodeStatus { Unavailable = 0, Locked, Available, Queued, InProgress, Maxed }

    /// <summary>Every facility purchase, unlock and management action. All of them settle production first (so the time so far is paid at the OLD configuration) and pay atomically.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FacilityService
    {
        /// <summary>Set by the ticker: settles the seconds accumulated since the last tick before a configuration change.</summary>
        public static Action SettleNow;
        private static void Settle() { SettleNow?.Invoke(); }

        // ------------------------------------------------------------------------------------------------ unlocks
        public static bool CanUnlock(string facility, out string blocker)
        {
            blocker = null; Req[] reqs; double money; Cost[] mats;
            Info(facility, out reqs, out money, out mats);
            if (IsUnlocked(facility)) { blocker = "Already unlocked"; return false; }
            if (!IndustryRuntime.AllMet(reqs, out string miss)) { blocker = "Requires " + miss; return false; }
            if (!IndustryContext.CanPay(money, mats)) { blocker = "Not enough money or materials"; return false; }
            return true;
        }
        public static bool IsUnlocked(string f) { return f == "mining" ? IndustryRuntime.Mining.unlocked : f == "manufacturing" ? IndustryRuntime.Manufacturing.unlocked : IndustryRuntime.Research.unlocked; }
        public static void Info(string f, out Req[] reqs, out double money, out Cost[] mats)
        {
            if (f == "mining") { reqs = FacilityCatalog.MiningReq; money = FacilityCatalog.MiningMoney; mats = FacilityCatalog.MiningMaterials; }
            else if (f == "manufacturing") { reqs = FacilityCatalog.ManufacturingReq; money = FacilityCatalog.ManufacturingMoney; mats = FacilityCatalog.ManufacturingMaterials; }
            else { reqs = FacilityCatalog.LabReq; money = FacilityCatalog.LabMoney; mats = FacilityCatalog.LabMaterials; }
        }

        public static bool TryUnlock(string facility, out string message)
        {
            message = null;
            if (!CanUnlock(facility, out message)) return false;
            Info(facility, out _, out double money, out Cost[] mats);
            if (!IndustryContext.Pay(money, mats)) { message = "Could not pay"; return false; }
            if (facility == "mining")
            {
                IndustryRuntime.Mining.unlocked = true;
                if (IndustryRuntime.Mining.ops.Count == 0) IndustryRuntime.Mining.ops.Add(new MiningOp { depositId = "iron_vein", drillTier = 1 });    // 1 slot, 1 basic drill, 1 deposit
            }
            else if (facility == "manufacturing") IndustryRuntime.Manufacturing.unlocked = true;
            else IndustryRuntime.Research.unlocked = true;
            if (IndustryRuntime.LastSettledUnix <= 0L) IndustryRuntime.LastSettledUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            IndustryRuntime.RaiseMilestone("facility", facility);
            IndustryRuntime.RaiseToast((facility == "research" ? "Research Laboratory" : char.ToUpper(facility[0]) + facility.Substring(1)) + " unlocked");
            IndustryRuntime.RaiseChanged();
            message = "Unlocked"; return true;
        }

        // ------------------------------------------------------------------------------------------------ mining
        public static bool TryBuyMiningSlot(out string message)
        {
            message = null; var m = IndustryRuntime.Mining;
            if (!m.unlocked) { message = "Mining is not unlocked"; return false; }
            if (IndustryRuntime.MiningSlots >= IndustryRuntime.MaxMiningSlots) { message = "Maximum slots"; return false; }
            var costs = new List<Cost>(); FacilityCatalog.MiningSlotCost(IndustryRuntime.MiningSlots + 1, costs, out double money);
            Settle();
            if (!IndustryContext.Pay(money, costs)) { message = "Not enough money or materials"; return false; }
            m.extraSlots++; while (m.ops.Count < IndustryRuntime.MiningSlots) m.ops.Add(new MiningOp { depositId = "stone_quarry", drillTier = 1 });
            IndustryRuntime.AddCount("mining_slots_purchased", 1); IndustryRuntime.RaiseMilestone("facility_upgrade", "Mining slot"); IndustryRuntime.RaiseChanged(); return true;
        }

        public static bool CanSetDeposit(int op, string depositId, out string why)
        {
            why = null; DepositDef d = FacilityCatalog.Deposit(depositId);
            if (d == null) { why = "Unknown deposit"; return false; }
            if (!IndustryRuntime.AllMet(d.requirements, out string miss)) { why = "Requires " + miss; return false; }
            return op >= 0 && op < IndustryRuntime.Mining.ops.Count;
        }
        public static bool TrySetDeposit(int op, string depositId)
        {
            if (!CanSetDeposit(op, depositId, out _)) return false;
            Settle(); IndustryRuntime.Mining.ops[op].depositId = depositId; IndustryRuntime.RaiseChanged(); return true;     // free to change; production before the change was settled
        }

        public static bool CanUpgradeDrill(int op, int tier, out string why, out double money, out Cost[] mats)
        {
            why = null; money = 0d; mats = new Cost[0];
            if (op < 0 || op >= IndustryRuntime.Mining.ops.Count) { why = "No such slot"; return false; }
            if (tier < 1 || tier > 4 || tier <= IndustryRuntime.Mining.ops[op].drillTier) { why = "Not an upgrade"; return false; }
            DrillDef d = FacilityCatalog.Drill(tier); money = d.money; mats = d.materials;
            if (!IndustryRuntime.AllMet(d.requirements, out string miss)) { why = "Requires " + miss; return false; }
            if (!IndustryContext.CanPay(money, mats)) { why = "Not enough money or materials"; return false; }
            return true;
        }
        public static bool TryUpgradeDrill(int op, int tier, out string message)
        {
            if (!CanUpgradeDrill(op, tier, out message, out double money, out Cost[] mats)) return false;
            Settle(); if (!IndustryContext.Pay(money, mats)) { message = "Could not pay"; return false; }
            IndustryRuntime.Mining.ops[op].drillTier = tier; IndustryRuntime.AddCount("drills_purchased", 1); IndustryRuntime.RaiseMilestone("facility_upgrade", FacilityCatalog.Drill(tier).name); IndustryRuntime.RaiseChanged(); return true;
        }

        // ------------------------------------------------------------------------------------------------ generic upgrades with true cumulative cost
        public static Dictionary<string, int> UpgradeStore(FacilityUpgradeDef d)
        {
            return d.facility == "mining" ? IndustryRuntime.Mining.upgrades : d.facility == "manufacturing" ? IndustryRuntime.Manufacturing.upgrades : IndustryRuntime.Research.upgrades;
        }
        public static int Rank(FacilityUpgradeDef d) { UpgradeStore(d).TryGetValue(d.id, out int r); return r; }

        /// <summary>Preview of buying <paramref name="count"/> ranks at once: the TRUE cumulative cost (each rank at its own price), what can be afforded, and a reason when it cannot.</summary>
        public static bool PreviewUpgrade(FacilityUpgradeDef d, int count, List<Cost> costs, out double money, out string blocker)
        {
            money = 0d; blocker = null; int owned = Rank(d);
            if (!FacilityUnlocked(d.facility)) { blocker = "Facility not unlocked"; return false; }
            if (count < 1) { blocker = "Choose an amount"; return false; }
            if (owned + count > d.maxRank) { blocker = owned >= d.maxRank ? "Maximum rank" : "Only " + (d.maxRank - owned) + " ranks left"; return false; }
            if (!IndustryRuntime.AllMet(d.requirements, out string miss)) { blocker = "Requires " + miss; return false; }
            d.CumulativeCost(owned, count, costs, out money);
            if (!IndustryContext.CanPay(money, costs)) { blocker = "Not enough money or materials"; return false; }
            return true;
        }
        /// <summary>Highest count (up to <paramref name="cap"/>) the player can afford right now; 0 when not even one rank.</summary>
        public static int MaxAffordableRanks(FacilityUpgradeDef d, int cap = 1000)
        {
            int best = 0; var tmp = new List<Cost>(); int room = d.maxRank - Rank(d);
            for (int n = 1; n <= Math.Min(room, cap); n++) { if (PreviewUpgrade(d, n, tmp, out _, out _)) best = n; else break; }
            return best;
        }
        public static bool FacilityUnlocked(string f) { return f == "mining" ? IndustryRuntime.Mining.unlocked : f == "manufacturing" ? IndustryRuntime.Manufacturing.unlocked : IndustryRuntime.Research.unlocked; }

        public static bool TryBuyUpgrade(FacilityUpgradeDef d, int count, out string message)
        {
            var costs = new List<Cost>();
            if (!PreviewUpgrade(d, count, costs, out double money, out message)) return false;
            Settle(); if (!IndustryContext.Pay(money, costs)) { message = "Could not pay"; return false; }
            UpgradeStore(d)[d.id] = Rank(d) + count;
            IndustryRuntime.AddCount("facility_upgrades_purchased", count); IndustryRuntime.RaiseMilestone("facility_upgrade", d.name);
            if (d.facility == "research") ProgressionRuntime.NotifyBonusesChanged();
            IndustryRuntime.RaiseChanged(); message = "Purchased"; return true;
        }

        // ------------------------------------------------------------------------------------------------ manufacturing
        public static bool CanBuyMachine(string type, out string why, List<Cost> costs, out double money)
        {
            why = null; money = 0d; var f = IndustryRuntime.Manufacturing;
            if (!f.unlocked) { why = "Manufacturing is not unlocked"; return false; }
            if (!ProductionEngine.MachineTypeAvailable(type)) { why = "Machine type locked"; return false; }
            if (f.machines.Count >= IndustryRuntime.MachineSlots) { why = f.machines.Count >= IndustryRuntime.MaxMachines ? "Maximum machines" : "No free machine slot (expand the floor)"; return false; }
            FacilityCatalog.MachineBuyCost(f.machines.Count, costs, out money);
            if (!IndustryContext.CanPay(money, costs)) { why = "Not enough money or materials"; return false; }
            return true;
        }
        public static bool TryBuyMachine(string type, out string message)
        {
            var costs = new List<Cost>(); if (!CanBuyMachine(type, out message, costs, out double money)) return false;
            Settle(); if (!IndustryContext.Pay(money, costs)) { message = "Could not pay"; return false; }
            var f = IndustryRuntime.Manufacturing;
            f.machines.Add(new Machine { id = "m" + f.nextMachineNumber++, type = type, tier = 1, priority = f.machines.Count, enabled = true, status = MachineStatus.RecipeNotSelected });
            IndustryRuntime.AddCount("machines_purchased", 1); IndustryRuntime.RaiseMilestone("facility_upgrade", "Machine"); IndustryRuntime.RaiseChanged(); return true;
        }
        public static bool TryBuyMachineSlot(out string message)
        {
            message = null; var f = IndustryRuntime.Manufacturing;
            if (!f.unlocked) { message = "Manufacturing is not unlocked"; return false; }
            if (IndustryRuntime.MachineSlots >= IndustryRuntime.MaxMachines) { message = "Maximum floor size (research Expanded Floorplan for more)"; return false; }
            var costs = new List<Cost>(); FacilityCatalog.MachineSlotCost(f.extraSlots, costs, out double money);
            Settle(); if (!IndustryContext.Pay(money, costs)) { message = "Not enough money or materials"; return false; }
            f.extraSlots++; IndustryRuntime.RaiseMilestone("facility_upgrade", "Floor space"); IndustryRuntime.RaiseChanged(); return true;
        }
        public static Machine FindMachine(string id) { foreach (Machine m in IndustryRuntime.Manufacturing.machines) if (m.id == id) return m; return null; }

        /// <summary>Recipe change policy: the cycle in progress is DISCARDED but its inputs are refunded in full (nothing is lost, nothing is duplicated), progress resets to 0.</summary>
        public static bool TrySetRecipe(string machineId, string recipeId, out string message)
        {
            message = null; Machine m = FindMachine(machineId); if (m == null) { message = "No such machine"; return false; }
            if (!RecipeCatalog.TryGet(recipeId, out RecipeDef r) || r.kind != RecipeKind.Machine || r.machineType != m.type) { message = "This machine cannot make that"; return false; }
            Settle(); RefundActiveCycle(m);
            m.recipeId = recipeId; m.progress = 0d; m.active = false; m.carry = new double[r.inputs.Length];
            IndustryRuntime.RaiseChanged(); return true;
        }
        private static void RefundActiveCycle(Machine m)
        {
            if (!m.active || !RecipeCatalog.TryGet(m.recipeId, out RecipeDef old)) return;
            double saving = ProductionContext.Capture().ManufacturingSaving;      // refund what was really consumed (the saving that applied), so cancelling is exactly neutral
            for (int i = 0; i < old.inputs.Length; i++) IndustryRuntime.Materials.Add(old.inputs[i].id, Math.Floor(old.inputs[i].amount * (1d - saving) + 1e-9), MaterialSource.Refund, false);
        }
        public static bool TrySetEnabled(string machineId, bool enabled) { Machine m = FindMachine(machineId); if (m == null) return false; Settle(); m.enabled = enabled; IndustryRuntime.RaiseChanged(); return true; }
        public static bool TrySetPriority(string machineId, int priority) { Machine m = FindMachine(machineId); if (m == null) return false; Settle(); m.priority = priority; IndustryRuntime.RaiseChanged(); return true; }
        public static bool TrySetReserve(string materialId, long amount) { if (!MaterialCatalog.TryGet(materialId, out _)) return false; Settle(); if (amount <= 0L) IndustryRuntime.Manufacturing.reserves.Remove(materialId); else IndustryRuntime.Manufacturing.reserves[materialId] = amount; IndustryRuntime.RaiseChanged(); return true; }
        public static bool TryUpgradeMachineTier(string machineId, out string message)
        {
            message = null; Machine m = FindMachine(machineId); if (m == null) { message = "No such machine"; return false; }
            if (m.tier >= 3) { message = "Maximum tier"; return false; }
            if (m.tier == 2 && !IndustryRuntime.Research.Has("ie_manufacturing_flow")) { message = "Requires research: Manufacturing Flow"; return false; }
            var costs = new List<Cost>(); FacilityCatalog.MachineTierCost(m.tier + 1, costs, out double money);
            Settle(); if (!IndustryContext.Pay(money, costs)) { message = "Not enough money or materials"; return false; }
            m.tier++; IndustryRuntime.RaiseMilestone("facility_upgrade", "Machine tier"); IndustryRuntime.RaiseChanged(); return true;
        }

        // ------------------------------------------------------------------------------------------------ research
        public static NodeStatus StatusOf(ResearchNode n)
        {
            var rs = IndustryRuntime.Research;
            if (!n.available) return NodeStatus.Unavailable;
            if (rs.Rank(n.id) >= n.maxRank) return NodeStatus.Maxed;
            if (ProductionEngine.CountActive(rs, n.id) > 0) return NodeStatus.InProgress;
            if (rs.queue.Contains(n.id)) return NodeStatus.Queued;
            if (!ProductionEngine.PrereqsMet(n, rs) || !IndustryRuntime.AllMet(n.requirements, out _)) return NodeStatus.Locked;
            return NodeStatus.Available;
        }

        public static string BlockerOf(ResearchNode n)
        {
            var rs = IndustryRuntime.Research;
            if (!n.available) return n.unavailableText;
            if (!rs.unlocked) return "Unlock the Research Laboratory first";
            if (!ProductionEngine.PrereqsMet(n, rs)) { foreach (var p in n.prereqs) if (rs.Rank(p.id) < p.rank) return "Requires " + ResearchCatalog.Get(p.id).name + " " + p.rank; }
            if (!IndustryRuntime.AllMet(n.requirements, out string miss)) return "Requires " + miss;
            return null;
        }

        public static int NextRank(ResearchNode n) { var rs = IndustryRuntime.Research; return rs.Rank(n.id) + ProductionEngine.CountActive(rs, n.id) + QueuedCount(n.id) + 1; }
        public static int QueuedCount(string id) { int c = 0; foreach (string q in IndustryRuntime.Research.queue) if (q == id) c++; return c; }
        public const int MaxQueue = 12;

        /// <summary>Queue policy: queuing costs nothing. Costs are paid when a station STARTS the item (so a long queue never locks up resources). An item that cannot be paid waits and lets later affordable items start.</summary>
        public static bool TryQueue(string nodeId, out string message)
        {
            message = null; ResearchNode n = ResearchCatalog.Get(nodeId); var rs = IndustryRuntime.Research;
            if (n == null) { message = "Unknown research"; return false; }
            if ((message = BlockerOf(n)) != null) return false;
            if (NextRank(n) > n.maxRank) { message = "Already at maximum rank"; return false; }
            if (rs.queue.Count >= MaxQueue) { message = "The queue is full"; return false; }
            Settle(); rs.queue.Add(nodeId);
            ProductionEngine.TryStartNext(rs, new ProductionReport(), out _);     // starts at once when a station is free and the cost can be paid
            IndustryRuntime.RaiseChanged(); message = "Queued"; return true;
        }
        public static bool TryDequeue(int index) { var rs = IndustryRuntime.Research; if (index < 0 || index >= rs.queue.Count) return false; Settle(); rs.queue.RemoveAt(index); IndustryRuntime.RaiseChanged(); return true; }

        /// <summary>Cancel policy: the research in progress is stopped, progress is lost, and EVERYTHING that was paid (money and materials) is refunded in full.</summary>
        public static bool TryCancelActive(int index)
        {
            var rs = IndustryRuntime.Research; if (index < 0 || index >= rs.active.Count) return false;
            Settle(); ActiveResearch a = rs.active[index]; rs.active.RemoveAt(index);
            if (a.paidMoney > 0d && ProgressionRuntime.Money != null) ProgressionRuntime.Money.Add(a.paidMoney);
            foreach (Cost c in a.paid) IndustryRuntime.Materials.Add(c.id, c.amount, MaterialSource.Refund, false);
            IndustryRuntime.Materials.RaiseChanged(); IndustryRuntime.RaiseChanged(); return true;
        }

        // ------------------------------------------------------------------------------------------------ automation unlocks
        public sealed class AutoDef
        {
            public string id, name, description; public Req[] reqs = new Req[0]; public double money; public Cost[] mats = new Cost[0]; public bool available = true; public string unavailableText; public int maxRank = 1; public string pacing;
        }
        private static Cost C(string id, long n) { return new Cost(id, n); }
        private static AutoDef[] autoStore;
        public static AutoDef[] AutoDefs
        {
            get
            {
                return autoStore ?? (autoStore = new[]
                {
                    new AutoDef { id = "loot_magnet", name = "Loot Magnet", description = "Pulls nearby drops (materials and equipment) towards you. Ranks increase the radius. It only pulls: you still pick items up by walking over them unless Automatic Collection is on.", maxRank = 6, money = 5000, mats = new[] { C("metal_scrap", 25) }, reqs = new[] { new Req(ReqKind.CharacterLevel, null, 5) }, pacing = "design target ~5-10 h" },
                    new AutoDef { id = "auto_fire", name = "Automatic Firing", description = "Fires your equipped weapon at enemies in range along your current aim. Holding the mouse still fires manually. Uses the normal damage system.", money = 40000, mats = new[] { C("metal_scrap", 60), C("iron_plate", 30) }, reqs = new[] { new Req(ReqKind.Facility, "manufacturing") }, pacing = "design target ~10-20 h" },
                    new AutoDef { id = "auto_reload", name = "Automatic Reload", description = "There is no ammunition or reload in this game, so there is nothing to automate.", available = false, unavailableText = "Unavailable: the game has no reload mechanic." },
                    new AutoDef { id = "auto_collect", name = "Automatic Collection", description = "Picks up drops inside a small radius around you according to your filters. Materials are always collected (they have their own storage). Equipment is collected only while the inventory has a free slot; a full inventory never stops materials.", money = 150000, mats = new[] { C("electrical_components", 40) }, reqs = new[] { new Req(ReqKind.Arena, "forgotten_ruins") }, pacing = "design target ~20-30 h" },
                    new AutoDef { id = "auto_target", name = "Automatic Targeting", description = "Aims at enemies for you using a priority you choose. Moving the mouse takes over for a moment.", money = 800000, mats = new[] { C("circuit_boards", 20) }, reqs = new[] { new Req(ReqKind.Research, "at_control_systems"), new Req(ReqKind.Arena, "wildwood") }, pacing = "design target ~30-50 h" },
                    new AutoDef { id = "auto_sell", name = "Automatic Selling", description = "Sells equipment that matches your rules. Locked, equipped and robot-assigned items are never touched.", money = 5000000, mats = new[] { C("circuit_boards", 30) }, reqs = new[] { new Req(ReqKind.Skill, "trading", 10), new Req(ReqKind.Arena, "ancient_grove") }, pacing = "design target ~50-75 h" },
                    new AutoDef { id = "auto_salvage", name = "Automatic Salvaging", description = "Salvages equipment that matches your rules. Salvage rules never overlap with selling rules.", money = 25000000, mats = new[] { C("machine_parts", 50) }, reqs = new[] { new Req(ReqKind.Skill, "salvaging", 15), new Req(ReqKind.Arena, "corrupted_forest") }, pacing = "design target ~75-100 h" },
                    new AutoDef { id = "auto_move", name = "Automatic Movement", description = "Walks on its own at your normal speed: keeps a comfortable distance from enemies, respects the arena edges and obstacles, and hands over to you the moment you press a movement key.", money = 150000000, mats = new[] { C("robot_components", 40), C("precision_components", 10) }, reqs = new[] { new Req(ReqKind.Research, "rb_robot_assembly"), new Req(ReqKind.Arena, "guardians_domain") }, pacing = "design target ~100-150 h" },
                    new AutoDef { id = "full_farming", name = "Fully Automated Farming", description = "Combines automatic firing, targeting, movement, collection and selling/salvaging rules. You can still die; bosses are never started automatically.", money = 1500000000, mats = new[] { C("advanced_weapon_components", 20) }, reqs = new[] { new Req(ReqKind.Boss, "corrupted_guardian"), new Req(ReqKind.Arena, "heart_of_grasslands") }, pacing = "design target ~150-250 h" },
                });
            }
        }
        public static AutoDef AutoDefOf(string id) { foreach (AutoDef d in AutoDefs) if (d.id == id) return d; return null; }

        /// <summary>Unlocks need requirements AND payment, and a feature that depends on another (auto sell/salvage/move/full farming) needs those unlocked first.</summary>
        public static bool CanUnlockAuto(AutoDef d, out string why)
        {
            why = null; AutoFeature f = IndustryRuntime.Automation.Feature(d.id);
            if (!d.available) { why = d.unavailableText; return false; }
            if (f.unlocked) { why = "Already unlocked"; return false; }
            if (!IndustryRuntime.AllMet(d.reqs, out string miss)) { why = "Requires " + miss; return false; }
            string dep = d.id == "auto_collect" ? "auto_fire" : d.id == "auto_target" ? "auto_fire" : d.id == "auto_sell" ? "auto_collect" : d.id == "auto_salvage" ? "auto_sell" : d.id == "auto_move" ? "auto_target" : d.id == "full_farming" ? "auto_move" : null;
            if (dep != null && !IndustryRuntime.Automation.Feature(dep).unlocked) { why = "Requires " + AutoDefOf(dep).name; return false; }
            if (!IndustryContext.CanPay(d.money, d.mats)) { why = "Not enough money or materials"; return false; }
            return true;
        }
        public static bool TryUnlockAuto(string id, out string message)
        {
            AutoDef d = AutoDefOf(id); message = null; if (d == null) return false;
            if (!CanUnlockAuto(d, out message)) return false;
            if (!IndustryContext.Pay(d.money, d.mats)) { message = "Could not pay"; return false; }
            AutoFeature f = IndustryRuntime.Automation.Feature(id); f.unlocked = true; f.enabled = id != "auto_sell" && id != "auto_salvage"; f.rank = 1;       // destructive automation starts OFF
            IndustryRuntime.RaiseMilestone("automation", d.name); IndustryRuntime.RaiseToast(d.name + " unlocked"); IndustryRuntime.RaiseChanged(); message = "Unlocked"; return true;
        }
        public static bool CanUpgradeMagnet(out string why, out double money, out Cost[] mats)
        {
            AutoFeature f = IndustryRuntime.Automation.Feature("loot_magnet"); why = null; mats = new[] { C("metal_scrap", 25L * (f.rank + 1)), C("electrical_components", 4L * f.rank) }; money = 5000d * Math.Pow(3d, f.rank);
            if (!f.unlocked) { why = "Not unlocked"; return false; }
            if (f.rank >= (int)IndustryConfig.MagnetMaxRank) { why = "Maximum rank"; return false; }
            if (f.rank >= 2 && IndustryRuntime.Research.Rank("rb_magnet_coils") < f.rank - 1) { why = "Requires research: Magnet Coils " + (f.rank - 1); return false; }
            if (!IndustryContext.CanPay(money, mats)) { why = "Not enough money or materials"; return false; }
            return true;
        }
        public static bool TryUpgradeMagnet(out string message)
        {
            if (!CanUpgradeMagnet(out message, out double money, out Cost[] mats)) return false;
            if (!IndustryContext.Pay(money, mats)) { message = "Could not pay"; return false; }
            IndustryRuntime.Automation.Feature("loot_magnet").rank++; IndustryRuntime.RaiseChanged(); message = "Upgraded"; return true;
        }
        public static double MagnetRadiusFor(int rank) { return rank < 1 ? 0d : IndustryConfig.MagnetBaseRadius + (rank - 1) * 1.0 + IndustryRuntime.Research.Rank("rb_magnet_coils") * 1.5; }
        public static double MagnetRadius { get { AutoFeature f = IndustryRuntime.Automation.Feature("loot_magnet"); return f.unlocked ? MagnetRadiusFor(f.rank) : 0d; } }
    }
}
