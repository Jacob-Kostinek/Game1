using UnityEngine;

namespace InfinityForge.Characters
{
    /// <summary>
    /// Two-bone arm solver for the rigid, un-skinned player model (V4/V5). The upper arm (pivot = shoulder) and the lower arm (pivot = elbow,
    /// includes the glove) are rotated so the glove marker reaches its target: the equipped weapon's grips, or the relaxed rest pose.
    /// Runs in LateUpdate after the procedural animator and the weapon recoil, so the arms follow weapon recoil, body bob and lean for free.
    /// Visual only: it moves arm parts and nothing else.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CharacterArmIK : MonoBehaviour
    {
        [System.Serializable]
        public class Arm
        {
            public Transform upper;
            public Transform lower;
            [Tooltip("Marker at the centre of the glove (child of the lower arm).")] public Transform palm;
            [Tooltip("Direction the elbow bends toward, in the character's local space (down and slightly outward looks natural).")]
            public Vector3 pole = new Vector3(0.35f, -1f, -0.25f);
            [System.NonSerialized] public float upperLength, lowerLength;
            [System.NonSerialized] public Quaternion upperRest, lowerRest;
            [System.NonSerialized] public Vector3 upperRestDir, lowerRestDir, lowerRestLocalPos;
            [System.NonSerialized] public Vector3 palmRestInRef;
            [System.NonSerialized] public bool valid;
        }

        [SerializeField] private Arm right = new Arm();
        [SerializeField] private Arm left = new Arm { pole = new Vector3(-0.35f, -1f, -0.25f) };
        [Tooltip("Where the weapon is attached (child of the torso part). The weapon model's origin is its right-hand grip.")]
        [SerializeField] private Transform weaponMount;
        [Tooltip("Rest hand targets follow this part (the torso) so relaxed arms bob and lean with the body.")]
        [SerializeField] private Transform referencePart;
        [Tooltip("IK is skipped while this renderer is off screen.")]
        [SerializeField] private Renderer visibilityRenderer;
        [Range(0f, 1f)] [SerializeField] private float weight = 1f;

        public Transform WeaponMount => weaponMount;

        private Transform targetR, targetL;
        private bool ready;

        private void Awake()
        {
            if (referencePart == null && weaponMount != null) referencePart = weaponMount.parent;
            ready = Init(right) & Init(left);
        }

        private bool Init(Arm a)
        {
            if (a.upper == null || a.lower == null || a.palm == null || a.upper.parent == null) return false;
            Transform frame = a.upper.parent;
            a.upperLength = Vector3.Distance(a.upper.position, a.lower.position);
            a.lowerLength = Vector3.Distance(a.lower.position, a.palm.position);
            a.upperRest = a.upper.localRotation;
            a.lowerRest = a.lower.localRotation;
            a.lowerRestLocalPos = a.lower.localPosition;
            a.upperRestDir = (a.lower.localPosition - a.upper.localPosition).normalized;
            a.lowerRestDir = (frame.InverseTransformPoint(a.palm.position) - a.lower.localPosition).normalized;
            Transform reference = referencePart != null ? referencePart : frame;
            a.palmRestInRef = reference.InverseTransformPoint(a.palm.position);
            a.valid = a.upperLength > 0.01f && a.lowerLength > 0.01f;
            return a.valid;
        }

        /// <summary>Grip targets (null = the relaxed rest pose for that hand). Call again with nulls to release the weapon.</summary>
        public void SetTargets(Transform rightGrip, Transform leftGrip) { targetR = rightGrip; targetL = leftGrip; }

        private void LateUpdate()
        {
            if (!ready || weight <= 0f) return;
            if (visibilityRenderer != null && !visibilityRenderer.isVisible) return;
            Solve(right, targetR);
            Solve(left, targetL);
        }

        private void Solve(Arm a, Transform target)
        {
            Transform frame = a.upper.parent;
            Transform reference = referencePart != null ? referencePart : frame;
            Vector3 targetPos = target != null ? target.position : reference.TransformPoint(a.palmRestInRef);

            Vector3 s = a.upper.position;
            float l1 = a.upperLength, l2 = a.lowerLength;
            // lengths were measured in world units at Awake; the character is never scaled at runtime for the player, so they stay valid
            Vector3 to = targetPos - s;
            float dist = to.magnitude;
            if (dist < 0.0001f) return;
            float reach = (l1 + l2) * 0.999f;
            float d = Mathf.Clamp(dist, Mathf.Abs(l1 - l2) + 0.01f, reach);
            Vector3 u = to / dist;

            float along = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
            Vector3 poleWorld = transform.TransformDirection(a.pole);
            Vector3 pv = poleWorld - u * Vector3.Dot(poleWorld, u);
            pv = pv.sqrMagnitude < 0.0001f ? transform.TransformDirection(Vector3.down) : pv.normalized;
            Vector3 elbow = s + u * along + pv * h;
            Vector3 palm = s + u * d;

            Quaternion upperTarget = Quaternion.FromToRotation(a.upperRestDir, frame.InverseTransformDirection((elbow - s).normalized)) * a.upperRest;
            Quaternion lowerTarget = Quaternion.FromToRotation(a.lowerRestDir, frame.InverseTransformDirection((palm - elbow).normalized)) * a.lowerRest;
            a.upper.localRotation = weight >= 1f ? upperTarget : Quaternion.Slerp(a.upper.localRotation, upperTarget, weight);
            Vector3 elbowLocal = frame.InverseTransformPoint(elbow);
            a.lower.localPosition = weight >= 1f ? elbowLocal : Vector3.Lerp(a.lower.localPosition, elbowLocal, weight);
            a.lower.localRotation = weight >= 1f ? lowerTarget : Quaternion.Slerp(a.lower.localRotation, lowerTarget, weight);
        }

        public bool Ready => ready;
    }
}
