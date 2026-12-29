#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace InfinityForge.StyleLab
{
    public class GuidedStep
    {
        public string title, instruction;
        public int layout;          // LabSimulation layout mode
        public int enemies;         // explicit enemy count for the layout
        public int environment;     // 0 Grassland, 1 Facility
        public int quota;           // counted shots needed to complete the step
        public Func<AimRecord, bool> counts;
    }

    /// <summary>
    /// Guided collider-aim sequence for C1 Tactical: the stage applies each step's setup, the director just follows the on-screen instruction.
    /// Only shots fired with the guided configuration (C1, Collider aiming, aimed bullets, no assist, shake not in the aim ray) are counted.
    /// Produces numbers only; it never declares a pass or fail.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CameraLabGuidedTest
    {
        public readonly List<GuidedStep> Steps = new List<GuidedStep>();
        private List<AimRecord>[] counted;
        private int[] ignored;
        private bool[] visited;
        public int Index { get; private set; }
        public bool Active { get; private set; }

        public CameraLabGuidedTest()
        {
            Add("Standing: centre and middle of the screen", "Stand still. Shoot the ring of enemies with the cursor near the middle of the screen. Try small, medium and large ones.", 1, 32, 0, 25, r => !r.moving && !r.zoomed && r.region <= 1);
            Add("Standing: screen edges", "Walk until enemies are near the screen edges, stop, and shoot them with the cursor close to the edge.", 1, 32, 0, 25, r => !r.moving && !r.zoomed && r.region == 2);
            Add("Moving and shooting", "Strafe around the ring (WASD) while holding fire on enemies.", 1, 32, 0, 25, r => r.moving && !r.zoomed);
            Add("Zoomed in (mouse wheel to about 0.75x)", "Scroll to zoom in close and shoot enemies, standing or moving.", 1, 32, 0, 20, r => r.zoom < 0.9f);
            Add("Zoomed out (mouse wheel to about 1.5x)", "Scroll to zoom far out and shoot enemies, standing or moving.", 1, 32, 0, 20, r => r.zoom > 1.2f);
            Add("Small targets (Swarmers, 0.75 m)", "Shoot only the smallest enemies at all distances.", 1, 32, 0, 20, r => r.shot.intended >= 0 && r.shot.intendedKind == LabKind.Swarmer);
            Add("Large targets (Brutes, 2.6 m)", "Shoot only the largest enemies, including their upper bodies.", 1, 32, 0, 15, r => r.shot.intended >= 0 && r.shot.intendedKind == LabKind.Brute);
            Add("Enemies in a line", "Two lines of enemies run away from you (straight up the screen and diagonally). Shoot the far ones too: ordinary bullets should hit the first enemy in line.", 2, 14, 0, 20, r => r.shot.intended >= 0);
            Add("Large group", "A dense group of 40 enemies. Shoot into it, aiming at individual enemies, standing and moving.", 3, 40, 0, 40, r => r.shot.intended >= 0);
            Add("Cover: walls, pillar, crate", "Walls, a pillar and a crate stand between you and enemies. Shoot at enemies behind them and at the cover itself. Bullets should stop at the cover.", 4, 12, 0, 30, r => true);
            Add("Cover while moving and zooming", "Same cover layout. Move and change zoom while shooting enemies behind cover.", 4, 12, 0, 20, r => r.moving && r.zoomed);
            Add("Facility: dense group", "Same dense group in the Facility environment.", 3, 40, 1, 25, r => r.shot.intended >= 0);
            counted = new List<AimRecord>[Steps.Count];
            ignored = new int[Steps.Count];
            visited = new bool[Steps.Count];
            for (int i = 0; i < counted.Length; i++) counted[i] = new List<AimRecord>();
            Index = 0;
        }

        private void Add(string title, string text, int layout, int enemies, int env, int quota, Func<AimRecord, bool> counts)
        {
            Steps.Add(new GuidedStep { title = title, instruction = text, layout = layout, enemies = enemies, environment = env, quota = quota, counts = counts });
        }

        public GuidedStep Current { get { return Steps[Mathf.Clamp(Index, 0, Steps.Count - 1)]; } }
        public int Progress { get { return counted[Index].Count; } }
        public bool StepDone { get { return counted[Index].Count >= Steps[Index].quota; } }
        public bool IsLast { get { return Index >= Steps.Count - 1; } }
        public int IgnoredThisStep { get { return ignored[Index]; } }

        public void Start() { Active = true; Index = 0; for (int i = 0; i < counted.Length; i++) { counted[i].Clear(); ignored[i] = 0; visited[i] = false; } visited[0] = true; }
        public void Stop() { Active = false; }
        public bool Next() { if (IsLast) return false; Index++; visited[Index] = true; return true; }
        public void RestartStep() { counted[Index].Clear(); ignored[Index] = 0; }

        /// <summary>True if this record was fired with the guided configuration.</summary>
        public static bool Conforms(AimRecord r)
        {
            return r.mode == AimPlaneMode.Collider && !r.flatBullets && !r.assist && !r.shakeInAim && r.preset.StartsWith("C1");
        }

        public void Add(AimRecord r)
        {
            if (!Active) return;
            if (!Conforms(r)) { ignored[Index]++; return; }
            if (Steps[Index].counts(r) && counted[Index].Count < Steps[Index].quota * 4) counted[Index].Add(r);
        }

        public string BuildMarkdown(string header)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# Camera Lab guided collider-aim report (C1 Tactical)\n\n").Append(header).Append("\n\n");
            sb.Append("Only shots fired with the guided configuration are counted (C1 Tactical, Collider aiming, aimed bullets, aim assist off, shake not in the aim ray). Numbers only: no pass/fail thresholds have been agreed, and nothing here is verified until the director reviews it. \"Hit enemy in front\" and \"blocked\" are valid ordinary-bullet outcomes; \"hit other enemy\" is the outcome to investigate.\n\n");
            sb.Append("| Step | Status | Counted / quota | Ignored (wrong config) |\n|---|---|---|---|\n");
            for (int i = 0; i < Steps.Count; i++)
            {
                string status = !visited[i] ? "not visited" : counted[i].Count >= Steps[i].quota ? "complete" : "partial";
                sb.Append("| ").Append(i + 1).Append(". ").Append(Steps[i].title).Append(" | ").Append(status).Append(" | ").Append(counted[i].Count).Append(" / ").Append(Steps[i].quota).Append(" | ").Append(ignored[i]).Append(" |\n");
            }
            sb.Append("\n## Results per step\n\n").Append(AimRecorder.Header());
            for (int i = 0; i < Steps.Count; i++)
                AimRecorder.Row(sb, (i + 1) + ". " + Steps[i].title, counted[i], r => true);
            int blockedShots = 0, shotsNoIntended = 0, total = 0;
            for (int i = 0; i < Steps.Count; i++)
                foreach (AimRecord r in counted[i]) { total++; if (r.shot.obstacle >= 0) blockedShots++; if (r.shot.intended < 0) shotsNoIntended++; }
            sb.Append("\nCounted shots: ").Append(total).Append(" (").Append(shotsNoIntended).Append(" with the cursor over no enemy, excluded from the rates; ").Append(blockedShots).Append(" stopped by an obstacle).\n");
            return sb.ToString();
        }

        public string BuildCsv()
        {
            AimRecorder rec = new AimRecorder();
            for (int i = 0; i < Steps.Count; i++) foreach (AimRecord r in counted[i]) rec.Add(r);
            return rec.BuildCsv();
        }
    }
}
#endif
