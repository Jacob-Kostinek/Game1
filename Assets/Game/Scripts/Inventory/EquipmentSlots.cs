using System;
using InfinityForge.Weapons;

namespace InfinityForge.Inventory
{
    /// <summary>
    /// What the character has equipped. Only the primary weapon for now. The equipped weapon is NOT part of
    /// the inventory list, so it cannot be sold or assigned elsewhere while equipped.
    /// </summary>
    public sealed class EquipmentSlots
    {
        public WeaponInstance PrimaryWeapon { get; private set; }

        public event Action Changed;

        public void SetPrimaryWeapon(WeaponInstance weapon)
        {
            PrimaryWeapon = weapon;
            Changed?.Invoke();
        }
    }
}
