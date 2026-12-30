using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Drives one ".bar" element (see Theme.uss): sets how full it is and its text. Reusable for any bar
    /// (player health, XP, later enemy or boss bars on screen). It only presents values it is given.
    ///
    /// Text rule (shared by every bar in the game): the bar itself stays clean. The text label is moved out of the bar into a label placed
    /// directly ABOVE it, right-aligned (or into a host row you pass in, for compact cards), so it can never be clipped by the bar's height or
    /// lose contrast against the fill. Progress labels of the form "current / required ..." also get the percentage appended. The only exception
    /// is a bar with the class "bar--inside" (HUD health and XP, boss bars): there the text stays inside, centred, with a shadow.
    /// </summary>
    public sealed class StatBarView
    {
        private readonly VisualElement bar;
        private readonly VisualElement fill;
        private readonly Label text;
        private readonly bool inside;
        private bool placed;
        private float lastFraction = -1f;
        private string lastText;

        /// <param name="bar">The ".bar" element.</param>
        /// <param name="labelHost">Optional: put the label into this container (for example a card's title row) instead of above the bar.</param>
        /// <param name="labelIndex">Position inside <paramref name="labelHost"/> (-1 = end).</param>
        public StatBarView(VisualElement bar, VisualElement labelHost = null, int labelIndex = -1)
        {
            this.bar = bar;
            fill = bar.Q(className: "bar__fill");
            text = bar.Q<Label>(className: "bar__text");
            inside = bar.ClassListContains("bar--inside");
            if (text == null || inside) return;

            text.RemoveFromClassList("bar__text");
            text.AddToClassList("bar-label");
            text.RemoveFromHierarchy();
            if (labelHost != null)
            {
                text.AddToClassList("bar-label--inline");
                if (labelIndex >= 0 && labelIndex <= labelHost.childCount) labelHost.Insert(labelIndex, text); else labelHost.Add(text);
                placed = true;
            }
            else if (!TryPlaceAbove())
            {
                bar.RegisterCallback<AttachToPanelEvent>(_ => TryPlaceAbove());   // the bar was not in its parent yet
            }
        }

        private bool TryPlaceAbove()
        {
            if (placed) return true;
            VisualElement parent = bar.parent;
            if (parent == null) return false;
            parent.Insert(parent.IndexOf(bar), text);
            placed = true;
            return true;
        }

        public void Set(float fraction, string label)
        {
            if (float.IsNaN(fraction)) fraction = 0f;
            fraction = Mathf.Clamp01(fraction);
            if (!Mathf.Approximately(fraction, lastFraction))
            {
                lastFraction = fraction;
                if (fill != null)
                {
                    fill.style.width = Length.Percent(fraction * 100f);
                    fill.style.minWidth = fraction > 0f ? 3f : 0f;          // any progress stays visible; zero shows an empty bar
                }
                bar.EnableInClassList("bar--full", fraction >= 1f);
                bar.EnableInClassList("bar--empty", fraction <= 0f);
            }

            if (text == null) return;
            string shown = label;
            if (!inside && !string.IsNullOrEmpty(label) && label.Contains(" / "))
                shown = label + "  (" + (fraction * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%)";
            if (shown != lastText)
            {
                lastText = shown;
                text.text = shown;
                text.style.display = string.IsNullOrEmpty(shown) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }
    }
}
