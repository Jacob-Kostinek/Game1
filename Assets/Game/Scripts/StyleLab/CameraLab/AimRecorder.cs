#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>One manual shot with the conditions it was fired under (Camera Lab V1.4).</summary>
    public class AimRecord
    {
        public AimPlaneMode mode;
        public bool flatBullets, assist, moving, zoomed, damped, lookAhead, shakeInAim, dynamicZoom;
        public int region;               // 0 centre, 1 mid, 2 edge (cursor distance from screen centre)
        public float cursorDist;         // 0..~1.4, normalised by half the screen height
        public float zoom;
        public string preset;
        public LabShot shot;
    }

    /// <summary>Collects shot records and writes Markdown/CSV reports. Records only what actually happened in the lab; no assumptions.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class AimRecorder
    {
        public const int Cap = 20000;
        private readonly List<AimRecord> list = new List<AimRecord>();
        public int Count { get { return list.Count; } }
        public void Clear() { list.Clear(); }
        public void Add(AimRecord r) { if (list.Count < Cap) list.Add(r); }

        private static readonly string[] RegionNames = { "centre (<35% of half-screen)", "mid", "edge (>75%)" };
        private static CultureInfo ci = CultureInfo.InvariantCulture;

        private static string Key(AimRecord r)
        {
            return r.mode + (r.assist ? " + assist" : "") + (r.flatBullets ? ", flat bullets" : ", aimed bullets");
        }

        public string BuildMarkdown(string header)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# Camera Lab aim report\n\n").Append(header).Append("\n\n");
            sb.Append("Records: ").Append(list.Count).Append(" shots. \"Intended\" = the enemy whose collider the cursor ray actually passes through; shots with the cursor over no enemy are excluded from the rates. Ordinary bullets stop at the first enemy or obstacle: \"in front\" and \"blocked\" are valid outcomes, \"other enemy\" is the one to investigate.\n\n");
            if (list.Count == 0) { sb.Append("No shots recorded.\n"); return sb.ToString(); }

            List<string> keys = new List<string>();
            foreach (AimRecord r in list) { string k = Key(r); if (!keys.Contains(k)) keys.Add(k); }
            foreach (string key in keys)
            {
                List<AimRecord> set = list.FindAll(r => Key(r) == key);
                sb.Append("## ").Append(key).Append("\n\n");
                sb.Append(Header());
                Row(sb, "All shots", set, r => true);
                for (int g = 0; g < 3; g++) { int gg = g; Row(sb, "Cursor " + RegionNames[g], set, r => r.region == gg); }
                Row(sb, "Standing", set, r => !r.moving);
                Row(sb, "Moving + shooting", set, r => r.moving);
                Row(sb, "Zoom = 1.0", set, r => !r.zoomed);
                Row(sb, "Zoomed (not 1.0)", set, r => r.zoomed);
                Row(sb, "Damping off", set, r => !r.damped);
                Row(sb, "Damping on", set, r => r.damped);
                Row(sb, "Look-ahead off", set, r => !r.lookAhead);
                Row(sb, "Look-ahead on", set, r => r.lookAhead);
                Row(sb, "Shake included in aim ray", set, r => r.shakeInAim);
                Row(sb, "Intended = Swarmer (0.75 m)", set, r => r.shot.intended >= 0 && r.shot.intendedKind == LabKind.Swarmer);
                Row(sb, "Intended = Spitter (1.7 m)", set, r => r.shot.intended >= 0 && r.shot.intendedKind == LabKind.Spitter);
                Row(sb, "Intended = Brute (2.6 m)", set, r => r.shot.intended >= 0 && r.shot.intendedKind == LabKind.Brute);
                sb.Append('\n');
            }
            sb.Append("Presets seen: ");
            List<string> presets = new List<string>();
            foreach (AimRecord r in list) if (!presets.Contains(r.preset)) presets.Add(r.preset);
            sb.Append(string.Join(", ", presets.ToArray())).Append("\n");
            return sb.ToString();
        }

        public static string Header()
        {
            return "| Condition | Shots with intended target | Hit intended % | Hit enemy in front of intended % | Hit other enemy % (aim error?) | Blocked by obstacle % | Miss % | Mean angle error (deg) | p95 angle | Mean line miss (m) | p95 line miss |\n|---|---|---|---|---|---|---|---|---|---|---|\n";
        }

        public static void Row(StringBuilder sb, string label, List<AimRecord> set, Func<AimRecord, bool> pred)
        {
            int n = 0, hitInt = 0, front = 0, other = 0, blocked = 0, none = 0;
            List<float> ang = new List<float>(), miss = new List<float>();
            foreach (AimRecord r in set)
            {
                if (!pred(r) || r.shot.intended < 0) continue;
                n++;
                switch (r.shot.outcome)
                {
                    case LabShotOutcome.HitIntended: hitInt++; break;
                    case LabShotOutcome.HitFrontEnemy: front++; break;
                    case LabShotOutcome.HitOtherEnemy: other++; break;
                    case LabShotOutcome.BlockedByObstacle: blocked++; break;
                    default: none++; break;
                }
                ang.Add(r.shot.angleErrorDeg);
                miss.Add(r.shot.lineMiss);
            }
            if (n == 0) { sb.Append("| ").Append(label).Append(" | 0 | - | - | - | - | - | - | - | - | - |\n"); return; }
            sb.Append("| ").Append(label).Append(" | ").Append(n)
              .Append(" | ").Append((100f * hitInt / n).ToString("0.0", ci))
              .Append(" | ").Append((100f * front / n).ToString("0.0", ci))
              .Append(" | ").Append((100f * other / n).ToString("0.0", ci))
              .Append(" | ").Append((100f * blocked / n).ToString("0.0", ci))
              .Append(" | ").Append((100f * none / n).ToString("0.0", ci))
              .Append(" | ").Append(Mean(ang).ToString("0.00", ci)).Append(" | ").Append(P95(ang).ToString("0.00", ci))
              .Append(" | ").Append(Mean(miss).ToString("0.000", ci)).Append(" | ").Append(P95(miss).ToString("0.000", ci)).Append(" |\n");
        }

        private static float Mean(List<float> v) { float s = 0f; foreach (float f in v) s += f; return v.Count > 0 ? s / v.Count : 0f; }
        private static float P95(List<float> v)
        {
            if (v.Count == 0) return 0f;
            List<float> c = new List<float>(v); c.Sort();
            return c[Mathf.Clamp(Mathf.CeilToInt(c.Count * 0.95f) - 1, 0, c.Count - 1)];
        }

        public string BuildCsv()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("preset,mode,assist,flat_bullets,moving,zoomed,zoom,damping,look_ahead,dynamic_zoom,shake_in_aim,region,cursor_dist,intended,intended_kind,hit,outcome,obstacle,angle_err_deg,line_miss_m,sim_time\n");
            foreach (AimRecord r in list)
                sb.Append(r.preset).Append(',').Append(r.mode).Append(',').Append(r.assist ? 1 : 0).Append(',').Append(r.flatBullets ? 1 : 0).Append(',')
                  .Append(r.moving ? 1 : 0).Append(',').Append(r.zoomed ? 1 : 0).Append(',').Append(r.zoom.ToString("0.00", ci)).Append(',')
                  .Append(r.damped ? 1 : 0).Append(',').Append(r.lookAhead ? 1 : 0).Append(',').Append(r.dynamicZoom ? 1 : 0).Append(',').Append(r.shakeInAim ? 1 : 0).Append(',')
                  .Append(r.region).Append(',').Append(r.cursorDist.ToString("0.000", ci)).Append(',').Append(r.shot.intended).Append(',')
                  .Append(r.shot.intended >= 0 ? r.shot.intendedKind.ToString() : "-").Append(',').Append(r.shot.hit).Append(',').Append(r.shot.outcome).Append(',').Append(r.shot.obstacle).Append(',')
                  .Append(r.shot.angleErrorDeg.ToString("0.000", ci)).Append(',').Append(r.shot.lineMiss.ToString("0.000", ci)).Append(',')
                  .Append(r.shot.simTime.ToString("0.000", ci)).Append('\n');
            return sb.ToString();
        }
    }
}
#endif
