using UnityEngine;

namespace Raft
{
    public enum NodeKind { Tree, Rock }

    // Cây / đá trên đảo. Bấm để đánh dấu; người trong đội lên bờ tới chặt / đập (GDD 5, 7.1).
    public class ResourceNode : MonoBehaviour
    {
        public NodeKind kind;
        public Vector2Int cell;
        public bool marked;
        public Colonist reservedBy;
        public float progress;
        public SpriteRenderer markIcon;

        public void Init(Vector2Int c, NodeKind k)
        {
            cell = c; kind = k;
            GetComponent<SpriteRenderer>().sortingOrder = Layers.Building(c.y);
            SetMarked(false);
        }

        public void SetMarked(bool m)
        {
            marked = m;
            if (GameManager.I != null)
            {
                if (m) GameManager.I.jobs.Post(WorkType.Gather, this);
                else GameManager.I.jobs.Remove(this);
            }
            if (markIcon != null) markIcon.enabled = m;
        }
    }
}
