using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Saving
{
    /// <summary>The outcome of a save, reload or delete request. Success is only true when it really happened.</summary>
    public readonly struct SaveActionResult
    {
        public readonly bool Success;
        public readonly string Message;

        public SaveActionResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }

        public static SaveActionResult Ok(string message) => new SaveActionResult(true, message);
        public static SaveActionResult Fail(string message) => new SaveActionResult(false, message);
    }

    /// <summary>
    /// Connects the save file to the live game: loads on start, autosaves on a timer and when the game quits,
    /// and offers Save Now / Reload Last Save to the interface.
    /// For now it lives on the Player next to the wallet and upgrades; it will move under the Bootstrap later.
    ///
    /// Progression is permanent and can take thousands of hours, so every action reports honestly:
    /// a failed save or reload never claims success, and a reload only changes the live game AFTER the save
    /// file was read and checked successfully.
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
        private PlayerShootingRange shootingRange;
        private readonly List<SavedWeapon> preservedWeapons = new List<SavedWeapon>();
        private readonly HashSet<string> loadedWeaponIds = new HashSet<string>(); // every weapon id placed during the current load
        private SavedShootingRange preservedShootingRange; // kept when there is no facility component to load it into
        private float timer;
        private bool savingBlocked;
        private string blockedReason;

        /// <summary>Unix time (seconds, UTC) of the last successful save or loaded save. 0 = none yet.</summary>
        public long LastSaveUnixSeconds { get; private set; }

        /// <summary>Save format version of the last successful save or loaded save. 0 = none yet.</summary>
        public int LastSaveVersion { get; private set; }

        /// <summary>True when saving is switched off (newer save version, missing config, or after a dev delete).</summary>
        public bool SavingBlocked => savingBlocked;
        /// <summary>True when saving was switched off on purpose by a developer tool or test scene this session (never true in a release build). Your save file on disk is untouched.</summary>
        public bool PausedByDevTools
        {
            get
            {
#if UNITY_EDITOR || DEBUG
                return devSessionLock;
#else
                return false;
#endif
            }
        }
        public string SavingBlockedReason => blockedReason;

        public float AutosaveIntervalSeconds => config != null ? config.autosaveIntervalSeconds : 0f;
        public string SaveFilePath => service != null ? service.MainPath : null;

        /// <summary>
        /// The offline production payout of this game start (null if nothing was earned). The welcome-back panel reads it.
        /// Committed becomes true once a save that includes the payout has succeeded.
        /// </summary>
        public OfflineAwardSession OfflineSession { get; private set; }

        private bool offlineProcessed;

        /// <summary>Raised when the last save time, version or blocked state changed.</summary>
        public event Action StateChanged;

        private void Awake()
        {
            playerWallet = GetComponent<PlayerWallet>();
            upgrades = GetComponent<PlayerCharacterUpgrades>();
            playerLevel = GetComponent<PlayerCharacterLevel>(); // optional
            playerInventory = GetComponent<PlayerInventory>(); // optional
            playerEquipment = GetComponent<PlayerEquipment>(); // optional
            shootingRange = GetComponent<PlayerShootingRange>(); // optional

            if (config == null)
            {
                Debug.LogError("GameSaveController: no SaveConfig assigned. Saving is disabled.", this);
                Block("No Save Config is assigned, so saving is switched off.");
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

#if UNITY_EDITOR || DEBUG
        /// <summary>Dev scenes (AssetPreview) call this so a test scene can never write over the real save. Development only.</summary>
        public void BlockSavingForThisSession(string reason) { devSessionLock = true; Block(reason); }

        [System.NonSerialized] private bool devSessionLock; // also stops the dev "delete save" command (see DeleteSaveAndSuppress)
#endif

        private void Block(string reason)
        {
            savingBlocked = true;
            blockedReason = reason;
            StateChanged?.Invoke();
        }

        /// <summary>Saves the game now. The result says whether the save really succeeded.</summary>
        public SaveActionResult SaveNow()
        {
            timer = 0f;
            if (service == null || savingBlocked)
                return SaveActionResult.Fail(blockedReason ?? "Saving is switched off.");

            try
            {
                if (RangeAvailable) shootingRange.FlushProduction(); // everything earned so far must be in the wallet before it is saved

                var data = new SaveData
                {
                    money = playerWallet.Wallet.Balance,
                    totalXp = playerLevel != null && playerLevel.Level != null ? playerLevel.Level.TotalXp : 0L,
                    characterUpgradeLevels = new Dictionary<string, int>(upgrades.State.Levels)
                };
                CaptureWeapons(data);
                CaptureShootingRange(data);
                CaptureProgression(data);
                data.world = InfinityForge.World.WorldRuntime.Export();
                data.industry = InfinityForge.Industry.IndustryRuntime.Export();     // Phase 9
                data.extended = InfinityForge.Extended.ExtendedSave.Export();        // Phase 10
                service.Save(data); // also verifies the written file before replacing the old save

                LastSaveUnixSeconds = data.lastSavedUnixSeconds;
                LastSaveVersion = data.version;
                OfflineSession?.MarkCommitted(); // this save includes the offline payout (wallet, remainder, statistics, timestamp together)
                StateChanged?.Invoke();
                return SaveActionResult.Ok("Game saved.");
            }
            catch (Exception e)
            {
                Debug.LogError($"Save failed: {e.Message}", this);
                return SaveActionResult.Fail($"Save failed: {e.Message} Your previous save was not changed.");
            }
        }

        /// <summary>
        /// Replaces the live game with the last save. The save file is read and checked FIRST; if it cannot be
        /// read, nothing in the live game is touched. Progress made since the last save is discarded.
        /// </summary>
        public SaveActionResult ReloadLastSave()
        {
            if (service == null)
                return SaveActionResult.Fail("Saving is not set up, so there is nothing to reload.");

            LoadResult result;
            try
            {
                result = service.Load();
            }
            catch (Exception e)
            {
                Debug.LogError($"Reload failed: {e.Message}", this);
                return SaveActionResult.Fail($"Reload failed: {e.Message} Your current progress was not changed.");
            }

            switch (result.Status)
            {
                case LoadStatus.NoSave:
                    return SaveActionResult.Fail("There is no save file to reload. Your current progress was not changed.");
                case LoadStatus.Corrupt:
                    return SaveActionResult.Fail("The save files could not be read. Your current progress was not changed.");
                case LoadStatus.NewerVersion:
                    return SaveActionResult.Fail("The save was made by a newer version of the game and cannot be loaded. Your current progress was not changed.");
            }

            try
            {
                ClearLiveState();
                Apply(result.Data);
            }
            catch (Exception e)
            {
                // The save file itself is untouched. Do not save over it with a half-loaded game.
                Debug.LogError($"Reload failed part-way: {e}", this);
                Block("A reload failed part-way. Saving is switched off so your save file is not overwritten. Restart the game.");
                return SaveActionResult.Fail("The reload failed part-way. Saving was switched off to protect your save file. Please restart the game.");
            }

            timer = 0f;
            LastSaveUnixSeconds = result.Data.lastSavedUnixSeconds;
            LastSaveVersion = result.Data.version;
            StateChanged?.Invoke();

            return result.Status == LoadStatus.LoadedFromBackup
                ? SaveActionResult.Ok("Your main save was damaged, so a backup was loaded instead.")
                : SaveActionResult.Ok("Reloaded your last save.");
        }

#if UNITY_EDITOR || DEBUG
        /// <summary>Developer tool: removes the save files and stops saving until the game restarts.</summary>
        public SaveActionResult DeleteSaveAndSuppress()
        {
            if (service == null) return SaveActionResult.Fail("Saving is not set up.");
#if UNITY_EDITOR || DEBUG
            if (devSessionLock) return SaveActionResult.Fail("Deleting the save is disabled in this test scene (AssetPreview) so your real save cannot be touched.");
#endif

            try
            {
                service.DeleteAll();
            }
            catch (Exception e)
            {
                Debug.LogError($"Delete failed: {e.Message}", this);
                return SaveActionResult.Fail($"Deleting the save failed: {e.Message}");
            }

            LastSaveUnixSeconds = 0L;
            LastSaveVersion = 0;
            Block("The save was deleted. Saving is switched off until the game restarts.");
            Debug.LogWarning("Save files deleted. Saving is switched off until the game restarts.");
            return SaveActionResult.Ok("Save files deleted. Saving is switched off until the game restarts.");
        }
#endif

        private void LoadGame()
        {
            LoadResult result = service.Load();
            Debug.Log($"Save location: {service.MainPath}\n{result.Message}");

            switch (result.Status)
            {
                case LoadStatus.Loaded:
                case LoadStatus.LoadedFromBackup:
                    try
                    {
                        Apply(result.Data);
                    }
                    catch (Exception e)
                    {
                        // The save file itself is untouched. Do not save over it with a half-loaded game.
                        Debug.LogError($"Loading the save failed part-way: {e}", this);
                        Block("Loading your save failed part-way. Saving is switched off so your save file is not overwritten. Restart the game.");
                        break;
                    }
                    LastSaveUnixSeconds = result.Data.lastSavedUnixSeconds;
                    LastSaveVersion = result.Data.version;
                    StateChanged?.Invoke();
                    ProcessOfflineProduction(); // ONLY here (game start); Reload Last Save never pays offline income
                    break;

                case LoadStatus.Corrupt:
                    string moved = service.QuarantineMainFile();
                    Debug.LogWarning($"Save was unreadable. It was kept as {moved} and a new save will be started.");
                    break;

                case LoadStatus.NewerVersion:
                    Block("The save was made by a newer version of the game. Saving is switched off so it is not overwritten.");
                    Debug.LogError("The save is from a newer game version. Saving is switched off so it is not overwritten.");
                    break;
            }
        }

        /// <summary>
        /// Pays the production earned while the game was closed, then saves right away so the wallet, the fractional
        /// remainder, the statistics and the new timestamp are committed together. Runs once per game start. If saving is
        /// switched off (for example a newer save version) nothing is paid. If the save fails, the payout stays in memory,
        /// is saved by the next successful save, and a crash before that simply pays the same time again once, from the
        /// old save (old wallet and old timestamp belong together), so it can never be paid twice.
        /// </summary>
        private void ProcessOfflineProduction()
        {
            if (offlineProcessed) return;
            offlineProcessed = true;
            // Phase 9: settle industry first (mining, machines, research) so the save the range settlement commits already contains it. The timestamp is replaced BEFORE settling,
            // so a reload can never pay the same time twice.
            if (service != null && !savingBlocked)
            {
                ProgressionBinder.EnsureBoundNow();
                IndustryOffline = InfinityForge.Industry.ProductionEngine.SettleOffline(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            }
            RunOfflineStartup();
            if (IndustryOffline != null && IndustryOffline.processed && IndustryOffline.production.Any && (OfflineSession == null || !OfflineSession.Committed)) SaveNow();
        }

        /// <summary>Phase 9: what industry produced while the game was closed (null before the first start settlement).</summary>
        public InfinityForge.Industry.ProductionEngine.OfflineReport IndustryOffline { get; private set; }

        private void RunOfflineStartup()
        {
            if (!RangeAvailable || service == null || savingBlocked) return;
            ProgressionBinder.EnsureBoundNow();   // offline Engineering/Robotics XP listens to the settlement: connect before it runs

            OfflineSession = OfflineStartup.Run(shootingRange.Production, () => SaveNow().Success);
            if (OfflineSession == null) return;

            OfflineAward award = OfflineSession.Award;
            Debug.Log($"Offline production: away {award.AwaySeconds:0} s, produced {award.ProducedSeconds:0} s{(award.CapReached ? " (cap reached)" : "")}, " +
                      $"earned {award.MoneyEarned:0}. {(OfflineSession.Committed ? "Saved." : "NOT saved yet; will be saved with the next successful save.")}");
        }

#if UNITY_EDITOR || DEBUG
        /// <summary>DEVELOPER TOOL: pretends the game was closed for the given number of hours and pays offline production now.</summary>
        public SaveActionResult DevSimulateOffline(double hours)
        {
            if (!RangeAvailable || service == null) return SaveActionResult.Fail("There is no shooting range or saving is not set up.");
            if (savingBlocked) return SaveActionResult.Fail("Saving is switched off, so no offline payout can be committed.");

            shootingRange.Production.DevRewindSettledTime(hours * 3600d);
            InfinityForge.Industry.IndustryRuntime.LastSettledUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - (long)(hours * 3600d);
            IndustryOffline = InfinityForge.Industry.ProductionEngine.SettleOffline(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            RunOfflineStartup();
            return OfflineSession != null
                ? SaveActionResult.Ok($"Simulated {hours:0.##} h away: earned {OfflineSession.Award.MoneyEarned:0}.")
                : SaveActionResult.Ok($"Simulated {hours:0.##} h away: nothing was earned (no armed robots, or the facility is locked).");
        }
#endif

        /// <summary>Puts the live game back to a blank starting state, ready for a save to be applied.</summary>
        private void ClearLiveState()
        {
            preservedWeapons.Clear();
            preservedShootingRange = null;
            if (shootingRange != null && shootingRange.Facility != null)
            {
                shootingRange.Facility.Reset();
                shootingRange.Production.ImportSnapshot(ProductionSnapshot.Empty());
            }

            if (WeaponsAvailable)
            {
                playerInventory.Inventory.Clear();
                playerInventory.Locks.Clear();
                playerEquipment.ResetToStarter();
            }

            upgrades.State.ResetAll();
            BindProgression();
            ProgressionRuntime.Attributes.ResetAllocated();
            ProgressionRuntime.Talents.ResetAll();
            ProgressionRuntime.Skills.ResetAll();
            SkillXpSources.ClearBuffers();
            InfinityForge.World.WorldRuntime.Reset();
            InfinityForge.Industry.IndustryRuntime.Reset();
            InfinityForge.Industry.MaterialDrops.ClearAll();
            InfinityForge.Extended.ExtendedSave.ResetAll(playerEquipment);   // Phase 10
            if (InfinityForge.World.ArenaDirector.Instance != null) InfinityForge.World.ArenaDirector.Instance.ClearSessionState();
        }

        // ---- Character progression (save version 4) ----

        private void BindProgression()
        {
            if (playerLevel != null && playerLevel.Level != null)
                ProgressionRuntime.Bind(playerLevel.Level, upgrades != null ? upgrades.State : null, playerWallet != null ? playerWallet.Wallet : null);
        }

        private void CaptureProgression(SaveData data)
        {
            var saved = new SavedProgression { xpCurveVersion = 1, migration = preservedProgressionMigration };
            int[] allocated = ProgressionRuntime.Attributes.ExportAllocated();
            for (int i = 0; i < allocated.Length; i++) if (allocated[i] > 0) saved.attributes[((AttributeId)i).ToString()] = allocated[i];
            foreach (var kv in preservedUnknownAttributes) saved.attributes[kv.Key] = kv.Value;
            foreach (var kv in ProgressionRuntime.Talents.Export()) saved.talentRanks[kv.Key] = kv.Value;
            saved.skills = ProgressionRuntime.Skills.Export();
            data.progression = saved;
        }

        private SavedProgressionMigration preservedProgressionMigration;
        private readonly Dictionary<string, int> preservedUnknownAttributes = new Dictionary<string, int>();

        private void RestoreProgression(SaveData data)
        {
            SavedProgression p = data.progression ?? new SavedProgression();
            preservedProgressionMigration = p.migration;
            preservedUnknownAttributes.Clear();

            var attrs = new int[ProgressionBalance.AttributeCount];
            if (p.attributes != null)
                foreach (var kv in p.attributes)
                {
                    if (System.Enum.TryParse(kv.Key, out AttributeId id) && (int)id >= 0 && (int)id < attrs.Length) attrs[(int)id] = kv.Value;
                    else if (kv.Value > 0) preservedUnknownAttributes[kv.Key] = kv.Value;   // unknown attribute name: kept, never lost
                }
            if (!ProgressionRuntime.Attributes.ImportAllocated(attrs))
                Debug.LogWarning("Saved attribute points exceeded the points earned by the character level. They were returned to be spent again (nothing else changed).");
            if (!ProgressionRuntime.Talents.Import(p.talentRanks))
                Debug.LogWarning("Saved talent ranks exceeded the points earned by the character level. They were refunded to be spent again (nothing else changed).");
            ProgressionRuntime.Skills.Import(p.skills);
            SkillXpSources.ClearBuffers();
        }

        private void Apply(SaveData data)
        {
            BindProgression();   // the points checks below need the live level
            playerWallet.Wallet.SetBalance(data.money);
            if (playerLevel != null && playerLevel.Level != null) playerLevel.Level.SetTotalXp(data.totalXp);
            RestoreProgression(data);
            InfinityForge.World.WorldRuntime.Import(data.world);   // Phase 8: unknown ids are kept, invalid values repaired, the current arena falls back to Greenfields
            if (InfinityForge.World.ArenaDirector.Instance != null) InfinityForge.World.ArenaDirector.Instance.ClearSessionState();
            InfinityForge.Industry.IndustryRuntime.Import(data.industry);   // Phase 9: unknown ids are kept, invalid values repaired, completed research is never dropped
            ProgressionRuntime.NotifyBonusesChanged();

            RestoreWeapons(data);
            InfinityForge.Extended.ExtendedSave.Import(data.extended, playerInventory, playerEquipment, playerWallet.Wallet);   // Phase 10 (after the weapons, so duplicate ids are detected)
            RestoreShootingRange(data);

            if (data.characterUpgradeLevels == null) return;
            foreach (KeyValuePair<string, int> entry in data.characterUpgradeLevels)
            {
                upgrades.State.SetLevel(entry.Key, entry.Value); // unknown ids are kept so nothing is lost
            }
        }

        // ---- Shooting range facility (save version 3) ----

        private bool RangeAvailable => shootingRange != null && shootingRange.Facility != null;

        private void CaptureShootingRange(SaveData data)
        {
            // Without a facility component the saved section is written back unchanged, so nothing is lost.
            data.shootingRange = RangeAvailable
                ? ShootingRangeSaveMapper.ToSaved(shootingRange.Facility.ExportState(), shootingRange.Production.ExportSnapshot())
                : preservedShootingRange;
        }

        private void RestoreShootingRange(SaveData data)
        {
            if (!RangeAvailable)
            {
                preservedShootingRange = data.shootingRange;
                return;
            }

            // Restoring never touches the wallet: the facility was already paid for when it was bought.
            // Weapons on robots follow the inventory and equipped weapon: a duplicate id never becomes a second usable
            // weapon, and a weapon that cannot be loaded is kept aside (preservedWeapons) and written back on the next save.
            var unloadable = new List<SavedWeapon>();
            WeaponCatalog catalog = playerInventory != null ? playerInventory.Catalog : null;
            Func<string, bool> definitionExists = id => catalog != null && catalog.TryGetDefinition(id, out _);
            FacilityState state = ShootingRangeSaveMapper.FromSaved(data.shootingRange, definitionExists, loadedWeaponIds, unloadable);
            if (unloadable.Count > 0)
                Debug.LogWarning($"{unloadable.Count} robot weapon(s) in the save could not be loaded and were kept aside.", this);
            preservedWeapons.AddRange(unloadable);
            if (shootingRange.Facility.RestoreState(state, out string problem))
            {
                // Pending remainder and lifetime earnings come back; the runtime clock restarts, so loading pays nothing extra.
                shootingRange.Production.ImportSnapshot(ShootingRangeSaveMapper.ProductionFromSaved(data.shootingRange));
                return;
            }

            Debug.LogError($"The shooting range data in the save could not be loaded: {problem}", this);
            preservedShootingRange = data.shootingRange;
            Block("The shooting range data in your save could not be loaded. Saving is switched off so your save file is not overwritten. Restart the game.");
            throw new InvalidOperationException("Shooting range data could not be loaded: " + problem);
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

            // Weapons on robots are saved with the facility, but they still own their locks.
            if (RangeAvailable)
                foreach (RangeRobot robot in shootingRange.Facility.Robots)
                    if (robot.Weapon != null) knownIds.Add(robot.Weapon.Id);
            if (!RangeAvailable && preservedShootingRange?.robots != null)
                foreach (SavedRangeRobot robot in preservedShootingRange.robots)
                    if (robot?.weapon?.id != null) knownIds.Add(robot.weapon.id);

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
            loadedWeaponIds.Clear();

            if (!WeaponsAvailable)
            {
                // Nothing to restore into: remember everything so the next save does not lose it.
                if (data.equippedWeapon != null) preservedWeapons.Add(data.equippedWeapon);
                if (data.inventoryWeapons != null) preservedWeapons.AddRange(data.inventoryWeapons);
                if (data.preservedWeapons != null) preservedWeapons.AddRange(data.preservedWeapons);
                return;
            }

            WeaponCatalog catalog = playerInventory.Catalog;
            HashSet<string> usedIds = loadedWeaponIds;
            usedIds.Clear();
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
