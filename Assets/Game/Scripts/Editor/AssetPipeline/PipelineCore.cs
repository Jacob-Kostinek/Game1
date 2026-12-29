#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace InfinityForge.EditorTools.AssetPipeline
{
    // ------------------------------------------------------------------ JSON sidecar models (JsonUtility; unknown fields are ignored)

    [Serializable] public class SidecarCollider { public string type; public float[] center; public float[] size; }
    [Serializable] public class SidecarNav { public bool blocksMovement; public float height; }
    [Serializable] public class SidecarPart { public string name; public float[] pivot; public string[] materials; public int tris; }
    [Serializable] public class SidecarAttachment { public string name; public float[] pos; }
    [Serializable] public class SidecarGeometry { public int degenerateFaces; public int looseVerts; public int openEdges; }

    [Serializable]
    public class AssetSidecar
    {
        public int schema;
        public string id, name, category, script, blend, fbx, prefab, license, blenderVersion, blendSha256;
        public int seed, tris;
        public float[] size, boundsCenter, nominal;
        public string[] materials, tags, warnings;
        public SidecarCollider[] colliders;
        public SidecarPart[] parts;
        public SidecarAttachment[] attachments;
        public SidecarNav nav;
        public bool chestBandBlocked;
        public int[] budget;
        public SidecarGeometry geometry;
    }

    [Serializable]
    public class SmokeResult { public bool passed; public int smokeSchema; public string blenderVersion, checkedUtc, details; }

    /// <summary>Paths and configuration of the asset pipeline (V2.2). Nothing here is hard-coded to one machine.</summary>
    public static class PipelinePaths
    {
        public const string ModelsRoot = "Assets/Game/Models/Generated";
        public const string SmokeFolder = ModelsRoot + "/_Smoke";
        public const string SmokeFbx = SmokeFolder + "/Smoke_Marker.fbx";
        public const string SmokePartsFbx = SmokeFolder + "/Smoke_Parts.fbx";
        public const int SmokeSchema = 2;   // must match SMOKE_SCHEMA in SourceAssets/Blender/lib/if_pipeline.py
        public const string MaterialFolder = "Assets/Game/Materials/Visual";
        public const string BlenderPrefKey = "IF.BlenderPath";

        public static string ProjectRoot { get { return Directory.GetParent(Application.dataPath).FullName; } }
        public static string LogsDir { get { return Path.Combine(ProjectRoot, "Logs", "blender"); } }
        public static string SourceAssetsDir { get { return Path.Combine(ProjectRoot, "SourceAssets"); } }
        public static string SmokePassedFile { get { return Path.Combine(LogsDir, "smoke_passed.json"); } }
        public static string ScriptPath(string name) { return Path.Combine(SourceAssetsDir, "Blender", "scripts", name + ".py"); }

        /// <summary>Resolution order: env IF_BLENDER, Unity pref, SourceAssets/blender_path.local.txt, newest standard install.</summary>
        public static bool TryResolveBlender(out string path, out string source)
        {
            path = null; source = null;
            string env = Environment.GetEnvironmentVariable("IF_BLENDER");
            if (!string.IsNullOrEmpty(env) && File.Exists(env)) { path = env; source = "environment variable IF_BLENDER"; return true; }
            string pref = EditorPrefs.GetString(BlenderPrefKey, "");
            if (!string.IsNullOrEmpty(pref) && File.Exists(pref)) { path = pref; source = "Unity setting (Set Blender path)"; return true; }
            string local = Path.Combine(SourceAssetsDir, "blender_path.local.txt");
            if (File.Exists(local))
            {
                string[] lines = File.ReadAllLines(local);
                if (lines.Length > 0)
                {
                    string p = lines[0].Trim().Trim('"');
                    if (p.Length > 0 && File.Exists(p)) { path = p; source = "SourceAssets/blender_path.local.txt"; return true; }
                }
            }
            string best = null; Version bestVer = new Version(0, 0);
            foreach (string pf in new[] { Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramFiles(x86)") })
            {
                if (string.IsNullOrEmpty(pf)) continue;
                string bf = Path.Combine(pf, "Blender Foundation");
                if (!Directory.Exists(bf)) continue;
                foreach (string dir in Directory.GetDirectories(bf, "Blender*"))
                {
                    string exe = Path.Combine(dir, "blender.exe");
                    if (!File.Exists(exe)) continue;
                    string ver = Path.GetFileName(dir).Replace("Blender", "").Trim();
                    Version v; if (!Version.TryParse(ver, out v)) v = new Version(0, 1);
                    if (best == null || v > bestVer) { best = exe; bestVer = v; }
                }
            }
            if (best != null) { path = best; source = "standard install folder"; return true; }
            return false;
        }

        public static string ToProjectRelative(string absolute)
        {
            string a = absolute.Replace('\\', '/');
            string r = ProjectRoot.Replace('\\', '/') + "/";
            return a.StartsWith(r, StringComparison.OrdinalIgnoreCase) ? a.Substring(r.Length) : a;
        }

        public static string Abs(string projectRelative) { return Path.Combine(ProjectRoot, projectRelative.Replace('/', Path.DirectorySeparatorChar)); }

        public static List<string> FindSidecars(bool includeSmoke)
        {
            var list = new List<string>();
            string root = Abs(ModelsRoot);
            if (!Directory.Exists(root)) return list;
            foreach (string f in Directory.GetFiles(root, "*.asset.json", SearchOption.AllDirectories))
            {
                if (!includeSmoke && f.Replace('\\', '/').Contains("/_Smoke/")) continue;
                list.Add(f);
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public static AssetSidecar ReadSidecar(string absolutePath, out string error)
        {
            error = null;
            try { return JsonUtility.FromJson<AssetSidecar>(File.ReadAllText(absolutePath)); }
            catch (Exception e) { error = e.Message; return null; }
        }
    }

    /// <summary>Runs Blender in background mode for one generation script, with a progress bar, a timeout and a console log file.</summary>
    public static class BlenderRunner
    {
        public class Result { public bool started; public int exitCode = -1; public bool timedOut; public string logFile; public string output; public string error; }

        public static Result Run(string scriptName, string scriptArgs, int timeoutSeconds)
        {
            var r = new Result();
            string blender, source;
            if (!PipelinePaths.TryResolveBlender(out blender, out source))
            {
                r.error = "Blender was not found. Use Tools > Infinity Forge > Assets > Pipeline > Set Blender path, set the IF_BLENDER environment variable, " +
                          "or create SourceAssets/blender_path.local.txt containing the full path to blender.exe.";
                return r;
            }
            string script = PipelinePaths.ScriptPath(scriptName);
            if (!File.Exists(script)) { r.error = "Script not found: " + script; return r; }

            Directory.CreateDirectory(PipelinePaths.LogsDir);
            r.logFile = Path.Combine(PipelinePaths.LogsDir, "blender_console_" + scriptName + "_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
            string args = "-b --factory-startup --python-exit-code 2 --python \"" + script + "\" -- --project-root \"" + PipelinePaths.ProjectRoot + "\" " + scriptArgs;
            Debug.Log("[AssetPipeline] Blender: " + blender + "  (from " + source + ")\n[AssetPipeline] Arguments: " + args + "\n[AssetPipeline] Console log: " + r.logFile);

            var sb = new StringBuilder();
            var psi = new ProcessStartInfo(blender, args)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = PipelinePaths.ProjectRoot
            };
            try
            {
                using (var p = new Process { StartInfo = psi })
                {
                    p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                    p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine("[stderr] " + e.Data); };
                    p.Start();
                    r.started = true;
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    DateTime end = DateTime.UtcNow.AddSeconds(timeoutSeconds);
                    while (!p.WaitForExit(250))
                    {
                        bool cancel = EditorUtility.DisplayCancelableProgressBar("Infinity Forge asset pipeline", "Blender is running '" + scriptName + "' (this can take a minute)...", 0.5f);
                        if (cancel || DateTime.UtcNow > end)
                        {
                            r.timedOut = !cancel;
                            try { p.Kill(); } catch { }
                            r.error = cancel ? "Cancelled by user." : "Timed out after " + timeoutSeconds + " s; Blender was stopped.";
                            break;
                        }
                    }
                    if (p.HasExited) { p.WaitForExit(); r.exitCode = p.ExitCode; }
                }
            }
            catch (Exception e) { r.error = "Could not start Blender: " + e.Message; }
            finally { EditorUtility.ClearProgressBar(); }

            lock (sb) r.output = sb.ToString();
            try { File.WriteAllText(r.logFile, r.output); } catch { }
            return r;
        }
    }

    public static class Hashing
    {
        /// <summary>Stable FNV-1a hash of a collider list (centre and size rounded to 1 mm).</summary>
        public static int ColliderHash(SidecarCollider[] colliders)
        {
            unchecked
            {
                int h = (int)2166136261;
                if (colliders == null) return h;
                foreach (SidecarCollider c in colliders)
                {
                    if (c == null || c.center == null || c.size == null) continue;
                    for (int i = 0; i < 3; i++)
                    {
                        h = (h ^ Mathf.RoundToInt(c.center[i] * 1000f)) * 16777619;
                        h = (h ^ Mathf.RoundToInt(c.size[i] * 1000f)) * 16777619;
                    }
                }
                return h;
            }
        }
    }
}
#endif
