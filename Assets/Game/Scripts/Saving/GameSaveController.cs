using System.Collections.Generic;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Saving
{
    /// <summary>
    /// Connects the save file to the live game: loads on start, autosaves on a timer and when the game quits.
    /// For now it lives on the Player next to the wallet and upgrades; it will move under the Bootstrap later.
    /// </summary>
    [RequireComponent(typeof(PlayerWallet))]
    [RequireComponent(typeof(PlayerCharacterUpgrades))]
    public class GameSaveController : MonoBehaviour
    {
        [SerializeField] private SaveConfig config;

        private SaveService service;
        private PlayerWallet playerWallet;
        private PlayerCharacterUpgrades upgrades;
        private PlayerCharacterLevel playerLevel;
        private PlayerInventory playerInventory;
        private PlayerEquipment playerEquipment;
        private readonly List<SavedWeapon> preservedWeapons = new List<SavedWeapon>();
        private float timer;
        private bool savingBlocked;

        private void Awake()
        {
            playerWallet = GetComponent<PlayerWallet>();
            upgrades = GetComponent<PlayerCharacterUpgrades>();
            playerLevel = GetComponent<PlayerCharacterLevel>(); // optional
            playerInventory = GetComponent<PlayerInventory>(); // optional
            playerEquipment = GetComponent<PlayerEquipment>(); // optional

            if (config == null)
            {
                Debug.LogError("GameSaveController: no SaveConfig assigned. Saving is disabled.", this);
                savingBlocked = true;
                return;
            }

            service = new SaveService(Application.persistentDataPath, config.fileName,
                config.backupCount, config.backupMinIntervalSeconds);
        }

        private void Start()
        {
            if (service != null) LoadGame();
        }

        private void Update()
        {
            if (savingBlocked) return;

            timer += Time.unscaledDeltaTime;
            if (timer >= config.autosaveIntervalSeconds) SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();

        public void SaveNow()
        {
            timer = 0f;
            if (savingBlocked || service == null) return;

            try
            {
                var data = new SaveData
                {
                    money = playerWallet.Wallet.Balance,
                    totalXp = playerLevel != null && playerLevel.Level != null ? playerLevel.Level.TotalXp : 0L,
                    characterUpgradeLevels = new Dictionary<string, int>(upgrades.State.Levels)
                };
                CaptureWeapons(data);
                service.Save(data);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Save failed: {e.Message}", this);
            }
        }

        /// <summary>Developer tool: removes the save files and stops saving until the game restarts.</summary>
        public void DeleteSaveAndSuppress()
        {
            if (service == null) return;

            service.DeleteAll();
            savingBlocked = true;
            Debug.LogWarning("Save files deleted. Saving is switched off until the game restarts.");
        }

        private void LoadGame()
        {
            LoadResult result = service.Load();
            Debug.Log($"Save location: {service.MainPath}\n{result.Message}");

            switch (result.Status)
            {
                case LoadStatus.Loaded:
                case LoadStatus.LoadedFromBackup:
                    Apply(result.Data);
                    break;

                case LoadStatus.Corrupt:
                    string moved = service.QuarantineMainFile();
                    Debug.LogWarning($"Save was unreadable. It was kept as {moved} and a new save will be started.");
                    break;

                case LoadStatus.NewerVersion:
                    savingBlocked = true;
                    Debug.LogError("The save is from a newer game version. Saving is switched off so it is not overwritten.");
                    break;
            }
        }

        private void Apply(SaveData data)
        {
            playerWallet.Wallet.SetBalance(data.money);
            if (playerLevel != null && playerLevel.Level != null) playerLevel.Level.SetTotalXp(data.totalXp);

            RestoreWeapons(data);

            if (data.characterUpgradeLevels == null) return;
            foreach (KeyValuePair<string, int> entry in data.characterUpgradeLevels)
            {
                upgrades.State.SetLevel(entry.Key, entry.Value); // unknown ids are kept so nothing is lost
            }
        }

        // ---- Weapons, equipment and locks (save version 2) ----

        private bool WeaponsAvailable => playerInventory != null && playerEquipment != null && playerEquipment.Slots != null;

        private void CaptureWeapons(SaveData data)
        {
            if (!WeaponsAvailable) return;

            var knownIds = new HashSet<string>();

            data.inventoryWeapons = new List<SavedWeapon>();
            foreach (WeaponInstance weapon in playerInventory.Inventory.Items)
            {
                data.inventoryWeapons.Add(WeaponSaveMapper.ToSaved(weapon));
                knownIds.Add(weapon.Id);
            }

            WeaponInstance equipped = playerEquipment.Slots.PrimaryWeapon;
            data.equippedWeapon = equipped != null ? WeaponSaveMapper.ToSaved(equipped) : null;
            if (equipped != null) knownIds.Add(equipped.Id);

            data.preservedWeapons = new List<SavedWeapon>(preservedWeapons);
            foreach (SavedWeapon saved in preservedWeapons)
                if (saved != null && saved.id != null) knownIds.Add(saved.id);

            // Only keep locks for weapons that still exist (owned or preserved).
            data.lockedWeaponIds = new List<string>();
            foreach (string id in playerInventory.Locks.LockedIds)
                if (knownIds.Contains(id)) data.lockedWeaponIds.Add(id);
        }

        private void RestoreWeapons(SaveData data)
        {
            if (!WeaponsAvailable)
            {
                // Nothing to restore into: remember everything so the next save does not lose it.
                if (data.equippedWeapon != null) preservedWeapons.Add(data.equippedWeapon);
                if (data.inventoryWeapons != null) preservedWeapons.AddRange(data.inventoryWeapons);
                if (data.preservedWeapons != null) preservedWeapons.AddRange(data.preservedWeapons);
                return;
            }

            WeaponCatalog catalog = playerInventory.Catalog;
            var usedIds = new HashSet<string>();
            int restored = 0;
            bool restoredEquipped = false;

            // Equipped weapon first, then the inventory, then entries preserved by an earlier load.
            if (data.equippedWeapon != null && TryRestore(data.equippedWeapon, catalog, usedIds, true)) restoredEquipped = true;
            restored += RestoreList(data.inventoryWeapons, catalog, usedIds);
            restored += RestoreList(data.preservedWeapons, catalog, usedIds);
            if (restoredEquipped) restored++;

            if (data.lockedWeaponIds != null)
                foreach (string id in data.lockedWeaponIds) playerInventory.Locks.SetLocked(id, true);

            Debug.Log($"Restored {restored} weapon(s){(restoredEquipped ? " (equipped weapon restored)" : "")}; {preservedWeapons.Count} kept aside unloaded.");
        }

        private int RestoreList(List<SavedWeapon> list, WeaponCatalog catalog, HashSet<string> usedIds)
        {
            if (list == null) return 0;

            int count = 0;
            foreach (SavedWeapon saved in list)
                if (TryRestore(saved, catalog, usedIds, false)) count++;
            return count;
        }

        /// <summary>Puts one saved weapon into the game. Anything that cannot be loaded is kept in preservedWeapons.</summary>
        private bool TryRestore(SavedWeapon saved, WeaponCatalog catalog, HashSet<string> usedIds, bool asEquipped)
        {
            if (saved == null) return false;

            bool Exists(string definitionId) => catalog != null && catalog.TryGetDefinition(definitionId, out _);

            if (!WeaponSaveMapper.TryFromSaved(saved, Exists, out WeaponInstance weapon, out string problem))
            {
                Debug.LogWarning($"Weapon in save kept aside, not loaded: {problem}.");
                preservedWeapons.Add(saved);
                return false;
            }

            if (usedIds.Contains(weapon.Id))
            {
                Debug.LogWarning($"Weapon {weapon.Id} appears twice in the save. The extra copy was kept aside.");
                preservedWeapons.Add(saved);
                return false;
            }

            if (asEquipped)
            {
                playerEquipment.Slots.SetPrimaryWeapon(weapon);
            }
            else if (!playerInventory.Inventory.TryAdd(weapon))
            {
                Debug.LogWarning($"No room in the inventory for weapon {weapon.Id}. It was kept aside.");
                preservedWeapons.Add(saved);
                return false;
            }

            usedIds.Add(weapon.Id);
            return true;
        }
    }
}
