using System.Text;
using UnityEngine;

namespace InfinityForge.Audio
{
    /// <summary>Self-tests of the audio foundation (pure logic: synthesis, limiter, preferences, volume maths). No audio device needed.</summary>
    public static class AudioSelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            bool ok = true;

            // every sound synthesises to finite, bounded, non-silent data
            bool synthOk = true; string badSound = null;
            for (int i = 0; i < (int)SoundId.Count; i++)
            {
                float[] d = ProceduralAudio.Generate((SoundId)i);
                float peak = 0f; bool finite = true;
                for (int k = 0; k < d.Length; k++) { float a = Mathf.Abs(d[k]); if (float.IsNaN(a) || float.IsInfinity(a)) finite = false; if (a > peak) peak = a; }
                if (!finite || peak < 0.1f || peak > 1.0001f || d.Length < 64 || d.Length > ProceduralAudio.SampleRate * 2) { synthOk = false; badSound = ((SoundId)i).ToString(); break; }
            }
            ok &= Check(sb, "all sounds synthesise cleanly" + (badSound != null ? " (" + badSound + ")" : ""), synthOk);
            ok &= Check(sb, "synthesis is deterministic", Same(ProceduralAudio.Generate(SoundId.ShotRifle), ProceduralAudio.Generate(SoundId.ShotRifle)));

            // ambience loops are seamless
            float[] grass = ProceduralAudio.GrasslandsAmbience();
            float[] hum = ProceduralAudio.FacilityAmbience();
            ok &= Check(sb, "grasslands loop is seamless and finite", Seamless(grass, 0.08f));
            ok &= Check(sb, "facility loop is seamless and finite", Seamless(hum, 0.08f));
            bool dimLoops = true;
            for (int v = 0; v < 7; v++) if (!Seamless(ProceduralAudio.DimensionAmbience(v), 0.08f)) dimLoops = false;
            ok &= Check(sb, "all seven dimension ambience loops are seamless and finite", dimLoops);

            // limiter: rapid fire cannot pile up
            var limiter = new AudioLimiter((int)SoundId.Count);
            SoundTable.Describe(SoundId.ShotSmg, out _, out _, out int maxVoices, out float minInterval, out _);
            int started = 0;
            for (int i = 0; i < 120; i++)              // 120 shot events in one second (a 120 per second weapon)
                if (limiter.TryAcquire((int)SoundId.ShotSmg, i / 120f, 0.11f, maxVoices, minInterval)) started++;
            ok &= Check(sb, "limiter: 120 shots a second start at most " + (int)(1f / minInterval + 1) + " sounds (got " + started + ")", started > 5 && started <= (int)(1f / minInterval) + 1);
            limiter.Reset();
            ok &= Check(sb, "limiter: minimum gap is enforced", limiter.TryAcquire(0, 10f, 0.2f, 4, 0.1f) && !limiter.TryAcquire(0, 10.05f, 0.2f, 4, 0.1f) && limiter.TryAcquire(0, 10.11f, 0.2f, 4, 0.1f));
            limiter.Reset();
            bool voices = limiter.TryAcquire(1, 5f, 1f, 2, 0f) && limiter.TryAcquire(1, 5.1f, 1f, 2, 0f) && !limiter.TryAcquire(1, 5.2f, 1f, 2, 0f) && limiter.TryAcquire(1, 6.2f, 1f, 2, 0f);
            ok &= Check(sb, "limiter: voice cap holds and frees when a sound ends", voices);

            // sound table sanity
            bool table = true;
            for (int i = 0; i < (int)SoundId.Count; i++)
            {
                SoundTable.Describe((SoundId)i, out _, out float v, out int mv, out float mi, out float pj);
                if (v <= 0f || v > 1f || mv < 1 || mv > 8 || mi < 0f || pj < 0f || pj > 0.3f) table = false;
            }
            ok &= Check(sb, "every sound has valid limits", table);

            // preferences
            var prefs = new AudioPreferences { master = 5f, combatSfx = -2f, interfaceSfx = float.NaN, ambient = 0.3f };
            prefs.Clamp();
            ok &= Check(sb, "preferences clamp to 0..1 and fix NaN", prefs.master == 1f && prefs.combatSfx == 0f && prefs.interfaceSfx == new AudioPreferences().interfaceSfx && prefs.ambient == 0.3f);
            AudioPreferences back;
            bool parsed = AudioPreferencesStore.TryParse(JsonUtility.ToJson(new AudioPreferences { master = 0.4f, ambient = 0.9f }), out back);
            ok &= Check(sb, "preferences survive a JSON round trip", parsed && Mathf.Approximately(back.master, 0.4f) && Mathf.Approximately(back.ambient, 0.9f));
            ok &= Check(sb, "broken JSON is refused (defaults)", !AudioPreferencesStore.TryParse("{not json", out AudioPreferences bad) && bad.master == new AudioPreferences().master);
            ok &= Check(sb, "audio file is separate from the visual and character files", AudioPreferencesStore.FileName != "visual_preferences.json");

            // volume maths
            var half = new AudioPreferences { master = 0.5f, combatSfx = 1f, interfaceSfx = 0f, ambient = 1f };
            ok &= Check(sb, "master scales buses; a muted bus is silent",
                Mathf.Approximately(half.BusVolume(AudioBus.Combat), 0.5f) && half.BusVolume(AudioBus.Interface) == 0f
                && SoundTable.Volume(half, SoundId.UiClick, 1f) == 0f && SoundTable.Volume(half, SoundId.ShotPistol, 1f) > 0f);

            report = (ok ? "Audio: all checks passed\n" : "Audio: FAILURES\n") + sb;
            return ok;
        }

        private static bool Seamless(float[] d, float maxStep)
        {
            if (d.Length < 1000) return false;
            for (int i = 0; i < d.Length; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return false;
            return Mathf.Abs(d[0] - d[d.Length - 1]) <= maxStep;
        }

        private static bool Same(float[] a, float[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static bool Check(StringBuilder sb, string name, bool ok)
        {
            if (!ok) sb.Append("  FAIL ").Append(name).Append('\n');
            return ok;
        }
    }
}
