#if UNITY_EDITOR || DEBUG
using System.Text;
using InfinityForge.Automation;
using InfinityForge.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// DEVELOPER TOOL for the shooting range facility (Task 6.2). It only calls the same purchase methods the
    /// real interface will use, so it tests the real rules (costs, level, capacity). Use F2 for money and F3 for XP.
    /// F10: print the facility state.
    /// Shift+F10: buy the next step (unlock the facility, then a lane, then a robot, alternating).
    /// Ctrl+F10: unlock the next locked target.
    /// Ctrl+Shift+F10: point the first robot at the next unlocked target.
    /// Put it on an object tagged "EditorOnly" so it is removed from builds.
    /// </summary>
    public class DevRangeFacilityHotkeys : MonoBehaviour
    {
        private PlayerShootingRange range;
        private PlayerWallet wallet;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f10Key.wasPressedThisFrame) return;

            if (range == null)
            {
                range = FindAnyObjectByType<PlayerShootingRange>();
                if (range != null) wallet = range.GetComponent<PlayerWallet>();
            }
            if (range == null)
            {
                Debug.LogWarning("DevRangeFacilityHotkeys: no PlayerShootingRange on the Player.", this);
                return;
            }

            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            bool ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;

            if (ctrl && shift) CycleFirstRobotTarget();
            else if (ctrl) UnlockNextTarget();
            else if (shift) BuyNextStep();

            PrintState();
        }

        private void BuyNextStep()
        {
            ShootingRangeFacility facility = range.Facility;
            string what;
            RangeResult result;

            if (!facility.IsUnlocked)
            {
                what = "unlock the facility";
                result = range.TryUnlockFacility();
            }
            else if (facility.RobotCount >= facility.LaneCount)
            {
                what = "buy a lane";
                result = range.TryBuyLane();
            }
            else
            {
                what = "buy a robot";
                result = range.TryBuyRobot();
            }

            Debug.Log($"Dev: tried to {what}: {result} - {result.Describe()}");
        }

        private void UnlockNextTarget()
        {
            TargetCatalog catalog = range.Targets;
            if (catalog == null)
            {
                Debug.LogWarning("Dev: the Shooting Range Config has no Target Catalog.");
                return;
            }

            foreach (TargetDefinition target in catalog.targets)
            {
                if (target == null || range.Facility.IsTargetUnlocked(target)) continue;

                RangeResult result = range.TryUnlockTarget(target.id);
                Debug.Log($"Dev: tried to unlock {target.displayName} ({NumberFormatter.Format(target.unlockCost)}): {result} - {result.Describe()}");
                return;
            }

            Debug.Log("Dev: every target is already unlocked.");
        }

        private void CycleFirstRobotTarget()
        {
            TargetCatalog catalog = range.Targets;
            if (catalog == null || range.Facility.Robots.Count == 0)
            {
                Debug.Log("Dev: no robot or no target catalog.");
                return;
            }

            RangeRobot robot = range.Facility.Robots[0];
            int start = catalog.targets.FindIndex(t => t != null && t.id == robot.TargetId);
            for (int step = 1; step <= catalog.targets.Count; step++)
            {
                TargetDefinition candidate = catalog.targets[(start + step + catalog.targets.Count) % catalog.targets.Count];
                if (candidate == null || !range.Facility.IsTargetUnlocked(candidate)) continue;

                RangeResult result = range.TrySelectTarget(robot.Id, candidate.id);
                Debug.Log($"Dev: first robot now targets {candidate.displayName}: {result}");
                return;
            }
        }

        private void PrintState()
        {
            ShootingRangeFacility facility = range.Facility;
            var text = new StringBuilder();
            text.AppendLine($"Shooting range: {(facility.IsUnlocked ? "UNLOCKED" : "locked")}. " +
                            $"Character level {range.CharacterLevel} (needs {range.RequiredCharacterLevel}). " +
                            $"Money {NumberFormatter.Format(wallet.Wallet.Balance)}. Unlock cost {NumberFormatter.Format(facility.Settings.UnlockCost)}.");

            if (facility.IsUnlocked)
            {
                text.AppendLine($"  Lanes {facility.LaneCount}/{facility.Settings.MaxLanes} (next lane {NumberFormatter.Format(facility.NextLaneCost)}), " +
                                $"robots {facility.RobotCount}/{facility.Settings.MaxRobots} (next robot {NumberFormatter.Format(facility.NextRobotCost)}), " +
                                $"free lanes {facility.FreeLaneCount}. Bought extra: {facility.AdditionalLanesPurchased} lanes, {facility.AdditionalRobotsPurchased} robots.");

                for (int i = 0; i < facility.Lanes.Count; i++)
                {
                    RangeLane lane = facility.Lanes[i];
                    RangeRobot robot = facility.GetRobotOnLane(lane.Id);
                    text.AppendLine(robot != null
                        ? $"  Lane {i + 1} [{Short(lane.Id)}]: robot [{Short(robot.Id)}] on {robot.TargetId}, no weapon"
                        : $"  Lane {i + 1} [{Short(lane.Id)}]: empty");
                }

                var unlocked = new StringBuilder();
                foreach (string id in facility.UnlockedTargetIds) unlocked.Append(id).Append(' ');
                text.AppendLine($"  Bought targets: {(unlocked.Length > 0 ? unlocked.ToString().Trim() : "none (free targets are always available)")}");
            }

            Debug.Log(text.ToString());
        }

        private static string Short(string id) => string.IsNullOrEmpty(id) ? "-" : (id.Length > 6 ? id.Substring(0, 6) : id);
    }
}
#endif
