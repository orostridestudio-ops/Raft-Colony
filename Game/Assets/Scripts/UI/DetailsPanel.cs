using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Raft
{
    // Bảng thông tin thứ đang chọn (người hoặc công trình). Không chọn gì thì ẩn.
    public class DetailsPanel : MonoBehaviour
    {
        public GameObject panel;
        public Image portrait;
        public Text title;
        public Text subtitle;
        public Text body;
        [Tooltip("Nhóm thanh nhu cầu, chỉ hiện khi chọn người")] public GameObject needsGroup;
        [Tooltip("Đói, Khát, Ngủ, Tinh thần, Sức khoẻ")] public Image[] bars = new Image[5];
        public Text[] barValues = new Text[5];
        public Button landingButton;
        public Text landingText;
        public Button closeButton;
        [Tooltip("Chữ bắt đầu từ độ cao này (px từ đỉnh bảng): khi chọn người / công trình")]
        public float bodyTopColonist = 232, bodyTopBuilding = 76;

        readonly StringBuilder sb = new StringBuilder();

        void Start()
        {
            closeButton.onClick.AddListener(() => PlayerControls.I.ClearSelection());
            landingButton.onClick.AddListener(() =>
            {
                var c = PlayerControls.I.selColonist;
                if (c != null) c.landingParty = !c.landingParty;
            });
        }

        void Update()
        {
            var pc = PlayerControls.I;
            if (pc == null) return;
            if (pc.selColonist != null) { panel.SetActive(true); ShowColonist(pc.selColonist); }
            else if (pc.selBuilding != null) { panel.SetActive(true); ShowBuilding(pc.selBuilding); }
            else { panel.SetActive(false); return; }
            Fit(pc.selColonist != null ? bodyTopColonist : bodyTopBuilding);
        }

        // Đặt chữ dưới phần trên của bảng, bảng co theo độ dài chữ.
        void Fit(float top)
        {
            var br = body.rectTransform;
            br.anchoredPosition = new Vector2(br.anchoredPosition.x, -top);
            float h = top + body.preferredHeight + 14f;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
            br.sizeDelta = new Vector2(br.sizeDelta.x, body.preferredHeight + 4f);
        }

        void ShowColonist(Colonist c)
        {
            needsGroup.SetActive(true);
            landingButton.gameObject.SetActive(true);
            portrait.sprite = c.def.idle;
            title.text = c.def.displayName;
            subtitle.text = c.activity;
            float[] v = { c.hunger, c.thirst, c.rest, c.mood, c.health };
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i].fillAmount = v[i] / 100f;
                bars[i].color = v[i] < 25 ? new Color(0.9f, 0.3f, 0.25f) : v[i] < 50 ? new Color(0.95f, 0.75f, 0.25f) : new Color(0.4f, 0.8f, 0.4f);
                barValues[i].text = Mathf.RoundToInt(v[i]).ToString();
            }
            landingText.text = c.landingParty ? "Landing party: YES" : "Landing party: no";

            sb.Length = 0;
            if (c.carryCount > 0) sb.Append("Carrying: ").Append(c.carryCount).Append(' ').Append(c.carryItem.displayName.ToLower()).Append('\n');
            sb.Append("Good at: ").Append(Works(c.def.strengths)).Append('\n');
            sb.Append("Bad at: ").Append(Works(c.def.weaknesses)).Append('\n');
            foreach (var t in c.def.traits)
                if (t != null) sb.Append("\n<b>").Append(t.displayName).Append("</b>: ").Append(t.description);
            body.text = sb.ToString();
        }

        static string Works(System.Collections.Generic.List<WorkType> list)
        {
            if (list.Count == 0) return "—";
            var s = new StringBuilder();
            foreach (var w in list) { if (s.Length > 0) s.Append(", "); s.Append(WorkNames.Short(w)); }
            return s.ToString();
        }

        void ShowBuilding(Building b)
        {
            needsGroup.SetActive(false);
            landingButton.gameObject.SetActive(false);
            portrait.sprite = b.def.sprite;
            title.text = b.def.displayName;
            sb.Length = 0;
            if (!b.built)
            {
                subtitle.text = "Blueprint";
                sb.Append("Materials:\n");
                foreach (var c in b.def.cost)
                {
                    if (c.item == null) continue;
                    int have = c.amount - b.Needed(c.item);
                    sb.Append("  ").Append(c.item.displayName).Append(": ").Append(have).Append('/').Append(c.amount).Append('\n');
                }
                sb.Append("Built: ").Append(Mathf.RoundToInt(100f * b.progress / Mathf.Max(0.01f, b.def.work))).Append('%');
                if (b.reservedBy != null) sb.Append("\nWorker: ").Append(b.reservedBy.def.displayName);
                sb.Append("\n\nRight-click or use the Cancel tool to remove.");
            }
            else switch (b.def.kind)
            {
                case BuildKind.Storage:
                    subtitle.text = "Holds " + b.ItemTotal() + "/" + GameManager.I.config.storageCap;
                    foreach (var kv in b.items)
                        if (kv.Value > 0) sb.Append(kv.Key.displayName).Append(": ").Append(kv.Value).Append('\n');
                    if (b.ItemTotal() == 0) sb.Append("Empty");
                    break;
                case BuildKind.Catcher:
                    subtitle.text = "Water: " + b.water + "/" + GameManager.I.config.catcherCap + (GameManager.I.raining ? "  (raining)" : "");
                    sb.Append(b.def.description);
                    break;
                case BuildKind.WaterTank:
                    subtitle.text = "Water: " + b.water + "/" + GameManager.I.config.tankCap;
                    sb.Append(b.def.description);
                    break;
                case BuildKind.Bed:
                    subtitle.text = b.owner != null ? b.owner.def.displayName + " is sleeping" : "Empty";
                    sb.Append(b.def.description);
                    break;
                case BuildKind.Stove:
                    subtitle.text = b.reservedBy != null ? b.reservedBy.def.displayName + " is cooking" : "Not in use";
                    sb.Append(b.def.description);
                    break;
                default:
                    subtitle.text = "";
                    break;
            }
            body.text = sb.ToString();
        }
    }
}
