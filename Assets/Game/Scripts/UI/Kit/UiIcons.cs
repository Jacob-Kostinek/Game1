using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The production icon set (V3): original duotone shapes on a 24x24 grid, drawn with Painter2D so they scale cleanly and take
    /// theme colours. Each icon is a short text: shapes separated by ';', a shape is "kind points". Kinds: p = closed polygon,
    /// l = open line, c = circle (cx,cy,r); a leading 'a' (ap, al, ac) draws the shape in the accent colour (filled for closed shapes).
    /// To add an icon, add a case to <see cref="Definition"/>; every page then uses it by name.
    /// </summary>
    public static class UiIcons
    {
        public static bool Has(string name) => !string.IsNullOrEmpty(name) && Definition(name) != null;

        public static string Definition(string name)
        {
            switch (name)
            {
                case "combat": return "c 12,12,8; ac 12,12,2.5; l 12,1 12,6; l 12,18 12,23; l 1,12 6,12; l 18,12 23,12";
                case "dimensions": return "c 12,12,9; ap 12,5 17,12 12,19 7,12";
                case "arenas": return "p 12,2 21,7 21,17 12,22 3,17 3,7; ac 12,12,3";
                case "bosses": return "p 4,19 4,8 8,12 12,4 16,12 20,8 20,19; l 4,21 20,21; ac 12,14,2";
                case "character": return "c 12,8,4; ap 5,21 5,17 9,14 15,14 19,17 19,21";
                case "inventory": return "p 4,8 20,8 20,21 4,21; ap 8,8 8,5 16,5 16,8; l 4,13 20,13";
                case "skills": return "ap 12,3 14.5,9 21,9.5 16,14 17.5,21 12,17.5 6.5,21 8,14 3,9.5 9.5,9";
                case "talents": return "l 12,21 12,10; l 12,14 6,8; l 12,14 18,8; ac 12,6,3; ac 6,6,2; ac 18,6,2";
                case "pets": return "ac 7,9,2.2; ac 17,9,2.2; ac 10,5,2; ac 14,5,2; p 12,12 17,17 15,21 9,21 7,17";
                case "shop": return "p 5,8 19,8 20,21 4,21; l 9,8 9,6 12,3 15,6 15,8; ac 12,15,2.5";
                case "crafting": return "p 4,20 14,10 17,13 7,23; ap 13,3 21,3 21,11 18,11 18,6 13,6";
                case "salvaging": return "l 4,19 20,19; ap 8,5 16,5 14,14 10,14; l 12,14 12,19";
                case "shooting_range": case "range": return "c 12,12,9; ac 12,12,4; l 12,1 12,5; l 12,19 12,23; l 1,12 5,12; l 19,12 23,12";
                case "mining": return "l 4,20 14,10; ap 9,5 17,4 20,9 16,9 12,7";
                case "manufacturing": return "p 3,20 3,10 8,13 8,10 13,13 13,6 17,6 17,13 21,13 21,20; ac 17,17,1.5";
                case "materials": return "p 4,8 12,4 20,8 20,16 12,20 4,16; ap 4,8 12,12 20,8; l 12,12 12,20";
                case "magnet": return "p 5,4 9,4 9,12 15,12 15,4 19,4 19,14 12,21 5,14; ap 5,4 9,4 9,7 5,7; ap 15,4 19,4 19,7 15,7";
                case "footsteps": return "ac 8,8,3; ac 16,15,3; l 8,12 8,19; l 16,3 16,10";
                case "collect": return "p 4,11 20,11 18,21 6,21; l 12,2 12,9; ap 8,6 12,10 16,6";
                case "automation": return "c 12,12,3; ac 12,12,8; l 12,1 12,4; l 12,20 12,23; l 1,12 4,12; l 20,12 23,12";
                case "research": return "p 9,3 15,3 15,9 20,19 20,21 4,21 4,19 9,9; ap 8,15 16,15 18.5,19 5.5,19";
                case "statistics": return "p 4,20 4,13 8,13 8,20; ap 10,20 10,6 14,6 14,20; p 16,20 16,10 20,10 20,20";
                case "bestiary": return "p 2,12 7,7 17,7 22,12 17,17 7,17; ac 12,12,3";
                case "collections": return "p 4,4 10,4 10,10 4,10; ap 14,4 20,4 20,10 14,10; p 4,14 10,14 10,20 4,20; p 14,14 20,14 20,20 14,20";
                case "achievements": return "p 7,4 17,4 16,11 12,14 8,11; l 12,14 12,19; l 8,20 16,20; ac 12,8,2";
                case "settings": return "c 12,12,8; ac 12,12,3; l 12,1 12,4; l 12,20 12,23; l 1,12 4,12; l 20,12 23,12";
                case "save": return "p 4,4 17,4 20,7 20,20 4,20; ap 8,4 8,9 15,9 15,4; p 7,14 17,14 17,20 7,20";
                case "weapon": return "p 3,9 17,9 17,12 12,12 12,15 9,15 9,12 3,12; ap 17,8 21,8 21,11 17,11";
                case "equipment": return "p 12,3 20,6 20,13 12,21 4,13 4,6; ap 12,8 15,12 12,16 9,12";
                case "robot": return "p 5,8 19,8 19,20 5,20; l 12,8 12,4; ac 12,3.5,1.5; ac 9,13,1.6; ac 15,13,1.6; l 9,17 15,17";
                case "upgrade": return "ap 12,3 20,12 15,12 15,21 9,21 9,12 4,12";
                case "training": return "l 2,12 22,12; ap 4,7 7,7 7,17 4,17; ap 17,7 20,7 20,17 17,17; p 7,9 10,9 10,15 7,15; p 14,9 17,9 17,15 14,15";
                case "coin": return "c 12,12,9; ac 12,12,5; l 12,9.5 12,14.5";
                case "lock": return "p 5,11 19,11 19,21 5,21; ap 12,14 14,16 12,18 10,16; l 8,11 8,7 10,4 14,4 16,7 16,11";
                case "sort": return "l 4,6 20,6; al 4,12 15,12; l 4,18 10,18; ap 17,15 21,15 19,20";
                case "search": return "c 10,10,6.5; ac 10,10,2.5; l 15,15 21,21";
                case "close": return "l 5,5 19,19; l 19,5 5,19";
                case "check": return "al 4,12.5 9.5,18 20,6";
                case "chevron_left": return "l 15,5 8,12 15,19";
                case "chevron_right": return "l 9,5 16,12 9,19";
                case "warning": return "p 12,3 22,20 2,20; l 12,9 12,14; ac 12,17,1";
                case "info": return "c 12,12,9; l 12,11 12,17; ac 12,7.5,1";
                case "menu": return "l 4,7 20,7; l 4,12 20,12; l 4,17 20,17";
                case "level": return "ap 12,2 22,12 12,22 2,12";
                // Phase 7 (skills and talents)
                case "star": return "ap 12,3 14.5,9 21,9.5 16,14 17.5,21 12,17.5 6.5,21 8,14 3,9.5 9.5,9";
                case "heart": return "p 12,21 4,12 4,8 8,5 12,8 16,5 20,8 20,12; ac 12,11,2";
                case "shield": return "p 12,3 20,6 20,13 12,21 4,13 4,6; ac 12,12,3";
                case "speed": return "l 3,19 21,19; ap 13,3 7,13 12,13 11,21 17,10 12,10";
                case "heal": return "p 9,3 15,3 15,9 21,9 21,15 15,15 15,21 9,21 9,15 3,15 3,9 9,9; ac 12,12,2";
                case "gear": return "c 12,12,8; ac 12,12,3; l 12,2 12,5; l 12,19 12,22; l 2,12 5,12; l 19,12 22,12";
                case "target": return "c 12,12,9; c 12,12,5; ac 12,12,1.8";
                case "challenges": return "p 5,20 5,5 19,5 19,20; l 9,10 15,10; l 9,14 15,14; ac 12,17,1.4";
                case "endgame": return "ap 12,2 21,12 12,22 3,12; ac 12,12,3";
                case "burst": return "ap 12,2 14,9 21,8 16,13 20,20 12,16 4,20 8,13 3,8 10,9";
                case "clover": return "ac 8,8,3.5; ac 16,8,3.5; ac 8,16,3.5; ac 16,16,3.5; l 12,12 12,22";
                case "chest": return "p 3,10 21,10 21,20 3,20; ap 3,10 5,4 19,4 21,10; l 3,14 21,14; ac 12,14,1.5";
                case "helmet": return "p 5,16 5,10 8,5 16,5 19,10 19,16; l 5,16 19,16; al 9,11 15,11";
                case "chestplate": return "p 4,7 9,4 15,4 20,7 18,12 17,20 7,20 6,12; al 12,4 12,20";
                case "gloves": return "p 6,21 6,11 8,11 8,5 10,5 10,10 11,3 13,3 13,10 14,5 16,5 16,11 18,11 18,21; al 6,17 18,17";
                case "leggings": return "p 6,3 18,3 18,21 13,21 12,10 11,21 6,21; al 6,7 18,7";
                case "boots": return "p 8,3 14,3 14,13 20,16 20,21 8,21; al 8,17 20,17";
                case "amulet": return "l 6,3 12,13 18,3; ap 12,13 16,17 12,21 8,17";
                case "ring": return "c 12,15,6; ap 12,4 15,8 9,8";
                case "pet": return "c 12,14,6; ap 6,6 9,10 5,11; ap 18,6 15,10 19,11; ac 10,13,1; ac 14,13,1";
                case "trophy": return "p 7,3 17,3 17,9 12,14 7,9; l 12,14 12,19; l 8,21 16,21; al 7,5 3,5 3,8 7,9";
                case "timer": return "c 12,13,8; al 12,13 12,8; l 9,2 15,2";
                case "horde": return "ac 7,9,3; ac 17,9,3; ac 12,14,3; l 4,21 20,21";
                case "survival": return "p 12,21 4,12 4,7 8,4 12,8 16,4 20,7 20,12";
                case "restricted": return "c 12,12,9; al 5,19 19,5";
                case "track": return "ap 12,2 21,8 21,16 12,22 3,16 3,8; l 8,12 11,15 16,9";
                default: return null;
            }
        }

        public static UiIcon Create(string name, float size = 24f, Color? main = null, Color? accent = null)
            => new UiIcon(name, size, main ?? new Color(0.97f, 0.98f, 0.99f), accent ?? new Color(0.376f, 0.647f, 0.98f));
    }

    /// <summary>A square element that draws one icon. Change colours with SetColors; it repaints itself.</summary>
    public class UiIcon : VisualElement
    {
        private struct Shape { public char kind; public bool accent; public float[] p; }

        private readonly List<Shape> shapes = new List<Shape>();
        private readonly float size;
        private Color main, accent;

        public UiIcon(string name, float size, Color main, Color accent)
        {
            this.size = size;
            this.main = main;
            this.accent = accent;
            pickingMode = PickingMode.Ignore;
            AddToClassList("icon");
            style.width = size;
            style.height = size;
            Parse(UiIcons.Definition(name));
            generateVisualContent += OnGenerate;
        }

        public void SetColors(Color newMain, Color newAccent)
        {
            main = newMain;
            accent = newAccent;
            MarkDirtyRepaint();
        }

        private void Parse(string definition)
        {
            if (string.IsNullOrEmpty(definition)) return;
            foreach (string raw in definition.Split(';'))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                string[] tokens = part.Split(' ');
                string kind = tokens[0];
                var shape = new Shape { accent = kind.Length == 2, kind = kind[kind.Length - 1] };
                var values = new List<float>();
                for (int i = 1; i < tokens.Length; i++)
                    foreach (string number in tokens[i].Split(','))
                        if (float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) values.Add(v);
                shape.p = values.ToArray();
                shapes.Add(shape);
            }
        }

        private void OnGenerate(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            float s = size / 24f;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.lineWidth = Mathf.Max(1.4f, 1.8f * s);

            foreach (Shape shape in shapes)
            {
                bool closed = shape.kind != 'l';
                p.BeginPath();
                if (shape.kind == 'c' && shape.p.Length >= 3)
                {
                    p.Arc(new Vector2(shape.p[0] * s, shape.p[1] * s), shape.p[2] * s, Angle.Degrees(0), Angle.Degrees(360), ArcDirection.Clockwise);
                }
                else
                {
                    if (shape.p.Length < 4) continue;
                    p.MoveTo(new Vector2(shape.p[0] * s, shape.p[1] * s));
                    for (int k = 2; k + 1 < shape.p.Length; k += 2) p.LineTo(new Vector2(shape.p[k] * s, shape.p[k + 1] * s));
                    if (closed) p.ClosePath();
                }

                if (closed && shape.accent) { p.fillColor = accent; p.Fill(); }
                p.strokeColor = shape.accent && !closed ? accent : main;
                p.Stroke();
            }
        }
    }
}
