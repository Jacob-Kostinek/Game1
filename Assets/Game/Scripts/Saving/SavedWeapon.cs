namespace InfinityForge.Saving
{
    /// <summary>
    /// A weapon as stored in the save file. Holds the exact rolled values, so changing balance settings later
    /// never changes weapons the player already owns. Rarity is stored as its permanent number.
    /// Plain data written by Newtonsoft.Json.
    /// </summary>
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
    }
}
