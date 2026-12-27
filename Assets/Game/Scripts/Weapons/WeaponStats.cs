namespace InfinityForge.Weapons
{
    /// <summary>
    /// A snapshot of a weapon's numbers. Built from an instance's rolled values plus its definition
    /// (base stats), or from base stats with character multipliers applied (effective stats).
    /// Always created fresh from the original values, never modified, so bonuses cannot stack up or
    /// change the weapon instance.
    /// </summary>
    public readonly struct WeaponStats
    {
        public readonly double Damage;
        public readonly double ShotsPerSecond;
        public readonly float BulletSpeed;
        public readonly float Range;

        /// <summary>Damage x fire rate. Reload, critical hits and similar mechanics are not included yet.</summary>
        public double Dps => Damage * ShotsPerSecond;

        public WeaponStats(double damage, double shotsPerSecond, float bulletSpeed, float range)
        {
            Damage = damage;
            ShotsPerSecond = shotsPerSecond;
            BulletSpeed = bulletSpeed;
            Range = range;
        }

        public static WeaponStats FromInstance(WeaponInstance weapon, WeaponDefinition definition)
            => new WeaponStats(weapon.Damage, weapon.ShotsPerSecond, definition.bulletSpeed, definition.range);

        /// <summary>Returns a NEW set of stats with the multipliers applied. This one is unchanged.</summary>
        public WeaponStats WithMultipliers(double damageMultiplier, double fireRateMultiplier)
            => new WeaponStats(Damage * damageMultiplier, ShotsPerSecond * fireRateMultiplier, BulletSpeed, Range);
    }
}
