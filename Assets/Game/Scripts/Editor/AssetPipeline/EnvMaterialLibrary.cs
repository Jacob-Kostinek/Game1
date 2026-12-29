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
            Material fresh = StyleMaterialFactory.CreateLit(name, c, Color.black, 0.2f, false);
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
