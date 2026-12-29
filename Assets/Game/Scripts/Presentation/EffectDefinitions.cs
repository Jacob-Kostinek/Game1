using System;
using System.Collections.Generic;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>Muzzle flash and firing feel of one weapon type.</summary>
    [Serializable]
    public class MuzzleStyle
    {
        public Color flashColor = new Color(1f, 0.85f, 0.5f);
        [Tooltip("Flash size in metres.")] public float flashSize = 0.7f;
        [Tooltip("Flash lifetime in seconds. Keep it very short.")] public float flashLife = 0.06f;
        public int sparks = 3;
        public float sparkSpeed = 7f;
        public float sparkSize = 0.07f;
        public float sparkLife = 0.16f;
        [Tooltip("Spread of the sparks in degrees.")] public float sparkSpread = 22f;
        [Tooltip("Screen shake added per shot (0..1 trauma). Ordinary weapons stay very small; continuous fire is capped separately.")]
        public float shake = 0.04f;
    }

    /// <summary>Projectile trail of one weapon type. Short and thin by design (readable at high fire rates).</summary>
    [Serializable]
    public class TrailStyle
    {
        public bool enabled = true;
        public Color color = new Color(1f, 0.9f, 0.6f, 0.8f);
        public float width = 0.06f;
        [Tooltip("Trail length in seconds of travel (keep it short).")] public float time = 0.1f;
    }

    /// <summary>Everything that gives one weapon type its own look. New weapon types add an entry; the effects service is not changed.</summary>
    [Serializable]
    public class WeaponPresentation
    {
        [Tooltip("A WeaponDefinition id (e.g. weapon_pistol), or a category as 'category:Pistol'. A weapon id wins over its category.")]
        public string key = "category:Pistol";
        public MuzzleStyle muzzle = new MuzzleStyle();
        public TrailStyle trail = new TrailStyle();
        [Tooltip("Multiplies impact effect size/count for this weapon.")] public float impactScale = 1f;
    }

    /// <summary>What an impact on one kind of surface looks like.</summary>
    [Serializable]
    public class SurfaceStyle
    {
        public Color sparkColor = new Color(1f, 0.85f, 0.45f);
        public int sparks = 5;
        public float sparkSpeed = 6f;
        public float sparkSize = 0.08f;
        public float sparkLife = 0.22f;
        public Color puffColor = new Color(0.7f, 0.7f, 0.65f, 0.55f);
        public int puffs = 2;
        public float puffSize = 0.45f;
        public float puffLife = 0.45f;
        [Tooltip("A short bright flash at the hit point (skipped when Reduced Flashes is on).")] public float flashSize = 0f;
        public Color flashColor = Color.white;
    }

    [Serializable]
    public class DeathStyle
    {
        public Color color = new Color(1f, 0.45f, 0.25f);
        public int sparks = 14;
        public float sparkSpeed = 8f;
        public float sparkSize = 0.1f;
        public int puffs = 4;
        public float puffSize = 0.9f;
        public float flashSize = 1.4f;
        public float shake = 0.06f;
    }

    /// <summary>Floating damage number appearance. One style per category that exists in the combat system.</summary>
    [Serializable]
    public class DamageNumberStyle
    {
        public Color color = Color.white;
        [Tooltip("Font size in UI pixels at size setting 1.0.")] public float fontSize = 30f;
        [Range(0f, 1f)] public float opacity = 1f;
        public float duration = 0.9f;
        [Tooltip("Rise in metres over the lifetime (0 = no movement).")] public float rise = 1.3f;
        [Tooltip("Random sideways offset in metres so numbers do not stack.")] public float jitter = 0.35f;
    }

    /// <summary>Concurrency and distance limits. Presentation may be reduced or skipped when they are hit; gameplay never is.</summary>
    [Serializable]
    public class EffectLimits
    {
        [Header("Concurrent effects per kind (logical effects, not particles)")]
        public int maxFlashes = 24;
        public int maxImpacts = 48;
        public int maxDeaths = 16;
        public int maxEmbers = 64;
        public int maxTrails = 48;
        [Header("Particle caps per shared system")]
        public int flashParticles = 96;
        public int sparkParticles = 700;
        public int puffParticles = 220;
        public int emberParticles = 400;
        [Header("Distance (metres from the camera)")]
        [Tooltip("Beyond this nothing is played.")] public float cullDistance = 70f;
        [Tooltip("Beyond this effects are halved.")] public float simplifyDistance = 38f;
        [Tooltip("Viewport margin outside the screen where effects are still played.")] public float offscreenMargin = 0.12f;
        [Header("Damage numbers and loot")]
        public int maxDamageNumbers = 40;
        public int maxNewNumbersPerFrame = 6;
        public int maxLootVisuals = 60;
    }

    /// <summary>
    /// Designer-editable presentation data (optional asset at Resources/Presentation/PresentationLibrary, created by
    /// Tools > Infinity Forge > Presentation > Create Library). Without the asset the same defaults come from <see cref="PresentationDefaults"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Presentation Library", fileName = "PresentationLibrary")]
    public class PresentationLibrary : ScriptableObject
    {
        public List<WeaponPresentation> weapons = new List<WeaponPresentation>();
        public SurfaceStyle enemyHit = new SurfaceStyle();
        public SurfaceStyle enemyCritHit = new SurfaceStyle();
        public SurfaceStyle obstacleHit = new SurfaceStyle();
        public SurfaceStyle groundHit = new SurfaceStyle();
        public DeathStyle enemyDeath = new DeathStyle();
        public DamageNumberStyle damageDealt = new DamageNumberStyle();
        public DamageNumberStyle damageCritical = new DamageNumberStyle();
        public DamageNumberStyle damageTaken = new DamageNumberStyle();
        public EffectLimits limits = new EffectLimits();

        public static PresentationLibrary CreateDefault()
        {
            var lib = CreateInstance<PresentationLibrary>();
            lib.hideFlags = HideFlags.DontSave;
            PresentationDefaults.Populate(lib);
            return lib;
        }

        public WeaponPresentation Find(string weaponId, WeaponCategory category)
        {
            if (!string.IsNullOrEmpty(weaponId))
                for (int i = 0; i < weapons.Count; i++)
                    if (weapons[i] != null && weapons[i].key == weaponId) return weapons[i];
            string catKey = "category:" + category;
            for (int i = 0; i < weapons.Count; i++)
                if (weapons[i] != null && weapons[i].key == catKey) return weapons[i];
            return weapons.Count > 0 ? weapons[0] : null;
        }
    }

    /// <summary>Production defaults for the three existing weapon types and all surfaces.</summary>
    public static class PresentationDefaults
    {
        public static void Populate(PresentationLibrary lib)
        {
            lib.weapons = new List<WeaponPresentation>
            {
                // Pistol: one big, clean pop. Short bright trail.
                new WeaponPresentation
                {
                    key = "category:Pistol", impactScale = 1.0f,
                    muzzle = new MuzzleStyle { flashColor = new Color(1f, 0.88f, 0.55f), flashSize = 0.75f, flashLife = 0.06f, sparks = 3, sparkSpeed = 7f, sparkSize = 0.07f, sparkLife = 0.16f, sparkSpread = 20f, shake = 0.05f },
                    trail = new TrailStyle { enabled = true, color = new Color(1f, 0.92f, 0.65f, 0.85f), width = 0.07f, time = 0.10f }
                },
                // SMG: small, quick flashes and thin short trails so a stream of shots stays readable.
                new WeaponPresentation
                {
                    key = "category:Smg", impactScale = 0.7f,
                    muzzle = new MuzzleStyle { flashColor = new Color(1f, 0.78f, 0.38f), flashSize = 0.45f, flashLife = 0.04f, sparks = 2, sparkSpeed = 6f, sparkSize = 0.05f, sparkLife = 0.12f, sparkSpread = 30f, shake = 0.018f },
                    trail = new TrailStyle { enabled = true, color = new Color(1f, 0.75f, 0.35f, 0.6f), width = 0.04f, time = 0.07f }
                },
                // Assault rifle: medium flash, longer forward sparks, the longest (still short) trail.
                new WeaponPresentation
                {
                    key = "category:AssaultRifle", impactScale = 0.9f,
                    muzzle = new MuzzleStyle { flashColor = new Color(1f, 0.7f, 0.3f), flashSize = 0.6f, flashLife = 0.05f, sparks = 4, sparkSpeed = 10f, sparkSize = 0.06f, sparkLife = 0.2f, sparkSpread = 12f, shake = 0.03f },
                    trail = new TrailStyle { enabled = true, color = new Color(1f, 0.95f, 0.75f, 0.75f), width = 0.055f, time = 0.14f }
                }
            };

            lib.enemyHit = new SurfaceStyle { sparkColor = new Color(1f, 0.35f, 0.25f), sparks = 6, sparkSpeed = 5.5f, sparkSize = 0.09f, sparkLife = 0.25f, puffColor = new Color(0.85f, 0.2f, 0.18f, 0.5f), puffs = 1, puffSize = 0.5f, puffLife = 0.3f, flashSize = 0.5f, flashColor = new Color(1f, 0.8f, 0.7f) };
            lib.enemyCritHit = new SurfaceStyle { sparkColor = new Color(1f, 0.85f, 0.2f), sparks = 12, sparkSpeed = 8f, sparkSize = 0.12f, sparkLife = 0.32f, puffColor = new Color(1f, 0.7f, 0.15f, 0.6f), puffs = 2, puffSize = 0.8f, puffLife = 0.35f, flashSize = 0.9f, flashColor = new Color(1f, 0.95f, 0.6f) };
            lib.obstacleHit = new SurfaceStyle { sparkColor = new Color(0.95f, 0.9f, 0.75f), sparks = 5, sparkSpeed = 6.5f, sparkSize = 0.07f, sparkLife = 0.22f, puffColor = new Color(0.62f, 0.6f, 0.55f, 0.55f), puffs = 3, puffSize = 0.5f, puffLife = 0.5f, flashSize = 0f };
            lib.groundHit = new SurfaceStyle { sparkColor = new Color(0.75f, 0.62f, 0.4f), sparks = 3, sparkSpeed = 4f, sparkSize = 0.06f, sparkLife = 0.25f, puffColor = new Color(0.55f, 0.47f, 0.34f, 0.5f), puffs = 3, puffSize = 0.6f, puffLife = 0.55f, flashSize = 0f };
            lib.enemyDeath = new DeathStyle();

            lib.damageDealt = new DamageNumberStyle { color = new Color(1f, 0.95f, 0.8f), fontSize = 30f, duration = 0.9f, rise = 1.3f, jitter = 0.35f };
            lib.damageCritical = new DamageNumberStyle { color = new Color(1f, 0.78f, 0.15f), fontSize = 42f, duration = 1.1f, rise = 1.6f, jitter = 0.3f };
            lib.damageTaken = new DamageNumberStyle { color = new Color(1f, 0.35f, 0.35f), fontSize = 34f, duration = 1.0f, rise = 1.2f, jitter = 0.2f };
            lib.limits = new EffectLimits();
        }
    }
}
