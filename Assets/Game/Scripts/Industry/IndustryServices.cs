using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Saving;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;

namespace InfinityForge.Industry
{
    /// <summary>Finds the scene objects the industry services act on. Resolved lazily (nothing is cached across play sessions that could be stale).</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class IndustryContext
    {
        private static PlayerInventory inv; private static PlayerEquipment eq; private static PlayerShootingRange range; private static GameSaveController save;
        public static PlayerInventory Inventory { get { if (inv == null) inv = UnityEngine.Object.FindAnyObjectByType<PlayerInventory>(); return inv; } }
        public static PlayerEquipment Equipment { get { if (eq == null) eq = UnityEngine.Object.FindAnyObjectByType<PlayerEquipment>(); return eq; } }
        public static PlayerShootingRange Range { get { if (range == null) range = UnityEngine.Object.FindAnyObjectByType<PlayerShootingRange>(); return range; } }
        public static GameSaveController Save { get { if (save == null) save = UnityEngine.Object.FindAnyObjectByType<GameSaveController>(); return save; } }
        public static double Money { get { return ProgressionRuntime.Money != null ? ProgressionRuntime.Money.Balance : 0d; } }

        /// <summary>Why this weapon may not be salvaged (or null when it may). Equipped, robot-assigned, locked and missing items are always protected.</summary>
        public static string ProtectionReason(WeaponInstance w)
        {
            if (w == null || Inventory == null || Inventory.Inventory.Find(w.Id) == null) return "Not in the inventory";
            if (Equipment != null && Equipment.Slots != null && Equipment.Slots.PrimaryWeapon != null && Equipment.Slots.PrimaryWeapon.Id == w.Id) return "Equipped";
            if (Inventory.Locks.IsLocked(w.Id)) return "Locked";
            if (Range != null && Range.Facility != null && Range.Facility.FindRobotWithWeapon(w.Id) != null) return "Assigned to a robot";
            return null;
        }

        public static int CategoryOf(WeaponInstance w)
        {
            if (w == null || Equipment == null || Equipment.Catalog == null) return -1;
            return Equipment.Catalog.TryGetDefinition(w.DefinitionId, out WeaponDefinition d) ? (int)d.category : -1;
        }

        /// <summary>Atomic payment: nothing is taken unless money AND every material can be paid.</summary>
        public static bool Pay(double money, IList<Cost> costs, long multiplier = 1L)
        {
            var wallet = ProgressionRuntime.Money;
            if (wallet == null || double.IsNaN(money) || money < 0d) return false;
            double total = money * multiplier;
            if (!wallet.CanAfford(total) || !IndustryRuntime.Materials.CanAfford(costs, multiplier)) return false;
            if (total > 0d && !wallet.TrySpend(total)) return false;
            IndustryRuntime.Materials.TrySpend(costs, multiplier);
            return true;
        }

        public static bool CanPay(double money, IList<Cost> costs, long multiplier = 1L)
        {
            var wallet = ProgressionRuntime.Money;
            return wallet != null && money >= 0d && wallet.CanAfford(money * multiplier) && IndustryRuntime.Materials.CanAfford(costs, multiplier);
        }

        public static double Stat(StatId id) { return ProgressionRuntime.Stats.Get(id); }
        public static int SkillLevel(string id) { return SkillCatalog.TryGet(id, out SkillDefinition d) && d.Active ? ProgressionRuntime.Skills.Level(d) : 0; }
    }

    // ------------------------------------------------------------------------------------------------ salvage

    public sealed class SalvagePreview
    {
        public int count; public readonly List<KeyValuePair<string, double>> yields = new List<KeyValuePair<string, double>>();
        public readonly List<string> skipped = new List<string>(); public int epicOrBetter; public bool hasProtectedSelection;
        public double Yield(string id) { double v = 0d; for (int i = 0; i < yields.Count; i++) if (yields[i].Key == id) v += yields[i].Value; return v; }
    }

    public static class SalvageService
    {
        public static double YieldMultiplier { get { return Math.Max(0d, IndustryContext.Stat(StatId.SalvageYield)); } }

        /// <summary>Exact yield of ONE weapon after bonuses (what Salvage will really grant). Used by both the preview and the transaction, so they cannot disagree.</summary>
        public static void YieldOf(WeaponInstance w, List<KeyValuePair<string, double>> into)
        {
            var raw = new List<KeyValuePair<string, double>>(); SalvageMath.BaseYield(w, raw);
            double m = YieldMultiplier; into.Clear();
            for (int i = 0; i < raw.Count; i++) into.Add(new KeyValuePair<string, double>(raw[i].Key, raw[i].Value * m));
        }

        public static SalvagePreview Preview(IList<string> ids)
        {
            var p = new SalvagePreview(); var seen = new HashSet<string>(); var one = new List<KeyValuePair<string, double>>(); var sums = new Dictionary<string, double>();
            if (ids == null || IndustryContext.Inventory == null) return p;
            for (int i = 0; i < ids.Count; i++)
            {
                if (!seen.Add(ids[i])) continue;
                WeaponInstance w = IndustryContext.Inventory.Inventory.Find(ids[i]);
                string why = IndustryContext.ProtectionReason(w);
                if (why != null) { p.hasProtectedSelection = true; p.skipped.Add((w != null ? w.DefinitionId : ids[i]) + ": " + why); continue; }
                p.count++; if (w.Rarity >= Rarity.Epic) p.epicOrBetter++;
                YieldOf(w, one);
                for (int k = 0; k < one.Count; k++) { sums.TryGetValue(one[k].Key, out double v); sums[one[k].Key] = v + one[k].Value; }
            }
            foreach (var kv in sums) p.yields.Add(kv);
            p.yields.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return p;
        }

        /// <summary>Salvages every eligible id in one atomic step. Safe against double clicks: an id that is already gone is skipped and nothing is paid for it.</summary>
        public static SalvagePreview TrySalvage(IList<string> ids, bool automated = false)
        {
            var done = new SalvagePreview();
            if (ids == null || IndustryContext.Inventory == null) return done;
            var one = new List<KeyValuePair<string, double>>(); var sums = new Dictionary<string, double>(); var seen = new HashSet<string>();
            double xp = 0d;
            for (int i = 0; i < ids.Count; i++)
            {
                if (!seen.Add(ids[i])) continue;
                WeaponInstance w = IndustryContext.Inventory.Inventory.Find(ids[i]);
                if (IndustryContext.ProtectionReason(w) != null) continue;
                YieldOf(w, one);
                if (!IndustryContext.Inventory.Inventory.Remove(w.Id)) continue;       // it vanished between the check and now: pay nothing for it
                done.count++; if (w.Rarity >= Rarity.Epic) done.epicOrBetter++;
                for (int k = 0; k < one.Count; k++) { sums.TryGetValue(one[k].Key, out double v); sums[one[k].Key] = v + one[k].Value; }
                xp += 6d * (1d + (int)w.Rarity);
            }
            if (done.count == 0) return done;
            foreach (var kv in sums) { IndustryRuntime.Materials.Add(kv.Key, kv.Value, MaterialSource.Salvage); done.yields.Add(kv); }
            if (!IndustryRuntime.SuppressStatistics)
            {
                IndustryRuntime.AddCount(automated ? "auto_salvaged" : "salvaged_weapons", done.count);
                if (automated) IndustryRuntime.AddCount("salvaged_weapons", done.count);
                ProgressionRuntime.GrantSkillXp("salvaging", xp, done.count);
            }
            IndustryRuntime.RaiseChanged();
            return done;
        }
    }

    // ------------------------------------------------------------------------------------------------ crafting

    public sealed class CraftCheck
    {
        public bool canCraft; public string blocker;
        public readonly List<Cost> costs = new List<Cost>();       // PER UNIT, after discounts
        public double money;                                       // per unit
        public long maxAffordable; public readonly List<string> unmetRequirements = new List<string>();
        public double discount;
    }

    public static class CraftService
    {
        public static double Discount { get { return Math.Min(IndustryConfig.MaxCraftDiscount, Math.Max(0d, IndustryContext.Stat(StatId.CraftingEfficiency))); } }

        public static int MaxItemLevel
        {
            get
            {
                int best = 1;
                foreach (ArenaData a in WorldCatalog.Arenas) if (WorldRuntime.IsUnlocked(a.id)) best = Math.Max(best, a.itemLevelMax);
                return best;
            }
        }

        public static CraftCheck Evaluate(RecipeDef r, long quantity = 1L)
        {
            var c = new CraftCheck { discount = Discount };
            c.money = Math.Round(r.money * (1d - c.discount));
            foreach (Cost k in r.inputs) c.costs.Add(new Cost(k.id, k.amount <= 0L ? 0L : Math.Max(1L, (long)Math.Ceiling(k.amount * (1d - c.discount) - 1e-9))));
            foreach (Req q in r.requirements) if (!IndustryRuntime.Check(q, out string t)) c.unmetRequirements.Add(t);
            c.maxAffordable = IndustryRuntime.Materials.MaxAffordable(c.costs);
            if (c.money > 0d) c.maxAffordable = Math.Min(c.maxAffordable, (long)Math.Floor(IndustryContext.Money / c.money));
            if (r.weaponCategory.HasValue && IndustryContext.Inventory != null)
                c.maxAffordable = Math.Min(c.maxAffordable, Math.Max(0, IndustryContext.Inventory.Inventory.Capacity - IndustryContext.Inventory.Inventory.Count));
            if (c.unmetRequirements.Count > 0) c.blocker = "Requires " + c.unmetRequirements[0];
            else if (quantity < 1L) c.blocker = "Choose a quantity";
            else if (r.weaponCategory.HasValue && IndustryContext.Inventory != null && IndustryContext.Inventory.Inventory.Capacity - IndustryContext.Inventory.Inventory.Count < quantity) c.blocker = "Not enough inventory space";
            else if (!IndustryRuntime.Materials.CanAfford(c.costs, quantity)) c.blocker = "Missing materials";
            else if (!ProgressionRuntime.Money.CanAfford(c.money * quantity)) c.blocker = "Not enough money";
            c.canCraft = c.blocker == null;
            return c;
        }

        /// <summary>Crafts <paramref name="quantity"/> items atomically (all or nothing). Manual crafting is immediate and can never fail by chance.</summary>
        public static bool TryCraft(RecipeDef r, long quantity, int itemLevel, out string message)
        {
            message = null;
            if (r == null || r.kind != RecipeKind.Manual) { message = "Not a crafting recipe"; return false; }
            CraftCheck c = Evaluate(r, quantity);
            if (!c.canCraft) { message = c.blocker; return false; }
            var inv = IndustryContext.Inventory; WeaponGenerator gen = null; WeaponDefinition def = null;
            if (r.weaponCategory.HasValue)
            {
                if (inv == null) { message = "No inventory"; return false; }
                var catalog = IndustryContext.Equipment != null ? IndustryContext.Equipment.Catalog : inv.Catalog;
                if (catalog == null || catalog.generationConfig == null) { message = "No weapon catalog"; return false; }
                foreach (WeaponDefinition d in catalog.definitions) if (d != null && d.category == r.weaponCategory.Value) { def = d; break; }
                if (def == null) { message = "This weapon type is not in the catalog"; return false; }
                gen = new WeaponGenerator(catalog.generationConfig, new SystemRandomSource());
                itemLevel = Mathf.Clamp(itemLevel, 1, Math.Min(MaxItemLevel, catalog.generationConfig.maxItemLevel));
            }
            if (!IndustryContext.Pay(c.money, c.costs, quantity)) { message = "Could not pay"; return false; }       // atomic: paid fully or not at all
            if (gen != null)
            {
                for (long i = 0; i < quantity; i++)
                {
                    WeaponInstance w = gen.Generate(def, r.weaponRarity, itemLevel);       // new unique id, rolled damage and fire rate, enhancement 0, not locked
                    if (!inv.Inventory.TryAdd(w)) break;   // unreachable: capacity was verified
                }
            }
            else foreach (Cost o in r.outputs) IndustryRuntime.Materials.Add(o.id, o.amount * quantity, MaterialSource.Crafting);
            if (!IndustryRuntime.SuppressStatistics)
            {
                IndustryRuntime.AddCount(r.weaponCategory.HasValue ? "crafted_weapons" : "converted_fragments", quantity);
                ProgressionRuntime.GrantSkillXp("crafting", quantity * 10d * (1d + (int)r.weaponRarity), quantity);
            }
            IndustryRuntime.RaiseMilestone("craft", r.name);
            IndustryRuntime.RaiseChanged();
            message = "Crafted " + quantity + " x " + r.name;
            return true;
        }
    }

    // ------------------------------------------------------------------------------------------------ enhancement

    public sealed class EnhancePreview
    {
        public WeaponInstance weapon; public int rank, nextRank; public bool atCap, canEnhance; public string blocker;
        public readonly List<Cost> costs = new List<Cost>(); public double money;
        public double damageNow, damageNext, dpsNow, dpsNext;
    }

    public static class EnhanceService
    {
        public static double Discount { get { return Math.Min(IndustryConfig.MaxEnhanceDiscount, Math.Max(0d, IndustryContext.Stat(StatId.EnhancementEfficiency))); } }

        public static EnhancePreview Preview(WeaponInstance w)
        {
            var p = new EnhancePreview { weapon = w };
            if (w == null) { p.blocker = "No weapon"; return p; }
            p.rank = w.EnhancementRank; p.nextRank = p.rank + 1; p.atCap = p.rank >= IndustryConfig.EnhancementCap;
            p.damageNow = w.Damage; p.dpsNow = w.Damage * w.ShotsPerSecond;
            if (p.atCap) { p.blocker = "Maximum rank"; return p; }
            p.damageNext = w.BaseDamage * EnhancementMath.DamageMultiplier(p.nextRank); p.dpsNext = p.damageNext * w.ShotsPerSecond;
            var raw = new List<Cost>(); EnhancementMath.CostFor(w.Rarity, p.nextRank, raw, out double m);
            double d = Discount; p.money = Math.Round(m * (1d - d));
            foreach (Cost c in raw) p.costs.Add(new Cost(c.id, Math.Max(1L, (long)Math.Ceiling(c.amount * (1d - d) - 1e-9))));
            int smith = EnhancementMath.SmithingLevelFor(p.nextRank); string rs = EnhancementMath.ResearchFor(p.nextRank);
            if (smith > 0 && IndustryContext.SkillLevel("smithing") < smith) p.blocker = "Requires Smithing level " + smith;
            else if (rs != null && !IndustryRuntime.Research.Has(rs)) p.blocker = "Requires research: " + ResearchCatalog.Get(rs).name;
            else if (!IndustryRuntime.Materials.CanAfford(p.costs)) p.blocker = "Missing materials";
            else if (!ProgressionRuntime.Money.CanAfford(p.money)) p.blocker = "Not enough money";
            p.canEnhance = p.blocker == null;
            return p;
        }

        /// <summary>Raises the rank of the exact weapon instance by one. No failure, no destruction, no downgrade. A weapon on a robot is settled first so past income is paid at the old strength.</summary>
        public static bool TryEnhance(WeaponInstance w, out string message)
        {
            message = null;
            EnhancePreview p = Preview(w);
            if (!p.canEnhance) { message = p.blocker; return false; }
            var range = IndustryContext.Range; bool onRobot = range != null && range.Facility != null && range.Facility.FindRobotWithWeapon(w.Id) != null;
            if (onRobot) { range.FlushProduction(); range.Facility.NotifyExternalBonusesChanged(); }     // settle the time so far at the OLD damage
            if (!IndustryContext.Pay(p.money, p.costs)) { message = "Could not pay"; return false; }
            w.SetEnhancementRank(p.nextRank);
            if (onRobot) range.Facility.NotifyExternalBonusesChanged();                              // new rate from now on
            var eq = IndustryContext.Equipment; if (eq != null && eq.Weapon != null && eq.Weapon.Id == w.Id) eq.RefreshStats();
            if (!IndustryRuntime.SuppressStatistics) { IndustryRuntime.AddCount("enhancements", 1); ProgressionRuntime.GrantSkillXp("smithing", 15d * p.nextRank, 1d); }
            IndustryRuntime.RaiseMilestone("enhance", "+" + p.nextRank);
            IndustryRuntime.RaiseChanged();
            message = "Enhanced to +" + p.nextRank;
            return true;
        }
    }
}
