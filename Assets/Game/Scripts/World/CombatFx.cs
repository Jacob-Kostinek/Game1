using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// Pooled enemy projectiles and ground telegraphs. Fixed-size struct arrays and pre-created visuals (no allocation while fighting). When a pool is full a new
    /// shot or telegraph is dropped (never silently doubled up); the caps are documented technical limits, not gameplay values.
    /// Telegraph circles resolve after a delay: if the owner died or was removed first, nothing happens (interruptible wind-ups).
    /// </summary>
    public sealed class CombatFx
    {
        public const int MaxProjectiles = 150, MaxTelegraphs = 64;

        private struct Projectile { public bool active; public Vector3 pos, vel; public float life; public double damage; public Transform t; }
        private struct Telegraph
        {
            public bool active, isLine; public Vector3 pos, dir; public float radius, length, width, startAt, hitAt; public double damage;
            public ArenaEnemy owner; public Transform t; public bool damaging;
        }

        private readonly Projectile[] shots = new Projectile[MaxProjectiles];
        private readonly Telegraph[] zones = new Telegraph[MaxTelegraphs];
        private readonly Transform root;
        private readonly Material telegraphMaterial, projectileMaterial;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public int ActiveProjectiles { get; private set; }
        public int ActiveTelegraphs { get; private set; }
        public int DroppedProjectiles { get; private set; }
        public int DroppedTelegraphs { get; private set; }

        public CombatFx(Transform parent, Material telegraph, Material projectile)
        {
            root = new GameObject("CombatFx").transform; root.SetParent(parent, false);
            telegraphMaterial = telegraph; projectileMaterial = projectile;
        }

        public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }

        // ------------------------------------------------------------------------------------------------ projectiles

        public bool FireProjectile(Vector3 from, Vector3 direction, float speed, double damage, float life)
        {
            for (int i = 0; i < shots.Length; i++)
            {
                if (shots[i].active) continue;
                if (shots[i].t == null) shots[i].t = MakeVisual(PrimitiveType.Sphere, "Shot", projectileMaterial, new Color(1f, 0.55f, 0.2f), 0.45f);
                direction.y = 0f; direction.Normalize();
                shots[i].active = true; shots[i].pos = from + Vector3.up * 1.0f; shots[i].vel = direction * speed; shots[i].life = life; shots[i].damage = damage;
                shots[i].t.position = shots[i].pos; shots[i].t.gameObject.SetActive(true);
                ActiveProjectiles++;
                return true;
            }
            DroppedProjectiles++;
            return false;
        }

        // ------------------------------------------------------------------------------------------------ telegraphs

        /// <summary>A damaging ground circle that resolves at <paramref name="now"/> + <paramref name="delay"/>.</summary>
        public bool AddCircle(Vector3 centre, float radius, float delay, double damage, ArenaEnemy owner, float now, Color color)
        {
            int i = FreeZone(); if (i < 0) { DroppedTelegraphs++; return false; }
            ref Telegraph z = ref zones[i];
            z.active = true; z.isLine = false; z.damaging = true; z.pos = new Vector3(centre.x, 0.05f, centre.z); z.radius = radius; z.startAt = now; z.hitAt = now + delay; z.damage = damage; z.owner = owner;
            if (z.t == null) z.t = MakeVisual(PrimitiveType.Cylinder, "Telegraph", telegraphMaterial, color, 1f);
            Tint(z.t, color);
            z.t.position = z.pos; z.t.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f); z.t.gameObject.SetActive(true);
            ActiveTelegraphs++;
            return true;
        }

        /// <summary>A harmless warning line (a charge path, a projectile aim line).</summary>
        public bool AddLine(Vector3 from, Vector3 direction, float length, float width, float duration, ArenaEnemy owner, float now, Color color)
        {
            int i = FreeZone(); if (i < 0) { DroppedTelegraphs++; return false; }
            ref Telegraph z = ref zones[i];
            direction.y = 0f; direction.Normalize();
            z.active = true; z.isLine = true; z.damaging = false; z.pos = new Vector3(from.x, 0.05f, from.z); z.dir = direction; z.length = length; z.width = width; z.startAt = now; z.hitAt = now + duration; z.owner = owner;
            if (z.t == null) z.t = MakeVisual(PrimitiveType.Cube, "TelegraphLine", telegraphMaterial, color, 1f);
            Tint(z.t, color);
            z.t.position = z.pos + direction * (length * 0.5f);
            z.t.rotation = Quaternion.LookRotation(direction, Vector3.up);
            z.t.localScale = new Vector3(width, 0.02f, length); z.t.gameObject.SetActive(true);
            ActiveTelegraphs++;
            return true;
        }

        public void CancelOwner(ArenaEnemy owner)
        {
            for (int i = 0; i < zones.Length; i++) if (zones[i].active && zones[i].owner == owner) Release(i);
        }

        public void Clear()
        {
            for (int i = 0; i < shots.Length; i++) if (shots[i].active) ReleaseShot(i);
            for (int i = 0; i < zones.Length; i++) if (zones[i].active) Release(i);
        }

        // ------------------------------------------------------------------------------------------------ update

        /// <summary>Moves projectiles and resolves telegraphs. <paramref name="hitPlayer"/> applies damage to the player.</summary>
        public void Tick(float dt, float now, Vector3 playerPos, float playerRadius, NavGrid nav, System.Action<double> hitPlayer)
        {
            for (int i = 0; i < shots.Length; i++)
            {
                if (!shots[i].active) continue;
                shots[i].life -= dt;
                shots[i].pos += shots[i].vel * dt;
                bool remove = shots[i].life <= 0f;
                if (!remove && nav != null && nav.IsBlocked(shots[i].pos.x, shots[i].pos.z)) remove = true;     // scenery stops projectiles
                if (!remove)
                {
                    float dx = shots[i].pos.x - playerPos.x, dz = shots[i].pos.z - playerPos.z;
                    if (dx * dx + dz * dz <= (playerRadius + 0.3f) * (playerRadius + 0.3f)) { hitPlayer?.Invoke(shots[i].damage); remove = true; }
                }
                if (remove) ReleaseShot(i); else shots[i].t.position = shots[i].pos;
            }
            for (int i = 0; i < zones.Length; i++)
            {
                if (!zones[i].active) continue;
                if (zones[i].owner == null || zones[i].owner.IsDead) { Release(i); continue; }   // interrupted
                float t = Mathf.InverseLerp(zones[i].startAt, zones[i].hitAt, now);
                if (!zones[i].isLine) { float s = zones[i].radius * 2f * Mathf.Lerp(0.55f, 1f, t); zones[i].t.localScale = new Vector3(s, 0.02f, s); }
                if (now < zones[i].hitAt) continue;
                if (zones[i].damaging)
                {
                    InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.EnemySlam);
                    float dx = zones[i].pos.x - playerPos.x, dz = zones[i].pos.z - playerPos.z;
                    if (dx * dx + dz * dz <= (zones[i].radius + playerRadius) * (zones[i].radius + playerRadius)) hitPlayer?.Invoke(zones[i].damage);
                }
                Release(i);
            }
        }

        private int FreeZone() { for (int i = 0; i < zones.Length; i++) if (!zones[i].active) return i; return -1; }
        private void Release(int i) { zones[i].active = false; zones[i].owner = null; if (zones[i].t != null) zones[i].t.gameObject.SetActive(false); ActiveTelegraphs--; }
        private void ReleaseShot(int i) { shots[i].active = false; if (shots[i].t != null) shots[i].t.gameObject.SetActive(false); ActiveProjectiles--; }

        private Transform MakeVisual(PrimitiveType type, string name, Material material, Color color, float scale)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider c = go.GetComponent<Collider>(); if (c != null) Object.Destroy(c);
            go.transform.SetParent(root, false);
            var r = go.GetComponent<Renderer>();
            if (material != null) r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            if (type == PrimitiveType.Sphere) go.transform.localScale = Vector3.one * scale;
            Tint(go.transform, color);
            go.SetActive(false);
            return go.transform;
        }

        private void Tint(Transform t, Color color)
        {
            var r = t.GetComponent<Renderer>(); if (r == null) return;
            r.GetPropertyBlock(block); block.SetColor("_BaseColor", color); block.SetColor("_Color", color); r.SetPropertyBlock(block);
        }
    }
}
