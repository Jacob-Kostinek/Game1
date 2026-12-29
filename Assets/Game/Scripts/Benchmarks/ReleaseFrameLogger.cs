using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace InfinityForge.Benchmarks
{
    /// <summary>
    /// Release-safe frame logger (V2.7). Does NOTHING (no object is created) unless the game is started with the command-line option
    /// <c>-ifFrameLog</c> (optionally <c>-ifFrameLog 30</c> for the window length in seconds, default 30). Then it appends one line of frame statistics
    /// per window to <c>frame_log.csv</c> in the game's persistent data folder. It works in release builds, so release and development builds
    /// can be compared while playing normally (it reads only Time.unscaledDeltaTime). It never touches gameplay.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ReleaseFrameLogger : MonoBehaviour
    {
        private float windowSeconds = 30f;
        private float[] buffer = new float[60000];
        private int count;
        private float elapsed;
        private string path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = -1;
            for (int i = 0; i < args.Length; i++) if (string.Equals(args[i], "-ifFrameLog", StringComparison.OrdinalIgnoreCase)) { at = i; break; }
            if (at < 0) return;
            float window = 30f;
            if (at + 1 < args.Length && float.TryParse(args[at + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)) window = Mathf.Clamp(parsed, 5f, 600f);

            var go = new GameObject("FrameLogger");
            DontDestroyOnLoad(go);
            ReleaseFrameLogger logger = go.AddComponent<ReleaseFrameLogger>();
            logger.windowSeconds = window;
        }

        private void Start()
        {
            path = Path.Combine(Application.persistentDataPath, "frame_log.csv");
            try
            {
                if (!File.Exists(path))
                    File.WriteAllText(path, "time,build,scene,resolution,window_s,frames,avg_ms,median_ms,p95_ms,p99_ms,max_ms,pct_over_16_7,gpu,quality\n");
            }
            catch (Exception e) { Debug.LogWarning("[FrameLogger] cannot write " + path + ": " + e.Message); enabled = false; }
            Debug.Log("[FrameLogger] logging " + windowSeconds + " s windows to " + path);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            if (count < buffer.Length) buffer[count++] = dt * 1000f;
            if (elapsed < windowSeconds) return;
            Flush();
        }

        private void OnApplicationQuit() { if (count > 120) Flush(); }

        private void Flush()
        {
            try
            {
                FrameStats s = FrameStats.Compute(buffer, count);
                CultureInfo ci = CultureInfo.InvariantCulture;
                StringBuilder sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", ci)).Append(',')
                  .Append(Debug.isDebugBuild ? "development" : "release").Append(',')
                  .Append(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name).Append(',')
                  .Append(Screen.width).Append('x').Append(Screen.height).Append(',')
                  .Append(elapsed.ToString("0.0", ci)).Append(',').Append(s.count).Append(',')
                  .Append(s.avg.ToString("0.00", ci)).Append(',').Append(s.median.ToString("0.00", ci)).Append(',')
                  .Append(s.p95.ToString("0.00", ci)).Append(',').Append(s.p99.ToString("0.00", ci)).Append(',')
                  .Append(s.max.ToString("0.00", ci)).Append(',').Append(s.pctOver16_7.ToString("0.0", ci)).Append(',')
                  .Append('"').Append(SystemInfo.graphicsDeviceName).Append('"').Append(',')
                  .Append(QualitySettings.names[QualitySettings.GetQualityLevel()]).Append('\n');
                File.AppendAllText(path, sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("[FrameLogger] write failed: " + e.Message); }
            count = 0; elapsed = 0f;
        }
    }
}
