using System;
using InfinityForge.Visual;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>Soft ambient particles of an environment (pollen, dust, sparks, snow...). One shared, pooled particle system follows the player.</summary>
    [Serializable]
    public sealed class AmbientStyle
    {
        public bool enabled = true;
        public Color color = new Color(1f, 0.96f, 0.7f, 0.8f);
        public Color secondaryColor = new Color(1f, 1f, 1f, 0.6f);
        [Tooltip("Particles per second at full environment-effects setting and full particle density.")]
        [Range(0f, 40f)] public float ratePerSecond = 8f;
        [Range(0.02f, 0.4f)] public float size = 0.08f;
        [Range(2f, 20f)] public float lifetime = 9f;
        [Tooltip("Half-extents of the box around the player in which particles are born (metres).")]
        public Vector3 area = new Vector3(18f, 3f, 18f);
        [Tooltip("Base drift velocity (metres per second). Positive Y rises (embers, bubbles), negative Y falls (snow, ash).")]
        public Vector3 drift = new Vector3(0.25f, 0.04f, 0.1f);
        [Range(0f, 1.5f)] public float turbulence = 0.35f;
        [Range(16, 400)] public int maxParticles = 140;
    }

    /// <summary>How enemies of a dimension appear (V6-V8 revision). Only GroundEmerge is built now; the other kinds are reserved names so a future dimension
    /// just picks one and supplies colours (until its own effect exists they play the same rise with their colours).</summary>
    public enum SpawnStyleKind
    {
        GroundEmerge = 0,      // Grasslands: rises out of the ground in a puff of dust, grass blades and leaves
        DustDebris = 1,        // Wasteland
        SandEmerge = 2,        // Forgotten Sands
        IceFormation = 3,      // Frozen Realm
        FireLava = 4,          // Inferno
        DigitalTeleport = 5,   // Cyberworld
        DimensionalRift = 6,   // Void
        LightManifest = 7      // Celestial Realm
    }

    /// <summary>Weight class of a spawning enemy: elites and bosses get a bigger presentation (no gameplay behind it yet).</summary>
    public enum SpawnTier { Normal = 0, Elite = 1, Boss = 2 }

    /// <summary>Look of the enemy spawn presentation of one environment. Timing is NOT here: the spawner config owns the activation delay.</summary>
    [Serializable]
    public sealed class SpawnStyle
    {
        public SpawnStyleKind kind = SpawnStyleKind.GroundEmerge;
        [Tooltip("How far below the ground the enemy starts (metres).")]
        [Range(0.5f, 3f)] public float riseDepth = 1.7f;
        public Color dustColor = new Color(0.62f, 0.5f, 0.34f, 0.75f);
        public Color accentColor = new Color(0.4f, 0.72f, 0.3f, 0.95f);
        [Tooltip("Dust puffs per spawn at full particle density (the Environment effects and Particle density settings scale this; Reduced motion turns it off).")]
        [Range(0, 24)] public int dustCount = 9;
        [Tooltip("Grass blades / leaves thrown up per spawn.")]
        [Range(0, 24)] public int accentCount = 7;
        [Range(0.1f, 1.2f)] public float particleSize = 0.42f;
    }

    /// <summary>
    /// The reusable description of one environment / dimension (V6-V8): its visual profile, ambient particles, wind and ambience sound.
    /// Grasslands and the Shooting Range facility have one each; Wasteland, Forgotten Sands, Frozen Realm, Inferno, Cyberworld, Void and
    /// Celestial Realm will add their own asset and reuse everything else (prefab kits, runtime services, audio). Pure data.
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Environment Definition", fileName = "EnvironmentDefinition")]
    public sealed class EnvironmentDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Environment";
        [Tooltip("Matches the dimension id (grasslands, wasteland, forgotten_sands, frozen_realm, inferno, cyberworld, void, celestial_realm, facility).")]
        public string dimensionId = "grasslands";

        [Header("Look")]
        [Tooltip("Applied by SceneVisuals. Each dimension keeps its own profile (Faceted Natural for Grasslands, Industrial Moody for the facility).")]
        public VisualProfile visualProfile;

        [Header("Atmosphere")]
        public AmbientStyle ambient = new AmbientStyle();
        [Tooltip("Trees and tall vegetation sway in the wind.")]
        public bool windSway = true;

        [Header("Enemy spawn presentation")]
        public SpawnStyle spawn = new SpawnStyle();

        [Header("Audio")]
        [Tooltip("Id of the looping ambience (see AmbienceIds): 'grasslands', 'facility' or empty for none.")]
        public string ambienceId = "grasslands";

        [TextArea] public string notes;
    }
}
