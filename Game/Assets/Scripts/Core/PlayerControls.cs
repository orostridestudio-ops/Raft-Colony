using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Raft
{
    public enum Tool { Select, Mark, Cancel }

    // Điều khiển gián tiếp (GDD 3).
    // Công cụ Chọn: bấm vào người / công trình để xem thông tin. Công cụ Vớt-thu / Huỷ: kéo khung để đánh dấu / bỏ.
    // Đang cầm công trình: chuột trái đặt (sàn bè giữ kéo đặt nhiều ô), chuột phải / Esc thả ra.
    public class PlayerControls : MonoBehaviour
    {
        public static PlayerControls I;
        public BuildDef selected;
        public Tool tool;
        public Colonist selColonist;
        public Building selBuilding;

        [Header("Hình trong thế giới")]
        public SpriteRenderer cursor;
        [Tooltip("Khung kéo chọn (sprite 1px, phóng theo kích thước)")] public SpriteRenderer box;
        [Tooltip("Dấu ngoặc quanh thứ đang chọn")] public SpriteRenderer marker;
        [Tooltip("Dấu cho người (16px) và cho công trình (32px), cùng nét, hiện 1:1 không phóng to")]
        public Sprite markerSmall, markerBig;
        public Color markColor = new Color(1f, 0.85f, 0.25f, 0.25f);
        public Color cancelColor = new Color(1f, 0.35f, 0.3f, 0.25f);

        Camera cam;
        bool dragging;
        Vector3 dragStart;

        void Awake() { I = this; }
        void Start() { cam = Camera.main; }

        public void Select(BuildDef def)
        {
            selected = selected == def ? null : def;
            if (selected != null) tool = Tool.Select;
        }

        public void SetTool(Tool t)
        {
            tool = tool == t ? Tool.Select : t;
            selected = null;
            dragging = false;
        }

        public void SelectColonist(Colonist c) { selColonist = c; selBuilding = null; }
        public void ClearSelection() { selColonist = null; selBuilding = null; }

        void Update()
        {
            var G = GameManager.I;
            if (G == null || G.gameOver) { cursor.enabled = false; box.enabled = false; return; }
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            var wp = cam.ScreenToWorldPoint(Input.mousePosition);
            wp.z = 0;
            var cell = World.Cell(wp);

            if (Input.GetKeyDown(KeyCode.V)) SetTool(Tool.Mark);
            if (Input.GetKeyDown(KeyCode.C)) SetTool(Tool.Cancel);
            if (Input.GetKeyDown(KeyCode.Escape)) Back();

            UpdateCursor(cell, overUi);
            UpdateMarker();

            if (selected != null)
            {
                if (overUi) return;
                if (Input.GetMouseButtonDown(1)) { selected = null; return; }
                bool drag = selected.kind == BuildKind.Floor ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
                if (drag) G.PlaceBlueprint(selected, cell);
                return;
            }

            if (tool != Tool.Select)
            {
                if (Input.GetMouseButtonDown(1)) { tool = Tool.Select; dragging = false; box.enabled = false; return; }
                if (Input.GetMouseButtonDown(0) && !overUi) { dragging = true; dragStart = wp; }
                if (dragging)
                {
                    ShowBox(dragStart, wp);
                    if (Input.GetMouseButtonUp(0)) { dragging = false; box.enabled = false; ApplyBox(dragStart, wp); }
                }
                return;
            }

            if (overUi) return;
            if (Input.GetMouseButtonDown(1)) { G.CancelBlueprint(cell); ClearSelection(); }
            if (Input.GetMouseButtonDown(0)) Click(wp, cell);
        }

        void Back()
        {
            if (selected != null) selected = null;
            else if (tool != Tool.Select) tool = Tool.Select;
            else ClearSelection();
            dragging = false;
            box.enabled = false;
        }

        // ---------------------------------------------------------------- chọn bằng chuột

        // Những thứ nằm dưới chuột: người (vùng bấm vừa thân hình) rồi tới công trình của ô.
        // Bấm lại cùng chỗ thì chuyển sang thứ tiếp theo (người đang đứng ở bể nước -> bể nước).
        public void Click(Vector3 wp, Vector2Int cell)
        {
            var G = GameManager.I;
            var under = new List<Object>();
            foreach (var c in G.colonists)
            {
                if (c == null || !c.alive || !c.body.enabled) continue;
                var d = wp - c.transform.position;
                if (Mathf.Abs(d.x) < 0.17f && d.y > -0.06f && d.y < 0.4f) under.Add(c);   // người neo ở chân: thân từ chân lên đầu
            }
            var b = World.I.BuildingAt(cell);
            if (b == null) World.I.floorBlueprints.TryGetValue(cell, out b);
            if (b != null) under.Add(b);

            if (under.Count > 0)
            {
                Object cur = selColonist != null ? (Object)selColonist : selBuilding;
                int i = cur != null ? under.IndexOf(cur) : -1;
                var pick = under[(i + 1) % under.Count];
                if (pick is Colonist) SelectColonist((Colonist)pick);
                else { selColonist = null; selBuilding = (Building)pick; }
                return;
            }

            // bấm thẳng vào đồ trôi / cây / đá vẫn bật tắt đánh dấu được
            if (ToggleNear(wp)) return;
            ClearSelection();
        }

        bool ToggleNear(Vector3 wp)
        {
            var G = GameManager.I;
            Flotsam bestF = null;
            float bd = 0.6f;
            foreach (var f in G.flotsam)
            {
                float d = Vector2.Distance(f.transform.position, wp);
                if (d < bd) { bd = d; bestF = f; }
            }
            if (bestF != null) { bestF.SetMarked(!bestF.marked); return true; }
            if (!G.docked) return false;
            ResourceNode bestN = null;
            bd = 0.6f;
            foreach (var n in G.nodes)
            {
                if (n == null) continue;
                float d = Vector2.Distance(n.transform.position, wp);
                if (d < bd) { bd = d; bestN = n; }
            }
            if (bestN != null) { bestN.SetMarked(!bestN.marked); return true; }
            return false;
        }

        // ---------------------------------------------------------------- kéo khung

        static Rect RectOf(Vector3 a, Vector3 b)
        {
            var min = Vector2.Min(a, b);
            var max = Vector2.Max(a, b);
            var r = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            if (r.width < 0.3f && r.height < 0.3f) r = new Rect(a.x - 0.4f, a.y - 0.4f, 0.8f, 0.8f);  // bấm một cái = ô nhỏ quanh chuột
            return r;
        }

        void ShowBox(Vector3 a, Vector3 b)
        {
            var r = RectOf(a, b);
            box.enabled = true;
            box.color = tool == Tool.Mark ? markColor : cancelColor;
            box.transform.position = new Vector3(r.center.x, r.center.y, 0);
            float unitsPerScale = box.sprite != null ? box.sprite.rect.width / box.sprite.pixelsPerUnit : 1f / 32f;
            box.transform.localScale = new Vector3(r.width / unitsPerScale, r.height / unitsPerScale, 1);
        }

        void ApplyBox(Vector3 a, Vector3 b)
        {
            var G = GameManager.I;
            var r = RectOf(a, b);
            bool mark = tool == Tool.Mark;
            foreach (var f in G.flotsam)
                if (f != null && r.Contains(f.transform.position)) f.SetMarked(mark);
            if (G.docked)
                foreach (var node in G.nodes)
                    if (node != null && r.Contains(node.transform.position)) node.SetMarked(mark);
            if (!mark)
            {
                var cells = new List<Vector2Int>();
                foreach (var bp in G.blueprints)
                    if (bp != null && r.Overlaps(new Rect(bp.cell.x - 0.5f, bp.cell.y - 0.5f, 1f, 1f))) cells.Add(bp.cell);
                foreach (var c in cells) G.CancelBlueprint(c);
            }
        }

        // ---------------------------------------------------------------- con trỏ, dấu chọn

        void UpdateMarker()
        {
            if (selColonist != null && !selColonist.alive) selColonist = null;
            if (selColonist != null)
            {
                marker.enabled = true;
                marker.transform.position = selColonist.transform.position + new Vector3(0f, 0.19f, 0f);   // giữa thân
                if (markerSmall != null) marker.sprite = markerSmall;
            }
            else if (selBuilding != null)
            {
                marker.enabled = true;
                marker.transform.position = World.Pos(selBuilding.cell);
                if (markerBig != null) marker.sprite = markerBig;
            }
            else marker.enabled = false;
        }

        void UpdateCursor(Vector2Int cell, bool overUi)
        {
            if (selected == null || overUi) { cursor.enabled = false; return; }
            cursor.enabled = true;
            cursor.sprite = selected.sprite;
            cursor.transform.position = selected.kind == BuildKind.Floor ? World.Pos(cell) : World.Ground(cell);
            bool ok = selected.kind == BuildKind.Floor ? World.I.CanPlaceFloor(cell) : World.I.CanPlaceBuilding(cell);
            cursor.color = ok ? new Color(0.6f, 1f, 0.6f, 0.7f) : new Color(1f, 0.4f, 0.4f, 0.6f);
        }
    }
}
