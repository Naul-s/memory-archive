# -*- coding: utf-8 -*-
"""변환 결과의 느낌은 그대로 두고 '삐죽삐죽'한 곳만 고친다 (사용자 피드백 2026-11-29: v1 그림이 좋지만 지저분함).
python art/pipeline/pixedge.py <입력.png> <출력.png> [--outline]
 1. 배경 지우기: 테두리에서 이어진, 테두리 색과 비슷한 영역을 투명으로
 2. 얼굴 지키기: 피부색 덩어리 가운데 가장 큰 것의 상자(조금 넓힘)는 한 픽셀도 바꾸지 않음
 3. 그 밖의 외톨이 픽셀: 상하좌우 넷과 모두 다르면 주변 8칸에서 가장 많은 색으로
 4. 실루엣 다듬기: 한 칸짜리 돌기(투명 이웃이 3개 이상)는 지우고, 한 칸짜리 홈(불투명 이웃이 3개 이상)은 메움
 5. (--outline) 실루엣 바깥 1px을 그 자리 안쪽 색의 가장 어두운 톤으로: 하지 않으면 원래 선을 씀
"""
import argparse
import numpy as np
from PIL import Image
from scipy import ndimage


def remove_bg(a, tol=26):
    rgb = a[..., :3].astype(int)
    h, w = rgb.shape[:2]
    edge = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
    bgc = np.median(edge, axis=0)
    near = np.linalg.norm(rgb - bgc, axis=2) < tol
    lab, _ = ndimage.label(near)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border))
    out = a.copy()
    out[bg, 3] = 0
    return out


def face_box(a):
    rgb = a[..., :3].astype(int)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    skin = (a[..., 3] > 0) & (r > 200) & (g > 160) & (b > 130) & (r - b > 18) & (r >= g)
    h = a.shape[0]
    skin[h // 2:] = False   # 얼굴은 위쪽 절반에
    lab, n = ndimage.label(skin)
    if n == 0:
        return None
    sizes = ndimage.sum(skin, lab, range(1, n + 1))
    ys, xs = np.where(lab == (np.argmax(sizes) + 1))
    y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
    pad = 2
    return max(0, y0 - pad), min(h - 1, y1 + pad), max(0, x0 - pad), min(a.shape[1] - 1, x1 + pad)


def key(a):
    return (a[..., 0].astype(np.int64) << 24) | (a[..., 1].astype(np.int64) << 16) | (a[..., 2].astype(np.int64) << 8) | a[..., 3]


def orphans(a, box):
    k = key(a)
    h, w = k.shape
    out = a.copy()
    n = 0
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if a[y, x, 3] == 0:
                continue
            if box and box[0] <= y <= box[1] and box[2] <= x <= box[3]:
                continue
            c = k[y, x]
            if all(k[y + dy, x + dx] != c for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0))):
                vals = [k[y + dy, x + dx] for dy in (-1, 0, 1) for dx in (-1, 0, 1)
                        if (dy or dx) and (k[y + dy, x + dx] & 255) > 0]
                if vals:
                    u, cnt = np.unique(vals, return_counts=True)
                    v = u[cnt.argmax()]
                    out[y, x] = [(v >> 24) & 255, (v >> 16) & 255, (v >> 8) & 255, 255]
                    n += 1
    return out, n


def silhouette(a):
    alpha = a[..., 3] > 0
    h, w = alpha.shape
    out = a.copy()
    n = 0
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            nb = [alpha[y - 1, x], alpha[y + 1, x], alpha[y, x - 1], alpha[y, x + 1]]
            if alpha[y, x] and sum(nb) <= 1:
                out[y, x, 3] = 0
                n += 1
            elif not alpha[y, x] and sum(nb) >= 3:
                # 홈 메우기: 이웃 불투명 색 중 가장 어두운 것(선 색)
                cand = [a[y + dy, x + dx] for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)) if alpha[y + dy, x + dx]]
                out[y, x] = min(cand, key=lambda p: int(p[0]) + int(p[1]) + int(p[2]))
                n += 1
    return out, n


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out")
    ap.add_argument("--keep-bg", action="store_true")
    ap.add_argument("--mask-from", default=None, help="고해상도 원본(잘라 낸 것). 거기서 인물 실루엣을 구해 투명도로 씀")
    a = ap.parse_args()
    img = np.array(Image.open(a.src).convert("RGBA"))
    if a.mask_from:
        import sys, pathlib
        sys.path.insert(0, str(pathlib.Path(__file__).parent))
        from pixelize import remove_bg as hires_bg
        src = np.asarray(Image.open(a.mask_from).convert("RGB"))
        fg = hires_bg(src)
        fg = fg[..., 3] > 0 if fg.ndim == 3 else fg > 0
        m = np.asarray(Image.fromarray((fg * 255).astype(np.uint8)).resize((img.shape[1], img.shape[0]), Image.BOX)) >= 128
        # 실루엣 안쪽(2칸 깎은 것)은 지키고, 바깥(2칸 넓힌 것 밖)은 무조건 배경. 그 사이는 배경색과 가까운지로 가름
        inner = ndimage.binary_erosion(m, iterations=2)
        outer = ndimage.binary_dilation(m, iterations=2)
        rgb = img[..., :3].astype(int)
        edge = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
        bgc = np.median(edge, axis=0)
        near = (np.linalg.norm(rgb - bgc, axis=2) < 34) & ~inner
        lab, _ = ndimage.label(near | ~outer)
        border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
        bg = np.isin(lab, list(border)) | ~outer
        img[..., 3] = np.where(bg, 0, 255)
    elif not a.keep_bg:
        img = remove_bg(img)
    box = face_box(img)
    img, n1 = orphans(img, box)
    img, n2 = silhouette(img)
    img, n3 = silhouette(img)
    Image.fromarray(img).save(a.out)
    print(a.out, "face", box, "orphans", n1, "edge", n2 + n3)
