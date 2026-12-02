using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Raft
{
    // Ô công trình trong bảng của một tab: icon + tên. Rê chuột / chọn thì thẻ thông tin hiện tác dụng và giá.
    public class BuildButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public static BuildButton hovered;

        public Image icon;
        public Text label;
        public Button button;
        public Image frame;
        public Image background;
        public BuildDef def;

        public void Setup(BuildDef d)
        {
            def = d;
            icon.sprite = d.UiIcon;
            label.text = d.displayName;
            button.onClick.AddListener(() => PlayerControls.I.Select(def));
        }

        public void OnPointerEnter(PointerEventData e) { hovered = this; }
        public void OnPointerExit(PointerEventData e) { if (hovered == this) hovered = null; }
        void OnDisable() { if (hovered == this) hovered = null; }

        public void SetSelected(bool on)
        {
            frame.color = on ? new Color(1f, 0.82f, 0.3f) : new Color(0.05f, 0.06f, 0.09f, 0.9f);
            if (background != null)
                background.color = on ? new Color(0.3f, 0.36f, 0.48f) : hovered == this ? new Color(0.22f, 0.26f, 0.35f) : new Color(0.16f, 0.19f, 0.26f);
        }
    }
}
