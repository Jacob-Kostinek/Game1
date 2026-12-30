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
            // V6-V8: Grasslands vegetation / ground / landmarks, facility, robots, targets
            { "IF_Env_Bark", new Color(0.42f, 0.30f, 0.20f) },
            { "IF_Env_BarkDark", new Color(0.28f, 0.20f, 0.14f) },
            { "IF_Env_Birch", new Color(0.86f, 0.85f, 0.79f) },
            { "IF_Env_LeafA", new Color(0.27f, 0.55f, 0.22f) },
            { "IF_Env_LeafB", new Color(0.40f, 0.67f, 0.27f) },
            { "IF_Env_LeafDark", new Color(0.19f, 0.42f, 0.19f) },
            { "IF_Env_LeafWarm", new Color(0.78f, 0.60f, 0.20f) },
            { "IF_Env_Pine", new Color(0.13f, 0.37f, 0.24f) },
            { "IF_Env_Grass", new Color(0.42f, 0.70f, 0.28f) },
            { "IF_Env_GrassDark", new Color(0.28f, 0.54f, 0.21f) },
            { "IF_Env_GrassDry", new Color(0.72f, 0.66f, 0.34f) },
            { "IF_Env_Dirt", new Color(0.52f, 0.40f, 0.27f) },
            { "IF_Env_DirtDark", new Color(0.40f, 0.30f, 0.20f) },
            { "IF_Env_FlowerWhite", new Color(0.96f, 0.95f, 0.90f) },
            { "IF_Env_FlowerYellow", new Color(0.98f, 0.82f, 0.20f) },
            { "IF_Env_FlowerPink", new Color(0.93f, 0.46f, 0.62f) },
            { "IF_Env_FlowerBlue", new Color(0.45f, 0.56f, 0.95f) },
            { "IF_Env_Rune", new Color(0.35f, 0.90f, 0.78f) },
            { "IF_Fac_Floor", new Color(0.20f, 0.22f, 0.26f) },
            { "IF_Fac_FloorDark", new Color(0.12f, 0.13f, 0.16f) },
            { "IF_Fac_Wall", new Color(0.28f, 0.31f, 0.36f) },
            { "IF_Fac_Steel", new Color(0.45f, 0.48f, 0.53f) },
            { "IF_Fac_Dark", new Color(0.10f, 0.11f, 0.13f) },
            { "IF_Fac_Hazard", new Color(0.95f, 0.72f, 0.10f) },
            { "IF_Fac_HazardDark", new Color(0.08f, 0.08f, 0.09f) },
            { "IF_Fac_Pipe", new Color(0.72f, 0.42f, 0.20f) },
            { "IF_Fac_Light", new Color(1.00f, 0.92f, 0.75f) },
            { "IF_Fac_Cyan", new Color(0.30f, 0.85f, 1.00f) },
            { "IF_Fac_Amber", new Color(1.00f, 0.62f, 0.15f) },
            { "IF_Fac_Screen", new Color(0.25f, 0.95f, 0.70f) },
            { "IF_Rbt_Body", new Color(0.74f, 0.77f, 0.82f) },
            { "IF_Rbt_Dark", new Color(0.17f, 0.19f, 0.23f) },
            { "IF_Rbt_Accent", new Color(0.95f, 0.55f, 0.15f) },
            { "IF_Rbt_Light", new Color(0.35f, 0.90f, 1.00f) },
            { "IF_Rbt_Status", new Color(0.30f, 0.95f, 0.45f) },
            { "IF_Tgt_Paper", new Color(0.94f, 0.91f, 0.80f) },
            { "IF_Tgt_Ink", new Color(0.62f, 0.15f, 0.13f) },
            { "IF_Tgt_Wood", new Color(0.58f, 0.40f, 0.23f) },
            { "IF_Tgt_WoodDark", new Color(0.38f, 0.25f, 0.15f) },
            { "IF_Tgt_Steel", new Color(0.58f, 0.67f, 0.80f) },
            { "IF_Tgt_SteelDark", new Color(0.28f, 0.33f, 0.42f) },
            { "IF_Tgt_Paint", new Color(0.88f, 0.25f, 0.20f) },
        };

        // Emissive roles (HDR colour). Everything else has no emission.
        private static readonly Dictionary<string, Color> Emission = new Dictionary<string, Color>
        {
            { "IF_Chr_Visor",      new Color(0.4f, 1.2f, 1.6f) },
            { "IF_Chr_SwarmerEye", new Color(2.0f, 0.9f, 0.1f) },
            { "IF_Chr_SwarmerGlow", new Color(0.9f, 1.6f, 0.3f) },
            { "IF_Wpn_Glow",       new Color(0.8f, 1.4f, 1.8f) },
            // V6-V8 (kept low so bloom stays controlled; Visual Profile emissionScale scales them further)
            { "IF_Env_Rune",       new Color(0.45f, 1.25f, 1.10f) },
            { "IF_Fac_Cyan",       new Color(0.30f, 1.10f, 1.50f) },
            { "IF_Fac_Amber",      new Color(1.50f, 0.80f, 0.20f) },
            { "IF_Fac_Screen",     new Color(0.30f, 1.30f, 0.90f) },
            { "IF_Fac_Light",      new Color(1.60f, 1.45f, 1.10f) },
            { "IF_Rbt_Light",      new Color(0.40f, 1.20f, 1.60f) },
            { "IF_Rbt_Status",     new Color(0.30f, 1.40f, 0.50f) },
        };

        static EnvMaterialLibrary() { DimensionMaterials.AddTo(Defaults, Emission); DimensionCharacterMaterials.AddTo(Defaults, Emission); ItemMaterials.AddTo(Defaults, Emission); }     // Phase 11: palettes of the seven dimension kits (generated)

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
