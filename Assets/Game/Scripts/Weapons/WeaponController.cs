using InfinityForge.Inventory;
using InfinityForge.Presentation;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Fires the equipped weapon while the left mouse button is held, in the player's aim direction.
    /// Effective stats = the weapon's base stats x permanent character training, calculated fresh every
    /// time, so bonuses never change the weapon and never stack. The fire rate limiter lives here (not on
    /// the weapon), so swapping weapons cannot reset the cooldown.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class WeaponController : MonoBehaviour
    {
        [Tooltip("How far in front of the player's center bullets appear.")]
        [SerializeField] private float muzzleDistance = 1f;
        [Tooltip("Height of the muzzle above the ground (metres). 1.0 = the old behaviour; the real value will come from the player model's attachment point (V2.3).")]
        [SerializeField] private float muzzleHeight = 1f;
        [Tooltip("Flat: bullets fly horizontally at muzzle height (the aim point is only used for the direction on the ground). Aimed: bullets fly in 3D from the muzzle toward the chest-plane aim point.")]
        [SerializeField] private BulletPathMode bulletPath = BulletPathMode.FlatAtMuzzleHeight;
        [Tooltip("Aimed mode only: when the aim point is closer than this (horizontally), fall back to a flat shot so the direction cannot flip.")]
        [SerializeField] private float minAimedDistance = 1.5f;

        private readonly FireRateLimiter limiter = new FireRateLimiter();
        private PlayerController player;
        private PlayerEquipment equipment;
        private bool warnedMissingPrefab;
        private PlayerWeaponVisuals visuals;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            equipment = GetComponent<PlayerEquipment>();

            if (equipment == null) Debug.LogError("WeaponController: add a Player Equipment component to the Player.", this);
        }

        /// <summary>Equipped weapon's stats with character training applied. Check HasEquippedWeapon first.</summary>
        public WeaponStats EffectiveStats => EffectiveFor(equipment.BaseStats, EquippedCategory);

        /// <summary>Category number of the equipped weapon (-1 = none). Weapon mastery bonuses apply per category.</summary>
        public int EquippedCategory => HasEquippedWeapon ? (int)equipment.Definition.category : -1;

        /// <summary>
        /// Phase 7: base stats x the unified stat engine (attributes, training, skills, mastery of THIS weapon type, talents). Non-critical numbers;
        /// critical hits are rolled per shot in Fire. Attack speed is also limited by the balance's absolute shots-per-second ceiling.
        /// </summary>
        public static WeaponStats EffectiveFor(WeaponStats baseStats, int category)
        {
            StatEngine s = ProgressionRuntime.Stats;
            double shots = System.Math.Min(baseStats.ShotsPerSecond * s.Get(StatId.AttackSpeed, category), ProgressionRuntime.Balance.maxShotsPerSecond);
            return new WeaponStats(baseStats.Damage * s.Get(StatId.WeaponDamage, category), shots, baseStats.BulletSpeed, baseStats.Range);
        }

        public BulletPathMode BulletPath { get => bulletPath; set => bulletPath = value; }

        public bool HasEquippedWeapon => equipment != null && equipment.HasWeapon;

        private void Update()
        {
            if (!HasEquippedWeapon) return;

            Bullet bulletPrefab = equipment.Definition.bulletPrefab;
            if (bulletPrefab == null)
            {
                if (!warnedMissingPrefab)
                {
                    Debug.LogError($"WeaponController: '{equipment.Definition.displayName}' has no Bullet Prefab.", equipment.Definition);
                    warnedMissingPrefab = true;
                }
                return;
            }

            Mouse mouse = Mouse.current;
            bool triggerHeld = player.InputEnabled && ((!UiPointer.IsOverUi && mouse != null && mouse.leftButton.isPressed) || (InfinityForge.Industry.AutomationAim.WantsFire && !InfinityForge.Extended.ChallengeRuntime.BlocksAutomation));   // Phase 9: automatic firing is the same trigger
#if UNITY_EDITOR || DEBUG
            if (devForceTrigger) triggerHeld = true;   // benchmark tool (V2.7): hold the trigger without the mouse; the normal fire-rate limiter still applies
#endif

            WeaponStats stats = EffectiveStats;
            int shots = limiter.Tick(Time.deltaTime, triggerHeld, (float)stats.ShotsPerSecond);
            for (int i = 0; i < shots; i++) Fire(bulletPrefab, stats);
        }

#if UNITY_EDITOR || DEBUG
        [System.NonSerialized] private bool devForceTrigger;

        /// <summary>Benchmark tool only (V2.7, dev builds): holds the trigger down as if the left mouse button were pressed.</summary>
        public bool DevForceTrigger { get => devForceTrigger; set => devForceTrigger = value; }

        /// <summary>Benchmark tool only (V2.7, dev builds): fires exactly one shot of the equipped weapon through the normal Fire path, ignoring the fire-rate limiter (for stress tests).</summary>
        public bool DevFireOnce()
        {
            if (!HasEquippedWeapon) return false;
            Bullet prefab = equipment.Definition.bulletPrefab;
            if (prefab == null) return false;
            Fire(prefab, EffectiveStats);
            return true;
        }
#endif

        /// <summary>Total damage multiplier of the equipped weapon type from every source (training is one of them; it is not applied separately).</summary>
        public double DamageMultiplier => ProgressionRuntime.Stats.Get(StatId.WeaponDamage, EquippedCategory);

        public double FireRateMultiplier => ProgressionRuntime.Stats.Get(StatId.AttackSpeed, EquippedCategory);

        private void Fire(Bullet bulletPrefab, WeaponStats stats)
        {
            GetShotPreview(out Vector3 origin, out Vector3 position, out Vector3 direction);

            // Critical hit: exactly ONE roll per shot. The result travels with the bullet to the damage number, effects and audio (no separate presentation roll).
            int category = (int)equipment.Definition.category;
            StatEngine engine = ProgressionRuntime.Stats;
            bool critical = StatMath.RollCrit(engine.Get(StatId.CritChance, category), UnityEngine.Random.value);
            double shotDamage = critical ? StatMath.ApplyCrit(stats.Damage, engine.Get(StatId.CritDamage, category)) : stats.Damage;

            Bullet bullet = Instantiate(bulletPrefab, position, Quaternion.LookRotation(direction));
            bullet.Launch(direction, stats.BulletSpeed, shotDamage, stats.Range, transform, origin);
            bullet.SetCritical(critical);

            // Presentation (V2.6): label the bullet with its weapon and announce the shot. No gameplay value is read or changed.
            WeaponDefinition definition = equipment.Definition;
            bullet.SetPresentation(definition.category, definition.id);
            var shot = new ShotEvent { muzzle = position, direction = direction, category = definition.category, weaponId = definition.id, projectile = bullet.transform, flashScale = 1f };
            if (visuals == null) visuals = GetComponent<PlayerWeaponVisuals>();   // V4/V5 (optional): the flash comes from the weapon model's barrel; bullets still start at `position`
            if (visuals != null && visuals.TryGetVisualMuzzle(out Vector3 visualMuzzle)) { shot.visualMuzzle = visualMuzzle; shot.hasVisualMuzzle = true; shot.flashScale = visuals.FlashScale; }
            PresentationEvents.RaiseShot(shot);
        }

        /// <summary>Where and in which direction a shot fired right now would go: <paramref name="origin"/> = the sweep origin
        /// (player centre at muzzle height), <paramref name="muzzle"/> = where the bullet appears, <paramref name="direction"/> = its
        /// travel direction. Read-only; Fire uses exactly this, so diagnostic tools (AssetPreview shot lines) always show the real rule.</summary>
        public void GetShotPreview(out Vector3 origin, out Vector3 muzzle, out Vector3 direction)
        {
            Vector3 flat = player.AimDirection;
            origin = new Vector3(transform.position.x, player.GroundY + muzzleHeight, transform.position.z);
            muzzle = origin + flat * muzzleDistance;
            direction = ComputeDirection(muzzle, player.AimPoint, flat, bulletPath, minAimedDistance);
        }

        public float MuzzleHeight => muzzleHeight;
        public float MuzzleDistance => muzzleDistance;

        /// <summary>Direction of a new bullet. Flat = the horizontal aim direction. Aimed = from the muzzle toward the chest-plane
        /// aim point (flat fallback when that point is too close or behind the muzzle). Pure function, covered by the self-test.</summary>
        public static Vector3 ComputeDirection(Vector3 muzzle, Vector3 aimPoint, Vector3 flatDirection, BulletPathMode mode, float minDistance)
        {
            if (mode != BulletPathMode.AimedAtChestPoint) return flatDirection;
            Vector3 to = aimPoint - muzzle;
            Vector3 toFlat = new Vector3(to.x, 0f, to.z);
            if (toFlat.magnitude < minDistance || Vector3.Dot(toFlat, flatDirection) <= 0f) return flatDirection;
            return to.normalized;
        }
    }

    /// <summary>Production bullet path choices compared in V2.5 (director decides which becomes the default).</summary>
    public enum BulletPathMode
    {
        FlatAtMuzzleHeight = 0,
        AimedAtChestPoint = 1
    }
}
