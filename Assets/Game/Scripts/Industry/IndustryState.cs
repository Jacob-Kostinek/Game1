using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using InfinityForge.World;
using UnityEngine;

namespace InfinityForge.Industry
{
    // ------------------------------------------------------------------------------------------------ saved shapes (Json.NET friendly, stable ids only, no derived values)

    [Serializable] public sealed class SavedMachine
    {
        public string id, type, recipeId;
        public int tier = 1, priority;
        public bool enabled = true, active;
        public double progress, lifetimeCycles;
        public double[] carry = new double[0];
    }

    [Serializable] public sealed class SavedMiningOp { public string depositId; public int drillTier = 1; public double lifetimeUnits; }

    [Serializable] public sealed class SavedActiveResearch
    {
        public string nodeId; public int rank; public double elapsed, duration, paidMoney;
        public List<SavedCost> paid = new List<SavedCost>();
    }
    [Serializable] public sealed class SavedCost { public string id; public long amount; }

    [Serializable] public class SavedFacility { public bool unlocked; public int extraSlots; [UnityEngine.SerializeField] public Dictionary<string, int> upgrades = new Dictionary<string, int>(); }

    [Serializable] public sealed class SavedMining : SavedFacility { public List<SavedMiningOp> ops = new List<SavedMiningOp>(); }
    [Serializable] public sealed class SavedManufacturing : SavedFacility { public List<SavedMachine> machines = new List<SavedMachine>(); [UnityEngine.SerializeField] public Dictionary<string, long> reserves = new Dictionary<string, long>(); public int nextMachineNumber = 1; }
    [Serializable] public sealed class SavedResearch : SavedFacility { [UnityEngine.SerializeField] public Dictionary<string, int> ranks = new Dictionary<string, int>(); public List<SavedActiveResearch> active = new List<SavedActiveResearch>(); public List<string> queue = new List<string>(); }

    [Serializable] public sealed class SavedAutoFeature { public bool unlocked, enabled; public int rank; }
    [Serializable] public sealed class SavedAutoRule
    {
        public string id; public string action;            // keep | sell | salvage
        public int minRarity, maxRarity = 6, minLevel = 1, maxLevel = 9999;
        public double minRoll, maxRoll = 1d;
        public int category = -1; public bool enabled = true;
    }
    [Serializable] public sealed class SavedAutomation
    {
        public bool globalEnabled = true;
        [UnityEngine.SerializeField] public Dictionary<string, SavedAutoFeature> features = new Dictionary<string, SavedAutoFeature>();
        public List<SavedAutoRule> rules = new List<SavedAutoRule>();
        public int collectMinRarity; public bool collectMaterials = true, collectWeapons = true;
        public int magnetCategories = 3;                   // bit 0 = materials, bit 1 = equipment
        public int targetPriority;                         // AutoTargetPriority
        public bool confirmedBulkSell, confirmedBulkSalvage;
    }

    [Serializable] public sealed class SavedIndustry
    {
        public int version = 1;
        public long lastSettledUnix;
        public List<SavedMaterial> materials = new List<SavedMaterial>();
        public List<string> blueprints = new List<string>();
        public SavedMining mining = new SavedMining();
        public SavedManufacturing manufacturing = new SavedManufacturing();
        public SavedResearch research = new SavedResearch();
        public SavedAutomation automation = new SavedAutomation();
        [UnityEngine.SerializeField] public Dictionary<string, double> counters = new Dictionary<string, double>();
        [UnityEngine.SerializeField] public Dictionary<string, double> materialLifetimeMined = new Dictionary<string, double>();
    }

    // ------------------------------------------------------------------------------------------------ runtime state classes

    public sealed class MiningOp { public string depositId; public int drillTier = 1; public double lifetimeUnits; public double progressFraction; }

    public sealed class MiningState
    {
        public bool unlocked; public int extraSlots;
        public readonly List<MiningOp> ops = new List<MiningOp>();
        public readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();
        public int Rank(string id) { return upgrades.TryGetValue(id, out int r) ? r : 0; }
    }

    public sealed class Machine
    {
        public string id, type, recipeId; public int tier = 1, priority; public bool enabled = true, active;
        public double progress, lifetimeCycles; public double[] carry = new double[0];
        public MachineStatus status = MachineStatus.RecipeNotSelected;
    }
    public enum MachineStatus { Producing = 0, Idle, Disabled, MissingInputs, RecipeNotSelected, WaitingForUnlock }

    public sealed class ManufacturingState
    {
        public bool unlocked; public int extraSlots; public int nextMachineNumber = 1;
        public readonly List<Machine> machines = new List<Machine>();
        public readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();
        public readonly Dictionary<string, long> reserves = new Dictionary<string, long>();
        public int Rank(string id) { return upgrades.TryGetValue(id, out int r) ? r : 0; }
    }

    public sealed class ActiveResearch
    {
        public string nodeId; public int rank; public double elapsed, duration, paidMoney;
        public readonly List<Cost> paid = new List<Cost>();
    }

    public sealed class ResearchState
    {
        public bool unlocked;
        public readonly Dictionary<string, int> ranks = new Dictionary<string, int>();
        public readonly List<ActiveResearch> active = new List<ActiveResearch>();
        public readonly List<string> queue = new List<string>();
        public readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();
        public int Rank(string id) { return ranks.TryGetValue(id ?? "", out int r) ? r : 0; }
        public bool Has(string id) { return Rank(id) > 0; }
        public int Upgrade(string id) { return upgrades.TryGetValue(id, out int r) ? r : 0; }
    }

    public sealed class AutoFeature { public bool unlocked, enabled; public int rank; }

    public sealed class AutoRule
    {
        public string id; public string action = "keep";
        public int minRarity, maxRarity = 6, minLevel = 1, maxLevel = 9999; public double minRoll, maxRoll = 1d; public int category = -1; public bool enabled = true;
        public bool Matches(InfinityForge.Weapons.WeaponInstance w, int weaponCategory)
        {
            if (!enabled || w == null) return false;
            int r = (int)w.Rarity; double roll = InfinityForge.Weapons.WeaponRollQuality.Overall(w);
            return r >= minRarity && r <= maxRarity && w.ItemLevel >= minLevel && w.ItemLevel <= maxLevel && roll >= minRoll - 1e-9 && roll <= maxRoll + 1e-9 && (category < 0 || category == weaponCategory);
        }
    }

    public enum AutoTargetPriority { Nearest = 0, LowestHealth, HighestHealth, Elite, Rare, Special }

    public sealed class AutomationState
    {
        public bool globalEnabled = true;
        public readonly Dictionary<string, AutoFeature> features = new Dictionary<string, AutoFeature>();
        public readonly List<AutoRule> rules = new List<AutoRule>();
        public int collectMinRarity; public bool collectMaterials = true, collectWeapons = true;
        public int magnetCategories = 3;
        public AutoTargetPriority targetPriority;
        public AutoFeature Feature(string id) { if (!features.TryGetValue(id, out AutoFeature f)) { f = new AutoFeature(); features[id] = f; } return f; }
        public bool Active(string id) { return globalEnabled && features.TryGetValue(id, out AutoFeature f) && f.unlocked && f.enabled; }
    }

    public sealed class ActivityEntry { public double time; public string text; }

    // ------------------------------------------------------------------------------------------------ the hub

    /// <summary>
    /// Authoritative Phase 9 state and its single entry point. Lazily created stores (Enter Play Mode without a domain reload: static initialisers cannot be trusted).
    /// Every spend or grant goes through services in IndustryServices.cs / ProductionEngine.cs so a transaction can never happen twice or half-way.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class IndustryRuntime
    {
        private static MaterialStore materialsStore;
        private static HashSet<string> blueprintsStore;
        private static MiningState miningStore;
        private static ManufacturingState manufacturingStore;
        private static ResearchState researchStore;
        private static AutomationState automationStore;
        private static Dictionary<string, double> countersStore;
        private static List<ActivityEntry> logStore;
        private static long lastSettled;

        public static MaterialStore Materials { get { return materialsStore ?? (materialsStore = new MaterialStore()); } }
        public static HashSet<string> Blueprints { get { return blueprintsStore ?? (blueprintsStore = new HashSet<string>()); } }
        public static MiningState Mining { get { return miningStore ?? (miningStore = new MiningState()); } }
        public static ManufacturingState Manufacturing { get { return manufacturingStore ?? (manufacturingStore = new ManufacturingState()); } }
        public static ResearchState Research { get { return researchStore ?? (researchStore = new ResearchState()); } }
        public static AutomationState Automation { get { return automationStore ?? (automationStore = new AutomationState()); } }
        public static Dictionary<string, double> Counters { get { return countersStore ?? (countersStore = new Dictionary<string, double>()); } }
        public static List<ActivityEntry> Log { get { return logStore ?? (logStore = new List<ActivityEntry>()); } }
        public static long LastSettledUnix { get { return lastSettled; } set { lastSettled = value; } }

        public static event Action Changed;
        public static event Action<string> Toast;                        // short human message (UI shows it as a notification)
        public static event Action<string, string> Milestone;           // (kind, text): audio/visual feedback hook
        public static void RaiseChanged() { Changed?.Invoke(); }
        public static void RaiseToast(string text) { Toast?.Invoke(text); }
        public static void RaiseMilestone(string kind, string text) { Milestone?.Invoke(kind, text); }

        public static double Count(string key) { return Counters.TryGetValue(key, out double v) ? v : 0d; }
        public static void AddCount(string key, double amount) { if (amount > 0d && !double.IsNaN(amount) && !double.IsInfinity(amount)) Counters[key] = Count(key) + amount; }

        public static void AddLog(string text)
        {
            Log.Add(new ActivityEntry { time = Time.realtimeSinceStartupAsDouble, text = text });
            while (Log.Count > IndustryConfig.ActivityLogSize) Log.RemoveAt(0);
        }

        /// <summary>Dev tools set this so developer grants never count in lifetime statistics.</summary>
        public static bool SuppressStatistics;

        // ------------------------------------------------------------------------------------------------ requirements

        public static bool Check(Req r, out string text)
        {
            text = null;
            switch (r.kind)
            {
                case ReqKind.Skill:
                    {
                        SkillCatalog.TryGet(r.id, out SkillDefinition d);
                        int lv = d != null && d.Active ? ProgressionRuntime.Skills.Level(d) : 0;
                        text = (d != null ? d.Name : r.id) + " level " + r.level; return lv >= r.level;
                    }
                case ReqKind.Research: { ResearchNode n = ResearchCatalog.Get(r.id); text = "Research: " + (n != null ? n.name : r.id); return Research.Has(r.id); }
                case ReqKind.Blueprint: { BlueprintCatalog.TryGet(r.id, out BlueprintDef b); text = "Blueprint: " + (b != null ? b.name : r.id); return Blueprints.Contains(r.id); }
                case ReqKind.Arena: { WorldCatalog.TryArena(r.id, out ArenaData a); text = "Arena unlocked: " + (a != null ? a.name : r.id); return WorldRuntime.IsUnlocked(r.id); }
                case ReqKind.Boss: { BossCatalog.TryGet(r.id, out BossData b); text = "Defeat " + (b != null ? b.name : r.id); return WorldRuntime.IsBossDefeated(r.id); }
                case ReqKind.CharacterLevel: text = "Character level " + r.level; return ProgressionRuntime.CharacterLevelValue >= r.level;
                case ReqKind.Facility:
                    text = r.id == "mining" ? "Mining facility" : r.id == "manufacturing" ? "Manufacturing facility" : "Research Laboratory";
                    return r.id == "mining" ? Mining.unlocked : r.id == "manufacturing" ? Manufacturing.unlocked : Research.unlocked;
            }
            return false;
        }

        public static bool AllMet(IList<Req> reqs, out string firstMissing)
        {
            firstMissing = null;
            if (reqs == null) return true;
            for (int i = 0; i < reqs.Count; i++) if (!Check(reqs[i], out string t)) { firstMissing = t; return false; }
            return true;
        }

        // ------------------------------------------------------------------------------------------------ blueprints

        public static bool GrantBlueprint(string id, bool announce = true)
        {
            if (!BlueprintCatalog.TryGet(id, out BlueprintDef b) || !Blueprints.Add(id)) return false;       // a duplicate never pays twice
            if (announce) { RaiseToast("Blueprint unlocked: " + b.name); RaiseMilestone("blueprint", b.name); }
            Changed?.Invoke();
            return true;
        }

        public static void RefreshBlueprints(bool announce = true)
        {
            foreach (BlueprintDef b in BlueprintCatalog.All)
            {
                if (b.startsUnlocked) { Blueprints.Add(b.id); continue; }
                if (b.bossId != null && WorldRuntime.IsBossDefeated(b.bossId)) GrantBlueprint(b.id, announce);
                else if (b.researchId != null && Research.Has(b.researchId)) GrantBlueprint(b.id, announce);
            }
        }

        // ------------------------------------------------------------------------------------------------ facility capacity helpers

        public static int OfflineCapTier
        {
            get
            {
                if (Research.Has("at_remote_ops_5")) return 5;
                if (Research.Has("at_remote_ops_4")) return 4;
                if (Research.Has("at_remote_ops_3")) return 3;
                if (Research.Has("at_remote_ops_2")) return 2;
                if (Research.Has("at_remote_ops_1")) return 1;
                return 0;
            }
        }
        public static double OfflineCapSeconds { get { return IndustryConfig.OfflineCapTiersHours[OfflineCapTier] * 3600d; } }
        public static int ResearchStations { get { return 1 + Research.Rank("at_research_stations"); } }
        public static int MaxMiningSlots { get { return 12; } }
        public static int MiningSlots { get { return Mathf.Min(MaxMiningSlots, 1 + Mining.extraSlots); } }
        public static int MaxMachines { get { return 16 + 2 * Research.Rank("at_expanded_floorplan"); } }
        public static int MachineSlots { get { return Mathf.Min(MaxMachines, 3 + Manufacturing.extraSlots); } }

        // ------------------------------------------------------------------------------------------------ save

        public static SavedIndustry Export()
        {
            var s = new SavedIndustry { lastSettledUnix = lastSettled, materials = Materials.Export() };
            s.blueprints.AddRange(Blueprints);
            s.mining.unlocked = Mining.unlocked; s.mining.extraSlots = Mining.extraSlots;
            foreach (var kv in Mining.upgrades) s.mining.upgrades[kv.Key] = kv.Value;
            foreach (MiningOp o in Mining.ops) s.mining.ops.Add(new SavedMiningOp { depositId = o.depositId, drillTier = o.drillTier, lifetimeUnits = o.lifetimeUnits });
            s.manufacturing.unlocked = Manufacturing.unlocked; s.manufacturing.extraSlots = Manufacturing.extraSlots; s.manufacturing.nextMachineNumber = Manufacturing.nextMachineNumber;
            foreach (var kv in Manufacturing.upgrades) s.manufacturing.upgrades[kv.Key] = kv.Value;
            foreach (var kv in Manufacturing.reserves) s.manufacturing.reserves[kv.Key] = kv.Value;
            foreach (Machine m in Manufacturing.machines)
                s.manufacturing.machines.Add(new SavedMachine { id = m.id, type = m.type, recipeId = m.recipeId, tier = m.tier, priority = m.priority, enabled = m.enabled, active = m.active, progress = m.progress, lifetimeCycles = m.lifetimeCycles, carry = (double[])m.carry.Clone() });
            s.research.unlocked = Research.unlocked;
            foreach (var kv in Research.ranks) s.research.ranks[kv.Key] = kv.Value;
            foreach (var kv in Research.upgrades) s.research.upgrades[kv.Key] = kv.Value;
            s.research.queue.AddRange(Research.queue);
            foreach (ActiveResearch a in Research.active)
            {
                var sa = new SavedActiveResearch { nodeId = a.nodeId, rank = a.rank, elapsed = a.elapsed, duration = a.duration, paidMoney = a.paidMoney };
                foreach (Cost c in a.paid) sa.paid.Add(new SavedCost { id = c.id, amount = c.amount });
                s.research.active.Add(sa);
            }
            s.automation.globalEnabled = Automation.globalEnabled; s.automation.collectMinRarity = Automation.collectMinRarity; s.automation.collectMaterials = Automation.collectMaterials;
            s.automation.collectWeapons = Automation.collectWeapons; s.automation.magnetCategories = Automation.magnetCategories; s.automation.targetPriority = (int)Automation.targetPriority;
            foreach (var kv in Automation.features) s.automation.features[kv.Key] = new SavedAutoFeature { unlocked = kv.Value.unlocked, enabled = kv.Value.enabled, rank = kv.Value.rank };
            foreach (AutoRule r in Automation.rules) s.automation.rules.Add(new SavedAutoRule { id = r.id, action = r.action, minRarity = r.minRarity, maxRarity = r.maxRarity, minLevel = r.minLevel, maxLevel = r.maxLevel, minRoll = r.minRoll, maxRoll = r.maxRoll, category = r.category, enabled = r.enabled });
            foreach (var kv in Counters) s.counters[kv.Key] = kv.Value;
            return s;
        }

        public static void Import(SavedIndustry s)
        {
            Reset();
            if (s == null) { RefreshBlueprints(false); Changed?.Invoke(); return; }
            lastSettled = s.lastSettledUnix > 0L ? s.lastSettledUnix : 0L;
            Materials.Import(s.materials);
            if (s.blueprints != null) foreach (string b in s.blueprints) if (!string.IsNullOrEmpty(b)) Blueprints.Add(b);     // unknown ids are kept
            if (s.mining != null)
            {
                Mining.unlocked = s.mining.unlocked; Mining.extraSlots = Mathf.Max(0, s.mining.extraSlots);
                if (s.mining.upgrades != null) foreach (var kv in s.mining.upgrades) Mining.upgrades[kv.Key] = Mathf.Max(0, kv.Value);
                if (s.mining.ops != null) foreach (SavedMiningOp o in s.mining.ops) Mining.ops.Add(new MiningOp { depositId = o.depositId, drillTier = Mathf.Clamp(o.drillTier, 1, 4), lifetimeUnits = Sane(o.lifetimeUnits) });
            }
            if (s.manufacturing != null)
            {
                Manufacturing.unlocked = s.manufacturing.unlocked; Manufacturing.extraSlots = Mathf.Max(0, s.manufacturing.extraSlots); Manufacturing.nextMachineNumber = Mathf.Max(1, s.manufacturing.nextMachineNumber);
                if (s.manufacturing.upgrades != null) foreach (var kv in s.manufacturing.upgrades) Manufacturing.upgrades[kv.Key] = Mathf.Max(0, kv.Value);
                if (s.manufacturing.reserves != null) foreach (var kv in s.manufacturing.reserves) Manufacturing.reserves[kv.Key] = Math.Max(0L, kv.Value);
                if (s.manufacturing.machines != null)
                    foreach (SavedMachine m in s.manufacturing.machines)
                        if (m != null && !string.IsNullOrEmpty(m.id))
                            Manufacturing.machines.Add(new Machine { id = m.id, type = m.type, recipeId = m.recipeId, tier = Mathf.Clamp(m.tier, 1, 3), priority = m.priority, enabled = m.enabled, active = m.active, progress = Sane(m.progress), lifetimeCycles = Sane(m.lifetimeCycles), carry = m.carry ?? new double[0] });
            }
            if (s.research != null)
            {
                Research.unlocked = s.research.unlocked;
                if (s.research.ranks != null) foreach (var kv in s.research.ranks) Research.ranks[kv.Key] = Mathf.Max(0, kv.Value);     // completed research is never dropped, even for unknown ids
                if (s.research.upgrades != null) foreach (var kv in s.research.upgrades) Research.upgrades[kv.Key] = Mathf.Max(0, kv.Value);
                if (s.research.queue != null) foreach (string q in s.research.queue) Research.queue.Add(q);
                if (s.research.active != null)
                    foreach (SavedActiveResearch a in s.research.active)
                    {
                        var ar = new ActiveResearch { nodeId = a.nodeId, rank = a.rank, elapsed = Sane(a.elapsed), duration = Math.Max(1d, Sane(a.duration)), paidMoney = Sane(a.paidMoney) };
                        if (a.paid != null) foreach (SavedCost c in a.paid) ar.paid.Add(new Cost(c.id, Math.Max(0L, c.amount)));
                        Research.active.Add(ar);
                    }
            }
            if (s.automation != null)
            {
                Automation.globalEnabled = s.automation.globalEnabled; Automation.collectMinRarity = Mathf.Clamp(s.automation.collectMinRarity, 0, 6); Automation.collectMaterials = s.automation.collectMaterials;
                Automation.collectWeapons = s.automation.collectWeapons; Automation.magnetCategories = s.automation.magnetCategories; Automation.targetPriority = (AutoTargetPriority)Mathf.Clamp(s.automation.targetPriority, 0, 5);
                if (s.automation.features != null) foreach (var kv in s.automation.features) Automation.features[kv.Key] = new AutoFeature { unlocked = kv.Value.unlocked, enabled = kv.Value.enabled, rank = Mathf.Max(0, kv.Value.rank) };
                if (s.automation.rules != null) foreach (SavedAutoRule r in s.automation.rules) Automation.rules.Add(new AutoRule { id = r.id, action = r.action, minRarity = r.minRarity, maxRarity = r.maxRarity, minLevel = r.minLevel, maxLevel = r.maxLevel, minRoll = r.minRoll, maxRoll = r.maxRoll, category = r.category, enabled = r.enabled });
            }
            if (s.counters != null) foreach (var kv in s.counters) Counters[kv.Key] = Sane(kv.Value);
            RefreshBlueprints(false);
            Changed?.Invoke();
        }

        public static void Reset()
        {
            Materials.Clear(); Blueprints.Clear();
            miningStore = new MiningState(); manufacturingStore = new ManufacturingState(); researchStore = new ResearchState(); automationStore = new AutomationState();
            Counters.Clear(); Log.Clear(); lastSettled = 0L; IndustryRates.Clear();
            ProgressionRuntime.Stats.Invalidate();
        }

        private static double Sane(double v) { return double.IsNaN(v) || double.IsInfinity(v) || v < 0d || v > IndustryConfig.SaveSanityMax ? 0d : v; }
    }
}
