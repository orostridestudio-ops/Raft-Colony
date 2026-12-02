using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Raft
{
    // Công trình trên bè. Chưa xây xong = bản thiết kế mờ: thuyền viên mang vật liệu tới rồi xây (GDD 4, 7.2).
    public class Building : MonoBehaviour
    {
        public BuildDef def;
        public Vector2Int cell;
        public bool built;
        public float progress;
        public int water;                     // chỗ hứng nước / bể nước: số phần nước đang chứa
        public Colonist reservedBy;           // người đang xây / đang dùng bếp
        public Colonist owner;                // giường: ai đang ngủ
        public readonly Dictionary<ItemDef, int> delivered = new Dictionary<ItemDef, int>();
        public readonly Dictionary<ItemDef, int> items = new Dictionary<ItemDef, int>();   // rương: đồ đang chứa

        SpriteRenderer sr;
        float catcherTimer;
        Light2D lamp;
        float flickerSeed;

        public void Init(BuildDef d, Vector2Int c, bool isBuilt)
        {
            def = d; cell = c;
            sr = GetComponent<SpriteRenderer>();
            sr.sprite = d.sprite;
            built = isBuilt;
            sr.sortingOrder = Layers.Building(c.y);
            Refresh();
        }

        void Refresh()
        {
            if (built && def.lightRadius > 0f && lamp == null)
            {
                var g = new GameObject("Light");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(0f, 0.1f - World.GroundY, 0f);   // công trình neo ở đáy: đèn đặt quanh giữa ô
                lamp = g.AddComponent<Light2D>();
                lamp.lightType = Light2D.LightType.Point;
                lamp.color = def.lightColor;
                lamp.intensity = def.lightIntensity;
                lamp.pointLightOuterRadius = def.lightRadius;
                lamp.pointLightInnerRadius = 0.2f;
                lamp.falloffIntensity = 0.65f;
                flickerSeed = Random.value * 10f;
            }
            sr.color = built ? Color.white : new Color(0.75f, 0.9f, 1f, 0.45f);
            if (!built && def.kind == BuildKind.Floor) sr.sortingOrder = Layers.FloorBlueprint;
        }

        void Update()
        {
            if (lamp == null) return;
            // ban ngày đèn gần như không thấy, trời càng tối càng rõ
            var sun = GameManager.I != null ? GameManager.I.sun : null;
            float dark = sun != null ? Mathf.Clamp01(1.1f - sun.intensity) : 1f;
            float k = 1f;
            if (def.lightFlicker)
            {
                float t = Time.time * 7f + flickerSeed;
                k = 0.88f + 0.08f * Mathf.Sin(t) + 0.06f * Mathf.Sin(t * 2.7f + 1.3f);
                lamp.pointLightOuterRadius = def.lightRadius * (0.96f + 0.04f * Mathf.Sin(t * 1.3f));
            }
            lamp.intensity = def.lightIntensity * k * dark;
        }

        public void SetBuilt()
        {
            built = true;
            reservedBy = null;
            Refresh();
        }

        public int Needed(ItemDef item)
        {
            int need = 0;
            foreach (var c in def.cost) if (c.item == item) need += c.amount;
            int have;
            delivered.TryGetValue(item, out have);
            return Mathf.Max(0, need - have);
        }

        // Vật liệu tiếp theo còn thiếu (null = đủ rồi).
        public ItemDef NextMissing()
        {
            foreach (var c in def.cost) if (Needed(c.item) > 0) return c.item;
            return null;
        }

        public bool MaterialsAvailable()
        {
            foreach (var c in def.cost)
            {
                int need = Needed(c.item);
                if (need > 0 && GameManager.I.Count(c.item) <= 0) return false;
            }
            return true;
        }

        public void Deliver(ItemDef item, int n)
        {
            int have;
            delivered.TryGetValue(item, out have);
            delivered[item] = have + n;
        }

        public void RefundDelivered()
        {
            foreach (var kv in delivered)
                if (kv.Value > 0) GameManager.I.DropPile(kv.Key, kv.Value, NearestRaftCell());
        }

        Vector2Int NearestRaftCell()
        {
            if (World.I.IsRaft(cell)) return cell;
            var best = cell;
            int bd = int.MaxValue;
            foreach (var c in World.I.raftCells)
            {
                int d = World.Manhattan(c, cell);
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        // ---------------------------------------------------------------- rương

        public int Has(ItemDef item) { int n; return item != null && items.TryGetValue(item, out n) ? n : 0; }

        public int ItemTotal() { int t = 0; foreach (var kv in items) t += kv.Value; return t; }

        public int FreeSpace() { return Mathf.Max(0, GameManager.I.config.storageCap - ItemTotal()); }

        // Cất vào rương, trả về số đã cất được.
        public int Put(ItemDef item, int n)
        {
            int k = Mathf.Min(n, FreeSpace());
            if (k > 0) items[item] = Has(item) + k;
            return k;
        }

        // Lấy khỏi rương, trả về số đã lấy được.
        public int Take(ItemDef item, int n)
        {
            int k = Mathf.Min(n, Has(item));
            if (k > 0) items[item] = Has(item) - k;
            return k;
        }

        // Chỉ gọi khi đang mưa.
        public void TickCatcher(float dt)
        {
            if (water >= GameManager.I.config.catcherCap) return;
            catcherTimer += dt;
            if (catcherTimer >= GameManager.I.config.rainFillInterval)
            {
                catcherTimer = 0f;
                water++;
            }
        }
    }

    // Thứ tự vẽ: hàng thấp (y nhỏ) vẽ đè lên hàng cao.
    public static class Layers
    {
        // Tilemap: nước -100, đảo -70, sàn bè -60; khói 2900; lớp tối ban đêm 3000.
        public const int FloorBlueprint = -50;
        public const int Flotsam = -80;   // dưới bè (-60) và đảo (-70): trôi qua thì khuất dưới bè
        public static int Building(int y) { return 1000 - y * 10; }
        public static int Unit(float y) { return 1004 - Mathf.RoundToInt(y * 10f); }
        public const int Smoke = 2900;
        public const int Night = 3000;
        public const int Mark = 3100;
    }
}
