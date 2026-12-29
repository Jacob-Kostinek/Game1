#if UNITY_EDITOR
using InfinityForge.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>
    /// V2.3: puts the production character models onto the existing gameplay objects as VISUAL children. The Player keeps its CharacterController and
    /// every gameplay component; the Enemy prefab keeps its capsule collider, Rigidbody, Damageable and EnemyController. Only the placeholder capsule
    /// MeshRenderers are switched off (not deleted), so Revert restores the previous look exactly. No gameplay value is touched.
    /// </summary>
    public static class CharacterAdoptionTools
    {
        private const string ArenaScenePath = "Assets/Game/Scenes/Arena.unity";
        private const string PlayerModelPath = "Assets/Game/Prefabs/Characters/Chr_Player.prefab";
        private const string SwarmerModelPath = "Assets/Game/Prefabs/Characters/Chr_Swarmer.prefab";
        private const string EnemyPrefabPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string PlayerVisualName = "Visual_ProductionPlayer";
        private const string SwarmerVisualName = "Visual_ProductionSwarmer";
        private const string Menu = "Tools/Infinity Forge/Assets/Characters/";

        [MenuItem(Menu + "Adopt production Player model in Arena (V2.3)")]
        public static void AdoptPlayer()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelPath);
            if (model == null) { Debug.LogError("[V2.3] " + PlayerModelPath + " not found. Generate the characters and build prefabs first (Assets > Pipeline > 3d, then 4)."); return; }
            if (!SceneReady()) return;
            GameObject player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[V2.3] 'Player' object not found in Arena."); return; }
            Transform existing = player.transform.Find(PlayerVisualName);
            if (existing != null && existing.GetComponentInChildren<InfinityForge.Characters.CharacterArmIK>(true) != null)
            {
                Debug.Log("[V4/V5] The production Player model (with posable arms) is already on the Player.");
                AdoptWeaponSystem(player);
                return;
            }
            if (existing != null) { Undo.DestroyObjectImmediate(existing.gameObject); Debug.Log("[V4/V5] Replacing the old V2.3 Player model with the V4/V5 model."); }

            var cc = player.GetComponent<CharacterController>();
            float feet = cc != null ? cc.center.y - cc.height * 0.5f : -1f;      // model origin = feet
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, player.transform);
            Undo.RegisterCreatedObjectUndo(visual, "Adopt production Player model");
            visual.name = PlayerVisualName;
            visual.transform.localPosition = new Vector3(0f, feet, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            var mr = player.GetComponent<MeshRenderer>();
            if (mr != null) { Undo.RecordObject(mr, "Hide placeholder"); mr.enabled = false; }
            AdoptWeaponSystem(player);
            Save();
            Debug.Log("[V2.3] Production Player model added (feet offset " + feet.ToString("0.00") + "); placeholder capsule renderer switched off; Arena saved. CharacterController and all gameplay components unchanged.");
        }

        /// <summary>V4/V5: hides the old placeholder weapon block (child "Cube" of the Player: renderer only, reversible), adds PlayerWeaponVisuals and
        /// points it at the Weapon Visual Catalog. Nothing in gameplay is touched.</summary>
        public static void AdoptWeaponSystem(GameObject player)
        {
            Transform cube = player.transform.Find("Cube");
            if (cube != null)
            {
                var r = cube.GetComponent<MeshRenderer>();
                if (r != null && r.enabled) { Undo.RecordObject(r, "Hide placeholder weapon block"); r.enabled = false; }
            }
            var catalog = WeaponVisualSetup.CreateOrRepairData();
            var pv = player.GetComponent<InfinityForge.Weapons.PlayerWeaponVisuals>();
            if (pv == null) pv = Undo.AddComponent<InfinityForge.Weapons.PlayerWeaponVisuals>(player);
            var so = new SerializedObject(pv);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("arms").objectReferenceValue = player.GetComponentInChildren<InfinityForge.Characters.CharacterArmIK>(true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pv);
            var loot = Object.FindAnyObjectByType<InfinityForge.Loot.LootSpawner>();
            if (loot != null)
            {
                var lso = new SerializedObject(loot);
                var prop = lso.FindProperty("weaponVisuals");
                if (prop != null) { prop.objectReferenceValue = catalog; lso.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(loot); }
            }
            Debug.Log("[V4/V5] Player weapon visuals set up: placeholder weapon block hidden, PlayerWeaponVisuals added, catalog " + (catalog != null ? AssetDatabase.GetAssetPath(catalog) : "MISSING"));
        }

        [MenuItem(Menu + "Revert Player to the placeholder capsule (V2.3)")]
        public static void RevertPlayer()
        {
            if (!SceneReady()) return;
            GameObject player = GameObject.Find("Player");
            if (player == null) return;
            Transform v = player.transform.Find(PlayerVisualName);
            if (v != null) Undo.DestroyObjectImmediate(v.gameObject);
            var mr = player.GetComponent<MeshRenderer>();
            if (mr != null) { Undo.RecordObject(mr, "Show placeholder"); mr.enabled = true; }
            Transform cube = player.transform.Find("Cube");
            if (cube != null) { var cr = cube.GetComponent<MeshRenderer>(); if (cr != null) { Undo.RecordObject(cr, "Show placeholder weapon block"); cr.enabled = true; } }
            var pv = player.GetComponent<InfinityForge.Weapons.PlayerWeaponVisuals>();
            if (pv != null) Undo.DestroyObjectImmediate(pv);
            Save();
            Debug.Log("[V2.3] Player reverted to the placeholder capsule. Arena saved.");
        }

        [MenuItem(Menu + "Adopt production Swarmer model in Enemy prefab (V2.3)")]
        public static void AdoptSwarmer()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(SwarmerModelPath);
            if (model == null) { Debug.LogError("[V2.3] " + SwarmerModelPath + " not found. Generate the characters and build prefabs first."); return; }
            GameObject root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            try
            {
                if (root.transform.Find(SwarmerVisualName) != null) { Debug.Log("[V2.3] The Enemy prefab already has the production Swarmer model."); return; }
                var cap = root.GetComponent<CapsuleCollider>();
                float feet = cap != null ? cap.center.y - cap.height * 0.5f : -1f;
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                visual.name = SwarmerVisualName;
                visual.transform.localPosition = new Vector3(0f, feet, 0f);
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;
                var mr = root.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
                PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
                Debug.Log("[V2.3] Production Swarmer model added to Enemy.prefab (feet offset " + feet.ToString("0.00") + "); placeholder capsule renderer switched off. Collider, Rigidbody, Damageable, EnemyController and EnemyConfig unchanged.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem(Menu + "Revert Enemy prefab to the placeholder capsule (V2.3)")]
        public static void RevertSwarmer()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            try
            {
                Transform v = root.transform.Find(SwarmerVisualName);
                if (v != null) Object.DestroyImmediate(v.gameObject);
                var mr = root.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = true;
                PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
                Debug.Log("[V2.3] Enemy prefab reverted to the placeholder capsule.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem(Menu + "Adopt both (Player in Arena + Swarmer in Enemy prefab)")]
        public static void AdoptBoth() { AdoptSwarmer(); AdoptPlayer(); }

        private static void Save()
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        private static bool SceneReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[V2.3] Leave Play Mode first."); return false; }
            if (SceneManager.GetActiveScene().path == ArenaScenePath) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            return true;
        }
    }
}
#endif
