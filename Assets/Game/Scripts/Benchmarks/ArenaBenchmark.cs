#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using InfinityForge.Combat;
using InfinityForge.Enemies;
using InfinityForge.EnvironmentKit;
using InfinityForge.Loot;
using InfinityForge.Maps;
using InfinityForge.Player;
using InfinityForge.Presentation;
using InfinityForge.Saving;
using InfinityForge.Weapons;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace InfinityForge.Benchmarks
{
    /// <summary>
    /// Production Arena benchmark tool (V2.7, Editor and development builds only; compiled out of release builds).
    /// Insert = show/hide the panel. Up/Down = choose a suite, Enter = run it, End = abort. Open the Arena (Play from the Arena or Bootstrap scene).
    /// It drives the REAL game: it spawns the real enemy prefab around the (frozen) player, aims in a fixed sweep, fires the player's real weapon through
    /// the normal fire path, and measures frame time, CPU/GPU time, draw calls, GC allocation, memory and the presentation counters. Same seed + same
    /// settings = same scenario, so runs are comparable. Reports go to Benchmarks/Results (json + markdown + csv); each report is compared with the
    /// previous like-for-like run automatically. Saving is switched off for the Play session when a run starts (kills would otherwise change your save).
    /// It only READS gameplay state, apart from the dev hooks it drives (aim override, force trigger, extra shots) and enemy spawning/removal.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ArenaBenchmark : MonoBehaviour
    {
        public static ArenaBenchmark Instance { get; private set; }

        private const int MaxSpawnPerFrame = 10;
        private const float WindowSeconds = 30f;

        private readonly List<BenchmarkSuite> suites = new List<BenchmarkSuite>();
        private int suiteIndex;
        private bool panelVisible, running, abortRequested;
        private string status = "Idle";
        private readonly List<string> lines = new List<string>();
        private float runProgress;
        private string currentName = "";

        // rig
        private PlayerController player;
        private WeaponController weapon;
        private Damageable playerHealth;
        private EnemySpawner spawner;
        private readonly List<EnemyController> benchEnemies = new List<EnemyController>();
        private System.Random rng;
        private float shotAccumulator;
        private int shotsFired, enemiesSpawned, playerDeaths;
        private bool sessionStarted, wasDead;
        private MapPreferences mapOriginal;            // V6-V8 revision: the player's map settings while a scenario overrides them
        private bool mapApplied;
        private float spawnFxAccumulator;
        private RangeViewBenchmarkRig rangeRig;       // V6-V8: optional full Range View test facility
        private float lootAccumulator;
        private LootSpawner lootSpawner;
        private InfinityForge.Enemies.EnemyConfig lootConfig;

        // log counting
        private int logInfo, logWarn, logError;

        // recorders
        private ProfilerRecorder drawCalls, setPassCalls, triangles, vertices, batches, usedMemory, gcMemory, gcAllocFrame, gcAllocCount;
        private readonly FrameTiming[] timings = new FrameTiming[1];

        // buffers (preallocated per run so the tool itself does not allocate while measuring)
        private float[] frameMs = new float[0];
        private int frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("BenchmarkTools");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            go.AddComponent<ArenaBenchmark>();
        }

        private void Awake()
        {
            Instance = this;
            suites.AddRange(BenchmarkScenarios.BuildSuites());
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            setPassCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            usedMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            gcMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
            gcAllocFrame = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            gcAllocCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
            Application.logMessageReceived += OnLog;
        }

        private void OnDisable()
        {
            drawCalls.Dispose(); setPassCalls.Dispose(); triangles.Dispose(); vertices.Dispose(); batches.Dispose();
            usedMemory.Dispose(); gcMemory.Dispose(); gcAllocFrame.Dispose(); gcAllocCount.Dispose();
            Application.logMessageReceived -= OnLog;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (!running) return;
            if (type == LogType.Log) logInfo++;
            else if (type == LogType.Warning) logWarn++;
            else logError++;
        }

        private static long Read(ProfilerRecorder r) { return r.Valid ? r.LastValue : -1; }
        private static float MB(long bytes) { return bytes < 0 ? -1f : bytes / (1024f * 1024f); }

        // ------------------------------------------------------------------ panel

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.insertKey.wasPressedThisFrame) panelVisible = !panelVisible;
            if (!panelVisible) return;
            if (running)
            {
                if (k.endKey.wasPressedThisFrame) abortRequested = true;
                return;
            }
            if (k.downArrowKey.wasPressedThisFrame) suiteIndex = (suiteIndex + 1) % suites.Count;
            if (k.upArrowKey.wasPressedThisFrame) suiteIndex = (suiteIndex + suites.Count - 1) % suites.Count;
            if (k.enterKey.wasPressedThisFrame) StartCoroutine(RunSuite(suites[suiteIndex]));
        }

        private void OnGUI()
        {
            if (!panelVisible) return;
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUILayout.BeginArea(new Rect(10, 10, 560, 560), GUI.skin.box);
            GUILayout.Label("BENCHMARK (V2.7)   Insert = hide   Up/Down = pick   Enter = run   End = abort");
            for (int i = 0; i < suites.Count; i++)
            {
                BenchmarkSuite s = suites[i];
                GUILayout.Label((i == suiteIndex ? "> " : "   ") + s.name + "  (" + s.scenarios.Count + " runs, about " + Mathf.CeilToInt(s.EstimatedSeconds / 60f) + " min)  " + s.description);
            }
            GUILayout.Space(6);
            GUILayout.Label("Status: " + status);
            if (running) GUILayout.Label("Running: " + currentName + "  " + (runProgress * 100f).ToString("0") + "%   Frame " + (Time.unscaledDeltaTime * 1000f).ToString("0.0") + " ms");
            int from = Mathf.Max(0, lines.Count - 14);
            for (int i = from; i < lines.Count; i++) GUILayout.Label(lines[i]);
            GUILayout.EndArea();
        }

        private void Say(string text)
        {
            status = text;
            lines.Add(text);
            Debug.Log("[Benchmark] " + text);
        }

        // ------------------------------------------------------------------ suite / scenario flow

        private IEnumerator RunSuite(BenchmarkSuite suite)
        {
            if (running) yield break;
            running = true; abortRequested = false;
            string folder = ResultsFolder();
            Directory.CreateDirectory(folder);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var results = new List<BenchmarkResult>();
            Say("Suite " + suite.name + " started. Do not touch the mouse or keyboard during runs.");

            foreach (BenchmarkScenario sc in suite.scenarios)
            {
                if (abortRequested) break;
                if (sc.kind == ScenarioKind.Regression)
                {
                    BenchmarkResult rr = RunRegression(suite.name, stamp);
                    results.Add(rr); Save(rr, folder, stamp, false);
                    continue;
                }
                if (!PrepareRig(out string problem)) { Say("Cannot run " + sc.name + ": " + problem); break; }
                BenchmarkResult result = null;
                IEnumerator inner = sc.kind == ScenarioKind.Cleanup ? RunCleanup(sc, suite.name, stamp, r => result = r) : RunScenario(sc, suite.name, stamp, r => result = r);
                while (inner.MoveNext()) yield return inner.Current;
                EndSession();
                if (result != null) { results.Add(result); Save(result, folder, stamp, sc.durationSeconds <= 120f); }
                yield return null;
            }

            if (results.Count > 0) WriteSuiteSummary(suite, results, folder, stamp);
            EndSession();
            Say(abortRequested ? "Suite aborted. Restart Play Mode before normal play (the arena population was replaced)." : "Suite " + suite.name + " finished. Reports: Benchmarks/Results. Restart Play Mode before normal play.");
            running = false;
        }

        private static string ResultsFolder()
        {
            return Path.Combine(Path.GetDirectoryName(Application.dataPath), "Benchmarks", "Results");
        }

        private bool PrepareRig(out string problem)
        {
            player = FindAnyObjectByType<PlayerController>();
            weapon = FindAnyObjectByType<WeaponController>();
            spawner = FindAnyObjectByType<EnemySpawner>();
            problem = null;
            if (player == null || weapon == null) { problem = "no player/weapon found. Start from the Arena (or Bootstrap) scene."; return false; }
            if (spawner == null || spawner.EnemyPrefab == null) { problem = "no EnemySpawner with an enemy prefab found in the scene."; return false; }
            if (!weapon.HasEquippedWeapon) { problem = "no weapon equipped (equip one, or press F4 to generate and equip a test weapon)."; return false; }
            playerHealth = player.GetComponent<Damageable>();

            if (!sessionStarted)
            {
                sessionStarted = true;
                GameSaveController save = FindAnyObjectByType<GameSaveController>();
                if (save != null) save.BlockSavingForThisSession("Benchmark session (kills and loot during runs must not change your save)");
                spawner.enabled = false;
                player.BlockInput();
            }
            ClearEnemies(true);
            return true;
        }

        private void EndSession()
        {
            if (!sessionStarted) return;
            sessionStarted = false;
            if (weapon != null) weapon.DevForceTrigger = false;
            if (player != null) { player.DevSetAimOverride(false, Vector3.zero); player.UnblockInput(); }
            ClearEnemies(false);
            RestoreMap(); RestoreDimension();
            DisposeRangeRig();
            Debug.unityLogger.filterLogType = LogType.Log;
        }

        private void ClearEnemies(bool includeSceneEnemies)
        {
            for (int i = 0; i < benchEnemies.Count; i++) if (benchEnemies[i] != null) Destroy(benchEnemies[i].gameObject);
            benchEnemies.Clear();
            if (!includeSceneEnemies) return;
            foreach (EnemyController e in FindObjectsByType<EnemyController>()) Destroy(e.gameObject);
        }

        // ------------------------------------------------------------------ driving the arena

        private void Drive(BenchmarkScenario sc, float dt, float t)
        {
            if (player == null) return;
            if (rangeRig != null) rangeRig.Tick(dt);
            DriveLoot(sc, dt);
            if (playerHealth != null)
            {
                bool dead = playerHealth.Health.IsDead;
                if (dead && !wasDead) playerDeaths++;
                wasDead = dead;
                if (!dead) playerHealth.Health.RestoreFull();
            }

            float ang = t * sc.aimDegreesPerSecond * Mathf.Deg2Rad;
            Vector3 c = player.transform.position;
            player.DevSetAimOverride(true, new Vector3(c.x + Mathf.Cos(ang) * 15f, player.GroundY + player.ChestHeight, c.z + Mathf.Sin(ang) * 15f));
            weapon.DevForceTrigger = sc.equippedTrigger;

            // keep the enemy count constant
            for (int i = benchEnemies.Count - 1; i >= 0; i--)
                if (benchEnemies[i] == null) { benchEnemies[i] = benchEnemies[benchEnemies.Count - 1]; benchEnemies.RemoveAt(benchEnemies.Count - 1); }
            int missing = sc.enemies - benchEnemies.Count;
            for (int i = 0; i < missing && i < MaxSpawnPerFrame; i++)
            {
                double a = rng.NextDouble() * Math.PI * 2d;
                double r = sc.ringMin + rng.NextDouble() * (sc.ringMax - sc.ringMin);
                Vector3 pos = new Vector3(c.x + (float)(Math.Cos(a) * r), spawner.transform.position.y, c.z + (float)(Math.Sin(a) * r));
                if (sc.spreadAcrossArena) pos = ArenaRuntime.Current.Sample((float)rng.NextDouble(), (float)rng.NextDouble(), 4f, spawner.transform.position.y);
                EnemyController e = Instantiate(spawner.EnemyPrefab, pos, Quaternion.identity);
                benchEnemies.Add(e);
                enemiesSpawned++;
            }

            if (sc.spawnEffectsPerSecond > 0f)
            {
                EnvironmentRuntime services = EnvironmentRuntime.Instance;
                spawnFxAccumulator += sc.spawnEffectsPerSecond * dt;
                int bursts = Mathf.Min((int)spawnFxAccumulator, 6);
                spawnFxAccumulator -= Mathf.Floor(spawnFxAccumulator);
                for (int i = 0; i < bursts && services != null && services.Spawns != null; i++)
                {
                    double a2 = rng.NextDouble() * Math.PI * 2d, r2 = 6d + rng.NextDouble() * 12d;
                    services.Spawns.EmitBurst(new Vector3(c.x + (float)(Math.Cos(a2) * r2), 0f, c.z + (float)(Math.Sin(a2) * r2)), SpawnTier.Normal);
                }
            }

            if (sc.shotsPerSecond > 0f)
            {
                shotAccumulator += sc.shotsPerSecond * dt;
                int n = Mathf.Min((int)shotAccumulator, 12);
                shotAccumulator -= Mathf.Floor(shotAccumulator);
                for (int i = 0; i < n; i++) if (weapon.DevFireOnce()) shotsFired++;
            }
        }

        /// <summary>V6-V8: guaranteed extra drops around the player (uses the real LootSpawner and the enemy's loot table, so visuals and pickups are the real ones).</summary>
        private void DriveLoot(BenchmarkScenario sc, float dt)
        {
            if (sc.lootDropsPerSecond <= 0f) return;
            if (lootSpawner == null) lootSpawner = FindAnyObjectByType<LootSpawner>();
            if (lootConfig == null && spawner != null && spawner.EnemyPrefab != null)
            {
                var ec = spawner.EnemyPrefab.GetComponent<EnemyController>();
                lootConfig = ec != null ? ec.Config : null;
            }
            if (lootSpawner == null || lootConfig == null || lootConfig.lootTable == null) return;
            lootAccumulator += sc.lootDropsPerSecond * dt;
            int n = Mathf.Min((int)lootAccumulator, 6);
            lootAccumulator -= Mathf.Floor(lootAccumulator);
            Vector3 c = player.transform.position;
            for (int i = 0; i < n; i++)
            {
                double a = rng.NextDouble() * Math.PI * 2d;
                double r = 2d + rng.NextDouble() * 14d;
                lootSpawner.TryDrop(lootConfig.lootTable, new Vector3(c.x + (float)(Math.Cos(a) * r), 0.3f, c.z + (float)(Math.Sin(a) * r)), true);
            }
        }

        private void StartRangeRig(BenchmarkScenario sc)
        {
            DisposeRangeRig();
            if (sc.rangeLanes <= 0) return;
            rangeRig = RangeViewBenchmarkRig.Create(sc.rangeLanes, out string problem);
            if (rangeRig == null) Say(sc.name + ": Range View rig not built (" + problem + "); the run measures the arena only.");
            else if (!rangeRig.UsesFacilityKit) Say(sc.name + ": the Range facility kit is not assigned, so the plain primitive Range View was measured.");
        }

        private void DisposeRangeRig()
        {
            if (rangeRig == null) return;
            rangeRig.Dispose();
            rangeRig = null;
        }

        private void ApplyPrefs(BenchmarkScenario sc, out VisualPreferences original)
        {
            original = VisualPreferencesStore.Current;
            VisualPreferencesStore.SetForTest(BenchmarkScenarios.PrefsFor(sc.prefs));   // in memory only: never saved to visual_preferences.json
            VisualPreferencesStore.NotifyChanged();
        }

        /// <summary>V6-V8 revision: forces the minimap state of a scenario (in memory only; the player's map_preferences.json is never written).</summary>
        private void ApplyMap(BenchmarkScenario sc)
        {
            if (sc.map == MapBenchMode.Default) return;
            mapOriginal = MapPreferencesStore.Current;
            MapPreferences clone = JsonUtility.FromJson<MapPreferences>(JsonUtility.ToJson(mapOriginal));
            clone.enabled = sc.map != MapBenchMode.Off;
            MapPreferencesStore.SetForTest(clone);
            MapPreferencesStore.NotifyChanged();
            mapApplied = true;
            if (MapService.Instance != null) MapService.Instance.SetExpanded(sc.map == MapBenchMode.Expanded);
            else Say(sc.name + ": the map service is not running (no HUD found yet), so the minimap cost is not included.");
        }

        private bool dimensionApplied;
        private void ApplyDimension(BenchmarkScenario sc)
        {
            if (string.IsNullOrEmpty(sc.dimensionId)) return;
            InfinityForge.World.DimensionAtmosphere.Apply(sc.dimensionId); InfinityForge.World.DimensionAtmosphere.ApplyParticles(sc.dimensionId); dimensionApplied = true;
        }
        private void RestoreDimension()
        {
            if (!dimensionApplied) return;
            dimensionApplied = false; InfinityForge.World.DimensionAtmosphere.Restore(); InfinityForge.World.DimensionAtmosphere.ApplyParticles("grasslands");
        }

        private void RestoreMap()
        {
            if (!mapApplied) return;
            mapApplied = false;
            if (MapService.Instance != null) MapService.Instance.SetExpanded(false);
            MapPreferencesStore.SetForTest(mapOriginal);
            MapPreferencesStore.NotifyChanged();
            mapOriginal = null;
        }

        private static void RestorePrefs(VisualPreferences original)
        {
            if (original == null) return;
            VisualPreferencesStore.SetForTest(original);
            VisualPreferencesStore.NotifyChanged();
        }

        // ------------------------------------------------------------------ one combat scenario

        private sealed class Accum
        {
            public double sumMs, cpu, gpu, draw, setPass, batches, tris, verts, gcKB, gcCount, enemies;
            public int cpuN, gpuN, n, frames;
            public float drawMax, gcKBMax;
            public int enemiesMax, bulletsMax, pickupsMax, numbersMax, impactsMax, flashesMax, embersMax, trailsMax, lootMax;
            public int bullets, pickups;
            public int numSpawned0, numMerged0, numSkipped0, numRecycled0, effPlayed0, effSkipped0, effRecycled0, effCulled0, lootRecycled0, lootSkipped0;
            public int gc0, gc2;
            public float winStart; public int winFirst;
        }

        private IEnumerator RunScenario(BenchmarkScenario sc, string suiteName, string stamp, Action<BenchmarkResult> done)
        {
            currentName = sc.name; runProgress = 0f;
            Say("Running " + sc.name + " (" + sc.warmupSeconds.ToString("0") + " s warm-up + " + sc.durationSeconds.ToString("0") + " s)");
            rng = new System.Random(sc.seed);
            UnityEngine.Random.InitState(sc.seed);
            shotAccumulator = 0f; shotsFired = 0; enemiesSpawned = 0; playerDeaths = 0; wasDead = false;
            logInfo = logWarn = logError = 0;

            ApplyPrefs(sc, out VisualPreferences original);
            ApplyMap(sc);
            ApplyDimension(sc);
            spawnFxAccumulator = 0f;
            Debug.unityLogger.filterLogType = sc.logsEnabled ? LogType.Log : LogType.Error;
            lootAccumulator = 0f;
            StartRangeRig(sc);

            // warm-up (JIT, pools, shader variants, enemy spawn burst)
            float t = 0f;
            while (t < sc.warmupSeconds && !abortRequested)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                Drive(sc, dt, t);
                runProgress = 0f;
                yield return null;
            }
            if (abortRequested) { RestorePrefs(original); RestoreMap(); RestoreDimension(); DisposeRangeRig(); Debug.unityLogger.filterLogType = LogType.Log; yield break; }

            GC.Collect();
            yield return null;

            int capacity = Mathf.Clamp((int)(sc.durationSeconds * 400f) + 2000, 4000, 2000000);
            if (frameMs.Length < capacity) frameMs = new float[capacity];
            frameCount = 0;
            Accum a = new Accum();
            PresentationRoot pr = PresentationRoot.Instance;
            if (pr != null)
            {
                a.numSpawned0 = pr.Numbers.Spawned; a.numMerged0 = pr.Numbers.AggregatedEvents; a.numSkipped0 = pr.Numbers.SkippedOverflow; a.numRecycled0 = pr.Numbers.Recycled;
                EffectsStats e0 = pr.Effects.GetStats();
                a.effPlayed0 = e0.played; a.effSkipped0 = e0.skipped; a.effRecycled0 = e0.recycled; a.effCulled0 = e0.culledDistance + e0.culledOffscreen;
                a.lootRecycled0 = pr.Loot.Recycled; a.lootSkipped0 = pr.Loot.Skipped;
            }
            a.gc0 = GC.CollectionCount(0); a.gc2 = GC.CollectionCount(2);
            float memStart = MB(Read(usedMemory)), gcStart = MB(Read(gcMemory));
            shotsFired = 0; enemiesSpawned = 0; playerDeaths = 0; logInfo = logWarn = logError = 0;
            var windows = new List<WindowSample>();
            float tm = 0f, nextScan = 0f, windowT = 0f;
            int windowFirst = 0;
            var scanWatch = new System.Diagnostics.Stopwatch();
            double winGcKB = 0d; int winFrames = 0;

            while (tm < sc.durationSeconds && !abortRequested)
            {
                float dt = Time.unscaledDeltaTime;
                float ms = dt * 1000f;
                tm += dt; t += dt;
                Drive(sc, dt, t);

                // counts that need a scene scan: once per second; the scan's own cost is subtracted from this frame
                if (tm >= nextScan)
                {
                    nextScan = tm + 1f;
                    scanWatch.Restart();
                    a.bullets = FindObjectsByType<Bullet>().Length;
                    a.pickups = FindObjectsByType<LootPickup>().Length;
                    scanWatch.Stop();
                    ms = Mathf.Max(0f, ms - (float)scanWatch.Elapsed.TotalMilliseconds);
                    if (a.bullets > a.bulletsMax) a.bulletsMax = a.bullets;
                    if (a.pickups > a.pickupsMax) a.pickupsMax = a.pickups;
                }

                if (frameCount < frameMs.Length) frameMs[frameCount++] = ms; else a.n++;
                a.frames++;
                a.enemies += benchEnemies.Count;
                if (benchEnemies.Count > a.enemiesMax) a.enemiesMax = benchEnemies.Count;

                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    if (timings[0].cpuFrameTime > 0) { a.cpu += timings[0].cpuFrameTime; a.cpuN++; }
                    if (timings[0].gpuFrameTime > 0) { a.gpu += timings[0].gpuFrameTime; a.gpuN++; }
                }
                long dc = Read(drawCalls);
                if (dc >= 0) { a.draw += dc; if (dc > a.drawMax) a.drawMax = dc; }
                long sp = Read(setPassCalls); if (sp >= 0) a.setPass += sp;
                long bt = Read(batches); if (bt >= 0) a.batches += bt;
                long tr = Read(triangles); if (tr >= 0) a.tris += tr;
                long vt = Read(vertices); if (vt >= 0) a.verts += vt;
                long ga = Read(gcAllocFrame);
                if (ga >= 0) { float kb = ga / 1024f; a.gcKB += kb; winGcKB += kb; if (kb > a.gcKBMax) a.gcKBMax = kb; }
                long gn = Read(gcAllocCount); if (gn >= 0) a.gcCount += gn;
                winFrames++;

                if (pr != null && (a.frames % 5) == 0)
                {
                    int na = pr.Numbers.ActiveCount; if (na > a.numbersMax) a.numbersMax = na;
                    EffectsStats es = pr.Effects.GetStats();
                    if (es.activeImpacts > a.impactsMax) a.impactsMax = es.activeImpacts;
                    if (es.activeFlashes > a.flashesMax) a.flashesMax = es.activeFlashes;
                    if (es.activeEmbers > a.embersMax) a.embersMax = es.activeEmbers;
                    if (es.activeTrails > a.trailsMax) a.trailsMax = es.activeTrails;
                    int la = pr.Loot.ActiveCount; if (la > a.lootMax) a.lootMax = la;
                }

                runProgress = Mathf.Clamp01(tm / sc.durationSeconds);

                if (sc.kind == ScenarioKind.Soak)
                {
                    windowT += dt;
                    if (windowT >= WindowSeconds)
                    {
                        windows.Add(MakeWindow(tm - windowT, windowFirst, frameCount, winGcKB, winFrames, a));
                        windowFirst = frameCount; windowT = 0f; winGcKB = 0d; winFrames = 0;
                    }
                }
                yield return null;
            }

            RestorePrefs(original);
            RestoreMap(); RestoreDimension();
            DisposeRangeRig();
            Debug.unityLogger.filterLogType = LogType.Log;
            if (abortRequested) { Say(sc.name + " aborted."); yield break; }

            BenchmarkResult r = BuildResult(sc, suiteName, stamp, a, memStart, gcStart, tm, windows);
            r.settingsSummary = BenchmarkScenarios.Describe(BenchmarkScenarios.PrefsFor(sc.prefs));
            done(r);
            Say(sc.name + ": avg " + r.avgMs.ToString("0.0") + " ms, 1% low " + r.lowFps1.ToString("0") + " FPS, p99 " + r.p99Ms.ToString("0.0") + " ms" + (r.valid ? "" : "  INVALID: " + r.invalidReason));
        }

        private WindowSample MakeWindow(float start, int first, int end, double gcKB, int frames, Accum a)
        {
            float[] tmp = new float[Mathf.Max(0, end - first)];
            Array.Copy(frameMs, first, tmp, 0, tmp.Length);
            FrameStats s = FrameStats.Compute(tmp, tmp.Length);
            return new WindowSample
            {
                startSeconds = start, avgMs = s.avg, p95Ms = s.p95, p99Ms = s.p99, maxMs = s.max,
                totalMemoryMB = MB(Read(usedMemory)), gcMemoryMB = MB(Read(gcMemory)),
                enemies = benchEnemies.Count, bullets = a.bullets, gcAllocKBPerFrame = frames > 0 ? (float)(gcKB / frames) : -1f
            };
        }

        private BenchmarkResult BuildResult(BenchmarkScenario sc, string suiteName, string stamp, Accum a, float memStart, float gcStart, float measured, List<WindowSample> windows)
        {
            FrameStats fs = FrameStats.Compute(frameMs, frameCount);
            int n = Mathf.Max(1, a.frames);
            PresentationRoot pr = PresentationRoot.Instance;
            var r = NewResult(sc.name, suiteName, sc.description, stamp);
            r.warmupSeconds = sc.warmupSeconds; r.durationSeconds = sc.durationSeconds; r.measuredSeconds = measured;
            r.logsSuppressed = !sc.logsEnabled;
            r.frames = fs.count; r.droppedSamples = a.n;
            r.avgMs = fs.avg; r.medianMs = fs.median; r.p95Ms = fs.p95; r.p99Ms = fs.p99; r.maxMs = fs.max; r.minMs = fs.min;
            r.avgFps = fs.AvgFps; r.lowFps1 = fs.LowFps1; r.pctOver16_7 = fs.pctOver16_7; r.pctOver33_3 = fs.pctOver33_3; r.over50ms = fs.over50ms;
            r.cpuAvgMs = a.cpuN > 0 ? (float)(a.cpu / a.cpuN) : -1f;
            r.gpuAvgMs = a.gpuN > 0 ? (float)(a.gpu / a.gpuN) : -1f;
            bool haveDraw = Read(drawCalls) >= 0;
            r.drawCallsAvg = haveDraw ? (float)(a.draw / n) : -1f; r.drawCallsMax = haveDraw ? a.drawMax : -1f;
            r.setPassAvg = haveDraw ? (float)(a.setPass / n) : -1f; r.batchesAvg = haveDraw ? (float)(a.batches / n) : -1f;
            r.trianglesAvg = haveDraw ? (float)(a.tris / n) : -1f; r.verticesAvg = haveDraw ? (float)(a.verts / n) : -1f;
            bool haveGc = Read(gcAllocFrame) >= 0;
            r.gcAllocKBPerFrameAvg = haveGc ? (float)(a.gcKB / n) : -1f; r.gcAllocKBPerFrameMax = haveGc ? a.gcKBMax : -1f;
            r.gcAllocCountPerFrameAvg = Read(gcAllocCount) >= 0 ? (float)(a.gcCount / n) : -1f;
            r.gcCollectionsGen0 = GC.CollectionCount(0) - a.gc0; r.gcCollectionsGen2 = GC.CollectionCount(2) - a.gc2;
            r.memoryStartMB = memStart; r.memoryEndMB = MB(Read(usedMemory)); r.gcUsedStartMB = gcStart; r.gcUsedEndMB = MB(Read(gcMemory));
            r.enemiesAvg = (float)(a.enemies / n); r.enemiesMax = a.enemiesMax; r.enemiesSpawned = enemiesSpawned;
            r.bulletsMax = a.bulletsMax; r.pickupsMax = a.pickupsMax; r.shotsFired = shotsFired; r.playerDeaths = playerDeaths;
            r.numbersActiveMax = a.numbersMax; r.impactsActiveMax = a.impactsMax; r.flashesActiveMax = a.flashesMax; r.embersActiveMax = a.embersMax; r.trailsActiveMax = a.trailsMax; r.lootVisualsActiveMax = a.lootMax;
            if (pr != null)
            {
                r.numbersSpawned = pr.Numbers.Spawned - a.numSpawned0; r.numbersMerged = pr.Numbers.AggregatedEvents - a.numMerged0;
                r.numbersSkipped = pr.Numbers.SkippedOverflow - a.numSkipped0; r.numbersRecycled = pr.Numbers.Recycled - a.numRecycled0;
                EffectsStats e1 = pr.Effects.GetStats();
                r.effectsPlayed = e1.played - a.effPlayed0; r.effectsSkipped = e1.skipped - a.effSkipped0; r.effectsRecycled = e1.recycled - a.effRecycled0;
                r.effectsCulled = e1.culledDistance + e1.culledOffscreen - a.effCulled0;
                r.lootVisualsRecycled = pr.Loot.Recycled - a.lootRecycled0; r.lootVisualsSkipped = pr.Loot.Skipped - a.lootSkipped0;
            }
            r.logMessages = logInfo; r.logWarnings = logWarn; r.logErrors = logError;
            r.windows = windows;

            if (a.n > 0) { r.valid = false; r.invalidReason = "frame buffer was full; " + a.n + " frames were not recorded"; }
            else if (playerDeaths > 0) { r.valid = false; r.invalidReason = "the player died " + playerDeaths + " time(s) during the run (enemies overran the player); numbers are still real but the scenario was not held constant"; }
            else if (sc.enemies > 0 && r.enemiesAvg < sc.enemies * 0.5f) { r.valid = false; r.invalidReason = "enemy count stayed below half of the target"; }
            if (r.logErrors > 0) r.checks.Add("WARNING: " + r.logErrors + " error message(s) were logged during the run. Check the Console.");
            return r;
        }

        private BenchmarkResult NewResult(string scenario, string suite, string description, string stamp)
        {
            var r = new BenchmarkResult();
            r.id = stamp + "_" + scenario;
            r.scenario = scenario; r.suite = suite; r.description = description;
            r.timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            r.unityVersion = Application.unityVersion;
            r.isEditor = Application.isEditor; r.isDevelopmentBuild = Debug.isDebugBuild;
            r.runtimeKind = Application.isEditor ? "Editor" : "Development build";
            r.gpu = SystemInfo.graphicsDeviceName; r.gpuMemoryMB = SystemInfo.graphicsMemorySize;
            r.cpu = SystemInfo.processorType; r.cpuThreads = SystemInfo.processorCount; r.ramMB = SystemInfo.systemMemorySize;
            r.resolution = Screen.width + "x" + Screen.height;
            r.qualityLevel = QualitySettings.names[QualitySettings.GetQualityLevel()];
            r.vSyncCount = QualitySettings.vSyncCount; r.targetFrameRate = Application.targetFrameRate;
            r.settingsSummary = BenchmarkScenarios.Describe(BenchmarkScenarios.PrefsFor(PrefsVariant.Defaults));
            return r;
        }

        // ------------------------------------------------------------------ cleanup / scene reload scenario

        private int CountPresentationRoots() { int c = 0; foreach (PresentationRoot p in FindObjectsByType<PresentationRoot>()) if (p != null) c++; return c; }

        private string PresentationCounts()
        {
            PresentationRoot pr = PresentationRoot.Instance;
            if (pr == null) return "no presentation services";
            EffectsStats s = pr.Effects.GetStats();
            return "numbers " + pr.Numbers.ActiveCount + ", flashes " + s.activeFlashes + ", impacts " + s.activeImpacts + ", deaths " + s.activeDeaths + ", embers " + s.activeEmbers + ", trails " + s.activeTrails + ", loot visuals " + pr.Loot.ActiveCount;
        }

        private bool PresentationEmpty()
        {
            PresentationRoot pr = PresentationRoot.Instance;
            if (pr == null) return false;
            EffectsStats s = pr.Effects.GetStats();
            return pr.Numbers.ActiveCount == 0 && s.activeFlashes == 0 && s.activeImpacts == 0 && s.activeDeaths == 0 && s.activeEmbers == 0 && s.activeTrails == 0 && pr.Loot.ActiveCount == 0;
        }

        private IEnumerator RunCleanup(BenchmarkScenario sc, string suiteName, string stamp, Action<BenchmarkResult> done)
        {
            currentName = sc.name; runProgress = 0f;
            var r = NewResult(sc.name, suiteName, sc.description, stamp);
            r.durationSeconds = sc.durationSeconds; r.logsSuppressed = true;
            Say("Cleanup check: load for " + sc.durationSeconds.ToString("0") + " s, remove everything, check pools, then reload the scene 3 times.");
            rng = new System.Random(sc.seed); UnityEngine.Random.InitState(sc.seed);
            logInfo = logWarn = logError = 0; shotsFired = 0; enemiesSpawned = 0; playerDeaths = 0; shotAccumulator = 0f;
            Debug.unityLogger.filterLogType = LogType.Error;

            GC.Collect(); yield return null;
            float memBefore = MB(Read(usedMemory));
            r.checks.Add("Before: " + PresentationCounts() + ", memory " + memBefore.ToString("0.0") + " MB");

            // 1) load
            float t = 0f;
            while (t < sc.durationSeconds && !abortRequested) { float dt = Time.unscaledDeltaTime; t += dt; Drive(sc, dt, t); runProgress = 0.25f * t / sc.durationSeconds; yield return null; }
            r.checks.Add("Under load: " + PresentationCounts());

            // 2) stop firing, remove enemies, bullets and pickups (they are destroyed, not killed), wait for effects to expire
            sc = sc.Clone(sc.name, sc.description); sc.enemies = 0; sc.shotsPerSecond = 0f; sc.equippedTrigger = false;
            weapon.DevForceTrigger = false;
            ClearEnemies(false);
            foreach (Bullet b in FindObjectsByType<Bullet>()) Destroy(b.gameObject);
            foreach (LootPickup p in FindObjectsByType<LootPickup>()) Destroy(p.gameObject);
            for (float w = 0f; w < 6f && !abortRequested; w += Time.unscaledDeltaTime) { runProgress = 0.4f; yield return null; }
            bool empty = PresentationEmpty();
            r.checks.Add((empty ? "PASS" : "FAIL") + ": presentation pools empty 6 s after everything was removed (" + PresentationCounts() + ")");
            int bulletsLeft = FindObjectsByType<Bullet>().Length;
            r.checks.Add((bulletsLeft == 0 ? "PASS" : "FAIL") + ": no bullets left (" + bulletsLeft + ")");
            GC.Collect(); yield return null;
            float memAfter = MB(Read(usedMemory));
            r.checks.Add("Memory after cleanup and GC.Collect: " + memAfter.ToString("0.0") + " MB (before: " + memBefore.ToString("0.0") + " MB; informational: pools stay allocated by design)");

            // 3) reload the scene three times
            bool allOk = empty && bulletsLeft == 0;
            VisualPreferences prefsBefore = VisualPreferencesStore.Current;
            for (int i = 1; i <= 3 && !abortRequested; i++)
            {
                runProgress = 0.5f + i * 0.15f;
                Scene scene = SceneManager.GetActiveScene();
                SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : 0);
                float wait = 0f;
                player = null;
                while (wait < 10f && player == null) { yield return null; wait += Time.unscaledDeltaTime; player = FindAnyObjectByType<PlayerController>(); }
                for (float w = 0f; w < 1.5f; w += Time.unscaledDeltaTime) yield return null;
                GameSaveController save = FindAnyObjectByType<GameSaveController>();
                if (save != null) save.BlockSavingForThisSession("Benchmark session");
                weapon = FindAnyObjectByType<WeaponController>(); spawner = FindAnyObjectByType<EnemySpawner>();
                if (spawner != null) spawner.enabled = false;
                if (player != null) player.BlockInput();
                benchEnemies.Clear();
                foreach (EnemyController e in FindObjectsByType<EnemyController>()) Destroy(e.gameObject);
                yield return null;
                GC.Collect(); yield return null;
                int roots = CountPresentationRoots();
                int overlays = 0; foreach (UnityEngine.UIElements.UIDocument d in FindObjectsByType<UnityEngine.UIElements.UIDocument>()) if (d != null && d.gameObject.name == "DamageNumbersUI") overlays++;
                bool ok = player != null && roots == 1 && overlays <= 1 && PresentationEmpty() && VisualPreferencesStore.Current == prefsBefore;
                allOk &= ok;
                r.checks.Add((ok ? "PASS" : "FAIL") + ": reload " + i + ": player found " + (player != null) + ", presentation services " + roots + " (expected 1), damage number overlays " + overlays + " (expected <= 1), pools empty " + PresentationEmpty() + ", memory " + MB(Read(usedMemory)).ToString("0.0") + " MB");
            }
            if (player != null) { player.UnblockInput(); }
            if (logError > 0) { allOk = false; r.checks.Add("FAIL: " + logError + " error message(s) were logged during this check. See the Console."); }
            r.checks.Add(allOk ? "RESULT: all cleanup checks passed" : "RESULT: at least one cleanup check FAILED");
            r.valid = allOk; if (!allOk) r.invalidReason = "a cleanup check failed (see Checks)";
            r.logErrors = logError; r.logWarnings = logWarn; r.logMessages = logInfo;
            r.memoryStartMB = memBefore; r.memoryEndMB = MB(Read(usedMemory));
            r.shotsFired = shotsFired; r.enemiesSpawned = enemiesSpawned;
            Debug.unityLogger.filterLogType = LogType.Log;
            done(r);
            Say("Cleanup check: " + (allOk ? "all checks passed" : "FAILED, see report"));
        }

        // ------------------------------------------------------------------ regression

        private BenchmarkResult RunRegression(string suiteName, string stamp)
        {
            var r = NewResult("Regression", suiteName, "All existing self-tests.", stamp);
            RegressionSuite.Run(out string report, out bool ok);
            foreach (string line in report.Split('\n')) if (line.Trim().Length > 0) r.checks.Add(line.Trim());
            r.valid = ok; if (!ok) r.invalidReason = "at least one self-test failed";
            Say("Regression: " + (ok ? "all self-tests passed" : "FAILURES, see report"));
            return r;
        }

        // ------------------------------------------------------------------ files

        private void Save(BenchmarkResult r, string folder, string stamp, bool withCsv)
        {
            try
            {
                string comparison = null;
                BenchmarkResult prev = BenchmarkStorage.FindPrevious(folder, r);
                if (prev != null) comparison = BenchmarkReport.Compare(prev, r);
                string baseName = stamp + "_" + SafeName(r.scenario);
                File.WriteAllText(Path.Combine(folder, baseName + ".json"), JsonUtility.ToJson(r, true));
                File.WriteAllText(Path.Combine(folder, baseName + ".md"), BenchmarkReport.ToMarkdown(r, comparison));
                if (withCsv && frameCount > 0 && r.frames > 0)
                {
                    var sb = new StringBuilder(r.frames * 8);
                    sb.Append("frame,frame_ms\n");
                    for (int i = 0; i < r.frames && i < frameMs.Length; i++) sb.Append(i).Append(',').Append(frameMs[i].ToString("0.000", CultureInfo.InvariantCulture)).Append('\n');
                    File.WriteAllText(Path.Combine(folder, baseName + ".csv"), sb.ToString());
                }
            }
            catch (Exception e) { Say("Could not write the report: " + e.Message); }
        }

        private void WriteSuiteSummary(BenchmarkSuite suite, List<BenchmarkResult> results, string folder, string stamp)
        {
            try
            {
                var md = new StringBuilder();
                md.Append("# Benchmark suite: ").Append(suite.name).Append("\n\nMEASURED ").Append(stamp).Append(" | ").Append(results[0].runtimeKind).Append(" | ").Append(results[0].gpu).Append(" | ").Append(results[0].resolution).Append("\n\n");
                md.Append("| Scenario | valid | avg ms | p95 ms | p99 ms | max ms | 1% low FPS | CPU ms | GPU ms | draw calls | GC KB/frame | memory MB | enemies | shots |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|---|\n");
                foreach (BenchmarkResult r in results)
                {
                    if (r.frames == 0) { md.Append("| ").Append(r.scenario).Append(" | ").Append(r.valid ? "yes" : "NO").Append(" | (checks only, see its report) |||||||||||\n"); continue; }
                    md.Append("| ").Append(r.scenario).Append(" | ").Append(r.valid ? "yes" : "NO").Append(" | ").Append(BenchmarkReport.F(r.avgMs)).Append(" | ").Append(BenchmarkReport.F(r.p95Ms)).Append(" | ").Append(BenchmarkReport.F(r.p99Ms)).Append(" | ")
                      .Append(BenchmarkReport.F(r.maxMs)).Append(" | ").Append(BenchmarkReport.F(r.lowFps1, "0")).Append(" | ").Append(BenchmarkReport.F(r.cpuAvgMs)).Append(" | ").Append(BenchmarkReport.F(r.gpuAvgMs)).Append(" | ")
                      .Append(BenchmarkReport.F(r.drawCallsAvg, "0")).Append(" | ").Append(BenchmarkReport.F(r.gcAllocKBPerFrameAvg)).Append(" | ").Append(BenchmarkReport.F(r.memoryEndMB, "0")).Append(" | ").Append(r.enemiesMax).Append(" | ").Append(r.shotsFired).Append(" |\n");
                }
                md.Append("\nTarget check (1080p, 60 FPS): a run is smooth at 60 FPS when p99 <= 16.7 ms. This table only shows what was measured; it does not predict other hardware.\n");
                File.WriteAllText(Path.Combine(folder, stamp + "_suite_" + SafeName(suite.name) + ".md"), md.ToString());
            }
            catch (Exception e) { Say("Could not write the suite summary: " + e.Message); }
        }

        private static string SafeName(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '-');
            return sb.ToString();
        }
    }

    /// <summary>Reads earlier results so a new run can be compared with the previous like-for-like run.</summary>
    public static class BenchmarkStorage
    {
        public static BenchmarkResult Load(string path)
        {
            try { return JsonUtility.FromJson<BenchmarkResult>(File.ReadAllText(path)); }
            catch (Exception) { return null; }
        }

        /// <summary>The newest earlier result with the same scenario, runtime kind, GPU and resolution (valid runs only).</summary>
        public static BenchmarkResult FindPrevious(string folder, BenchmarkResult current)
        {
            if (!Directory.Exists(folder)) return null;
            string[] files = Directory.GetFiles(folder, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = files.Length - 1; i >= 0; i--)
            {
                BenchmarkResult c = Load(files[i]);
                if (c == null || c.id == current.id || !c.valid || c.frames == 0) continue;
                if (c.scenario != current.scenario || c.runtimeKind != current.runtimeKind || c.gpu != current.gpu || c.resolution != current.resolution) continue;
                return c;
            }
            return null;
        }
    }
}
#endif
