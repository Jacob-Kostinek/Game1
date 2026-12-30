using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Presentation-only isometric facility illustrations (Industrial Moody, flat shaded low-poly boxes), drawn in code with Painter2D. They never produce, unlock or save anything.
    /// Two uses: the locked-facility screens (static scene) and the "Facility View" tabs, where a callback supplies the real state (one entry per drill / machine / station)
    /// so the picture shows the player's actual operation with active and idle units.
    /// </summary>
    public sealed class FacilityPreview : VisualElement
    {
        public struct Unit { public int tier; public bool active; public bool blocked; public Color accent; }

        private readonly string kind; private readonly Func<List<Unit>> live; private int lastHash = int.MinValue;
        private readonly List<Unit> units = new List<Unit>();

        public FacilityPreview(string kind, Func<List<Unit>> live = null)
        {
            this.kind = kind; this.live = live; pickingMode = PickingMode.Ignore; generateVisualContent += OnGenerate;
            if (live != null) schedule.Execute(Poll).Every(500);
        }

        private void Poll()
        {
            units.Clear(); units.AddRange(live()); unchecked { int h = units.Count; foreach (Unit u in units) h = h * 31 + u.tier * 5 + (u.active ? 1 : 0) + (u.blocked ? 2 : 0); if (h != lastHash) { lastHash = h; MarkDirtyRepaint(); } }
        }

        private struct Iso
        {
            public Painter2D p; public float s, ox, oy;
            public Vector2 P(float x, float y, float z) { return new Vector2(ox + (x - y) * 0.866f * s, oy + (x + y) * 0.5f * s - z * s); }
            public void Quad(Color c, Vector2 a, Vector2 b, Vector2 d, Vector2 e) { p.fillColor = c; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.LineTo(d); p.LineTo(e); p.ClosePath(); p.Fill(); }
            public void Box(float x, float y, float z, float w, float d, float h, Color top)
            {
                Color l = new Color(top.r * 0.78f, top.g * 0.78f, top.b * 0.78f), r = new Color(top.r * 0.58f, top.g * 0.58f, top.b * 0.58f);
                Quad(top, P(x, y, z + h), P(x + w, y, z + h), P(x + w, y + d, z + h), P(x, y + d, z + h));
                Quad(l, P(x, y + d, z), P(x + w, y + d, z), P(x + w, y + d, z + h), P(x, y + d, z + h));
                Quad(r, P(x + w, y, z), P(x + w, y + d, z), P(x + w, y + d, z + h), P(x + w, y, z + h));
            }
            public void Dot(Color c, Vector2 at, float r) { p.fillColor = c; p.BeginPath(); p.Arc(at, r, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill(); }
        }

        private static readonly Color Slab = new Color(0.22f, 0.27f, 0.34f), SlabTop = new Color(0.32f, 0.38f, 0.47f), Gold = new Color(0.83f, 0.66f, 0.26f), Steel = new Color(0.5f, 0.56f, 0.64f), Good = new Color(0.3f, 0.87f, 0.5f), Bad = new Color(0.98f, 0.48f, 0.48f);

        private void OnGenerate(MeshGenerationContext ctx)
        {
            Rect r = contentRect; if (r.width < 20f || r.height < 20f) return;
            var iso = new Iso { p = ctx.painter2D, s = Mathf.Min(r.width / 22f, r.height / 12f), ox = r.width * 0.5f, oy = r.height * 0.18f };
            // ground grid lines
            iso.p.strokeColor = new Color(0.2f, 0.27f, 0.36f, 0.5f); iso.p.lineWidth = 1f;
            for (int i = -2; i <= 12; i += 2) { iso.p.BeginPath(); iso.p.MoveTo(iso.P(i, -2, 0)); iso.p.LineTo(iso.P(i, 12, 0)); iso.p.Stroke(); iso.p.BeginPath(); iso.p.MoveTo(iso.P(-2, i, 0)); iso.p.LineTo(iso.P(12, i, 0)); iso.p.Stroke(); }
            iso.Box(0, 0, -0.6f, 10, 10, 0.6f, SlabTop);
            if (kind == "mining") Mining(iso); else if (kind == "manufacturing") Manufacturing(iso); else Lab(iso);
        }

        private int Count(int fallback) { return live != null ? Math.Max(1, Math.Min(units.Count, 12)) : fallback; }
        private Unit At(int i, int tier = 1) { return live != null && i < units.Count ? units[i] : new Unit { tier = tier, active = true, accent = Gold }; }

        private void Mining(Iso iso)
        {
            int n = Count(3);
            for (int i = 0; i < n; i++)
            {
                Unit u = At(i); float col = i % 4, row = i / 4; float x = 0.8f + col * 2.3f, y = 0.8f + row * 2.8f;
                Color top = u.tier >= 4 ? new Color(0.65f, 0.45f, 0.95f) : u.tier == 3 ? new Color(0.35f, 0.7f, 0.95f) : u.tier == 2 ? new Color(0.9f, 0.55f, 0.25f) : Gold;
                iso.Box(x - 0.2f, y - 0.2f, 0f, 1.6f, 1.6f, 0.25f, Steel);                 // base pad
                iso.Box(x, y, 0.25f, 0.2f, 0.2f, 2.6f, Steel); iso.Box(x + 1f, y, 0.25f, 0.2f, 0.2f, 2.6f, Steel); iso.Box(x, y + 1f, 0.25f, 0.2f, 0.2f, 2.6f, Steel); iso.Box(x + 1f, y + 1f, 0.25f, 0.2f, 0.2f, 2.6f, Steel);
                iso.Box(x + 0.4f, y + 0.4f, 0.4f, 0.4f, 0.4f, 2.1f, new Color(0.7f, 0.76f, 0.84f)); // drill shaft
                iso.Box(x - 0.1f, y - 0.1f, 2.85f, 1.4f, 1.4f, 0.8f, top);                    // motor housing
                iso.Dot(u.active ? Good : u.blocked ? Bad : new Color(0.55f, 0.6f, 0.68f), iso.P(x + 0.65f, y - 0.1f, 3.4f), iso.s * 0.14f);
                iso.Box(x + 1.5f, y + 0.3f, 0.25f, 0.7f, 0.7f, 0.4f, new Color(0.72f, 0.46f, 0.3f));
            }
        }

        private void Manufacturing(Iso iso)
        {
            iso.Box(0.3f, 0.3f, 0f, 9.4f, 1.4f, 0.4f, new Color(0.25f, 0.3f, 0.38f));      // conveyor
            int n = Count(4);
            for (int i = 0; i < n; i++)
            {
                Unit u = At(i); float col = i % 4, row = i / 4; float x = 0.6f + col * 2.3f, y = 2.4f + row * 2.7f;
                Color top = u.accent.a > 0f && live != null ? u.accent : new Color(0.55f, 0.62f, 0.72f);
                iso.Box(x, y, 0f, 1.8f, 1.8f, 1.4f + u.tier * 0.3f, top);
                iso.Box(x + 0.3f, y + 0.3f, 1.4f + u.tier * 0.3f, 0.5f, 0.5f, 0.9f, new Color(0.35f, 0.4f, 0.48f));
                iso.Dot(u.active ? Good : u.blocked ? Bad : new Color(0.55f, 0.6f, 0.68f), iso.P(x + 0.9f, y + 1.8f, 0.9f), iso.s * 0.16f);
            }
            iso.Box(8.2f, 6.2f, 0f, 1.3f, 1.3f, 4.2f, new Color(0.4f, 0.32f, 0.3f));      // smokestack
        }

        private void Lab(Iso iso)
        {
            iso.Box(1.2f, 1.2f, 0f, 5.2f, 4.4f, 2.2f, new Color(0.45f, 0.53f, 0.64f));
            iso.Box(1.8f, 1.8f, 2.2f, 4f, 3.2f, 0.7f, new Color(0.35f, 0.44f, 0.56f));
            iso.Box(3.6f, 3.4f, 2.9f, 0.25f, 0.25f, 2.4f, Steel);
            iso.Dot(new Color(0.4f, 0.85f, 1f), iso.P(3.7f, 3.5f, 5.4f), iso.s * 0.28f);
            int n = Count(3);
            for (int i = 0; i < n; i++) { Unit u = At(i); iso.Box(0.6f + i * 2.4f, 6.4f, 0f, 1.6f, 1.2f, 0.9f, new Color(0.55f, 0.45f, 0.35f)); iso.Dot(u.active ? new Color(0.4f, 0.85f, 1f) : new Color(0.55f, 0.6f, 0.68f), iso.P(1.4f + i * 2.4f, 7f, 1.6f), iso.s * 0.22f); }
            iso.Box(7f, 1.6f, 0f, 2f, 2f, 1.6f, new Color(0.3f, 0.5f, 0.45f));
        }
    }
}
