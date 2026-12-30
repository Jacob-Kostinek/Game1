using InfinityForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Procedural landscape illustration of a dimension (or of one arena of it): sky, sun or moon, three layered ridges and a motif per dimension (dunes, ice spires,
    /// jagged lava rock, a lit city skyline, floating void islands, golden columns, ruined walls, rolling hills). Drawn with Painter2D from the dimension's own style
    /// colours, deterministic from the dimension id and an optional variant (an arena index), so every arena of a dimension shares the theme but looks different.
    /// Presentation only; nothing here is saved or affects gameplay.
    /// </summary>
    public sealed class DimensionArt : VisualElement
    {
        private readonly string key; private readonly int variant; private readonly Color sky, ground, accent;

        public DimensionArt(DimensionData d, float height, int variant = 0)
        {
            DimensionStyle st = WorldExpansion.StyleOf(d.id);
            key = st != null ? st.key : "Grasslands"; this.variant = variant;
            ground = st != null ? st.ground : d.color * 0.8f; sky = st != null ? st.background : new Color(0.46f, 0.68f, 0.9f); accent = d.color;
            style.height = height; style.flexShrink = 0f; style.marginBottom = 6f; style.overflow = Overflow.Hidden; pickingMode = PickingMode.Ignore;
            generateVisualContent += OnGenerate;
        }

        private static float Hash(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; h *= 1274126177; h ^= h >> 16; return (h & 0xFFFF) / 65535f; } }
        private static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, t); }

        private void OnGenerate(MeshGenerationContext ctx)
        {
            Rect r = contentRect; if (r.width < 8f || r.height < 8f) return;
            Painter2D p = ctx.painter2D; int seed = (key.GetHashCode() & 0xFFFF) + variant * 131;
            float w = r.width, h = r.height;
            Color top = Mix(sky, Color.black, 0.35f), horizon = Mix(sky, accent, 0.35f);
            for (int i = 0; i < 6; i++)                                   // vertical sky gradient in six bands
            {
                float t0 = i / 6f, t1 = (i + 1) / 6f; p.fillColor = Mix(top, horizon, (t0 + t1) * 0.5f);
                p.BeginPath(); p.MoveTo(new Vector2(0, h * t0)); p.LineTo(new Vector2(w, h * t0)); p.LineTo(new Vector2(w, h * t1 + 1f)); p.LineTo(new Vector2(0, h * t1 + 1f)); p.ClosePath(); p.Fill();
            }
            float sunX = w * (0.25f + 0.5f * Hash(seed, 1)), sunY = h * (0.2f + 0.15f * Hash(seed, 2)), sunR = h * (key == "Celestial" ? 0.2f : key == "Void" ? 0.12f : 0.15f);
            p.fillColor = new Color(accent.r, accent.g, accent.b, 0.22f); Circle(p, sunX, sunY, sunR * 1.7f);
            p.fillColor = Mix(accent, Color.white, 0.55f); Circle(p, sunX, sunY, sunR);
            if (key == "Celestial") { p.strokeColor = new Color(1f, 0.93f, 0.6f, 0.8f); p.lineWidth = 2f; p.BeginPath(); p.Arc(new Vector2(sunX, sunY), sunR * 1.5f, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Stroke(); }
            if (key == "Void") for (int i = 0; i < 3; i++) { float ix = w * (0.1f + 0.8f * Hash(seed, 10 + i)), iy = h * (0.25f + 0.25f * Hash(seed, 20 + i)), iw = w * 0.12f; p.fillColor = Mix(ground, Color.black, 0.4f); Ellipse(p, ix, iy, iw, iw * 0.22f); p.fillColor = Mix(ground, accent, 0.4f); Ellipse(p, ix, iy - iw * 0.05f, iw * 0.9f, iw * 0.14f); }

            for (int layer = 0; layer < 3; layer++)                        // three ridges, far to near
            {
                float baseY = h * (0.52f + 0.14f * layer), amp = h * (0.2f - 0.04f * layer);
                Color c = Mix(Mix(ground, horizon, 0.55f - 0.25f * layer), Color.black, 0.1f * layer);
                p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(0, h));
                int steps = 28;
                for (int i = 0; i <= steps; i++)
                {
                    float x = w * i / steps; float n = Hash(seed + layer * 7, i); float y = baseY - Profile(i / (float)steps, n, layer, seed) * amp;
                    p.LineTo(new Vector2(x, y));
                }
                p.LineTo(new Vector2(w, h)); p.ClosePath(); p.Fill();
            }
            Motif(p, w, h, seed);
            p.fillColor = new Color(accent.r, accent.g, accent.b, 0.9f); p.BeginPath(); p.MoveTo(new Vector2(0, h - 3f)); p.LineTo(new Vector2(w, h - 3f)); p.LineTo(new Vector2(w, h)); p.LineTo(new Vector2(0, h)); p.ClosePath(); p.Fill();
        }

        private float Profile(float u, float n, int layer, int seed)
        {
            switch (key)
            {
                case "Sands": return 0.5f + 0.5f * Mathf.Sin(u * (4f + layer * 2f) + Hash(seed, layer) * 6f) * (0.6f + 0.4f * n);
                case "Frozen": case "Inferno": return (i2(n) ? n : n * 0.35f) * (key == "Inferno" ? 1.0f : 0.9f);
                case "Cyber": return Mathf.Floor(n * 5f) / 5f;                               // stepped skyline
                case "Void": return 0.25f + 0.35f * n * (layer == 2 ? 0.6f : 1f);
                case "Celestial": return 0.35f + 0.25f * Mathf.Sin(u * 5f + layer) + 0.1f * n;
                case "Wasteland": return n > 0.55f ? n : 0.2f + n * 0.3f;
                default: return 0.4f + 0.3f * Mathf.Sin(u * (3f + layer) + seed * 0.01f) + 0.1f * n;      // rolling hills
            }
        }
        private static bool i2(float n) { return n > 0.4f; }

        private void Motif(Painter2D p, float w, float h, int seed)
        {
            int count = 5 + (seed % 3);
            for (int i = 0; i < count; i++)
            {
                float x = w * (0.06f + 0.88f * Hash(seed, 40 + i)), s = h * (0.08f + 0.1f * Hash(seed, 60 + i)), y = h * 0.86f;
                switch (key)
                {
                    case "Cyber": p.fillColor = new Color(0.1f, 0.14f, 0.2f); Box(p, x - s * 0.5f, y - s * 2.2f, s, s * 2.2f); p.fillColor = new Color(0.3f, 0.95f, 1f, 0.9f); Box(p, x - s * 0.3f, y - s * 1.9f, s * 0.6f, s * 0.12f); Box(p, x - s * 0.3f, y - s * 1.4f, s * 0.6f, s * 0.12f); break;
                    case "Frozen": p.fillColor = new Color(0.85f, 0.95f, 1f, 0.9f); Tri(p, x, y - s * 2f, s * 0.5f, y); break;
                    case "Inferno": p.fillColor = new Color(1f, 0.5f, 0.15f, 0.9f); Circle(p, x, y - s * (0.5f + Hash(seed, 80 + i) * 2f), s * 0.12f); break;
                    case "Celestial": p.fillColor = new Color(1f, 0.95f, 0.75f); Box(p, x - s * 0.18f, y - s * 2f, s * 0.36f, s * 2f); Box(p, x - s * 0.3f, y - s * 2.1f, s * 0.6f, s * 0.15f); break;
                    case "Wasteland": p.fillColor = new Color(0.16f, 0.13f, 0.1f); Box(p, x - s * 0.5f, y - s * 1.2f, s, s * 1.2f); Tri(p, x + s * 0.5f, y - s * 1.2f, s * 0.35f, y - s * 0.4f); break;
                    case "Sands": p.fillColor = new Color(0.55f, 0.4f, 0.22f); Tri(p, x, y - s * 1.8f, s * 0.4f, y); break;
                    case "Void": p.fillColor = new Color(0.7f, 0.45f, 1f, 0.85f); Tri(p, x, y - s * 1.6f, s * 0.22f, y); break;
                    default: p.fillColor = new Color(0.1f, 0.3f, 0.12f); Tri(p, x, y - s * 1.8f, s * 0.55f, y - s * 0.4f); p.fillColor = new Color(0.3f, 0.2f, 0.1f); Box(p, x - s * 0.08f, y - s * 0.4f, s * 0.16f, s * 0.4f); break;
                }
            }
        }

        private static void Circle(Painter2D p, float x, float y, float r) { p.BeginPath(); p.Arc(new Vector2(x, y), r, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill(); }
        private static void Ellipse(Painter2D p, float x, float y, float rx, float ry) { p.BeginPath(); for (int i = 0; i < 20; i++) { float a = i / 20f * Mathf.PI * 2f; Vector2 v = new Vector2(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry); if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.ClosePath(); p.Fill(); }
        private static void Box(Painter2D p, float x, float y, float w, float h) { p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x + w, y)); p.LineTo(new Vector2(x + w, y + h)); p.LineTo(new Vector2(x, y + h)); p.ClosePath(); p.Fill(); }
        private static void Tri(Painter2D p, float x, float topY, float halfW, float baseY) { p.BeginPath(); p.MoveTo(new Vector2(x, topY)); p.LineTo(new Vector2(x + halfW, baseY)); p.LineTo(new Vector2(x - halfW, baseY)); p.ClosePath(); p.Fill(); }
    }
}
