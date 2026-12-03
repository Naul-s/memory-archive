# -*- coding: utf-8 -*-
"""이벤트 CG 픽셀판 1차 색 손질 (2026-12-02). 타이틀 4차(art/title/fix_faces_v6.py, recolor_v6.py)와 같은 기준.
- 머리: 인물 상자 안에서 머리색 조건에 맞는 픽셀을 게임 스탠딩의 머리 팔레트 중 밝기가 가장 가까운 색으로 바꾼다
  (하루: 무채색 검정 → 남흑, 가을: 라벤더 → 회보라. 여름은 이미 주황빛 갈색이라 두지 않음)
- 눈: 하루는 파란 홍채를 스탠딩 파랑으로 + 노란 별(하루만), 가을은 보라빛 회색, 여름은 별 없이 그대로
- 코끝의 흰 광택 점은 피부색으로
사용: python art/cg/fix_cg_v1.py  (records/cg/v1/out/*_st.png → *_fix.png)
"""
import os, sys
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "art", "title"))
from fix_faces_v6 import HARU, GAE, STAR, SPARK, ramp
O = os.path.join(ROOT, "records", "cg", "v1", "out")
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
HAIR = {"haru": [hx(c) for c in "11141f 171d39 1a2438 2a3a55 3f4b68 46607f".split()],
        "gaeul": [hx(c) for c in "4a3f60 5a5071 6d6088 8a7fa3 9789b0 a498b6 bdb4ce ece4f3".split()]}
lum = lambda a: a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114


def hair(a, box, who, exclude=(), dark=72, seed=None):
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1].astype(int)
    r, g, b = sub[..., 0], sub[..., 1], sub[..., 2]
    if who == "haru":   # 무채색 검정 (갈색 나무 그늘·남색 옷은 뺌)
        m = (lum(sub) < dark) & (np.abs(b - r) < 22) & (np.abs(g - r) < 18)
    else:               # 분홍빛 모브(PixelLab이 낸 가을 머리). 피부(r-b 큼)·크림 카디건(b<g)·주황 배경은 빠진다
        m = (r > g + 12) & (b >= g - 6) & (r - b < 48) & (lum(sub) > 30)
    if seed is not None:   # 머리 한 점에서 이어진 덩어리만 (떨어진 부두 그늘 등은 빼기)
        from collections import deque
        keep = np.zeros_like(m); sy, sx = seed[1] - y0, seed[0] - x0
        assert m[sy, sx], ("seed not hair", seed)
        q = deque([(sy, sx)]); keep[sy, sx] = True
        while q:
            y, x = q.popleft()
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                ny, nx = y + dy, x + dx
                if 0 <= ny < m.shape[0] and 0 <= nx < m.shape[1] and m[ny, nx] and not keep[ny, nx]:
                    keep[ny, nx] = True; q.append((ny, nx))
        m = keep
    for ex in exclude:
        ex0, ey0, ex1, ey1 = ex
        m[max(ey0 - y0, 0):max(ey1 - y0, 0), max(ex0 - x0, 0):max(ex1 - x0, 0)] = False
    pal = np.array(HAIR[who]); pl = lum(pal.astype(float))
    idx = np.abs(lum(sub)[..., None] - pl[None, None]).argmin(-1)
    sub[m] = pal[idx[m]]
    a[y0:y1, x0:x1] = sub.astype(np.uint8)
    return int(m.sum())


def iris(a, box, pal, cond):
    """상자 안에서 cond에 맞는 홍채 픽셀을 밝기 순으로 pal에 옮긴다. 별 자리(가운데)를 돌려준다."""
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1].astype(int)
    m = cond(sub[..., 0], sub[..., 1], sub[..., 2])
    if m.sum() == 0:
        return None
    sub8 = sub.astype(np.uint8); ramp(sub8, m, pal); a[y0:y1, x0:x1] = sub8
    ys, xs = np.nonzero(m)
    return int(round(xs.mean())) + x0, int(round(ys.mean())) + y0


def star(a, cx, cy, shape):
    for dy, dx in shape:
        a[cy + dy, cx + dx] = STAR


def nose(a, box):
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1].astype(int)
    hot = (sub[..., 0] > 238) & (sub[..., 1] > 222) & (sub[..., 2] > 200) & (sub[..., 0] - sub[..., 2] < 45)
    skin = (sub[..., 0] > 200) & (sub[..., 0] - sub[..., 2] > 35) & ~hot
    if hot.any() and skin.any():
        sub[hot] = np.median(sub[skin], axis=0).astype(int)
        a[y0:y1, x0:x1] = sub.astype(np.uint8)


BLUE = lambda r, g, b: (b > r + 25) & (b > g - 5)
PURP = lambda r, g, b: (b > g + 25) & (r > g + 10)
SMALL = [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)]

# 상자 좌표는 640×360 기준. 눈 상자는 홍채만 들어가게 작게.
CFG = {
    "haru_cranes": dict(hair=[("haru", (100, 0, 330, 360), [(226, 78, 256, 96), (258, 88, 278, 106)])],
                        eyes=[("haru", (226, 78, 256, 96), SPARK), ("haru", (258, 88, 278, 106), SMALL)]),
    "haru_sea_cry": dict(hair=[("haru", (250, 0, 560, 360), [], 46, (300, 40))],
                         eyes=[("haru", (290, 74, 314, 94), SMALL)]),
    "yeoreum_baton_hand": dict(),
    "gaeul_blackout_hand": dict(hair=[("gaeul", (190, 0, 430, 270), [(285, 104, 320, 124), (338, 104, 372, 124)])],
                                eyes=[("gaeul", (285, 104, 320, 124), None), ("gaeul", (338, 104, 372, 124), None)],
                                nose=[(316, 120, 336, 140)]),
    "gaeul_bookmark_window": dict(hair=[("gaeul", (250, 0, 440, 280), [(306, 86, 332, 106), (354, 74, 376, 94)])],
                                  eyes=[("gaeul_b", (306, 86, 332, 106), None), ("gaeul_b", (354, 74, 376, 94), None)],
                                  nose=[(330, 95, 360, 125)]),
}

if __name__ == "__main__":
    for cid, cfg in CFG.items():
        a = np.array(Image.open(os.path.join(O, cid + "_st.png")).convert("RGB"))
        for who, box, shape in cfg.get("eyes", []):
            if who == "haru":
                c = iris(a, box, HARU, BLUE)
                if c and shape: star(a, *c, shape)
            elif who == "gaeul":
                c = iris(a, box, GAE, PURP)
            else:   # 책갈피 장면: 파랗게 나온 가을 눈을 보라빛 회색으로
                c = iris(a, box, GAE, BLUE)
            print(cid, "eye", who, c)
        for h in cfg.get("hair", []):
            who, box = h[0], h[1]
            print(cid, "hair", who, hair(a, box, who, dark=h[3] if len(h) > 3 else 72, seed=h[4] if len(h) > 4 else None))
        for nb in cfg.get("nose", []):
            nose(a, nb)
        Image.fromarray(a).save(os.path.join(O, cid + "_fix.png"))
