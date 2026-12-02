using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Đặc điểm riêng (GDD 6.3). Nội dung là bản thử, sửa trong Inspector.
    [CreateAssetMenu(menuName = "Raft/Trait", fileName = "Trait")]
    public class TraitDef : ScriptableObject
    {
        public string displayName = "Trait";
        [TextArea] public string description;
        public float hungerRate = 1f, thirstRate = 1f, restRate = 1f;
        public float moodOffset;
        public float workSpeed = 1f;
    }
}
