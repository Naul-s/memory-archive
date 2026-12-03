# -*- coding: utf-8 -*-
"""진 루트 v9 손질 (2026-12-02, 사용자: 하루 말고 눈동자 문양 빼고 스탠딩과 똑같은 느낌).
records/cg/v9/px → records/cg/v9/out
- 깨어남: 가을 머리 분홍 → 스탠딩 회보라, 가을 눈 파랑 → 보라빛 회색, 하루 눈 별
- 이름: 하루 얼굴 96×96 Pro Flash 인페인트(눈물·볼터치·별) 붙이기, 가을 눈 갈색 → 보라빛 회색, 여름 하늘색 X핀 → 스탠딩처럼 주황
사용: python art/cg/fix_cg_v9.py"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v1 import HARU, GAE, STAR, SMALL, ramp, lum
from fix_cg_v4 import recolor_hair
from fix_cg_v7 import recolor_only

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v9")
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
CLIP = np.array([hx(c) for c in "7f4529 b8612e e8894a f2b27a".split()])


def iris(a, box, who):
    """box 안의 홍채(채도 있고 피부·흰자·외곽선이 아닌 픽셀)를 스탠딩 눈 램프로. 하루는 가운데 별."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    r, g, b = (s[..., i].astype(int) for i in range(3)); L = lum(s.astype(float))
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    skin = (r > 190) & (r > b + 30)
    m = (mx - mn > 30) & ~skin & (L > 35) & (L < 200)
    if m.sum() < 3: return 0
    ramp(s, m, HARU if who == "h" else GAE)
    if who == "h":
        ys, xs = np.nonzero(m); y, x = int(round(ys.mean())) + y0, int(round(xs.mean())) + x0
        for dy, dx in SMALL: a[y + dy, x + dx] = STAR
    return int(m.sum())


def clip_orange(a, box):
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    r, g, b = (s[..., i].astype(int) for i in range(3))
    m = (b > r + 20) & (lum(s.astype(float)) > 90)
    pl = lum(CLIP.astype(float)); idx = np.abs(lum(s.astype(float))[..., None] * 0.8 - pl).argmin(-1)
    s[m] = CLIP[idx[m]]; return int(m.sum())


def blob(a, box, color, tol=28):
    """box 안에서 color와 가까운 얼룩 픽셀을 바로 옆의 얼룩 아닌 색으로 메운다 (하루 정수리의 갈색 얼룩)."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    m = np.abs(s.astype(int) - np.array(color)).max(-1) < tol
    for _ in range(20):
        if not m.any(): break
        nm = m.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            src = np.roll(np.roll(s, dy, 0), dx, 1); sm = np.roll(np.roll(m, dy, 0), dx, 1)
            take = m & ~sm & nm
            s[take] = src[take]; nm[take] = False
        m = nm
    return int(m.sum())


def paste(a, name, xy):
    f = np.array(Image.open(os.path.join(V, "px", name)).convert("RGB")); x, y = xy
    a[y:y + f.shape[0], x:x + f.shape[1]] = f


CFG = {}
if __name__ == "__main__":
    import json
    CFG = json.load(open(os.path.join(V, "fix_cfg.json"), encoding="utf-8"))
    os.makedirs(os.path.join(V, "out"), exist_ok=True)
    for cid, c in CFG.items():
        a = np.array(Image.open(os.path.join(V, "px", c["src"])).convert("RGB"))
        log = []
        for p in c.get("paste", []): paste(a, p[0], p[1])
        for h in c.get("hair", []): log.append(("hair", recolor_hair(a, h[0], tuple(h[1]), box=tuple(h[2]) if len(h) > 2 else None)))
        for b in c.get("blob", []): log.append(("blob", blob(a, tuple(b[0]), b[1])))
        for e in c.get("eyes", []): log.append(("eye", e[0], iris(a, tuple(e[1]), e[0])))
        for b in c.get("clip", []): log.append(("clip", clip_orange(a, tuple(b))))
        print(cid, log); Image.fromarray(a).save(os.path.join(V, "out", cid + ".png"))
