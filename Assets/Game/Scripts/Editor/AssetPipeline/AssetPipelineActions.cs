#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>The pipeline operations behind the menu items and the window (V2.2).</summary>
    public static class AssetPipelineActions
    {
        private static readonly Vector3 SmokeExpectedSize = new Vector3(1.25f, 1.0f, 1.4f);
        private static readonly Vector3 SmokeExpectedCenter = new Vector3(0.125f, 0.5f, 0.2f);

        // ------------------------------------------------------------------ smoke test

        public static void RunSmokeTest()
        {
            TryDelete(PipelinePaths.SmokePassedFile);   // a stale pass must never unlock generation
            BlenderRunner.Result r = BlenderRunner.Run("smoke_test", "", 180);
            if (!ReportRun("Smoke test (Blender part)", r)) { WriteSmokeResult(false, "Blender part failed"); return; }
            ValidateSmokeResult();
        }

        public static void ValidateSmokeResult()
        {
            var problems = new StringBuilder();
            string sidecarPath = PipelinePaths.Abs(PipelinePaths.SmokeFolder + "/Smoke_Marker.asset.json");
            if (!File.Exists(sidecarPath) || !File.Exists(PipelinePaths.Abs(PipelinePaths.SmokeFbx)))
            {
                Fail("Smoke_Marker.fbx / sidecar not found. Run the Blender part first (menu '1 Run smoke test' or SourceAssets\\smoke_test.ps1).");
                return;
            }
            AssetDatabase.ImportAsset(PipelinePaths.SmokeFbx, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            string err; AssetSidecar side = PipelinePaths.ReadSidecar(sidecarPath, out err);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(PipelinePaths.SmokeFbx);
            if (model == null) { Fail("Unity could not import the smoke FBX. See the Console for importer errors."); return; }

            Bounds b;
            if (!AssetValidator.TryModelBounds(model, out b)) { Fail("The imported smoke model has no renderers."); return; }
            Vector3 size = b.size, center = b.center;
            Debug.Log("[AssetPipeline] Smoke marker imported: size " + size.ToString("F3") + " centre " + center.ToString("F3") + "   expected size " + SmokeExpectedSize.ToString("F3") + " centre " + SmokeExpectedCenter.ToString("F3"));

            // Scale
            float ratio = size.y / SmokeExpectedSize.y;
            if (Mathf.Abs(ratio - 1f) > 0.02f)
                problems.AppendLine("SCALE: height is " + size.y.ToString("0.###") + " m instead of 1.0 m (factor " + ratio.ToString("0.###") + "). " +
                    (Mathf.Abs(ratio - 100f) < 5f ? "Looks like a centimetre/metre unit mismatch: adjust apply_scale_options / global_scale in SourceAssets/Blender/pipeline_config.json." : "Check the export scale settings."));
            // Orientation: the nose is at +Z and the ear at +X, so the box centre must be at (+0.125, 0.5, +0.2)
            if (Mathf.Abs(size.x - SmokeExpectedSize.x) > 0.03f || Mathf.Abs(size.z - SmokeExpectedSize.z) > 0.03f)
            {
                if (Mathf.Abs(size.x - SmokeExpectedSize.z) < 0.03f && Mathf.Abs(size.z - SmokeExpectedSize.x) < 0.03f)
                    problems.AppendLine("ORIENTATION: rotated 90 degrees about Y. Change axis_forward / axis_up in pipeline_config.json.");
                else problems.AppendLine("SIZE: X/Z extents " + size.x.ToString("0.###") + " / " + size.z.ToString("0.###") + " differ from 1.25 / 1.4.");
            }
            else
            {
                if (center.z < 0f && center.x < 0f) problems.AppendLine("ORIENTATION: rotated 180 degrees about Y (nose points to -Z and ear to -X). Flip the sign of axis_forward in SourceAssets/Blender/pipeline_config.json ('-Z' <-> 'Z').");
                else if (center.z < 0f) problems.AppendLine("ORIENTATION: forward is flipped (the nose points to -Z) but X is correct. Check axis_forward / winding handling.");
                else if (center.x < 0f) problems.AppendLine("HANDEDNESS: mirrored in X (the ear points to -X). Change x_sign / winding handling.");
                if (Mathf.Abs(center.y - SmokeExpectedCenter.y) > 0.05f) problems.AppendLine("PIVOT/UP: vertical centre " + center.y.ToString("0.###") + " instead of 0.5 (pivot should be the base centre; check axis_up).");
            }

            // Winding / normals: triangle front faces must agree with the imported normals
            Mesh mesh = null;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) { mesh = mf.sharedMesh; break; }
            if (mesh != null && mesh.isReadable)
            {
                Vector3[] v = mesh.vertices, n = mesh.normals; int agree = 0, total = 0;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    int[] idx = mesh.GetTriangles(sm);
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        Vector3 gn = Vector3.Cross(v[idx[i + 1]] - v[idx[i]], v[idx[i + 2]] - v[idx[i]]);
                        Vector3 nn = n.Length == v.Length ? n[idx[i]] + n[idx[i + 1]] + n[idx[i + 2]] : gn;
                        total++; if (Vector3.Dot(gn, nn) > 0f) agree++;
                    }
                }
                if (total > 0 && agree < total) problems.AppendLine("WINDING: " + (total - agree) + " of " + total + " triangles face against their normals (inside-out faces). Check the winding reversal in lib/if_bpy.py.");
                // Absolute outward check: signed volume of the mesh (divergence theorem). Positive = faces point outward, negative = inside-out.
                // Expected for the smoke marker: cube 1.0 + nose 0.036 + ear 0.0225 = 1.0585 m^3 (overlap does not matter, volumes just add).
                double vol = 0;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    int[] idx = mesh.GetTriangles(sm);
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                        vol += Vector3.Dot(v[idx[i]], Vector3.Cross(v[idx[i + 1]], v[idx[i + 2]])) / 6.0;
                }
                Debug.Log("[AssetPipeline] Smoke marker signed volume " + vol.ToString("0.0000") + " m^3 (expected +1.0585 when faces point outward).");
                if (vol < 0) problems.AppendLine("WINDING: the mesh is inside-out (signed volume " + vol.ToString("0.000") + "). Toggle the winding reversal in lib/if_bpy.py (_to_blender) or x_sign.");
                else if (Math.Abs(vol - 1.0585) > 0.06) problems.AppendLine("WINDING/GEOMETRY: signed volume " + vol.ToString("0.000") + " instead of 1.0585: some faces are inverted or geometry differs.");
            }
            else problems.AppendLine("NOTE: smoke mesh not readable; winding check skipped.");

            // Materials/submeshes
            if (side != null && side.materials != null && mesh != null && mesh.subMeshCount != side.materials.Length)
                problems.AppendLine("MATERIALS: " + mesh.subMeshCount + " submeshes but " + side.materials.Length + " material roles.");

            // Importer settings
            var mi = AssetImporter.GetAtPath(PipelinePaths.SmokeFbx) as ModelImporter;
            if (mi == null || Mathf.Abs(mi.globalScale - 1f) > 1e-4f || mi.materialImportMode != ModelImporterMaterialImportMode.None)
                problems.AppendLine("IMPORT SETTINGS: the pipeline importer did not apply (check GeneratedAssetImporter compiled without errors).");

            string bv = side != null ? side.blenderVersion : "";
            if (problems.Length > 0) { Fail("Smoke test FAILED:\n" + problems); WriteSmokeResult(false, problems.ToString(), bv); }
            else
            {
                WriteSmokeResult(true, "scale, orientation, handedness, winding and import settings verified", bv);
                Debug.Log("[AssetPipeline] SMOKE TEST PASSED (Blender " + bv + "). Full kit generation is now unlocked: Tools > Infinity Forge > Assets > Pipeline > 3 Generate environmental kit.");
                EditorUtility.DisplayDialog("Smoke test passed", "Blender " + bv + " exports with correct scale, orientation and winding.\n\nYou can now generate the environmental kit.", "OK");
            }
        }

        private static void Fail(string message)
        {
            WriteSmokeResult(false, message);
            Debug.LogError("[AssetPipeline] " + message + "\nGeneration of the full kit stays blocked until the smoke test passes.");
        }

        private static void WriteSmokeResult(bool passed, string details, string blenderVersion = "")
        {
            try
            {
                Directory.CreateDirectory(PipelinePaths.LogsDir);
                var res = new SmokeResult { passed = passed, blenderVersion = blenderVersion, checkedUtc = DateTime.UtcNow.ToString("o"), details = details };
                File.WriteAllText(PipelinePaths.SmokePassedFile, JsonUtility.ToJson(res, true));
            }
            catch (Exception e) { Debug.LogWarning("[AssetPipeline] could not write the smoke result file: " + e.Message); }
        }

        public static bool SmokePassed(out string info)
        {
            info = "smoke test not run yet";
            try
            {
                if (!File.Exists(PipelinePaths.SmokePassedFile)) return false;
                SmokeResult r = JsonUtility.FromJson<SmokeResult>(File.ReadAllText(PipelinePaths.SmokePassedFile));
                info = r.passed ? "PASSED (Blender " + r.blenderVersion + ", " + r.checkedUtc + ")" : "FAILED: " + r.details;
                return r.passed;
            }
            catch (Exception e) { info = "unreadable smoke result: " + e.Message; return false; }
        }

        // ------------------------------------------------------------------ generation

        /// <param name="assets">comma separated asset names, empty = whole kit.</param>
        public static void GenerateKit(string assets, bool force, bool exportFromBlend)
        {
            string info;
            if (!SmokePassed(out info))
            {
                EditorUtility.DisplayDialog("Smoke test first", "Full generation is blocked until the pipeline smoke test has passed.\n\nStatus: " + info +
                    "\n\nRun: Tools > Infinity Forge > Assets > Pipeline > 1 Run smoke test.", "OK");
                return;
            }
            var args = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(assets)) args.Append("--assets \"" + assets.Replace(" ", "") + "\" ");
            if (force) args.Append("--force ");
            if (exportFromBlend) args.Append("--export-from-blend ");
            BlenderRunner.Result r = BlenderRunner.Run("env_kit", args.ToString(), 900);
            bool ok = ReportRun("Environmental kit generation", r);
            LogKitReport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!ok) { Debug.LogError("[AssetPipeline] Generation reported errors. Assets that failed keep their previous files. See Logs/blender/env_kit_latest.json"); }
            BuildPrefabsAndValidate();
        }

        public static void BuildPrefabsAndValidate()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (string sc in PipelinePaths.FindSidecars(false))
            {
                string e; AssetSidecar s = PipelinePaths.ReadSidecar(sc, out e);
                if (s != null && s.materials != null) foreach (string m in s.materials) names.Add(m);
            }
            int mats = EnvMaterialLibrary.EnsureAll(names);
            KitPrefabBuilder.Summary sum = KitPrefabBuilder.BuildMissing();
            foreach (string m in sum.messages) { if (m.StartsWith("ERROR")) Debug.LogError("[AssetPipeline] " + m); else Debug.Log("[AssetPipeline] " + m); }
            Debug.Log("[AssetPipeline] Materials created: " + mats + ". Prefabs built: " + sum.built + ", kept (already existed, untouched): " + sum.kept + ", failed: " + sum.failed + ".");
            ValidateAll();
        }

        public static void ValidateAll()
        {
            AssetValidator.Report rep = AssetValidator.ValidateAll();
            AssetValidator.LogReport(rep, "Validation");
        }

        public static void RebuildSelectedPrefabs()
        {
            if (Selection.objects.Length == 0) { EditorUtility.DisplayDialog("Rebuild prefab", "Select one or more kit prefabs in the Project window first.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("Rebuild prefab(s) from generated data",
                "This REPLACES the selected prefab(s) with a fresh build from the FBX and sidecar (any manual changes inside them are lost).\n\n" +
                "The prefab keeps its GUID, so scene references survive. A copy of each old prefab is saved to Logs/prefab_backups. " +
                "Prefabs marked ManuallyMaintained are skipped.", "Rebuild", "Cancel")) return;
            KitPrefabBuilder.Summary s = KitPrefabBuilder.RebuildSelected(Selection.objects);
            foreach (string m in s.messages) Debug.Log("[AssetPipeline] " + m);
            Debug.Log("[AssetPipeline] Rebuilt: " + s.rebuilt + ", skipped (manual): " + s.skippedManual + ", failed: " + s.failed);
            ValidateAll();
        }

        // ------------------------------------------------------------------ helpers

        private static bool ReportRun(string title, BlenderRunner.Result r)
        {
            if (!r.started || r.error != null && r.exitCode == -1)
            {
                Debug.LogError("[AssetPipeline] " + title + ": " + r.error);
                return false;
            }
            string tail = r.output != null && r.output.Length > 3000 ? "..." + r.output.Substring(r.output.Length - 3000) : r.output;
            if (r.exitCode != 0)
            {
                Debug.LogError("[AssetPipeline] " + title + " FAILED (exit code " + r.exitCode + "). Full log: " + r.logFile + "\n" + tail);
                return false;
            }
            Debug.Log("[AssetPipeline] " + title + ": Blender finished OK. Log: " + r.logFile);
            return true;
        }

        private static void LogKitReport()
        {
            string f = Path.Combine(PipelinePaths.LogsDir, "env_kit_latest.json");
            if (File.Exists(f)) Debug.Log("[AssetPipeline] Generation report (per asset OK / SKIPPED_MANUAL / ERROR): " + f);
        }

        private static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch (Exception) { } }
    }
}
#endif
