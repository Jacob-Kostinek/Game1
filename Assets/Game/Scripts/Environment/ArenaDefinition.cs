using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// The rectangle a combat arena occupies (metres, centred on <see cref="center"/>). Nothing in gameplay hard-codes an arena size: the spawner,
    /// the minimap, the layout generator, the builder and the benchmarks all read the numbers from here (through <see cref="ArenaRuntime"/>).
    /// A future arena or dimension simply ships its own asset with other dimensions and its own layout.
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Arena Definition", fileName = "ArenaDefinition")]
    public sealed class ArenaDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Grasslands arena";

        [Header("Playable rectangle (the floor)")]
        [Tooltip("Half the width (X) of the playable floor in metres. The original arena was 25 (50 m wide); the revised Grasslands arena is 75 (150 m wide).")]
        [Min(10f)] public float halfWidth = 75f;
        [Tooltip("Half the depth (Z) of the playable floor in metres. The original arena was 25; the revised Grasslands arena is 75.")]
        [Min(10f)] public float halfDepth = 75f;
        [Tooltip("Centre of the floor on the XZ plane.")]
        public Vector2 center = Vector2.zero;

        [Header("Player")]
        [Tooltip("Where the player starts and respawns (XZ). The arena builder moves the player and the respawn point here.")]
        public Vector2 playerSpawn = new Vector2(0f, -40f);

        [Header("Enemy spawning")]
        [Tooltip("Enemies never spawn closer than this to the boundary (metres), so they never start inside a cliff or hedge.")]
        [Min(0f)] public float spawnEdgeMargin = 4f;

        [Header("Rendering")]
        [Tooltip("Small decorative pieces (grass, flowers, small rocks) farther than this from the camera target are switched off. 0 = never.")]
        [Min(0f)] public float decorCullDistance = 70f;

        [TextArea] public string notes;

        public ArenaBounds ToBounds() { return new ArenaBounds(center, halfWidth, halfDepth); }
    }

    /// <summary>An axis-aligned arena rectangle. Pure data and maths (tested).</summary>
    public readonly struct ArenaBounds
    {
        public readonly Vector2 center;
        public readonly float halfWidth;
        public readonly float halfDepth;

        public ArenaBounds(Vector2 center, float halfWidth, float halfDepth)
        {
            this.center = center;
            this.halfWidth = Mathf.Max(0.5f, halfWidth);
            this.halfDepth = Mathf.Max(0.5f, halfDepth);
        }

        /// <summary>The original 50 x 50 m arena (used when a scene has no arena definition).</summary>
        public static ArenaBounds Legacy { get { return new ArenaBounds(Vector2.zero, 25f, 25f); } }

        public float Width { get { return halfWidth * 2f; } }
        public float Depth { get { return halfDepth * 2f; } }
        public float Area { get { return Width * Depth; } }
        public float LargestSpan { get { return Mathf.Max(Width, Depth); } }

        /// <summary>True when the XZ position lies inside the rectangle shrunk by <paramref name="margin"/> on every side.</summary>
        public bool Contains(Vector3 p, float margin)
        {
            return Mathf.Abs(p.x - center.x) <= halfWidth - margin && Mathf.Abs(p.z - center.y) <= halfDepth - margin;
        }

        /// <summary>The nearest point inside the rectangle shrunk by <paramref name="margin"/> (Y is kept).</summary>
        public Vector3 Clamp(Vector3 p, float margin)
        {
            float hw = Mathf.Max(0f, halfWidth - margin), hd = Mathf.Max(0f, halfDepth - margin);
            return new Vector3(Mathf.Clamp(p.x, center.x - hw, center.x + hw), p.y, Mathf.Clamp(p.z, center.y - hd, center.y + hd));
        }

        /// <summary>A point inside the shrunk rectangle for two numbers in 0..1.</summary>
        public Vector3 Sample(float u, float v, float margin, float y)
        {
            float hw = Mathf.Max(0f, halfWidth - margin), hd = Mathf.Max(0f, halfDepth - margin);
            return new Vector3(center.x + (u * 2f - 1f) * hw, y, center.y + (v * 2f - 1f) * hd);
        }
    }

    /// <summary>
    /// The arena of the running scene. <see cref="EnvironmentRoot"/> publishes its <see cref="ArenaDefinition"/> here when the scene loads;
    /// with none, the original 50 x 50 m rectangle is reported so older scenes behave exactly as before.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ArenaRuntime
    {
        private static ArenaDefinition definition;
        private static ArenaBounds bounds;
        private static bool has;

        public static bool HasArena { get { return has; } }
        public static ArenaBounds Current { get { return has ? bounds : ArenaBounds.Legacy; } }
        public static ArenaDefinition Definition { get { return definition; } }

        public static void Set(ArenaDefinition arena)
        {
            definition = arena;
            has = arena != null;
            if (has) bounds = arena.ToBounds();
        }

        public static void Clear(ArenaDefinition arena)
        {
            if (definition != arena) return;
            definition = null;
            has = false;
        }

        /// <summary>Test helper: sets bounds without an asset.</summary>
        public static void SetBoundsForTest(ArenaBounds b, bool present)
        {
            definition = null;
            bounds = b;
            has = present;
        }
    }
}
