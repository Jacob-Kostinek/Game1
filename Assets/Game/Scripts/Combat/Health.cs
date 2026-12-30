using System;

namespace InfinityForge.Combat
{
    /// <summary>
    /// Plain C# health rule with no Unity dependencies. Uses double to match the project's large-number approach.
    /// </summary>
    public class Health
    {
        public double Max { get; private set; }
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

        /// <summary>
        /// Changes the maximum (character bonuses). Current health keeps its ABSOLUTE value, so raising the maximum never heals (no allocation/respec
        /// heal exploit) and lowering it only clamps. Invalid values are ignored.
        /// </summary>
        public void SetMax(double newMax)
        {
            if (double.IsNaN(newMax) || double.IsInfinity(newMax) || newMax < 1d) return;
            Max = newMax;
            if (Current > Max) Current = Max;
        }

        /// <summary>Adds health (regeneration). Does nothing when dead. Returns the amount really healed.</summary>
        public double Heal(double amount)
        {
            if (IsDead || !(amount > 0d) || double.IsNaN(amount)) return 0d;
            double healed = Math.Min(amount, Max - Current);
            if (healed <= 0d) return 0d;
            Current += healed;
            return healed;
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
