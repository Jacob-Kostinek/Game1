namespace InfinityForge.Weapons
{
    /// <summary>
    /// One individual generated weapon. Immutable on purpose: the rolled values are permanently attached
    /// to this weapon. Character training bonuses and future per-weapon upgrades are applied on top of
    /// these values elsewhere, they never overwrite them.
    /// The single constructor with matching parameter names lets Newtonsoft deserialize it (Task 4.5).
    /// </summary>
    public sealed class WeaponInstance
    {
        /// <summary>Unique id of this exact weapon (a GUID string).</summary>
        public string Id { get; }

        /// <summary>Id of the WeaponDefinition this was generated from.</summary>
        public string DefinitionId { get; }

        public Rarity Rarity { get; }
        public int ItemLevel { get; }

        /// <summary>Rolled base damage per bullet (includes item level and rarity roll).</summary>
        public double Damage { get; }

        /// <summary>Rolled base shots per second (includes item level and rarity roll).</summary>
        public double ShotsPerSecond { get; }

        /// <summary>Where the damage roll fell inside its rarity range: 0 = worst, 1 = best.</summary>
        public double DamageRollQuality { get; }

        /// <summary>Where the fire rate roll fell inside its rarity range: 0 = worst, 1 = best.</summary>
        public double FireRateRollQuality { get; }

        public WeaponInstance(string id, string definitionId, Rarity rarity, int itemLevel,
            double damage, double shotsPerSecond, double damageRollQuality, double fireRateRollQuality)
        {
            Id = id;
            DefinitionId = definitionId;
            Rarity = rarity;
            ItemLevel = itemLevel;
            Damage = damage;
            ShotsPerSecond = shotsPerSecond;
            DamageRollQuality = damageRollQuality;
            FireRateRollQuality = fireRateRollQuality;
        }
    }
}
