namespace InfinityForge.Progression
{
    /// <summary>Describes how much XP each character level needs. Lets the level rules stay free of Unity assets.</summary>
    public interface ILevelCurve
    {
        int MaxLevel { get; }

        /// <summary>XP needed to go from the given level to the next. 0 at or above the max level.</summary>
        long XpToNextLevel(int level);
    }
}
