using System.Collections.Generic;
using UnityEngine;

namespace Raft
{
    // Mọi con số của bản thử 1 (GDD 12). Chưa chốt trong GDD -> chỉnh thoải mái trong Inspector.
    [CreateAssetMenu(menuName = "Raft/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Ngày đêm (GDD 5)")]
        [Tooltip("Một ngày đêm dài bao nhiêu giây (tốc độ x1)")] public float dayLength = 240f;
        [Tooltip("Mốc trời chiều: bắt đầu báo rút về, khói bắt đầu dâng (0..1)")] [Range(0, 1)] public float eveningStart = 0.5f;
        [Tooltip("Mốc trời tối: khói phủ kín đảo, ai còn trên đảo sẽ chết")] [Range(0, 1)] public float nightStart = 0.6f;
        [Range(0, 1)] public float startTime = 0.05f;

        [Header("Ánh sáng (URP 2D): theo giờ trong ngày, 0 = 6 giờ sáng")]
        public Gradient lightColor = DefaultLightColor();
        public AnimationCurve lightIntensity = DefaultLightIntensity();
        [Tooltip("Trời mưa: độ sáng nhân với hệ số này, màu ngả về màu mưa")] [Range(0, 1)] public float rainLight = 0.75f;
        public Color rainTint = new Color(0.75f, 0.8f, 0.9f);

        static Gradient DefaultLightColor()
        {
            var g = new Gradient();
            g.SetKeys(new[]
            {
                new GradientColorKey(new Color(1f, 0.86f, 0.76f), 0f),     // rạng sáng ấm
                new GradientColorKey(new Color(1f, 1f, 0.97f), 0.15f),     // ngày
                new GradientColorKey(new Color(1f, 0.98f, 0.92f), 0.45f),
                new GradientColorKey(new Color(1f, 0.82f, 0.64f), 0.53f),  // hoàng hôn cam nhạt
                new GradientColorKey(new Color(0.7f, 0.62f, 0.9f), 0.6f),  // chạng vạng tím
                new GradientColorKey(new Color(0.62f, 0.72f, 1f), 0.66f),  // đêm: ánh trăng xanh nhạt
                new GradientColorKey(new Color(0.62f, 0.72f, 1f), 0.91f),
                new GradientColorKey(new Color(1f, 0.78f, 0.74f), 0.97f),  // rạng đông hồng
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        static AnimationCurve DefaultLightIntensity()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0.75f), new Keyframe(0.12f, 1f), new Keyframe(0.45f, 1f),
                new Keyframe(0.53f, 0.8f), new Keyframe(0.6f, 0.6f), new Keyframe(0.66f, 0.5f),
                new Keyframe(0.91f, 0.5f), new Keyframe(0.97f, 0.65f), new Keyframe(1f, 0.78f));
        }

        [Header("Nhu cầu (GDD 6.1) — mỗi giây")]
        public float hungerPerSec = 0.25f;
        public float thirstPerSec = 0.35f;
        public float restPerSec = 0.2f;
        public float restGainBed = 2.5f, restGainFloor = 1.2f;
        public float eatBelow = 40f, drinkBelow = 40f, sleepBelow = 20f;
        public float healthRegen = 0.3f, starveDamage = 0.8f;
        [Tooltip("Tinh thần thấp hơn mức này thì làm việc chậm")] public float lowMood = 25f;
        public float lowMoodWorkSpeed = 0.7f;
        public float deathMoodHit = 25f;

        [Header("Làm việc (GDD 6.2)")]
        public float moveSpeed = 2.5f;
        public int carryCap = 5;
        public float strengthSpeed = 1.5f, neutralSpeed = 1f, weaknessSpeed = 0.6f;

        [Header("Vớt đồ trôi, câu cá")]
        public float flotsamInterval = 4f;
        public float flotsamSpeed = 0.45f;
        [Tooltip("Vớt đồ: bơi xa tối đa bao nhiêu ô từ mép bè, tốc độ bơi, thời gian cầm đồ")] public float swimRange = 6f, swimSpeed = 1.3f, grabTime = 0.8f;
        public List<LootEntry> flotsamLoot = new List<LootEntry>();
        public float fishTime = 8f;
        [Tooltip("Tổng đồ ăn dưới mức này thì mới đi câu / nấu")] public int foodTarget = 12;
        public int maxFishers = 2;

        [Header("Chế biến, kho")]
        public float cookTime = 4f;
        public int storageCap = 40;

        [Header("Mưa, nước: chỗ hứng chỉ có nước khi mưa; dân chở nước về bể để hứng tiếp")]
        [Tooltip("Khoảng tạnh giữa 2 cơn mưa (giây, ngẫu nhiên trong khoảng)")] public Vector2 rainGap = new Vector2(50f, 120f);
        [Tooltip("Một cơn mưa dài bao lâu (giây)")] public Vector2 rainLength = new Vector2(25f, 45f);
        [Tooltip("Cơn mưa đầu tiên sau bao lâu")] public float firstRain = 30f;
        [Tooltip("Đang mưa: cứ bấy nhiêu giây mỗi chỗ hứng được 1 phần nước")] public float rainFillInterval = 2.5f;
        public int catcherCap = 12;
        public int tankCap = 40;
        [Tooltip("Chỗ hứng có từ bấy nhiêu phần nước thì dân mới đi chở về bể")] public int haulWaterMin = 3;

        [Header("Đảo")]
        public IslandDef island;
        public float chopTime = 5f, mineTime = 7f;
        public ItemAmount treeYield, rockYield;
        public float dockTime = 2.5f;

        [Header("Vật phẩm dùng trong luật")]
        public ItemDef rawFish;
        public ItemDef cookedFish;
        public Sprite waterIcon;
        [Tooltip("Hình nước khi dân bưng đi")] public ItemDef waterItem;

        [Header("Khởi đầu")]
        public Vector2Int startRaftSize = new Vector2Int(4, 4);
        public List<StartBuilding> startBuildings = new List<StartBuilding>();
        public List<ItemAmount> startItems = new List<ItemAmount>();
        public int startWater = 8;
        public int startTankWater = 12;
        public List<ColonistDef> colonists = new List<ColonistDef>();

        [Header("Thanh công cụ xây (thứ tự nút)")]
        [Tooltip("Các tab ở thanh xây, theo thứ tự trái sang phải")] public List<BuildCategory> buildCategories = new List<BuildCategory>();
    }
}
