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
            => sellValues != null ? sellValues.GetValue(weapon.Rarity, weapon.ItemLevel) * InfinityForge.Progression.ProgressionRuntime.Stats.Get(InfinityForge.Progression.StatId.SellValue) : 0d;

        public bool RequiresConfirmation(WeaponInstance weapon)
            => sellValues != null && sellValues.RequiresConfirmation(weapon.Rarity);

        public SellResult TrySell(string weaponId, out double paid)
        {
            WeaponInstance weapon = playerInventory.Inventory.Find(weaponId);   // looked up before the sale (it is removed by a successful sale)
            SellResult result = WeaponSeller.TrySell(playerInventory.Inventory, playerInventory.Locks, equipment.Slots,
                playerWallet.Wallet, sellValues, weaponId, out paid,
                id => range != null && range.Facility != null && range.Facility.FindRobotWithWeapon(id) != null,
                InfinityForge.Progression.ProgressionRuntime.Stats.Get(InfinityForge.Progression.StatId.SellValue));
            // Trading XP only for a REAL sale of a real item (the seller refuses locked, equipped, assigned and missing items).
            if (result == SellResult.Sold && weapon != null && paid > 0d)
                InfinityForge.Progression.SkillXpSources.OnSale(weapon.Rarity);
            return result;
        }
    }
}
