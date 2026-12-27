using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>
    /// Shared look of the temporary interface: colors and screen scaling in one place.
    /// Rarity colors live in the Weapon Generation Config. The real interface theme comes in the visual milestone.
    /// </summary>
    public static class UiTheme
    {
        public static Color Better => new Color(0.35f, 0.90f, 0.35f);
        public static Color Worse => new Color(1.00f, 0.35f, 0.35f);
        public static Color Neutral => Color.white;
        public static Color Muted => new Color(0.70f, 0.70f, 0.70f);
        public static Color SelectedBackground => new Color(0.55f, 0.75f, 1.00f);

        /// <summary>Scales the temporary panels with screen height (1080 tall = 1.0).</summary>
        public static float ScaleFactor => Mathf.Clamp(Screen.height / 1080f, 0.75f, 2.5f);

        public static Color ColorFor(StatChange change)
        {
            switch (change)
            {
                case StatChange.Better: return Better;
                case StatChange.Worse: return Worse;
                default: return Neutral;
            }
        }
    }
}
