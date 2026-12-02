using UnityEngine;
using UnityEngine.UI;

namespace Raft
{
    // Một dòng trong bảng Việc: ảnh + tên (bấm để chọn), nút đội lên bờ, 6 ô ưu tiên (bấm đổi 3 → 2 → 1 → tắt).
    public class ColonistRow : MonoBehaviour
    {
        public Image portrait;
        public Button nameButton;
        public Text nameText;
        public Button landingButton;
        public Text landingText;
        [Tooltip("Theo thứ tự WorkType: Xây, Khuân, Vớt, Câu, Nấu, Đảo")] public Button[] priorityButtons = new Button[6];
        public Text[] priorityTexts = new Text[6];

        Colonist c;

        public void Bind(Colonist col)
        {
            c = col;
            portrait.sprite = col.def.idle;
            nameText.text = col.def.displayName;
            nameButton.onClick.AddListener(() => { if (c.alive) PlayerControls.I.SelectColonist(c); });
            landingButton.onClick.AddListener(() => c.landingParty = !c.landingParty);
            for (int i = 0; i < priorityButtons.Length; i++)
            {
                int w = i;
                priorityButtons[i].onClick.AddListener(() => c.priority[w] = (c.priority[w] + 3) % 4);
            }
        }

        void Update()
        {
            if (c == null) return;
            landingText.text = c.landingParty ? "YES" : "—";
            landingButton.image.color = c.landingParty ? new Color(0.3f, 0.55f, 0.4f) : new Color(0.22f, 0.24f, 0.3f);
            for (int i = 0; i < priorityTexts.Length; i++)
            {
                int p = c.priority[i];
                bool good = c.def.strengths.Contains((WorkType)i), bad = c.def.weaknesses.Contains((WorkType)i);
                priorityTexts[i].text = (p == 0 ? "—" : p.ToString()) + (good ? " +" : bad ? " −" : "");
                priorityButtons[i].image.color = p == 0 ? new Color(0.2f, 0.2f, 0.23f) : p == 3 ? new Color(0.35f, 0.6f, 0.35f) : p == 2 ? new Color(0.3f, 0.42f, 0.55f) : new Color(0.33f, 0.33f, 0.4f);
            }
            var cg = GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = c.alive ? 1f : 0.45f;
        }
    }
}
