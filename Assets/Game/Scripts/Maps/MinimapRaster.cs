using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Maps
{
    /// <summary>What the map draws this frame (reused every update; no allocation).</summary>
    public sealed class MapFrame
    {
        public Vector2 viewCenter;          // world XZ at the middle of the picture
        public float spanMetres = 70f;      // world metres across the picture
        public Vector2 player;              // world XZ
        public Vector2 aim = Vector2.up;    // world XZ direction (need not be unit)
        public bool drawPlayer = true;
        public bool showEnemies = true;
        public bool showLoot = true;
        public bool showLandmarks = true;
        public int minLootRarity;
        public int maxEnemyMarkers = 600;
        public int maxLootMarkers = 300;
        public int maxSpecialMarkers = 96;
        public int clusterCell = 4;
        /// <summary>Counters filled by Compose (for the self-test and the benchmark overlay).</summary>
        public int drawnEnemies, drawnEnemyClusters, drawnLoot, drawnSpecial;
    }

    /// <summary>
    /// Draws the map into a plain pixel array: a pre-baked picture of the arena (terrain, paths, obstacles) plus the live markers. No camera, no
    /// GameObjects, no per-frame allocation after construction, and no Unity API except Color32/Vector2 maths, so it is fully testable.
    /// Crowds are drawn as clusters: markers that land in the same small screen cell are merged, so hundreds of enemies cost one pass and stay readable.
    /// </summary>
    public sealed class MinimapRaster
    {
        public const float PixelsPerMetre = 2f;

        private readonly ArenaMapData data;
        private readonly int bgW, bgH;
        private readonly Color32[] bg;
        private readonly float minX, minZ;

        // scratch (grown on demand, reused)
        private int[] columnToBg = new int[0];
        private int[] cellCount = new int[0];
        private float[] cellX = new float[0], cellY = new float[0];
        private byte[] cellRarity = new byte[0];
        private Color32[] cellColor = new Color32[0];

        public static Color32 VoidColor { get { return new Color32(14, 17, 22, 255); } }
        public static Color32 GroundColor { get { return new Color32(46, 78, 54, 255); } }
        private static Color32 Dark { get { return new Color32(10, 12, 16, 255); } }

        public int BackgroundWidth { get { return bgW; } }
        public int BackgroundHeight { get { return bgH; } }

        public MinimapRaster(ArenaMapData data)
        {
            this.data = data;
            bgW = Mathf.Max(8, Mathf.CeilToInt(data.bounds.Width * PixelsPerMetre));
            bgH = Mathf.Max(8, Mathf.CeilToInt(data.bounds.Depth * PixelsPerMetre));
            minX = data.bounds.center.x - data.bounds.halfWidth;
            minZ = data.bounds.center.y - data.bounds.halfDepth;
            bg = new Color32[bgW * bgH];
            BuildBackground();
        }

        public Color32 BackgroundAt(int x, int y) { return bg[y * bgW + x]; }

        // ------------------------------------------------------------------------------------------------ background

        private static Color32 TerrainColor(MapTerrain t)
        {
            switch (t)
            {
                case MapTerrain.Path: return new Color32(128, 102, 68, 255);
                case MapTerrain.Tree: return new Color32(28, 92, 50, 255);
                case MapTerrain.Rock: return new Color32(112, 116, 124, 255);
                case MapTerrain.Ruin: return new Color32(176, 170, 148, 255);
                case MapTerrain.Log: return new Color32(98, 72, 48, 255);
                case MapTerrain.Cliff: return new Color32(76, 72, 70, 255);
                case MapTerrain.Hedge: return new Color32(34, 84, 46, 255);
                default: return new Color32(120, 120, 120, 255);
            }
        }

        private void BuildBackground()
        {
            Color32 ground = GroundColor;
            for (int i = 0; i < bg.Length; i++) bg[i] = ground;
            // paths first, then everything standing on top of them
            for (int i = 0; i < data.shapes.Count; i++) if (data.shapes[i].terrain == MapTerrain.Path) Stamp(data.shapes[i]);
            for (int i = 0; i < data.shapes.Count; i++) if (data.shapes[i].terrain != MapTerrain.Path) Stamp(data.shapes[i]);
            // a one-pixel frame at the edge of the playable floor
            Color32 frame = new Color32(200, 205, 212, 255);
            for (int x = 0; x < bgW; x++) { bg[x] = frame; bg[(bgH - 1) * bgW + x] = frame; }
            for (int y = 0; y < bgH; y++) { bg[y * bgW] = frame; bg[y * bgW + bgW - 1] = frame; }
        }

        private void Stamp(MapShape s)
        {
            Color32 color = TerrainColor(s.terrain);
            float hx = Mathf.Max(0.45f, s.hx), hz = Mathf.Max(0.45f, s.hz);
            float rad = s.yaw * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            float reach = Mathf.Sqrt(hx * hx + hz * hz);
            int x0 = Mathf.Max(0, Mathf.FloorToInt((s.cx - reach - minX) * PixelsPerMetre));
            int x1 = Mathf.Min(bgW - 1, Mathf.CeilToInt((s.cx + reach - minX) * PixelsPerMetre));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((s.cz - reach - minZ) * PixelsPerMetre));
            int y1 = Mathf.Min(bgH - 1, Mathf.CeilToInt((s.cz + reach - minZ) * PixelsPerMetre));
            for (int y = y0; y <= y1; y++)
            {
                float wz = minZ + (y + 0.5f) / PixelsPerMetre;
                for (int x = x0; x <= x1; x++)
                {
                    float wx = minX + (x + 0.5f) / PixelsPerMetre;
                    float dx = wx - s.cx, dz = wz - s.cz;
                    float lx = cos * dx - sin * dz, lz = sin * dx + cos * dz;
                    bool inside = s.ellipse ? (lx * lx) / (hx * hx) + (lz * lz) / (hz * hz) <= 1f : Mathf.Abs(lx) <= hx && Mathf.Abs(lz) <= hz;
                    if (inside) bg[y * bgW + x] = color;
                }
            }
        }

        // ------------------------------------------------------------------------------------------------ composing

        /// <summary>Draws the whole picture (square, w x h pixels, row 0 at the bottom so world +Z is up).</summary>
        public void Compose(Color32[] dst, int w, int h, MapFrame f, List<MapMarker> markers)
        {
            f.drawnEnemies = f.drawnEnemyClusters = f.drawnLoot = f.drawnSpecial = 0;
            DrawBackground(dst, w, h, f);
            float scale = w / Mathf.Max(1f, f.spanMetres);

            if (f.showLandmarks)
                for (int i = 0; i < data.landmarks.Count; i++)
                {
                    int px, py;
                    if (ToPixel(f, scale, w, h, data.landmarks[i].position.x, data.landmarks[i].position.y, out px, out py))
                        Shape(dst, w, h, px, py, 3, MapMarkerShape.Diamond, MapMarkerStyle.LandmarkColor, true);
                }

            // the respawn point is always shown
            {
                int px, py;
                if (ToPixel(f, scale, w, h, data.respawn.x, data.respawn.y, out px, out py))
                {
                    Ring(dst, w, h, px, py, 5, MapMarkerStyle.RespawnColor);
                    Shape(dst, w, h, px, py, 1, MapMarkerShape.Dot, MapMarkerStyle.RespawnColor, false);
                }
            }

            if (markers != null)
            {
                if (f.showLoot) DrawClusters(dst, w, h, f, scale, markers, true);
                DrawSpecial(dst, w, h, f, scale, markers);
                if (f.showEnemies) DrawClusters(dst, w, h, f, scale, markers, false);
            }

            if (f.drawPlayer)
            {
                int px, py;
                if (ToPixel(f, scale, w, h, f.player.x, f.player.y, out px, out py)) DrawPlayer(dst, w, h, px, py, f.aim);
            }
        }

        private void DrawBackground(Color32[] dst, int w, int h, MapFrame f)
        {
            if (columnToBg.Length < w) columnToBg = new int[w];
            float scale = w / Mathf.Max(1f, f.spanMetres);
            for (int i = 0; i < w; i++)
            {
                float wx = f.viewCenter.x + (i + 0.5f - w * 0.5f) / scale;
                int bx = Mathf.FloorToInt((wx - minX) * PixelsPerMetre);
                columnToBg[i] = (bx < 0 || bx >= bgW) ? -1 : bx;
            }
            Color32 voidColor = VoidColor;
            for (int j = 0; j < h; j++)
            {
                float wz = f.viewCenter.y + (j + 0.5f - h * 0.5f) / scale;
                int by = Mathf.FloorToInt((wz - minZ) * PixelsPerMetre);
                int row = j * w;
                if (by < 0 || by >= bgH) { for (int i = 0; i < w; i++) dst[row + i] = voidColor; continue; }
                int bgRow = by * bgW;
                for (int i = 0; i < w; i++)
                {
                    int bx = columnToBg[i];
                    dst[row + i] = bx < 0 ? voidColor : bg[bgRow + bx];
                }
            }
        }

        private static bool ToPixel(MapFrame f, float scale, int w, int h, float wx, float wz, out int px, out int py)
        {
            float fx = (wx - f.viewCenter.x) * scale + w * 0.5f;
            float fy = (wz - f.viewCenter.y) * scale + h * 0.5f;
            px = (int)fx; py = (int)fy;
            return fx >= 0f && fy >= 0f && fx < w && fy < h;
        }

        // Enemies or loot, merged by screen cell.
        private void DrawClusters(Color32[] dst, int w, int h, MapFrame f, float scale, List<MapMarker> markers, bool loot)
        {
            int cell = Mathf.Clamp(f.clusterCell, 2, 12);
            int gw = (w + cell - 1) / cell, gh = (h + cell - 1) / cell, cells = gw * gh;
            if (cellCount.Length < cells)
            {
                cellCount = new int[cells]; cellX = new float[cells]; cellY = new float[cells]; cellRarity = new byte[cells]; cellColor = new Color32[cells];
            }
            else Array.Clear(cellCount, 0, cells);

            int limit = loot ? f.maxLootMarkers : f.maxEnemyMarkers, looked = 0;
            for (int i = 0; i < markers.Count && looked < limit; i++)
            {
                MapMarker m = markers[i];
                if (loot ? m.kind != MapMarkerKind.Loot : m.kind != MapMarkerKind.Enemy) continue;
                if (!m.IsLive) continue;
                if (loot && m.rarity < f.minLootRarity) continue;
                Vector3 p = m.Position;
                int px, py;
                if (!ToPixel(f, scale, w, h, p.x, p.z, out px, out py)) continue;
                looked++;
                int g = (py / cell) * gw + (px / cell);
                if (cellCount[g] == 0) { cellX[g] = 0f; cellY[g] = 0f; cellRarity[g] = 0; cellColor[g] = m.color; }
                cellCount[g]++;
                cellX[g] += px; cellY[g] += py;
                if (loot && (cellCount[g] == 1 || m.rarity >= cellRarity[g])) { cellRarity[g] = (byte)Mathf.Clamp(m.rarity, 0, 255); cellColor[g] = m.color; }
            }

            for (int g = 0; g < cells; g++)
            {
                int n = cellCount[g];
                if (n == 0) continue;
                int x = Mathf.RoundToInt(cellX[g] / n), y = Mathf.RoundToInt(cellY[g] / n);
                if (loot)
                {
                    f.drawnLoot += n;
                    Shape(dst, w, h, x, y, n > 1 ? 3 : 2, MapMarkerShape.Square, Dark, false);
                    Shape(dst, w, h, x, y, n > 1 ? 2 : 1, MapMarkerShape.Square, cellColor[g], false);
                }
                else
                {
                    f.drawnEnemies += n; f.drawnEnemyClusters++;
                    Color32 c = cellColor[g];
                    if (n >= 8) { Shape(dst, w, h, x, y, 5, MapMarkerShape.Dot, Dark, false); Shape(dst, w, h, x, y, 4, MapMarkerShape.Dot, c, false); Shape(dst, w, h, x, y, 2, MapMarkerShape.Dot, new Color32(120, 24, 24, 255), false); }
                    else if (n >= 4) { Shape(dst, w, h, x, y, 4, MapMarkerShape.Dot, Dark, false); Shape(dst, w, h, x, y, 3, MapMarkerShape.Dot, c, false); }
                    else if (n >= 2) Shape(dst, w, h, x, y, 2, MapMarkerShape.Dot, c, false);
                    else Shape(dst, w, h, x, y, 1, MapMarkerShape.Dot, c, false);
                }
            }
        }

        // Elite / boss / objective / portal / resource / interactive markers: drawn one by one with their own shape (bounded count).
        private static void DrawSpecial(Color32[] dst, int w, int h, MapFrame f, float scale, List<MapMarker> markers)
        {
            int drawn = 0;
            for (int i = 0; i < markers.Count && drawn < f.maxSpecialMarkers; i++)
            {
                MapMarker m = markers[i];
                if (m.kind == MapMarkerKind.Enemy || m.kind == MapMarkerKind.Loot || m.kind == MapMarkerKind.Player || m.kind == MapMarkerKind.Respawn || m.kind == MapMarkerKind.Landmark) continue;
                if (!m.IsLive) continue;
                bool enemyKind = m.kind == MapMarkerKind.EliteEnemy || m.kind == MapMarkerKind.RareEnemy || m.kind == MapMarkerKind.Miniboss;
                if (enemyKind && !f.showEnemies) continue;
                Vector3 p = m.Position;
                int px, py;
                if (!ToPixel(f, scale, w, h, p.x, p.z, out px, out py)) continue;
                int r = MapMarkerStyle.RadiusOf(m.kind);
                MapMarkerShape shape = MapMarkerStyle.ShapeOf(m.kind);
                if (shape == MapMarkerShape.Ring) Ring(dst, w, h, px, py, r + 1, m.color);
                else { Shape(dst, w, h, px, py, r + 1, shape, Dark, false); Shape(dst, w, h, px, py, r, shape, m.color, false); }
                drawn++;
            }
            f.drawnSpecial = drawn;
        }

        // ------------------------------------------------------------------------------------------------ primitives

        private static void Put(Color32[] dst, int w, int h, int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            dst[y * w + x] = c;
        }

        /// <summary>A filled marker of "radius" r pixels (a dot is a disc, a square covers 2r+1 pixels, a diamond is a rotated square).</summary>
        public static void Shape(Color32[] dst, int w, int h, int cx, int cy, int r, MapMarkerShape shape, Color32 c, bool outline)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    bool inside;
                    switch (shape)
                    {
                        case MapMarkerShape.Square: inside = true; break;
                        case MapMarkerShape.Diamond: inside = Mathf.Abs(dx) + Mathf.Abs(dy) <= r; break;
                        case MapMarkerShape.Triangle: inside = dy >= -r && Mathf.Abs(dx) <= (r - dy) / 2 + 0; break;
                        default: inside = dx * dx + dy * dy <= r * r + r * 0.5f; break;
                    }
                    if (inside) Put(dst, w, h, cx + dx, cy + dy, c);
                }
            if (outline)
            {
                // a dark rim around diamonds (landmarks) so they read on any terrain
                for (int dy = -r - 1; dy <= r + 1; dy++)
                    for (int dx = -r - 1; dx <= r + 1; dx++)
                        if (Mathf.Abs(dx) + Mathf.Abs(dy) == r + 1) Put(dst, w, h, cx + dx, cy + dy, Dark);
            }
        }

        public static void Ring(Color32[] dst, int w, int h, int cx, int cy, int r, Color32 c)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int d2 = dx * dx + dy * dy;
                    if (d2 <= r * r + r && d2 >= (r - 1) * (r - 1)) Put(dst, w, h, cx + dx, cy + dy, c);
                }
        }

        private static void Line(Color32[] dst, int w, int h, int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            for (int guard = 0; guard < 512; guard++)
            {
                Put(dst, w, h, x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        /// <summary>The player: a white arrow head pointing along the aim direction with an aim line in front of it.</summary>
        public static void DrawPlayer(Color32[] dst, int w, int h, int px, int py, Vector2 aim)
        {
            Vector2 d = aim.sqrMagnitude < 1e-6f ? Vector2.up : aim.normalized;
            Vector2 side = new Vector2(-d.y, d.x);
            Color32 white = MapMarkerStyle.PlayerColor;
            // aim line (dark under-line, then white)
            int lx = px + Mathf.RoundToInt(d.x * 14f), ly = py + Mathf.RoundToInt(d.y * 14f);
            Line(dst, w, h, px + 1, py, lx + 1, ly, Dark);
            Line(dst, w, h, px, py, lx, ly, new Color32(255, 255, 255, 200));
            // arrow head: tip, left and right base corners, filled by scanning the bounding box
            Vector2 tip = new Vector2(px, py) + d * 6f;
            Vector2 a = new Vector2(px, py) - d * 4f + side * 4.5f;
            Vector2 b = new Vector2(px, py) - d * 4f - side * 4.5f;
            for (int y = py - 8; y <= py + 8; y++)
                for (int x = px - 8; x <= px + 8; x++)
                    if (InTriangle(new Vector2(x, y), tip, a, b)) Put(dst, w, h, x, y, white);
            for (int y = py - 9; y <= py + 9; y++)
                for (int x = px - 9; x <= px + 9; x++)
                {
                    Vector2 q = new Vector2(x, y);
                    if (!InTriangle(q, tip, a, b) && Dist(q, tip, a, b) < 1.6f) Put(dst, w, h, x, y, Dark);
                }
        }

        private static float Cross(Vector2 p, Vector2 a, Vector2 b) { return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y); }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f, pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        private static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        private static float Dist(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { return Mathf.Min(DistSeg(p, a, b), Mathf.Min(DistSeg(p, b, c), DistSeg(p, c, a))); }
    }
}
