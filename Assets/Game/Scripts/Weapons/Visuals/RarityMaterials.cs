using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Shared per-rarity materials for the two tinted weapon roles (IF_Wpn_Accent and IF_Wpn_Glow). Created once per rarity from the project's
    /// kit material and reused by every weapon (held, loot, previews, range), so batching stays intact and no per-frame allocation happens.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class RarityMaterials
    {
        public const string AccentRole = "IF_Wpn_Accent";
        public const string GlowRole = "IF_Wpn_Glow";

        private static Dictionary<string, Material> cache;

        /// <summary>The material to use instead of <paramref name="source"/> for this rarity, or the source itself when it is not a tinted role.</summary>
        public static Material For(Material source, Rarity rarity, Color tierColor, RarityVisualProfile profile)
        {
            if (source == null) return null;
            bool accent = source.name.StartsWith(AccentRole);
            bool glow = !accent && source.name.StartsWith(GlowRole);
            if (!accent && !glow) return source;

            if (cache == null) cache = new Dictionary<string, Material>();
            string key = (accent ? AccentRole : GlowRole) + "|" + (int)rarity;
            Material m;
            if (cache.TryGetValue(key, out m) && m != null) return m;

            m = new Material(source) { name = key };
            if (accent)
            {
                Color neutral = new Color(0.62f, 0.64f, 0.68f);
                Color c = Color.Lerp(neutral, tierColor, profile.accentTint);
                m.SetColor("_BaseColor", c);
                SetEmission(m, Color.black);
            }
            else
            {
                Color glowColor = Color.Lerp(tierColor, Color.white, profile.glowWhiten);
                m.SetColor("_BaseColor", glowColor);
                SetEmission(m, glowColor * Mathf.Min(profile.glowIntensity, 3.5f));
            }
            cache[key] = m;
            return m;
        }

        /// <summary>Forgets the cached materials (call after the rarity profiles or tier colours changed, e.g. from the dev showcase).</summary>
        public static void Clear()
        {
            if (cache == null) return;
            foreach (Material m in cache.Values) if (m != null) Object.Destroy(m);
            cache.Clear();
        }

        private static void SetEmission(Material m, Color emission)
        {
            bool on = emission.maxColorComponent > 0.001f;
            m.SetColor("_EmissionColor", emission);
            if (on) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
        }
    }
}
