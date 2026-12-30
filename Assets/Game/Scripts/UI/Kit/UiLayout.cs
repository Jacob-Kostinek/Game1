using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Applies the interface preferences: the density class on every themed document root and the scale on the panel settings.
    /// Every document registers its root through <see cref="UiToolkitSetup.ApplyTheme"/>, so pages, HUD, navigation and dialogs all follow.
    /// The scale works by changing the PanelSettings reference resolution at runtime; the original values are restored when the game stops,
    /// so the asset in the project is never left changed.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class UiLayout
    {
        private static List<VisualElement> roots;
        private static List<PanelSettings> panels;
        private static List<Vector2Int> originalReference;
        private static List<float> originalScale;

        private static List<VisualElement> Roots { get { return roots ?? (roots = new List<VisualElement>()); } }

        public static void Register(VisualElement root)
        {
            if (root == null) return;
            if (!Roots.Contains(root)) Roots.Add(root);
            ApplyDensity(root, UiPreferencesStore.Current.Density);
        }

        public static void ApplyDensity(VisualElement root, UiDensity density)
        {
            root.RemoveFromClassList("density--compact"); root.RemoveFromClassList("density--standard"); root.RemoveFromClassList("density--comfortable");
            root.AddToClassList(UiPreferences.DensityClass(density));
        }

        /// <summary>Re-applies the stored preferences to every registered root and to the panel settings in the scene.</summary>
        public static void ApplyAll()
        {
            UiPreferences p = UiPreferencesStore.Current;
            // a root may not be attached to its panel yet when it registers, so detached roots are kept (and updated); only the oldest are dropped when the list grows
            while (Roots.Count > 48) Roots.RemoveAt(0);
            for (int i = 0; i < Roots.Count; i++) if (Roots[i] != null) ApplyDensity(Roots[i], p.Density);
            ApplyScale(p.scalePercent);
        }

        public static void ApplyScale(int scalePercent)
        {
            if (panels == null) { panels = new List<PanelSettings>(); originalReference = new List<Vector2Int>(); originalScale = new List<float>(); }
            UIDocument[] docs = Object.FindObjectsByType<UIDocument>();
            for (int i = 0; i < docs.Length; i++)
            {
                PanelSettings ps = docs[i] != null ? docs[i].panelSettings : null;
                if (ps == null || panels.Contains(ps)) continue;
                panels.Add(ps); originalReference.Add(ps.referenceResolution); originalScale.Add(ps.scale);
            }
            for (int i = 0; i < panels.Count; i++)
            {
                PanelSettings ps = panels[i];
                if (ps == null) continue;
                if (ps.scaleMode == PanelScaleMode.ScaleWithScreenSize)
                {
                    Vector2Int want = UiPreferences.ReferenceResolutionFor(originalReference[i], scalePercent);
                    if (ps.referenceResolution != want) ps.referenceResolution = want;      // only when it really changes: a repeated assignment would re-layout the panel
                }
                else if (ps.scaleMode == PanelScaleMode.ConstantPixelSize)
                {
                    float want = originalScale[i] * scalePercent / 100f;
                    if (!Mathf.Approximately(ps.scale, want)) ps.scale = want;
                }
            }
        }

        /// <summary>Puts the panel settings back exactly as the project asset has them (called when the game stops).</summary>
        public static void RestorePanels()
        {
            if (panels == null) return;
            for (int i = 0; i < panels.Count; i++)
            {
                if (panels[i] == null) continue;
                panels[i].referenceResolution = originalReference[i];
                panels[i].scale = originalScale[i];
            }
            panels.Clear(); originalReference.Clear(); originalScale.Clear();
        }
    }
}
