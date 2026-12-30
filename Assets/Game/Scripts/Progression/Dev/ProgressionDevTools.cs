#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.IO;
using System.Text;
using InfinityForge.Saving;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Progression
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 7). Ctrl+F3 opens a panel to grant XP and points, set levels, inspect stat sources, view rarity odds, run the self-test and
    /// write the balancing reports. Editor and debug builds only; it does not exist in release builds.
    /// Any button that CHANGES progression first switches saving off for the rest of the session (BlockSavingForThisSession), so test grants can never reach a real save.
    /// The only way back to a normal session is restarting the game.
    /// </summary>
    public sealed partial class ProgressionDevTools : MonoBehaviour
    {
        private bool open;
        private Vector2 scroll;
        private string text = "";
        private string statusLine = "Saving is NOT blocked yet. Any grant button blocks saving until you restart.";
        private bool blocked;
        private int tab;
        private static readonly string[] Tabs = { "Grant", "Stats", "Rarity", "Reports" };
        private StatId inspect = StatId.WeaponDamage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<ProgressionDevTools>() != null) return;
            var go = new GameObject("ProgressionDevTools");
            DontDestroyOnLoad(go);
            go.AddComponent<ProgressionDevTools>();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
            if (ctrl && k.f3Key.wasPressedThisFrame) open = !open;
        }

        private void Block(string why)
        {
            if (blocked) return;
            GameSaveController save = FindAnyObjectByType<GameSaveController>();
            if (save != null) save.BlockSavingForThisSession("Progression dev tools: " + why);
            blocked = true;
            statusLine = "SAVING IS BLOCKED for this session (dev tools changed progression). Restart to play normally.";
        }

        private void OnGUI()
        {
            if (!open) return;
            GUILayout.BeginArea(new Rect(20, 20, 640, Screen.height - 40), GUI.skin.box);
            GUILayout.Label("PHASE 7 PROGRESSION DEV TOOLS (Ctrl+F3 closes)   " + statusLine);
            tab = GUILayout.Toolbar(tab, Tabs);
            scroll = GUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: GrantTab(); break;
                case 1: StatsTab(); break;
                case 2: RarityTab(); break;
                case 3: ReportsTab(); break;
            }
            if (!string.IsNullOrEmpty(text)) GUILayout.TextArea(text, GUILayout.ExpandHeight(true));
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void GrantTab()
        {
            CharacterLevel level = ProgressionRuntime.Level;
            GUILayout.Label(level == null ? "Not bound yet (enter the arena first)." : $"Character level {level.Level}, total XP {level.TotalXp}. Unspent attribute points {ProgressionRuntime.Attributes.UnspentConfirmed}, talent points {ProgressionRuntime.Talents.AvailableConfirmed}.");
            if (level == null) return;
            GUILayout.BeginHorizontal();
            foreach (int target in new[] { 10, 25, 50, 75, 100, 120 })
                if (GUILayout.Button("Level " + target)) SetLevel(target);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            foreach (long xp in new[] { 1000L, 100000L, 10000000L })
                if (GUILayout.Button("+" + xp + " XP")) { Block("granted XP"); level.AddXp(xp); }
            GUILayout.EndHorizontal();
            GUILayout.Label("Skills");
            GUILayout.BeginHorizontal();
            foreach (int target in new[] { 5, 20, 50, 100, 120 })
                if (GUILayout.Button("All active skills L" + target)) { Block("set skill levels"); foreach (SkillDefinition d in SkillCatalog.All) if (d.Active) ProgressionRuntime.Skills.SetLevel(d.Id, target); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Grant 1000 XP to every active skill")) { Block("granted skill XP"); foreach (SkillDefinition d in SkillCatalog.All) if (d.Active) ProgressionRuntime.Skills.AddXp(d.Id, 1000d); }
            if (GUILayout.Button("Reset skills")) { Block("reset skills"); ProgressionRuntime.Skills.ResetAll(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset attributes (free)")) { Block("reset attributes"); ProgressionRuntime.Attributes.ResetAllocated(); }
            if (GUILayout.Button("Reset talents (free)")) { Block("reset talents"); ProgressionRuntime.Talents.ResetAll(); }
            GUILayout.EndHorizontal();
            GUILayout.Label("Points are derived from the character level, so grant levels, not points. Allocating points is done on the Character and Talents pages.");
            GUILayout.Label($"Respec cost now: attributes {NumberFormatter.Format(ProgressionRuntime.AttributeRespecCost)}, talents {NumberFormatter.Format(ProgressionRuntime.TalentRespecCost)}.");
        }

        private void SetLevel(int target)
        {
            CharacterLevel level = ProgressionRuntime.Level;
            if (level == null) return;
            Block("set character level");
            long xp = ProgressionRuntime.XpCurve.CumulativeXp(target);
            if (xp > level.TotalXp) level.SetTotalXp(xp);   // never lowers XP; use a fresh save to go lower
            statusLine += "  (levels are only raised, never lowered)";
        }

        private void StatsTab()
        {
            GUILayout.BeginHorizontal();
            foreach (StatId id in (StatId[])System.Enum.GetValues(typeof(StatId)))
                if (GUILayout.Button(StatInfo.Name(id))) { inspect = id; text = Inspect(id); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("All stats")) text = AllStats();
            if (GUILayout.Button("Crit test (100k rolls)")) text = CritTest();
            if (GUILayout.Button("Defense test")) text = DefenseTest();
            if (GUILayout.Button("Regen info")) text = RegenInfo();
            GUILayout.EndHorizontal();
        }

        private void RarityTab()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Current odds")) text = RarityText(new[] { ProgressionRuntime.RarityBonus });
            if (GUILayout.Button("Example odds")) text = RarityText(new[] { 0d, 0.1d, 0.5d, 1d, 3d, 5.95d, 20d, 1000d });
            GUILayout.EndHorizontal();
        }

        private void ReportsTab()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Self-test (Phase 7)")) { ProgressionSelfTest.Run(out string r); text = r; }
            if (GUILayout.Button("Save migration self-test")) { SaveMigrationSelfTest.Run(out string r); text = r; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Balancing report")) { text = ProgressionSimulator.BuildReport(); WriteReport("Phase7_BalancingReport.txt", text); }
            if (GUILayout.Button("Arena farming simulator")) { text = ProgressionSimulator.ArenaReport(); WriteReport("Phase7_ArenaSimulator.txt", text); }
            GUILayout.EndHorizontal();
            GUILayout.Label("Reports are calculated from assumptions, not measured gameplay. They are written next to the other dev captures (outside Git).");
        }

        private void WriteReport(string name, string content)
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "ProgressionReports");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, name);
                File.WriteAllText(path, content);
                statusLine = "Report written: " + path;
                Debug.Log("Progression report written: " + path);
            }
            catch (System.Exception e) { statusLine = "Could not write the report: " + e.Message; }
        }

        private static string Inspect(StatId id)
        {
            StatEngine e = ProgressionRuntime.Stats;
            var sb = new StringBuilder();
            sb.AppendLine($"{StatInfo.Name(id)} = {StatInfo.Format(id, e.Get(id))}{(e.IsCapped(id) ? "   (CAPPED / diminishing)" : "")}");
            var lines = new List<BonusLine>();
            e.GetSources(id, -1, lines);
            foreach (BonusLine l in lines) sb.AppendLine($"  {l.source,-14} {l.name,-30} {l.kind,-10} {l.value:0.####}");
            return sb.ToString();
        }

        private static string AllStats()
        {
            var sb = new StringBuilder();
            foreach (StatId id in (StatId[])System.Enum.GetValues(typeof(StatId))) sb.Append(Inspect(id));
            return sb.ToString();
        }

        private static string CritTest()
        {
            StatEngine e = ProgressionRuntime.Stats;
            double chance = e.Get(StatId.CritChance), mult = e.Get(StatId.CritDamage);
            var rng = new System.Random(12345);
            int crits = 0; const int n = 100000;
            for (int i = 0; i < n; i++) if (StatMath.RollCrit(chance, rng.NextDouble())) crits++;
            return $"Crit chance {chance:P2}, multiplier x{mult:0.00}. {n} synthetic rolls: {crits} crits ({crits / (double)n:P2}). Expected damage factor {StatMath.ExpectedCritFactor(chance, mult):0.000}.\nThis uses a private random generator; it changes nothing in the game.";
        }

        private static string DefenseTest()
        {
            ProgressionBalance b = ProgressionRuntime.Balance;
            double def = ProgressionRuntime.Stats.Get(StatId.Defense), hp = ProgressionRuntime.Stats.Get(StatId.MaxHealth);
            double dr = StatMath.DamageReduction(def, b.defenseConstant, b.maxDamageReduction);
            var sb = new StringBuilder($"Defense rating {def:0.#}, reduction {dr:P1}, max health {hp:0}, effective health {StatMath.EffectiveHealth(hp, dr):0}.\n");
            foreach (double hit in new[] { 5d, 50d, 500d, 5000d }) sb.AppendLine($"  a {hit} hit becomes {StatMath.MitigatedDamage(hit, dr):0.##}");
            return sb.ToString();
        }

        private static string RegenInfo()
        {
            StatEngine e = ProgressionRuntime.Stats;
            double regen = e.Get(StatId.HealthRegen), hp = e.Get(StatId.MaxHealth);
            return $"Regeneration {regen:0.##} health/s of {hp:0} max ({regen / System.Math.Max(1d, hp):P2} per second). Regeneration only runs while the player is alive and the game is not paused; changing attributes does not heal.";
        }

        private static string RarityText(IEnumerable<double> bonuses)
        {
            var sb = new StringBuilder("Rarity odds (formula w x (1+Beff)^rank, normalised). Drop chance is NOT changed by Luck.\n");
            string[] names = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };
            foreach (double b in bonuses)
            {
                double[] p = ProgressionRuntime.RarityProbabilities(b);
                sb.Append($"B={b:0.##}: ");
                for (int i = 0; i < p.Length; i++) sb.Append($"{names[i]} {p[i] * 100d:0.####}%  ");
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
#endif
