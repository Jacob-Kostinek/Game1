using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Industry
{
    /// <summary>
    /// Low-poly, flat-shaded meshes for material piles on the ground (replaces the plain cube). One mesh per shape family, built once in code: ore chunk,
    /// crystal, ingot, plates, log, coil, scrap, droplet, boss relic, fragment and a crate fallback. Original shapes, no imported art.
    /// Meshes are about one unit across; MaterialDrops scales them by amount.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MaterialPileMeshes
    {
        private static Dictionary<string, Mesh> cache;

        public static Mesh For(string kind)
        {
            if (cache == null) cache = new Dictionary<string, Mesh>();
            string key = kind ?? "crate";
            if (cache.TryGetValue(key, out Mesh m) && m != null) return m;
            m = Build(key); cache[key] = m; return m;
        }

        private static Mesh Build(string kind)
        {
            var v = new List<Vector3>();
            switch (kind)
            {
                case "ore": case "stone": Chunk(v, 0.5f, 0.34f, 0.42f, 7); Chunk(v, 0.26f, 0.2f, 0.24f, 3, new Vector3(0.28f, 0f, 0.22f)); break;
                case "coal": Chunk(v, 0.46f, 0.36f, 0.4f, 5); Chunk(v, 0.24f, 0.22f, 0.22f, 9, new Vector3(-0.26f, 0f, 0.2f)); break;
                case "crystal": case "fragment": Bipyramid(v, 0.26f, 0.62f, 6, 0f); Bipyramid(v, 0.14f, 0.36f, 5, 0.5f, new Vector3(0.28f, 0f, 0.1f)); break;
                case "boss": Bipyramid(v, 0.34f, 0.66f, 4, 0.2f); Bipyramid(v, 0.5f, 0.12f, 4, 0.2f, new Vector3(0f, 0.0f, 0f)); break;
                case "ingot": Trapezoid(v, 0.5f, 0.3f, 0.3f, 0.2f, 0.2f); Trapezoid(v, 0.5f, 0.3f, 0.3f, 0.2f, 0.2f, new Vector3(0.1f, 0.2f, 0f)); break;
                case "plates": Slab(v, 0.55f, 0.07f, 0.4f, Vector3.zero); Slab(v, 0.5f, 0.07f, 0.36f, new Vector3(0.03f, 0.08f, 0.02f)); Slab(v, 0.55f, 0.07f, 0.4f, new Vector3(-0.02f, 0.16f, 0f)); break;
                case "planks": Slab(v, 0.6f, 0.08f, 0.14f, new Vector3(0f, 0f, -0.14f)); Slab(v, 0.6f, 0.08f, 0.14f, new Vector3(0f, 0f, 0.02f)); Slab(v, 0.6f, 0.08f, 0.14f, new Vector3(0f, 0.1f, -0.06f)); break;
                case "log": Prism(v, 6, 0.2f, 0.9f); break;
                case "coil": case "gears": Prism(v, 8, 0.34f, 0.2f, true); Prism(v, 8, 0.14f, 0.3f, true); break;
                case "droplet": Bipyramid(v, 0.24f, 0.58f, 6, 0f); break;
                case "scrap": Slab(v, 0.5f, 0.1f, 0.3f, Vector3.zero, 18f); Slab(v, 0.3f, 0.1f, 0.4f, new Vector3(0.1f, 0.1f, 0.04f), -30f); Slab(v, 0.26f, 0.2f, 0.18f, new Vector3(-0.18f, 0.0f, 0.2f), 40f); break;
                case "board": case "data": case "electrical": case "precision": case "robot": case "barrel": case "barrel_adv": case "piston": Slab(v, 0.5f, 0.14f, 0.38f, Vector3.zero); Slab(v, 0.24f, 0.18f, 0.2f, new Vector3(0.08f, 0.14f, 0f)); break;
                default: Slab(v, 0.48f, 0.4f, 0.48f, Vector3.zero); break;
            }
            return Finish(v, kind);
        }

        // ------------------------------------------------------------------ shape helpers (every triangle gets its own vertices: flat shading)

        private static void Tri(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c) { v.Add(a); v.Add(b); v.Add(c); }

        private static void Quad(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(v, a, b, c); Tri(v, a, c, d); }

        /// <summary>Irregular faceted lump: a squashed octahedron with jittered ring vertices (seeded, so it is the same every run).</summary>
        private static void Chunk(List<Vector3> v, float rx, float ry, float rz, int seed, Vector3? offset = null)
        {
            Vector3 o = offset ?? Vector3.zero;
            int n = 6; var ring = new Vector3[n]; var rnd = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n; float j = 0.75f + (float)rnd.NextDouble() * 0.4f;
                ring[i] = o + new Vector3(Mathf.Cos(a) * rx * j, ry * (0.1f + (float)rnd.NextDouble() * 0.25f), Mathf.Sin(a) * rz * j);
            }
            Vector3 top = o + new Vector3(0f, ry, 0f) + new Vector3((float)rnd.NextDouble() * 0.06f, 0f, 0f), bottom = o;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % n];
                Tri(v, a, top, b);
                Tri(v, a, b, new Vector3(bottom.x, bottom.y, bottom.z));
            }
        }

        private static void Bipyramid(List<Vector3> v, float radius, float height, int sides, float twist, Vector3? offset = null)
        {
            Vector3 o = offset ?? Vector3.zero; float mid = height * 0.42f;
            Vector3 top = o + new Vector3(0f, height, 0f), bottom = o;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i + twist) * Mathf.PI * 2f / sides, a1 = (i + 1 + twist) * Mathf.PI * 2f / sides;
                Vector3 p0 = o + new Vector3(Mathf.Cos(a0) * radius, mid, Mathf.Sin(a0) * radius), p1 = o + new Vector3(Mathf.Cos(a1) * radius, mid, Mathf.Sin(a1) * radius);
                Tri(v, p0, top, p1); Tri(v, p0, p1, bottom);
            }
        }

        private static void Slab(List<Vector3> v, float sx, float sy, float sz, Vector3 center, float yawDegrees = 0f)
        {
            Quaternion q = Quaternion.Euler(0f, yawDegrees, 0f);
            Vector3[] p = new Vector3[8]; int k = 0;
            for (int x = -1; x <= 1; x += 2) for (int y = 0; y <= 1; y++) for (int z = -1; z <= 1; z += 2) p[k++] = center + q * new Vector3(x * sx * 0.5f, y * sy, z * sz * 0.5f);
            // index = xi*4 + yi*2 + zi
            Quad(v, p[0], p[1], p[3], p[2]); Quad(v, p[4], p[6], p[7], p[5]); Quad(v, p[0], p[4], p[5], p[1]);
            Quad(v, p[2], p[3], p[7], p[6]); Quad(v, p[0], p[2], p[6], p[4]); Quad(v, p[1], p[5], p[7], p[3]);
        }

        private static void Trapezoid(List<Vector3> v, float length, float widthBottom, float widthTop, float height, float lengthTopInset, Vector3? offset = null)
        {
            Vector3 o = offset ?? Vector3.zero; float l0 = length * 0.5f, l1 = length * 0.5f - lengthTopInset * 0.5f, w0 = widthBottom * 0.5f, w1 = widthTop * 0.5f;
            Vector3 b0 = o + new Vector3(-l0, 0, -w0), b1 = o + new Vector3(l0, 0, -w0), b2 = o + new Vector3(l0, 0, w0), b3 = o + new Vector3(-l0, 0, w0);
            Vector3 t0 = o + new Vector3(-l1, height, -w1), t1 = o + new Vector3(l1, height, -w1), t2 = o + new Vector3(l1, height, w1), t3 = o + new Vector3(-l1, height, w1);
            Quad(v, b0, b3, b2, b1); Quad(v, t0, t1, t2, t3); Quad(v, b0, b1, t1, t0); Quad(v, b1, b2, t2, t1); Quad(v, b2, b3, t3, t2); Quad(v, b3, b0, t0, t3);
        }

        /// <summary>Prism. Upright (y axis) when `upright`, otherwise lying along x.</summary>
        private static void Prism(List<Vector3> v, int sides, float radius, float length, bool upright = false)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = Ring(a0, radius, upright, -length * 0.5f), p1 = Ring(a1, radius, upright, -length * 0.5f), q0 = Ring(a0, radius, upright, length * 0.5f), q1 = Ring(a1, radius, upright, length * 0.5f);
                Vector3 c0 = Ring(0f, 0f, upright, -length * 0.5f), c1 = Ring(0f, 0f, upright, length * 0.5f);
                Quad(v, p0, q0, q1, p1); Tri(v, c0, p1, p0); Tri(v, c1, q0, q1);
            }
        }

        private static Vector3 Ring(float a, float r, bool upright, float along)
        {
            return upright ? new Vector3(Mathf.Cos(a) * r, along, Mathf.Sin(a) * r) : new Vector3(along, Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        private static Mesh Finish(List<Vector3> v, string name)
        {
            var mesh = new Mesh { name = "MaterialPile_" + name };
            var idx = new int[v.Count]; for (int i = 0; i < idx.Length; i += 3) { idx[i] = i; idx[i + 1] = i + 1; idx[i + 2] = i + 2; }
            // centre the mesh on its bounds so the pile sits where the drop is
            Bounds b = new Bounds(v[0], Vector3.zero); for (int i = 1; i < v.Count; i++) b.Encapsulate(v[i]);
            // winding safety: make every triangle face away from the centre of the bounds (outward), so no face is culled from outside
            for (int i = 0; i + 2 < v.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]); Vector3 c = (v[i] + v[i + 1] + v[i + 2]) / 3f;
                if (Vector3.Dot(n, c - b.center) < 0f) { Vector3 t = v[i + 1]; v[i + 1] = v[i + 2]; v[i + 2] = t; }
            }
            Vector3 shift = -b.center; float s = 1f / Mathf.Max(0.05f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            var verts = new Vector3[v.Count]; for (int i = 0; i < verts.Length; i++) verts[i] = (v[i] + shift) * s;
            mesh.SetVertices(verts); mesh.SetIndices(idx, MeshTopology.Triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
