namespace InfinityForge.Core
{
    /// <summary>
    /// "Arena combat is paused": player movement and shooting, enemy movement and attacks, enemy spawning and
    /// bullets in flight stop while this is on. It does NOT touch Time.timeScale, so production, passive income,
    /// automation, saving and the interface keep running. Anything that opens a page which should pause combat calls
    /// Push, and Pop when it closes (every Push needs one Pop). Gameplay scripts only read IsPaused.
    /// The cleanup attribute resets the counter when Play Mode starts (Unity 6.7 keeps statics between runs).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class CombatPause
    {
        private static int requests;

        public static bool IsPaused => requests > 0;

        public static void Push() => requests++;

        public static void Pop()
        {
            if (requests > 0) requests--;
        }
    }
}
