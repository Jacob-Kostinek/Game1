#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using InfinityForge.Visual;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>Shared flat-colour kit materials (IF_Env_*). Created only when missing and NEVER overwritten, so hand-tuned colours survive.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnvMaterialLibrary
    {
        private static readonly Dictionary<string, Color> Defaults = new Dictionary<string, Color>
        {
            { "IF_Env_Stone",     new Color(0.58f, 0.58f, 0.55f) },
            { "IF_Env_StoneDark", new Color(0.42f, 0.43f, 0.42f) },
            { "IF_Env_Wood",      new Color(0.55f, 0.38f, 0.22f) },
            { "IF_Env_WoodDark",  new Color(0.38f, 0.25f, 0.15f) },
            { "IF_Env_Rock",      new Color(0.50f, 0.49f, 0.47f) },
            { "IF_Env_Moss",      new Color(0.30f, 0.50f, 0.22f) },
            { "IF_Env_Metal",     new Color(0.38f, 0.40f, 0.43f) },
            // characters (V2.3)
            { "IF_Chr_Suit",         new Color(0.20f, 0.24f, 0.30f) },
            { "IF_Chr_Armor",        new Color(0.23f, 0.51f, 0.96f) },   // same blue as the previous player placeholder
            { "IF_Chr_Trim",         new Color(0.86f, 0.58f, 0.22f) },
            { "IF_Chr_Visor",        new Color(0.30f, 0.85f, 1.00f) },
            { "IF_Chr_Metal",        new Color(0.45f, 0.47f, 0.52f) },
            { "IF_Chr_SwarmerHide",  new Color(0.60f, 0.24f, 0.17f) },   // warm red-brown: hostile, readable on green ground
            { "IF_Chr_SwarmerDark",  new Color(0.30f, 0.13f, 0.10f) },
            { "IF_Chr_SwarmerBone",  new Color(0.85f, 0.78f, 0.60f) },
            { "IF_Chr_SwarmerEye",   new Color(1.00f, 0.55f, 0.10f) },
            { "IF_Chr_SwarmerMoss",  new Color(0.32f, 0.46f, 0.24f) },
            { "IF_Chr_SwarmerGlow",  new Color(0.70f, 1.00f, 0.35f) },
            // weapons (V4/V5). Accent and Glow are replaced per rarity at runtime (RarityMaterials); these are the Common-ish defaults.
            { "IF_Wpn_Body",         new Color(0.40f, 0.43f, 0.48f) },
            { "IF_Wpn_Dark",         new Color(0.16f, 0.17f, 0.20f) },
            { "IF_Wpn_Grip",         new Color(0.45f, 0.30f, 0.18f) },
            { "IF_Wpn_Accent",       new Color(0.62f, 0.64f, 0.68f) },
            { "IF_Wpn_Glow",         new Color(0.60f, 0.90f, 1.00f) },
        };

        // Emissive roles (HDR colour). Everything else has no emission.
        private static readonly Dictionary<string, Color> Emission = new Dictionary<string, Color>
        {
            { "IF_Chr_Visor",      new Color(0.4f, 1.2f, 1.6f) },
            { "IF_Chr_SwarmerEye", new Color(2.0f, 0.9f, 0.1f) },
            { "IF_Chr_SwarmerGlow", new Color(0.9f, 1.6f, 0.3f) },
            { "IF_Wpn_Glow",       new Color(0.8f, 1.4f, 1.8f) },
        };

        public static string PathFor(string name) { return PipelinePaths.MaterialFolder + "/" + name + ".mat"; }

        public static Material Get(string name, out bool created)
        {
            created = false;
            Material m = AssetDatabase.LoadAssetAtPath<Material>(PathFor(name));
            if (m != null) return m;
            Color c;
            if (!Defaults.TryGetValue(name, out c)) c = new Color(0.6f, 0.6f, 0.6f);
            Directory.CreateDirectory(PipelinePaths.Abs(PipelinePaths.MaterialFolder));
            Color emission;
            if (!Emission.TryGetValue(name, out emission)) emission = Color.black;
            Material fresh = StyleMaterialFactory.CreateLit(name, c, emission, 0.2f, false);
            AssetDatabase.CreateAsset(fresh, PathFor(name));
            created = true;
            return AssetDatabase.LoadAssetAtPath<Material>(PathFor(name));
        }

        public static int EnsureAll(IEnumerable<string> names)
        {
            int n = 0;
            foreach (string name in names) { bool created; Get(name, out created); if (created) n++; }
            if (n > 0) AssetDatabase.SaveAssets();
            return n;
        }
    }
}
#endif
