using System;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Inventory
{
    /// <summary>
    /// Scene wrapper for the player's equipment. Gives the player the fixed starter weapon and keeps the
    /// equipped weapon's BASE stats ready for the weapon controller. Character bonuses are applied elsewhere.
    /// Equipment is not saved yet (Task 4.5): a new run starts with the starter weapon again.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private WeaponCatalog catalog;
        [Tooltip("The weapon type the player starts with (a Common, item level 1, average-roll weapon).")]
        [SerializeField] private WeaponDefinition starterWeapon;

        private PlayerInventory playerInventory;

        public EquipmentSlots Slots { get; private set; }
        public WeaponCatalog Catalog => catalog;

        /// <summary>True while a weapon is equipped and its definition was found.</summary>
        public bool HasWeapon { get; private set; }
        public WeaponInstance Weapon { get; private set; }
        public WeaponDefinition Definition { get; private set; }

        /// <summary>The equipped weapon's base stats (no character bonuses).</summary>
        public WeaponStats BaseStats { get; private set; }

        public event Action Changed;

        private void Awake()
        {
            playerInventory = GetComponent<PlayerInventory>();
            Slots = new EquipmentSlots();
            Slots.Changed += Refresh;
            GiveStarterWeapon();
        }

        private void OnDestroy()
        {
            if (Slots != null) Slots.Changed -= Refresh;
        }

        /// <summary>Equips the fixed starter weapon again (used when a save is reloaded, before saved equipment is applied).</summary>
        public void ResetToStarter() => GiveStarterWeapon();

        /// <summary>Phase 9: recompute the cached stats after the equipped weapon's enhancement rank changed.</summary>
        public void RefreshStats() => Refresh();

        public bool TryEquip(string weaponId) => WeaponEquipper.TryEquip(playerInventory.Inventory, Slots, weaponId);

        private void GiveStarterWeapon()
        {
            if (catalog == null || catalog.generationConfig == null || starterWeapon == null)
            {
                Debug.LogError("PlayerEquipment: assign the Weapon Catalog and the Starter Weapon.", this);
                return;
            }

            var generator = new WeaponGenerator(catalog.generationConfig, new SystemRandomSource());
            Slots.SetPrimaryWeapon(generator.GenerateWithQualities(starterWeapon, Rarity.Common, 1, 0.5d, 0.5d));
        }

        private void Refresh()
        {
            Weapon = Slots.PrimaryWeapon;
            Definition = null;
            HasWeapon = false;

            if (Weapon != null)
            {
                if (catalog != null && catalog.TryGetDefinition(Weapon.DefinitionId, out WeaponDefinition definition))
                {
                    Definition = definition;
                    BaseStats = WeaponStats.FromInstance(Weapon, definition);
                    HasWeapon = true;
                }
                else
                {
                    Debug.LogError($"PlayerEquipment: weapon type '{Weapon.DefinitionId}' is not in the Weapon Catalog.", this);
                }
            }

            Changed?.Invoke();
        }
    }
}
