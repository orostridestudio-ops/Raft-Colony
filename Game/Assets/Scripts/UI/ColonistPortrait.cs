using UnityEngine;
using UnityEngine.UI;

namespace Raft
{
    // Ảnh thuyền viên ở hàng trên cùng: bấm để chọn, bấm lần nữa để camera chạy tới người đó.
    public class ColonistPortrait : MonoBehaviour
    {
        public Button button;
        public Image frame;
        public Image portrait;
        public Text nameText;
        [Tooltip("Chấm báo khi có nhu cầu dưới 25")] public Image alert;

        Colonist c;

        public void Bind(Colonist col)
        {
            c = col;
            portrait.sprite = col.def.idle;
            nameText.text = col.def.displayName;
            button.onClick.AddListener(() =>
            {
                var pc = PlayerControls.I;
                if (pc.selColonist == c && c.alive)
                {
                    var cc = Camera.main.GetComponent<CameraController>();
                    if (cc != null) cc.FocusOn(c.transform.position);
                }
                else if (c.alive) pc.SelectColonist(c);
            });
        }

        void Update()
        {
            if (c == null) return;
            bool sel = PlayerControls.I != null && PlayerControls.I.selColonist == c;
            frame.color = sel ? new Color(1f, 0.85f, 0.3f) : new Color(0.12f, 0.13f, 0.18f, 0.92f);
            portrait.color = c.alive ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.8f);
            bool low = c.alive && (c.hunger < 25 || c.thirst < 25 || c.rest < 25 || c.mood < 25 || c.health < 50);
            alert.enabled = low;
        }
    }
}
