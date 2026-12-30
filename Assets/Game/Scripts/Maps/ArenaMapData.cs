using System.Collections.Generic;
using InfinityForge.EnvironmentKit;
using UnityEngine;

namespace InfinityForge.Maps
{
    /// <summary>What a terrain shape is drawn as on the map.</summary>
    public enum MapTerrain : byte { Path = 1, Tree = 2, Rock = 3, Ruin = 4, Log = 5, Cliff = 6, Hedge = 7 }

    /// <summary>A footprint on the map: a rectangle or an ellipse (centre, half extents in metres, yaw in degrees).</summary>
    public struct MapShape
    {
        public float cx, cz, hx, hz, yaw;
        public MapTerrain terrain;
        public bool ellipse;
    }

    public struct MapLandmark
    {
        public Vector2 position;
        public string name;
    }

    /// <summary>
    /// A simplified description of an arena for the map: its rectangle, the footprints of the major obstacles and the dirt paths, and its landmarks.
    /// Built once when the arena loads (from the scene, or from a layout list in tests); the minimap turns it into a small picture and never touches
    /// the scene again. Small decoration (grass, flowers, small rocks, stumps) is left out on purpose.
    /// </summary>
    public sealed class ArenaMapData
    {
        public ArenaBounds bounds;
        public readonly List<MapShape> shapes = new List<MapShape>(256);
        public readonly List<MapLandmark> landmarks = new List<MapLandmark>(16);
        public Vector2 respawn;
        public string displayName = "Arena";

        public ArenaMapData(ArenaBounds bounds) { this.bounds = bounds; }

        /// <summary>Which map category a kit asset belongs to. Returns false for pieces the map leaves out.</summary>
        public static bool Classify(string id, out MapTerrain terrain, out bool ellipse, out bool landmark)
        {
            terrain = MapTerrain.Rock; ellipse = true; landmark = false;
            if (string.IsNullOrEmpty(id) || !id.StartsWith("Env_")) return false;
            if (id.StartsWith("Env_Path_") || id.StartsWith("Env_Ground_Dirt")) { terrain = MapTerrain.Path; ellipse = id.StartsWith("Env_Ground_Dirt"); return true; }
            if (id.StartsWith("Env_Tree_Stump") || id.StartsWith("Env_Ground_") || id.StartsWith("Env_Grass") || id.StartsWith("Env_Flowers") || id.StartsWith("Env_Bush")) return false;
            if (id == "Env_Rock_C" || id == "Env_Rock_E" || id == "Env_Rock_F") return false;
            if (id.StartsWith("Env_Tree_")) { terrain = MapTerrain.Tree; return true; }
            if (id.StartsWith("Env_Boundary_Cliff")) { terrain = MapTerrain.Cliff; ellipse = false; return true; }
            if (id.StartsWith("Env_Boundary_Hedge")) { terrain = MapTerrain.Hedge; ellipse = false; return true; }
            if (id.StartsWith("Env_Log_")) { terrain = MapTerrain.Log; ellipse = false; return true; }
            if (id.StartsWith("Env_Ruin_")) { terrain = MapTerrain.Ruin; ellipse = id.Contains("Pillar_Broken"); landmark = id == "Env_Ruin_Arch"; if (id.Contains("Wall") || id.Contains("Arch") || id.Contains("Steps") || id.Contains("Fallen") || id.Contains("Platform")) ellipse = false; return true; }
            if (id == "Env_Landmark_Monolith" || id == "Env_Landmark_Cairn" || id == "Env_Landmark_Well") { terrain = MapTerrain.Rock; landmark = true; return true; }
            if (id.StartsWith("Env_Rock_") || id.StartsWith("Env_Boulder")) { terrain = MapTerrain.Rock; return true; }
            return false;
        }

        /// <summary>Builds the data from a layout list (used by tests and tools; the running game scans the scene instead).</summary>
        public static ArenaMapData FromPlacements(List<Placement> layout, ArenaBounds bounds, Vector2 respawn)
        {
            var data = new ArenaMapData(bounds) { respawn = respawn };
            for (int i = 0; i < layout.Count; i++)
            {
                Placement p = layout[i];
                MapTerrain t; bool ellipse, landmark;
                if (!Classify(p.id, out t, out ellipse, out landmark)) continue;
                var s = new MapShape { cx = p.pos.x, cz = p.pos.z, yaw = p.yaw, terrain = t, ellipse = ellipse };
                float r = p.radius;
                if (t == MapTerrain.Path) { if (ellipse) { s.hx = r; s.hz = r; } else { s.hx = 2f * p.scale; s.hz = 1f * p.scale; } }
                else if (t == MapTerrain.Cliff) { s.hx = 3f; s.hz = 1.3f; }
                else if (t == MapTerrain.Hedge) { s.hx = 2f; s.hz = 0.8f; }
                else if (t == MapTerrain.Log) { s.hx = r; s.hz = 0.45f * p.scale; }
                else if (ellipse) { s.hx = r * 0.8f; s.hz = r * 0.8f; }
                else { s.hx = r * 0.85f; s.hz = Mathf.Min(r * 0.5f, 1.6f); }
                data.shapes.Add(s);
                if (landmark) data.landmarks.Add(new MapLandmark { position = new Vector2(p.pos.x, p.pos.z), name = p.id });
            }
            return data;
        }

        /// <summary>Scans the built environment of the running scene (one pass at load; cheap).</summary>
        public static ArenaMapData FromScene(EnvironmentRoot root, ArenaBounds bounds, Vector2 respawn)
        {
            var data = new ArenaMapData(bounds) { respawn = respawn };
            if (root == null) return data;
            if (root.definition != null) data.displayName = root.definition.displayName;
            GeneratedAssetInfo[] infos = root.GetComponentsInChildren<GeneratedAssetInfo>(false);
            for (int i = 0; i < infos.Length; i++)
            {
                GeneratedAssetInfo info = infos[i];
                MapTerrain t; bool ellipse, landmark;
                string id = !string.IsNullOrEmpty(info.assetId) ? info.assetId : info.name;
                if (!Classify(id, out t, out ellipse, out landmark)) continue;
                Vector3 scale = info.transform.lossyScale;
                Vector3 size = info.size;
                if (size.x < 0.01f || size.z < 0.01f) continue;
                Vector3 centre = info.transform.position;
                Renderer r = info.GetComponentInChildren<Renderer>();
                if (r != null) centre = r.bounds.center;
                var s = new MapShape
                {
                    cx = centre.x, cz = centre.z, yaw = info.transform.eulerAngles.y, terrain = t, ellipse = ellipse,
                    hx = size.x * Mathf.Abs(scale.x) * 0.5f, hz = size.z * Mathf.Abs(scale.z) * 0.5f
                };
                data.shapes.Add(s);
                if (landmark) data.landmarks.Add(new MapLandmark { position = new Vector2(info.transform.position.x, info.transform.position.z), name = id });
            }
            return data;
        }
    }
}
