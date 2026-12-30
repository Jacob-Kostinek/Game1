using System;
using UnityEngine;

namespace InfinityForge.Audio
{
    /// <summary>
    /// Original, fully procedural sound effects and ambience loops (V6-V8). Every sound is synthesised from noise and simple tones with fixed
    /// random seeds, so the result is identical on every machine and there is no external audio file, licence or download.
    /// Pure functions: they return sample arrays (mono, 44.1 kHz); AudioService turns them into AudioClips on first use.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 44100;
        private const float TwoPi = 6.2831853f;

        public static float[] Generate(SoundId id)
        {
            switch (id)
            {
                case SoundId.ShotPistol: return Normalize(Burst(0.20f, 1, true, 0.55f, 38f, 0.60f, 190f, 55f, 34f, 22f, 0.75f), 0.9f);
                case SoundId.ShotSmg: return Normalize(Burst(0.11f, 2, true, 0.7f, 60f, 0.55f, 260f, 90f, 40f, 40f, 0.55f), 0.85f);
                case SoundId.ShotRifle: return Normalize(Burst(0.28f, 3, true, 0.45f, 26f, 0.50f, 150f, 42f, 30f, 14f, 0.95f), 0.95f);
                case SoundId.ImpactEnemy: return Normalize(Burst(0.13f, 4, false, 0.35f, 30f, 0.45f, 210f, 80f, 40f, 28f, 0.8f), 0.8f);
                case SoundId.ImpactObstacle: return Normalize(Burst(0.10f, 5, true, 0.25f, 55f, 0.8f, 900f, 600f, 20f, 60f, 0.12f), 0.75f);
                case SoundId.ImpactGround: return Normalize(Burst(0.12f, 6, false, 0.18f, 34f, 0.9f, 120f, 60f, 20f, 30f, 0.2f), 0.7f);
                case SoundId.EnemyCritical: return Normalize(Notes(new[] { 1320f, 1760f }, 0.05f, 0.0f, 22f, 0.5f), 0.7f);
                case SoundId.EnemyDeath: return Normalize(Burst(0.42f, 7, false, 0.3f, 12f, 0.5f, 300f, 55f, 7f, 8f, 0.9f), 0.9f);
                case SoundId.PlayerDamage: return Normalize(PlayerHit(), 0.9f);
                case SoundId.LootPickup: return Normalize(Notes(new[] { 660f, 990f }, 0.06f, 0.0f, 14f, 0.35f), 0.8f);
                case SoundId.LootRare: return Normalize(Notes(new[] { 784f, 988f, 1175f, 1568f }, 0.09f, 0.02f, 6f, 0.35f), 0.85f);
                case SoundId.LevelUp: return Normalize(Notes(new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.13f, 0.02f, 4.5f, 0.45f), 0.9f);
                case SoundId.InventoryFull: return Normalize(Notes(new[] { 220f, 175f }, 0.09f, 0.02f, 12f, 0.1f), 0.7f);
                case SoundId.UiClick: return Normalize(Notes(new[] { 880f }, 0.045f, 0f, 45f, 0.25f), 0.7f);
                case SoundId.UiHover: return Normalize(Notes(new[] { 1320f }, 0.03f, 0f, 70f, 0.1f), 0.5f);
                case SoundId.EnemyShoot: return Normalize(Notes(new[] { 300f, 220f }, 0.07f, 0.0f, 20f, 0.3f), 0.7f);
                case SoundId.EnemySlam: return Normalize(Burst(0.35f, 8, false, 0.3f, 14f, 0.4f, 120f, 40f, 10f, 10f, 0.9f), 0.9f);
                case SoundId.BossRoar: return Normalize(Burst(0.7f, 9, false, 0.3f, 8f, 0.5f, 180f, 45f, 5f, 6f, 0.9f), 0.95f);
                case SoundId.BossPhase: return Normalize(Notes(new[] { 392f, 330f, 262f }, 0.16f, 0.02f, 6f, 0.5f), 0.85f);
                case SoundId.WorldUnlock: return Normalize(Notes(new[] { 523f, 784f, 1047f }, 0.12f, 0.02f, 5f, 0.4f), 0.85f);
                case SoundId.Craft: return Normalize(Notes(new[] { 392f, 523f }, 0.07f, 0.01f, 9f, 0.3f), 0.8f);
                case SoundId.Enhance: return Normalize(Notes(new[] { 440f, 587f, 740f }, 0.07f, 0.01f, 7f, 0.35f), 0.85f);
                case SoundId.ResearchDone: return Normalize(Notes(new[] { 440f, 554f, 659f, 880f }, 0.1f, 0.02f, 5f, 0.4f), 0.85f);
                case SoundId.Salvage: return Normalize(Burst(0.18f, 8, false, 0.3f, 22f, 0.4f, 900f, 300f, 14f, 14f, 0.6f), 0.7f);
                case SoundId.FacilityUpgrade: return Normalize(Notes(new[] { 330f, 392f, 494f }, 0.09f, 0.01f, 7f, 0.3f), 0.8f);
                case SoundId.BossEnrage: return Normalize(Burst(0.6f, 21, false, 0.25f, 6f, 0.6f, 110f, 55f, 3f, 5f, 1.0f), 0.95f);
                case SoundId.BossBarrier: return Normalize(Notes(new[] { 330f, 495f, 660f }, 0.12f, 0.0f, 5f, 0.6f), 0.8f);
                case SoundId.BossLeap: return Normalize(Burst(0.4f, 22, true, 0.3f, 9f, 0.5f, 420f, 90f, 7f, 9f, 0.7f), 0.85f);
                case SoundId.BossBarrage: return Normalize(Burst(0.18f, 23, true, 0.6f, 25f, 0.7f, 520f, 160f, 30f, 25f, 0.6f), 0.8f);
                case SoundId.Achievement: return Normalize(Notes(new[] { 659f, 784f, 988f, 1319f, 1568f }, 0.11f, 0.02f, 4.5f, 0.5f), 0.9f);
                case SoundId.PetAbility: return Normalize(Notes(new[] { 988f, 1318f }, 0.05f, 0.0f, 16f, 0.2f), 0.6f);
                case SoundId.MaterialPickup: return Normalize(Burst(0.09f, 24, true, 0.5f, 40f, 0.5f, 700f, 450f, 20f, 40f, 0.5f), 0.7f);
                default: return new float[1];
            }
        }

        /// <summary>The seamless wind-and-birds loop of the Grasslands (8 seconds).</summary>
        public static float[] GrasslandsAmbience()
        {
            const float seconds = 8f, fadeSeconds = 0.8f;
            int loop = (int)(seconds * SampleRate), fade = (int)(fadeSeconds * SampleRate);
            var raw = new float[loop + fade];
            var rng = new System.Random(9101);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 += (n - lp1) * 0.035f;
                lp2 += (lp1 - lp2) * 0.09f;
                float swell = 0.55f + 0.45f * Mathf.Sin(TwoPi * t / 4.6f + 0.7f) * Mathf.Sin(TwoPi * t / 7.3f + 1.9f);
                raw[i] = lp2 * 5.2f * Mathf.Abs(swell) + lp1 * 0.9f * swell * 0.4f;
            }
            AddChirp(raw, 1.3f, 2700f, 3500f); AddChirp(raw, 1.43f, 3000f, 3900f); AddChirp(raw, 1.56f, 2600f, 3400f);
            AddChirp(raw, 4.4f, 2300f, 3100f); AddChirp(raw, 4.55f, 2500f, 3300f);
            AddChirp(raw, 6.2f, 3100f, 4100f); AddChirp(raw, 6.3f, 3300f, 4200f); AddChirp(raw, 6.42f, 2900f, 3800f); AddChirp(raw, 6.54f, 3100f, 3900f);
            return Normalize(MakeLoop(raw, fade), 0.5f);
        }

        /// <summary>
        /// A seamless 8-second ambience for a dimension. Every variant mixes a filtered-noise bed with a slow drone; the parameters are what differ
        /// (variant 0 Wasteland wind, 1 Sands, 2 Frozen, 3 Inferno rumble, 4 Cyber hum, 5 Void drone, 6 Celestial shimmer).
        /// </summary>
        public static float[] DimensionAmbience(int variant)
        {
            variant = ((variant % 7) + 7) % 7;
            float[] lpA = { 0.03f, 0.05f, 0.08f, 0.012f, 0.1f, 0.006f, 0.15f };
            float[] drone = { 70f, 90f, 110f, 45f, 120f, 38f, 330f };
            float[] droneGain = { 0.05f, 0.03f, 0.04f, 0.14f, 0.12f, 0.16f, 0.07f };
            float[] bed = { 4.5f, 3.2f, 2.4f, 7f, 1.6f, 5.5f, 1.2f };
            const float seconds = 8f, fadeSeconds = 0.8f;
            int loop = (int)(seconds * SampleRate), fade = (int)(fadeSeconds * SampleRate);
            var raw = new float[loop + fade];
            var rng = new System.Random(9200 + variant);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 += (n - lp1) * lpA[variant];
                lp2 += (lp1 - lp2) * 0.1f;
                float swell = 0.6f + 0.4f * Mathf.Sin(TwoPi * t / 5.3f + variant) * Mathf.Sin(TwoPi * t / 8f + 0.4f);
                raw[i] = lp2 * bed[variant] * Mathf.Abs(swell);
            }
            float[] data = MakeLoop(raw, fade);
            for (int i = 0; i < loop; i++)
            {
                float t = i / (float)SampleRate;
                // whole number of cycles in the 8 s loop keeps the drone seamless
                float f = Mathf.Round(drone[variant] * seconds) / seconds;
                data[i] += droneGain[variant] * (Mathf.Sin(TwoPi * f * t) + 0.5f * Mathf.Sin(TwoPi * f * 2f * t));
                if (variant == 6) data[i] += 0.03f * Mathf.Sin(TwoPi * Mathf.Round(990f * seconds) / seconds * t) * (0.5f + 0.5f * Mathf.Sin(TwoPi * t / 4f));
                if (variant == 4) data[i] += 0.03f * Mathf.Sin(TwoPi * 2f * t) * Mathf.Sin(TwoPi * 480f * t);
            }
            return Normalize(data, 0.5f);
        }

        /// <summary>The industrial hum of the Shooting Range (6 seconds, exactly periodic hum plus a soft machine pulse every 2 seconds).</summary>
        public static float[] FacilityAmbience()
        {
            const float seconds = 6f, fadeSeconds = 0.6f;
            int loop = (int)(seconds * SampleRate), fade = (int)(fadeSeconds * SampleRate);
            var raw = new float[loop + fade];
            var rng = new System.Random(9102);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 += (n - lp1) * 0.05f;
                lp2 += (lp1 - lp2) * 0.12f;
                raw[i] = lp2 * 2.4f;
            }
            float[] noise = MakeLoop(raw, fade);
            for (int i = 0; i < loop; i++)
            {
                float t = i / (float)SampleRate;
                float hum = 0.14f * Mathf.Sin(TwoPi * 50f * t) + 0.09f * Mathf.Sin(TwoPi * 100f * t) + 0.04f * Mathf.Sin(TwoPi * 150f * t);
                float phase = Mathf.Repeat(t, 2f);
                float pulse = 0.16f * Mathf.Exp(-phase * 7f) * Mathf.Sin(TwoPi * 62f * t);
                noise[i] = noise[i] * 0.18f + hum + pulse;
            }
            return Normalize(noise, 0.5f);
        }

        // ------------------------------------------------------------------ building blocks

        /// <summary>A noise burst plus a falling tone: shots, impacts and deaths are all variations of this.</summary>
        private static float[] Burst(float seconds, int seed, bool bright, float noiseLp, float noiseDecay, float noiseGain,
            float toneStart, float toneEnd, float toneSweep, float toneDecay, float toneGain)
        {
            int count = Mathf.Max(8, (int)(seconds * SampleRate));
            var data = new float[count];
            var rng = new System.Random(seed * 7919);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * noiseLp;
                float noise = bright ? n - lp : lp * 2.2f;
                float freq = toneEnd + (toneStart - toneEnd) * Mathf.Exp(-t * toneSweep);
                phase += TwoPi * freq / SampleRate;
                float tone = Mathf.Sin(phase) * Mathf.Exp(-t * toneDecay);
                data[i] = noise * noiseGain * Mathf.Exp(-t * noiseDecay) + tone * toneGain;
            }
            FadeOut(data, 0.006f);
            return data;
        }

        private static float[] PlayerHit()
        {
            float[] thump = Burst(0.26f, 11, false, 0.25f, 18f, 0.6f, 180f, 50f, 22f, 12f, 0.9f);
            for (int i = 0; i < thump.Length; i++)
            {
                float t = i / (float)SampleRate;
                thump[i] += 0.22f * Mathf.Sign(Mathf.Sin(TwoPi * 96f * t)) * Mathf.Exp(-t * 14f);      // a rough buzz so it reads as "you were hurt"
            }
            return thump;
        }

        /// <summary>A short run of soft tones (triangle plus a quiet octave) that decay: pickups, level-up, UI blips.</summary>
        private static float[] Notes(float[] freqs, float noteSeconds, float gapSeconds, float decay, float octaveMix)
        {
            int noteCount = (int)(noteSeconds * SampleRate), gap = (int)(gapSeconds * SampleRate);
            int tail = (int)(0.18f * SampleRate * (decay < 8f ? 3f : 1f));
            var data = new float[freqs.Length * (noteCount + gap) + tail];
            for (int n = 0; n < freqs.Length; n++)
            {
                int start = n * (noteCount + gap);
                float f = freqs[n];
                for (int i = 0; start + i < data.Length; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t * decay) * Mathf.Min(1f, i / (SampleRate * 0.004f));
                    if (env < 0.001f && t > 0.01f) break;
                    float tri = 2f * Mathf.Abs(2f * Mathf.Repeat(t * f, 1f) - 1f) - 1f;
                    float oct = Mathf.Sin(TwoPi * f * 2f * t) * octaveMix;
                    data[start + i] += (tri * 0.7f + oct) * env * 0.5f;
                }
            }
            FadeOut(data, 0.01f);
            return data;
        }

        private static void AddChirp(float[] data, float atSeconds, float f0, float f1)
        {
            int start = (int)(atSeconds * SampleRate), len = (int)(0.075f * SampleRate);
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float u = i / (float)len;
                float f = Mathf.Lerp(f0, f1, u);
                float env = Mathf.Sin(Mathf.PI * u);
                data[start + i] += Mathf.Sin(TwoPi * f * (i / (float)SampleRate)) * env * 0.05f;
            }
        }

        /// <summary>Makes a click-free loop: the extra tail of <paramref name="raw"/> is faded into its start.</summary>
        public static float[] MakeLoop(float[] raw, int fade)
        {
            int loop = raw.Length - fade;
            var data = new float[loop];
            Array.Copy(raw, data, loop);
            for (int i = 0; i < fade; i++)
            {
                float u = i / (float)fade;
                data[i] = raw[i] * u + raw[loop + i] * (1f - u);
            }
            return data;
        }

        private static void FadeOut(float[] data, float seconds)
        {
            int n = Mathf.Min(data.Length, (int)(seconds * SampleRate));
            for (int i = 0; i < n; i++) data[data.Length - 1 - i] *= i / (float)n;
        }

        /// <summary>Scales the loudest sample to <paramref name="peak"/> (never amplifies silence).</summary>
        public static float[] Normalize(float[] data, float peak)
        {
            float max = 0f;
            for (int i = 0; i < data.Length; i++) { float a = Mathf.Abs(data[i]); if (a > max) max = a; }
            if (max < 1e-5f) return data;
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
            return data;
        }
    }
}
