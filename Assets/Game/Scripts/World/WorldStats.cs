using System;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// Session rolling window of combat results (last five minutes in ten-second buckets). Time while the game is paused or a management page is open is not counted,
    /// because the director only ticks while combat runs. Combat income is counted separately from automation and sale income (those never pass through here).
    /// </summary>
    public sealed class StatsWindow
    {
        public const int Buckets = 30;
        public const float BucketSeconds = 10f;
        public const float MinimumSecondsForRates = 60f;

        private readonly double[] kills = new double[Buckets], money = new double[Buckets], xp = new double[Buckets], drops = new double[Buckets], active = new double[Buckets], ttkSum = new double[Buckets], ttkCount = new double[Buckets], deaths = new double[Buckets];
        private int bucket; private float bucketTime;

        public void Reset() { Array.Clear(kills, 0, Buckets); Array.Clear(money, 0, Buckets); Array.Clear(xp, 0, Buckets); Array.Clear(drops, 0, Buckets); Array.Clear(active, 0, Buckets); Array.Clear(ttkSum, 0, Buckets); Array.Clear(ttkCount, 0, Buckets); Array.Clear(deaths, 0, Buckets); bucket = 0; bucketTime = 0f; }

        public void Tick(float dt, float simTime)
        {
            bucketTime += dt;
            if (bucketTime >= BucketSeconds)
            {
                bucketTime -= BucketSeconds;
                bucket = (bucket + 1) % Buckets;
                kills[bucket] = money[bucket] = xp[bucket] = drops[bucket] = active[bucket] = ttkSum[bucket] = ttkCount[bucket] = deaths[bucket] = 0d;
            }
            active[bucket] += dt;
        }

        public void AddKill(double m, double x, int d, double ttk) { kills[bucket]++; money[bucket] += m; xp[bucket] += x; drops[bucket] += d; if (ttk > 0d) { ttkSum[bucket] += ttk; ttkCount[bucket]++; } }
        public void AddDeath() { deaths[bucket]++; }

        public double ActiveSeconds { get { double t = 0d; for (int i = 0; i < Buckets; i++) t += active[i]; return t; } }
        public bool HasEnoughData { get { return ActiveSeconds >= MinimumSecondsForRates; } }

        public double KillsPerMinute { get { return Rate(kills) * 60d; } }
        public double MoneyPerMinute { get { return Rate(money) * 60d; } }
        public double XpPerMinute { get { return Rate(xp) * 60d; } }
        public double DropsPerHour { get { return Rate(drops) * 3600d; } }
        public double DeathsPerHour { get { return Rate(deaths) * 3600d; } }
        public double AverageKillSeconds { get { double s = 0d, c = 0d; for (int i = 0; i < Buckets; i++) { s += ttkSum[i]; c += ttkCount[i]; } return c > 0d ? s / c : 0d; } }

        private double Rate(double[] a) { double t = ActiveSeconds, s = 0d; if (t < 1d) return 0d; for (int i = 0; i < Buckets; i++) s += a[i]; return s / t; }
    }

    public static partial class WorldRuntime
    {
        // ---- lifetime statistics (saved per arena). Only real events call these. ----
        public static void RecordKill(ArenaData a, Classification cls, SpeciesId species, double money, double xp, int drops)
        {
            SavedArenaStats s = Progress(a.id).stats;
            s.kills[(int)cls]++; s.killsBySpecies[(int)species]++; s.money += money; s.xp += xp; s.drops += drops;
        }

        public static void RecordBossKill(ArenaData a, Classification cls, double money, double xp, int drops, double seconds)
        {
            SavedArenaStats s = Progress(a.id).stats;
            s.kills[(int)cls]++; s.money += money; s.xp += xp; s.drops += drops;
        }

        public static void RecordDamageDealt(ArenaData a, double amount)
        {
            SavedArenaStats s = Progress(a.id).stats;
            s.damageDealt += amount; if (amount > s.highestHit) s.highestHit = amount;
        }

        public static void RecordDamageTaken(ArenaData a, double amount) { Progress(a.id).stats.damageTaken += amount; }
        public static void RecordDeath(ArenaData a) { Progress(a.id).stats.deaths++; }
        public static void AddActiveSeconds(ArenaData a, double seconds) { if (a == null) return; Progress(a.id).stats.activeSeconds += seconds; }

        /// <summary>Stores the latest session rates so the comparison table can show recorded values (never estimates).</summary>
        public static void StoreRates(ArenaData a, StatsWindow w)
        {
            if (!w.HasEnoughData) return;
            SavedArenaStats s = Progress(a.id).stats;
            s.recKillsPerMinute = w.KillsPerMinute; s.recMoneyPerMinute = w.MoneyPerMinute; s.recXpPerMinute = w.XpPerMinute; s.recDropsPerHour = w.DropsPerHour;
            s.recAverageKillSeconds = w.AverageKillSeconds; s.recSampleSeconds = w.ActiveSeconds;
        }
    }
}
