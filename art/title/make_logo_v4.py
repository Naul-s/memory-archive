# -*- coding: utf-8 -*-
"""타이틀 로고 v4: 서로 다른 방향 4가지 (2026-12-03, 사용자: v3 리본 로고 디자인이 별로, 다른 버전).
1 사탕(말랑한 글자, 글자마다 색, 흰 테두리)  2 꼬리표(분실물 꼬리표 + 빨간 끈 + 도장)
3 보물상자(빛이 새는 작은 상자 + 글자)      4 단정(가는 흰 글자 + 금줄 + 작은 영문)
모두 코드로 그림(PixelLab 0). 글꼴: Galmuri(OFL). 640×360 게임 격자 1픽셀 = 그림 1픽셀.
출력: records/title_logo/v4/logo_{1..4}.png, 타이틀 배경 위 미리보기 preview_{n}.png, 비교 compare.png
사용: python art/title/make_logo_v4.py [번호]  (번호를 주면 Art/ui/title_logo.png로 넣는다)"""
import os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
F_BOLD = os.path.join(ROOT, "game", "Assets", "Fonts", "Galmuri", "Galmuri11-Bold.ttf")
F_REG = os.path.join(ROOT, "game", "Assets", "Fonts", "Galmuri", "Galmuri11.ttf")
F_14 = os.path.join(ROOT, "game", "Assets", "Fonts", "Galmuri", "Galmuri14.ttf")
OUT_UI = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "ui")
OUT = os.path.join(ROOT, "records", "title_logo", "v4")


def hx(h, a=255):
    h = h.lstrip("#"); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def mask(text, font=F_BOLD, size=12, scale=1):
    f = ImageFont.truetype(font, size)
    im = Image.new("L", (16 * len(text) + 20, size + 10), 0); d = ImageDraw.Draw(im); d.fontmode = "1"
    d.text((4, 2), text, font=f, fill=255)
    im = im.crop(im.getbbox())
    return im.resize((im.width * scale, im.height * scale), Image.NEAREST) if scale > 1 else im


def grow(m, r):
    for _ in range(r): m = m.filter(ImageFilter.MaxFilter(3))
    return m


def place(layer_size, m, x, y):
    L = Image.new("L", layer_size, 0); L.paste(m, (x, y)); return L


def solid(size, c, m):
    im = Image.new("RGBA", size, c); im.putalpha(Image.eval(m, lambda v: c[3] if v else 0)); return im


def vgrad(size, m, cols, y0, h):
    im = Image.new("RGBA", size, (0, 0, 0, 0)); px = im.load(); mp = m.load()
    for y in range(size[1]):
        t = min(max((y - y0) / max(h - 1, 1), 0), 0.999); c = hx(cols[int(t * len(cols))])
        for x in range(size[0]):
            if mp[x, y]: px[x, y] = c
    return im


def top_highlight(im, m, c):
    px = im.load(); mp = m.load()
    for y in range(1, im.height):
        for x in range(im.width):
            if mp[x, y] and not mp[x, y - 1]: px[x, y] = c


def sparkle(im, x, y, c, big=False):
    px = im.load()
    pts = [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)] + ([(-2, 0), (2, 0), (0, -2), (0, 2)] if big else [])
    for dx, dy in pts:
        if 0 <= x + dx < im.width and 0 <= y + dy < im.height: px[x + dx, y + dy] = c


# ---------- 1 사탕 ----------
def logo_candy():
    W, H = 150, 96
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    syl = [("추", 14, 6, ["ffe3ea", "ffc2d3", "f59ab5"]), ("억", 50, 3, ["ffeccf", "ffd29e", "f5ad6b"]),
           ("보", 34, 48, ["e3f4ff", "b7defb", "86c0ee"]), ("관", 70, 45, ["e2faee", "b4ecd0", "84d4ad"]), ("함", 106, 49, ["efe6ff", "d3c1fb", "ad94ea"])]
    allm = Image.new("L", (W, H), 0); parts = []
    for ch, x, y, cols in syl:
        m = mask(ch, scale=3); L = place((W, H), m, x, y); parts.append((L, cols, y, m.height))
        allm = Image.composite(Image.new("L", (W, H), 255), allm, L)
    shadow = grow(allm, 3).transform((W, H), Image.AFFINE, (1, 0, -2, 0, 1, -3))
    out.alpha_composite(solid((W, H), hx("3b1f45", 150), shadow))
    out.alpha_composite(solid((W, H), hx("4a2a52"), grow(allm, 3)))   # 바깥 짙은 선
    out.alpha_composite(solid((W, H), hx("ffffff"), grow(allm, 2)))   # 흰 테
    out.alpha_composite(solid((W, H), hx("5a3460"), grow(allm, 1)))   # 안쪽 선
    for L, cols, y, h in parts:
        g = vgrad((W, H), L, cols, y, h); top_highlight(g, L, hx("ffffff")); out.alpha_composite(g)
    for x, y, big in [(8, 8, True), (140, 6, False), (132, 44, False), (12, 60, False)]:
        sparkle(out, x, y, hx("ffe27a"), big)
    # 작은 하트
    for dx, dy in [(1, 0), (3, 0), (0, 1), (1, 1), (2, 1), (3, 1), (4, 1), (1, 2), (2, 2), (3, 2), (2, 3)]:
        out.putpixel((124 + dx, 82 + dy), hx("ff8fb1"))
    return out


# ---------- 2 꼬리표 ----------
def logo_tag():
    W, H = 168, 88
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = out.load()
    tx, ty, tw, th = 14, 10, 148, 70
    paper, hi, sh, line = hx("f6ead0"), hx("fff8e8"), hx("dccaa2"), hx("6b4a2e")
    for y in range(th):
        for x in range(tw):
            cut = max(0, 12 - x) if (y < 12 - x or y > th - 1 - (12 - x)) else 0
            if x < 12 and (y < 12 - x or y >= th - (12 - x)): continue
            edge = x == 0 or y == 0 or x == tw - 1 or y == th - 1 or (x < 12 and (y == 12 - x or y == th - 1 - (12 - x)))
            c = line if edge else (hi if y == 1 else (sh if y >= th - 3 else paper))
            px[tx + x, ty + y] = c
    # 그림자
    sh_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    a = out.split()[3].transform((W, H), Image.AFFINE, (1, 0, -3, 0, 1, -3))
    sh_layer = solid((W, H), hx("2a1a14", 130), a.point(lambda v: 255 if v else 0))
    base = Image.new("RGBA", (W, H), (0, 0, 0, 0)); base.alpha_composite(sh_layer); base.alpha_composite(out); out = base; px = out.load()
    # 구멍(쇠고리)과 빨간 끈
    hxc, hyc = tx + 14, ty + th // 2
    for dy in range(-4, 5):
        for dx in range(-4, 5):
            d2 = dx * dx + dy * dy
            if d2 <= 16: px[hxc + dx, hyc + dy] = hx("c9a352") if d2 > 6 else (hx("8a6a30") if d2 > 3 else (0, 0, 0, 0))
    for i, (x, y) in enumerate([(hxc - 2, hyc - 1), (hxc - 5, hyc - 4), (hxc - 8, hyc - 8), (hxc - 10, hyc - 12), (hxc - 11, hyc - 16), (hxc - 10, hyc - 20), (hxc - 8, hyc - 24), (hxc - 7, hyc - 28)]):
        for k in range(2):
            px[x + k, y] = hx("c0392b"); px[x + k, y + 1] = hx("8e2a20")
    # 글자 (남색 잉크): 추억 3배, 보관함 2배
    m1 = mask("추억", scale=3); m2 = mask("보관함", scale=2)
    ink = hx("26305a")
    x1 = tx + 34; y1 = ty + 7
    out.alpha_composite(solid((W, H), ink, place((W, H), m1, x1, y1)))
    out.alpha_composite(solid((W, H), ink, place((W, H), m2, x1 + 30, y1 + m1.height + 6)))
    # 빨간 도장 (원 + 별)
    sx, sy = tx + tw - 22, ty + 18
    for dy in range(-10, 11):
        for dx in range(-10, 11):
            d2 = dx * dx + dy * dy
            if 64 <= d2 <= 100: px[sx + dx, sy + dy] = hx("c0392b", 230)
    for dx, dy in [(0, -5), (0, -4), (-1, -3), (0, -3), (1, -3), (-5, -2), (-4, -2), (-3, -2), (-2, -2), (-1, -2), (0, -2), (1, -2), (2, -2), (3, -2), (4, -2), (5, -2),
                   (-3, -1), (-2, -1), (-1, -1), (0, -1), (1, -1), (2, -1), (3, -1), (-2, 0), (-1, 0), (0, 0), (1, 0), (2, 0), (-2, 1), (-1, 1), (1, 1), (2, 1), (-3, 2), (-2, 2), (2, 2), (3, 2), (-3, 3), (3, 3)]:
        px[sx + dx, sy + dy + 1] = hx("c0392b", 230)
    sparkle(out, tx + tw + 2, ty - 3, hx("ffe27a"), True)
    return out


# ---------- 3 보물상자 ----------
def logo_box():
    W, H = 164, 96
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = out.load()
    cx = W // 2
    # 빛살
    for k in range(-3, 4):
        for t in range(26):
            x = cx + int(k * t * 0.55); y = 30 - t
            if 0 <= x < W and 0 <= y < H:
                a = max(0, 150 - t * 6)
                for w in range(-1, 2): px[x + w, y] = hx("fff1b0", a)
    # 상자 몸통 36×18 (나무+금테), 뚜껑 열림
    bx, by, bw, bh = cx - 18, 30, 36, 18
    wood, wood_d, wood_h, gold, line = hx("a8653a"), hx("7c4425"), hx("c98552"), hx("ffcf5a"), hx("3a1f14")
    for y in range(bh):
        for x in range(bw):
            edge = x in (0, bw - 1) or y in (0, bh - 1)
            c = line if edge else (gold if y in (1, 2) or x in (8, 9, bw - 10, bw - 9) else (wood_h if y == 3 else (wood_d if y > bh - 4 else wood)))
            px[bx + x, by + y] = c
    # 자물쇠
    for y in range(5):
        for x in range(4): px[cx - 2 + x, by + 5 + y] = gold if (x, y) != (1, 2) and (x, y) != (2, 2) else line
    # 뚜껑 (뒤로 젖혀짐)
    for y in range(7):
        for x in range(bw + 2):
            edge = y in (0, 6) or x in (0, bw + 1)
            px[bx - 1 + x, by - 9 + y] = line if edge else (gold if y in (1, 5) else wood_d)
    # 반짝이
    for x, y, big in [(cx - 24, 10, True), (cx + 22, 6, False), (cx + 30, 22, False), (cx - 32, 26, False), (cx + 6, 2, False)]:
        sparkle(out, x, y, hx("fff4c9"), big)
    # 글자
    m = mask("추억 보관함", scale=2); x0 = (W - m.width) // 2; y0 = by + bh + 6
    L = place((W, H), m, x0, y0)
    out.alpha_composite(solid((W, H), hx("1d1630", 140), grow(L, 3)))
    out.alpha_composite(solid((W, H), hx("3a2346"), grow(L, 1)))
    g = vgrad((W, H), L, ["ffffff", "fff6e4", "ffe7c2", "ffd8a8"], y0, m.height); top_highlight(g, L, hx("ffffff")); out.alpha_composite(g)
    return out


# ---------- 4 단정 ----------
def logo_clean():
    W, H = 176, 64
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = out.load()
    m = mask("추억 보관함", font=F_14, size=14, scale=2); x0 = (W - m.width) // 2; y0 = 4
    L = place((W, H), m, x0, y0)
    out.alpha_composite(solid((W, H), hx("15122a", 150), L.transform((W, H), Image.AFFINE, (1, 0, -1, 0, 1, -2))))
    out.alpha_composite(solid((W, H), hx("1f1a33", 110), grow(L, 1)))
    g = vgrad((W, H), L, ["ffffff", "fff9ef", "ffefd9"], y0, m.height); out.alpha_composite(g)
    # 금줄 + 가운데 마름모
    ly = y0 + m.height + 6; gold = hx("ffd977")
    for x in range(14, W - 14):
        if abs(x - W // 2) > 5: px[x, ly] = gold
    for dx, dy in [(0, -3), (-1, -2), (0, -2), (1, -2), (-2, -1), (-1, -1), (0, -1), (1, -1), (2, -1), (-3, 0), (-2, 0), (-1, 0), (0, 0), (1, 0), (2, 0), (3, 0),
                   (-2, 1), (-1, 1), (0, 1), (1, 1), (2, 1), (-1, 2), (0, 2), (1, 2), (0, 3)]:
        px[W // 2 + dx, ly + dy] = gold
    px[W // 2, ly] = hx("fff6d8")
    # 작은 영문
    e = mask("MEMORY  BOX", font=F_REG, size=12, scale=1); ex = (W - e.width) // 2; ey = ly + 6
    E = place((W, H), e, ex, ey)
    out.alpha_composite(solid((W, H), hx("15122a", 140), E.transform((W, H), Image.AFFINE, (1, 0, -1, 0, 1, -1))))
    out.alpha_composite(solid((W, H), hx("ffe9b8"), E))
    sparkle(out, x0 - 6, y0 + 4, hx("ffe27a"), True); sparkle(out, x0 + m.width + 5, y0 + 2, hx("ffe27a"))
    return out


MAKERS = {"1": logo_candy, "2": logo_tag, "3": logo_box, "4": logo_clean}
NAMES = {"1": "사탕", "2": "꼬리표", "3": "보물상자", "4": "단정"}


def preview(logo, n):
    bg = Image.open(os.path.join(ROOT, "game", "Assets", "Resources", "Art", "bg", "title.png")).convert("RGBA").resize((640, 360), Image.NEAREST)
    steps = [0, 0, 0, 0.02, 0.16, 0.32, 0.46, 0.54]
    shade = Image.new("RGBA", (8, 1))
    for i, a in enumerate(steps): shade.putpixel((i, 0), (10, 13, 23, int(a * 255)))
    bg = Image.alpha_composite(bg, shade.resize((640, 360), Image.BILINEAR))
    colW = round(640 * 0.30); colX = 640 - colW - 16
    bg.alpha_composite(logo, (colX + (colW - logo.width) // 2, 36))
    # 단추 자리(지금 단추 그림)
    btn = Image.open(os.path.join(OUT_UI, "title_btn.png")).convert("RGBA")
    big = btn.resize((114, 22), Image.NEAREST)
    for i in range(4): bg.alpha_composite(big, (colX + (colW - 114) // 2, 180 + i * 27))
    full = bg.convert("RGB").resize((1920, 1080), Image.NEAREST); full.save(os.path.join(OUT, f"preview_{n}.png"))
    return full


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    tiles = []
    for n, f in MAKERS.items():
        lg = f(); lg.save(os.path.join(OUT, f"logo_{n}.png")); tiles.append(preview(lg, n).crop((1080, 40, 1920, 560)))
        print(n, NAMES[n], lg.size)
    sh = Image.new("RGB", (840 * 2 + 10, 520 * 2 + 10), (255, 255, 255))
    for i, t in enumerate(tiles): sh.paste(t, ((i % 2) * 850, (i // 2) * 530))
    sh.save(os.path.join(OUT, "compare.png"))
    if len(sys.argv) > 1:
        MAKERS[sys.argv[1]]().save(os.path.join(OUT_UI, "title_logo.png")); print("installed", sys.argv[1])
