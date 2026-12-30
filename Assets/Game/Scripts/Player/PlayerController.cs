using InfinityForge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Player
{
    /// <summary>
    /// Task 2.1: WASD movement and mouse aiming. The player always faces the mouse position on the ground.
    /// Requires a CharacterController on the same object. Movement values come from a PlayerMovementConfig asset.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementConfig config;
        [Tooltip("Camera used for aiming. If empty, Camera.main is used.")]
        [SerializeField] private Camera aimCamera;
        [Tooltip("Height of the aim plane above the ground (metres). Chest aiming, approved default 1.0 (V2.5).")]
        [Range(0.3f, 2f)] [SerializeField] private float chestHeight = 1f;

        private CharacterController controller;
        private InputAction moveAction;
        private float verticalVelocity;

        private int inputBlockers;

        /// <summary>False while anything (death, a menu) is blocking player input, or arena combat is paused.</summary>
        public bool InputEnabled => inputBlockers == 0 && !CombatPause.IsPaused;

        /// <summary>Blocks movement, aiming and shooting. Every call must be matched by one UnblockInput call.</summary>
        public void BlockInput() => inputBlockers++;

        public void UnblockInput()
        {
            if (inputBlockers > 0) inputBlockers--;
        }

        /// <summary>Direction the player is aiming (flat, normalized). Other systems (weapons) will read this later.</summary>
        public Vector3 AimDirection { get; private set; } = Vector3.forward;

        /// <summary>The cursor's point on the chest-height plane (3D). Updated while aiming.</summary>
        public Vector3 AimPoint { get; private set; }

        /// <summary>World height of the ground under the player (bottom of the character capsule).</summary>
        public float GroundY
        {
            get
            {
                CharacterController cc = controller != null ? controller : GetComponent<CharacterController>();
                return cc != null ? transform.position.y + cc.center.y - cc.height * 0.5f : transform.position.y - 1f;
            }
        }

        public float ChestHeight => chestHeight;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            AimPoint = transform.position + transform.forward * 5f; // sensible value before the first aim update

            moveAction = new InputAction("Move", InputActionType.Value);
            // Phase 11: the WASD set comes from KeyBindings (rebindable). The arrow keys stay as a fixed second set.
            KeyBindings.Define("move_up", "Move up", "Movement", Key.W); KeyBindings.Define("move_down", "Move down", "Movement", Key.S);
            KeyBindings.Define("move_left", "Move left", "Movement", Key.A); KeyBindings.Define("move_right", "Move right", "Movement", Key.D);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            if (config == null)
            {
                Debug.LogError("PlayerController: no PlayerMovementConfig assigned.", this);
            }
        }

        private void OnEnable() => moveAction.Enable();
        private void OnDisable() => moveAction.Disable();
        private void OnDestroy() => moveAction.Dispose();

        private void Update()
        {
            if (config == null || !InputEnabled) return;

            Move();
#if UNITY_EDITOR || DEBUG
            if (devAimOverride) { ApplyAim(devAimPoint); return; }
#endif
            if (InfinityForge.Industry.AutomationAim.TryGetAim(out Vector3 automaticAim)) { ApplyAim(automaticAim); return; }     // Phase 9: automatic targeting (manual mouse movement takes over)
            Aim();
        }

        private void Move()
        {
            Vector2 input = moveAction.ReadValue<Vector2>() + KeyBindings.ReadMove();
            if (KeyBindings.Capturing) input = Vector2.zero;
            if (input.sqrMagnitude > 1f) input.Normalize();
            if (input.sqrMagnitude < 0.0001f && InfinityForge.Industry.AutomationAim.TryGetMove(out Vector2 automatic)) input = automatic;   // Phase 9: automatic movement only fills in when no manual input is held
            Vector3 velocity = MovementMath.HorizontalVelocity(input, config.moveSpeed * (float)InfinityForge.Progression.ProgressionRuntime.Stats.Get(InfinityForge.Progression.StatId.MoveSpeed));

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f; // small downward push keeps the controller grounded
            }
            verticalVelocity += config.gravity * Time.deltaTime;
            velocity.y = verticalVelocity;

            controller.Move(velocity * Time.deltaTime);
        }

        private void Aim()
        {
            Camera cam = aimCamera != null ? aimCamera : Camera.main;
            Mouse mouse = Mouse.current;
            if (cam == null || mouse == null) return;

            // Cast the mouse position onto the chest-height plane (ground + chestHeight).
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Plane aimPlane = new Plane(Vector3.up, new Vector3(0f, GroundY + chestHeight, 0f));
            if (!aimPlane.Raycast(ray, out float distance)) return;

            ApplyAim(ray.GetPoint(distance));
        }

        private void ApplyAim(Vector3 target)
        {
            AimPoint = target;
            Vector3 flat = target - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) return;

            AimDirection = flat.normalized;
            transform.rotation = Quaternion.LookRotation(AimDirection, Vector3.up);
        }

#if UNITY_EDITOR || DEBUG
        [System.NonSerialized] private bool devAimOverride;
        [System.NonSerialized] private Vector3 devAimPoint;

        /// <summary>Benchmark tool only (V2.7, dev builds): aim at a fixed point instead of the mouse so runs are repeatable. Pass false to return to the mouse.</summary>
        public void DevSetAimOverride(bool enabled, Vector3 point)
        {
            devAimOverride = enabled;
            devAimPoint = point;
            if (enabled) ApplyAim(point);
        }
#endif
    }
}
