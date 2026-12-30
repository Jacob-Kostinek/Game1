using System;
using InfinityForge.Weapons;

namespace InfinityForge.Saving
{
    /// <summary>Converts between live WeaponInstance objects and their saved form, and validates saved data.</summary>
    public static class WeaponSaveMapper
    {
        public static SavedWeapon ToSaved(WeaponInstance weapon) => new SavedWeapon
        {
            id = weapon.Id,
            definitionId = weapon.DefinitionId,
            rarity = (int)weapon.Rarity,
            itemLevel = weapon.ItemLevel,
            damage = weapon.BaseDamage,
            shotsPerSecond = weapon.ShotsPerSecond,
            damageRollQuality = weapon.DamageRollQuality,
            fireRateRollQuality = weapon.FireRateRollQuality,
            enhancementRank = weapon.EnhancementRank
        };

        /// <summary>
        /// Rebuilds a weapon. Returns false (with a reason) when the entry cannot be trusted: missing id,
        /// unknown weapon type or rarity, or impossible numbers.
        /// </summary>
        public static bool TryFromSaved(SavedWeapon saved, Func<string, bool> definitionExists,
            out WeaponInstance weapon, out string problem)
        {
            weapon = null;

            if (saved == null) { problem = "empty entry"; return false; }
            if (string.IsNullOrWhiteSpace(saved.id)) { problem = "missing id"; return false; }
            if (string.IsNullOrWhiteSpace(saved.definitionId)) { problem = "missing weapon type"; return false; }
            if (!definitionExists(saved.definitionId)) { problem = $"unknown weapon type '{saved.definitionId}'"; return false; }
            if (!Enum.IsDefined(typeof(Rarity), saved.rarity)) { problem = $"unknown rarity {saved.rarity}"; return false; }
            if (saved.itemLevel < 1) { problem = $"invalid item level {saved.itemLevel}"; return false; }
            if (!IsUsable(saved.damage) || saved.damage < 0d) { problem = "invalid damage"; return false; }
            if (!IsUsable(saved.shotsPerSecond) || saved.shotsPerSecond <= 0d) { problem = "invalid fire rate"; return false; }
            if (!IsUsable(saved.damageRollQuality) || !IsUsable(saved.fireRateRollQuality)) { problem = "invalid roll quality"; return false; }

            weapon = new WeaponInstance(
                saved.id, saved.definitionId, (Rarity)saved.rarity, saved.itemLevel,
                saved.damage, saved.shotsPerSecond,
                Math.Max(0d, Math.Min(1d, saved.damageRollQuality)),
                Math.Max(0d, Math.Min(1d, saved.fireRateRollQuality)),
                saved.enhancementRank);
            problem = null;
            return true;
        }

        private static bool IsUsable(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
