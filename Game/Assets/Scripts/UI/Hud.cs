using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Raft
{
    // Giao diện bản thử 1, bố cục kiểu game quản lý thuộc địa:
    // trên trái đồng hồ + ảnh thuyền viên, trái bảng thông tin thứ đang chọn, trên phải nút đảo / bảng Việc + kho,
    // dưới trái thanh xây, dưới phải công cụ. Mọi phần tử nằm sẵn trong prefab HUD; script chỉ đổ dữ liệu vào.
    public class Hud : MonoBehaviour
    {
        [Header("Trên trái")]
        public Text clockText;
        public Button pauseButton, speed1Button, speed2Button, speed3Button;
        public Text speedText;
        public Transform portraitContainer;
        public ColonistPortrait portraitPrefab;

        [Header("Trên phải")]
        public Button dockButton;
        public Text dockText;
        public Button workButton;
        public Transform stockContainer;
        public StockEntry stockEntryPrefab;

        [Header("Bảng Việc (ưu tiên)")]
        public GameObject workPanel;
        public Button workCloseButton;
        public Transform workRowContainer;
        public ColonistRow workRowPrefab;

        [Header("Thanh xây dưới trái: tab danh mục, bấm tab bật bảng công trình phía trên")]
        public Transform categoryContainer;
        public CategoryButton categoryButtonPrefab;
        public RectTransform buildPanel;
        public Text buildPanelTitle;
        public Transform buildContainer;
        public BuildButton buildButtonPrefab;
        [Tooltip("Bề rộng 1 nút công trình + khoảng cách, lề hai bên bảng")] public float buildButtonStep = 86f, buildPanelPad = 16f;

        [Header("Thẻ thông tin công trình (rê chuột / đang chọn)")]
        public RectTransform buildInfo;
        public Text buildInfoTitle;
        public Text buildInfoBody;

        [Header("Dưới phải")]
        [Tooltip("Ô gợi ý nhỏ trên thanh công cụ, co theo chữ")] public GameObject hintBox;
        public Text hintText;

        [Header("Khác")]
        public Text messageText;
        public GameObject gameOverPanel;
        public Button restartButton;

        readonly List<StockEntry> stockEntries = new List<StockEntry>();
        readonly List<ItemDef> stockItems = new List<ItemDef>();
        readonly List<BuildButton> buildButtons = new List<BuildButton>();
        readonly List<CategoryButton> categoryButtons = new List<CategoryButton>();
        BuildCategory openCategory;
        StockEntry waterEntry, spaceEntry;
        bool built;

        void Start()
        {
            pauseButton.onClick.AddListener(() => GameManager.I.SetSpeed(0));
            speed1Button.onClick.AddListener(() => GameManager.I.SetSpeed(1));
            speed2Button.onClick.AddListener(() => GameManager.I.SetSpeed(2));
            speed3Button.onClick.AddListener(() => GameManager.I.SetSpeed(3));
            dockButton.onClick.AddListener(() => GameManager.I.ToggleDock());
            workButton.onClick.AddListener(() => workPanel.SetActive(!workPanel.activeSelf));
            workCloseButton.onClick.AddListener(() => workPanel.SetActive(false));
            restartButton.onClick.AddListener(() => GameManager.I.Restart());
            gameOverPanel.SetActive(false);
            workPanel.SetActive(false);
            buildPanel.gameObject.SetActive(false);
            buildInfo.gameObject.SetActive(false);
        }

        // Thẻ bên phải bảng công trình: tên, tác dụng, giá, thời gian xây.
        void UpdateBuildInfo(PlayerControls pc)
        {
            BuildDef d = BuildButton.hovered != null ? BuildButton.hovered.def : pc != null ? pc.selected : null;
            bool show = d != null && openCategory != null;
            buildInfo.gameObject.SetActive(show);
            if (!show) return;
            buildInfoTitle.text = d.displayName;
            var sb = new System.Text.StringBuilder();
            if (!string.IsNullOrEmpty(d.description)) sb.Append(d.description).Append("\n\n");
            sb.Append("<color=#c8d0a0>Cost:</color> ");
            bool first = true;
            foreach (var c in d.cost)
            {
                if (c.item == null) continue;
                if (!first) sb.Append(", ");
                first = false;
                int have = GameManager.I.Count(c.item);
                string col = have >= c.amount ? "#e8e8e0" : "#f08070";
                sb.Append("<color=").Append(col).Append('>').Append(c.amount).Append(' ').Append(c.item.displayName.ToLower()).Append("</color>");
            }
            sb.Append("\n<color=#c8d0a0>Build time:</color> ").Append(d.work.ToString("0")).Append(" s");
            buildInfoBody.text = sb.ToString();
            buildInfo.anchoredPosition = new Vector2(buildPanel.anchoredPosition.x + buildPanel.sizeDelta.x + 6f, buildPanel.anchoredPosition.y);
            buildInfo.sizeDelta = new Vector2(buildInfo.sizeDelta.x, 40f + buildInfoBody.preferredHeight);
        }

        // Bấm tab: mở bảng công trình của tab đó; bấm lại tab đang mở thì đóng.
        public void ToggleCategory(BuildCategory c)
        {
            if (openCategory == c) { CloseCategory(); return; }
            openCategory = c;
            foreach (var b in buildButtons) Destroy(b.gameObject);
            buildButtons.Clear();
            foreach (var d in c.builds)
            {
                if (d == null) continue;
                var bb = Instantiate(buildButtonPrefab, buildContainer);
                bb.Setup(d);
                buildButtons.Add(bb);
            }
            buildPanelTitle.text = c.displayName;
            buildPanel.sizeDelta = new Vector2(Mathf.Max(160f, buildButtons.Count * buildButtonStep + buildPanelPad), buildPanel.sizeDelta.y);
            buildPanel.gameObject.SetActive(true);
        }

        public void CloseCategory()
        {
            openCategory = null;
            buildPanel.gameObject.SetActive(false);
            if (PlayerControls.I != null) PlayerControls.I.selected = null;
        }

        StockEntry AddStock(Sprite icon, string label)
        {
            var e = Instantiate(stockEntryPrefab, stockContainer);
            e.icon.sprite = icon;
            e.label.text = label;
            stockEntries.Add(e);
            return e;
        }

        void BuildLists()
        {
            var G = GameManager.I;
            var C = G.config;
            // kho: mọi vật phẩm xuất hiện trong cấu hình (đồ trôi, đảo, đồ ăn, khởi đầu)
            void AddItem(ItemDef it) { if (it != null && !stockItems.Contains(it)) stockItems.Add(it); }
            foreach (var s in C.startItems) AddItem(s.item);
            foreach (var l in C.flotsamLoot) AddItem(l.item);
            AddItem(C.treeYield.item); AddItem(C.rockYield.item);
            AddItem(C.rawFish); AddItem(C.cookedFish);
            foreach (var it in stockItems) AddStock(it.icon, it.displayName);
            waterEntry = AddStock(C.waterIcon, "Water");
            spaceEntry = AddStock(null, "Chest space");
            spaceEntry.icon.enabled = false;

            foreach (var c in C.buildCategories)
            {
                if (c == null) continue;
                var cb = Instantiate(categoryButtonPrefab, categoryContainer);
                cb.Setup(c, this);
                categoryButtons.Add(cb);
            }
            foreach (var c in G.colonists)
            {
                Instantiate(portraitPrefab, portraitContainer).Bind(c);
                Instantiate(workRowPrefab, workRowContainer).Bind(c);
            }
            built = true;
        }

        void Update()
        {
            var G = GameManager.I;
            if (G == null) return;
            if (!built && G.colonists.Count > 0) BuildLists();

            clockText.text = G.ClockText();
            speedText.text = G.speed <= 0 ? "Paused" : "x" + G.speed;
            for (int i = 0; i < stockItems.Count; i++)
                stockEntries[i].count.text = G.Count(stockItems[i]).ToString();
            if (waterEntry != null) waterEntry.count.text = G.WaterTotal().ToString();
            if (spaceEntry != null) spaceEntry.count.text = G.StockTotal() + "/" + G.Capacity();

            var pc = PlayerControls.I;
            foreach (var b in buildButtons) b.SetSelected(pc != null && pc.selected == b.def);
            foreach (var cb in categoryButtons) cb.SetSelected(cb.category == openCategory);
            UpdateBuildInfo(pc);
            // dùng công cụ khác / bấm Esc khi không cầm gì thì đóng bảng công trình
            if (openCategory != null && pc != null && (pc.tool != Tool.Select || (Input.GetKeyDown(KeyCode.Escape) && pc.selected == null))) CloseCategory();
            if (Input.GetKeyDown(KeyCode.L)) workPanel.SetActive(!workPanel.activeSelf);

            if (pc != null)
            {
                // gợi ý chỉ hiện khi rê chuột lên nút công cụ, hoặc đang dùng công cụ / cầm công trình
                string hint = ToolButton.hovered != null ? ToolButton.hovered.tooltip
                    : pc.selected != null ? "Place " + pc.selected.displayName.ToLower() + "  ·  right-click: cancel"
                    : pc.tool == Tool.Mark ? "Drag a box to mark  ·  right-click: cancel"
                    : pc.tool == Tool.Cancel ? "Drag a box to cancel  ·  right-click: cancel"
                    : null;
                hintBox.SetActive(hint != null);
                if (hint != null)
                {
                    hintText.text = hint;
                    var r = (RectTransform)hintBox.transform;
                    r.sizeDelta = new Vector2(hintText.preferredWidth + 20f, hintText.preferredHeight + 12f);
                }
            }

            string why;
            dockButton.interactable = G.CanToggleDock(out why);
            dockText.text = G.docking ? "..." : G.leaving ? "Leaving..." : G.docked ? "Leave" : "Dock";

            messageText.text = G.messageTime > 0 ? G.message : "";
            messageText.enabled = G.messageTime > 0;
            gameOverPanel.SetActive(G.gameOver);
        }
    }
}
