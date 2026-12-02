"""Thuyền viên nhỏ kiểu HordeLab: khung 16x16, thân ~6x11px, nhìn ngang quay phải, viền tối, ít màu.

Chạy: python Tools/art_crew16.py   -> Game/Assets/Art/Units/<crew>_<khung>.png (+ ảnh phóng to Art/preview/crew16.png)
Mỗi ký tự 1 màu; bảng màu riêng từng người (tóc, da, áo, quần).
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Game/Assets/Art/Units"

BASE = [
    "................",
    "................",
    "................",
    "......KKKK......",
    ".....KhHHHK.....",
    ".....KHHSSK.....",
    ".....KHSSEK.....",
    ".....KtTTTK.....",
    ".....KtTTSK.....",
    ".....KtTTTK.....",
    ".....KBBBBK.....",
    ".....KPKKPK.....",
    ".....KPKKPK.....",
    ".....KK..KK.....",
    "................",
    "................",
]


def frame(name):
    rows = list(BASE)
    if name == "walk1":                     # bước dài: 2 chân dang ra
        rows[11] = ".....KPKKPK....."
        rows[12] = "....KPK..KPK...."
        rows[13] = "....KK....KK...."
    elif name == "walk2":                   # chân chụm, thân nhún xuống 1px
        rows = ["................"] + rows[:13] + ["................", "................"]
        rows[12] = ".....KPKKPK....."
        rows[13] = ".....KPKKPK....."
        rows[14] = ".....KK..KK....."
    elif name == "work":                    # tay vươn ra trước
        rows[7] = ".....KtTTTKK...."
        rows[8] = ".....KtTTTSSK..."
        rows[9] = ".....KtTTTKK...."
    elif name in ("swim1", "swim2"):        # bơi: chỉ thấy đầu và vai trên mặt nước, gợn sóng quanh người
        rows = ["................"] * 16
        rows[7] = "......KKKK......"
        rows[8] = ".....KhHHHK....."
        rows[9] = ".....KHHSSK....."
        rows[10] = ".....KHSSEK....."
        if name == "swim1":
            rows[11] = "...WWKtTTTKWW..."
            rows[12] = "....wwWWWWww...."
        else:
            rows[11] = "....WKtTTTKSW..."
            rows[12] = "...ww.WWWW.ww..."
    elif name == "sit":                     # ngồi bệt, chân duỗi ra trước (quay phải)
        rows = ["................"] * 16
        rows[5] = "......KKKK......"
        rows[6] = ".....KhHHHK....."
        rows[7] = ".....KHHSSK....."
        rows[8] = ".....KHSSEK....."
        rows[9] = ".....KtTTTK....."
        rows[10] = ".....KtTTSK....."
        rows[11] = ".....KBBBBKKKK.."
        rows[12] = ".....KPPPPPPPPK."
        rows[13] = ".....KKKKKKKKKK."
    return rows


CREW = {
    "crew_a": {"H": "6e4428", "h": "8e5c38", "S": "e8b48c", "T": "c8463c", "t": "e0665a", "P": "4a4f63"},
    "crew_b": {"H": "2a2430", "h": "463e52", "S": "c88e66", "T": "3c6ec8", "t": "5a8ee0", "P": "4a4f63"},
    "crew_c": {"H": "d0a440", "h": "f0cc70", "S": "e8b48c", "T": "4a9a4a", "t": "6abc62", "P": "6a5040"},
}
COMMON = {"K": "1b1a24", "E": "2a1e1e", "B": "5a3820", "W": "cfe8fa", "w": "5c9ad4"}


def rgb(s):
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    imgs = []
    for name, pal in CREW.items():
        p = {k: rgb(v) for k, v in {**COMMON, **pal}.items()}
        for fr in ("idle", "walk1", "walk2", "work", "swim1", "swim2", "sit"):
            img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
            for y, r in enumerate(frame(fr)):
                for x, ch in enumerate(r):
                    if ch in p:
                        img.putpixel((x, y), p[ch])
            img.save(OUT / f"{name}_{fr}.png")
            imgs.append(img)
    sheet = Image.new("RGBA", (len(imgs) * 18 * 8, 18 * 8), (58, 124, 192, 255))
    for i, im in enumerate(imgs):
        sheet.alpha_composite(im.resize((128, 128), Image.NEAREST), (i * 18 * 8 + 8, 8))
    (ROOT / "Art/preview").mkdir(parents=True, exist_ok=True)
    sheet.save(ROOT / "Art/preview/crew16.png")
    print("  xong")


if __name__ == "__main__":
    main()
