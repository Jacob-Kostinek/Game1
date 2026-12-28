#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.StyleLab.UIBoards
{
    public enum IconStyle { Outline = 0, Filled = 1, Duotone = 2 }

    /// <summary>One UI colour palette (P1 = original proposal, P2 = adjusted for accessibility). Plain data.</summary>
    public class BoardPalette
    {
        public string name;
        public Color bg, panel, panelRaised, border, borderStrong;
        public Color accent, accentText, buttonFill, buttonText, buttonHover;
        public Color text, textSecondary, textDisabled, disabledFill;
        public Color currency, positive, negative, neutral;
        public Color selectedFill, hoverFill, trackBack, scrollThumb;
        /// <summary>0 = show rarity colours exactly as defined; &gt;0 = lighten low-contrast rarity colours for TEXT only.</summary>
        public float rarityTextLift;

        public static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        /// <summary>P1: the preliminary palette from the approved V1 proposal.</summary>
        public static BoardPalette P1()
        {
            return new BoardPalette
            {
                name = "P1 original",
                bg = Hex("#0F131B"), panel = Hex("#1C2430"), panelRaised = Hex("#243044"), border = Hex("#344152"), borderStrong = Hex("#4A5B72"),
                accent = Hex("#3B82F6"), accentText = Hex("#3B82F6"), buttonFill = Hex("#3B82F6"), buttonText = Color.white, buttonHover = Hex("#5B9BFF"),
                text = Hex("#F1F5F9"), textSecondary = Hex("#94A3B8"), textDisabled = Hex("#5B6B80"), disabledFill = Hex("#222B38"),
                currency = Hex("#F4C542"), positive = Hex("#4ADE80"), negative = Hex("#F87171"), neutral = Hex("#94A3B8"),
                selectedFill = Hex("#1F3556"), hoverFill = Hex("#2A3648"), trackBack = Hex("#141A24"), scrollThumb = Hex("#4A5B72"),
                rarityTextLift = 0f
            };
        }

        /// <summary>P2: stronger panel separation and borders, lighter accent text, darker button fill so white text reaches AA.</summary>
        public static BoardPalette P2()
        {
            return new BoardPalette
            {
                name = "P2 adjusted",
                bg = Hex("#0A0E15"), panel = Hex("#1B2432"), panelRaised = Hex("#263349"), border = Hex("#52647C"), borderStrong = Hex("#6B7F99"),
                accent = Hex("#3B82F6"), accentText = Hex("#60A5FA"), buttonFill = Hex("#2563EB"), buttonText = Color.white, buttonHover = Hex("#3B7BF5"),
                text = Hex("#F8FAFC"), textSecondary = Hex("#A9B6CA"), textDisabled = Hex("#7B8BA1"), disabledFill = Hex("#202A39"),
                currency = Hex("#F4C542"), positive = Hex("#4ADE80"), negative = Hex("#FB7B7B"), neutral = Hex("#A9B6CA"),
                selectedFill = Hex("#1D3A66"), hoverFill = Hex("#2C3B52"), trackBack = Hex("#111824"), scrollThumb = Hex("#6B7F99"),
                rarityTextLift = 1f
            };
        }

        // WCAG relative luminance / contrast ratio of two sRGB colours
        public static float Luminance(Color c)
        {
            return 0.2126f * Lin(c.r) + 0.7152f * Lin(c.g) + 0.0722f * Lin(c.b);
        }

        private static float Lin(float v)
        {
            return v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        }

        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            float hi = Mathf.Max(la, lb), lo = Mathf.Min(la, lb);
            return (hi + 0.05f) / (lo + 0.05f);
        }

        /// <summary>Rarity colour for TEXT on this palette's panel. The rarity DEFINITION (config colour) is never changed.</summary>
        public Color RarityText(int rarity)
        {
            Color raw = LabLoot.Colors[rarity];
            if (rarityTextLift <= 0f) return raw;
            // lighten only colours whose contrast against the panel is below 4.5:1
            Color c = raw;
            for (int i = 0; i < 12 && Contrast(c, panel) < 4.5f; i++) c = Color.Lerp(c, Color.white, 0.1f);
            return c;
        }
    }

    /// <summary>A heading + body font pairing. Fonts are loaded from Resources/Fonts; missing files fall back to the built-in font.</summary>
    public class BoardFontSet
    {
        public string name;
        public string headingFile, headingBoldFile, bodyFile, bodyBoldFile;
        public Font heading, headingBold, body, bodyBold;
        public bool anyMissing;
        public string note = "";

        public static BoardFontSet Load(string label, string headingSemi, string headingBold, string bodyRegular, string bodySemi)
        {
            BoardFontSet s = new BoardFontSet { name = label, headingFile = headingSemi, headingBoldFile = headingBold, bodyFile = bodyRegular, bodyBoldFile = bodySemi };
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            s.heading = Get(headingSemi, fallback, s);
            s.headingBold = Get(headingBold, fallback, s);
            s.body = Get(bodyRegular, fallback, s);
            s.bodyBold = Get(bodySemi, fallback, s);
            return s;
        }

        public static BoardFontSet Builtin()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return new BoardFontSet { name = "Unity default (baseline)", heading = f, headingBold = f, body = f, bodyBold = f, note = "Built-in font, shown for comparison only." };
        }

        private static Font Get(string file, Font fallback, BoardFontSet set)
        {
            if (string.IsNullOrEmpty(file)) return fallback;
            Font f = Resources.Load<Font>("Fonts/" + file);
            if (f == null)
            {
                set.anyMissing = true;
                set.note += (set.note.Length > 0 ? ", " : "Missing: ") + file + ".ttf";
                return fallback;
            }
            return f;
        }
    }

    public enum TextRole { Title, Heading, Subheading, Body, BodyBold, Small, Number, NumberBig }

    /// <summary>Everything a board page needs to style itself: palette, font pairing, icon style.</summary>
    public class BoardTheme
    {
        public BoardPalette pal;
        public BoardFontSet fonts;
        public IconStyle icons;

        public string Label { get { return pal.name + " | " + fonts.name + " | icons " + icons; } }

        public void ApplyText(VisualElement e, TextRole role, Color? color = null)
        {
            Font f;
            int size;
            switch (role)
            {
                case TextRole.Title: f = fonts.headingBold; size = 30; break;
                case TextRole.Heading: f = fonts.headingBold; size = 22; break;
                case TextRole.Subheading: f = fonts.heading; size = 17; break;
                case TextRole.BodyBold: f = fonts.bodyBold; size = 16; break;
                case TextRole.Small: f = fonts.body; size = 13; break;
                case TextRole.Number: f = fonts.bodyBold; size = 16; break;
                case TextRole.NumberBig: f = fonts.headingBold; size = 24; break;
                default: f = fonts.body; size = 16; break;
            }
            if (f != null) e.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(f));
            e.style.fontSize = size;
            e.style.color = color ?? (role == TextRole.Small ? pal.textSecondary : pal.text);
            e.style.unityFontStyleAndWeight = FontStyle.Normal;
        }
    }
}
#endif
