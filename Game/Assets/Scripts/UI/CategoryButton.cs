using UnityEngine;
using UnityEngine.UI;

namespace Raft
{
    // Một tab ở thanh xây dưới trái: icon vuông, tên bên dưới. Bấm để mở / đóng bảng công trình của tab.
    public class CategoryButton : MonoBehaviour
    {
        public Button button;
        public Image frame;
        public Image background;
        public Image icon;
        public Text label;
        public BuildCategory category;

        public void Setup(BuildCategory c, Hud hud)
        {
            category = c;
            icon.sprite = c.icon;
            label.text = c.displayName;
            button.onClick.AddListener(() => hud.ToggleCategory(category));
        }

        public void SetSelected(bool on)
        {
            frame.color = on ? new Color(1f, 0.82f, 0.3f) : new Color(0.05f, 0.06f, 0.09f, 0.9f);
            background.color = on ? new Color(0.3f, 0.36f, 0.48f) : new Color(0.16f, 0.19f, 0.26f);
            label.color = on ? new Color(1f, 0.9f, 0.6f) : new Color(0.88f, 0.9f, 0.92f);
        }
    }
}
