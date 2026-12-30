using System.Collections.Generic;

namespace InfinityForge.World
{
    public enum BossMove
    {
        Slam = 0, Fan, Charge, Summon, Nova, Shockwaves,
        // Phase 11 (appended): ground-targeted fall zones, rotating projectile stream, aimed bursts, four-way lines, a leap onto the player, and a defensive barrier
        Meteors, Spiral, Barrage, Cross, Leap, Barrier
    }

    /// <summary>One phase of a boss: it starts when health falls to <see cref="enterAtFraction"/> and cycles through its moves.</summary>
    public sealed class BossPhase
    {
        public double enterAtFraction = 1d;
        public BossMove[] moves;
        public float moveInterval = 3.5f;                  // seconds between the end of one move and the start of the next
        public bool shieldOnEnter;                         // a short damage-reduced window (never longer than BossData.shieldSeconds)
        public SpeciesId summonSpecies = SpeciesId.Swarmer;
        public int summonCount = 3;
    }

    /// <summary>A dedicated encounter. Statistics are individually configured (relative to the arena's fixed enemy statistics), not a classification multiplier.</summary>
    public sealed class BossData
    {
        public string id, name, arenaId, description;
        public bool dimensionBoss;
        public SpeciesId model;
        public float scale = 2.6f;
        public double hpMultiplier, damageMultiplier;      // x the arena's normal enemy health / damage
        public float speed = 2.5f;
        public int summonCap = 6;                          // simultaneous summoned adds
        public float shieldSeconds = 1.5f, shieldDamageScale = 0.15f;
        public float vulnerableSeconds = 2.5f, vulnerableDamageScale = 1.5f;   // after a heavy move
        public double enrageAtFraction = 0d;               // Phase 11: below this health fraction the boss is enraged (faster, harder hitting, shorter pauses). 0 = never.
        public float enrageSpeedScale = 1.3f, enrageIntervalScale = 0.65f; public double enrageDamageScale = 1.25d;
        public double firstClearMoneyMultiplier = 800, repeatMoneyMultiplier = 120, firstClearXpMultiplier = 800, repeatXpMultiplier = 120;
        public int firstClearDrops = 3, repeatDrops = 1;
        public double firstClearRarityBonus = 1.0, repeatRarityBonus = 0.4;
        public double masteryXpFirst = 1000, masteryXpRepeat = 200, bossHuntingXpFirst = 400, bossHuntingXpRepeat = 100;
        public int requiredArenaKills = 25;
        public List<BossPhase> phases = new List<BossPhase>();
        public string mechanics;                           // plain-language summary for the Bosses page
        public double HealthIn(ArenaData a) { return a.enemyHealth * hpMultiplier; }
        public double DamageIn(ArenaData a) { return a.enemyDamage * damageMultiplier; }
        public double RecommendedDps(ArenaData a) { return HealthIn(a) / 90d; }   // advisory: about 90 seconds of sustained fire
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class BossCatalog
    {
        private static List<BossData> listStore;
        private static Dictionary<string, BossData> byIdStore;
        private static List<BossData> list { get { return listStore ?? (listStore = new List<BossData>()); } }
        private static Dictionary<string, BossData> byId { get { return byIdStore ?? (byIdStore = new Dictionary<string, BossData>()); } }
        private static bool built;

        public static IReadOnlyList<BossData> All { get { Ensure(); return list; } }
        public static bool TryGet(string id, out BossData b) { Ensure(); b = null; return id != null && byId.TryGetValue(id, out b); }
        public static bool TryForArena(string arenaId, out BossData b)
        {
            Ensure(); b = null;
            for (int i = 0; i < list.Count; i++) if (list[i].arenaId == arenaId) { b = list[i]; return true; }
            return false;
        }

        private static BossPhase P(double at, float interval, bool shield, SpeciesId summon, int count, params BossMove[] moves)
        { return new BossPhase { enterAtFraction = at, moveInterval = interval, shieldOnEnter = shield, summonSpecies = summon, summonCount = count, moves = moves }; }

        private static void Add(BossData b) { list.Add(b); byId[b.id] = b; }

        private static void Ensure()
        {
            if (built && listStore != null && listStore.Count > 0) return;
            built = true;
            listStore = new List<BossData>(); byIdStore = new Dictionary<string, BossData>();
            // 1. teaches the basics: one telegraphed slam, one charge, then a few helpers
            Add(new BossData { id = "swarmer_king", name = "Swarmer King", arenaId = "greenfields", model = SpeciesId.Swarmer, scale = 2.8f, hpMultiplier = 120, damageMultiplier = 2.0, speed = 2.6f, summonCap = 4,
                mechanics = "Slams the ground (watch the red circle) and charges. Below half health he calls a few Swarmers. Hitting him right after a slam does extra damage.",
                phases = { P(1.0, 4.0f, false, SpeciesId.Swarmer, 0, BossMove.Slam, BossMove.Charge), P(0.5, 3.5f, true, SpeciesId.Swarmer, 3, BossMove.Slam, BossMove.Summon, BossMove.Charge) } });
            // 2. projectiles and adds
            Add(new BossData { id = "broodmother", name = "Broodmother", arenaId = "overgrown_fields", model = SpeciesId.Skitter, scale = 3.2f, hpMultiplier = 200, damageMultiplier = 1.6, speed = 2.2f, summonCap = 8,
                mechanics = "Spits a fan of slow projectiles and keeps hatching Skitters. Kill the brood or burst her down while it is small.",
                phases = { P(1.0, 3.5f, false, SpeciesId.Skitter, 3, BossMove.Fan, BossMove.Summon), P(0.55, 3.0f, true, SpeciesId.Skitter, 4, BossMove.Fan, BossMove.Summon, BossMove.Nova) } });
            // 3. area attacks
            Add(new BossData { id = "ruin_sentinel", name = "Ruin Sentinel", arenaId = "forgotten_ruins", model = SpeciesId.Colossus, scale = 1.5f, hpMultiplier = 260, damageMultiplier = 2.2, speed = 1.8f, summonCap = 4,
                mechanics = "A slow stone guardian. Its slam and expanding ring must be stepped out of. It is vulnerable for a moment after each slam.",
                phases = { P(1.0, 3.5f, false, SpeciesId.Spitter, 0, BossMove.Slam, BossMove.Nova), P(0.5, 3.0f, true, SpeciesId.Spitter, 2, BossMove.Slam, BossMove.Nova, BossMove.Summon) } });
            // 4. mobility
            Add(new BossData { id = "wildwood_behemoth", name = "Wildwood Behemoth", arenaId = "wildwood", model = SpeciesId.Brute, scale = 3.4f, hpMultiplier = 320, damageMultiplier = 2.4, speed = 2.8f, summonCap = 6,
                mechanics = "Charges across the clearing, slams, and calls Swarmers. Keep moving and use the trees to break its charge lines.",
                phases = { P(1.0, 3.0f, false, SpeciesId.Swarmer, 0, BossMove.Charge, BossMove.Slam), P(0.66, 3.0f, true, SpeciesId.Swarmer, 4, BossMove.Charge, BossMove.Summon, BossMove.Slam), P(0.33, 2.4f, true, SpeciesId.Brute, 1, BossMove.Charge, BossMove.Slam, BossMove.Summon) } });
            // 5. support
            Add(new BossData { id = "ancient_elder", name = "Ancient Elder", arenaId = "ancient_grove", model = SpeciesId.Elder, scale = 3.0f, hpMultiplier = 380, damageMultiplier = 1.8, speed = 2.0f, summonCap = 8,
                mechanics = "Raises protective shields, fires fans of orbs and pulses damaging rings. Its summoned Skitters are strengthened while it lives.",
                phases = { P(1.0, 3.2f, false, SpeciesId.Skitter, 3, BossMove.Fan, BossMove.Nova), P(0.66, 3.0f, true, SpeciesId.Skitter, 4, BossMove.Fan, BossMove.Summon, BossMove.Nova), P(0.33, 2.6f, true, SpeciesId.Elder, 1, BossMove.Fan, BossMove.Nova, BossMove.Summon) } });
            // 6. combination
            Add(new BossData { id = "corrupted_guardian", name = "Corrupted Guardian", arenaId = "corrupted_forest", model = SpeciesId.Colossus, scale = 1.9f, hpMultiplier = 440, damageMultiplier = 2.5, speed = 2.2f, summonCap = 8,
                mechanics = "Slams, fires projectile fans and summons Spitters. Each phase adds a move; the last phase is fast.",
                phases = { P(1.0, 3.2f, false, SpeciesId.Spitter, 2, BossMove.Slam, BossMove.Fan), P(0.66, 2.8f, true, SpeciesId.Spitter, 3, BossMove.Slam, BossMove.Fan, BossMove.Summon), P(0.33, 2.2f, true, SpeciesId.Spitter, 4, BossMove.Charge, BossMove.Fan, BossMove.Nova, BossMove.Summon) } });
            // 7. heavy
            Add(new BossData { id = "grand_colossus", name = "Grand Colossus", arenaId = "guardians_domain", model = SpeciesId.Colossus, scale = 2.4f, hpMultiplier = 520, damageMultiplier = 3.0, speed = 1.9f, summonCap = 8,
                mechanics = "Huge slams, travelling shockwaves and rings. It summons Brutes in the last phase. Always leave room to move.",
                phases = { P(1.0, 3.2f, false, SpeciesId.Brute, 0, BossMove.Slam, BossMove.Shockwaves), P(0.66, 2.8f, true, SpeciesId.Brute, 2, BossMove.Slam, BossMove.Shockwaves, BossMove.Nova), P(0.33, 2.4f, true, SpeciesId.Brute, 3, BossMove.Slam, BossMove.Shockwaves, BossMove.Nova, BossMove.Summon) } });
            // 8. dimension boss
            Add(new BossData { id = "heart_of_the_wild", name = "Heart of the Wild", enrageAtFraction = 0.15, arenaId = "heart_of_grasslands", dimensionBoss = true, model = SpeciesId.Colossus, scale = 3.2f, hpMultiplier = 900, damageMultiplier = 3.5, speed = 2.0f, summonCap = 10,
                firstClearMoneyMultiplier = 2500, firstClearXpMultiplier = 2500, repeatMoneyMultiplier = 250, repeatXpMultiplier = 250, firstClearDrops = 5, repeatDrops = 2, firstClearRarityBonus = 2.0, repeatRarityBonus = 0.8,
                masteryXpFirst = 5000, masteryXpRepeat = 600, bossHuntingXpFirst = 2000, bossHuntingXpRepeat = 250,
                mechanics = "The ruler of Grasslands. Four phases using every move you have met: slams, charges, projectile fans, rings, shockwaves and mixed summons. Defeating it completes Grasslands.",
                phases = { P(1.0, 3.0f, false, SpeciesId.Swarmer, 0, BossMove.Slam, BossMove.Fan), P(0.75, 2.8f, true, SpeciesId.Brute, 2, BossMove.Charge, BossMove.Slam, BossMove.Summon), P(0.5, 2.4f, true, SpeciesId.Elder, 1, BossMove.Fan, BossMove.Nova, BossMove.Shockwaves, BossMove.Summon), P(0.25, 2.0f, true, SpeciesId.Colossus, 1, BossMove.Slam, BossMove.Charge, BossMove.Fan, BossMove.Nova, BossMove.Shockwaves, BossMove.Summon) } });
            AddExpansionBosses();
        }
    }
}
