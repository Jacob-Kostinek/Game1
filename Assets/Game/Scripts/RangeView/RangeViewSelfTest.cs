#if UNITY_EDITOR || DEBUG
using System;
using System.Text;
using InfinityForge.Automation;
using InfinityForge.Economy;
using InfinityForge.Weapons;

namespace InfinityForge.RangeView
{
    /// <summary>
    /// DEVELOPER TOOL: checks the pure rules behind the cosmetic Range View (Task 6.8): lane paging (every lane on
    /// exactly one page), target looks, the capped visual parameters, the cosmetic shoot / destroy / respawn cycle
    /// with hand-computed values, and that reading the facility for the view never changes money or the facility.
    /// Runs when play starts and on Ctrl+F8.
    /// </summary>
    public static class RangeViewSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;

            void Check(string name, double actual, double expected)
            {
                if (Math.Abs(actual - expected) <= 1e-9) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}: got {actual}, expected {expected}");
            }

            void CheckTrue(string name, bool condition)
            {
                if (condition) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}");
            }

            void CheckText(string name, string actual, string expected)
            {
                if (actual == expected) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}: got '{actual}', expected '{expected}'");
            }

            // 1. Paging.
            LanePage none = RangeViewPaging.Compute(0, 10, 0);
            Check("no lanes: lane count", none.LaneCount, 0);
            Check("no lanes: one (empty) page", none.PageCount, 1);
            CheckText("no lanes: text", none.Describe(), "No lanes");
            CheckTrue("no lanes: no buttons", !none.HasPrevious && !none.HasNext);

            LanePage ten = RangeViewPaging.Compute(10, 10, 0);
            Check("10 lanes: one page", ten.PageCount, 1);
            Check("10 lanes: shows 10", ten.LaneCount, 10);
            CheckText("10 lanes: text", ten.Describe(), "Lanes 1-10 of 10");
            CheckTrue("10 lanes: no next", !ten.HasNext && !ten.HasPrevious);

            LanePage p0 = RangeViewPaging.Compute(14, 10, 0);
            LanePage p1 = RangeViewPaging.Compute(14, 10, 1);
            Check("14 lanes: two pages", p0.PageCount, 2);
            CheckText("14 lanes: first page text", p0.Describe(), "Lanes 1-10 of 14");
            CheckText("14 lanes: second page text", p1.Describe(), "Lanes 11-14 of 14");
            CheckTrue("14 lanes: next only on first", p0.HasNext && !p0.HasPrevious);
            CheckTrue("14 lanes: previous only on last", p1.HasPrevious && !p1.HasNext);
            Check("14 lanes: second page has 4", p1.LaneCount, 4);
            CheckText("11 lanes: last page is one lane", RangeViewPaging.Compute(11, 10, 1).Describe(), "Lane 11 of 11");
            Check("page too high is clamped", RangeViewPaging.Compute(14, 10, 99).PageIndex, 1);
            Check("negative page is clamped", RangeViewPaging.Compute(14, 10, -4).PageIndex, 0);
            Check("page shrinks when lanes are lost", RangeViewPaging.Compute(8, 10, 1).PageIndex, 0);
            Check("page size 0 becomes 1", RangeViewPaging.Compute(3, 0, 2).LaneCount, 1);
            Check("huge page size is limited", RangeViewPaging.ClampPageSize(500), RangeViewPaging.MaxPageSize);
            Check("custom page size 4: pages for 10 lanes", RangeViewPaging.Compute(10, 4, 0).PageCount, 3);

            int covered = 0, expectedNext = 0;
            bool contiguous = true;
            LanePage first = RangeViewPaging.Compute(53, 10, 0);
            for (int i = 0; i < first.PageCount; i++)
            {
                LanePage page = RangeViewPaging.Compute(53, 10, i);
                if (page.FirstIndex != expectedNext) contiguous = false;
                expectedNext = page.FirstIndex + page.LaneCount;
                covered += page.LaneCount;
            }
            Check("53 lanes: six pages", first.PageCount, 6);
            Check("53 lanes: every lane on exactly one page", covered, 53);
            CheckTrue("53 lanes: pages are contiguous", contiguous);

            // 2. Target looks.
            CheckTrue("paper id", TargetLook.Classify("paper", 0d) == TargetKind.Paper);
            CheckTrue("wooden id (any case)", TargetLook.Classify("Wooden", 5d) == TargetKind.Wooden);
            CheckTrue("steel id (any case)", TargetLook.Classify("STEEL", 20d) == TargetKind.Steel);
            CheckTrue("unknown id, no armor", TargetLook.Classify("mystery", 0d) == TargetKind.Paper);
            CheckTrue("unknown id, light armor", TargetLook.Classify("mystery", 10d) == TargetKind.Wooden);
            CheckTrue("unknown id, heavy armor", TargetLook.Classify("mystery", 11d) == TargetKind.Steel);
            CheckTrue("missing id uses armor", TargetLook.Classify(null, 30d) == TargetKind.Steel);
            CheckTrue("NaN armor is safe", TargetLook.Classify("", double.NaN) == TargetKind.Paper);

            // 3. Visual parameters (hand computed). 10 damage x 2 shots/s, 100% accuracy, paper (50 health): 5 hits, 5 shots, 2.5 s.
            ProductionResult normal = ProductionCalculator.Calculate(10d, 2d, 1d, 50d, 2d, 2d, 0d);
            LaneVisualParams v1 = LaneVisualParams.From(normal, 8d, 0.4d, 0.25d);
            CheckTrue("normal weapon is armed", v1.Armed);
            Check("normal kill seconds", v1.KillSeconds, 2.5d);
            Check("normal respawn seconds", v1.RespawnSeconds, 2d);
            Check("normal shot interval", v1.ShotInterval, 0.5d);
            Check("normal hit chance", v1.HitChance, 1d);

            ProductionResult extreme = ProductionCalculator.Calculate(1000d, 100d, 1d, 50d, 2d, 0d, 0d);
            LaneVisualParams v2 = LaneVisualParams.From(extreme, 8d, 0.4d, 0.25d);
            Check("extreme weapon: kill time is limited", v2.KillSeconds, 0.4d);
            Check("extreme weapon: respawn is limited", v2.RespawnSeconds, 0.25d);
            Check("extreme weapon: shot rate is capped (1/8 s)", v2.ShotInterval, 0.125d);

            ProductionResult slow = ProductionCalculator.Calculate(100d, 0.5d, 1d, 50d, 2d, 2d, 0d);
            LaneVisualParams v3 = LaneVisualParams.From(slow, 8d, 0.4d, 0.25d);
            Check("slow weapon: kill seconds", v3.KillSeconds, 2d);
            Check("slow weapon: one shot per kill", v3.ShotInterval, 2d);

            CheckTrue("invalid result is idle", !LaneVisualParams.From(ProductionResult.Invalid("x"), 8d, 0.4d, 0.25d).Armed);
            CheckTrue("zero accuracy is idle", !LaneVisualParams.From(ProductionCalculator.Calculate(10d, 2d, 0d, 50d, 2d, 2d, 0d), 8d, 0.4d, 0.25d).Armed);

            // 4. The cosmetic cycle. Kill 2 s, respawn 1 s, one shot every 0.5 s, 50% hit chance. Steps of 0.25 s are exact in binary.
            var armed = new LaneVisualParams(true, 2d, 1d, 0.5d, 0.5d);

            var alwaysHit = new LaneCycle(() => 0d);
            alwaysHit.Configure(armed);
            CheckTrue("configured lane is shooting", alwaysHit.Current == LaneCycle.Phase.Shooting);
            int shots = 0, hits = 0, destroyedAt = -1;
            for (int step = 1; step <= 8; step++)
            {
                LaneTick tick = alwaysHit.Advance(0.25d);
                shots += tick.Shots;
                hits += tick.Hits;
                if (tick.Destroyed) destroyedAt = step;
                if (step == 4) Check("progress halfway", alwaysHit.Progress, 0.5d);
            }
            Check("4 shots fall in a 2 s kill at 0.5 s intervals", shots, 4);
            Check("all shots hit with random 0", hits, 4);
            Check("destroyed on step 8", destroyedAt, 8);
            CheckTrue("now respawning", alwaysHit.Current == LaneCycle.Phase.Respawning);
            Check("progress while respawning", alwaysHit.Progress, 1d);

            bool respawned = false;
            for (int step = 1; step <= 4; step++) respawned |= alwaysHit.Advance(0.25d).Respawned;
            CheckTrue("respawned after 1 s", respawned);
            CheckTrue("shooting again", alwaysHit.Current == LaneCycle.Phase.Shooting);
            Check("progress restarts", alwaysHit.Progress, 0d);

            var alwaysMiss = new LaneCycle(() => 0.99d);
            alwaysMiss.Configure(armed);
            int missShots = 0, missHits = 0;
            for (int step = 1; step <= 6; step++)
            {
                LaneTick tick = alwaysMiss.Advance(0.25d);
                missShots += tick.Shots;
                missHits += tick.Hits;
            }
            Check("misses still fire shots", missShots, 3);
            Check("no hits with random 0.99 at 50%", missHits, 0);

            // A running kill keeps its relative progress when numbers change (an upgrade).
            var upgraded = new LaneCycle(() => 0d);
            upgraded.Configure(armed);
            for (int step = 0; step < 4; step++) upgraded.Advance(0.25d);
            upgraded.Configure(new LaneVisualParams(true, 4d, 1d, 0.5d, 0.5d));
            Check("progress survives reconfiguring", upgraded.Progress, 0.5d);
            upgraded.Configure(LaneVisualParams.Idle);
            CheckTrue("unarmed lane is idle", upgraded.Current == LaneCycle.Phase.Idle);
            Check("idle has no progress", upgraded.Progress, 0d);
            LaneTick idleTick = upgraded.Advance(1d);
            CheckTrue("idle lane does nothing", idleTick.Shots == 0 && !idleTick.Destroyed && !idleTick.Respawned);

            // Effect cost stays bounded even for absurdly fast weapons or a long frame.
            var burst = new LaneCycle(() => 0d);
            burst.Configure(new LaneVisualParams(true, 100d, 1d, 0.01d, 1d));
            Check("shots drawn per step are capped", burst.Advance(0.1d).Shots, LaneCycle.MaxShotsPerTick);
            Check("cap holds on the next step too", burst.Advance(0.1d).Shots, LaneCycle.MaxShotsPerTick);

            var hitch = new LaneCycle(() => 0d);
            hitch.Configure(new LaneVisualParams(true, 0.1d, 0.1d, 0.05d, 1d));
            LaneTick longStep = hitch.Advance(1d);
            CheckTrue("a long step destroys the target", longStep.Destroyed);
            CheckTrue("but never also respawns it in the same step", !longStep.Respawned);
            LaneTick nothing = hitch.Advance(0d);
            CheckTrue("zero time does nothing", nothing.Shots == 0 && !nothing.Destroyed && !nothing.Respawned);
            Check("negative time does nothing", hitch.Advance(-1d).Shots, 0);

            // 5. Reading the facility for the view changes nothing and matches what production uses.
            var wallet = new Wallet();
            wallet.SetBalance(1000000000d);
            int counter = 0;
            var facility = new ShootingRangeFacility(RangeSettings.Default(), () => "id" + (++counter));
            facility.TryUnlock(10, wallet);
            facility.TryBuyLane(wallet);
            facility.TryBuyRobot(wallet);
            facility.TryBuyUpgrade(UpgradeKind.TargetRewards, wallet);
            facility.TryBuyUpgrade(UpgradeKind.RobotFireRate, wallet);
            TargetDefinition paper = TargetDefinition.DefaultTargets()[0];
            var weapon = new WeaponInstance("w1", "pistol", Rarity.Common, 1, 10d, 2d, 0.5, 0.5);

            double balanceBefore = wallet.Balance;
            int robotsBefore = facility.Robots.Count;
            int lanesBefore = facility.Lanes.Count;
            int rewardLevel = facility.Upgrades.GetLevel(UpgradeKind.TargetRewards);
            int changed = 0;
            facility.Changed += () => changed++;

            ProductionResult viewResult = RangeProjection.Evaluate(weapon, facility, paper);
            LaneVisualParams viewParams = LaneVisualParams.From(viewResult, 8d, 0.4d, 0.25d);
            Check("view result equals the income production uses", viewResult.MoneyPerSecond, RangeProjection.Income(weapon, facility, paper));
            CheckTrue("view sees the upgraded fire rate", Math.Abs(viewResult.EffectiveShotsPerSecond - 2d * 1.05d) < 1e-9);
            CheckTrue("view parameters are armed", viewParams.Armed);
            CheckTrue("missing weapon is invalid", !RangeProjection.Evaluate(null, facility, paper).IsValid);
            CheckTrue("missing target is invalid", !RangeProjection.Evaluate(weapon, facility, null).IsValid);
            CheckTrue("missing facility is invalid", !RangeProjection.Evaluate(weapon, null, paper).IsValid);

            var cycle = new LaneCycle(() => 0.3d);
            cycle.Configure(viewParams);
            for (int i = 0; i < 2000; i++) cycle.Advance(0.05d);
            Check("running the cosmetic cycle changes no money", wallet.Balance, balanceBefore);
            Check("no facility change events", changed, 0);
            Check("robots unchanged", facility.Robots.Count, robotsBefore);
            Check("lanes unchanged", facility.Lanes.Count, lanesBefore);
            Check("upgrade level unchanged", facility.Upgrades.GetLevel(UpgradeKind.TargetRewards), rewardLevel);

            report = failed == 0
                ? $"Range view self-test: all {passed} checks passed."
                : $"Range view self-test: {passed} passed, {failed} failed.\n{text}";
            return failed == 0;
        }
    }
}
#endif
