using System.Collections.Generic;
using InfinityForge.World;

namespace InfinityForge.Saving
{
    /// <summary>
    /// Everything stored in the save file. Plain data only, written with Newtonsoft.Json (not Unity's serializer). When this shape changes, raise CurrentVersion
    /// and add a step to SaveMigration so old saves keep working. Never discard player progression silently.
    /// </summary>
    public class SaveData
    {
        public const int CurrentVersion = 7;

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

        // --- Added in version 4 (Phase 7: character progression) ---

        /// <summary>Attributes, skills, talents and migration info. Null in older saves (the migration creates it). Points and levels are DERIVED, not saved.</summary>
        public SavedProgression progression;

        // --- Added in version 5 (Phase 8: dimensions, arenas, bosses) ---

        /// <summary>Current arena, unlocked arenas, upgrade ranks, selected populations, mastery, statistics and boss progress. Null in older saves (the migration creates it).</summary>
        public SavedWorld world;

        // --- Added in version 6 (Phase 9: industry) ---

        /// <summary>Materials (with fractional remainders and lifetime totals), blueprints, mining, manufacturing, research, automation, statistics and the production timestamp. Null in older saves.</summary>
        public InfinityForge.Industry.SavedIndustry industry;

        // --- Added in version 7 (Phase 10: extended progression) ---

        /// <summary>Armour and accessories, secondary weapon, pets, bestiary mastery, collections, achievements, titles, statistics counters, shop, consumables, challenge records, endgame milestones. Null in older saves (the migration creates it).</summary>
        public InfinityForge.Extended.SavedExtended extended;
    }

    /// <summary>
    /// Phase 7 progression data. Earned attribute/talent points are NOT stored: they derive from the character level (stored as total XP), so a point can never be granted twice.
    /// Only what the player chose is stored: allocated attributes (by name), talent ranks (by stable id) and skill XP (by stable id). Unknown ids are written back untouched.
    /// </summary>
    public class SavedProgression
    {
        /// <summary>1 = the Phase 7 XP curve. Saves with a lower value (or none) are migrated by SaveMigration.</summary>
        public int xpCurveVersion = 1;

        /// <summary>Allocated attribute points keyed by attribute name (Power, Vitality ...).</summary>
        public Dictionary<string, int> attributes = new Dictionary<string, int>();

        /// <summary>Purchased talent ranks keyed by talent id.</summary>
        public Dictionary<string, int> talentRanks = new Dictionary<string, int>();

        /// <summary>Skill XP keyed by skill id (level and milestones are derived; the announced milestone prevents repeated notifications).</summary>
        public List<InfinityForge.Progression.SkillState.SavedSkill> skills = new List<InfinityForge.Progression.SkillState.SavedSkill>();

        /// <summary>Filled when an older save was migrated (kept for support and for the dev tools).</summary>
        public SavedProgressionMigration migration;
    }

    public class SavedProgressionMigration
    {
        public int fromVersion;
        public long originalTotalXp;
        public long migratedTotalXp;
    }
}
