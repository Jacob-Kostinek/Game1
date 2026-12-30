using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class ProgressionPagesView
    {
        private sealed class SkillRowView
        {
            public SkillDefinition def;
            public VisualElement root;
            public Label level, bonus;
            public StatBarView bar;
        }

        private VisualElement skillsContent, skillListHost, skillDetailHost, skillChipHost;
        private bool skillsSetup;
        private readonly List<SkillRowView> skillRows = new List<SkillRowView>();
        private string skillFilter = "all";
        private string skillSort = "default";
        private string selectedSkill = "combat";
        private Label skillCountLabel;
        private Button sortButton;

        private void SetupSkills(VisualElement content)
        {
            if (skillsSetup && skillsContent == content) { RebuildSkillList(); return; }
            skillsContent = content; skillsSetup = true;
            content.Clear();
            content.style.flexGrow = 1f;

            var root = new VisualElement(); root.AddToClassList("pg-root");
            root.Add(UiKit.MakeSectionHeader("Skills", "Skills level up by doing: fighting, defending, moving, trading and running the Shooting Range. Bonuses are permanent and apply automatically."));
            skillCountLabel = UiKit.MakeLabel("", "text", "text--small", "text--muted");
            root.Add(skillCountLabel);

            var bar = new VisualElement(); bar.style.flexDirection = FlexDirection.Row; bar.style.justifyContent = Justify.SpaceBetween; bar.style.marginTop = 6f;
            skillChipHost = new VisualElement(); skillChipHost.AddToClassList("pg-chips");
            string[] filters = { "all", "active", "Combat", "Weapons", "Survival", "Economy", "Automation", "locked" };
            string[] names = { "All", "Active", "Combat", "Weapons", "Survival", "Economy", "Automation", "Locked" };
            for (int i = 0; i < filters.Length; i++)
            {
                string f = filters[i];
                Button chip = UiKit.MakeChip(names[i], () => { skillFilter = f; RebuildSkillList(); });
                chip.name = "chip-" + f;
                skillChipHost.Add(chip);
            }
            bar.Add(skillChipHost);
            sortButton = UiKit.MakeButton("Sort: default", () =>
            {
                skillSort = skillSort == "default" ? "level" : skillSort == "level" ? "name" : skillSort == "name" ? "xp" : "default";
                RebuildSkillList();
            });
            bar.Add(sortButton);
            root.Add(bar);

            var split = new VisualElement(); split.AddToClassList("skill-split");
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("skill-list");
            skillListHost = scroll.contentContainer;
            split.Add(scroll);
            var detailScroll = new ScrollView(ScrollViewMode.Vertical); detailScroll.AddToClassList("skill-detail");
            skillDetailHost = detailScroll.contentContainer;
            split.Add(detailScroll);
            root.Add(split);
            content.Add(root);

            RebuildSkillList();
        }

        private bool PassesFilter(SkillDefinition d)
        {
            switch (skillFilter)
            {
                case "all": return true;
                case "active": return d.Active;
                case "locked": return !d.Active;
                default: return d.Category.ToString() == skillFilter;
            }
        }

        private void RebuildSkillList()
        {
            if (!skillsSetup) return;
            skillListHost.Clear(); skillRows.Clear();

            foreach (VisualElement chip in skillChipHost.Children())
                chip.EnableInClassList("chip--active", chip.name == "chip-" + skillFilter);
            sortButton.text = "Sort: " + (skillSort == "default" ? "default" : skillSort == "level" ? "level" : skillSort == "name" ? "name" : "progress");

            var items = new List<SkillDefinition>();
            int active = 0;
            foreach (SkillDefinition d in SkillCatalog.All) { if (d.Active) active++; if (PassesFilter(d)) items.Add(d); }
            var skills = ProgressionRuntime.Skills;
            if (skillSort == "level") items.Sort((a, b) => skills.Level(b).CompareTo(skills.Level(a)));
            else if (skillSort == "name") items.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
            else if (skillSort == "xp") items.Sort((a, b) => Fraction(b).CompareTo(Fraction(a)));

            skillCountLabel.text = active + " active skills, " + (SkillCatalog.All.Count - active) + " locked for later systems. Showing " + items.Count + ".";

            foreach (SkillDefinition d in items)
            {
                SkillRowView view = BuildSkillRow(d);
                skillRows.Add(view);
                skillListHost.Add(view.root);
            }
            UpdateSkillRows();
            RebuildSkillDetail();
        }

        private double Fraction(SkillDefinition d)
        {
            var s = ProgressionRuntime.Skills;
            if (!d.Active) return -1d;
            if (s.IsMax(d)) return 2d;
            double need = s.XpForNextLevel(d);
            return need > 0d ? s.XpIntoLevel(d) / need : 0d;
        }

        private SkillRowView BuildSkillRow(SkillDefinition d)
        {
            var v = new SkillRowView { def = d };
            var root = new VisualElement(); root.AddToClassList("skill-row");
            if (!d.Active) root.AddToClassList("skill-row--locked");
            var icon = UiIcons.Create(UiIcons.Has(d.Icon) ? d.Icon : "skills", 26f, new Color(0.66f, 0.71f, 0.79f), new Color(0.376f, 0.647f, 0.98f));
            icon.AddToClassList("skill-row__icon");
            root.Add(icon);

            var main = new VisualElement(); main.AddToClassList("skill-row__main");
            var top = new VisualElement(); top.AddToClassList("skill-row__top");
            top.Add(UiKit.MakeLabel(d.Name, "skill-row__name"));
            v.level = UiKit.MakeLabel("", "skill-row__level");
            top.Add(v.level);
            main.Add(top);

            var bar = new VisualElement(); bar.AddToClassList("bar");
            var fill = new VisualElement(); fill.AddToClassList("bar__fill"); fill.AddToClassList("bar__fill--xp");
            bar.Add(fill);
            bar.Add(UiKit.MakeLabel("", "bar__text"));
            main.Add(bar);
            v.bar = new StatBarView(bar, top, 1);   // the XP text sits in the name / level row, right-aligned, instead of inside the bar

            v.bonus = UiKit.MakeLabel("", "skill-row__bonus");
            main.Add(v.bonus);
            root.Add(main);
            root.RegisterCallback<ClickEvent>(e => { selectedSkill = d.Id; UpdateSkillRows(); RebuildSkillDetail(); });
            v.root = root;
            return v;
        }

        private void UpdateSkillRows()
        {
            var skills = ProgressionRuntime.Skills;
            foreach (SkillRowView v in skillRows)
            {
                SkillDefinition d = v.def;
                v.root.EnableInClassList("skill-row--selected", d.Id == selectedSkill);
                if (!d.Active)
                {
                    v.level.text = "Locked";
                    v.bar.Set(0f, d.UnlockHint ?? "");
                    v.bonus.text = d.UnlockHint ?? "Arrives with a later system.";
                    continue;
                }
                int level = skills.Level(d);
                v.level.text = "Lv " + level + " / " + skills.Cap;
                if (skills.IsMax(d)) v.bar.Set(1f, "Maximum level");
                else
                {
                    double into = skills.XpIntoLevel(d), need = skills.XpForNextLevel(d);
                    v.bar.Set(need > 0d ? (float)(into / need) : 0f, N(into) + " / " + N(need) + " XP");
                }
                v.bonus.text = CurrentBonusText(d, level);
            }
        }

        private static string CurrentBonusText(SkillDefinition d, int level)
        {
            if (d.ContextBonusText != null) return "+" + (InfinityForge.World.ArenaRules.BossHuntingDamageBonus(level) * 100d).ToString("0.#") + "% damage against bosses and minibosses (never against normal enemies).";
            if (level <= 1 && SkillCatalog.MilestoneWeightAt(level) <= 0d) return "No bonus yet. " + NextLevelText(d, level);
            var parts = new List<string>();
            if (d.HasLevelBonus && level > 1) parts.Add(TalentCatalog.DescribeBonus(new BonusSpec(d.LevelBonus.stat, d.LevelBonus.kind, d.LevelBonus.value * (level - 1), d.LevelBonus.category)));
            double w = SkillCatalog.MilestoneWeightAt(level);
            if (d.HasMilestoneBonus && w > 0d) parts.Add(TalentCatalog.DescribeBonus(new BonusSpec(d.MilestoneBonus.stat, d.MilestoneBonus.kind, d.MilestoneBonus.value * w, d.MilestoneBonus.category)) + " (milestones)");
            return string.Join("; ", parts);
        }

        private static string MilestoneText(SkillDefinition d, double add)
        {
            if (d.ContextBonusText != null) return "+" + (add * 100d).ToString("0.#") + "% damage against bosses and minibosses";
            return TalentCatalog.DescribeBonus(new BonusSpec(d.MilestoneBonus.stat, d.MilestoneBonus.kind, add, d.MilestoneBonus.category));
        }

        private static string NextLevelText(SkillDefinition d, int level)
        {
            if (d.ContextBonusText != null) return d.ContextBonusText;
            if (!d.HasLevelBonus) return "";
            return "Each level: " + TalentCatalog.DescribeBonus(d.LevelBonus) + ".";
        }

        private void RebuildSkillDetail()
        {
            if (!skillsSetup) return;
            skillDetailHost.Clear();
            if (!SkillCatalog.TryGet(selectedSkill, out SkillDefinition d)) return;
            var skills = ProgressionRuntime.Skills;

            VisualElement card = UiKit.MakeCard(d.Name);
            card.Add(UiKit.MakeLabel(d.Description, "text", "text--small"));
            card.Add(UiKit.MakeLabel("Category: " + d.Category, "text", "text--small", "text--muted"));
            if (!d.Active)
            {
                card.Add(UiKit.MakeLockedState("Locked", d.UnlockHint ?? "This skill arrives with a later system. It gains no XP until then."));
                skillDetailHost.Add(card);
                return;
            }

            int level = skills.Level(d);
            card.Add(UiKit.MakeLabel("Level " + level + " of " + skills.Cap, "text"));
            card.Add(UiKit.MakeLabel("How it levels: " + d.XpSource, "text", "text--small", "text--muted"));
            double total = skills.Xp(d);
            card.Add(UiKit.MakeLabel("Total XP: " + N(total), "text", "text--small"));
            SkillState.Progress p = skills.Get(d.Id);
            if (p.lifetimeUnits > 0d) card.Add(UiKit.MakeLabel("Lifetime activity: " + N(p.lifetimeUnits), "text", "text--small"));
            card.Add(UiKit.MakeLabel("Current: " + CurrentBonusText(d, level), "text", "text--small"));
            if (level < skills.Cap && d.HasLevelBonus) card.Add(UiKit.MakeLabel("Next level: " + TalentCatalog.DescribeBonus(d.LevelBonus), "text", "text--small"));
            int next = SkillCatalog.NextMilestone(level);
            if (next > 0)
            {
                int idx = Array.IndexOf(SkillCatalog.MilestoneLevels, next);
                double add = (d.HasMilestoneBonus ? d.MilestoneBonus.value : InfinityForge.World.WorldTuning.BossHuntingMilestoneUnit) * SkillCatalog.MilestoneWeights[idx];
                card.Add(UiKit.MakeLabel("Next milestone (level " + next + "): " + MilestoneText(d, add), "text", "text--small"));
            }
            skillDetailHost.Add(card);

            VisualElement ms = UiKit.MakeCard("Milestones");
            for (int i = 0; i < SkillCatalog.MilestoneLevels.Length; i++)
            {
                int ml = SkillCatalog.MilestoneLevels[i];
                double add = (d.HasMilestoneBonus ? d.MilestoneBonus.value : InfinityForge.World.WorldTuning.BossHuntingMilestoneUnit) * SkillCatalog.MilestoneWeights[i];
                string text = (level >= ml ? "\u2713 " : "   ") + "Level " + ml + ": " + MilestoneText(d, add);
                Label l = UiKit.MakeLabel(text, "milestone");
                if (level >= ml) l.AddToClassList("milestone--done");
                ms.Add(l);
            }
            skillDetailHost.Add(ms);
        }

        private void RefreshSkills()
        {
            if (!skillsSetup) return;
            UpdateSkillRows();
            RebuildSkillDetail();
        }
    }
}
