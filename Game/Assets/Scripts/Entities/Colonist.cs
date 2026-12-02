using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Thuyền viên tự làm việc (GDD 3, 6): lo nhu cầu trước, rồi nhận việc theo ưu tiên người chơi đặt.
    // Mỗi việc là một chuỗi bước (IEnumerator) chạy bằng ngăn xếp riêng để có thể huỷ ngay khi cần.
    public class Colonist : MonoBehaviour
    {
        public ColonistDef def;
        [Range(0, 100)] public float hunger = 90, thirst = 90, rest = 90, mood = 60, health = 100;
        public bool alive = true;
        [Tooltip("Thuộc đội lên bờ khi bè cập đảo (GDD 5)")] public bool landingParty;
        [Tooltip("Ưu tiên theo WorkType: 0 tắt, 1 thấp, 2 thường, 3 cao")] public int[] priority = { 2, 2, 2, 2, 2, 2 };
        public string activity = "Idle";

        public SpriteRenderer body;
        public SpriteRenderer carryIcon;
        [Tooltip("Bong bóng \"...\" trên đầu khi nói chuyện")] public SpriteRenderer bubble;

        public ItemDef carryItem;
        public int carryCount;
        public bool fishing;

        readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        readonly List<System.Action> releases = new List<System.Action>();
        bool busy, taskOnIsland, moving, working, swimming, sleeping, sleepingInTent, lastMoveOk;
        // rảnh rỗi: đi dạo, ngồi ngắm biển, nói chuyện, đứng nhìn quanh — có việc / có nhu cầu là bỏ ngay
        bool idling, sitting, talking;
        public Colonist chatPartner;
        Vector2Int? sitSpotValue;
        // chỗ ngồi đang giữ; ghi vào GameManager.sitTaken để người khác khỏi ngồi trùng
        public Vector2Int? sitSpot
        {
            get { return sitSpotValue; }
            set
            {
                if (sitSpotValue.HasValue) G.sitTaken.Remove(sitSpotValue.Value);
                sitSpotValue = value;
                if (value.HasValue) G.sitTaken.Add(value.Value);
            }
        }
        float animT, idleTimer, idleCheck, recentFoodMood;
        int seenJobs = -1;                 // phiên bản bảng việc lần cuối đã xét
        // chống nhận đi nhận lại việc hỏng: ô không tìm được đường thì bỏ qua một lúc;
        // việc vừa nhận đã hỏng ngay nhiều lần liên tiếp thì nghỉ xét việc một chút
        readonly Dictionary<Vector2Int, float> unreachable = new Dictionary<Vector2Int, float>();
        int taskStartFrame, failStreak;
        float workCooldown;
        const float UnreachableTime = 8f, WorkCooldownTime = 1f;
        Vector3 lastPos;

        GameManager G { get { return GameManager.I; } }
        GameConfig C { get { return GameManager.I.config; } }
        World W { get { return World.I; } }
        public Vector2Int Cell { get { return World.Cell(transform.position); } }
        public bool Moving { get { return moving || swimming; } }
        public bool TaskOnIsland { get { return taskOnIsland; } }
        bool InWater { get { return !W.IsRaft(Cell) && !W.IsIsland(Cell); } }

        public void Init(ColonistDef d)
        {
            def = d;
            name = d.displayName;
            body.sprite = d.idle;
            carryIcon.enabled = false;
            lastPos = transform.position;
        }

        // ---------------------------------------------------------------- vòng lặp

        void Update()
        {
            if (!alive) return;
            float dt = Time.deltaTime;
            TickNeeds(dt);
            if (!alive) return;

            bool onIsland = W.IsIsland(Cell);
            if (G.Phase == DayPhase.Night && onIsland) { Die("toxic smoke"); return; }
            // chiều tối: ai đang ở trên đảo hay đang làm việc trên đảo thì bỏ hết, rút về bè
            // chiều tối, hoặc đã bấm rời đảo: ai đang ở / đang làm việc trên đảo thì bỏ hết, rút về bè
            if ((G.Phase != DayPhase.Day || G.leaving) && (onIsland || taskOnIsland) && activity != "Returning to raft")
            {
                Abort();
                StartTask(ReturnToRaft(), "Returning to raft", true);
            }
            if (!G.docked && taskOnIsland) Abort();

            if (!busy && InWater) StartTask(SwimBack(), "Swimming back");   // bị ngắt việc khi đang ở dưới nước
            if (!busy)
            {
                if (workCooldown > 0f) { workCooldown -= dt; IdleTick(); }
                else if (!DecideWork()) IdleTick();
            }
            else if (idling && ((idleCheck -= dt) <= 0f || seenJobs != G.jobs.version))   // đang rảnh: có việc mới đăng thì nhận ngay
            {
                idleCheck = 1f;
                seenJobs = G.jobs.version;
                DecideWork();
            }
            Step();
            Animate(dt);
            Separate(dt);
        }

        // Không cho 2 người đứng trùng chỗ: ai đứng yên mà sát người khác quá thì tự nhích ra, vẫn trong ô của mình.
        // Đang đi thì được đi xuyên qua nhau.
        void Separate(float dt)
        {
            if (moving || swimming || sleepingInTent || InWater) return;
            const float space = 0.38f;
            var me = transform.position;
            var push = Vector3.zero;
            int myId = GetInstanceID();
            var cell = Cell;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    List<Colonist> near;
                    if (!G.crewByCell.TryGetValue(new Vector2Int(cell.x + dx, cell.y + dy), out near)) continue;
                    foreach (var o in near)
                    {
                        if (o == this || !o.alive || o.sleepingInTent) continue;
                        var d = me - o.transform.position;
                        d.z = 0;
                        float dist = d.magnitude;
                        if (dist >= space) continue;
                        if (dist < 0.001f) d = myId < o.GetInstanceID() ? Vector3.left : Vector3.right;   // trùng hẳn: tách theo thứ tự
                        push += d.normalized * (space - dist);
                    }
                }
            if (push == Vector3.zero) return;
            var c = World.Pos(Cell);
            var np = me + push * Mathf.Min(1f, 6f * dt);
            np.x = Mathf.Clamp(np.x, c.x - 0.4f, c.x + 0.4f);
            np.y = Mathf.Clamp(np.y, c.y - 0.4f, c.y + 0.4f);
            lastPos += np - me;            // nhích ra không tính là đi (không lật mặt, không đổi dáng)
            transform.position = np;
        }

        void Step()
        {
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (top.MoveNext())
                {
                    var sub = top.Current as IEnumerator;
                    if (sub != null) { stack.Push(sub); continue; }
                    return;
                }
                stack.Pop();
            }
            if (busy) EndTask();
        }

        void StartTask(IEnumerator t, string label, bool usesIsland = false, bool idle = false)
        {
            taskStartFrame = Time.frameCount;
            if (idling) StopIdle();
            idling = idle;
            stack.Clear();
            stack.Push(t);
            busy = true;
            taskOnIsland = usesIsland;
            activity = label;
        }

        // Bỏ trạng thái rảnh (ngồi, nói chuyện) khi chuyển sang việc khác.
        void StopIdle()
        {
            idling = sitting = talking = false;
            moving = working = false;
            sitSpot = null;
            if (chatPartner != null && chatPartner.chatPartner == this) chatPartner.chatPartner = null;
            chatPartner = null;
        }

        void EndTask()
        {
            if (!idling && Time.frameCount - taskStartFrame <= 1)
            {
                if (++failStreak >= 3) { failStreak = 0; workCooldown = WorkCooldownTime; }
            }
            else failStreak = 0;
            if (idling) StopIdle();
            ReleaseAll();
            busy = false;
            taskOnIsland = false;
            moving = working = swimming = sleeping = sleepingInTent = false;
            fishing = false;
            activity = "Idle";
        }

        public void Abort()
        {
            stack.Clear();
            DropCarry();
            EndTask();
        }

        void Reserve(System.Action release) { releases.Add(release); }

        void ReleaseAll()
        {
            foreach (var r in releases) r();
            releases.Clear();
        }

        // ---------------------------------------------------------------- nhu cầu (GDD 6.1)

        float Mul(System.Func<TraitDef, float> f)
        {
            float v = 1f;
            foreach (var t in def.traits) if (t != null) v *= f(t);
            return v;
        }

        float Add(System.Func<TraitDef, float> f)
        {
            float v = 0f;
            foreach (var t in def.traits) if (t != null) v += f(t);
            return v;
        }

        void TickNeeds(float dt)
        {
            float slow = sleeping ? 0.5f : 1f;
            hunger = Mathf.Max(0, hunger - C.hungerPerSec * Mul(t => t.hungerRate) * slow * dt);
            thirst = Mathf.Max(0, thirst - C.thirstPerSec * Mul(t => t.thirstRate) * slow * dt);
            if (!sleeping) rest = Mathf.Max(0, rest - C.restPerSec * Mul(t => t.restRate) * dt);

            if (hunger <= 0 || thirst <= 0) health -= C.starveDamage * dt;
            else if (hunger > 20 && thirst > 20) health = Mathf.Min(100, health + C.healthRegen * dt);

            recentFoodMood = Mathf.Max(0, recentFoodMood - dt * 0.05f);
            float target = 60 + Add(t => t.moodOffset) + recentFoodMood
                           + (hunger > 50 ? 5 : hunger < 20 ? -15 : -5)
                           + (thirst > 50 ? 5 : thirst < 20 ? -15 : -5)
                           + (rest > 40 ? 0 : -10);
            mood = Mathf.Clamp(mood + (target - mood) * 0.02f * dt, 0, 100);

            if (health <= 0) Die(hunger <= 0 ? "starvation" : "dehydration");
        }

        public float WorkSpeed(WorkType w)
        {
            float s = def.strengths.Contains(w) ? C.strengthSpeed : def.weaknesses.Contains(w) ? C.weaknessSpeed : C.neutralSpeed;
            s *= Mul(t => t.workSpeed);
            if (mood < C.lowMood) s *= C.lowMoodWorkSpeed;
            return s;
        }

        // ---------------------------------------------------------------- chọn việc

        // Nhu cầu trước, rồi việc theo ưu tiên. Trả về true nếu đã nhận một việc.
        bool DecideWork()
        {
            if (thirst < C.drinkBelow)
            {
                var src = NearestWater();
                if (src != null) { StartTask(Drink(src), "Drinking"); return true; }
            }
            if (hunger < C.eatBelow && HasFood() && G.CountKind(BuildKind.Storage) > 0)
            {
                StartTask(Eat(), "Eating");
                return true;
            }
            if (rest < C.sleepBelow || (G.Phase == DayPhase.Night && rest < 85f))
            {
                StartTask(Sleep(), "Sleeping");
                return true;
            }
            for (int p = 3; p >= 1; p--)
                for (int w = 0; w < priority.Length; w++)
                    if (priority[w] == p && TryWork((WorkType)w)) return true;
            return false;
        }

        // Không có việc: chọn một hoạt động rảnh cho tự nhiên.
        void IdleTick()
        {
            // hết việc trên đảo thì về bè (việc rảnh chỉ làm trên bè)
            if (W.IsIsland(Cell)) { StartTask(ReturnToRaft(), "Returning to raft", true); return; }
            idleTimer -= Time.deltaTime;
            if (idleTimer > 0f || !W.IsRaft(Cell)) return;
            idleTimer = Random.Range(0.3f, 1.2f);
            float r = Random.value;
            if (r < 0.3f)
            {
                var target = RandomRaftCell();
                if (target != null) { StartTask(IdleWander(target.Value), "Wandering", false, true); return; }
            }
            if (r < 0.55f)
            {
                var spot = FreeSitSpot();
                if (spot != null) { sitSpot = spot; StartTask(SitByWater(spot.Value), "Sitting by the water", false, true); return; }
            }
            if (r < 0.8f)
            {
                var mate = ChatMate();
                if (mate != null)
                {
                    chatPartner = mate;
                    mate.JoinChat(this);
                    StartTask(ChatGo(mate), "Chatting with " + mate.def.displayName, false, true);
                    chatPartner = mate;                 // StartTask -> StopIdle không xoá vì idling lúc đó còn false
                    return;
                }
            }
            StartTask(LookAround(Random.Range(3f, 6f)), "Looking around", false, true);
        }

        Vector2Int? RandomRaftCell()
        {
            var list = W.raftCells;
            if (list.Count == 0) return null;
            int i = Random.Range(0, list.Count), k = 0;
            foreach (var c in list) { if (k++ == i) return c; }
            return null;
        }

        // Ô mép bè giáp nước, chưa ai ngồi, không có công trình.
        Vector2Int? FreeSitSpot()
        {
            var spots = new List<Vector2Int>();
            foreach (var c in W.raftCells)
            {
                if (!W.IsRaftEdge(c) || W.BuildingAt(c) != null || G.sitTaken.Contains(c)) continue;
                spots.Add(c);
            }
            return spots.Count == 0 ? (Vector2Int?)null : spots[Random.Range(0, spots.Count)];
        }

        // Người khác cũng đang rảnh trên bè (hoặc chưa làm gì) và chưa nói chuyện với ai.
        Colonist ChatMate()
        {
            var list = new List<Colonist>();
            foreach (var o in G.colonists)
                if (o != this && o.alive && (!o.busy || o.idling) && o.chatPartner == null && W.IsRaft(o.Cell)) list.Add(o);
            return list.Count == 0 ? null : list[Random.Range(0, list.Count)];
        }

        // Được người khác rủ nói chuyện: dừng việc rảnh đang làm, đứng chờ.
        public void JoinChat(Colonist other)
        {
            StartTask(ChatListen(other), "Chatting with " + other.def.displayName, false, true);
            chatPartner = other;
        }

        Building NearestWater()
        {
            Building best = null;
            int bd = int.MaxValue;
            foreach (var b in W.AllBuildings())
            {
                if (!b.built || b.water <= 0) continue;
                if (b.def.kind != BuildKind.Catcher && b.def.kind != BuildKind.WaterTank) continue;
                int d = World.Manhattan(Cell, b.cell);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        bool Reachable(Vector2Int c)
        {
            float until;
            if (!unreachable.TryGetValue(c, out until)) return true;
            if (until > Time.time) return false;
            unreachable.Remove(c);
            return true;
        }

        bool HasFood() { return G.Count(C.cookedFish) > 0 || G.Count(C.rawFish) > 0; }

        bool CanUseIsland() { return landingParty && G.docked && G.Phase == DayPhase.Day && !G.leaving; }

        bool TryWork(WorkType w)
        {
            switch (w)
            {
                case WorkType.Build: return TryBuild();
                case WorkType.Haul: return TryHaul();
                case WorkType.Salvage: return TrySalvage();
                case WorkType.Fish: return TryFish();
                case WorkType.Cook: return TryCook();
                case WorkType.Gather: return TryGather();
            }
            return false;
        }

        bool TryBuild()
        {
            var best = G.jobs.Nearest<Building>(WorkType.Build, Cell,
                b => b.reservedBy == null && Reachable(b.cell) && (b.NextMissing() == null || b.MaterialsAvailable()));
            if (best == null) return false;
            var bb = best;
            bb.reservedBy = this;
            Reserve(() => { if (bb != null) bb.reservedBy = null; });
            StartTask(BuildTask(bb), "Building " + bb.def.displayName.ToLower());
            return true;
        }

        bool TryHaul()
        {
            if (TryHaulWater()) return true;
            if (G.FreeSpace() <= 0) return false;
            bool island = CanUseIsland();
            var best = G.jobs.Nearest<ItemPile>(WorkType.Haul, Cell,
                p => p.reservedBy == null && Reachable(p.cell) && (W.IsRaft(p.cell) || (island && W.IsIsland(p.cell))));
            if (best == null) return false;
            var pp = best;
            pp.reservedBy = this;
            Reserve(() => { if (pp != null) pp.reservedBy = null; });
            StartTask(HaulTask(pp), "Hauling " + pp.item.displayName.ToLower(), W.IsIsland(pp.cell));
            return true;
        }

        // Chỗ hứng nước có nước + bể còn chỗ -> chở nước về bể để chỗ hứng trống mà hứng tiếp.
        bool TryHaulWater()
        {
            Building src = null, dst = null;
            int bd = int.MaxValue;
            foreach (var b in G.AllOfKind(BuildKind.Catcher))
            {
                if (b.water < C.haulWaterMin || b.reservedBy != null || !Reachable(b.cell)) continue;
                int d = World.Manhattan(Cell, b.cell);
                if (d < bd) { bd = d; src = b; }
            }
            if (src == null) return false;
            bd = int.MaxValue;
            foreach (var b in G.AllOfKind(BuildKind.WaterTank))
            {
                if (b.water >= C.tankCap || !Reachable(b.cell)) continue;
                int d = World.Manhattan(src.cell, b.cell);
                if (d < bd) { bd = d; dst = b; }
            }
            if (dst == null) return false;
            var s = src;
            s.reservedBy = this;
            Reserve(() => { if (s != null) s.reservedBy = null; });
            StartTask(HaulWaterTask(s, dst), "Carrying water");
            return true;
        }

        bool TrySalvage()
        {
            if (G.FreeSpace() <= 0) return false;
            var rb = W.RaftBounds();
            // đã trong tầm bơi, hoặc đang trôi tới ngang bè
            var best = G.jobs.Nearest<Flotsam>(WorkType.Salvage, Cell, f =>
            {
                if (!f.marked || f.reservedBy != null) return false;
                var p = f.transform.position;
                bool coming = p.x < rb.xMax - 1 && p.y > rb.yMin - 1 - C.swimRange && p.y < rb.yMax + C.swimRange;
                return coming || InSwimRange(f);
            });
            if (best == null) return false;
            var ff = best;
            ff.reservedBy = this;
            Reserve(() => { if (ff != null) ff.reservedBy = null; });
            StartTask(SalvageTask(ff), "Salvaging " + ff.item.displayName.ToLower());
            return true;
        }

        // Đồ trôi đang ở dưới nước và cách mép bè gần nhất không quá tầm bơi.
        bool InSwimRange(Flotsam f, float extra = 0f)
        {
            var p = f.transform.position;
            if (W.IsRaft(World.Cell(p))) return false;
            var e = W.NearestEdge(p);
            return e != null && Vector3.Distance(World.Pos(e.Value), p) <= C.swimRange + extra;
        }

        bool TryFish()
        {
            if (C.rawFish == null || G.FoodTotal() >= C.foodTarget) return false;
            int fishers = 0;
            foreach (var c in G.colonists) if (c.alive && c.fishing) fishers++;
            if (fishers >= C.maxFishers) return false;
            var spot = W.NearestEdge(transform.position, c => !OccupiedByFisher(c));
            if (spot == null) return false;
            fishing = true;
            StartTask(FishTask(spot.Value), "Fishing");
            fishing = true;
            return true;
        }

        bool OccupiedByFisher(Vector2Int cell)
        {
            foreach (var c in G.colonists) if (c != this && c.alive && c.fishing && c.Cell == cell) return true;
            return false;
        }

        bool TryCook()
        {
            if (C.rawFish == null || G.Count(C.rawFish) <= 0 || G.Count(C.cookedFish) >= C.foodTarget) return false;
            if (G.CountKind(BuildKind.Storage) == 0) return false;
            var stove = NearestBuilding(BuildKind.Stove, b => b.reservedBy == null);
            if (stove == null) return false;
            stove.reservedBy = this;
            Reserve(() => { if (stove != null) stove.reservedBy = null; });
            StartTask(CookTask(stove), "Cooking");
            return true;
        }

        bool TryGather()
        {
            if (!CanUseIsland()) return false;
            var best = G.jobs.Nearest<ResourceNode>(WorkType.Gather, Cell, n => n.marked && n.reservedBy == null && Reachable(n.cell));
            if (best == null) return false;
            var nn = best;
            nn.reservedBy = this;
            Reserve(() => { if (nn != null) nn.reservedBy = null; });
            StartTask(GatherTask(nn), nn.kind == NodeKind.Tree ? "Chopping tree" : "Mining rock", true);
            return true;
        }

        Building NearestBuilding(BuildKind k, System.Func<Building, bool> filter = null)
        {
            Building best = null;
            int bd = int.MaxValue;
            foreach (var b in G.AllOfKind(k))
            {
                if (filter != null && !filter(b)) continue;
                int d = World.Manhattan(Cell, b.cell);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        // ---------------------------------------------------------------- các bước dùng chung

        IEnumerator MoveTo(Vector2Int target, bool adjacentOk = false)
        {
            lastMoveOk = false;
            var req = PathService.I.Request(Cell, target, landingParty && G.docked, adjacentOk);
            while (!req.done) yield return null;          // đường chạy trong job Burst, có kết quả ở khung hình sau
            var path = req.path;
            if (path == null) { unreachable[target] = Time.time + UnreachableTime; yield break; }
            moving = true;
            foreach (var c in path)
            {
                if (!W.Walkable(c, true)) { moving = false; yield break; }
                var dest = World.Ground(c);
                while ((transform.position - dest).sqrMagnitude > 0.0004f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, dest, C.moveSpeed * Time.deltaTime);
                    yield return null;
                }
            }
            moving = false;
            lastMoveOk = true;
        }

        IEnumerator Work(float seconds, WorkType w)
        {
            working = true;
            float done = 0f;
            while (done < seconds)
            {
                done += Time.deltaTime * WorkSpeed(w);
                yield return null;
            }
            working = false;
        }

        IEnumerator Wait(float seconds)
        {
            working = true;
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
            working = false;
        }

        // Tới rương gần nhất có món đồ, lấy tối đa n cái lên tay (lastMoveOk = false nếu không lấy được).
        IEnumerator Fetch(ItemDef item, int n)
        {
            var ch = G.ChestWith(item, Cell);
            lastMoveOk = false;
            if (ch == null) yield break;
            yield return MoveTo(ch.cell);
            if (!lastMoveOk || ch == null) { lastMoveOk = false; yield break; }
            int k = ch.Take(item, n);
            lastMoveOk = k > 0;
            if (k > 0) SetCarry(item, k);
        }

        // Mang đồ đang cầm tới rương còn chỗ và cất vào; hết chỗ thì đặt thành đống tại chỗ.
        IEnumerator StoreCarry()
        {
            int guard = 0;
            while (carryCount > 0 && guard++ < 6)
            {
                var ch = G.ChestWithSpace(Cell);
                if (ch == null) break;
                yield return MoveTo(ch.cell);
                if (!lastMoveOk || ch == null) break;
                int k = ch.Put(carryItem, carryCount);
                SetCarry(carryItem, carryCount - k);
            }
            if (carryCount > 0) DropCarry();
        }

        // Bơi thẳng về mép bè gần nhất.
        IEnumerator SwimToRaft()
        {
            var e = W.NearestEdge(transform.position);
            if (e == null) yield break;
            swimming = true;
            var dest = World.Ground(e.Value);
            while ((transform.position - dest).sqrMagnitude > 0.0004f)
            {
                transform.position = Vector3.MoveTowards(transform.position, dest, C.swimSpeed * Time.deltaTime);
                yield return null;
            }
            swimming = false;
        }

        IEnumerator SwimBack()
        {
            yield return SwimToRaft();
            if (carryCount > 0) yield return StoreCarry();
        }

        void SetCarry(ItemDef item, int n)
        {
            carryItem = n > 0 ? item : null;
            carryCount = n;
            carryIcon.enabled = n > 0;
            if (n > 0)
            {
                // hình cầm tay 8x8 hiện đúng 1:1; không có thì thu nhỏ icon (sẽ mất bớt pixel)
                carryIcon.sprite = item.carrySprite != null ? item.carrySprite : item.icon;
                carryIcon.transform.localScale = Vector3.one * (item.carrySprite != null ? 1f : 0.6f);
            }
        }

        void DropCarry()
        {
            if (InWater && alive) return;          // đang bơi: giữ đồ trên tay, lên bè rồi cất
            if (carryItem != null && carryItem == C.waterItem) { SetCarry(null, 0); return; }   // nước: đổ mất
            if (carryCount > 0 && carryItem != null)
            {
                var cell = Cell;
                if (W.IsRaft(cell) || W.IsIsland(cell)) G.DropPile(carryItem, carryCount, cell);
            }
            SetCarry(null, 0);
        }

        // ---------------------------------------------------------------- việc cụ thể

        IEnumerator Wander(Vector2Int target)
        {
            yield return MoveTo(target);
        }

        IEnumerator ReturnToRaft()
        {
            Vector2Int? best = null;
            int bd = int.MaxValue;
            foreach (var c in W.raftCells)
            {
                int d = World.Manhattan(c, Cell);
                if (d < bd) { bd = d; best = c; }
            }
            if (best == null) yield break;
            var req = PathService.I.Request(Cell, best.Value, true, false);
            while (!req.done) yield return null;
            var path = req.path;
            if (path == null) yield break;
            moving = true;
            foreach (var c in path)
            {
                var dest = World.Ground(c);
                while ((transform.position - dest).sqrMagnitude > 0.0004f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, dest, C.moveSpeed * 1.2f * Time.deltaTime);
                    yield return null;
                }
            }
            moving = false;
        }

        IEnumerator BuildTask(Building b)
        {
            bool floor = b.def.kind == BuildKind.Floor;
            int guard = 0;
            while (b != null && b.NextMissing() != null && guard++ < 20)
            {
                var item = b.NextMissing();
                yield return Fetch(item, Mathf.Min(b.Needed(item), C.carryCap));
                if (!lastMoveOk || b == null) yield break;
                int n = carryCount;
                yield return MoveTo(b.cell, floor);
                if (!lastMoveOk || b == null) yield break;
                b.Deliver(item, n);
                SetCarry(null, 0);
            }
            if (b == null) yield break;
            yield return MoveTo(b.cell, floor);
            if (!lastMoveOk || b == null) yield break;
            working = true;
            while (b != null && b.progress < b.def.work)
            {
                b.progress += Time.deltaTime * WorkSpeed(WorkType.Build);
                yield return null;
            }
            working = false;
            if (b != null) G.CompleteBlueprint(b);
        }

        IEnumerator HaulTask(ItemPile p)
        {
            yield return MoveTo(p.cell);
            if (!lastMoveOk || p == null) yield break;
            int n = Mathf.Min(p.count, C.carryCap, G.FreeSpace());
            if (n <= 0) yield break;
            var item = p.item;
            p.count -= n;
            if (p.count <= 0) G.RemovePile(p);
            SetCarry(item, n);
            taskOnIsland = false;               // đã cầm đồ, đường về bè không tính là việc trên đảo
            yield return StoreCarry();
        }

        IEnumerator HaulWaterTask(Building src, Building dst)
        {
            yield return MoveTo(src.cell);
            if (!lastMoveOk || src == null || dst == null) yield break;
            int n = Mathf.Min(src.water, C.carryCap, C.tankCap - dst.water);
            if (n <= 0) yield break;
            src.water -= n;
            SetCarry(C.waterItem, n);
            yield return Work(0.6f, WorkType.Haul);
            yield return MoveTo(dst.cell);
            if (!lastMoveOk || dst == null) yield break;           // huỷ giữa đường: nước đổ mất
            int k = Mathf.Min(carryCount, C.tankCap - dst.water);
            dst.water += k;
            SetCarry(null, 0);
        }

        // ---------------------------------------------------------------- rảnh rỗi

        IEnumerator IdleWander(Vector2Int target)
        {
            yield return MoveTo(target);
            yield return LookAround(Random.Range(1.5f, 4f));
        }

        IEnumerator LookAround(float seconds)
        {
            float t = 0f, flip = Random.Range(0.8f, 2f);
            while (t < seconds)
            {
                t += Time.deltaTime;
                flip -= Time.deltaTime;
                if (flip <= 0f) { body.flipX = !body.flipX; flip = Random.Range(1f, 2.5f); }
                yield return null;
            }
        }

        IEnumerator SitByWater(Vector2Int spot)
        {
            yield return MoveTo(spot);
            if (!lastMoveOk) yield break;
            // quay mặt ra phía có nước
            if (!W.IsRaft(spot + Vector2Int.left)) body.flipX = true;
            else if (!W.IsRaft(spot + Vector2Int.right)) body.flipX = false;
            sitting = true;
            float t = 0f, len = Random.Range(8f, 16f);
            while (t < len) { t += Time.deltaTime; yield return null; }
            sitting = false;
        }

        IEnumerator ChatGo(Colonist mate)
        {
            // tới ô cạnh bạn nói chuyện
            Vector2Int? stand = null;
            foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up })
                if (W.IsRaft(mate.Cell + d)) { stand = mate.Cell + d; break; }
            if (stand == null) yield break;
            yield return MoveTo(stand.Value);
            if (!lastMoveOk || mate == null || mate.chatPartner != this) yield break;
            talking = true;
            float t = 0f, len = Random.Range(5f, 9f), turn = 0f;
            bool mine = true;
            while (t < len && mate != null && mate.alive && mate.chatPartner == this)
            {
                t += Time.deltaTime;
                turn -= Time.deltaTime;
                if (turn <= 0f) { mine = !mine; turn = Random.Range(0.9f, 1.8f); }
                body.flipX = mate.transform.position.x < transform.position.x;
                bubble.enabled = mine;
                mate.bubble.enabled = !mine;
                yield return null;
            }
            if (mate != null) mate.bubble.enabled = false;
            if (mate != null && mate.chatPartner == this) mate.chatPartner = null;   // người kia hết chờ
        }

        IEnumerator ChatListen(Colonist mate)
        {
            talking = true;
            float t = 0f;
            while (t < 20f && mate != null && mate.alive && chatPartner == mate && mate.chatPartner == this)
            {
                t += Time.deltaTime;
                if (Vector3.Distance(mate.transform.position, transform.position) < 1.5f)
                    body.flipX = mate.transform.position.x < transform.position.x;
                yield return null;
            }
            bubble.enabled = false;
        }

        IEnumerator SalvageTask(Flotsam f)
        {
            // 1. ra mép bè gần chỗ đồ trôi, chờ đồ vào tầm bơi
            int guard = 0;
            while (f != null && !InSwimRange(f) && guard++ < 80)
            {
                var e = W.NearestEdge(f.transform.position);
                if (e == null) yield break;
                if (Cell != e.Value)
                {
                    yield return MoveTo(e.Value);
                    if (!lastMoveOk) yield break;
                }
                if (f == null) yield break;
                if (f.transform.position.x > transform.position.x + C.swimRange) yield break; // đã trôi qua
                if (!InSwimRange(f)) yield return Wait(0.4f);
            }
            if (f == null || !InSwimRange(f)) yield break;
            // 2. nhảy xuống, bơi tới đồ
            swimming = true;
            while (f != null)
            {
                if (!InSwimRange(f, 1.5f)) { yield return SwimToRaft(); yield break; }   // trôi quá xa, bỏ
                var tp = f.transform.position;
                transform.position = Vector3.MoveTowards(transform.position, tp, C.swimSpeed * Time.deltaTime);
                if ((transform.position - tp).sqrMagnitude < 0.04f) break;
                yield return null;
            }
            if (f == null) { yield return SwimToRaft(); yield break; }
            var item = f.item;
            int n = f.count;
            G.GrabFlotsam(f);
            SetCarry(item, n);
            yield return Work(C.grabTime, WorkType.Salvage);
            // 3. bơi về bè, mang vào rương
            yield return SwimToRaft();
            yield return StoreCarry();
        }

        IEnumerator FishTask(Vector2Int spot)
        {
            fishing = true;
            yield return MoveTo(spot);
            if (!lastMoveOk) yield break;
            fishing = true;
            yield return Work(C.fishTime, WorkType.Fish);
            fishing = false;
            SetCarry(C.rawFish, 1);
            yield return StoreCarry();
        }

        IEnumerator CookTask(Building stove)
        {
            yield return Fetch(C.rawFish, 1);
            if (!lastMoveOk || stove == null) yield break;
            yield return MoveTo(stove.cell);
            if (!lastMoveOk || stove == null) yield break;
            SetCarry(null, 0);
            yield return Work(C.cookTime, WorkType.Cook);
            SetCarry(C.cookedFish, 1);
            yield return StoreCarry();
        }

        IEnumerator GatherTask(ResourceNode n)
        {
            yield return MoveTo(n.cell);
            if (!lastMoveOk || n == null) yield break;
            // đứng sang bên cạnh gốc cây / tảng đá (phía có ô đi được), quay mặt vào
            float side = W.Walkable(n.cell + Vector2Int.left, true) ? -1f : 1f;
            var spot = World.Ground(n.cell) + new Vector3(side * 0.36f, 0f, 0f);
            moving = true;
            while ((transform.position - spot).sqrMagnitude > 0.0004f)
            {
                transform.position = Vector3.MoveTowards(transform.position, spot, C.moveSpeed * Time.deltaTime);
                yield return null;
            }
            moving = false;
            if (n == null) yield break;
            body.flipX = side > 0f;
            working = true;
            float need = n.kind == NodeKind.Tree ? C.chopTime : C.mineTime;
            while (n != null && n.progress < need)
            {
                n.progress += Time.deltaTime * WorkSpeed(WorkType.Gather);
                yield return null;
            }
            working = false;
            if (n == null) yield break;
            var y = n.kind == NodeKind.Tree ? C.treeYield : C.rockYield;
            G.DropPile(y.item, y.amount, n.cell);
            G.nodes.Remove(n);
            G.jobs.Remove(n);
            Destroy(n.gameObject);
        }

        IEnumerator Eat()
        {
            var food = G.Count(C.cookedFish) > 0 ? C.cookedFish : C.rawFish;
            var ch = G.ChestWith(food, Cell);
            if (ch == null) yield break;
            yield return MoveTo(ch.cell);
            if (!lastMoveOk || ch == null || ch.Take(food, 1) <= 0) yield break;
            yield return Wait(1.5f);
            hunger = Mathf.Min(100, hunger + food.food);
            health = Mathf.Max(1, health - food.healthRisk);
            recentFoodMood = Mathf.Max(recentFoodMood, food.moodBonus);
        }

        IEnumerator Drink(Building cat)
        {
            yield return MoveTo(cat.cell);
            if (!lastMoveOk || cat == null || cat.water <= 0) yield break;   // cat: chỗ hứng nước hoặc bể nước
            yield return Wait(1f);
            if (cat == null || cat.water <= 0) yield break;
            cat.water--;
            thirst = Mathf.Min(100, thirst + 45f);
        }

        IEnumerator Sleep()
        {
            var bed = NearestBuilding(BuildKind.Bed, b => b.owner == null);
            bool inBed = false;
            if (bed != null)
            {
                bed.owner = this;
                var bb = bed;
                Reserve(() => { if (bb != null && bb.owner == this) bb.owner = null; });
                yield return MoveTo(bed.cell);
                inBed = lastMoveOk;
            }
            sleeping = true;
            sleepingInTent = inBed;
            float gain = inBed ? C.restGainBed : C.restGainFloor;
            while (rest < 98f && thirst > 12f && hunger > 8f)
            {
                rest = Mathf.Min(100, rest + gain * Time.deltaTime);
                if (!inBed) mood = Mathf.Max(0, mood - 0.02f * Time.deltaTime);
                yield return null;
            }
            sleeping = false;
            sleepingInTent = false;
        }

        // ---------------------------------------------------------------- chết, hình ảnh

        void Die(string reason)
        {
            if (!alive) return;
            alive = false;
            sitSpot = null;
            stack.Clear();
            ReleaseAll();
            if (W.IsRaft(Cell)) DropCarry();
            busy = false;
            fishing = false;
            activity = "Dead";
            G.OnColonistDied(this, reason);
            gameObject.SetActive(false);
        }

        void Animate(float dt)
        {
            animT += dt;
            var delta = transform.position - lastPos;
            lastPos = transform.position;
            if (Mathf.Abs(delta.x) > 0.0005f) body.flipX = delta.x < 0;
            Sprite s = def.idle;
            // dáng bơi chỉ khi thật sự đang ở ô nước; đoạn đi trên bè (ra mép, về mép, cắt qua bè) vẫn là đi bộ
            bool inWater = InWater;
            bool walking = moving || (swimming && !inWater && delta.sqrMagnitude > 0.0000001f);
            if (inWater && def.swim1 != null) s = ((int)(animT * 3f) % 2 == 0) ? def.swim1 : def.swim2;
            else if (sitting && def.sit != null) s = def.sit;
            else if (walking) s = ((int)(animT * 6f) % 2 == 0) ? def.walk1 : def.walk2;
            else if (working) s = ((int)(animT * 3f) % 2 == 0) ? def.work : def.idle;
            body.sprite = s;
            body.enabled = !sleepingInTent;                 // ngủ trong lều thì không thấy người
            bool lying = sleeping && !sleepingInTent;
            body.transform.localRotation = Quaternion.Euler(0, 0, lying ? 90f : 0f);
            body.transform.localPosition = lying ? new Vector3(0.19f, 0.06f, 0f) : Vector3.zero;   // nằm: xoay quanh chân rồi kéo về giữa
            int order = Layers.Unit(transform.position.y);
            body.sortingOrder = order;
            carryIcon.sortingOrder = order + 1;
            if (!talking && bubble != null) bubble.enabled = false;
            if (bubble != null) bubble.sortingOrder = order + 2;
            carryIcon.transform.localPosition = new Vector3(0, inWater ? 0.36f : 0.44f, 0);  // người neo ở chân: sát đỉnh đầu; bơi: đội trên đầu
        }
    }
}
