#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace InfinityForge.StyleLab
{
    public enum LabKind { Player = 0, Swarmer = 1, Brute = 2, Spitter = 3 }

    public enum OutlineRole { Ordinary, Selected }

    /// <summary>One lab character with a few animatable parts (cosmetic movement for readability tests).</summary>
    public class LabActor
    {
        public LabKind kind;
        public Transform root;        // placed in the world (feet at y=0, faces +Z)
        public Transform visual;      // bobbed/swayed
        public Transform[] legs = new Transform[0];
        public Quaternion[] legBase = new Quaternion[0];
        public Transform[] arms = new Transform[0];
        public Quaternion[] armBase = new Quaternion[0];
        public Transform pulse;       // spitter sac
        public Vector3 pulseBase = Vector3.one;
        public Transform head;        // nods / sways
        public Transform muzzle;      // spit point or gun muzzle
        public float phase;

        private Renderer[] outlineRenderers = new Renderer[0];
        private Material[] outlineMain = new Material[0];
        private float[] outlineWidth = new float[0];
        private bool outlineApplied;
        private OutlineRole outlineRole;

        public void CollectOutlines()
        {
            LabOutlinePart[] parts = root.GetComponentsInChildren<LabOutlinePart>(true);
            outlineRenderers = new Renderer[parts.Length];
            outlineMain = new Material[parts.Length];
            outlineWidth = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                Renderer r = parts[i].GetComponent<Renderer>();
                outlineRenderers[i] = r;
                outlineMain[i] = r.sharedMaterial;
                outlineWidth[i] = parts[i].width;
            }
            outlineApplied = false;
        }

        /// <summary>Ordinary = the profile's normal outline (hidden in Faceted Natural); Selected = reserved special outline.</summary>
        public void SetOutline(LabMaterials mats, OutlineRole role)
        {
            if (outlineApplied && role == outlineRole) return;
            outlineApplied = true;
            outlineRole = role;
            for (int i = 0; i < outlineRenderers.Length; i++)
            {
                Material ol = mats.Outline(outlineWidth[i], role == OutlineRole.Selected);
                outlineRenderers[i].sharedMaterials = ol != null ? new[] { outlineMain[i], ol } : new[] { outlineMain[i] };
            }
        }

        public void Animate(float t, float move)
        {
            float time = t + phase;
            switch (kind)
            {
                case LabKind.Swarmer:
                {
                    float f = 16f;
                    visual.localPosition = new Vector3(0f, 0.04f * Mathf.Abs(Mathf.Sin(time * f * 0.5f)), 0f);
                    visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * f * 0.5f) * 4f);
                    for (int i = 0; i < legs.Length; i++)
                        legs[i].localRotation = legBase[i] * Quaternion.Euler(Mathf.Sin(time * f + i * 1.9f) * 38f * Mathf.Max(0.3f, move), 0f, 0f);
                    break;
                }
                case LabKind.Brute:
                {
                    float f = 3.2f;
                    visual.localPosition = new Vector3(0f, 0.12f * Mathf.Abs(Mathf.Sin(time * f * 0.5f)) * Mathf.Max(0.3f, move), 0f);
                    visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * f * 0.5f) * 3f);
                    for (int i = 0; i < arms.Length; i++)
                        arms[i].localRotation = armBase[i] * Quaternion.Euler(Mathf.Sin(time * f * 0.5f + i * Mathf.PI) * 28f, 0f, 0f);
                    for (int i = 0; i < legs.Length; i++)
                        legs[i].localRotation = legBase[i] * Quaternion.Euler(Mathf.Sin(time * f * 0.5f + i * Mathf.PI) * 22f * Mathf.Max(0.3f, move), 0f, 0f);
                    break;
                }
                case LabKind.Spitter:
                {
                    visual.localPosition = new Vector3(0f, 0.15f + 0.1f * Mathf.Sin(time * 2.2f), 0f);
                    visual.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.3f) * 3f, 0f, Mathf.Sin(time * 1.7f) * 4f);
                    if (pulse != null) pulse.localScale = pulseBase * (1f + 0.14f * Mathf.Sin(time * 5.5f));
                    if (head != null) head.localRotation = Quaternion.Euler(Mathf.Sin(time * 2.6f) * 9f, 0f, 0f);
                    for (int i = 0; i < legs.Length; i++)
                        legs[i].localRotation = legBase[i] * Quaternion.Euler(Mathf.Sin(time * 2.4f + i * 2.1f) * 16f, 0f, Mathf.Sin(time * 1.9f + i) * 10f);
                    break;
                }
                default: // Player
                {
                    float f = 9f;
                    float m = Mathf.Clamp01(move);
                    visual.localPosition = new Vector3(0f, (0.03f + 0.04f * m) * Mathf.Abs(Mathf.Sin(time * f * 0.5f)), 0f);
                    for (int i = 0; i < legs.Length; i++)
                        legs[i].localRotation = legBase[i] * Quaternion.Euler(Mathf.Sin(time * f + i * Mathf.PI) * 30f * m, 0f, 0f);
                    for (int i = 0; i < arms.Length; i++)
                        arms[i].localRotation = armBase[i] * Quaternion.Euler(Mathf.Sin(time * f + i * Mathf.PI + Mathf.PI) * 24f * m, 0f, 0f);
                    if (head != null) head.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 4f) * 8f * (0.4f + m));
                    break;
                }
            }
        }
    }

    /// <summary>Preliminary procedural models (V1.2): player, three enemies and three weapons from primitive parts.</summary>
    public static class LabModels
    {
        private static Transform P(LabMaterials mats, Transform parent, Mesh mesh, string name, Vector3 pos, Vector3 scale,
            Material mat, float outlineWorld = 0f, Vector3 euler = default(Vector3), bool shadows = true)
        {
            Transform t = LabBuild.Part(parent, mesh, name, pos, scale, euler, mat, null, shadows);
            if (outlineWorld > 0f)
            {
                LabOutlinePart op = t.gameObject.AddComponent<LabOutlinePart>();
                op.width = outlineWorld / Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            }
            return t;
        }

        private static Transform Pivot(Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            Transform t = LabBuild.Empty(parent, name, pos);
            t.localRotation = rot;
            return t;
        }

        private static Color Glow(float r, float g, float b, float k)
        {
            return new Color(r * k, g * k, b * k, 1f);
        }

        // ------------------------------------------------------------------ player
        public static LabActor BuildPlayer(LabMaterials mats, Transform parent)
        {
            LabActor a = new LabActor { kind = LabKind.Player };
            a.root = LabBuild.Empty(parent, "Player", Vector3.zero);
            a.visual = LabBuild.Empty(a.root, "Visual", Vector3.zero);
            Transform v = a.visual;

            Material armor = mats.LitSmooth(new Color(0.8f, 0.86f, 0.96f), 0.5f);
            Material suit = mats.LitSmooth(new Color(0.16f, 0.2f, 0.3f), 0.35f);
            Material leather = mats.LitSmooth(new Color(0.72f, 0.42f, 0.2f), 0.3f);
            Material cyan = mats.LitSmooth(new Color(0.1f, 0.3f, 0.4f), Glow(0.2f, 0.85f, 1f, 2f), 0f);
            Material dark = mats.LitSmooth(new Color(0.1f, 0.12f, 0.16f), 0.3f);

            // legs
            Transform[] legs = new Transform[2];
            Quaternion[] legBase = { Quaternion.identity, Quaternion.identity };
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -0.17f : 0.17f;
                legs[i] = Pivot(v, "Leg" + i, new Vector3(sx, 0.9f, 0f), Quaternion.identity);
                P(mats, legs[i], LabMeshes.Cylinder, "Shin", new Vector3(0f, -0.45f, 0f), new Vector3(0.22f, 0.45f, 0.22f), suit);
                P(mats, legs[i], LabMeshes.Cube, "Boot", new Vector3(0f, -0.83f, 0.05f), new Vector3(0.26f, 0.14f, 0.38f), dark);
            }
            a.legs = legs; a.legBase = legBase;

            // torso and gear
            P(mats, v, LabMeshes.Capsule, "Torso", new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 0.36f, 0.34f), suit, 0.035f);
            P(mats, v, LabMeshes.Cube, "ChestPlate", new Vector3(0f, 1.27f, 0.17f), new Vector3(0.44f, 0.3f, 0.1f), armor);
            P(mats, v, LabMeshes.Cube, "Core", new Vector3(0f, 1.28f, 0.23f), new Vector3(0.12f, 0.12f, 0.04f), cyan, 0f, default(Vector3), false);
            P(mats, v, LabMeshes.Cylinder, "Belt", new Vector3(0f, 0.97f, 0f), new Vector3(0.5f, 0.05f, 0.36f), leather);
            P(mats, v, LabMeshes.Sphere, "ShoulderL", new Vector3(-0.34f, 1.5f, 0f), new Vector3(0.3f, 0.25f, 0.3f), armor, 0.03f);
            P(mats, v, LabMeshes.Sphere, "ShoulderR", new Vector3(0.34f, 1.5f, 0f), new Vector3(0.3f, 0.25f, 0.3f), armor, 0.03f);

            // arms: left swings, right holds the weapon pointing forward
            Quaternion rightBase = Quaternion.Euler(-70f, 0f, 0f);
            Transform armL = Pivot(v, "ArmL", new Vector3(-0.36f, 1.46f, 0f), Quaternion.identity);
            P(mats, armL, LabMeshes.Cylinder, "Arm", new Vector3(0f, -0.28f, 0f), new Vector3(0.14f, 0.3f, 0.14f), suit);
            P(mats, armL, LabMeshes.Cube, "Gauntlet", new Vector3(0f, -0.58f, 0.02f), new Vector3(0.17f, 0.2f, 0.17f), armor);
            Transform armR = Pivot(v, "ArmR", new Vector3(0.36f, 1.46f, 0f), rightBase);
            P(mats, armR, LabMeshes.Cylinder, "Arm", new Vector3(0f, -0.28f, 0f), new Vector3(0.14f, 0.3f, 0.14f), suit);
            P(mats, armR, LabMeshes.Cube, "Gauntlet", new Vector3(0f, -0.58f, 0.02f), new Vector3(0.17f, 0.2f, 0.17f), armor);
            a.arms = new[] { armL };
            a.armBase = new[] { Quaternion.identity };

            // head
            P(mats, v, LabMeshes.Sphere, "Helmet", new Vector3(0f, 1.78f, 0f), new Vector3(0.34f, 0.34f, 0.36f), armor, 0.03f);
            P(mats, v, LabMeshes.Sphere, "Visor", new Vector3(0f, 1.78f, 0.13f), new Vector3(0.28f, 0.13f, 0.2f), cyan, 0f, default(Vector3), false);
            Transform ant = Pivot(v, "Antenna", new Vector3(0.15f, 1.93f, -0.05f), Quaternion.identity);
            P(mats, ant, LabMeshes.Cylinder, "Rod", new Vector3(0f, 0.12f, 0f), new Vector3(0.03f, 0.12f, 0.03f), dark);
            P(mats, ant, LabMeshes.Sphere, "Tip", new Vector3(0f, 0.26f, 0f), Vector3.one * 0.07f, cyan, 0f, default(Vector3), false);
            a.head = ant;

            // adventure pack
            P(mats, v, LabMeshes.Cube, "Backpack", new Vector3(0f, 1.25f, -0.27f), new Vector3(0.4f, 0.5f, 0.22f), leather);
            P(mats, v, LabMeshes.Cylinder, "Bedroll", new Vector3(0f, 1.58f, -0.3f), new Vector3(0.15f, 0.24f, 0.15f), leather, 0f, new Vector3(0f, 0f, 90f));
            P(mats, v, LabMeshes.Cylinder, "CellL", new Vector3(-0.15f, 1.2f, -0.42f), new Vector3(0.1f, 0.2f, 0.1f), cyan, 0f, default(Vector3), false);
            P(mats, v, LabMeshes.Cylinder, "CellR", new Vector3(0.15f, 1.2f, -0.42f), new Vector3(0.1f, 0.2f, 0.1f), cyan, 0f, default(Vector3), false);

            // weapon mount at the right hand
            a.muzzle = LabBuild.Empty(v, "WeaponMount", new Vector3(0.36f, 1.27f, 0.5f));
            a.CollectOutlines();
            a.SetOutline(mats, OutlineRole.Ordinary);
            return a;
        }

        // ------------------------------------------------------------------ swarmer
        public static LabActor BuildSwarmer(LabMaterials mats, Transform parent)
        {
            LabActor a = new LabActor { kind = LabKind.Swarmer };
            a.root = LabBuild.Empty(parent, "Swarmer", Vector3.zero);
            a.visual = LabBuild.Empty(a.root, "Visual", Vector3.zero);
            Transform v = a.visual;
            Material shell = mats.LitSmooth(new Color(0.95f, 0.4f, 0.12f), new Color(0.15f, 0.04f, 0f), 0.5f);
            Material dark = mats.LitSmooth(new Color(0.22f, 0.08f, 0.06f), 0.3f);
            Material eye = mats.LitSmooth(new Color(1f, 0.9f, 0.3f), Glow(1f, 0.9f, 0.3f, 2.2f), 0f);

            P(mats, v, LabMeshes.Sphere, "Body", new Vector3(0f, 0.28f, 0f), new Vector3(0.5f, 0.34f, 0.62f), shell, 0.025f);
            P(mats, v, LabMeshes.Sphere, "Head", new Vector3(0f, 0.3f, 0.34f), new Vector3(0.3f, 0.26f, 0.3f), shell, 0.025f);
            P(mats, v, LabMeshes.Sphere, "EyeL", new Vector3(-0.09f, 0.36f, 0.47f), Vector3.one * 0.1f, eye, 0f, default(Vector3), false);
            P(mats, v, LabMeshes.Sphere, "EyeR", new Vector3(0.09f, 0.36f, 0.47f), Vector3.one * 0.1f, eye, 0f, default(Vector3), false);
            for (int i = 0; i < 3; i++)
                P(mats, v, LabMeshes.Cone, "Spike" + i, new Vector3(0f, 0.5f, -0.18f + i * 0.17f), new Vector3(0.12f, 0.22f, 0.12f), dark);

            Transform[] legs = new Transform[6];
            Quaternion[] bases = new Quaternion[6];
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = -0.2f + (i / 2) * 0.2f;
                bases[i] = Quaternion.Euler(0f, 0f, -side * 38f);
                legs[i] = Pivot(v, "Leg" + i, new Vector3(side * 0.2f, 0.24f, z), bases[i]);
                P(mats, legs[i], LabMeshes.Cylinder, "Seg", new Vector3(0f, -0.15f, 0f), new Vector3(0.05f, 0.16f, 0.05f), dark);
            }
            a.legs = legs; a.legBase = bases;
            a.CollectOutlines();
            a.SetOutline(mats, OutlineRole.Ordinary);
            return a;
        }

        // ------------------------------------------------------------------ brute
        public static LabActor BuildBrute(LabMaterials mats, Transform parent)
        {
            LabActor a = new LabActor { kind = LabKind.Brute };
            a.root = LabBuild.Empty(parent, "Brute", Vector3.zero);
            a.visual = LabBuild.Empty(a.root, "Visual", Vector3.zero);
            Transform v = a.visual;
            Material hide = mats.LitSmooth(new Color(0.46f, 0.12f, 0.2f), 0.4f);
            Material plate = mats.LitSmooth(new Color(0.2f, 0.18f, 0.24f), 0.5f);
            Material glow = mats.LitSmooth(new Color(0.5f, 0.2f, 0.05f), Glow(1f, 0.45f, 0.1f, 2.5f), 0f);

            Transform[] legs = new Transform[2];
            Quaternion[] legBase = { Quaternion.identity, Quaternion.identity };
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -0.42f : 0.42f;
                legs[i] = Pivot(v, "Leg" + i, new Vector3(sx, 0.9f, 0f), Quaternion.identity);
                P(mats, legs[i], LabMeshes.Cylinder, "Thigh", new Vector3(0f, -0.45f, 0f), new Vector3(0.6f, 0.45f, 0.6f), hide);
                P(mats, legs[i], LabMeshes.Cube, "Foot", new Vector3(0f, -0.82f, 0.12f), new Vector3(0.66f, 0.22f, 0.9f), plate);
            }
            a.legs = legs; a.legBase = legBase;

            P(mats, v, LabMeshes.Sphere, "Torso", new Vector3(0f, 1.55f, 0f), new Vector3(1.5f, 1.3f, 1.1f), hide, 0.05f);
            P(mats, v, LabMeshes.Cube, "ChestPlate", new Vector3(0f, 1.6f, 0.46f), new Vector3(1f, 0.8f, 0.3f), plate);
            P(mats, v, LabMeshes.Cube, "Crack", new Vector3(0f, 1.6f, 0.63f), new Vector3(0.08f, 0.6f, 0.05f), glow, 0f, default(Vector3), false);
            P(mats, v, LabMeshes.Cube, "CrackL", new Vector3(-0.2f, 1.75f, 0.63f), new Vector3(0.06f, 0.35f, 0.05f), glow, 0f, new Vector3(0f, 0f, 35f), false);
            P(mats, v, LabMeshes.Cube, "CrackR", new Vector3(0.2f, 1.75f, 0.63f), new Vector3(0.06f, 0.35f, 0.05f), glow, 0f, new Vector3(0f, 0f, -35f), false);

            P(mats, v, LabMeshes.Sphere, "Head", new Vector3(0f, 2.3f, 0.35f), new Vector3(0.5f, 0.42f, 0.5f), hide, 0.04f);
            P(mats, v, LabMeshes.Cube, "Jaw", new Vector3(0f, 2.12f, 0.52f), new Vector3(0.42f, 0.12f, 0.3f), plate);
            P(mats, v, LabMeshes.Sphere, "EyeL", new Vector3(-0.13f, 2.36f, 0.62f), Vector3.one * 0.12f, glow, 0f, default(Vector3), false);
            P(mats, v, LabMeshes.Sphere, "EyeR", new Vector3(0.13f, 2.36f, 0.62f), Vector3.one * 0.12f, glow, 0f, default(Vector3), false);

            Transform[] arms = new Transform[2];
            Quaternion[] armBase = { Quaternion.identity, Quaternion.identity };
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                P(mats, v, LabMeshes.Sphere, "Shoulder" + i, new Vector3(sx * 0.95f, 2.05f, 0f), Vector3.one * 0.72f, plate, 0.04f);
                P(mats, v, LabMeshes.Cone, "Spike" + i + "a", new Vector3(sx * 1.05f, 2.55f, 0f), new Vector3(0.22f, 0.5f, 0.22f), plate);
                P(mats, v, LabMeshes.Cone, "Spike" + i + "b", new Vector3(sx * 1.4f, 2.3f, 0f), new Vector3(0.2f, 0.45f, 0.2f), plate, 0f, new Vector3(0f, 0f, -sx * 60f));
                arms[i] = Pivot(v, "Arm" + i, new Vector3(sx * 1.0f, 1.95f, 0f), Quaternion.identity);
                P(mats, arms[i], LabMeshes.Cylinder, "Upper", new Vector3(0f, -0.5f, 0f), new Vector3(0.42f, 0.5f, 0.42f), hide);
                P(mats, arms[i], LabMeshes.Sphere, "Fist", new Vector3(0f, -1.15f, 0.08f), new Vector3(0.78f, 0.72f, 0.78f), hide, 0.04f);
            }
            a.arms = arms; a.armBase = armBase;
            a.CollectOutlines();
            a.SetOutline(mats, OutlineRole.Ordinary);
            return a;
        }

        // ------------------------------------------------------------------ spitter
        public static LabActor BuildSpitter(LabMaterials mats, Transform parent)
        {
            LabActor a = new LabActor { kind = LabKind.Spitter };
            a.root = LabBuild.Empty(parent, "Spitter", Vector3.zero);
            a.visual = LabBuild.Empty(a.root, "Visual", Vector3.zero);
            Transform v = a.visual;
            Material skin = mats.LitSmooth(new Color(0.4f, 0.72f, 0.22f), new Color(0.03f, 0.08f, 0f), 0.45f);
            Material dark = mats.LitSmooth(new Color(0.12f, 0.26f, 0.12f), 0.3f);
            Material acid = mats.LitSmooth(new Color(0.4f, 0.7f, 0.1f), Glow(0.6f, 1f, 0.1f, 2.2f), 0f);
            Material eye = mats.LitSmooth(new Color(1f, 0.9f, 0.2f), Glow(1f, 0.9f, 0.2f, 2f), 0f);

            P(mats, v, LabMeshes.Capsule, "Body", new Vector3(0f, 1f, 0f), new Vector3(0.45f, 0.55f, 0.45f), skin, 0.03f);
            Transform sac = P(mats, v, LabMeshes.Sphere, "AcidSac", new Vector3(0f, 0.95f, -0.38f), Vector3.one * 0.8f, acid, 0f, default(Vector3), false);
            a.pulse = sac; a.pulseBase = sac.localScale;
            for (int i = 0; i < 3; i++)
                P(mats, v, LabMeshes.Cone, "Spike" + i, new Vector3(0f, 1.45f - i * 0.02f, -0.12f - i * 0.12f), new Vector3(0.12f, 0.28f, 0.12f), dark, 0f, new Vector3(-20f * i, 0f, 0f));

            Transform head = Pivot(v, "Head", new Vector3(0f, 1.5f, 0.1f), Quaternion.identity);
            P(mats, head, LabMeshes.Cylinder, "Neck", new Vector3(0f, 0.1f, 0.08f), new Vector3(0.14f, 0.2f, 0.14f), skin, 0f, new Vector3(25f, 0f, 0f));
            P(mats, head, LabMeshes.Sphere, "Skull", new Vector3(0f, 0.28f, 0.2f), Vector3.one * 0.34f, skin, 0.03f);
            P(mats, head, LabMeshes.Cone, "Nozzle", new Vector3(0f, 0.26f, 0.46f), new Vector3(0.26f, 0.4f, 0.26f), dark, 0f, new Vector3(90f, 0f, 0f));
            P(mats, head, LabMeshes.Sphere, "EyeL", new Vector3(-0.1f, 0.38f, 0.32f), Vector3.one * 0.08f, eye, 0f, default(Vector3), false);
            P(mats, head, LabMeshes.Sphere, "EyeR", new Vector3(0.1f, 0.38f, 0.32f), Vector3.one * 0.08f, eye, 0f, default(Vector3), false);
            a.head = head;
            a.muzzle = LabBuild.Empty(head, "Muzzle", new Vector3(0f, 0.26f, 0.68f));

            Transform[] legs = new Transform[3];
            Quaternion[] bases = new Quaternion[3];
            for (int i = 0; i < 3; i++)
            {
                float ang = i * 120f + 30f;
                bases[i] = Quaternion.Euler(0f, ang, 0f) * Quaternion.Euler(0f, 0f, -22f);
                legs[i] = Pivot(v, "Tentacle" + i, new Vector3(0f, 0.6f, 0f), bases[i]);
                P(mats, legs[i], LabMeshes.Cylinder, "Seg", new Vector3(0f, -0.28f, 0f), new Vector3(0.09f, 0.3f, 0.09f), dark);
            }
            a.legs = legs; a.legBase = bases;
            a.CollectOutlines();
            a.SetOutline(mats, OutlineRole.Ordinary);
            return a;
        }

        // ------------------------------------------------------------------ weapons (grip at origin, barrel along +Z)
        public static Transform BuildWeapon(LabMaterials mats, Transform parent, int type, out Transform muzzle)
        {
            Transform root = LabBuild.Empty(parent, type == 0 ? "Pistol" : type == 1 ? "SMG" : "AssaultRifle", Vector3.zero);
            Material metal = mats.LitSmooth(new Color(0.2f, 0.21f, 0.25f), 0.45f);
            Material grip = mats.LitSmooth(new Color(0.28f, 0.18f, 0.12f), 0.3f);
            Material strip = mats.LitSmooth(new Color(0.1f, 0.25f, 0.3f), Glow(0.2f, 0.85f, 1f, 2f), 0f);
            Vector3 muzzlePos;
            if (type == 0)
            {
                LabBuild.Part(root, LabMeshes.Cube, "Slide", new Vector3(0f, 0.07f, 0.1f), new Vector3(0.07f, 0.09f, 0.3f), metal);
                LabBuild.Part(root, LabMeshes.Cube, "Grip", new Vector3(0f, -0.05f, -0.02f), new Vector3(0.06f, 0.16f, 0.08f), Vector3.zero, grip, null, true).localRotation = Quaternion.Euler(-12f, 0f, 0f);
                LabBuild.Part(root, LabMeshes.Cube, "Strip", new Vector3(0f, 0.116f, 0.1f), new Vector3(0.075f, 0.012f, 0.2f), Vector3.zero, strip, null, false);
                muzzlePos = new Vector3(0f, 0.07f, 0.27f);
            }
            else if (type == 1)
            {
                LabBuild.Part(root, LabMeshes.Cube, "Body", new Vector3(0f, 0.06f, 0.18f), new Vector3(0.08f, 0.12f, 0.42f), metal);
                LabBuild.Part(root, LabMeshes.Cube, "Magazine", new Vector3(0f, -0.12f, 0.2f), new Vector3(0.06f, 0.22f, 0.08f), metal);
                LabBuild.Part(root, LabMeshes.Cube, "Grip", new Vector3(0f, -0.07f, -0.03f), new Vector3(0.06f, 0.16f, 0.08f), Vector3.zero, grip, null, true).localRotation = Quaternion.Euler(-12f, 0f, 0f);
                LabBuild.Part(root, LabMeshes.Cylinder, "Shroud", new Vector3(0f, 0.07f, 0.5f), new Vector3(0.05f, 0.11f, 0.05f), new Vector3(90f, 0f, 0f), metal, null, true);
                LabBuild.Part(root, LabMeshes.Cube, "Stock", new Vector3(0f, 0.04f, -0.14f), new Vector3(0.05f, 0.07f, 0.15f), metal);
                LabBuild.Part(root, LabMeshes.Cube, "Strip", new Vector3(0f, 0.126f, 0.2f), new Vector3(0.085f, 0.012f, 0.3f), Vector3.zero, strip, null, false);
                muzzlePos = new Vector3(0f, 0.07f, 0.62f);
            }
            else
            {
                LabBuild.Part(root, LabMeshes.Cube, "Body", new Vector3(0f, 0.07f, 0.22f), new Vector3(0.09f, 0.13f, 0.6f), metal);
                LabBuild.Part(root, LabMeshes.Cube, "Handguard", new Vector3(0f, 0.06f, 0.65f), new Vector3(0.1f, 0.1f, 0.35f), metal);
                LabBuild.Part(root, LabMeshes.Cylinder, "Barrel", new Vector3(0f, 0.07f, 1.0f), new Vector3(0.03f, 0.25f, 0.03f), new Vector3(90f, 0f, 0f), metal, null, true);
                LabBuild.Part(root, LabMeshes.Cube, "Stock", new Vector3(0f, 0.03f, -0.2f), new Vector3(0.07f, 0.15f, 0.35f), grip);
                LabBuild.Part(root, LabMeshes.Cube, "Magazine", new Vector3(0f, -0.14f, 0.2f), new Vector3(0.07f, 0.24f, 0.1f), Vector3.zero, metal, null, true).localRotation = Quaternion.Euler(10f, 0f, 0f);
                LabBuild.Part(root, LabMeshes.Cube, "Grip", new Vector3(0f, -0.07f, -0.03f), new Vector3(0.06f, 0.16f, 0.08f), Vector3.zero, grip, null, true).localRotation = Quaternion.Euler(-12f, 0f, 0f);
                LabBuild.Part(root, LabMeshes.Cylinder, "Scope", new Vector3(0f, 0.2f, 0.25f), new Vector3(0.06f, 0.13f, 0.06f), new Vector3(90f, 0f, 0f), metal, null, true);
                LabBuild.Part(root, LabMeshes.Sphere, "Lens", new Vector3(0f, 0.2f, 0.38f), Vector3.one * 0.05f, Vector3.zero, strip, null, false);
                LabBuild.Part(root, LabMeshes.Cube, "Strip", new Vector3(0f, 0.138f, 0.4f), new Vector3(0.095f, 0.012f, 0.5f), Vector3.zero, strip, null, false);
                muzzlePos = new Vector3(0f, 0.07f, 1.28f);
            }
            muzzle = LabBuild.Empty(root, "Muzzle", muzzlePos);
            return root;
        }
    }
}
#endif
