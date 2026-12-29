#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using InfinityForge.EnvironmentKit;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>
    /// Builds prefabs from the generated FBX + JSON sidecar (V2.2): root object with simple BoxColliders, the FBX as a nested child with the
    /// shared IF_Env_* materials, a GeneratedAssetInfo component, BatchingStatic. A prefab that already exists is NEVER touched by
    /// "Build missing prefabs". Rebuilding is a separate, explicit, confirmed command that keeps the prefab's GUID (scene references survive),
    /// backs the old prefab up outside Assets, and skips prefabs marked ManuallyMaintained.
    /// </summary>
    public static class KitPrefabBuilder
    {
        public class Summary { public int built, kept, failed, rebuilt, skippedManual; public List<string> messages = new List<string>(); }

        public static Summary BuildMissing()
        {
            var s = new Summary();
            foreach (string sc in PipelinePaths.FindSidecars(false))
            {
                string err; AssetSidecar side = PipelinePaths.ReadSidecar(sc, out err);
                if (side == null) { s.failed++; s.messages.Add("ERROR cannot read sidecar " + sc + ": " + err); continue; }
                if (AssetDatabase.LoadAssetAtPath<GameObject>(side.prefab) != null) { s.kept++; continue; }
                string msg;
                if (Build(side, false, out msg)) s.built++; else s.failed++;
                s.messages.Add(msg);
            }
            AssetDatabase.SaveAssets();
            return s;
        }

        public static Summary RebuildSelected(Object[] selection)
        {
            var s = new Summary();
            string backupDir = Path.Combine(PipelinePaths.ProjectRoot, "Logs", "prefab_backups", System.DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            foreach (Object o in selection)
            {
                string path = AssetDatabase.GetAssetPath(o);
                if (!path.EndsWith(".prefab")) continue;
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                GeneratedAssetInfo info = prefab != null ? prefab.GetComponent<GeneratedAssetInfo>() : null;
                if (info == null) { s.messages.Add("SKIP " + path + ": not a pipeline prefab (no GeneratedAssetInfo)."); continue; }
                if (info.maintenance == AssetMaintenance.ManuallyMaintained) { s.skippedManual++; s.messages.Add("SKIP " + path + ": marked ManuallyMaintained."); continue; }
                string sidecarPath = PipelinePaths.Abs(PipelinePaths.ModelsRoot + "/" + Categories(info.assetName) + "/" + info.assetName + ".asset.json");
                string err; AssetSidecar side = File.Exists(sidecarPath) ? PipelinePaths.ReadSidecar(sidecarPath, out err) : null;
                if (side == null) { s.failed++; s.messages.Add("ERROR " + path + ": sidecar not found for " + info.assetName); continue; }
                Directory.CreateDirectory(backupDir);
                File.Copy(PipelinePaths.Abs(path), Path.Combine(backupDir, Path.GetFileName(path)), true);
                string msg;
                if (Build(side, true, out msg)) s.rebuilt++; else s.failed++;
                s.messages.Add(msg + "  (backup: " + PipelinePaths.ToProjectRelative(backupDir) + ")");
            }
            AssetDatabase.SaveAssets();
            return s;
        }

        private static string Categories(string assetName) { int i = assetName.IndexOf('_'); return i > 0 ? assetName.Substring(0, i) : "Env"; }

        private static bool Build(AssetSidecar side, bool overwriteInPlace, out string message)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(side.fbx);
            if (model == null) { message = "ERROR " + side.name + ": FBX not imported: " + side.fbx; return false; }

            Directory.CreateDirectory(Path.GetDirectoryName(PipelinePaths.Abs(side.prefab)));
            GameObject root = overwriteInPlace ? PrefabUtility.LoadPrefabContents(side.prefab) : new GameObject(side.name);
            try
            {
                if (overwriteInPlace)
                {
                    for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                    foreach (BoxCollider bc in root.GetComponents<BoxCollider>()) Object.DestroyImmediate(bc);
                }

                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                visual.name = "Model";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;
                bool isCharacter = side.tags != null && (System.Array.IndexOf(side.tags, "character") >= 0 || System.Array.IndexOf(side.tags, "weapon") >= 0);   // characters and held weapons move: never static
                GameObjectUtility.SetStaticEditorFlags(visual, isCharacter ? 0 : StaticEditorFlags.BatchingStatic);

                foreach (MeshRenderer mr in visual.GetComponentsInChildren<MeshRenderer>())
                {
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    int slots = mf != null && mf.sharedMesh != null ? Mathf.Max(1, mf.sharedMesh.subMeshCount) : 1;
                    string[] roles = side.materials;
                    if (side.parts != null)                                           // multi-part asset: materials are per part (slot order = part's role order)
                        foreach (SidecarPart sp in side.parts)
                            if (sp.name == mr.gameObject.name && sp.materials != null && sp.materials.Length > 0) { roles = sp.materials; break; }
                    var mats = new Material[slots];
                    for (int i = 0; i < slots; i++)
                    {
                        string role = (roles != null && i < roles.Length) ? roles[i] : "IF_Env_Stone";
                        bool created; mats[i] = EnvMaterialLibrary.Get(role, out created);
                    }
                    mr.sharedMaterials = mats;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }

                if (side.attachments != null)                                         // ATT_* empties from the sidecar (authoritative; FBX empties are not relied on)
                    foreach (SidecarAttachment a in side.attachments)
                    {
                        if (a.pos == null || a.pos.Length != 3) continue;
                        var att = new GameObject(a.name);
                        att.transform.SetParent(root.transform, false);
                        att.transform.localPosition = new Vector3(a.pos[0], a.pos[1], a.pos[2]);
                    }

                if (side.tags != null && System.Array.IndexOf(side.tags, "procedural-animation") >= 0)
                    CharacterRigBuilder.Configure(root, visual, side);

                if (side.colliders != null)
                    foreach (SidecarCollider c in side.colliders)
                    {
                        if (c.type != "box" || c.center == null || c.size == null) continue;
                        var bc = root.AddComponent<BoxCollider>();
                        bc.center = new Vector3(c.center[0], c.center[1], c.center[2]);
                        bc.size = new Vector3(c.size[0], c.size[1], c.size[2]);
                    }

                GeneratedAssetInfo info = root.GetComponent<GeneratedAssetInfo>();
                if (info == null) info = root.AddComponent<GeneratedAssetInfo>();
                info.assetId = side.id;
                info.assetName = side.name;
                info.triangles = side.tris;
                info.size = side.size != null && side.size.Length == 3 ? new Vector3(side.size[0], side.size[1], side.size[2]) : Vector3.zero;
                info.materials = side.materials;
                info.colliderSpecHash = Hashing.ColliderHash(side.colliders);
                info.blocksMovement = side.nav != null && side.nav.blocksMovement;
                info.blocksChestBand = side.chestBandBlocked;
                if (!overwriteInPlace) info.maintenance = AssetMaintenance.Generated;
                GameObjectUtility.SetStaticEditorFlags(root, isCharacter ? 0 : StaticEditorFlags.BatchingStatic);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, side.prefab);
                message = (saved != null ? (overwriteInPlace ? "REBUILT " : "BUILT ") : "ERROR saving ") + side.prefab;
                return saved != null;
            }
            finally
            {
                if (overwriteInPlace) PrefabUtility.UnloadPrefabContents(root); else Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
