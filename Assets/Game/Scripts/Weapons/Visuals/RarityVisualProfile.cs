using System;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// How one rarity looks on a weapon model (V4/V5). The weapon models are shared by all rarities: a rarity only changes the two tinted
    /// material roles (accent + glow), how many optional decoration parts are shown, and how fast the optional halo spins. Purely visual:
    /// it never touches stats, drop probabilities or item levels. The colour itself comes from the Weapon Catalog's rarity tier, so the UI
    /// and the 3D model always agree.
    /// </summary>
    [Serializable]
    public class RarityVisualProfile
    {
        public Rarity rarity;
        [Tooltip("How strongly the accent material takes the rarity colour (0 = neutral grey metal, 1 = the full tier colour).")]
        [Range(0f, 1f)] public float accentTint = 0.5f;
        [Tooltip("HDR emission multiplier of the glow material. Keep <= 3 so combat stays readable and bloom stays controlled.")]
        [Range(0f, 4f)] public float glowIntensity = 1f;
        [Tooltip("How much the glow colour is lightened toward white (0 = tier colour, 1 = white).")]
        [Range(0f, 1f)] public float glowWhiten = 0.35f;
        [Tooltip("0 = no decoration, 1 = side fins, 2 = + top crest, 3 = + muzzle halo rings.")]
        [Range(0, 3)] public int decorLevel;
        [Tooltip("Degrees per second the halo rings spin (only used when the halo is visible). 0 = still.")]
        [Min(0f)] public float haloSpin;

        public static RarityVisualProfile Default(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon:  return P(r, 0.45f, 0.9f, 0.40f, 0, 0f);
                case Rarity.Rare:      return P(r, 0.65f, 1.3f, 0.35f, 0, 0f);
                case Rarity.Epic:      return P(r, 0.80f, 1.7f, 0.30f, 1, 0f);
                case Rarity.Legendary: return P(r, 0.90f, 2.1f, 0.25f, 2, 0f);
                case Rarity.Mythic:    return P(r, 1.00f, 2.5f, 0.20f, 3, 40f);
                case Rarity.Divine:    return P(r, 1.00f, 3.0f, 0.45f, 3, 90f);
                default:               return P(Rarity.Common, 0.20f, 0.6f, 0.50f, 0, 0f);
            }
        }

        private static RarityVisualProfile P(Rarity r, float tint, float glow, float whiten, int decor, float spin)
        {
            return new RarityVisualProfile { rarity = r, accentTint = tint, glowIntensity = glow, glowWhiten = whiten, decorLevel = decor, haloSpin = spin };
        }
    }
}
