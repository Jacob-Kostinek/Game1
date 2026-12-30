using UnityEngine;

namespace InfinityForge.Enemies
{
    /// <summary>
    /// The pure rules behind enemy spawn placement (V6-V8 revision), kept free of physics and scene lookups so they can be tested:
    /// where candidate positions are drawn, how a position is ranked, and what counts as "visible to the gameplay camera".
    /// </summary>
    public static class SpawnPlanner
    {
        /// <summary>0 = off camera and a straight line to the player; 1 = off camera, line blocked; 2 = visible, line clear; 3 = visible, line blocked. Lower is better.</summary>
        public static int Score(bool visible, bool lineClear) { return (visible ? 2 : 0) + (lineClear ? 0 : 1); }

        /// <summary>True when a viewport point (from Camera.WorldToViewportPoint) is in front of the camera and inside the screen enlarged by <paramref name="margin"/>.</summary>
        public static bool InView(Vector3 viewport, float margin)
        {
            return viewport.z > 0f && viewport.x > -margin && viewport.x < 1f + margin && viewport.y > -margin && viewport.y < 1f + margin;
        }

        /// <summary>A point in a ring around <paramref name="centre"/> from two numbers in 0..1; area-uniform between the two radii.</summary>
        public static Vector2 RingPoint(Vector2 centre, float minRadius, float maxRadius, float u, float v)
        {
            float lo = Mathf.Max(0f, minRadius), hi = Mathf.Max(lo, maxRadius);
            float r = Mathf.Sqrt(Mathf.Lerp(lo * lo, hi * hi, Mathf.Clamp01(v)));
            float a = Mathf.Clamp01(u) * Mathf.PI * 2f;
            return new Vector2(centre.x + Mathf.Cos(a) * r, centre.y + Mathf.Sin(a) * r);
        }

        /// <summary>After this many frames without any valid position the physics checks are skipped once, so respawning can never stall.</summary>
        public const int RelaxAfterFailedFrames = 20;
    }
}
