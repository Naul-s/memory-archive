# -*- coding: utf-8 -*-
"""픽셀 그림 다듬기: AI 변환 결과의 '지저분하고 삐죽삐죽한' 느낌을 줄인다 (사용자 피드백 2026-11-29).
원인: 이웃 넷과 모두 다른 외톨이 픽셀이 전체의 약 8%, 비슷한 색이 여럿이라 덩어리가 잘게 쪼개짐.

python art/pipeline/pixtidy.py <입력.png> <출력.png> [--colors 18] [--passes 2] [--protect "#FFE27A,#FFFFFF"]
단계
 1. 색 합치기: Lab 거리로 가장 가까운 두 색을 적은 쪽으로 합치기를 --colors 개가 될 때까지
 2. 외톨이 지우기: 상하좌우 넷과 모두 다른 픽셀을 주변 8칸에서 가장 많은 색으로 (보호색 제외)
 3. 부스러기 지우기: 같은 색이 1~2칸만 이어진 덩어리를 둘레에서 가장 많은 색으로
 투명 픽셀은 건드리지 않는다.
"""
import argparse
import numpy as np
from PIL import Image
from scipy import ndimage


def to_lab(rgb):
    c = rgb / 255.0
    c = np.where(c > 0.04045, ((c + 0.055) / 1.055) ** 2.4, c / 12.92)
    m = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    xyz = c @ m.T / np.array([0.9505, 1.0, 1.089])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def merge_colors(a, n, protect, max_dist=1e9):
    opaque = a[..., 3] > 0
    px = a[opaque][:, :3]
    cols, inv, cnt = np.unique(px, axis=0, return_inverse=True, return_counts=True)
    cols = cols.astype(float)
    alive = list(range(len(cols)))
    target = {i: i for i in alive}
    lab = to_lab(cols)
    prot = {i for i, c in enumerate(cols) if tuple(int(v) for v in c) in protect}
    cnt = cnt.astype(float)
    while len(alive) > n:
        best = None
        for ii, i in enumerate(alive):
            for j in alive[ii + 1:]:
                d = np.linalg.norm(lab[i] - lab[j])
                if best is None or d < best[0]:
                    if i in prot and j in prot:
                        continue
                    best = (d, i, j)
        if best is None or best[0] > max_dist:
            break
        _, i, j = best
        keep, drop = (i, j) if (cnt[i] >= cnt[j] or i in prot) and j not in prot else (j, i)
        cnt[keep] += cnt[drop]
        alive.remove(drop)
        for k, v in target.items():
            if v == drop:
                target[k] = keep
    mapped = np.array([cols[target[k]] for k in range(len(cols))])
    out = a.copy()
    out[opaque, :3] = mapped[inv.ravel()].astype(np.uint8)
    return out


def key(a):
    return (a[..., 0].astype(np.int64) << 24) | (a[..., 1].astype(np.int64) << 16) | (a[..., 2].astype(np.int64) << 8) | a[..., 3]


def majority(k, y, x, h, w, exclude=None):
    vals = []
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            if dy == dx == 0:
                continue
            yy, xx = y + dy, x + dx
            if 0 <= yy < h and 0 <= xx < w and k[yy, xx] != exclude:
                vals.append(k[yy, xx])
    if not vals:
        return None
    u, c = np.unique(vals, return_counts=True)
    return u[c.argmax()]


def unkey(v):
    return [(v >> 24) & 255, (v >> 16) & 255, (v >> 8) & 255, v & 255]


def remove_orphans(a, protect_keys):
    k = key(a)
    h, w = k.shape
    out = a.copy()
    changed = 0
    for y in range(h):
        for x in range(w):
            if a[y, x, 3] == 0 or k[y, x] in protect_keys:
                continue
            c = k[y, x]
            nb = [k[y + dy, x + dx] for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)) if 0 <= y + dy < h and 0 <= x + dx < w]
            if all(v != c for v in nb):
                m = majority(k, y, x, h, w)
                if m is not None and (m & 255) > 0:
                    out[y, x] = unkey(m)
                    changed += 1
    return out, changed


def remove_crumbs(a, protect_keys, max_size=2):
    k = key(a)
    h, w = k.shape
    out = a.copy()
    changed = 0
    for v in np.unique(k):
        if (v & 255) == 0 or v in protect_keys:
            continue
        lab, n = ndimage.label(k == v)
        if n == 0:
            continue
        sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
        for i, s in enumerate(sizes, 1):
            if s > max_size:
                continue
            ys, xs = np.where(lab == i)
            ring = []
            for y, x in zip(ys, xs):
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        yy, xx = y + dy, x + dx
                        if 0 <= yy < h and 0 <= xx < w and lab[yy, xx] != i and (k[yy, xx] & 255) > 0:
                            ring.append(k[yy, xx])
            if ring:
                u, c = np.unique(ring, return_counts=True)
                for y, x in zip(ys, xs):
                    out[y, x] = unkey(u[c.argmax()])
                changed += len(ys)
    return out, changed


def tidy(a, colors=18, passes=2, protect=(), max_dist=1e9):
    protect = {tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in protect}
    a = merge_colors(a, colors, protect, max_dist)
    pk = {(r << 24) | (g << 16) | (b << 8) | 255 for (r, g, b) in protect}
    log = []
    for _ in range(passes):
        a, n1 = remove_orphans(a, pk)
        a, n2 = remove_crumbs(a, pk)
        log.append((n1, n2))
    return a, log


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out")
    ap.add_argument("--colors", type=int, default=18)
    ap.add_argument("--passes", type=int, default=2)
    ap.add_argument("--protect", default="#FFE27A")
    ap.add_argument("--max-dist", type=float, default=9.0, help="이보다 먼 색은 합치지 않음 (Lab)")
    a = ap.parse_args()
    img = np.array(Image.open(a.src).convert("RGBA"))
    out, log = tidy(img, a.colors, a.passes, [p.strip() for p in a.protect.split(",") if p.strip()], a.max_dist)
    Image.fromarray(out).save(a.out)
    print(a.out, "colors", len(np.unique(key(out))), "changes", log)
