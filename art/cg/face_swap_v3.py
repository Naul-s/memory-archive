# -*- coding: utf-8 -*-
"""하루 CG: 기본 변환(깔끔한 픽셀)에 원본 지키기 변환(faithful 200)의 얼굴만 옮긴다 (2026-12-02).
기본 변환은 얼굴을 다시 그려 귀여움·눈물이 빠지고, faithful은 얼굴은 원본대로지만 전체가 흐리다.
1) 얼굴 상자에서 두 그림이 가장 잘 겹치는 이동(±3px)을 찾고 2) faithful 얼굴을 적은 색(16)으로 줄여 평평하게 한 뒤
3) 얼굴 타원 안에만 붙인다.
사용: python art/cg/face_swap_v3.py <기본> <faithful> <out> cx cy rx ry
"""
import sys
import numpy as np
from PIL import Image

base = np.array(Image.open(sys.argv[1]).convert("RGB")).astype(int)
fai = np.array(Image.open(sys.argv[2]).convert("RGB")).astype(int)
cx, cy, rx, ry = map(float, sys.argv[4:8])
x0, y0, x1, y1 = int(cx - rx - 4), int(cy - ry - 4), int(cx + rx + 5), int(cy + ry + 5)
L = lambda a: a @ np.array([0.299, 0.587, 0.114])
best = None
for dy in range(-3, 4):
    for dx in range(-3, 4):
        d = np.abs(L(base[y0:y1, x0:x1]) - L(fai[y0 + dy:y1 + dy, x0 + dx:x1 + dx])).mean()
        if best is None or d < best[0]: best = (d, dx, dy)
_, dx, dy = best
print("shift", dx, dy, round(best[0], 1))
patch = Image.fromarray(fai[y0 + dy:y1 + dy, x0 + dx:x1 + dx].astype(np.uint8))
patch = np.array(patch.quantize(16, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")).astype(int)
yy, xx = np.mgrid[y0:y1, x0:x1]
m = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 <= 1
out = base.copy()
sub = out[y0:y1, x0:x1]; sub[m] = patch[m]
Image.fromarray(out.astype(np.uint8)).save(sys.argv[3])
