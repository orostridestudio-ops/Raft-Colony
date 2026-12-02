"""Hình đồ trôi chìm một phần: từ mỗi đồ vật 16x16 (Game/Assets/Art/Items/<tên>.png), các hàng từ mép nước
trở xuống được nhuộm màu nước như đang ngập, còn phần trên mặt nước giữ nguyên.

Chạy sau render_sprites.py:  python Tools/art_float.py  -> Game/Assets/Art/Items/float_<tên>.png
Vòng gợn sóng (Art/src/Fx/ripple.txt) vẽ đúng ở mép nước này.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ITEMS = ROOT / "Game/Assets/Art/Items"
WATERLINE = 9                      # hàng mép nước trong hình 16x16
WATER = (58, 124, 192)             # màu nước nền (art_raft.py W["base"])
DEPTH_TINT = 0.6                   # phần ngập: pha 60% màu nước
UNDER_ALPHA = 0.8                  # và hơi trong


def float_version(img):
    out = img.copy()
    px = out.load()
    for y in range(WATERLINE, img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            t = DEPTH_TINT + (0.15 if y > WATERLINE + 1 else 0)   # càng sâu càng xanh
            px[x, y] = (round(r + (WATER[0] - r) * t), round(g + (WATER[1] - g) * t),
                        round(b + (WATER[2] - b) * t), round(a * UNDER_ALPHA))
    return out


def main():
    n = 0
    for f in sorted(ITEMS.glob("*.png")):
        if f.stem.startswith(("carry_", "float_")):
            continue
        float_version(Image.open(f).convert("RGBA")).save(ITEMS / f"float_{f.stem}.png")
        n += 1
    print(f"  {n} float sprites")


if __name__ == "__main__":
    main()
