using InfinityForge.Economy;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Inventory
{
    /// <summary>Scene wrapper for selling the player's weapons. The rules live in WeaponSeller.</summary>
    [RequireComponent(typeof(PlayerInventory))]
    [RequireComponent(typeof(PlayerEquipment))]
    [RequireComponent(typeof(PlayerWallet))]
    public class PlayerWeaponTrading : MonoBehaviour
    {
        [SerializeField] private SellValueConfig sellValues;

        private PlayerInventory playerInventory;
        private PlayerEquipment equipment;
        private PlayerWallet playerWallet;
        private InfinityForge.Automation.PlayerShootingRange range;

        private void Awake()
        {
            playerInventory = GetComponent<PlayerInventory>();
            equipment = GetComponent<PlayerEquipment>();
            playerWallet = GetComponent<PlayerWallet>();
            range = GetComponent<InfinityForge.Automation.PlayerShootingRange>(); // optional

            if (sellValues == null) Debug.LogError("PlayerWeaponTrading: assign a Sell Value Config.", this);
        }

        public double GetSellValue(WeaponInstance weapon)
            => sellValues != null ? sellValues.GetValue(weapon.Rarity, weapon.ItemLevel) : 0d;

        public bool RequiresConfirmation(WeaponInstance weapon)
            => sellValues != null && sellValues.RequiresConfirmation(weapon.Rarity);

        public SellResult TrySell(string weaponId, out double paid)
            => WeaponSeller.TrySell(playerInventory.Inventory, playerInventory.Locks, equipment.Slots,
                playerWallet.Wallet, sellValues, weaponId, out paid,
                id => range != null && range.Facility != null && range.Facility.FindRobotWithWeapon(id) != null);
    }
}
