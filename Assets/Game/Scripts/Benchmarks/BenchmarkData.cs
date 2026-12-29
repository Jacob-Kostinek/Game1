using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace InfinityForge.Benchmarks
{
    /// <summary>Frame-time statistics (V2.7). Plain C#; shared by the development benchmark tool and the release-safe frame logger.</summary>
    public struct FrameStats
    {
        public int count;
        public float avg, median, p95, p99, max, min;
        public float pctOver16_7, pctOver33_3;
        public int over50ms;

        public float AvgFps { get { return avg > 0f ? 1000f / avg : 0f; } }
        /// <summary>FPS equivalent of the 99th percentile frame time ("1% low").</summary>
        public float LowFps1 { get { return p99 > 0f ? 1000f / p99 : 0f; } }

        /// <summary>Computes statistics over the first <paramref name="n"/> values (milliseconds). Percentiles use the nearest-rank method.</summary>
        public static FrameStats Compute(float[] values, int n)
        {
            FrameStats s = new FrameStats();
            if (values == null || n <= 0) return s;
            if (n > values.Length) n = values.Length;
            float[] tmp = new float[n];
            Array.Copy(values, tmp, n);
            Array.Sort(tmp);
            double sum = 0d;
            int o167 = 0, o333 = 0, o50 = 0;
            for (int i = 0; i < n; i++)
            {
                sum += tmp[i];
                if (tmp[i] > 16.667f) o167++;
                if (tmp[i] > 33.333f) o333++;
                if (tmp[i] > 50f) o50++;
            }
            s.count = n;
            s.avg = (float)(sum / n);
            s.median = Percentile(tmp, n, 0.5f);
            s.p95 = Percentile(tmp, n, 0.95f);
            s.p99 = Percentile(tmp, n, 0.99f);
            s.max = tmp[n - 1];
            s.min = tmp[0];
            s.pctOver16_7 = 100f * o167 / n;
            s.pctOver33_3 = 100f * o333 / n;
            s.over50ms = o50;
            return s;
        }

        /// <summary>Nearest-rank percentile of an ASCENDING sorted array.</summary>
        public static float Percentile(float[] sorted, int n, float p)
        {
            if (n <= 0) return 0f;
            int rank = (int)Math.Ceiling(Math.Round((double)p, 4) * n - 1e-9);   // double maths: 0.99f * 100 must not round up to 100
            if (rank < 1) rank = 1;
            if (rank > n) rank = n;
            return sorted[rank - 1];
        }
    }

    /// <summary>One measurement window of a long (soak) run.</summary>
    [Serializable]
    public class WindowSample
    {
        public float startSeconds;
        public float avgMs, p95Ms, p99Ms, maxMs;
        public float totalMemoryMB, gcMemoryMB;
        public int enemies, bullets;
        public float gcAllocKBPerFrame;
    }

    /// <summary>The saved outcome of one benchmark run (JSON next to the markdown report). Values that could not be read are -1.</summary>
    [Serializable]
    public class BenchmarkResult
    {
        public int schema = 1;
        public string id, scenario, suite, description, timestamp;
        public string settingsSummary, notesLine;

        // environment
        public string unityVersion, gpu, cpu, resolution, qualityLevel;
        public int ramMB, cpuThreads, vSyncCount, targetFrameRate, gpuMemoryMB;
        public bool isEditor, isDevelopmentBuild, logsSuppressed;
        public string runtimeKind;                      // "Editor", "Development build"

        // run
        public float warmupSeconds, durationSeconds, measuredSeconds;
        public int frames, droppedSamples;
        public bool valid = true;
        public string invalidReason;

        // frame time
        public float avgMs, medianMs, p95Ms, p99Ms, maxMs, minMs, avgFps, lowFps1;
        public float pctOver16_7, pctOver33_3;
        public int over50ms;
        public float cpuAvgMs = -1f, gpuAvgMs = -1f;

        // rendering
        public float drawCallsAvg = -1f, drawCallsMax = -1f, setPassAvg = -1f, batchesAvg = -1f, trianglesAvg = -1f, verticesAvg = -1f;

        // memory / GC
        public float gcAllocKBPerFrameAvg = -1f, gcAllocKBPerFrameMax = -1f, gcAllocCountPerFrameAvg = -1f;
        public int gcCollectionsGen0, gcCollectionsGen2;
        public float memoryStartMB = -1f, memoryEndMB = -1f, gcUsedStartMB = -1f, gcUsedEndMB = -1f;

        // load
        public float enemiesAvg;
        public int enemiesMax, enemiesSpawned, bulletsMax, pickupsMax, shotsFired, playerDeaths;
        public int numbersActiveMax, numbersSpawned, numbersMerged, numbersSkipped, numbersRecycled;
        public int impactsActiveMax, flashesActiveMax, embersActiveMax, trailsActiveMax;
        public int effectsPlayed, effectsSkipped, effectsRecycled, effectsCulled;
        public int lootVisualsActiveMax, lootVisualsRecycled, lootVisualsSkipped;
        public int logMessages, logWarnings, logErrors;

        // long runs / checks
        public List<WindowSample> windows = new List<WindowSample>();
        public List<string> checks = new List<string>();
    }

    /// <summary>Formats results as markdown and compares two runs. Plain C#, covered by the self-test.</summary>
    public static class BenchmarkReport
    {
        private static CultureInfo Ci { get { return CultureInfo.InvariantCulture; } }

        public static string F(float v, string fmt = "0.00") { return v < 0f ? "n/a" : v.ToString(fmt, Ci); }

        public static string ToMarkdown(BenchmarkResult r, string comparisonMarkdown)
        {
            StringBuilder md = new StringBuilder();
            md.Append("# Benchmark: ").Append(r.scenario).Append("\n\n");
            md.Append("MEASURED ").Append(r.timestamp).Append(" | run id ").Append(r.id).Append(" | suite ").Append(r.suite).Append("\n\n");
            if (!r.valid) md.Append("**INVALID RUN: ").Append(r.invalidReason).Append("**\n\n");
            md.Append(r.description).Append("\n\n");
            md.Append("## Environment\n");
            md.Append("- Runtime: ").Append(r.runtimeKind).Append(r.isEditor ? " (Editor numbers are indicative only; compare Editor runs with Editor runs)" : "").Append('\n');
            md.Append("- Unity ").Append(r.unityVersion).Append(" | ").Append(r.resolution).Append(" | quality ").Append(r.qualityLevel).Append(" | VSync ").Append(r.vSyncCount).Append(" | target FPS ").Append(r.targetFrameRate).Append('\n');
            md.Append("- GPU ").Append(r.gpu).Append(" (").Append(r.gpuMemoryMB).Append(" MB) | CPU ").Append(r.cpu).Append(" (").Append(r.cpuThreads).Append(" threads) | RAM ").Append(r.ramMB).Append(" MB\n");
            md.Append("- Visual settings for this run: ").Append(r.settingsSummary).Append('\n');
            md.Append("- Console logging during the run: ").Append(r.logsSuppressed ? "warnings/info suppressed (errors still shown)" : "ENABLED").Append('\n');
            md.Append("- Warm-up ").Append(F(r.warmupSeconds, "0")).Append(" s, measured ").Append(F(r.measuredSeconds, "0.0")).Append(" s, ").Append(r.frames).Append(" frames\n\n");

            md.Append("## Frame time\n| Metric | ms | FPS |\n|---|---|---|\n");
            Row(md, "Average", r.avgMs); Row(md, "Median", r.medianMs); Row(md, "95th percentile", r.p95Ms);
            Row(md, "99th percentile (1% low)", r.p99Ms); Row(md, "Worst frame", r.maxMs);
            md.Append("\n- Frames slower than 16.7 ms (60 FPS): ").Append(F(r.pctOver16_7, "0.0")).Append("%; slower than 33.3 ms: ").Append(F(r.pctOver33_3, "0.00")).Append("%; slower than 50 ms: ").Append(r.over50ms).Append(" frames\n");
            md.Append("- CPU frame time avg: ").Append(F(r.cpuAvgMs)).Append(" ms | GPU frame time avg: ").Append(F(r.gpuAvgMs)).Append(" ms (n/a = Frame Timing Stats off or unsupported)\n\n");

            md.Append("## Rendering\n");
            md.Append("- Draw calls avg ").Append(F(r.drawCallsAvg, "0")).Append(", max ").Append(F(r.drawCallsMax, "0")).Append(" | SetPass avg ").Append(F(r.setPassAvg, "0")).Append(" | batches avg ").Append(F(r.batchesAvg, "0")).Append('\n');
            md.Append("- Triangles avg ").Append(F(r.trianglesAvg, "0")).Append(" | vertices avg ").Append(F(r.verticesAvg, "0")).Append("\n\n");

            md.Append("## Memory and garbage\n");
            md.Append("- GC allocation per frame: avg ").Append(F(r.gcAllocKBPerFrameAvg)).Append(" KB, max ").Append(F(r.gcAllocKBPerFrameMax)).Append(" KB; allocations per frame avg ").Append(F(r.gcAllocCountPerFrameAvg, "0.0")).Append('\n');
            md.Append("- Garbage collections during the run: gen0 ").Append(r.gcCollectionsGen0).Append(", gen2 ").Append(r.gcCollectionsGen2).Append('\n');
            md.Append("- Total used memory ").Append(F(r.memoryStartMB, "0.0")).Append(" -> ").Append(F(r.memoryEndMB, "0.0")).Append(" MB | GC heap ").Append(F(r.gcUsedStartMB, "0.0")).Append(" -> ").Append(F(r.gcUsedEndMB, "0.0")).Append(" MB\n\n");

            md.Append("## Load during the run\n");
            md.Append("- Enemies avg ").Append(F(r.enemiesAvg, "0.0")).Append(", max ").Append(r.enemiesMax).Append(", spawned ").Append(r.enemiesSpawned).Append(" | shots fired by the tool ").Append(r.shotsFired).Append(" | live bullets max ").Append(r.bulletsMax).Append(" | pickups max ").Append(r.pickupsMax).Append(" | player deaths ").Append(r.playerDeaths).Append('\n');
            md.Append("- Damage numbers: active max ").Append(r.numbersActiveMax).Append(", shown ").Append(r.numbersSpawned).Append(", merged hits ").Append(r.numbersMerged).Append(", skipped ").Append(r.numbersSkipped).Append(", recycled ").Append(r.numbersRecycled).Append('\n');
            md.Append("- Effects: played ").Append(r.effectsPlayed).Append(", skipped ").Append(r.effectsSkipped).Append(", recycled ").Append(r.effectsRecycled).Append(", culled ").Append(r.effectsCulled).Append(" | active max: flashes ").Append(r.flashesActiveMax).Append(", impacts ").Append(r.impactsActiveMax).Append(", embers ").Append(r.embersActiveMax).Append(", trails ").Append(r.trailsActiveMax).Append('\n');
            md.Append("- Loot visuals: active max ").Append(r.lootVisualsActiveMax).Append(", recycled ").Append(r.lootVisualsRecycled).Append(", skipped ").Append(r.lootVisualsSkipped).Append('\n');
            md.Append("- Console messages during the run: ").Append(r.logMessages).Append(" info, ").Append(r.logWarnings).Append(" warnings, ").Append(r.logErrors).Append(" errors\n\n");

            if (r.windows != null && r.windows.Count > 0)
            {
                md.Append("## Windows (long run)\n| Start s | avg ms | p95 ms | p99 ms | max ms | memory MB | GC heap MB | GC KB/frame | enemies | bullets |\n|---|---|---|---|---|---|---|---|---|---|\n");
                foreach (WindowSample w in r.windows)
                    md.Append("| ").Append(F(w.startSeconds, "0")).Append(" | ").Append(F(w.avgMs)).Append(" | ").Append(F(w.p95Ms)).Append(" | ").Append(F(w.p99Ms)).Append(" | ").Append(F(w.maxMs)).Append(" | ")
                      .Append(F(w.totalMemoryMB, "0.0")).Append(" | ").Append(F(w.gcMemoryMB, "0.0")).Append(" | ").Append(F(w.gcAllocKBPerFrame)).Append(" | ").Append(w.enemies).Append(" | ").Append(w.bullets).Append(" |\n");
                md.Append('\n');
            }
            if (r.checks != null && r.checks.Count > 0)
            {
                md.Append("## Checks\n");
                foreach (string c in r.checks) md.Append("- ").Append(c).Append('\n');
                md.Append('\n');
            }
            if (!string.IsNullOrEmpty(comparisonMarkdown)) md.Append(comparisonMarkdown);
            md.Append("\nNotes: (write what else was running / what you changed since the last run)\n");
            return md.ToString();
        }

        private static void Row(StringBuilder md, string label, float ms)
        {
            md.Append("| ").Append(label).Append(" | ").Append(F(ms)).Append(" | ").Append(ms > 0f ? (1000f / ms).ToString("0.0", Ci) : "n/a").Append(" |\n");
        }

        /// <summary>Markdown table comparing a baseline run (A) with a new run (B). Negative change = B is lower.</summary>
        public static string Compare(BenchmarkResult a, BenchmarkResult b)
        {
            StringBuilder md = new StringBuilder();
            md.Append("## Comparison with ").Append(a.id).Append(" (").Append(a.timestamp).Append(")\n");
            string warn = EnvironmentDifferences(a, b);
            if (warn.Length > 0) md.Append("**Not like-for-like:** ").Append(warn).Append('\n');
            md.Append("| Metric | Before | After | Change | % |\n|---|---|---|---|---|\n");
            Line(md, "Average ms", a.avgMs, b.avgMs, "0.00");
            Line(md, "Median ms", a.medianMs, b.medianMs, "0.00");
            Line(md, "95th pct ms", a.p95Ms, b.p95Ms, "0.00");
            Line(md, "99th pct ms", a.p99Ms, b.p99Ms, "0.00");
            Line(md, "Worst ms", a.maxMs, b.maxMs, "0.00");
            Line(md, "Average FPS", a.avgFps, b.avgFps, "0.0");
            Line(md, "1% low FPS", a.lowFps1, b.lowFps1, "0.0");
            Line(md, "CPU ms", a.cpuAvgMs, b.cpuAvgMs, "0.00");
            Line(md, "GPU ms", a.gpuAvgMs, b.gpuAvgMs, "0.00");
            Line(md, "Draw calls avg", a.drawCallsAvg, b.drawCallsAvg, "0");
            Line(md, "SetPass avg", a.setPassAvg, b.setPassAvg, "0");
            Line(md, "Triangles avg", a.trianglesAvg, b.trianglesAvg, "0");
            Line(md, "GC KB/frame", a.gcAllocKBPerFrameAvg, b.gcAllocKBPerFrameAvg, "0.00");
            Line(md, "GC gen0 collections", a.gcCollectionsGen0, b.gcCollectionsGen0, "0");
            Line(md, "Memory end MB", a.memoryEndMB, b.memoryEndMB, "0.0");
            Line(md, "Enemies avg", a.enemiesAvg, b.enemiesAvg, "0.0");
            Line(md, "Shots fired", a.shotsFired, b.shotsFired, "0");
            return md.ToString();
        }

        private static void Line(StringBuilder md, string label, float before, float after, string fmt)
        {
            md.Append("| ").Append(label).Append(" | ").Append(F(before, fmt)).Append(" | ").Append(F(after, fmt)).Append(" | ");
            if (before < 0f || after < 0f) { md.Append("n/a | n/a |\n"); return; }
            float d = after - before;
            md.Append(d.ToString("+0.00;-0.00;0.00", Ci)).Append(" | ");
            md.Append(Mathf0(before) ? "n/a" : (100f * d / before).ToString("+0.0;-0.0;0.0", Ci) + "%").Append(" |\n");
        }

        private static bool Mathf0(float v) { return Math.Abs(v) < 1e-6f; }

        /// <summary>Lists what differs between two runs that makes the numbers not directly comparable (empty = comparable).</summary>
        public static string EnvironmentDifferences(BenchmarkResult a, BenchmarkResult b)
        {
            List<string> d = new List<string>();
            if (a.runtimeKind != b.runtimeKind) d.Add("runtime (" + a.runtimeKind + " vs " + b.runtimeKind + ")");
            if (a.gpu != b.gpu) d.Add("GPU");
            if (a.cpu != b.cpu) d.Add("CPU");
            if (a.resolution != b.resolution) d.Add("resolution (" + a.resolution + " vs " + b.resolution + ")");
            if (a.vSyncCount != b.vSyncCount) d.Add("VSync");
            if (a.scenario != b.scenario) d.Add("scenario (" + a.scenario + " vs " + b.scenario + ")");
            if (a.settingsSummary != b.settingsSummary) d.Add("visual settings");
            if (a.logsSuppressed != b.logsSuppressed) d.Add("console logging");
            if (Math.Abs(a.measuredSeconds - b.measuredSeconds) > 2f) d.Add("run length");
            return string.Join(", ", d.ToArray());
        }
    }
}
