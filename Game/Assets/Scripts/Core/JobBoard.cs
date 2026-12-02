using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Một việc trên bảng: loại việc + thứ cần làm (bản thiết kế, đống đồ, đồ trôi, cây / đá).
    public class Job
    {
        public WorkType type;
        public Component target;
        public int id;          // InstanceID của vật lúc đăng (vật bị huỷ vẫn gỡ được)

        public Vector2Int Cell
        {
            get
            {
                var b = target as Building; if (b != null) return b.cell;
                var p = target as ItemPile; if (p != null) return p.cell;
                var n = target as ResourceNode; if (n != null) return n.cell;
                return World.Cell(target.transform.position);   // đồ trôi: đang trôi
            }
        }
    }

    // Bảng việc chung: việc được đăng lên khi xuất hiện, gỡ xuống khi xong / huỷ.
    // Dân lấy việc gần nhất từ bảng thay vì mỗi người tự quét cả thế giới.
    // Việc phụ thuộc điều kiện (câu cá, nấu ăn, chở nước) không có "vật" để đăng, dân tự xét khi cần.
    public class JobBoard
    {
        readonly List<Job>[] lists = new List<Job>[System.Enum.GetValues(typeof(WorkType)).Length];
        readonly Dictionary<int, Job> byId = new Dictionary<int, Job>();

        // Tăng mỗi khi có việc mới / việc bị gỡ: dân đang rảnh thấy số này đổi thì xét nhận việc ngay.
        public int version;

        public JobBoard()
        {
            for (int i = 0; i < lists.Length; i++) lists[i] = new List<Job>();
        }

        public void Post(WorkType type, Component target)
        {
            if (target == null) return;
            int id = target.GetInstanceID();
            if (byId.ContainsKey(id)) return;
            var j = new Job { type = type, target = target, id = id };
            lists[(int)type].Add(j);
            byId[id] = j;
            version++;
        }

        public void Remove(Component target)
        {
            if (ReferenceEquals(target, null)) return;
            Job j;
            int id = target.GetInstanceID();
            if (!byId.TryGetValue(id, out j)) return;
            byId.Remove(id);
            lists[(int)j.type].Remove(j);
            version++;
        }

        public int Count(WorkType type) { return lists[(int)type].Count; }

        // Việc gần nhất (Manhattan) thoả điều kiện ok. Việc có vật đã bị huỷ thì gỡ luôn.
        public T Nearest<T>(WorkType type, Vector2Int from, System.Func<T, bool> ok) where T : Component
        {
            var list = lists[(int)type];
            T best = null;
            int bd = int.MaxValue;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var j = list[i];
                if (j.target == null) { list.RemoveAt(i); byId.Remove(j.id); continue; }
                var t = j.target as T;
                if (t == null || !ok(t)) continue;
                int d = World.Manhattan(from, j.Cell);
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }
    }
}
