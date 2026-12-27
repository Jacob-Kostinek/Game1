using InfinityForge.Weapons;

namespace InfinityForge.Inventory
{
    /// <summary>
    /// The rule for swapping an inventory weapon into the primary slot. Works with a full inventory
    /// (one weapon leaves as the other enters), never duplicates or loses a weapon, and never changes
    /// a weapon instance.
    /// </summary>
    public static class WeaponEquipper
    {
        public static bool TryEquip(WeaponInventory inventory, EquipmentSlots slots, string weaponId)
        {
            WeaponInstance selected = inventory.Find(weaponId);
            if (selected == null) return false;

            WeaponInstance previous = slots.PrimaryWeapon;

            inventory.Remove(weaponId); // frees a slot first, so the swap works with a full inventory

            if (previous != null && !inventory.TryAdd(previous))
            {
                inventory.TryAdd(selected); // roll back, nothing was lost
                return false;
            }

            slots.SetPrimaryWeapon(selected);
            return true;
        }
    }
}
