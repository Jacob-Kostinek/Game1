using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// Shared materials and meshes for all presentation effects (V2.6): ONE soft-dot particle material, ONE plain material (trails, loot meshes),
    /// both "Sprites/Default" (alpha blended, vertex-coloured, already part of every build and already used by the ground ring).
    /// Loot meshes carry their colour in vertex colours, so there is no material per rarity.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FxMaterials
    {
        private static Texture2D softDot;
        private static Material particle;
        private static Material plain;
        private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        public static Texture2D SoftDot
        {
            get
            {
                if (softDot != null) return softDot;
                const int n = 32;
                softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "IF_Fx_SoftDot", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        byte a = (byte)(Mathf.Clamp01(d * d * 1.6f) * 255f);
                        px[y * n + x] = new Color32(255, 255, 255, a);
                    }
                softDot.SetPixels32(px);
                softDot.Apply(false, true);
                return softDot;
            }
        }

        private static Shader FindShader()
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) Debug.LogWarning("[Presentation] No usable unlit shader found for effects; they will not be visible.");
            return s;
        }

        /// <summary>Alpha-blended particle material with the soft-dot texture.</summary>
        public static Material Particle
        {
            get
            {
                if (particle != null) return particle;
                Shader s = FindShader();
                particle = new Material(s != null ? s : Shader.Find("Hidden/InternalErrorShader")) { name = "IF_Fx_Particle" };
                particle.mainTexture = SoftDot;
                return particle;
            }
        }

        /// <summary>Untextured alpha-blended material (trails, loot beams/rings/shards; colour comes from vertex colours / trail gradients).</summary>
        public static Material Plain
        {
            get
            {
                if (plain != null) return plain;
                Shader s = FindShader();
                plain = new Material(s != null ? s : Shader.Find("Hidden/InternalErrorShader")) { name = "IF_Fx_Plain" };
                return plain;
            }
        }

        // ---------- procedural meshes (cached) ----------

        /// <summary>Open prism of height 1 and diameter 1 (scale it), alpha fading from the bottom to the top.</summary>
        public static Mesh Beam(Color color)
        {
            string key = "beam" + ((Color32)color);
            if (meshes.TryGetValue(key, out Mesh cached) && cached != null) return cached;
            const int sides = 8;
            var v = new Vector3[sides * 2]; var c = new Color[sides * 2]; var t = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
                v[i] = p; v[i + sides] = new Vector3(p.x * 0.55f, 1f, p.z * 0.55f);
                c[i] = new Color(color.r, color.g, color.b, 1f); c[i + sides] = new Color(color.r, color.g, color.b, 0f);
                int n = (i + 1) % sides, k = i * 6;
                t[k] = i; t[k + 1] = i + sides; t[k + 2] = n; t[k + 3] = n; t[k + 4] = i + sides; t[k + 5] = n + sides;
            }
            return Store(key, "IF_Fx_Beam", v, c, t);
        }

        /// <summary>Flat ring in the XZ plane, outer diameter 1, inner diameter = innerRatio.</summary>
        public static Mesh Ring(Color color, float innerRatio)
        {
            string key = "ring" + ((Color32)color) + innerRatio.ToString("0.00");
            if (meshes.TryGetValue(key, out Mesh cached) && cached != null) return cached;
            const int seg = 40;
            var v = new Vector3[seg * 2]; var c = new Color[seg * 2]; var t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = d * 0.5f; v[i * 2 + 1] = d * 0.5f * innerRatio;
                c[i * 2] = new Color(color.r, color.g, color.b, 0.9f); c[i * 2 + 1] = new Color(color.r, color.g, color.b, 0.0f);
                int o0 = i * 2, i0 = i * 2 + 1, o1 = ((i + 1) % seg) * 2, i1 = ((i + 1) % seg) * 2 + 1, k = i * 6;
                t[k] = o0; t[k + 1] = i0; t[k + 2] = o1; t[k + 3] = i0; t[k + 4] = i1; t[k + 5] = o1;
            }
            return Store(key, "IF_Fx_Ring", v, c, t);
        }

        /// <summary>Faceted octahedron (flat-shaded look through per-face brightness), size 1.</summary>
        public static Mesh Shard(Color color)
        {
            string key = "shard" + ((Color32)color);
            if (meshes.TryGetValue(key, out Mesh cached) && cached != null) return cached;
            Vector3[] p = { new Vector3(0, 0.6f, 0), new Vector3(0, -0.6f, 0), new Vector3(0.3f, 0, 0), new Vector3(-0.3f, 0, 0), new Vector3(0, 0, 0.3f), new Vector3(0, 0, -0.3f) };
            int[,] faces = { { 0, 4, 2 }, { 0, 3, 4 }, { 0, 5, 3 }, { 0, 2, 5 }, { 1, 2, 4 }, { 1, 4, 3 }, { 1, 3, 5 }, { 1, 5, 2 } };
            var v = new Vector3[24]; var c = new Color[24]; var t = new int[24];
            for (int f = 0; f < 8; f++)
            {
                float shade = 0.65f + 0.35f * ((f * 5) % 8) / 7f;
                for (int k = 0; k < 3; k++)
                {
                    int i = f * 3 + k;
                    v[i] = p[faces[f, k]]; c[i] = new Color(color.r * shade, color.g * shade, color.b * shade, 1f); t[i] = i;
                }
            }
            return Store(key, "IF_Fx_Shard", v, c, t);
        }

        private static Mesh Store(string key, string name, Vector3[] v, Color[] c, int[] t)
        {
            var m = new Mesh { name = name };
            m.vertices = v; m.colors = c; m.triangles = t;
            m.RecalculateBounds();
            meshes[key] = m;
            return m;
        }
    }
}
