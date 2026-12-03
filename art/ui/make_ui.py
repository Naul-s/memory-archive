# -*- coding: utf-8 -*-
"""UI 그림(9조각 늘림용)을 픽셀 단위로 그린다. 출력: game/Assets/Resources/Art/ui/*.png
분실물 보관함이 무대라서 선택지는 종이 꼬리표, 이름칸은 작은 꼬리표 모양이다.
테두리 두께(늘리지 않는 가장자리)는 Editor/AssetImportRules.cs 의 UiBorders 표와 맞춘다."""
import os
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "Assets", "Resources", "Art", "ui")
os.makedirs(OUT, exist_ok=True)


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


T = (0, 0, 0, 0)
INK = hexc("0b0e18")
NAVY = hexc("1c2138", 236)
NAVY2 = hexc("232a45", 240)
LINE = hexc("8fa2c2")
SOFT = hexc("6e7a94")
HI = hexc("3a4466")
SHADOW = hexc("141829")
ACCENT = hexc("ffe27a")
PAPER = hexc("efe4cb")
PAPER_HI = hexc("fbf4e2")
PAPER_SH = hexc("cbbd9c")
PAPER_HOV = hexc("ffe9a8")
PAPER_HOV_SH = hexc("e2c46e")
STRING = hexc("b84a3a")


def canvas(w, h, fill=T):
    return Image.new("RGBA", (w, h), fill)


def rect(im, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            im.putpixel((x, y), c)


def round_corners(im, r=1):
    w, h = im.size
    pts = []
    if r >= 1:
        pts += [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]
    if r >= 2:
        pts += [(1, 0), (0, 1), (w - 2, 0), (w - 1, 1), (0, h - 2), (1, h - 1), (w - 1, h - 2), (w - 2, h - 1)]
    for p in pts:
        im.putpixel(p, T)


def window(name, fill, line, w=24, h=24):
    """창: 바깥 잉크선 1px, 밝은 선 1px, 안쪽 위 하이라이트. 늘림 테두리 6."""
    im = canvas(w, h)
    rect(im, 0, 0, w - 1, h - 1, INK)
    rect(im, 1, 1, w - 2, h - 2, line)
    rect(im, 2, 2, w - 3, h - 3, fill)
    rect(im, 3, 3, w - 4, 3, HI)          # 위쪽 하이라이트
    rect(im, 3, h - 4, w - 4, h - 4, SHADOW)
    round_corners(im, 2)
    # 모서리 안쪽의 잉크 점으로 둥근 맛을 낸다
    for (x, y) in [(1, 1), (w - 2, 1), (1, h - 2), (w - 2, h - 2)]:
        im.putpixel((x, y), INK)
    im.save(os.path.join(OUT, name + ".png"))


def button(name, fill, top, bottom, outline, w=16, h=16):
    im = canvas(w, h)
    rect(im, 0, 0, w - 1, h - 1, outline)
    rect(im, 1, 1, w - 2, h - 2, fill)
    rect(im, 1, 1, w - 2, 1, top)
    rect(im, 1, h - 2, w - 2, h - 2, bottom)
    round_corners(im, 1)
    im.save(os.path.join(OUT, name + ".png"))


def tag(name, paper, shade, w=40, h=20, hole=True):
    """종이 꼬리표: 왼쪽 끝이 비스듬히 잘리고 구멍과 빨간 실. 늘림 테두리 왼쪽 14, 나머지 4."""
    im = canvas(w, h)
    cut = 6
    for y in range(h):
        # 왼쪽이 모서리가 잘린 육각형 꼴
        d = max(0, cut - y) if y < cut else max(0, y - (h - 1 - cut))
        for x in range(d, w):
            im.putpixel((x, y), paper)
    # 그림자(아래·오른쪽)와 하이라이트(위)
    for x in range(cut, w - 1):
        im.putpixel((x, 1), PAPER_HI if paper == PAPER else paper)
        im.putpixel((x, h - 2), shade)
    for y in range(2, h - 2):
        im.putpixel((w - 2, y), shade)
    # 잉크 외곽선
    out = im.copy()
    for y in range(h):
        for x in range(w):
            if im.getpixel((x, y))[3] == 0:
                continue
            edge = any(
                not (0 <= x + dx < w and 0 <= y + dy < h) or im.getpixel((x + dx, y + dy))[3] == 0
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge:
                out.putpixel((x, y), INK)
    im = out
    if hole:
        cy = h // 2
        for (x, y) in [(8, cy - 1), (9, cy - 1), (8, cy), (9, cy)]:
            im.putpixel((x, y), INK)
        # 구멍에서 왼쪽 밖으로 빠지는 실
        for x in range(0, 8):
            if im.getpixel((x, cy))[3] == 0 or x > 3:
                im.putpixel((x, cy), STRING)
        im.putpixel((0, cy), T)
    im.save(os.path.join(OUT, name + ".png"))


def nameplate(name, w=24, h=14):
    """이름칸: 남색 꼬리표, 노란 테두리, 왼쪽에 구멍."""
    im = canvas(w, h)
    cut = 4
    for y in range(h):
        d = max(0, cut - y) if y < cut else max(0, y - (h - 1 - cut))
        for x in range(d, w):
            im.putpixel((x, y), NAVY2)
    out = im.copy()
    for y in range(h):
        for x in range(w):
            if im.getpixel((x, y))[3] == 0:
                continue
            edge = any(
                not (0 <= x + dx < w and 0 <= y + dy < h) or im.getpixel((x + dx, y + dy))[3] == 0
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge:
                out.putpixel((x, y), ACCENT)
    cy = h // 2
    for (x, y) in [(5, cy - 1), (5, cy)]:
        out.putpixel((x, y), INK)
    out.save(os.path.join(OUT, name + ".png"))


def arrow(name):
    """다음 줄 표시: 작은 아래 화살표 (6×5)."""
    im = canvas(7, 5)
    rows = ["XXXXXXX", ".XXXXX.", "..XXX..", "...X...", "......."]
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch == "X":
                im.putpixel((x, y), ACCENT)
    im.save(os.path.join(OUT, name + ".png"))


window("window", NAVY, SOFT)
window("dialogue", NAVY, LINE, 28, 28)
button("button", hexc("2b3350"), HI, SHADOW, SOFT)
button("button_hover", hexc("38426a"), hexc("4d5986"), SHADOW, ACCENT)
button("button_press", hexc("232a45"), SHADOW, HI, ACCENT)
tag("tag", PAPER, PAPER_SH)
tag("tag_hover", PAPER_HOV, PAPER_HOV_SH)
nameplate("nameplate")
arrow("arrow")
print("UI 그림:", sorted(os.listdir(OUT)))
