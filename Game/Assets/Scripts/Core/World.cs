using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Raft
{
    // Lưới ô 32px nhìn chéo (1 ô = 1 unit, tâm ô ở toạ độ nguyên). Giữ ô bè, ô đảo, công trình; tìm đường A*.
    // Mép bè / mép đảo (đầu gỗ, mặt trước, bờ cát, viền cỏ, góc) là sprite đặt chồng, tự chọn theo ô xung quanh.
    public class World : MonoBehaviour
    {
        public static World I;

        [Header("Tilemap (Grid đặt lệch -0.5 để tâm ô ở toạ độ nguyên)")]
        public Tilemap waterMap;
        public Tilemap raftMap;
        public Tilemap islandMap;
        public Tilemap smokeMap;

        [Header("Tile (nhiều biến thể thì chọn ngẫu nhiên theo ô)")]
        public TileBase[] waterTiles;
        public TileBase[] raftTiles;
        public TileBase[] sandTiles;
        public TileBase[] grassTiles;
        public TileBase smokeTile;

        [Header("Mép bè (đặt chồng lên ô bè)")]
        public Sprite raftFront;
        public Sprite raftCapL, raftCapR;

        [Header("Mép đảo (đặt chồng lên ô đảo)")]
        public Sprite shoreFront;
        public Sprite shoreTop, shoreL, shoreR;
        public Sprite grassEdgeL, grassEdgeR, grassEdgeU, grassEdgeD;
        public Sprite cornerTL, cornerTR, cornerBL, cornerBR;

        readonly Dictionary<Vector2Int, List<GameObject>> raftDeco = new Dictionary<Vector2Int, List<GameObject>>();

        public static int Hash(Vector2Int c)
        {
            unchecked
            {
                int h = c.x * 374761393 + c.y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }

        public static TileBase Pick(TileBase[] set, Vector2Int c) { return set[Hash(c) % set.Length]; }

        [Header("Vùng nước vẽ sẵn")]
        public RectInt waterArea = new RectInt(-40, -30, 100, 70);

        // Tăng mỗi khi ô đi được đổi (thêm sàn, cập / rời đảo): tìm đường dựng lại lưới, xoá đường đã lưu.
        public int version;

        public readonly HashSet<Vector2Int> raftCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> islandCells = new HashSet<Vector2Int>();
        public readonly Dictionary<Vector2Int, Building> buildings = new Dictionary<Vector2Int, Building>();
        public readonly Dictionary<Vector2Int, Building> floorBlueprints = new Dictionary<Vector2Int, Building>();

        static readonly Vector2Int[] Dirs = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        void Awake() { I = this; }

        public void FillWater()
        {
            var cells = new List<Vector3Int>();
            for (int x = waterArea.xMin; x < waterArea.xMax; x++)
                for (int y = waterArea.yMin; y < waterArea.yMax; y++)
                    cells.Add(new Vector3Int(x, y, 0));
            var tiles = new TileBase[cells.Count];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = waterTiles[WaterVariant(cells[i].x, cells[i].y)];
            waterMap.SetTiles(cells.ToArray(), tiles);
            waterBase = waterMap.transform.localPosition;
        }

        // Biến thể ô nước lặp lại mỗi FlowPeriod ô theo chiều ngang (lệch theo hàng cho khỏi thành sọc).
        const int FlowPeriod = 3;
        int WaterVariant(int x, int y)
        {
            int k = (x + Hash(new Vector2Int(0, y))) % FlowPeriod;
            return (k + FlowPeriod) % FlowPeriod % waterTiles.Length;
        }

        Vector3 waterBase;
        float flowOffset;

        // Dòng nước trôi qua bè cùng chiều, cùng tốc độ với đồ trôi: bè trông như đang trôi giữa dòng.
        void Update()
        {
            if (waterMap == null || GameManager.I == null) return;
            flowOffset = (flowOffset + GameManager.I.config.flotsamSpeed * Time.deltaTime) % FlowPeriod;
            waterMap.transform.localPosition = waterBase + new Vector3(flowOffset, 0f, 0f);
        }

        public static Vector2Int Cell(Vector3 world) { return new Vector2Int(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y)); }
        public static Vector3 Pos(Vector2Int c) { return new Vector3(c.x, c.y, 0); }

        // Đường sàn của ô (mép dưới hàng pixel 24 trong ô 32, tức 9px dưới tâm ô). Mọi thứ neo ở đáy:
        // người đặt chân, công trình / cây / đá đặt đáy vào điểm này, nên đứng cùng ô là chân ngang đáy đồ.
        public const float GroundY = -9f / 32f;
        public static Vector3 Ground(Vector2Int c) { return new Vector3(c.x, c.y + GroundY, 0); }

        public bool IsRaft(Vector2Int c) { return raftCells.Contains(c); }
        public bool IsIsland(Vector2Int c) { return islandCells.Contains(c); }
        public bool IsWater(Vector2Int c) { return !IsRaft(c) && !IsIsland(c); }

        public bool Walkable(Vector2Int c, bool allowIsland)
        {
            return IsRaft(c) || (allowIsland && IsIsland(c));
        }

        // Ô bè giáp nước (chỗ đứng câu cá / quăng móc / xây ô sàn mới).
        public bool IsRaftEdge(Vector2Int c)
        {
            if (!IsRaft(c)) return false;
            foreach (var d in Dirs) if (IsWater(c + d)) return true;
            return false;
        }

        [Tooltip("Ô bè xen kẽ kiểu bàn cờ: ô có (x + y) lẻ nhân với màu này để dễ nhìn từng ô")]
        public Color raftCheckerShade = new Color(0.88f, 0.88f, 0.88f, 1f);

        public void AddRaftCell(Vector2Int c)
        {
            version++;
            raftCells.Add(c);
            var pos = new Vector3Int(c.x, c.y, 0);
            raftMap.SetTile(pos, Pick(raftTiles, c));
            raftMap.SetTileFlags(pos, TileFlags.None);                     // cho phép nhuộm màu từng ô
            raftMap.SetColor(pos, ((c.x + c.y) & 1) == 0 ? Color.white : raftCheckerShade);
            RefreshRaftDeco(c);
            foreach (var d in Dirs) RefreshRaftDeco(c + d);
        }

        // Mép bè của 1 ô: mặt trước nếu ô dưới là nước, đầu gỗ nếu ô trái / phải là nước.
        void RefreshRaftDeco(Vector2Int c)
        {
            List<GameObject> list;
            if (raftDeco.TryGetValue(c, out list))
            {
                foreach (var g in list) if (g != null) Destroy(g);
                list.Clear();
            }
            else raftDeco[c] = list = new List<GameObject>();
            if (!IsRaft(c)) return;
            if (!IsRaft(c + Vector2Int.down)) list.Add(Deco(raftFront, c, transform, -59));
            if (!IsRaft(c + Vector2Int.left)) list.Add(Deco(raftCapL, c, transform, -58));
            if (!IsRaft(c + Vector2Int.right)) list.Add(Deco(raftCapR, c, transform, -58));
        }

        [Tooltip("Vật liệu cho hình tạo lúc chạy (mép bè, mép đảo): Sprite-Lit-Default để chịu ánh sáng 2D")]
        public Material spriteMaterial;

        public static GameObject Deco(Sprite s, Vector2Int c, Transform parent, int order)
        {
            var go = new GameObject("Deco");
            go.transform.SetParent(parent, true);
            go.transform.position = Pos(c);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            if (I != null && I.spriteMaterial != null) sr.sharedMaterial = I.spriteMaterial;   // bản build không tự gán vật liệu có ánh sáng
            return go;
        }

        public RectInt RaftBounds()
        {
            if (raftCells.Count == 0) return new RectInt(0, 0, 1, 1);
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (var c in raftCells)
            {
                x0 = Mathf.Min(x0, c.x); y0 = Mathf.Min(y0, c.y);
                x1 = Mathf.Max(x1, c.x); y1 = Mathf.Max(y1, c.y);
            }
            return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        public bool CanPlaceFloor(Vector2Int c)
        {
            if (!IsWater(c) || floorBlueprints.ContainsKey(c)) return false;
            foreach (var d in Dirs) if (IsRaft(c + d)) return true;
            return false;
        }

        public bool CanPlaceBuilding(Vector2Int c)
        {
            return IsRaft(c) && !buildings.ContainsKey(c);
        }

        public Building BuildingAt(Vector2Int c)
        {
            Building b;
            return buildings.TryGetValue(c, out b) ? b : null;
        }

        public IEnumerable<Building> AllBuildings() { return buildings.Values; }

        // ---------------------------------------------------------------- tìm đường

        // A* 4 hướng chạy thẳng trên luồng chính (dự phòng / đối chiếu). Đường cho thuyền viên đi qua PathService (Jobs + Burst).
        // adjacentOk: chỉ cần tới ô kề đích (khi đích không đi được, ví dụ ô nước đang xây sàn).
        public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to, bool allowIsland, bool adjacentOk = false)
        {
            if (from == to) return new List<Vector2Int>();
            bool targetWalkable = Walkable(to, allowIsland);
            if (!targetWalkable && !adjacentOk) return null;

            var open = new List<Vector2Int> { from };
            var came = new Dictionary<Vector2Int, Vector2Int>();
            var g = new Dictionary<Vector2Int, int> { [from] = 0 };
            var closed = new HashSet<Vector2Int>();
            int guard = 0;
            while (open.Count > 0 && guard++ < 6000)
            {
                int bi = 0, bf = int.MaxValue;
                for (int i = 0; i < open.Count; i++)
                {
                    var c = open[i];
                    int f = g[c] + Mathf.Abs(c.x - to.x) + Mathf.Abs(c.y - to.y);
                    if (f < bf) { bf = f; bi = i; }
                }
                var cur = open[bi];
                open.RemoveAt(bi);
                bool reached = cur == to || (adjacentOk && !targetWalkable && Manhattan(cur, to) == 1);
                if (reached) return Rebuild(came, from, cur);
                closed.Add(cur);
                foreach (var d in Dirs)
                {
                    var n = cur + d;
                    if (closed.Contains(n) || !Walkable(n, allowIsland)) continue;
                    int ng = g[cur] + 1;
                    int old;
                    if (g.TryGetValue(n, out old) && old <= ng) continue;
                    g[n] = ng;
                    came[n] = cur;
                    if (!open.Contains(n)) open.Add(n);
                }
            }
            return null;
        }

        static List<Vector2Int> Rebuild(Dictionary<Vector2Int, Vector2Int> came, Vector2Int from, Vector2Int end)
        {
            var path = new List<Vector2Int>();
            var c = end;
            while (c != from) { path.Add(c); c = came[c]; }
            path.Reverse();
            return path;
        }

        public static int Manhattan(Vector2Int a, Vector2Int b) { return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y); }

        // Ô bè giáp nước gần điểm p nhất (để quăng móc vớt đồ / câu cá), tránh phía đảo.
        public Vector2Int? NearestEdge(Vector3 p, System.Func<Vector2Int, bool> filter = null)
        {
            Vector2Int? best = null;
            float bd = float.MaxValue;
            foreach (var c in raftCells)
            {
                if (!IsRaftEdge(c)) continue;
                if (filter != null && !filter(c)) continue;
                float d = (Pos(c) - p).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }
    }
}
