using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// The list of all weapon types in the game plus the generation settings. Used to look up a weapon's
    /// definition and rarity color from the ids stored in a WeaponInstance (and later from saves).
    /// Create via Assets > Create > Infinity Forge > Weapon Catalog.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponCatalog", menuName = "Infinity Forge/Weapon Catalog")]
    public class WeaponCatalog : ScriptableObject
    {
        public WeaponGenerationConfig generationConfig;
        public List<WeaponDefinition> definitions = new List<WeaponDefinition>();

        public bool TryGetDefinition(string id, out WeaponDefinition definition)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] != null && definitions[i].id == id)
                {
                    definition = definitions[i];
                    return true;
                }
            }
            definition = null;
            return false;
        }

        /// <summary>Returns the tier for a rarity, or null if the config is missing or has no such tier.</summary>
        public RarityTier FindTier(Rarity rarity)
        {
            if (generationConfig == null) return null;
            for (int i = 0; i < generationConfig.tiers.Count; i++)
                if (generationConfig.tiers[i].rarity == rarity) return generationConfig.tiers[i];
            return null;
        }
    }
}
