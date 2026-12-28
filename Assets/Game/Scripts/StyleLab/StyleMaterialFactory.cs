using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Creates materials for the Style Lab with the custom InfinityForge/Stylized shader, falling back to
    /// URP/Lit when the custom shader is missing or unsupported (so a shader problem can never leave
    /// magenta objects or break the playable game).
    /// </summary>
    public static class StyleMaterialFactory
    {
        public const string StylizedShaderName = "InfinityForge/Stylized";
        public const string OutlineShaderName = "InfinityForge/Outline";
        public const string FallbackShaderName = "Universal Render Pipeline/Lit";

        public static Material CreateLit(string name, Color baseColor, Color emission, float rim, bool smooth = false)
        {
            Shader shader = Shader.Find(StylizedShaderName);
            if (shader != null && shader.isSupported)
            {
                Material m = new Material(shader) { name = name };
                m.SetColor("_BaseColor", baseColor);
                m.SetColor("_SpecColor", new Color(1f, 1f, 1f, rim));
                SetEmission(m, emission);
                if (smooth) m.EnableKeyword("_IF_SMOOTH");
                return m;
            }
            return CreateFallback(name, baseColor, emission);
        }

        public static Material CreateOutline(string name, Color color, float width, bool special = false)
        {
            Shader shader = Shader.Find(OutlineShaderName);
            if (shader == null || !shader.isSupported) return null; // outline is optional
            Material m = new Material(shader) { name = name };
            m.SetColor("_OutlineColor", color);
            m.SetFloat("_OutlineWidth", width);
            m.SetFloat("_Special", special ? 1f : 0f);
            return m;
        }

        private static Material CreateFallback(string name, Color baseColor, Color emission)
        {
            Shader shader = Shader.Find(FallbackShaderName);
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader) { name = name + " (fallback)" };
            m.SetColor("_BaseColor", baseColor);
            SetEmission(m, emission);
            return m;
        }

        private static void SetEmission(Material m, Color emission)
        {
            bool on = emission.maxColorComponent > 0.001f;
            m.SetColor("_EmissionColor", emission);
            if (on) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
        }
    }
}
