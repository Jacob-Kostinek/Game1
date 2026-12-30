using InfinityForge.Economy;
using InfinityForge.Weapons;

namespace InfinityForge.Inventory
{
    public enum SellResult
    {
        Sold,
        NotFound,
        Equipped,
        Assigned,
        Locked,
        NoValue
    }

    /// <summary>
    /// The one rule for selling a weapon. Refuses locked and equipped weapons, removes the weapon BEFORE paying
    /// so a repeated request cannot pay twice. Automatic and bulk selling must go through this too.
    /// </summary>
    public static class WeaponSeller
    {
        public static SellResult TrySell(WeaponInventory inventory, ItemLocks locks, EquipmentSlots slots,
            Wallet wallet, SellValueConfig values, string weaponId, out double paid,
            System.Func<string, bool> isAssignedToRobot = null, double valueMultiplier = 1d)
        {
            paid = 0d;

            if (slots.PrimaryWeapon != null && slots.PrimaryWeapon.Id == weaponId) return SellResult.Equipped;

            if (isAssignedToRobot != null && isAssignedToRobot(weaponId)) return SellResult.Assigned;

            WeaponInstance weapon = inventory.Find(weaponId);
            if (weapon == null) return SellResult.NotFound;
            if (locks.IsLocked(weaponId)) return SellResult.Locked;
            if (values == null) return SellResult.NoValue;

            double value = values.GetValue(weapon.Rarity, weapon.ItemLevel) * (valueMultiplier > 0d && !double.IsNaN(valueMultiplier) && !double.IsInfinity(valueMultiplier) ? valueMultiplier : 1d);
            if (!inventory.Remove(weaponId)) return SellResult.NotFound;

            wallet.Add(value);
            paid = value;
            return SellResult.Sold;
        }
    }
}
