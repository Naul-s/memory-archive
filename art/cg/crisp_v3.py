# -*- coding: utf-8 -*-
"""faithful 변환(원본 얼굴을 지키지만 색이 많아 흐림)을 또렷한 픽셀로 (2026-12-02).
1) 색 수를 N개로 줄임(median cut, 디더링 없음) 2) 네 이웃과 모두 다른 외톨이 픽셀을 이웃 중 가장 많은 색으로.
사용: python art/cg/crisp_v3.py <in> <out> [색 수=40]"""
import sys
from collections import Counter
import numpy as np
from PIL import Image

n = int(sys.argv[3]) if len(sys.argv) > 3 else 40
im = Image.open(sys.argv[1]).convert("RGB")
q = np.array(im.quantize(n, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB"))
H, W, _ = q.shape
key = q[..., 0].astype(int) << 16 | q[..., 1].astype(int) << 8 | q[..., 2]
out = key.copy()
for _ in range(2):
    k = out.copy()
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            nb = (k[y - 1, x], k[y + 1, x], k[y, x - 1], k[y, x + 1])
            if k[y, x] not in nb:
                c, cnt = Counter(nb).most_common(1)[0]
                if cnt >= 2: out[y, x] = c
rgb = np.stack([(out >> 16) & 255, (out >> 8) & 255, out & 255], -1).astype(np.uint8)
lone = (key != out).mean()
print("colors", n, "changed", round(lone * 100, 1), "%")
Image.fromarray(rgb).save(sys.argv[2])
