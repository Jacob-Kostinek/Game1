#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>One loot drop visual: gem + beam (+ ring and orbiters for the higher rarities).</summary>
    public class LootVisual
    {
        public int rarity;
        public Transform root, gem, beam, orbit;
        public Vector3 beamBase;
        public float phase;
        public Vector3 basePos;
    }

    /// <summary>
    /// Loot visuals for the seven weapon rarities (colours copied from WeaponGenerationConfig; the rarity definitions are
    /// untouched). Rarer = taller/wider beam, bigger gem, ring, orbiting shards, pulsing beams: Divine is meant to feel
    /// exceptional in shape and motion, not just in colour. Placeholder design for the style comparison.
    /// </summary>
    public static class LabLoot
    {
        public static readonly string[] Names = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };
        public static readonly Color[] Colors =
        {
            new Color(0.65f, 0.65f, 0.65f), new Color(0.3f, 0.8f, 0.3f), new Color(0.25f, 0.5f, 1f),
            new Color(0.65f, 0.3f, 0.9f), new Color(1f, 0.8f, 0.2f), new Color(0.9f, 0.15f, 0.15f), new Color(1f, 0.5f, 0.85f)
        };
        // drop weights: Common..Divine
        private static readonly int[] Weights = { 40, 25, 15, 10, 6, 3, 1 };

        public static int Roll(System.Random rng)
        {
            int total = 0;
            for (int i = 0; i < Weights.Length; i++) total += Weights[i];
            int r = rng.Next(total);
            for (int i = 0; i < Weights.Length; i++)
            {
                if (r < Weights[i]) return i;
                r -= Weights[i];
            }
            return 0;
        }

        public static LootVisual Build(LabMaterials mats, Transform parent, int rarity)
        {
            LootVisual v = new LootVisual { rarity = rarity };
            Color c = Colors[rarity];
            v.root = LabBuild.Empty(parent, "Loot " + Names[rarity], Vector3.zero);

            Material gemMat = mats.Lit(c * 0.8f, c * (0.5f + 0.3f * rarity), 0.6f);
            Material glowMat = mats.Lit(c * 0.5f, c * (1.8f + 0.5f * rarity), 0f);

            float gs = 0.28f + 0.04f * rarity;
            v.gem = LabBuild.Part(v.root, LabMeshes.Cube, "Gem", new Vector3(0f, 0.45f, 0f), Vector3.one * gs, new Vector3(35f, 45f, 0f), gemMat, null, false);

            if (rarity >= 1)
            {
                float h = 0.9f + 1.0f * rarity;
                float w = 0.05f + 0.018f * rarity;
                v.beam = LabBuild.Part(v.root, LabMeshes.Cylinder, "Beam", new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h * 0.5f, w), Vector3.zero, glowMat, null, false);
                v.beamBase = v.beam.localScale;
            }
            if (rarity >= 2)
            {
                float rr = 0.55f + 0.07f * rarity;
                LabBuild.Part(v.root, LabMeshes.Cylinder, "Ring", new Vector3(0f, 0.03f, 0f), new Vector3(rr * 2f, 0.015f, rr * 2f), Vector3.zero, glowMat, null, false);
            }
            if (rarity >= 4)
            {
                v.orbit = LabBuild.Empty(v.root, "Orbit", new Vector3(0f, 0.6f, 0f));
                int shards = rarity == 6 ? 4 : 2;
                for (int i = 0; i < shards; i++)
                {
                    float a = i * Mathf.PI * 2f / shards;
                    LabBuild.Part(v.orbit, LabMeshes.Cube, "Shard", new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f), Vector3.one * 0.1f,
                        new Vector3(45f, 45f, 0f), glowMat, null, false);
                }
            }
            if (rarity == 6)
            {
                // Divine: a second, crossed beam and a wide halo
                float h = 0.9f + 1.0f * 6f;
                LabBuild.Part(v.root, LabMeshes.Cylinder, "HaloBeam", new Vector3(0f, 0.5f, 0f), new Vector3(0.05f, 1.6f, 0.05f), new Vector3(0f, 0f, 90f), glowMat, null, false);
                LabBuild.Part(v.root, LabMeshes.Cylinder, "Halo", new Vector3(0f, 1.6f, 0f), new Vector3(1.4f, 0.012f, 1.4f), Vector3.zero, glowMat, null, false);
                v.beamBase.y = h * 0.5f;
            }
            return v;
        }

        public static void Animate(LootVisual v, float t)
        {
            float time = t + v.phase;
            v.gem.localRotation = Quaternion.Euler(35f, 45f + time * 90f, 0f);
            v.gem.localPosition = new Vector3(0f, 0.45f + 0.08f * Mathf.Sin(time * 2.2f), 0f);
            if (v.orbit != null) v.orbit.localRotation = Quaternion.Euler(0f, time * 130f, 0f);
            if (v.beam != null && v.rarity >= 5)
            {
                float k = 1f + 0.35f * Mathf.Sin(time * 4f);
                v.beam.localScale = new Vector3(v.beamBase.x * k, v.beamBase.y, v.beamBase.z * k);
            }
        }
    }
}
#endif
