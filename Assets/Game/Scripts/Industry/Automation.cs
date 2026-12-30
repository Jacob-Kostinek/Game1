using System;
using System.Collections.Generic;
using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.Inventory;
using InfinityForge.Loot;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Industry
{
    /// <summary>
    /// What the automation currently wants, read by the player scripts (aim, move, fire). It never changes a weapon, a stat or a damage value: automatic firing is the normal trigger,
    /// automatic aiming is the normal aim point and automatic movement is normal movement input at the normal speed. All of it stops while the game is paused or a page is open.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class AutomationAim
    {
        public static bool WantsFire;
        public static bool HasAim; public static Vector3 AimPoint;
        public static bool HasMove; public static Vector2 MoveInput;

        public static bool TryGetAim(out Vector3 p) { p = AimPoint; return HasAim && !InfinityForge.Extended.ChallengeRuntime.BlocksAutomation; }
        public static bool TryGetMove(out Vector2 v) { v = MoveInput; return HasMove && !InfinityForge.Extended.ChallengeRuntime.BlocksAutomation; }
        public static void Clear() { WantsFire = false; HasAim = false; HasMove = false; }
    }

    /// <summary>Pure rule evaluation for automatic selling and salvaging (no scene access, fully testable).</summary>
    public static class AutoRulesEngine
    {
        public enum Decision { None = 0, Keep, Sell, Salvage }

        /// <summary>Keep rules win over everything. Otherwise the FIRST enabled matching rule in list order decides, so selling and salvaging can never both claim one item. Legendary and above are never processed automatically.</summary>
        public static Decision Evaluate(IList<AutoRule> rules, WeaponInstance w, int category, bool sellActive, bool salvageActive)
        {
            if (w == null) return Decision.None;
            if (w.Rarity >= Rarity.Legendary) return Decision.Keep;
            for (int i = 0; i < rules.Count; i++) if (rules[i].action == "keep" && rules[i].Matches(w, category)) return Decision.Keep;
            for (int i = 0; i < rules.Count; i++)
            {
                AutoRule r = rules[i]; if (r.action == "keep" || !r.Matches(w, category)) continue;
                if (r.action == "sell") return sellActive ? Decision.Sell : Decision.None;
                if (r.action == "salvage") return salvageActive ? Decision.Salvage : Decision.None;
            }
            return Decision.None;
        }
    }

    /// <summary>Pure target scoring (testable): lower score = better target for the chosen priority.</summary>
    public static class AutoTargeting
    {
        public static double Score(AutoTargetPriority p, double distance, double healthFraction, double health, Classification cls)
        {
            switch (p)
            {
                case AutoTargetPriority.LowestHealth: return health + distance * 0.01;
                case AutoTargetPriority.HighestHealth: return -health + distance * 0.01;
                case AutoTargetPriority.Elite: return (cls == Classification.Elite ? 0d : 1000d) + distance;
                case AutoTargetPriority.Rare: return (cls == Classification.Rare ? 0d : 1000d) + distance;
                case AutoTargetPriority.Special: return (cls != Classification.Normal ? 0d : 1000d) + distance;
                default: return distance;
            }
        }
        public const double Hysteresis = 0.8;     // a new target must be at least 20 % better than the current one to take over (anti-flicker)
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AutomationController : MonoBehaviour
    {
        private PlayerController player; private Damageable playerHealth; private PlayerEquipment equipment; private PlayerInventory inventory; private PlayerWeaponTrading trading;
        private ArenaEnemy target; private float nextRetarget, nextRules, strafeFlip, overrideUntil, nextWarn; private float strafeSign = 1f;
        private readonly HashSet<string> known = new HashSet<string>();
        private bool knownInitialised;
        private Vector2 lastMouse;
        private readonly List<LootPickup> lootScratch = new List<LootPickup>();
        private readonly List<string> sellIds = new List<string>(), salvageIds = new List<string>();
        private double soldMoney; private int soldCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach() { if (FindAnyObjectByType<AutomationController>() == null) new GameObject("AutomationController").AddComponent<AutomationController>(); }

        private void OnDisable() { AutomationAim.Clear(); }

        private bool Resolve()
        {
            if (player == null) { player = FindAnyObjectByType<PlayerController>(); if (player != null) { playerHealth = player.GetComponent<Damageable>(); equipment = player.GetComponent<PlayerEquipment>(); inventory = player.GetComponent<PlayerInventory>(); trading = player.GetComponent<PlayerWeaponTrading>(); } }
            return player != null;
        }

        private void Update()
        {
            AutomationAim.Clear();
            if (!Resolve()) return;
            AutomationState a = IndustryRuntime.Automation;
            bool alive = playerHealth == null || playerHealth.Health == null || !playerHealth.Health.IsDead;
            ArenaDirector dir = ArenaDirector.Instance;
            bool combat = alive && player.InputEnabled && dir != null && dir.Ready;

            Mouse mouse = Mouse.current;
            if (mouse != null) { Vector2 m = mouse.position.ReadValue(); if ((m - lastMouse).sqrMagnitude > 36f) overrideUntil = Time.unscaledTime + 1.0f; lastMouse = m; }

            if (combat)
            {
                bool wantFire = a.Active("auto_fire") || a.Active("full_farming");
                bool wantTarget = a.Active("auto_target") || a.Active("full_farming");
                bool wantMove = a.Active("auto_move") || a.Active("full_farming");
                if (wantTarget || wantFire) UpdateTarget(dir, wantTarget);
                if (wantTarget && target != null && Time.unscaledTime >= overrideUntil)
                { AutomationAim.HasAim = true; AutomationAim.AimPoint = target.transform.position + Vector3.up * player.ChestHeight; }
                if (wantFire) AutomationAim.WantsFire = wantTarget ? target != null : AnyEnemyInAimCone(dir);
                if (wantMove) UpdateMove(dir);
            }
            else target = null;

            UpdateLoot(a);
            if (Time.unscaledTime >= nextRules) { nextRules = Time.unscaledTime + 1.5f; RunRules(a); }
        }

        // ---------------------------------------------------------------------------------- targeting / firing / moving

        private float WeaponRange { get { return equipment != null && equipment.HasWeapon ? equipment.Definition.range : 0f; } }

        private bool Valid(ArenaEnemy e, Vector3 from, float range)
        {
            if (e == null || e.IsDead || e.Health == null || e.Health.Health == null || e.Health.Health.IsDead) return false;
            Vector3 d = e.transform.position - from; d.y = 0f;
            return d.sqrMagnitude <= range * range;
        }

        private bool LineOfSight(Vector3 from, ArenaEnemy e)
        {
            Vector3 a = from + Vector3.up * player.ChestHeight, b = e.transform.position + Vector3.up * player.ChestHeight;
            if (!Physics.Linecast(a, b, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.GetComponentInParent<ArenaEnemy>() != null || hit.collider.GetComponentInParent<PlayerController>() != null;
        }

        private void UpdateTarget(ArenaDirector dir, bool allowRetarget)
        {
            float range = Mathf.Min(WeaponRange, 40f); if (range <= 0f) { target = null; return; }
            Vector3 pp = player.transform.position;
            if (target != null && (!Valid(target, pp, range) || !LineOfSight(pp, target))) target = null;
            if (Time.unscaledTime < nextRetarget && target != null) return;
            if (!allowRetarget && target != null) return;
            nextRetarget = Time.unscaledTime + 0.15f;
            IReadOnlyList<ArenaEnemy> list = dir.Enemies; AutoTargetPriority pr = IndustryRuntime.Automation.targetPriority;
            ArenaEnemy best = null; double bestScore = double.MaxValue; int losChecks = 0;
            for (int i = 0; i < list.Count; i++)
            {
                ArenaEnemy e = list[i]; if (!Valid(e, pp, range)) continue;
                double dist = Vector3.Distance(pp, e.transform.position); double hp = e.Health.Health.Current; double max = Math.Max(1d, e.Health.Health.Max);
                double s = AutoTargeting.Score(pr, dist, hp / max, hp, e.Classification);
                if (s >= bestScore) continue;
                if (losChecks++ < 12 && !LineOfSight(pp, e)) continue;              // bounded line-of-sight queries per retarget
                best = e; bestScore = s;
            }
            if (best == null) { target = null; return; }
            if (target == null) { target = best; return; }
            double cur = AutoTargeting.Score(pr, Vector3.Distance(pp, target.transform.position), target.Health.Health.Current / Math.Max(1d, target.Health.Health.Max), target.Health.Health.Current, target.Classification);
            if (best != target && (cur <= 0d ? bestScore < cur : bestScore < cur * AutoTargeting.Hysteresis)) target = best;
        }

        private bool AnyEnemyInAimCone(ArenaDirector dir)
        {
            float range = WeaponRange; if (range <= 0f) return false;
            Vector3 pp = player.transform.position, fwd = player.AimDirection; IReadOnlyList<ArenaEnemy> list = dir.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                ArenaEnemy e = list[i]; if (!Valid(e, pp, range)) continue;
                Vector3 d = e.transform.position - pp; d.y = 0f;
                if (Vector3.Angle(fwd, d) <= 12f) return true;
            }
            return false;
        }

        private void UpdateMove(ArenaDirector dir)
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed || kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed)) return;   // manual input always wins
            Vector3 pp = player.transform.position; ArenaEnemy near = null; float nd = float.MaxValue; IReadOnlyList<ArenaEnemy> list = dir.Enemies;
            for (int i = 0; i < list.Count; i++) { ArenaEnemy e = list[i]; if (e == null || e.IsDead) continue; float d = (e.transform.position - pp).sqrMagnitude; if (d < nd) { nd = d; near = e; } }
            if (Time.unscaledTime >= strafeFlip) { strafeFlip = Time.unscaledTime + 3f; strafeSign = -strafeSign; }
            Vector2 desired;
            if (near == null) { Vector3 c = Vector3.zero; Vector3 to = c - pp; to.y = 0f; desired = to.magnitude > 12f ? new Vector2(to.x, to.z).normalized * 0.6f : Vector2.zero; }
            else
            {
                Vector3 to = near.transform.position - pp; to.y = 0f; float dist = to.magnitude; Vector2 dir2 = new Vector2(to.x, to.z) / Mathf.Max(0.001f, dist);
                Vector2 perp = new Vector2(-dir2.y, dir2.x) * strafeSign;
                if (dist < 6f) desired = -dir2 * 0.9f + perp * 0.4f; else if (dist < 10f) desired = perp * 0.7f; else desired = dir2 * 0.8f + perp * 0.2f;
            }
            if (desired.sqrMagnitude < 0.01f) return;
            // obstacle and edge avoidance with the existing flow-field grid: probe ahead, rotate until free
            NavGrid nav = dir.Nav; Vector2 best = Vector2.zero; bool found = false;
            float[] turns = { 0f, 40f, -40f, 80f, -80f, 130f, -130f };
            for (int t = 0; t < turns.Length && !found; t++)
            {
                Vector2 v = Rotate(desired, turns[t]); Vector3 ahead = pp + new Vector3(v.x, 0f, v.y).normalized * 1.6f;
                if (nav == null || (!nav.IsBlocked(ahead.x, ahead.z))) { best = v; found = true; }
            }
            if (found) { AutomationAim.HasMove = true; AutomationAim.MoveInput = best; }
        }

        private static Vector2 Rotate(Vector2 v, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }

        // ---------------------------------------------------------------------------------- loot magnet and automatic collection for equipment pickups

        private void UpdateLoot(AutomationState a)
        {
            bool magnet = a.Active("loot_magnet") && (a.magnetCategories & 2) != 0; bool collect = a.Active("auto_collect") && a.collectWeapons;
            if (!magnet && !collect) return;
            float mr = (float)FacilityService.MagnetRadius; Vector3 pp = player.transform.position;
            lootScratch.Clear(); foreach (LootPickup p in LootRegistry.All) if (p != null && p.Weapon != null) lootScratch.Add(p);
            for (int i = 0; i < lootScratch.Count; i++)
            {
                LootPickup p = lootScratch[i]; Vector3 off = pp - p.transform.position; off.y = 0f; float d = off.magnitude;
                if (magnet && d <= mr && d > 0.05f) p.transform.position += off / d * Mathf.Min(d, 9f * Time.deltaTime);
                // Equipment only: a full equipment inventory blocks THESE pickups, never material piles (MaterialDrops collects those independently, with its own storage).
                if (collect && d <= 3.2f && (int)p.Weapon.Rarity >= a.collectMinRarity && inventory != null && !inventory.Inventory.IsFull && p.ForceCollect()) IndustryRuntime.AddCount("auto_collected_weapons", 1);
            }
        }

        // ---------------------------------------------------------------------------------- automatic selling / salvaging (new items only)

        /// <summary>Items that were already in the inventory when automation started are never touched automatically; the Automation page has an explicit, previewed "run on existing items" action instead.</summary>
        private void RunRules(AutomationState a)
        {
            if (inventory == null) return;
            bool sellOn = a.Active("auto_sell"), salvOn = a.Active("auto_salvage");
            IReadOnlyList<WeaponInstance> items = inventory.Inventory.Items;
            if (!knownInitialised) { for (int i = 0; i < items.Count; i++) known.Add(items[i].Id); knownInitialised = true; return; }
            if ((!sellOn && !salvOn)) { for (int i = 0; i < items.Count; i++) known.Add(items[i].Id); return; }     // while off, new items are exempt later
            sellIds.Clear(); salvageIds.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                WeaponInstance w = items[i]; if (!known.Add(w.Id)) continue;
                if (IndustryContext.ProtectionReason(w) != null) continue;
                var dec = AutoRulesEngine.Evaluate(a.rules, w, IndustryContext.CategoryOf(w), sellOn, salvOn);
                if (dec == AutoRulesEngine.Decision.Sell) sellIds.Add(w.Id); else if (dec == AutoRulesEngine.Decision.Salvage) salvageIds.Add(w.Id);
            }
            if (sellIds.Count > 0 && trading != null)
            {
                int n = 0; double money = 0d;
                for (int i = 0; i < sellIds.Count; i++) { if (trading.TrySell(sellIds[i], out double paid) == SellResult.Sold) { n++; money += paid; } }
                if (n > 0) { IndustryRuntime.AddCount("auto_sold", n); IndustryRuntime.AddLog("Auto-sold " + n + " item(s) for " + UI.UiFormat.Number(money)); IndustryRuntime.RaiseToast("Auto-sold " + n + " item(s)"); }
            }
            if (salvageIds.Count > 0)
            {
                SalvagePreview r = SalvageService.TrySalvage(salvageIds, true);
                if (r.count > 0) { IndustryRuntime.AddLog("Auto-salvaged " + r.count + " item(s)"); IndustryRuntime.RaiseToast("Auto-salvaged " + r.count + " item(s)"); IndustryRuntime.RaiseMilestone("salvage", ""); }
            }
        }

        /// <summary>Explicit, confirmed "run rules on existing items" action from the Automation page. Uses the same rule evaluation and protections as the automatic path.</summary>
        public static void RunRulesNow(bool existing)
        {
            var c = FindAnyObjectByType<AutomationController>(); if (c == null || IndustryRuntime.Automation == null) return;
            if (existing) { c.known.Clear(); c.knownInitialised = true; }
            c.RunRules(IndustryRuntime.Automation);
        }

        public void ForgetKnown() { known.Clear(); knownInitialised = false; }
    }
}
