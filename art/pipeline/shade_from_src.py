"""원본 일러스트의 명암을 픽셀 결과에 입히기 (머리 윤기, 볼 홍조).

python art/pipeline/shade_from_src.py <정리된 픽셀.png> <전처리 원본.png> <출력.png>

image_to_pixelart 기본 변환은 크기를 고정할 수 있고 머리 윤곽이 깨끗하지만, 머리가 거의 검정 한 톤이고
볼 홍조가 격자 무늬로 나온다. 원본(전처리한 고해상도 일러스트)을 같은 격자로 줄여 낮은 주파수 명암만 가져와서
  - 머리: 원본 밝기 상위 몇 %를 08 머리 램프의 명·하이라이트로 (정수리 윤기 띠), 바깥 1픽셀은 선색 유지
  - 홍조: 격자 무늬 구역을 원본의 붉은 정도로 다시 칠해 덩어리 하나로
마지막에 3×3 다수결로 외톨이 픽셀을 없앤다. 위치는 ±3픽셀 안에서 원본과 가장 잘 겹치는 곳으로 맞춘다.
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

H = lambda h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))
LINE, DARK, MID, LIGHT, HI = H("#11141F"), H("#1C2138"), H("#2B3350"), H("#3F4B68"), H("#8FA2C2")
HAIR = [LINE, DARK, MID, LIGHT, HI]
SKIN = [H(c) for c in ["#FFF3E9", "#FBDDCB", "#EFBFA8", "#F4A59C"]]
BLUSH, SKIN_BASE = H("#F4A59C"), H("#FBDDCB")


def mask_of(rgb, cols):
    m = np.zeros(rgb.shape[:2], bool)
    for c in cols:
        m |= (rgb == c).all(2)
    return m


def align(src_small, alpha):
    fs = ~(src_small >= 245).all(2)
    best = (-1, 0, 0)
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            r = np.roll(np.roll(fs, dy, 0), dx, 1)
            iou = (r & alpha).sum() / max((r | alpha).sum(), 1)
            best = max(best, (iou, dx, dy))
    return best


def majority(img, region, cols, passes=2):
    """region 안에서 cols 색끼리만, 같은 색 이웃이 1칸 이하인 픽셀을 이웃 최빈색으로."""
    out = img.copy()
    for _ in range(passes):
        rgb = out[..., :3]
        ch = 0
        for y, x in zip(*np.where(region)):
            nb = rgb[max(y - 1, 0):y + 2, max(x - 1, 0):x + 2].reshape(-1, 3)
            if (nb == rgb[y, x]).all(1).sum() - 1 <= 1:
                ok = mask_of(nb[None], cols)[0]
                if ok.any():
                    v, c = np.unique(nb[ok], axis=0, return_counts=True)
                    out[y, x, :3] = v[c.argmax()]; ch += 1
        if not ch:
            break
    return out


def main(pix_path, src_path, out_path, hi=0.04, light=0.14, mid=0.32):
    pix = np.asarray(Image.open(pix_path).convert("RGBA")).copy()
    h, w = pix.shape[:2]
    alpha = pix[..., 3] > 0
    src = np.asarray(Image.open(src_path).convert("RGB").resize((w, h), Image.BOX)).astype(float)
    iou, dx, dy = align(src.astype(int), alpha)
    src = np.roll(np.roll(src, dy, 0), dx, 1)
    lum = ndimage.gaussian_filter(src @ np.array([0.299, 0.587, 0.114]), 0.8)
    red = ndimage.gaussian_filter(src[..., 0] - src[..., 1], 1.0)
    rgb = pix[..., :3]

    # 머리
    hair = mask_of(rgb, HAIR) & alpha
    lab, n = ndimage.label(hair, structure=np.ones((3, 3)))
    sizes = ndimage.sum(hair, lab, range(1, n + 1)) if n else []
    hair = np.isin(lab, np.where(np.asarray(sizes) >= 200)[0] + 1)
    inner = ndimage.binary_erosion(hair, structure=np.ones((3, 3)))
    if inner.any():
        v = lum[inner]
        q_hi, q_li, q_mid = np.quantile(v, [1 - hi, 1 - light, 1 - mid])
        tone = np.where(lum >= q_hi, 4, np.where(lum >= q_li, 3, np.where(lum >= q_mid, 2, 1)))
        pal = {1: DARK, 2: MID, 3: LIGHT, 4: HI}
        for t, c in pal.items():
            pix[inner & (tone == t), :3] = c
        pix = majority(pix, inner, [DARK, MID, LIGHT, HI])

    # 홍조: 얼굴(위쪽 피부 중 가장 큰 덩어리)에서 홍조색 격자 구역을 원본 붉은 정도로 다시 칠함
    rgb = pix[..., :3]
    skin = mask_of(rgb, SKIN) & alpha
    lab, n = ndimage.label(skin)
    if n:
        sizes = ndimage.sum(skin, lab, range(1, n + 1))
        face = lab == (np.argmax(sizes) + 1)
        blush_px = face & mask_of(rgb, [BLUSH, H("#EFBFA8")])
        zone = ndimage.binary_closing(blush_px, structure=np.ones((3, 3))) & face
        if zone.sum() >= 4:
            thr = np.quantile(red[zone], 0.5)
            pix[zone & (red >= thr), :3] = BLUSH
            pix[zone & (red < thr), :3] = SKIN_BASE
            pix = majority(pix, zone, [BLUSH, SKIN_BASE])
    Image.fromarray(pix, "RGBA").save(out_path)
    print(f"{pix_path}: 원본과 겹침 IoU {iou:.2f} (dx {dx}, dy {dy})")


if __name__ == "__main__":
    main(*sys.argv[1:4])
