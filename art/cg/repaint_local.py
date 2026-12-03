# -*- coding: utf-8 -*-
"""픽셀 CG의 일부를 로컬 WAI 인페인트로 다시 그린 뒤 픽셀로 되돌려 붙인다 (PixelLab 크레딧 0).
1) 원본 480×270을 1344×756(+위아래 6px)로 키운 그림과 마스크로 WAI 인페인트 (gen.py "mask")
2) 결과를 480×270으로 줄임(BOX) → 원본에서 마스크 둘레에 실제로 쓰인 색으로만 칠함(가장 가까운 색)
3) 마스크 칸만 원본에 붙임
사용: python art/cg/repaint_local.py <원본.png> <WAI결과.png> <출력.png> x0,y0,x1,y1 [x0,y0,x1,y1 ...]"""
import sys
import numpy as np
from PIL import Image


def palette_from(a, rects, pad=24):
    H, W = a.shape[:2]; keep = np.zeros((H, W), bool); hole = np.zeros((H, W), bool)
    for x0, y0, x1, y1 in rects:
        keep[max(y0 - pad, 0):min(y1 + pad, H), max(x0 - pad, 0):min(x1 + pad, W)] = True
        hole[y0:y1, x0:x1] = True
    cols = a[keep & ~hole].reshape(-1, 3)
    u, cnt = np.unique(cols, axis=0, return_counts=True)
    return u[cnt >= 2]


def repaint(src, wai, rects, whole_palette=False):
    a = np.array(Image.open(src).convert("RGB"))
    w = Image.open(wai).convert("RGB")
    w = w.crop((0, 6, 1344, 762)).resize((480, 270), Image.BOX)
    w = np.array(w).astype(int)
    if whole_palette:   # 얼굴처럼 둘레에 없는 색(피부·볼·눈)이 필요할 때: 그림 전체에서 쓰인 색
        u, cnt = np.unique(a.reshape(-1, 3), axis=0, return_counts=True); pal = u[cnt >= 3].astype(int)
    else:
        pal = palette_from(a, rects).astype(int)
    out = a.copy()
    for x0, y0, x1, y1 in rects:
        patch = w[y0:y1, x0:x1].reshape(-1, 3)
        d = ((patch[:, None, :] - pal[None, :, :]) ** 2).sum(-1)
        out[y0:y1, x0:x1] = pal[d.argmin(1)].reshape(y1 - y0, x1 - x0, 3)
    return out


if __name__ == "__main__":
    src, wai, dst = sys.argv[1:4]
    rects = [tuple(int(v) for v in r.split(",")) for r in sys.argv[4:]]
    Image.fromarray(repaint(src, wai, rects).astype(np.uint8)).save(dst)
