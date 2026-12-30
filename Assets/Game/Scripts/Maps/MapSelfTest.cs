using System.Collections.Generic;
using System.Text;
using InfinityForge.EnvironmentKit;
using UnityEngine;

namespace InfinityForge.Maps
{
    /// <summary>Pure-logic self-tests for the minimap (V6-V8 revision): classification, drawing, markers, clustering, filters, limits, preferences. No scene needed.</summary>
    public static class MapSelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            bool ok = true;

            // ---- classification
            MapTerrain t; bool ellipse, landmark;
            ok &= Check(sb, "classify: trees are ellipses", ArenaMapData.Classify("Env_Tree_OakA", out t, out ellipse, out landmark) && t == MapTerrain.Tree && ellipse && !landmark);
            ok &= Check(sb, "classify: small decoration is left out", !ArenaMapData.Classify("Env_Grass_A", out t, out ellipse, out landmark) && !ArenaMapData.Classify("Env_Flowers_B", out t, out ellipse, out landmark)
                && !ArenaMapData.Classify("Env_Tree_Stump", out t, out ellipse, out landmark) && !ArenaMapData.Classify("Env_Rock_E", out t, out ellipse, out landmark) && !ArenaMapData.Classify("Env_Bush_A", out t, out ellipse, out landmark));
            ok &= Check(sb, "classify: monolith is a landmark, paths are paths, cliffs are rectangles",
                ArenaMapData.Classify("Env_Landmark_Monolith", out t, out ellipse, out landmark) && landmark
                && ArenaMapData.Classify("Env_Path_Straight_4m", out t, out ellipse, out landmark) && t == MapTerrain.Path
                && ArenaMapData.Classify("Env_Boundary_Cliff_6m", out t, out ellipse, out landmark) && t == MapTerrain.Cliff && !ellipse);

            // ---- data and background from the real layout
            ArenaSpec spec = ArenaSpec.Default;
            List<Placement> layout = GrasslandsLayout.Generate(spec);
            var bounds = new ArenaBounds(Vector2.zero, spec.halfW, spec.halfD);
            ArenaMapData data = ArenaMapData.FromPlacements(layout, bounds, spec.spawn);
            ok &= Check(sb, "map data: has obstacles and landmarks (" + data.shapes.Count + " shapes, " + data.landmarks.Count + " landmarks)", data.shapes.Count > 100 && data.landmarks.Count >= 5);
            var raster = new MinimapRaster(data);
            ok &= Check(sb, "raster: background covers the whole arena at 2 px per metre", raster.BackgroundWidth == Mathf.CeilToInt(bounds.Width * 2f) && raster.BackgroundHeight == Mathf.CeilToInt(bounds.Depth * 2f));

            // a tree and a dirt path piece appear in their colours
            Placement oak = default(Placement), pathPiece = default(Placement);
            bool haveOak = false, havePath = false;
            for (int i = 0; i < layout.Count; i++)
            {
                if (!haveOak && layout[i].id == "Env_Tree_OakA" && layout[i].section == "Old Grove") { oak = layout[i]; haveOak = true; }
                if (!havePath && layout[i].id == "Env_Path_Straight_4m") { pathPiece = layout[i]; havePath = true; }
            }
            ok &= Check(sb, "raster: a tree is drawn in the tree colour", haveOak && SameColor(raster.BackgroundAt(Bx(oak.pos.x, spec), Bx(oak.pos.z, spec)), new Color32(28, 92, 50, 255)));
            ok &= Check(sb, "raster: a dirt path is drawn in the path colour", havePath && SameColor(raster.BackgroundAt(Bx(pathPiece.pos.x, spec), Bx(pathPiece.pos.z, spec)), new Color32(128, 102, 68, 255)));

            // ---- composing
            const int W = 140;
            var dst = new Color32[W * W];
            var frame = new MapFrame { viewCenter = new Vector2(0f, -40f), spanMetres = 70f, player = new Vector2(0f, -40f), aim = Vector2.up, clusterCell = 4 };
            var markers = new List<MapMarker>();
            Color32 rare = new Color32(80, 140, 255, 255);
            markers.Add(Fixed(MapMarkerKind.Enemy, MapMarkerStyle.EnemyColor, 0, new Vector3(10f, 0f, -40f)));
            markers.Add(Fixed(MapMarkerKind.Loot, rare, 2, new Vector3(-10f, 0f, -40f)));
            markers.Add(Fixed(MapMarkerKind.Boss, MapMarkerStyle.ColorOf(MapMarkerKind.Boss), 0, new Vector3(0f, 0f, -25f)));
            raster.Compose(dst, W, W, frame, markers);
            ok &= Check(sb, "compose: the player is drawn in the middle, its aim line ahead of it", SameColor(dst[70 * W + 70], MapMarkerStyle.PlayerColor) && SameColor(dst[75 * W + 70], MapMarkerStyle.PlayerColor));
            ok &= Check(sb, "compose: an enemy 10 m to the right is a red dot at the right place", SameColor(dst[70 * W + 90], MapMarkerStyle.EnemyColor) && frame.drawnEnemies == 1);
            ok &= Check(sb, "compose: loot is drawn in its rarity colour", SameColor(dst[70 * W + 50], rare) && frame.drawnLoot == 1);
            ok &= Check(sb, "compose: a boss marker uses the reserved marker support", frame.drawnSpecial == 1 && SameColor(dst[(70 + 30) * W + 70], MapMarkerStyle.ColorOf(MapMarkerKind.Boss)));
            ok &= Check(sb, "compose: the respawn point is marked", SameColor(dst[70 * W + 70], MapMarkerStyle.PlayerColor) && HasColor(dst, MapMarkerStyle.RespawnColor));

            frame.showEnemies = false; frame.showLoot = false;
            raster.Compose(dst, W, W, frame, markers);
            ok &= Check(sb, "filters: hidden enemies and loot are not drawn, a boss still is", frame.drawnEnemies == 0 && frame.drawnLoot == 0 && frame.drawnSpecial == 1);
            frame.showEnemies = true; frame.showLoot = true; frame.minLootRarity = 3;
            raster.Compose(dst, W, W, frame, markers);
            ok &= Check(sb, "filters: loot below the minimum rarity is hidden", frame.drawnLoot == 0);
            frame.minLootRarity = 2;
            raster.Compose(dst, W, W, frame, markers);
            ok &= Check(sb, "filters: loot at the minimum rarity is shown", frame.drawnLoot == 1);

            // crowds and limits
            var crowd = new List<MapMarker>();
            for (int i = 0; i < 60; i++) crowd.Add(Fixed(MapMarkerKind.Enemy, MapMarkerStyle.EnemyColor, 0, new Vector3(12f + (i % 3) * 0.1f, 0f, -40f + (i % 5) * 0.1f)));
            frame.minLootRarity = 0;
            raster.Compose(dst, W, W, frame, crowd);
            ok &= Check(sb, "crowd: 60 enemies on one spot merge into one cluster", frame.drawnEnemies == 60 && frame.drawnEnemyClusters == 1);
            var spread = new List<MapMarker>();
            for (int i = 0; i < 40; i++) spread.Add(Fixed(MapMarkerKind.Enemy, MapMarkerStyle.EnemyColor, 0, new Vector3(-30f + i * 1.5f, 0f, -55f + (i % 4) * 6f)));
            frame.maxEnemyMarkers = 10;
            raster.Compose(dst, W, W, frame, spread);
            ok &= Check(sb, "limit: the enemy marker limit bounds the work", frame.drawnEnemies <= 10 && frame.drawnEnemies > 0);
            frame.maxEnemyMarkers = 600;
            var far = new List<MapMarker> { Fixed(MapMarkerKind.Enemy, MapMarkerStyle.EnemyColor, 0, new Vector3(300f, 0f, 300f)) };
            raster.Compose(dst, W, W, frame, far);
            ok &= Check(sb, "view: markers outside the window are not drawn", frame.drawnEnemies == 0);

            // landmarks
            Vector2 monolith = Vector2.zero; bool haveMonolith = false;
            for (int i = 0; i < data.landmarks.Count; i++) if (data.landmarks[i].name == "Env_Landmark_Monolith") { monolith = data.landmarks[i].position; haveMonolith = true; }
            frame.viewCenter = monolith; frame.player = new Vector2(1000f, 1000f); frame.drawPlayer = true; frame.showLandmarks = true;
            raster.Compose(dst, W, W, frame, null);
            bool shown = SameColor(dst[70 * W + 70], MapMarkerStyle.LandmarkColor);
            frame.showLandmarks = false;
            raster.Compose(dst, W, W, frame, null);
            bool hidden = !SameColor(dst[70 * W + 70], MapMarkerStyle.LandmarkColor);
            ok &= Check(sb, "landmarks: shown as gold diamonds and hidden by the setting", haveMonolith && shown && hidden);

            // outside the arena
            frame.viewCenter = new Vector2(60f, 0f); frame.showLandmarks = true;
            raster.Compose(dst, W, W, frame, null);
            ok &= Check(sb, "view: beyond the arena edge is empty void", SameColor(dst[70 * W + 139], MinimapRaster.VoidColor) && !SameColor(dst[70 * W + 0], MinimapRaster.VoidColor));

            // ---- registry
            MapMarkerRegistry.Clear();
            MapMarker m1 = MapMarkerRegistry.RegisterPoint(Vector3.zero, MapMarkerKind.Objective, MapMarkerStyle.ColorOf(MapMarkerKind.Objective));
            MapMarker m2 = MapMarkerRegistry.RegisterPoint(Vector3.one, MapMarkerKind.Portal, MapMarkerStyle.ColorOf(MapMarkerKind.Portal));
            MapMarker m3 = MapMarkerRegistry.RegisterPoint(Vector3.up, MapMarkerKind.Resource, MapMarkerStyle.ColorOf(MapMarkerKind.Resource));
            bool reg = MapMarkerRegistry.Count == 3;
            MapMarkerRegistry.Unregister(m1);
            MapMarkerRegistry.Unregister(m1);       // twice is safe
            bool removed = MapMarkerRegistry.Count == 2 && MapMarkerRegistry.At(0) == m3 && MapMarkerRegistry.At(1) == m2 && m3.index == 0;
            MapMarkerRegistry.Unregister(null);
            MapMarkerRegistry.Unregister(m2); MapMarkerRegistry.Unregister(m3);
            ok &= Check(sb, "registry: register, swap-remove, double remove and null are safe", reg && removed && MapMarkerRegistry.Count == 0);
            MapMarkerRegistry.Clear();
            ok &= Check(sb, "markers: every future kind has a colour, a shape and a size", AllKindsStyled());

            // ---- preferences
            var prefs = new MapPreferences { opacity = 5f, sizePixels = 9999, zoom = float.NaN, minLootRarity = 99, updateHz = 0f, clusterCellPixels = 100, maxEnemyMarkers = -4 };
            prefs.Clamp();
            ok &= Check(sb, "prefs: out-of-range and NaN values are repaired", prefs.opacity == 1f && prefs.sizePixels == MapPreferences.MaxSizePixels && prefs.zoom == 2f && prefs.minLootRarity == 6
                && prefs.updateHz == 2f && prefs.clusterCellPixels == 12 && prefs.maxEnemyMarkers == 20);
            var round = new MapPreferences { enabled = false, sizePixels = 260, opacity = 0.5f, zoom = 3f, showEnemies = false, showLoot = false, minLootRarity = 4, showLandmarks = false };
            MapPreferences back;
            bool parsed = MapPreferencesStore.TryParse(JsonUtility.ToJson(round), out back);
            ok &= Check(sb, "prefs: saved and loaded values are identical", parsed && !back.enabled && back.sizePixels == 260 && Mathf.Approximately(back.opacity, 0.5f) && Mathf.Approximately(back.zoom, 3f)
                && !back.showEnemies && !back.showLoot && back.minLootRarity == 4 && !back.showLandmarks);
            MapPreferences junk;
            ok &= Check(sb, "prefs: a broken file is rejected", !MapPreferencesStore.TryParse("{not json", out junk) && !MapPreferencesStore.TryParse("", out junk));
            ok &= Check(sb, "prefs: default zoom shows 80 m, zoom 4 shows 40 m", Mathf.Approximately(new MapPreferences().ViewSpanMetres, 80f) && Mathf.Approximately(new MapPreferences { zoom = 4f }.ViewSpanMetres, 40f));
            ok &= Check(sb, "prefs: file name is separate from the character save and the other settings", MapPreferencesStore.FileName == "map_preferences.json");

            // ---- expanded map window
            ok &= Check(sb, "expanded map: whole arena shown at zoom 1, window follows the player when zoomed and stays inside the arena",
                Mathf.Approximately(MapService.CenterAxis(30f, 0f, 50f, 100f), 0f) && Mathf.Approximately(MapService.CenterAxis(30f, 0f, 50f, 40f), 30f) && Mathf.Approximately(MapService.CenterAxis(49f, 0f, 50f, 40f), 30f));

            report = (ok ? "Map: all checks passed\n" : "Map: FAILURES\n") + sb;
            return ok;
        }

        private static MapMarker Fixed(MapMarkerKind kind, Color32 color, int rarity, Vector3 position)
        {
            return new MapMarker { kind = kind, color = color, rarity = rarity, hasFixedPosition = true, fixedPosition = position };
        }

        private static int Bx(float world, ArenaSpec spec) { return Mathf.FloorToInt((world + spec.halfW) * MinimapRaster.PixelsPerMetre); }

        private static bool SameColor(Color32 a, Color32 b) { return a.r == b.r && a.g == b.g && a.b == b.b; }

        private static bool HasColor(Color32[] px, Color32 c)
        {
            for (int i = 0; i < px.Length; i++) if (SameColor(px[i], c)) return true;
            return false;
        }

        private static bool AllKindsStyled()
        {
            foreach (MapMarkerKind k in System.Enum.GetValues(typeof(MapMarkerKind)))
            {
                Color32 c = MapMarkerStyle.ColorOf(k);
                if (c.a == 0 || MapMarkerStyle.RadiusOf(k) < 1) return false;
                MapMarkerStyle.ShapeOf(k);
            }
            return true;
        }

        private static bool Check(StringBuilder sb, string name, bool ok)
        {
            if (!ok) sb.Append("  FAIL ").Append(name).Append('\n');
            return ok;
        }
    }
}
