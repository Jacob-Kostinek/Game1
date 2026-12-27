using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Drives one ".bar" element (see Theme.uss): sets how full it is and its text. Reusable for any bar
    /// (player health, XP, later enemy or boss bars on screen). It only presents values it is given.
    /// </summary>
    public sealed class StatBarView
    {
        private readonly VisualElement fill;
        private readonly Label text;
        private float lastFraction = -1f;
        private string lastText;

        public StatBarView(VisualElement bar)
        {
            fill = bar.Q(className: "bar__fill");
            text = bar.Q<Label>(className: "bar__text");
        }

        public void Set(float fraction, string label)
        {
            fraction = Mathf.Clamp01(fraction);
            if (!Mathf.Approximately(fraction, lastFraction))
            {
                lastFraction = fraction;
                if (fill != null) fill.style.width = Length.Percent(fraction * 100f);
            }

            if (text != null && label != lastText)
            {
                lastText = label;
                text.text = label;
            }
        }
    }
}
