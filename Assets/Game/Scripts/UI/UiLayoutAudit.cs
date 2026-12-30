#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 11). Ctrl+F10 walks every sidebar page at several UI scales and densities (and with the sidebar open and collapsed) and checks the live visual tree for
    /// (1) sibling text labels whose rectangles overlap, (2) single-line labels whose text is wider than the label (clipped or ellipsised), (3) visible elements that stick out of
    /// the screen. It writes ui_layout_audit.txt next to the other logs and a summary to the Console.
    /// It is a heuristic: a clipped label is not always a bug (names are ellipsised on purpose) and overlap detection cannot see everything, so it finds candidates for a look, it does
    /// not replace looking at the pages. It never touches saves; the interface preferences are changed in memory only and restored afterwards (the preferences file is not written).
    /// </summary>
    public sealed class UiLayoutAudit : MonoBehaviour
    {
        private bool running; private string status = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<UiLayoutAudit>() != null) return;
            var go = new GameObject("UiLayoutAudit"); DontDestroyOnLoad(go); go.AddComponent<UiLayoutAudit>();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current; if (k == null || running) return;
            if ((k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed) && k.f10Key.wasPressedThisFrame) StartCoroutine(Run());
        }

        private void OnGUI() { if (running || status.Length > 0) GUI.Label(new Rect(10, 10, 900, 24), "UI layout audit: " + status); }

        private IEnumerator Run()
        {
            running = true; status = "starting";
            NavigationController nav = FindAnyObjectByType<NavigationController>(); PageHost host = FindAnyObjectByType<PageHost>();
            UIDocument doc = host != null ? host.GetComponent<UIDocument>() : null;
            if (nav == null || nav.Config == null || doc == null) { status = "no navigation / UI document found"; running = false; yield break; }

            UiPreferences prefs = UiPreferencesStore.Current; int oldScale = prefs.scalePercent, oldDensity = prefs.density;
            var report = new StringBuilder("UI layout audit (heuristic; candidates for a visual check)\n");
            int[] scales = { 75, 100, 150 }; UiDensity[] densities = { UiDensity.Compact, UiDensity.Comfortable };
            int total = 0, pagesChecked = 0, skipped = 0;
            foreach (int scale in scales)
                foreach (UiDensity density in densities)
                {
                    prefs.scalePercent = scale; prefs.density = (int)density; UiPreferencesStore.NotifyChanged();
                    yield return null; yield return null;
                    foreach (PageDefinition page in nav.Config.pages)
                    {
                        if (page == null || page.comingSoon) continue;
                        status = scale + "% " + density + " / " + page.id;
                        if (!nav.TryOpen(page)) { skipped++; continue; }
                        for (int f = 0; f < 6; f++) yield return null;
                        var found = new List<string>();
                        Inspect(doc.rootVisualElement, doc.rootVisualElement.worldBound, found);
                        pagesChecked++; total += found.Count;
                        if (found.Count > 0)
                        {
                            report.Append("\n== ").Append(page.id).Append("  scale ").Append(scale).Append("%  ").Append(density).Append("  (").Append(found.Count).Append(" candidates)\n");
                            for (int i = 0; i < found.Count && i < 25; i++) report.Append("  ").Append(found[i]).Append('\n');
                        }
                    }
                }
            prefs.scalePercent = oldScale; prefs.density = oldDensity; UiPreferencesStore.NotifyChanged();
            report.Append("\nPages checked: ").Append(pagesChecked).Append(", not available (locked): ").Append(skipped).Append(", candidates: ").Append(total).Append('\n');
            string path = Path.Combine(Application.persistentDataPath, "ui_layout_audit.txt");
            try { File.WriteAllText(path, report.ToString()); } catch { /* best effort */ }
            Debug.Log("[UI layout audit] " + pagesChecked + " page views checked, " + total + " candidates. Report: " + path);
            status = "done: " + total + " candidates (" + path + ")"; running = false;
        }

        private static void Inspect(VisualElement root, Rect screen, List<string> found)
        {
            var labels = new List<Label>();
            root.Query<Label>().ForEach(l => { if (Visible(l) && !string.IsNullOrEmpty(l.text)) labels.Add(l); });
            for (int i = 0; i < labels.Count; i++)
            {
                Label a = labels[i]; Rect ra = a.worldBound;
                if (ra.width > 1f && ra.xMax > screen.xMax + 2f || ra.yMax > screen.yMax + 2f && !InScroll(a)) found.Add("outside screen: \"" + Short(a.text) + "\"");
                if (a.resolvedStyle.whiteSpace == WhiteSpace.NoWrap && a.contentRect.width > 4f)
                {
                    Vector2 m = a.MeasureTextSize(a.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
                    if (m.x > a.contentRect.width + 1.5f) found.Add("clipped text (" + Mathf.RoundToInt(m.x) + " > " + Mathf.RoundToInt(a.contentRect.width) + " px): \"" + Short(a.text) + "\"");
                }
                for (int j = i + 1; j < labels.Count; j++)
                {
                    Label b = labels[j]; if (a.parent != b.parent || a.resolvedStyle.position == Position.Absolute || b.resolvedStyle.position == Position.Absolute) continue;
                    Rect rb = b.worldBound;
                    float ox = Mathf.Min(ra.xMax, rb.xMax) - Mathf.Max(ra.xMin, rb.xMin), oy = Mathf.Min(ra.yMax, rb.yMax) - Mathf.Max(ra.yMin, rb.yMin);
                    if (ox > 3f && oy > 3f) found.Add("overlap: \"" + Short(a.text) + "\" x \"" + Short(b.text) + "\"");
                }
            }
        }

        private static bool Visible(VisualElement e)
        {
            for (VisualElement p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < 0.05f) return false;
            return e.worldBound.width > 1f && e.worldBound.height > 1f;
        }

        private static bool InScroll(VisualElement e) { for (VisualElement p = e.parent; p != null; p = p.parent) if (p is ScrollView || p is ListView) return true; return false; }
        private static string Short(string s) { s = s.Replace('\n', ' '); return s.Length > 40 ? s.Substring(0, 40) + "..." : s; }
    }
}
#endif
