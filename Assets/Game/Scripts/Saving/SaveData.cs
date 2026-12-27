using System.Collections.Generic;

namespace InfinityForge.Saving
{
    /// <summary>
    /// Everything stored in the save file. Plain data only, written with Newtonsoft.Json (not Unity's serializer). When this shape changes, raise CurrentVersion
    /// and add a step to SaveMigration so old saves keep working. Never discard player progression silently.
    /// </summary>
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>Unix time (seconds, UTC) of the last save. Used later for offline progression.</summary>
        public long lastSavedUnixSeconds;

        public double money;

        /// <summary>Total character XP. The level is derived from this using the current XP curve.</summary>
        public long totalXp;

        /// <summary>Character upgrade levels keyed by each upgrade's permanent id.</summary>
        public Dictionary<string, int> characterUpgradeLevels = new Dictionary<string, int>();
    }
}
