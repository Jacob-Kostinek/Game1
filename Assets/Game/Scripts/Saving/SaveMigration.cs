using Newtonsoft.Json.Linq;

namespace InfinityForge.Saving
{
    /// <summary>
    /// Upgrades older save files to the current version, one version at a time.
    /// To add a new version: bump SaveData.CurrentVersion and add a case that rewrites the JSON from the
    /// previous version's shape (for example renaming or adding fields) and sets "version".
    /// </summary>
    public static class SaveMigration
    {
        /// <summary>Returns false if the file is not a valid save (missing or invalid version).</summary>
        public static bool TryMigrate(JObject root)
        {
            int version = root.Value<int?>("version") ?? 0;
            if (version < 1 || version > SaveData.CurrentVersion) return false;

            while (version < SaveData.CurrentVersion)
            {
                switch (version)
                {
                    case 1:
                        // Version 2 only ADDS fields (weapons, equipment, locks). Missing fields keep their defaults.
                        root["version"] = 2;
                        version = 2;
                        break;

                    default:
                        return false;
                }
            }
            return true;
        }
    }
}
