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
        // Phase 11: timed projectile events (spiral, barrage), the barrier window and enrage
        private struct Shot { public float at; public Vector3 dir; public float speed; public double damage; public float life; }
        private readonly List<Shot> shots = new List<Shot>();
        private float barrierUntil; private bool barrierActive;
        public bool Enraged { get; private set; }
        private float spiralAngle;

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

            if (!Enraged && data.enrageAtFraction > 0d && fraction <= data.enrageAtFraction) Enrage();
            if (Enraged) speed *= data.enrageSpeedScale;
            TickShots(now);
            if (barrierActive && (now >= barrierUntil || SummonCount == 0))      // the barrier falls when its adds are dead (or time runs out), then the boss is exposed
            {
                barrierActive = false; shieldUntil = now; vulnerableUntil = now + data.vulnerableSeconds * 1.6f;
                d.Announce(data.name + " is exposed!", false);
            }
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
                    if (stateTimer <= 0f) { state = State.Idle; nextMoveAt = now + Interval(); }
                    return true;
            }
        }

        private void Enrage()
        {
            Enraged = true; e.Damage *= data.enrageDamageScale;
            d.Announce(data.name + " is enraged!", true);
            InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.BossEnrage);
        }

        private float Interval() { return data.phases[phaseIndex].moveInterval * (Enraged ? data.enrageIntervalScale : 1f); }

        private void TickShots(float now)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                if (shots[i].at > now) continue;
                d.Fx.FireProjectile(transform.position, shots[i].dir, shots[i].speed, shots[i].damage, shots[i].life);
                shots.RemoveAt(i);
            }
        }

        private void Schedule(float at, Vector3 dir, float speed, double damage, float life) { if (shots.Count < 80) shots.Add(new Shot { at = at, dir = dir, speed = speed, damage = damage, life = life }); }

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
                case BossMove.Meteors:
                {
                    // ground-targeted fall zones: the first lands on where the player stands now, the rest around them (readable: every zone is a red circle with its own timer)
                    stateTimer = 1.4f;
                    Vector3 pp = d.PlayerPosition;
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 off = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(3f, 8f);
                        Vector3 at = d.ClampToArena(new Vector3(pp.x + off.x, 0f, pp.z + off.y));
                        d.Fx.AddCircle(at, 3.0f, 1.2f + i * 0.2f, e.Damage * 0.9d, e, now, warn);
                    }
                    break;
                }
                case BossMove.Spiral:
                    stateTimer = 0.7f; d.Fx.AddCircle(pos, 2.4f, stateTimer, 0d, e, now, new Color(1f, 0.6f, 0.15f, 0.4f)); break;
                case BossMove.Barrage:
                    stateTimer = 0.7f; d.Fx.AddLine(pos, new Vector3(direct.x, 0f, direct.y), 20f, 0.5f, stateTimer, e, now, warn); break;
                case BossMove.Cross:
                {
                    stateTimer = 1.3f; float rot = (moveCounter % 2) * 45f;
                    for (int i = 0; i < 4; i++) d.Fx.AddLine(pos, Quaternion.Euler(0f, rot + i * 90f, 0f) * Vector3.forward, 26f, 2.0f, stateTimer, e, now, warn);
                    break;
                }
                case BossMove.Leap:
                {
                    stateTimer = 1.2f; chargeDir = d.ClampToArena(d.PlayerPosition); chargeDir.y = 0f;     // chargeDir holds the landing point for a leap
                    d.Fx.AddCircle(chargeDir, 4.5f, stateTimer, e.Damage * 1.1d, e, now, warn);
                    break;
                }
                case BossMove.Barrier:
                    stateTimer = 0.7f; d.Fx.AddCircle(pos, 3.0f, stateTimer, 0d, e, now, new Color(0.3f, 0.7f, 1f, 0.4f)); break;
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
                case BossMove.Meteors:
                    EndMove(now, false); break;
                case BossMove.Spiral:
                {
                    for (int i = 0; i < 24; i++) Schedule(now + i * 0.1f, Quaternion.Euler(0f, spiralAngle + i * 17f, 0f) * Vector3.forward, 8.5f, e.Damage * 0.3d, 3.5f);
                    spiralAngle += 40f;
                    EndMove(now, false); break;
                }
                case BossMove.Barrage:
                {
                    Vector3 aim = d.PlayerPosition - pos; aim.y = 0f; if (aim.sqrMagnitude < 0.01f) aim = Vector3.forward;
                    InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.BossBarrage);
                    for (int burst = 0; burst < 3; burst++)
                        for (int k = -1; k <= 1; k++) Schedule(now + burst * 0.35f, Quaternion.Euler(0f, k * 7f, 0f) * aim, 13f, e.Damage * 0.35d, 3f);
                    EndMove(now, false); break;
                }
                case BossMove.Cross:
                    EndMove(now, true); break;
                case BossMove.Leap:
                    transform.position = chargeDir; InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.BossLeap); EndMove(now, true); break;
                case BossMove.Barrier:
                {
                    BossPhase p = data.phases[phaseIndex];
                    barrierActive = true; barrierUntil = now + data.shieldSeconds * 3f; shieldUntil = barrierUntil;
                    SpawnSummons(p.summonSpecies, Mathf.Max(2, p.summonCount));
                    if (SummonCount == 0) { barrierActive = false; shieldUntil = now; }
                    else { d.Announce(data.name + " is shielded: defeat its adds!", false); InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.BossBarrier); }
                    EndMove(now, false); break;
                }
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
