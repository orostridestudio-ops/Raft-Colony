using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Vật phẩm (GDD 7). Đồ ăn có food > 0.
    [CreateAssetMenu(menuName = "Raft/Item", fileName = "Item")]
    public class ItemDef : ScriptableObject
    {
        public string displayName = "Item";
        public Sprite icon;
        [Tooltip("Hình nhỏ 8x8 lúc thuyền viên cầm trên tay, hiện 1:1 (không co giãn kẻo mất pixel). Trống thì dùng icon thu nhỏ")]
        public Sprite carrySprite;
        [Tooltip("Hình khi trôi trên nước: phần dưới mép nước nhuộm màu nước (Tools/art_float.py). Trống thì dùng icon")]
        public Sprite floatSprite;
        [Tooltip("Lượng no khi ăn 1 cái (0 = không ăn được)")] public float food;
        [Tooltip("Mất bao nhiêu sức khoẻ khi ăn (đồ sống)")] public float healthRisk;
        [Tooltip("Cộng tinh thần khi ăn")] public float moodBonus;
    }
}
