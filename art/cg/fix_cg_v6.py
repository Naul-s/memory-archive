# -*- coding: utf-8 -*-
"""진 루트 4장 + 가을 책갈피 (인물을 따로 그려 모은 판) 색 손질 (2026-12-02).
머리: 머리 한 점에서 이어진 덩어리만 스탠딩 팔레트로 / 눈: 하루 파랑+노란 별, 여름 호박색, 가을 보라빛 회색
머리핀: 스탠딩에 없는 핀(가을 X·파란 핀, 여름 두 번째 흰 핀, 하루 보라 장식)은 둘레 머리색으로 덮음 / 사진: 치마 파란 체크 → 초록 체크
records/cg/v6/px → records/cg/v6/out"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v4 import flood, skirt_green
from fix_cg_v1 import HAIR, HARU, GAE, STAR, SMALL, ramp, lum

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v6")
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
YEO = [hx(c) for c in "24140c 3a1e14 58301e 7f4529 94583f b8612e e8894a".split()]
YEO_EYE = [hx(c) for c in "3a1e14 7f4529 b8612e e08658 f0b070".split()]
PAL = {"gv": [np.array(HAIR["gaeul"]), 1.7], "h": [np.array(HAIR["haru"]), 1.0], "g": [np.array(HAIR["gaeul"]), 1.0], "y": [np.array(YEO), 1.25]}


def cond(a, who, sat=70):
    r, g, b = (a[..., i].astype(int) for i in range(3)); L = lum(a.astype(float))
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    if who == "gv": return (b > g + 15) & (b >= r - 5) & (L > 30)   # 청보라로 나온 가을 머리
    if who == "h": return (L < 72) & (mx - mn < 30) & (r - b < 12) & (b - r < 22)   # 거의 무채색 검정만 (남색 밤 배경·갈색 그늘은 빠짐)
    if who == "y": return (r >= g) & (g >= b - 8) & (r - b > 6) & (L < 150) & (L > 12) & ~((r > 200) & (r - b > 60))
    return (L > 45) & (mx - mn < sat) & (b >= g - 6) & ~((r - b) > 30)   # 가을: 회색·라벤더·청보라 (피부는 r-b가 커서 빠짐)


def hair(a, who, seed, box, sat=70):
    c = cond(a, who, sat); k = np.zeros_like(c); x0, y0, x1, y1 = box; k[y0:y1, x0:x1] = True; c &= k
    m = flood(c, seed, rad=12)
    if m is None: return 0
    pal, gain = PAL[who]
    idx = np.abs(np.clip(lum(a.astype(float)) * gain, 0, 255)[..., None] - lum(pal.astype(float))).argmin(-1)
    a[m] = pal[idx[m]]
    if who == "h": a[m & np.all(a == hx("11141f"), -1)] = hx("171d39")
    return int(m.sum())


def eye(a, who, cx, cy, rx=8, ry=6):
    s = a[cy - ry:cy + ry, cx - rx:cx + rx]
    r, g, b = (s[..., i].astype(int) for i in range(3))
    white = (r > 215) & (g > 215) & (b > 215)
    m = (b > r + 15) & (b > g - 10) & ~white   # 잘못 나온 파랑·보라 홍채만
    if m.sum() < 3: return 0
    ramp(s, m, {"h": HARU, "y": YEO_EYE, "g": GAE}[who])
    if who == "h":
        ys, xs = np.nonzero(m); y, x = int(ys.mean()) + cy - ry, int(xs.mean()) + cx - rx
        for dy, dx in SMALL: a[y + dy, x + dx] = STAR
    return int(m.sum())


def patch(a, box, src):
    """box 안을 src 지점 색으로 덮는다 (핀 지우기)."""
    x0, y0, x1, y1 = box
    ring = np.concatenate([a[y0 - 2, x0:x1], a[y1 + 1, x0:x1], a[y0:y1, x0 - 2], a[y0:y1, x1 + 1]])
    a[y0:y1, x0:x1] = np.median(ring, axis=0).astype(np.uint8)   # 둘레 머리색의 가운데 값


CFG = {
 "true_wake": dict(hair=[("g", (60, 40), (0, 0, 175, 270)), ("y", (400, 60), (340, 0, 480, 200)), ("h", (220, 50), (160, 20, 340, 270))],
                   eyes=[("g", 95, 77), ("g", 155, 110), ("h", 207, 128), ("h", 265, 114)]),
 "true_together": dict(hair=[("g", (370, 60), (340, 40, 460, 200)), ("h", (220, 60), (190, 40, 310, 230))],
                       eyes=[("y", 113, 108), ("y", 173, 108), ("h", 233, 97), ("h", 268, 97), ("g", 397, 95)],
                       patch=[((402, 74, 414, 84), (400, 68))]),
 "true_name": dict(hair=[("y", (70, 50), (20, 20, 160, 200)), ("g", (380, 40), (310, 20, 460, 260), 40)],
                   eyes=[("h", 212, 80), ("h", 247, 80), ("g", 362, 85)],
                   patch=[((32, 88, 48, 102), (52, 80))]),
 "true_photo": dict(hair=[("g", (80, 40), (40, 20, 125, 210)), ("y", (180, 50), (140, 20, 225, 120))],
                    eyes=[("y", 165, 90), ("y", 191, 90), ("h", 387, 82), ("h", 411, 82)],
                    patch=[((95, 58, 107, 72), (92, 52)), ((342, 101, 356, 113), (340, 96))],
                    skirt=[(128, 192, 225, 270), (28, 238, 120, 270)]),
 "gaeul_bookmark_window": dict(hair=[("gv", (250, 20), (200, 0, 340, 200))]),
}

if __name__ == "__main__":
    os.makedirs(os.path.join(V, "out"), exist_ok=True)
    for cid, cfg in CFG.items():
        a = np.array(Image.open(os.path.join(V, "px", cid + ".png")).convert("RGB"))
        for box, src in cfg.get("patch", []): patch(a, box, src)
        log = [(h[0], hair(a, *h)) for h in cfg.get("hair", [])]
        log += [("eye" + w, eye(a, w, x, y)) for w, x, y in cfg.get("eyes", [])]
        for b in cfg.get("skirt", []):
            x0, y0, x1, y1 = b; sub = a[y0:y1, x0:x1]; r, g, bb = (sub[..., i].astype(int) for i in range(3))
            m = (bb > r + 15) & (bb > g - 5) & (lum(sub.astype(float)) < 140)
            pal = np.array([hx(c) for c in "141c17 1f2822 1e3329 2e5142 2f6e50 4a7d62 6f9c82".split()])
            idx = np.abs(lum(sub.astype(float))[..., None] - lum(pal.astype(float))).argmin(-1); sub[m] = pal[idx[m]]; log.append(("skirt", int(m.sum())))
        print(cid, log)
        Image.fromarray(a).save(os.path.join(V, "out", cid + ".png"))
