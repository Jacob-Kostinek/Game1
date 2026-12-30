#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using InfinityForge.EnvironmentKit;
using InfinityForge.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// V6-V8 editor tool: turns the production Arena into the Grasslands dimension. Deterministic and repeatable: it removes its own
    /// "Environment_Grasslands" root and rebuilds it from <see cref="GrasslandsLayout"/>, so running it twice gives the same scene.
    /// It never touches the Player, EnemySpawner config, loot, UI or any gameplay object; it only re-materials the Floor, places scenery,
    /// and assigns the Grasslands EnvironmentDefinition (visual profile, ambient particles, wind).
    /// Menu: Tools/Infinity Forge/Environment/...
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GrasslandsArenaBuilder
    {
        private const string ArenaScenePath = "Assets/Game/Scenes/Arena.unity";
        private const string KitFolder = "Assets/Game/Prefabs/Environment/";
        private const string DefinitionFolder = "Assets/Game/Data/Environment";
        private const string GrasslandsDefinitionPath = DefinitionFolder + "/Env_Grasslands.asset";
        private const string FacilityDefinitionPath = DefinitionFolder + "/Env_ShootingRange.asset";
        private const string ArenaDefinitionPath = DefinitionFolder + "/Arena_Grasslands.asset";
        private const string RootName = "Environment_Grasslands";

        [MenuItem("Tools/Infinity Forge/Environment/Create environment definitions (Grasslands, Shooting Range)")]
        public static void CreateDefinitions()
        {
            EnsureDefinitions();
            Debug.Log("[V6-V8] Environment definitions are in " + DefinitionFolder + ".");
        }

        [MenuItem("Tools/Infinity Forge/Environment/Build Grasslands arena (V6)")]
        public static void BuildArena()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[V6] Leave Play Mode first."); return; }
            if (SceneManager.GetActiveScene().path != ArenaScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            }

            EnvironmentDefinition def = EnsureDefinitions();
            ArenaDefinition arena = EnsureArenaDefinition();
            ArenaSpec spec = ArenaSpec.FromDefinition(arena);
            List<Placement> layout = GrasslandsLayout.Generate(spec);
            List<string> problems = GrasslandsLayout.Validate(layout, spec);
            if (problems.Count > 0)
            {
                Debug.LogError("[V6] The Grasslands layout fails its own checks, nothing was built:\n" + string.Join("\n", problems));
                return;
            }

            // all prefabs must exist (Blender kit generated + 'Build missing prefabs' run)
            var missing = new List<string>();
            var seen = new HashSet<string>();
            for (int i = 0; i < layout.Count; i++)
            {
                if (!seen.Add(layout[i].id)) continue;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + layout[i].id + ".prefab") == null) missing.Add(layout[i].id);
            }
            if (missing.Count > 0)
            {
                Debug.LogError("[V6] Missing environment prefabs (run Tools > Infinity Forge > Assets > Pipeline > 3f Generate Grasslands kit, then 4 Build missing prefabs): " + string.Join(", ", missing));
                return;
            }

            // remove an earlier build
            GameObject old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Grasslands arena");
            var envRoot = root.AddComponent<EnvironmentRoot>();
            envRoot.definition = def;
            envRoot.arena = arena;
            root.AddComponent<DecorCuller>();

            var sections = new Dictionary<string, Transform>();
            var warnings = new StringBuilder();
            int count = 0, mismatches = 0, collisionOverrides = 0, collisionAdded = 0;
            for (int i = 0; i < layout.Count; i++)
            {
                Placement p = layout[i];
                Transform parent;
                if (!sections.TryGetValue(p.section, out parent))
                {
                    var sg = new GameObject(p.section);
                    sg.transform.SetParent(root.transform, false);
                    parent = sg.transform;
                    sections[p.section] = parent;
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder + p.id + ".prefab");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.position = p.pos + new Vector3(arena.center.x, 0f, arena.center.y);
                go.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);
                go.transform.localScale = Vector3.one * p.scale;
                count++;

                var info = prefab.GetComponent<GeneratedAssetInfo>();
                if (info != null && (int)info.collisionClass != (int)p.cls)
                {
                    if (p.cls == PlaceClass.Decorative)
                    {
                        // revised collision rules: small rocks and stumps are decoration. An older prefab may still carry a collider: switch it off on this instance.
                        foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                        collisionOverrides++;
                    }
                    else if (info.collisionClass == EnvCollisionClass.Decorative)
                    {
                        // an older prefab generated while this piece was decoration has no collider: give this instance a simple one (a fresh prefab build makes it unnecessary)
                        if (go.GetComponentInChildren<Collider>(true) == null)
                        {
                            var cap = go.AddComponent<CapsuleCollider>();
                            float local = Mathf.Max(0.2f, p.radius / Mathf.Max(0.01f, p.scale) * 0.5f);
                            float height = p.cls == PlaceClass.Solid ? 2.0f : 0.8f;
                            cap.radius = local; cap.height = Mathf.Max(height, local * 2f); cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
                            collisionAdded++;
                        }
                    }
                    else
                    {
                        mismatches++;
                        warnings.AppendLine("  " + p.id + ": prefab class " + info.collisionClass + " but the layout assumes " + p.cls);
                    }
                }
            }

            // the floor: resized to the arena (same collider), grass material
            GameObject floor = GameObject.Find("Floor");
            if (floor != null)
            {
                FitFloor(floor, arena);
                Material grass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Visual/IF_Env_GrassDark.mat");
                if (grass != null) { Undo.RecordObject(floor.GetComponent<Renderer>(), "Grasslands floor"); floor.GetComponent<Renderer>().sharedMaterial = grass; }
                else Debug.LogWarning("[V6] Material IF_Env_GrassDark not found (build the kit prefabs first); the Floor keeps its current material.");
                BuildOuterGround(root.transform, arena, grass);
            }

            PlaceGameplayObjects(arena);

            // visual profile of the dimension (same SceneVisuals component, Faceted Natural)
            SceneVisuals visuals = Object.FindAnyObjectByType<SceneVisuals>();
            if (visuals != null && def.visualProfile != null)
            {
                var so = new SerializedObject(visuals);
                var prop = so.FindProperty("profile");
                if (prop != null) { prop.objectReferenceValue = def.visualProfile; so.ApplyModifiedPropertiesWithoutUndo(); }
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[V6] Grasslands arena built: " + count + " pieces in " + sections.Count + " sections, arena " + arena.halfWidth * 2f + " x " + arena.halfDepth * 2f + " m, open combat space " +
                      (GrasslandsLayout.OpenFraction(layout, spec) * 100f).ToString("0.0") + "%. " + collisionOverrides + " collider(s) of older prefabs switched off, " + collisionAdded + " simple collider(s) added to pieces of older prefabs that now block. Scene saved." +
                      (mismatches > 0 ? "\nCollision-class warnings (" + mismatches + "):\n" + warnings : ""));
        }

        [MenuItem("Tools/Infinity Forge/Environment/Remove Grasslands arena")]
        public static void RemoveArena()
        {
            if (SceneManager.GetActiveScene().path != ArenaScenePath) { Debug.LogWarning("[V6] Open the Arena scene first."); return; }
            GameObject old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[V6] Grasslands arena removed (the Floor material was not changed back).");
        }

        [MenuItem("Tools/Infinity Forge/Environment/Validate Grasslands layout")]
        public static void ValidateLayout()
        {
            ArenaSpec spec = ArenaSpec.FromDefinition(EnsureArenaDefinition());
            List<Placement> layout = GrasslandsLayout.Generate(spec);
            List<string> problems = GrasslandsLayout.Validate(layout, spec);
            Debug.Log(problems.Count == 0
                ? "[V6] Grasslands layout: all checks passed (" + layout.Count + " pieces, open combat space " + (GrasslandsLayout.OpenFraction(layout, spec) * 100f).ToString("0.0") + "%)."
                : "[V6] Grasslands layout problems:\n" + string.Join("\n", problems));
        }

        /// <summary>A big non-colliding ground plane under and around the arena, so the scenery beyond the boundary stands on grass.</summary>
        private static void BuildOuterGround(Transform parent, ArenaDefinition arena, Material grass)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "OuterGround";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(arena.center.x, -0.04f, arena.center.y);
            go.transform.localScale = new Vector3((arena.halfWidth + 45f) * 2f / 10f, 1f, (arena.halfDepth + 45f) * 2f / 10f);   // arena plus 45 m on every side
            if (grass != null) go.GetComponent<Renderer>().sharedMaterial = grass;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        /// <summary>Scales and centres the existing Floor so it covers exactly the arena rectangle (its mesh collider scales with it).</summary>
        private static void FitFloor(GameObject floor, ArenaDefinition arena)
        {
            var filter = floor.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) { Debug.LogWarning("[V6] The Floor has no mesh; it was not resized."); return; }
            Vector3 mesh = filter.sharedMesh.bounds.size;
            if (mesh.x < 0.0001f || mesh.z < 0.0001f) return;
            Undo.RecordObject(floor.transform, "Fit Floor to arena");
            Vector3 s = floor.transform.localScale;
            floor.transform.localScale = new Vector3(arena.halfWidth * 2f / mesh.x, s.y, arena.halfDepth * 2f / mesh.z);
            floor.transform.position = new Vector3(arena.center.x, floor.transform.position.y, arena.center.y);
            var mc = floor.GetComponent<MeshCollider>();
            if (mc != null) { mc.enabled = false; mc.enabled = true; }     // rebuild the collider for the new scale
        }

        /// <summary>Moves the player, the respawn point and the spawner to the arena's start. Positions only; no gameplay value is changed.</summary>
        private static void PlaceGameplayObjects(ArenaDefinition arena)
        {
            Vector3 spawn2 = new Vector3(arena.playerSpawn.x, 0f, arena.playerSpawn.y);
            GameObject spawnObject = GameObject.Find("PlayerSpawn");
            if (spawnObject != null)
            {
                Undo.RecordObject(spawnObject.transform, "Move PlayerSpawn");
                spawnObject.transform.position = new Vector3(spawn2.x, spawnObject.transform.position.y, spawn2.z);
            }
            var player = Object.FindAnyObjectByType<InfinityForge.Player.PlayerController>();
            if (player != null)
            {
                Undo.RecordObject(player.transform, "Move player to arena start");
                player.transform.position = new Vector3(spawn2.x, player.transform.position.y, spawn2.z);
                var death = player.GetComponent<InfinityForge.Player.PlayerDeathHandler>();
                if (death != null)
                {
                    var so = new SerializedObject(death);
                    var prop = so.FindProperty("respawnPoint");
                    if (prop != null && prop.objectReferenceValue is Transform rp && rp != null)
                    {
                        Undo.RecordObject(rp, "Move respawn point");
                        rp.position = new Vector3(spawn2.x, rp.position.y, spawn2.z);
                    }
                }
            }
            var spawner = Object.FindAnyObjectByType<InfinityForge.Enemies.EnemySpawner>();
            if (spawner != null)
            {
                Undo.RecordObject(spawner.transform, "Centre enemy spawner");
                spawner.transform.position = new Vector3(arena.center.x, spawner.transform.position.y, arena.center.y);
            }
        }

        private static ArenaDefinition EnsureArenaDefinition()
        {
            EnsureFolder("Assets/Game/Data", "Environment");
            ArenaDefinition a = AssetDatabase.LoadAssetAtPath<ArenaDefinition>(ArenaDefinitionPath);
            // an asset still holding the first revision's untouched 100 x 100 m default is upgraded to the current default
            if (a != null && Mathf.Approximately(a.halfWidth, 50f) && Mathf.Approximately(a.halfDepth, 50f))
            {
                a.halfWidth = 75f; a.halfDepth = 75f;
                EditorUtility.SetDirty(a);
                AssetDatabase.SaveAssets();
            }
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<ArenaDefinition>();
                a.displayName = "Grasslands arena";
                a.halfWidth = 75f;      // 150 m wide (the original arena was 50 m)
                a.halfDepth = 75f;      // 150 m deep
                a.playerSpawn = new Vector2(0f, -40f);
                a.notes = "Revised Grasslands arena: nine times the original playable area. Change the numbers and run Tools > Infinity Forge > Environment > Build Grasslands arena to resize it.";
                AssetDatabase.CreateAsset(a, ArenaDefinitionPath);
                AssetDatabase.SaveAssets();
            }
            return a;
        }

        private static EnvironmentDefinition EnsureDefinitions()
        {
            EnsureFolder("Assets/Game/Data", "Environment");
            EnvironmentDefinition g = AssetDatabase.LoadAssetAtPath<EnvironmentDefinition>(GrasslandsDefinitionPath);
            if (g == null)
            {
                g = ScriptableObject.CreateInstance<EnvironmentDefinition>();
                g.displayName = "Grasslands";
                g.dimensionId = "grasslands";
                g.visualProfile = AssetDatabase.LoadAssetAtPath<VisualProfile>("Assets/Game/Data/Visual/Production/Arena_FacetedNatural.asset");
                g.windSway = true;
                g.ambienceId = "grasslands";
                g.ambient = new AmbientStyle
                {
                    enabled = true, color = new Color(1f, 0.95f, 0.65f, 0.85f), secondaryColor = new Color(1f, 1f, 1f, 0.55f),
                    ratePerSecond = 7f, size = 0.09f, lifetime = 10f, area = new Vector3(18f, 3.2f, 18f),
                    drift = new Vector3(0.28f, 0.05f, 0.12f), turbulence = 0.4f, maxParticles = 120
                };
                g.notes = "First dimension (Faceted Natural). Pollen drifting in the wind; trees sway near the player.";
                AssetDatabase.CreateAsset(g, GrasslandsDefinitionPath);
            }
            EnvironmentDefinition f = AssetDatabase.LoadAssetAtPath<EnvironmentDefinition>(FacilityDefinitionPath);
            if (f == null)
            {
                f = ScriptableObject.CreateInstance<EnvironmentDefinition>();
                f.displayName = "Shooting Range facility";
                f.dimensionId = "facility";
                f.visualProfile = AssetDatabase.LoadAssetAtPath<VisualProfile>("Assets/Game/Data/Visual/B_IndustrialMoody.asset");
                f.windSway = false;
                f.ambienceId = "facility";
                f.ambient = new AmbientStyle
                {
                    enabled = true, color = new Color(1f, 0.75f, 0.35f, 0.9f), secondaryColor = new Color(0.8f, 0.9f, 1f, 0.5f),
                    ratePerSecond = 5f, size = 0.05f, lifetime = 6f, area = new Vector3(10f, 2.5f, 12f),
                    drift = new Vector3(0.05f, 0.08f, 0f), turbulence = 0.25f, maxParticles = 80
                };
                f.notes = "Industrial Moody. Dust motes and the odd spark in the Range View.";
                AssetDatabase.CreateAsset(f, FacilityDefinitionPath);
            }
            AssetDatabase.SaveAssets();
            return g;
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
