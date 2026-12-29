namespace InfinityForge.Presentation
{
    /// <summary>
    /// Concurrency limit for one kind of effect (V2.6). Plain C#, no Unity types, covered by the self-test.
    /// Each begun effect occupies a slot until its lifetime ends. When every slot is busy: the oldest effect is RECYCLED (its slot is
    /// reused) if it is already mostly finished, otherwise the new effect is SKIPPED. Skipping or recycling only ever affects visuals.
    /// </summary>
    public sealed class EffectBudget
    {
        private float[] expiry;
        private float[] lifetime;

        public int Played;
        public int Skipped;
        public int Recycled;

        /// <summary>The oldest slot is only recycled once less than this fraction of its life remains.</summary>
        public const float RecycleBelowRemaining = 0.4f;

        public EffectBudget(int capacity) { Resize(capacity); }

        public int Capacity { get { return expiry.Length; } }

        public void Resize(int capacity)
        {
            if (capacity < 1) capacity = 1;
            if (expiry != null && expiry.Length == capacity) return;
            expiry = new float[capacity];
            lifetime = new float[capacity];
        }

        public int ActiveCount(float now)
        {
            int n = 0;
            for (int i = 0; i < expiry.Length; i++) if (expiry[i] > now) n++;
            return n;
        }

        /// <summary>True when the effect may be played (a free slot, or a recycled one).</summary>
        public bool TryBegin(float now, float effectLifetime)
        {
            if (effectLifetime < 0.01f) effectLifetime = 0.01f;
            int free = -1, oldest = 0;
            float oldestFraction = float.MaxValue;
            for (int i = 0; i < expiry.Length; i++)
            {
                if (expiry[i] <= now) { free = i; break; }
                float fraction = (expiry[i] - now) / lifetime[i];
                if (fraction < oldestFraction) { oldestFraction = fraction; oldest = i; }
            }

            if (free >= 0)
            {
                expiry[free] = now + effectLifetime; lifetime[free] = effectLifetime; Played++;
                return true;
            }
            if (oldestFraction < RecycleBelowRemaining)
            {
                expiry[oldest] = now + effectLifetime; lifetime[oldest] = effectLifetime; Played++; Recycled++;
                return true;
            }
            Skipped++;
            return false;
        }

        public void Clear()
        {
            for (int i = 0; i < expiry.Length; i++) { expiry[i] = 0f; lifetime[i] = 1f; }
        }

        public void ResetCounters() { Played = Skipped = Recycled = 0; }
    }
}
