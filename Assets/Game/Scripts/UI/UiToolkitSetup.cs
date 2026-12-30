using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>Shared setup for every UI Toolkit document, so all pages get the same theme.</summary>
    public static class UiToolkitSetup
    {
        /// <summary>The class on a document root that makes the theme variables (colors, sizes) available.</summary>
        public const string ThemeClass = "theme";

        public static void ApplyTheme(VisualElement documentRoot, StyleSheet theme)
        {
            documentRoot.AddToClassList(ThemeClass);
            UiLayout.Register(documentRoot);
            if (theme != null && !documentRoot.styleSheets.Contains(theme)) documentRoot.styleSheets.Add(theme);
        }

        /// <summary>Makes an element and everything inside it ignore the mouse (for display-only layers such as the HUD).</summary>
        public static void MakeNonInteractive(VisualElement root)
        {
            root.pickingMode = PickingMode.Ignore;
            root.Query<VisualElement>().ForEach(element => element.pickingMode = PickingMode.Ignore);
        }
    }
}
