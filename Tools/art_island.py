"""Đảo 32px nhìn chéo kiểu HordeLab: nền cỏ / cát, mép đảo, cây dừa, tảng đá, khói độc.

Chạy: python Tools/art_island.py -> Game/Assets/Art/Tiles|Buildings/*.png + Art/preview/island_scene.png
  grass_0/1, sand_0/1 : nền (lát liền)
  shore_front         : bờ cát dốc xuống nước + bọt (đặt chồng lên ô đảo ở hàng dưới cùng của đảo)
  shore_L / shore_R   : dải bọt sát mép trái / phải
  palm                : cây dừa (chặt lấy gỗ) — 32x48, gốc ở đường sàn hàng 24, tán vươn lên quá ô
  rock                : tảng đá góc cạnh (đập lấy đá) — 32x32, chạm sàn ở hàng 24
  smoke               : khói độc ban đêm phủ đảo (bán trong suốt, lát liền)
"""
import math
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Game/Assets/Art"
T = 32


def rgb(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


K = rgb("1b1a24")
G = [rgb("3e7a34"), rgb("4e8e3c"), rgb("5fa246"), rgb("78b858")]          # cỏ: tối .. sáng
S = [rgb("c8ae74"), rgb("dcc48a"), rgb("ead6a0"), rgb("f4e6bc")]          # cát
WAT = {"base": rgb("3a7cc0"), "light": rgb("5c9ad4"), "foam": rgb("cfe8fa")}
TR = [rgb("5a3c24"), rgb("7e5634"), rgb("a07448")]                        # thân dừa
LF = [rgb("2e6a30"), rgb("3e8a3a"), rgb("5aac4a"), rgb("80c862")]         # lá dừa
ST = [rgb("4e4c58"), rgb("74727e"), rgb("9a98a4"), rgb("c2c0ca")]         # đá
COCO = rgb("6a4a2a")


def H(*a):
    h = 2166136261
    for v in a:
        h = ((h ^ (v & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 1274126177) & 0xFFFFFFFF
    return h ^ (h >> 16)


class Cv:
    """Toạ độ theo ô (y 0..31); off > 0 thì có thêm phần nhô lên trên ô (y âm tới -off), ảnh cao T + off."""
    def __init__(self, off=0):
        self.off = off
        self.h = T + off
        self.px = [[None] * T for _ in range(self.h)]

    def set(self, x, y, col, a=255):
        if 0 <= x < T and -self.off <= y < T:
            self.px[y + self.off][x] = (col, a)

    def get(self, x, y):
        return self.px[y + self.off][x] if 0 <= x < T and -self.off <= y < T else None

    def image(self, outline=False):
        img = Image.new("RGBA", (T, self.h), (0, 0, 0, 0))
        for y in range(-self.off, T):
            for x in range(T):
                p = self.get(x, y)
                if p is not None:
                    img.putpixel((x, y + self.off), p[0] + (p[1],))
                elif outline and any((q := self.get(x + dx, y + dy)) is not None and q[0] != K
                                     for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    img.putpixel((x, y + self.off), K + (255,))
        return img


def ground(pal, v, tufts):
    c = Cv()
    for y in range(T):
        for x in range(T):
            c.set(x, y, pal[1])
    for i in range(26):                                        # đốm tối / sáng
        x, y = H(i, 1, v, tufts) % T, H(i, 2, v, tufts) % T
        c.set(x, y, pal[0] if i % 2 else pal[2])
    for i in range(5 if tufts else 3):                         # khóm: chữ V nhỏ
        x, y = H(i, 3, v, tufts) % T, H(i, 4, v, tufts) % T
        if tufts:
            c.set(x, y, pal[3]); c.set((x - 1) % T, (y + 1) % T, pal[2]); c.set((x + 1) % T, (y + 1) % T, pal[2])
            c.set(x, (y + 1) % T, pal[0])
        else:
            c.set(x, y, pal[3]); c.set((x + 1) % T, y, pal[2])
    return c.image()


def shore_front():
    c = Cv()
    for x in range(T):
        c.set(x, T - 6, S[2])
        c.set(x, T - 5, S[1])
        c.set(x, T - 4, S[0])
        c.set(x, T - 3, S[0] if H(x, 3) % 3 else S[1])
        c.set(x, T - 2, WAT["foam"] if H(x, 5) % 4 else WAT["light"])
        c.set(x, T - 1, WAT["light"] if H(x, 6) % 3 == 0 else WAT["base"], 0 if H(x, 6) % 3 else 255)
    return c.image()


def shore_side(left):
    c = Cv()
    xs = (0, 1) if left else (T - 1, T - 2)
    for y in range(T):
        c.set(xs[0], y, WAT["foam"] if H(y, 7, left) % 3 else WAT["light"])
        c.set(xs[1], y, S[2])
    return c.image()


def shore_top():
    """Bọt mỏng ở mép sau của đảo (giáp nước phía trên)."""
    c = Cv()
    for x in range(T):
        c.set(x, 0, WAT["foam"] if H(x, 8) % 3 else WAT["light"])
        c.set(x, 1, S[3])
    return c.image()


def grass_edge(d):
    """Mép cỏ lởm chởm khi ô bên cạnh là cát: d = 'L','R','U','D' (phía có cát). Đặt chồng lên ô cỏ."""
    c = Cv()
    for i in range(T):
        depth = 1 + H(i, 9, ord(d)) % 3                       # cát ăn vào 1..3px
        for k in range(depth):
            x, y = {"L": (k, i), "R": (T - 1 - k, i), "U": (i, k), "D": (i, T - 1 - k)}[d]
            c.set(x, y, S[1] if k < depth - 1 else S[2])
        x, y = {"L": (depth, i), "R": (T - 1 - depth, i), "U": (i, depth), "D": (i, T - 1 - depth)}[d]
        c.set(x, y, G[0])                                      # viền cỏ tối
    return c.image()


def corner(which):
    """Bo góc đảo: tô màu nước lên góc ô đảo khi 2 cạnh kề là nước. which = 'TL','TR','BL','BR'."""
    c = Cv()
    pts = [(0, 0), (1, 0), (2, 0), (0, 1), (0, 2), (1, 1)]
    edge = [(3, 0), (2, 1), (1, 2), (0, 3)]
    for (x, y) in pts + edge:
        xx = x if which[1] == "L" else T - 1 - x
        yy = y if which[0] == "T" else T - 1 - y
        c.set(xx, yy, WAT["base"] if (x, y) in pts else WAT["foam"])
    return c.image()


GROUND = 24   # đường sàn chung với công trình (art_build.py)


def palm():
    c = Cv(off=16)
    # bóng mờ dưới gốc
    for x in range(9, 23):
        for y in (GROUND, GROUND + 1):
            if abs(x - 15.5) < (6.5 if y == GROUND else 4.5):
                c.set(x, y, rgb("2c4a28"), 110)
    # thân: từ gốc (hàng 24) cong nhẹ sang phải lên ngọn (hàng -6), rộng 3px ở gốc, 2px lên trên, đốt mỗi 3px
    top = -3                                       # ngọn: thấp đủ để tàu lá cao nhất vẫn nằm trong khung 48
    for y in range(GROUND, top - 1, -1):
        t = (GROUND - y) / (GROUND - top)
        x = round(13.5 + 4 * t * t)
        w = 3 if y > GROUND - 4 else 2
        ring = (GROUND - y) % 3 == 0
        for k in range(w):
            col = TR[0] if ring else (TR[2] if k == 0 else TR[1])
            c.set(x + k, y, col)
    cx, cy = 18, top - 1                               # ngọn
    # tán lá: 6 tàu lá toả ra, rủ xuống ở đầu
    fronds = [((cx, cy), (6, cy - 5), (1, cy + 4)), ((cx, cy), (9, cy - 9), (4, cy - 6)),
              ((cx, cy), (16, cy - 10), (12, cy - 9)), ((cx + 1, cy), (25, cy - 9), (29, cy - 5)),
              ((cx + 1, cy), (28, cy - 4), (31, cy + 4)), ((cx, cy), (21, cy - 6), (24, cy + 6))]
    for (s0, mid, end) in fronds:
        pts = []
        for i in range(15):
            t = i / 14
            x = (1 - t) ** 2 * s0[0] + 2 * (1 - t) * t * mid[0] + t * t * end[0]
            y = (1 - t) ** 2 * s0[1] + 2 * (1 - t) * t * mid[1] + t * t * end[1]
            pts.append((round(x), round(y)))
        for i, (x, y) in enumerate(pts):
            w = 2 if 2 < i < 12 else 1
            for k in range(w):
                c.set(x, y + k, LF[3] if k == 0 and i < 9 else LF[2])
            c.set(x, y + w, LF[0])
            if 4 < i < 11:
                c.set(x, y + w + 1, LF[1])                 # mép lá dày, có khối
    for (x, y) in ((cx - 1, cy + 1), (cx + 1, cy + 1), (cx, cy + 2), (cx + 2, cy + 2)):   # chùm dừa
        c.set(x, y, COCO)
    return c.image(outline=True)


# Tảng đá góc cạnh: đỉnh bằng, 3 mặt (trên sáng, trái vừa, phải tối), vết nứt, hòn nhỏ cạnh chân, rêu; chạm sàn hàng GROUND.
MOSS = [rgb("3e7a34"), rgb("5fa246")]


def inside(poly, x, y):
    """Điểm (tâm pixel) nằm trong đa giác."""
    px, py = x + 0.5, y + 0.5
    c = False
    j = len(poly) - 1
    for i in range(len(poly)):
        xi, yi = poly[i]; xj, yj = poly[j]
        if (yi > py) != (yj > py) and px < (xj - xi) * (py - yi) / (yj - yi) + xi:
            c = not c
        j = i
    return c


def fill(c, poly, col):
    for y in range(T):
        for x in range(T):
            if inside(poly, x, y):
                c.set(x, y, col)


def line(c, pts, col):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1):
            c.set(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), col)


def rock():
    c = Cv()
    g = GROUND + 1                                   # mép dưới hàng 24
    # bóng mờ dưới chân
    for x in range(5, 29):
        if 5 <= x <= 28:
            c.set(x, GROUND + 1, rgb("2c4a28"), 110)
    # tảng lớn: 3 mặt (trên sáng, trái vừa, phải tối)
    body = [(5, g), (4, 17), (7, 12), (11, 10), (18, 10), (21, 11), (24, 15), (24, 21), (22, g)]
    top = [(7, 12), (11, 10), (18, 10), (21, 11), (22, 13), (15, 16), (6, 14)]
    right = [(15, 16), (22, 13), (24, 15), (24, 21), (22, g), (14, g)]
    fill(c, body, ST[2])
    fill(c, right, ST[0])
    fill(c, top, ST[3])
    line(c, [(6, 14), (15, 16)], ST[1])              # mép gãy giữa mặt trên và mặt trái
    line(c, [(15, 16), (22, 13)], ST[1])             # mép gãy mặt trên / mặt phải
    line(c, [(15, 16), (14, 24)], ST[1])             # mép gãy mặt trái / mặt phải
    for x in range(11, 18):                          # viền sáng mép trên phẳng
        c.set(x, 10, rgb("dedce4"))
    line(c, [(19, 17), (20, 20), (19, 22)], ST[1])   # vết nứt mặt phải
    line(c, [(8, 18), (10, 20)], ST[1])              # vết nứt mặt trái
    # hòn nhỏ bên phải chân
    small = [(21, g), (22, 21), (25, 19), (28, 20.5), (28, g)]
    stop = [(22, 21), (25, 19), (28, 20.5), (25, 22)]
    fill(c, small, ST[1])
    fill(c, stop, ST[2])
    line(c, [(25, 22), (25, 24)], ST[0])
    # rêu ở chân
    for (x, y, k) in ((5, 23, 0), (6, 23, 1), (6, 24, 0), (11, 24, 0), (12, 24, 1), (21, 24, 1)):
        c.set(x, y, MOSS[k])
    return c.image(outline=True)


def smoke():
    c = Cv()
    for y in range(T):
        for x in range(T):
            v = math.sin(2 * math.pi * (x + 2 * y) / 32) + math.sin(2 * math.pi * (2 * x - y) / 32)
            col = rgb("6e5a8e") if v > 0.8 else rgb("5a4a78") if v > -0.8 else rgb("4a3e66")
            c.set(x, y, col, 170)
    return c.image()


def main():
    (OUT / "Tiles").mkdir(parents=True, exist_ok=True)
    (OUT / "Buildings").mkdir(parents=True, exist_ok=True)
    tiles = {"grass_0": ground(G, 0, True), "grass_1": ground(G, 1, True), "sand_0": ground(S, 0, False), "sand_1": ground(S, 1, False),
             "shore_front": shore_front(), "shore_L": shore_side(True), "shore_R": shore_side(False), "shore_top": shore_top(), "smoke": smoke()}
    for d in "LRUD":
        tiles["grass_edge_" + d] = grass_edge(d)
    for w in ("TL", "TR", "BL", "BR"):
        tiles["corner_" + w] = corner(w)
    for n, im in tiles.items():
        im.save(OUT / "Tiles" / f"{n}.png")
    objs = {"palm": palm(), "rock": rock()}
    for n, im in objs.items():                       # tán lá / đỉnh không được chạm mép trên khung (bị cắt)
        assert im.getbbox()[1] > 0, f"{n} chạm mép trên khung, sẽ bị cắt đỉnh"
    for n, im in objs.items():
        im.save(OUT / "Buildings" / f"{n}.png")

    # cảnh: bè bên trái, đảo bên phải
    island = ["..ssss..",
              ".ssggss.",
              "ssgggss.",
              "sggggggs",
              "ssgggss.",
              ".ssssss."]
    WX, WY = 13, 8
    tp = OUT / "Tiles"
    sc = Image.new("RGBA", (WX * T, WY * T))
    for x in range(WX):
        for y in range(WY):
            sc.alpha_composite(Image.open(tp / f"water_{(x * 7 + y * 3) % 3}.png"), (x * T, y * T))
    raft = {(x, y) for x in range(1, 4) for y in range(2, 5)}
    for (x, y) in sorted(raft, key=lambda q: q[1]):
        sc.alpha_composite(Image.open(tp / f"raft_{(x + y) % 2}.png"), (x * T, y * T))
        if (x, y + 1) not in raft:
            sc.alpha_composite(Image.open(tp / "raft_front.png"), (x * T, y * T))
        if (x - 1, y) not in raft:
            sc.alpha_composite(Image.open(tp / "raft_capL.png"), (x * T, y * T))
        if (x + 1, y) not in raft:
            sc.alpha_composite(Image.open(tp / "raft_capR.png"), (x * T, y * T))
    cells = {}
    for r, row in enumerate(island):
        for k, ch in enumerate(row):
            if ch != ".":
                cells[(4 + k, 1 + r)] = ch
    for (x, y), ch in sorted(cells.items(), key=lambda q: q[0][1]):
        sc.alpha_composite(tiles[("grass_" if ch == "g" else "sand_") + str((x + y) % 2)], (x * T, y * T))
        if (x, y + 1) not in cells:
            sc.alpha_composite(tiles["shore_front"], (x * T, y * T))
        if (x - 1, y) not in cells:
            sc.alpha_composite(tiles["shore_L"], (x * T, y * T))
        if (x + 1, y) not in cells:
            sc.alpha_composite(tiles["shore_R"], (x * T, y * T))
        if (x, y - 1) not in cells:
            sc.alpha_composite(tiles["shore_top"], (x * T, y * T))
        if ch == "g":
            for d, (dx, dy) in (("L", (-1, 0)), ("R", (1, 0)), ("U", (0, -1)), ("D", (0, 1))):
                if cells.get((x + dx, y + dy)) == "s":
                    sc.alpha_composite(tiles["grass_edge_" + d], (x * T, y * T))
        for w, (dx, dy) in (("TL", (-1, -1)), ("TR", (1, -1)), ("BL", (-1, 1)), ("BR", (1, 1))):
            if (x + dx, y) not in cells and (x, y + dy) not in cells:
                sc.alpha_composite(tiles["corner_" + w], (x * T, y * T))
    for n, (x, y) in (("palm", (6, 2)), ("palm", (8, 3)), ("rock", (7, 4)), ("palm", (9, 4))):
        sc.alpha_composite(objs[n], (x * T, y * T - (objs[n].height - T)))   # hình cao: phần thừa nhô lên trên ô
    units = OUT / "Units"
    for n, f, p in (("crew_b", "work", (7 * T - 6, 3 * T + 12)), ("crew_c", "walk1", (5 * T + 10, 4 * T + 6)), ("crew_a", "idle", (2 * T + 8, 3 * T + 4))):
        sc.alpha_composite(Image.open(units / f"{n}_{f}.png"), p)
    sc.resize((sc.width * 2, sc.height * 2), Image.NEAREST).save(ROOT / "Art/preview/island_scene.png")
    # cảnh đêm: phủ khói lên đảo
    night = sc.copy()
    sm = tiles["smoke"]
    for (x, y) in cells:
        night.alpha_composite(sm, (x * T, y * T))
    dark = Image.new("RGBA", night.size, (13, 15, 51, 120))
    night.alpha_composite(dark)
    night.resize((night.width * 2, night.height * 2), Image.NEAREST).save(ROOT / "Art/preview/island_night.png")
    print("  xong")


if __name__ == "__main__":
    main()
