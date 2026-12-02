using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Raft
{
    // Một yêu cầu tìm đường. Thuyền viên gửi rồi chờ (MoveTo yield tới khi done).
    public class PathRequest
    {
        public Vector2Int from, to;
        public bool allowIsland, adjacentOk;
        public bool done;
        public List<Vector2Int> path;   // null = không có đường; không gồm ô xuất phát. Dùng chung với cache: chỉ đọc.
    }

    // Tìm đường cho cả đoàn: gom mọi yêu cầu trong khung hình, chạy A* bằng Jobs + Burst song song trên nhiều nhân.
    // Đường đã tìm được lưu lại tới khi bè / đảo thay đổi (World.version).
    public class PathService : MonoBehaviour
    {
        public static PathService I;

        [Tooltip("Số đường lưu tối đa; đầy thì xoá hết lưu lại từ đầu")] public int cacheLimit = 4000;

        // thống kê (xem trong Inspector / bài đo tải)
        public int requests, cacheHits, jobsRun;

        readonly List<PathRequest> pending = new List<PathRequest>();
        readonly Dictionary<Key, List<Vector2Int>> cache = new Dictionary<Key, List<Vector2Int>>();
        int cacheVersion = -1;

        NativeArray<byte> grid;           // bit 1: bè, bit 2: đảo
        int gridW, gridH, gridVersion = -1;
        Vector2Int gridOrigin;

        struct Key : System.IEquatable<Key>
        {
            public Vector2Int a, b; public bool island, adj;
            public bool Equals(Key o) { return a == o.a && b == o.b && island == o.island && adj == o.adj; }
            public override int GetHashCode() { return a.GetHashCode() * 486187739 ^ b.GetHashCode() * 16777619 ^ (island ? 1 : 0) ^ (adj ? 2 : 0); }
        }

        void Awake() { I = this; }

        void OnDestroy()
        {
            if (grid.IsCreated) grid.Dispose();
            if (I == this) I = null;
        }

        public PathRequest Request(Vector2Int from, Vector2Int to, bool allowIsland, bool adjacentOk)
        {
            requests++;
            var r = new PathRequest { from = from, to = to, allowIsland = allowIsland, adjacentOk = adjacentOk };
            if (from == to) { r.path = new List<Vector2Int>(); r.done = true; return r; }
            var W = World.I;
            if (cacheVersion != W.version) { cache.Clear(); cacheVersion = W.version; }
            List<Vector2Int> hit;
            if (cache.TryGetValue(new Key { a = from, b = to, island = allowIsland, adj = adjacentOk }, out hit))
            {
                cacheHits++;
                r.path = hit; r.done = true;
                return r;
            }
            pending.Add(r);
            return r;
        }

        void LateUpdate()
        {
            if (pending.Count == 0) return;
            var W = World.I;
            EnsureGrid(W);
            int n = pending.Count;
            var results = new NativeList<int2>[n];
            var found = new NativeArray<byte>[n];
            var handles = new NativeArray<JobHandle>(n, Allocator.Temp);
            for (int i = 0; i < n; i++)
            {
                var r = pending[i];
                results[i] = new NativeList<int2>(32, Allocator.TempJob);
                found[i] = new NativeArray<byte>(1, Allocator.TempJob);
                var job = new AStarJob
                {
                    grid = grid, w = gridW, h = gridH, origin = new int2(gridOrigin.x, gridOrigin.y),
                    start = new int2(r.from.x, r.from.y), goal = new int2(r.to.x, r.to.y),
                    allowIsland = r.allowIsland, adjacentOk = r.adjacentOk,
                    path = results[i], found = found[i],
                };
                handles[i] = job.Schedule();
            }
            JobHandle.ScheduleBatchedJobs();
            JobHandle.CompleteAll(handles);
            jobsRun += n;
            if (cache.Count > cacheLimit) cache.Clear();
            for (int i = 0; i < n; i++)
            {
                var r = pending[i];
                List<Vector2Int> path = null;
                if (found[i][0] != 0)
                {
                    path = new List<Vector2Int>(results[i].Length);
                    for (int k = 0; k < results[i].Length; k++) path.Add(new Vector2Int(results[i][k].x, results[i][k].y));
                }
                cache[new Key { a = r.from, b = r.to, island = r.allowIsland, adj = r.adjacentOk }] = path;
                r.path = path;
                r.done = true;
                results[i].Dispose();
                found[i].Dispose();
            }
            handles.Dispose();
            pending.Clear();
        }

        // Lưới đi được bao quanh bè + đảo (chừa 2 ô), dựng lại khi bè / đảo đổi.
        void EnsureGrid(World W)
        {
            if (gridVersion == W.version && grid.IsCreated) return;
            gridVersion = W.version;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var c in W.raftCells) { minX = Mathf.Min(minX, c.x); minY = Mathf.Min(minY, c.y); maxX = Mathf.Max(maxX, c.x); maxY = Mathf.Max(maxY, c.y); }
            foreach (var c in W.islandCells) { minX = Mathf.Min(minX, c.x); minY = Mathf.Min(minY, c.y); maxX = Mathf.Max(maxX, c.x); maxY = Mathf.Max(maxY, c.y); }
            if (minX == int.MaxValue) { minX = minY = maxX = maxY = 0; }
            gridOrigin = new Vector2Int(minX - 2, minY - 2);
            gridW = maxX - minX + 5;
            gridH = maxY - minY + 5;
            if (grid.IsCreated) grid.Dispose();
            grid = new NativeArray<byte>(gridW * gridH, Allocator.Persistent);
            foreach (var c in W.raftCells) grid[(c.x - gridOrigin.x) + (c.y - gridOrigin.y) * gridW] |= 1;
            foreach (var c in W.islandCells) grid[(c.x - gridOrigin.x) + (c.y - gridOrigin.y) * gridW] |= 2;
        }

        // A* 4 hướng trên lưới, heap nhị phân. Kết quả: các ô từ sau ô xuất phát tới đích.
        [BurstCompile]
        struct AStarJob : IJob
        {
            [ReadOnly] public NativeArray<byte> grid;
            public int w, h;
            public int2 origin, start, goal;
            public bool allowIsland, adjacentOk;
            public NativeList<int2> path;
            public NativeArray<byte> found;   // 1 phần tử: 1 = có đường

            bool Inside(int2 c) { return c.x >= 0 && c.y >= 0 && c.x < w && c.y < h; }

            bool Walk(int2 c)
            {
                if (!Inside(c)) return false;
                byte v = grid[c.x + c.y * w];
                return (v & 1) != 0 || (allowIsland && (v & 2) != 0);
            }

            public void Execute()
            {
                found[0] = 0;
                int2 s = start - origin, g = goal - origin;
                if (!Inside(s)) return;
                bool goalWalk = Walk(g);
                if (!goalWalk && !adjacentOk) return;
                int n = w * h;
                var cost = new NativeArray<int>(n, Allocator.Temp);
                var came = new NativeArray<int>(n, Allocator.Temp);
                var closed = new NativeArray<byte>(n, Allocator.Temp);
                for (int i = 0; i < n; i++) { cost[i] = int.MaxValue; came[i] = -1; }
                var heap = new NativeList<int2>(64, Allocator.Temp);   // x = f, y = ô
                int si = s.x + s.y * w;
                cost[si] = 0;
                Push(ref heap, new int2(math.abs(s.x - g.x) + math.abs(s.y - g.y), si));
                int end = -1;
                while (heap.Length > 0)
                {
                    int cur = Pop(ref heap).y;
                    if (closed[cur] != 0) continue;
                    closed[cur] = 1;
                    int2 c = new int2(cur % w, cur / w);
                    bool reached = (c.x == g.x && c.y == g.y) || (adjacentOk && !goalWalk && math.abs(c.x - g.x) + math.abs(c.y - g.y) == 1);
                    if (reached) { end = cur; break; }
                    for (int d = 0; d < 4; d++)
                    {
                        int2 nb = c + (d == 0 ? new int2(1, 0) : d == 1 ? new int2(0, 1) : d == 2 ? new int2(-1, 0) : new int2(0, -1));
                        if (!Walk(nb)) continue;
                        int ni = nb.x + nb.y * w;
                        if (closed[ni] != 0) continue;
                        int ng = cost[cur] + 1;
                        if (ng >= cost[ni]) continue;
                        cost[ni] = ng;
                        came[ni] = cur;
                        Push(ref heap, new int2(ng + math.abs(nb.x - g.x) + math.abs(nb.y - g.y), ni));
                    }
                }
                if (end >= 0)
                {
                    int k = end;
                    while (k != si) { path.Add(new int2(k % w, k / w) + origin); k = came[k]; }
                    // đảo ngược: từ sau ô xuất phát tới đích
                    for (int a = 0, b = path.Length - 1; a < b; a++, b--) { var t = path[a]; path[a] = path[b]; path[b] = t; }
                    found[0] = 1;
                }
                cost.Dispose(); came.Dispose(); closed.Dispose(); heap.Dispose();
            }

            static void Push(ref NativeList<int2> heap, int2 v)
            {
                heap.Add(v);
                int i = heap.Length - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (heap[p].x <= heap[i].x) break;
                    var t = heap[p]; heap[p] = heap[i]; heap[i] = t;
                    i = p;
                }
            }

            static int2 Pop(ref NativeList<int2> heap)
            {
                var top = heap[0];
                int last = heap.Length - 1;
                heap[0] = heap[last];
                heap.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < heap.Length && heap[l].x < heap[m].x) m = l;
                    if (r < heap.Length && heap[r].x < heap[m].x) m = r;
                    if (m == i) break;
                    var t = heap[m]; heap[m] = heap[i]; heap[i] = t;
                    i = m;
                }
                return top;
            }
        }
    }
}
