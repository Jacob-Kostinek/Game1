#if UNITY_EDITOR
using System.IO;
using InfinityForge.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// Task V2.1 editor tools: applies the production visual foundation to the playable Arena (proof of the data-driven
    /// Visual Profile system) and can revert it. No gameplay code, saves or balance are touched; only materials, one
    /// SceneVisuals object and the Arena profile asset.
    /// </summary>
    public static class VisualFoundationTools
    {
        private const string ArenaScenePath = "Assets/Game/Scenes/Arena.unity";
        private const string ProfileFolder = "Assets/Game/Data/Visual/Production";
        private const string ArenaProfilePath = ProfileFolder + "/Arena_FacetedNatural.asset";
        private const string SourceProfilePath = "Assets/Game/Data/Visual/D_FacetedNatural.asset";
        private const string MaterialFolder = "Assets/Game/Materials/Visual";
        private const string EnemyPrefab = "Assets/Game/Prefabs/Enemy.prefab";
        private const string BulletPrefab = "Assets/Game/Prefabs/Bullet.prefab";
        private const string OriginalLitGuid = "31321ba15b8f8eb4c954353edc038b1d"; // URP default Lit (was on Floor/Cube/Player/Bullet)
        private const string OriginalEnemyMat = "Assets/Game/Materials/EnemyRed.mat";
        private const string OriginalPickupMat = "Assets/Game/Materials/PickupMaterial.mat";

        [MenuItem("Tools/Infinity Forge/Visual/Apply production visual foundation to Arena (V2.1)")]
        public static void ApplyToArena()
        {
            if (!SceneReady()) return;

            VisualProfile profile = GetOrCreateArenaProfile();
            if (profile == null) return;

            Material ground = GetMat("IF_Arena_Ground", new Color(0.36f, 0.55f, 0.32f), Color.black, 0f, false);
            Material prop = GetMat("IF_Arena_Prop", new Color(0.55f, 0.58f, 0.66f), Color.black, 0.3f, false);
            Material player = GetMat("IF_Player", new Color(0.23f, 0.51f, 0.96f), Color.black, 0.6f, true);
            Material enemy = GetMat("IF_Enemy", new Color(0.85f, 0.18f, 0.16f), Color.black, 0.6f, true);
            Material bullet = GetMat("IF_Bullet", new Color(1f, 0.9f, 0.45f), new Color(2f, 1.6f, 0.6f), 0f, true);
            Material pickup = GetMat("IF_Pickup", Color.white, Color.black, 0.6f, true);
            AssetDatabase.SaveAssets();

            int n = 0;
            n += Assign("Floor", ground);
            n += Assign("Cube", prop);
            n += Assign("Player", player);
            n += SetPickupMaterial(pickup);
            n += AssignPrefab(EnemyPrefab, enemy);
            n += AssignPrefab(BulletPrefab, bullet);

            SceneVisuals visuals = Object.FindAnyObjectByType<SceneVisuals>();
            if (visuals == null)
            {
                GameObject go = new GameObject("Visuals");
                Undo.RegisterCreatedObjectUndo(go, "Add Visuals");
                visuals = go.AddComponent<SceneVisuals>();
            }
            SerializedObject so = new SerializedObject(visuals);
            so.FindProperty("profile").objectReferenceValue = profile;
            GameObject lightGo = GameObject.Find("Directional Light");
            so.FindProperty("keyLight").objectReferenceValue = lightGo != null ? lightGo.GetComponent<Light>() : null;
            Camera cam = Camera.main;
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.FindProperty("useProfileLighting").boolValue = true;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[V2.1] Visual foundation applied to Arena: " + n + " material assignments, profile '" + profile.displayName + "'. Scene saved.");
        }

        [MenuItem("Tools/Infinity Forge/Visual/Revert Arena to plain URP Lit (V2.1)")]
        public static void RevertArena()
        {
            if (!SceneReady()) return;

            string litPath = AssetDatabase.GUIDToAssetPath(OriginalLitGuid);
            Material lit = string.IsNullOrEmpty(litPath) ? null : AssetDatabase.LoadAssetAtPath<Material>(litPath);
            Material enemy = AssetDatabase.LoadAssetAtPath<Material>(OriginalEnemyMat);
            Material pickup = AssetDatabase.LoadAssetAtPath<Material>(OriginalPickupMat);
            if (lit == null || enemy == null || pickup == null)
            {
                Debug.LogError("[V2.1] Revert aborted: an original material was not found (Lit " + (lit != null) + ", EnemyRed " + (enemy != null) + ", PickupMaterial " + (pickup != null) + ").");
                return;
            }

            Assign("Floor", lit);
            Assign("Cube", lit);
            Assign("Player", lit);
            SetPickupMaterial(pickup);
            AssignPrefab(EnemyPrefab, enemy);
            AssignPrefab(BulletPrefab, lit);

            SceneVisuals visuals = Object.FindAnyObjectByType<SceneVisuals>();
            if (visuals != null) Undo.DestroyObjectImmediate(visuals.gameObject);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[V2.1] Arena reverted to the original URP Lit materials; Visuals object removed. Scene saved.");
        }

        // ---------------------------------------------------------------- helpers

        private static bool SceneReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[V2.1] Leave Play Mode first.");
                return false;
            }
            Scene active = SceneManager.GetActiveScene();
            if (active.path == ArenaScenePath) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            return true;
        }

        private static VisualProfile GetOrCreateArenaProfile()
        {
            VisualProfile existing = AssetDatabase.LoadAssetAtPath<VisualProfile>(ArenaProfilePath);
            if (existing != null) return existing;

            VisualProfile source = AssetDatabase.LoadAssetAtPath<VisualProfile>(SourceProfilePath);
            if (source == null)
            {
                Debug.LogError("[V2.1] Source profile not found: " + SourceProfilePath);
                return null;
            }
            EnsureFolder(ProfileFolder);
            VisualProfile copy = Object.Instantiate(source);
            copy.name = "Arena_FacetedNatural";
            copy.displayName = "Arena - Faceted Natural (production)";
            AssetDatabase.CreateAsset(copy, ArenaProfilePath);
            return copy;
        }

        private static Material GetMat(string name, Color baseColor, Color emission, float rim, bool smooth)
        {
            EnsureFolder(MaterialFolder);
            string path = MaterialFolder + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Material m = StyleMaterialFactory.CreateLit(name, baseColor, emission, rim, smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static int Assign(string objectName, Material material)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null) { Debug.LogWarning("[V2.1] Object not found in Arena: " + objectName); return 0; }
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r == null) { Debug.LogWarning("[V2.1] No MeshRenderer on " + objectName); return 0; }
            Undo.RecordObject(r, "Assign visual material");
            r.sharedMaterial = material;
            EditorUtility.SetDirty(r);
            return 1;
        }

        private static int SetPickupMaterial(Material material)
        {
            GameObject go = GameObject.Find("Loot");
            if (go == null) { Debug.LogWarning("[V2.1] Loot object not found."); return 0; }
            foreach (Component c in go.GetComponents<Component>())
            {
                if (c == null) continue;
                SerializedObject so = new SerializedObject(c);
                SerializedProperty p = so.FindProperty("pickupMaterial");
                if (p == null || p.propertyType != SerializedPropertyType.ObjectReference) continue;
                p.objectReferenceValue = material;
                so.ApplyModifiedProperties();
                return 1;
            }
            Debug.LogWarning("[V2.1] No component with a 'pickupMaterial' field on Loot.");
            return 0;
        }

        private static int AssignPrefab(string prefabPath, Material material)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning("[V2.1] Prefab not found: " + prefabPath);
                return 0;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            int count = 0;
            try
            {
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.sharedMaterial = material;
                    count++;
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return count;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
