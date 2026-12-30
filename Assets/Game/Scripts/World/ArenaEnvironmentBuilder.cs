using System.Collections.Generic;
using InfinityForge.EnvironmentKit;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// Builds and removes the arena environments at runtime (no scene loading). Greenfields is the baked scene environment: it is hidden while another arena is
    /// active and shown again on return. Every other arena is generated from <see cref="ThemedLayout"/> with the kit prefabs listed in the registry, then
    /// destroyed when the player leaves (so only one environment's renderers and colliders exist at a time).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ArenaEnvironmentBuilder
    {
        private static bool initialised;
        private static GameObject floor;
        private static Vector3 floorScale, floorPosition;
        private static EnvironmentRoot bakedRoot;
        private static ArenaDefinition bakedArena;
        private static GameObject runtimeRoot;
        private static ArenaDefinition runtimeArena;
        private static string builtArenaId;
        private static MaterialPropertyBlock block;

        public static string BuiltArenaId { get { return builtArenaId; } }
        public static int LastPieceCount { get; private set; }
        public static int LastSiteCount { get; private set; }
        public static List<string> LastProblems { get; private set; }

        private static void Init()
        {
            if (initialised && floor != null) return;
            floor = GameObject.Find("Floor");
            if (floor != null) { floorScale = floor.transform.localScale; floorPosition = floor.transform.position; }
            bakedRoot = Object.FindAnyObjectByType<EnvironmentRoot>();
            bakedArena = bakedRoot != null ? bakedRoot.arena : null;
            initialised = true;
        }

        /// <summary>Makes <paramref name="arena"/>'s environment the active one and returns the player start position (world space).</summary>
        public static Vector3 Enter(ArenaData arena)
        {
            Init();
            DestroyRuntime();
            if (arena.IsFirst)
            {
                DimensionAtmosphere.Restore();
                if (bakedRoot != null) bakedRoot.gameObject.SetActive(true);
                if (floor != null) { floor.transform.localScale = floorScale; floor.transform.position = floorPosition; Retarget(floor); ClearTint(floor); }
                if (bakedArena != null) ArenaRuntime.Set(bakedArena);
                builtArenaId = arena.id;
                Vector2 s = bakedArena != null ? bakedArena.playerSpawn : new Vector2(0f, -40f);
                return new Vector3(s.x, 0f, s.y);
            }

            if (bakedRoot != null) bakedRoot.gameObject.SetActive(false);
            runtimeArena = ScriptableObject.CreateInstance<ArenaDefinition>();
            runtimeArena.displayName = arena.name;
            runtimeArena.halfWidth = runtimeArena.halfDepth = arena.halfSize;
            runtimeArena.center = Vector2.zero;
            ArenaSpec spec = ThemedLayout.SpecFor(arena);
            runtimeArena.playerSpawn = spec.spawn;
            runtimeArena.spawnEdgeMargin = bakedArena != null ? bakedArena.spawnEdgeMargin : 4f;
            runtimeArena.decorCullDistance = bakedArena != null ? bakedArena.decorCullDistance : 70f;

            DimensionAtmosphere.Apply(arena.dimensionId);
            DimensionAtmosphere.ApplyParticles(arena.dimensionId);
            runtimeRoot = new GameObject("Environment_" + arena.id);
            var env = runtimeRoot.AddComponent<EnvironmentRoot>();
            env.definition = bakedRoot != null ? bakedRoot.definition : null;
            env.arena = runtimeArena;
            ArenaRuntime.Set(runtimeArena);

            if (floor != null)
            {
                Fit(floor, runtimeArena);
                Tint(floor, arena.theme != null ? arena.theme.ground : Color.green);
                BuildOuterGround(runtimeRoot.transform, runtimeArena, arena.theme != null ? arena.theme.ground : Color.green);
            }

            LastPieceCount = 0; LastSiteCount = 0; LastProblems = null;
            Phase8Registry registry = WorldAssets.Registry;
            if (registry != null)
            {
                List<Placement> layout = ThemedLayout.Generate(arena, out int sites, out List<string> problems);
                LastSiteCount = sites; LastProblems = problems;
                var sections = new Dictionary<string, Transform>();
                for (int i = 0; i < layout.Count; i++)
                {
                    Placement p = layout[i];
                    GameObject prefab = registry.Kit(WorldExpansion.RemapKit(arena.dimensionId, p.id));
                    if (prefab == null) continue;
                    if (!sections.TryGetValue(p.section, out Transform parent))
                    {
                        var sg = new GameObject(p.section); sg.transform.SetParent(runtimeRoot.transform, false);
                        parent = sg.transform; sections[p.section] = parent;
                    }
                    GameObject go = Object.Instantiate(prefab, parent);
                    go.transform.SetPositionAndRotation(p.pos, Quaternion.Euler(0f, p.yaw, 0f));
                    go.transform.localScale = Vector3.one * p.scale;
                    ApplyCollisionClass(go, p);
                    LastPieceCount++;
                }
                runtimeRoot.AddComponent<DecorCuller>();
            }
            else Debug.LogWarning("[Phase 8] No Phase8Registry found in Resources. Run 'Infinity Forge > Phase 8 > Create or Update World Registry'. " + arena.name + " uses a plain floor.");

            builtArenaId = arena.id;
            return new Vector3(spec.spawn.x, 0f, spec.spawn.y);
        }

        public static void Leave()
        {
            Init();
            DestroyRuntime();
            builtArenaId = null;
        }

        private static void DestroyRuntime()
        {
            if (runtimeRoot != null) Object.Destroy(runtimeRoot);
            runtimeRoot = null;
            if (runtimeArena != null) Object.Destroy(runtimeArena);
            runtimeArena = null;
        }

        /// <summary>Same rules as the baked arena: small decoration has no collider, large pieces collide.</summary>
        private static void ApplyCollisionClass(GameObject go, Placement p)
        {
            var info = go.GetComponent<GeneratedAssetInfo>();
            if (info == null) return;
            if (p.cls == PlaceClass.Decorative)
            {
                foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            }
            else if (info.collisionClass == EnvCollisionClass.Decorative && go.GetComponentInChildren<Collider>(true) == null)
            {
                var cap = go.AddComponent<CapsuleCollider>();
                float local = Mathf.Max(0.2f, p.radius / Mathf.Max(0.01f, p.scale) * 0.5f);
                float height = p.cls == PlaceClass.Solid ? 2.0f : 0.8f;
                cap.radius = local; cap.height = Mathf.Max(height, local * 2f); cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
            }
        }

        private static void Fit(GameObject f, ArenaDefinition arena)
        {
            var filter = f.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            Vector3 mesh = filter.sharedMesh.bounds.size;
            if (mesh.x < 0.0001f || mesh.z < 0.0001f) return;
            Vector3 s = floorScale;
            f.transform.localScale = new Vector3(arena.halfWidth * 2f / mesh.x, s.y, arena.halfDepth * 2f / mesh.z);
            f.transform.position = new Vector3(arena.center.x, floorPosition.y, arena.center.y);
            Retarget(f);
        }

        private static void Retarget(GameObject f)
        {
            var mc = f.GetComponent<MeshCollider>();
            if (mc != null) { mc.enabled = false; mc.enabled = true; }   // rebuild the collider for the new scale
        }

        private static void Tint(GameObject target, Color color)
        {
            var r = target.GetComponent<Renderer>(); if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color); block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
        }

        private static void ClearTint(GameObject target)
        {
            var r = target.GetComponent<Renderer>(); if (r != null) r.SetPropertyBlock(null);
        }

        private static void BuildOuterGround(Transform parent, ArenaDefinition arena, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "OuterGround";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(arena.center.x, -0.04f, arena.center.y);
            go.transform.localScale = new Vector3((arena.halfWidth + 45f) * 2f / 10f, 1f, (arena.halfDepth + 45f) * 2f / 10f);
            var r = go.GetComponent<Renderer>();
            var floorRenderer = floor != null ? floor.GetComponent<Renderer>() : null;
            if (floorRenderer != null) r.sharedMaterial = floorRenderer.sharedMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Tint(go, color * 0.9f);
        }
    }
}
