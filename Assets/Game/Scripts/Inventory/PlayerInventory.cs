using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Inventory
{
    /// <summary>Scene wrapper that holds the player's WeaponInventory. Put it on the Player.</summary>
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private InventoryConfig config;
        [SerializeField] private WeaponCatalog catalog;

        private WeaponInventory inventory;

        public WeaponCatalog Catalog => catalog;

        public WeaponInventory Inventory
            => inventory ??= new WeaponInventory(config != null ? config.capacity : 50);
    }
}
