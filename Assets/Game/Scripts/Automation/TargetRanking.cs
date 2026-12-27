using System;
using System.Collections.Generic;

namespace InfinityForge.Automation
{
    public readonly struct TargetEvaluation
    {
        public readonly TargetDefinition Target;
        public readonly ProductionResult Result;

        public TargetEvaluation(TargetDefinition target, ProductionResult result)
        {
            Target = target;
            Result = result;
        }
    }

    /// <summary>
    /// Ranks target types for one weapon and robot, best money per second first. This is what lets the game
    /// (and the management page later) show which target a weapon is best at, because a higher tier target
    /// is not automatically the best choice for every weapon.
    /// </summary>
    public static class TargetRanking
    {
        public static List<TargetEvaluation> Rank(IReadOnlyList<TargetDefinition> targets, double damagePerShot,
            double shotsPerSecond, double accuracy, ProductionModifiers modifiers = default)
        {
            var list = new List<TargetEvaluation>();
            if (targets == null) return list;

            foreach (TargetDefinition target in targets)
            {
                if (target == null) continue;
                list.Add(new TargetEvaluation(target, ProductionCalculator.Calculate(damagePerShot, shotsPerSecond, accuracy, target, modifiers)));
            }

            // Best first. Ties go to the cheaper target. List.Sort is not stable, so the original order is the last tie-break.
            var order = new Dictionary<TargetDefinition, int>();
            for (int i = 0; i < list.Count; i++) order[list[i].Target] = i;

            list.Sort((a, b) =>
            {
                int byMoney = b.Result.MoneyPerSecond.CompareTo(a.Result.MoneyPerSecond);
                if (byMoney != 0) return byMoney;
                int byCost = a.Target.unlockCost.CompareTo(b.Target.unlockCost);
                return byCost != 0 ? byCost : order[a.Target].CompareTo(order[b.Target]);
            });
            return list;
        }
    }
}
