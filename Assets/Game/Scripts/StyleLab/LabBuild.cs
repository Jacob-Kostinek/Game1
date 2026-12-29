#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>Shared meshes for the lab (Unity primitives without colliders, plus a cone and noisy rocks).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class LabMeshes
    {
        private static Mesh cube, sphere, cylinder, capsule, cone;
        private static readonly Dictionary<int, Mesh> rocks = new Dictionary<int, Mesh>();

        public static Mesh Cube { get { if (cube == null) cube = FromPrimitive(PrimitiveType.Cube); return cube; } }
        public static Mesh Sphere { get { if (sphere == null) sphere = FromPrimitive(PrimitiveType.Sphere); return sphere; } }
        public static Mesh Cylinder { get { if (cylinder == null) cylinder = FromPrimitive(PrimitiveType.Cylinder); return cylinder; } }
        public static Mesh Capsule { get { if (capsule == null) capsule = FromPrimitive(PrimitiveType.Capsule); return capsule; } }
        public static Mesh Cone { get { if (cone == null) cone = BuildCone(7); return cone; } }

        private static Mesh FromPrimitive(PrimitiveType type)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh m = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);
            return m;
        }

        // Unit cone: base radius 0.5 at y=-0.5, apex at y=+0.5. Flat-shaded triangles (unshared vertices).
        private static Mesh BuildCone(int sides)
        {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            Vector3 apex = new Vector3(0f, 0.5f, 0f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                int s = v.Count;
                v.Add(p0); v.Add(apex); v.Add(p1);          // side (outward)
                t.Add(s); t.Add(s + 1); t.Add(s + 2);
                int b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(new Vector3(0f, -0.5f, 0f)); // base (down)
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            Mesh m = new Mesh { name = "LabCone" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A lumpy rock: the primitive sphere with vertices pushed in/out by a position hash (seams stay closed).</summary>
        public static Mesh Rock(int variant)
        {
            Mesh cached;
            if (rocks.TryGetValue(variant, out cached) && cached != null) return cached;
            Mesh src = Sphere;
            Vector3[] verts = src.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = verts[i];
                float h = Hash(Mathf.Round(p.x * 50f), Mathf.Round(p.y * 50f), Mathf.Round(p.z * 50f), variant);
                float squash = p.y < 0f ? 0.6f : 1f;
                verts[i] = new Vector3(p.x, p.y * squash, p.z) * (0.8f + 0.4f * h);
            }
            Mesh m = new Mesh { name = "LabRock" + variant };
            m.vertices = verts;
            m.triangles = src.triangles;
            m.RecalculateNormals();
            m.RecalculateBounds();
            rocks[variant] = m;
            return m;
        }

        private static float Hash(float x, float y, float z, int seed)
        {
            float n = Mathf.Sin(x * 12.9898f + y * 78.233f + z * 37.719f + seed * 4.1414f) * 43758.5453f;
            return n - Mathf.Floor(n);
        }
    }

    /// <summary>Runtime material cache for lab objects (InfinityForge/Stylized with URP Lit fallback).</summary>
    public class LabMaterials
    {
        private readonly Dictionary<string, Material> lit = new Dictionary<string, Material>();
        private readonly Dictionary<int, Material> outlines = new Dictionary<int, Material>();
        private readonly List<Material> all = new List<Material>();

        public Material Lit(Color c, float rim = 0.35f)
        {
            return Lit(c, Color.black, rim);
        }

        /// <summary>Character/weapon material: skips faceting when the profile's Smooth Characters switch is on.</summary>
        public Material LitSmooth(Color c, float rim = 0.35f)
        {
            return Lit(c, Color.black, rim, true);
        }

        public Material LitSmooth(Color c, Color emission, float rim = 0.35f)
        {
            return Lit(c, emission, rim, true);
        }

        public Material Lit(Color c, Color emission, float rim = 0.35f, bool smooth = false)
        {
            string key = (smooth ? "S|" : "F|") + ColorUtility.ToHtmlStringRGBA(c) + "|" + ColorUtility.ToHtmlStringRGB(emission) + "|" + emission.maxColorComponent.ToString("0.0") + "|" + rim.ToString("0.00");
            Material m;
            if (lit.TryGetValue(key, out m)) return m;
            m = StyleMaterialFactory.CreateLit("Lab " + key, c, emission, rim, smooth);
            lit[key] = m;
            all.Add(m);
            return m;
        }

        /// <summary>Outline material for a given width in object units (cached by 0.005 steps). May be null.</summary>
        public Material Outline(float width, bool special = false)
        {
            int key = Mathf.Max(1, Mathf.RoundToInt(width * 200f)) + (special ? 100000 : 0);
            Material m;
            if (outlines.TryGetValue(key, out m)) return m;
            m = StyleMaterialFactory.CreateOutline("Lab outline " + key, special ? new Color(1f, 0.85f, 0.3f) : new Color(0.02f, 0.03f, 0.05f), (key % 100000) / 200f, special);
            outlines[key] = m;
            if (m != null) all.Add(m);
            return m;
        }

        public void DestroyAll()
        {
            foreach (Material m in all) if (m != null) Object.Destroy(m);
            all.Clear(); lit.Clear(); outlines.Clear();
        }
    }

    /// <summary>Helpers to assemble models from primitive parts.</summary>
    public static class LabBuild
    {
        public static Transform Empty(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        public static Transform Part(Transform parent, Mesh mesh, string name, Vector3 pos, Vector3 scale, Vector3 euler,
            Material mat, Material outline = null, bool shadows = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = outline != null ? new[] { mat, outline } : new[] { mat };
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            return go.transform;
        }

        public static Transform Part(Transform parent, Mesh mesh, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            return Part(parent, mesh, name, pos, scale, Vector3.zero, mat, null, true);
        }
    }
}
#endif
