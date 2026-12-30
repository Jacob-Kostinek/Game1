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

        /// <summary>Rolled base damage per bullet (item level and rarity roll), BEFORE enhancement. This is what is saved.</summary>
        public double BaseDamage { get; }

        /// <summary>Phase 9: permanent enhancement rank (0 = none). Follows this exact weapon everywhere (inventory, equipped, robot, save).</summary>
        public int EnhancementRank { get; private set; }

        /// <summary>Damage per bullet INCLUDING enhancement. The single place the enhancement multiplier is applied: every consumer (stats, previews, robots, comparisons) reads this.</summary>
        public double Damage => BaseDamage * InfinityForge.Industry.EnhancementMath.DamageMultiplier(EnhancementRank);

        /// <summary>Sets the rank (clamped to 0..cap). Only the enhancement service and the save loader call this; the weapon keeps its identity.</summary>
        public void SetEnhancementRank(int rank) { EnhancementRank = InfinityForge.Industry.EnhancementMath.ClampRank(rank); }

        /// <summary>Rolled base shots per second (includes item level and rarity roll).</summary>
        public double ShotsPerSecond { get; }

        /// <summary>Where the damage roll fell inside its rarity range: 0 = worst, 1 = best.</summary>
        public double DamageRollQuality { get; }

        /// <summary>Where the fire rate roll fell inside its rarity range: 0 = worst, 1 = best.</summary>
        public double FireRateRollQuality { get; }

        public WeaponInstance(string id, string definitionId, Rarity rarity, int itemLevel,
            double damage, double shotsPerSecond, double damageRollQuality, double fireRateRollQuality, int enhancementRank = 0)
        {
            Id = id;
            DefinitionId = definitionId;
            Rarity = rarity;
            ItemLevel = itemLevel;
            BaseDamage = damage;
            EnhancementRank = InfinityForge.Industry.EnhancementMath.ClampRank(enhancementRank);
            ShotsPerSecond = shotsPerSecond;
            DamageRollQuality = damageRollQuality;
            FireRateRollQuality = fireRateRollQuality;
        }
    }
}
