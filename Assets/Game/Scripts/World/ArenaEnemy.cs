using InfinityForge.Characters;
using InfinityForge.Combat;
using InfinityForge.Enemies;
using InfinityForge.Maps;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// A Phase 8 enemy: the base Enemy prefab (body, collider, health, minimap marker) driven by the <see cref="ArenaDirector"/>. It has no Update of its own; the
    /// director ticks every enemy in one loop (cheap, staggered, easy to pause). Statistics are FIXED by arena, species and classification: nothing here reads the player's strength.
    /// </summary>
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ArenaEnemy : MonoBehaviour
    {
        private enum Phase { Move = 0, Windup }

        public ArenaDirector Director { get; private set; }
        public ArenaData Arena { get; private set; }
        public SpeciesDef Species { get; private set; }
        public ClassDef Class { get; private set; }
        public Classification Classification { get; private set; }
        public BossData Boss { get; private set; }
        public BossController BossLogic { get; private set; }
        public bool IsSummon { get; private set; }
        public bool IsDead { get; private set; }
        public bool Silent { get; set; }               // removed without rewards (travel, population cut, boss reset, summons)
        public int Slot = -1;
        public double Damage, MaxHealth;
        public float Speed;
        public float BaseScale;
        public float Radius = 0.6f;
        public Damageable Health { get; private set; }
        public float SpawnedAt, FirstDamagedAt = -1f;

        private EnemyController controller;
        private Transform model;
        private Phase phase;
        private float phaseTimer, attackCooldown, nextLos, buffedUntil, zigzagSeed;
        private bool hasLos = true;
        private Vector2 separation;
        private int separationFrame;
        private Transform ring, barRoot, barFill;
        private float lastBarFraction = 1f;
        private bool buffTinted;
        private static MaterialPropertyBlock blockStore;
        private static MaterialPropertyBlock block { get { return blockStore ?? (blockStore = new MaterialPropertyBlock()); } }   // created on first use: Unity forbids creating it in a MonoBehaviour static initializer

        public bool IsBuffed(float now) { return now < buffedUntil; }
        public void Buff(float until) { if (until > buffedUntil) buffedUntil = until; }
        public Vector3 Position { get { return transform.position; } }

        // ------------------------------------------------------------------------------------------------ setup

        public void Setup(ArenaDirector director, ArenaData arena, SpeciesId species, Classification cls, BossData boss, bool summon, float now)
        {
            Director = director; Arena = arena; Species = Species_Get(species); Classification = cls; Class = Classes.Get(cls); Boss = boss; IsSummon = summon;
            SpawnedAt = now; zigzagSeed = Random.value * 6.28f;
            controller = GetComponent<EnemyController>();
            controller.ExternalControl = true;
            Health = GetComponent<Damageable>();

            double hp, dmg; float speed; float scale;
            if (boss != null)
            {
                hp = boss.HealthIn(arena); dmg = boss.DamageIn(arena); speed = boss.speed; scale = boss.scale;
            }
            else
            {
                hp = arena.enemyHealth * Species.hp * Class.hp;
                dmg = arena.enemyDamage * Species.damage * Class.damage;
                speed = Species.speed * (float)Class.speed;
                scale = Species.scale * Class.scale;
            }
            MaxHealth = hp; Damage = dmg; Speed = speed; BaseScale = scale;
            Radius = 0.6f * scale;

            Health.Initialize(hp);                                  // Initialize creates a new Health object: subscribe after it
            Health.RewardScale = summon ? 0.1d : System.Math.Max(0.1d, System.Math.Min(1e6d, arena.xpPerKill * Species.xp * Class.xp / 5d));
            Health.Health.Died += OnDied;
            Health.Health.Damaged += OnDamaged;
            transform.localScale = Vector3.one * scale;

            SwapModel(species, arena, boss);
            if (Species.id == SpeciesId.Elder && boss == null) BuildAuraRing();
            if (cls != Classification.Normal && !summon) { controller.ReplaceMarker(Class.marker, MapMarkerStyle.ColorOf(Class.marker)); BuildIndicators(); }
            attackCooldown = Random.value * Species.attackInterval;
            if (boss != null) { BossLogic = gameObject.AddComponent<BossController>(); BossLogic.Setup(this, director, boss, arena); }
        }

        private static SpeciesDef Species_Get(SpeciesId id) { return World.Species.Get(id); }

        private void SwapModel(SpeciesId species, ArenaData arena, BossData boss)
        {
            Phase8Registry reg = WorldAssets.Registry;
            GameObject prefab = reg != null && boss != null ? reg.BossCharacter(boss.id) : null;
            if (prefab == null && reg != null) prefab = reg.Character(arena != null ? arena.dimensionId : null, species);
            if (prefab == null) return;                              // no registry: keep the base model (documented fallback)
            var animators = GetComponentsInChildren<ProceduralCharacterAnimator>(true);
            for (int i = 0; i < animators.Length; i++) if (animators[i] != null) Destroy(animators[i].gameObject);
            GameObject m = Instantiate(prefab, transform);
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
            model = m.transform;
        }

        private void BuildIndicators()
        {
            Color c = MapMarkerStyle.ColorOf(Class.marker);
            Phase8Registry reg = WorldAssets.Registry;
            var rg = GameObject.CreatePrimitive(PrimitiveType.Cylinder); rg.name = "ClassRing";
            Collider col = rg.GetComponent<Collider>(); if (col != null) Destroy(col);
            rg.transform.SetParent(transform, false);
            rg.transform.localPosition = new Vector3(0f, 0.04f / Mathf.Max(0.1f, BaseScale), 0f);
            float d = 2.4f; rg.transform.localScale = new Vector3(d, 0.01f, d);
            var rr = rg.GetComponent<Renderer>(); if (reg != null && reg.telegraphMaterial != null) rr.sharedMaterial = reg.telegraphMaterial;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetColor(rr, new Color(c.r / 255f, c.g / 255f, c.b / 255f, 0.6f));
            ring = rg.transform;

            // world health bar (elite and above only)
            var root = new GameObject("HealthBar"); root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, 2.9f, 0f);
            barRoot = root.transform;
            Transform back = MakeBarPart(root.transform, "Back", new Color(0.28f, 0.03f, 0.03f, 1f), reg);
            back.localScale = new Vector3(1.6f, 0.2f, 0.02f);
            back.localPosition = new Vector3(0f, 0f, 0.06f);
            barFill = MakeBarPart(root.transform, "Fill", new Color(0.92f, 0.12f, 0.12f, 1f), reg);   // health is always red; the class colour is on the ring
            barFill.localScale = new Vector3(1.5f, 0.12f, 0.03f);
            barFill.localPosition = new Vector3(0f, 0f, -0.06f);
        }

        private void BuildAuraRing()
        {
            Phase8Registry reg = WorldAssets.Registry;
            var rg = GameObject.CreatePrimitive(PrimitiveType.Cylinder); rg.name = "AuraRing";
            Collider col = rg.GetComponent<Collider>(); if (col != null) Destroy(col);
            rg.transform.SetParent(transform, false);
            float diameter = Species.radius * 2f / Mathf.Max(0.1f, BaseScale);
            rg.transform.localPosition = new Vector3(0f, 0.03f / Mathf.Max(0.1f, BaseScale), 0f);
            rg.transform.localScale = new Vector3(diameter, 0.005f, diameter);
            var rr = rg.GetComponent<Renderer>(); if (reg != null && reg.telegraphMaterial != null) rr.sharedMaterial = reg.telegraphMaterial;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetColor(rr, new Color(0.3f, 1f, 0.45f, 0.16f));
        }

        private Transform MakeBarPart(Transform parent, string name, Color color, Phase8Registry reg)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
            Collider col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>(); if (reg != null && reg.projectileMaterial != null) r.sharedMaterial = reg.projectileMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetColor(r, color);
            return go.transform;
        }

        private static void SetColor(Renderer r, Color c) { r.GetPropertyBlock(block); block.SetColor("_BaseColor", c); block.SetColor("_Color", c); r.SetPropertyBlock(block); }

        // ------------------------------------------------------------------------------------------------ events

        private void OnDamaged(double amount)
        {
            if (FirstDamagedAt < 0f) FirstDamagedAt = Director != null ? Director.SimTime : 0f;
            if (Director != null) Director.RecordDamageDealt(this, amount);
            if (barFill != null && Health.Health.Max > 0d)
            {
                float f = Mathf.Clamp01((float)(Health.Health.Current / Health.Health.Max));
                lastBarFraction = f;
                barFill.localScale = new Vector3(1.5f * f, 0.12f, 0.03f);
                barFill.localPosition = new Vector3(-0.75f * (1f - f), 0f, -0.06f);
            }
        }

        private void OnDied()
        {
            if (IsDead) return;
            IsDead = true;
            if (Director != null) Director.EnemyDied(this);
        }

        private void OnDestroy()
        {
            if (Director != null) Director.Unregister(this);
            if (Health != null && Health.Health != null) { Health.Health.Died -= OnDied; Health.Health.Damaged -= OnDamaged; }
        }

        // ------------------------------------------------------------------------------------------------ per-frame logic (called by the director)

        public void Tick(float dt, float now, ArenaDirector d)
        {
            if (IsDead || controller == null || controller.IsSpawning) return;
            Vector3 pos = transform.position, target = d.PlayerPosition;
            float tx = target.x - pos.x, tz = target.z - pos.z;
            float dist = Mathf.Sqrt(tx * tx + tz * tz);
            if (dist < 0.001f) return;
            Vector2 direct = new Vector2(tx / dist, tz / dist);
            bool boss = BossLogic != null;

            attackCooldown -= dt;
            if (barRoot != null && d.CameraRotation != null) barRoot.rotation = d.CameraRotation.Value;
            bool calm = InfinityForge.Presentation.VisualPreferencesStore.Current.reducedMotion;
            if (ring != null) { float pulse = calm ? 1f : 1f + 0.08f * Mathf.Sin(now * 4f + zigzagSeed); ring.localScale = new Vector3(2.4f * pulse, 0.01f, 2.4f * pulse); }

            // line of sight (cached, staggered)
            if (now >= nextLos) { hasLos = d.Nav == null || d.Nav.LineClear(pos.x, pos.z, target.x, target.z); nextLos = now + 0.25f + (Slot & 3) * 0.04f; }

            // separation (staggered: every third frame per enemy)
            if (d.Grid != null && ((Time.frameCount + Slot) % 3) == 0)
            {
                float px, pz;
                d.Grid.Separation(Slot, pos.x, pos.z, Radius * 2.2f + 0.4f, out px, out pz, 5);
                separation = new Vector2(px, pz);
                separationFrame = Time.frameCount;
            }

            float speed = Speed * (IsBuffed(now) ? 1.15f : 1f);
            bool buffed = IsBuffed(now);
            if (buffed != buffTinted) { buffTinted = buffed; TintBuff(buffed); }
            double damage = Damage * (buffed ? 1.2d : 1d);

            if (boss && BossLogic.Tick(dt, now, d, dist, direct, ref speed)) { ApplyMove(pos, direct * 0f, 0f, dt, d, direct); return; }

            Vector2 move = Vector2.zero;
            if (phase == Phase.Windup)
            {
                phaseTimer -= dt;
                float pulse = InfinityForge.Presentation.VisualPreferencesStore.Current.reducedFlashes ? 1.06f : 1f + 0.08f * Mathf.Sin(now * 30f);
                transform.localScale = Vector3.one * BaseScale * pulse;
                if (phaseTimer <= 0f) { transform.localScale = Vector3.one * BaseScale; phase = Phase.Move; FinishAttack(d, now, damage, direct); }
                ApplyMove(pos, Vector2.zero, 0f, dt, d, direct);
                return;
            }

            Behavior behavior = boss ? Behavior.Melee : Species.behavior;   // bosses use their own move set (BossController) plus a plain melee
            switch (behavior)
            {
                case Behavior.Ranged:
                {
                    float pref = Species.preferredDistance;
                    if (dist > pref + 1.5f) move = Approach(direct, d, pos);
                    else if (dist < pref - 1.5f) move = -direct;
                    else move = new Vector2(-direct.y, direct.x) * ((Slot & 1) == 0 ? 0.5f : -0.5f);
                    if (hasLos && dist <= pref + 5f && attackCooldown <= 0f && d.Fx != null) BeginWindup(Species.windup, d, now, direct);
                    break;
                }
                case Behavior.Support:
                {
                    float pref = Species.preferredDistance;
                    if (dist > pref + 2f) move = Approach(direct, d, pos); else if (dist < pref - 2f) move = -direct * 0.6f;
                    MeleeIfClose(dist, damage, d, now);
                    break;
                }
                case Behavior.Heavy:
                case Behavior.Stomper:
                {
                    move = Approach(direct, d, pos);
                    float trigger = behavior == Behavior.Heavy ? Species.attackRange : Species.attackRange * 0.9f;
                    if (dist <= trigger && attackCooldown <= 0f && hasLos) BeginWindup(Species.windup, d, now, direct);
                    if (dist <= Species.attackRange * 0.7f) move *= 0.2f;
                    break;
                }
                case Behavior.Skirmisher:
                {
                    move = Approach(direct, d, pos);
                    Vector2 perp = new Vector2(-direct.y, direct.x);
                    move += perp * Mathf.Sin(now * 6f + zigzagSeed) * 0.7f;
                    MeleeIfClose(dist, damage, d, now);
                    break;
                }
                default:
                {
                    move = dist > Species.attackRange * 0.9f ? Approach(direct, d, pos) : Vector2.zero;
                    MeleeIfClose(dist, damage, d, now);
                    break;
                }
            }
            if (separation.sqrMagnitude > 0f) move += separation * 0.8f;
            ApplyMove(pos, move, speed, dt, d, direct);
        }

        // Phase 11 anti-stuck: when an enemy that wants to move makes almost no progress for a short time (a corner, a rock edge, a crowd against a wall), it follows the
        // shared flow field for a second even with line of sight, and is pushed out when it ends up inside a blocked cell. Costs one comparison per move.
        private float stuckTime, flowUntil;
        private Vector2 lastStuckPos;

        private Vector2 Approach(Vector2 direct, ArenaDirector d, Vector3 pos)
        {
            if (d.Nav != null && Time.time < flowUntil)
            {
                Vector2 f = d.Nav.Direction(pos.x, pos.z);
                if (f.sqrMagnitude > 0.01f) return f;
            }
            if (hasLos || d.Nav == null) return direct;
            Vector2 flow = d.Nav.Direction(pos.x, pos.z);
            return flow.sqrMagnitude > 0.01f ? flow : direct;
        }

        private void MeleeIfClose(float dist, double damage, ArenaDirector d, float now)
        {
            if (dist > Species.attackRange + (Boss != null ? 2f : 0f) || attackCooldown > 0f || !hasLos) return;
            d.HitPlayer(damage);
            attackCooldown = Species.attackInterval;
            controller.RaiseAttacked();
        }

        private void BeginWindup(float windup, ArenaDirector d, float now, Vector2 direct)
        {
            phase = Phase.Windup; phaseTimer = windup;
            controller.RaiseAttacked();
            Color warn = new Color(1f, 0.25f, 0.15f, 0.5f);
            if (Species.behavior == Behavior.Ranged)
                d.Fx.AddLine(transform.position, new Vector3(direct.x, 0f, direct.y), Mathf.Min(18f, Species.attackRange + 4f), 0.25f, windup, this, now, warn);
            else
                d.Fx.AddCircle(transform.position, Species.radius > 0f ? Species.radius : 2f, windup, Damage * (IsBuffed(now) ? 1.2d : 1d), this, now, warn);
        }

        private void FinishAttack(ArenaDirector d, float now, double damage, Vector2 direct)
        {
            attackCooldown = Species.attackInterval;
            if (Species.behavior == Behavior.Ranged && d.Fx != null)
            {
                Vector3 aim = d.PlayerPosition - transform.position; aim.y = 0f;
                if (d.Fx.FireProjectile(transform.position, aim, 11f, damage, 3.5f)) InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.EnemyShoot);
            }
        }

        private void ApplyMove(Vector3 pos, Vector2 move, float speed, float dt, ArenaDirector d, Vector2 facing)
        {
            Vector3 np = pos;
            if (move.sqrMagnitude > 0.0001f && speed > 0f)
            {
                if (move.magnitude > 1f) move.Normalize();
                float nx = pos.x + move.x * speed * dt, nz = pos.z + move.y * speed * dt;
                // solid scenery blocks movement (checked on the coarse grid); slide along an axis when the diagonal is blocked
                if (d.Nav != null && d.Nav.IsBlocked(nx, nz))
                {
                    if (!d.Nav.IsBlocked(nx, pos.z)) nz = pos.z;
                    else if (!d.Nav.IsBlocked(pos.x, nz)) nx = pos.x;
                    else { nx = pos.x; nz = pos.z; }
                }
                np = new Vector3(nx, pos.y, nz);
                np = d.ClampToArena(np);
                transform.position = np;
                TrackProgress(pos, np, speed * dt, dt, d);
            }
            Vector2 look = move.sqrMagnitude > 0.01f && phase == Phase.Move ? move : facing;
            if (look.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(look.x, 0f, look.y), Vector3.up), Mathf.Clamp01(dt * 10f));
        }

        private void TrackProgress(Vector3 from, Vector3 to, float wanted, float dt, ArenaDirector d)
        {
            if (d.Nav == null || wanted <= 0.0001f) return;
            float moved = new Vector2(to.x - from.x, to.z - from.z).magnitude;
            if (moved < wanted * 0.25f) stuckTime += dt; else stuckTime = Mathf.Max(0f, stuckTime - dt * 2f);
            if (stuckTime > 0.5f) { flowUntil = Time.time + 1.2f; stuckTime = 0f; }
            if (d.Nav.IsBlocked(to.x, to.z))
            {
                int c = d.Nav.NearestWalkable(to.x, to.z);
                if (c >= 0) { Vector2 p = d.Nav.Centre(c); Vector3 np2 = new Vector3(Mathf.Lerp(to.x, p.x, 0.35f), to.y, Mathf.Lerp(to.z, p.y, 0.35f)); transform.position = np2; }
            }
        }

        private void TintBuff(bool on)
        {
            // small readable cue: a green tint on the model while the Elder's aura is active
            var renderers = GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r.transform == ring) continue;
                if (barRoot != null && r.transform.IsChildOf(barRoot)) continue;
                if (on)
                {
                    Color c = Color.white; var m = r.sharedMaterial;
                    if (m != null && m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
                    SetColor(r, Color.Lerp(c, new Color(0.45f, 1f, 0.45f), 0.35f));
                }
                else r.SetPropertyBlock(null);
            }
        }
    }
}
