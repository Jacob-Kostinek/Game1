using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Tells the game when a text box has keyboard focus, so typing in a search field never triggers page shortcuts
    /// (typing "g" must not open the Shooting Range). A box that has been removed from the screen no longer counts.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class UiTextFocus
    {
        private static VisualElement focused;

        public static bool Active
        {
            get
            {
                if (focused == null) return false;
                if (focused.panel == null) { focused = null; return false; }
                return true;
            }
        }

        public static void Register(VisualElement textField)
        {
            textField.RegisterCallback<FocusInEvent>(_ => focused = textField);
            textField.RegisterCallback<FocusOutEvent>(_ => { if (focused == textField) focused = null; });
        }
    }
}
