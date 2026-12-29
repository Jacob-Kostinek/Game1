#if UNITY_EDITOR || DEBUG
using UnityEngine;
using UnityEngine.Rendering;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Fixed-capacity pool of simple cosmetic effect objects (V1.2). Objects are created once, never destroyed; when the pool
    /// is full a spawn is simply dropped (that is the cap). Stepped by one loop (no per-object scripts).
    /// </summary>
    public class FxPool
    {
        private readonly Transform[] tr;
        private readonly Vector3[] vel;
        private readonly float[] age, life, size;
        private readonly bool[] active;
        private readonly int[] free;
        private int freeCount;
        private readonly float gravity;
        private readonly bool stretch, shrink;
        private readonly float stretchLength;

        public int Active { get; private set; }
        public int Capacity { get { return tr.Length; } }
        public int Dropped { get; private set; }

        public FxPool(string name, Transform parent, Mesh mesh, Material mat, int capacity, float gravity, bool stretch, bool shrink, float stretchLength = 1.4f)
        {
            this.gravity = gravity; this.stretch = stretch; this.shrink = shrink; this.stretchLength = stretchLength;
            tr = new Transform[capacity]; vel = new Vector3[capacity];
            age = new float[capacity]; life = new float[capacity]; size = new float[capacity];
            active = new bool[capacity]; free = new int[capacity]; freeCount = capacity;
            Transform group = LabBuild.Empty(parent, "FX " + name, Vector3.zero);
            for (int i = 0; i < capacity; i++)
            {
                Transform t = LabBuild.Part(group, mesh, name, Vector3.zero, Vector3.one, Vector3.zero, mat, null, false);
                t.gameObject.SetActive(false);
                tr[i] = t;
                free[i] = capacity - 1 - i;
            }
        }

        public bool Spawn(Vector3 pos, Vector3 velocity, float lifetime, float objectSize)
        {
            if (freeCount == 0) { Dropped++; return false; }
            int i = free[--freeCount];
            active[i] = true; age[i] = 0f; life[i] = Mathf.Max(0.01f, lifetime); size[i] = objectSize; vel[i] = velocity;
            Transform t = tr[i];
            t.position = pos;
            if (stretch && velocity.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(velocity);
            else t.rotation = Quaternion.identity;
            t.localScale = stretch ? new Vector3(objectSize, objectSize, stretchLength) : Vector3.one * objectSize;
            t.gameObject.SetActive(true);
            Active++;
            return true;
        }

        public void Step(float dt)
        {
            if (Active == 0) return;
            for (int i = 0; i < tr.Length; i++)
            {
                if (!active[i]) continue;
                age[i] += dt;
                if (age[i] >= life[i]) { Release(i); continue; }
                vel[i].y -= gravity * dt;
                Transform t = tr[i];
                t.position += vel[i] * dt;
                if (shrink)
                {
                    float k = 1f - age[i] / life[i];
                    t.localScale = stretch ? new Vector3(size[i] * k, size[i] * k, stretchLength) : Vector3.one * (size[i] * k);
                }
            }
        }

        private void Release(int i)
        {
            active[i] = false;
            tr[i].gameObject.SetActive(false);
            free[freeCount++] = i;
            Active--;
        }

        public void Clear()
        {
            for (int i = 0; i < tr.Length; i++) if (active[i]) Release(i);
            Dropped = 0;
        }
    }

    /// <summary>All pooled cosmetic effects of the lab plus the (IMGUI) mock damage numbers.</summary>
    public class LabEffects
    {
        public readonly FxPool flash, tracer, spit, spark, burstSwarmer, burstBrute, burstSpitter;
        private readonly VisualIntensity intensity;

        // damage numbers
        private const int MaxNumbers = 400;
        private readonly Vector3[] numPos = new Vector3[MaxNumbers];
        private readonly float[] numAge = new float[MaxNumbers];
        private readonly int[] numValue = new int[MaxNumbers];
        private readonly bool[] numCrit = new bool[MaxNumbers];
        private int numCount;
        private GUIStyle numStyle, shadowStyle;

        public int NumberCount { get { return numCount; } }

        public LabEffects(LabMaterials mats, Transform parent, VisualIntensity visualIntensity)
        {
            intensity = visualIntensity;
            Material flashMat = mats.Lit(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.8f, 0.3f) * 3f, 0f);
            Material tracerMat = mats.Lit(new Color(1f, 0.9f, 0.5f), new Color(1f, 0.85f, 0.35f) * 2.2f, 0f);
            Material spitMat = mats.Lit(new Color(0.5f, 0.9f, 0.1f), new Color(0.6f, 1f, 0.1f) * 3f, 0f);
            Material sparkMat = mats.Lit(new Color(1f, 0.9f, 0.5f), new Color(1f, 0.8f, 0.3f) * 2.5f, 0f);
            Material bSwarmer = mats.Lit(new Color(0.95f, 0.4f, 0.12f), new Color(1f, 0.45f, 0.1f) * 1.5f, 0f);
            Material bBrute = mats.Lit(new Color(0.55f, 0.12f, 0.2f), new Color(1f, 0.3f, 0.1f) * 1.5f, 0f);
            Material bSpitter = mats.Lit(new Color(0.4f, 0.75f, 0.2f), new Color(0.5f, 1f, 0.1f) * 1.5f, 0f);

            flash = new FxPool("MuzzleFlash", parent, LabMeshes.Sphere, flashMat, 64, 0f, false, true);
            tracer = new FxPool("Tracer", parent, LabMeshes.Cube, tracerMat, 700, 0f, true, false, 0.9f);
            spit = new FxPool("Spit", parent, LabMeshes.Sphere, spitMat, 120, 2f, false, false);
            spark = new FxPool("HitSpark", parent, LabMeshes.Cube, sparkMat, 800, 14f, false, true);
            burstSwarmer = new FxPool("DeathBurstSwarmer", parent, LabMeshes.Cube, bSwarmer, 300, 12f, false, true);
            burstBrute = new FxPool("DeathBurstBrute", parent, LabMeshes.Cube, bBrute, 300, 12f, false, true);
            burstSpitter = new FxPool("DeathBurstSpitter", parent, LabMeshes.Sphere, bSpitter, 300, 8f, false, true);
        }

        public int ProjectileCount { get { return tracer.Active + spit.Active; } }

        public void MuzzleFlash(Vector3 pos)
        {
            flash.Spawn(pos, Vector3.zero, 0.05f, 0.28f);
        }

        public void HitSparks(Vector3 pos, System.Random rng)
        {
            int n = Count(6);
            for (int i = 0; i < n; i++)
                spark.Spawn(pos, RandomDir(rng, 1.2f) * (3f + (float)rng.NextDouble() * 4f), 0.3f, 0.09f);
        }

        public void DeathBurst(Vector3 pos, LabKind kind, System.Random rng)
        {
            FxPool pool = kind == LabKind.Brute ? burstBrute : kind == LabKind.Spitter ? burstSpitter : burstSwarmer;
            int n = Count(kind == LabKind.Brute ? 26 : 14);
            float size = kind == LabKind.Brute ? 0.28f : 0.16f;
            for (int i = 0; i < n; i++)
                pool.Spawn(pos, RandomDir(rng, 0.8f) * (2.5f + (float)rng.NextDouble() * 4f), 0.7f, size * (0.6f + (float)rng.NextDouble() * 0.8f));
        }

        // particle density from the central VisualIntensity (0 = none, 1 = full)
        private int Count(int baseCount)
        {
            float d = intensity != null ? intensity.ParticleDensity : 1f;
            if (d <= 0.001f) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(baseCount * d));
        }

        private static Vector3 RandomDir(System.Random rng, float up)
        {
            Vector3 v = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * up, (float)rng.NextDouble() * 2f - 1f);
            return v.sqrMagnitude < 0.0001f ? Vector3.up : v.normalized;
        }

        public void Step(float dt)
        {
            flash.Step(dt); tracer.Step(dt); spit.Step(dt); spark.Step(dt);
            burstSwarmer.Step(dt); burstBrute.Step(dt); burstSpitter.Step(dt);
            for (int i = numCount - 1; i >= 0; i--)
            {
                numAge[i] += dt;
                numPos[i].y += 1.6f * dt;
                if (numAge[i] > 0.9f)
                {
                    numCount--;
                    numPos[i] = numPos[numCount]; numAge[i] = numAge[numCount];
                    numValue[i] = numValue[numCount]; numCrit[i] = numCrit[numCount];
                }
            }
        }

        public void AddNumber(Vector3 worldPos, int value, bool crit)
        {
            if (numCount >= MaxNumbers) return;
            numPos[numCount] = worldPos; numAge[numCount] = 0f; numValue[numCount] = value; numCrit[numCount] = crit;
            numCount++;
        }

        /// <summary>Trim numbers so at most 'cap' stay alive (used when the target is lowered).</summary>
        public void LimitNumbers(int cap)
        {
            if (numCount > cap) numCount = Mathf.Max(0, cap);
        }

        public void ClearAll()
        {
            flash.Clear(); tracer.Clear(); spit.Clear(); spark.Clear();
            burstSwarmer.Clear(); burstBrute.Clear(); burstSpitter.Clear();
            numCount = 0;
        }

        /// <summary>IMGUI mock damage numbers. Cost is an UPPER BOUND vs the final system (V5 will not use IMGUI).</summary>
        public void DrawNumbers(Camera cam)
        {
            if (numCount == 0 || cam == null) return;
            if (numStyle == null)
            {
                numStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 16 };
                shadowStyle = new GUIStyle(numStyle);
            }
            float visibility = intensity != null ? intensity.DamageNumberVisibility : 1f;
            if (visibility <= 0.001f) return;
            for (int i = 0; i < numCount; i++)
            {
                Vector3 sp = cam.WorldToScreenPoint(numPos[i]);
                if (sp.z <= 0f) continue;
                float a = (1f - numAge[i] / 0.9f) * visibility;
                bool crit = numCrit[i];
                Rect r = new Rect(sp.x - 40f, Screen.height - sp.y - 14f, 80f, 28f);
                numStyle.fontSize = crit ? 22 : 16;
                shadowStyle.fontSize = numStyle.fontSize;
                string text = numValue[i].ToString();
                shadowStyle.normal.textColor = new Color(0f, 0f, 0f, a);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, shadowStyle);
                numStyle.normal.textColor = crit ? new Color(1f, 0.8f, 0.2f, a) : new Color(1f, 1f, 1f, a);
                GUI.Label(r, text, numStyle);
            }
        }
    }
}
#endif
