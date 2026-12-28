#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Camera follow rig used only by the Camera Lab (Task V1.4). Plain class: the stage calls <see cref="Update"/> from LateUpdate.
    /// Contains: follow damping, look-ahead, zoom smoothing, banded dynamic zoom, trauma-based shake, optional yaw.
    /// Presentation only; it never touches simulation state.
    /// </summary>
    public class CameraLabRig
    {
        public CameraSettings s = new CameraSettings();

        private Vector3 focus;
        private bool initialised;
        private Vector3 lookOffset;
        private float zoomCur = 1f;
        private float dynCur = 1f;
        private int band;
        private float trauma;
        private float noiseT;

        public Vector3 Focus { get { return focus; } }
        public float EffectiveZoom { get { return zoomCur * dynCur; } }
        public float DynamicZoomFactor { get { return dynCur; } }
        public int DensityBand { get { return band; } }
        public float Trauma { get { return trauma; } }

        public void Reset()
        {
            initialised = false;
            lookOffset = Vector3.zero;
            zoomCur = Mathf.Clamp(s.zoom, s.zoomMin, s.zoomMax);
            dynCur = 1f;
            band = 0;
            trauma = 0f;
        }

        /// <summary>Adds shake (0..1 scale of a strong hit). Trauma is capped so extreme fire rates cannot pile up into a violent camera.</summary>
        public void AddTrauma(float amount)
        {
            trauma = Mathf.Min(0.6f, trauma + amount);
        }

        /// <summary>Positions the camera WITHOUT shake (the aim ray is taken from this pose).</summary>
        public void Update(Camera cam, Vector3 playerPos, Vector3 aimOffsetFlat, int enemiesInView, float dt)
        {
            dt = Mathf.Min(dt, 0.1f);

            // look-ahead toward the aim point (smoothed so it never jumps)
            Vector3 targetLook = Vector3.zero;
            if (s.lookAheadOn && aimOffsetFlat.sqrMagnitude > 0.01f)
                targetLook = aimOffsetFlat.normalized * (s.lookAhead * Mathf.Clamp01(aimOffsetFlat.magnitude / 8f));
            lookOffset = Vector3.Lerp(lookOffset, targetLook, 1f - Mathf.Exp(-dt / 0.25f));

            Vector3 raw = playerPos + lookOffset;
            if (!initialised) { focus = raw; initialised = true; }
            else if (s.dampingOn && s.followDamping > 0.001f) focus = Vector3.Lerp(focus, raw, 1f - Mathf.Exp(-dt / s.followDamping));
            else focus = raw;

            // user zoom (distance multiplier) with smoothing
            float zTarget = Mathf.Clamp(s.zoom, s.zoomMin, s.zoomMax);
            zoomCur = Mathf.Lerp(zoomCur, zTarget, 1f - Mathf.Exp(-dt * s.zoomSpeed));

            // dynamic zoom: density bands (40 enemies per band) with hysteresis, slow smoothing => no constant zooming
            if (s.dynamicZoomOn)
            {
                while (band < 4 && enemiesInView > (band + 1) * 40 + 8) band++;
                while (band > 0 && enemiesInView < band * 40 - 8) band--;
            }
            else band = 0;
            float dynTarget = s.dynamicZoomOn ? 1f + s.dynamicZoom * band / 4f : 1f;
            dynCur = Mathf.Lerp(dynCur, dynTarget, 1f - Mathf.Exp(-dt / 1.8f));

            float mult = zoomCur * dynCur;
            float yaw = s.yawOn ? s.yaw : 0f;
            float p = s.pitch * Mathf.Deg2Rad;
            Vector3 back = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, Mathf.Sin(p), -Mathf.Cos(p));
            Vector3 pos = focus + back * (s.distance * mult);

            cam.orthographic = s.orthographic;
            if (s.orthographic) cam.orthographicSize = s.orthoSize * mult;
            else cam.fieldOfView = s.fov;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(focus - pos, Vector3.up);
        }

        /// <summary>Applies the shake offset on top of the base pose (call after the aim ray has been taken, unless testing shake-vs-aim).</summary>
        public void ApplyShake(Camera cam, float dt)
        {
            trauma = Mathf.Max(0f, trauma - dt * 1.4f);
            if (!s.shakeOn || trauma <= 0.0001f) return;
            noiseT += dt;
            float amp = trauma * trauma * 0.9f * s.shake;   // metres at max trauma and shake 1
            float nx = Mathf.PerlinNoise(noiseT * 28f, 0.13f) - 0.5f;
            float ny = Mathf.PerlinNoise(0.71f, noiseT * 28f) - 0.5f;
            cam.transform.position += (cam.transform.right * nx + cam.transform.up * ny) * 2f * amp;
        }
    }
}
#endif
