using System;
using System.Collections.Generic;

namespace InfinityForge.Progression
{
    /// <summary>
    /// Saved skill progress. XP is the truth; levels and milestones are derived. Unknown ids from a newer build are kept and written back (never lost).
    /// Pure C#: bonuses come from <see cref="Collect"/>, XP sources live in <see cref="SkillXpSources"/>.
    /// </summary>
    public sealed class SkillState : IBonusProvider
    {
        public sealed class Progress { public double xp; public int announcedMilestone; public double lifetimeUnits; }

        private readonly Dictionary<string, Progress> progress = new Dictionary<string, Progress>(32);
        private readonly Dictionary<string, Progress> unknown = new Dictionary<string, Progress>();
        private readonly Func<ProgressionBalance> balance;

        public event Action<SkillDefinition, int> LevelUp;
        public event Action<SkillDefinition, int> MilestoneReached;
        public event Action Changed;       // bonuses may have changed (level or milestone)
        public event Action XpChanged;     // any XP gain (UI bars)

        public SkillState(Func<ProgressionBalance> balance) { this.balance = balance; }

        public int Cap => balance().skillLevelCap;

        public Progress Get(string id)
        {
            if (!progress.TryGetValue(id, out Progress p)) { p = new Progress(); progress[id] = p; }
            return p;
        }

        public double Xp(SkillDefinition d) => progress.TryGetValue(d.Id, out Progress p) ? p.xp : 0d;
        public int Level(SkillDefinition d) => d.Active ? d.LevelForXp(Xp(d), Cap) : 1;
        public double XpIntoLevel(SkillDefinition d) => Math.Max(0d, Xp(d) - d.CumulativeXp(Level(d), Cap));
        public double XpForNextLevel(SkillDefinition d) => d.XpToNext(Level(d), Cap);
        public bool IsMax(SkillDefinition d) => Level(d) >= Cap;

        /// <summary>Adds XP. Inactive (future) skills ignore XP. Processes every level and milestone crossed, in order, deterministically.</summary>
        public bool AddXp(string id, double amount, double lifetimeUnits = 0d)
        {
            if (!(amount > 0d) || double.IsNaN(amount) || double.IsInfinity(amount)) return false;
            if (!SkillCatalog.TryGet(id, out SkillDefinition d) || !d.Active) return false;

            Progress p = Get(id);
            int before = d.LevelForXp(p.xp, Cap);
            double maxXp = d.CumulativeXp(Cap, Cap);
            p.xp = Math.Min(maxXp > 0d ? maxXp * 1000d : double.MaxValue / 4d, p.xp + amount);   // XP past the cap is kept (cap can be raised later)
            p.lifetimeUnits += lifetimeUnits;
            int after = d.LevelForXp(p.xp, Cap);

            for (int L = before + 1; L <= after; L++)
            {
                LevelUp?.Invoke(d, L);
                for (int m = 0; m < SkillCatalog.MilestoneLevels.Length; m++)
                {
                    int ml = SkillCatalog.MilestoneLevels[m];
                    if (ml == L && ml > p.announcedMilestone) { p.announcedMilestone = ml; MilestoneReached?.Invoke(d, ml); }
                }
            }
            if (after != before) Changed?.Invoke();
            XpChanged?.Invoke();
            return true;
        }

        public void SetLevel(string id, int level)        // dev tool
        {
            if (!SkillCatalog.TryGet(id, out SkillDefinition d) || !d.Active) return;
            level = Math.Max(1, Math.Min(Cap, level));
            Progress p = Get(id);
            p.xp = d.CumulativeXp(level, Cap);
            p.announcedMilestone = 0;
            for (int m = 0; m < SkillCatalog.MilestoneLevels.Length; m++) if (SkillCatalog.MilestoneLevels[m] <= level) p.announcedMilestone = SkillCatalog.MilestoneLevels[m];
            Changed?.Invoke(); XpChanged?.Invoke();
        }

        public void ResetAll()
        {
            progress.Clear(); unknown.Clear();
            Changed?.Invoke(); XpChanged?.Invoke();
        }

        // ---- save ----
        public sealed class SavedSkill { public string id; public double xp; public int milestone; public double lifetime; }

        public List<SavedSkill> Export()
        {
            var list = new List<SavedSkill>(progress.Count + unknown.Count);
            foreach (var kv in progress) if (kv.Value.xp > 0d) list.Add(new SavedSkill { id = kv.Key, xp = kv.Value.xp, milestone = kv.Value.announcedMilestone, lifetime = kv.Value.lifetimeUnits });
            foreach (var kv in unknown) list.Add(new SavedSkill { id = kv.Key, xp = kv.Value.xp, milestone = kv.Value.announcedMilestone, lifetime = kv.Value.lifetimeUnits });
            return list;
        }

        public void Import(IList<SavedSkill> saved)
        {
            progress.Clear(); unknown.Clear();
            if (saved != null)
                foreach (SavedSkill s in saved)
                {
                    if (s == null || string.IsNullOrEmpty(s.id)) continue;
                    double xp = double.IsNaN(s.xp) || s.xp < 0d ? 0d : s.xp;
                    var p = new Progress { xp = xp, announcedMilestone = Math.Max(0, s.milestone), lifetimeUnits = Math.Max(0d, s.lifetime) };
                    if (SkillCatalog.TryGet(s.id, out SkillDefinition d) && d.Active) progress[s.id] = p; else unknown[s.id] = p;
                }
            Changed?.Invoke(); XpChanged?.Invoke();
        }

        // ---- bonuses ----
        public void Collect(List<StatBonus> into)
        {
            IReadOnlyList<SkillDefinition> all = SkillCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                SkillDefinition d = all[i];
                if (!d.Active) continue;
                int level = Level(d);
                if (level <= 1) continue;
                if (d.HasLevelBonus)
                {
                    double v = d.LevelBonus.value * (level - 1);
                    into.Add(new StatBonus(d.LevelBonus.stat, d.LevelBonus.kind, v, BonusSource.Skill, d.Name + " level " + level, null, d.LevelBonus.category));
                }
                double w = SkillCatalog.MilestoneWeightAt(level);
                if (d.HasMilestoneBonus && w > 0d)
                    into.Add(new StatBonus(d.MilestoneBonus.stat, d.MilestoneBonus.kind, d.MilestoneBonus.value * w, BonusSource.SkillMilestone, d.Name + " milestones", null, d.MilestoneBonus.category));
            }
        }
    }
}
