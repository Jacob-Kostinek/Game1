using InfinityForge.Core;
using InfinityForge.Presentation;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Player
{
    /// <summary>
    /// Production gameplay camera (Task V2.4): the approved C1 Tactical preset (pitch 65 deg, distance 20 m, FOV 45 deg),
    /// rigid follow, mouse-wheel zoom as a distance multiplier 0.75x-1.5x.
    /// Presentation only: holds no gameplay state, never changes aiming rules. Aiming still casts the mouse ray through
    /// whatever camera is active (PlayerController.Aim), so it stays correct at every zoom level.
    ///
    /// The wheel is ignored while the pointer is over interface (UiPointer), while a combat-pausing page is open
    /// (CombatPause) and while the application is not focused, so inventory/list scrolling and menus never zoom the camera.
    /// Tick <see cref="useLegacyCamera"/> to get the previous fixed camera (offset 0,14,-9, current FOV) back.
    /// Zoom is not saved yet (a future Camera Settings page will own persistence).
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("C1 Tactical (approved)")]
        [Range(30f, 85f)] [SerializeField] private float pitch = 65f;
        [Range(6f, 40f)] [SerializeField] private float distance = 20f;
        [Range(20f, 90f)] [SerializeField] private float fieldOfView = 45f;

        [Header("Zoom (distance multiplier)")]
        [SerializeField] private float zoomMin = 0.75f;
        [SerializeField] private float zoomMax = 1.5f;
        [Tooltip("Multiplier change per mouse-wheel notch.")]
        [SerializeField] private float zoomStep = 0.05f;
        [Tooltip("Smoothing speed of zoom changes, 1/seconds.")]
        [Range(1f, 30f)] [SerializeField] private float zoomSpeed = 10f;
        [SerializeField] private bool wheelZoom = true;

        [Header("Fallback")]
        [Tooltip("ON: previous fixed camera (offset below, FOV left as in the scene).")]
        [SerializeField] private bool useLegacyCamera;
        [Tooltip("Offset from the target for the legacy camera.")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 14f, -9f);

        [System.NonSerialized] private float zoomTarget = 1f;
        [System.NonSerialized] private float zoomCurrent = 1f;
        [System.NonSerialized] private Camera cam;

        /// <summary>Whether the mouse wheel changes the zoom (a visual preference; default on).</summary>
        public bool WheelZoomEnabled { get { return wheelZoom; } set { wheelZoom = value; } }

        /// <summary>Current distance multiplier target (0.75-1.5).</summary>
        public float Zoom
        {
            get { return zoomTarget; }
            set { zoomTarget = Mathf.Clamp(value, zoomMin, zoomMax); }
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            zoomTarget = zoomCurrent = Mathf.Clamp(1f, zoomMin, zoomMax);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (useLegacyCamera)
            {
                transform.position = target.position + offset;
                transform.rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);
                transform.position += ScreenShake.Tick(Time.unscaledDeltaTime);   // presentation only (V2.6)
                return;
            }

            ReadWheel();
            zoomCurrent = Mathf.Lerp(zoomCurrent, zoomTarget, 1f - Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime, 0.1f) * zoomSpeed));

            float p = pitch * Mathf.Deg2Rad;
            Vector3 back = new Vector3(0f, Mathf.Sin(p), -Mathf.Cos(p));
            Vector3 focus = target.position;
            Vector3 pos = focus + back * (distance * zoomCurrent);

            if (cam == null) cam = GetComponent<Camera>();
            if (cam != null) { cam.orthographic = false; cam.fieldOfView = fieldOfView; }
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(focus - pos, Vector3.up);
            transform.position += ScreenShake.Tick(Time.unscaledDeltaTime);       // presentation only (V2.6): small, capped, switchable, last step
        }

        private void ReadWheel()
        {
            if (!wheelZoom || !Application.isFocused) return;
            if (UiPointer.IsOverUi || CombatPause.IsPaused) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) Zoom = zoomTarget - Mathf.Sign(wheel) * zoomStep;
        }
    }
}
