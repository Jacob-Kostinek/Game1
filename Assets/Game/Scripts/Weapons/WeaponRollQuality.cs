namespace InfinityForge.Weapons
{
    /// <summary>
    /// Overall roll quality of a weapon: the average of its damage and fire rate roll qualities, each measured
    /// inside the weapon's own rarity range (0 = worst possible roll for that rarity, 1 = best).
    /// </summary>
    public static class WeaponRollQuality
    {
        public static double Overall(WeaponInstance weapon)
            => (weapon.DamageRollQuality + weapon.FireRateRollQuality) * 0.5d;
    }
}
