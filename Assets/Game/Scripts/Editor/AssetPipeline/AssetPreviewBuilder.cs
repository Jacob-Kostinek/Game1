#if UNITY_EDITOR
using InfinityForge.Enemies;
using InfinityForge.EnvironmentKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>
    /// Builds Assets/Game/Scenes/Dev/AssetPreview.unity (V2.2D) as a COPY of the Arena scene (real player, weapons, camera, visuals), removes the
    /// enemy spawner and the placeholder cube, and adds the AssetPreviewController with references to the kit prefabs. The scene is a dev scene:
    /// it is never added to Build Settings, and ReleaseBuildGuard blocks release builds that include scenes under Scenes/Dev.
    /// </summary>
    public static class AssetPreviewBuilder
    {
        private const string ArenaPath = "Assets/Game/Scenes/Arena.unity";
        private const string PreviewPath = "Assets/Game/Scenes/Dev/AssetPreview.unity";
        private const string EnemyPrefabPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string KitFolder = "Assets/Game/Prefabs/Environment/";
        private const string CharFolder = "Assets/Game/Prefabs/Characters/";

        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaPath) == null) { Debug.LogError("[AssetPreview] Arena scene not found at " + ArenaPath); return; }
            if (EditorApplication.isPlaying) { Debug.LogError("[AssetPreview] Leave Play Mode first."); return; }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + "Env_Crate_1p2m.prefab") == null)
            {
                if (!EditorUtility.DisplayDialog("Kit prefabs not found", "No kit prefabs exist yet (generate the kit and build prefabs first). Build the preview scene anyway? Areas would be empty.", "Build anyway", "Cancel")) return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PreviewPath) != null)
            {
                if (!EditorUtility.DisplayDialog("Replace AssetPreview scene?", "AssetPreview.unity exists. Rebuilding replaces it with a fresh copy of the Arena (preview scene is a dev tool; nothing gameplay-related is stored in it).", "Replace", "Cancel")) return;
                AssetDatabase.DeleteAsset(PreviewPath);
            }
            if (!AssetDatabase.CopyAsset(ArenaPath, PreviewPath)) { Debug.LogError("[AssetPreview] Could not copy the Arena scene."); return; }

            var scene = EditorSceneManager.OpenScene(PreviewPath, OpenSceneMode.Single);

            int removed = 0;
            foreach (EnemySpawner sp in Object.FindObjectsByType<EnemySpawner>(FindObjectsInactive.Include)) { Object.DestroyImmediate(sp.gameObject); removed++; }
            foreach (var go in scene.GetRootGameObjects())
                if (go != null && go.name == "Cube" && go.GetComponent<Collider>() == null) { Object.DestroyImmediate(go); removed++; break; }
            foreach (EnemyController ec in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include)) { Object.DestroyImmediate(ec.gameObject); removed++; }

            GameObject dev = GameObject.Find("DevTools");
            if (dev == null) dev = new GameObject("DevTools");
            var host = new GameObject("AssetPreview");
            host.transform.SetParent(dev.transform, false);
            var ctrl = host.AddComponent<AssetPreviewController>();

            var so = new SerializedObject(ctrl);
            int missing = 0;
            missing += Assign(so, "wallShort", "Env_Wall_Short_4m"); missing += Assign(so, "wallTall", "Env_Wall_Tall_4m");
            missing += Assign(so, "wallSection", "Env_Wall_Section_4m"); missing += Assign(so, "wallCorner", "Env_Wall_Corner");
            missing += Assign(so, "wallDoorway", "Env_Wall_Doorway_4m"); missing += Assign(so, "wallLow", "Env_Wall_Low_4m");
            missing += Assign(so, "pillar", "Env_Pillar"); missing += Assign(so, "crate", "Env_Crate_1p2m");
            missing += Assign(so, "rockA", "Env_Rock_A"); missing += Assign(so, "rockB", "Env_Rock_B");
            missing += Assign(so, "chrPlayer", "Chr_Player", CharFolder); missing += Assign(so, "chrSwarmer", "Chr_Swarmer", CharFolder);
            SerializedProperty enemy = so.FindProperty("enemyPrefab");
            enemy.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            if (enemy.objectReferenceValue == null) Debug.LogWarning("[AssetPreview] Enemy prefab not found at " + EnemyPrefabPath);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[AssetPreview] Scene built: " + PreviewPath + " (removed " + removed + " arena object(s); " + missing + " kit prefab(s) missing). " +
                      "It is NOT in Build Settings. Press Play, use Numpad 1-9 / the on-screen panel. If the player has no weapon equipped, equip one first (the shot line needs it).");
            EditorUtility.DisplayDialog("AssetPreview scene ready", "Scene: " + PreviewPath + "\n\nPress Play. Numpad 1-9 teleport to test areas; the on-screen panel has the same controls.\n\nSaving is blocked inside this scene so your real save is never changed.", "OK");
        }

        private static int Assign(SerializedObject so, string field, string prefabName, string folder = null)
        {
            SerializedProperty p = so.FindProperty(field);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>((folder ?? KitFolder) + prefabName + ".prefab");
            p.objectReferenceValue = prefab;
            if (prefab == null) { Debug.LogWarning("[AssetPreview] kit prefab missing: " + prefabName); return 1; }
            return 0;
        }
    }
}
#endif
