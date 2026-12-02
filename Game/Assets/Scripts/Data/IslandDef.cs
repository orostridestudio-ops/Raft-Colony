using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Bản đồ đảo (GDD 5): mỗi dòng 1 hàng, dòng đầu là hàng trên cùng.
    // '.' nước, 's' cát, 'g' cỏ, 'T' cây (trên cỏ), 'R' đá (trên cỏ). Cột trái phải có cát để bè cập vào.
    [CreateAssetMenu(menuName = "Raft/Island", fileName = "Island")]
    public class IslandDef : ScriptableObject
    {
        public string displayName = "Island";
        [TextArea(8, 30)] public string map;
    }
}
