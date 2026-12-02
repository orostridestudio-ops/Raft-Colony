using UnityEngine;

namespace Raft
{
    // Đống đồ nằm trên ô (vừa vớt, vừa chặt...). Thuyền viên khuân vào thùng chứa.
    public class ItemPile : MonoBehaviour
    {
        public ItemDef item;
        public int count;
        public Vector2Int cell;
        public Colonist reservedBy;

        public void Init(ItemDef it, int n, Vector2Int c)
        {
            item = it; count = n; cell = c;
            var sr = GetComponent<SpriteRenderer>();
            sr.sprite = it.icon;
            sr.sortingOrder = Layers.Building(c.y) + 1;
        }

        public void Add(int n) { count += n; }
    }
}
