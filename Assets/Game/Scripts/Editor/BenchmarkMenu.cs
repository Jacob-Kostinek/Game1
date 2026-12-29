#if UNITY_EDITOR
using System.IO;
using InfinityForge.Benchmarks;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools
{
    /// <summary>Editor helpers for the V2.7 benchmark reports. The benchmark itself runs in Play Mode (Insert key).</summary>
    public static class BenchmarkMenu
    {
        private static string Folder
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "Benchmarks", "Results"); }
        }

        [MenuItem("Tools/Infinity Forge/Benchmarks/Open results folder")]
        private static void OpenResults()
        {
            Directory.CreateDirectory(Folder);
            EditorUtility.RevealInFinder(Folder);
        }

        [MenuItem("Tools/Infinity Forge/Benchmarks/Compare two results...")]
        private static void Compare()
        {
            Directory.CreateDirectory(Folder);
            string before = EditorUtility.OpenFilePanel("Pick the BEFORE result (.json)", Folder, "json");
            if (string.IsNullOrEmpty(before)) return;
            string after = EditorUtility.OpenFilePanel("Pick the AFTER result (.json)", Folder, "json");
            if (string.IsNullOrEmpty(after)) return;
            BenchmarkResult a = BenchmarkStorage.Load(before);
            BenchmarkResult b = BenchmarkStorage.Load(after);
            if (a == null || b == null) { EditorUtility.DisplayDialog("Compare", "One of the files is not a benchmark result.", "OK"); return; }
            string md = "# Comparison\n\nBefore: " + Path.GetFileName(before) + "\nAfter: " + Path.GetFileName(after) + "\n\n" + BenchmarkReport.Compare(a, b);
            string path = Path.Combine(Folder, "compare_" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".md");
            File.WriteAllText(path, md);
            Debug.Log("Comparison written to " + path + "\n" + md);
            EditorUtility.RevealInFinder(path);
        }

        [MenuItem("Tools/Infinity Forge/Benchmarks/Run all self-tests (Edit Mode)")]
        private static void RunSelfTests()
        {
            RegressionSuite.Run(out string report, out bool ok);
            if (ok) Debug.Log(report); else Debug.LogError(report);
        }
    }
}
#endif
