#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// Release safety for developer tools (Task V2.0).
    /// - All dev scripts (hotkeys, self-tests, overlay, labs) compile only in the Editor and Development Builds (UNITY_EDITOR || DEBUG).
    /// - On top of that, every scene object named "DevTools" is removed from the scenes of a NON-development build (the scene asset on disk is untouched),
    ///   so nobody has to remember to tag/untag it.
    /// - A non-development build fails if a dev scene (anything under Scenes/Dev) is enabled in Build Settings.
    /// Nothing here runs in Play Mode and nothing here changes gameplay.
    /// </summary>
    public class ReleaseBuildGuard : IPreprocessBuildWithReport, IProcessSceneWithReport
    {
        public const string DevObjectName = "DevTools";
        public int callbackOrder { get { return 0; } }

        private static bool IsDevelopment(BuildReport report)
        {
            return (report.summary.options & BuildOptions.Development) != 0;
        }

        private static bool IsDevScene(string path)
        {
            return path.Replace('\\', '/').Contains("/Scenes/Dev/");
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (IsDevelopment(report))
            {
                Debug.Log("[ReleaseBuildGuard] Development Build: dev tools stay in (hotkeys, overlay, self-tests).");
                return;
            }
            List<string> bad = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.enabled && IsDevScene(s.path)) bad.Add(s.path);
            if (bad.Count > 0)
                throw new BuildFailedException("Release build blocked: dev scenes are enabled in Build Settings: " + string.Join(", ", bad.ToArray()) + ". Disable them or make a Development Build.");
            Debug.Log("[ReleaseBuildGuard] Release build: dev code is compiled out and scene objects named '" + DevObjectName + "' are stripped from the built scenes.");
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;               // Play Mode in the Editor: leave everything alone
            if (IsDevelopment(report)) return;
            List<GameObject> doomed = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.gameObject.name == DevObjectName) doomed.Add(t.gameObject);
            foreach (GameObject go in doomed)
                if (go != null) Object.DestroyImmediate(go);
            if (doomed.Count > 0) Debug.Log("[ReleaseBuildGuard] Stripped " + doomed.Count + " '" + DevObjectName + "' object(s) from scene " + scene.path);
        }

        [MenuItem("Tools/Infinity Forge/Dev/Check release safety (V2.0)")]
        public static void CheckReleaseSafety()
        {
            int problems = 0;
            System.Text.StringBuilder sb = new System.Text.StringBuilder("[ReleaseBuildGuard] Release safety check\n");
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                sb.Append("- Build scene: ").Append(s.path);
                if (IsDevScene(s.path)) { sb.Append("  <-- DEV SCENE, a release build will be blocked"); problems++; }
                sb.Append('\n');
                string full = Path.Combine(Path.GetDirectoryName(Application.dataPath), s.path);
                if (File.Exists(full))
                {
                    int n = Regex.Matches(File.ReadAllText(full), @"m_Name: " + DevObjectName + @"\s").Count;
                    if (n > 0) sb.Append("    contains ").Append(n).Append(" '").Append(DevObjectName).Append("' object(s): stripped automatically from release builds, kept in Development Builds\n");
                }
            }
            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone);
            sb.Append("- Scripting define symbols (Standalone): ").Append(string.IsNullOrEmpty(defines) ? "(none)" : defines).Append('\n');
            if (defines.Contains("DEVELOPMENT_BUILD") || defines.Contains("DEBUG")) { sb.Append("    <-- remove DEVELOPMENT_BUILD/DEBUG from the project defines, they would enable dev tools in release builds\n"); problems++; }
            sb.Append(problems == 0 ? "Result: OK (no problems found)." : "Result: " + problems + " problem(s).");
            if (problems == 0) Debug.Log(sb.ToString()); else Debug.LogWarning(sb.ToString());
        }
    }
}
#endif
