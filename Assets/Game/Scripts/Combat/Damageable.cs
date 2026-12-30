using InfinityForge.Presentation;
using UnityEngine;

namespace InfinityForge.Combat
{
    /// <summary>
    /// Scene wrapper around a Health rule. Put this on anything that can be hurt (player, enemies, targets).
    /// Systems that own the stats (for example an enemy config) can call Initialize to set max health.
    /// </summary>
    public class Damageable : MonoBehaviour
    {
        [SerializeField] private double maxHealth = 30d;
        [SerializeField] private bool destroyOnDeath = true;
        [Tooltip("Temporary debug output. Will be replaced by proper feedback.")]
        [SerializeField] private bool logDamage = true;

        private Health health;

        /// <summary>Enemy strength factor used for skill XP (1 = the reference enemy). Set by the enemy's own setup.</summary>
        public double RewardScale { get; set; } = 1d;

        /// <summary>Optional incoming-damage rule (the player's damage reduction). Returns the damage that really counts. Null = none.</summary>
        public System.Func<double, double> IncomingFilter { get; set; }

        /// <summary>Phase 8: multiplier on damage taken (boss vulnerability windows, shields, Boss Hunting). 1 = normal.</summary>
        public double DamageTakenScale { get; set; } = 1d;

        /// <summary>Changes the maximum health without healing (character bonuses).</summary>
        public void SetMaxHealth(double newMax) { Health.SetMax(newMax); }

        /// <summary>The health rule. Created on first use so setup order does not matter.</summary>
        public Health Health
        {
            get
            {
                EnsureHealth();
                return health;
            }
        }

        private void Awake() => EnsureHealth();

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }

        /// <summary>Replaces the health rule with a fresh one at full health.</summary>
        public void Initialize(double newMaxHealth)
        {
            if (health != null) health.Died -= OnDied;
            maxHealth = newMaxHealth;
            health = new Health(maxHealth);
            health.Died += OnDied;
        }

        /// <summary>Applies damage and returns how much was REALLY applied (0 when already dead). <paramref name="critical"/> only labels the presentation events; the caller decided it.</summary>
        public double TakeDamage(double amount, bool critical = false)
        {
            if (Health.IsDead) return 0d;
            if (IncomingFilter != null) amount = IncomingFilter(amount);
            if (DamageTakenScale != 1d) amount *= DamageTakenScale;
            if (!(amount > 0d)) return 0d;

            double before = Health.Current;
            Health.ApplyDamage(amount);
            double applied = before - Health.Current;   // what was really applied (limited by remaining health)

            if (logDamage && Debug.isDebugBuild)   // V2.7: no per-hit string building or log writes in release builds
            {
                Debug.Log($"{name} took {amount:0.##} damage. Health: {Health.Current:0.##}/{Health.Max:0.##}", this);
            }

            // Presentation hook (V2.6): one-way notification, never read back. The critical flag comes from the single roll made when the shot was fired.
            if (applied > 0d)
            {
                PresentationEvents.RaiseDamage(new DamageEvent { target = this, amount = applied, critical = critical, killed = Health.IsDead, position = transform.position });
                if (IncomingFilter != null) CombatEvents.RaisePlayerTookDamage(applied, Health.Max);
            }
            return applied;
        }

        private void EnsureHealth()
        {
            if (health != null) return;
            health = new Health(maxHealth);
            health.Died += OnDied;
        }

        private void OnDied()
        {
            if (destroyOnDeath) Destroy(gameObject);
        }
    }
}
