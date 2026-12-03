# -*- coding: utf-8 -*-
"""타이틀 로고 「추억 보관함」 꼬리표판 (2026-12-03, 사용자가 v4의 2번 '꼬리표' 방향을 고름).
분실물 꼬리표: 크림 종이 + 갈색 테두리 + 안쪽 점선 바느질 + 놋쇠 고리 + 두 색 빨간 끈(곡선) + 남색 글자 + 잉크 번진 별 도장.
단추도 같은 꼬리표로(작은 놋쇠 고리 + 크림 종이, 올림=따뜻한 노랑, 누름, 못 씀). 모두 코드로 그림(PixelLab 0). 글꼴 Galmuri11 Bold(OFL).
출력: Art/ui/title_logo.png, Art/ui/title_btn*.png (9조각 테두리 14,4,5,4 → AssetImportRules), 미리보기 records/title_logo/tag/
사용: python art/title/make_logo_tag.py"""
import os, math
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
F_BOLD = os.path.join(ROOT, "game", "Assets", "Fonts", "Galmuri", "Galmuri11-Bold.ttf")
OUT_UI = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "ui")
OUT = os.path.join(ROOT, "records", "title_logo", "tag")


def hx(h, a=255):
    h = h.lstrip("#"); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


PAPER, PAPER_HI, PAPER_SH, PAPER_SH2 = hx("f6ead0"), hx("fff8e8"), hx("e6d4ae"), hx("d4bf94")
LINE, STITCH = hx("6b4a2e"), hx("c8ad80")
INK = hx("26305a")
RED, RED_D = hx("c8402f"), hx("8e2a20")
BRASS, BRASS_D, BRASS_H = hx("c9a352"), hx("8a6a30"), hx("f3d98a")
SHADOW = hx("2a1a14", 120)


HAM14 = [   # 손으로 고친 「함」 (Galmuri14 13×13 바탕)
    "..####....#..",
    "..........#..",
    "########..#..",
    "..........###",
    "..####....#..",
    ".#....#...#..",
    ".#....#...#..",
    "..####.......",
    ".............",
    ".##########..",
    ".#........#..",
    ".#........#..",
    ".##########..",
]


def mask14_bold(text):
    """「보관함」을 3배(33px)보다 조금 작게: Galmuri14(OFL) 2배 + 오른쪽·아래로 1px 굵게 → 약 85%."""
    f = ImageFont.truetype(os.path.join(ROOT, "game", "Assets", "Fonts", "Galmuri", "Galmuri14.ttf"), 14)
    im = Image.new("L", (120, 26), 0); d = ImageDraw.Draw(im); d.fontmode = "1"
    d.text((4, 2), text, font=f, fill=255)
    # Galmuri14의 「함」은 ㅎ 안 ㅇ의 아래가 열린 곡선(가운데 2픽셀)이라 2배로 키우면 잘려 보인다 (사용자 지적)
    # → 「함」만 손으로 고친 글자(ㅇ을 닫힌 고리로, ㅁ과 1줄 띄움)로 바꿔 넣는다
    if "함" in text:
        gx = 4 + int(round(f.getlength(text[:text.index("함")])))
        g = Image.new("L", im.size, 0); gd = ImageDraw.Draw(g); gd.fontmode = "1"; gd.text((gx, 2), "함", font=f, fill=255)
        x0, y0, x1, y1 = g.getbbox()
        dd = ImageDraw.Draw(im); dd.rectangle([x0, y0, x1 - 1, y1 - 1], fill=0)
        for yy, row in enumerate(HAM14):
            for xx, ch in enumerate(row):
                if ch == "#": im.putpixel((x0 + xx, y0 + yy), 255)
    im = im.crop(im.getbbox()); im = im.resize((im.width * 2, im.height * 2), Image.NEAREST)
    out = Image.new("L", (im.width + 1, im.height + 1), 0)   # 가로·세로 1px 굵게 (2px로 하면 「함」의 ㅇ 구멍이 막혀 글자가 뭉개짐, 사용자 지적)
    for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
        layer = Image.new("L", out.size, 0); layer.paste(im, (dx, dy)); out = Image.fromarray(__import__("numpy").maximum(__import__("numpy").array(out), __import__("numpy").array(layer)))
    return out


def mask(text, scale=1):
    f = ImageFont.truetype(F_BOLD, 12)
    im = Image.new("L", (16 * len(text) + 20, 22), 0); d = ImageDraw.Draw(im); d.fontmode = "1"
    d.text((4, 2), text, font=f, fill=255)
    im = im.crop(im.getbbox())
    return im.resize((im.width * scale, im.height * scale), Image.NEAREST) if scale > 1 else im


def tag_shape(w, h, notch):
    """왼쪽 위아래 모서리를 notch만큼 비스듬히 깎은 꼬리표 모양 (True=종이)."""
    s = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if x < notch and (y < notch - x or y > h - 1 - (notch - x)): continue
            s[y][x] = True
    return s


def draw_tag(px, ox, oy, w, h, notch, paper=PAPER, hi=PAPER_HI, sh=PAPER_SH, line=LINE, stitch=True, specks=True):
    s = tag_shape(w, h, notch)
    inside = lambda x, y: 0 <= x < w and 0 <= y < h and s[y][x]
    for y in range(h):
        for x in range(w):
            if not s[y][x]: continue
            edge = not all(inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge: c = line
            elif not inside(x, y - 2): c = hi
            elif not inside(x, y + 2) or not inside(x, y + 3): c = sh
            else: c = paper
            px[ox + x, oy + y] = c
    if stitch:   # 안쪽 3px에 점선 바느질 (2칸 찍고 2칸 쉼)
        k = 0
        for y in range(h):
            for x in range(w):
                if not inside(x, y): continue
                ring = all(inside(x + dx, y + dy) for dx in range(-3, 4) for dy in range(-3, 4))
                near = any(not inside(x + dx, y + dy) for dx in range(-4, 5) for dy in range(-4, 5))
                if ring and near and not all(inside(x + dx, y + dy) for dx in range(-4, 5) for dy in range(-4, 5)):
                    if ((x + y) // 2) % 2 == 0: px[ox + x, oy + y] = STITCH
    if specks:   # 오래된 종이 얼룩 몇 점
        for (x, y) in [(int(w * 0.3), int(h * 0.7)), (int(w * 0.62), int(h * 0.22)), (int(w * 0.85), int(h * 0.8)), (int(w * 0.45), int(h * 0.45))]:
            if inside(x, y) and px[ox + x, oy + y] == paper: px[ox + x, oy + y] = PAPER_SH2


def eyelet(px, cx, cy, r_out=4, r_in=2):
    for dy in range(-r_out, r_out + 1):
        for dx in range(-r_out, r_out + 1):
            d = math.hypot(dx, dy)
            if d <= r_in - 0.3: px[cx + dx, cy + dy] = (0, 0, 0, 0)
            elif d <= r_out + 0.2:
                c = BRASS_H if (dx < 0 and dy < 0 and d > r_out - 1.6) else (BRASS_D if d > r_out - 0.8 or (dx > 0 and dy > 0) else BRASS)
                px[cx + dx, cy + dy] = c


def string(px, pts, W, H):
    """베지어 곡선 끈 (2px: 위 빨강, 아래 짙은 빨강)."""
    def bez(t):
        n = len(pts) - 1; x = y = 0
        for i, (a, b) in enumerate(pts):
            c = math.comb(n, i) * (1 - t) ** (n - i) * t ** i; x += c * a; y += c * b
        return x, y
    last = None
    for i in range(400):
        x, y = bez(i / 399); p = (round(x), round(y))
        if p == last: continue
        last = p
        for (dx, dy, c) in ((0, 0, RED), (1, 0, RED), (0, 1, RED_D), (1, 1, RED_D)):
            if 0 <= p[0] + dx < W and 0 <= p[1] + dy < H and px[p[0] + dx, p[1] + dy][3] < 200 or px[p[0] + dx, p[1] + dy][:3] in (PAPER[:3], PAPER_HI[:3], PAPER_SH[:3], STITCH[:3], PAPER_SH2[:3]):
                px[p[0] + dx, p[1] + dy] = c


def stamp(px, cx, cy, r=10):
    """잉크 도장: 바깥 고리 + 가운데 별, 군데군데 잉크가 덜 묻음."""
    star = [(0, -5), (0, -4), (-1, -3), (0, -3), (1, -3), (-5, -2), (-4, -2), (-3, -2), (-2, -2), (-1, -2), (0, -2), (1, -2), (2, -2), (3, -2), (4, -2), (5, -2),
            (-3, -1), (-2, -1), (-1, -1), (0, -1), (1, -1), (2, -1), (3, -1), (-2, 0), (-1, 0), (0, 0), (1, 0), (2, 0), (-2, 1), (-1, 1), (1, 1), (2, 1),
            (-3, 2), (-2, 2), (2, 2), (3, 2), (-3, 3), (3, 3)]
    pts = set()
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            d = math.hypot(dx, dy)
            if r - 1.9 <= d <= r + 0.3: pts.add((dx, dy))
    pts |= {(dx, dy + 1) for dx, dy in star}
    for (dx, dy) in pts:
        if (dx * 7 + dy * 13) % 11 == 0: continue   # 잉크 빠진 점
        a = 215 if (dx + dy) % 3 else 175
        x, y = cx + dx, cy + dy; base = px[x, y]
        px[x, y] = tuple(int(base[i] * (1 - a / 255) + RED[i] * a / 255) for i in range(3)) + (255,)


def sparkle(px, x, y, c, big=False):
    for dx, dy in [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)] + ([(-2, 0), (2, 0), (0, -2), (0, 2)] if big else []):
        px[x + dx, y + dy] = c


def logo():
    """v3 (사용자: v2는 너무 큼, 번호 빼기, 추억은 왼쪽·보관함은 오른쪽으로 조금). v2 (사용자: 글자가 아래로 쏠려 빠져나갈 것 같음, 디테일 더, 크게): 글자 두 줄을 꼬리표 가운데에 맞추고 1.3배쯤 키움.
    디테일: 오른쪽 아래 접힌 귀퉁이, 가장자리 낡은 그늘, 종이 결, 작은 「No. 1224」, 글자 밑 줄, 글자 눌린 그림자, 겹고리 도장, 고리 매듭, 벚꽃잎."""
    tw, th, notch = 180, 100, 18   # v3: v2가 너무 커서 줄임
    tx, ty = 34, 34
    W, H = tx + tw + 8, ty + th + 8
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
    K = 13   # 접힌 귀퉁이 크기
    shape = tag_shape(tw, th, notch)
    for y in range(th):
        for x in range(tw):
            if (tw - 1 - x) + (th - 1 - y) < K: shape[y][x] = False
    inside = lambda x, y: 0 <= x < tw and 0 <= y < th and shape[y][x]
    # 그림자
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0)); spx = sh.load()
    for y in range(th):
        for x in range(tw):
            if inside(x, y): spx[tx + x + 3, ty + y + 4] = SHADOW
    im.alpha_composite(sh)
    # 종이: 테두리 / 가장자리 낡은 그늘 / 위 밝은 줄 / 아래 그늘 / 바탕
    for y in range(th):
        for x in range(tw):
            if not inside(x, y): continue
            n4 = [inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
            if not all(n4): c = LINE
            elif not all(inside(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)): c = PAPER_SH
            elif not inside(x, y - 3): c = PAPER_HI
            elif not inside(x, y + 4): c = PAPER_SH
            else: c = PAPER
            px[tx + x, ty + y] = c
    # 종이 결: 짧은 가로 결 (정해진 자리)
    for i in range(1, 40):
        hsh = (i * 2654435761) & 0xFFFFFFFF   # 흩어진 자리 (줄 맞춰 늘어서지 않게)
        x = hsh % (tw - 30) + 22; y = (hsh >> 12) % (th - 16) + 8; L = 2 + (hsh >> 24) % 3
        for k in range(L):
            if inside(x + k, y) and px[tx + x + k, ty + y] == PAPER:
                px[tx + x + k, ty + y] = PAPER_SH2 if i % 2 else PAPER_HI
    # 바느질 점선 (안쪽 5px)
    for y in range(th):
        for x in range(tw):
            if not inside(x, y): continue
            d5 = all(inside(x + dx, y + dy) for dx in range(-5, 6) for dy in range(-5, 6))
            d6 = all(inside(x + dx, y + dy) for dx in range(-6, 7) for dy in range(-6, 7))
            if d5 and not d6 and ((x + y) // 2) % 2 == 0: px[tx + x, ty + y] = STITCH
    # 접힌 귀퉁이: 잘린 삼각형 바로 안쪽 삼각형(dx≤K, dy≤K, dx+dy≥K)에 접혀 올라온 종이 뒷면
    for y in range(th):
        for x in range(tw):
            dx, dy = tw - 1 - x, th - 1 - y
            if dx <= K and dy <= K and dx + dy >= K and inside(x, y):
                edge = dx == K or dy == K or dx + dy == K
                c = LINE if edge else (PAPER_HI if dx + dy <= K + 2 else (PAPER_SH if (dx + dy) % 3 else PAPER_SH2))
                px[tx + x, ty + y] = c
    for i in range(1, K):   # 접힌 면 아래 그늘 1px
        x, y = tw - 1 - K - 1, th - 1 - i
        if inside(x, y): px[tx + x, ty + y] = PAPER_SH2
    # 고리 + 매듭 + 끈
    ex, ey = tx + 15, ty + th // 2
    eyelet(px, ex, ey, 5, 2)
    string(px, [(ex - 1, ey - 3), (ex - 16, ey - 12), (ex - 8, ey - 40), (ex - 24, ey - 52)], W, H)
    string(px, [(ex - 1, ey - 3), (ex - 12, ey - 5), (ex - 20, ey - 24), (ex - 26, ey - 36)], W, H)
    string(px, [(ex - 3, ey - 2), (ex - 7, ey + 2), (ex - 11, ey + 1)], W, H)   # 매듭 꼬리
    ax0, ax1 = notch + 16, tw - 10
    # 글자 두 줄: 가운데 맞춤, 꼬리표 세로 가운데
    m1, m2 = mask("추억", 3), mask14_bold("보관함")   # v4: 보관함을 조금 작게
    gap = 6; block = m1.height + gap + m2.height
    top = ty + (th - block) // 2 - 2
    cxa = tx + (ax0 + ax1) // 2   # 두 줄 묶음은 꼬리표 가운데, 「추억」은 왼쪽으로·「보관함」은 오른쪽으로 조금 (사용자 v3)
    shift = {id(m1): -26, id(m2): 9}   # v4: 추억을 더 왼쪽으로
    for (m, y) in ((m1, top), (m2, top + m1.height + gap)):
        x0 = cxa - m.width // 2 + shift[id(m)]; mp = m.load()
        for yy in range(m.height):
            for xx in range(m.width):
                if mp[xx, yy]:
                    if px[x0 + xx + 1, y + yy + 1][:3] != INK[:3]: px[x0 + xx + 1, y + yy + 1] = PAPER_SH2
        for yy in range(m.height):
            for xx in range(m.width):
                if mp[xx, yy]: px[x0 + xx, y + yy] = INK
    # 글자 밑 줄 (양식 칸)
    ly = top + block + 5
    for x in range(tx + ax0 + 4, tx + ax1 - 4):
        if px[x, ly][:3] == PAPER[:3] or px[x, ly][:3] in (PAPER_HI[:3], PAPER_SH2[:3]): px[x, ly] = PAPER_SH2
    # 겹고리 도장
    sx, sy = tx + tw - 24, ty + 22
    stamp(px, sx, sy, 13)
    for dy in range(-10, 11):
        for dx in range(-10, 11):
            d = math.hypot(dx, dy)
            if 9.3 <= d <= 10.2 and (dx * 5 + dy * 3) % 7:
                base = px[sx + dx, sy + dy]; a = 190
                px[sx + dx, sy + dy] = tuple(int(base[i] * (1 - a / 255) + RED[i] * a / 255) for i in range(3)) + (255,)
    # 벚꽃잎 (꼬리표 위에 붙은)
    for dx, dy, c in [(0, 1, "f7a8b8"), (1, 0, "f7a8b8"), (1, 1, "ffc6d2"), (2, 1, "ffc6d2"), (2, 2, "f7a8b8"), (1, 2, "f08fa6"), (3, 2, "f7a8b8"), (2, 3, "f08fa6")]:
        px[tx + ax0 + 4 + dx, ty + 11 + dy] = hx(c)
    sparkle(px, tx + tw + 3, ty - 5, hx("ffe27a"), True)
    sparkle(px, tx + tw - 10, ty - 10, hx("ffe27a"))
    sparkle(px, tx + 30, ty - 8, hx("fff4c9"))
    return im


# ---------- 단추: 기차표 모양 (2026-12-03 v2, 사용자: 네모난 딱딱한 단추 말고 개성 있게) ----------
# 둥근 모서리 + 양끝 반원 홈 + 왼쪽 점선으로 나뉜 작은 칸(아이콘 자리) + 아래 1px 그림자.
# 높이 22 = 게임의 단추 높이(RowH+4)라 세로로 늘어나지 않는다. 9조각 테두리(왼, 아래, 오른, 위) = (15, 0, 6, 0)
BW, BH = 40, 22
STUB = 13   # 왼쪽 칸 너비 (점선 포함)
BTN = {
    #                    종이        밝은 줄      그늘        칸 색       선          점선
    "title_btn":       ("f6ead0", "fff8e8", "e2cfa6", "f3cfc4", "6b4a2e", "c8ad80"),
    "title_btn_hover": ("ffe9a8", "fff6d6", "e9c86a", "f6a99c", "8a3a28", "d09a4a"),
    "title_btn_press": ("f0d892", "e2c46e", "f6e2a8", "e8988a", "8a3a28", "c08a3a"),
    "title_btn_off":   ("c4bdad", "d0c9b9", "aea795", "b8ab9e", "6e665a", "958d7d"),
}


def ticket_shape():
    s = [[True] * BW for _ in range(BH - 1)]   # 맨 아래 줄은 그림자
    r = 3; cy = (BH - 1) // 2
    for y in range(BH - 1):
        for x in range(BW):
            # 둥근 모서리 (2px 깎기)
            for (cx0, cy0) in ((0, 0), (BW - 1, 0), (0, BH - 2), (BW - 1, BH - 2)):
                if abs(x - cx0) + abs(y - cy0) < 2: s[y][x] = False
            # 양끝 반원 홈
            if (x - 0) ** 2 + (y - cy) ** 2 <= r * r + 1 or (x - (BW - 1)) ** 2 + (y - cy) ** 2 <= r * r + 1: s[y][x] = False
    return s


def button(name, paper, hi, sh, stub, line, dash):
    P, HI, SH, ST, L, D = (hx(c) for c in (paper, hi, sh, stub, line, dash))
    im = Image.new("RGBA", (BW, BH), (0, 0, 0, 0)); px = im.load()
    s = ticket_shape(); ins = lambda x, y: 0 <= x < BW and 0 <= y < BH - 1 and s[y][x]
    for y in range(BH - 1):
        for x in range(BW):
            if not ins(x, y): continue
            if not all(ins(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))): c = L
            elif not ins(x, y - 2): c = HI
            elif not ins(x, y + 2): c = SH
            else: c = ST if x < STUB - 1 else P
            px[x, y] = c
    for y in range(2, BH - 3):   # 칸 사이 점선
        if y % 3 != 2: px[STUB - 1, y] = D
    for x in range(BW):          # 아래 그림자 1px
        if ins(x, BH - 2): px[x, BH - 1] = hx("2a1a14", 110)
    im.save(os.path.join(OUT_UI, name + ".png")); return im


# 왼쪽 칸 아이콘 7×7 (처음부터=별, 이어서=책갈피, 갈림길부터=갈래 화살표, 끝내기=초승달)
ICONS = {
    "new":      ["...#...", "...#...", ".#####.", "#######", ".#####.", "..#.#..", ".#...#."],
    "continue": [".#####.", ".#####.", ".#####.", ".#####.", ".#####.", ".##.##.", ".#...#."],
    "branch":   ["#.....#", ".#...#.", "..#.#..", "...#...", "...#...", "...#...", "...#..."],
    "quit":     ["..###..", ".##....", "##.....", "##.....", "##.....", ".##....", "..###.."],
}


def icons():
    for k, rows in ICONS.items():
        for state, col in (("", "c0392b"), ("_off", "8f887a")):
            im = Image.new("RGBA", (7, 7), (0, 0, 0, 0))
            for y, row in enumerate(rows):
                for x, ch in enumerate(row):
                    if ch == "#": im.putpixel((x, y), hx(col))
            im.save(os.path.join(OUT_UI, f"title_icon_{k}{state}.png"))


def slice9(src, w, h, l=15, b=0, r=6, t=0):
    out = Image.new("RGBA", (w, h)); W, H = src.size
    xs = [(0, l, 0, l), (l, W - r, l, w - r), (W - r, W, w - r, w)]
    ys = [(0, H, 0, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            out.paste(src.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))
    return out


def preview(lg, btns):
    bg = Image.open(os.path.join(ROOT, "game", "Assets", "Resources", "Art", "bg", "title.png")).convert("RGBA").resize((640, 360), Image.NEAREST)
    steps = [0, 0, 0, 0.02, 0.16, 0.32, 0.46, 0.54]
    shade = Image.new("RGBA", (8, 1))
    for i, a in enumerate(steps): shade.putpixel((i, 0), (10, 13, 23, int(a * 255)))
    bg = Image.alpha_composite(bg, shade.resize((640, 360), Image.BILINEAR))
    colW = round(640 * 0.30); colX = 640 - colW - 16
    bg.alpha_composite(lg, (min(colX + (colW - lg.width) // 2, 640 - 8 - lg.width), 11))
    f = ImageFont.truetype(os.path.join(ROOT, "game", "Assets", "Fonts", "Mulmaru", "Mulmaru.ttf"), 12)
    labels = ["처음부터", "이어서", "갈림길부터", "끝내기"]; keys = ["new", "continue", "branch", "quit"]
    states = ["title_btn_hover", "title_btn", "title_btn_off", "title_btn"]
    for i, (lab, k, st) in enumerate(zip(labels, keys, states)):
        w = 114; b = slice9(btns[st], w, BH); bx, by = colX + (colW - w) // 2, 187 + i * 27
        bg.alpha_composite(b, (bx, by))
        ic = Image.open(os.path.join(OUT_UI, f"title_icon_{k}{'_off' if st.endswith('off') else ''}.png"))
        bg.alpha_composite(ic, (bx + 3, by + (BH - 1 - 7) // 2))
        d = ImageDraw.Draw(bg); d.fontmode = "1"
        tw = d.textlength(lab, font=f); col = (110, 104, 92) if st == "title_btn_off" else INK[:3]
        d.text((bx + STUB + (w - STUB - tw) // 2, by + 4), lab, font=f, fill=col)
    bg.convert("RGB").resize((1920, 1080), Image.NEAREST).save(os.path.join(OUT, "preview.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    lg = logo(); lg.save(os.path.join(OUT_UI, "title_logo.png")); lg.save(os.path.join(OUT, "title_logo.png"))
    btns = {k: button(k, *v) for k, v in BTN.items()}
    icons()
    preview(lg, btns); print("logo", lg.size)
