# -*- coding: utf-8 -*-
"""진 루트 4장 v7 손질 (2026-12-02). records/cg/v7/px → records/cg/v7/out
- 깨어남: 여름의 두 번째(파란) X핀 지움, 하루 눈 별
- 같이 찾자: 접수대 위에 남은 끊긴 몸 띠를 접수대 나무로 채우고 종이 석 장을 다시 얹음, 하루 눈 파랑+별, 가을 눈 보라빛 회색
- 이름: 하루 코트 양옆 흰 사선 지움, 여름 왼쪽 X핀 지움(스탠딩처럼 하나), 하루 눈 파랑+별
- 사진: 하루 소매의 갈색 얼룩·분홍 별, 가을 주황 핀 지움, 눈 색, 가을 치마 초록 체크"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v1 import HARU, GAE, STAR, SMALL, ramp, lum
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v7")
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
GREEN = np.array([hx(c) for c in "141c17 1f2822 1e3329 2e5142 2f6e50 4a7d62 6f9c82".split()])


def patch(a, box):
    x0, y0, x1, y1 = box
    ring = np.concatenate([a[y0 - 2, x0:x1], a[y1 + 1, x0:x1], a[y0:y1, x0 - 2], a[y0:y1, x1 + 1]])
    a[y0:y1, x0:x1] = np.median(ring, axis=0).astype(np.uint8)


def recolor_only(a, box, kind):
    """box 안에서 얼룩 색(kind: brown=갈색 글자, orange=주황 핀, pink=분홍 별)인 픽셀만, 바로 옆의 얼룩 아닌 픽셀 색으로 메운다."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]; r, g, b = (s[..., i].astype(int) for i in range(3))
    if kind == "brown": m = (r > g + 15) & (g > b + 5) & (r < 230)
    elif kind == "orange": m = (r > 180) & (r > g + 40) & (g > b)
    else: m = (r > b) & (b > g + 20)
    for _ in range(20):
        if not m.any(): break
        nm = m.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            src = np.roll(np.roll(s, dy, 0), dx, 1); sm = np.roll(np.roll(m, dy, 0), dx, 1)
            take = m & ~sm & nm
            s[take] = src[take]; nm[take] = False
        m = nm
    return int(m.sum())


def eye(a, who, cx, cy, rx=8, ry=6):
    s = a[cy - ry:cy + ry, cx - rx:cx + rx]
    r, g, b = (s[..., i].astype(int) for i in range(3))
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    m = (mx - mn > 40) & ~((r > 215) & (g > 215) & (b > 215)) & ~((r > g + 25) & (g >= b - 10) & (r > 170)) & (b > g)
    if m.sum() < 3: return 0
    ramp(s, m, HARU if who == "h" else GAE)
    if who == "h":
        ys, xs = np.nonzero(m); y, x = int(ys.mean()) + cy - ry, int(xs.mean()) + cx - rx
        for dy, dx in SMALL: a[y + dy, x + dx] = STAR
    return int(m.sum())


def white_lines(a, box, fill):
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    m = lum(s.astype(float)) > 150
    s[m] = fill; return int(m.sum())


def skirt(a, box):
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]; r, g, b = (s[..., i].astype(int) for i in range(3))
    m = (b > r + 15) & (b > g - 5) & (lum(s.astype(float)) < 150)
    idx = np.abs(lum(s.astype(float))[..., None] - lum(GREEN.astype(float))).argmin(-1); s[m] = GREEN[idx[m]]; return int(m.sum())


def counter(a):
    """y 203~270: 아래 접수대(236~270)를 위로 늘려 채우고, 종이 석 장을 다시 얹는다."""
    papers = [((89, 205, 143, 237), a[205:237, 89:143].copy()), ((213, 205, 269, 253), a[205:253, 213:269].copy()), ((340, 205, 392, 226), a[205:226, 340:392].copy())]
    wood = Image.fromarray(a[236:270]).resize((480, 67), Image.NEAREST)
    a[203:270] = np.array(wood)
    for (x0, y0, x1, y1), p in papers:
        r, g, b = (p[..., i].astype(int) for i in range(3))
        m = (lum(p.astype(float)) > 150) | ((np.abs(r - g) < 25) & (np.abs(g - b) < 25) & (lum(p.astype(float)) > 90))
        sub = a[y0:y1, x0:x1]; sub[m] = p[m]
    a[203] = (a[203].astype(int) * 0.6).astype(np.uint8)   # 접수대 윗선(그늘)


FIX = {
 "true_wake": lambda a: [patch(a, (338, 73, 352, 92)), eye(a, "h", 223, 89), eye(a, "h", 270, 106)],
 "true_together": lambda a: [counter(a), eye(a, "h", 235, 101), eye(a, "h", 255, 102), eye(a, "g", 403, 94)],
 "true_name": lambda a: [white_lines(a, (145, 205, 166, 270), (0x1b, 0x22, 0x3d)), white_lines(a, (312, 188, 340, 270), (0x1b, 0x22, 0x3d)),
                         patch(a, (64, 82, 79, 96)), eye(a, "h", 221, 90), eye(a, "h", 259, 89), eye(a, "g", 404, 93)],
 "true_photo": lambda a: [recolor_only(a, (278, 183, 314, 238), "brown"), recolor_only(a, (324, 128, 338, 142), "pink"), recolor_only(a, (93, 68, 106, 82), "orange"), recolor_only(a, (88, 62, 110, 88), "brown"),
                          eye(a, "h", 355, 104), eye(a, "h", 384, 116), eye(a, "g", 74, 88), eye(a, "g", 94, 87), skirt(a, (30, 238, 115, 270))],
}
if __name__ == "__main__":
    os.makedirs(os.path.join(V, "out"), exist_ok=True)
    for cid, f in FIX.items():
        a = np.array(Image.open(os.path.join(V, "px", cid + ".png")).convert("RGB"))
        print(cid, f(a)); Image.fromarray(a).save(os.path.join(V, "out", cid + ".png"))
