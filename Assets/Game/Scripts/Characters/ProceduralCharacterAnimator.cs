using System;
using InfinityForge.Core;
using InfinityForge.Enemies;
using UnityEngine;

namespace InfinityForge.Characters
{
    /// <summary>
    /// Cheap procedural animation for part-based character models (V2.3): no Animator, no skinning, just a handful of transforms.
    /// It measures how fast the character moves (so it works for the CharacterController player and the kinematic enemies alike),
    /// swings the limbs about their joint pivots, bobs/leans the body, breathes while idle, and plays a short lunge when the enemy attacks.
    /// Purely visual: it never reads or changes health, damage, speed or any gameplay value.
    /// Frozen while arena combat is paused; skipped while the model is off screen (checked through the Visibility Renderer).
    /// Rig layout (limb names, swing amounts) is filled in by the editor pipeline (CharacterRigBuilder); everything is tweakable here.
    /// </summary>
    public class ProceduralCharacterAnimator : MonoBehaviour
    {
        [Serializable]
        public class Limb
        {
            public Transform joint;
            [Tooltip("Phase offset in degrees (0 and 180 = opposite legs).")] public float phaseDegrees;
            [Tooltip("Maximum swing in degrees at full walking speed.")] public float swingDegrees = 30f;
            public Vector3 axis = Vector3.right;
            [NonSerialized] public Quaternion rest;
        }

        [Header("Rig")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [SerializeField] private Transform tail;
        [Tooltip("Everything that bobs with the body, including the body part itself (head, arms, tail, weapon ...).")]
        [SerializeField] private Transform[] bobbing = new Transform[0];
        [SerializeField] private Limb[] limbs = new Limb[0];
        [Tooltip("Animation is skipped while this renderer is not visible to any camera.")]
        [SerializeField] private Renderer visibilityRenderer;

        [Header("Walk")]
        [Tooltip("Metres travelled per full leg cycle.")] [SerializeField] private float strideLength = 1.6f;
        [Tooltip("Speed (m/s) at which limbs reach their full swing.")] [SerializeField] private float referenceSpeed = 5f;
        [SerializeField] private float bobHeight = 0.04f;
        [SerializeField] private float leanDegrees = 6f;

        [Header("Idle")]
        [SerializeField] private float breathHeight = 0.012f;
        [SerializeField] private float breathHz = 1.2f;
        [SerializeField] private float headSwayDegrees = 4f;

        [Header("Attack (enemies)")]
        [SerializeField] private float attackSeconds = 0.28f;
        [SerializeField] private float lungeMetres = 0.25f;
        [SerializeField] private float lungePitchDegrees = 12f;

        [Header("Variation (visual only)")]
        [Tooltip("Random size variation so groups do not look cloned (+/- fraction). 0 = none.")]
        [Range(0f, 0.2f)] [SerializeField] private float scaleJitter = 0f;
        [SerializeField] private bool randomPhase = true;

        [NonSerialized] private Vector3[] bobRestPos;
        [NonSerialized] private Quaternion bodyRest, headRest, tailRest;
        [NonSerialized] private Vector3 lastPos;
        [NonSerialized] private float measureTimer, measuredSpeed, walk, phase, attackT = 1f;
        [NonSerialized] private float idleClock;
        [NonSerialized] private bool ready;
        [NonSerialized] private EnemyController enemy;

        private void Awake()
        {
            Vector3 p0 = transform.position;                       // seed from the spawn position + frame: distinct per instance, no UnityEngine.Random used
            var rng = new System.Random(unchecked(((int)(p0.x * 1000f) * 397) ^ ((int)(p0.z * 1000f) * 31) ^ Time.frameCount));   // own generator: never touches UnityEngine.Random sequences used by gameplay
            if (scaleJitter > 0f) transform.localScale *= 1f + ((float)rng.NextDouble() * 2f - 1f) * scaleJitter;
            if (randomPhase) { phase = (float)rng.NextDouble() * Mathf.PI * 2f; idleClock = (float)rng.NextDouble() * 10f; }
            CacheRest();
        }

        private void CacheRest()
        {
            int n = bobbing != null ? bobbing.Length : 0;
            bobRestPos = new Vector3[n];
            for (int i = 0; i < n; i++) if (bobbing[i] != null) bobRestPos[i] = bobbing[i].localPosition;
            if (body != null) bodyRest = body.localRotation;
            if (head != null) headRest = head.localRotation;
            if (tail != null) tailRest = tail.localRotation;
            if (limbs != null) foreach (Limb l in limbs) if (l != null && l.joint != null) l.rest = l.joint.localRotation;
            lastPos = transform.position;
            ready = true;
        }

        private void OnEnable()
        {
            enemy = GetComponentInParent<EnemyController>();
            if (enemy != null) enemy.Attacked += TriggerAttack;
            lastPos = transform.position;
        }

        private void OnDisable()
        {
            if (enemy != null) enemy.Attacked -= TriggerAttack;
            enemy = null;
        }

        /// <summary>Starts the short attack lunge (called automatically for enemies).</summary>
        public void TriggerAttack() { attackT = 0f; }

        private void Update()
        {
            if (!ready || CombatPause.IsPaused) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // speed measured over ~0.1 s windows (enemies move in fixed steps, so a per-frame measurement would flicker)
            measureTimer += dt;
            if (measureTimer >= 0.1f)
            {
                Vector3 p = transform.position;
                Vector3 d = p - lastPos; d.y = 0f;
                measuredSpeed = d.magnitude / measureTimer;
                lastPos = p; measureTimer = 0f;
            }

            if (visibilityRenderer != null && !visibilityRenderer.isVisible) return;   // off screen: skip the pose work

            float targetWalk = Mathf.Clamp01(measuredSpeed / Mathf.Max(0.1f, referenceSpeed));
            walk = Mathf.Lerp(walk, targetWalk, 1f - Mathf.Exp(-dt * 10f));
            phase += measuredSpeed / Mathf.Max(0.2f, strideLength) * Mathf.PI * 2f * dt;
            idleClock += dt;
            if (attackT < 1f) attackT = Mathf.Min(1f, attackT + dt / Mathf.Max(0.05f, attackSeconds));

            float bob = (1f - Mathf.Cos(phase * 2f)) * 0.5f * bobHeight * walk;
            float breath = Mathf.Sin(idleClock * breathHz * Mathf.PI * 2f) * breathHeight * (1f - walk);
            float lunge = Mathf.Sin(attackT * Mathf.PI);
            Vector3 offset = new Vector3(0f, bob + breath, lunge * lungeMetres);

            if (bobbing != null)
                for (int i = 0; i < bobbing.Length; i++)
                    if (bobbing[i] != null) bobbing[i].localPosition = bobRestPos[i] + offset;
            if (body != null)
            {
                body.localRotation = bodyRest * Quaternion.Euler(walk * leanDegrees + lunge * lungePitchDegrees, 0f, 0f);
            }
            if (head != null)
                head.localRotation = headRest * Quaternion.Euler(-walk * leanDegrees * 0.5f + lunge * lungePitchDegrees * 0.8f,
                                                                 Mathf.Sin(idleClock * 0.7f) * headSwayDegrees * (1f - walk), 0f);
            if (tail != null)
                tail.localRotation = tailRest * Quaternion.Euler(0f, Mathf.Sin(phase) * 14f * (0.35f + walk) + Mathf.Sin(idleClock * 1.1f) * 6f, 0f);

            if (limbs != null)
                foreach (Limb l in limbs)
                {
                    if (l == null || l.joint == null) continue;
                    float angle = Mathf.Sin(phase + l.phaseDegrees * Mathf.Deg2Rad) * l.swingDegrees * walk;
                    l.joint.localRotation = l.rest * Quaternion.AngleAxis(angle, l.axis);
                }
        }
    }
}
