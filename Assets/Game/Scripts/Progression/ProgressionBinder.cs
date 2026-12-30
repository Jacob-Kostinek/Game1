using InfinityForge.Automation;
using InfinityForge.Core;
using InfinityForge.Combat;
using InfinityForge.Economy;
using InfinityForge.Player;
using InfinityForge.UI;
using UnityEngine;

namespace InfinityForge.Progression
{
    /// <summary>
    /// Connects the pure progression systems to the scene: binds the character level, training and wallet, applies max health and regeneration to the
    /// player, forwards gameplay events to skill XP, connects the Shooting Range to the automation bonuses and posts progression notifications.
    /// Created automatically when the game starts (no scene setup needed). Event driven; the only per-frame work is regeneration and movement distance.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class ProgressionBinder : MonoBehaviour
    {
        private PlayerCharacterLevel levelHolder;
        private PlayerCharacterUpgrades trainingHolder;
        private PlayerWallet walletHolder;
        private PlayerController player;
        private Damageable playerHealth;
        private PlayerShootingRange range;
        private RangeProduction boundProduction;
        private float findTimer;
        private float secondTimer;
        private Vector3 lastPosition;
        private bool hasLastPosition;
        private double pendingMoved;
        private bool subscribed;
        private double baseMaxHealth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<ProgressionBinder>() != null) return;
            var go = new GameObject("ProgressionBinder");
            go.AddComponent<ProgressionBinder>();
        }

        private void OnEnable()
        {
            if (subscribed) return;
            subscribed = true;
            CombatEvents.PlayerHitEnemy += SkillXpSources.OnPlayerHit;
            CombatEvents.PlayerTookDamage += SkillXpSources.OnPlayerTookDamage;
            ProgressionRuntime.StatsChanged += OnStatsChanged;
            ProgressionRuntime.CharacterLevelUp += OnCharacterLevelUp;
            ProgressionRuntime.SkillLevelUp += OnSkillLevelUp;
            ProgressionRuntime.SkillMilestone += OnSkillMilestone;
            ProgressionRuntime.PointsChanged += OnPointsChanged;
            ProgressionRuntime.Stats.BalanceSource = () => BalanceRuntime.Current;
        }

        private void OnDisable()
        {
            if (!subscribed) return;
            subscribed = false;
            CombatEvents.PlayerHitEnemy -= SkillXpSources.OnPlayerHit;
            CombatEvents.PlayerTookDamage -= SkillXpSources.OnPlayerTookDamage;
            ProgressionRuntime.StatsChanged -= OnStatsChanged;
            ProgressionRuntime.CharacterLevelUp -= OnCharacterLevelUp;
            ProgressionRuntime.SkillLevelUp -= OnSkillLevelUp;
            ProgressionRuntime.SkillMilestone -= OnSkillMilestone;
            ProgressionRuntime.PointsChanged -= OnPointsChanged;
            UnbindProduction();
        }

        private void Update()
        {
            findTimer -= Time.unscaledDeltaTime;
            if (findTimer <= 0f) { findTimer = 1f; FindSceneObjects(); }
            if (playerHealth == null || playerHealth.Health == null) return;

            bool alive = !playerHealth.Health.IsDead && !CombatPause.IsPaused;

            // Regeneration: only while alive and not combat-paused. Never heals above max, never revives.
            if (alive)
            {
                double regen = ProgressionRuntime.Stats.Get(StatId.HealthRegen);
                if (regen > 0d)
                {
                    double healed = playerHealth.Health.Heal(regen * Time.deltaTime);
                    if (healed > 0d) pendingRegen += healed;
                }
                // Movement distance only counts actual displacement while in combat (walking against a wall moves nothing).
                Vector3 pos = player != null ? player.transform.position : Vector3.zero;
                if (hasLastPosition && SkillXpSources.IsEngaged)
                {
                    float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(lastPosition.x, lastPosition.z));
                    if (d < 3f) pendingMoved += d;   // a teleport (respawn) is never "movement"
                }
                lastPosition = pos; hasLastPosition = true;
            }
            else hasLastPosition = false;

            // Skill XP is granted once per second (aggregated): one UI refresh per second, not per shot or frame.
            secondTimer += Time.unscaledDeltaTime;
            if (secondTimer >= 1f)
            {
                float dt = secondTimer; secondTimer = 0f;
                if (alive && SkillXpSources.IsEngaged) SkillXpSources.OnEngagedSecond(dt);
                if (pendingMoved > 0d) { SkillXpSources.OnMovedInCombat(pendingMoved); pendingMoved = 0d; }
                if (pendingRegen > 0d) { SkillXpSources.OnRegenerated(pendingRegen, playerHealth.Health.Max); pendingRegen = 0d; }
                SkillXpSources.FlushProduction();
            }
        }

        private double pendingRegen;

        /// <summary>Connects everything immediately (the save controller needs the production events before the first settlement).</summary>
        public static void EnsureBoundNow()
        {
            ProgressionBinder b = FindAnyObjectByType<ProgressionBinder>();
            if (b != null) b.FindSceneObjects();
        }

        private void FindSceneObjects()
        {
            if (levelHolder == null) levelHolder = FindAnyObjectByType<PlayerCharacterLevel>();
            if (trainingHolder == null) trainingHolder = FindAnyObjectByType<PlayerCharacterUpgrades>();
            if (walletHolder == null) walletHolder = FindAnyObjectByType<PlayerWallet>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player != null && playerHealth == null)
            {
                playerHealth = player.GetComponent<Damageable>();
                if (playerHealth != null)
                {
                    baseMaxHealth = playerHealth.Health.Max;
                    ProgressionRuntime.Stats.Bases.maxHealth = baseMaxHealth;
                    playerHealth.IncomingFilter = amount => StatMath.MitigatedDamage(amount, ProgressionRuntime.DamageReduction);
                    ProgressionRuntime.Stats.Invalidate();
                    ApplyMaxHealth();
                }
            }
            if (range == null) range = FindAnyObjectByType<PlayerShootingRange>();
            if (range != null && range.Facility != null) BindRange();

            CharacterLevel level = levelHolder != null ? levelHolder.Level : null;
            CharacterUpgrades training = trainingHolder != null ? trainingHolder.State : null;
            Wallet wallet = walletHolder != null ? walletHolder.Wallet : null;
            if (level != ProgressionRuntime.Level || training != ProgressionRuntime.Training || wallet != ProgressionRuntime.Money)
                if (level != null) ProgressionRuntime.Bind(level, training, wallet);
        }

        private void BindRange()
        {
            ShootingRangeFacility facility = range.Facility;
            if (facility.ExternalBonusSource == null)
            {
                facility.ExternalBonusSource = () =>
                {
                    StatEngine s = ProgressionRuntime.Stats;
                    return new ExternalProductionBonus(s.Get(StatId.RobotFireRate), s.Get(StatId.RobotAccuracy), s.Get(StatId.TargetRewards), s.Get(StatId.AutomationProduction) - 1d);
                };
                facility.NotifyExternalBonusesChanged();
            }
            if (range.Production != null && range.Production != boundProduction)
            {
                UnbindProduction();
                boundProduction = range.Production;
                boundProduction.Produced += SkillXpSources.OnProduced;
            }
        }

        private void UnbindProduction()
        {
            if (boundProduction != null) boundProduction.Produced -= SkillXpSources.OnProduced;
            boundProduction = null;
        }

        private void OnStatsChanged()
        {
            ApplyMaxHealth();
            // The facility settles the time so far at the OLD rate, then applies the new bonuses (no retroactive income).
            if (range != null && range.Facility != null && range.Facility.ExternalBonusSource != null) range.Facility.NotifyExternalBonusesChanged();
        }

        private void ApplyMaxHealth()
        {
            if (playerHealth == null) return;
            // Current health keeps its absolute value: allocating, respeccing or levelling can never heal the player.
            playerHealth.SetMaxHealth(ProgressionRuntime.Stats.Get(StatId.MaxHealth));
        }

        // ---------------- notifications (presentation only) ----------------
        private int lastShownUnspent = -1;

        private void OnCharacterLevelUp(int level)
        {
            ProgressionBalance b = BalanceRuntime.Current;
            UiOverlay.Notify("charlevel", "Level " + level, "+" + b.attributePointsPerLevel + " attribute points, +" + b.talentPointsPerLevel + " talent point",
                NotificationKind.Major, NotificationPriority.High, "level");
        }

        private void OnSkillLevelUp(SkillDefinition d, int level)
        {
            // Routine skill levels are aggregated by key: many quick level-ups become one notification. Milestones are bigger (see below).
            UiOverlay.Notify("skill:" + d.Id, d.Name + " level " + level, null, NotificationKind.Good, NotificationPriority.Low, "star");
        }

        private void OnSkillMilestone(SkillDefinition d, int level)
        {
            UiOverlay.Notify("milestone:" + d.Id + ":" + level, d.Name + " milestone " + level, "A permanent bonus was added to " + d.Name + ".",
                NotificationKind.Major, NotificationPriority.High, "star");
        }

        private void OnPointsChanged()
        {
            int unspent = ProgressionRuntime.Attributes.UnspentConfirmed + ProgressionRuntime.Talents.AvailableConfirmed;
            if (unspent != lastShownUnspent) { lastShownUnspent = unspent; }
        }
    }
}
