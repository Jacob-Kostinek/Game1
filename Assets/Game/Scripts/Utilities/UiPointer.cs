namespace InfinityForge.Utilities
{
    /// <summary>
    /// Tells gameplay whether the mouse is currently over an on-screen panel, so clicking a button
    /// does not also fire the weapon. UI sets it every frame; gameplay reads it.
    /// The cleanup attribute resets this value when Play Mode starts (Unity 6.7 keeps statics between runs).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class UiPointer
    {
        public static bool IsOverUi { get; set; }
    }
}
