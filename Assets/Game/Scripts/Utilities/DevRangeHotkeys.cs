#if UNITY_EDITOR || DEBUG
using System;
using System.Globalization;
using System.Text;
using InfinityForge.Automation;
using InfinityForge.Inventory;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// DEVELOPER TOOL for balancing the shooting range (Task 6.1).
    /// F8: production table for your equipped weapon, per robot accuracy, against every target.
    /// Shift+F8: benchmark of every weapon type, rarity and item level (average rolls).
    /// Ctrl+F8: run the calculator self-test (it also runs once when play starts).
    /// F9: toggle the player's bullet path (flat vs aimed at the chest point), V2.5.
    /// Robots use the weapon's BASE stats: permanent character training does not apply to them.
    /// Put it on an object tagged "EditorOnly" so it is removed from builds.
    /// </summary>
    public class DevRangeHotkeys : MonoBehaviour
    {
        [SerializeField] private TargetCatalog targetCatalog;

        [Tooltip("Robot accuracies shown in the F8 table (0.5 = 50%).")]
        [SerializeField] private float[] accuracies = { 0.5f, 0.75f, 1f };

        [Tooltip("Robot accuracy used by the Shift+F8 benchmark.")]
        [Range(0.01f, 1f)] [SerializeField] private float benchmarkAccuracy = 0.75f;

        private PlayerEquipment equipment;

        private void Start()
        {
            RunSelfTest();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame) ToggleBulletPath();
            if (keyboard == null || !keyboard.f8Key.wasPressedThisFrame) return;

            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            bool ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;

            if (ctrl) RunSelfTest();
            else if (shift) Benchmark();
            else ReportEquippedWeapon();
        }

        /// <summary>F9 (V2.5): switch the player's bullet path between flat-at-muzzle-height and aimed-at-the-chest-point, to compare them in play.</summary>
        private static void ToggleBulletPath()
        {
            WeaponController weapon = FindAnyObjectByType<WeaponController>();
            if (weapon == null) { Debug.LogWarning("F9: no WeaponController found."); return; }
            weapon.BulletPath = weapon.BulletPath == BulletPathMode.FlatAtMuzzleHeight ? BulletPathMode.AimedAtChestPoint : BulletPathMode.FlatAtMuzzleHeight;
            Debug.Log("Bullet path: " + weapon.BulletPath + " (F9 toggles; also on the WeaponController in the Inspector).");
        }

        private static void RunSelfTest()
        {
            Report(ProjectileCollisionSelfTest.Run(out string projectiles), projectiles);
            Report(ProductionSelfTest.Run(out string production), production);
            Report(ShootingRangeSelfTest.Run(out string facility), facility);
            Report(InfinityForge.Saving.SaveMigrationSelfTest.Run(out string saving), saving);
            Report(RobotWeaponSelfTest.Run(out string robots), robots);
            Report(RangeProductionSelfTest.Run(out string income), income);
            Report(OfflineProductionSelfTest.Run(out string offline), offline);
            Report(RangeProjectionSelfTest.Run(out string projection), projection);
            Report(FacilityUpgradesSelfTest.Run(out string upgrades), upgrades);
            Report(InfinityForge.UI.StatComparisonSelfTest.Run(out string comparison), comparison);
            Report(InfinityForge.RangeView.RangeViewSelfTest.Run(out string rangeView), rangeView);
            Report(InfinityForge.Presentation.PresentationSelfTest.Run(out string presentation), presentation);
        }

        private static void Report(bool ok, string report)
        {
            if (ok) Debug.Log(report);
            else Debug.LogError(report);
        }

        private bool HasTargets(out System.Collections.Generic.List<TargetDefinition> targets)
        {
            targets = targetCatalog != null ? targetCatalog.targets : null;
            if (targets != null && targets.Count > 0) return true;

            Debug.LogWarning("DevRangeHotkeys: assign a Target Catalog with targets (right-click it > Add Default Targets).", this);
            return false;
        }

        private void ReportEquippedWeapon()
        {
            if (!HasTargets(out var targets)) return;
            if (equipment == null) equipment = FindAnyObjectByType<PlayerEquipment>();
            if (equipment == null || !equipment.HasWeapon)
            {
                Debug.LogWarning("DevRangeHotkeys: no equipped weapon to report.", this);
                return;
            }

            WeaponStats stats = equipment.BaseStats;
            WeaponInstance weapon = equipment.Weapon;
            var text = new StringBuilder();
            text.AppendLine($"Shooting range production for {weapon.Rarity} {equipment.Definition.displayName} (item level {weapon.ItemLevel}): " +
                            $"base damage {Fmt(stats.Damage)}, {Fmt(stats.ShotsPerSecond)} shots/s. Character training does NOT apply to robots.");

            foreach (float accuracy in accuracies)
            {
                text.AppendLine($"Robot accuracy {accuracy * 100f:0}%:");
                var ranking = TargetRanking.Rank(targets, stats.Damage, stats.ShotsPerSecond, accuracy);
                if (ranking.Count == 0) continue;
                foreach (TargetEvaluation evaluation in ranking)
                {
                    ProductionResult r = evaluation.Result;
                    string best = ReferenceEquals(evaluation.Target, ranking[0].Target) ? "  <- best" : string.Empty;
                    text.AppendLine(r.IsValid
                        ? $"  {evaluation.Target.displayName,-14} hits {Fmt(r.HitsToKill),6}  overkill {r.OverkillFraction * 100d,4:0}%  kill {Fmt(r.SecondsToKill),6}s  cycle {Fmt(r.CycleSeconds),6}s  {Fmt(r.MoneyPerSecond),7}/s  {Fmt(r.MoneyPerHour),8}/h{best}"
                        : $"  {evaluation.Target.displayName,-14} no production: {r.InvalidReason}");
                }
            }

            Debug.Log(text.ToString());
        }

        private void Benchmark()
        {
            if (!HasTargets(out var targets)) return;
            if (equipment == null) equipment = FindAnyObjectByType<PlayerEquipment>();
            WeaponCatalog catalog = equipment != null ? equipment.Catalog : null;
            if (catalog == null || catalog.generationConfig == null)
            {
                Debug.LogWarning("DevRangeHotkeys: no Weapon Catalog found for the benchmark.", this);
                return;
            }

            int[] itemLevels = { 1, 10, 25, 50, 100 };
            var generator = new WeaponGenerator(catalog.generationConfig, new SystemRandomSource());

            // The target with the highest unlock cost stands for "highest tier".
            TargetDefinition topTier = null;
            foreach (TargetDefinition target in targets)
                if (target != null && (topTier == null || target.unlockCost > topTier.unlockCost)) topTier = target;
            if (topTier == null) return;

            int rows = 0, topTierBest = 0;
            var text = new StringBuilder();
            text.AppendLine($"Shooting range benchmark: robot accuracy {benchmarkAccuracy * 100f:0}%, average rolls (50% quality), money per HOUR per robot.");

            foreach (WeaponDefinition definition in catalog.definitions)
            {
                if (definition == null) continue;

                foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
                {
                    foreach (int level in itemLevels)
                    {
                        WeaponInstance weapon = generator.GenerateWithQualities(definition, rarity, level, 0.5d, 0.5d);
                        WeaponStats stats = WeaponStats.FromInstance(weapon, definition);

                        var ranking = TargetRanking.Rank(targets, stats.Damage, stats.ShotsPerSecond, benchmarkAccuracy);
                        var line = new StringBuilder();
                        line.Append($"{definition.displayName,-13} {rarity,-9} Lv{level,-3} dmg {Fmt(stats.Damage),9} {Fmt(stats.ShotsPerSecond),6}/s |");
                        foreach (TargetDefinition target in targets)
                        {
                            if (target == null) continue;
                            line.Append($" {target.displayName.Split(' ')[0]} {Fmt(ProductionCalculator.Calculate(stats, benchmarkAccuracy, target).MoneyPerHour)}");
                        }

                        TargetDefinition best = ranking[0].Target;
                        line.Append($" | best: {best.displayName}");
                        text.AppendLine(line.ToString());

                        rows++;
                        if (ReferenceEquals(best, topTier)) topTierBest++;
                    }
                }
            }

            text.AppendLine($"Summary: the highest tier target ({topTier.displayName}) is the best choice in {topTierBest} of {rows} weapon setups.");
            Debug.Log(text.ToString());
        }

        /// <summary>Plain number up to 1,000, readable large-number format above.</summary>
        private static string Fmt(double value)
            => Math.Abs(value) >= 1000d ? NumberFormatter.Format(value) : value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
#endif
