using System;

namespace InfinityForge.Combat
{
    /// <summary>
    /// Plain C# health rule with no Unity dependencies. Uses double to match the project's large-number approach.
    /// </summary>
    public class Health
    {
        public double Max { get; }
        public double Current { get; private set; }
        public bool IsDead => Current <= 0d;

        /// <summary>Raised with the amount of damage actually applied.</summary>
        public event Action<double> Damaged;
        public event Action Died;

        public Health(double max)
        {
            Max = max > 0d ? max : 1d;
            Current = Max;
        }

        /// <summary>Brings health back to full (used when the player respawns).</summary>
        public void RestoreFull()
        {
            Current = Max;
        }

        public void ApplyDamage(double amount)
        {
            if (IsDead || amount <= 0d) return;

            double applied = Math.Min(amount, Current);
            Current -= applied;
            Damaged?.Invoke(applied);

            if (IsDead)
            {
                Current = 0d;
                Died?.Invoke();
            }
        }
    }
}
