using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public enum DeltaKind
    {
        Same,
        Better,
        Worse
    }

    /// <summary>A comparison of two values: the signed difference, the percentage when it exists, and whether it is good.</summary>
    public readonly struct StatDelta
    {
        public readonly double Current;
        public readonly double Candidate;
        public readonly double Difference;
        public readonly bool HasPercent;
        public readonly double Percent;
        public readonly DeltaKind Kind;

        public StatDelta(double current, double candidate, double difference, bool hasPercent, double percent, DeltaKind kind)
        {
            Current = current;
            Candidate = candidate;
            Difference = difference;
            HasPercent = hasPercent;
            Percent = percent;
            Kind = kind;
        }
    }

    /// <summary>
    /// ONE place for "is this change good, bad or neutral" and how it is written, so every page (inventory, shooting
    /// range, upgrades, training) agrees. Colour always follows whether the change is BENEFICIAL, not whether the
    /// number went up: for a stat where lower is better (respawn time) pass lowerIsBetter. The text always carries
    /// signs and numbers, so it never depends on colour alone. Pure rules, no Unity objects except the label helper.
    /// Style classes (Theme.uss): delta--better (green), delta--worse (red), delta--same (neutral).
    /// </summary>
    public static class StatComparison
    {
        public static StatDelta Compare(double current, double candidate, bool lowerIsBetter = false)
        {
            if (double.IsNaN(current) || double.IsNaN(candidate) || double.IsInfinity(current) || double.IsInfinity(candidate))
                return new StatDelta(current, candidate, 0d, false, 0d, DeltaKind.Same);

            double difference = candidate - current;
            double tolerance = 1e-9d * Math.Max(1d, Math.Max(Math.Abs(current), Math.Abs(candidate)));
            if (Math.Abs(difference) <= tolerance)
                return new StatDelta(current, candidate, 0d, Math.Abs(current) > 1e-12d, 0d, DeltaKind.Same);

            bool increased = difference > 0d;
            DeltaKind kind = increased != lowerIsBetter ? DeltaKind.Better : DeltaKind.Worse;

            // Zero (or almost zero) current value: a percentage would divide by zero, so there is none.
            bool hasPercent = Math.Abs(current) > 1e-12d;
            double percent = hasPercent ? difference / Math.Abs(current) * 100d : 0d;
            return new StatDelta(current, candidate, difference, hasPercent, percent, kind);
        }

        public static string StyleClass(DeltaKind kind)
            => kind == DeltaKind.Better ? "delta--better" : (kind == DeltaKind.Worse ? "delta--worse" : "delta--same");

        /// <summary>"+6.5/s  +12.5%", "-3  -8%" or "no change". With no percentage (current was 0) the text ends with zeroNote, if given.</summary>
        public static string Text(StatDelta delta, string suffix = "", string zeroNote = " (from 0)")
        {
            if (delta.Kind == DeltaKind.Same) return "no change";

            string text = Signed(delta.Difference) + suffix;
            if (delta.HasPercent) text += "  " + Signed(delta.Percent, "0.#") + "%";
            else if (!string.IsNullOrEmpty(zeroNote)) text += zeroNote;
            return text;
        }

        /// <summary>A number with an explicit sign: "+6", "-0.5". Zero has no sign.</summary>
        public static string Signed(double value, string format = null)
        {
            if (Math.Abs(value) < 1e-12d) return "0";
            string number = format != null
                ? Math.Abs(value).ToString(format, System.Globalization.CultureInfo.InvariantCulture)
                : UiFormat.Number(Math.Abs(value));
            return (value > 0d ? "+" : "-") + number;
        }

        /// <summary>Writes the comparison into a label and gives it the matching colour class (and no other comparison class).</summary>
        public static void Apply(Label label, StatDelta delta, string suffix = "", string zeroNote = " (from 0)")
        {
            label.text = Text(delta, suffix, zeroNote);
            SetKind(label, delta.Kind);
        }

        public static void SetKind(VisualElement element, DeltaKind kind)
        {
            element.RemoveFromClassList("delta--better");
            element.RemoveFromClassList("delta--worse");
            element.RemoveFromClassList("delta--same");
            element.AddToClassList(StyleClass(kind));
            // Inline colour as well as the class, so no other stylesheet rule can turn a better/worse change back to plain white.
            element.style.color = kind == DeltaKind.Better ? BetterColor : (kind == DeltaKind.Worse ? WorseColor : SameColor);
        }

        public static Color BetterColor => new Color32(74, 222, 128, 255);   // green
        public static Color WorseColor => new Color32(255, 99, 99, 255);     // red
        public static Color SameColor => new Color32(169, 182, 202, 255);    // grey
    }

    /// <summary>Colour helpers shared by the pages.</summary>
    public static class UiColors
    {
        /// <summary>
        /// Lightens a dark colour (a Common rarity grey, for instance) until it reads on the dark panels, keeping
        /// its hue. Bright colours are returned unchanged. Used for TEXT and borders only; the config keeps its value.
        /// </summary>
        public static Color Readable(Color color)
        {
            const float target = 0.62f;
            float luminance = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            if (luminance >= target) return color;

            float t = Mathf.Clamp01((target - luminance) / (1f - luminance));
            Color lighter = Color.Lerp(color, Color.white, t);
            lighter.a = color.a;
            return lighter;
        }
    }
}
