using System;
using System.Collections.Generic;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Utilities;

namespace InfinityForge.Extended
{
    /// <summary>
    /// Armour and accessories the player owns (inventory list + eight equipped slots). Shares ONE capacity with the weapon inventory (WeaponInventory.ExtraCountSource),
    /// shares the id-keyed ItemLocks, and is the stat engine provider for Armor, Accessory and SetBonus sources. Weapons stay in WeaponInventory/EquipmentSlots.
    /// Each instance is in exactly ONE place: the list, or one equipped slot.
    /// </summary>
    public sealed class GearStore : IBonusProvider
    {
        private readonly List<GearInstance> items = new List<GearInstance>();
        private readonly GearInstance[] equipped = new GearInstance[10];
        private WeaponInventory weapons;
        private ItemLocks locks;

        public event Action Changed;
        public IReadOnlyList<GearInstance> Items { get { return items; } }
        public int Count { get { return items.Count; } }
        public ItemLocks Locks { get { return locks; } }

        public void Bind(WeaponInventory inventory, ItemLocks sharedLocks)
        {
            weapons = inventory; locks = sharedLocks;
            if (weapons != null) weapons.ExtraCountSource = () => items.Count;
        }

        public bool IsFull { get { return weapons != null ? weapons.TotalUsed >= weapons.Capacity : items.Count >= 50; } }
        public int Capacity { get { return weapons != null ? weapons.Capacity : 50; } }
        public int Used { get { return weapons != null ? weapons.TotalUsed : items.Count; } }

        public GearInstance Equipped(GearSlot slot) { int i = (int)slot; return i >= 0 && i < equipped.Length ? equipped[i] : null; }

        public GearSlot SlotOf(string id) { for (int i = 2; i < equipped.Length; i++) if (equipped[i] != null && equipped[i].Id == id) return (GearSlot)i; return GearSlot.Helmet; }

        public GearInstance Find(string id)
        {
            if (id == null) return null;
            for (int i = 0; i < items.Count; i++) if (items[i].Id == id) return items[i];
            for (int i = 0; i < equipped.Length; i++) if (equipped[i] != null && equipped[i].Id == id) return equipped[i];
            return null;
        }

        public bool IsEquipped(string id) { for (int i = 0; i < equipped.Length; i++) if (equipped[i] != null && equipped[i].Id == id) return true; return false; }
        public bool IsLocked(string id) { return locks != null && locks.IsLocked(id); }

        public static GearSlot SlotFor(GearType t)
        {
            switch (t)
            {
                case GearType.Helmet: return GearSlot.Helmet;
                case GearType.Chestplate: return GearSlot.Chestplate;
                case GearType.Gloves: return GearSlot.Gloves;
                case GearType.Leggings: return GearSlot.Leggings;
                case GearType.Boots: return GearSlot.Boots;
                case GearType.Amulet: return GearSlot.Amulet;
                default: return GearSlot.Ring1;
            }
        }

        public static bool Fits(GearType t, GearSlot s)
        {
            if (t == GearType.Ring) return s == GearSlot.Ring1 || s == GearSlot.Ring2;
            return SlotFor(t) == s;
        }

        public bool TryAdd(GearInstance g)
        {
            if (g == null || IsFull || Find(g.Id) != null) return false;
            items.Add(g); Changed?.Invoke(); return true;
        }

        /// <summary>Restores an item from a save without the capacity check (a saved game may exceed capacity if capacity rules changed; nothing is dropped).</summary>
        public bool RestoreToInventory(GearInstance g)
        {
            if (g == null || Find(g.Id) != null) return false;
            items.Add(g); return true;
        }

        public bool RestoreEquipped(GearInstance g, GearSlot slot)
        {
            if (g == null || Find(g.Id) != null || equipped[(int)slot] != null || !Fits(g.Type, slot)) return false;
            equipped[(int)slot] = g; return true;
        }

        public void NotifyRestored() { Invalidate(); Changed?.Invoke(); }

        public bool Remove(string id)
        {
            for (int i = 0; i < items.Count; i++) if (items[i].Id == id) { items.RemoveAt(i); Changed?.Invoke(); return true; }
            return false;
        }

        /// <summary>Equip from the inventory. Rings go to the first free ring slot (else replace Ring 1). The replaced piece returns to the inventory list.</summary>
        public bool TryEquip(string id, GearSlot? wanted, out string reason)
        {
            reason = null;
            GearInstance g = null; int idx = -1;
            for (int i = 0; i < items.Count; i++) if (items[i].Id == id) { g = items[i]; idx = i; break; }
            if (g == null) { reason = "That item is not in your inventory."; return false; }
            GearSlot slot = wanted ?? SlotFor(g.Type);
            if (g.Type == GearType.Ring && wanted == null) slot = equipped[(int)GearSlot.Ring1] == null ? GearSlot.Ring1 : (equipped[(int)GearSlot.Ring2] == null ? GearSlot.Ring2 : GearSlot.Ring1);
            if (!Fits(g.Type, slot)) { reason = "That item does not fit this slot."; return false; }
            GearInstance previous = equipped[(int)slot];
            items.RemoveAt(idx);
            if (previous != null) items.Add(previous);
            equipped[(int)slot] = g;
            Invalidate(); Changed?.Invoke(); return true;
        }

        public bool TryUnequip(GearSlot slot, out string reason)
        {
            reason = null;
            GearInstance g = equipped[(int)slot];
            if (g == null) { reason = "Nothing equipped."; return false; }
            if (IsFull) { reason = "Your inventory is full."; return false; }
            equipped[(int)slot] = null; items.Add(g);
            Invalidate(); Changed?.Invoke(); return true;
        }

        public void Clear()
        {
            items.Clear(); Array.Clear(equipped, 0, equipped.Length); Invalidate(); Changed?.Invoke();
        }

        /// <summary>Called after an equipped piece's enhancement rank changed.</summary>
        public void NotifyItemChanged() { Invalidate(); Changed?.Invoke(); }

        private static void Invalidate() { ProgressionRuntime.NotifyBonusesChanged(); }

        // ---------------------------------------------------------------------------------------------------------- sets

        public int SetPieces(string setId)
        {
            int n = 0;
            for (int i = 0; i < equipped.Length; i++) if (equipped[i] != null && equipped[i].SetId == setId) n++;
            return n;
        }

        public void ActiveSets(List<KeyValuePair<GearSetDef, int>> into)
        {
            into.Clear();
            foreach (GearSetDef s in GearCatalog.Sets) { int n = SetPieces(s.id); if (n > 0) into.Add(new KeyValuePair<GearSetDef, int>(s, n)); }
        }

        /// <summary>How many of this set's distinct pieces the player has ever owned right now (inventory + equipped).</summary>
        public int OwnedSetPieces(string setId)
        {
            var seen = new HashSet<string>();
            foreach (GearInstance g in items) if (g.SetId == setId) seen.Add(g.DefinitionId);
            foreach (GearInstance g in equipped) if (g != null && g.SetId == setId) seen.Add(g.DefinitionId);
            return seen.Count;
        }

        // ---------------------------------------------------------------------------------------------------------- stat engine

        public void Collect(List<StatBonus> into)
        {
            var sums = new Dictionary<long, double>();
            var names = new Dictionary<long, string>();
            for (int s = 0; s < equipped.Length; s++)
            {
                GearInstance g = equipped[s];
                if (g == null) continue;
                BonusSource src = GearCatalog.IsArmor(g.Type) ? BonusSource.Armor : BonusSource.Accessory;
                for (int i = 0; i < g.Lines.Length; i++)
                {
                    GearLine l = g.Lines[i];
                    double v = g.LineValue(i);
                    if (v == 0d || double.IsNaN(v)) continue;
                    if (l.kind == BonusKind.Flat || l.kind == BonusKind.Multiplier) { into.Add(new StatBonus(l.stat, l.kind, v, src, g.DisplayName)); continue; }
                    long key = ((long)(int)src << 24) | ((long)(int)l.stat << 8) | (long)(int)l.kind;
                    sums.TryGetValue(key, out double cur); sums[key] = cur + v;
                    names[key] = src == BonusSource.Armor ? "Armour" : "Accessories";
                }
            }
            foreach (var kv in sums)
            {
                var src = (BonusSource)(int)(kv.Key >> 24);
                var stat = (StatId)(int)((kv.Key >> 8) & 0xFFFF);
                var kind = (BonusKind)(int)(kv.Key & 0xFF);
                double cap = GearConfig.AdditiveCap(src, stat);
                double v = Math.Max(-0.5d, Math.Min(cap, kv.Value));
                into.Add(new StatBonus(stat, kind, v, src, names[kv.Key]));
            }
            // set bonuses: each threshold <= equipped piece count is active
            var setSums = new Dictionary<long, double>();
            foreach (GearSetDef set in GearCatalog.Sets)
            {
                int n = SetPieces(set.id);
                if (n < 2) continue;
                foreach (SetBonusDef b in set.bonuses)
                {
                    if (n < b.pieces) continue;
                    foreach (BonusSpec spec in b.bonuses)
                    {
                        if (spec.kind == BonusKind.Flat) { into.Add(new StatBonus(spec.stat, spec.kind, spec.value, BonusSource.SetBonus, set.name + " (" + b.pieces + ")")); continue; }
                        long key = ((long)(int)spec.stat << 8) | (long)(int)spec.kind;
                        setSums.TryGetValue(key, out double cur); setSums[key] = cur + spec.value;
                    }
                }
            }
            foreach (var kv in setSums)
            {
                var stat = (StatId)(int)((kv.Key >> 8) & 0xFFFF); var kind = (BonusKind)(int)(kv.Key & 0xFF);
                into.Add(new StatBonus(stat, kind, Math.Min(kv.Value, GearConfig.AdditiveCap(BonusSource.SetBonus, stat)), BonusSource.SetBonus, "Set bonuses"));
            }
        }

        // ---------------------------------------------------------------------------------------------------------- selling / salvage / enhancement (pure rules; callers pay)

        public string ProtectionReason(GearInstance g)
        {
            if (g == null) return "Missing item.";
            if (IsEquipped(g.Id)) return "Equipped";
            if (IsLocked(g.Id)) return "Locked";
            return null;
        }

        public static void SalvageYield(GearInstance g, out string materialId, out long amount, out double refundMoney)
        {
            materialId = (int)g.Rarity >= 5 ? "refined_crystal" : (int)g.Rarity >= 3 ? "steel_ingot" : "metal_scrap";
            long baseAmt = (int)g.Rarity >= 5 ? 1 + (int)g.Rarity - 5 : (int)g.Rarity >= 3 ? 2 + (int)g.Rarity : 3 + (int)g.Rarity * 2;
            amount = Math.Max(1L, baseAmt + g.ItemLevel / 20);
            // enhancement refund: part of the money invested comes back as scrap value, never more than was spent
            double invested = 0d; for (int r = 1; r <= g.EnhancementRank; r++) invested += GearMath.EnhanceMoney(g.Rarity, r);
            refundMoney = invested * GearConfig.EnhancementSalvageRefund;
        }
    }
}
