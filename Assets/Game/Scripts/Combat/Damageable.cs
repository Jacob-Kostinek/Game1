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

            Health.ApplyDamage(amount);

            if (logDamage)
            {
                Debug.Log($"{name} took {amount:0.##} damage. Health: {Health.Current:0.##}/{Health.Max:0.##}", this);
            }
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
