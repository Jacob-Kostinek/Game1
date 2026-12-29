using System.Collections.Generic;
using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.Enemies;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>Counters for the developer overlay.</summary>
    public struct EffectsStats
    {
        public int activeFlashes, activeImpacts, activeDeaths, activeEmbers, activeTrails, pooledTrails, trailCapacity;
        public int recycled, skipped, culledDistance, culledOffscreen, played;
        public int particlesFlash, particlesSpark, particlesPuff, particlesEmber;
    }

    /// <summary>
    /// The shared, pooled effects service (V2.6): muzzle flashes, projectile trails, enemy / obstacle / ground impacts, enemy death and
    /// generic bursts. It only LISTENS to <see cref="PresentationEvents"/>; it holds no gameplay state and nothing here is ever read back
    /// by gameplay. Particles go into four shared ParticleSystems (no per-effect objects); trails are pooled GameObjects. Limits: a logical
    /// budget per kind (<see cref="EffectBudget"/>), particle caps per system, distance culling/halving and off-screen skipping.
    /// Intensity, density and the accessibility flags come from <see cref="VisualPreferencesStore"/>.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EffectsService : MonoBehaviour
    {
        public static EffectsService Instance { get; private set; }

        private PresentationLibrary library;
        private EffectLimits limits;
        private ParticleChannel flash, spark, puff, ember;
        private EffectBudget flashBudget, impactBudget, deathBudget, emberBudget;
        private readonly Stack<TrailFollower> freeTrails = new Stack<TrailFollower>();
        private readonly List<TrailFollower> allTrails = new List<TrailFollower>();
        private Camera cam;
        private bool wasPaused;
        private float lastFlashTime = -10f;
        private int culledDistance, culledOffscreen, trailSkipped;

        public PresentationLibrary Library { get { return library; } }
        public EffectLimits Limits { get { return limits; } }

        public void Initialize(PresentationLibrary lib)
        {
            Instance = this;
            library = lib;
            limits = lib.limits ?? new EffectLimits();

            flash = new ParticleChannel(ChannelKind.Flash, transform, limits.flashParticles);
            spark = new ParticleChannel(ChannelKind.Spark, transform, limits.sparkParticles);
            puff = new ParticleChannel(ChannelKind.Puff, transform, limits.puffParticles);
            ember = new ParticleChannel(ChannelKind.Ember, transform, limits.emberParticles);
            flashBudget = new EffectBudget(limits.maxFlashes);
            impactBudget = new EffectBudget(limits.maxImpacts);
            deathBudget = new EffectBudget(limits.maxDeaths);
            emberBudget = new EffectBudget(limits.maxEmbers);
        }

        private void OnEnable()
        {
            PresentationEvents.Shot -= OnShot; PresentationEvents.Shot += OnShot;
            PresentationEvents.Impact -= OnImpact; PresentationEvents.Impact += OnImpact;
            PresentationEvents.Damage -= OnDamage; PresentationEvents.Damage += OnDamage;
            PresentationEvents.LootDropped -= OnLootDropped; PresentationEvents.LootDropped += OnLootDropped;
            PresentationEvents.LootCollected -= OnLootCollected; PresentationEvents.LootCollected += OnLootCollected;
        }

        private void OnDisable()
        {
            PresentationEvents.Shot -= OnShot;
            PresentationEvents.Impact -= OnImpact;
            PresentationEvents.Damage -= OnDamage;
            PresentationEvents.LootDropped -= OnLootDropped;
            PresentationEvents.LootCollected -= OnLootCollected;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            bool paused = CombatPause.IsPaused;
            if (paused != wasPaused)
            {
                wasPaused = paused;
                if (flash != null) { flash.SetPaused(paused); spark.SetPaused(paused); puff.SetPaused(paused); ember.SetPaused(paused); }
            }
        }

        /// <summary>Stops and clears everything transient (scene change).</summary>
        public void ClearTransient()
        {
            if (flash == null) return;
            flash.Clear(); spark.Clear(); puff.Clear(); ember.Clear();
            flashBudget.Clear(); impactBudget.Clear(); deathBudget.Clear(); emberBudget.Clear();
            for (int i = 0; i < allTrails.Count; i++) if (allTrails[i] != null && allTrails[i].InUse) allTrails[i].ReleaseNow();
            ScreenShake.Clear();
        }

        // ------------------------------------------------------------ helpers

        private VisualPreferences Prefs { get { return VisualPreferencesStore.Current; } }

        private Camera Cam()
        {
            if (cam == null) cam = Camera.main;
            return cam;
        }

        /// <summary>Distance and screen test. Returns false when the effect should not be played at all; scale is 1, or 0.5 when far away.</summary>
        public bool Gate(Vector3 position, out float scale)
        {
            scale = 1f;
            Camera c = Cam();
            if (c == null) return true;
            float dist = (position - c.transform.position).magnitude;
            if (dist > limits.cullDistance) { culledDistance++; return false; }
            Vector3 vp = c.WorldToViewportPoint(position);
            float m = limits.offscreenMargin;
            if (vp.z < 0f || vp.x < -m || vp.x > 1f + m || vp.y < -m || vp.y > 1f + m) { culledOffscreen++; return false; }
            if (dist > limits.simplifyDistance) scale = 0.5f;
            return true;
        }

        private static int Count(int baseCount, float factor)
        {
            if (baseCount <= 0 || factor <= 0f) return 0;
            int n = Mathf.RoundToInt(baseCount * factor);
            return (n == 0 && factor > 0.2f) ? 1 : n;
        }

        private static Vector3 Spread(Vector3 forward, float degrees)
        {
            Quaternion q = Quaternion.AngleAxis(Random.Range(-degrees, degrees), Vector3.up) * Quaternion.AngleAxis(Random.Range(-degrees, degrees) * 0.5f, Vector3.Cross(forward, Vector3.up));
            return q * forward;
        }

        private static Color WithAlpha(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        // ------------------------------------------------------------ shots

        private void OnShot(ShotEvent e)
        {
            WeaponPresentation wp = library.Find(e.weaponId, e.category);
            if (wp == null) return;
            VisualPreferences p = Prefs;
            ScreenShake.AddWeapon(wp.muzzle.shake);
            // V4/V5: the flash comes out of the weapon model's barrel when one is shown; the trail still follows the real projectile.
            Vector3 flashPosition = e.hasVisualMuzzle ? e.visualMuzzle : e.muzzle;
            PlayMuzzle(wp.muzzle, flashPosition, e.direction, p, e.flashScale > 0.01f ? e.flashScale : 1f);
            AttachTrail(wp.trail, e, p);
        }

        private void PlayMuzzle(MuzzleStyle m, Vector3 position, Vector3 direction, VisualPreferences p, float flashScale = 1f)
        {
            float inten = p.muzzleFlashIntensity;
            if (inten <= 0.01f) return;
            if (!Gate(position, out float scale)) return;
            float now = Time.time;

            // flash: with Reduced Flashes the muzzle flash is dimmer, smaller, and limited to a few per second (no strobing at high fire rates)
            bool reduced = p.reducedFlashes;
            if (!(reduced && now - lastFlashTime < 0.16f) && flashBudget.TryBegin(now, m.flashLife))
            {
                lastFlashTime = now;
                float size = m.flashSize * Mathf.Lerp(0.55f, 1f, inten) * (reduced ? 0.6f : 1f) * scale * flashScale;
                Color c = WithAlpha(m.flashColor, (reduced ? 0.45f : 0.95f) * inten);
                flash.Emit(position, Vector3.zero, size, m.flashLife, c, Random.Range(0f, 360f));
            }

            int sparks = Count(m.sparks, p.particleDensity * inten * scale);
            if (sparks > 0 && impactBudget.TryBegin(now, m.sparkLife))
            {
                for (int i = 0; i < sparks; i++)
                {
                    Vector3 v = Spread(direction, m.sparkSpread) * (m.sparkSpeed * Random.Range(0.6f, 1.2f)) + Vector3.up * Random.Range(0f, 1.2f);
                    spark.Emit(position, v, m.sparkSize * Random.Range(0.8f, 1.2f), m.sparkLife * Random.Range(0.7f, 1.1f), WithAlpha(m.flashColor, 0.9f));
                }
            }
        }

        private void AttachTrail(TrailStyle t, ShotEvent e, VisualPreferences p)
        {
            if (t == null || !t.enabled || e.projectile == null) return;
            float vis = p.projectileTrailVisibility;
            if (vis <= 0.01f) return;
            if (!Gate(e.muzzle, out _)) return;
            TrailFollower f = AcquireTrail();
            if (f == null) { trailSkipped++; return; }
            f.Begin(e.projectile, t, vis, p.reducedFlashes);
        }

        private TrailFollower AcquireTrail()
        {
            while (freeTrails.Count > 0)
            {
                TrailFollower f = freeTrails.Pop();
                if (f != null) return f;
            }
            if (allTrails.Count >= limits.maxTrails) return null;
            TrailFollower created = TrailFollower.Create(transform, this);
            allTrails.Add(created);
            return created;
        }

        public void ReturnTrail(TrailFollower f) { freeTrails.Push(f); }

        // ------------------------------------------------------------ impacts

        private void OnImpact(ImpactEvent e)
        {
            VisualPreferences p = Prefs;
            float inten = p.impactIntensity;
            if (inten <= 0.01f) return;
            WeaponPresentation wp = library.Find(e.weaponId, e.category);
            float weaponScale = wp != null ? wp.impactScale : 1f;
            SurfaceStyle style = e.surface == HitSurface.Enemy ? (e.critical ? library.enemyCritHit : library.enemyHit)
                               : e.surface == HitSurface.Ground ? library.groundHit : library.obstacleHit;
            if (!Gate(e.point, out float scale)) return;

            float now = Time.time;
            if (!impactBudget.TryBegin(now, Mathf.Max(style.sparkLife, style.puffLife))) return;

            float f = p.particleDensity * inten * scale * weaponScale;
            Vector3 n = e.normal.sqrMagnitude > 0.001f ? e.normal.normalized : Vector3.up;

            int sparks = Count(style.sparks, f);
            for (int i = 0; i < sparks; i++)
            {
                Vector3 v = (n + Random.insideUnitSphere * 0.9f + Vector3.up * 0.3f).normalized * (style.sparkSpeed * Random.Range(0.5f, 1.1f));
                spark.Emit(e.point, v, style.sparkSize * Random.Range(0.8f, 1.2f), style.sparkLife * Random.Range(0.7f, 1.1f), style.sparkColor);
            }
            int puffs = Count(style.puffs, f);
            for (int i = 0; i < puffs; i++)
            {
                Vector3 v = (n * 0.6f + Random.insideUnitSphere * 0.5f) * 0.8f;
                puff.Emit(e.point + n * 0.05f, v, style.puffSize * Random.Range(0.8f, 1.2f) * Mathf.Lerp(0.7f, 1f, inten), style.puffLife, WithAlpha(style.puffColor, style.puffColor.a * inten), Random.Range(0f, 360f));
            }
            if (style.flashSize > 0f && !p.reducedFlashes && flashBudget.TryBegin(now, 0.06f))
                flash.Emit(e.point + n * 0.1f, Vector3.zero, style.flashSize * inten * scale, 0.07f, WithAlpha(style.flashColor, 0.9f * inten), Random.Range(0f, 360f));
        }

        // ------------------------------------------------------------ deaths and damage-driven effects

        private void OnDamage(DamageEvent e)
        {
            if (e.target == null) return;
            if (e.target.TryGetComponent(out EnemyController _))
            {
                if (e.killed) PlayDeath(e.position + Vector3.up * 0.2f, library.enemyDeath, Prefs);
            }
            else if (e.target.TryGetComponent(out InfinityForge.Player.PlayerController _))
            {
                ScreenShake.AddEvent(Mathf.Clamp(0.08f + (float)(e.amount / System.Math.Max(1d, e.target.Health.Max)) * 0.5f, 0.08f, 0.35f));
            }
        }

        public void PlayDeath(Vector3 position, DeathStyle d, VisualPreferences p)
        {
            float inten = p.deathEffectIntensity;
            if (inten <= 0.01f) return;
            if (!Gate(position, out float scale)) return;
            float now = Time.time;
            if (!deathBudget.TryBegin(now, 0.6f)) return;

            float f = p.particleDensity * inten * scale;
            int sparks = Count(d.sparks, f);
            for (int i = 0; i < sparks; i++)
            {
                Vector3 v = (Random.onUnitSphere + Vector3.up * 0.8f).normalized * (d.sparkSpeed * Random.Range(0.4f, 1.1f));
                spark.Emit(position, v, d.sparkSize * Random.Range(0.8f, 1.3f), Random.Range(0.25f, 0.5f), d.color);
            }
            int puffs = Count(d.puffs, f);
            for (int i = 0; i < puffs; i++)
                puff.Emit(position + Random.insideUnitSphere * 0.25f, Random.insideUnitSphere * 0.8f + Vector3.up * 0.5f, d.puffSize * Random.Range(0.8f, 1.2f) * Mathf.Lerp(0.7f, 1f, inten), Random.Range(0.45f, 0.7f), new Color(d.color.r * 0.6f, d.color.g * 0.6f, d.color.b * 0.6f, 0.5f * inten), Random.Range(0f, 360f));
            if (!p.reducedFlashes && d.flashSize > 0f && flashBudget.TryBegin(now, 0.1f))
                flash.Emit(position, Vector3.zero, d.flashSize * inten * scale, 0.1f, WithAlpha(d.color, 0.8f * inten), Random.Range(0f, 360f));
            ScreenShake.AddEvent(d.shake);
        }

        // ------------------------------------------------------------ generic API (loot, showcase, future systems)

        /// <summary>A coloured burst of sparks (and an optional soft flash) at a position. Counts are scaled by particle density and intensity.</summary>
        public void PlayBurst(Vector3 position, Color color, int sparks, float speed, float size, float intensity, bool upward)
        {
            VisualPreferences p = Prefs;
            if (intensity <= 0.01f) return;
            if (!Gate(position, out float scale)) return;
            float now = Time.time;
            if (!impactBudget.TryBegin(now, 0.5f)) return;
            int n = Count(sparks, p.particleDensity * intensity * scale);
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = upward ? (Vector3.up * 1.4f + Random.insideUnitSphere * 0.8f) : Random.onUnitSphere;
                spark.Emit(position, dir.normalized * (speed * Random.Range(0.5f, 1.1f)), size * Random.Range(0.8f, 1.3f), Random.Range(0.3f, 0.6f), color);
            }
            if (!p.reducedFlashes && flashBudget.TryBegin(now, 0.1f))
                flash.Emit(position, Vector3.zero, size * 9f * intensity * scale, 0.1f, WithAlpha(color, 0.6f * intensity), Random.Range(0f, 360f));
        }

        /// <summary>A slow rising glow particle (loot embers).</summary>
        public void PlayEmber(Vector3 position, Color color, float size, float intensity)
        {
            if (intensity <= 0.01f || Prefs.particleDensity <= 0.01f) return;
            if (!emberBudget.TryBegin(Time.time, 1.2f)) return;
            Vector3 v = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.8f, 1.6f), Random.Range(-0.2f, 0.2f));
            ember.Emit(position, v, size * Random.Range(0.8f, 1.3f), Random.Range(0.9f, 1.4f), WithAlpha(color, 0.85f * intensity));
        }

        private void OnLootDropped(LootEvent e)
        {
            float inten = Prefs.lootEffectIntensity;
            int tier = (int)e.rarity;
            PlayBurst(e.position + Vector3.up * 0.3f, e.color, 4 + tier * 4, 3f + tier * 0.7f, 0.08f + tier * 0.01f, inten, true);
        }

        private void OnLootCollected(LootEvent e)
        {
            float inten = Prefs.lootEffectIntensity;
            int tier = (int)e.rarity;
            PlayBurst(e.position + Vector3.up * 0.4f, e.color, 6 + tier * 3, 4f, 0.08f, inten, true);
        }

        // ------------------------------------------------------------ diagnostics

        public EffectsStats GetStats()
        {
            float now = Time.time;
            var s = new EffectsStats();
            if (flash == null) return s;
            s.activeFlashes = flashBudget.ActiveCount(now);
            s.activeImpacts = impactBudget.ActiveCount(now);
            s.activeDeaths = deathBudget.ActiveCount(now);
            s.activeEmbers = emberBudget.ActiveCount(now);
            int active = 0;
            for (int i = 0; i < allTrails.Count; i++) if (allTrails[i] != null && allTrails[i].InUse) active++;
            s.activeTrails = active;
            s.pooledTrails = freeTrails.Count;
            s.trailCapacity = limits.maxTrails;
            s.recycled = flashBudget.Recycled + impactBudget.Recycled + deathBudget.Recycled + emberBudget.Recycled;
            s.skipped = flashBudget.Skipped + impactBudget.Skipped + deathBudget.Skipped + emberBudget.Skipped + trailSkipped;
            s.played = flashBudget.Played + impactBudget.Played + deathBudget.Played + emberBudget.Played;
            s.culledDistance = culledDistance;
            s.culledOffscreen = culledOffscreen;
            s.particlesFlash = flash.ParticleCount; s.particlesSpark = spark.ParticleCount; s.particlesPuff = puff.ParticleCount; s.particlesEmber = ember.ParticleCount;
            return s;
        }

        public void ResetCounters()
        {
            if (flash == null) return;
            flashBudget.ResetCounters(); impactBudget.ResetCounters(); deathBudget.ResetCounters(); emberBudget.ResetCounters();
            culledDistance = culledOffscreen = trailSkipped = 0;
        }
    }
}
