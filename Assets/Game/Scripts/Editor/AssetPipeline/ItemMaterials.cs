#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>
    /// Neutral colours of the Phase 11 item models (roles IF_Item_* used by SourceAssets/Blender/lib/kit_items.py). Pets and material forms are
    /// white-ish on purpose: the game tints them per pet or per material at runtime with a property block (see ItemModels).
    /// </summary>
    public static class ItemMaterials
    {
        public static void AddTo(Dictionary<string, Color> colours, Dictionary<string, Color> emission)
        {
            colours["IF_Item_Metal"] = new Color(0.78f, 0.78f, 0.80f);     // main body / tint role
            colours["IF_Item_Dark"] = new Color(0.20f, 0.22f, 0.26f);
            colours["IF_Item_Gem"] = new Color(0.55f, 0.85f, 1.00f);
            colours["IF_Item_Glow"] = new Color(1.00f, 0.90f, 0.45f);
            colours["IF_Item_Stone"] = new Color(0.46f, 0.45f, 0.43f);
            colours["IF_Item_Gold"] = new Color(0.95f, 0.78f, 0.25f);
            colours["IF_Item_Accent"] = new Color(0.90f, 0.55f, 0.25f);
            emission["IF_Item_Glow"] = new Color(1.3f, 1.15f, 0.55f);
            emission["IF_Item_Gem"] = new Color(0.30f, 0.55f, 0.70f);
        }
    }
}
#endif
