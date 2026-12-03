# -*- coding: utf-8 -*-
"""타이틀 로고 「추억 보관함」을 픽셀 단위로 그린다 (2026-12-03, 사용자: 픽셀 느낌 로고).
v2: 글자만 있으면 그냥 글씨처럼 보여서 로고 짜임으로 바꿈.
 - 「추억」: Galmuri11 Bold 12px(OFL)를 4배로(v3), 2겹 테두리(짙은 선 + 밝은 테) + 그림자 + 5단 채움 + 윗면 하이라이트
 - 「보관함」: 3배로(v3), 끝이 갈라진 리본 띠 위에 얹음
 - 하루의 노란 별 반짝이, 벚꽃잎
변형 A(노을 크림·남색 리본), B(금·남색), C(분홍·자주 리본)를 records/title_logo/에 뽑고 고른 것을 Art/ui/title_logo.png로 쓴다.
사용: python art/title/make_logo.py [A|B|C]"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FONT = os.path.join(ROOT, "game", "Assets", "Fonts", "Galmuri", "Galmuri11-Bold.ttf")
OUT_UI = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "ui")
OUT_REC = os.path.join(ROOT, "records", "title_logo")


def hx(h, a=255):
    h = h.lstrip("#"); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


VARIANTS = {
    "A": dict(fill=["fffaf0", "fff0d8", "ffe0bd", "ffcca6", "f3ad92"], hi="ffffff", line="34193a", rim="fff6e6",
              shadow=hx("1e0e24", 190), rib=["2b3156", "39416e", "1c2140"], ribline="ffe27a", sub=["fff6dc", "ffe9b0"], subline="1c2140",
              spark="ffe27a", petal="f7a8b8"),
    "B": dict(fill=["fff7d6", "ffe891", "ffd65e", "f5bd47", "e49c37"], hi="fffbea", line="1b1f3b", rim="fff4c9",
              shadow=hx("0b0e20", 200), rib=["2d3a6b", "3c4c86", "1e284e"], ribline="fff4c9", sub=["ffffff", "e6ecff"], subline="1b1f3b",
              spark="fff4c9", petal="f7a8b8"),
    "C": dict(fill=["fff5f8", "ffe0ea", "ffcadb", "fab0c6", "ef93b0"], hi="ffffff", line="47183a", rim="fff3f7",
              shadow=hx("260a20", 190), rib=["7a2e5c", "934072", "5c2046"], ribline="ffd1e0", sub=["fff6dc", "ffe9b0"], subline="47183a",
              spark="ffe27a", petal="ffffff"),
}


def text_mask(text, scale):
    f = ImageFont.truetype(FONT, 12)
    im = Image.new("L", (120, 20), 0); d = ImageDraw.Draw(im); d.fontmode = "1"
    d.text((2, 2), text, font=f, fill=255)
    im = im.crop(im.getbbox())
    return im.resize((im.width * scale, im.height * scale), Image.NEAREST)


class Canvas:
    def __init__(self, w, h):
        self.im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); self.px = self.im.load(); self.w, self.h = w, h

    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h: self.px[x, y] = c


def stamp_text(cv, mask, ox, oy, V, fill, hi, line, rim=None, shadow=None, sh_off=2):
    mw, mh = mask.size; mm = mask.load()
    ins = lambda x, y: 0 <= x - ox < mw and 0 <= y - oy < mh and mm[x - ox, y - oy] > 0
    ring = lambda x, y, r: any(ins(x + dx, y + dy) for dx in range(-r, r + 1) for dy in range(-r, r + 1))
    x0, y0, x1, y1 = ox - 4, oy - 4, ox + mw + 5, oy + mh + 6
    if shadow:
        for y in range(y0, y1):
            for x in range(x0, x1):
                if ring(x - sh_off, y - sh_off, 2 if rim else 1): cv.put(x, y, shadow)
    if rim:
        for y in range(y0, y1):
            for x in range(x0, x1):
                if not ins(x, y) and ring(x, y, 2): cv.put(x, y, hx(rim))
    for y in range(y0, y1):
        for x in range(x0, x1):
            if not ins(x, y) and ring(x, y, 1): cv.put(x, y, hx(line))
    bands = [hx(c) for c in fill]
    for y in range(oy, oy + mh):
        for x in range(ox, ox + mw):
            if ins(x, y):
                t = (y - oy) / max(mh - 1, 1)
                c = bands[min(int(t * len(bands)), len(bands) - 1)]
                if not ins(x, y - 1): c = hx(hi)
                cv.put(x, y, c)


def ribbon(cv, x0, y0, w, h, V):
    """끝이 V자로 갈라진 띠. 위 1px 밝은 줄, 아래 1px 그늘, 위아래 금테."""
    top, mid, bot = [hx(c) for c in V["rib"]]
    line = hx(V["line"]); gold = hx(V["ribline"]); notch = h // 2
    for y in range(h):
        for x in range(w):
            # 양끝 갈라짐: 끝에서 notch만큼 안쪽으로 V
            d = min(x, w - 1 - x); cut = abs(y - h // 2)
            if d < notch - cut: continue
            edge = (d == notch - cut) or y == 0 or y == h - 1
            c = line if edge else (gold if y in (1, h - 2) else (top if y == 2 else (bot if y == h - 3 else mid)))
            cv.put(x0 + x, y0 + y, c)


def star(cv, x, y, c, big=False):
    pts = [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)]
    if big: pts += [(-2, 0), (2, 0), (0, -2), (0, 2)]
    for dx, dy in pts: cv.put(x + dx, y + dy, c)


def make(v):
    V = VARIANTS[v]
    big = text_mask("추억", 4); small = text_mask("보관함", 3)   # v3: 화면에서 작아 보여 4배·3배로
    W = max(big.width, small.width + 40) + 24; H = big.height + small.height + 26
    cv = Canvas(W, H)
    bx = (W - big.width) // 2; by = 6
    # 리본 띠: 「추억」 아래, 글자와 살짝 겹치게
    rh = small.height + 8; ry = by + big.height + 1; rw = small.width + 34; rx = (W - rw) // 2
    ribbon(cv, rx, ry, rw, rh, V)
    stamp_text(cv, small, (W - small.width) // 2, ry + 4, V, V["sub"], "ffffff", V["subline"])
    stamp_text(cv, big, bx, by, V, V["fill"], V["hi"], V["line"], rim=V["rim"], shadow=V["shadow"], sh_off=2)
    # 반짝이와 꽃잎
    star(cv, bx - 6, by + 3, hx(V["spark"]), big=True)
    star(cv, bx + big.width + 6, by + 1, hx(V["spark"]))
    star(cv, bx + big.width + 2, by + 9, hx(V["spark"], 200))
    for dx, dy in [(0, 0), (1, 0), (0, 1), (1, 1), (2, 1), (1, 2)]:
        cv.put(rx + rw - 6 + dx, ry - 6 + dy, hx(V["petal"]))
    return cv.im


def preview(logo, v):
    bg = Image.open(os.path.join(ROOT, "game", "Assets", "Resources", "Art", "bg", "title.png")).convert("RGBA").resize((640, 360), Image.NEAREST)
    steps = [0, 0, 0, 0.02, 0.16, 0.32, 0.46, 0.54]
    shade = Image.new("RGBA", (8, 1))
    for i, a in enumerate(steps): shade.putpixel((i, 0), (10, 13, 23, int(a * 255)))
    bg = Image.alpha_composite(bg, shade.resize((640, 360), Image.BILINEAR))
    colW = round(640 * 0.30); colX = 640 - colW - 16
    bg.alpha_composite(logo, (colX + (colW - logo.width) // 2, 40))
    bg.convert("RGB").resize((1920, 1080), Image.NEAREST).save(os.path.join(OUT_REC, f"preview_{v}.png"))


if __name__ == "__main__":
    os.makedirs(OUT_REC, exist_ok=True)
    for v in VARIANTS:
        lg = make(v); lg.save(os.path.join(OUT_REC, f"title_logo_{v}.png")); preview(lg, v); print(v, lg.size)
    if len(sys.argv) > 1:
        make(sys.argv[1]).save(os.path.join(OUT_UI, "title_logo.png")); print("installed", sys.argv[1])
