using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using UnityEngine;

namespace InfinityForge.World
{
    // ------------------------------------------------------------------------------------------------ saved shapes (Json.NET friendly)

    [Serializable]
    public sealed class SavedArenaStats
    {
        public long[] kills = new long[6];          // by classification (Normal .. DimensionBoss)
        public long[] killsBySpecies = new long[6];
        public double money, xp, damageDealt, damageTaken, highestHit, activeSeconds;
        public long drops, deaths;
        public double recKillsPerMinute, recMoneyPerMinute, recXpPerMinute, recDropsPerHour, recAverageKillSeconds, recSampleSeconds;
    }

    [Serializable]
    public sealed class SavedArena
    {
        public string id;
        public bool unlocked;
        [UnityEngine.SerializeField] public Dictionary<string, int> upgrades = new Dictionary<string, int>();
        public int selectedPopulation = -1;
        public double masteryXp;
        public SavedArenaStats stats = new SavedArenaStats();
    }

    [Serializable]
    public sealed class SavedBoss
    {
        public string id;
        public int completions;
        public bool firstClearGranted;
        public double bestSeconds;
    }

    [Serializable]
    public sealed class SavedWorld
    {
        public string currentArena;
        public List<SavedArena> arenas = new List<SavedArena>();
        public List<SavedBoss> bosses = new List<SavedBoss>();
    }

    public struct RequirementStatus { public string text; public bool met; public bool available; }

    public sealed class ArenaProgress
    {
        public bool unlocked;
        public readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();
        public int selectedPopulation = -1;
        public double masteryXp;
        public SavedArenaStats stats = new SavedArenaStats();
        public int Rank(string id) { return upgrades.TryGetValue(id, out int r) ? r : 0; }
    }

    public sealed class BossProgress { public int completions; public bool firstClearGranted; public double bestSeconds; }

    /// <summary>
    /// The authoritative Phase 8 state: unlocked arenas, purchased upgrades, selected populations, mastery, statistics and boss progress. Purchases and unlocks go
    /// through here only (single point, so nothing can be paid twice). The ArenaDirector reads from it and reports kills, rewards and boss results to it.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class WorldRuntime
    {
        // Lazily created on purpose: with the automatic statics cleanup (Enter Play Mode without a domain reload) a field initializer cannot be trusted to have run.
        private static Dictionary<string, ArenaProgress> arenasStore;
        private static Dictionary<string, BossProgress> bossesStore;
        private static Dictionary<string, SavedArena> unknownArenasStore;
        private static Dictionary<string, SavedBoss> unknownBossesStore;
        private static string currentArenaStore;
        private static Dictionary<string, ArenaProgress> arenas { get { return arenasStore ?? (arenasStore = new Dictionary<string, ArenaProgress>()); } }
        private static Dictionary<string, BossProgress> bosses { get { return bossesStore ?? (bossesStore = new Dictionary<string, BossProgress>()); } }
        private static Dictionary<string, SavedArena> unknownArenas { get { return unknownArenasStore ?? (unknownArenasStore = new Dictionary<string, SavedArena>()); } }
        private static Dictionary<string, SavedBoss> unknownBosses { get { return unknownBossesStore ?? (unknownBossesStore = new Dictionary<string, SavedBoss>()); } }
        private static string currentArenaId { get { return string.IsNullOrEmpty(currentArenaStore) ? WorldCatalog.FirstArenaId : currentArenaStore; } set { currentArenaStore = value; } }

        public static event Action Changed;
        public static event Action<ArenaData> ArenaUnlocked;
        public static event Action<ArenaData, int> MasteryLevelUp;
        public static event Action<BossData, bool> BossDefeated;       // (boss, firstClear)
        public static event Action<ArenaData> ArenaChanged;

        public static void RaiseChanged() { Changed?.Invoke(); }

        public static string CurrentArenaId { get { return currentArenaId; } }
        public static ArenaData CurrentArena { get { WorldCatalog.TryArena(currentArenaId, out ArenaData a); return a ?? WorldCatalog.First; } }

        public static void SetCurrent(string id)
        {
            if (!WorldCatalog.TryArena(id, out ArenaData a)) return;
            currentArenaId = id;
            ArenaChanged?.Invoke(a);
            Changed?.Invoke();
        }

        public static ArenaProgress Progress(string arenaId)
        {
            if (!arenas.TryGetValue(arenaId, out ArenaProgress p))
            {
                p = new ArenaProgress { unlocked = arenaId == WorldCatalog.FirstArenaId };
                arenas[arenaId] = p;
            }
            return p;
        }

        public static BossProgress BossState(string bossId)
        {
            if (!bosses.TryGetValue(bossId, out BossProgress b)) { b = new BossProgress(); bosses[bossId] = b; }
            return b;
        }

        public static bool IsUnlocked(string arenaId) { return arenaId == WorldCatalog.FirstArenaId || Progress(arenaId).unlocked; }
        public static bool IsDimensionPlayable(string id) { return WorldCatalog.TryDimension(id, out DimensionData d) && d.playable; }
        public static bool IsBossDefeated(string bossId) { return bosses.TryGetValue(bossId, out BossProgress b) && b.completions > 0; }
        public static long TotalKills(string arenaId) { long t = 0; long[] k = Progress(arenaId).stats.kills; for (int i = 0; i < k.Length; i++) t += k[i]; return t; }
        public static int MasteryLevel(string arenaId) { return ArenaRules.MasteryLevel(Progress(arenaId).masteryXp); }
        public static int UnlockedArenaCount(string dimensionId) { int n = 0; foreach (ArenaData a in WorldCatalog.ArenasOf(dimensionId)) if (IsUnlocked(a.id)) n++; return n; }
        public static int DefeatedBossCount(string dimensionId) { int n = 0; foreach (ArenaData a in WorldCatalog.ArenasOf(dimensionId)) if (a.bossId != null && IsBossDefeated(a.bossId)) n++; return n; }
        public static bool IsDimensionCompleted(string id) { return WorldCatalog.TryDimension(id, out DimensionData d) && d.bossId != null && IsBossDefeated(d.bossId); }

        // ------------------------------------------------------------------------------------------------ requirements and unlocking

        public static RequirementStatus Evaluate(Requirement r)
        {
            var s = new RequirementStatus { available = true };
            switch (r.kind)
            {
                case ReqKind.CharacterLevel:
                    s.met = ProgressionRuntime.CharacterLevelValue >= (int)r.amount;
                    s.text = "Character level " + (int)r.amount + "  (you: " + ProgressionRuntime.CharacterLevelValue + ")";
                    break;
                case ReqKind.ArenaKills:
                {
                    long k = TotalKills(r.target); WorldCatalog.TryArena(r.target, out ArenaData a);
                    s.met = k >= (long)r.amount;
                    s.text = "Defeat " + (long)r.amount + " enemies in " + (a != null ? a.name : r.target) + "  (" + Math.Min(k, (long)r.amount) + " / " + (long)r.amount + ")";
                    break;
                }
                case ReqKind.BossDefeated:
                {
                    BossCatalog.TryGet(r.target, out BossData b);
                    s.met = IsBossDefeated(r.target);
                    s.text = "Defeat " + (b != null ? b.name : r.target);
                    break;
                }
                case ReqKind.SkillLevel:
                {
                    SkillCatalog.TryGet(r.target, out SkillDefinition d);
                    int lv = d != null && d.Active ? ProgressionRuntime.Skills.Level(d) : 1;
                    s.met = lv >= (int)r.amount;
                    s.text = (d != null ? d.Name : r.target) + " skill level " + (int)r.amount + "  (you: " + lv + ")";
                    break;
                }
                case ReqKind.ArenaMastery:
                {
                    WorldCatalog.TryArena(r.target, out ArenaData a);
                    int lv = MasteryLevel(r.target);
                    s.met = lv >= (int)r.amount;
                    s.text = (a != null ? a.name : r.target) + " mastery level " + (int)r.amount + "  (you: " + lv + ")";
                    break;
                }
                default:
                    s.available = false; s.met = false; s.text = r.kind + " requirement (not available yet)";
                    break;
            }
            return s;
        }

        public static List<RequirementStatus> Evaluate(ArenaData a)
        {
            var list = new List<RequirementStatus>();
            for (int i = 0; i < a.requirements.Count; i++) list.Add(Evaluate(a.requirements[i]));
            return list;
        }

        public static bool RequirementsMet(ArenaData a)
        {
            for (int i = 0; i < a.requirements.Count; i++) { RequirementStatus s = Evaluate(a.requirements[i]); if (!s.met) return false; }
            return true;
        }

        /// <summary>Permanent, one-time purchase. Never charges twice, never charges when a requirement is missing.</summary>
        public static bool TryUnlock(string arenaId, out string reason)
        {
            reason = null;
            if (!WorldCatalog.TryArena(arenaId, out ArenaData a)) { reason = "Unknown arena."; return false; }
            if (!IsDimensionPlayable(a.dimensionId)) { reason = "This dimension is not available yet."; return false; }
            if (IsUnlocked(arenaId)) { reason = "Already unlocked."; return false; }
            if (!RequirementsMet(a)) { reason = "Some requirements are not met yet."; return false; }
            var wallet = ProgressionRuntime.Money;
            if (wallet == null) { reason = "Your wallet is not ready."; return false; }
            if (!wallet.TrySpend(a.unlockCost)) { reason = "Not enough money."; return false; }
            Progress(arenaId).unlocked = true;
            ArenaUnlocked?.Invoke(a);
            Changed?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------------------------------------ upgrades and population

        public static int UpgradeRank(string arenaId, string upgradeId) { return Progress(arenaId).Rank(upgradeId); }

        public static bool TryBuyUpgrade(string arenaId, string upgradeId, out string reason)
        {
            reason = null;
            if (!WorldCatalog.TryArena(arenaId, out ArenaData a) || !ArenaRules.TryUpgrade(upgradeId, out UpgradeDef def)) { reason = "Unknown upgrade."; return false; }
            if (!IsUnlocked(arenaId)) { reason = "Unlock this arena first."; return false; }
            ArenaProgress p = Progress(arenaId);
            int rank = p.Rank(upgradeId);
            if (rank >= ArenaRules.MaxRanks(def, a)) { reason = "Already at the maximum."; return false; }
            double cost = ArenaRules.Cost(def, a, rank);
            var wallet = ProgressionRuntime.Money;
            if (wallet == null || !wallet.TrySpend(cost)) { reason = "Not enough money."; return false; }
            p.upgrades[upgradeId] = rank + 1;
            Changed?.Invoke();
            return true;
        }

        public static int Capacity(ArenaData a) { return ArenaRules.Capacity(a, UpgradeRank(a.id, UpgradeIds.Population)); }

        /// <summary>DEV TOOLS ONLY (benchmarks): forces the selected population. 0 = off. Never saved.</summary>
        public static int DevPopulationOverride;

        public static int SelectedPopulation(ArenaData a)
        {
            if (DevPopulationOverride > 0) return DevPopulationOverride;
            int cap = Capacity(a);
            int sel = Progress(a.id).selectedPopulation;
            if (sel < 0) sel = a.startPopulation;
            return Mathf.Clamp(sel, 1, Math.Max(1, cap));
        }

        /// <summary>Free. Clamped to 1..capacity. Saved per arena.</summary>
        public static int SetSelectedPopulation(ArenaData a, int value)
        {
            int v = Mathf.Clamp(value, 1, Math.Max(1, Capacity(a)));
            Progress(a.id).selectedPopulation = v;
            Changed?.Invoke();
            return v;
        }

        public static float RespawnSeconds(ArenaData a) { return ArenaRules.RespawnSeconds(a, UpgradeRank(a.id, UpgradeIds.Respawn)); }

        // ------------------------------------------------------------------------------------------------ rewards and bonuses (arena part only; Phase 7 multipliers are applied by ProgressionRuntime afterwards)

        public static void ArenaMultipliers(ArenaData a, out double money, out double xp, out double loot)
        {
            ArenaProgress p = Progress(a.id);
            ArenaRules.MasteryBonuses(ArenaRules.MasteryLevel(p.masteryXp), out double mm, out double mx, out double ml);
            money = (1d + ArenaRules.RewardBonus(p.Rank(UpgradeIds.Reward))) * (1d + mm);
            xp = (1d + ArenaRules.XpBonus(p.Rank(UpgradeIds.Experience))) * (1d + mx);
            loot = (1d + ArenaRules.LootBonus(p.Rank(UpgradeIds.Loot))) * (1d + ml);
        }

        public static void AddMasteryXp(ArenaData a, double amount)
        {
            if (!(amount > 0d)) return;
            ArenaProgress p = Progress(a.id);
            int before = ArenaRules.MasteryLevel(p.masteryXp);
            double cap = ArenaRules.MasteryCumulative(WorldTuning.MasteryCap);
            p.masteryXp = Math.Min(cap, p.masteryXp + amount);
            int after = ArenaRules.MasteryLevel(p.masteryXp);
            SkillXpSources.OnArenaMasteryXp(amount);
            if (after > before) MasteryLevelUp?.Invoke(a, after);
            Changed?.Invoke();
        }

        /// <summary>Called once per finished encounter. Returns true when this was the first clear (rewards for it may be granted exactly once).</summary>
        public static bool RegisterBossDefeat(BossData boss, double seconds)
        {
            BossProgress b = BossState(boss.id);
            bool first = !b.firstClearGranted;
            b.firstClearGranted = true;
            b.completions++;
            if (seconds > 0d && (b.bestSeconds <= 0d || seconds < b.bestSeconds)) b.bestSeconds = seconds;
            BossDefeated?.Invoke(boss, first);
            Changed?.Invoke();
            return first;
        }

        // ------------------------------------------------------------------------------------------------ save

        public static SavedWorld Export()
        {
            var w = new SavedWorld { currentArena = currentArenaId };
            foreach (var kv in arenas)
            {
                var s = new SavedArena { id = kv.Key, unlocked = kv.Value.unlocked || kv.Key == WorldCatalog.FirstArenaId, selectedPopulation = kv.Value.selectedPopulation, masteryXp = kv.Value.masteryXp, stats = kv.Value.stats };
                foreach (var u in kv.Value.upgrades) s.upgrades[u.Key] = u.Value;
                w.arenas.Add(s);
            }
            foreach (var kv in unknownArenas) w.arenas.Add(kv.Value);
            foreach (var kv in bosses) w.bosses.Add(new SavedBoss { id = kv.Key, completions = kv.Value.completions, firstClearGranted = kv.Value.firstClearGranted, bestSeconds = kv.Value.bestSeconds });
            foreach (var kv in unknownBosses) w.bosses.Add(kv.Value);
            return w;
        }

        /// <summary>Loads saved state. Unknown ids are kept for the next save. Invalid values are repaired, never trusted. Returns false when nothing was saved.</summary>
        public static bool Import(SavedWorld w)
        {
            Reset();
            if (w == null) return false;
            for (int i = 0; i < w.arenas.Count; i++)
            {
                SavedArena s = w.arenas[i];
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                if (!WorldCatalog.TryArena(s.id, out ArenaData a)) { unknownArenas[s.id] = s; continue; }
                ArenaProgress p = Progress(s.id);
                p.unlocked = s.unlocked || s.id == WorldCatalog.FirstArenaId;
                p.masteryXp = double.IsNaN(s.masteryXp) || s.masteryXp < 0d ? 0d : Math.Min(s.masteryXp, ArenaRules.MasteryCumulative(WorldTuning.MasteryCap));
                p.stats = s.stats ?? new SavedArenaStats();
                if (p.stats.kills == null || p.stats.kills.Length != 6) p.stats.kills = Resize(p.stats.kills);
                if (p.stats.killsBySpecies == null || p.stats.killsBySpecies.Length != 6) p.stats.killsBySpecies = Resize(p.stats.killsBySpecies);
                if (s.upgrades != null)
                    foreach (var u in s.upgrades)
                    {
                        if (!ArenaRules.TryUpgrade(u.Key, out UpgradeDef def)) continue;
                        p.upgrades[u.Key] = Mathf.Clamp(u.Value, 0, ArenaRules.MaxRanks(def, a));
                    }
                p.selectedPopulation = s.selectedPopulation;
            }
            for (int i = 0; i < w.bosses.Count; i++)
            {
                SavedBoss s = w.bosses[i];
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                if (!BossCatalog.TryGet(s.id, out BossData _)) { unknownBosses[s.id] = s; continue; }
                bosses[s.id] = new BossProgress { completions = Math.Max(0, s.completions), firstClearGranted = s.firstClearGranted || s.completions > 0, bestSeconds = double.IsNaN(s.bestSeconds) || s.bestSeconds < 0d ? 0d : s.bestSeconds };
            }
            // the saved current arena must exist and be unlocked, otherwise the player returns to the first arena
            currentArenaId = WorldCatalog.TryArena(w.currentArena, out ArenaData cur) && IsUnlocked(cur.id) && IsDimensionPlayable(cur.dimensionId) ? cur.id : WorldCatalog.FirstArenaId;
            Changed?.Invoke();
            return true;
        }

        private static long[] Resize(long[] old)
        {
            var n = new long[6];
            if (old != null) Array.Copy(old, n, Math.Min(old.Length, 6));
            return n;
        }

        public static void Reset()
        {
            arenas.Clear(); bosses.Clear(); unknownArenas.Clear(); unknownBosses.Clear();
            currentArenaId = WorldCatalog.FirstArenaId;
        }

        /// <summary>Test helper: restores the state after a self-test.</summary>
        public static SavedWorld Snapshot() { return Export(); }
        public static void Restore(SavedWorld w) { Import(w); }
    }
}
