using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>How one weapon type is shown in the hands, in the loot, in the inventory and on the range (V4/V5). Everything is data: a new
    /// weapon type needs only a prefab from the weapon kit and one entry here.</summary>
    [Serializable]
    public class WeaponVisualEntry
    {
        [Tooltip("The weapon definition id (e.g. weapon_pistol). Entries are matched by id first, then by category.")]
        public string weaponId = "weapon_pistol";
        public WeaponCategory category = WeaponCategory.Pistol;
        [Tooltip("Prefab built by the weapon kit (Assets/Game/Prefabs/Weapons/Wpn_*.prefab). Its origin is the right-hand grip.")]
        public GameObject prefab;

        [Header("Held pose")]
        [Tooltip("Offset of the weapon's grip from the player's weapon mount (character-local metres). Tune per weapon so the muzzle sits about 1 m in front of the player.")]
        public Vector3 positionOffset;
        [Tooltip("Extra rotation (Euler degrees) about the grip.")]
        public Vector3 rotationOffset;
        [Tooltip("Two-handed: the left glove is moved to the weapon's ATT_GripL. One-handed: the left arm stays relaxed.")]
        public bool twoHanded = true;

        [Header("Recoil (visual only)")]
        [Tooltip("Metres the weapon kicks back per shot at full recoil.")] public float recoilKick = 0.05f;
        [Tooltip("Degrees the muzzle rises at full recoil.")] public float recoilPitch = 4f;
        [Tooltip("Recoil added per shot (1 = full). Fast weapons use small values so they do not saturate immediately.")] [Range(0.02f, 1f)] public float recoilPerShot = 0.5f;
        [Tooltip("How fast the recoil returns to rest, per second.")] [Min(0.5f)] public float recoilRecovery = 14f;

        [Header("Presentation")]
        [Tooltip("Multiplier for the muzzle flash size of this weapon's model (on top of the V2.6 presentation settings).")] public float flashScale = 1f;
        [Tooltip("Scale of this weapon as a ground pickup.")] public float lootScale = 1.6f;
        [Tooltip("Preview camera framing: distance multiplier (1 = default).")] public float previewZoom = 1f;
    }

    /// <summary>All weapon visuals + the rarity visual profiles. Create with Tools > Infinity Forge > Characters & Weapons > Create / repair weapon visual data.</summary>
    [CreateAssetMenu(fileName = "WeaponVisualCatalog", menuName = "Infinity Forge/Weapon Visual Catalog")]
    public class WeaponVisualCatalog : ScriptableObject
    {
        public List<WeaponVisualEntry> entries = new List<WeaponVisualEntry>();
        [Tooltip("One profile per rarity. Missing rarities fall back to the built-in defaults.")]
        public List<RarityVisualProfile> rarityProfiles = new List<RarityVisualProfile>();

        public bool TryGetEntry(string weaponId, WeaponCategory category, out WeaponVisualEntry entry)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null && entries[i].prefab != null && !string.IsNullOrEmpty(weaponId) && entries[i].weaponId == weaponId) { entry = entries[i]; return true; }
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] != null && entries[i].prefab != null && entries[i].category == category) { entry = entries[i]; return true; }
            entry = null;
            return false;
        }

        public RarityVisualProfile GetProfile(Rarity rarity)
        {
            for (int i = 0; i < rarityProfiles.Count; i++)
                if (rarityProfiles[i] != null && rarityProfiles[i].rarity == rarity) return rarityProfiles[i];
            return RarityVisualProfile.Default(rarity);
        }

        /// <summary>Fills any missing rarity profile with its default (editor repair tool).</summary>
        public void EnsureProfiles()
        {
            foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
            {
                bool found = false;
                for (int i = 0; i < rarityProfiles.Count; i++) if (rarityProfiles[i] != null && rarityProfiles[i].rarity == r) { found = true; break; }
                if (!found) rarityProfiles.Add(RarityVisualProfile.Default(r));
            }
        }
    }
}
