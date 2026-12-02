using UnityEngine;

namespace Raft
{
    // Đồ trôi theo dòng nước qua bè. Bấm vào để đánh dấu, thuyền viên bơi ra lấy rồi cất vào rương (GDD 7.1).
    // Chìm một phần (hình float_ của đồ vật), nhấp nhô 1px; gặp bè / đảo thì dạt sang bên trôi vòng qua, không chui gầm.
    public class Flotsam : MonoBehaviour
    {
        public ItemDef item;
        public int count;
        public bool marked;
        public Colonist reservedBy;
        public SpriteRenderer icon;
        public SpriteRenderer ripple;
        public SpriteRenderer markIcon;

        float speed, bob;
        int dodge;                 // đang dạt lên (+1) / xuống (-1) để vòng qua vật cản, 0 = trôi thẳng

        public void Init(ItemDef it, int n, float spd)
        {
            item = it; count = n; speed = spd;
            icon.sprite = it.floatSprite != null ? it.floatSprite : it.icon;
            bob = Random.value * 6f;
            SetMarked(false);
        }

        public void SetMarked(bool m)
        {
            marked = m;
            if (GameManager.I != null)
            {
                if (m) GameManager.I.jobs.Post(WorkType.Salvage, this);
                else GameManager.I.jobs.Remove(this);
            }
            if (markIcon != null) markIcon.enabled = m;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var p = transform.position;
            if (!Blocked(p))
            {
                p.x += speed * dt;
                dodge = 0;
            }
            else
            {
                if (dodge == 0) dodge = DodgeDir(p);
                p.y += dodge * speed * 1.3f * dt;     // dạt dọc theo mép bè / đảo tới chỗ trống rồi trôi tiếp
            }
            transform.position = p;
            bob += dt * 2f;
            icon.transform.localPosition = new Vector3(0, Mathf.Round(Mathf.Sin(bob)) / 32f, 0);   // nhấp nhô đúng 1 pixel
        }

        // Mép trước của món đồ (nửa bề ngang ~6px) và phần nổi trên mặt nước (~5px trên tâm, 2px dưới).
        const float HalfWidth = 0.2f, Top = 0.15f, Bottom = -0.06f;

        // Mép trước món đồ vừa chạm bè / đảo chưa (xét mép trên và dưới của phần nổi).
        static bool Blocked(Vector3 p)
        {
            var W = World.I;
            if (W == null) return false;
            foreach (float dy in new[] { Top, Bottom })
            {
                var c = World.Cell(p + new Vector3(HalfWidth, dy, 0f));
                if (W.IsRaft(c) || W.IsIsland(c)) return true;
            }
            return false;
        }

        // Dạt về phía gần chỗ trống hơn trong cột vật cản phía trước.
        static int DodgeDir(Vector3 p)
        {
            var W = World.I;
            var ahead = World.Cell(p + new Vector3(HalfWidth, 0f, 0f));
            for (int d = 1; d < 64; d++)
            {
                bool upFree = !W.IsRaft(ahead + new Vector2Int(0, d)) && !W.IsIsland(ahead + new Vector2Int(0, d));
                bool downFree = !W.IsRaft(ahead - new Vector2Int(0, d)) && !W.IsIsland(ahead - new Vector2Int(0, d));
                if (upFree && !downFree) return 1;
                if (downFree && !upFree) return -1;
                if (upFree && downFree) return p.y >= ahead.y ? 1 : -1;
            }
            return 1;
        }
    }
}
