using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// The move machine of one boss encounter. Phases start at fixed health fractions; every phase cycles through its own moves with a pause between them.
    /// A phase change gives a short damage-reduced shield window (and summons); heavy moves leave the boss briefly vulnerable. All timers use the director's
    /// simulation clock, so pausing the game pauses the fight. Summons have their own cap, give no rewards and are removed when the boss dies or the encounter resets.
    /// </summary>
    public sealed class BossController : MonoBehaviour
    {
        private enum State { Idle = 0, Windup, Charge, Recover }

        private ArenaEnemy e; private ArenaDirector d; private BossData data; private ArenaData arena;
        private int phaseIndex; private int moveCounter;
        private State state; private float stateTimer, nextMoveAt;
        private BossMove current;
        private Vector3 chargeDir; private float chargeLeft; private bool chargeHit;
        private float shieldUntil, vulnerableUntil;
        private readonly List<ArenaEnemy> summons = new List<ArenaEnemy>();

        public int PhaseNumber { get { return phaseIndex + 1; } }
        public int PhaseCount { get { return data.phases.Count; } }
        public bool ShieldActive { get; private set; }
        public bool VulnerableActive { get; private set; }
        public string CurrentMoveName { get { return state == State.Idle ? "" : current.ToString(); } }
        public BossData Data { get { return data; } }
        public int SummonCount { get { Prune(); return summons.Count; } }

        public void Setup(ArenaEnemy enemy, ArenaDirector director, BossData boss, ArenaData a)
        {
            e = enemy; d = director; data = boss; arena = a;
            phaseIndex = 0; state = State.Idle;
            nextMoveAt = d.SimTime + 2.5f;           // the entrance: it rises, then waits a moment before the first move
        }

        /// <summary>Returns true when the boss is busy with a move this frame (the generic chase is skipped).</summary>
        public bool Tick(float dt, float now, ArenaDirector director, float dist, Vector2 direct, ref float speed)
        {
            double max = e.Health.Health.Max; double fraction = max > 0d ? e.Health.Health.Current / max : 0d;
            while (phaseIndex + 1 < data.phases.Count && fraction <= data.phases[phaseIndex + 1].enterAtFraction) EnterPhase(phaseIndex + 1, now);

            ShieldActive = now < shieldUntil; VulnerableActive = now < vulnerableUntil;
            double scale = (ShieldActive ? data.shieldDamageScale : 1d) * (VulnerableActive ? data.vulnerableDamageScale : 1d) * (1d + director.BossHuntingBonus);
            e.Health.DamageTakenScale = scale;

            switch (state)
            {
                case State.Idle:
                    if (now >= nextMoveAt) { Begin(NextMove(), now, direct); return true; }
                    return false;
                case State.Windup:
                    stateTimer -= dt;
                    if (stateTimer <= 0f) Execute(now, direct);
                    return true;
                case State.Charge:
                    Charge(dt, now);
                    return true;
                default:
                    stateTimer -= dt;
                    if (stateTimer <= 0f) { state = State.Idle; nextMoveAt = now + data.phases[phaseIndex].moveInterval; }
                    return true;
            }
        }

        private BossMove NextMove() { BossPhase p = data.phases[phaseIndex]; return p.moves[moveCounter++ % p.moves.Length]; }

        private void EnterPhase(int index, float now)
        {
            phaseIndex = index;
            BossPhase p = data.phases[index];
            if (p.shieldOnEnter) shieldUntil = now + data.shieldSeconds;
            if (p.summonCount > 0) SpawnSummons(p.summonSpecies, p.summonCount);
            d.Announce(data.name + " - phase " + (index + 1), true);
            InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.BossPhase);
        }

        private void Begin(BossMove move, float now, Vector2 direct)
        {
            current = move; state = State.Windup;
            Vector3 pos = transform.position;
            Color warn = new Color(1f, 0.25f, 0.15f, 0.5f);
            switch (move)
            {
                case BossMove.Slam:
                    stateTimer = 1.2f; d.Fx.AddCircle(pos, 5.5f + e.BaseScale, stateTimer, e.Damage, e, now, warn); break;
                case BossMove.Fan:
                    stateTimer = 0.8f; d.Fx.AddLine(pos, new Vector3(direct.x, 0f, direct.y), 22f, 0.3f, stateTimer, e, now, warn); break;
                case BossMove.Charge:
                    stateTimer = 0.95f; chargeDir = new Vector3(direct.x, 0f, direct.y); chargeLeft = 18f; chargeHit = false;
                    d.Fx.AddLine(pos, chargeDir, 18f, 2.4f, stateTimer, e, now, warn); break;
                case BossMove.Summon:
                    stateTimer = 0.9f; break;
                case BossMove.Nova:
                    stateTimer = 1.0f; d.Fx.AddCircle(pos, 3.2f, stateTimer, 0d, e, now, new Color(1f, 0.6f, 0.15f, 0.4f)); break;
                default:    // Shockwaves: three circles marching towards the player
                    stateTimer = 1.8f;
                    Vector3 dir = new Vector3(direct.x, 0f, direct.y);
                    for (int i = 0; i < 3; i++) d.Fx.AddCircle(pos + dir * (5f + i * 6f), 5f, 0.9f + i * 0.45f, e.Damage * 0.8d, e, now, warn);
                    break;
            }
        }

        private void Execute(float now, Vector2 direct)
        {
            Vector3 pos = transform.position;
            switch (current)
            {
                case BossMove.Slam:
                    EndMove(now, true); break;
                case BossMove.Fan:
                {
                    Vector3 aim = d.PlayerPosition - pos; aim.y = 0f;
                    for (int i = -2; i <= 2; i++) d.Fx.FireProjectile(pos, Quaternion.Euler(0f, i * 12f, 0f) * aim, 10f, e.Damage * 0.45d, 3.5f);
                    EndMove(now, false); break;
                }
                case BossMove.Charge:
                    state = State.Charge; break;
                case BossMove.Summon:
                {
                    BossPhase p = data.phases[phaseIndex];
                    SpawnSummons(p.summonSpecies, Mathf.Max(2, p.summonCount));
                    EndMove(now, false); break;
                }
                case BossMove.Nova:
                    for (int i = 0; i < 16; i++) d.Fx.FireProjectile(pos, Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, 8f, e.Damage * 0.35d, 3f);
                    EndMove(now, true); break;
                default:
                    EndMove(now, false); break;
            }
        }

        private void Charge(float dt, float now)
        {
            float step = 20f * dt;
            Vector3 pos = transform.position;
            Vector3 np = d.ClampToArena(pos + chargeDir * step);
            bool blocked = d.Nav != null && d.Nav.IsBlocked(np.x, np.z);
            if (!blocked) transform.position = np;
            chargeLeft -= step;
            transform.rotation = Quaternion.LookRotation(chargeDir, Vector3.up);
            Vector3 pp = d.PlayerPosition;
            float dx = pp.x - transform.position.x, dz = pp.z - transform.position.z;
            if (!chargeHit && dx * dx + dz * dz < 2.4f * 2.4f) { chargeHit = true; d.HitPlayer(e.Damage * 1.2d); }
            if (chargeLeft <= 0f || blocked) EndMove(now, true);
        }

        private void EndMove(float now, bool heavy)
        {
            state = State.Recover; stateTimer = 0.6f;
            if (heavy) vulnerableUntil = now + data.vulnerableSeconds;
        }

        private void SpawnSummons(SpeciesId species, int count)
        {
            Prune();
            for (int i = 0; i < count && summons.Count < data.summonCap; i++)
            {
                ArenaEnemy s = d.SpawnSummon(species, transform.position);
                if (s != null) summons.Add(s);
            }
        }

        private void Prune() { for (int i = summons.Count - 1; i >= 0; i--) if (summons[i] == null || summons[i].IsDead) summons.RemoveAt(i); }

        public void RemoveSummons()
        {
            for (int i = 0; i < summons.Count; i++) if (summons[i] != null) { summons[i].Silent = true; Destroy(summons[i].gameObject); }
            summons.Clear();
        }
    }
}
