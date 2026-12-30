namespace InfinityForge.Audio
{
    public enum AudioBus { Combat = 0, Interface = 1, Ambient = 2 }

    public enum SoundId
    {
        ShotPistol = 0, ShotSmg, ShotRifle,
        ImpactEnemy, ImpactObstacle, ImpactGround,
        EnemyCritical, EnemyDeath, PlayerDamage,
        LootPickup, LootRare, LevelUp, InventoryFull,
        UiClick, UiHover,
        // Phase 8
        EnemyShoot, EnemySlam, BossRoar, BossPhase, WorldUnlock,
        // Phase 9
        Craft, Enhance, ResearchDone, Salvage, FacilityUpgrade,
        // Phase 11
        BossEnrage, BossBarrier, BossLeap, BossBarrage, Achievement, PetAbility, MaterialPickup,
        Count
    }

    public enum AmbienceId { None = 0, Grasslands = 1, Facility = 2 }

    /// <summary>How each sound behaves (bus, loudness, how many may overlap, minimum gap, pitch variation). Pure data, tested.</summary>
    public static class SoundTable
    {
        public static void Describe(SoundId id, out AudioBus bus, out float volume, out int maxVoices, out float minInterval, out float pitchJitter)
        {
            bus = AudioBus.Combat; volume = 0.6f; maxVoices = 4; minInterval = 0.03f; pitchJitter = 0.06f;
            switch (id)
            {
                case SoundId.ShotPistol: volume = 0.55f; maxVoices = 4; minInterval = 0.055f; pitchJitter = 0.05f; break;
                case SoundId.ShotSmg: volume = 0.42f; maxVoices = 4; minInterval = 0.05f; pitchJitter = 0.08f; break;
                case SoundId.ShotRifle: volume = 0.6f; maxVoices = 4; minInterval = 0.06f; pitchJitter = 0.05f; break;
                case SoundId.ImpactEnemy: volume = 0.45f; maxVoices = 4; minInterval = 0.04f; pitchJitter = 0.12f; break;
                case SoundId.ImpactObstacle: volume = 0.35f; maxVoices = 3; minInterval = 0.05f; pitchJitter = 0.12f; break;
                case SoundId.ImpactGround: volume = 0.22f; maxVoices = 2; minInterval = 0.07f; pitchJitter = 0.12f; break;
                case SoundId.EnemyCritical: volume = 0.4f; maxVoices = 2; minInterval = 0.08f; pitchJitter = 0.04f; break;
                case SoundId.EnemyDeath: volume = 0.6f; maxVoices = 3; minInterval = 0.08f; pitchJitter = 0.12f; break;
                case SoundId.PlayerDamage: volume = 0.7f; maxVoices = 2; minInterval = 0.2f; pitchJitter = 0.03f; break;
                case SoundId.LootPickup: bus = AudioBus.Interface; volume = 0.5f; maxVoices = 3; minInterval = 0.05f; pitchJitter = 0.04f; break;
                case SoundId.LootRare: bus = AudioBus.Interface; volume = 0.55f; maxVoices = 2; minInterval = 0.25f; pitchJitter = 0.02f; break;
                case SoundId.LevelUp: bus = AudioBus.Interface; volume = 0.65f; maxVoices = 1; minInterval = 1f; pitchJitter = 0f; break;
                case SoundId.InventoryFull: bus = AudioBus.Interface; volume = 0.5f; maxVoices = 1; minInterval = 0.8f; pitchJitter = 0f; break;
                case SoundId.UiClick: bus = AudioBus.Interface; volume = 0.5f; maxVoices = 3; minInterval = 0.03f; pitchJitter = 0.02f; break;
                case SoundId.UiHover: bus = AudioBus.Interface; volume = 0.22f; maxVoices = 2; minInterval = 0.06f; pitchJitter = 0.03f; break;
                case SoundId.EnemyShoot: volume = 0.35f; maxVoices = 3; minInterval = 0.12f; pitchJitter = 0.1f; break;
                case SoundId.EnemySlam: volume = 0.55f; maxVoices = 2; minInterval = 0.2f; pitchJitter = 0.08f; break;
                case SoundId.BossRoar: volume = 0.7f; maxVoices = 1; minInterval = 2f; pitchJitter = 0f; break;
                case SoundId.BossPhase: volume = 0.6f; maxVoices = 1; minInterval = 1.5f; pitchJitter = 0f; break;
                case SoundId.Craft: bus = AudioBus.Interface; volume = 0.55f; maxVoices = 2; minInterval = 0.15f; pitchJitter = 0.03f; break;
                case SoundId.Enhance: bus = AudioBus.Interface; volume = 0.6f; maxVoices = 2; minInterval = 0.15f; pitchJitter = 0.03f; break;
                case SoundId.ResearchDone: bus = AudioBus.Interface; volume = 0.6f; maxVoices = 1; minInterval = 1f; pitchJitter = 0f; break;
                case SoundId.Salvage: bus = AudioBus.Interface; volume = 0.5f; maxVoices = 2; minInterval = 0.2f; pitchJitter = 0.05f; break;
                case SoundId.FacilityUpgrade: bus = AudioBus.Interface; volume = 0.55f; maxVoices = 1; minInterval = 0.4f; pitchJitter = 0.02f; break;
                case SoundId.BossEnrage: volume = 0.7f; maxVoices = 1; minInterval = 2f; pitchJitter = 0f; break;
                case SoundId.BossBarrier: volume = 0.55f; maxVoices = 1; minInterval = 1f; pitchJitter = 0f; break;
                case SoundId.BossLeap: volume = 0.55f; maxVoices = 1; minInterval = 0.8f; pitchJitter = 0.04f; break;
                case SoundId.BossBarrage: volume = 0.45f; maxVoices = 2; minInterval = 0.25f; pitchJitter = 0.06f; break;
                case SoundId.Achievement: bus = AudioBus.Interface; volume = 0.6f; maxVoices = 1; minInterval = 1.2f; pitchJitter = 0f; break;
                case SoundId.PetAbility: bus = AudioBus.Interface; volume = 0.3f; maxVoices = 2; minInterval = 0.4f; pitchJitter = 0.08f; break;
                case SoundId.MaterialPickup: bus = AudioBus.Interface; volume = 0.35f; maxVoices = 2; minInterval = 0.12f; pitchJitter = 0.08f; break;
                case SoundId.WorldUnlock: bus = AudioBus.Interface; volume = 0.6f; maxVoices = 1; minInterval = 1f; pitchJitter = 0f; break;
            }
        }

        /// <summary>Final volume of one playback: master x bus x sound loudness x extra (all 0..1).</summary>
        public static float Volume(AudioPreferences prefs, SoundId id, float extra)
        {
            Describe(id, out AudioBus bus, out float volume, out _, out _, out _);
            return prefs.BusVolume(bus) * volume * UnityEngine.Mathf.Clamp01(extra);
        }

        /// <summary>Loudness of an ambience loop on the Ambient bus.</summary>
        public static float AmbienceVolume(AudioPreferences prefs, float weight)
        {
            return prefs.BusVolume(AudioBus.Ambient) * UnityEngine.Mathf.Clamp01(weight);
        }
    }

    /// <summary>
    /// Stops rapid fire from turning into noise: each sound has a minimum gap and a maximum number of overlapping voices. Pure logic with fixed arrays
    /// (no allocation while playing); the AudioService asks it before starting a sound.
    /// </summary>
    public sealed class AudioLimiter
    {
        private const int MaxVoicesPerSound = 8;
        private readonly float[] lastStart;
        private readonly float[][] voiceEnds;

        public AudioLimiter(int soundCount)
        {
            lastStart = new float[soundCount];
            voiceEnds = new float[soundCount][];
            for (int i = 0; i < soundCount; i++) { lastStart[i] = -1000f; voiceEnds[i] = new float[MaxVoicesPerSound]; }
        }

        /// <summary>True (and the sound is recorded) when it may start now.</summary>
        public bool TryAcquire(int sound, float now, float duration, int maxVoices, float minInterval)
        {
            if (sound < 0 || sound >= lastStart.Length) return false;
            if (now - lastStart[sound] < minInterval) return false;
            float[] ends = voiceEnds[sound];
            int limit = maxVoices < 1 ? 1 : maxVoices > MaxVoicesPerSound ? MaxVoicesPerSound : maxVoices;
            int free = -1;
            for (int i = 0; i < limit; i++)
                if (ends[i] <= now) { free = i; break; }
            if (free < 0) return false;
            ends[free] = now + (duration < 0.01f ? 0.01f : duration);
            lastStart[sound] = now;
            return true;
        }

        public void Reset()
        {
            for (int i = 0; i < lastStart.Length; i++)
            {
                lastStart[i] = -1000f;
                for (int j = 0; j < MaxVoicesPerSound; j++) voiceEnds[i][j] = 0f;
            }
        }
    }
}
