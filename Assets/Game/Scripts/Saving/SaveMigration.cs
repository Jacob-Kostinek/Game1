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

                    case 4:
                        // Version 5 adds the Phase 8 world section. Nothing is removed or changed: every existing player starts in Greenfields (the only
                        // arena that existed), which is unlocked. Other arenas, upgrades, mastery, statistics and boss progress start empty.
                        // Money, XP, progression, skills, talents, inventory, equipment, the shooting range and offline state are untouched.
                        if (root["world"] == null || root["world"].Type == JTokenType.Null)
                        {
                            root["world"] = new JObject
                            {
                                ["currentArena"] = "greenfields",
                                ["arenas"] = new JArray(new JObject { ["id"] = "greenfields", ["unlocked"] = true, ["selectedPopulation"] = -1 }),
                                ["bosses"] = new JArray()
                            };
                        }
                        root["version"] = 5;
                        version = 5;
                        break;

                    case 5:
                        // Version 6 adds the Phase 9 industry section. Nothing is removed or changed. A missing section means: no materials, only the starter
                        // blueprints, every facility locked, no research, no automation. Existing weapons have no enhancement field, which reads as rank 0.
                        // Money, XP, progression, skills, talents, inventory, equipment, locks, the shooting range, the world and offline state are untouched.
                        if (root["industry"] == null || root["industry"].Type == JTokenType.Null)
                            root["industry"] = new JObject { ["version"] = 1, ["lastSettledUnix"] = 0 };
                        root["version"] = 6;
                        version = 6;
                        break;

                    case 6:
                        // Version 7 adds the Phase 10 extended section. Nothing is removed or changed. legacyInit tells the loader to initialise achievements, mastery and
                        // collections silently from the reliable historical statistics (no rewards are paid for history). Existing weapons, equipment, locks and everything else are untouched.
                        if (root["extended"] == null || root["extended"].Type == JTokenType.Null)
                            root["extended"] = new JObject { ["version"] = 1, ["legacyInit"] = true };
                        root["version"] = 7;
                        version = 7;
                        break;

                    default:
                        return false;
                }
            }
            return true;
        }
    }
}
