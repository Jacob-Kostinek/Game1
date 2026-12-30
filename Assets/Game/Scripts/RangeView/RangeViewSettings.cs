using System;
using UnityEngine;

namespace InfinityForge.RangeView
{
    /// <summary>
    /// Settings of the cosmetic Range View (Task 6.8). Lives on the Shooting Range page component, so there is
    /// nothing extra to create in the Editor. Every value is clamped to a safe range when read.
    /// Nothing here changes the economy: these numbers only change how the picture looks and how much it costs to draw.
    /// </summary>
    [Serializable]
    public sealed class RangeViewSettings
    {
        [Tooltip("How many lanes are drawn at once (1 to 24). Facilities with more lanes get Previous / Next page buttons.")]
        [SerializeField] private int visibleLanes = 10;

        [Tooltip("Most tracer shots drawn per second per lane. Faster weapons are drawn at this rate (cosmetic only).")]
        [SerializeField] private float maxVisualShotsPerSecond = 8f;

        [Tooltip("A target is never drawn destroyed faster than this many seconds (stops strobing with extremely strong weapons).")]
        [SerializeField] private float minKillSeconds = 0.4f;

        [Tooltip("A destroyed target is never drawn respawning faster than this many seconds.")]
        [SerializeField] private float minRespawnSeconds = 0.25f;

        [Tooltip("Size of the picture the camera draws. Only used while the Range View tab is open.")]
        [SerializeField] private Vector2Int textureSize = new Vector2Int(1280, 720);

        [Tooltip("Where the miniature range is built in the world. It must be far away from the arena so the game camera never sees it.")]
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, -5000f, 0f);

        [Tooltip("Distance between lane centres.")]
        [SerializeField] private float laneSpacing = 3f;

        [Tooltip("Length of each lane.")]
        [SerializeField] private float laneLength = 16f;

        [Tooltip("Smallest and largest camera zoom (1 = the whole visible range fits the picture).")]
        [SerializeField] private Vector2 zoomRange = new Vector2(0.6f, 2.5f);

        [Tooltip("Optional: a simple Unlit material. If empty, the URP Unlit shader is looked up by name (fine in the Editor). Assign one before making a build.")]
        [SerializeField] private Material baseMaterial;

        [Tooltip("V6-V8: the facility, robot and target prefabs. Empty = the plain primitive look. Assigned by Tools > Infinity Forge > Environment > Create and assign Range facility kit.")]
        [SerializeField] private RangeFacilityKit facilityKit;

        /// <summary>A copy that shows <paramref name="lanes"/> lanes per page (used by the benchmark to measure a full facility on one screen).</summary>
        public RangeViewSettings CloneWithPageSize(int lanes)
        {
            var copy = (RangeViewSettings)MemberwiseClone();
            copy.visibleLanes = RangeViewPaging.ClampPageSize(lanes);
            return copy;
        }

        public RangeFacilityKit FacilityKit => facilityKit != null && facilityKit.IsUsable ? facilityKit : null;

        public int PageSize => RangeViewPaging.ClampPageSize(visibleLanes <= 0 ? 10 : visibleLanes);
        public double MaxShotsPerSecond => Finite(maxVisualShotsPerSecond, 8d, 1d, 30d);
        public double MinKillSeconds => Finite(minKillSeconds, 0.4d, 0.05d, 10d);
        public double MinRespawnSeconds => Finite(minRespawnSeconds, 0.25d, 0.05d, 10d);
        public int TextureWidth => Mathf.Clamp(textureSize.x <= 0 ? 1280 : textureSize.x, 256, 2048);
        public int TextureHeight => Mathf.Clamp(textureSize.y <= 0 ? 720 : textureSize.y, 144, 1152);
        public Vector3 WorldOffset => worldOffset;
        public float LaneSpacing => (float)Finite(laneSpacing, 3d, 1.5d, 8d);
        public float LaneLength => (float)Finite(laneLength, 16d, 6d, 60d);
        public float MinZoom => (float)Finite(Mathf.Min(zoomRange.x, zoomRange.y), 0.6d, 0.2d, 1d);
        public float MaxZoom => (float)Finite(Mathf.Max(zoomRange.x, zoomRange.y), 2.5d, 1d, 6d);
        public Material BaseMaterial => baseMaterial;

        private static double Finite(double value, double fallback, double min, double max)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0d) return fallback; // 0 = a field Unity never initialised
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
