using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class ProgressionPagesView
    {
        private void RefreshStatistics()
        {
            statsHost.Clear();
            int category = EquippedCategory;
            var cols = new VisualElement(); cols.AddToClassList("pg-cols");
            var left = new VisualElement(); left.AddToClassList("pg-col");
            var right = new VisualElement(); right.AddToClassList("pg-col");
            cols.Add(left); cols.Add(right);
            statsHost.Add(cols);

            // ---- Offense ----
            VisualElement offense = StatCard("Offense", category);
            AddStatRow(offense, StatId.WeaponDamage, category);
            AddStatRow(offense, StatId.AttackSpeed, category);
            AddStatRow(offense, StatId.CritChance, category);
            AddStatRow(offense, StatId.CritDamage, category);
            AddWeaponLines(offense, category);
            left.Add(offense);

            // ---- Defense ----
            VisualElement defense = StatCard("Defense", category);
            AddStatRow(defense, StatId.MaxHealth, category);
            AddStatRow(defense, StatId.Defense, category);
            double reduction = ProgressionRuntime.DamageReduction;
            AddPlainRow(defense, "Damage reduction", Pct(reduction) + (reduction >= Bal.maxDamageReduction - 1e-6 ? "  (cap)" : ""),
                "Defense / (Defense + " + Bal.defenseConstant.ToString("0.##", Inv) + "), never above " + Pct(Bal.maxDamageReduction, 0) + ".");
            AddPlainRow(defense, "Effective health", N(StatMath.EffectiveHealth(Engine.Get(StatId.MaxHealth), reduction)), "Maximum health / (1 - damage reduction): the raw damage you can absorb.");
            AddStatRow(defense, StatId.HealthRegen, category);
            AddStatRow(defense, StatId.MoveSpeed, category);
            right.Add(defense);

            // ---- Economy ----
            VisualElement economy = StatCard("Economy and discovery", category);
            AddStatRow(economy, StatId.CombatMoney, category);
            AddStatRow(economy, StatId.CharacterXp, category);
            AddStatRow(economy, StatId.SkillXp, category);
            AddStatRow(economy, StatId.SellValue, category);
            AddStatRow(economy, StatId.EquipmentDropChance, category);
            AddStatRow(economy, StatId.RarityWeighting, category);
            double raw = Engine.Get(StatId.RarityWeighting);
            AddPlainRow(economy, "Effective rarity bonus", StatMath.EffectiveRarityBonus(raw, Bal.rarityBonusSoftCap).ToString("0.###", Inv) + " (limit " + Bal.rarityBonusSoftCap.ToString("0.##", Inv) + ")",
                "B / (1 + B / limit). Each rarity step is multiplied by (1 + this) compared with the one below. It never changes how OFTEN equipment drops.");
            economy.Add(UiKit.MakeLabel("Your rarity chances", "text", "text--small", "text--muted"));
            double[] probs = ProgressionRuntime.RarityProbabilities(raw);
            economy.Add(UiKit.MakeLabel(RarityLine(probs), "text", "text--small"));
            AddStatRow(economy, StatId.TrainingDiscount, category);
            left.Add(economy);

            // ---- Automation ----
            VisualElement automation = StatCard("Automation (Shooting Range)", category);
            AddStatRow(automation, StatId.AutomationProduction, category);
            AddStatRow(automation, StatId.RobotFireRate, category);
            AddStatRow(automation, StatId.RobotAccuracy, category);
            AddStatRow(automation, StatId.TargetRewards, category);
            if (shootingRange != null && shootingRange.Facility != null && shootingRange.Facility.IsUnlocked)
                AddPlainRow(automation, "Facility income now", N(RangeIncomeWith(null)) + "/s", "Expected money per second from every armed robot, using the facility's real production calculation (an estimate, not a guarantee).");
            automation.Add(UiKit.MakeLabel("Your damage, attack speed and critical hits never apply to robots. These bonuses are separate.", "text", "text--small", "text--muted"));
            right.Add(automation);
        }

        private VisualElement StatCard(string title, int category)
        {
            VisualElement card = UiKit.MakeCard(title);
            var head = new VisualElement(); head.AddToClassList("pg-table-head");
            head.Add(UiKit.MakeLabel("Stat", "pg-cell", "pg-cell--name"));
            head.Add(UiKit.MakeLabel("Base", "pg-cell"));
            head.Add(UiKit.MakeLabel("Bonus", "pg-cell"));
            head.Add(UiKit.MakeLabel("Final", "pg-cell"));
            card.Add(head);
            return card;
        }

        private void AddStatRow(VisualElement card, StatId stat, int category)
        {
            double final = Engine.Get(stat, category);
            double baseValue = StatEngine.BaseValue(stat, Engine.Bases, Bal);
            string baseText, bonusText, finalText = StatInfo.Format(stat, final);
            switch (StatInfo.DisplayOf(stat))
            {
                case StatInfo.Display.BonusPercent: baseText = "0%"; bonusText = (final - 1d >= 0d ? "+" : "") + Pct(final - 1d); break;
                case StatInfo.Display.Percent: baseText = Pct(baseValue); bonusText = (final - baseValue >= 0d ? "+" : "") + Pct(final - baseValue); break;
                case StatInfo.Display.Multiplier: baseText = "x" + baseValue.ToString("0.###", Inv); bonusText = "+" + (final - baseValue).ToString("0.###", Inv); break;
                case StatInfo.Display.Rate: baseText = baseValue.ToString("0.##", Inv) + "/s"; bonusText = "+" + (final - baseValue).ToString("0.##", Inv) + "/s"; break;
                default: baseText = N(baseValue); bonusText = (final - baseValue >= 0d ? "+" : "") + N(final - baseValue); break;
            }
            if (Engine.IsCapped(stat, category)) finalText += "  (cap)";

            var row = new VisualElement(); row.AddToClassList("pg-row");
            row.Add(UiKit.MakeLabel(StatInfo.Name(stat), "pg-cell", "pg-cell--name"));
            row.Add(UiKit.MakeLabel(baseText, "pg-cell"));
            row.Add(UiKit.MakeLabel(bonusText, "pg-cell"));
            row.Add(UiKit.MakeLabel(finalText, "pg-cell"));
            UiKit.Tip(row, () => SourcesText(stat, category));
            card.Add(row);
        }

        private static void AddPlainRow(VisualElement card, string label, string value, string tip)
        {
            var row = new VisualElement(); row.AddToClassList("pg-row");
            row.Add(UiKit.MakeLabel(label, "pg-cell", "pg-cell--name"));
            var v = UiKit.MakeLabel(value, "pg-cell"); v.style.flexGrow = 3f;
            row.Add(v);
            if (!string.IsNullOrEmpty(tip)) UiKit.Tip(row, () => tip);
            card.Add(row);
        }

        private string SourcesText(StatId stat, int category)
        {
            var lines = new List<BonusLine>();
            Engine.GetSources(stat, category, lines);
            var sb = new StringBuilder();
            sb.Append("<b>").Append(StatInfo.Name(stat)).Append("</b>");
            if (lines.Count == 0) sb.Append("\nNo bonuses yet.");
            foreach (BonusLine l in lines)
            {
                string value;
                switch (l.kind)
                {
                    case BonusKind.Flat:
                        value = (stat == StatId.MaxHealth || stat == StatId.Defense) ? "+" + N(l.value) : stat == StatId.HealthRegen ? "+" + l.value.ToString("0.##", Inv) + "/s" : "+" + Pct(l.value);
                        break;
                    case BonusKind.Points: value = "+" + (l.value * 100d).ToString("0.##", Inv) + " points"; break;
                    case BonusKind.Multiplier: value = "x(1+" + Pct(l.value) + ")"; break;
                    default: value = "+" + Pct(l.value); break;
                }
                sb.Append("\n").Append(l.source).Append(": ").Append(l.name).Append("  ").Append(value);
            }
            sb.Append("\n<color=#A9B6CA>Order: base + flat, times each source's additive total, times multiplier layers, plus points, then caps.</color>");
            return sb.ToString();
        }

        /// <summary>Base / effective weapon numbers, each with what it includes.</summary>
        private void AddWeaponLines(VisualElement card, int category)
        {
            if (!TryEquippedBase(out WeaponStats w))
            {
                AddPlainRow(card, "Equipped weapon", "none", null);
                return;
            }
            double dmgMult = Engine.Get(StatId.WeaponDamage, category);
            double rateMult = Engine.Get(StatId.AttackSpeed, category);
            double effDamage = w.Damage * dmgMult;
            double effRate = Math.Min(w.ShotsPerSecond * rateMult, Bal.maxShotsPerSecond);
            double crit = Engine.Get(StatId.CritChance, category), critMult = Engine.Get(StatId.CritDamage, category);
            double nonCritDps = effDamage * effRate;
            double expected = nonCritDps * StatMath.ExpectedCritFactor(crit, critMult);

            card.Add(UiKit.MakeLabel("Equipped weapon (" + (equipment.Definition != null ? equipment.Definition.displayName : "?") + ")", "text", "text--small", "text--muted"));
            AddPlainRow(card, "Base damage", N(w.Damage), "The weapon's own rolled damage per shot. Bonuses never change the weapon.");
            AddPlainRow(card, "Effective damage", N(effDamage), "Base damage x your damage multiplier for this weapon type. Not a critical hit.");
            AddPlainRow(card, "Base fire rate", w.ShotsPerSecond.ToString("0.##", Inv) + "/s", "The weapon's own rolled shots per second.");
            AddPlainRow(card, "Effective fire rate", effRate.ToString("0.##", Inv) + "/s", "Base fire rate x your attack speed multiplier (limited by the attack speed soft cap and the absolute ceiling).");
            AddPlainRow(card, "Base DPS", N(w.Damage * w.ShotsPerSecond), "Base damage x base fire rate.");
            AddPlainRow(card, "Effective DPS (no crits)", N(nonCritDps), "Effective damage x effective fire rate, assuming every hit lands and none is critical.");
            AddPlainRow(card, "Expected DPS with crits", N(expected), "Effective DPS x (1 + crit chance x (crit multiplier - 1)). An average over many hits, not a guarantee.");
        }
    }
}
