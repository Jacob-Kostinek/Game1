#if UNITY_EDITOR
using System.IO;
using InfinityForge.StyleLab.UIBoards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// Editor menus for Task V1.3: builds the isolated UI boards scene and exports the icon set as SVG.
    /// Does not touch production scenes, pages, prefabs or data.
    /// </summary>
    public static class UIBoardsBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/Dev/StyleLabUI.unity";
        private const string PanelSettingsPath = "Assets/Game/UI/GamePanelSettings.asset";
        private const string IconFolder = "Assets/Game/UI/Icons";

        [MenuItem("Tools/Infinity Forge/Style Lab/Build UI boards scene (V1.3)")]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder("Assets/Game", "Scenes");
            EnsureFolder("Assets/Game/Scenes", "Dev");

            PanelSettings ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (ps == null) { Debug.LogError("[StyleLab] " + PanelSettingsPath + " not found; assign a PanelSettings to the UIDocument manually."); }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            GameObject boards = new GameObject("UIBoards");
            UIDocument doc = boards.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            SerializedObject so = new SerializedObject(doc);
            SerializedProperty prop = so.FindProperty("m_PanelSettings");
            if (prop != null) { prop.objectReferenceValue = ps; so.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUtility.SetDirty(doc);
            boards.AddComponent<UIBoardsStage>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StyleLab] Built " + ScenePath + ". Press Play: keys 1-6 page, P palette, F font pairing, I icon style, S frame size, Alt+End capture.");
        }

        [MenuItem("Tools/Infinity Forge/Style Lab/Export icon SVGs (V1.3)")]
        public static void ExportSvgs()
        {
            EnsureFolder("Assets/Game", "UI");
            EnsureFolder("Assets/Game/UI", "Icons");
            int n = 0;
            foreach (IconLibrary.IconDef def in IconLibrary.All)
            {
                foreach (IconStyle st in new[] { IconStyle.Outline, IconStyle.Filled, IconStyle.Duotone })
                {
                    string path = IconFolder + "/" + def.name + "_" + st.ToString().ToLowerInvariant() + ".svg";
                    File.WriteAllText(path, IconLibrary.ToSvg(def, st));
                    n++;
                }
            }
            AssetDatabase.Refresh();
            Debug.Log("[StyleLab] Exported " + n + " SVG files to " + IconFolder + " (white strokes; recolour in code or an editor). Original artwork, no third-party sources.");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
