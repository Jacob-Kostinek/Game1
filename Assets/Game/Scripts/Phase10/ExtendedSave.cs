using System;
using System.Collections.Generic;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Saving;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Extended
{
    // Save format of the Phase 10 section (SaveData.extended, save version 7). Plain data for Newtonsoft. Unknown ids are kept and written back.

    [Serializable] public sealed class SavedGearLine { public int stat; public int kind; public double value; }
    [Serializable] public sealed class SavedGear { public string id, definitionId; public int rarity, itemLevel, rank; public double roll; public List<SavedGearLine> lines = new List<SavedGearLine>(); public int slot = -1; }
    [Serializable] public sealed class SavedPet { public string id, speciesId; public int level = 1, enhancement, evolution; public double xp; public bool active; }
    [Serializable] public sealed class SavedActiveConsumable { public string id; public double remaining; }
    [Serializable] public sealed class SavedChallengeRecord { public double best; public int attempts, completions, clearedMask; }

    [Serializable]
    public sealed class SavedExtended
    {
        public int version = 1;
        /// <summary>True when this section was created by the v6 -> v7 migration: achievements, mastery and collections are then initialised silently from the reliable historical statistics (no rewards are paid).</summary>
        public bool legacyInit;
        public List<SavedGear> gear = new List<SavedGear>();            // inventory (slot -1) and equipped pieces (slot = GearSlot)
        public List<SavedGear> unknownGear = new List<SavedGear>();
        public SavedWeapon secondaryWeapon; public bool secondaryActive;
        public List<SavedWeapon> unknownWeapons = new List<SavedWeapon>();
        public List<string> lockedGearIds = new List<string>();
        public List<SavedPet> pets = new List<SavedPet>(); public List<SavedPet> unknownPets = new List<SavedPet>();
        public List<string> petsDiscovered = new List<string>(); public long petEssence;
        [SerializeField] public Dictionary<string, int> masteryAnnounced = new Dictionary<string, int>();
        public List<string> collectionKeys = new List<string>();
        [SerializeField] public Dictionary<string, int> collectionClaimed = new Dictionary<string, int>();
        public List<string> achievements = new List<string>(); public List<string> recentAchievements = new List<string>();
        public List<string> titles = new List<string>(); public string selectedTitle;
        [SerializeField] public Dictionary<string, double> counters = new Dictionary<string, double>();
        [SerializeField] public Dictionary<string, int> shopPurchases = new Dictionary<string, int>(); public int expansions;
        [SerializeField] public Dictionary<string, long> consumables = new Dictionary<string, long>(); public List<SavedActiveConsumable> activeConsumables = new List<SavedActiveConsumable>();
        [SerializeField] public Dictionary<string, SavedChallengeRecord> challenges = new Dictionary<string, SavedChallengeRecord>();
        public List<string> endgame = new List<string>();
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ExtendedSave
    {
        private static List<SavedGear> unknownGearStore; private static List<SavedPet> unknownPetsStore; private static List<SavedWeapon> unknownWeaponsStore; private static List<string> unknownTitlesStore;
        private static List<SavedGear> UnknownGear { get { return unknownGearStore ?? (unknownGearStore = new List<SavedGear>()); } }
        private static List<SavedPet> UnknownPets { get { return unknownPetsStore ?? (unknownPetsStore = new List<SavedPet>()); } }
        private static List<SavedWeapon> UnknownWeapons { get { return unknownWeaponsStore ?? (unknownWeaponsStore = new List<SavedWeapon>()); } }
        private static List<string> UnknownTitles { get { return unknownTitlesStore ?? (unknownTitlesStore = new List<string>()); } }

        public static SavedExtended Export()
        {
            var s = new SavedExtended { legacyInit = false };
            GearStore g = ExtendedRuntime.Gear;
            foreach (GearInstance i in g.Items) s.gear.Add(ToSaved(i, -1));
            for (int slot = 2; slot < 10; slot++) { GearInstance e = g.Equipped((GearSlot)slot); if (e != null) s.gear.Add(ToSaved(e, slot)); }
            s.unknownGear.AddRange(UnknownGear);
            PlayerEquipment eq = ExtendedRuntime.Equipment;
            if (eq != null && eq.Slots != null) { s.secondaryWeapon = eq.Slots.SecondaryWeapon != null ? WeaponSaveMapper.ToSaved(eq.Slots.SecondaryWeapon) : null; s.secondaryActive = eq.Slots.SecondaryActive; }
            s.unknownWeapons.AddRange(UnknownWeapons);
            if (g.Locks != null) foreach (string id in g.Locks.LockedIds) if (g.Find(id) != null) s.lockedGearIds.Add(id);
            PetState p = ExtendedRuntime.Pets;
            foreach (PetInstance pi in p.Pets) s.pets.Add(new SavedPet { id = pi.id, speciesId = pi.speciesId, level = pi.level, xp = pi.xp, enhancement = pi.enhancement, evolution = pi.evolution, active = p.IsActive(pi.id) });
            s.unknownPets.AddRange(UnknownPets);
            foreach (PetDef d in PetCatalog.All) if (p.IsDiscovered(d.id)) s.petsDiscovered.Add(d.id);
            s.petEssence = p.Essence;
            foreach (var kv in ExtendedRuntime.Mastery.Announced) s.masteryAnnounced[kv.Key] = kv.Value;
            foreach (string k in ExtendedRuntime.Collections.Keys) s.collectionKeys.Add(k);
            foreach (CollectionCategory c in ExtendedRuntime.Collections.Categories) s.collectionClaimed[c.id] = ExtendedRuntime.Collections.Claimed(c.id);
            foreach (string a in ExtendedRuntime.Achievements.UnlockedIds) s.achievements.Add(a);
            s.recentAchievements.AddRange(ExtendedRuntime.Achievements.Recent);
            foreach (string t in ExtendedRuntime.Titles.UnlockedIds) s.titles.Add(t);
            s.titles.AddRange(UnknownTitles);
            s.selectedTitle = ExtendedRuntime.Titles.Selected;
            foreach (var kv in ExtendedRuntime.Lifetime) s.counters[kv.Key] = kv.Value;
            foreach (var kv in ExtendedRuntime.Shop.Purchases) s.shopPurchases[kv.Key] = kv.Value;
            s.expansions = ExtendedRuntime.Shop.Expansions;
            foreach (var kv in ExtendedRuntime.Consumables.Owned) if (kv.Value > 0) s.consumables[kv.Key] = kv.Value;
            foreach (ActiveConsumable a in ExtendedRuntime.Consumables.Active) s.activeConsumables.Add(new SavedActiveConsumable { id = a.id, remaining = a.remaining });
            foreach (var kv in ChallengeRuntime.Records) s.challenges[kv.Key] = new SavedChallengeRecord { best = kv.Value.best, attempts = kv.Value.attempts, completions = kv.Value.completions, clearedMask = kv.Value.clearedMask };
            foreach (string e in ExtendedRuntime.Endgame.DoneIds) s.endgame.Add(e);
            return s;
        }

        private static SavedGear ToSaved(GearInstance g, int slot)
        {
            var s = new SavedGear { id = g.Id, definitionId = g.DefinitionId, rarity = (int)g.Rarity, itemLevel = g.ItemLevel, rank = g.EnhancementRank, roll = g.RollQuality, slot = slot };
            foreach (GearLine l in g.Lines) s.lines.Add(new SavedGearLine { stat = (int)l.stat, kind = (int)l.kind, value = l.baseValue });
            return s;
        }

        private static bool TryGear(SavedGear s, out GearInstance g)
        {
            g = null;
            if (s == null || string.IsNullOrEmpty(s.id) || !GearCatalog.TryGet(s.definitionId, out GearDef def)) return false;
            if (!Enum.IsDefined(typeof(Rarity), s.rarity) || s.itemLevel < 1 || double.IsNaN(s.roll) || double.IsInfinity(s.roll)) return false;
            var lines = new List<GearLine>();
            if (s.lines != null) foreach (SavedGearLine l in s.lines)
            {
                if (l == null || !Enum.IsDefined(typeof(StatId), l.stat) || !Enum.IsDefined(typeof(BonusKind), l.kind) || double.IsNaN(l.value) || double.IsInfinity(l.value)) continue;
                lines.Add(new GearLine((StatId)l.stat, (BonusKind)l.kind, l.value));
            }
            if (lines.Count == 0) lines.AddRange(def.primary);       // a damaged line list falls back to the definition's fixed lines instead of losing the item
            g = new GearInstance(s.id, s.definitionId, (Rarity)s.rarity, s.itemLevel, s.roll, lines.ToArray(), s.rank);
            return true;
        }

        /// <summary>Restores everything. Safe to call repeatedly (it replaces state). When legacyInit is set, achievements/mastery/collections are initialised silently from real historical stats.</summary>
        public static void Import(SavedExtended s, PlayerInventory inventory, PlayerEquipment equipment, Economy.Wallet wallet)
        {
            ExtendedRuntime.Bind(inventory, equipment, wallet);
            ExtendedRuntime.RewardsSuppressed = true;
            try
            {
                ResetState(equipment);
                if (s == null) s = new SavedExtended { legacyInit = true };
                GearStore g = ExtendedRuntime.Gear;
                var used = new HashSet<string>();
                foreach (SavedGear sg in s.gear)
                {
                    if (!TryGear(sg, out GearInstance gi) || !used.Add(gi.Id)) { if (sg != null && !used.Contains(sg.id ?? "")) UnknownGear.Add(sg); continue; }
                    if (sg.slot >= 2 && sg.slot < 10 && g.RestoreEquipped(gi, (GearSlot)sg.slot)) continue;
                    g.RestoreToInventory(gi);
                }
                foreach (SavedGear u in s.unknownGear) UnknownGear.Add(u);
                if (inventory != null) foreach (string id in s.lockedGearIds) if (g.Find(id) != null) inventory.Locks.SetLocked(id, true);
                if (equipment != null && s.secondaryWeapon != null)
                {
                    WeaponCatalog cat = inventory != null ? inventory.Catalog : null;
                    WeaponInstance w = null; string problem = null; bool ok = false;
                    if (cat != null) ok = WeaponSaveMapper.TryFromSaved(s.secondaryWeapon, id => { WeaponDefinition d; return cat.TryGetDefinition(id, out d); }, out w, out problem);
                    if (ok && !equipment.Slots.IsEquipped(w.Id) && inventory.Inventory.Find(w.Id) == null) { equipment.Slots.SetSecondaryWeapon(w); equipment.Slots.SetSecondaryActive(s.secondaryActive); }
                    else if (!ok) UnknownWeapons.Add(s.secondaryWeapon);
                }
                foreach (SavedWeapon u in s.unknownWeapons) UnknownWeapons.Add(u);

                PetState p = ExtendedRuntime.Pets;
                foreach (SavedPet sp in s.pets)
                {
                    if (sp == null || string.IsNullOrEmpty(sp.id) || !PetCatalog.TryGet(sp.speciesId, out PetDef pd) || p.Find(sp.id) != null) { if (sp != null) UnknownPets.Add(sp); continue; }
                    var pi = new PetInstance { id = sp.id, speciesId = sp.speciesId, level = Math.Max(1, sp.level), enhancement = Math.Max(0, Math.Min(PetConfig.MaxEnhancement, sp.enhancement)), evolution = Math.Max(0, Math.Min(PetConfig.MaxEvolution, sp.evolution)), xp = Math.Max(0d, sp.xp) };
                    pi.level = Math.Min(pi.level, pi.LevelCap);
                    p.RestorePet(pi, sp.active);
                }
                foreach (SavedPet u in s.unknownPets) UnknownPets.Add(u);
                foreach (string d in s.petsDiscovered) p.MarkDiscovered(d);
                p.Essence = Math.Max(0L, s.petEssence);

                foreach (var kv in s.masteryAnnounced) ExtendedRuntime.Mastery.RestoreAnnounced(kv.Key, kv.Value);
                foreach (string k in s.collectionKeys) ExtendedRuntime.Collections.Restore(k);
                foreach (var kv in s.collectionClaimed) ExtendedRuntime.Collections.RestoreClaimed(kv.Key, kv.Value);
                foreach (string a in s.achievements) ExtendedRuntime.Achievements.Restore(a);
                foreach (string t in s.titles) { if (ExtendedRuntime.Titles.Unlock(t) == false && !ExtendedRuntime.Titles.IsUnlocked(t)) UnknownTitles.Add(t); }
                ExtendedRuntime.Titles.Select(s.selectedTitle != null && ExtendedRuntime.Titles.IsUnlocked(s.selectedTitle) ? s.selectedTitle : null);
                foreach (var kv in s.counters) if (!double.IsNaN(kv.Value) && !double.IsInfinity(kv.Value) && kv.Value >= 0d) ExtendedRuntime.Lifetime[kv.Key] = kv.Value;
                foreach (var kv in s.shopPurchases) ExtendedRuntime.Shop.RestorePurchase(kv.Key, Math.Max(0, kv.Value));
                ExtendedRuntime.Shop.Expansions = Math.Max(0, Math.Min(ShopState.MaxExpansions, s.expansions)); ExtendedRuntime.Shop.ApplyCapacity();
                foreach (var kv in s.consumables) if (ConsumableState.Get(kv.Key) != null) ExtendedRuntime.Consumables.Owned[kv.Key] = Math.Max(0L, kv.Value);
                foreach (SavedActiveConsumable a in s.activeConsumables) if (a != null && ConsumableState.Get(a.id) != null && a.remaining > 0d) ExtendedRuntime.Consumables.Active.Add(new ActiveConsumable { id = a.id, remaining = Math.Min(a.remaining, ConsumableState.Get(a.id).seconds) });
                foreach (var kv in s.challenges) if (kv.Value != null) ChallengeRuntime.Records[kv.Key] = new ChallengeRecord { best = kv.Value.best, attempts = kv.Value.attempts, completions = kv.Value.completions, clearedMask = kv.Value.clearedMask };
                foreach (string e in s.endgame) ExtendedRuntime.Endgame.Restore(e);

                ExtendedRuntime.Mastery.SilentSync();
                g.NotifyRestored();
                if (s.legacyInit)
                {
                    // Historical initialisation: only from reliable existing statistics, and WITHOUT paying rewards (stat bonuses of unlocked achievements still apply).
                    ExtendedRuntime.Achievements.Evaluate(false);
                    ExtendedRuntime.Endgame.EvaluateSilently();
                }
                ExtendedRuntime.CollectionsDirty = true; ExtendedRuntime.MarkDirty();
            }
            finally { ExtendedRuntime.RewardsSuppressed = false; }
            ProgressionRuntime.NotifyBonusesChanged();
        }

        private static void ResetState(PlayerEquipment equipment)
        {
            UnknownGear.Clear(); UnknownPets.Clear(); UnknownWeapons.Clear(); UnknownTitles.Clear();
            ExtendedRuntime.ResetAll();
            if (equipment != null && equipment.Slots != null) equipment.Slots.SetSecondaryWeapon(null);
        }

        /// <summary>New game / reset progress.</summary>
        public static void ResetAll(PlayerEquipment equipment)
        {
            ResetState(equipment);
            ExtendedRuntime.Shop.ApplyCapacity();
        }
    }
}
