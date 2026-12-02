"""Công trình trên bè, 32x32 nhìn chéo kiểu ô nhà HordeLab: khối liền, viền tối quanh khối, ít màu.

Chạy: python Tools/art_build.py  -> Game/Assets/Art/Buildings/*.png (32x48: ô 32 + 16 nhô lên) + Art/preview/build_scene.png
  tent    : lều vải chữ A (2 mái + mặt trước tam giác có cửa tối, cọc chằng)
  chest   : rương gỗ (nắp, mặt trước, đai sắt, khoá)
  firepit : bếp lửa trên vòng đá, củi, lửa, que xiên cá
  catcher : bạt vuông căng 4 cọc, võng giữa đọng nước mưa, thùng gỗ dưới tâm bạt
  tank    : bể gỗ to, miệng mở thấy mặt nước, 3 đai sắt, gáo múc treo bên hông
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Game/Assets/Art/Buildings"
ICON_OUT = ROOT / "Game/Assets/Art/Icons/Buildings"
ICON = 40
T = 32
# Khung hình công trình 32 rộng x 48 cao: 32 hàng dưới là ô, 16 hàng trên (y âm) cho phần nhô quá ô (mái lều, cọc...)
# để đồ cao trông có chiều cao. Importer đặt điểm neo ở giữa phần vuông dưới cùng nên vị trí trên ô không đổi.
OFF = 16
H = T + OFF


def rgb(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


K = rgb("1b1a24")
C = {  # bảng màu chung
    "can0": rgb("a08758"), "can1": rgb("c8b07c"), "can2": rgb("e4d2a2"), "seam": rgb("8a7248"), "door": rgb("3a2a2c"),
    "w0": rgb("5a3820"), "w1": rgb("7e5030"), "w2": rgb("a0683c"), "w3": rgb("c08850"),
    "st0": rgb("5e5c68"), "st1": rgb("8a8896"), "st2": rgb("b4b2c0"),
    "fe0": rgb("6a7084"), "fe1": rgb("9aa2b6"), "gold": rgb("e8c050"),
    "ash": rgb("3c3434"), "f0": rgb("d84a30"), "f1": rgb("f09030"), "f2": rgb("ffd860"),
    "wat0": rgb("2f6aae"), "wat1": rgb("5a9ad4"), "fish": rgb("8ab4d0"),
}


class Cv:
    """Toạ độ theo ô: y 0..31 là ô, y âm tới -16 là phần nhô lên trên ô."""
    def __init__(self):
        self.px = [[None] * T for _ in range(H)]

    def set(self, x, y, col):
        if 0 <= x < T and -OFF <= y < T:
            self.px[y + OFF][x] = col

    def get(self, x, y):
        return self.px[y + OFF][x] if 0 <= x < T and -OFF <= y < T else None

    def rect(self, x0, y0, x1, y1, col):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, col)

    def image(self):
        img = Image.new("RGBA", (T, H), (0, 0, 0, 0))
        for y in range(-OFF, T):
            for x in range(T):
                c = self.get(x, y)
                if c is not None:
                    img.putpixel((x, y + OFF), c + (255,))
                elif any(self.get(x + dx, y + dy) not in (None, K) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    img.putpixel((x, y + OFF), K + (255,))
        return img


def tent():
    """Lều to: gần kín bề ngang ô, chân ở đường sàn GROUND, sống lều + đầu cọc nhô lên quá ô (y âm)."""
    c = Cv()
    cx, base, half_w, front_h, depth = 15.5, 24, 14, 20, 10
    top = base - front_h                                       # đỉnh mặt trước

    def edge_y(x):          # mép trước của 2 mái (đường chéo từ đỉnh xuống 2 góc)
        return base - (half_w - abs(x + 0.5 - cx)) * front_h / half_w

    for x in range(T):
        if abs(x + 0.5 - cx) > half_w + 0.01:
            continue
        ey = edge_y(x)
        for y in range(-OFF, T):
            if ey - depth <= y < ey:                           # mái (kéo về phía sau)
                left = x + 0.5 < cx
                col = C["can2"] if left else C["can1"]
                if abs((ey - y) - depth / 2) < 0.5:
                    col = C["seam"] if not left else C["can1"]  # đường may giữa mái
                if abs((ey - y) - 1) < 0.5:
                    col = C["can1"] if left else C["can0"]      # viền mép mái
                c.set(x, y, col)
            elif ey <= y <= base:                              # mặt trước tam giác
                c.set(x, y, C["can0"])
    for y in range(top - depth, top + 1):                      # sống lều
        c.set(15, y, C["seam"]); c.set(16, y, C["seam"])
    door_top = top + 7
    for y in range(door_top, base + 1):                        # cửa lều tối + 2 vạt cửa vén ra
        half = (y - door_top) * 0.36
        for x in range(T):
            d = abs(x + 0.5 - cx)
            if d <= half:
                c.set(x, y, C["door"])
            elif d <= half + 1.5 and y > door_top + 2:
                c.set(x, y, C["can1"])
    for y in (top - depth - 2, top - depth - 1):               # đầu cọc nhô trên sống lều
        c.set(15, y, C["w1"]); c.set(16, y, C["w1"])
    for (px, py) in ((1, base - 1), (30, base - 1)):            # cọc chằng 2 góc
        c.set(px, py, C["w2"]); c.set(px, py + 1, C["w0"])
    return c.image()


def chest():
    c = Cv()
    c.rect(7, 11, 24, 15, C["w3"])          # nắp (mặt trên)
    c.rect(7, 11, 24, 11, C["w2"])
    c.rect(7, 16, 24, 24, C["w2"])          # mặt trước
    c.rect(7, 16, 24, 16, C["w0"])          # khe nắp
    c.rect(7, 24, 24, 24, C["w1"])
    for x in (8, 15, 22):                   # ván dọc
        if x != 15:
            c.rect(x, 17, x, 23, C["w1"])
    for bx in (10, 21):                     # đai sắt
        c.rect(bx, 11, bx + 1, 24, C["fe1"])
        c.rect(bx + 1, 11, bx + 1, 24, C["fe0"])
    c.rect(15, 17, 16, 19, C["gold"])       # khoá
    c.set(16, 19, C["w0"])
    return c.image()


def firepit():
    c = Cv()
    cx, cy = 15.5, 20
    for y in range(T):
        for x in range(T):
            dx, dy = (x + 0.5 - cx) / 10, (y + 0.5 - cy) / 6
            d = dx * dx + dy * dy
            if d <= 1:
                if d > 0.45:                                   # vòng đá: từng viên, khe tối
                    import math
                    a = math.atan2(dy, dx)
                    stone = int((a + 3.2) / 0.62)
                    edge = ((a + 3.2) % 0.62) < 0.1
                    col = C["st0"] if edge else (C["st2"] if dy < -0.2 and stone % 2 == 0 else C["st1"])
                    c.set(x, y, col)
                else:
                    c.set(x, y, C["ash"])
    for (x0, y0, x1, y1) in ((10, 22, 21, 18), (11, 18, 21, 22)):  # 2 khúc củi chéo
        n = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(n + 1):
            x = round(x0 + (x1 - x0) * i / n); y = round(y0 + (y1 - y0) * i / n)
            c.set(x, y, C["w1"]); c.set(x, y + 1, C["w0"])
    flame = ["....2.....", "...212....", "..21112...", "..10001...", ".1000001..", ".10000001.", "..100001.."]
    for r, row in enumerate(flame):
        for k, ch in enumerate(row):
            if ch != ".":
                c.set(11 + k, 11 + r, C["f2"] if ch == "0" else C["f1"] if ch == "1" else C["f0"])
    for (px, top) in ((5, 9), (26, 9)):                           # 2 cọc chữ Y + que xiên
        c.rect(px, top, px, 20, C["w1"])
        c.set(px - 1, top, C["w2"]); c.set(px + 1, top, C["w2"])
    c.rect(5, 9, 26, 9, C["w2"])
    c.rect(13, 10, 18, 11, C["fish"]); c.set(19, 10, C["fish"]); c.set(19, 11, C["fish"]); c.set(14, 10, K)
    return c.image()


def catcher():
    c = Cv()
    # thùng gỗ dưới tâm bạt: chân thùng nằm giữa chân cọc sau (~y15) và chân cọc trước (y25) -> đáy ở y21
    c.rect(11, 15, 20, 21, C["w2"])
    for x in (13, 16, 19):
        c.rect(x, 15, x, 21, C["w1"])
    c.rect(11, 19, 20, 19, C["fe1"])
    c.rect(20, 15, 20, 21, C["w0"])
    c.rect(11, 21, 20, 21, C["w1"])
    # 2 cọc sau: ló lên trên mép sau của bạt
    for px in (4, 27):
        c.rect(px, 1, px, 5, C["w1"])
    # bạt: mặt trên nhìn chéo, võng vào giữa (càng vào trong càng sẫm), vũng nước ở giữa
    x0, x1, y0, y1 = 4, 27, 4, 14
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            dx, dy = (x - cx) / ((x1 - x0) / 2), (y - cy) / ((y1 - y0) / 2)
            d = max(abs(dx), abs(dy))
            col = C["can2"] if d > 0.75 else C["can1"] if d > 0.45 else C["can0"]
            # đường may chéo từ góc vào giữa (nếp bạt võng)
            if abs(abs(dx) - abs(dy)) < 0.09 and d > 0.3:
                col = C["seam"]
            c.set(x, y, col)
    # vũng nước giữa bạt
    for y in range(int(cy) - 2, int(cy) + 3):
        for x in range(int(cx) - 5, int(cx) + 6):
            ex, ey = (x + 0.5 - cx) / 5.2, (y + 0.5 - cy) / 2.4
            if ex * ex + ey * ey <= 1:
                c.set(x, y, C["wat1"] if ey < 0 else C["wat0"])
    c.set(int(cx) - 2, int(cy) - 1, C["can2"]); c.set(int(cx) - 1, int(cy) - 1, C["can2"])   # lấp lánh
    # mép trước bạt rủ xuống một chút giữa các cọc
    for x in range(x0 + 1, x1):
        c.set(x, y1 + 1, C["can0"])
    # 2 cọc trước: từ mép trước bạt xuống sàn
    for px in (4, 27):
        c.rect(px, 12, px, 25, C["w1"])
        c.set(px, 25, C["w0"])
    # nút buộc 4 góc
    for (x, y) in ((4, 4), (27, 4), (4, 14), (27, 14)):
        c.set(x, y, C["w3"])
    return c.image()


def tank():
    c = Cv()
    # miệng bể (mặt trên): vành gỗ quanh mặt nước
    c.rect(5, 10, 26, 10, C["w3"])
    c.rect(5, 11, 5, 15, C["w3"]); c.rect(26, 11, 26, 15, C["w2"])
    c.rect(6, 11, 25, 15, C["wat1"])
    c.rect(6, 11, 25, 11, C["wat0"])                  # bóng vành trên mặt nước
    for (x, y) in ((9, 13), (10, 13), (18, 14), (19, 14), (20, 14)):
        c.set(x, y, C["can2"])                        # lấp lánh
    c.rect(5, 16, 26, 16, C["w3"])
    # thân bể (mặt trước): ván dọc + 3 đai sắt
    c.rect(5, 17, 26, 28, C["w2"])
    for x in (8, 12, 16, 20, 24):
        c.rect(x, 17, x, 28, C["w1"])
    for y in (18, 22, 26):
        c.rect(5, y, 26, y, C["fe1"])
        c.rect(5, y + 1, 26, y + 1, C["fe0"]) if y == 26 else None
    c.rect(26, 17, 26, 28, C["w0"])
    c.rect(5, 28, 26, 28, C["w1"])
    # gáo múc treo bên phải
    c.rect(27, 12, 27, 19, C["w1"])
    c.rect(26, 19, 28, 21, C["w3"]); c.set(27, 20, C["wat1"])
    return c.image()


# Đường sàn chung: mọi công trình chạm sàn ở hàng pixel 24 của ô (viền tối ở hàng 25) — thân đồ nằm quanh giữa ô,
# để các món đặt cùng một hàng ô trông ngang nhau. SHIFT dời hình đã vẽ cho đúng đường sàn.
GROUND = 24
SHIFT = {"tent": 0, "chest": 0, "firepit": -1, "catcher": -1, "tank": -4}


def on_ground(name, img):
    dy = SHIFT.get(name, 0)
    if dy == 0:
        return img
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.alpha_composite(img, (0, dy)) if dy > 0 else out.alpha_composite(img.crop((0, -dy, T, H)), (0, 0))
    return out


def ground_row(img):
    """Hàng thấp nhất của thân công trình (bỏ viền tối và cọc chằng lều)."""
    px = img.load()
    for y in range(H - 1, -1, -1):
        row = [px[x, y] for x in range(T)]
        body = [p for p in row if p[3] > 0 and p[:3] != K]
        if len(body) >= 2:
            return y - OFF          # đổi về toạ độ ô
    return -1


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    items = {"tent": tent(), "chest": chest(), "firepit": firepit(), "catcher": catcher(), "tank": tank()}
    items = {n: on_ground(n, im) for n, im in items.items()}
    for n, im in items.items():
        g = ground_row(im)
        assert g == GROUND, f"{n} chạm sàn ở hàng {g}, cần {GROUND}"
    for n, im in items.items():
        im.save(OUT / f"{n}.png")
    # icon cho thanh xây / bảng thông tin: khung vuông 40x40, đồ căn giữa, cùng cỡ pixel với ngoài thế giới
    ICON_OUT.mkdir(parents=True, exist_ok=True)
    for n, im in items.items():
        box = im.getbbox()
        part = im.crop(box)
        icon = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
        icon.alpha_composite(part, ((ICON - part.width) // 2, (ICON - part.height) // 2))
        icon.save(ICON_OUT / f"{n}.png")
    # ô sàn bè (vẽ ở art_raft.py) cũng có icon cùng cỡ
    raft = Image.open(ROOT / "Game/Assets/Art/Tiles/raft_0.png")
    icon = Image.new("RGBA", (ICON, ICON), (0, 0, 0, 0))
    icon.alpha_composite(raft, ((ICON - T) // 2, (ICON - T) // 2))
    icon.save(ICON_OUT / "floor.png")
    # cảnh: dùng ô bè + nước đã vẽ ở art_raft.py
    tiles = ROOT / "Game/Assets/Art/Tiles"
    W_, H_ = 8, 5
    sc = Image.new("RGBA", (W_ * T, H_ * T))
    for x in range(W_):
        for y in range(H_):
            sc.alpha_composite(Image.open(tiles / f"water_{(x * 7 + y * 3) % 3}.png"), (x * T, y * T))
    cells = {(x, y) for x in range(1, 7) for y in range(1, 4)}
    for (x, y) in sorted(cells, key=lambda q: q[1]):
        sc.alpha_composite(Image.open(tiles / f"raft_{(x + y) % 2}.png"), (x * T, y * T))
        if (x, y + 1) not in cells:
            sc.alpha_composite(Image.open(tiles / "raft_front.png"), (x * T, y * T))
        if (x - 1, y) not in cells:
            sc.alpha_composite(Image.open(tiles / "raft_capL.png"), (x * T, y * T))
        if (x + 1, y) not in cells:
            sc.alpha_composite(Image.open(tiles / "raft_capR.png"), (x * T, y * T))
    for n, (x, y) in (("tent", (1, 1)), ("catcher", (2, 1)), ("tank", (3, 1)), ("chest", (5, 1)), ("firepit", (4, 2))):
        sc.alpha_composite(items[n], (x * T, y * T - OFF))
    units = ROOT / "Game/Assets/Art/Units"
    for n, f, p in (("crew_a", "idle", (3 * T + 8, 2 * T + 4)), ("crew_b", "work", (4 * T + 26, 2 * T + 10)), ("crew_c", "walk1", (2 * T + 10, 3 * T + 2))):
        sc.alpha_composite(Image.open(units / f"{n}_{f}.png"), p)
    sc.resize((sc.width * 3, sc.height * 3), Image.NEAREST).save(ROOT / "Art/preview/build_scene.png")
    sheet = Image.new("RGBA", (len(items) * 36 * 6, (H + 4) * 6), (90, 60, 36, 255))
    for i, im in enumerate(items.values()):
        sheet.alpha_composite(im.resize((T * 6, H * 6), Image.NEAREST), (i * 36 * 6 + 12, 12))
    sheet.save(ROOT / "Art/preview/build_items.png")
    print("  xong")


if __name__ == "__main__":
    main()
