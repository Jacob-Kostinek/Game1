using System;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using UnityEngine;

namespace InfinityForge.Automation
{
    /// <summary>
    /// Scene wrapper that gives the player a shooting range facility. It connects the facility rules to the
    /// wallet, the character level and the target catalog. The management page (Task 6.6) will use this.
    /// Lives on the Player next to the wallet; it will move under the Bootstrap later.
    /// </summary>
    [RequireComponent(typeof(PlayerWallet))]
    public class PlayerShootingRange : MonoBehaviour, IPassiveIncomeSource
    {
        [SerializeField] private ShootingRangeConfig config;

        private PlayerWallet playerWallet;
        private PlayerCharacterLevel playerLevel;
        private PlayerInventory playerInventory;
        private PlayerEquipment playerEquipment;

        private RangeProduction production;

        public ShootingRangeFacility Facility { get; private set; }

        /// <summary>The passive income engine (created on first use, after the facility exists).</summary>
        public RangeProduction Production => production ??= new RangeProduction(Facility, FindTarget, playerWallet.Wallet,
            () => Time.unscaledTimeAsDouble, () => DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        // IPassiveIncomeSource: what the HUD shows.
        public bool IsIncomeActive => Facility != null && Facility.IsUnlocked;
        public double IncomeMoneyPerSecond => Facility != null ? Production.MoneyPerSecond : 0d;
        public ShootingRangeConfig Config => config;
        public TargetCatalog Targets => config != null ? config.targetCatalog : null;

        /// <summary>Raised when the facility changes.</summary>
        public event Action Changed;

        private void Awake()
        {
            playerWallet = GetComponent<PlayerWallet>();
            playerLevel = GetComponent<PlayerCharacterLevel>(); // optional
            playerInventory = GetComponent<PlayerInventory>(); // optional
            playerEquipment = GetComponent<PlayerEquipment>(); // optional

            RangeSettings settings;
            if (config == null)
            {
                Debug.LogError("PlayerShootingRange: no Shooting Range Config assigned. Using the default values.", this);
                settings = RangeSettings.Default();
            }
            else
            {
                settings = config.ToSettings();
            }

            Facility = new ShootingRangeFacility(settings);
            Facility.Changed += OnFacilityChanged;
        }

        private void Update()
        {
            // Unscaled and independent of combat pauses, pages and the character being dead: only the clock matters.
            if (Facility != null) Production.Tick();
        }

        /// <summary>Pays everything earned so far (whole units). Call before reading the wallet for a save.</summary>
        public void FlushProduction()
        {
            if (Facility != null) Production.Flush();
        }

        private void OnDestroy()
        {
            if (Facility != null) Facility.Changed -= OnFacilityChanged;
            production?.Dispose();
        }

        private void OnFacilityChanged() => Changed?.Invoke();

        public int RequiredCharacterLevel => Facility.Settings.RequiredCharacterLevel;
        public int CharacterLevel => playerLevel != null && playerLevel.Level != null ? playerLevel.Level.Level : 1;
        public bool MeetsLevelRequirement => CharacterLevel >= RequiredCharacterLevel;

        public RangeResult TryUnlockFacility() => Facility.TryUnlock(CharacterLevel, playerWallet.Wallet);
        public RangeResult TryBuyLane() => Facility.TryBuyLane(playerWallet.Wallet);
        public RangeResult TryBuyRobot() => Facility.TryBuyRobot(playerWallet.Wallet);

        public RangeResult TryBuyUpgrade(UpgradeKind kind) => Facility.TryBuyUpgrade(kind, playerWallet.Wallet);

        public RangeResult TryUnlockTarget(string targetId)
            => Facility.TryUnlockTarget(FindTarget(targetId), playerWallet.Wallet);

        public RangeResult TrySelectTarget(string robotId, string targetId)
            => Facility.TrySelectTarget(robotId, FindTarget(targetId));

        /// <summary>Moves a weapon from the inventory onto a robot (free). See ShootingRangeFacility.TryAssignWeapon.</summary>
        public RangeResult TryAssignWeapon(string robotId, string weaponId)
            => playerInventory == null
                ? RangeResult.WeaponNotFound
                : Facility.TryAssignWeapon(robotId, weaponId, playerInventory.Inventory, playerEquipment != null ? playerEquipment.Slots : null);

        /// <summary>Returns a robot's weapon to the inventory (needs a free slot).</summary>
        public RangeResult TryUnassignWeapon(string robotId)
            => playerInventory == null ? RangeResult.InventoryFull : Facility.TryUnassignWeapon(robotId, playerInventory.Inventory);

        public TargetDefinition FindTarget(string targetId)
        {
            TargetCatalog catalog = Targets;
            return catalog != null && catalog.TryGet(targetId, out TargetDefinition target) ? target : null;
        }
    }
}
