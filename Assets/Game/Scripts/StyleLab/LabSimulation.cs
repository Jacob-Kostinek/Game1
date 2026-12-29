#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.StyleLab
{
    public struct LabPreset
    {
        public string name;
        public int enemies, projectiles, loot, numbers;
        public LabPreset(string n, int e, int p, int l, int d) { name = n; enemies = e; projectiles = p; loot = l; numbers = d; }
    }

    /// <summary>Result of one manual shot (Camera Lab V1.4): what the cursor pointed at vs. where the bullet actually went.</summary>
    public struct LabShot
    {
        public int intended;        // enemy under the cursor ray (collider pick), -1 if none
        public int hit;             // enemy the bullet actually hit, -1 if none
        public float angleErrorDeg; // angle between bullet direction and direction to the intended enemy's centre (-1 if none)
        public float lineMiss;      // distance of the intended enemy's centre from the bullet line, metres (-1 if none)
        public LabKind intendedKind;
        public Vector3 origin, dir, impact;
        public float simTime;
        public LabShotOutcome outcome;
        public int obstacle;        // obstacle index that stopped the bullet, -1 if none
        public bool intendedOnLine; // the intended enemy's collider was somewhere on the bullet line
    }

    /// <summary>
    /// Cosmetic mock combat for the Style Lab (V1.2). Pure presentation: a deterministic fixed-step simulation (60 Hz, seeded
    /// System.Random) so the same preset looks the same in every style. It knows nothing about the real game (no damage,
    /// economy, saves or ScriptableObjects); numbers like hit points here are throw-away lab values.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class LabSimulation
    {
        public const float Dt = 1f / 60f;
        public const float AutoPlayerSpeed = 6f;

        public static readonly LabPreset[] Presets =
        {
            new LabPreset("Light", 10, 25, 10, 20),
            new LabPreset("Normal", 30, 75, 20, 60),
            new LabPreset("Heavy", 60, 150, 30, 120),
            new LabPreset("Extreme", 150, 300, 100, 250),
            new LabPreset("Stress", 300, 600, 200, 400)
        };

        public static readonly string[] WeaponNames = { "Pistol", "SMG", "Assault Rifle" };
        private static readonly float[] FireRate = { 3f, 12f, 8f };
        private static readonly int[] Damage = { 14, 7, 11 };
        private static readonly LabKind[] Pattern =
            { LabKind.Swarmer, LabKind.Swarmer, LabKind.Swarmer, LabKind.Swarmer, LabKind.Swarmer, LabKind.Brute, LabKind.Spitter };

        private class Enemy
        {
            public LabActor actor;
            public LabKind kind;
            public Vector3 pos;
            public float hp, maxHp, respawn, angle, stopDist, speed, spitCd;
            public bool alive, enabled;
        }

        private struct PendingHit { public float time; public int enemy; public int damage; public bool crit; public Vector3 point; }

        private readonly LabMaterials mats;
        private readonly Transform root;
        private readonly LabEffects fx;
        private System.Random rng;

        private LabActor player;
        private readonly Transform[] weapons = new Transform[3];
        private readonly Transform[] muzzles = new Transform[3];
        private int weaponIndex = 1;
        private Vector3 playerPos;
        private float playerYaw;
        private float fireCooldown;
        private Vector2 manualInput;
        private bool manual;

        private readonly List<Enemy> enemies = new List<Enemy>();
        private Transform enemyRoot;
        private readonly PendingHit[] hits = new PendingHit[256];
        private int hitCount;

        private readonly List<LootVisual> lootAlive = new List<LootVisual>();
        private readonly List<LootVisual>[] lootFree = new List<LootVisual>[7];
        private Transform lootRoot;
        private readonly List<LootVisual> showcase = new List<LootVisual>();

        private readonly List<LabActor> inspectActors = new List<LabActor>();
        private readonly List<Transform> inspectObjects = new List<Transform>();
        private readonly List<string> inspectNames = new List<string>();
        private readonly List<float> inspectHeights = new List<float>();
        private LabActor[] inspectAnimated = new LabActor[0];

        // ---- Camera Lab (V1.4) manual aiming; all off by default, so the Style Lab behaves exactly as before
        private bool manualAim;
        private bool fireHeld;
        private bool flatBullets;
        private bool staticLayout;
        private int layoutMode;     // 0 off, 1 rings, 2 line, 3 group, 4 cover
        public readonly System.Collections.Generic.List<LabObstacle> Obstacles = new System.Collections.Generic.List<LabObstacle>();
        private readonly System.Collections.Generic.List<LabRayHit> rayHits = new System.Collections.Generic.List<LabRayHit>(32);
        private Vector3 aimPoint;
        private int intendedEnemy = -1;
        private int highlightEnemy = -1;
        private float fireRateMultiplier = 1f;
        private int shotsFired;
        public System.Action<LabShot> ShotResolved;

        private int selected = -1;
        private int enemyTarget, projectileTarget, lootTarget, numberTarget;
        private float simTime;

        public float SimTime { get { return simTime; } }
        public Vector3 PlayerPosition { get { return playerPos; } }
        public int WeaponIndex { get { return weaponIndex; } }
        public bool Manual { get { return manual; } set { manual = value; } }
        public bool ManualAim { get { return manualAim; } set { manualAim = value; } }
        public bool FireHeld { get { return fireHeld; } set { fireHeld = value; } }
        public bool FlatBullets { get { return flatBullets; } set { flatBullets = value; } }
        public Vector3 AimPoint { get { return aimPoint; } set { aimPoint = value; } }
        public int IntendedEnemy { get { return intendedEnemy; } set { intendedEnemy = value; } }
        public int HighlightEnemy { get { return highlightEnemy; } set { highlightEnemy = value; } }
        public float FireRateMultiplier { get { return fireRateMultiplier; } set { fireRateMultiplier = Mathf.Clamp(value, 0.1f, 20f); } }
        public int ShotsFired { get { return shotsFired; } }
        public bool StaticLayout { get { return staticLayout; } }
        public int EnemySlots { get { return enemies.Count; } }
        public Vector3 MuzzlePosition { get { return muzzles[weaponIndex].position; } }
        public float PlayerYaw { get { return playerYaw; } }
        public float WeaponFireRate { get { return FireRate[weaponIndex] * fireRateMultiplier; } }

        public static float EnemyHeight(LabKind k) { return k == LabKind.Brute ? 2.6f : k == LabKind.Spitter ? 1.7f : 0.75f; }
        public static float EnemyRadius(LabKind k) { return k == LabKind.Brute ? 0.9f : k == LabKind.Spitter ? 0.55f : 0.38f; }

        /// <summary>Position/kind of enemy slot i if it is enabled and alive.</summary>
        public bool TryGetEnemy(int i, out Vector3 pos, out LabKind kind)
        {
            pos = Vector3.zero; kind = LabKind.Swarmer;
            if (i < 0 || i >= enemies.Count) return false;
            Enemy e = enemies[i];
            if (!e.enabled || !e.alive) return false;
            pos = e.pos; kind = e.kind;
            return true;
        }

        /// <summary>Fixed ring layout (8 directions x 4 distances) of stationary targets for the aim test; enemies do not move or spit.</summary>
        public void SetStaticLayout(bool on) { SetLayout(on ? 1 : 0); }

        /// <summary>0 off (moving enemies), 1 rings, 2 two lines of enemies, 3 dense group, 4 enemies behind the LabCoverLayout obstacles.</summary>
        public void SetLayout(int mode)
        {
            layoutMode = Mathf.Clamp(mode, 0, 4);
            staticLayout = layoutMode != 0;
            Reset();
        }
        public int LayoutMode { get { return layoutMode; } }

        /// <summary>All intersections of a bullet line with enemies and active obstacles within range, sorted by distance (nearest first).
        /// Ordinary projectiles use element 0 only; see LabRayHit for how other weapon behaviour can use the rest.</summary>
        public void RaycastShot(Vector3 origin, Vector3 dir, float range, System.Collections.Generic.List<LabRayHit> results)
        {
            results.Clear();
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.enabled || !e.alive) continue;
                float t;
                if (!LabCollision.RayVsCylinder(origin, dir, e.pos, EnemyRadius(e.kind), EnemyHeight(e.kind), range, out t)) continue;
                Vector3 p = origin + dir * t;
                float top = e.pos.y + EnemyHeight(e.kind);
                Vector3 n = p.y >= top - 0.002f ? Vector3.up : new Vector3(p.x - e.pos.x, 0f, p.z - e.pos.z).normalized;
                Insert(results, new LabRayHit { kind = LabHitKind.Enemy, index = i, t = t, point = p, normal = n });
            }
            for (int i = 0; i < Obstacles.Count; i++)
            {
                float t; Vector3 n;
                if (!Obstacles[i].Raycast(origin, dir, range, out t, out n)) continue;
                Insert(results, new LabRayHit { kind = LabHitKind.Obstacle, index = i, t = t, point = origin + dir * t, normal = n });
            }
        }

        private static void Insert(System.Collections.Generic.List<LabRayHit> list, LabRayHit h)
        {
            int i = list.Count;
            list.Add(h);
            while (i > 0 && list[i - 1].t > h.t) { list[i] = list[i - 1]; i--; }
            list[i] = h;
        }
        public int EnemyTarget { get { return enemyTarget; } }
        public int ProjectileTarget { get { return projectileTarget; } }
        public int LootTarget { get { return lootTarget; } }
        public int NumberTarget { get { return numberTarget; } }
        public int LootCount { get { return lootAlive.Count; } }
        public int InspectCount { get { return inspectNames.Count; } }
        public string InspectName(int i) { return inspectNames[i]; }
        public Vector3 InspectCenter { get { return InspectBase + Vector3.zero; } }

        public static readonly Vector3 InspectBase = new Vector3(0f, 0.2f, -30f);
        public static readonly Vector3 ShowcaseCenter = new Vector3(0f, 0f, -24f);

        public int AliveEnemies
        {
            get { int n = 0; for (int i = 0; i < enemies.Count; i++) if (enemies[i].enabled && enemies[i].alive) n++; return n; }
        }

        public LabSimulation(LabMaterials materials, Transform parent, LabEffects effects)
        {
            mats = materials; fx = effects;
            root = LabBuild.Empty(parent, "Lab Actors", Vector3.zero);
            enemyRoot = LabBuild.Empty(root, "Enemies", Vector3.zero);
            lootRoot = LabBuild.Empty(root, "Loot", Vector3.zero);
            for (int i = 0; i < lootFree.Length; i++) lootFree[i] = new List<LootVisual>();

            player = LabModels.BuildPlayer(mats, root);
            for (int i = 0; i < 3; i++)
            {
                weapons[i] = LabModels.BuildWeapon(mats, player.muzzle, i, out muzzles[i]);
                weapons[i].gameObject.SetActive(i == weaponIndex);
            }
            BuildShowcase();
            Reset();
        }

        // ---------------------------------------------------------------- showcase + inspect pedestal
        private void BuildShowcase()
        {
            Transform sc = LabBuild.Empty(root, "Showcase", ShowcaseCenter);
            for (int i = 0; i < 7; i++)
            {
                LootVisual v = LabLoot.Build(mats, sc, i);
                v.root.localPosition = new Vector3(-9f + i * 3f, 0f, 0f);
                v.phase = i * 0.7f;
                showcase.Add(v);
            }

            Material ped = mats.Lit(new Color(0.45f, 0.47f, 0.52f), 0.4f);
            LabBuild.Part(root, LabMeshes.Cylinder, "Pedestal", InspectBase + new Vector3(0f, -0.1f, 0f), new Vector3(2.6f, 0.1f, 2.6f), Vector3.zero, ped, null, true);

            AddInspectActor("Player", LabModels.BuildPlayer(mats, root), 1.0f, true);
            AddInspectActor("Swarmer", LabModels.BuildSwarmer(mats, root), 0.3f, false);
            AddInspectActor("Brute", LabModels.BuildBrute(mats, root), 1.3f, false);
            AddInspectActor("Spitter", LabModels.BuildSpitter(mats, root), 1.0f, false);
            Transform m;
            for (int i = 0; i < 3; i++)
            {
                Transform w = LabModels.BuildWeapon(mats, root, i, out m);
                w.position = InspectBase + new Vector3(0f, 0.7f, 0f);
                w.rotation = Quaternion.Euler(0f, 0f, 0f);
                w.gameObject.SetActive(false);
                inspectObjects.Add(w);
                inspectNames.Add(WeaponNames[i]);
                inspectHeights.Add(0.85f);
            }
            inspectAnimated = inspectActors.ToArray();
            SetInspect(-1);
        }

        private void AddInspectActor(string name, LabActor a, float height, bool armed)
        {
            a.root.position = InspectBase;
            if (armed)
            {
                Transform mz;
                Transform w = LabModels.BuildWeapon(mats, a.muzzle, 1, out mz);
                w.gameObject.SetActive(true);
            }
            a.root.gameObject.SetActive(false);
            inspectActors.Add(a);
            inspectObjects.Add(a.root);
            inspectNames.Add(name);
            inspectHeights.Add(height);
        }

        public void SetInspect(int index)
        {
            for (int i = 0; i < inspectObjects.Count; i++) inspectObjects[i].gameObject.SetActive(i == index);
        }

        public Vector3 InspectLookPoint(int index)
        {
            if (index < 0 || index >= inspectHeights.Count) return InspectBase + Vector3.up;
            return InspectBase + new Vector3(0f, inspectHeights[index], 0f);
        }

        // ---------------------------------------------------------------- setup
        public void SetWeapon(int index)
        {
            weaponIndex = Mathf.Clamp(index, 0, 2);
            for (int i = 0; i < 3; i++) weapons[i].gameObject.SetActive(i == weaponIndex);
        }

        public void SetTargets(int enemyCount, int projectileCount, int lootCount, int numberCount)
        {
            enemyTarget = Mathf.Clamp(enemyCount, 0, 300);
            projectileTarget = Mathf.Clamp(projectileCount, 0, 700);
            lootTarget = Mathf.Clamp(lootCount, 0, 250);
            numberTarget = Mathf.Clamp(numberCount, 0, 400);
            ApplyEnemyCount();
            TrimLoot();
            fx.LimitNumbers(numberTarget);
        }

        private void ApplyEnemyCount()
        {
            while (enemies.Count < enemyTarget) CreateEnemy(enemies.Count);
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                bool want = i < enemyTarget;
                if (want && !e.enabled) { e.enabled = true; Respawn(e); }
                else if (!want && e.enabled) { e.enabled = false; e.actor.root.gameObject.SetActive(false); }
            }
        }

        private void CreateEnemy(int i)
        {
            LabKind kind = Pattern[i % Pattern.Length];
            Enemy e = new Enemy { kind = kind };
            switch (kind)
            {
                case LabKind.Brute: e.actor = LabModels.BuildBrute(mats, enemyRoot); e.maxHp = 420f; e.speed = 1.7f; e.stopDist = 3f + (i / 7 % 3) * 0.9f; break;
                case LabKind.Spitter: e.actor = LabModels.BuildSpitter(mats, enemyRoot); e.maxHp = 90f; e.speed = 2.4f; e.stopDist = 9f + (i % 3); break;
                default: e.actor = LabModels.BuildSwarmer(mats, enemyRoot); e.maxHp = 30f; e.speed = 4.2f; e.stopDist = 1.8f + (i % 5) * 0.55f; break;
            }
            e.angle = i * 2.399963f;
            e.actor.phase = i * 0.37f;
            e.enabled = false;
            e.alive = false;
            e.actor.root.gameObject.SetActive(false);
            enemies.Add(e);
        }

        private void Respawn(Enemy e)
        {
            if (staticLayout) { PlaceStatic(e); return; }
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = 15f + (float)rng.NextDouble() * 7f;
            e.pos = playerPos + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            e.pos.y = 0f;
            e.hp = e.maxHp;
            e.alive = true;
            e.spitCd = 1f + (float)rng.NextDouble() * 2f;
            e.actor.root.position = e.pos;
            e.actor.root.gameObject.SetActive(true);
        }

        private void PlaceStatic(Enemy e)
        {
            int idx = Mathf.Max(0, enemies.IndexOf(e));
            float[] rings = { 4f, 8f, 12f, 16f };
            int dir = idx % 8;
            int ring = (idx / 8) % 4;
            float extra = (idx / 32) * 1.6f;
            float a = dir * Mathf.PI * 0.25f;
            e.pos = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (rings[ring] + extra);
            if (layoutMode == 2)
            {
                // two lines of 7 enemies straight away from the player: along +z (up the screen) and along the +x/+z diagonal
                int k = idx % 7;
                Vector3 axis = idx < 7 ? Vector3.forward : new Vector3(0.7071f, 0f, 0.7071f);
                e.pos = idx < 14 ? axis * (5f + k * 2.2f) : e.pos * 1.5f + new Vector3(0f, 0f, -6f);
            }
            else if (layoutMode == 3)
            {
                float rr = 0.95f * Mathf.Sqrt(idx + 0.5f), ang = idx * 2.39996f;
                e.pos = new Vector3(Mathf.Cos(ang) * rr, 0f, 13f + Mathf.Sin(ang) * rr);
            }
            else if (layoutMode == 4)
            {
                e.pos = idx < LabCoverLayout.EnemySpots.Length ? LabCoverLayout.EnemySpots[idx] : e.pos * 1.4f + new Vector3(0f, 0f, -10f);
            }
            e.hp = e.maxHp;
            e.alive = true;
            e.actor.root.position = e.pos;
            Vector3 faceDir = playerPos - e.pos; faceDir.y = 0f;
            float faceYaw = faceDir.sqrMagnitude > 0.01f ? Mathf.Atan2(faceDir.x, faceDir.z) * Mathf.Rad2Deg : a * Mathf.Rad2Deg + 180f;
            e.actor.root.rotation = Quaternion.Euler(0f, faceYaw, 0f);
            e.actor.root.gameObject.SetActive(true);
        }

        /// <summary>Back to t=0 with the fixed seed: identical state every time (used before comparing styles).</summary>
        public void Reset()
        {
            rng = new System.Random(LabEnvironments.Seed);
            simTime = 0f;
            playerPos = Vector3.zero;
            playerYaw = 0f;
            fireCooldown = 0.2f;
            hitCount = 0;
            SelectTarget(-1);
            fx.ClearAll();
            while (lootAlive.Count > 0) ReleaseLoot(lootAlive[0], 0);
            for (int i = 0; i < enemies.Count; i++)
            {
                enemies[i].alive = false;
                if (enemies[i].enabled) Respawn(enemies[i]);
            }
            FillLoot(true);
        }

        public void FastForward(float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < steps; i++) Step();
        }

        public void SetManualInput(Vector2 move) { manualInput = move; }

        // ---------------------------------------------------------------- step
        public void Step()
        {
            simTime += Dt;
            UpdatePlayer();
            UpdateEnemies();
            UpdateHits();
            FillProjectiles();
            FillNumbers();
            FillLoot(false);
            AnimateLoot();
            for (int i = 0; i < inspectAnimated.Length; i++)
                if (inspectAnimated[i].root.gameObject.activeSelf) inspectAnimated[i].Animate(simTime, 0.8f);
            fx.Step(Dt);
        }

        private void UpdatePlayer()
        {
            Vector3 prev = playerPos;
            if (manual)
            {
                Vector3 mv = new Vector3(manualInput.x, 0f, manualInput.y);
                if (mv.sqrMagnitude > 1f) mv.Normalize();
                playerPos += mv * AutoPlayerSpeed * Dt;
                playerPos.x = Mathf.Clamp(playerPos.x, -28f, 28f);
                playerPos.z = Mathf.Clamp(playerPos.z, -12f, 28f);
            }
            else
            {
                playerPos = new Vector3(Mathf.Sin(simTime * 0.35f) * 8f, 0f, Mathf.Sin(simTime * 0.5f + 1f) * 6f);
            }
            Vector3 velocity = (playerPos - prev) / Dt;
            float move = Mathf.Clamp01(velocity.magnitude / AutoPlayerSpeed);

            if (manualAim)
            {
                Vector3 toAim = aimPoint - playerPos;
                toAim.y = 0f;
                if (toAim.sqrMagnitude > 0.04f) playerYaw = Mathf.Atan2(toAim.x, toAim.z) * Mathf.Rad2Deg;
                int hl = highlightEnemy;
                if (hl >= enemies.Count || (hl >= 0 && (!enemies[hl].enabled || !enemies[hl].alive))) hl = -1;
                SelectTarget(hl);
                player.root.position = playerPos;
                player.root.rotation = Quaternion.Euler(0f, playerYaw, 0f);
                player.Animate(simTime, move);
                fireCooldown -= Dt;
                int guard = 0;
                while (fireHeld && fireCooldown <= 0f && guard++ < 4)
                {
                    fireCooldown += 1f / (FireRate[weaponIndex] * fireRateMultiplier);
                    FireManual();
                }
                if (fireCooldown < 0f) fireCooldown = 0f;
                return;
            }

            // target selection: nearest living enemy within range
            int target = -1;
            float best = 20f * 20f;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.enabled || !e.alive) continue;
                float d = (e.pos - playerPos).sqrMagnitude;
                if (d < best) { best = d; target = i; }
            }

            SelectTarget(target);
            if (target >= 0)
            {
                Vector3 to = enemies[target].pos - playerPos;
                playerYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            else if (velocity.sqrMagnitude > 0.01f)
            {
                playerYaw = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
            }
            player.root.position = playerPos;
            player.root.rotation = Quaternion.Euler(0f, playerYaw, 0f);
            player.Animate(simTime, move);

            fireCooldown -= Dt;
            if (target >= 0 && fireCooldown <= 0f)
            {
                fireCooldown += 1f / FireRate[weaponIndex];
                Fire(target);
            }
        }

        // the auto-target gets the reserved "selected" outline (ordinary outlines follow the profile)
        private void SelectTarget(int target)
        {
            if (target == selected) return;
            if (selected >= 0 && selected < enemies.Count) enemies[selected].actor.SetOutline(mats, OutlineRole.Ordinary);
            selected = target;
            if (selected >= 0) enemies[selected].actor.SetOutline(mats, OutlineRole.Selected);
        }

        private void Fire(int target)
        {
            Enemy e = enemies[target];
            Vector3 from = muzzles[weaponIndex].position;
            Vector3 aim = e.pos + Vector3.up * (e.kind == LabKind.Brute ? 1.5f : e.kind == LabKind.Spitter ? 1.1f : 0.35f);
            Vector3 dir = aim - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return;
            dir /= dist;
            const float speed = 70f;
            fx.MuzzleFlash(from + dir * 0.08f);
            fx.tracer.Spawn(from, dir * speed, dist / speed, 0.045f);
            if (hitCount < hits.Length)
            {
                bool crit = rng.NextDouble() < 0.15;
                int dmg = Mathf.RoundToInt(Damage[weaponIndex] * (0.85f + (float)rng.NextDouble() * 0.3f)) * (crit ? 2 : 1);
                hits[hitCount++] = new PendingHit { time = simTime + dist / speed, enemy = target, damage = dmg, crit = crit, point = aim };
            }
        }

        private void FireManual()
        {
            Vector3 from = muzzles[weaponIndex].position;
            Vector3 to = aimPoint - from;
            if (flatBullets) to.y = 0f;        // production-like: flat shot at muzzle height
            if (to.sqrMagnitude < 0.0001f) return;
            Vector3 dir = to.normalized;
            const float speed = 70f, range = 40f;
            RaycastShot(from, dir, range, rayHits);
            // Ordinary projectile: stops at the first enemy or obstacle on its line. Other weapon behaviours would walk rayHits differently (see LabRayHit).
            float bestT = range;
            int hitEnemy = -1, hitObstacle = -1;
            if (rayHits.Count > 0)
            {
                LabRayHit first = rayHits[0];
                bestT = first.t;
                if (first.kind == LabHitKind.Enemy) hitEnemy = first.index; else hitObstacle = first.index;
            }
            Vector3 end = from + dir * bestT;
            fx.MuzzleFlash(from + dir * 0.08f);
            fx.tracer.Spawn(from, dir * speed, Mathf.Max(0.02f, bestT / speed), 0.045f);
            shotsFired++;
            if (hitObstacle >= 0 && hitCount < hits.Length)
                hits[hitCount++] = new PendingHit { time = simTime + bestT / speed, enemy = -1, damage = 0, crit = false, point = end };
            if (hitEnemy >= 0 && hitCount < hits.Length)
            {
                bool crit = rng.NextDouble() < 0.15;
                int dmg = Mathf.RoundToInt(Damage[weaponIndex] * (0.85f + (float)rng.NextDouble() * 0.3f)) * (crit ? 2 : 1);
                hits[hitCount++] = new PendingHit { time = simTime + bestT / speed, enemy = hitEnemy, damage = dmg, crit = crit, point = end };
            }
            if (ShotResolved != null)
            {
                LabShot r = new LabShot { intended = -1, hit = hitEnemy, obstacle = hitObstacle, outcome = LabShotOutcome.NoIntended, angleErrorDeg = -1f, lineMiss = -1f, origin = from, dir = dir, impact = end, simTime = simTime };
                Vector3 ipos; LabKind ikind;
                if (intendedEnemy >= 0 && TryGetEnemy(intendedEnemy, out ipos, out ikind))
                {
                    Vector3 c = ipos + Vector3.up * (EnemyHeight(ikind) * 0.5f);
                    r.intended = intendedEnemy;
                    r.intendedKind = ikind;
                    r.angleErrorDeg = Vector3.Angle(dir, c - from);
                    r.lineMiss = LabCollision.PointToRayDistance(c, from, dir);
                    for (int q = 0; q < rayHits.Count; q++)
                        if (rayHits[q].kind == LabHitKind.Enemy && rayHits[q].index == intendedEnemy) { r.intendedOnLine = true; break; }
                    r.outcome = hitEnemy == intendedEnemy ? LabShotOutcome.HitIntended
                        : hitEnemy >= 0 ? (r.intendedOnLine ? LabShotOutcome.HitFrontEnemy : LabShotOutcome.HitOtherEnemy)
                        : hitObstacle >= 0 ? LabShotOutcome.BlockedByObstacle : LabShotOutcome.Miss;
                }
                ShotResolved(r);
            }
        }

        private void UpdateHits()
        {
            for (int i = hitCount - 1; i >= 0; i--)
            {
                if (hits[i].time > simTime) continue;
                PendingHit h = hits[i];
                hits[i] = hits[--hitCount];
                if (h.enemy < 0) { fx.HitSparks(h.point, rng); continue; }   // obstacle impact: sparks only
                if (h.enemy >= enemies.Count) continue;
                Enemy e = enemies[h.enemy];
                if (!e.enabled || !e.alive) continue;
                fx.HitSparks(h.point, rng);
                fx.AddNumber(h.point + Vector3.up * 0.4f, h.damage, h.crit);
                e.hp -= h.damage;
                if (e.hp <= 0f) Kill(e);
            }
        }

        private void Kill(Enemy e)
        {
            if (selected >= 0 && selected < enemies.Count && enemies[selected] == e) SelectTarget(-1);
            e.alive = false;
            e.respawn = 1.5f + (float)rng.NextDouble() * 1.5f;
            e.actor.root.gameObject.SetActive(false);
            fx.DeathBurst(e.pos + Vector3.up * (e.kind == LabKind.Brute ? 1.3f : 0.5f), e.kind, rng);
            if (lootAlive.Count < lootTarget) SpawnLoot(e.pos, LabLoot.Roll(rng));
        }

        private void UpdateEnemies()
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.enabled) continue;
                if (!e.alive)
                {
                    e.respawn -= Dt;
                    if (e.respawn <= 0f) Respawn(e);
                    continue;
                }
                if (staticLayout) { e.actor.Animate(simTime, 0f); continue; }
                Vector3 goal = playerPos + new Vector3(Mathf.Cos(e.angle), 0f, Mathf.Sin(e.angle)) * e.stopDist;
                Vector3 to = goal - e.pos;
                to.y = 0f;
                float dist = to.magnitude;
                float move = 0f;
                if (dist > 0.25f)
                {
                    e.pos += to / dist * Mathf.Min(dist, e.speed * Dt);
                    move = 1f;
                }
                Vector3 look = playerPos - e.pos;
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                e.actor.root.position = e.pos;
                e.actor.root.rotation = Quaternion.Euler(0f, yaw, 0f);
                e.actor.Animate(simTime, move);

                if (e.kind == LabKind.Spitter)
                {
                    e.spitCd -= Dt;
                    if (e.spitCd <= 0f && look.sqrMagnitude < 24f * 24f)
                    {
                        e.spitCd = 2.5f + (float)rng.NextDouble() * 1.5f;
                        Vector3 from = e.actor.muzzle.position;
                        Vector3 dir = (playerPos + Vector3.up * 1.1f - from);
                        float d = dir.magnitude;
                        if (d > 0.1f) fx.spit.Spawn(from, dir / d * 10f, d / 10f, 0.3f);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- fillers (stress targets)
        private void FillProjectiles()
        {
            int deficit = projectileTarget - fx.ProjectileCount;
            if (deficit <= 0) return;
            deficit = Mathf.Min(deficit, 40);
            for (int i = 0; i < deficit; i++)
            {
                Vector3 origin = playerPos + new Vector3((float)rng.NextDouble() * 20f - 10f, 0.8f + (float)rng.NextDouble() * 1.2f, (float)rng.NextDouble() * 20f - 10f);
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                fx.tracer.Spawn(origin, dir * 28f, 1.4f, 0.04f);
            }
        }

        private void FillNumbers()
        {
            int deficit = numberTarget - fx.NumberCount;
            if (deficit <= 0) return;
            deficit = Mathf.Min(deficit, 4);
            for (int i = 0; i < deficit; i++)
            {
                Vector3 p = playerPos + new Vector3((float)rng.NextDouble() * 18f - 9f, 1.2f + (float)rng.NextDouble() * 1.5f, (float)rng.NextDouble() * 16f - 6f);
                bool crit = rng.NextDouble() < 0.2;
                fx.AddNumber(p, 5 + rng.Next(995), crit);
            }
        }

        // ---------------------------------------------------------------- loot
        private void FillLoot(bool all)
        {
            int made = 0;
            while (lootAlive.Count < lootTarget && (all || made < 4))
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 3f + (float)rng.NextDouble() * 17f;
                SpawnLoot(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), LabLoot.Roll(rng));
                made++;
            }
        }

        private void SpawnLoot(Vector3 pos, int rarity)
        {
            LootVisual v;
            List<LootVisual> free = lootFree[rarity];
            if (free.Count > 0) { v = free[free.Count - 1]; free.RemoveAt(free.Count - 1); }
            else v = LabLoot.Build(mats, lootRoot, rarity);
            v.phase = (float)rng.NextDouble() * 6f;
            v.basePos = pos;
            v.root.position = pos;
            v.root.gameObject.SetActive(true);
            lootAlive.Add(v);
        }

        private void ReleaseLoot(LootVisual v, int index)
        {
            lootAlive.Remove(v);
            v.root.gameObject.SetActive(false);
            lootFree[v.rarity].Add(v);
        }

        private void TrimLoot()
        {
            while (lootAlive.Count > lootTarget) ReleaseLoot(lootAlive[0], 0);
        }

        private void AnimateLoot()
        {
            for (int i = 0; i < lootAlive.Count; i++) LabLoot.Animate(lootAlive[i], simTime);
            for (int i = 0; i < showcase.Count; i++) LabLoot.Animate(showcase[i], simTime);
        }
    }
}
#endif
