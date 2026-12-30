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

                    case 2:
                        // Version 3 only ADDS the shooting range section. A missing section means a locked facility,
                        // so existing players keep all progression and start with the range locked.
                        root["version"] = 3;
                        version = 3;
                        break;

                    case 3:
                        // Version 4 adds the Phase 7 progression section and a new character XP curve. Nothing is removed. The XP is raised
                        // (never lowered) if the new curve would give a LOWER level than the old curve did, so the character keeps its level.
                        // Attribute and talent points are derived from the level, so old characters receive their points retroactively and
                        // exactly once. Training, money, inventory, equipment, locks, robots and range upgrades are untouched.
                        {
                            long oldXp = root.Value<long?>("totalXp") ?? 0L;
                            long newXp = InfinityForge.Progression.ProgressionRuntime.MigrateLegacyXp(oldXp);
                            root["totalXp"] = newXp;
                            if (root["progression"] == null || root["progression"].Type == JTokenType.Null)
                            {
                                root["progression"] = new JObject
                                {
                                    ["xpCurveVersion"] = 1,
                                    ["migration"] = new JObject { ["fromVersion"] = 3, ["originalTotalXp"] = oldXp, ["migratedTotalXp"] = newXp }
                                };
                            }
                            root["version"] = 4;
                            version = 4;
                        }
                        break;

                    default:
                        return false;
                }
            }
            return true;
        }
    }
}
