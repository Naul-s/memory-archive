# -*- coding: utf-8 -*-
"""진 루트 v10 (2026-12-02). 같이 찾자: v9 구도 → WAI 0.5 미연시 그림체 → PixelLab → 하루 머리·얼굴·땋은 머리 위치, 가을 머리·땋은 머리 위치를 조각 인페인트 → tog/tog_v4.png, 반짝이 지움.
 사용자가 고른 그림체(깨어남 v7, 이름 v6)를 그대로 두고 잘못된 곳만 고친다.
- 이름: 손 뻗은 네 곳을 Pro Flash 인페인트(208·224px 조각, 마스크는 아래 끝까지)로 팔 내린 코트로 → name_v10b.png, 여름 앞머리 옆 단색 네모는 80px 조각 인페인트 → name_v10c.png
- 두 장 공통: 여름·가을 눈의 별(십자 반짝이)을 지우고 둥근 하이라이트 하나만, 가을 눈은 스탠딩 보라빛 회색, 하루 눈은 파랑(별은 그대로)
name_v10f.png: 하루 팔을 테두리·밝은 면이 있게 다시(208px), 여름 앞머리 옆 막대(80px), 포니테일 뒤 살색 조각(96px)을 다시 칠함.
name_v11.png: 하루 양팔을 로컬 WAI 인페인트(0.75, s11)로 다시 그려 원본 색으로만 칠해 붙임(`art/cg/repaint_local.py`, PixelLab 0), 가을 코트의 하늘색 테두리 지움.
tog_v5.png: 하루 얼굴을 로컬 WAI 인페인트(0.55, s22)로 주변 그림체에 맞게 다시 그리고 그림 전체 색으로만 칠함, 눈에 노란 별.
사용: python art/cg/fix_cg_v10.py"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v1 import HARU, GAE, STAR, SMALL, ramp, lum

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v10")


def unstar(a, box):
    """box 안 흰 십자 반짝이(별)를 그 눈의 짙은 눈동자색으로 메우고, 왼쪽 위에 2×2 하이라이트 하나만 둔다."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    r, g, b = (s[..., i].astype(int) for i in range(3)); L = lum(s.astype(float))
    m = (L > 190) & (np.abs(r - b) < 60)
    if not m.any(): return 0
    ys, xs = np.nonzero(m); cy, cx = int(ys.mean()), int(xs.mean()); n = int(m.sum())
    sat = (np.maximum(np.maximum(r, g), b) - np.minimum(np.minimum(r, g), b) > 40) & (L > 25) & (L < 120)
    dark = s[sat][L[sat].argmin()] if sat.any() else np.array((60, 30, 20))
    mid = s[sat][np.argsort(L[sat])[len(L[sat]) // 3]] if sat.any() else dark
    s[m] = mid
    s[max(cy - 1, 0):cy + 2, max(cx - 1, 0):cx + 2] = dark
    s[max(cy - 3, 0):max(cy - 1, 0), max(cx - 3, 0):max(cx - 1, 0)] = (255, 250, 240)
    return n


def light_patch(a, box, L0=140):
    """box 안 밝은 조각(여름 머리 뒤에 남은 손 자국)을 옆의 머리·배경색으로 메운다."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    m = lum(s.astype(float)) > L0; n = int(m.sum())
    for _ in range(30):
        if not m.any(): break
        nm = m.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            src = np.roll(np.roll(s, dy, 0), dx, 1); sm = np.roll(np.roll(m, dy, 0), dx, 1)
            take = m & ~sm & nm
            s[take] = src[take]; nm[take] = False
        m = nm
    return n


def flat_block(a, box, color, fill, edge):
    """box 안 color 단색 네모(여름 앞머리 옆)를 머리 중간색으로, 피부와 닿는 오른쪽 끝은 외곽선 색으로."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    m = np.all(s == np.array(color), -1); n = int(m.sum())
    s[m] = fill
    for y in range(s.shape[0]):
        xs = np.nonzero(m[y])[0]
        if len(xs): s[y, xs.max()] = edge
    return n


def specks(a, box, cond):
    """box 안 반짝이 흔적(흰 점·주황 점)을 옆 배경색으로 메운다."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    r, g, b = (s[..., i].astype(int) for i in range(3)); L = lum(s.astype(float))
    m = cond(r, g, b, L); n = int(m.sum())
    for _ in range(20):
        if not m.any(): break
        nm = m.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            src = np.roll(np.roll(s, dy, 0), dx, 1); sm = np.roll(np.roll(m, dy, 0), dx, 1)
            take = m & ~sm & nm
            s[take] = src[take]; nm[take] = False
        m = nm
    return n


WHITE_OR_RED = lambda r, g, b, L: (L > 170) | ((r > 130) & (g < 95) & (r > g + 50))
ORANGE = lambda r, g, b, L: (r > 90) & (r > g + 30) & (r > b + 40)


def flat_gap(a, box, color, keep_below=6):
    """box(두 인물 사이 그늘) 안을 한 가지 어두운 남색으로 고르게 칠한다. 거의 검정인 외곽선(합<keep_below*3)은 둔다."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    m = s.astype(int).sum(-1) >= keep_below * 3
    s[m] = color; return int(m.sum())


def star(a, box):
    """box 안 홍채(파랑) 가운데에 하루의 노란 별(+ 모양 5px)."""
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    r, g, b = (s[..., i].astype(int) for i in range(3))
    m = (b > r + 30) & (b > 90) & (lum(s.astype(float)) < 170)
    if m.sum() < 3: return 0
    ys, xs = np.nonzero(m); cy, cx = int(round(ys.mean())) + y0, int(round(xs.mean())) + x0
    for dy, dx in SMALL: a[cy + dy, cx + dx] = STAR
    return int(m.sum())


def iris(a, box, pal, sat=40):
    x0, y0, x1, y1 = box; s = a[y0:y1, x0:x1]
    r, g, b = (s[..., i].astype(int) for i in range(3)); L = lum(s.astype(float))
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    skin = (r > 190) & (r > b + 30)
    m = (mx - mn > sat) & ~skin & (L > 30) & (L < 190)
    if m.sum() < 2: return 0
    ramp(s, m, pal); return int(m.sum())


JOBS = {
 "true_name": ("name/name_v11.png", lambda a: [specks(a, (298, 186, 318, 270), lambda r, g, b, L: L > 75), specks(a, (300, 205, 318, 250), lambda r, g, b, L: (L > 38) & (b - r < 60)), flat_gap(a, (304, 190, 313, 262), (1, 9, 38)), unstar(a, (51, 115, 61, 123)), unstar(a, (91, 115, 101, 123)),
                                                iris(a, (203, 76, 217, 88), HARU), iris(a, (238, 76, 252, 88), HARU),
                                                iris(a, (356, 83, 371, 88), GAE, sat=50)]),
 "true_together": ("tog/tog_v5.png", lambda a: [star(a, (105, 75, 117, 86)), star(a, (129, 76, 141, 90)), specks(a, (298, 72, 314, 88), WHITE_OR_RED), specks(a, (404, 78, 420, 98), ORANGE),
                                                  iris(a, (369, 72, 381, 79), GAE, sat=20)]),
 "true_wake": ("wake/full.png", lambda a: [unstar(a, (404, 85, 415, 95)), unstar(a, (366, 96, 375, 105)),
                                           iris(a, (111, 92, 128, 105), GAE, sat=60)]),
}
if __name__ == "__main__":
    os.makedirs(os.path.join(V, "out"), exist_ok=True)
    for cid, (src, f) in JOBS.items():
        a = np.array(Image.open(os.path.join(V, src)).convert("RGB"))
        print(cid, f(a)); im = Image.fromarray(a); im.save(os.path.join(V, "out", cid + ".png"))
        im.resize((1440, 810), Image.NEAREST).save(os.path.join(V, "out", cid + "_x3.png"))
