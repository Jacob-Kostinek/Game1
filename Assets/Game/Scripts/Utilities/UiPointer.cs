using UnityEngine;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// Tells gameplay whether the mouse is over an on-screen panel, so clicking a button does not also
    /// fire the weapon. Any number of panels can call ReportOver() every frame while the mouse is over them;
    /// gameplay reads IsOverUi. The value lasts about one frame, so it needs no resetting.
    /// The cleanup attribute resets static state when Play Mode starts (Unity 6.7 keeps statics between runs).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class UiPointer
    {
        // Frame number + 1 of the latest report; 0 means never.
        private static int lastReportFrame;

        public static bool IsOverUi => lastReportFrame != 0 && (Time.frameCount + 1) - lastReportFrame <= 1;

        public static void ReportOver() => lastReportFrame = Time.frameCount + 1;
    }
}
