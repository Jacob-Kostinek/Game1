using System.Collections.Generic;
using InfinityForge.Economy;
using InfinityForge.Progression;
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
        private float timer;
        private bool savingBlocked;

        private void Awake()
        {
            playerWallet = GetComponent<PlayerWallet>();
            upgrades = GetComponent<PlayerCharacterUpgrades>();
            playerLevel = GetComponent<PlayerCharacterLevel>(); // optional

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

            if (data.characterUpgradeLevels == null) return;
            foreach (KeyValuePair<string, int> entry in data.characterUpgradeLevels)
            {
                upgrades.State.SetLevel(entry.Key, entry.Value); // unknown ids are kept so nothing is lost
            }
        }
    }
}
