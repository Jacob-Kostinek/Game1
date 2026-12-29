using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Characters
{
    /// <summary>
    /// Enemy death presentation (V4/V5). Gameplay destroys an enemy the instant it dies, so to show a death animation a pooled, script-free
    /// copy of the enemy's model is placed where it stood and tips over, sinks and disappears (about 0.9 s). Purely visual: the copy has no
    /// collider, no AI and no gameplay components; it cannot block, be hit, or affect loot/XP. The number of simultaneous copies is capped,
    /// the pool is reused (no per-death allocation after warm-up) and nothing is spawned for off-screen deaths.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CorpseEffects : MonoBehaviour
    {
        private sealed class Corpse
        {
            public GameObject go;
            public string key;
            public float age, life;
            public Vector3 startPos;
            public Quaternion startRot;
            public Vector3 startScale;
            public float side;
        }

        private const int MaxActive = 24;
        private const float Life = 0.9f;

        private static CorpseEffects instance;
        private readonly List<Corpse> active = new List<Corpse>(MaxActive);
        private readonly Dictionary<string, Stack<Corpse>> pool = new Dictionary<string, Stack<Corpse>>();
        private System.Random rng = new System.Random(12345);

        /// <summary>Number of live death copies (dev diagnostics).</summary>
        public static int ActiveCount => instance != null ? instance.active.Count : 0;

        public static void Spawn(Transform model)
        {
            if (model == null) return;
            if (instance == null)
            {
                var host = new GameObject("CorpseEffects") { hideFlags = HideFlags.HideInHierarchy };
                instance = host.AddComponent<CorpseEffects>();
            }
            instance.SpawnCopy(model);
        }

        private void SpawnCopy(Transform model)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(model.position);
                if (vp.z < 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f) return;   // off screen: nobody sees it
            }
            if (active.Count >= MaxActive) Release(0);

            string key = model.name + "|" + model.childCount;
            Corpse c = null;
            Stack<Corpse> stack;
            if (pool.TryGetValue(key, out stack)) while (stack.Count > 0 && c == null) { Corpse p = stack.Pop(); if (p.go != null) c = p; }
            if (c == null)
            {
                GameObject go = Instantiate(model.gameObject, transform);
                go.name = "Corpse_" + key;
                StripBehaviours(go);
                c = new Corpse { go = go, key = key };
            }

            Transform ct = c.go.transform;
            ct.SetPositionAndRotation(model.position, model.rotation);
            ct.localScale = model.lossyScale;
            CopyPose(model, ct);
            c.go.SetActive(true);
            c.age = 0f; c.life = Life;
            c.startPos = ct.position; c.startRot = ct.rotation; c.startScale = ct.localScale;
            c.side = rng.Next(0, 2) == 0 ? 1f : -1f;
            active.Add(c);
        }

        private static void CopyPose(Transform src, Transform dst)
        {
            int n = Mathf.Min(src.childCount, dst.childCount);
            for (int i = 0; i < n; i++)
            {
                Transform s = src.GetChild(i), d = dst.GetChild(i);
                d.localPosition = s.localPosition; d.localRotation = s.localRotation; d.localScale = s.localScale;
                if (s.childCount > 0) CopyPose(s, d);
            }
        }

        private static void StripBehaviours(GameObject go)
        {
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) Destroy(col);
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Corpse c = active[i];
                c.age += dt;
                float t = Mathf.Clamp01(c.age / c.life);
                Transform ct = c.go.transform;
                float fall = Mathf.Clamp01(t / 0.55f);
                fall = fall * fall;
                ct.rotation = c.startRot * Quaternion.Euler(0f, 0f, 78f * c.side * fall);                 // tip over sideways about the feet
                float sink = Mathf.Clamp01((t - 0.55f) / 0.45f);
                ct.position = c.startPos + new Vector3(0f, -0.5f * sink, 0f);
                ct.localScale = c.startScale * (1f - 0.35f * sink);
                if (t >= 1f) Release(i);
            }
        }

        private void Release(int index)
        {
            Corpse c = active[index];
            active.RemoveAt(index);
            if (c.go == null) return;
            c.go.SetActive(false);
            Stack<Corpse> stack;
            if (!pool.TryGetValue(c.key, out stack)) { stack = new Stack<Corpse>(); pool[c.key] = stack; }
            stack.Push(c);
        }

        private void OnDestroy() { if (instance == this) instance = null; }
    }
}
