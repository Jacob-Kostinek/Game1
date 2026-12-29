#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.Rendering;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// The two test environments (V1.2): Grassland (bright, colourful, natural, ruins) and Facility (dark industrial,
    /// metal, pipes, machinery, hazard markings, emissive accents). Built once from a seeded random generator so every
    /// run and every style sees identical layouts. Switching just toggles the root objects.
    /// These are test environments, not playable arenas.
    /// </summary>
    public class LabEnvironments
    {
        public const int Seed = 12345;
        public Transform Grassland { get; private set; }
        public Transform Facility { get; private set; }
        public LookData GrassLook { get; private set; }
        public LookData FacilityLook { get; private set; }

        private readonly LabMaterials mats;

        public LabEnvironments(LabMaterials materials, Transform parent)
        {
            mats = materials;
            GrassLook = new LookData
            {
                lightColor = new Color(1f, 0.96f, 0.86f), lightIntensity = 1.2f, lightEuler = new Vector3(50f, -30f, 0f),
                ambient = new Color(0.55f, 0.6f, 0.7f), fog = true, fogColor = new Color(0.72f, 0.84f, 0.95f), fogDensity = 0.006f,
                background = new Color(0.56f, 0.76f, 0.95f)
            };
            FacilityLook = new LookData
            {
                lightColor = new Color(0.7f, 0.8f, 1f), lightIntensity = 0.55f, lightEuler = new Vector3(60f, 40f, 0f),
                ambient = new Color(0.1f, 0.12f, 0.17f), fog = true, fogColor = new Color(0.05f, 0.07f, 0.1f), fogDensity = 0.02f,
                background = new Color(0.03f, 0.04f, 0.06f)
            };
            Grassland = LabBuild.Empty(parent, "Environment Grassland", Vector3.zero);
            Facility = LabBuild.Empty(parent, "Environment Facility", Vector3.zero);
            BuildGrassland(Grassland, new System.Random(Seed));
            BuildFacility(Facility, new System.Random(Seed + 1));
        }

        // ------------------------------------------------------------ helpers
        private static bool InShowcase(float x, float z)
        {
            return x > -16f && x < 16f && z > -44f && z < -14f;
        }

        private static Vector2 Ring(System.Random rng, float rMin, float rMax, float angMinDeg = 0f, float angMaxDeg = 360f)
        {
            for (int tries = 0; tries < 50; tries++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(angMinDeg, angMaxDeg, (float)rng.NextDouble());
                float r = Mathf.Lerp(rMin, rMax, (float)rng.NextDouble());
                Vector2 p = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (!InShowcase(p.x, p.y)) return p;
            }
            return new Vector2(0f, rMax);
        }

        private static float Rand(System.Random rng, float a, float b)
        {
            return Mathf.Lerp(a, b, (float)rng.NextDouble());
        }

        private Transform Prop(Transform parent, Mesh mesh, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, bool shadows = true)
        {
            return LabBuild.Part(parent, mesh, name, pos, scale, euler, mat, null, shadows);
        }

        // ------------------------------------------------------------ Grassland
        private void BuildGrassland(Transform root, System.Random rng)
        {
            Material ground = mats.Lit(new Color(0.33f, 0.56f, 0.28f), 0.05f);
            Prop(root, LabMeshes.Cube, "Ground", new Vector3(0f, -0.2f, 0f), new Vector3(140f, 0.4f, 140f), Vector3.zero, ground, false);

            Color[] greens = { new Color(0.3f, 0.62f, 0.25f), new Color(0.42f, 0.72f, 0.28f), new Color(0.22f, 0.5f, 0.3f) };
            Transform tufts = LabBuild.Empty(root, "Grass tufts", Vector3.zero);
            for (int i = 0; i < 110; i++)
            {
                Vector2 p = Ring(rng, 3f, 40f);
                Material m = mats.Lit(greens[i % 3], 0.1f);
                float s = Rand(rng, 0.7f, 1.3f);
                for (int b = 0; b < 3; b++)
                {
                    Prop(tufts, LabMeshes.Cone, "Blade", new Vector3(p.x + (b - 1) * 0.08f, 0.18f * s, p.y), new Vector3(0.09f, 0.38f * s, 0.09f),
                        new Vector3(Rand(rng, -15f, 15f), 0f, (b - 1) * 14f), m, false);
                }
            }

            Color[] petals = { new Color(1f, 0.45f, 0.65f), new Color(1f, 0.85f, 0.25f), new Color(0.95f, 0.95f, 1f), new Color(0.65f, 0.45f, 1f) };
            Transform flowers = LabBuild.Empty(root, "Flowers", Vector3.zero);
            for (int i = 0; i < 50; i++)
            {
                Vector2 p = Ring(rng, 3f, 38f);
                Prop(flowers, LabMeshes.Sphere, "Flower", new Vector3(p.x, 0.14f, p.y), Vector3.one * Rand(rng, 0.14f, 0.24f), Vector3.zero,
                    mats.Lit(petals[i % 4], 0.2f), false);
            }

            Transform trees = LabBuild.Empty(root, "Trees", Vector3.zero);
            Color[] canopy = { new Color(0.2f, 0.55f, 0.28f), new Color(0.95f, 0.6f, 0.15f), new Color(0.15f, 0.6f, 0.55f), new Color(0.85f, 0.3f, 0.45f), new Color(0.35f, 0.7f, 0.25f) };
            Material bark = mats.Lit(new Color(0.42f, 0.28f, 0.18f), 0.1f);
            for (int i = 0; i < 24; i++)
            {
                Vector2 p = Ring(rng, 13f, 46f);
                float s = Rand(rng, 0.8f, 1.4f);
                Transform t = LabBuild.Empty(trees, "Tree " + i, new Vector3(p.x, 0f, p.y));
                t.localRotation = Quaternion.Euler(0f, Rand(rng, 0f, 360f), 0f);
                t.localScale = Vector3.one * s;
                Material leaf = mats.Lit(canopy[i % canopy.Length], 0.25f);
                Prop(t, LabMeshes.Cylinder, "Trunk", new Vector3(0f, 0.7f, 0f), new Vector3(0.32f, 0.7f, 0.32f), Vector3.zero, bark);
                if (i % 3 == 0)
                {
                    Prop(t, LabMeshes.Cone, "Layer1", new Vector3(0f, 2.0f, 0f), new Vector3(2.4f, 1.7f, 2.4f), Vector3.zero, leaf);
                    Prop(t, LabMeshes.Cone, "Layer2", new Vector3(0f, 3.1f, 0f), new Vector3(1.8f, 1.5f, 1.8f), Vector3.zero, leaf);
                    Prop(t, LabMeshes.Cone, "Layer3", new Vector3(0f, 4.0f, 0f), new Vector3(1.1f, 1.3f, 1.1f), Vector3.zero, leaf);
                }
                else
                {
                    Prop(t, LabMeshes.Sphere, "Canopy", new Vector3(0f, 2.9f, 0f), new Vector3(2.8f, 2.3f, 2.8f), Vector3.zero, leaf);
                    Prop(t, LabMeshes.Sphere, "CanopyB", new Vector3(0.9f, 2.4f, 0.4f), new Vector3(1.6f, 1.4f, 1.6f), Vector3.zero, leaf);
                }
            }

            Transform rocks = LabBuild.Empty(root, "Rocks", Vector3.zero);
            Color[] stones = { new Color(0.5f, 0.5f, 0.52f), new Color(0.58f, 0.52f, 0.46f), new Color(0.42f, 0.44f, 0.5f) };
            for (int i = 0; i < 26; i++)
            {
                Vector2 p = Ring(rng, 8f, 46f);
                float s = Rand(rng, 0.7f, 2.4f);
                Prop(rocks, LabMeshes.Rock(i % 4), "Rock", new Vector3(p.x, s * 0.25f, p.y),
                    new Vector3(s, s * Rand(rng, 0.7f, 1.1f), s * Rand(rng, 0.8f, 1.2f)), new Vector3(0f, Rand(rng, 0f, 360f), 0f), mats.Lit(stones[i % 3], 0.15f));
            }

            Transform bushes = LabBuild.Empty(root, "Bushes", Vector3.zero);
            for (int i = 0; i < 14; i++)
            {
                Vector2 p = Ring(rng, 10f, 40f);
                Prop(bushes, LabMeshes.Sphere, "Bush", new Vector3(p.x, 0.4f, p.y), new Vector3(1.3f, 0.9f, 1.2f) * Rand(rng, 0.8f, 1.3f), Vector3.zero,
                    mats.Lit(new Color(0.18f, 0.48f, 0.25f), 0.2f));
            }

            BuildRuins(root, rng);
        }

        private void BuildRuins(Transform root, System.Random rng)
        {
            Transform ruins = LabBuild.Empty(root, "Ancient ruins", Vector3.zero);
            Material stone = mats.Lit(new Color(0.66f, 0.63f, 0.56f), 0.2f);
            Material stoneDark = mats.Lit(new Color(0.5f, 0.48f, 0.44f), 0.2f);
            Material moss = mats.Lit(new Color(0.3f, 0.55f, 0.25f), 0.1f);
            Material rune = mats.Lit(new Color(0.1f, 0.4f, 0.35f), new Color(0.2f, 1f, 0.8f) * 2f, 0f);

            // partial ring of pillars to the north (top of the gameplay view)
            for (int i = 0; i < 9; i++)
            {
                float ang = Mathf.Deg2Rad * (28f + i * 15.5f);
                Vector3 c = new Vector3(Mathf.Cos(ang) * 21f, 0f, Mathf.Sin(ang) * 21f);
                float h = (i % 3 == 1) ? Rand(rng, 1.4f, 2.2f) : Rand(rng, 3.2f, 5.2f);
                Prop(ruins, LabMeshes.Cube, "Base", c + new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.3f, 1.6f), Vector3.zero, stoneDark);
                Prop(ruins, LabMeshes.Cylinder, "Pillar", c + new Vector3(0f, 0.3f + h * 0.5f, 0f), new Vector3(1f, h * 0.5f, 1f), Vector3.zero, stone);
                if (h > 3f)
                {
                    Prop(ruins, LabMeshes.Cube, "Capital", c + new Vector3(0f, 0.3f + h + 0.12f, 0f), new Vector3(1.4f, 0.25f, 1.4f), Vector3.zero, stoneDark);
                    Prop(ruins, LabMeshes.Cube, "Rune", c + new Vector3(-Mathf.Cos(ang) * 0.52f, 1.6f, -Mathf.Sin(ang) * 0.52f),
                        new Vector3(0.1f, 0.5f, 0.25f), new Vector3(0f, -ang * Mathf.Rad2Deg, 0f), rune, false);
                }
                else
                {
                    Prop(ruins, LabMeshes.Cube, "Moss", c + new Vector3(0f, 0.3f + h + 0.04f, 0f), new Vector3(1.0f, 0.1f, 1.0f), Vector3.zero, moss);
                    Prop(ruins, LabMeshes.Rock(i % 4), "Rubble", c + new Vector3(1.3f, 0.3f, 0.6f), Vector3.one * 0.8f, Vector3.zero, stoneDark);
                }
            }

            // two arches
            for (int k = 0; k < 2; k++)
            {
                Vector3 c = new Vector3(k == 0 ? -9f : 11f, 0f, 30f + k * 2f);
                Prop(ruins, LabMeshes.Cube, "ArchL", c + new Vector3(-2f, 2.2f, 0f), new Vector3(1.2f, 4.4f, 1.2f), Vector3.zero, stone);
                Prop(ruins, LabMeshes.Cube, "ArchR", c + new Vector3(2f, 2.2f, 0f), new Vector3(1.2f, 4.4f, 1.2f), Vector3.zero, stone);
                Prop(ruins, LabMeshes.Cube, "Lintel", c + new Vector3(0f, 4.7f, 0f), new Vector3(5.6f, 0.9f, 1.4f), new Vector3(0f, 0f, k == 0 ? 0f : 4f), stoneDark);
                Prop(ruins, LabMeshes.Cube, "Keystone", c + new Vector3(0f, 5.3f, 0f), new Vector3(0.8f, 0.4f, 1.2f), Vector3.zero, rune, false);
            }

            // low wall and platform with floating crystal
            Prop(ruins, LabMeshes.Cube, "Platform", new Vector3(0f, 0.25f, 34f), new Vector3(12f, 0.5f, 7f), Vector3.zero, stoneDark);
            Prop(ruins, LabMeshes.Cube, "Step", new Vector3(0f, 0.12f, 30.2f), new Vector3(8f, 0.25f, 1.2f), Vector3.zero, stone);
            for (int i = 0; i < 6; i++)
                Prop(ruins, LabMeshes.Cube, "WallBlock", new Vector3(-17f + i * 1.7f, 0.5f + (i % 2) * 0.25f, 27f), new Vector3(1.6f, 1f + (i % 2) * 0.5f, 1.2f), Vector3.zero, stone);
            Material crystal = mats.Lit(new Color(0.5f, 0.2f, 0.7f), new Color(0.9f, 0.4f, 1f) * 2.2f, 0.5f);
            Prop(ruins, LabMeshes.Cube, "Crystal", new Vector3(0f, 2.2f, 34f), new Vector3(0.7f, 1.3f, 0.7f), new Vector3(35f, 45f, 20f), crystal, false);
        }

        // ------------------------------------------------------------ Facility
        private void BuildFacility(Transform root, System.Random rng)
        {
            Material floor = mats.Lit(new Color(0.17f, 0.19f, 0.23f), 0.2f);
            Material seam = mats.Lit(new Color(0.3f, 0.33f, 0.4f), 0.2f);
            Material steel = mats.Lit(new Color(0.33f, 0.36f, 0.42f), 0.45f);
            Material steelDark = mats.Lit(new Color(0.2f, 0.22f, 0.27f), 0.4f);
            Material yellow = mats.Lit(new Color(0.95f, 0.75f, 0.1f), 0.3f);
            Material black = mats.Lit(new Color(0.05f, 0.05f, 0.06f), 0.2f);
            Material cyan = mats.Lit(new Color(0.05f, 0.2f, 0.25f), new Color(0.2f, 0.85f, 1f) * 2.5f, 0f);
            Material orange = mats.Lit(new Color(0.3f, 0.12f, 0.02f), new Color(1f, 0.5f, 0.1f) * 2.5f, 0f);
            Material green = mats.Lit(new Color(0.05f, 0.25f, 0.05f), new Color(0.2f, 1f, 0.3f) * 2.5f, 0f);
            Material red = mats.Lit(new Color(0.3f, 0.03f, 0.03f), new Color(1f, 0.15f, 0.1f) * 2.5f, 0f);

            Prop(root, LabMeshes.Cube, "Floor", new Vector3(0f, -0.2f, 0f), new Vector3(140f, 0.4f, 140f), Vector3.zero, floor, false);

            Transform seams = LabBuild.Empty(root, "Floor seams", Vector3.zero);
            for (int k = -36; k <= 36; k += 6)
            {
                Prop(seams, LabMeshes.Cube, "SeamX", new Vector3(k, 0.01f, 0f), new Vector3(0.1f, 0.02f, 76f), Vector3.zero, seam, false);
                Prop(seams, LabMeshes.Cube, "SeamZ", new Vector3(0f, 0.01f, k), new Vector3(76f, 0.02f, 0.1f), Vector3.zero, seam, false);
            }

            // hazard ring
            Transform hazard = LabBuild.Empty(root, "Hazard markings", Vector3.zero);
            for (int i = 0; i < 40; i++)
            {
                float aDeg = i * 9f;
                float a = aDeg * Mathf.Deg2Rad;
                Prop(hazard, LabMeshes.Cube, "Stripe", new Vector3(Mathf.Cos(a) * 11.5f, 0.02f, Mathf.Sin(a) * 11.5f), new Vector3(1.9f, 0.03f, 0.7f),
                    new Vector3(0f, -(aDeg + 90f), 0f), i % 2 == 0 ? yellow : black, false);
            }
            for (int i = 0; i < 16; i++)
                Prop(hazard, LabMeshes.Cube, "BayStripe", new Vector3(-9.5f + i * 1.25f, 0.02f, 22f), new Vector3(1.2f, 0.03f, 1.1f),
                    new Vector3(0f, 25f, 0f), i % 2 == 0 ? yellow : black, false);

            // floor light strips
            Transform strips = LabBuild.Empty(root, "Light strips", Vector3.zero);
            Prop(strips, LabMeshes.Cube, "StripN", new Vector3(0f, 0.03f, 17f), new Vector3(14f, 0.04f, 0.25f), Vector3.zero, cyan, false);
            Prop(strips, LabMeshes.Cube, "StripE", new Vector3(17f, 0.03f, 0f), new Vector3(0.25f, 0.04f, 14f), Vector3.zero, orange, false);
            Prop(strips, LabMeshes.Cube, "StripW", new Vector3(-17f, 0.03f, 0f), new Vector3(0.25f, 0.04f, 14f), Vector3.zero, orange, false);
            Prop(strips, LabMeshes.Cube, "StripS", new Vector3(0f, 0.03f, -17f), new Vector3(14f, 0.04f, 0.25f), Vector3.zero, cyan, false);

            // machines on the north arc
            Transform machines = LabBuild.Empty(root, "Machinery", Vector3.zero);
            for (int i = 0; i < 7; i++)
            {
                float ang = Mathf.Deg2Rad * (22f + i * 22f);
                float r = 21f + (i % 2) * 5f;
                Vector3 c = new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                Transform m = LabBuild.Empty(machines, "Machine " + i, c);
                m.localRotation = Quaternion.Euler(0f, -(ang * Mathf.Rad2Deg + 90f), 0f);
                if (i % 3 == 2)
                {
                    Prop(m, LabMeshes.Cylinder, "Tank", new Vector3(0f, 2.2f, 0f), new Vector3(2.6f, 2.2f, 2.6f), Vector3.zero, steel);
                    Prop(m, LabMeshes.Sphere, "Dome", new Vector3(0f, 4.4f, 0f), new Vector3(2.6f, 1.2f, 2.6f), Vector3.zero, steel);
                    Prop(m, LabMeshes.Cylinder, "Band1", new Vector3(0f, 1.2f, 0f), new Vector3(2.7f, 0.12f, 2.7f), Vector3.zero, yellow);
                    Prop(m, LabMeshes.Cylinder, "Band2", new Vector3(0f, 3.2f, 0f), new Vector3(2.7f, 0.12f, 2.7f), Vector3.zero, yellow);
                    Prop(m, LabMeshes.Cube, "Gauge", new Vector3(0f, 2.2f, 1.33f), new Vector3(0.7f, 0.5f, 0.1f), Vector3.zero, i % 2 == 0 ? cyan : orange, false);
                }
                else
                {
                    Prop(m, LabMeshes.Cube, "Body", new Vector3(0f, 1.4f, 0f), new Vector3(3.6f, 2.8f, 2.4f), Vector3.zero, steel);
                    Prop(m, LabMeshes.Cube, "Panel", new Vector3(0f, 1.6f, 1.22f), new Vector3(2.4f, 1.2f, 0.1f), Vector3.zero, steelDark);
                    Prop(m, LabMeshes.Cube, "Screen", new Vector3(-0.5f, 1.8f, 1.28f), new Vector3(1.0f, 0.6f, 0.06f), Vector3.zero, cyan, false);
                    Prop(m, LabMeshes.Cube, "LightA", new Vector3(0.6f, 1.95f, 1.28f), new Vector3(0.18f, 0.18f, 0.06f), Vector3.zero, green, false);
                    Prop(m, LabMeshes.Cube, "LightB", new Vector3(0.9f, 1.95f, 1.28f), new Vector3(0.18f, 0.18f, 0.06f), Vector3.zero, orange, false);
                    Prop(m, LabMeshes.Cube, "LightC", new Vector3(1.2f, 1.95f, 1.28f), new Vector3(0.18f, 0.18f, 0.06f), Vector3.zero, red, false);
                    Prop(m, LabMeshes.Cylinder, "Vent", new Vector3(0.9f, 3.1f, 0f), new Vector3(0.9f, 0.35f, 0.9f), Vector3.zero, steelDark);
                    Prop(m, LabMeshes.Cube, "TopStrip", new Vector3(0f, 2.85f, 1.1f), new Vector3(3.4f, 0.08f, 0.1f), Vector3.zero, i % 2 == 0 ? orange : cyan, false);
                }
                Prop(m, LabMeshes.Cube, "Pad", new Vector3(0f, 0.05f, 0f), new Vector3(4.4f, 0.1f, 3.4f), Vector3.zero, steelDark, false);

                // lights on every machine, capped at 7 point lights
                GameObject lg = new GameObject("Point Light " + i);
                lg.transform.SetParent(m, false);
                lg.transform.localPosition = new Vector3(0f, 3.4f, 1.9f);
                Light l = lg.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = i % 2 == 0 ? new Color(0.3f, 0.85f, 1f) : new Color(1f, 0.6f, 0.2f);
                l.intensity = 6f;
                l.range = 13f;
                l.shadows = LightShadows.None;
            }

            // pipes along the back wall
            Transform pipes = LabBuild.Empty(root, "Pipes", Vector3.zero);
            Material[] pipeMats = { steel, yellow, mats.Lit(new Color(0.25f, 0.4f, 0.55f), 0.4f) };
            for (int p = 0; p < 3; p++)
            {
                Prop(pipes, LabMeshes.Cylinder, "Pipe" + p, new Vector3(0f, 1.2f + p * 1.2f, 31f), new Vector3(0.5f, 36f, 0.5f), new Vector3(0f, 0f, 90f), pipeMats[p]);
                for (int s = -30; s <= 30; s += 6)
                {
                    Prop(pipes, LabMeshes.Cube, "Bracket", new Vector3(s, 1.2f + p * 1.2f - 0.4f, 31f), new Vector3(0.25f, 0.8f, 0.7f), Vector3.zero, steelDark);
                    if (p == 1 && s % 12 == 0)
                        Prop(pipes, LabMeshes.Cylinder, "Flange", new Vector3(s + 1f, 2.4f, 31f), new Vector3(0.75f, 0.15f, 0.75f), new Vector3(0f, 0f, 90f), black);
                }
            }
            for (int s = -2; s <= 2; s++)
            {
                float x = s * 12f;
                Prop(pipes, LabMeshes.Cylinder, "Riser", new Vector3(x, 3f, 29.5f), new Vector3(0.4f, 3f, 0.4f), Vector3.zero, steel);
                Prop(pipes, LabMeshes.Sphere, "Elbow", new Vector3(x, 6.05f, 29.5f), Vector3.one * 0.5f, Vector3.zero, steel);
            }

            // back wall with window strips
            Prop(root, LabMeshes.Cube, "BackWall", new Vector3(0f, 5f, 34f), new Vector3(90f, 10f, 1f), Vector3.zero, steelDark);
            for (int s = -32; s <= 32; s += 8)
                Prop(root, LabMeshes.Cube, "Window", new Vector3(s, 7.5f, 33.4f), new Vector3(4f, 0.35f, 0.1f), Vector3.zero, (s / 8) % 2 == 0 ? cyan : orange, false);

            // catwalk
            Transform walk = LabBuild.Empty(root, "Catwalk", new Vector3(-24f, 0f, 14f));
            Prop(walk, LabMeshes.Cube, "Deck", new Vector3(0f, 3f, 0f), new Vector3(3.2f, 0.18f, 16f), Vector3.zero, steel);
            for (int i = 0; i < 5; i++)
                Prop(walk, LabMeshes.Cylinder, "Support", new Vector3(i % 2 == 0 ? -1.4f : 1.4f, 1.5f, -7f + i * 3.5f), new Vector3(0.18f, 1.5f, 0.18f), Vector3.zero, steelDark);
            Prop(walk, LabMeshes.Cube, "RailL", new Vector3(-1.55f, 3.55f, 0f), new Vector3(0.06f, 0.06f, 16f), Vector3.zero, yellow);
            Prop(walk, LabMeshes.Cube, "RailR", new Vector3(1.55f, 3.55f, 0f), new Vector3(0.06f, 0.06f, 16f), Vector3.zero, yellow);

            // pillars with emissive strips at the edges
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Deg2Rad * (i * 45f + 10f);
                Vector3 c = new Vector3(Mathf.Cos(a) * 36f, 0f, Mathf.Sin(a) * 36f);
                if (InShowcase(c.x, c.z)) continue;
                Prop(root, LabMeshes.Cube, "Pillar", c + new Vector3(0f, 4f, 0f), new Vector3(2f, 8f, 2f), Vector3.zero, steel);
                Prop(root, LabMeshes.Cube, "PillarStrip", c + new Vector3(-Mathf.Cos(a) * 1.02f, 4f, -Mathf.Sin(a) * 1.02f), new Vector3(0.12f, 6f, 0.12f), Vector3.zero, i % 2 == 0 ? cyan : orange, false);
            }

            // one overhead spotlight
            GameObject sg = new GameObject("Spot Light");
            sg.transform.SetParent(root, false);
            sg.transform.localPosition = new Vector3(0f, 16f, 8f);
            sg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Light spot = sg.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 70f;
            spot.innerSpotAngle = 35f;
            spot.range = 32f;
            spot.intensity = 14f;
            spot.color = new Color(0.8f, 0.9f, 1f);
            spot.shadows = LightShadows.None;
        }
    }
}
#endif
