using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>Which of the three candidate art styles a profile represents (Task V1.1).</summary>
    public enum VisualStyleId
    {
        FacetedClean = 1,
        IndustrialMoody = 2,
        ToonBold = 3,
        FacetedNatural = 4,
        // Dimension / facility profiles (V1.3 palette boards) use Custom
        Custom = 10
    }

    /// <summary>
    /// Data for one "visual profile": palette, lighting, fog, post-processing and the global
    /// shader switches (faceting, toon bands, rim, emission, outline). Each dimension will
    /// eventually get its own profile while sharing one art style (director decision).
    /// Pure data; applied at runtime by <see cref="ProfileApplier"/>. Never touches gameplay or saves.
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Visual Profile", fileName = "VisualProfile")]
    public class VisualProfile : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Profile";
        public VisualStyleId style = VisualStyleId.FacetedClean;

        [Header("Palette (reference colors for lab objects)")]
        public Color ground = new Color(0.35f, 0.5f, 0.3f);
        public Color primary = new Color(0.8f, 0.8f, 0.85f);
        public Color secondary = new Color(0.4f, 0.5f, 0.65f);
        public Color accent = new Color(0.23f, 0.51f, 0.96f);
        public Color emissive = new Color(0.2f, 0.7f, 1f);

        [Header("Lighting")]
        public Color keyLightColor = Color.white;
        public float keyLightIntensity = 1.1f;
        public Vector3 keyLightEuler = new Vector3(50f, -30f, 0f);
        public Color ambientColor = new Color(0.45f, 0.5f, 0.6f);

        [Header("Atmosphere")]
        public Color backgroundColor = new Color(0.55f, 0.75f, 0.95f);
        public bool fog = true;
        public Color fogColor = new Color(0.65f, 0.78f, 0.9f);
        [Range(0f, 0.05f)] public float fogDensity = 0.008f;

        [Header("Shader switches (global, read by InfinityForge/Stylized)")]
        public bool faceting = true;
        [Tooltip("0 = smooth lighting; 2 or more = that many hard light bands.")]
        [Range(0, 6)] public int toonBands = 0;
        [Range(0f, 2f)] public float rimStrength = 0.4f;
        [Range(0f, 4f)] public float emissionScale = 1f;
        [Tooltip("Strength of point/spot lights in InfinityForge/Stylized. 0 = main light + ambient only (cheapest).")]
        [Range(0f, 2f)] public float additionalLightStrength = 1f;

        [Header("Outline (InfinityForge/Outline)")]
        [Range(0f, 3f)] public float outlineWidth = 1f;
        [Tooltip("Ordinary characters/enemies/objects. Faceted Natural keeps this at 0.")]
        [Range(0f, 1f)] public float outlineStrength = 0f;
        [Tooltip("Reserved roles only: selected object, interactable, important loot.")]
        [Range(0f, 1f)] public float specialOutlineStrength = 1f;
        [Tooltip("Characters/weapons (materials with _IF_SMOOTH) keep natural smooth shading while the environment stays faceted.")]
        public bool smoothCharacters = false;
        [Tooltip("Multiplier for environmental particles and ambient effects (snow, embers, dust...).")]
        [Range(0f, 1f)] public float environmentEffectIntensity = 1f;

        [Header("Post-processing (runtime volume)")]
        [Range(0f, 3f)] public float bloomIntensity = 0.3f;
        [Range(0f, 0.6f)] public float vignetteIntensity = 0.15f;
    }
}
