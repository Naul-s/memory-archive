"""PixelLab Pro Flash에 넣기 전 원본 일러스트 전처리.

python art/pipeline/prep_pixellab.py <원본.png> <출력.png> [--visible-h 150] [--no-clump]

문제와 대응 (09 문서 8-5절)
  1. 머리가 그림 가장자리에 닿아 잘림   → 인물 bbox 둘레에 여백, 아래는 화면 밖 몫까지 더 포함
  2. 가닥 사이 흰 배경이 흰 점으로 남음  → 가는 틈은 머리색으로 메우고, 넓은 틈은 배경(흰색)으로 통일
  4. 1픽셀보다 가는 잔머리가 끊긴 점선   → 실루엣을 닫힘(가닥 사이 틈 메우기) + 열림(가는 가닥 지우기)으로 덩어리화.
                                          메운 자리는 가장 가까운 인물 픽셀 색으로 채움
  5. 출력 크기를 못 정함                 → Pro Flash는 원본 약 8.3px를 1픽셀로 봄. 정수리~허리가 visible-h 픽셀이 되도록 원본을 미리 확대·축소
"""
import argparse, pathlib
import numpy as np
from PIL import Image
from scipy import ndimage

KEY = (255, 255, 255)  # 초록 키(#00FF00)는 Pro Flash가 무시하고 어두운 색으로 칠해서 버림 (8-5절)
SRC_PER_PX = 8.3     # 시험에서 잰 Pro Flash 축소 비율 (원본 px / 출력 px)
FRAME = 300 / 215    # 안 A와 같은 구도: 정수리~허리 높이 = bbox 폭 × 300/215 (d1_galge_s11 기준)


def fg_mask(rgb, tol=30, thin_r=5):
    """배경과 '가닥 사이로 보이는 배경'을 가른다.

    반환: (fg, fill) — fg는 인물, fill은 머리색으로 메울 가는 틈(가닥 사이 1픽셀 이하 틈)
    1. 모서리 색과 가깝거나 거의 흰색인 밝은 픽셀 중 가장자리에 이어진 것 = 배경
    2. 인물에 둘러싸인 밝은 조각 중 배경과 같은 색이 대부분인 것 = 가닥 사이로 보이는 배경
       - 가늘면(최대 반폭 ≤ thin_r) 머리로 메움, 넓으면 배경으로 비움
       - 원본 배경이 셔츠와 같은 순백이면 구분이 어려움 → 원본은 회색 등 단색 배경으로 생성하는 것이 좋음
    """
    rgb = rgb.astype(int)
    h, w = rgb.shape[:2]
    k = max(4, min(h, w) // 60)
    corner = np.median(np.concatenate([rgb[:k, :k].reshape(-1, 3), rgb[:k, -k:].reshape(-1, 3)]), axis=0)
    light = (np.abs(rgb - corner).sum(2) <= tol) | ((rgb.min(2) > 225) & (rgb.max(2) - rgb.min(2) < 12))
    lab, _ = ndimage.label(light)
    border = set(np.unique(np.concatenate([lab[0], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border))

    # 가닥 사이 틈 = 배경색과 똑같은 색(±3)이 대부분인 밝은 조각.
    # 배경이 순백이면 셔츠 흰색도 255라 더 엄격하게 본다 (시험값: 틈 0.94~0.96, 셔츠 0.43~0.86 / 회색 배경: 틈 0.36~0.59, 셔츠 0.00~0.01)
    exact = np.abs(rgb - corner).max(2) <= 3
    need = 0.9 if corner.min() >= 250 else 0.3
    enc = light & ~bg
    # 셔츠 흰색과 틈이 좁은 다리로 이어져 한 덩어리가 되지 않도록, 깎아서 나눈 뒤 원래 픽셀을 가까운 덩어리에 돌려줌
    core = ndimage.binary_erosion(enc, iterations=3)
    lab_c, n2 = ndimage.label(core)
    _, (iy, ix) = ndimage.distance_transform_edt(lab_c == 0, return_indices=True)
    lab2 = np.where(enc, lab_c[iy, ix], 0)
    dt = ndimage.distance_transform_edt(enc)
    fill = np.zeros_like(bg)
    gap_bg = np.zeros_like(bg)
    if n2:
        idx = np.arange(1, n2 + 1)
        match = ndimage.mean(exact, lab2, idx)
        width = ndimage.maximum(dt, lab2, idx)
        gap_ids = idx[match >= need]
        thin_ids = gap_ids[width[gap_ids - 1] <= thin_r]
        fill = np.isin(lab2, thin_ids)
        gap_bg = np.isin(lab2, gap_ids) & ~fill
    # 깎았을 때 통째로 사라진 아주 가는 배경색 조각은 머리로 메움
    fill |= enc & (lab2 == 0) & exact
    # 번짐 테두리: 지운 배경·틈 바로 옆(2px)의 밝은 무채색 픽셀은 흰 점이 되므로 같이 처리
    lum = rgb @ np.array([0.299, 0.587, 0.114])
    pale = (lum > 170) & (rgb.max(2) - rgb.min(2) < 25) & ~bg & ~gap_bg & ~fill
    near_fill = ndimage.binary_dilation(fill, iterations=2)
    near_bg = ndimage.binary_dilation(bg | gap_bg, iterations=2)
    fill |= pale & near_fill
    gap_bg |= pale & near_bg & ~near_fill
    fg = ~(bg | gap_bg | fill)
    lab_f, n = ndimage.label(fg)
    if n > 1:
        sizes = ndimage.sum(fg, lab_f, range(1, n + 1))
        fg = lab_f == (np.argmax(sizes) + 1)
    return fg, fill


def disk(r):
    y, x = np.ogrid[-r:r + 1, -r:r + 1]
    return x * x + y * y <= r * r


def clump(mask, close_r, open_r):
    """가닥 사이 좁은 틈을 메우고(닫힘), 출력 1픽셀보다 가는 바깥 삐침을 지운다(열림)."""
    closed = ndimage.binary_closing(mask, structure=disk(close_r)) | mask
    opened = ndimage.binary_opening(closed, structure=disk(open_r))
    # 열림은 바깥 실루엣의 가는 삐침만 지우고, 아래 가장자리(화면 밖)는 건드리지 않게 맨 아래 줄은 되살림
    opened[-open_r * 2:] |= closed[-open_r * 2:]
    # 떨어져 나온 조각은 버리고 가장 큰 덩어리(인물)만 남김
    lab, n = ndimage.label(opened)
    if n > 1:
        sizes = ndimage.sum(opened, lab, range(1, n + 1))
        opened = lab == (np.argmax(sizes) + 1)
    return opened


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out")
    ap.add_argument("--visible-h", type=int, default=150, help="정수리~허리 출력 높이 (아트 픽셀)")
    ap.add_argument("--below", type=float, default=0.15, help="허리 아래로 더 포함할 비율 (화면 밖 몫)")
    ap.add_argument("--pad", type=float, default=0.06, help="좌우·위 여백 (bbox 폭 비율)")
    ap.add_argument("--no-clump", action="store_true")
    ap.add_argument("--bg-color", default="FFFFFF", help="배경색 (기본 흰색)")
    a = ap.parse_args()

    rgb = np.asarray(Image.open(a.src).convert("RGB"))
    fg, fill = fg_mask(rgb)
    ys, xs = np.where(fg)
    x0, x1, y0 = xs.min(), xs.max() + 1, ys.min()
    bw = x1 - x0
    vis = bw * FRAME
    pad = int(bw * a.pad)
    box = (x0 - pad, y0 - pad, x1 + pad, int(y0 + vis * (1 + a.below)))
    H, W = rgb.shape[:2]
    sx0, sy0 = max(box[0], 0), max(box[1], 0)
    sx1, sy1 = min(box[2], W), min(box[3], H)
    dst = (slice(sy0 - box[1], sy1 - box[1]), slice(sx0 - box[0], sx1 - box[0]))
    shape = (box[3] - box[1], box[2] - box[0])
    canvas = np.zeros(shape + (3,), np.uint8); canvas[dst] = rgb[sy0:sy1, sx0:sx1]
    mf = np.zeros(shape, bool); mf[dst] = fg[sy0:sy1, sx0:sx1]
    mg = np.zeros(shape, bool); mg[dst] = fill[sy0:sy1, sx0:sx1]

    # 출력 크기 맞추기: 정수리~허리(vis)가 visible_h × SRC_PER_PX가 되도록
    s = a.visible_h * SRC_PER_PX / vis
    nw, nh = round(shape[1] * s), round(shape[0] * s)
    rs = lambda m: np.asarray(Image.fromarray(m.astype(np.uint8) * 255).resize((nw, nh), Image.BILINEAR)) > 127
    canvas = np.asarray(Image.fromarray(canvas).resize((nw, nh), Image.LANCZOS))
    mf, mg = rs(mf), rs(mg) & ~rs(mf)

    mask = mf | mg
    if not a.no_clump:
        mask = clump(mask, close_r=round(SRC_PER_PX * 0.75), open_r=round(SRC_PER_PX * 0.9))
    # 인물이 아니었던 자리(메운 틈, 닫힘으로 더해진 곳)는 가장 가까운 인물 픽셀 색
    _, (iy, ix) = ndimage.distance_transform_edt(~mf, return_indices=True)
    canvas = np.where(mf[..., None], canvas, canvas[iy, ix])
    out = np.empty_like(canvas)
    out[:] = tuple(int(a.bg_color[i:i + 2], 16) for i in (0, 2, 4))
    out[mask] = canvas[mask]
    pathlib.Path(a.out).parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(out).save(a.out)
    print(f"{pathlib.Path(a.src).name}: {nw}x{nh} (예상 출력 약 {nw / SRC_PER_PX:.0f}x{nh / SRC_PER_PX:.0f}), clump={not a.no_clump}")


if __name__ == "__main__":
    main()
