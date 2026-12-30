#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using InfinityForge.EnvironmentKit;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    public enum Severity { Info, Warning, Error }

    public class ValidationItem
    {
        public Severity severity; public string asset, message;
        public override string ToString() { return "[" + severity.ToString().ToUpperInvariant() + "] " + asset + ": " + message; }
    }

    /// <summary>
    /// Automatic checks of generated assets inside Unity (V2.2): files, import success, materials, bounds (scale/orientation diagnosis),
    /// submesh count, triangle counts, colliders, prefab freshness. Budget violations are WARNINGS (guidelines, not blockers).
    /// Results go to the Console and to Logs/blender/validation_report.txt.
    /// </summary>
    public static class AssetValidator
    {
        private const float SizeTolerance = 0.03f;   // metres

        public class Report
        {
            public List<ValidationItem> items = new List<ValidationItem>();
            public int errors, warnings, assetsChecked;
            public void Add(Severity s, string asset, string msg)
            {
                items.Add(new ValidationItem { severity = s, asset = asset, message = msg });
                if (s == Severity.Error) errors++; else if (s == Severity.Warning) warnings++;
            }
        }

        public static Report ValidateAll()
        {
            var r = new Report();
            List<string> sidecars = PipelinePaths.FindSidecars(false);
            if (sidecars.Count == 0) r.Add(Severity.Warning, "(none)", "No generated assets found under " + PipelinePaths.ModelsRoot + ". Generate the kit first.");
            foreach (string sc in sidecars) ValidateOne(sc, r);
            WriteReport(r, "validation_report");
            return r;
        }

        public static void ValidateOne(string sidecarPath, Report r)
        {
            string err; AssetSidecar s = PipelinePaths.ReadSidecar(sidecarPath, out err);
            string label = Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(sidecarPath));
            r.assetsChecked++;
            if (s == null) { r.Add(Severity.Error, label, "sidecar JSON cannot be read: " + err); return; }
            label = s.name;

            if (s.warnings != null) foreach (string w in s.warnings) r.Add(Severity.Warning, label, "from Blender: " + w);
            if (s.geometry != null && (s.geometry.degenerateFaces > 0 || s.geometry.looseVerts > 0)) r.Add(Severity.Error, label, "invalid geometry reported by the generator (degenerate faces / loose vertices)");
            if (s.geometry != null && s.geometry.openEdges > 0) r.Add(Severity.Warning, label, s.geometry.openEdges + " open (boundary) edges: mesh is not watertight");

            if (!File.Exists(PipelinePaths.Abs(s.fbx))) { r.Add(Severity.Error, label, "FBX missing: " + s.fbx); return; }
            if (!File.Exists(PipelinePaths.Abs(s.blend))) r.Add(Severity.Warning, label, "source .blend missing: " + s.blend + " (commit it to Git LFS)");

            var mi = AssetImporter.GetAtPath(s.fbx) as ModelImporter;
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(s.fbx);
            if (mi == null || model == null) { r.Add(Severity.Error, label, "Unity failed to import the FBX (check the Console for importer errors): " + s.fbx); return; }
            if (Mathf.Abs(mi.globalScale - 1f) > 1e-4f || !mi.useFileScale) r.Add(Severity.Warning, label, "import scale differs from the standard (Global Scale 1, Use File Scale ON). Pipeline importer should enforce this; reimport.");

            // materials
            if (s.materials == null || s.materials.Length == 0) r.Add(Severity.Error, label, "sidecar lists no materials");
            else foreach (string m in s.materials)
                    if (AssetDatabase.LoadAssetAtPath<Material>(EnvMaterialLibrary.PathFor(m)) == null)
                        r.Add(Severity.Warning, label, "shared material missing: " + EnvMaterialLibrary.PathFor(m) + " (created when prefabs are built)");

            // mesh data
            int tris = 0, subMeshes = 0;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                subMeshes += mf.sharedMesh.subMeshCount;
                try { for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) tris += (int)(mf.sharedMesh.GetIndexCount(i) / 3); } catch (Exception) { tris = -1; }
            }
            if (tris < 0) r.Add(Severity.Info, label, "triangle count could not be read from the imported mesh");
            else
            {
                if (tris != s.tris) r.Add(Severity.Warning, label, "imported triangles " + tris + " differ from the sidecar value " + s.tris + " (the exporter or importer changed the mesh)");
                if (s.budget != null && s.budget.Length == 2 && tris > s.budget[1]) r.Add(Severity.Warning, label, "triangles " + tris + " exceed the budget maximum " + s.budget[1] + " (guideline; allowed with a reason)");
            }
            bool multiPart = s.parts != null && s.parts.Length > 0;
            if (multiPart) CheckParts(label, model, s, r);
            else if (s.materials != null && subMeshes != s.materials.Length) r.Add(Severity.Warning, label, "submesh count " + subMeshes + " differs from material count " + s.materials.Length + " (material slots may be assigned in the wrong order)");

            // bounds -> scale / orientation diagnosis
            Bounds b;
            if (TryModelBounds(model, out b) && s.size != null && s.size.Length == 3 && s.boundsCenter != null && s.boundsCenter.Length == 3)
            {
                Vector3 exp = new Vector3(s.size[0], s.size[1], s.size[2]);
                Vector3 expC = new Vector3(s.boundsCenter[0], s.boundsCenter[1], s.boundsCenter[2]);
                Diagnose(label, b, exp, expC, r);
            }
            else r.Add(Severity.Info, label, "bounds could not be compared");

            // V6-V8 collision classes (decorative / low / solid) must match what the generator tagged
            if (s.tags != null && s.colliders != null)
            {
                bool decorative = Array.IndexOf(s.tags, "decorative") >= 0, low = Array.IndexOf(s.tags, "low") >= 0, solid = Array.IndexOf(s.tags, "blocks-chest-projectiles") >= 0;
                if (decorative && s.colliders.Length > 0) r.Add(Severity.Error, label, "tagged decorative but defines colliders");
                if (low && s.chestBandBlocked) r.Add(Severity.Warning, label, "tagged low (projectiles pass over) but its colliders reach the 1.0 m projectile band");
                if (solid && !s.chestBandBlocked) r.Add(Severity.Warning, label, "tagged as blocking projectiles but its colliders do not reach the 1.0 m projectile band");
                if (Array.IndexOf(s.tags, "visual-only") >= 0 && s.colliders.Length > 0) r.Add(Severity.Error, label, "visual-only asset must not have colliders");
            }

            // colliders and prefab
            if (s.nav != null && s.nav.blocksMovement && (s.colliders == null || s.colliders.Length == 0)) r.Add(Severity.Error, label, "blocks movement but has no colliders in the sidecar");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(s.prefab);
            if (prefab == null) { r.Add(Severity.Info, label, "no prefab yet (run: Build missing prefabs)"); return; }
            GeneratedAssetInfo info = prefab.GetComponent<GeneratedAssetInfo>();
            if (info == null) { r.Add(Severity.Info, label, "prefab has no GeneratedAssetInfo (hand-made prefab, not managed by the pipeline)"); return; }
            BoxCollider[] bcs = prefab.GetComponents<BoxCollider>();
            int expectCount = s.colliders != null ? s.colliders.Length : 0;
            if (bcs.Length != expectCount) r.Add(Severity.Warning, label, "prefab has " + bcs.Length + " colliders, sidecar defines " + expectCount + ": prefab is out of date");
            else if (info.colliderSpecHash != Hashing.ColliderHash(s.colliders)) r.Add(Severity.Warning, label, "prefab colliders differ from the sidecar (collider hash mismatch): prefab is out of date or was edited");
            if (s.attachments != null)
                foreach (SidecarAttachment a in s.attachments)
                {
                    Transform at = prefab.transform.Find(a.name);
                    if (at == null) r.Add(Severity.Warning, label, "prefab is missing attachment point " + a.name + " (rebuild the prefab)");
                    else if (a.pos != null && a.pos.Length == 3 && (at.localPosition - new Vector3(a.pos[0], a.pos[1], a.pos[2])).magnitude > 0.01f)
                        r.Add(Severity.Warning, label, "attachment " + a.name + " differs from the sidecar position (prefab edited or out of date)");
                }
            if (info.maintenance == AssetMaintenance.ManuallyMaintained) r.Add(Severity.Info, label, "prefab is ManuallyMaintained (pipeline will not touch it)");
            Bounds pb;
            if (bcs.Length > 0 && ColliderBounds(bcs, out pb) && s.size != null)
            {
                // colliders should sit inside the visual extents (small tolerance)
                Bounds visual = b; visual.Expand(0.05f);
                if (!visual.Contains(pb.min) || !visual.Contains(pb.max)) r.Add(Severity.Warning, label, "colliders extend outside the visual mesh bounds");
            }
        }

        /// <summary>Multi-part assets (V2.3): every part exists, sits at its pivot, has no baked rotation/scale, and has one submesh per material.</summary>
        public static void CheckParts(string label, GameObject model, AssetSidecar s, Report r)
        {
            GameObject inst = null;
            try
            {
                inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity;
                foreach (SidecarPart p in s.parts)
                {
                    Transform t = FindDeep(inst.transform, p.name);
                    if (t == null) { r.Add(Severity.Error, label, "part '" + p.name + "' not found in the imported FBX"); continue; }
                    if (p.pivot != null && p.pivot.Length == 3)
                    {
                        Vector3 expected = new Vector3(p.pivot[0], p.pivot[1], p.pivot[2]);
                        if ((t.position - expected).magnitude > 0.02f)
                            r.Add(Severity.Error, label, "part '" + p.name + "' origin is at " + V(t.position) + " but its pivot should be " + V(expected) + " (axis conversion / pivot export problem; animation would rotate about the wrong point)");
                    }
                    if (Quaternion.Angle(t.rotation, Quaternion.identity) > 1f)
                        r.Add(Severity.Error, label, "part '" + p.name + "' has an imported rotation of " + V(t.eulerAngles) + " (expected none): limb swing axes would be wrong");
                    if ((t.lossyScale - Vector3.one).magnitude > 0.01f)
                        r.Add(Severity.Error, label, "part '" + p.name + "' has an imported scale of " + V(t.lossyScale) + " (expected 1)");
                    MeshFilter mf = t.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) { r.Add(Severity.Error, label, "part '" + p.name + "' has no mesh"); continue; }
                    if (p.materials != null && mf.sharedMesh.subMeshCount != p.materials.Length)
                        r.Add(Severity.Warning, label, "part '" + p.name + "': " + mf.sharedMesh.subMeshCount + " submeshes but " + (p.materials != null ? p.materials.Length : 0) + " materials in the sidecar");
                }
            }
            catch (Exception e) { r.Add(Severity.Warning, label, "part check could not run: " + e.Message); }
            finally { if (inst != null) UnityEngine.Object.DestroyImmediate(inst); }
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { Transform f = FindDeep(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        private static void Diagnose(string label, Bounds b, Vector3 expSize, Vector3 expCenter, Report r)
        {
            Vector3 size = b.size;
            if ((size - expSize).magnitude <= SizeTolerance * 1.7f && (b.center - expCenter).magnitude <= SizeTolerance * 1.7f) return;

            float ratio = size.y > 0.0001f && expSize.y > 0.0001f ? size.y / expSize.y : 0f;
            if (Mathf.Abs(ratio - 100f) < 5f) r.Add(Severity.Error, label, "imported 100x too large: FBX unit scale mismatch (centimetres). Check the exporter's unit/scale settings in SourceAssets/Blender/pipeline_config.json.");
            else if (Mathf.Abs(ratio - 0.01f) < 0.0005f) r.Add(Severity.Error, label, "imported 100x too small: FBX unit scale mismatch. Check the exporter's unit/scale settings.");
            else if (Mathf.Abs(ratio - 1f) < 0.02f)
            {
                Vector3 swapXZ = new Vector3(expSize.z, expSize.y, expSize.x);
                if ((size - swapXZ).magnitude < SizeTolerance * 1.7f && (expSize - swapXZ).magnitude > SizeTolerance) r.Add(Severity.Error, label, "rotated 90 degrees about Y (length runs along Z instead of X): axis_forward/axis_up in pipeline_config.json do not match.");
                else if (Mathf.Abs(size.x - expSize.x) < SizeTolerance && Mathf.Abs(size.z - expSize.z) < SizeTolerance && Mathf.Abs(b.center.x + expCenter.x) < SizeTolerance * 2f && Mathf.Abs(b.center.z + expCenter.z) < SizeTolerance * 2f && (Mathf.Abs(expCenter.x) > SizeTolerance || Mathf.Abs(expCenter.z) > SizeTolerance)) r.Add(Severity.Error, label, "rotated 180 degrees about Y: flip the sign of axis_forward in pipeline_config.json.");
                else if (Mathf.Abs(size.x - expSize.x) < SizeTolerance && Mathf.Abs(size.z - expSize.z) < SizeTolerance && Mathf.Abs(b.center.z - expCenter.z) > SizeTolerance * 2f && Mathf.Abs(b.center.z + expCenter.z) < SizeTolerance * 2f) r.Add(Severity.Error, label, "mirrored along Z (forward axis flipped): axis_forward setting is wrong.");
                else if (Mathf.Abs(size.x - expSize.x) < SizeTolerance && Mathf.Abs(size.z - expSize.z) < SizeTolerance && Mathf.Abs(b.center.x + expCenter.x) < SizeTolerance * 2f && Mathf.Abs(b.center.x - expCenter.x) > SizeTolerance * 2f) r.Add(Severity.Error, label, "mirrored along X (handedness flipped): x_sign / winding setting is wrong.");
                else if (Mathf.Abs(b.center.y - expCenter.y) > 0.1f && Mathf.Abs(size.y - expSize.y) < SizeTolerance) r.Add(Severity.Warning, label, "pivot offset: centre height " + b.center.y.ToString("0.00") + " vs expected " + expCenter.y.ToString("0.00") + " (pivot should be the base centre).");
                else r.Add(Severity.Warning, label, "size/centre differs from the sidecar: got size " + V(size) + " centre " + V(b.center) + ", expected size " + V(expSize) + " centre " + V(expCenter));
            }
            else r.Add(Severity.Error, label, "size differs from the sidecar by factor " + ratio.ToString("0.###") + ": got " + V(size) + ", expected " + V(expSize));
        }

        private static string V(Vector3 v) { return "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")"; }

        public static bool TryModelBounds(GameObject model, out Bounds bounds)
        {
            bounds = new Bounds();
            GameObject inst = null;
            try
            {
                inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity;
                Renderer[] rs = inst.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return false;
                bounds = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) bounds.Encapsulate(rs[i].bounds);
                return true;
            }
            catch (Exception) { return false; }
            finally { if (inst != null) UnityEngine.Object.DestroyImmediate(inst); }
        }

        private static bool ColliderBounds(BoxCollider[] bcs, out Bounds b)
        {
            b = new Bounds(bcs[0].center, bcs[0].size);
            for (int i = 1; i < bcs.Length; i++) { b.Encapsulate(bcs[i].center - bcs[i].size * 0.5f); b.Encapsulate(bcs[i].center + bcs[i].size * 0.5f); }
            return true;
        }

        public static void WriteReport(Report r, string fileBase)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Infinity Forge asset validation  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("assets checked: " + r.assetsChecked + "   errors: " + r.errors + "   warnings: " + r.warnings);
            sb.AppendLine("(budget violations are warnings; nothing here changes gameplay)");
            sb.AppendLine();
            foreach (ValidationItem i in r.items) sb.AppendLine(i.ToString());
            try { Directory.CreateDirectory(PipelinePaths.LogsDir); File.WriteAllText(Path.Combine(PipelinePaths.LogsDir, fileBase + ".txt"), sb.ToString()); } catch (Exception) { }
        }

        public static void LogReport(Report r, string title)
        {
            foreach (ValidationItem i in r.items)
            {
                if (i.severity == Severity.Error) Debug.LogError("[AssetPipeline] " + i);
                else if (i.severity == Severity.Warning) Debug.LogWarning("[AssetPipeline] " + i);
                else Debug.Log("[AssetPipeline] " + i);
            }
            string summary = "[AssetPipeline] " + title + ": " + r.assetsChecked + " asset(s), " + r.errors + " error(s), " + r.warnings + " warning(s). Full report: Logs/blender/validation_report.txt";
            if (r.errors > 0) Debug.LogError(summary); else Debug.Log(summary);
        }
    }
}
#endif
