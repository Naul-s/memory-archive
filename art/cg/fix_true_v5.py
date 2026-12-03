# -*- coding: utf-8 -*-
"""진 루트 CG를 우리 캐릭터에 더 가깝게 (2026-12-02, 사용자 메모: 여름·가을이 우리 캐릭터 느낌이 아님, 하루 머리색이 약간 다름).
1) 여름 머리: 붉은 주황 → 스탠딩 갈색 팔레트(머리 한 점에서 이어진, 채도 높은 주황 덩어리만. 피부는 채도가 낮아 빠짐)
입력: 지금 게임 판(Art/cg) → records/cg/v5/step1/"""
import os, sys, colorsys
from collections import deque
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v4 import flood
from fix_cg_v1 import lum

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
YEO = [hx(c) for c in "24140c 3a1e14 58301e 7f4529 94583f b8612e e8894a".split()]


def yeo_cond(a):
    f = a.astype(float) / 255
    mx, mn = f.max(-1), f.min(-1)
    s = (mx - mn) / np.maximum(mx, 1e-6)
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    return (r >= g) & (g >= b - 0.05) & (s > 0.5) & (mx > 0.18) & ((r - g) > 0.12)


def yeo_hair(a, seed, box=None):
    c = yeo_cond(a)
    if box:
        keep = np.zeros_like(c); x0, y0, x1, y1 = box; keep[y0:y1, x0:x1] = True; c &= keep
    m = flood(c, seed, rad=10)
    if m is None: return 0
    pal = np.array(YEO); pl = lum(pal.astype(float))
    idx = np.abs(lum(a.astype(float))[..., None] * 0.92 - pl).argmin(-1)
    a[m] = pal[idx[m]]
    return int(m.sum())


CFG = {"true_together": [((100, 40), (0, 0, 200, 200))], "true_name": [((60, 40), (0, 0, 190, 270))],
       "true_confess": [((330, 40), (270, 0, 480, 200))], "true_photo": [((170, 30), (110, 0, 260, 200))],
       "true_wake": [((400, 60), (270, 0, 480, 270))]}
if __name__ == "__main__":
    out = os.path.join(ROOT, "records", "cg", "v5", "step1"); os.makedirs(out, exist_ok=True)
    for cid, ents in CFG.items():
        a = np.array(Image.open(os.path.join(ROOT, "game", "Assets", "Resources", "Art", "cg", cid + ".png")).convert("RGB"))
        print(cid, [yeo_hair(a, s, b) for s, b in ents])
        Image.fromarray(a).save(os.path.join(out, cid + ".png"))
