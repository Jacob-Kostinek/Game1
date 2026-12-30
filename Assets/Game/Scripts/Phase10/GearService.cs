using System;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;

namespace InfinityForge.Extended
{
    /// <summary>Rules for acting on gear: equip, lock, sell, salvage, enhance and weapon slots. Each call validates, pays/charges, and reports a plain reason on failure.</summary>
    public static class GearService
    {
        public static bool LoadoutLocked(out string reason)
        {
            reason = ChallengeRuntime.LocksLoadout ? "Equipment cannot change during a challenge." : null;
            return ChallengeRuntime.LocksLoadout;
        }

        public static bool Equip(string id, GearSlot? slot, out string reason)
        {
            if (LoadoutLocked(out reason)) return false;
            return ExtendedRuntime.Gear.TryEquip(id, slot, out reason);
        }

        public static bool Unequip(GearSlot slot, out string reason)
        {
            if (LoadoutLocked(out reason)) return false;
            return ExtendedRuntime.Gear.TryUnequip(slot, out reason);
        }

        public static void SetLocked(string id, bool locked)
        {
            PlayerInventory inv = ExtendedRuntime.Inventory; if (inv == null) return;
            inv.Locks.SetLocked(id, locked); ExtendedRuntime.Gear.NotifyItemChanged();
        }

        public static double SellValueOf(GearInstance g) { return g.SellValue * ProgressionRuntime.Stats.Get(StatId.SellValue); }

        public static bool Sell(string id, out double paid, out string reason)
        {
            paid = 0d; reason = null; GearInstance g = ExtendedRuntime.Gear.Find(id);
            if (g == null) { reason = "Item not found."; return false; }
            string protect = ExtendedRuntime.Gear.ProtectionReason(g); if (protect != null) { reason = protect == "Equipped" ? "Unequip it first." : "Unlock it first."; return false; }
            paid = SellValueOf(g); ExtendedRuntime.Gear.Remove(id); ExtendedRuntime.PayMoney(paid);
            ExtendedRuntime.Add("gear_sold", 1); ProgressionRuntime.GrantSkillXp("trading", ProgressionRuntime.Balance.tradingXpPerSale, 1d);
            return true;
        }

        public static bool Salvage(string id, out string summary, out string reason)
        {
            summary = null; reason = null; GearInstance g = ExtendedRuntime.Gear.Find(id);
            if (g == null) { reason = "Item not found."; return false; }
            string protect = ExtendedRuntime.Gear.ProtectionReason(g); if (protect != null) { reason = protect == "Equipped" ? "Unequip it first." : "Unlock it first."; return false; }
            GearStore.SalvageYield(g, out string mat, out long amount, out double refund);
            amount = Math.Max(1L, (long)Math.Floor(amount * ProgressionRuntime.Stats.Get(StatId.SalvageYield)));
            ExtendedRuntime.Gear.Remove(id);
            InfinityForge.Industry.IndustryRuntime.Materials.Add(mat, amount, InfinityForge.Industry.MaterialSource.Salvage);
            if (refund > 0d) ExtendedRuntime.PayMoney(refund);
            ExtendedRuntime.Add("gear_salvaged", 1);
            summary = amount + " " + InfinityForge.Industry.MaterialCatalog.NameOf(mat) + (refund > 0d ? " and " + InfinityForge.UI.UiFormat.Number(refund) + " money back from enhancement" : "");
            return true;
        }

        public static void EnhanceCost(GearInstance g, out double money, out long scrap)
        {
            double eff = 1d + Math.Max(0d, ProgressionRuntime.Stats.Get(StatId.EnhancementEfficiency));
            money = GearMath.EnhanceMoney(g.Rarity, g.EnhancementRank + 1) / eff; scrap = (long)Math.Ceiling(GearMath.EnhanceScrap(g.Rarity, g.EnhancementRank + 1) / eff);
        }

        public static bool Enhance(string id, out string reason)
        {
            reason = null; GearInstance g = ExtendedRuntime.Gear.Find(id);
            if (g == null) { reason = "Item not found."; return false; }
            if (LoadoutLocked(out reason)) return false;
            if (g.EnhancementRank >= GearConfig.EnhancementCap) { reason = "Fully enhanced."; return false; }
            EnhanceCost(g, out double money, out long scrap);
            var mats = InfinityForge.Industry.IndustryRuntime.Materials;
            if (!mats.CanAfford("metal_scrap", scrap)) { reason = "Needs " + scrap + " Metal Scrap."; return false; }
            if (!ExtendedRuntime.TrySpendMoney(money)) { reason = "Not enough money."; return false; }
            mats.TrySpend("metal_scrap", scrap);
            g.SetEnhancementRank(g.EnhancementRank + 1);
            ExtendedRuntime.Add("gear_enhancements", 1); ExtendedRuntime.Max("gear_rank_best", g.EnhancementRank);
            ExtendedRuntime.Gear.NotifyItemChanged();
            return true;
        }

        // ---------------------------------------------------------------------------------------------------------- weapon slots
        public static bool EquipWeaponToSlot(string weaponId, bool secondary, out string reason)
        {
            reason = null; if (LoadoutLocked(out reason)) return false;
            PlayerInventory inv = ExtendedRuntime.Inventory; PlayerEquipment eq = ExtendedRuntime.Equipment; if (inv == null || eq == null) { reason = "Not ready."; return false; }
            WeaponInstance w = inv.Inventory.Find(weaponId); if (w == null) { reason = "Weapon not found."; return false; }
            WeaponInstance previous = secondary ? eq.Slots.SecondaryWeapon : eq.Slots.PrimaryWeapon;
            inv.Inventory.Remove(weaponId);
            if (previous != null && !inv.Inventory.TryAdd(previous)) { inv.Inventory.TryAdd(w); reason = "Your inventory is full."; return false; }
            if (secondary) eq.Slots.SetSecondaryWeapon(w); else eq.Slots.SetPrimaryWeapon(w);
            ProgressionRuntime.NotifyBonusesChanged(); return true;
        }

        public static bool UnequipSecondary(out string reason)
        {
            reason = null; if (LoadoutLocked(out reason)) return false;
            PlayerInventory inv = ExtendedRuntime.Inventory; PlayerEquipment eq = ExtendedRuntime.Equipment; if (inv == null || eq == null) return false;
            WeaponInstance w = eq.Slots.SecondaryWeapon; if (w == null) { reason = "Nothing equipped."; return false; }
            if (!inv.Inventory.TryAdd(w)) { reason = "Your inventory is full."; return false; }
            eq.Slots.SetSecondaryWeapon(null); ProgressionRuntime.NotifyBonusesChanged(); return true;
        }

        public static bool SwapWeapons(out string reason)
        {
            reason = null; PlayerEquipment eq = ExtendedRuntime.Equipment; if (eq == null || eq.Slots.SecondaryWeapon == null) { reason = "No secondary weapon."; return false; }
            if (LoadoutLocked(out reason)) return false;
            WeaponInstance a = eq.Slots.PrimaryWeapon, b = eq.Slots.SecondaryWeapon;
            eq.Slots.SetPrimaryWeapon(b); eq.Slots.SetSecondaryWeapon(a); ProgressionRuntime.NotifyBonusesChanged(); return true;
        }

        // ---------------------------------------------------------------------------------------------------------- pets (checked here so challenges lock them consistently)
        public static bool ActivatePet(string id, out string reason) { if (LoadoutLocked(out reason)) return false; return ExtendedRuntime.Pets.Activate(id, out reason); }
        public static bool DeactivatePet(string id, out string reason) { if (LoadoutLocked(out reason)) return false; ExtendedRuntime.Pets.Deactivate(id); return true; }

        /// <summary>Deterministic pet crafting (Monster Essence + money) for every non-reward species whose arena is unlocked. This is the guaranteed alternative to rare drops.</summary>
        /// <summary>Same checks as CraftPet without changing anything (used for button tooltips).</summary>
        public static bool CraftPetCheck(string speciesId, out string reason)
        {
            reason = null;
            if (!PetCatalog.TryGet(speciesId, out PetDef d)) { reason = "Unknown pet."; return false; }
            if (!d.Craftable) { reason = "Reward pets cannot be crafted."; return false; }
            if (ExtendedRuntime.Pets.Owns(speciesId)) { reason = "You already own this pet."; return false; }
            if (!InfinityForge.World.WorldRuntime.IsUnlocked(InfinityForge.World.WorldCatalog.Arena(d.arenaIndex).id)) { reason = "Unlock " + InfinityForge.World.WorldCatalog.Arena(d.arenaIndex).name + " first."; return false; }
            if (d.source == PetSource.BossDrop && !InfinityForge.World.WorldRuntime.IsBossDefeated(d.dropFrom)) { reason = "Defeat the boss first."; return false; }
            if (!InfinityForge.Industry.IndustryRuntime.Materials.CanAfford("monster_essence", d.CraftEssence)) { reason = "Needs " + d.CraftEssence + " Monster Essence."; return false; }
            if (ProgressionRuntime.Money == null || ProgressionRuntime.Money.Balance < d.CraftMoney) { reason = "Not enough money."; return false; }
            return true;
        }

        public static bool CraftPet(string speciesId, out string reason)
        {
            reason = null;
            if (!PetCatalog.TryGet(speciesId, out PetDef d)) { reason = "Unknown pet."; return false; }
            if (!d.Craftable) { reason = "This pet is a reward and cannot be crafted."; return false; }
            if (ExtendedRuntime.Pets.Owns(speciesId)) { reason = "You already own this pet."; return false; }
            if (!InfinityForge.World.WorldRuntime.IsUnlocked(InfinityForge.World.WorldCatalog.Arena(d.arenaIndex).id)) { reason = "Unlock " + InfinityForge.World.WorldCatalog.Arena(d.arenaIndex).name + " first."; return false; }
            if (d.source == PetSource.BossDrop && !InfinityForge.World.WorldRuntime.IsBossDefeated(d.dropFrom)) { reason = "Defeat the boss first."; return false; }
            var mats = InfinityForge.Industry.IndustryRuntime.Materials;
            if (!mats.CanAfford("monster_essence", d.CraftEssence)) { reason = "Needs " + d.CraftEssence + " Monster Essence."; return false; }
            if (!ExtendedRuntime.TrySpendMoney(d.CraftMoney)) { reason = "Not enough money."; return false; }
            mats.TrySpend("monster_essence", d.CraftEssence);
            ExtendedRuntime.GrantPet(speciesId);
            return true;
        }
    }
}
