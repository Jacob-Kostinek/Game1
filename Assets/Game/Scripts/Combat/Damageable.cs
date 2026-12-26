using UnityEngine;

namespace InfinityForge.Combat
{
    /// <summary>
    /// Scene wrapper around a Health rule. Put this on anything that can be hurt (targets now, enemies later).
    /// </summary>
    public class Damageable : MonoBehaviour
    {
        [SerializeField] private double maxHealth = 30d;
        [SerializeField] private bool destroyOnDeath = true;
        [Tooltip("Temporary debug output. Will be replaced by proper feedback.")]
        [SerializeField] private bool logDamage = true;

        public Health Health { get; private set; }

        private void Awake()
        {
            Health = new Health(maxHealth);
            Health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (Health != null) Health.Died -= OnDied;
        }

        public void TakeDamage(double amount)
        {
            Health.ApplyDamage(amount);

            if (logDamage)
            {
                Debug.Log($"{name} took {amount:0.##} damage. Health: {Health.Current:0.##}/{Health.Max:0.##}", this);
            }
        }

        private void OnDied()
        {
            if (destroyOnDeath) Destroy(gameObject);
        }
    }
}
