using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Raft
{
    // Nút công cụ vuông nhỏ ở góc dưới phải (Chọn, Vớt / thu, Huỷ): icon + phím tắt, rê chuột hiện chú thích.
    public class ToolButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public static ToolButton hovered;

        public Tool tool;
        public Button button;
        [Tooltip("Viền: sáng khi đang dùng công cụ này")] public Image frame;
        public Image background;
        public Image icon;
        [Tooltip("Tên dưới nút")] public Text label;
        [TextArea] public string tooltip;

        static readonly Color FrameOn = new Color(1f, 0.82f, 0.3f);
        static readonly Color FrameOff = new Color(0.05f, 0.06f, 0.09f, 0.9f);
        static readonly Color BgOn = new Color(0.3f, 0.36f, 0.48f);
        static readonly Color BgOff = new Color(0.16f, 0.19f, 0.26f);
        static readonly Color BgHover = new Color(0.22f, 0.26f, 0.35f);

        void Start()
        {
            button.onClick.AddListener(() =>
            {
                if (tool == Tool.Select) { PlayerControls.I.tool = Tool.Select; PlayerControls.I.selected = null; }
                else PlayerControls.I.SetTool(tool);
            });
        }

        public void OnPointerEnter(PointerEventData e) { hovered = this; }
        public void OnPointerExit(PointerEventData e) { if (hovered == this) hovered = null; }
        void OnDisable() { if (hovered == this) hovered = null; }

        void Update()
        {
            var pc = PlayerControls.I;
            bool on = pc != null && pc.tool == tool && (tool != Tool.Select || pc.selected == null);
            frame.color = on ? FrameOn : FrameOff;
            background.color = on ? BgOn : hovered == this ? BgHover : BgOff;
            icon.color = on || hovered == this ? Color.white : new Color(0.82f, 0.84f, 0.88f);
            if (label != null) label.color = on ? new Color(1f, 0.9f, 0.6f) : new Color(0.88f, 0.9f, 0.92f);
        }
    }
}
