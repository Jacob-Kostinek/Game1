using System;

namespace InfinityForge.Utilities
{
    /// <summary>Source of random numbers. Lets generation code be tested with a fixed seed.</summary>
    public interface IRandomSource
    {
        /// <summary>Returns a number in [0, 1).</summary>
        double NextDouble();
    }

    /// <summary>Default implementation backed by System.Random.</summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random random;

        public SystemRandomSource() { random = new Random(); }
        public SystemRandomSource(int seed) { random = new Random(seed); }

        public double NextDouble() => random.NextDouble();
    }
}
