#if UNITY_EDITOR || DEBUG
using System;
using System.Text;
using InfinityForge.Progression;
using InfinityForge.Saving;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Industry
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 9). Ctrl+F9 opens a panel to grant materials, unlock facilities, blueprints, automation and research, set enhancement ranks, simulate offline time and run the
    /// industry self-test. Editor and debug builds only. Every button that changes state first blocks saving for the rest of the session, so test changes can never reach a real save.
    /// </summary>
    public sealed class IndustryDevTools : MonoBehaviour
    {
        private bool open, blocked; private Vector2 scroll; private string text = "", amount = "1000", materialId = "iron_ore", hours = "8";
        private string status = "Saving is NOT blocked yet. Any button that changes industry state blocks saving until you restart.";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<IndustryDevTools>() != null) return;
            var go = new GameObject("IndustryDevTools"); DontDestroyOnLoad(go); go.AddComponent<IndustryDevTools>();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current; if (k == null) return;
            if ((k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed) && k.f9Key.wasPressedThisFrame) open = !open;
        }

        /// <summary>Representative industrial states for reviewing the pages. Presentation / test data only; saving is blocked for the session.</summary>
        private void Preset(int level)
        {
            Block("preset state " + level);
            var mn = IndustryRuntime.Mining; var mf = IndustryRuntime.Manufacturing; var rs = IndustryRuntime.Research;
            if (level < 0) { mn.unlocked = false; mf.unlocked = false; rs.unlocked = false; mn.ops.Clear(); mf.machines.Clear(); IndustryRuntime.RaiseChanged(); status = "Facilities locked (saving blocked)."; return; }
            mn.unlocked = true; mf.unlocked = level >= 1; rs.unlocked = level >= 2;
            mn.extraSlots = level == 0 ? 0 : level == 1 ? 3 : 11; mn.ops.Clear();
            string[] deposits = { "stone_quarry", "iron_vein", "coal_seam", "copper_vein" };
            for (int i = 0; i < IndustryRuntime.MiningSlots; i++) mn.ops.Add(new MiningOp { depositId = deposits[i % deposits.Length], drillTier = 1 + (i * (level + 1)) / 6 % 4 });
            mf.machines.Clear(); mf.extraSlots = level == 2 ? 13 : 2; mf.nextMachineNumber = 1;
            if (mf.unlocked)
            {
                string[] recipes = { "smelt_iron", "smelt_copper", "press_iron_plate", "smelt_iron", "press_iron_plate" }; string[] types = { "Smelter", "Smelter", "Press", "Smelter", "Press" };
                int count = level == 1 ? 4 : 14;
                for (int i = 0; i < count; i++) { int k = i % recipes.Length; mf.machines.Add(new Machine { id = "m" + mf.nextMachineNumber++, type = types[k], recipeId = recipes[k], tier = 1 + (i % 3), priority = i, enabled = i != 3 }); }
            }
            foreach (MaterialDef d in MaterialCatalog.All) IndustryRuntime.Materials.Add(d.id, level == 0 ? 50d : level == 1 ? 2000d : 250000d, MaterialSource.Dev);
            if (level == 2) { foreach (ResearchNode n in ResearchCatalog.All) if (n.available && n.tier <= 3) rs.ranks[n.id] = n.maxRank; foreach (BlueprintDef b in BlueprintCatalog.All) IndustryRuntime.GrantBlueprint(b.id, false); }
            ProgressionRuntime.NotifyBonusesChanged(); IndustryRuntime.RaiseChanged(); status = "Preset " + level + " applied (saving blocked).";
        }

        private void Block(string why)
        {
            if (blocked) return;
            GameSaveController save = FindAnyObjectByType<GameSaveController>(); if (save != null) save.BlockSavingForThisSession("Industry dev tools: " + why);
            blocked = true; IndustryRuntime.SuppressStatistics = true; status = "SAVING IS BLOCKED for this session (dev tools changed industry state). Restart to play normally.";
        }

        private void OnGUI()
        {
            if (!open) return;
            GUILayout.BeginArea(new Rect(20, 20, 640, Screen.height - 40), GUI.skin.box);
            GUILayout.Label("PHASE 9 INDUSTRY DEV TOOLS (Ctrl+F9 closes)   " + status);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.BeginHorizontal(); GUILayout.Label("Material id"); materialId = GUILayout.TextField(materialId, GUILayout.Width(170)); GUILayout.Label("Amount"); amount = GUILayout.TextField(amount, GUILayout.Width(100)); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Grant material") && double.TryParse(amount, out double a)) { Block("grant"); IndustryRuntime.Materials.Add(materialId, a, MaterialSource.Dev); }
            if (GUILayout.Button("Grant 10000 of EVERY material")) { Block("grant all"); foreach (MaterialDef d in MaterialCatalog.All) IndustryRuntime.Materials.Add(d.id, 10000d, MaterialSource.Dev); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Unlock all facilities")) { Block("facilities"); IndustryRuntime.Mining.unlocked = true; if (IndustryRuntime.Mining.ops.Count == 0) IndustryRuntime.Mining.ops.Add(new MiningOp { depositId = "iron_vein", drillTier = 1 }); IndustryRuntime.Manufacturing.unlocked = true; IndustryRuntime.Research.unlocked = true; if (IndustryRuntime.LastSettledUnix <= 0L) IndustryRuntime.LastSettledUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); IndustryRuntime.RaiseChanged(); }
            if (GUILayout.Button("Unlock all blueprints")) { Block("blueprints"); foreach (BlueprintDef b in BlueprintCatalog.All) IndustryRuntime.GrantBlueprint(b.id, false); IndustryRuntime.RaiseChanged(); }
            if (GUILayout.Button("Unlock all automation")) { Block("automation"); foreach (FacilityService.AutoDef d in FacilityService.AutoDefs) if (d.available) { AutoFeature f = IndustryRuntime.Automation.Feature(d.id); f.unlocked = true; f.enabled = d.id != "auto_sell" && d.id != "auto_salvage"; f.rank = Math.Max(1, f.rank); } IndustryRuntime.RaiseChanged(); }
            GUILayout.EndHorizontal();
            GUILayout.Label("9.1 UI test states (blocks saving; use for visual review of the industry pages)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("State: early")) Preset(0);
            if (GUILayout.Button("State: middle")) Preset(1);
            if (GUILayout.Button("State: advanced / large")) Preset(2);
            if (GUILayout.Button("State: all facilities locked")) Preset(-1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Complete ALL research")) { Block("research"); foreach (ResearchNode n in ResearchCatalog.All) if (n.available) IndustryRuntime.Research.ranks[n.id] = n.maxRank; ProgressionRuntime.NotifyBonusesChanged(); IndustryRuntime.RaiseChanged(); }
            if (GUILayout.Button("Reset ALL research")) { Block("research reset"); IndustryRuntime.Research.ranks.Clear(); IndustryRuntime.Research.active.Clear(); IndustryRuntime.Research.queue.Clear(); ProgressionRuntime.NotifyBonusesChanged(); IndustryRuntime.RaiseChanged(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Equipped weapon: set rank 10")) SetRank(10); if (GUILayout.Button("rank 25")) SetRank(25); if (GUILayout.Button("rank 0")) SetRank(0);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Hours away"); hours = GUILayout.TextField(hours, GUILayout.Width(60));
            if (GUILayout.Button("Simulate offline settlement") && double.TryParse(hours, out double h))
            {
                Block("offline simulation"); long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); IndustryRuntime.LastSettledUnix = now - (long)(h * 3600d);
                var rep = ProductionEngine.SettleOffline(now); var sb = new StringBuilder("Away " + (rep.awaySeconds / 3600d).ToString("0.##") + " h, eligible " + (rep.eligibleSeconds / 3600d).ToString("0.##") + " h" + (rep.capReached ? " (cap reached)" : "") + "\n");
                foreach (var kv in rep.production.produced) sb.Append("+").Append(kv.Value.ToString("0.#")).Append(' ').Append(kv.Key).Append('\n'); foreach (var kv in rep.production.consumed) sb.Append("-").Append(kv.Value.ToString("0.#")).Append(' ').Append(kv.Key).Append('\n');
                text = sb.ToString(); IndustryRuntime.RaiseChanged();
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Balancing report")) text = IndustrySimulator.Report();
            if (GUILayout.Button("Run industry self-test")) { IndustrySelfTest.Run(out string r); text = r; }
            if (!string.IsNullOrEmpty(text)) GUILayout.TextArea(text, GUILayout.ExpandHeight(true));
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }

        private void SetRank(int rank)
        {
            var eq = FindAnyObjectByType<InfinityForge.Inventory.PlayerEquipment>(); if (eq == null || eq.Weapon == null) { text = "No equipped weapon."; return; }
            Block("enhancement rank"); eq.Weapon.SetEnhancementRank(rank); eq.RefreshStats(); IndustryRuntime.RaiseChanged();
        }
    }
}
#endif
