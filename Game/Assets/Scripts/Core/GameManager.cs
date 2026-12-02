using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Raft
{
    public enum DayPhase { Day, Evening, Night }

    // Trung tâm bản thử 1: kho đồ, đồng hồ ngày đêm, đảo, đồ trôi, danh sách đối tượng.
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        [Header("Dữ liệu")]
        public GameConfig config;

        [Header("Prefab")]
        public Colonist colonistPrefab;
        public Building buildingPrefab;
        public ItemPile pilePrefab;
        public Flotsam flotsamPrefab;
        public ResourceNode treePrefab, rockPrefab;
        public GameObject gravePrefab;

        [Header("Cảnh")]
        [Tooltip("Global Light 2D: màu và độ sáng đổi theo giờ (GameConfig.lightColor / lightIntensity)")]
        public Light2D sun;
        [Tooltip("Vật liệu không bị tối theo ánh sáng (mưa, dấu hiệu)")] public Material unlitMaterial;
        [Tooltip("Hạt mưa, rải quanh camera khi trời mưa")] public Sprite rainSprite;
        public int rainDrops = 160;
        public Transform islandRoot;

        public readonly List<Colonist> colonists = new List<Colonist>();
        public readonly JobBoard jobs = new JobBoard();
        // Dân theo ô (dựng lại mỗi khung hình): tìm người đứng gần mà không phải so với cả đoàn.
        public readonly Dictionary<Vector2Int, List<Colonist>> crewByCell = new Dictionary<Vector2Int, List<Colonist>>();
        readonly Stack<List<Colonist>> cellListPool = new Stack<List<Colonist>>();
        // Chỗ ngồi mép bè đang có người.
        public readonly HashSet<Vector2Int> sitTaken = new HashSet<Vector2Int>();
        public readonly List<Building> blueprints = new List<Building>();
        public readonly List<ItemPile> piles = new List<ItemPile>();
        public readonly List<Flotsam> flotsam = new List<Flotsam>();
        public readonly List<ResourceNode> nodes = new List<ResourceNode>();
        readonly List<GameObject> islandDeco = new List<GameObject>();

        public bool raining;
        float rainTimer, rainFade;
        readonly List<Transform> drops = new List<Transform>();
        readonly List<SpriteRenderer> dropRenderers = new List<SpriteRenderer>();
        readonly List<Vector2> dropUV = new List<Vector2>();

        public float time01;
        public int day = 1;
        public bool docked, docking;
        [Tooltip("Đã bấm rời đảo: cả đội đang rút về bè, đủ người thì bè tự rời")] public bool leaving;
        public bool gameOver;
        public float speed = 1f;

        public string message;
        public float messageTime;

        float flotsamTimer;
        DayPhase lastPhase;
        float dockAnim;
        Vector3 islandFrom, islandTo;
        Vector2Int islandOrigin;

        World W { get { return World.I; } }

        void Awake() { I = this; }

        void Start()
        {
            Time.timeScale = 1f;
            W.FillWater();
            var size = config.startRaftSize;
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                    W.AddRaftCell(new Vector2Int(x, y));
            foreach (var sb in config.startBuildings)
                if (sb.def != null) SpawnBuilding(sb.def, sb.cell, true);
            foreach (var it in config.startItems)
                if (it.item != null) StoreAnywhere(it.item, it.amount);
            foreach (var cat in AllOfKind(BuildKind.Catcher)) cat.water = config.startWater;
            foreach (var tank in AllOfKind(BuildKind.WaterTank)) tank.water = config.startTankWater;
            rainTimer = config.firstRain;
            MakeRain();
            for (int i = 0; i < config.colonists.Count; i++)
            {
                var c = Instantiate(colonistPrefab, World.Ground(new Vector2Int(1 + i, size.y / 2)), Quaternion.identity);
                c.Init(config.colonists[i]);
                colonists.Add(c);
            }
            time01 = config.startTime;
            lastPhase = Phase;
            islandRoot.gameObject.SetActive(false);
            Toast("Lay raft floor, salvage flotsam, then press \"Dock\" to gather wood and stone.", 6f);
        }

        // ---------------------------------------------------------------- đồng hồ

        public DayPhase Phase
        {
            get
            {
                if (time01 >= config.nightStart) return DayPhase.Night;
                if (time01 >= config.eveningStart) return DayPhase.Evening;
                return DayPhase.Day;
            }
        }

        public string ClockText()
        {
            float hours = (6f + time01 * 24f) % 24f;
            int h = (int)hours, m = (int)((hours - h) * 60f);
            string ph = Phase == DayPhase.Day ? "Day" : Phase == DayPhase.Evening ? "Evening" : "Night";
            return "Day " + day + "  " + h.ToString("00") + ":" + m.ToString("00") + "  (" + ph + (raining ? ", rain" : "") + ")";
        }

        public void SetSpeed(float s)
        {
            speed = s;
            Time.timeScale = gameOver ? 0f : s;
        }

        void Update()
        {
            if (gameOver) return;
            float dt = Time.deltaTime;
            time01 += dt / config.dayLength;
            if (time01 >= 1f) { time01 -= 1f; day++; Toast("Dawn. The toxic smoke has cleared.", 3f); }

            var ph = Phase;
            if (ph != lastPhase)
            {
                if (ph == DayPhase.Evening && docked) Toast("Night is coming! The landing party is heading back to the raft.", 5f);
                if (ph == DayPhase.Night && docked) Toast("Toxic smoke has covered the island.", 4f);
                lastPhase = ph;
            }

            IndexCrew();
            UpdateLight();
            UpdateFlotsam(dt);
            UpdateDocking(dt);
            UpdateLeaving();
            UpdateRain(dt);
            if (raining) foreach (var b in AllOfKind(BuildKind.Catcher)) b.TickCatcher(dt);
            if (messageTime > 0) messageTime -= Time.unscaledDeltaTime;

            if (Input.GetKeyDown(KeyCode.Space)) SetSpeed(speed > 0 ? 0 : 1);
            if (Input.GetKeyDown(KeyCode.Alpha1)) SetSpeed(1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetSpeed(2);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetSpeed(3);
        }

        void IndexCrew()
        {
            foreach (var kv in crewByCell) { kv.Value.Clear(); cellListPool.Push(kv.Value); }
            crewByCell.Clear();
            foreach (var c in colonists)
            {
                if (c == null || !c.alive) continue;
                var cell = c.Cell;
                List<Colonist> list;
                if (!crewByCell.TryGetValue(cell, out list))
                {
                    list = cellListPool.Count > 0 ? cellListPool.Pop() : new List<Colonist>();
                    crewByCell[cell] = list;
                }
                list.Add(c);
            }
        }

        void UpdateLight()
        {
            if (sun != null)
            {
                var c = config.lightColor.Evaluate(time01);
                sun.color = Color.Lerp(c, c * config.rainTint, rainFade);
                sun.intensity = config.lightIntensity.Evaluate(time01) * Mathf.Lerp(1f, config.rainLight, rainFade);
            }

            if (W.smokeMap != null)
            {
                float s = time01 < config.eveningStart ? 0f
                    : time01 < config.nightStart ? Mathf.InverseLerp(config.eveningStart, config.nightStart, time01)
                    : time01 < 0.95f ? 1f : Mathf.InverseLerp(1f, 0.95f, time01);
                W.smokeMap.color = new Color(1, 1, 1, s);
            }
        }

        // ---------------------------------------------------------------- kho: đồ nằm trong từng rương

        public int Count(ItemDef item)
        {
            int t = 0;
            if (item == null) return 0;
            foreach (var b in AllOfKind(BuildKind.Storage)) t += b.Has(item);
            return t;
        }

        public int StockTotal()
        {
            int t = 0;
            foreach (var b in AllOfKind(BuildKind.Storage)) t += b.ItemTotal();
            return t;
        }

        public int Capacity() { return CountKind(BuildKind.Storage) * config.storageCap; }
        public int FreeSpace() { return Mathf.Max(0, Capacity() - StockTotal()); }

        // Rương gần nhất còn chỗ / đang có món đồ này (null = không có).
        public Building ChestWithSpace(Vector2Int from)
        {
            return NearestChest(from, b => b.FreeSpace() > 0);
        }

        public Building ChestWith(ItemDef item, Vector2Int from)
        {
            return NearestChest(from, b => b.Has(item) > 0);
        }

        Building NearestChest(Vector2Int from, System.Func<Building, bool> ok)
        {
            Building best = null;
            int bd = int.MaxValue;
            foreach (var b in AllOfKind(BuildKind.Storage))
            {
                if (!ok(b)) continue;
                int d = World.Manhattan(from, b.cell);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        // Đồ ban đầu: xếp lần lượt vào các rương, thừa thì để thành đống trên bè.
        void StoreAnywhere(ItemDef item, int n)
        {
            foreach (var b in AllOfKind(BuildKind.Storage))
            {
                if (n <= 0) return;
                n -= b.Put(item, n);
            }
            if (n > 0) DropPile(item, n, Vector2Int.zero);
        }

        public int FoodTotal() { return Count(config.rawFish) + Count(config.cookedFish) + PileCount(config.rawFish) + PileCount(config.cookedFish); }

        int PileCount(ItemDef item)
        {
            int t = 0;
            foreach (var p in piles) if (p.item == item) t += p.count;
            return t;
        }

        // ---------------------------------------------------------------- mưa

        void MakeRain()
        {
            if (rainSprite == null) return;
            var root = new GameObject("Rain").transform;
            for (int i = 0; i < rainDrops; i++)
            {
                var g = new GameObject("Drop");
                g.transform.SetParent(root, false);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = rainSprite;
                if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
                sr.color = new Color(1f, 1f, 1f, 0.45f);
                sr.sortingOrder = Layers.Smoke + 50;
                sr.enabled = false;
                drops.Add(g.transform);
                dropRenderers.Add(sr);
                dropUV.Add(Vector2.zero);
            }
        }

        void UpdateRain(float dt)
        {
            rainTimer -= dt;
            if (rainTimer <= 0f)
            {
                raining = !raining;
                rainTimer = raining ? Random.Range(config.rainLength.x, config.rainLength.y) : Random.Range(config.rainGap.x, config.rainGap.y);
                Toast(raining ? "It's raining. Water catchers are filling up." : "The rain has stopped.", 3f);
            }
            rainFade = Mathf.MoveTowards(rainFade, raining ? 1f : 0f, dt * 0.5f);
            var cam = Camera.main;
            if (cam == null || drops.Count == 0) return;
            // Hạt mưa sống trong khung màn hình (0..1), mỗi khung hình đổi ra toạ độ thế giới và giữ cỡ cố định trên màn hình:
            // zoom / kéo camera không làm hạt biến mất hay hiện lại.
            float udt = Time.unscaledDeltaTime;
            float scale = cam.orthographicSize / RainRefOrtho;
            int active = Mathf.RoundToInt(drops.Count * rainFade);
            for (int i = 0; i < drops.Count; i++)
            {
                var sr = dropRenderers[i];
                if (i >= active) { sr.enabled = false; continue; }
                var uv = dropUV[i];
                if (!sr.enabled) { sr.enabled = true; uv = new Vector2(Random.value * 1.1f, Random.value); }
                uv += new Vector2(-0.22f / cam.aspect, -1.15f) * udt;
                if (uv.y < -0.03f) uv = new Vector2(Random.value * 1.15f, 1.03f);
                if (uv.x < -0.03f) uv.x += 1.1f;
                dropUV[i] = uv;
                var p = cam.ViewportToWorldPoint(new Vector3(uv.x, uv.y, 10f));
                drops[i].position = new Vector3(p.x, p.y, 0f);
                drops[i].localScale = Vector3.one * scale;
            }
        }

        // Cỡ camera chuẩn (480x270 px, PPU 32): ở cỡ này hạt mưa hiện đúng 1:1 pixel.
        const float RainRefOrtho = 270f / 64f;

        public int WaterTotal()
        {
            int t = 0;
            foreach (var b in AllOfKind(BuildKind.Catcher)) t += b.water;
            foreach (var b in AllOfKind(BuildKind.WaterTank)) t += b.water;
            return t;
        }

        // ---------------------------------------------------------------- công trình

        public IEnumerable<Building> AllOfKind(BuildKind k)
        {
            foreach (var b in W.AllBuildings()) if (b.def.kind == k && b.built) yield return b;
        }

        public int CountKind(BuildKind k) { int n = 0; foreach (var b in AllOfKind(k)) n++; return n; }

        public Building SpawnBuilding(BuildDef def, Vector2Int cell, bool built)
        {
            // sàn bè là ô nền (neo giữa); công trình neo ở đáy -> đặt vào đường sàn của ô
            var b = Instantiate(buildingPrefab, def.kind == BuildKind.Floor ? World.Pos(cell) : World.Ground(cell), Quaternion.identity);
            b.Init(def, cell, built);
            if (def.kind == BuildKind.Floor)
            {
                if (built) { W.AddRaftCell(cell); Destroy(b.gameObject); return null; }
                W.floorBlueprints[cell] = b;
            }
            else W.buildings[cell] = b;
            if (!built) { blueprints.Add(b); jobs.Post(WorkType.Build, b); }
            return b;
        }

        public void PlaceBlueprint(BuildDef def, Vector2Int cell)
        {
            bool ok = def.kind == BuildKind.Floor ? W.CanPlaceFloor(cell) : W.CanPlaceBuilding(cell);
            if (ok) SpawnBuilding(def, cell, false);
        }

        public void CancelBlueprint(Vector2Int cell)
        {
            Building b;
            if (!W.floorBlueprints.TryGetValue(cell, out b))
            {
                b = W.BuildingAt(cell);
                if (b == null || b.built) return;
            }
            b.RefundDelivered();
            RemoveBlueprint(b);
            Destroy(b.gameObject);
        }

        public void RemoveBlueprint(Building b)
        {
            blueprints.Remove(b);
            jobs.Remove(b);
            if (b.def.kind == BuildKind.Floor) W.floorBlueprints.Remove(b.cell);
            else if (!b.built) W.buildings.Remove(b.cell);
        }

        public void CompleteBlueprint(Building b)
        {
            blueprints.Remove(b);
            jobs.Remove(b);
            if (b.def.kind == BuildKind.Floor)
            {
                W.floorBlueprints.Remove(b.cell);
                W.AddRaftCell(b.cell);
                Destroy(b.gameObject);
            }
            else b.SetBuilt();
        }

        // ---------------------------------------------------------------- đồ rơi

        public ItemPile DropPile(ItemDef item, int count, Vector2Int cell)
        {
            if (item == null || count <= 0) return null;
            foreach (var p in piles)
                if (p.cell == cell && p.item == item && p.reservedBy == null) { p.Add(count); return p; }
            var np = Instantiate(pilePrefab, World.Ground(cell) + new Vector3(0f, 0.14f, 0f), Quaternion.identity);   // đáy đống đồ chạm đường sàn
            np.Init(item, count, cell);
            piles.Add(np);
            jobs.Post(WorkType.Haul, np);
            return np;
        }

        public void RemovePile(ItemPile p)
        {
            piles.Remove(p);
            jobs.Remove(p);
            if (p != null) Destroy(p.gameObject);
        }

        // ---------------------------------------------------------------- đồ trôi

        void UpdateFlotsam(float dt)
        {
            flotsamTimer -= dt;
            var rb = W.RaftBounds();
            if (flotsamTimer <= 0f && config.flotsamLoot.Count > 0)
            {
                flotsamTimer = config.flotsamInterval * Random.Range(0.6f, 1.4f);
                float y = Random.Range(rb.yMin - 7f, rb.yMax + 7f);
                var f = Instantiate(flotsamPrefab, new Vector3(rb.xMin - 14f, y, 0), Quaternion.identity);
                var e = PickLoot();
                f.Init(e.item, Random.Range(e.min, e.max + 1), config.flotsamSpeed * Random.Range(0.8f, 1.2f));
                flotsam.Add(f);
            }
            for (int i = flotsam.Count - 1; i >= 0; i--)
            {
                var f = flotsam[i];
                if (f.transform.position.x > rb.xMax + 16f || (docked && W.IsIsland(World.Cell(f.transform.position))))
                {
                    flotsam.RemoveAt(i);
                    jobs.Remove(f);
                    Destroy(f.gameObject);
                }
            }
        }

        LootEntry PickLoot()
        {
            float total = 0;
            foreach (var e in config.flotsamLoot) total += e.weight;
            float r = Random.value * total;
            foreach (var e in config.flotsamLoot) { r -= e.weight; if (r <= 0) return e; }
            return config.flotsamLoot[0];
        }

        // Thuyền viên bơi tới, cầm đồ trôi lên tay.
        public void GrabFlotsam(Flotsam f)
        {
            flotsam.Remove(f);
            jobs.Remove(f);
            Destroy(f.gameObject);
        }

        // ---------------------------------------------------------------- đảo (GDD 5)

        public bool CanToggleDock(out string why)
        {
            why = null;
            if (docking) { why = "The raft is moving"; return false; }
            if (!docked && Phase != DayPhase.Day) { why = "Too dark to dock"; return false; }
            if (leaving) { why = "Waiting for the landing party"; return false; }
            return true;
        }

        public bool CrewOnIsland()
        {
            foreach (var c in colonists)
                if (c.alive && W.IsIsland(c.Cell)) return true;
            return false;
        }

        public void ToggleDock()
        {
            string why;
            if (!CanToggleDock(out why)) { Toast(why, 2.5f); return; }
            if (!docked) { Dock(); return; }
            if (CrewOnIsland())
            {
                // gọi cả đội về; người cuối cùng lên bè thì bè tự rời (UpdateLeaving)
                leaving = true;
                Toast("Calling the landing party back to the raft...", 3f);
            }
            else Undock();
        }

        void UpdateLeaving()
        {
            if (!leaving) return;
            if (!docked) { leaving = false; return; }
            bool busyOnIsland = CrewOnIsland();
            foreach (var c in colonists) if (c.alive && c.TaskOnIsland) busyOnIsland = true;
            if (busyOnIsland) return;
            leaving = false;
            Undock();
        }

        void Dock()
        {
            var map = ParseIsland(config.island);
            int h = map.Length, w = 0;
            foreach (var r in map) w = Mathf.Max(w, r.Length);
            var rb = W.RaftBounds();
            // cột trái của đảo nằm sát mép phải bè, hàng giữa đảo thẳng hàng giữa bè
            int rightX = rb.xMax;
            int midRaftY = rb.yMin + rb.height / 2;
            islandOrigin = new Vector2Int(rightX, midRaftY + h / 2);

            W.islandMap.ClearAllTiles();
            W.smokeMap.ClearAllTiles();
            foreach (var n in nodes) if (n != null) Destroy(n.gameObject);
            nodes.Clear();
            foreach (var g in islandDeco) if (g != null) Destroy(g);
            islandDeco.Clear();
            islandRoot.gameObject.SetActive(true);
            islandRoot.position = Vector3.zero;   // đặt cây/đá theo toạ độ thật trước khi trượt đảo ra xa

            // ô đảo: 's' cát, còn lại là cỏ ('g', 'T', 'R')
            var land = new Dictionary<Vector2Int, char>();
            for (int row = 0; row < h; row++)
                for (int col = 0; col < map[row].Length; col++)
                {
                    char ch = map[row][col];
                    if (ch == '.' || ch == ' ') continue;
                    land[new Vector2Int(islandOrigin.x + col, islandOrigin.y - row)] = ch;
                }
            foreach (var kv in land)
            {
                var cell = kv.Key;
                char ch = kv.Value;
                bool sand = ch == 's';
                var local = new Vector3Int(cell.x, cell.y, 0);
                W.islandMap.SetTile(local, World.Pick(sand ? W.sandTiles : W.grassTiles, cell));
                W.smokeMap.SetTile(local, W.smokeTile);
                IslandDeco(land, cell, sand);
                if (ch == 'T' || ch == 'R')
                {
                    var prefab = ch == 'T' ? treePrefab : rockPrefab;
                    var n = Instantiate(prefab, World.Ground(cell), Quaternion.identity, islandRoot);
                    n.Init(cell, ch == 'T' ? NodeKind.Tree : NodeKind.Rock);
                    nodes.Add(n);
                }
            }
            // trượt đảo từ xa vào
            islandTo = Vector3.zero;
            islandFrom = new Vector3(12f, 0, 0);
            islandRoot.position = islandFrom;
            dockAnim = 0f;
            docking = true;
            Toast("Docking...", 2f);
        }

        // Mép đảo của 1 ô: bờ cát phía trước, bọt phía sau / 2 bên, viền cỏ khi giáp cát, bo góc.
        void IslandDeco(Dictionary<Vector2Int, char> land, Vector2Int c, bool sand)
        {
            bool L = land.ContainsKey(c + Vector2Int.left), R = land.ContainsKey(c + Vector2Int.right);
            bool U = land.ContainsKey(c + Vector2Int.up), D = land.ContainsKey(c + Vector2Int.down);
            void Add(Sprite s, int order) { if (s != null) islandDeco.Add(World.Deco(s, c, islandRoot, order)); }
            if (!sand)
            {
                char n;
                if (land.TryGetValue(c + Vector2Int.left, out n) && n == 's') Add(W.grassEdgeL, -69);
                if (land.TryGetValue(c + Vector2Int.right, out n) && n == 's') Add(W.grassEdgeR, -69);
                if (land.TryGetValue(c + Vector2Int.up, out n) && n == 's') Add(W.grassEdgeU, -69);
                if (land.TryGetValue(c + Vector2Int.down, out n) && n == 's') Add(W.grassEdgeD, -69);
            }
            if (!D) Add(W.shoreFront, -68);
            if (!U) Add(W.shoreTop, -68);
            if (!L) Add(W.shoreL, -67);
            if (!R) Add(W.shoreR, -67);
            if (!L && !U) Add(W.cornerTL, -66);
            if (!R && !U) Add(W.cornerTR, -66);
            if (!L && !D) Add(W.cornerBL, -66);
            if (!R && !D) Add(W.cornerBR, -66);
        }

        void Undock()
        {
            W.islandCells.Clear();
            W.version++;
            // đồ còn nằm trên đảo bị bỏ lại
            for (int i = piles.Count - 1; i >= 0; i--)
                if (!W.IsRaft(piles[i].cell)) RemovePile(piles[i]);
            docked = false;
            islandFrom = Vector3.zero;
            islandTo = new Vector3(12f, 0, 0);
            dockAnim = 0f;
            docking = true;
            Toast("Left the island.", 2f);
        }

        void UpdateDocking(float dt)
        {
            if (!docking) return;
            dockAnim += dt / config.dockTime;
            islandRoot.position = Vector3.Lerp(islandFrom, islandTo, Mathf.SmoothStep(0, 1, dockAnim));
            if (dockAnim < 1f) return;
            docking = false;
            islandRoot.position = islandTo;
            if (islandTo == Vector3.zero)
            {
                docked = true;
                foreach (var p in W.islandMap.cellBounds.allPositionsWithin)
                    if (W.islandMap.HasTile(p)) W.islandCells.Add(new Vector2Int(p.x, p.y));
                W.version++;
                Toast("Docked. Add crew to the landing party, then mark trees / rocks to gather.", 6f);
            }
            else
            {
                islandRoot.gameObject.SetActive(false);
                foreach (var n in nodes) if (n != null) Destroy(n.gameObject);
                nodes.Clear();
            }
        }

        static string[] ParseIsland(IslandDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.map)) return new[] { "s" };
            var lines = def.map.Replace("\r", "").Split('\n');
            var list = new List<string>();
            foreach (var l in lines) if (l.Trim().Length > 0) list.Add(l.TrimEnd());
            return list.ToArray();
        }

        // ---------------------------------------------------------------- chết, thua

        public void OnColonistDied(Colonist dead, string reason)
        {
            Instantiate(gravePrefab, dead.transform.position + new Vector3(0f, 0.125f, 0f), Quaternion.identity);   // chân người -> đáy mộ
            Toast(dead.def.displayName + " died (" + reason + ").", 6f);
            foreach (var c in colonists) if (c.alive) c.mood = Mathf.Max(0, c.mood - config.deathMoodHit);
            bool any = false;
            foreach (var c in colonists) if (c.alive) any = true;
            if (!any) { gameOver = true; Time.timeScale = 0f; }
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void Toast(string msg, float t)
        {
            message = msg;
            messageTime = t;
        }
    }
}
