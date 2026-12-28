using System.Collections.Generic;

namespace InfinityForge.Saving
{
    /// <summary>
    /// Everything stored in the save file. Plain data only, written with Newtonsoft.Json (not Unity's serializer). When this shape changes, raise CurrentVersion
    /// and add a step to SaveMigration so old saves keep working. Never discard player progression silently.
    /// </summary>
    public class SaveData
    {
        public const int CurrentVersion = 3;

        public int version = CurrentVersion;

        /// <summary>Unix time (seconds, UTC) of the last save. Used later for offline progression.</summary>
        public long lastSavedUnixSeconds;

        public double money;

        /// <summary>Total character XP. The level is derived from this using the current XP curve.</summary>
        public long totalXp;

        /// <summary>Character upgrade levels keyed by each upgrade's permanent id.</summary>
        public Dictionary<string, int> characterUpgradeLevels = new Dictionary<string, int>();

        // --- Added in version 2 ---

        /// <summary>Weapons in the inventory (not the equipped one).</summary>
        public List<SavedWeapon> inventoryWeapons = new List<SavedWeapon>();

        /// <summary>The equipped primary weapon. Null means none was saved (the starter weapon is used).</summary>
        public SavedWeapon equippedWeapon;

        /// <summary>Unique ids of locked weapons.</summary>
        public List<string> lockedWeaponIds = new List<string>();

        /// <summary>
        /// Weapon entries that could not be loaded (unknown type, bad numbers, duplicate id, no room).
        /// They are written back unchanged on every save so nothing is lost, and tried again on each load.
        /// </summary>
        public List<SavedWeapon> preservedWeapons = new List<SavedWeapon>();

        // --- Added in version 3 ---

        /// <summary>The shooting range facility. Null means the facility is locked (or the save is older than version 3).</summary>
        public SavedShootingRange shootingRange;
    }
}
