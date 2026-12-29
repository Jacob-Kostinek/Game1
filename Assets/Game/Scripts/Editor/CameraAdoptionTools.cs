#if UNITY_EDITOR
using InfinityForge.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// Task V2.4 editor tools: adds/removes the production ground ring on the Arena player. The C1 Tactical camera and
    /// wheel zoom need no scene change (FollowCamera has the approved values as defaults).
    /// </summary>
    public static class CameraAdoptionTools
    {
        private const string ArenaScenePath = "Assets/Game/Scenes/Arena.unity";
        private const string MaterialFolder = "Assets/Game/Materials/Visual";
        private const string RingMaterialPath = MaterialFolder + "/IF_GroundRing.mat";

        [MenuItem("Tools/Infinity Forge/Camera/Add player ground ring to Arena (V2.4)")]
        public static void AddRing()
        {
            if (!SceneReady()) return;
            GameObject player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[V2.4] 'Player' object not found in Arena."); return; }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RingMaterialPath);
            if (mat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) { Debug.LogError("[V2.4] Shader Sprites/Default not found; cannot create the ring material."); return; }
                if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Game/Materials", "Visual");
                mat = new Material(sh) { name = "IF_GroundRing" };
                mat.color = new Color(0.3f, 0.85f, 1f, 0.5f);
                AssetDatabase.CreateAsset(mat, RingMaterialPath);
            }

            PlayerGroundRing ring = player.GetComponent<PlayerGroundRing>();
            if (ring == null) ring = Undo.AddComponent<PlayerGroundRing>(player);
            SerializedObject so = new SerializedObject(ring);
            so.FindProperty("ringMaterial").objectReferenceValue = mat;
            so.ApplyModifiedProperties();

            Save();
            Debug.Log("[V2.4] Ground ring added to Player (cyan, 50% opacity, 2.4 m). Scene saved.");
        }

        [MenuItem("Tools/Infinity Forge/Camera/Remove player ground ring from Arena (V2.4)")]
        public static void RemoveRing()
        {
            if (!SceneReady()) return;
            GameObject player = GameObject.Find("Player");
            PlayerGroundRing ring = player != null ? player.GetComponent<PlayerGroundRing>() : null;
            if (ring == null) { Debug.Log("[V2.4] No ground ring on Player."); return; }
            Undo.DestroyObjectImmediate(ring);
            Save();
            Debug.Log("[V2.4] Ground ring removed. Scene saved.");
        }

        private static void Save()
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        private static bool SceneReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[V2.4] Leave Play Mode first."); return false; }
            if (SceneManager.GetActiveScene().path == ArenaScenePath) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            return true;
        }
    }
}
#endif
