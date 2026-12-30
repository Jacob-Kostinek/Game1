using UnityEngine;

namespace InfinityForge.RangeView
{
    /// <summary>
    /// Procedural animation of the Basic Training Bot model in the Range View (V6-V8). Rotates the separate Head / ArmR / ArmL / Torso parts of
    /// the generated robot (their pivots sit at the joints): idle scan, raising the arms to aim, recoil on every shot, a bowed head when the
    /// robot has nothing to do. 100% cosmetic: it is driven by the lane's visual clock and never touches the facility or any reward.
    /// Plain C# with no allocations per frame.
    /// </summary>
    public sealed class RangeRobotRig
    {
        public enum State { Inactive = 0, Idle = 1, Ready = 2, Shooting = 3 }

        public const float MaxArmRaise = 82f;

        public readonly GameObject Root;
        public readonly Transform WeaponMount;
        public readonly Renderer StatusRenderer;

        private readonly Transform head, armR, armL, torso;
        private readonly Quaternion headBase, armRBase, armLBase, torsoBase;
        private readonly float phase;
        private float aim;          // 0 = arms down, 1 = weapon raised and aimed
        private float headYaw, headPitch;

        public float Aim { get { return aim; } }
        public float HeadYaw { get { return headYaw; } }
        public float HeadPitch { get { return headPitch; } }

        private RangeRobotRig(GameObject root, float phase)
        {
            Root = root;
            this.phase = phase;
            head = FindDeep(root.transform, "Head");
            armR = FindDeep(root.transform, "ArmR");
            armL = FindDeep(root.transform, "ArmL");
            torso = FindDeep(root.transform, "Torso");
            WeaponMount = FindDeep(root.transform, "ATT_WeaponMount");
            Transform status = FindDeep(root.transform, "Status");
            StatusRenderer = status != null ? status.GetComponentInChildren<Renderer>() : null;
            headBase = head != null ? head.localRotation : Quaternion.identity;
            armRBase = armR != null ? armR.localRotation : Quaternion.identity;
            armLBase = armL != null ? armL.localRotation : Quaternion.identity;
            torsoBase = torso != null ? torso.localRotation : Quaternion.identity;
        }

        public static RangeRobotRig Create(GameObject prefab, Transform parent, float phase)
        {
            if (prefab == null) return null;
            GameObject go = Object.Instantiate(prefab, parent);
            go.name = "TrainingBot";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            return new RangeRobotRig(go, phase);
        }

        /// <summary>The pure state choice (tested): what a lane's robot is doing.</summary>
        public static State Choose(bool hasRobot, bool hasWeapon, bool hasTarget, bool shooting)
        {
            if (!hasRobot) return State.Inactive;
            if (!hasWeapon) return State.Inactive;
            if (!hasTarget) return State.Ready;
            return shooting ? State.Shooting : State.Idle;
        }

        /// <summary>Target arm raise (0..1) for a state.</summary>
        public static float AimGoal(State s)
        {
            switch (s)
            {
                case State.Shooting: return 1f;
                case State.Idle: return 0.85f;      // target is respawning: weapon stays up
                case State.Ready: return 0.5f;
                default: return 0f;
            }
        }

        /// <summary>Arm pitch in degrees (negative = forward / up) for an aim amount and a recoil kick (0..1).</summary>
        public static float ArmPitch(float aimAmount, float recoil)
        {
            return -MaxArmRaise * Mathf.Clamp01(aimAmount) - 7f * Mathf.Clamp01(recoil);
        }

        public void Animate(State state, float recoil, float time, float dt, bool reducedMotion)
        {
            aim = Mathf.MoveTowards(aim, AimGoal(state), dt * 3f);
            float kick = reducedMotion ? recoil * 0.4f : recoil;

            float armPitch = ArmPitch(aim, kick);
            float inward = 16f * aim;
            if (armR != null) armR.localRotation = armRBase * Quaternion.Euler(armPitch, -inward, 0f);
            if (armL != null) armL.localRotation = armLBase * Quaternion.Euler(armPitch, inward, 0f);

            float yawGoal, pitchGoal;
            if (state == State.Shooting || state == State.Idle) { yawGoal = 0f; pitchGoal = -2f * kick; }
            else if (state == State.Ready) { yawGoal = reducedMotion ? 0f : Mathf.Sin(time * 0.9f + phase) * 14f; pitchGoal = 0f; }
            else { yawGoal = reducedMotion ? 0f : Mathf.Sin(time * 0.45f + phase) * 10f; pitchGoal = 24f; }      // inactive: head bowed, slow glance

            float k = 1f - Mathf.Exp(-dt * 8f);
            headYaw = Mathf.Lerp(headYaw, yawGoal, k);
            headPitch = Mathf.Lerp(headPitch, pitchGoal, k);
            if (head != null) head.localRotation = headBase * Quaternion.Euler(headPitch, headYaw, 0f);
            if (torso != null) torso.localRotation = torsoBase * Quaternion.Euler(-2.2f * kick, 0f, 0f);
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
