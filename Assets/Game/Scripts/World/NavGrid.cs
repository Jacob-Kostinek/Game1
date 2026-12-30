using System;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// Coarse walkability grid with a breadth-first flow field towards the player. Pure data and maths (no physics here): the director supplies the blocked test.
    /// One flow-field pass costs O(cells) (a 210 m arena with 2 m cells is about 11,000 cells), recomputed at most a few times per second and only when the
    /// player has changed cell, so the cost does not grow with the number of enemies; each enemy just reads its neighbour cells. Limitation: the grid is coarse
    /// (2 m), so narrow gaps under 2 m count as blocked; decoration without colliders never blocks; enemies still use simple steering inside a cell.
    /// </summary>
    public sealed class NavGrid
    {
        public const ushort Unreachable = ushort.MaxValue;
        private static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public readonly float cell;
        public readonly float minX, minZ;
        public readonly int width, height;
        private readonly bool[] blocked;
        private readonly ushort[] dist;
        private readonly int[] queue;
        public int Version { get; private set; }
        public int BlockedCount { get; private set; }
        public int TargetCell { get; private set; } = -1;

        public NavGrid(float centerX, float centerZ, float halfW, float halfD, float cellSize)
        {
            cell = Mathf.Max(0.5f, cellSize);
            width = Mathf.Max(2, Mathf.CeilToInt(halfW * 2f / cell));
            height = Mathf.Max(2, Mathf.CeilToInt(halfD * 2f / cell));
            minX = centerX - width * cell * 0.5f; minZ = centerZ - height * cell * 0.5f;
            blocked = new bool[width * height];
            dist = new ushort[width * height];
            queue = new int[width * height];
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreachable;
        }

        public int CellCount { get { return blocked.Length; } }

        public void Build(Func<float, float, bool> isBlocked)
        {
            BlockedCount = 0;
            for (int z = 0; z < height; z++)
                for (int x = 0; x < width; x++)
                {
                    bool b = isBlocked != null && isBlocked(minX + (x + 0.5f) * cell, minZ + (z + 0.5f) * cell);
                    blocked[z * width + x] = b;
                    if (b) BlockedCount++;
                }
            // the outer ring is the boundary: always blocked
            for (int x = 0; x < width; x++) { Set(x, 0, true); Set(x, height - 1, true); }
            for (int z = 0; z < height; z++) { Set(0, z, true); Set(width - 1, z, true); }
            TargetCell = -1; Version++;
        }

        private void Set(int x, int z, bool b) { int i = z * width + x; if (blocked[i] != b) { blocked[i] = b; BlockedCount += b ? 1 : -1; } }

        public bool InGrid(int x, int z) { return x >= 0 && z >= 0 && x < width && z < height; }
        public int CellOf(float wx, float wz) { int x = Mathf.FloorToInt((wx - minX) / cell), z = Mathf.FloorToInt((wz - minZ) / cell); return InGrid(x, z) ? z * width + x : -1; }
        public Vector2 Centre(int c) { return new Vector2(minX + (c % width + 0.5f) * cell, minZ + (c / width + 0.5f) * cell); }
        public bool IsBlockedCell(int c) { return c < 0 || blocked[c]; }
        public bool IsBlocked(float wx, float wz) { int c = CellOf(wx, wz); return c < 0 || blocked[c]; }
        public ushort Distance(int c) { return c < 0 ? Unreachable : dist[c]; }
        public bool Reachable(float wx, float wz) { int c = CellOf(wx, wz); return c >= 0 && dist[c] != Unreachable; }

        /// <summary>The nearest walkable cell to a position (the player may stand next to a rock). -1 when none within 6 cells.</summary>
        public int NearestWalkable(float wx, float wz)
        {
            int c = CellOf(wx, wz);
            if (c >= 0 && !blocked[c]) return c;
            int cx = Mathf.Clamp(Mathf.FloorToInt((wx - minX) / cell), 0, width - 1), cz = Mathf.Clamp(Mathf.FloorToInt((wz - minZ) / cell), 0, height - 1);
            for (int r = 1; r <= 6; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue;
                        int x = cx + dx, z = cz + dz;
                        if (InGrid(x, z) && !blocked[z * width + x]) return z * width + x;
                    }
            return -1;
        }

        /// <summary>Flow field from the target position. Returns false (and leaves the previous field) when the target has no walkable cell nearby.</summary>
        public bool Recompute(float targetX, float targetZ, bool force = false)
        {
            int start = NearestWalkable(targetX, targetZ);
            if (start < 0) return false;
            if (!force && start == TargetCell) return true;
            TargetCell = start;
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreachable;
            int head = 0, tail = 0;
            dist[start] = 0; queue[tail++] = start;
            while (head < tail)
            {
                int c = queue[head++];
                int cx = c % width, cz = c / width;
                ushort d = (ushort)(dist[c] + 1);
                if (d == Unreachable) continue;
                for (int k = 0; k < 8; k++)
                {
                    int x = cx + DX[k], z = cz + DZ[k];
                    if (!InGrid(x, z)) continue;
                    int n = z * width + x;
                    if (blocked[n] || dist[n] <= d) continue;
                    if (k >= 4 && (blocked[cz * width + x] || blocked[z * width + cx])) continue;   // no corner cutting
                    dist[n] = d; queue[tail++] = n;
                }
            }
            Version++;
            return true;
        }

        /// <summary>Unit direction (XZ) towards the player along the flow field. Zero when the enemy is on the target cell or cannot reach it.</summary>
        public Vector2 Direction(float wx, float wz)
        {
            int c = CellOf(wx, wz);
            if (c < 0) return Vector2.zero;
            int cx = c % width, cz = c / width;
            ushort best = dist[c];
            int bx = 0, bz = 0; bool found = false;
            if (blocked[c])
            {
                // standing inside a blocked cell (pushed in by separation or spawned at its edge): step to the best neighbour
                best = Unreachable;
            }
            for (int k = 0; k < 8; k++)
            {
                int x = cx + DX[k], z = cz + DZ[k];
                if (!InGrid(x, z)) continue;
                int n = z * width + x;
                if (dist[n] < best) { best = dist[n]; bx = DX[k]; bz = DZ[k]; found = true; }
            }
            if (!found) return Vector2.zero;
            Vector2 target = Centre((cz + bz) * width + cx + bx);
            Vector2 d = target - new Vector2(wx, wz);
            float m = d.magnitude;
            return m < 0.0001f ? Vector2.zero : d / m;
        }

        /// <summary>True when the straight line between two points crosses no blocked cell (grid walk). Used for ranged attacks and the final approach.</summary>
        public bool LineClear(float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az;
            float len = Mathf.Sqrt(dx * dx + dz * dz);
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / (cell * 0.5f)));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                if (IsBlocked(ax + dx * t, az + dz * t)) return false;
            }
            return true;
        }

        /// <summary>A random walkable and reachable position (for spawn checks). Returns false when the sample is blocked or unreachable.</summary>
        public bool IsSpawnable(float wx, float wz) { int c = CellOf(wx, wz); return c >= 0 && !blocked[c] && dist[c] != Unreachable; }
    }

    /// <summary>Zero-allocation uniform grid over enemy positions (linked lists in arrays). Rebuilt every couple of frames; queries touch only nearby cells.</summary>
    public sealed class SpatialGrid
    {
        private readonly float cell, minX, minZ;
        private readonly int w, h;
        private readonly int[] head;
        private int[] next = new int[64];
        private float[] px = new float[64], pz = new float[64];
        public int Count { get; private set; }

        public SpatialGrid(float centerX, float centerZ, float halfW, float halfD, float cellSize)
        {
            cell = Mathf.Max(1f, cellSize);
            w = Mathf.Max(1, Mathf.CeilToInt(halfW * 2f / cell) + 1); h = Mathf.Max(1, Mathf.CeilToInt(halfD * 2f / cell) + 1);
            minX = centerX - halfW; minZ = centerZ - halfD;
            head = new int[w * h];
            Clear();
        }

        public void Clear() { for (int i = 0; i < head.Length; i++) head[i] = -1; Count = 0; }

        public void Add(int id, float x, float z)
        {
            if (id >= next.Length) { int n = Mathf.Max(id + 1, next.Length * 2); Array.Resize(ref next, n); Array.Resize(ref px, n); Array.Resize(ref pz, n); }
            int cx = Mathf.Clamp(Mathf.FloorToInt((x - minX) / cell), 0, w - 1), cz = Mathf.Clamp(Mathf.FloorToInt((z - minZ) / cell), 0, h - 1);
            int c = cz * w + cx;
            next[id] = head[c]; head[c] = id; px[id] = x; pz[id] = z;
            Count++;
        }

        /// <summary>Sum of push-away vectors from neighbours closer than <paramref name="radius"/> (excluding <paramref name="self"/>). Returns the number of neighbours used (capped).</summary>
        public int Separation(int self, float x, float z, float radius, out float pushX, out float pushZ, int maxNeighbours = 6)
        {
            pushX = pushZ = 0f; int used = 0;
            int cx = Mathf.FloorToInt((x - minX) / cell), cz = Mathf.FloorToInt((z - minZ) / cell);
            int reach = Mathf.Max(1, Mathf.CeilToInt(radius / cell));
            float r2 = radius * radius;
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int ix = cx + dx, iz = cz + dz;
                    if (ix < 0 || iz < 0 || ix >= w || iz >= h) continue;
                    for (int id = head[iz * w + ix]; id >= 0; id = next[id])
                    {
                        if (id == self) continue;
                        float ox = x - px[id], oz = z - pz[id];
                        float d2 = ox * ox + oz * oz;
                        if (d2 >= r2) continue;
                        float d = Mathf.Sqrt(d2);
                        if (d < 0.001f) { pushX += 0.3f; continue; }
                        float k = (radius - d) / radius / d;
                        pushX += ox * k; pushZ += oz * k;
                        if (++used >= maxNeighbours) return used;
                    }
                }
            return used;
        }

        public int CountWithin(float x, float z, float radius)
        {
            int n = 0, cx = Mathf.FloorToInt((x - minX) / cell), cz = Mathf.FloorToInt((z - minZ) / cell), reach = Mathf.Max(1, Mathf.CeilToInt(radius / cell));
            float r2 = radius * radius;
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int ix = cx + dx, iz = cz + dz;
                    if (ix < 0 || iz < 0 || ix >= w || iz >= h) continue;
                    for (int id = head[iz * w + ix]; id >= 0; id = next[id]) { float ox = x - px[id], oz = z - pz[id]; if (ox * ox + oz * oz < r2) n++; }
                }
            return n;
        }
    }
}
