using System.Collections.Generic;
#if UNITY_EDITOR || DEBUG
using System.IO;
using System.Text;
using InfinityForge.Progression;
using InfinityForge.Saving;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.World
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 8). Ctrl+F4 opens a panel to unlock and travel between arenas, set population and upgrade ranks, spawn species and classifications, start bosses,
    /// grant arena mastery, inspect the live arena, run the world self-test and the balancing report, and run population benchmarks. Editor and debug builds only.
    /// Any button that CHANGES world state first switches saving off for the rest of the session, so test changes can never reach a real save.
    /// </summary>
    public sealed class WorldDevTools : MonoBehaviour
    {
        private bool open, blocked;
        private int tab;
        private Vector2 scroll;
        private string text = "";
        private string status = "Saving is NOT blocked yet. Any button that changes the world blocks saving until you restart.";
        private static readonly string[] Tabs = { "Arenas", "Spawn", "Progress", "Inspect", "Reports" };
        private int speciesIndex, classIndex;
        private readonly int[] benchSizes = { 10, 25, 50, 100, 250, 350, 500, 1000 };
        private int savedLimit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<WorldDevTools>() != null) return;
            var go = new GameObject("WorldDevTools");
            DontDestroyOnLoad(go);
            go.AddComponent<WorldDevTools>();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
            if (ctrl && k.f4Key.wasPressedThisFrame) open = !open;
        }

        private void Block(string why)
        {
            if (blocked) return;
            GameSaveController save = FindAnyObjectByType<GameSaveController>();
            if (save != null) save.BlockSavingForThisSession("World dev tools: " + why);
            blocked = true;
            status = "SAVING IS BLOCKED for this session (dev tools changed the world). Restart to play normally.";
        }

        private void OnGUI()
        {
            if (!open) return;
            GUILayout.BeginArea(new Rect(20, 20, 700, Screen.height - 40), GUI.skin.box);
            GUILayout.Label("PHASE 8 WORLD DEV TOOLS (Ctrl+F4 closes)   " + status);
            tab = GUILayout.Toolbar(tab, Tabs);
            scroll = GUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: ArenasTab(); break;
                case 1: SpawnTab(); break;
                case 2: ProgressTab(); break;
                case 3: InspectTab(); break;
                case 4: ReportsTab(); break;
            }
            if (!string.IsNullOrEmpty(text)) GUILayout.TextArea(text, GUILayout.ExpandHeight(true));
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private int devDimension;

        private void ArenasTab()
        {
            ArenaDirector d = ArenaDirector.Instance;
            GUILayout.Label("Current: " + WorldRuntime.CurrentArena.name);
            var dimNames = new List<string>(); foreach (DimensionData dd in WorldCatalog.Dimensions) dimNames.Add(dd.name);
            devDimension = Mathf.Clamp(GUILayout.SelectionGrid(devDimension, dimNames.ToArray(), 4), 0, dimNames.Count - 1);
            string devDimId = WorldCatalog.Dimensions[devDimension].id;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Unlock all arenas in this dimension")) { Block("unlock dimension"); foreach (ArenaData a in WorldCatalog.ArenasOf(devDimId)) WorldRuntime.Progress(a.id).unlocked = true; WorldRuntime.RaiseChanged(); }
            if (GUILayout.Button("Unlock every arena (all dimensions)")) { Block("unlock everything"); foreach (ArenaData a in WorldCatalog.Arenas) WorldRuntime.Progress(a.id).unlocked = true; WorldRuntime.RaiseChanged(); }
            GUILayout.EndHorizontal();
            foreach (ArenaData a in WorldCatalog.ArenasOf(devDimId))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label((a.index + 1) + ". " + a.name + (WorldRuntime.IsUnlocked(a.id) ? "" : " (locked)"), GUILayout.Width(230));
                if (GUILayout.Button("Unlock", GUILayout.Width(60))) { Block("unlock"); WorldRuntime.Progress(a.id).unlocked = true; WorldRuntime.RaiseChanged(); }
                if (GUILayout.Button("Travel", GUILayout.Width(60)) && d != null) { d.RequestTravel(a.id, true, out string m); if (m != null) text = m; }
                GUILayout.EndHorizontal();
            }
            ArenaData cur = WorldRuntime.CurrentArena;
            GUILayout.Label("Population (current arena): capacity " + WorldRuntime.Capacity(cur) + ", selected " + WorldRuntime.SelectedPopulation(cur));
            GUILayout.BeginHorizontal();
            foreach (int n in new[] { 1, 10, 25, 50, 100, 200 }) if (GUILayout.Button(n.ToString())) { Block("population"); WorldRuntime.Progress(cur.id).upgrades[UpgradeIds.Population] = Mathf.Max(WorldRuntime.UpgradeRank(cur.id, UpgradeIds.Population), Mathf.CeilToInt((n - cur.startPopulation) / 5f)); WorldRuntime.SetSelectedPopulation(cur, n); }
            GUILayout.EndHorizontal();
            GUILayout.Label("Upgrade ranks (current arena): +1 / max");
            foreach (UpgradeDef def in ArenaRules.Upgrades)
            {
                GUILayout.BeginHorizontal();
                int rank = WorldRuntime.UpgradeRank(cur.id, def.id), max = ArenaRules.MaxRanks(def, cur);
                GUILayout.Label(def.name + " " + rank + "/" + max, GUILayout.Width(230));
                if (GUILayout.Button("+1", GUILayout.Width(40))) { Block("upgrade rank"); WorldRuntime.Progress(cur.id).upgrades[def.id] = Mathf.Min(max, rank + 1); WorldRuntime.RaiseChanged(); }
                if (GUILayout.Button("Max", GUILayout.Width(50))) { Block("upgrade rank"); WorldRuntime.Progress(cur.id).upgrades[def.id] = max; WorldRuntime.RaiseChanged(); }
                if (GUILayout.Button("Reset", GUILayout.Width(50))) { Block("upgrade rank"); WorldRuntime.Progress(cur.id).upgrades[def.id] = 0; WorldRuntime.RaiseChanged(); }
                GUILayout.EndHorizontal();
            }
        }

        private void SpawnTab()
        {
            ArenaDirector d = ArenaDirector.Instance;
            if (d == null || !d.Ready) { GUILayout.Label("The arena director is not ready."); return; }
            string[] species = { "Swarmer", "Skitter", "Spitter", "Brute", "Elder", "Colossus" };
            string[] classes = { "Normal", "Elite", "Rare", "Miniboss" };
            speciesIndex = GUILayout.Toolbar(speciesIndex, species);
            classIndex = GUILayout.Toolbar(classIndex, classes);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn 1 near player")) Spawn(d, 1);
            if (GUILayout.Button("Spawn 10")) Spawn(d, 10);
            if (GUILayout.Button("Remove all (no rewards)")) { Block("removed enemies"); d.DevRemoveAll(); }
            GUILayout.EndHorizontal();
            GUILayout.Label("Bosses");
            foreach (BossData b in BossCatalog.All)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(b.name + (d.ActiveArena != null && d.ActiveArena.id == b.arenaId ? "" : " (other arena)"), GUILayout.Width(250));
                if (GUILayout.Button("Start here (ignores kills)", GUILayout.Width(180)) && d.ActiveArena != null && d.ActiveArena.id == b.arenaId) { Block("boss"); d.DevStartBossRegardlessOfKills(b); }
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Abandon boss")) d.AbandonBoss();
        }

        private void Spawn(ArenaDirector d, int count)
        {
            Block("spawned enemies");
            Classification cls = classIndex == 0 ? Classification.Normal : classIndex == 1 ? Classification.Elite : classIndex == 2 ? Classification.Rare : Classification.Miniboss;
            Transform p = FindAnyObjectByType<InfinityForge.Player.PlayerController>().transform;
            for (int i = 0; i < count; i++)
            {
                Vector2 o = Random.insideUnitCircle.normalized * Random.Range(8f, 14f);
                d.DevSpawn((SpeciesId)speciesIndex, cls, d.ClampToArena(p.position + new Vector3(o.x, 0f, o.y)));
            }
        }

        private void ProgressTab()
        {
            ArenaData cur = WorldRuntime.CurrentArena;
            GUILayout.Label("Mastery here: level " + WorldRuntime.MasteryLevel(cur.id) + ", XP " + WorldRuntime.Progress(cur.id).masteryXp.ToString("0"));
            GUILayout.BeginHorizontal();
            foreach (double amt in new[] { 100d, 10000d, 1000000d }) if (GUILayout.Button("+" + amt.ToString("0") + " mastery XP")) { Block("mastery"); WorldRuntime.AddMasteryXp(cur, amt); }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Reset this arena's boss first-clear (to test first-clear rewards)")) { Block("boss reset"); if (cur.bossId != null) { BossProgress b = WorldRuntime.BossState(cur.bossId); b.completions = 0; b.firstClearGranted = false; b.bestSeconds = 0d; WorldRuntime.RaiseChanged(); } }
            if (GUILayout.Button("Reset ALL world state (back to a fresh start)")) { Block("world reset"); WorldRuntime.Reset(); WorldRuntime.RaiseChanged(); }
            GUILayout.Label("Early / mid / late builds: use the Phase 7 panel (Ctrl+F3) to set character level and skills, then unlock arenas here.");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Early (unlock 1-2)")) { Block("build"); SetUnlocked(2); }
            if (GUILayout.Button("Mid (unlock 1-5)")) { Block("build"); SetUnlocked(5); }
            if (GUILayout.Button("Late (unlock 1-8)")) { Block("build"); SetUnlocked(8); }
            GUILayout.EndHorizontal();
        }

        private void SetUnlocked(int count) { foreach (ArenaData a in WorldCatalog.Arenas) WorldRuntime.Progress(a.id).unlocked = a.index < count; WorldRuntime.Progress(WorldCatalog.FirstArenaId).unlocked = true; WorldRuntime.RaiseChanged(); }

        private void InspectTab()
        {
            ArenaDirector d = ArenaDirector.Instance;
            if (d == null || !d.Ready || d.ActiveArena == null) { GUILayout.Label("No live arena."); return; }
            var sb = new StringBuilder();
            sb.AppendLine("Arena: " + d.ActiveArena.name + "  environment built: " + ArenaEnvironmentBuilder.BuiltArenaId + " (" + ArenaEnvironmentBuilder.LastPieceCount + " pieces, " + ArenaEnvironmentBuilder.LastSiteCount + " sites)");
            sb.AppendLine("Selected " + d.SelectedPopulation + "  alive (normal budget) " + d.AliveNormalBudget + "  pending " + d.PendingRespawns + "  banked " + d.BankedRespawns + "  total objects " + d.AliveTotal);
            sb.AppendLine("Elites " + d.AliveElites + "  rares " + d.AliveRares + "  minibosses " + d.AliveMinibosses + "  summons " + d.AliveSummons);
            sb.AppendLine("Projectiles " + d.ProjectileCount + " (dropped " + (d.Fx != null ? d.Fx.DroppedProjectiles : 0) + ")  telegraphs " + (d.Fx != null ? d.Fx.ActiveTelegraphs : 0) + " (dropped " + (d.Fx != null ? d.Fx.DroppedTelegraphs : 0) + ")");
            if (d.Nav != null) sb.AppendLine("Nav grid " + d.Nav.width + "x" + d.Nav.height + " cells, blocked " + d.Nav.BlockedCount + ", flow version " + d.Nav.Version);
            sb.AppendLine("Spawned in this arena " + d.SpawnedThisArena + "  failed placement attempts " + d.FailedSpawnAttempts);
            sb.AppendLine("Respawn delay " + WorldRuntime.RespawnSeconds(d.ActiveArena).ToString("0.00") + " s");
            if (d.BossEncounterActive) sb.AppendLine("Boss: " + d.ActiveBossData.name + " phase " + d.ActiveBoss.BossLogic.PhaseNumber + "/" + d.ActiveBoss.BossLogic.PhaseCount + " health " + d.ActiveBoss.Health.Health.Current.ToString("0") + "/" + d.ActiveBoss.MaxHealth.ToString("0") + " shield " + d.ActiveBoss.BossLogic.ShieldActive + " vulnerable " + d.ActiveBoss.BossLogic.VulnerableActive);
            sb.AppendLine("Session rates: " + (d.Window.HasEnoughData ? d.Window.KillsPerMinute.ToString("0.#") + " kills/min, " + d.Window.MoneyPerMinute.ToString("0") + " money/min" : "insufficient data"));
            GUILayout.TextArea(sb.ToString());
        }

        private void ReportsTab()
        {
            if (GUILayout.Button("Self-test (Phase 8)")) { WorldSelfTest.Run(out string r); text = r; }
            if (GUILayout.Button("Write Phase 8 balancing report")) text = WorldSimulator.WriteReports();
            GUILayout.Label("Population benchmark: sets the selected population (dev override, raises the technical limit while on). NOT a support claim.");
            GUILayout.BeginHorizontal();
            foreach (int n in benchSizes) if (GUILayout.Button(n.ToString())) { Block("population benchmark"); if (savedLimit == 0) savedLimit = WorldTuning.TechnicalPopulationLimit; WorldTuning.TechnicalPopulationLimit = Mathf.Max(savedLimit, 1000); WorldRuntime.DevPopulationOverride = n; text = "Population override " + n + ". Watch Ctrl+F1/F-key overlays and record results in Docs/PHASE8_TESTS.md. Press Off to restore."; }
            if (GUILayout.Button("Off")) { WorldRuntime.DevPopulationOverride = 0; if (savedLimit != 0) { WorldTuning.TechnicalPopulationLimit = savedLimit; savedLimit = 0; } text = "Population override off."; }
            GUILayout.EndHorizontal();
        }
    }
}
#endif
