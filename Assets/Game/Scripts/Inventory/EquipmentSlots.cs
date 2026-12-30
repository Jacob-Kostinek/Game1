using System;
using InfinityForge.Weapons;

namespace InfinityForge.Inventory
{
    /// <summary>
    /// What the character has equipped. Phase 10: two weapon slots (primary and secondary). Only the ACTIVE weapon is used for firing and weapon stats.
    /// Equipped weapons are NOT part of the inventory list, so they cannot be sold, salvaged or assigned to robots while equipped.
    /// </summary>
    public sealed class EquipmentSlots
    {
        public WeaponInstance PrimaryWeapon { get; private set; }
        public WeaponInstance SecondaryWeapon { get; private set; }
        /// <summary>True when the secondary weapon is the one in hand.</summary>
        public bool SecondaryActive { get; private set; }

        /// <summary>The weapon in hand. Falls back to the other slot when the active slot is empty.</summary>
        public WeaponInstance ActiveWeapon
        {
            get
            {
                if (SecondaryActive && SecondaryWeapon != null) return SecondaryWeapon;
                return PrimaryWeapon != null ? PrimaryWeapon : SecondaryWeapon;
            }
        }

        public event Action Changed;

        public void SetPrimaryWeapon(WeaponInstance weapon) { PrimaryWeapon = weapon; Changed?.Invoke(); }

        public void SetSecondaryWeapon(WeaponInstance weapon) { SecondaryWeapon = weapon; if (weapon == null) SecondaryActive = false; Changed?.Invoke(); }

        public void SetSecondaryActive(bool active)
        {
            bool value = active && SecondaryWeapon != null;
            if (value == SecondaryActive) return;
            SecondaryActive = value;
            Changed?.Invoke();
        }

        public bool IsEquipped(string weaponId)
        {
            return weaponId != null && ((PrimaryWeapon != null && PrimaryWeapon.Id == weaponId) || (SecondaryWeapon != null && SecondaryWeapon.Id == weaponId));
        }
    }
}
