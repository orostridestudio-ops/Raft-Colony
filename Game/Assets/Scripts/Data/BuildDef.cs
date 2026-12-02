using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Công trình đặt trên bè (GDD 4, 7.2).
    [CreateAssetMenu(menuName = "Raft/Building", fileName = "Building")]
    public class BuildDef : ScriptableObject
    {
        public string displayName = "Building";
        [Tooltip("Tác dụng, hiện trên thẻ thông tin khi rê chuột / chọn ở thanh xây")]
        [TextArea(2, 5)] public string description;
        public BuildKind kind;
        public Sprite sprite;
        [Tooltip("Hình trên thanh xây / bảng thông tin (vuông, căn giữa). Trống thì dùng sprite")] public Sprite icon;
        public Sprite UiIcon { get { return icon != null ? icon : sprite; } }
        public List<ItemAmount> cost = new List<ItemAmount>();
        [Tooltip("Thời gian xây (giây, người bình thường)")] public float work = 4f;

        [Header("Đèn (0 = không có)")]
        public float lightRadius;
        public Color lightColor = new Color(1f, 0.6f, 0.3f);
        public float lightIntensity = 1.2f;
        [Tooltip("Lửa: ánh sáng chập chờn")] public bool lightFlicker;
    }
}
