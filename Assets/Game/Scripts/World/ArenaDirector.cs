using System;
using System.Collections.Generic;
using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.Economy;
using InfinityForge.Enemies;
using InfinityForge.EnvironmentKit;
using InfinityForge.Loot;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.UI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace InfinityForge.World
{
    public enum TravelResult { Ok = 0, Same, Locked, Unknown, NeedsConfirmation, Busy, NotPlayable }

    /// <summary>
    /// Owns the live arena: which arena is active, the enemy population (start, purchased capacity, selected, alive, pending respawns), classification rolls, special
    /// encounters, the boss encounter, travel between arenas, navigation, projectiles/telegraphs and the statistics feed. It is created automatically in any scene that
    /// contains an EnemySpawner and takes over spawning from it (the spawner keeps providing camera-aware placement).
    /// One Update ticks every enemy (no per-enemy Update), uses the pause clock, and never changes a reward because of graphics quality.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ArenaDirector : MonoBehaviour
    {
        private struct Pending { public float due; public bool allowSpecial; }

        public static ArenaDirector Instance { get; private set; }

        // ---- configuration (code defaults; documented) ----
        private const float NavCell = 2f;
        private const int MaxSpawnsPerFrame = 4;
        private const float FlowIntervalSeconds = 0.2f;
        private const float AuraIntervalSeconds = 0.5f;
        private const int MaxStashedPerArena = 150;

        // ---- scene references ----
        private EnemySpawner spawner;
        private PlayerController player;
        private Damageable playerHealth;
        private PlayerDeathHandler playerDeath;
        private CharacterController playerController;
        private PlayerWallet wallet;
        private PlayerCharacterLevel playerLevel;
        private LootSpawner lootSpawner;
        private LootTableConfig lootTable;
        private Phase8Registry registry;
        private Camera cam;

        // ---- state ----
        public float SimTime { get; private set; }
        public ArenaData ActiveArena { get; private set; }
        public NavGrid Nav { get; private set; }
        public SpatialGrid Grid { get; private set; }
        public CombatFx Fx { get; private set; }
        public Vector3 PlayerPosition { get; private set; }
        public Quaternion? CameraRotation { get; private set; }
        public double BossHuntingBonus { get; private set; }
        public bool Ready { get; private set; }

        private string activeArenaId;
        private readonly List<ArenaEnemy> enemies = new List<ArenaEnemy>(256);
        private readonly List<Pending> pending = new List<Pending>(256);
        private readonly List<Pending> banked = new List<Pending>(64);
        private readonly Dictionary<string, List<StashedLoot>> stash = new Dictionary<string, List<StashedLoot>>();
        private readonly int[] aliveBySpecies = new int[6];
        private readonly Collider[] probe = new Collider[16];
        private bool navPending; private int travelFrame; private float nextFlow, nextAura, nextStore;
        private int lastFlowVersion;
        private float rareReadyAt, minibossReadyAt, resumeFillAt;
        private bool playerWasDead;
        private Action<double> hitPlayerAction;

        // ---- counters exposed to the UI and the dev tools ----
        public int AliveNormalBudget { get; private set; }
        public int AliveElites { get; private set; }
        public int AliveRares { get; private set; }
        public int AliveMinibosses { get; private set; }
        public int AliveSummons { get; private set; }
        public int PendingRespawns { get { return pending.Count; } }
        public int BankedRespawns { get { return banked.Count; } }
        public int AliveTotal { get { return enemies.Count; } }
        public int SelectedPopulation { get { return ActiveArena != null ? WorldRuntime.SelectedPopulation(ActiveArena) : 0; } }
        public int FailedSpawnAttempts { get; private set; }
        public int SpawnedThisArena { get; private set; }

        // ---- boss ----
        public ArenaEnemy ActiveBoss { get; private set; }
        public BossData ActiveBossData { get { return ActiveBoss != null ? ActiveBoss.Boss : null; } }
        public bool BossEncounterActive { get { return ActiveBoss != null; } }
        private float bossStartedAt; private bool bossRewardsPaid;
        public string LastAnnouncement { get; private set; }
        public event Action<string, bool> Announced;

        // ---- stats window ----
        private readonly StatsWindow window = new StatsWindow();
        public StatsWindow Window { get { return window; } }

        // ================================================================================================================ bootstrap

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            if (FindAnyObjectByType<EnemySpawner>() == null) return;
            var go = new GameObject("ArenaDirector");
            go.AddComponent<ArenaDirector>();
        }

        private void Awake() { Instance = this; hitPlayerAction = HitPlayer; }
        private void OnDestroy() { if (Instance == this) Instance = null; if (Fx != null) Fx.Destroy(); }

        private void Start()
        {
            spawner = FindAnyObjectByType<EnemySpawner>();
            player = FindAnyObjectByType<PlayerController>();
            if (spawner == null || player == null) { enabled = false; return; }
            playerHealth = player.GetComponent<Damageable>();
            playerDeath = player.GetComponent<PlayerDeathHandler>();
            playerController = player.GetComponent<CharacterController>();
            wallet = FindAnyObjectByType<PlayerWallet>();
            playerLevel = FindAnyObjectByType<PlayerCharacterLevel>();
            lootSpawner = FindAnyObjectByType<LootSpawner>();
            registry = WorldAssets.Registry;
            lootTable = spawner.EnemyPrefab != null && spawner.EnemyPrefab.Config != null ? spawner.EnemyPrefab.Config.lootTable : null;
            spawner.ManagedByDirector = true;
            Fx = new CombatFx(transform, registry != null ? registry.telegraphMaterial : null, registry != null ? registry.projectileMaterial : null);
            cam = Camera.main;
            activeArenaId = null;                    // forces the first entry in Update (after the save has been restored)
            Ready = true;
        }

        // ================================================================================================================ Update

        private void Update()
        {
            if (!Ready) return;
            if (cam == null) cam = Camera.main;
            if (activeArenaId != WorldRuntime.CurrentArenaId) PerformTravel(WorldRuntime.CurrentArena, activeArenaId == null);
            if (navPending && Time.frameCount > travelFrame) BuildNav();
            if (navPending || Nav == null) return;

            if (CombatPause.IsPaused) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            SimTime += dt;
            PlayerPosition = player.transform.position;
            if (float.IsNaN(PlayerPosition.x) || float.IsNaN(PlayerPosition.z) || float.IsInfinity(PlayerPosition.x) || float.IsInfinity(PlayerPosition.z)) { Debug.LogError("ArenaDirector: the player position is not a valid number; the world update is skipped."); return; }
            CameraRotation = cam != null ? cam.transform.rotation : (Quaternion?)null;
            BossHuntingBonus = ArenaRules.BossHuntingDamageBonus(ProgressionRuntime.Skills.Level(SkillCatalogs.BossHunting));
            window.Tick(dt, SimTime);
            WorldRuntime.AddActiveSeconds(ActiveArena, dt);
            if (SimTime >= nextStore) { nextStore = SimTime + 10f; WorldRuntime.StoreRates(ActiveArena, window); }

            bool dead = playerHealth.Health.IsDead || (playerDeath != null && playerDeath.IsRespawning);
            if (dead && !playerWasDead) OnPlayerDied();
            playerWasDead = dead;

            // flow field towards the player (throttled, only when the player's cell changed)
            if (SimTime >= nextFlow)
            {
                nextFlow = SimTime + FlowIntervalSeconds;
                Nav.Recompute(PlayerPosition.x, PlayerPosition.z);
            }

            RebuildGrid();
            CountAlive();
            ManagePopulation();
            if (SimTime >= nextAura) { nextAura = SimTime + AuraIntervalSeconds; ApplyAuras(); }

            for (int i = 0; i < enemies.Count; i++)
            {
                ArenaEnemy e = enemies[i];
                if (e != null && !e.IsDead) e.Tick(dt, SimTime, this);
            }
            Fx.Tick(dt, SimTime, PlayerPosition, 0.6f, Nav, hitPlayerAction);
        }

        // ================================================================================================================ population

        private void RebuildGrid()
        {
            Grid.Clear();
            for (int i = 0; i < enemies.Count; i++) { ArenaEnemy e = enemies[i]; e.Slot = i; if (!e.IsDead) Grid.Add(i, e.transform.position.x, e.transform.position.z); }
        }

        private void CountAlive()
        {
            AliveNormalBudget = AliveElites = AliveRares = AliveMinibosses = AliveSummons = 0;
            Array.Clear(aliveBySpecies, 0, aliveBySpecies.Length);
            for (int i = 0; i < enemies.Count; i++)
            {
                ArenaEnemy e = enemies[i];
                if (e == null || e.IsDead) continue;
                if (e.IsSummon) { AliveSummons++; continue; }
                switch (e.Classification)
                {
                    case Classification.Normal: AliveNormalBudget++; aliveBySpecies[(int)e.Species.id]++; break;
                    case Classification.Elite: AliveNormalBudget++; AliveElites++; aliveBySpecies[(int)e.Species.id]++; break;
                    case Classification.Rare: AliveNormalBudget++; AliveRares++; aliveBySpecies[(int)e.Species.id]++; break;
                    case Classification.Miniboss: AliveMinibosses++; break;
                }
            }
        }

        private void ManagePopulation()
        {
            if (BossEncounterActive || SimTime < resumeFillAt) return;
            int target = Mathf.Min(SelectedPopulation, WorldTuning.TechnicalPopulationLimit);
            int deficit = target - AliveNormalBudget - pending.Count;
            if (deficit > 0)
            {
                for (int i = 0; i < deficit; i++)
                {
                    if (banked.Count > 0)
                    {
                        int best = 0; for (int k = 1; k < banked.Count; k++) if (banked[k].due < banked[best].due) best = k;
                        pending.Add(banked[best]); banked.RemoveAt(best);       // a population increase can never skip a respawn delay that was already owed
                    }
                    else pending.Add(new Pending { due = SimTime + i * 0.03f, allowSpecial = false });
                }
            }
            else if (deficit < 0)
            {
                // lower target: pending respawns are set aside (not lost) so raising it again cannot skip their delay; living enemies simply die naturally
                int remove = Mathf.Min(-deficit, pending.Count);
                for (int i = 0; i < remove; i++)
                {
                    int latest = 0; for (int k = 1; k < pending.Count; k++) if (pending[k].due > pending[latest].due) latest = k;
                    banked.Add(pending[latest]); pending.RemoveAt(latest);
                }
            }

            int spawned = 0, failures = 0;
            for (int i = pending.Count - 1; i >= 0 && spawned < MaxSpawnsPerFrame && failures < 3; i--)
            {
                if (pending[i].due > SimTime) continue;
                if (TrySpawnNormal(pending[i].allowSpecial)) { pending.RemoveAt(i); spawned++; }
                else { failures++; FailedSpawnAttempts++; Pending p = pending[i]; p.due = SimTime + 0.15f; pending[i] = p; }
            }
        }

        private bool TrySpawnNormal(bool allowSpecial)
        {
            ArenaData a = ActiveArena;
            Vector3 pos = default; bool visible = false, ok = false;
            for (int attempt = 0; attempt < 2 && !ok; attempt++)
            {
                if (!spawner.TryPickSpawnPosition(attempt > 0 && FailedSpawnAttempts > 8, out pos, out visible)) continue;
                ok = Nav.IsSpawnable(pos.x, pos.z) || (FailedSpawnAttempts > 30 && !Nav.IsBlocked(pos.x, pos.z));
            }
            if (!ok) return false;

            SpeciesId species = ArenaRules.PickSpecies(a, Random.value, aliveBySpecies, AliveNormalBudget);
            Classification cls = Classification.Normal;
            if (allowSpecial)
            {
                int eliteRanks = WorldRuntime.UpgradeRank(a.id, UpgradeIds.Elite), rareRanks = WorldRuntime.UpgradeRank(a.id, UpgradeIds.Rare);
                ArenaRules.ClassificationProbabilities(eliteRanks, rareRanks, out double pn, out double pe, out double pr);
                double roll = Random.value;
                if (roll < pr && AliveRares < WorldTuning.MaxRaresAlive && SimTime >= rareReadyAt) { cls = Classification.Rare; rareReadyAt = SimTime + WorldTuning.RareCooldownSeconds; }
                else if (roll < pr + pe && AliveElites < ArenaRules.MaxElitesAlive(SelectedPopulation)) cls = Classification.Elite;
                // minibosses use their own budget: an extra enemy, at most one alive, with a cooldown
                if (AliveMinibosses < WorldTuning.MaxMinibossesAlive && SimTime >= minibossReadyAt && Random.value < WorldTuning.MinibossChancePerSpawn)
                {
                    minibossReadyAt = SimTime + WorldTuning.MinibossCooldownSeconds;
                    SpawnEnemy(a, ArenaRules.PickSpecies(a, Random.value, aliveBySpecies, AliveNormalBudget), Classification.Miniboss, pos + new Vector3(2f, 0f, 2f), true, null, false);
                    Announce("A miniboss has appeared!", false);
                }
            }
            return SpawnEnemy(a, species, cls, pos, visible, null, false) != null;
        }

        public ArenaEnemy SpawnSummon(SpeciesId species, Vector3 near)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 o = Random.insideUnitCircle.normalized * Random.Range(3f, 7f);
                Vector3 p = ClampToArena(near + new Vector3(o.x, 0f, o.y));
                if (Nav != null && Nav.IsBlocked(p.x, p.z)) continue;
                return SpawnEnemy(ActiveArena, species, Classification.Normal, p, true, null, true);
            }
            return null;
        }

        private ArenaEnemy SpawnEnemy(ArenaData a, SpeciesId species, Classification cls, Vector3 pos, bool visible, BossData boss, bool summon)
        {
            EnemyController prefab = spawner.EnemyPrefab;
            if (prefab == null) return null;
            pos.y = spawner.transform.position.y;
            // hard safety net: never let the live enemy objects exceed the technical limit by more than the special/summon allowance
            if (enemies.Count >= WorldTuning.TechnicalPopulationLimit + 40) return null;
            EnemyController instance = Instantiate(prefab, pos, Quaternion.identity);
            var enemy = instance.gameObject.AddComponent<ArenaEnemy>();
            try { enemy.Setup(this, a, species, cls, boss, summon, SimTime); }
            catch (Exception ex)
            {
                // a failed setup must never leave an orphan behind (it would be respawned every frame)
                Debug.LogError("ArenaDirector: enemy setup failed, spawning paused for 2 s: " + ex);
                Destroy(instance.gameObject);
                resumeFillAt = SimTime + 2f;
                return null;
            }
            enemy.Slot = enemies.Count;
            enemies.Add(enemy);
            SpawnedThisArena++;
            float delay = boss != null ? 2.5f : (visible ? Mathf.Max(0.3f, spawner.Config != null ? spawner.Config.visibleSpawnDelaySeconds : 0.8f) : 0f);
            if (delay > 0f)
            {
                instance.BeginSpawnDelay(delay);
                EnvironmentRuntime services = EnvironmentRuntime.Instance;
                if (services != null && services.Spawns != null)
                    services.Spawns.Begin(instance.transform, delay, boss != null ? SpawnTier.Boss : (cls == Classification.Normal ? SpawnTier.Normal : SpawnTier.Elite));
            }
            return enemy;
        }

        public void Unregister(ArenaEnemy e)
        {
            int i = enemies.IndexOf(e);
            if (i >= 0) { enemies.RemoveAt(i); }
            if (Fx != null) Fx.CancelOwner(e);
        }

        // ================================================================================================================ deaths and rewards

        public void EnemyDied(ArenaEnemy e)
        {
            if (e.Silent || e.IsSummon) return;
            if (e.Boss != null) { BossDefeated(e); return; }
            PayKill(e);
            if (e.Classification == Classification.Normal || e.Classification == Classification.Elite || e.Classification == Classification.Rare)
                pending.Add(new Pending { due = SimTime + WorldRuntime.RespawnSeconds(ActiveArena), allowSpecial = true });
        }

        private void PayKill(ArenaEnemy e)
        {
            ArenaData a = e.Arena;
            WorldRuntime.ArenaMultipliers(a, out double mm, out double mx, out double ml);
            ClassDef c = e.Class; SpeciesDef s = e.Species;
            double money = ProgressionRuntime.CombatMoney(a.moneyPerKill * s.money * c.money * mm * InfinityForge.Extended.ExtendedRuntime.KillMoneyScale(s.id, e.Classification));
            long xp = ProgressionRuntime.CharacterXpWhole(a.xpPerKill * s.xp * c.xp * mx);
            if (wallet != null) wallet.Wallet.Add(money);
            if (playerLevel != null && playerLevel.Level != null && xp > 0L) playerLevel.Level.AddXp(xp);

            int drops = 0;
            if (lootSpawner != null && lootTable != null && lootTable.equipmentDropChance > 0d)
            {
                double chance = a.dropChance / lootTable.equipmentDropChance * c.loot * ml * InfinityForge.Extended.ExtendedRuntime.KillDropScale(s.id, e.Classification);
                double extra = e.Classification == Classification.Elite ? 0.15 : e.Classification == Classification.Rare ? 0.4 : e.Classification == Classification.Miniboss ? 0.8 : 0d;
                InfinityForge.Extended.GearLoot.ArenaIndex = a.index;
                if (lootSpawner.TryDropArena(lootTable, e.transform.position, chance, a.itemLevelMin, a.itemLevelMax, extra, false) != null || InfinityForge.Extended.GearLoot.ConsumeDivertFlag()) drops = 1;
            }
            InfinityForge.Industry.IndustryRuntime.AddCount(InfinityForge.Industry.AutomationAim.WantsFire ? "auto_kills" : "manual_kills", 1);
            InfinityForge.Industry.MaterialDrops.OnKill(a, e.Classification, e.transform.position);       // Phase 9 materials: rolled once per kill
            WorldRuntime.AddMasteryXp(a, c.mastery);
            if (e.Classification == Classification.Miniboss) SkillXpSources.OnMinibossKilled();

            double ttk = e.FirstDamagedAt >= 0f ? SimTime - e.FirstDamagedAt : 0d;
            WorldRuntime.RecordKill(a, e.Classification, s.id, money, xp, drops);
            window.AddKill(money, xp, drops, ttk);
            InfinityForge.Extended.ExtendedRuntime.Add("money_kills", money);
            InfinityForge.Extended.ExtendedRuntime.OnEnemyKilled(a, e.Classification, s.id, false, null, e.transform.position);
        }

        public void RecordDamageDealt(ArenaEnemy e, double amount) { if (e.Arena != null) WorldRuntime.RecordDamageDealt(e.Arena, amount); }

        public void HitPlayer(double damage)
        {
            if (playerHealth == null || playerHealth.Health.IsDead || (playerDeath != null && playerDeath.IsRespawning)) return;
            double applied = playerHealth.TakeDamage(damage);
            if (applied > 0d && ActiveArena != null) WorldRuntime.RecordDamageTaken(ActiveArena, applied);
        }

        private void OnPlayerDied()
        {
            if (ActiveArena != null) WorldRuntime.RecordDeath(ActiveArena);
            window.AddDeath();
            if (BossEncounterActive) EndBossEncounter("You were defeated. The encounter has reset; no rewards were granted.");
        }

        // ================================================================================================================ elder aura

        private void ApplyAuras()
        {
            float until = SimTime + AuraIntervalSeconds * 1.6f;
            for (int i = 0; i < enemies.Count; i++)
            {
                ArenaEnemy elder = enemies[i];
                if (elder == null || elder.IsDead || elder.Species.id != SpeciesId.Elder || elder.IsSummon) continue;
                float r = elder.Species.radius, r2 = r * r;
                Vector3 ep = elder.transform.position;
                for (int k = 0; k < enemies.Count; k++)
                {
                    ArenaEnemy other = enemies[k];
                    if (other == null || other.IsDead || other == elder || other.Species.id == SpeciesId.Elder) continue;
                    Vector3 op = other.transform.position;
                    float dx = op.x - ep.x, dz = op.z - ep.z;
                    if (dx * dx + dz * dz <= r2) other.Buff(until);       // Buff() only extends a timer: auras never stack
                }
            }
        }

        // ================================================================================================================ bosses

        public bool CanStartBoss(out string reason)
        {
            reason = null;
            if (ActiveArena == null || !BossCatalog.TryForArena(ActiveArena.id, out BossData b)) { reason = "This arena has no boss."; return false; }
            if (BossEncounterActive) { reason = "A boss encounter is already running."; return false; }
            if (playerHealth.Health.IsDead || (playerDeath != null && playerDeath.IsRespawning)) { reason = "You cannot start an encounter while down."; return false; }
            if (WorldRuntime.TotalKills(ActiveArena.id) < b.requiredArenaKills) { reason = "Defeat " + b.requiredArenaKills + " enemies here first (" + WorldRuntime.TotalKills(ActiveArena.id) + " so far)."; return false; }
            if (Nav == null || navPending) { reason = "The arena is still loading."; return false; }
            return true;
        }

        /// <summary>Starts the boss of the ACTIVE arena intentionally. Normal spawning stops and normal enemies are removed without rewards for the duration.</summary>
        public bool TryStartBoss(out string reason)
        {
            if (!CanStartBoss(out reason)) return false;
            BossCatalog.TryForArena(ActiveArena.id, out BossData b);
            RemoveAllEnemies();
            pending.Clear(); banked.Clear();
            Vector3 centre = new Vector3(0f, 0f, ActiveArena.halfSize * 0.25f);
            int cell = Nav.NearestWalkable(centre.x, centre.z);
            if (cell >= 0) { Vector2 c = Nav.Centre(cell); centre = new Vector3(c.x, 0f, c.y); }
            Classification cls = b.dimensionBoss ? Classification.DimensionBoss : Classification.ArenaBoss;
            ActiveBoss = SpawnEnemy(ActiveArena, b.model, cls, centre, true, b, false);
            bossStartedAt = SimTime; bossRewardsPaid = false;
            Announce("BOSS: " + b.name, true);
            InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.BossRoar);
            WorldRuntime.RaiseChanged();
            return ActiveBoss != null;
        }

        public void AbandonBoss() { if (BossEncounterActive) EndBossEncounter("Encounter abandoned. No rewards were granted."); }

        private void BossDefeated(ArenaEnemy e)
        {
            if (bossRewardsPaid) return;          // exactly one payment per encounter instance
            bossRewardsPaid = true;
            BossData b = e.Boss; ArenaData a = e.Arena;
            double seconds = SimTime - bossStartedAt;
            bool first = WorldRuntime.RegisterBossDefeat(b, seconds);
            WorldRuntime.ArenaMultipliers(a, out double mm, out double mx, out double ml);
            double moneyMult = first ? b.firstClearMoneyMultiplier : b.repeatMoneyMultiplier, xpMult = first ? b.firstClearXpMultiplier : b.repeatXpMultiplier;
            double money = ProgressionRuntime.CombatMoney(a.moneyPerKill * moneyMult * mm);
            long xp = ProgressionRuntime.CharacterXpWhole(a.xpPerKill * xpMult * mx);
            if (wallet != null) wallet.Wallet.Add(money);
            if (playerLevel != null && playerLevel.Level != null && xp > 0L) playerLevel.Level.AddXp(xp);

            int drops = 0, count = first ? b.firstClearDrops : b.repeatDrops;
            double extra = first ? b.firstClearRarityBonus : b.repeatRarityBonus;
            if (lootSpawner != null && lootTable != null)
                for (int i = 0; i < count; i++)
                {
                    Vector2 o = UnityEngine.Random.insideUnitCircle * 3f;
                    InfinityForge.Extended.GearLoot.ArenaIndex = a.index;
                    if (lootSpawner.TryDropArena(lootTable, e.transform.position + new Vector3(o.x, 0f, o.y), 1d, a.itemLevelMin, a.itemLevelMax, extra, true) != null || InfinityForge.Extended.GearLoot.ConsumeDivertFlag()) drops++;
                }
            InfinityForge.Industry.MaterialDrops.OnBoss(a, b, first, e.transform.position);              // Phase 9: guaranteed boss material, once per encounter (bossRewardsPaid guard above)
            WorldRuntime.AddMasteryXp(a, first ? b.masteryXpFirst : b.masteryXpRepeat);
            SkillXpSources.OnBossCompleted(first ? b.bossHuntingXpFirst : b.bossHuntingXpRepeat);
            WorldRuntime.RecordBossKill(a, e.Classification, money, xp, drops, seconds);
            window.AddKill(money, xp, drops, seconds);
            InfinityForge.Extended.ExtendedRuntime.OnEnemyKilled(a, e.Classification, b.model, true, b.id, e.transform.position);

            Announce(b.name + " defeated" + (first ? " (first clear!)" : "") + ".", true);
            if (b.dimensionBoss && first) Announce("Grasslands completed. The way to the next dimension is open (Wasteland is not playable yet).", true);
            e.BossLogic.RemoveSummons();
            ActiveBoss = null;
            resumeFillAt = SimTime + 4f;
            WorldRuntime.RaiseChanged();
        }

        private void EndBossEncounter(string message)
        {
            if (ActiveBoss != null)
            {
                if (ActiveBoss.BossLogic != null) ActiveBoss.BossLogic.RemoveSummons();
                ActiveBoss.Silent = true; Destroy(ActiveBoss.gameObject);
            }
            ActiveBoss = null;
            if (Fx != null) Fx.Clear();
            resumeFillAt = SimTime + 3f;
            Announce(message, true);
            WorldRuntime.RaiseChanged();
        }

        // ================================================================================================================ travel

        public TravelResult RequestTravel(string arenaId, bool confirmedLoot, out string message)
        {
            message = null;
            if (!WorldCatalog.TryArena(arenaId, out ArenaData a)) { message = "Unknown arena."; return TravelResult.Unknown; }
            if (!WorldRuntime.IsDimensionPlayable(a.dimensionId)) { message = "This dimension is not playable yet."; return TravelResult.NotPlayable; }
            if (!WorldRuntime.IsUnlocked(arenaId)) { message = "This arena is locked."; return TravelResult.Locked; }
            if (arenaId == activeArenaId) { message = "You are already here."; return TravelResult.Same; }
            if (!Ready || navPending) { message = "Please wait a moment."; return TravelResult.Busy; }
            int loot = CountStashable();
            if (loot > 0 && !confirmedLoot) { message = loot + " uncollected item(s) are on the ground. They stay in " + (ActiveArena != null ? ActiveArena.name : "this arena") + " and are put back when you return, but are lost if you quit the game. Items are never picked up automatically."; return TravelResult.NeedsConfirmation; }
            WorldRuntime.SetCurrent(arenaId);       // Update performs the transition
            return TravelResult.Ok;
        }

        private int CountStashable() { int n = 0; foreach (LootPickup p in LootRegistry.All) if (p != null && p.Weapon != null) n++; return n + InfinityForge.Industry.MaterialDrops.PileCount; }

        private void PerformTravel(ArenaData target, bool firstEntry)
        {
            // 1. leave the old arena: stash loot, remove enemies/projectiles/telegraphs, end any boss encounter (no reward)
            if (ActiveArena != null) StashLoot(ActiveArena.id); else DestroyAllPickups();
            if (BossEncounterActive) { if (ActiveBoss.BossLogic != null) ActiveBoss.BossLogic.RemoveSummons(); ActiveBoss.Silent = true; Destroy(ActiveBoss.gameObject); ActiveBoss = null; }
            RemoveAllEnemies();
            if (Fx != null) Fx.Clear();
            pending.Clear(); banked.Clear();
            rareReadyAt = minibossReadyAt = 0f; SpawnedThisArena = 0; FailedSpawnAttempts = 0;
            window.Reset();

            // 2. enter the new one
            ActiveArena = target; activeArenaId = target.id;
            InfinityForge.Industry.MaterialDrops.SetArena(target.id);
            Vector3 start = ArenaEnvironmentBuilder.Enter(target);
            Teleport(start);
            MapMarkerRefresh();
            navPending = true; travelFrame = Time.frameCount; Nav = null;
            Announce(firstEntry ? target.name : "Arrived in " + target.name, false);
            WorldRuntime.RaiseChanged();
        }

        private void BuildNav()
        {
            navPending = false;
            Physics.SyncTransforms();
            ArenaBounds b = ArenaRuntime.Current;
            Nav = new NavGrid(b.center.x, b.center.y, b.halfWidth, b.halfDepth, NavCell);
            Nav.Build(IsBlockedByScenery);
            Grid = new SpatialGrid(b.center.x, b.center.y, b.halfWidth, b.halfDepth, 3f);
            Nav.Recompute(player.transform.position.x, player.transform.position.z, true);
            RestoreStash(ActiveArena.id);
            nextFlow = 0f; resumeFillAt = 0f;
        }

        private bool IsBlockedByScenery(float x, float z)
        {
            int n = Physics.OverlapSphereNonAlloc(new Vector3(x, 0.9f, z), 0.95f, probe, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = probe[i];
                if (c == null || c.isTrigger) continue;
                if (c.bounds.max.y < 0.3f) continue;                                  // the floor and flat ground
                if (c.GetComponentInParent<Damageable>() != null) continue;           // creatures never count as scenery
                if (c.GetComponentInParent<LootPickup>() != null) continue;
                return true;
            }
            return false;
        }

        private void Teleport(Vector3 position)
        {
            if (float.IsNaN(position.x) || float.IsNaN(position.z)) { Debug.LogError("ArenaDirector: invalid arena start position, teleport skipped."); return; }
            if (playerController != null) playerController.enabled = false;
            Vector3 p = player.transform.position;
            player.transform.position = new Vector3(position.x, p.y, position.z);
            if (playerController != null) playerController.enabled = true;
            if (playerDeath != null) playerDeath.SetRespawnPosition(position);
            if (spawner != null) spawner.transform.position = new Vector3(0f, spawner.transform.position.y, 0f);
            PlayerPosition = player.transform.position;
        }

        private static void MapMarkerRefresh()
        {
            var map = FindAnyObjectByType<InfinityForge.Maps.MapService>();
            if (map != null) map.Rebind();
        }

        private void RemoveAllEnemies()
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                ArenaEnemy e = enemies[i];
                if (e == null) continue;
                e.Silent = true;                       // administrative removal: no money, XP, loot, mastery, statistics or respawn
                Destroy(e.gameObject);
            }
            enemies.Clear();
        }

        private void StashLoot(string arenaId)
        {
            var list = new List<LootPickup>();
            foreach (LootPickup p in LootRegistry.All) if (p != null) list.Add(p);
            if (!stash.TryGetValue(arenaId, out List<StashedLoot> saved)) { saved = new List<StashedLoot>(); stash[arenaId] = saved; }
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Weapon != null) { saved.Add(new StashedLoot { weapon = list[i].Weapon, position = list[i].transform.position }); }
                Destroy(list[i].gameObject);
            }
            while (saved.Count > MaxStashedPerArena) saved.RemoveAt(0);      // oldest dropped; documented limit
        }

        private void DestroyAllPickups() { var list = new List<LootPickup>(); foreach (LootPickup p in LootRegistry.All) if (p != null) list.Add(p); for (int i = 0; i < list.Count; i++) Destroy(list[i].gameObject); }

        private void RestoreStash(string arenaId)
        {
            if (lootSpawner == null || !stash.TryGetValue(arenaId, out List<StashedLoot> saved)) return;
            for (int i = 0; i < saved.Count; i++) lootSpawner.RestorePickup(saved[i].weapon, saved[i].position);
            saved.Clear();
        }

        /// <summary>Drops the session stash (a save was loaded): the items belong to the old session state.</summary>
        public void ClearSessionState() { stash.Clear(); }

        public Vector3 ClampToArena(Vector3 p) { return ArenaRuntime.Current.Clamp(p, 1.5f); }

        public void Announce(string text, bool major)
        {
            LastAnnouncement = text;
            Announced?.Invoke(text, major);
            UiOverlay.Notify("world:" + text, text, null, major ? NotificationKind.Major : NotificationKind.Info, major ? NotificationPriority.High : NotificationPriority.Normal, "target");
        }

        // ================================================================================================================ dev / test helpers

        public ArenaEnemy DevSpawn(SpeciesId species, Classification cls, Vector3 position)
        {
            if (!Ready || Nav == null || ActiveArena == null) return null;
            return SpawnEnemy(ActiveArena, species, cls, position, true, null, false);
        }

        public int DevRemoveAll() { int n = enemies.Count; RemoveAllEnemies(); pending.Clear(); banked.Clear(); return n; }

        public void DevStartBossRegardlessOfKills(BossData b)
        {
            if (!Ready || Nav == null || BossEncounterActive) return;
            RemoveAllEnemies(); pending.Clear(); banked.Clear();
            Classification cls = b.dimensionBoss ? Classification.DimensionBoss : Classification.ArenaBoss;
            ActiveBoss = SpawnEnemy(ActiveArena, b.model, cls, new Vector3(0f, 0f, ActiveArena.halfSize * 0.25f), true, b, false);
            bossStartedAt = SimTime; bossRewardsPaid = false;
        }

        public IReadOnlyList<ArenaEnemy> Enemies { get { return enemies; } }
        public int ProjectileCount { get { return Fx != null ? Fx.ActiveProjectiles : 0; } }
    }

    /// <summary>The boss hunting skill id used by the director (kept out of strings in logic code).</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class SkillCatalogs
    {
        private static SkillDefinition bossHunting;
        public static SkillDefinition BossHunting { get { if (bossHunting == null) SkillCatalog.TryGet("boss_hunting", out bossHunting); return bossHunting; } }
    }
}
