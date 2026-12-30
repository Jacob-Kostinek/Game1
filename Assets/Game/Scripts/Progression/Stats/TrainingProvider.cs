using System;
using System.Collections.Generic;

namespace InfinityForge.Progression
{
    /// <summary>Permanent training (Damage Training, Rapid Fire) as an additive "Training" pool. Costs and levels are unchanged by Phase 7.</summary>
    public sealed class TrainingProvider : IBonusProvider
    {
        private readonly Func<CharacterUpgrades> source;
        public TrainingProvider(Func<CharacterUpgrades> source) { this.source = source; }

        public void Collect(List<StatBonus> into)
        {
            CharacterUpgrades t = source();
            if (t == null) return;
            double d = t.GetBonus(CharacterStat.Damage), f = t.GetBonus(CharacterStat.FireRate);
            if (d != 0d) into.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, d, BonusSource.Training, "Damage Training"));
            if (f != 0d) into.Add(new StatBonus(StatId.AttackSpeed, BonusKind.Additive, f, BonusSource.Training, "Rapid Fire Training"));
        }
    }
}
