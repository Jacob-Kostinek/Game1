#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>Static text/identity of one dimension palette board (preliminary creative direction, Task V1.3).</summary>
    public class BoardSpec
    {
        public string name, style, mood, lightingNote, shadowNote, atmosphereNote, materialsNote, propsNote;
        public int particleMode;   // 0 none, 1 snow, 2 embers/rising, 3 dust drift, 4 motes, 5 sparkles
        public int particleCount;
        public Color particleColor;
    }

    /// <summary>
    /// Dimension palette boards (V1.3): one small 3D vignette per dimension plus the Automation Facility, each driven by its own
    /// VisualProfile. NOT environments: a ground, a few primitive props, the three character models, seven loot rarities,
    /// pooled-style atmospheric particles and an IMGUI swatch overlay. Isolated from gameplay; nothing is saved.
    /// Keys: Left/Right or [ ] board, 1/2 camera (gameplay C0 / close), L toggle swatches, Home perf overlay (DevVisualTools), End capture.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class PaletteBoardStage : MonoBehaviour
    {
        [SerializeField] private VisualProfile[] profiles;
        [SerializeField] private ProfileApplier applier;
        [SerializeField] private Camera cam;
        [SerializeField] private Material[] shaderReferences;

        private static readonly BoardSpec[] Specs = BuildSpecs();

        private LabMaterials mats;
        private Transform worldRoot;
        private readonly Transform[] boards = new Transform[9];
        private readonly List<Light>[] boardLights = new List<Light>[9];
        private readonly List<LabActor> actors = new List<LabActor>();
        private readonly List<LootVisual> loot = new List<LootVisual>();
        private readonly List<Transform> spinners = new List<Transform>();
        private readonly List<Transform> bobbers = new List<Transform>();
        private readonly List<Vector3> bobBase = new List<Vector3>();
        private Transform[] particles = new Transform[0];
        private Vector3[] particleBase = new Vector3[0];
        private int index = -1;
        private int camMode;
        private bool showSwatches = true;
        private float t;

        public void Configure(VisualProfile[] p, ProfileApplier a, Camera c, Material[] refs)
        {
            profiles = p; applier = a; cam = c; shaderReferences = refs;
        }

        private void Start()
        {
            mats = new LabMaterials();
            worldRoot = new GameObject("Boards").transform;
            worldRoot.SetParent(transform, false);
            SetBoard(0);
        }

        private void OnDestroy()
        {
            if (mats != null) mats.DestroyAll();
            if (applier != null) applier.Reset();
        }

        // ------------------------------------------------------------------ switching
        public void SetBoard(int i)
        {
            i = (i + 9) % 9;
            if (index >= 0 && boards[index] != null) boards[index].gameObject.SetActive(false);
            index = i;
            if (boards[i] == null) boards[i] = BuildBoard(i);
            boards[i].gameObject.SetActive(true);
            ActivateScene(i);
            applier.UseProfileLighting = true;
            applier.Apply(profiles[i]);
            BuildParticles(i);
        }

        private void ActivateScene(int i)
        {
            // gather animated things of the active board
            actors.Clear(); loot.Clear(); spinners.Clear(); bobbers.Clear(); bobBase.Clear();
            Transform b = boards[i];
            foreach (Transform c in b.GetComponentsInChildren<Transform>(true))
            {
                if (c.name.StartsWith("Spin")) spinners.Add(c);
                if (c.name.StartsWith("Bob")) { bobbers.Add(c); bobBase.Add(c.localPosition); }
            }
            LabActorHolder h = b.GetComponent<LabActorHolder>();
            if (h != null) { actors.AddRange(h.actors); loot.AddRange(h.loot); }
        }

        // ------------------------------------------------------------------ board construction
        private Transform BuildBoard(int i)
        {
            BoardSpec spec = Specs[i];
            VisualProfile p = profiles[i];
            Transform root = new GameObject("Board " + spec.name).transform;
            root.SetParent(worldRoot, false);
            LabActorHolder holder = root.gameObject.AddComponent<LabActorHolder>();
            boardLights[i] = new List<Light>();

            // ground (round plate, colour from the profile)
            LabBuild.Part(root, LabMeshes.Cylinder, "Ground", new Vector3(0, -0.1f, 0), new Vector3(46f, 0.1f, 46f), mats.Lit(p.ground, 0f));
            BuildProps(i, root, p);

            // characters (visibility test) at gameplay-distance spacing
            LabActor player = LabModels.BuildPlayer(mats, root); player.root.localPosition = new Vector3(-3f, 0, -2f);
            LabActor swarmer = LabModels.BuildSwarmer(mats, root); swarmer.root.localPosition = new Vector3(2.5f, 0, -2f);
            LabActor brute = LabModels.BuildBrute(mats, root); brute.root.localPosition = new Vector3(5.5f, 0, -3f);
            LabActor spitter = LabModels.BuildSpitter(mats, root); spitter.root.localPosition = new Vector3(0, 0, -5f);
            holder.actors.AddRange(new[] { player, swarmer, brute, spitter });
            // loot row: seven rarities
            for (int r = 0; r < 7; r++)
            {
                LootVisual v = LabLoot.Build(mats, root, r);
                v.root.localPosition = new Vector3(-9f + r * 3f, 0.0f, 4f);
                v.basePos = v.root.localPosition;
                holder.loot.Add(v);
            }
            return root;
        }

        private Material Rock(Color c) { return mats.Lit(c, 0.1f); }
        private Material Glow(Color c, float k, float rim = 0.1f) { return mats.Lit(new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 1f), new Color(c.r * k, c.g * k, c.b * k, 1f), rim); }

        private Transform Box(Transform parent, string n, Vector3 pos, Vector3 scale, Material m, float rotY = 0f)
        {
            return LabBuild.Part(parent, LabMeshes.Cube, n, pos, scale, new Vector3(0, rotY, 0), m, null, true);
        }
        private Transform Cyl(Transform parent, string n, Vector3 pos, Vector3 scale, Material m)
        {
            return LabBuild.Part(parent, LabMeshes.Cylinder, n, pos, scale, m);
        }
        private Transform Cone(Transform parent, string n, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
        {
            return LabBuild.Part(parent, LabMeshes.Cone, n, pos, scale, euler, m, null, true);
        }
        private Transform Sph(Transform parent, string n, Vector3 pos, Vector3 scale, Material m)
        {
            return LabBuild.Part(parent, LabMeshes.Sphere, n, pos, scale, m);
        }
        private Light PointLight(Transform parent, Vector3 pos, Color c, float intensity, float range)
        {
            GameObject go = new GameObject("Point Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        private void BuildProps(int i, Transform root, VisualProfile p)
        {
            System.Random rng = new System.Random(1000 + i);
            // props sit behind (z>8) and around the character area; the vignette stays readable
            switch (i)
            {
                case 0: // Grasslands: trees, rocks, flowers, ruins
                    for (int n = 0; n < 9; n++)
                    {
                        float x = -18f + n * 4.5f + (float)rng.NextDouble() * 2f, z = 10f + (float)rng.NextDouble() * 8f;
                        float h = 2.5f + (float)rng.NextDouble() * 2f;
                        Cyl(root, "Trunk", new Vector3(x, h * 0.5f, z), new Vector3(0.5f, h * 0.5f, 0.5f), Rock(p.secondary * 0.6f));
                        Cone(root, "Crown", new Vector3(x, h + 1.2f, z), new Vector3(2.8f, 3.2f, 2.8f), Rock(p.primary));
                        Cone(root, "Crown2", new Vector3(x, h + 2.7f, z), new Vector3(2.0f, 2.4f, 2.0f), Rock(p.primary * 1.1f));
                    }
                    for (int n = 0; n < 4; n++) LabBuild.Part(root, LabMeshes.Rock(n), "Rock", new Vector3(-12f + n * 8f, 0.5f, 7f), Vector3.one * (1.2f + n * 0.2f), Rock(new Color(0.5f, 0.52f, 0.5f)));
                    for (int n = 0; n < 14; n++) Sph(root, "Flower", new Vector3(-14f + n * 2.2f, 0.2f, 1f + (float)rng.NextDouble() * 3f), Vector3.one * 0.3f, mats.Lit(n % 3 == 0 ? new Color(0.95f, 0.8f, 0.2f) : n % 3 == 1 ? new Color(0.9f, 0.4f, 0.55f) : new Color(0.95f, 0.95f, 0.95f), 0.1f));
                    for (int n = 0; n < 4; n++) Cyl(root, "RuinColumn", new Vector3(12f + n * 2.6f, 1.6f - n * 0.3f, 6f), new Vector3(0.8f, 1.6f - n * 0.3f, 0.8f), Rock(p.accent));
                    Box(root, "RuinLintel", new Vector3(13.3f, 3.5f, 6f), new Vector3(4.2f, 0.5f, 0.9f), Rock(p.accent));
                    break;
                case 1: // Wasteland: rusted machinery
                    for (int n = 0; n < 5; n++)
                    {
                        Cyl(root, "Tank", new Vector3(-14f + n * 6.5f, 1.8f, 11f + (n % 2) * 3f), new Vector3(2.2f, 1.8f, 2.2f), Rock(n % 2 == 0 ? p.primary : p.secondary));
                        Box(root, "Strut", new Vector3(-14f + n * 6.5f, 0.6f, 11f + (n % 2) * 3f), new Vector3(3f, 0.3f, 0.3f), Rock(p.accent));
                    }
                    for (int n = 0; n < 6; n++) Box(root, "Crate", new Vector3(-10f + n * 4f, 0.6f, 7f + (float)rng.NextDouble() * 2f), new Vector3(1.4f, 1.2f, 1.4f), Rock(p.secondary), (float)rng.NextDouble() * 60f);
                    for (int n = 0; n < 4; n++) Cone(root, "Pylon", new Vector3(-12f + n * 8f, 3f, 16f), new Vector3(0.8f, 6f, 0.8f), Rock(p.accent), new Vector3(0, 0, 8f * (n - 2)));
                    for (int n = 0; n < 5; n++) LabBuild.Part(root, LabMeshes.Rock(n), "Scrap", new Vector3(-14f + n * 7f, 0.4f, 9f), Vector3.one * 1.1f, Rock(p.primary * 0.8f));
                    break;
                case 2: // Forgotten Sands: temple + obelisks
                    for (int s = 0; s < 4; s++) Box(root, "Step", new Vector3(0, 0.4f + s * 0.8f, 14f), new Vector3(16f - s * 3.2f, 0.8f, 8f - s * 1.4f), Rock(Color.Lerp(p.primary, p.secondary, s * 0.15f)));
                    Box(root, "Gate", new Vector3(0, 5.3f, 14f), new Vector3(4f, 2.2f, 2f), Rock(p.primary));
                    Box(root, "Glyph", new Vector3(0, 5.3f, 12.9f), new Vector3(1.6f, 1.2f, 0.15f), Glow(p.emissive, 2.2f));
                    for (int n = 0; n < 6; n++) { float x = -15f + n * 6f; Box(root, "Obelisk", new Vector3(x, 2.5f, 8f), new Vector3(0.9f, 5f, 0.9f), Rock(p.primary)); Cone(root, "ObeliskTip", new Vector3(x, 5.6f, 8f), new Vector3(1.0f, 1.2f, 1.0f), Rock(p.accent)); }
                    for (int n = 0; n < 3; n++) LabBuild.Part(root, LabMeshes.Rock(n), "Dune", new Vector3(-14f + n * 14f, 0.2f, 16f), new Vector3(5f, 1.4f, 4f), Rock(p.ground * 1.05f));
                    break;
                case 3: // Frozen Realm: crystals, mounds, frozen arch
                    for (int n = 0; n < 9; n++)
                    {
                        float x = -16f + n * 4f + (float)rng.NextDouble() * 2f, z = 8f + (float)rng.NextDouble() * 8f, h = 2f + (float)rng.NextDouble() * 4f;
                        Cone(root, "Crystal", new Vector3(x, h * 0.5f, z), new Vector3(1.4f, h, 1.4f), Glow(p.emissive, 1.4f), new Vector3((float)rng.NextDouble() * 14f - 7f, 0, (float)rng.NextDouble() * 14f - 7f));
                    }
                    for (int n = 0; n < 5; n++) Sph(root, "SnowMound", new Vector3(-12f + n * 6f, 0.2f, 5f), new Vector3(3.5f, 1.2f, 3f), Rock(Color.white * 0.95f));
                    Box(root, "ArchL", new Vector3(-3f, 2.5f, 15f), new Vector3(1.2f, 5f, 1.2f), Rock(p.primary));
                    Box(root, "ArchR", new Vector3(3f, 2.5f, 15f), new Vector3(1.2f, 5f, 1.2f), Rock(p.primary));
                    Box(root, "ArchTop", new Vector3(0, 5.2f, 15f), new Vector3(7.5f, 1.2f, 1.2f), Rock(p.primary));
                    break;
                case 4: // Inferno: lava, spires, demonic arch
                    Box(root, "LavaRiver", new Vector3(0, 0.02f, 9f), new Vector3(40f, 0.05f, 3.5f), Glow(p.emissive, 2.4f));
                    for (int n = 0; n < 8; n++) Cone(root, "Spire", new Vector3(-16f + n * 4.5f, 2.5f, 13f + (float)rng.NextDouble() * 5f), new Vector3(1.6f, 5f + (float)rng.NextDouble() * 3f, 1.6f), Rock(p.primary));
                    Box(root, "ArchL", new Vector3(-4f, 3f, 16f), new Vector3(1.6f, 6f, 1.6f), Rock(p.secondary));
                    Box(root, "ArchR", new Vector3(4f, 3f, 16f), new Vector3(1.6f, 6f, 1.6f), Rock(p.secondary));
                    Box(root, "ArchTop", new Vector3(0, 6.4f, 16f), new Vector3(10f, 1.4f, 1.6f), Rock(p.secondary));
                    Cone(root, "Horn", new Vector3(-4f, 8f, 16f), new Vector3(1f, 2.5f, 1f), Rock(p.accent));
                    Cone(root, "Horn2", new Vector3(4f, 8f, 16f), new Vector3(1f, 2.5f, 1f), Rock(p.accent));
                    for (int n = 0; n < 6; n++) Box(root, "Crack", new Vector3(-12f + n * 5f, 0.02f, 3f + (n % 3)), new Vector3(0.3f, 0.04f, 3f), Glow(p.emissive, 2f), n * 25f);
                    boardLights[i].Add(PointLight(root, new Vector3(0, 1.2f, 9f), p.emissive, 6f, 16f));
                    boardLights[i].Add(PointLight(root, new Vector3(-9f, 1.2f, 9f), p.emissive, 4f, 12f));
                    break;
                case 5: // Cyberworld: neon towers
                    for (int n = 0; n < 9; n++)
                    {
                        float x = -18f + n * 4.5f, h = 4f + (float)rng.NextDouble() * 8f, z = 12f + (float)rng.NextDouble() * 6f;
                        Box(root, "Tower", new Vector3(x, h * 0.5f, z), new Vector3(2f, h, 2f), Rock(p.primary));
                        Box(root, "Neon", new Vector3(x, h * 0.5f, z - 1.02f), new Vector3(0.25f, h * 0.9f, 0.1f), Glow(n % 2 == 0 ? p.emissive : p.accent, 2.6f));
                    }
                    Transform ring = Cyl(root, "Spin Ring", new Vector3(0, 3.5f, 11f), new Vector3(4f, 0.08f, 4f), Glow(p.emissive, 2.4f));
                    Box(root, "Panel", new Vector3(-8f, 0.9f, 6f), new Vector3(3f, 1.8f, 0.3f), Glow(p.accent, 1.8f));
                    boardLights[i].Add(PointLight(root, new Vector3(-6f, 3f, 7f), p.emissive, 5f, 14f));
                    boardLights[i].Add(PointLight(root, new Vector3(7f, 3f, 7f), p.accent, 5f, 14f));
                    break;
                case 6: // Void: floating shards, crystals
                    for (int n = 0; n < 10; n++)
                    {
                        Transform s = LabBuild.Part(root, LabMeshes.Rock(n), "Bob Shard " + n, new Vector3(-18f + n * 4f, 2f + (n % 3) * 2.5f, 9f + (n % 4) * 3f), new Vector3(1.6f, 2.2f, 1.6f) * (0.8f + (n % 3) * 0.3f), Rock(p.primary));
                    }
                    for (int n = 0; n < 6; n++) Cone(root, "Crystal", new Vector3(-12f + n * 5f, 1.3f, 7f), new Vector3(0.9f, 2.6f, 0.9f), Glow(n % 2 == 0 ? p.emissive : p.accent, 2.2f));
                    Box(root, "Spin Monolith", new Vector3(0, 5f, 16f), new Vector3(2.4f, 6f, 0.6f), Glow(p.accent, 1.2f));
                    boardLights[i].Add(PointLight(root, new Vector3(0, 3f, 12f), p.emissive, 5f, 18f));
                    break;
                case 7: // Celestial: columns, floating island, clouds
                    for (int n = 0; n < 6; n++) { Cyl(root, "Column", new Vector3(-12f + n * 5f, 3f, 12f), new Vector3(0.9f, 3f, 0.9f), Rock(p.primary)); Box(root, "Capital", new Vector3(-12f + n * 5f, 6.2f, 12f), new Vector3(2.0f, 0.4f, 2.0f), Rock(p.accent)); }
                    Box(root, "Roof", new Vector3(-1.5f, 6.8f, 12f), new Vector3(28f, 0.5f, 3f), Rock(p.primary));
                    Cyl(root, "Bob Island", new Vector3(10f, 4.5f, 20f), new Vector3(5f, 0.6f, 5f), Rock(p.ground));
                    Cone(root, "Bob IslandUnder", new Vector3(10f, 2.7f, 20f), new Vector3(5f, 3f, 5f), Rock(p.secondary), new Vector3(180f, 0, 0));
                    for (int n = 0; n < 7; n++) Sph(root, "Cloud", new Vector3(-16f + n * 5.5f, 0.5f + (n % 2), 8f + (n % 3) * 4f), new Vector3(4f, 1.2f, 2.5f), Rock(Color.white));
                    Transform halo = Cyl(root, "Spin Halo", new Vector3(0, 8.5f, 12f), new Vector3(3.5f, 0.1f, 3.5f), Glow(p.emissive, 2.2f));
                    break;
                default: // Automation Facility: pipes, machine, hazard markings, emissive strips
                    for (int n = 0; n < 14; n++) Box(root, "Hazard", new Vector3(-13f + n * 2f, 0.01f, 6f), new Vector3(1f, 0.03f, 1.4f), mats.Lit(n % 2 == 0 ? p.accent : new Color(0.08f, 0.08f, 0.09f), 0f), 0f);
                    for (int n = 0; n < 5; n++)
                    {
                        float x = -14f + n * 7f;
                        Box(root, "Machine", new Vector3(x, 2f, 14f), new Vector3(4f, 4f, 3f), Rock(n % 2 == 0 ? p.primary : p.secondary));
                        Box(root, "Strip", new Vector3(x, 3.2f, 12.45f), new Vector3(3.2f, 0.14f, 0.08f), Glow(p.emissive, 2.2f));
                        Cyl(root, "Pipe", new Vector3(x + 3f, 3f, 14f), new Vector3(0.35f, 3f, 0.35f), Rock(p.secondary * 1.2f));
                    }
                    Cyl(root, "Pipe Run", new Vector3(0, 6.6f, 15f), new Vector3(0.35f, 20f, 0.35f), Rock(p.secondary)).localRotation = Quaternion.Euler(0, 0, 90f);
                    Transform gear = Cyl(root, "Spin Gear", new Vector3(14f, 2.2f, 8f), new Vector3(2.4f, 0.3f, 2.4f), Rock(p.accent));
                    gear.localRotation = Quaternion.Euler(90f, 0, 0);
                    boardLights[i].Add(PointLight(root, new Vector3(-8f, 3.5f, 9f), p.emissive, 4f, 14f));
                    boardLights[i].Add(PointLight(root, new Vector3(8f, 3.5f, 9f), p.emissive, 4f, 14f));
                    break;
            }
        }

        // ------------------------------------------------------------------ atmosphere particles (fixed pool, capped)
        private void BuildParticles(int i)
        {
            for (int n = 0; n < particles.Length; n++) if (particles[n] != null) Destroy(particles[n].gameObject);
            BoardSpec s = Specs[i];
            int count = Mathf.Min(160, s.particleCount);
            particles = new Transform[count];
            particleBase = new Vector3[count];
            if (count == 0) return;
            Color pc = s.particleColor;
            Material m = mats.Lit(new Color(pc.r * 0.5f, pc.g * 0.5f, pc.b * 0.5f, 1f), new Color(pc.r * 2f, pc.g * 2f, pc.b * 2f, 1f), 0f);
            System.Random rng = new System.Random(55 + i);
            for (int n = 0; n < count; n++)
            {
                Transform p = LabBuild.Part(worldRoot, LabMeshes.Cube, "Particle", Vector3.zero, Vector3.one * 0.12f, Vector3.zero, m, null, false);
                particles[n] = p;
                particleBase[n] = new Vector3((float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 10f, (float)rng.NextDouble() * 30f - 8f);
            }
        }

        private void UpdateParticles()
        {
            BoardSpec s = Specs[index];
            float density = applier != null ? applier.EnvironmentEffects : 1f;
            int active = Mathf.RoundToInt(particles.Length * Mathf.Clamp01(density));
            for (int n = 0; n < particles.Length; n++)
            {
                if (particles[n] == null) continue;
                bool on = n < active;
                if (particles[n].gameObject.activeSelf != on) particles[n].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 b = particleBase[n];
                float x = b.x, y = b.y, z = b.z, ph = n * 1.37f;
                switch (s.particleMode)
                {
                    case 1: y = Mathf.Repeat(b.y - t * (0.8f + (n % 5) * 0.15f), 10f); x += Mathf.Sin(t * 0.7f + ph) * 0.6f; break;
                    case 2: y = Mathf.Repeat(b.y + t * (0.9f + (n % 4) * 0.3f), 10f); x += Mathf.Sin(t * 1.3f + ph) * 0.5f; break;
                    case 3: x = Mathf.Repeat(b.x + 20f + t * (1.2f + (n % 3) * 0.4f), 40f) - 20f; y = 0.5f + (b.y * 0.3f); break;
                    case 4: x += Mathf.Sin(t * 0.4f + ph) * 1.2f; y += Mathf.Sin(t * 0.6f + ph * 1.7f) * 0.8f; break;
                    default: y = b.y * 0.7f + Mathf.Sin(t * 2f + ph) * 0.4f; break;
                }
                particles[n].position = new Vector3(x, y, z);
            }
        }

        // ------------------------------------------------------------------ update
        private void Update()
        {
            t += Time.deltaTime;
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.rightArrowKey.wasPressedThisFrame || k.rightBracketKey.wasPressedThisFrame) SetBoard(index + 1);
                if (k.leftArrowKey.wasPressedThisFrame || k.leftBracketKey.wasPressedThisFrame) SetBoard(index - 1);
                if (k.digit1Key.wasPressedThisFrame) camMode = 0;
                if (k.digit2Key.wasPressedThisFrame) camMode = 1;
                if (k.lKey.wasPressedThisFrame) showSwatches = !showSwatches;
            }
            foreach (LabActor a in actors) a.Animate(t, a.kind == LabKind.Player ? 0f : 0.4f);
            foreach (LootVisual v in loot) LabLoot.Animate(v, t);
            foreach (Transform s in spinners) s.Rotate(0f, 40f * Time.deltaTime, 0f, Space.Self);
            for (int n = 0; n < bobbers.Count; n++) bobbers[n].localPosition = bobBase[n] + new Vector3(0, Mathf.Sin(t * 0.8f + (bobbers[n].name.Contains("Island") ? 0 : n)) * 0.5f, 0);
            UpdateParticles();
            // per-board lights respect the central extra-lights switch
            bool extra = applier == null || applier.ExtraLightsEnabled;
            foreach (Light l in boardLights[index]) l.enabled = extra;
            // camera: gameplay C0 offset around the player's position, or a closer 3/4 view
            Vector3 focus = new Vector3(1f, 0f, 1f);
            if (camMode == 0) { cam.transform.position = focus + new Vector3(0, 14f, -9f); cam.transform.rotation = Quaternion.Euler(57.3f, 0, 0); }
            else { cam.transform.position = focus + new Vector3(2f, 6.5f, -12f); cam.transform.rotation = Quaternion.LookRotation(focus + new Vector3(0, 2.5f, 8f) - cam.transform.position); }
            cam.fieldOfView = 60f;
        }

        // ------------------------------------------------------------------ swatch overlay
        private GUIStyle small;
        private void OnGUI()
        {
            if (profiles == null || index < 0) return;
            if (small == null) { small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true }; }
            BoardSpec s = Specs[index];
            VisualProfile p = profiles[index];
            GUI.Box(new Rect(8, 8, 520, 28), "Palette board " + (index + 1) + "/9: " + s.name + "  -  " + s.style + "   ([ ] / arrows = board, 1/2 camera, L swatches)");
            if (!showSwatches) return;
            Rect r = new Rect(8, 40, 340, 330);
            GUI.Box(r, "Preliminary palette (director to review)");
            float y = r.y + 24f;
            Swatch(r.x + 8, ref y, "Ground", p.ground);
            Swatch(r.x + 8, ref y, "Primary", p.primary);
            Swatch(r.x + 8, ref y, "Secondary", p.secondary);
            Swatch(r.x + 8, ref y, "Accent", p.accent);
            Swatch(r.x + 8, ref y, "Emissive", p.emissive);
            Swatch(r.x + 8, ref y, "Key light", p.keyLightColor);
            Swatch(r.x + 8, ref y, "Fog / sky", p.fogColor);
            Swatch(r.x + 8, ref y, "Ambient", p.ambientColor);
            GUI.Label(new Rect(r.x + 8, y + 2, r.width - 16, 110), "Mood: " + s.mood + "\nLighting: " + s.lightingNote + "\nShadows: " + s.shadowNote + "\nAtmosphere: " + s.atmosphereNote, small);
            Rect r2 = new Rect(Screen.width - 348, 40, 340, 190);
            GUI.Box(r2, "Materials / props");
            GUI.Label(new Rect(r2.x + 8, r2.y + 22, r2.width - 16, r2.height - 26), "Materials: " + s.materialsNote + "\nProps: " + s.propsNote + "\nBloom " + p.bloomIntensity.ToString("0.00") + "  Emission x" + p.emissionScale.ToString("0.0") + "  Rim " + p.rimStrength.ToString("0.00") + "  Env.effects " + p.environmentEffectIntensity.ToString("0.0"), small);
        }

        private void Swatch(float x, ref float y, string label, Color c)
        {
            Color old = GUI.color;
            GUI.Label(new Rect(x, y, 90, 20), label, small);
            GUI.color = new Color(c.r, c.g, c.b, 1f);
            GUI.DrawTexture(new Rect(x + 92, y + 2, 40, 16), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(x + 138, y, 120, 20), "#" + ColorUtility.ToHtmlStringRGB(c), small);
            y += 20f;
        }

        // ------------------------------------------------------------------ specs (preliminary creative direction)
        public static BoardSpec[] BuildSpecs()
        {
            return new[]
            {
                new BoardSpec { name = "Grasslands", style = "Faceted Natural", mood = "bright, colorful, adventurous", lightingNote = "warm high sun from front-left", shadowNote = "soft, natural, medium length", atmosphereNote = "light haze, gentle pollen motes", materialsNote = "grass, earth, stone, leaf green foliage", propsNote = "trees, rocks, flowers, bushes, ancient ruins", particleMode = 4, particleCount = 50, particleColor = new Color(1f, 0.95f, 0.6f) },
                new BoardSpec { name = "Wasteland", style = "Industrial Weathered", mood = "abandoned, damaged, dry", lightingNote = "low hazy sun, orange tint", shadowNote = "long, soft-edged", atmosphereNote = "dust, haze, low fog", materialsNote = "rusted metal, concrete, scrap", propsNote = "tanks, crates, pylons, scrap piles", particleMode = 3, particleCount = 90, particleColor = new Color(0.85f, 0.65f, 0.4f) },
                new BoardSpec { name = "Forgotten Sands", style = "Ancient Mystical", mood = "mysterious, golden, exploratory", lightingNote = "golden sun, strong key", shadowNote = "crisp warm-purple shadows", atmosphereNote = "heat shimmer, drifting sand", materialsNote = "sandstone, gold trim, turquoise glyph glow", propsNote = "stepped temple, obelisks, dunes", particleMode = 3, particleCount = 70, particleColor = new Color(0.95f, 0.8f, 0.5f) },
                new BoardSpec { name = "Frozen Realm", style = "Crystal Frost", mood = "cold, quiet, glittering", lightingNote = "cool blue-white overhead", shadowNote = "soft blue shadows", atmosphereNote = "fog, subtle snowfall", materialsNote = "ice, packed snow, glowing crystal", propsNote = "crystals, snow mounds, frozen arch", particleMode = 1, particleCount = 130, particleColor = new Color(0.9f, 0.95f, 1f) },
                new BoardSpec { name = "Inferno", style = "Volcanic Moody", mood = "dangerous, intense, dramatic", lightingNote = "dim red key + lava glow from below", shadowNote = "deep, high contrast", atmosphereNote = "smoke, rising embers", materialsNote = "dark basalt, glowing lava cracks, demonic stone", propsNote = "lava river, spires, demonic arch", particleMode = 2, particleCount = 110, particleColor = new Color(1f, 0.5f, 0.15f) },
                new BoardSpec { name = "Cyberworld", style = "Industrial Moody", mood = "advanced, controlled, neon", lightingNote = "dim cool key, neon accent lights", shadowNote = "deep with colored fill", atmosphereNote = "thin haze, data motes", materialsNote = "dark metal, emissive neon strips, holo glass", propsNote = "neon towers, hologram ring, panels", particleMode = 4, particleCount = 60, particleColor = new Color(0.4f, 0.8f, 1f) },
                new BoardSpec { name = "Void", style = "Cosmic Surreal", mood = "unfamiliar, eerie, vast", lightingNote = "unusual violet underlight + dim key", shadowNote = "soft, colored, unnatural direction", atmosphereNote = "floating cosmic motes", materialsNote = "dark stone, glowing violet crystal", propsNote = "floating shards, crystals, monolith", particleMode = 4, particleCount = 100, particleColor = new Color(0.7f, 0.4f, 1f) },
                new BoardSpec { name = "Celestial Realm", style = "Divine Radiance", mood = "majestic, rewarding, serene", lightingNote = "soft bright top light, warm gold fill", shadowNote = "very soft, pale", atmosphereNote = "clouds, rising sparkles", materialsNote = "white marble, gold trim, light-blue glow", propsNote = "columns, floating island, clouds, halo", particleMode = 5, particleCount = 70, particleColor = new Color(1f, 0.95f, 0.7f) },
                new BoardSpec { name = "Automation Facility", style = "Industrial Moody", mood = "impressive, ordered, readable though dark", lightingNote = "dim overhead + blue tech accent lights", shadowNote = "defined, medium softness", atmosphereNote = "slight haze, machine steam (future)", materialsNote = "metal flooring, hazard paint, pipes, emissive blue strips", propsNote = "machines, pipes, hazard markings, rotating gear", particleMode = 3, particleCount = 30, particleColor = new Color(0.7f, 0.85f, 1f) }
            };
        }
    }
}
#endif
