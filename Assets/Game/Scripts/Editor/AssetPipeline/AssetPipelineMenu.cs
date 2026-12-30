#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>Menu items and window: Tools > Infinity Forge > Assets > Pipeline (V2.2).</summary>
    public static class AssetPipelineMenu
    {
        private const string Root = "Tools/Infinity Forge/Assets/Pipeline/";

        [MenuItem(Root + "Open pipeline window", false, 0)] private static void OpenWindow() { AssetPipelineWindow.Open(); }
        [MenuItem(Root + "Set Blender path...", false, 1)]
        private static void SetBlender()
        {
            string current; string src;
            PipelinePaths.TryResolveBlender(out current, out src);
            string dir = string.IsNullOrEmpty(current) ? "C:/Program Files" : Path.GetDirectoryName(current);
            string p = EditorUtility.OpenFilePanel("Select blender.exe", dir, "exe");
            if (!string.IsNullOrEmpty(p)) { EditorPrefs.SetString(PipelinePaths.BlenderPrefKey, p); Debug.Log("[AssetPipeline] Blender path saved in your Unity preferences (not in the project): " + p); }
        }

        [MenuItem(Root + "1 Run smoke test", false, 20)] private static void Smoke() { AssetPipelineActions.RunSmokeTest(); }
        [MenuItem(Root + "2 Validate smoke test result (after running smoke_test.ps1)", false, 21)] private static void SmokeValidate() { AssetPipelineActions.ValidateSmokeResult(); }
        [MenuItem(Root + "3 Generate environmental kit", false, 40)] private static void Gen() { AssetPipelineActions.GenerateKit("", false, false); }
        [MenuItem(Root + "3d Generate characters (Player + enemies)", false, 43)] private static void GenChr() { AssetPipelineActions.GenerateKit("", false, false, "chr_kit"); }
        [MenuItem(Root + "3e Generate weapons (Pistol, SMG, Assault Rifle)", false, 44)] private static void GenWpn() { AssetPipelineActions.GenerateKit("", false, false, "wpn_kit"); }
        [MenuItem(Root + "3f Generate Grasslands kit (trees, rocks, ruins, landmarks...)", false, 45)] private static void GenGras() { AssetPipelineActions.GenerateKit("", false, false, "gras_kit"); }
        [MenuItem(Root + "3g Generate facility, robot and targets", false, 46)] private static void GenFac() { AssetPipelineActions.GenerateKit("", false, false, "fac_kit"); }
        [MenuItem(Root + "3i Generate dimension enemies (Phase 11: 7 dimensions x 6 archetypes)", false, 48)] private static void GenDimChr() { AssetPipelineActions.GenerateKit("", false, false, "chr_dims_kit"); }
        [MenuItem(Root + "3j Generate item models (Phase 11: ores, materials, trophies, pets, equipment)", false, 49)] private static void GenItems() { AssetPipelineActions.GenerateKit("", false, false, "items_kit"); }
        [MenuItem(Root + "3h Generate dimension kits (Phase 11: 7 dimensions x 46 pieces)", false, 47)] private static void GenDims() { AssetPipelineActions.GenerateKit("", false, false, "dims_kit"); }
        [MenuItem(Root + "3b Re-export hand-edited .blend files (keeps your edits)", false, 41)] private static void ReExport() { AssetPipelineActions.GenerateKit("", false, true); }
        [MenuItem(Root + "3c Force regenerate whole kit (backs up edited .blend files)", false, 42)]
        private static void Force()
        {
            if (EditorUtility.DisplayDialog("Force regenerate", "Regenerates ALL kit assets from their scripts. A .blend you edited by hand is copied to SourceAssets/Blender/blend/_backup first, then replaced.\n\nContinue?", "Regenerate", "Cancel"))
                AssetPipelineActions.GenerateKit("", true, false);
        }
        [MenuItem(Root + "4 Build missing prefabs + materials, then validate", false, 60)] private static void Prefabs() { AssetPipelineActions.BuildPrefabsAndValidate(); }
        [MenuItem(Root + "5 Validate all generated assets", false, 61)] private static void Validate() { AssetPipelineActions.ValidateAll(); }
        [MenuItem(Root + "Rebuild selected prefab(s) from generated data (destructive)", false, 80)] private static void Rebuild() { AssetPipelineActions.RebuildSelectedPrefabs(); }
        [MenuItem(Root + "6 Build AssetPreview scene", false, 100)] private static void Preview() { AssetPreviewBuilder.Build(); }
        [MenuItem(Root + "Open Logs/blender folder", false, 120)] private static void OpenLogs() { Directory.CreateDirectory(PipelinePaths.LogsDir); EditorUtility.RevealInFinder(PipelinePaths.LogsDir); }
    }

    public class AssetPipelineWindow : EditorWindow
    {
        private string assets = "";
        private bool force, exportFromBlend;
        private Vector2 scroll;

        public static void Open() { GetWindow<AssetPipelineWindow>("Asset Pipeline").Show(); }

        private void OnGUI()
        {
            string blender, src;
            bool found = PipelinePaths.TryResolveBlender(out blender, out src);
            EditorGUILayout.LabelField("Infinity Forge asset pipeline (V2.2)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(found ? "Blender: " + blender + "\n(from " + src + ")" : "Blender not found. Use 'Set Blender path...' (Tools > Infinity Forge > Assets > Pipeline).", found ? MessageType.None : MessageType.Error);
            string info; bool passed = AssetPipelineActions.SmokePassed(out info);
            EditorGUILayout.HelpBox("Smoke test: " + info, passed ? MessageType.Info : MessageType.Warning);

            if (GUILayout.Button("Set Blender path...")) EditorApplication.ExecuteMenuItem("Tools/Infinity Forge/Assets/Pipeline/Set Blender path...");
            EditorGUILayout.Space();
            if (GUILayout.Button("1  Run smoke test")) AssetPipelineActions.RunSmokeTest();
            if (GUILayout.Button("2  Validate smoke test result")) AssetPipelineActions.ValidateSmokeResult();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Generate (leave empty = whole kit; or e.g. Env_Crate_1p2m,Env_Pillar)");
            assets = EditorGUILayout.TextField(assets);
            force = EditorGUILayout.ToggleLeft("Force regenerate (an edited .blend is backed up, then replaced)", force);
            exportFromBlend = EditorGUILayout.ToggleLeft("Export from the existing .blend (keeps hand edits)", exportFromBlend);
            using (new EditorGUI.DisabledScope(!passed))
                if (GUILayout.Button("3  Generate" + (passed ? "" : " (locked until smoke test passes)")))
                {
                    if (!force || EditorUtility.DisplayDialog("Force regenerate", "Edited .blend files of the selected assets will be backed up and replaced.", "Continue", "Cancel"))
                        AssetPipelineActions.GenerateKit(assets, force, exportFromBlend);
                }
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!passed))
                if (GUILayout.Button("3d Generate characters (Player + enemies)")) AssetPipelineActions.GenerateKit("", false, false, "chr_kit");
            using (new EditorGUI.DisabledScope(!passed))
                if (GUILayout.Button("3e Generate weapons")) AssetPipelineActions.GenerateKit("", false, false, "wpn_kit");
            using (new EditorGUI.DisabledScope(!passed))
                if (GUILayout.Button("3f Generate Grasslands kit")) AssetPipelineActions.GenerateKit("", false, false, "gras_kit");
            using (new EditorGUI.DisabledScope(!passed))
                if (GUILayout.Button("3g Generate facility, robot and targets")) AssetPipelineActions.GenerateKit("", false, false, "fac_kit");
            using (new EditorGUI.DisabledScope(!passed))
                if (GUILayout.Button("3i Generate dimension enemies (Phase 11)")) AssetPipelineActions.GenerateKit("", false, false, "chr_dims_kit");
                if (GUILayout.Button("3j Generate item models (Phase 11)")) AssetPipelineActions.GenerateKit("", false, false, "items_kit");
                if (GUILayout.Button("3h Generate dimension kits (Phase 11)")) AssetPipelineActions.GenerateKit("", false, false, "dims_kit");
            if (GUILayout.Button("4  Build missing prefabs + validate")) AssetPipelineActions.BuildPrefabsAndValidate();
            if (GUILayout.Button("5  Validate all generated assets")) AssetPipelineActions.ValidateAll();
            if (GUILayout.Button("Rebuild selected prefab(s) (destructive)")) AssetPipelineActions.RebuildSelectedPrefabs();
            EditorGUILayout.Space();
            if (GUILayout.Button("6  Build AssetPreview scene")) AssetPreviewBuilder.Build();
            string rep = Path.Combine(PipelinePaths.LogsDir, "validation_report.txt");
            if (File.Exists(rep))
            {
                EditorGUILayout.LabelField("Last validation report", EditorStyles.boldLabel);
                scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.MinHeight(120));
                EditorGUILayout.TextArea(File.ReadAllText(rep), EditorStyles.wordWrappedLabel);
                EditorGUILayout.EndScrollView();
            }
        }
    }
}
#endif
