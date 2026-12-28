#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using InfinityForge.Enemies;
using InfinityForge.Loot;
using InfinityForge.Weapons;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Dev-only performance overlay and 30-second baseline recorder (Task V1.1). Starts itself in every scene
    /// (Editor and development builds only; compiled out of release builds). It only READS data.
    /// Home = show/hide overlay, Shift+Home = start/stop a baseline recording (2 s warm-up + 30 s).
    /// Reports go to StyleLab/Baselines/ (markdown + CSV). Nothing is measured unless you run it.
    /// Editor numbers are indicative only (Editor overhead); prefer a Development Build for real baselines.
    /// GPU/CPU frame timing needs Player Settings > "Frame Timing Stats" enabled; otherwise it shows n/a.
    /// </summary>
    public class DevVisualTools : MonoBehaviour
    {
        private const int RingSize = 600;
        private const float WarmupSeconds = 2f;
        private const float RecordSeconds = 30f;

        private enum RecState { Idle, Warmup, Recording }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<DevVisualTools>() != null) return;
            GameObject go = new GameObject("DevVisualTools");
            DontDestroyOnLoad(go);
            go.AddComponent<DevVisualTools>();
            go.AddComponent<CaptureTool>();
        }

        private readonly float[] ring = new float[RingSize];
        private readonly float[] sortBuffer = new float[RingSize];
        private int ringCount;
        private int ringHead;

        private bool visible;
        private float nextRefresh;
        private string overlayText = "";
        private GUIStyle style;

        private ProfilerRecorder drawCalls, setPassCalls, triangles, vertices, batches, usedMemory, gcMemory;
        private readonly FrameTiming[] timings = new FrameTiming[1];
        private double cpuMs, gpuMs;

        private int enemyCount, pickupCount, bulletCount;

        // recording
        private RecState state = RecState.Idle;
        private float stateTime;
        private readonly List<float> recFrame = new List<float>(2400);
        private readonly List<float> recCpu = new List<float>(2400);
        private readonly List<float> recGpu = new List<float>(2400);
        private readonly List<long> recDraw = new List<long>(2400);
        private long sumSetPass, sumTris, sumVerts, sumBatches, maxDraw;
        private string recordMessage = "";

        private void OnEnable()
        {
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            setPassCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            vertices = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            usedMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            gcMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
        }

        private void OnDisable()
        {
            drawCalls.Dispose(); setPassCalls.Dispose(); triangles.Dispose(); vertices.Dispose();
            batches.Dispose(); usedMemory.Dispose(); gcMemory.Dispose();
        }

        private static long Read(ProfilerRecorder r)
        {
            return r.Valid ? r.LastValue : -1;
        }

        private void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            ring[ringHead] = ms;
            ringHead = (ringHead + 1) % RingSize;
            if (ringCount < RingSize) ringCount++;

            SampleTimings();

            Keyboard k = Keyboard.current;
            if (k != null && k.homeKey.wasPressedThisFrame)
            {
                if (k.shiftKey.isPressed) ToggleRecording();
                else visible = !visible;
            }

            UpdateRecording(ms);

            if (visible && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.5f;
                RefreshCounts();
                overlayText = BuildOverlayText();
            }
        }

        private void SampleTimings()
        {
            cpuMs = 0; gpuMs = 0;
            FrameTimingManager.CaptureFrameTimings();
            uint count = FrameTimingManager.GetLatestTimings(1, timings);
            if (count > 0)
            {
                cpuMs = timings[0].cpuFrameTime;
                gpuMs = timings[0].gpuFrameTime;
            }
        }

        private void RefreshCounts()
        {
            enemyCount = FindObjectsByType<EnemyController>().Length;
            pickupCount = FindObjectsByType<LootPickup>().Length;
            bulletCount = FindObjectsByType<Bullet>().Length;
        }

        // ---------- statistics ----------

        private struct Stats
        {
            public float avg, median, p95, p99, max;
        }

        private Stats ComputeRing()
        {
            Array.Copy(ring, sortBuffer, ringCount);
            return ComputeFrom(sortBuffer, ringCount);
        }

        private static Stats ComputeFrom(float[] data, int n)
        {
            Stats s = new Stats();
            if (n <= 0) return s;
            float sum = 0f;
            for (int i = 0; i < n; i++) sum += data[i];
            Array.Sort(data, 0, n);
            s.avg = sum / n;
            s.median = data[(int)(0.5f * (n - 1))];
            s.p95 = data[(int)(0.95f * (n - 1))];
            s.p99 = data[(int)(0.99f * (n - 1))];
            s.max = data[n - 1];
            return s;
        }

        private static string Fps(float ms)
        {
            return ms > 0.0001f ? (1000f / ms).ToString("0.0", CultureInfo.InvariantCulture) : "-";
        }

        private static string Ms(float ms)
        {
            return ms.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private string BuildOverlayText()
        {
            Stats s = ComputeRing();
            StringBuilder sb = new StringBuilder(512);
            sb.Append("Frame (last ").Append(ringCount).Append("): avg ").Append(Ms(s.avg)).Append(" ms (").Append(Fps(s.avg)).Append(" FPS)\n");
            sb.Append("median ").Append(Ms(s.median)).Append("  p95 ").Append(Ms(s.p95)).Append("  p99 ").Append(Ms(s.p99))
              .Append(" ms  (1% low ").Append(Fps(s.p99)).Append(" FPS)  max ").Append(Ms(s.max)).Append(" ms\n");
            sb.Append("CPU ").Append(cpuMs > 0 ? Ms((float)cpuMs) + " ms" : "n/a")
              .Append("   GPU ").Append(gpuMs > 0 ? Ms((float)gpuMs) + " ms" : "n/a (enable Frame Timing Stats)").Append('\n');
            sb.Append("Draw ").Append(Read(drawCalls)).Append("  SetPass ").Append(Read(setPassCalls))
              .Append("  Batches ").Append(Read(batches)).Append("  Tris ").Append(Read(triangles))
              .Append("  Verts ").Append(Read(vertices)).Append('\n');
            sb.Append("Mem ").Append(Read(usedMemory) / (1024 * 1024)).Append(" MB  GC ").Append(Read(gcMemory) / (1024 * 1024)).Append(" MB\n");
            sb.Append("Enemies ").Append(enemyCount).Append("  Pickups ").Append(pickupCount).Append("  Bullets ").Append(bulletCount).Append('\n');
            sb.Append("Home: hide   Shift+Home: record baseline   End: capture (Shift 720p, Ctrl both)");
            if (state != RecState.Idle)
                sb.Append("\nRECORDING: ").Append(state == RecState.Warmup ? "warm-up " : "")
                  .Append(stateTime.ToString("0.0", CultureInfo.InvariantCulture)).Append(" s");
            if (recordMessage.Length > 0) sb.Append('\n').Append(recordMessage);
            return sb.ToString();
        }

        // ---------- baseline recording ----------

        private void ToggleRecording()
        {
            if (state != RecState.Idle)
            {
                state = RecState.Idle;
                recordMessage = "Recording cancelled.";
                return;
            }
            recFrame.Clear(); recCpu.Clear(); recGpu.Clear(); recDraw.Clear();
            sumSetPass = sumTris = sumVerts = sumBatches = maxDraw = 0;
            state = RecState.Warmup;
            stateTime = 0f;
            recordMessage = "";
            visible = true;
        }

        private void UpdateRecording(float ms)
        {
            if (state == RecState.Idle) return;
            stateTime += Time.unscaledDeltaTime;
            if (state == RecState.Warmup)
            {
                if (stateTime >= WarmupSeconds) { state = RecState.Recording; stateTime = 0f; }
                return;
            }

            recFrame.Add(ms);
            recCpu.Add((float)cpuMs);
            recGpu.Add((float)gpuMs);
            long dc = Read(drawCalls);
            recDraw.Add(dc);
            if (dc > maxDraw) maxDraw = dc;
            sumSetPass += Math.Max(0, Read(setPassCalls));
            sumTris += Math.Max(0, Read(triangles));
            sumVerts += Math.Max(0, Read(vertices));
            sumBatches += Math.Max(0, Read(batches));

            if (stateTime >= RecordSeconds)
            {
                state = RecState.Idle;
                FinishRecording();
            }
        }

        private void FinishRecording()
        {
            try
            {
                RefreshCounts();
                int n = recFrame.Count;
                if (n == 0) { recordMessage = "No frames recorded."; return; }

                float[] frames = recFrame.ToArray();
                Stats fs = ComputeFrom(frames, n);

                double cpuSum = 0, gpuSum = 0; int cpuN = 0, gpuN = 0;
                for (int i = 0; i < n; i++)
                {
                    if (recCpu[i] > 0) { cpuSum += recCpu[i]; cpuN++; }
                    if (recGpu[i] > 0) { gpuSum += recGpu[i]; gpuN++; }
                }
                long dcSum = 0;
                for (int i = 0; i < n; i++) dcSum += Math.Max(0, recDraw[i]);

                string scenario = SceneManager.GetActiveScene().name;
                string styleName = "n/a";
                StyleLabController lab = FindAnyObjectByType<StyleLabController>();
                if (lab != null) { scenario = lab.Scenario; styleName = lab.StyleName; }

                string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "StyleLab", "Baselines");
                Directory.CreateDirectory(folder);
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string baseName = "baseline_" + SanitizeName(scenario) + "_" + stamp;

                CultureInfo ci = CultureInfo.InvariantCulture;
                StringBuilder md = new StringBuilder();
                md.Append("# Performance baseline: ").Append(scenario).Append("\n\n");
                md.Append("MEASURED ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", ci)).Append(". Notes: (add what was on screen, e.g. 'Max Alive 60')\n\n");
                md.Append("## Environment\n");
                md.Append("- Scene: ").Append(SceneManager.GetActiveScene().name).Append('\n');
                md.Append("- Active style: ").Append(styleName).Append('\n');
                md.Append("- Unity: ").Append(Application.unityVersion).Append(Application.isEditor ? " (EDITOR - indicative only)" : " (player build)").Append('\n');
                md.Append("- Development build: ").Append(Debug.isDebugBuild).Append('\n');
                md.Append("- GPU: ").Append(SystemInfo.graphicsDeviceName).Append(" (").Append(SystemInfo.graphicsMemorySize).Append(" MB)\n");
                md.Append("- CPU: ").Append(SystemInfo.processorType).Append(" (").Append(SystemInfo.processorCount).Append(" threads)\n");
                md.Append("- RAM: ").Append(SystemInfo.systemMemorySize).Append(" MB\n");
                md.Append("- Resolution: ").Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
                md.Append("- VSync count: ").Append(QualitySettings.vSyncCount).Append(", targetFrameRate: ").Append(Application.targetFrameRate).Append('\n');
                md.Append("- Quality level: ").Append(QualitySettings.names[QualitySettings.GetQualityLevel()]).Append('\n');
                md.Append("- Duration: ").Append(RecordSeconds.ToString("0", ci)).Append(" s after ").Append(WarmupSeconds.ToString("0", ci)).Append(" s warm-up, ").Append(n).Append(" frames\n\n");
                md.Append("## Frame time\n");
                md.Append("| Metric | ms | FPS |\n|---|---|---|\n");
                md.Append("| Average | ").Append(Ms(fs.avg)).Append(" | ").Append(Fps(fs.avg)).Append(" |\n");
                md.Append("| Median | ").Append(Ms(fs.median)).Append(" | ").Append(Fps(fs.median)).Append(" |\n");
                md.Append("| 95th percentile | ").Append(Ms(fs.p95)).Append(" | ").Append(Fps(fs.p95)).Append(" |\n");
                md.Append("| 99th percentile (1% low) | ").Append(Ms(fs.p99)).Append(" | ").Append(Fps(fs.p99)).Append(" |\n");
                md.Append("| Worst frame | ").Append(Ms(fs.max)).Append(" | ").Append(Fps(fs.max)).Append(" |\n\n");
                md.Append("## CPU / GPU frame timing (FrameTimingManager)\n");
                md.Append("- CPU average: ").Append(cpuN > 0 ? Ms((float)(cpuSum / cpuN)) + " ms" : "n/a").Append('\n');
                md.Append("- GPU average: ").Append(gpuN > 0 ? Ms((float)(gpuSum / gpuN)) + " ms" : "n/a (enable Player Settings > Frame Timing Stats)").Append("\n\n");
                md.Append("## Rendering and memory (Profiler counters)\n");
                md.Append("- Draw calls: avg ").Append(dcSum / n).Append(", max ").Append(maxDraw).Append('\n');
                md.Append("- SetPass calls avg: ").Append(sumSetPass / n).Append('\n');
                md.Append("- Batches avg: ").Append(sumBatches / n).Append('\n');
                md.Append("- Triangles avg: ").Append(sumTris / n).Append(", vertices avg: ").Append(sumVerts / n).Append('\n');
                md.Append("- Total used memory at end: ").Append(Read(usedMemory) / (1024 * 1024)).Append(" MB; GC used: ").Append(Read(gcMemory) / (1024 * 1024)).Append(" MB\n\n");
                md.Append("## Objects at end of recording\n");
                md.Append("- Enemies ").Append(enemyCount).Append(", pickups ").Append(pickupCount).Append(", bullets ").Append(bulletCount).Append('\n');
                StyleLabStage stage = FindAnyObjectByType<StyleLabStage>();
                if (stage != null) md.Append("\n## Style Lab load\n").Append(stage.DescribeLoad());
                CameraLabStage camLab = FindAnyObjectByType<CameraLabStage>();
                if (camLab != null) md.Append("\n## Camera Lab setup\n").Append(camLab.DescribeLoad());

                File.WriteAllText(Path.Combine(folder, baseName + ".md"), md.ToString());

                StringBuilder csv = new StringBuilder();
                csv.Append("frame,frame_ms,cpu_ms,gpu_ms,draw_calls\n");
                for (int i = 0; i < n; i++)
                    csv.Append(i).Append(',').Append(recFrame[i].ToString("0.000", ci)).Append(',')
                       .Append(recCpu[i].ToString("0.000", ci)).Append(',').Append(recGpu[i].ToString("0.000", ci)).Append(',')
                       .Append(recDraw[i]).Append('\n');
                File.WriteAllText(Path.Combine(folder, baseName + ".csv"), csv.ToString());

                recordMessage = "Baseline saved: StyleLab/Baselines/" + baseName + ".md";
                Debug.Log("[StyleLab] " + recordMessage);
            }
            catch (Exception e)
            {
                recordMessage = "Baseline failed: " + e.Message;
                Debug.LogWarning("[StyleLab] Baseline failed: " + e);
            }
        }

        private static string SanitizeName(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '-');
            return sb.ToString();
        }

        private void OnGUI()
        {
            if (!visible) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontSize = 12,
                    richText = false
                };
                style.normal.textColor = Color.white;
            }
            GUI.Box(new Rect(10, 10, 600, 175), overlayText, style);
        }
    }
}
#endif
