"""PixelLab 변환 결과 정리 (머리카락 위주).

python art/pipeline/pixclean.py <입력.png> <출력.png> [--bg flood|key|none] [--palette 08] [--min-strand 5]

0. 배경 지우기: flood(모서리 색과 가까운, 가장자리에 이어진 영역) 또는 key(지정 색과 정확히 같은 픽셀)
   팔레트 옮기기(--palette 08): 08 문서 하루 팔레트로 Lab 최근접 매핑 (배경을 지운 뒤에 해야 크림색 배경이 피부색으로 바뀌지 않음)
1. (key 모드) 키 배경을 투명으로
2. 본체에서 떨어진 작은 조각 지우기
3. 머리 속 흰 점(주변 8칸 중 6칸 이상이 머리색인 밝은 외톨이 픽셀)을 머리색으로. 눈 하이라이트는 홍채색이 이웃에 있으면 건드리지 않음
   머리 가장자리 흰 테두리(투명과 맞닿고 이웃 60% 이상이 머리색인 밝은 픽셀)는 투명으로
4. 실루엣의 1픽셀 홈(투명 구멍)을 메움
5. 짧은 1px 머리 가닥 조각(2×2로 덮이지 않는 머리 픽셀 덩어리, min-strand 미만)을 주변색으로 바꿈
   - 바깥 실루엣에 붙은 것은 투명으로, 몸 위에 걸친 것은 주변 옷·피부색으로
   - 길게 이어진 가닥(min-strand 이상)은 그림의 일부로 남김
"""
import argparse
import numpy as np
from PIL import Image
from scipy import ndimage

HAIR = ["#8FA2C2", "#3F4B68", "#2B3350", "#1C2138", "#11141F"]
IRIS = ["#B4CCE0", "#7895B4", "#46607F", "#2A3A55"]
LIGHT = ["#FFFFFF", "#F5F7FB", "#D6DDE9"]
N8 = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]


def hexset(cs):
    return {tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in cs}


def in_set(rgb, cs):
    m = np.zeros(rgb.shape[:2], bool)
    for c in hexset(cs):
        m |= (rgb == c).all(2)
    return m


def neighbors(a, y, x):
    H, W = a.shape[:2]
    return [a[y + dy, x + dx] for dy, dx in N8 if 0 <= y + dy < H and 0 <= x + dx < W]


def mode_color(rgba, y, x, exclude):
    """이웃 중 exclude가 아닌 불투명 픽셀의 최빈색. 없으면 None."""
    H, W = rgba.shape[:2]
    cand = []
    for dy, dx in N8:
        yy, xx = y + dy, x + dx
        if 0 <= yy < H and 0 <= xx < W and rgba[yy, xx, 3] and not exclude[yy, xx]:
            cand.append(tuple(rgba[yy, xx]))
    if not cand:
        return None
    vals, counts = np.unique(np.array(cand), axis=0, return_counts=True)
    return vals[counts.argmax()]


HARU_08 = ["#FFFFFF", "#FFF3E9", "#FBDDCB", "#EFBFA8", "#D79C88", "#A6665A", "#F4A59C", "#8FA2C2", "#3F4B68",
           "#2B3350", "#1C2138", "#11141F", "#B4CCE0", "#7895B4", "#46607F", "#2A3A55", "#1A2438", "#F5F7FB",
           "#D6DDE9", "#AAB5CA", "#6E7A94", "#2F3B67", "#232C51", "#171D39", "#93D2EF", "#62ABD7", "#3F80B1"]


def to_lab(rgb):
    c = rgb.astype(float) / 255
    c = np.where(c > 0.04045, ((c + 0.055) / 1.055) ** 2.4, c / 12.92)
    xyz = c @ np.array([[0.4124, 0.2126, 0.0193], [0.3576, 0.7152, 0.1192], [0.1805, 0.0722, 0.9505]])
    xyz /= np.array([0.9505, 1.0, 1.089])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def palette_map(rgba, pal_hex, white=None):
    """white: 원래 배경색. 변환 결과가 크림색 등으로 치우쳐 있으면 배경이 흰색이 되도록 채널별로 맞춘 뒤 매핑."""
    pal = np.array(sorted(hexset(pal_hex)))
    rgb = rgba[..., :3].astype(float)
    if white is not None:
        gain = np.clip(255.0 / np.maximum(np.asarray(white, float), 1), 1.0, 1.2)
        rgb = np.clip(rgb * gain, 0, 255)
    lab = to_lab(rgb)
    pl = to_lab(pal)
    d = ((lab[..., None, :] - pl[None, None]) ** 2).sum(-1)
    out = rgba.copy()
    out[..., :3] = pal[d.argmin(-1)]
    return out


HAIR_SHIFT = {"#11141F": "#1C2138", "#1C2138": "#2B3350", "#2B3350": "#3F4B68"}


def hair_ramp(orig, mapped, min_size=200):
    """머리 덩어리를 08 푸른 흑발 램프에 맞춘다.
    변환 결과의 머리는 거의 검정(선색 #11141F)이라 평평해 보임 → 덩어리 안쪽 톤을 램프에서 한 단계씩 밝게 올리고
    (선→암, 암→중, 중→명) 바깥 가장자리 1픽셀만 선색으로 남김. 가닥 구분선의 명암 차이는 그대로 유지된다.
    (밝기 순서대로 5톤에 나누는 방식은 잡음 같은 점무늬가 생겨 버림, 안쪽을 한 톤으로 덮는 방식은 가닥 구분이 사라져 버림)"""
    out = mapped.copy()
    rgb = mapped[..., :3]
    dark = in_set(rgb, ["#11141F", "#1C2138", "#2B3350", "#3F4B68", "#8FA2C2"]) & (mapped[..., 3] > 0)
    lab, n = ndimage.label(dark, structure=np.ones((3, 3)))
    if not n:
        return out
    sizes = ndimage.sum(dark, lab, range(1, n + 1))
    hair = np.isin(lab, np.where(sizes >= min_size)[0] + 1)
    inner = ndimage.binary_erosion(hair, structure=np.ones((3, 3)))
    # 외톨이 톤 정리: 머리 안쪽에서 이웃 8칸 중 같은 색이 1칸 이하인 픽셀은 이웃 최빈색으로 (잔점 방지)
    for _ in range(2):
        rgb = out[..., :3]
        changed = 0
        for y, x in zip(*np.where(inner)):
            c = rgb[y, x]
            nb = rgb[y - 1:y + 2, x - 1:x + 2].reshape(-1, 3)
            same = (nb == c).all(1).sum() - 1
            if same <= 1:
                vals, cnt = np.unique(nb, axis=0, return_counts=True)
                out[y, x, :3] = vals[cnt.argmax()]
                changed += 1
        if not changed:
            break
    rgb = out[..., :3].copy()
    for src, dst in HAIR_SHIFT.items():
        m = in_set(rgb, [src]) & inner
        out[m, :3] = tuple(int(dst[i:i + 2], 16) for i in (1, 3, 5))
    return out


def flood_bg(rgba, tol=24):
    rgba = rgba.copy()
    rgb = rgba[..., :3].astype(int)
    # image_to_pixelart는 가장자리에 1px 검은 테두리를 두르는 경우가 있음 → 테두리 지우고 안쪽에서 배경색을 잼
    ring = np.concatenate([rgb[0], rgb[:, 0], rgb[:, -1]])
    vals, cnt = np.unique(ring, axis=0, return_counts=True)
    framed = cnt.max() / len(ring) > 0.8 and vals[cnt.argmax()].sum() < 60 and rgb[2, 2].sum() > 300
    if framed:
        rgba[0, :, 3] = 0; rgba[:, 0, 3] = 0; rgba[:, -1, 3] = 0; rgba[-1, :, 3] = 0
        rgb = rgb.copy(); rgb[0] = rgb[1]; rgb[:, 0] = rgb[:, 1]; rgb[:, -1] = rgb[:, -2]
    corner = np.median(np.array([rgb[1, 1], rgb[1, -2], rgb[1, rgb.shape[1] // 2], rgb[rgb.shape[0] // 3, 1], rgb[rgb.shape[0] // 3, -2]]), axis=0)
    near = np.abs(rgb - corner).sum(2) <= tol
    lab, _ = ndimage.label(near)
    border = set(np.unique(np.concatenate([lab[0], lab[:, 0], lab[:, -1]]))) - {0}  # 아래 가장자리는 몸통이라 제외
    bg = np.isin(lab, list(border))
    if corner @ np.array([0.299, 0.587, 0.114]) < 60:
        # Pro Flash가 배경을 머리 선색(#11141F)으로 칠한 경우: 배경을 지우면 머리 바깥선도 같이 지워지므로
        # 남은 인물에 상하좌우로 맞닿은 1픽셀 테두리를 선으로 되살림
        keep = ~bg & (rgba[..., 3] > 0)
        ring = bg & ndimage.binary_dilation(keep, structure=np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]]))
        bg &= ~ring
    rgba[bg, 3] = 0
    return rgba, int(bg.sum()), corner


def clean(rgba, key=(0, 255, 0), min_strand=5, bg="key", palette=None, ramp=False):
    rgba = rgba.copy()
    log = {}
    white = None
    if bg == "flood":
        rgba, log["bg"], white = flood_bg(rgba)
        log["bg_color"] = [int(v) for v in white]
    elif bg == "key":
        k = (rgba[..., :3] == key).all(2)
        rgba[k, 3] = 0
        log["bg"] = int(k.sum())
    if palette:
        orig = rgba.copy()
        rgba = palette_map(rgba, palette, white)
        if ramp:
            rgba = hair_ramp(orig, rgba)
    rgb = rgba[..., :3]
    # 2. 떨어진 조각
    op = rgba[..., 3] > 0
    lab, n = ndimage.label(op, structure=np.ones((3, 3)))
    if n > 1:
        sizes = ndimage.sum(op, lab, range(1, n + 1))
        big = np.argmax(sizes) + 1
        drop = (lab != big) & (lab > 0)  # 본체가 아닌 조각은 크기와 상관없이 지움 (배경의 반짝이 기호 등)
        rgba[drop, 3] = 0
        log["detached"] = int(drop.sum())
    # 3. 머리 속 흰 점
    op = rgba[..., 3] > 0
    hair = in_set(rgb, HAIR) & op
    iris = in_set(rgb, IRIS) & op
    light = in_set(rgb, LIGHT) & op
    hair_n = ndimage.convolve(hair.astype(int), np.ones((3, 3), int), mode="constant") - hair
    iris_n = ndimage.convolve(iris.astype(int), np.ones((3, 3), int), mode="constant")
    light_n = ndimage.convolve(light.astype(int), np.ones((3, 3), int), mode="constant") - light
    speck = light & (hair_n >= 6) & (iris_n == 0) & (light_n <= 1)
    for y, x in zip(*np.where(speck)):
        c = mode_color(rgba, y, x, ~hair)
        if c is not None:
            rgba[y, x] = c
    log["specks"] = int(speck.sum())
    # 3-2. 머리 가장자리 흰 테두리: 투명과 맞닿은 밝은 픽셀인데 나머지 이웃이 대부분 머리색이면 투명으로 (셔츠 가장자리는 이웃이 셔츠색이라 남음)
    fringe_n = 0
    for _ in range(2):
        rgb = rgba[..., :3]
        op = rgba[..., 3] > 0
        hair = in_set(rgb, HAIR) & op
        light = in_set(rgb, LIGHT) & op
        tn = ndimage.convolve((~op).astype(int), np.array([[0, 1, 0], [1, 0, 1], [0, 1, 0]]), mode="constant", cval=1)
        on = ndimage.convolve(op.astype(int), np.ones((3, 3), int), mode="constant") - op
        hn = ndimage.convolve(hair.astype(int), np.ones((3, 3), int), mode="constant")
        fr = light & (tn >= 1) & (hn * 10 >= on * 6)
        if not fr.any():
            break
        rgba[fr, 3] = 0
        fringe_n += int(fr.sum())
    log["edge_fringe"] = fringe_n
    # 3-3. 가닥 사이 흰 줄: 좌우(또는 상하) 양쪽이 머리색인 밝은 픽셀 = 가닥 사이로 비친 배경 → 이웃 머리색으로
    #      눈 하이라이트(홍채색 이웃)와 칼라 흰 줄(칼라 남색 이웃)은 이웃 색이 달라 걸리지 않음
    gap_n = 0
    hair_dark = HAIR + ["#171D39"]
    for _ in range(3):
        rgb = rgba[..., :3]
        op = rgba[..., 3] > 0
        hd = in_set(rgb, hair_dark) & op
        light = in_set(rgb, LIGHT) & op
        iris_n = ndimage.convolve((in_set(rgb, IRIS) & op).astype(int), np.ones((3, 3), int), mode="constant")
        lr = np.zeros_like(hd); ud = np.zeros_like(hd)
        lr[:, 1:-1] = hd[:, :-2] & hd[:, 2:]
        ud[1:-1, :] = hd[:-2, :] & hd[2:, :]
        gap = light & (lr | ud) & (iris_n == 0)
        if not gap.any():
            break
        for y, x in zip(*np.where(gap)):
            c = mode_color(rgba, y, x, ~hd)
            if c is not None:
                rgba[y, x] = c
        gap_n += int(gap.sum())
    log["strand_gaps"] = gap_n
    # 4. 실루엣 1픽셀 홈: 투명인데 상하좌우 중 3칸 이상 불투명
    op = rgba[..., 3] > 0
    n4 = ndimage.convolve(op.astype(int), np.array([[0, 1, 0], [1, 0, 1], [0, 1, 0]]), mode="constant")
    notch = ~op & (n4 >= 3)
    for y, x in zip(*np.where(notch)):
        c = mode_color(rgba, y, x, np.zeros_like(op))
        if c is not None:
            rgba[y, x] = c
    log["notches"] = int(notch.sum())
    # 5. 짧은 1px 머리 가닥 조각
    rgb = rgba[..., :3]
    op = rgba[..., 3] > 0
    hair = in_set(rgb, HAIR) & op
    thick = ndimage.binary_dilation(ndimage.binary_erosion(hair, structure=np.ones((2, 2))), structure=np.ones((2, 2)))
    thin = hair & ~thick
    lab, n = ndimage.label(thin, structure=np.ones((3, 3)))
    removed = 0
    if n:
        sizes = ndimage.sum(thin, lab, range(1, n + 1))
        for i in np.where(sizes < min_strand)[0] + 1:
            ys, xs = np.where(lab == i)
            # 굵은 머리 덩어리에 붙은 끝(뾰족한 끝)은 남김: 조각이 굵은 머리와 닿으면 건너뜀
            touch = ndimage.binary_dilation(lab == i, structure=np.ones((3, 3))) & thick
            if touch.any():
                continue
            for y, x in zip(ys, xs):
                nb = neighbors(rgba[..., 3], y, x)
                if sum(1 for v in nb if v == 0) >= 4:
                    rgba[y, x, 3] = 0
                else:
                    c = mode_color(rgba, y, x, hair)
                    if c is not None:
                        rgba[y, x] = c
                removed += 1
    log["short_strands_px"] = removed
    return rgba, log


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out")
    ap.add_argument("--key", default="00FF00")
    ap.add_argument("--min-strand", type=int, default=5)
    ap.add_argument("--bg", default="key", choices=["key", "flood", "none"])
    ap.add_argument("--palette", default=None, choices=[None, "08"])
    ap.add_argument("--hair-ramp", action="store_true", help="머리를 08 머리 램프 5톤으로 다시 나눔 (--palette와 함께)")
    a = ap.parse_args()
    key = tuple(int(a.key[i:i + 2], 16) for i in (0, 2, 4))
    rgba = np.asarray(Image.open(a.src).convert("RGBA"))
    out, log = clean(rgba, key, a.min_strand, a.bg, HARU_08 if a.palette == "08" else None, a.hair_ramp)
    # 투명 픽셀의 색은 0으로 (팔레트 검사에 섞이지 않게)
    out[out[..., 3] == 0] = 0
    Image.fromarray(out, "RGBA").save(a.out)
    print(a.src, log)


if __name__ == "__main__":
    main()
