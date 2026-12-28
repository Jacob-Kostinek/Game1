#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.StyleLab.UIBoards
{
    /// <summary>
    /// Original icon set (V1.3 comparison). Each icon is a list of simple shapes on a 24x24 grid. The same
    /// definitions are drawn at runtime with Painter2D (Outline / Filled / Duotone) and exported as SVG by the
    /// Editor menu, so there is a single source of truth. All shapes here are original geometry.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IconLibrary
    {
        public enum ShapeKind { Poly, Line, Circle }

        public struct Shape
        {
            public ShapeKind kind;
            public float[] p;       // Poly/Line: x,y pairs. Circle: cx, cy, r
            public bool accent;     // drawn in the accent colour in Duotone
        }

        public class IconDef
        {
            public string name;
            public List<Shape> shapes = new List<Shape>();
            public IconDef Poly(bool accent, params float[] p) { shapes.Add(new Shape { kind = ShapeKind.Poly, p = p, accent = accent }); return this; }
            public IconDef Line(bool accent, params float[] p) { shapes.Add(new Shape { kind = ShapeKind.Line, p = p, accent = accent }); return this; }
            public IconDef Circle(bool accent, float cx, float cy, float r) { shapes.Add(new Shape { kind = ShapeKind.Circle, p = new[] { cx, cy, r }, accent = accent }); return this; }
        }

        public static readonly List<IconDef> All = Build();

        private static List<IconDef> Build()
        {
            List<IconDef> l = new List<IconDef>();
            l.Add(new IconDef { name = "inventory" }.Poly(false, 4, 8, 20, 8, 20, 21, 4, 21).Poly(true, 8, 8, 8, 5, 16, 5, 16, 8).Line(false, 4, 13, 20, 13));
            l.Add(new IconDef { name = "equipment" }.Poly(false, 12, 3, 20, 6, 20, 13, 12, 21, 4, 13, 4, 6).Poly(true, 12, 8, 15, 12, 12, 16, 9, 12));
            l.Add(new IconDef { name = "weapon" }.Poly(false, 3, 9, 17, 9, 17, 12, 12, 12, 12, 15, 9, 15, 9, 12, 3, 12).Poly(true, 17, 8, 21, 8, 21, 11, 17, 11));
            l.Add(new IconDef { name = "range" }.Circle(false, 12, 12, 9).Circle(true, 12, 12, 4).Line(false, 12, 1, 12, 5).Line(false, 12, 19, 12, 23).Line(false, 1, 12, 5, 12).Line(false, 19, 12, 23, 12));
            l.Add(new IconDef { name = "robot" }.Poly(false, 5, 8, 19, 8, 19, 20, 5, 20).Line(false, 12, 8, 12, 4).Circle(true, 12, 3.5f, 1.5f).Circle(true, 9, 13, 1.6f).Circle(true, 15, 13, 1.6f).Line(false, 9, 17, 15, 17));
            l.Add(new IconDef { name = "upgrade" }.Poly(true, 12, 3, 20, 12, 15, 12, 15, 21, 9, 21, 9, 12, 4, 12));
            l.Add(new IconDef { name = "training" }.Line(false, 2, 12, 22, 12).Poly(true, 4, 7, 7, 7, 7, 17, 4, 17).Poly(true, 17, 7, 20, 7, 20, 17, 17, 17).Poly(false, 7, 9, 10, 9, 10, 15, 7, 15).Poly(false, 14, 9, 17, 9, 17, 15, 14, 15));
            l.Add(new IconDef { name = "research" }.Poly(false, 9, 3, 15, 3, 15, 9, 20, 19, 20, 21, 4, 21, 4, 19, 9, 9).Poly(true, 8, 15, 16, 15, 18.5f, 19, 5.5f, 19));
            l.Add(new IconDef { name = "crafting" }.Poly(false, 4, 20, 14, 10, 17, 13, 7, 23).Poly(true, 13, 3, 21, 3, 21, 11, 18, 11, 18, 6, 13, 6));
            l.Add(new IconDef { name = "settings" }.Circle(false, 12, 12, 8).Circle(true, 12, 12, 3).Line(false, 12, 1, 12, 4).Line(false, 12, 20, 12, 23).Line(false, 1, 12, 4, 12).Line(false, 20, 12, 23, 12));
            l.Add(new IconDef { name = "coin" }.Circle(false, 12, 12, 9).Circle(true, 12, 12, 5).Line(false, 12, 9.5f, 12, 14.5f));
            l.Add(new IconDef { name = "lock" }.Poly(false, 5, 11, 19, 11, 19, 21, 5, 21).Poly(true, 12, 14, 14, 16, 12, 18, 10, 16).Line(false, 8, 11, 8, 7, 10, 4, 14, 4, 16, 7, 16, 11));
            l.Add(new IconDef { name = "sort" }.Line(false, 4, 6, 20, 6).Line(true, 4, 12, 15, 12).Line(false, 4, 18, 10, 18).Poly(true, 17, 15, 21, 15, 19, 20));
            l.Add(new IconDef { name = "search" }.Circle(false, 10, 10, 6.5f).Circle(true, 10, 10, 2.5f).Line(false, 15, 15, 21, 21));
            l.Add(new IconDef { name = "close" }.Line(false, 5, 5, 19, 19).Line(false, 19, 5, 5, 19));
            l.Add(new IconDef { name = "check" }.Line(true, 4, 12.5f, 9.5f, 18, 20, 6));
            return l;
        }

        // ------------------------------------------------------------ runtime drawing
        /// <summary>Create a square element that draws the icon. size in px, colour = main, accent = duotone second colour.</summary>
        public static VisualElement Create(string name, IconStyle style, float size, Color main, Color accent)
        {
            IconDef def = All.Find(i => i.name == name);
            VisualElement e = new VisualElement();
            e.style.width = size;
            e.style.height = size;
            e.style.flexShrink = 0;
            if (def == null) return e;
            e.generateVisualContent += ctx => Draw(ctx.painter2D, def, style, size, main, accent);
            return e;
        }

        public static void Draw(Painter2D p, IconDef def, IconStyle style, float size, Color main, Color accent)
        {
            float s = size / 24f;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.lineWidth = Mathf.Max(1.4f, 1.8f * s);
            for (int i = 0; i < def.shapes.Count; i++)
            {
                Shape sh = def.shapes[i];
                bool closed = sh.kind != ShapeKind.Line;
                Color stroke = main;
                Color fill = main;
                bool doFill = false, doStroke = true;
                switch (style)
                {
                    case IconStyle.Outline: doFill = false; break;
                    case IconStyle.Filled: doFill = closed; doStroke = !closed || true; break;
                    case IconStyle.Duotone:
                        doFill = closed && sh.accent;
                        fill = accent;
                        stroke = sh.accent && !closed ? accent : main;
                        break;
                }
                p.BeginPath();
                if (sh.kind == ShapeKind.Circle)
                {
                    p.Arc(new Vector2(sh.p[0] * s, sh.p[1] * s), sh.p[2] * s, Angle.Degrees(0), Angle.Degrees(360), ArcDirection.Clockwise);
                }
                else
                {
                    p.MoveTo(new Vector2(sh.p[0] * s, sh.p[1] * s));
                    for (int k = 2; k + 1 < sh.p.Length; k += 2) p.LineTo(new Vector2(sh.p[k] * s, sh.p[k + 1] * s));
                    if (closed) p.ClosePath();
                }
                if (doFill) { p.fillColor = fill; p.Fill(); }
                if (doStroke) { p.strokeColor = stroke; p.Stroke(); }
            }
        }

        // ------------------------------------------------------------ SVG export (same definitions)
        public static string ToSvg(IconDef def, IconStyle style)
        {
            StringBuilder sb = new StringBuilder();
            CultureInfo ci = CultureInfo.InvariantCulture;
            sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"#FFFFFF\" stroke-width=\"1.8\" stroke-linecap=\"round\" stroke-linejoin=\"round\">\n");
            foreach (Shape sh in def.shapes)
            {
                bool closed = sh.kind != ShapeKind.Line;
                string fill = "none";
                string stroke = "#FFFFFF";
                if (style == IconStyle.Filled && closed) fill = "#FFFFFF";
                if (style == IconStyle.Duotone)
                {
                    if (closed && sh.accent) fill = "#3B82F6";
                    if (!closed && sh.accent) stroke = "#3B82F6";
                }
                if (sh.kind == ShapeKind.Circle)
                    sb.AppendFormat(ci, "  <circle cx=\"{0}\" cy=\"{1}\" r=\"{2}\" fill=\"{3}\" stroke=\"{4}\"/>\n", sh.p[0], sh.p[1], sh.p[2], fill, stroke);
                else
                {
                    StringBuilder pts = new StringBuilder();
                    for (int k = 0; k + 1 < sh.p.Length; k += 2) pts.AppendFormat(ci, "{0},{1} ", sh.p[k], sh.p[k + 1]);
                    sb.AppendFormat(ci, "  <{0} points=\"{1}\" fill=\"{2}\" stroke=\"{3}\"/>\n", closed ? "polygon" : "polyline", pts.ToString().Trim(), fill, stroke);
                }
            }
            sb.Append("</svg>\n");
            return sb.ToString();
        }
    }
}
#endif
