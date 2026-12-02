"""Bè + nước 32px nhìn chéo kiểu HordeLab (thấy mặt trên + dải mặt trước), đặt từng pixel, ít màu.

Chạy: python Tools/art_raft.py   -> Game/Assets/Art/Tiles/*.png + Art/preview/raft_scene.png
Bè: 4 khúc gỗ nằm NGANG mỗi ô (khúc cao 7px + khe 1px), 2 dây buộc dọc.
  raft_base  : mặt trên (lát liền theo cả 2 chiều)
  raft_capL / raft_capR : đầu khúc gỗ tròn có vòng tuổi ở mép trái / phải, LIỀN với thân khúc (đặt chồng lên ô bè)
  raft_front : mặt trước khúc cuối (thân gỗ cong xuống) + đường nước bọt — đặt chồng lên ô bè ở hàng dưới cùng của bè
Nước: nền phẳng + vài gạch sóng ngắn kiểu HordeLab, 3 biến thể ghép liền.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Game/Assets/Art"
T = 32


def rgb(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


K = rgb("1b1a24")
# gỗ: 0 khe tối, 1 tối, 2 giữa, 3 sáng, 4 rất sáng
WOOD = [rgb("3a2416"), rgb("6e4628"), rgb("8e5c32"), rgb("ad7642"), rgb("c99258")]
RING = [rgb("8e5c32"), rgb("c8a06a"), rgb("e2c48e"), rgb("b48650")]
ROPE = [rgb("7a603a"), rgb("b49a66"), rgb("dcc690")]
W = {"base": rgb("3a7cc0"), "dark": rgb("306cae"), "light": rgb("5c9ad4"), "foam": rgb("cfe8fa")}


def H(*a):
    h = 2166136261
    for v in a:
        h = ((h ^ (v & 0xFFFFFFFF)) * 16777619) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 1274126177) & 0xFFFFFFFF
    return h ^ (h >> 16)


class Cv:
    def __init__(self):
        self.img = Image.new("RGBA", (T, T), (0, 0, 0, 0))

    def set(self, x, y, c, a=255):
        if 0 <= x < T and 0 <= y < T:
            self.img.putpixel((x, y), c + (a,))


# khúc gỗ ngang: hàng y0..y0+6 là thân (sáng trên, tối dưới), y0+7 là khe
LOG_ROWS = [4, 3, 3, 2, 2, 2, 1]


WATER_FRAMES = 8


def water(v=0, f=0):
    """Ô nước kiểu v, khung hình f (0..WATER_FRAMES-1): vệt sóng đung đưa ±2px lệch nhịp nhau, bọt lấp lánh.
    Khung cuối nối liền khung đầu nên chạy lặp không khựng."""
    import math
    c = Cv()
    for y in range(T):
        for x in range(T):
            c.set(x, y, W["base"])
    ph = f / WATER_FRAMES
    for i in range(5):
        x0, y0 = H(i, 1, v) % T, H(i, 2, v) % T
        L = 3 + H(i, 3, v) % 2
        dx = round(2 * math.sin(2 * math.pi * (ph + (H(i, 6, v) % 100) / 100)))
        for k in range(L):
            c.set((x0 + dx + k) % T, y0, W["light"])
            c.set((x0 + dx + k) % T, (y0 + 1) % T, W["dark"])
    for i in range(3):
        on = (f + H(i, 7, v)) % WATER_FRAMES < 5            # mỗi chấm bọt tắt 3/8 thời gian, lệch nhịp
        if on:
            c.set(H(i, 4, v) % T, H(i, 5, v) % T, W["foam"])
    return c.img


def raft_base(v=0):
    c = Cv()
    for lg in range(4):
        y0 = lg * 8
        for r in range(7):
            for x in range(T):
                c.set(x, y0 + r, WOOD[LOG_ROWS[r]])
        for x in range(T):
            c.set(x, y0 + 7, WOOD[0])
        for s in range(3):                      # vệt vỏ ngang ngắn
            x = H(lg, s, v) % T
            r = 2 + H(lg, s, v, 1) % 4
            L = 2 + H(lg, s, v, 2) % 3
            for k in range(L):
                c.set((x + k) % T, y0 + r, WOOD[LOG_ROWS[r] - 1])
    for rx in (6, 24):                          # dây buộc dọc, chìm ở khe
        for y in range(T):
            if y % 8 == 7:
                c.set(rx, y, ROPE[0]); c.set(rx + 1, y, ROPE[0])
                continue
            c.set(rx, y, ROPE[2] if y % 2 == 0 else ROPE[1])
            c.set(rx + 1, y, ROPE[1] if y % 2 == 0 else ROPE[0])
    return c.img


def raft_cap(left):
    """Đầu khúc gỗ ở mép trái / phải: nhìn chéo nên chỉ thấy nghiêng thành dải hẹp 3px,
    nằm GỌN trong mép bè (không lòi ra), liền với thân khúc: mép ngoài là vỏ tối, trong là vòng tuổi sáng."""
    c = Cv()
    cols = (0, 1, 2) if left else (T - 1, T - 2, T - 3)   # ngoài -> trong
    for lg in range(4):
        y0 = lg * 8
        for r in range(7):
            edge = r in (0, 6)
            c.set(cols[0], y0 + r, WOOD[1] if not edge else WOOD[0])              # vỏ ngoài
            c.set(cols[1], y0 + r, RING[2] if r == 3 else RING[1] if not edge else RING[3])
            c.set(cols[2], y0 + r, RING[3] if not edge else WOOD[2])              # chỗ giao với thân
        c.set(cols[0], y0 + 7, WOOD[0]); c.set(cols[1], y0 + 7, WOOD[0]); c.set(cols[2], y0 + 7, WOOD[0])
    # khúc cuối cùng kéo xuống mặt trước
    return c.img


def raft_front():
    """Mặt trước bè: thân khúc gỗ cuối cong xuống (tối dần) + đường nước có bọt."""
    c = Cv()
    for x in range(T):
        c.set(x, T - 5, WOOD[2])
        c.set(x, T - 4, WOOD[1])
        c.set(x, T - 3, WOOD[1])
        c.set(x, T - 2, WOOD[0])
        c.set(x, T - 1, W["foam"] if H(x, 9) % 3 else W["light"])
    for rx in (6, 24):
        for y in range(T - 5, T - 1):
            c.set(rx, y, ROPE[1]); c.set(rx + 1, y, ROPE[0])
    return c.img


def main():
    (OUT / "Tiles").mkdir(parents=True, exist_ok=True)
    tiles = {f"water_{v}": water(v) for v in range(3)}
    for v in range(3):                                       # các khung hình cho AnimatedTile
        for f in range(WATER_FRAMES):
            tiles[f"water_{v}_{f}"] = water(v, f)
    tiles.update({f"raft_{v}": raft_base(v) for v in range(2)})
    tiles["raft_capL"] = raft_cap(True)
    tiles["raft_capR"] = raft_cap(False)
    tiles["raft_front"] = raft_front()
    for n, im in tiles.items():
        im.save(OUT / "Tiles" / f"{n}.png")

    WX, WY = 9, 6
    sc = Image.new("RGBA", (WX * T, WY * T))
    for x in range(WX):
        for y in range(WY):
            sc.alpha_composite(tiles[f"water_{H(x, y) % 3}"], (x * T, y * T))
    cells = {(x, y) for x in range(2, 6) for y in range(1, 4)}
    for (x, y) in sorted(cells, key=lambda c: c[1]):
        sc.alpha_composite(tiles[f"raft_{H(x, y, 7) % 2}"], (x * T, y * T))
        if (x, y + 1) not in cells:
            sc.alpha_composite(tiles["raft_front"], (x * T, y * T))
        if (x - 1, y) not in cells:
            sc.alpha_composite(tiles["raft_capL"], (x * T, y * T))
        if (x + 1, y) not in cells:
            sc.alpha_composite(tiles["raft_capR"], (x * T, y * T))
    units = ROOT / "Game/Assets/Art/Units"
    for n, f, p in (("crew_a", "idle", (3 * T + 4, 1 * T + 10)), ("crew_b", "walk1", (4 * T + 6, 2 * T + 2)), ("crew_c", "work", (2 * T + 14, 2 * T + 8))):
        path = units / f"{n}_{f}.png"
        if path.exists():
            sc.alpha_composite(Image.open(path).convert("RGBA"), p)
    (ROOT / "Art/preview").mkdir(parents=True, exist_ok=True)
    sc.resize((sc.width * 3, sc.height * 3), Image.NEAREST).save(ROOT / "Art/preview/raft_scene.png")
    print("  xong")


if __name__ == "__main__":
    main()
