#if UNITY_EDITOR
using System.Collections.Generic;
using InfinityForge.Weapons;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>
    /// V4/V5 data setup. Creates (or repairs, never overwriting hand-tuned values) the Weapon Visual Catalog: one entry per weapon definition that
    /// matches a generated Wpn_* prefab, with sensible held poses, plus the seven rarity profiles. Menu: Tools > Infinity Forge > Characters and Weapons.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class WeaponVisualSetup
    {
        public const string CatalogPath = "Assets/Game/Data/WeaponVisualCatalog.asset";
        private const string Menu = "Tools/Infinity Forge/Characters and Weapons/";

        private struct Preset
        {
            public WeaponCategory category; public string prefab; public Vector3 pos; public bool twoHanded;
            public float kick, pitch, perShot, recover, flash, loot;
        }

        private static readonly Preset[] Presets =
        {
            new Preset { category = WeaponCategory.Pistol,       prefab = "Wpn_Pistol",       pos = new Vector3(0f, 0f, 0.20f),  twoHanded = false, kick = 0.07f, pitch = 7f, perShot = 0.85f, recover = 11f, flash = 0.9f, loot = 2.2f },
            new Preset { category = WeaponCategory.Smg,          prefab = "Wpn_SMG",          pos = new Vector3(0f, 0f, 0.02f),  twoHanded = true,  kick = 0.035f, pitch = 3f, perShot = 0.22f, recover = 16f, flash = 0.85f, loot = 1.7f },
            new Preset { category = WeaponCategory.AssaultRifle, prefab = "Wpn_AssaultRifle", pos = new Vector3(0f, 0f, -0.06f), twoHanded = true,  kick = 0.05f, pitch = 4f, perShot = 0.35f, recover = 13f, flash = 1.1f, loot = 1.4f },
        };

        [MenuItem(Menu + "Create or repair weapon visual data")]
        public static void Run() { CreateOrRepairData(); }

        public static WeaponVisualCatalog CreateOrRepairData()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<WeaponVisualCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<WeaponVisualCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            // weapon definitions found in the project (ids come from the real assets)
            var defs = new List<WeaponDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition"))
            {
                var d = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null) defs.Add(d);
            }

            int added = 0, filled = 0;
            foreach (Preset p in Presets)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Weapons/" + p.prefab + ".prefab");
                if (prefab == null) { Debug.LogWarning("[V4/V5] " + p.prefab + ".prefab not found yet (generate weapons: Assets > Pipeline > 3e, then 4)."); }
                foreach (WeaponDefinition d in defs)
                {
                    if (d.category != p.category) continue;
                    WeaponVisualEntry e = catalog.entries.Find(x => x != null && x.weaponId == d.id);
                    if (e == null)
                    {
                        e = new WeaponVisualEntry
                        {
                            weaponId = d.id, category = p.category, positionOffset = p.pos, twoHanded = p.twoHanded,
                            recoilKick = p.kick, recoilPitch = p.pitch, recoilPerShot = p.perShot, recoilRecovery = p.recover,
                            flashScale = p.flash, lootScale = p.loot
                        };
                        catalog.entries.Add(e); added++;
                    }
                    if (e.prefab == null && prefab != null) { e.prefab = prefab; filled++; }     // never replaces a prefab the director chose
                }
            }
            int before = catalog.rarityProfiles.Count;
            catalog.EnsureProfiles();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[V4/V5] Weapon Visual Catalog ready (" + CatalogPath + "): " + added + " entries added, " + filled + " prefab references filled, " + (catalog.rarityProfiles.Count - before) + " rarity profiles added. Existing values were not overwritten.");
            return catalog;
        }

        [MenuItem(Menu + "Rebuild Player prefab for V4/V5 (keeps its GUID)")]
        public static void RebuildPlayerPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Chr_Player.prefab");
            if (prefab == null) { Debug.LogError("[V4/V5] Chr_Player.prefab not found: generate characters first (Assets > Pipeline > 3d, then 4)."); return; }
            KitPrefabBuilder.Summary s = KitPrefabBuilder.RebuildSelected(new Object[] { prefab });
            foreach (string m in s.messages) Debug.Log("[V4/V5] " + m);
            Debug.Log("[V4/V5] Chr_Player.prefab rebuilt: " + s.rebuilt + ", failed: " + s.failed + ".");
        }
    }
}
#endif
