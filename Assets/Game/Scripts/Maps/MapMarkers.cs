using System.Collections.Generic;
using InfinityForge.Combat;
using UnityEngine;

namespace InfinityForge.Maps
{
    /// <summary>
    /// What a map marker stands for. Enemy, Loot, Respawn, Player and Landmark are used now; the rest are reserved so future gameplay (elite enemies,
    /// bosses, objectives, portals, resources, interactive places) can register markers without touching the map code. No gameplay exists behind them yet.
    /// </summary>
    public enum MapMarkerKind
    {
        Player = 0,
        Respawn = 1,
        Enemy = 2,
        EliteEnemy = 3,
        RareEnemy = 4,
        Miniboss = 5,
        Boss = 6,
        Loot = 7,
        Objective = 8,
        Portal = 9,
        Resource = 10,
        Interactive = 11,
        Landmark = 12
    }

    /// <summary>Shapes the map can draw for a marker.</summary>
    public enum MapMarkerShape { Dot = 0, Diamond = 1, Square = 2, Triangle = 3, Ring = 4 }

    /// <summary>Colour, shape and size of each marker kind (pixels at the compact minimap size). Pure data, no static fields.</summary>
    public static class MapMarkerStyle
    {
        public static Color32 EnemyColor { get { return new Color32(232, 76, 66, 255); } }
        public static Color32 PlayerColor { get { return new Color32(255, 255, 255, 255); } }
        public static Color32 RespawnColor { get { return new Color32(64, 208, 200, 255); } }
        public static Color32 LandmarkColor { get { return new Color32(244, 197, 66, 255); } }

        public static Color32 ColorOf(MapMarkerKind kind)
        {
            switch (kind)
            {
                case MapMarkerKind.Player: return PlayerColor;
                case MapMarkerKind.Respawn: return RespawnColor;
                case MapMarkerKind.Enemy: return EnemyColor;
                case MapMarkerKind.EliteEnemy: return new Color32(255, 140, 48, 255);
                case MapMarkerKind.RareEnemy: return new Color32(86, 150, 255, 255);
                case MapMarkerKind.Miniboss: return new Color32(190, 90, 255, 255);
                case MapMarkerKind.Boss: return new Color32(255, 52, 52, 255);
                case MapMarkerKind.Objective: return new Color32(255, 232, 96, 255);
                case MapMarkerKind.Portal: return new Color32(120, 100, 255, 255);
                case MapMarkerKind.Resource: return new Color32(120, 220, 120, 255);
                case MapMarkerKind.Interactive: return new Color32(120, 220, 255, 255);
                case MapMarkerKind.Landmark: return LandmarkColor;
                default: return new Color32(255, 255, 255, 255);
            }
        }

        public static MapMarkerShape ShapeOf(MapMarkerKind kind)
        {
            switch (kind)
            {
                case MapMarkerKind.EliteEnemy: case MapMarkerKind.RareEnemy: return MapMarkerShape.Diamond;
                case MapMarkerKind.Miniboss: case MapMarkerKind.Boss: return MapMarkerShape.Square;
                case MapMarkerKind.Objective: return MapMarkerShape.Triangle;
                case MapMarkerKind.Portal: return MapMarkerShape.Ring;
                case MapMarkerKind.Resource: case MapMarkerKind.Interactive: case MapMarkerKind.Landmark: return MapMarkerShape.Diamond;
                default: return MapMarkerShape.Dot;
            }
        }

        /// <summary>Half size in pixels of a special (non-clustered) marker.</summary>
        public static int RadiusOf(MapMarkerKind kind)
        {
            switch (kind)
            {
                case MapMarkerKind.Boss: return 5;
                case MapMarkerKind.Miniboss: return 4;
                case MapMarkerKind.EliteEnemy: case MapMarkerKind.RareEnemy: case MapMarkerKind.Portal: case MapMarkerKind.Objective: return 3;
                default: return 2;
            }
        }

        /// <summary>Enemy-family kinds are drawn clustered and follow the "show enemies" setting (a Boss marker is always shown).</summary>
        public static bool IsEnemyFamily(MapMarkerKind kind) { return kind == MapMarkerKind.Enemy; }
        public static bool IsAlwaysShown(MapMarkerKind kind) { return kind != MapMarkerKind.Enemy && kind != MapMarkerKind.Loot; }
    }

    /// <summary>
    /// One thing the map shows. Follows a transform (enemies, loot) or sits at a fixed point (objectives, portals). Display only: nothing here
    /// can change gameplay. A marker with an <see cref="owner"/> disappears when its owner dies.
    /// </summary>
    public sealed class MapMarker
    {
        public MapMarkerKind kind;
        public Color32 color;
        /// <summary>Rarity index for loot markers (0 = Common ... 6 = Divine); the "minimum loot rarity" setting filters on it.</summary>
        public int rarity;
        public Transform target;
        public Damageable owner;
        public bool hasFixedPosition;
        public Vector3 fixedPosition;
        internal int index = -1;

        public Vector3 Position { get { return hasFixedPosition ? fixedPosition : (target != null ? target.position : Vector3.zero); } }

        public bool IsLive
        {
            get
            {
                if (hasFixedPosition) return true;
                if (target == null) return false;
                if (owner != null && owner.Health != null && owner.Health.IsDead) return false;
                return true;
            }
        }
    }

    /// <summary>
    /// The list of markers the map draws. Gameplay objects register themselves when they appear (EnemyController, LootSpawner; future systems the same way)
    /// and unregister when they go. Registering is the only coupling between gameplay and the map, and it never reads back.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class MapMarkerRegistry
    {
        private static List<MapMarker> items;

        private static List<MapMarker> Items { get { if (items == null) items = new List<MapMarker>(256); return items; } }

        public static int Count { get { return Items.Count; } }
        public static MapMarker At(int i) { return Items[i]; }
        /// <summary>The live list (read by the map renderer; do not modify).</summary>
        public static List<MapMarker> All { get { return Items; } }

        public static MapMarker Register(Transform target, MapMarkerKind kind, Color32 color, int rarity, Damageable owner)
        {
            if (target == null) return null;
            var m = new MapMarker { target = target, kind = kind, color = color, rarity = rarity, owner = owner };
            Add(m);
            return m;
        }

        /// <summary>A marker at a fixed world point (an objective, a portal...). Returns the handle to pass to <see cref="Unregister"/>.</summary>
        public static MapMarker RegisterPoint(Vector3 position, MapMarkerKind kind, Color32 color, int rarity = 0)
        {
            var m = new MapMarker { hasFixedPosition = true, fixedPosition = position, kind = kind, color = color, rarity = rarity };
            Add(m);
            return m;
        }

        private static void Add(MapMarker m)
        {
            m.index = Items.Count;
            Items.Add(m);
        }

        /// <summary>O(1) removal (swap with the last). Safe to call twice or with null.</summary>
        public static void Unregister(MapMarker m)
        {
            if (m == null || m.index < 0) return;
            List<MapMarker> list = Items;
            int i = m.index;
            if (i >= list.Count || list[i] != m) { m.index = -1; return; }
            int last = list.Count - 1;
            if (i != last) { list[i] = list[last]; list[i].index = i; }
            list.RemoveAt(last);
            m.index = -1;
        }

        public static void Clear()
        {
            List<MapMarker> list = Items;
            for (int i = 0; i < list.Count; i++) list[i].index = -1;
            list.Clear();
        }
    }
}
