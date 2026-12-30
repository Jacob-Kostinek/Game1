#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>Colours of the dimension enemy materials (roles IF_Chr_&lt;Key&gt;Hide/Dark/Bone/Eye/Moss/Glow used by SourceAssets/Blender/lib/kit_chr_dims.py).
    /// Hide is the body colour; chosen so enemies read against that dimension's ground (see DimensionMaterials).</summary>
    public static class DimensionCharacterMaterials
    {
        // key, hide, dark, bone, eye, moss, glow  (sRGB 0..1)
        private static readonly object[][] Table =
        {
            new object[] { "Wasteland", new Color(0.55f, 0.36f, 0.22f), new Color(0.24f, 0.17f, 0.12f), new Color(0.62f, 0.58f, 0.50f), new Color(1.00f, 0.62f, 0.12f), new Color(0.42f, 0.44f, 0.20f), new Color(1.00f, 0.72f, 0.20f) },
            new object[] { "Sands", new Color(0.40f, 0.26f, 0.45f), new Color(0.20f, 0.13f, 0.24f), new Color(0.93f, 0.85f, 0.62f), new Color(0.35f, 0.95f, 0.85f), new Color(0.50f, 0.60f, 0.25f), new Color(0.95f, 0.75f, 0.30f) },
            new object[] { "Frozen", new Color(0.35f, 0.50f, 0.68f), new Color(0.15f, 0.24f, 0.38f), new Color(0.90f, 0.95f, 1.00f), new Color(1.00f, 0.55f, 0.35f), new Color(0.55f, 0.75f, 0.85f), new Color(0.55f, 0.90f, 1.00f) },
            new object[] { "Inferno", new Color(0.22f, 0.12f, 0.12f), new Color(0.10f, 0.05f, 0.05f), new Color(0.60f, 0.20f, 0.10f), new Color(1.00f, 0.85f, 0.20f), new Color(0.50f, 0.15f, 0.08f), new Color(1.00f, 0.42f, 0.10f) },
            new object[] { "Cyber", new Color(0.18f, 0.22f, 0.34f), new Color(0.08f, 0.10f, 0.18f), new Color(0.70f, 0.75f, 0.85f), new Color(1.00f, 0.25f, 0.55f), new Color(0.20f, 0.45f, 0.55f), new Color(0.20f, 0.95f, 1.00f) },
            new object[] { "Void", new Color(0.20f, 0.10f, 0.30f), new Color(0.07f, 0.03f, 0.12f), new Color(0.55f, 0.45f, 0.70f), new Color(0.95f, 0.30f, 1.00f), new Color(0.30f, 0.18f, 0.45f), new Color(0.70f, 0.40f, 1.00f) },
            new object[] { "Celestial", new Color(0.92f, 0.88f, 0.78f), new Color(0.55f, 0.50f, 0.40f), new Color(1.00f, 0.95f, 0.75f), new Color(0.40f, 0.80f, 1.00f), new Color(0.75f, 0.80f, 0.60f), new Color(1.00f, 0.88f, 0.40f) },
        };
        private static readonly string[] Slots = { "Hide", "Dark", "Bone", "Eye", "Moss", "Glow" };

        public static void AddTo(Dictionary<string, Color> colours, Dictionary<string, Color> emission)
        {
            foreach (object[] row in Table)
                for (int i = 0; i < Slots.Length; i++)
                {
                    Color c = (Color)row[i + 1]; string name = "IF_Chr_" + (string)row[0] + Slots[i];
                    colours[name] = c;
                    if (Slots[i] == "Eye" || Slots[i] == "Glow") emission[name] = new Color(c.r * 1.3f, c.g * 1.3f, c.b * 1.3f);
                }
        }
    }
}
#endif
