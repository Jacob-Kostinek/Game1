namespace InfinityForge.Saving
{
    /// <summary>
    /// A weapon as stored in the save file. Holds the exact rolled values, so changing balance settings later
    /// never changes weapons the player already owns. Rarity is stored as its permanent number.
    /// Plain data written by Newtonsoft.Json.
    /// </summary>
    [System.Serializable]
    public class SavedWeapon
    {
        public string id;
        public string definitionId;
        public int rarity;
        public int itemLevel;
        public double damage;
        public double shotsPerSecond;
        public double damageRollQuality;
        public double fireRateRollQuality;
        /// <summary>Phase 9 (save v6). Missing in older saves = 0.</summary>
        public int enhancementRank;
    }
}
