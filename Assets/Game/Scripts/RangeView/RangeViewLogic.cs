using System;
using InfinityForge.Automation;

namespace InfinityForge.RangeView
{
    /// <summary>One page of lanes (a group the Range View can show at once). Pure data.</summary>
    public readonly struct LanePage
    {
        public readonly int PageIndex;
        public readonly int PageCount;
        public readonly int FirstIndex; // 0-based index of the first lane on this page
        public readonly int LaneCount;  // lanes on this page
        public readonly int Total;      // lanes owned

        public LanePage(int pageIndex, int pageCount, int firstIndex, int laneCount, int total)
        {
            PageIndex = pageIndex;
            PageCount = pageCount;
            FirstIndex = firstIndex;
            LaneCount = laneCount;
            Total = total;
        }

        public bool HasPrevious => PageIndex > 0;
        public bool HasNext => PageIndex < PageCount - 1;

        /// <summary>"Lanes 1-10 of 14" (never claims lanes that do not exist).</summary>
        public string Describe()
        {
            if (Total <= 0 || LaneCount <= 0) return "No lanes";
            if (LaneCount == 1) return $"Lane {FirstIndex + 1} of {Total}";
            return $"Lanes {FirstIndex + 1}-{FirstIndex + LaneCount} of {Total}";
        }
    }

    /// <summary>Splits the owned lanes into pages. Nothing is hidden permanently: every lane is on exactly one page.</summary>
    public static class RangeViewPaging
    {
        public const int MaxPageSize = 24;

        public static int ClampPageSize(int size) => size < 1 ? 1 : size > MaxPageSize ? MaxPageSize : size;

        public static int PageCount(int totalLanes, int pageSize)
        {
            int size = ClampPageSize(pageSize);
            return totalLanes <= 0 ? 1 : (totalLanes + size - 1) / size;
        }

        /// <summary>The requested page, clamped to what exists (so losing lanes or asking for page 99 is safe).</summary>
        public static LanePage Compute(int totalLanes, int pageSize, int requestedPage)
        {
            int size = ClampPageSize(pageSize);
            int total = Math.Max(0, totalLanes);
            int count = PageCount(total, size);
            int page = requestedPage < 0 ? 0 : requestedPage >= count ? count - 1 : requestedPage;
            int first = page * size;
            int lanes = total <= 0 ? 0 : Math.Min(size, total - first);
            return new LanePage(page, count, first, lanes, total);
        }
    }

    public enum TargetKind { Paper, Wooden, Steel }

    /// <summary>Which placeholder look a target gets. Known ids first, then armor, so new targets still look sensible.</summary>
    public static class TargetLook
    {
        public static TargetKind Classify(string id, double armor)
        {
            if (!string.IsNullOrEmpty(id))
            {
                string key = id.Trim().ToLowerInvariant();
                if (key == "paper") return TargetKind.Paper;
                if (key == "wooden" || key == "wood") return TargetKind.Wooden;
                if (key == "steel") return TargetKind.Steel;
            }
            if (double.IsNaN(armor) || armor <= 0d) return TargetKind.Paper;
            return armor <= 10d ? TargetKind.Wooden : TargetKind.Steel;
        }
    }

    /// <summary>
    /// How one lane is DRAWN. Derived from the production formula's own numbers (so upgrades show up) but with
    /// limits so extremely fast weapons stay cheap and readable. Purely cosmetic: nothing here is ever paid.
    /// </summary>
    public readonly struct LaneVisualParams
    {
        public readonly bool Armed;
        public readonly double KillSeconds;
        public readonly double RespawnSeconds;
        public readonly double ShotInterval;
        public readonly double HitChance;

        public LaneVisualParams(bool armed, double killSeconds, double respawnSeconds, double shotInterval, double hitChance)
        {
            Armed = armed;
            KillSeconds = killSeconds;
            RespawnSeconds = respawnSeconds;
            ShotInterval = shotInterval;
            HitChance = hitChance;
        }

        /// <summary>A lane that shoots nothing (no robot, no weapon, no usable target).</summary>
        public static LaneVisualParams Idle => default;

        public static LaneVisualParams From(ProductionResult result, double maxShotsPerSecond, double minKillSeconds, double minRespawnSeconds)
        {
            if (!result.IsValid) return Idle;
            if (!Good(result.SecondsToKill) || !Good(result.EffectiveShotsPerSecond) || !Good(result.EffectiveAccuracy) ||
                double.IsNaN(result.RespawnSeconds) || double.IsInfinity(result.RespawnSeconds) || result.RespawnSeconds < 0d)
                return Idle;

            double kill = Math.Max(Math.Max(0.01d, minKillSeconds), result.SecondsToKill);
            double respawn = Math.Max(Math.Max(0.01d, minRespawnSeconds), result.RespawnSeconds);
            double rate = Math.Min(result.EffectiveShotsPerSecond, Math.Max(0.1d, maxShotsPerSecond));
            double interval = Math.Min(1d / rate, kill);
            double hit = Math.Min(1d, Math.Max(0d, result.EffectiveAccuracy));
            return new LaneVisualParams(true, kill, respawn, interval, hit);
        }

        private static bool Good(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value > 0d;
    }

    /// <summary>What happened to a lane during one cosmetic time step.</summary>
    public struct LaneTick
    {
        public int Shots;
        public int Hits;
        public bool Destroyed;
        public bool Respawned;
        public int Misses => Shots - Hits;
    }

    /// <summary>
    /// The cosmetic life of one lane: shoot, destroy the target, wait for the respawn, repeat. It follows the
    /// production cycle's rhythm (time to kill, respawn time) but never creates, pays or reads money.
    /// Randomness is injected so tests are repeatable.
    /// </summary>
    public sealed class LaneCycle
    {
        public enum Phase { Idle, Shooting, Respawning }

        public const int MaxShotsPerTick = 3;

        private readonly Func<double> random;
        private LaneVisualParams parameters;
        private Phase phase;
        private double elapsed;
        private double shotTimer;

        public LaneCycle(Func<double> random)
        {
            this.random = random ?? (() => 0.5d);
        }

        public Phase Current => phase;

        /// <summary>How much of the target's health has been shot away (0 to 1). 1 while it waits to respawn.</summary>
        public double Progress
        {
            get
            {
                if (phase == Phase.Respawning) return 1d;
                if (phase != Phase.Shooting || parameters.KillSeconds <= 0d) return 0d;
                return Math.Min(1d, elapsed / parameters.KillSeconds);
            }
        }

        /// <summary>
        /// Applies new numbers (an upgrade, a weapon swap). A running kill or respawn keeps its relative progress
        /// so the picture does not jump.
        /// </summary>
        public void Configure(LaneVisualParams next)
        {
            if (!next.Armed)
            {
                parameters = next;
                phase = Phase.Idle;
                elapsed = 0d;
                shotTimer = 0d;
                return;
            }

            double killProgress = phase == Phase.Shooting && parameters.KillSeconds > 0d ? elapsed / parameters.KillSeconds : 0d;
            double respawnProgress = phase == Phase.Respawning && parameters.RespawnSeconds > 0d ? elapsed / parameters.RespawnSeconds : 0d;
            Phase before = phase;
            parameters = next;

            if (before == Phase.Idle)
            {
                phase = Phase.Shooting;
                elapsed = 0d;
                shotTimer = 0d;
            }
            else if (before == Phase.Shooting)
            {
                elapsed = Math.Min(killProgress, 1d) * next.KillSeconds;
                shotTimer = Math.Min(shotTimer, next.ShotInterval);
            }
            else
            {
                elapsed = Math.Min(respawnProgress, 1d) * next.RespawnSeconds;
            }
        }

        /// <summary>Advances the cosmetic clock. At most one phase change per call; keep dt small (the caller clamps it).</summary>
        public LaneTick Advance(double dt)
        {
            var tick = new LaneTick();
            if (phase == Phase.Idle || dt <= 0d || double.IsNaN(dt)) return tick;

            if (phase == Phase.Shooting)
            {
                elapsed += dt;
                shotTimer += dt;
                double interval = parameters.ShotInterval > 0d ? parameters.ShotInterval : 1d;
                while (shotTimer >= interval)
                {
                    shotTimer -= interval;
                    if (tick.Shots >= MaxShotsPerTick) continue; // drained, not drawn: keeps the cost bounded
                    tick.Shots++;
                    if (random() < parameters.HitChance) tick.Hits++;
                }

                if (elapsed >= parameters.KillSeconds)
                {
                    tick.Destroyed = true;
                    phase = Phase.Respawning;
                    elapsed = 0d;
                    shotTimer = 0d;
                }
            }
            else
            {
                elapsed += dt;
                if (elapsed >= parameters.RespawnSeconds)
                {
                    tick.Respawned = true;
                    phase = Phase.Shooting;
                    elapsed = 0d;
                    shotTimer = 0d;
                }
            }
            return tick;
        }
    }
}
