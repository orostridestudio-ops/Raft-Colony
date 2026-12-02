"""Xuất sprite pixel art từ file chữ ra PNG cho RaftColony.

Chạy:  python Tools/render_sprites.py          (từ thư mục E:\\RaftColony)

Bản vẽ nằm ở Art/src/<nhóm>/<tên>.txt, PNG ghi vào Game/Assets/Art/<nhóm>/:
  - file 1 khung      -> <tên>.png
  - file nhiều khung  -> <tên>_<khung>.png  (ví dụ crew_a_walk1.png)
Ảnh xem trước phóng to: Art/preview/<nhóm>.png

Định dạng file .txt:
  inherit: crew_a        (tuỳ chọn) lấy toàn bộ khung + bảng màu của file khác cùng nhóm, rồi ghi đè màu bên dưới
  palette:
  K = #1b1a24            1 ký tự = 1 màu (#rrggbb hoặc #rrggbbaa); '.' luôn trong suốt
  frame: idle            mỗi khung bắt đầu bằng 'frame: tên' (bỏ qua nếu chỉ có 1 khung)
  ................       mỗi dòng 1 hàng pixel; dòng ngắn tự bù '.'
  frame: walk1 = idle    chép khung idle rồi sửa vài hàng bằng '@số_hàng nội_dung'
  @12 ....KPK..KPK....
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "Art/src"
OUT = ROOT / "Game/Assets/Art"
PREVIEW = ROOT / "Art/preview"
SCALE = 6


def hexcol(s):
    s = s.strip().lstrip("#")
    if len(s) == 6:
        s += "ff"
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4, 6))


def parse(path, cache):
    if path in cache:
        return cache[path]
    palette, frames, cur, mode = {".": (0, 0, 0, 0)}, [], None, None
    for raw in path.read_text(encoding="utf-8").splitlines():
        line = raw.rstrip()
        s = line.strip()
        if not s or s.startswith("#"):
            continue
        if s.startswith("inherit:"):
            base = parse(path.parent / (s.split(":", 1)[1].strip() + ".txt"), cache)
            palette.update(base[0])
            frames = [(n, list(r)) for n, r in base[1]]
            continue
        if s == "palette:":
            mode = "palette"
            continue
        if s.startswith("frame:"):
            name = s.split(":", 1)[1].strip()
            src = None
            if "=" in name:
                name, src = [t.strip() for t in name.split("=", 1)]
            rows = list(dict(frames)[src]) if src else []
            frames = [(n, r) for n, r in frames if n != name] + [(name, rows)]
            cur, mode = name, "pixels"
            continue
        if mode == "palette" and "=" in s and len(s.split("=")[0].strip()) == 1:
            k, v = s.split("=", 1)
            palette[k.strip()] = hexcol(v)
            continue
        if mode != "pixels":
            frames.append(("main", []))
            cur, mode = "main", "pixels"
        rows = dict(frames)[cur]
        if s.startswith("@"):
            idx, content = s[1:].split(" ", 1)
            idx = int(idx)
            while len(rows) <= idx:
                rows.append("")
            rows[idx] = content
        else:
            rows.append(s)
    cache[path] = (palette, frames)
    return cache[path]


def render(palette, rows, path):
    h = len(rows)
    w = max(len(r) for r in rows)
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch not in palette:
                raise ValueError(f"{path.name}: ký tự '{ch}' chưa có màu")
            img.putpixel((x, y), palette[ch])
    return img


def main():
    cache = {}
    for group in sorted(p for p in SRC.iterdir() if p.is_dir()):
        out = OUT / group.name
        out.mkdir(parents=True, exist_ok=True)
        imgs = []
        for f in sorted(group.glob("*.txt")):
            pal, frames = parse(f, cache)
            for name, rows in frames:
                img = render(pal, rows, f)
                fname = f.stem if len(frames) == 1 else f"{f.stem}_{name}"
                img.save(out / f"{fname}.png")
                imgs.append(img)
        print(f"  {group.name}: {len(imgs)} hình")
        PREVIEW.mkdir(parents=True, exist_ok=True)
        cw = max(i.width for i in imgs) + 2
        ch = max(i.height for i in imgs) + 2
        cols = 10
        rows_n = (len(imgs) + cols - 1) // cols
        sheet = Image.new("RGBA", (cols * cw * SCALE, rows_n * ch * SCALE), (60, 120, 170, 255))
        for i, im in enumerate(imgs):
            x, y = (i % cols) * cw * SCALE + SCALE, (i // cols) * ch * SCALE + SCALE
            sheet.alpha_composite(im.resize((im.width * SCALE, im.height * SCALE), Image.NEAREST), (x, y))
        sheet.save(PREVIEW / f"{group.name}.png")


if __name__ == "__main__":
    main()
