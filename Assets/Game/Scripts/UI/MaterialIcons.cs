using System;
using System.Collections.Generic;
using InfinityForge.Industry;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Reusable material icon catalog (Phase 9.1). Every Phase 9 material has its own ORIGINAL stylised low-poly icon, drawn procedurally with Painter2D from flat shaded facets,
    /// so no external art, licence or import step is needed and the same icon can be used at any size (lists, cards, notifications, offline summary).
    /// Silhouettes differ by material family (ore chunk, coal, log, stone block, ingot, plate stack, wire coil, gear, circuit board ...), not only by colour.
    /// Rarity fragments share one crystal silhouette and are separated by rarity colour plus extra detail (glint, glow, ring, sparkles, halo).
    /// </summary>
    public sealed class MaterialIcon : VisualElement
    {
        private readonly string materialId;
        private readonly float size;

        public MaterialIcon(string materialId, float size = 40f)
        {
            this.materialId = materialId; this.size = size;
            pickingMode = PickingMode.Ignore; style.width = size; style.height = size; style.flexShrink = 0f;
            generateVisualContent += OnGenerate;
        }

        private void OnGenerate(MeshGenerationContext ctx) { MaterialIconCatalog.Draw(ctx.painter2D, materialId, size); }
    }

    public static class MaterialIconCatalog
    {
        /// <summary>The icon element for a material id (unknown ids get a neutral crate icon, never an exception).</summary>
        public static MaterialIcon Create(string materialId, float size = 40f) { return new MaterialIcon(materialId, size); }

        public static bool HasDedicatedIcon(string id) { return Kind(id) != "crate"; }

        // ---------------------------------------------------------------- shape lookup

        /// <summary>Shape family of a material (also used by the world pile meshes).</summary>
        public static string KindOf(string id) { return Kind(id); }

        private static string Kind(string id)
        {
            switch (id)
            {
                case "iron_ore": case "copper_ore": return "ore";
                case "coal": return "coal";
                case "wood": return "log";
                case "processed_wood": return "planks";
                case "stone": return "stone";
                case "metal_scrap": return "scrap";
                case "monster_essence": case "refined_essence": return "droplet";
                case "arcane_crystal": case "refined_crystal": return "crystal";
                case "iron_ingot": case "copper_ingot": case "steel_ingot": return "ingot";
                case "iron_plate": case "steel_plate": return "plates";
                case "copper_wire": return "coil";
                case "mechanical_components": return "gears";
                case "electrical_components": return "electrical";
                case "weapon_components": return "barrel";
                case "advanced_weapon_components": return "barrel_adv";
                case "circuit_boards": return "board";
                case "machine_parts": return "piston";
                case "precision_components": return "precision";
                case "robot_components": return "robot";
                case "research_data": return "data";
                case "swarmer_core": case "broodmother_essence": case "sentinel_fragment": case "behemoth_core":
                case "ancient_essence": case "corrupted_crystal": case "colossus_core": case "heart_of_the_wild": return "boss";
            }
            if (id != null && id.StartsWith("trophy_")) return "boss";
            foreach (string[] m in InfinityForge.World.WorldExpansion.DimMaterials)
            {
                if (id == m[1]) return "ore";
                if (id == m[3]) return "crystal";
                if (id == m[5]) return "ingot";
            }
            return id != null && id.StartsWith("fragment_") ? "fragment" : "crate";
        }

        private static int FragmentRank(string id)
        {
            string[] ids = MaterialCatalog.FragmentIds;
            for (int i = 0; i < ids.Length; i++) if (ids[i] == id) return i;
            return 0;
        }

        // ---------------------------------------------------------------- drawing

        private struct Canvas
        {
            public Painter2D p; public float k;
            public void Poly(Color c, params float[] xy)
            {
                p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(xy[0] * k, xy[1] * k));
                for (int i = 2; i + 1 < xy.Length; i += 2) p.LineTo(new Vector2(xy[i] * k, xy[i + 1] * k));
                p.ClosePath(); p.Fill();
            }
            public void Outline(Color c, float w, params float[] xy)
            {
                p.strokeColor = c; p.lineWidth = Mathf.Max(1f, w * k); p.BeginPath(); p.MoveTo(new Vector2(xy[0] * k, xy[1] * k));
                for (int i = 2; i + 1 < xy.Length; i += 2) p.LineTo(new Vector2(xy[i] * k, xy[i + 1] * k));
                p.ClosePath(); p.Stroke();
            }
            public void Circle(Color c, float cx, float cy, float r)
            {
                p.fillColor = c; p.BeginPath(); p.Arc(new Vector2(cx * k, cy * k), r * k, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill();
            }
            public void Ring(Color c, float cx, float cy, float r, float w)
            {
                p.strokeColor = c; p.lineWidth = Mathf.Max(1f, w * k); p.BeginPath(); p.Arc(new Vector2(cx * k, cy * k), r * k, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
            }
            public void Line(Color c, float w, float x1, float y1, float x2, float y2)
            {
                p.strokeColor = c; p.lineWidth = Mathf.Max(1f, w * k); p.BeginPath(); p.MoveTo(new Vector2(x1 * k, y1 * k)); p.LineTo(new Vector2(x2 * k, y2 * k)); p.Stroke();
            }
        }

        private static Color Mul(Color c, float f) { return new Color(Mathf.Clamp01(c.r * f), Mathf.Clamp01(c.g * f), Mathf.Clamp01(c.b * f), 1f); }
        private static Color Lerp(Color a, Color b, float t) { return Color.Lerp(a, b, t); }
        private static readonly Color Steel = new Color(0.62f, 0.68f, 0.76f), Dark = new Color(0.1f, 0.12f, 0.16f), Gold = new Color(1f, 0.8f, 0.3f);

        public static void Draw(Painter2D painter, string id, float size)
        {
            var c = new Canvas { p = painter, k = size / 64f };
            MaterialDef def = MaterialCatalog.Get(id); Color col = def != null ? def.color : new Color(0.6f, 0.6f, 0.65f);
            string kind = Kind(id);
            switch (kind)
            {
                case "ore": Ore(c, col, id == "copper_ore" ? new Color(0.35f, 0.75f, 0.55f) : new Color(0.85f, 0.55f, 0.35f)); break;
                case "coal": Coal(c); break;
                case "log": Log(c, col); break;
                case "planks": Planks(c, col); break;
                case "stone": Stone(c, col); break;
                case "scrap": Scrap(c, col); break;
                case "droplet": Droplet(c, col, id == "refined_essence"); break;
                case "crystal": Crystal(c, col, id == "refined_crystal" ? 3 : 0, true); break;
                case "ingot": Ingot(c, col); break;
                case "plates": Plates(c, col); break;
                case "coil": Coil(c, col); break;
                case "gears": Gears(c, col); break;
                case "electrical": Electrical(c, col); break;
                case "barrel": Barrel(c, col, false); break;
                case "barrel_adv": Barrel(c, col, true); break;
                case "board": Board(c, col); break;
                case "piston": Piston(c, col); break;
                case "precision": Precision(c, col); break;
                case "robot": Robot(c, col); break;
                case "data": Data(c, col); break;
                case "boss": Boss(c, id, col); break;
                case "fragment": Crystal(c, col, FragmentRank(id), false); break;
                default: Crate(c, col); break;
            }
        }

        private static void Ore(Canvas c, Color col, Color vein)
        {
            c.Poly(Mul(col, 1.15f), 12, 40, 18, 22, 32, 12, 34, 30);
            c.Poly(col, 32, 12, 48, 18, 54, 36, 34, 30);
            c.Poly(Mul(col, 0.65f), 12, 40, 34, 30, 54, 36, 44, 52, 24, 54);
            c.Poly(vein, 22, 38, 27, 36, 28, 41, 23, 43); c.Poly(vein, 40, 40, 46, 39, 45, 45, 40, 45); c.Poly(Mul(vein, 1.2f), 33, 20, 37, 21, 36, 25, 32, 24);
            c.Outline(Dark, 1.2f, 12, 40, 18, 22, 32, 12, 48, 18, 54, 36, 44, 52, 24, 54);
        }
        private static void Coal(Canvas c)
        {
            Color b = new Color(0.16f, 0.17f, 0.2f);
            c.Poly(Mul(b, 1.7f), 14, 36, 22, 16, 36, 14, 34, 30); c.Poly(Mul(b, 1.2f), 36, 14, 52, 24, 50, 42, 34, 30); c.Poly(Mul(b, 0.7f), 14, 36, 34, 30, 50, 42, 40, 54, 20, 52);
            c.Poly(new Color(0.55f, 0.7f, 0.95f), 24, 22, 29, 20, 28, 26); c.Poly(new Color(0.55f, 0.7f, 0.95f, 1f), 42, 32, 46, 33, 44, 37);
            c.Outline(Dark, 1.2f, 14, 36, 22, 16, 36, 14, 52, 24, 50, 42, 40, 54, 20, 52);
        }
        private static void Log(Canvas c, Color col)
        {
            c.Poly(Mul(col, 0.7f), 10, 24, 46, 24, 46, 48, 10, 48); c.Line(Mul(col, 0.5f), 1.5f, 12, 32, 44, 32); c.Line(Mul(col, 0.5f), 1.5f, 12, 40, 44, 40);
            c.Circle(Mul(col, 1.1f), 46, 36, 13); c.Ring(Mul(col, 0.75f), 46, 36, 9f, 1.6f); c.Ring(Mul(col, 0.75f), 46, 36, 4.5f, 1.6f); c.Circle(Mul(col, 0.6f), 46, 36, 1.6f);
        }
        private static void Planks(Canvas c, Color col)
        {
            c.Poly(Mul(col, 1.2f), 8, 20, 46, 12, 56, 20, 18, 28); c.Poly(col, 8, 20, 18, 28, 18, 36, 8, 28);
            c.Poly(Mul(col, 1.1f), 8, 32, 46, 24, 56, 32, 18, 40); c.Poly(Mul(col, 0.9f), 8, 32, 18, 40, 18, 48, 8, 40); c.Poly(Mul(col, 0.75f), 18, 28, 56, 20, 56, 32, 18, 40);
            c.Poly(Mul(col, 0.85f), 18, 40, 56, 32, 56, 44, 18, 52);
            c.Line(Mul(col, 0.55f), 1.2f, 22, 24, 50, 18); c.Line(Mul(col, 0.55f), 1.2f, 22, 36, 50, 30);
        }
        private static void Stone(Canvas c, Color col)
        {
            c.Poly(Mul(col, 1.25f), 8, 26, 32, 12, 56, 26, 32, 40); c.Poly(Mul(col, 0.85f), 8, 26, 32, 40, 32, 56, 8, 42); c.Poly(Mul(col, 0.6f), 32, 40, 56, 26, 56, 42, 32, 56);
            c.Line(Mul(col, 0.5f), 1.4f, 20, 33, 30, 30); c.Line(Mul(col, 0.5f), 1.4f, 40, 48, 48, 40);
        }
        private static void Scrap(Canvas c, Color col)
        {
            c.Poly(Mul(col, 0.9f), 10, 40, 30, 26, 38, 34, 20, 50); c.Poly(Mul(col, 1.2f), 28, 18, 52, 22, 46, 36, 30, 32); c.Poly(Mul(col, 0.7f), 34, 40, 54, 38, 50, 54, 36, 52);
            c.Circle(Dark, 44, 26, 2.4f); c.Circle(Dark, 22, 41, 2f); c.Outline(Dark, 1f, 28, 18, 52, 22, 46, 36, 30, 32);
        }
        private static void Droplet(Canvas c, Color col, bool refined)
        {
            c.Poly(Mul(col, 0.8f), 32, 8, 46, 32, 46, 42, 38, 54, 26, 54, 18, 42, 18, 32); c.Poly(Mul(col, 1.15f), 32, 8, 18, 32, 18, 42, 26, 54, 30, 40);
            c.Poly(Lerp(col, Color.white, 0.6f), 24, 34, 28, 32, 27, 44, 23, 42);
            if (refined) { c.Ring(Gold, 32, 36, 24, 1.6f); c.Circle(Gold, 32, 8, 2.5f); }
        }
        private static void Crystal(Canvas c, Color col, int rank, bool plainFacets)
        {
            if (!plainFacets && rank >= 4) c.Ring(Mul(col, 1.1f), 32, 33, 28, 2f + (rank - 4));
            if (!plainFacets && rank == 6) { c.Line(Gold, 1.5f, 32, 1, 32, 12); c.Line(Gold, 1.5f, 8, 4, 14, 12); c.Line(Gold, 1.5f, 56, 4, 50, 12); }
            c.Poly(Mul(col, 1.3f), 32, 8, 20, 26, 32, 56, 26, 28);
            c.Poly(Mul(col, 1.0f), 32, 8, 26, 28, 32, 56, 38, 28);
            c.Poly(Mul(col, 0.75f), 32, 8, 38, 28, 32, 56, 44, 26);
            c.Poly(Mul(col, 0.55f), 20, 26, 26, 28, 32, 56); c.Poly(Mul(col, 0.5f), 44, 26, 38, 28, 32, 56);
            c.Line(Lerp(col, Color.white, 0.7f), 1.5f, 32, 8, 26, 28); c.Line(Lerp(col, Color.white, 0.7f), 1.2f, 32, 8, 38, 28);
            if (!plainFacets) { if (rank >= 2) c.Poly(Lerp(col, Color.white, 0.75f), 28, 18, 31, 14, 31, 22); if (rank >= 3) c.Circle(Lerp(col, Color.white, 0.8f), 46, 14, 2f); if (rank >= 5) { c.Circle(Color.white, 12, 14, 2.2f); c.Circle(Color.white, 52, 46, 2.2f); } }
            else { c.Circle(Lerp(col, Color.white, 0.8f), 46, 14, 2f); }
            c.Outline(Dark, 1f, 32, 8, 20, 26, 32, 56, 44, 26);
        }
        private static void Ingot(Canvas c, Color col)
        {
            c.Poly(Mul(col, 1.25f), 14, 28, 22, 18, 50, 18, 56, 28); c.Poly(col, 14, 28, 56, 28, 56, 44, 14, 44); c.Poly(Mul(col, 0.7f), 56, 28, 50, 18, 50, 34, 56, 44);
            c.Poly(Lerp(col, Color.white, 0.5f), 24, 21, 48, 21, 51, 25, 21, 25); c.Outline(Dark, 1.2f, 14, 28, 22, 18, 50, 18, 56, 28, 56, 44, 14, 44);
        }
        private static void Plates(Canvas c, Color col)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = 38 - i * 10;
                c.Poly(Mul(col, 1.2f - i * 0.05f), 10, y, 20, y - 8, 54, y - 8, 54, y + 2, 44, y + 10, 10, y + 10);
                c.Poly(Mul(col, 0.7f), 10, y + 4, 44, y + 4, 44, y + 10, 10, y + 10);
                c.Line(Lerp(col, Color.white, 0.5f), 1.2f, 22, y - 5, 52, y - 5);
            }
            c.Outline(Dark, 1f, 10, 48, 44, 48, 54, 30);
        }
        private static void Coil(Canvas c, Color col)
        {
            c.Circle(Dark, 32, 32, 22); for (int i = 0; i < 5; i++) c.Ring(Mul(col, 1.15f - i * 0.12f), 32, 32, 20 - i * 3.4f, 2.6f);
            c.Circle(Steel, 32, 32, 4f); c.Line(col, 2.4f, 40, 20, 58, 10); c.Circle(Gold, 58, 10, 2.6f);
        }
        private static void Gears(Canvas c, Color col)
        {
            Gear(c, Mul(col, 1.1f), 24, 26, 14, 8, 5f); Gear(c, Mul(col, 0.85f), 44, 42, 11, 8, 4f);
        }
        private static void Gear(Canvas c, Color col, float cx, float cy, float r, int teeth, float toothH)
        {
            for (int i = 0; i < teeth; i++)
            {
                float a = i * Mathf.PI * 2f / teeth, ca = Mathf.Cos(a), sa = Mathf.Sin(a), px = -sa, py = ca;
                float x1 = cx + ca * (r - 1f), y1 = cy + sa * (r - 1f), x2 = cx + ca * (r + toothH), y2 = cy + sa * (r + toothH); float w = r * 0.28f;
                c.Poly(Mul(col, 0.9f), x1 + px * w, y1 + py * w, x2 + px * w * 0.7f, y2 + py * w * 0.7f, x2 - px * w * 0.7f, y2 - py * w * 0.7f, x1 - px * w, y1 - py * w);
            }
            c.Circle(col, cx, cy, r); c.Circle(Dark, cx, cy, r * 0.38f); c.Ring(Mul(col, 1.3f), cx, cy, r * 0.7f, 1.2f);
        }
        private static void Electrical(Canvas c, Color col)
        {
            c.Poly(Mul(col, 0.8f), 12, 36, 34, 36, 34, 52, 12, 52); c.Poly(Mul(col, 1.1f), 12, 36, 18, 30, 40, 30, 34, 36);
            c.Circle(Steel, 46, 22, 10); c.Ring(col, 46, 22, 6f, 2f); c.Circle(Dark, 46, 22, 2.5f);
            c.Line(col, 2.4f, 23, 36, 23, 20); c.Line(col, 2.4f, 23, 20, 36, 22); c.Poly(Gold, 40, 40, 52, 40, 46, 52); c.Line(Dark, 1.4f, 46, 42, 46, 49);
        }
        private static void Barrel(Canvas c, Color col, bool glow)
        {
            c.Poly(Mul(col, 0.7f), 6, 24, 40, 24, 40, 34, 6, 34); c.Poly(Mul(col, 1.15f), 6, 24, 40, 24, 40, 27, 6, 27); c.Poly(Mul(col, 0.9f), 38, 20, 58, 20, 58, 38, 38, 38);
            c.Poly(Mul(col, 0.6f), 22, 34, 32, 34, 28, 54, 20, 54); c.Circle(Dark, 58, 29, 3f); c.Poly(Mul(col, 0.5f), 38, 38, 46, 38, 44, 46, 40, 46);
            if (glow) { c.Line(new Color(0.4f, 0.9f, 1f), 2f, 10, 29, 36, 29); c.Ring(new Color(0.4f, 0.9f, 1f), 48, 29, 6f, 1.6f); }
            else c.Line(Dark, 1.2f, 10, 29, 36, 29);
        }
        private static void Board(Canvas c, Color col)
        {
            c.Poly(Mul(col, 0.75f), 8, 14, 56, 14, 56, 50, 8, 50); c.Outline(Mul(col, 1.3f), 1.4f, 8, 14, 56, 14, 56, 50, 8, 50);
            Color trace = Lerp(col, Gold, 0.6f);
            c.Line(trace, 1.6f, 12, 22, 28, 22); c.Line(trace, 1.6f, 28, 22, 28, 34); c.Line(trace, 1.6f, 28, 34, 44, 34); c.Line(trace, 1.6f, 14, 44, 38, 44); c.Line(trace, 1.6f, 38, 44, 38, 38);
            c.Poly(Dark, 36, 20, 52, 20, 52, 30, 36, 30); c.Poly(Dark, 14, 28, 22, 28, 22, 38, 14, 38); c.Circle(Gold, 46, 44, 2.4f); c.Circle(Gold, 50, 40, 2f);
        }
        private static void Piston(Canvas c, Color col)
        {
            c.Poly(Mul(col, 0.8f), 10, 34, 40, 34, 40, 54, 10, 54); c.Poly(Mul(col, 1.15f), 10, 34, 16, 28, 46, 28, 40, 34); c.Poly(Mul(col, 0.6f), 40, 34, 46, 28, 46, 48, 40, 54);
            c.Poly(Steel, 20, 10, 30, 10, 30, 34, 20, 34); c.Poly(Mul(Steel, 1.2f), 17, 6, 33, 6, 33, 12, 17, 12);
            c.Circle(Dark, 25, 44, 3f); c.Circle(Dark, 46, 18, 7f); c.Ring(Steel, 46, 18, 7f, 2f);
        }
        private static void Precision(Canvas c, Color col)
        {
            Gear(c, col, 32, 32, 14, 12, 3f); c.Ring(new Color(0.5f, 0.85f, 1f), 32, 32, 24f, 1.4f);
            c.Line(new Color(0.5f, 0.85f, 1f), 1.4f, 32, 2, 32, 12); c.Line(new Color(0.5f, 0.85f, 1f), 1.4f, 32, 52, 32, 62); c.Line(new Color(0.5f, 0.85f, 1f), 1.4f, 2, 32, 12, 32); c.Line(new Color(0.5f, 0.85f, 1f), 1.4f, 52, 32, 62, 32);
        }
        private static void Robot(Canvas c, Color col)
        {
            c.Poly(Mul(col, 0.8f), 14, 18, 50, 18, 50, 46, 14, 46); c.Poly(Mul(col, 1.15f), 14, 18, 20, 12, 44, 12, 50, 18); c.Line(Steel, 2.4f, 32, 12, 32, 5); c.Circle(Gold, 32, 5, 2.6f);
            c.Circle(Color.white, 25, 30, 5); c.Circle(Color.white, 40, 30, 5); c.Circle(Dark, 26, 30, 2.4f); c.Circle(Dark, 41, 30, 2.4f); c.Poly(Dark, 24, 40, 41, 40, 41, 43, 24, 43);
            c.Poly(Steel, 8, 26, 14, 26, 14, 38, 8, 38); c.Poly(Steel, 50, 26, 56, 26, 56, 38, 50, 38);
        }
        private static void Data(Canvas c, Color col)
        {
            c.Poly(Mul(col, 1.2f), 32, 8, 54, 20, 32, 32, 10, 20); c.Poly(Mul(col, 0.85f), 10, 20, 32, 32, 32, 56, 10, 44); c.Poly(Mul(col, 0.6f), 32, 32, 54, 20, 54, 44, 32, 56);
            c.Line(Color.white, 1.4f, 16, 30, 26, 36); c.Line(Color.white, 1.4f, 16, 36, 26, 42); c.Circle(Color.white, 44, 38, 2f); c.Circle(Color.white, 44, 46, 2f); c.Line(Color.white, 1.2f, 44, 38, 44, 46);
        }
        private static void Boss(Canvas c, string id, Color col)
        {
            c.Poly(Mul(col, 0.35f), 32, 3, 57, 17, 57, 47, 32, 61, 7, 47, 7, 17); c.Outline(Gold, 2.4f, 32, 3, 57, 17, 57, 47, 32, 61, 7, 47, 7, 17);
            Color hi = Mul(col, 1.3f), lo = Mul(col, 0.8f);
            switch (id)
            {
                case "swarmer_core": c.Circle(col, 32, 32, 12); c.Circle(hi, 28, 28, 4); for (int i = 0; i < 6; i++) { float a = i * 1.047f; c.Line(lo, 2f, 32 + Mathf.Cos(a) * 12, 32 + Mathf.Sin(a) * 12, 32 + Mathf.Cos(a) * 19, 32 + Mathf.Sin(a) * 19); } break;
                case "broodmother_essence": c.Poly(col, 32, 14, 44, 34, 32, 50, 20, 34); c.Circle(hi, 32, 32, 5); c.Circle(lo, 21, 20, 3); c.Circle(lo, 43, 20, 3); break;
                case "sentinel_fragment": c.Poly(hi, 32, 12, 42, 26, 36, 50, 24, 44, 22, 24); c.Poly(lo, 32, 12, 42, 26, 36, 50); c.Line(Dark, 1.4f, 26, 28, 36, 38); break;
                case "behemoth_core": c.Circle(lo, 32, 32, 15); c.Circle(col, 32, 32, 11); c.Ring(hi, 32, 32, 7f, 2f); c.Poly(hi, 32, 8, 35, 18, 29, 18); c.Poly(hi, 32, 56, 35, 46, 29, 46); break;
                case "ancient_essence": c.Line(hi, 3f, 32, 50, 32, 20); c.Poly(col, 32, 12, 40, 24, 32, 28, 24, 24); c.Poly(lo, 32, 28, 44, 34, 32, 40); c.Poly(lo, 32, 34, 20, 40, 32, 46); break;
                case "corrupted_crystal": Crystal(c, col, 3, true); c.Line(new Color(0.9f, 0.2f, 0.8f), 2f, 22, 20, 42, 46); c.Line(new Color(0.9f, 0.2f, 0.8f), 2f, 42, 20, 24, 46); break;
                case "colossus_core": c.Poly(col, 18, 22, 46, 22, 50, 42, 14, 42); c.Poly(hi, 18, 22, 46, 22, 44, 28, 20, 28); c.Poly(Dark, 24, 32, 30, 32, 30, 38, 24, 38); c.Poly(Dark, 34, 32, 40, 32, 40, 38, 34, 38); c.Poly(lo, 14, 42, 50, 42, 44, 52, 20, 52); break;
                default: c.Poly(hi, 32, 50, 16, 34, 16, 24, 24, 17, 32, 24, 40, 17, 48, 24, 48, 34); c.Poly(col, 32, 50, 48, 34, 48, 24, 40, 17, 32, 24); c.Circle(Color.white, 26, 26, 2f); break;
            }
        }
        private static void Crate(Canvas c, Color col)
        {
            c.Poly(Mul(col, 1.2f), 8, 22, 32, 12, 56, 22, 32, 32); c.Poly(Mul(col, 0.85f), 8, 22, 32, 32, 32, 54, 8, 44); c.Poly(Mul(col, 0.6f), 32, 32, 56, 22, 56, 44, 32, 54);
            c.Line(Dark, 1.4f, 8, 22, 32, 32); c.Line(Dark, 1.4f, 32, 32, 56, 22);
        }
    }
}
