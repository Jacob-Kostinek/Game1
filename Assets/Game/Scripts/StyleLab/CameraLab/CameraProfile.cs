#if UNITY_EDITOR || DEBUG
using System;
using UnityEngine;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// All tunable camera values (Task V1.4). Plain data: no gameplay state. "Zoom" is a distance multiplier
    /// (0.75 = closer, 1.5 = farther). Features have their own on/off switches so each can be disabled independently.
    /// </summary>
    [Serializable]
    public class CameraSettings
    {
        [Header("Geometry")]
        [Range(30f, 85f)] public float pitch = 57.3f;
        [Range(6f, 40f)] public float distance = 16.64f;
        [Range(20f, 90f)] public float fov = 60f;
        public bool orthographic = false;
        [Range(4f, 20f)] public float orthoSize = 9.5f;
        [Range(-180f, 180f)] public float yaw = 0f;

        [Header("Zoom (distance multiplier)")]
        [Range(0.75f, 1.5f)] public float zoom = 1f;
        public float zoomMin = 0.75f;
        public float zoomMax = 1.5f;
        [Tooltip("Smoothing speed of zoom changes, 1/seconds (higher = snappier).")]
        [Range(1f, 30f)] public float zoomSpeed = 10f;

        [Header("Movement features (each has its own switch)")]
        public bool dampingOn = false;
        [Tooltip("Follow damping time constant in seconds (0 = rigid follow like the current game camera).")]
        [Range(0f, 0.6f)] public float followDamping = 0.12f;
        public bool lookAheadOn = false;
        [Tooltip("Metres the camera shifts toward the aim point at full cursor distance.")]
        [Range(0f, 6f)] public float lookAhead = 2.5f;
        public bool dynamicZoomOn = false;
        [Tooltip("Extra distance fraction at the highest enemy-density band (banded + hysteresis + slow smoothing, never continuous).")]
        [Range(0f, 0.6f)] public float dynamicZoom = 0.25f;
        public bool shakeOn = false;
        [Range(0f, 1f)] public float shake = 0.6f;
        public bool yawOn = false;

        public CameraSettings Clone() { return (CameraSettings)MemberwiseClone(); }
    }

    /// <summary>
    /// Data asset describing a recommended camera (like VisualProfile for looks). Lab-only for now: later, dimensions/arenas
    /// may offer a recommended profile while the player's own camera preferences still win in ordinary play.
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Camera Profile", fileName = "CameraProfile")]
    public class CameraProfile : ScriptableObject
    {
        public string displayName = "Camera";
        [TextArea] public string note = "";
        public CameraSettings settings = new CameraSettings();
    }

    /// <summary>The seven approved lab presets (C0 is the current production camera and is never edited).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CameraPresets
    {
        public static readonly string[] Names =
            { "C0 Current", "C1 Tactical", "C2 Close action", "C3 Wide scouting", "C4 Steep", "C5 Low", "C6 Orthographic" };

        public static readonly string[] Notes =
        {
            "Production camera (offset 0,14,-9; FOV 60). Reference; do not edit.",
            "Flatter perspective, more uniform enemy size, better aim.",
            "Bigger characters, readable silhouettes, less awareness.",
            "Maximum awareness for crowds and ranged enemies.",
            "Most accurate aim, least depth cue.",
            "Most 3D look; worst aim parallax (control case).",
            "No perspective distortion; tests whether it looks too flat."
        };

        public static CameraSettings Make(int index)
        {
            CameraSettings s = new CameraSettings();
            switch (index)
            {
                case 1: s.pitch = 65f; s.distance = 20f; s.fov = 45f; break;
                case 2: s.pitch = 55f; s.distance = 13f; s.fov = 55f; break;
                case 3: s.pitch = 62f; s.distance = 24f; s.fov = 50f; break;
                case 4: s.pitch = 70f; s.distance = 18f; s.fov = 50f; break;
                case 5: s.pitch = 48f; s.distance = 15f; s.fov = 50f; break;
                case 6: s.pitch = 55f; s.distance = 16f; s.fov = 60f; s.orthographic = true; s.orthoSize = 9.5f; break;
                default: s.pitch = Mathf.Atan2(14f, 9f) * Mathf.Rad2Deg; s.distance = Mathf.Sqrt(14f * 14f + 9f * 9f); s.fov = 60f; break;
            }
            return s;
        }
    }
}
#endif
