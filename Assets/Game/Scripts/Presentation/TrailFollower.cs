using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// A pooled projectile trail (V2.6). Follows a bullet in LateUpdate; when the bullet is gone it stops emitting, lets the last
    /// segment fade and returns itself to the pool. Never touches the bullet.
    /// </summary>
    public sealed class TrailFollower : MonoBehaviour
    {
        private TrailRenderer trail;
        private Transform target;
        private float releaseAt;
        private bool finishing;
        private EffectsService owner;

        public bool InUse { get; private set; }

        public static TrailFollower Create(Transform parent, EffectsService owner)
        {
            var go = new GameObject("Fx_Trail");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<TrailFollower>();
            f.owner = owner;
            f.trail = go.AddComponent<TrailRenderer>();
            f.trail.sharedMaterial = FxMaterials.Plain;
            f.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.trail.receiveShadows = false;
            f.trail.minVertexDistance = 0.12f;
            f.trail.alignment = LineAlignment.View;
            f.trail.numCapVertices = 0;
            f.trail.emitting = false;
            go.SetActive(false);
            return f;
        }

        public void Begin(Transform projectile, TrailStyle style, float visibility, bool reduced)
        {
            target = projectile;
            finishing = false;
            InUse = true;
            gameObject.SetActive(true);
            transform.position = projectile.position;

            float alpha = Mathf.Clamp01(style.color.a * visibility * (reduced ? 0.7f : 1f));
            trail.time = Mathf.Max(0.02f, style.time);
            trail.startWidth = style.width * Mathf.Lerp(0.6f, 1f, visibility);
            trail.endWidth = 0f;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(style.color, 0f), new GradientColorKey(style.color, 1f) },
                new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            trail.Clear();
            trail.emitting = true;
        }

        private void LateUpdate()
        {
            if (!InUse) return;
            if (target != null)
            {
                transform.position = target.position;
                return;
            }
            if (!finishing)
            {
                finishing = true;
                trail.emitting = false;
                releaseAt = Time.time + trail.time + 0.05f;
            }
            else if (Time.time >= releaseAt) ReleaseNow();
        }

        public void ReleaseNow()
        {
            InUse = false;
            target = null;
            trail.emitting = false;
            trail.Clear();
            gameObject.SetActive(false);
            if (owner != null) owner.ReturnTrail(this);
        }
    }
}
