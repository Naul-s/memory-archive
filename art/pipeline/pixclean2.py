# -*- coding: utf-8 -*-
"""v1 변환본 정리 (조사 보고서 A안, 2026-11-29). 얼굴은 지키고 나머지를 규칙대로 닦는다.

python art/pipeline/pixclean2.py <배경 지운 입력.png> <출력 폴더> [--name 이름]
단계별 결과를 모두 저장한다 (s1, s2, s3).
 s1 고립 픽셀: 8이웃 가운데 같은 색이 1개 이하인 픽셀을 이웃 최빈색으로 (Adopt Pixels 규칙). 얼굴 상자는 제외. 2번 반복
 s2 외곽선: 실루엣 가장자리(투명과 맞닿은 픽셀)를 그 자리 색을 어둡게 한 값의 팔레트 최근접색으로. 1px 진한 선
 s3 색 정리: Lab 거리 6 이하의 아주 가까운 색을 많이 쓰인 쪽으로 합침 (얼굴 색도 합쳐지나 거리가 작아 모양은 안 바뀜)
지표: 외톨이 비율(상하좌우 넷과 모두 다른 불투명 픽셀 비율), 색 수, 별(노랑) 픽셀 수.
"""
import argparse, os
import numpy as np
from PIL import Image
from scipy import ndimage

import sys
sys.path.insert(0, os.path.dirname(__file__))
from pixedge import face_box, key
from pixtidy import merge_colors, to_lab


def unkey(v):
    return [(v >> 24) & 255, (v >> 16) & 255, (v >> 8) & 255, v & 255]


def isolated_ratio(a):
    rgb = a[..., :3].astype(int)
    al = a[..., 3] > 0
    h, w = al.shape
    n = t = 0
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if not al[y, x]:
                continue
            t += 1
            if all((rgb[y + dy, x + dx] != rgb[y, x]).any() or not al[y + dy, x + dx] for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0))):
                n += 1
    return 100.0 * n / max(t, 1)


def stars(a):
    rgb = a[..., :3].astype(int)
    return int(((rgb[..., 0] > 230) & (rgb[..., 1] > 200) & (rgb[..., 2] < 150) & (a[..., 3] > 0)).sum())


def adopt(a, box, min_same=2, passes=2, keep_lines=0):
    out = a.copy()
    for _ in range(passes):
        k = key(out)
        h, w = k.shape
        nxt = out.copy()
        for y in range(h):
            for x in range(w):
                if out[y, x, 3] == 0:
                    continue
                if box and box[0] <= y <= box[1] and box[2] <= x <= box[3]:
                    continue
                c = k[y, x]
                nb = [k[yy, xx] for yy in range(max(0, y - 1), min(h, y + 2)) for xx in range(max(0, x - 1), min(w, x + 2))
                      if (yy, xx) != (y, x) and (k[yy, xx] & 255) > 0]
                if sum(1 for v in nb if v == c) >= min_same or not nb:
                    continue
                u, cnt = np.unique(nb, return_counts=True)
                m = u[cnt.argmax()]
                if keep_lines:
                    # 선 지키기: 주변 최빈색보다 확 어둡거나(선) 확 밝은(칼라 줄·하이라이트 줄) 픽셀이
                    # 같은 쪽으로 튄 이웃을 하나라도 두고 있으면 지우지 않는다
                    lum = lambda v: 0.3 * ((v >> 24) & 255) + 0.59 * ((v >> 16) & 255) + 0.11 * ((v >> 8) & 255)
                    d = lum(c) - lum(m)
                    if abs(d) > keep_lines:
                        same_side = sum(1 for v in nb if (lum(v) - lum(m)) * d > 0 and abs(lum(v) - lum(m)) > keep_lines * 0.6)
                        if same_side >= 1:
                            continue
                nxt[y, x] = unkey(m)
        out = nxt
    return out


def outline(a, factor=0.45):
    al = a[..., 3] > 0
    edge = al & ~ndimage.binary_erosion(al, structure=np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]]))
    cols = np.unique(a[al][:, :3], axis=0).astype(float)
    lab = to_lab(cols)
    out = a.copy()
    ys, xs = np.where(edge)
    for y, x in zip(ys, xs):
        target = a[y, x, :3].astype(float) * factor
        d = np.linalg.norm(lab - to_lab(target[None])[0], axis=1)
        out[y, x, :3] = cols[d.argmin()].astype(np.uint8)
    return out


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("outdir")
    ap.add_argument("--name", default=None)
    a = ap.parse_args()
    name = a.name or os.path.basename(a.src)[:-4]
    os.makedirs(a.outdir, exist_ok=True)
    img = np.array(Image.open(a.src).convert("RGBA"))
    img[..., 3] = np.where(img[..., 3] >= 128, 255, 0)
    box = face_box(img)
    s1 = adopt(img, box)
    s1b = adopt(img, box, keep_lines=45)
    s2 = outline(s1b)
    for tag, im in (("s0", img), ("s1", s1), ("s1b", s1b), ("s2b", s2)):
        Image.fromarray(im).save(os.path.join(a.outdir, "%s_%s.png" % (name, tag)))
        cols = len(np.unique(key(im)[im[..., 3] > 0]))
        print("%s %s 외톨이 %.1f%% 색 %d 별 %d" % (name, tag, isolated_ratio(im), cols, stars(im)))
