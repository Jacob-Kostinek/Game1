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

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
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
            Aim();
        }

        private void Move()
        {
            Vector2 input = moveAction.ReadValue<Vector2>();
            Vector3 velocity = MovementMath.HorizontalVelocity(input, config.moveSpeed);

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

            // Cast the mouse position onto a flat plane at the player's height.
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Plane aimPlane = new Plane(Vector3.up, transform.position);
            if (!aimPlane.Raycast(ray, out float distance)) return;

            Vector3 target = ray.GetPoint(distance);
            Vector3 flat = target - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) return;

            AimDirection = flat.normalized;
            transform.rotation = Quaternion.LookRotation(AimDirection, Vector3.up);
        }
    }
}
