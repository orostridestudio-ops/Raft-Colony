using UnityEngine;

namespace Raft
{
    // Đồ trôi qua bè. Bấm vào để đánh dấu, thuyền viên bơi ra lấy rồi cất vào rương (GDD 7.1).
    public class Flotsam : MonoBehaviour
    {
        public ItemDef item;
        public int count;
        public bool marked;
        public Colonist reservedBy;
        public SpriteRenderer icon;
        public SpriteRenderer markIcon;

        float speed, bob;

        public void Init(ItemDef it, int n, float spd)
        {
            item = it; count = n; speed = spd;
            icon.sprite = it.icon;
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
            transform.position += Vector3.right * speed * Time.deltaTime;
            bob += Time.deltaTime * 2f;
            icon.transform.localPosition = new Vector3(0, Mathf.Sin(bob) * 0.06f, 0);
        }
    }
}
