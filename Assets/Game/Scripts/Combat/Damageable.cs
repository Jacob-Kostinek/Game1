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

        public void TakeDamage(double amount)
        {
            if (Health.IsDead) return;

            double before = Health.Current;
            Health.ApplyDamage(amount);
            double applied = before - Health.Current;   // what was really applied (limited by remaining health)

            if (logDamage && Debug.isDebugBuild)   // V2.7: no per-hit string building or log writes in release builds
            {
                Debug.Log($"{name} took {amount:0.##} damage. Health: {Health.Current:0.##}/{Health.Max:0.##}", this);
            }

            // Presentation hook (V2.6): one-way notification, never read back. There are no critical hits in the combat system yet.
            if (applied > 0d)
                PresentationEvents.RaiseDamage(new DamageEvent { target = this, amount = applied, critical = false, killed = Health.IsDead, position = transform.position });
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
