#if UNITY_EDITOR
using System.IO;
using InfinityForge.Presentation;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools
{
    /// <summary>V2.6 editor helpers: create the optional editable Presentation Library asset, and open / delete the preferences file while testing.</summary>
    public static class PresentationMenu
    {
        private const string Folder = "Assets/Game/Resources/Presentation";
        private const string LibraryPath = Folder + "/PresentationLibrary.asset";
        private const string Root = "Tools/Infinity Forge/Presentation/";

        [MenuItem(Root + "Create editable Presentation Library (optional)")]
        public static void CreateLibrary()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PresentationLibrary>(LibraryPath);
            if (existing != null)
            {
                Selection.activeObject = existing;
                Debug.Log("[Presentation] The library already exists: " + LibraryPath + " (it is never overwritten).");
                return;
            }
            if (!AssetDatabase.IsValidFolder("Assets/Game/Resources")) AssetDatabase.CreateFolder("Assets/Game", "Resources");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Game/Resources", "Presentation");

            var lib = ScriptableObject.CreateInstance<PresentationLibrary>();
            PresentationDefaults.Populate(lib);
            AssetDatabase.CreateAsset(lib, LibraryPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = lib;
            Debug.Log("[Presentation] Created " + LibraryPath + " with the production defaults. Edit effect colours, sizes, trails, damage-number styles and limits there. Delete the asset to return to the built-in defaults.");
        }

        [MenuItem(Root + "Show visual preferences file")]
        public static void ShowPrefsFile()
        {
            string path = VisualPreferencesStore.FilePath;
            Debug.Log("[Presentation] Preferences file: " + path + (File.Exists(path) ? "" : " (does not exist yet: defaults in use)"));
            if (File.Exists(path)) EditorUtility.RevealInFinder(path);
            else EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        [MenuItem(Root + "Delete visual preferences file (reset to defaults)")]
        public static void DeletePrefsFile()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Presentation] Stop Play Mode first (or use the Reset button on the Settings page)."); return; }
            string path = VisualPreferencesStore.FilePath;
            if (!File.Exists(path)) { Debug.Log("[Presentation] No preferences file to delete."); return; }
            if (!EditorUtility.DisplayDialog("Delete visual preferences", "Delete " + path + "?\nOnly visual/accessibility settings are affected, never your character save.", "Delete", "Cancel")) return;
            File.Delete(path);
            Debug.Log("[Presentation] Deleted. Defaults will be used next time.");
        }
    }
}
#endif
