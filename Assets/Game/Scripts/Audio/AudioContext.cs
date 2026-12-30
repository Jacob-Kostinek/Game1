namespace InfinityForge.Audio
{
    /// <summary>One-way flags the UI sets for the audio system (which ambience belongs to what the player is looking at). Holds no logic.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class AudioContext
    {
        /// <summary>True while the Shooting Range's Range View picture is being drawn: the facility hum fades in over the arena's wind.</summary>
        public static bool RangeViewOpen { get; set; }
    }
}
