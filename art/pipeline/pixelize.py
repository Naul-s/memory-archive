"""안 A ④⑤: 고해상도 애니 일러스트 → 허리 위 픽셀 스탠딩 (09 문서).

사용:
  python art/pipeline/pixelize.py <입력.png> <출력폴더> [--h 300] [--colors 28] [--crop 0.0,0.0,1.0,0.72]

단계:
  1. 흰 배경 제거 (모서리에서 번지는 연결 영역만 투명으로)
  2. 자르기: --crop은 인물 bbox 기준 비율 (x0,y0,x1,y1). 기본은 정수리부터 bbox 높이 72%까지(허리 근처)
  3. 팔레트 만들기: 고해상도 상태에서 median cut으로 --colors색 (나중에는 08 문서의 고정 램프로 바꿈)
  4. 축소: 목표 칸마다 원본 블록의 최빈색(투표). 평균을 내지 않아 중간색이 생기지 않음
  5. 정리: 고립 픽셀 제거, 바깥 외곽선을 맞닿은 색의 가장 어두운 팔레트 톤으로 칠함(유색 선)
  6. 저장: 1배(게임용)와 4배 최근접 확대(확인용)
"""
import sys, argparse, pathlib
import numpy as np
from PIL import Image
from scipy import ndimage


def remove_bg(rgb, tol=40, erode=2):
    """모서리 색(흰색·회색 등 단색 배경)과 가까운, 모서리에 이어진 영역을 배경으로 보고 경계 번짐을 깎아 낸다."""
    h, w = rgb.shape[:2]
    k = max(4, min(h, w) // 50)
    corners = np.concatenate([rgb[:k, :k].reshape(-1, 3), rgb[:k, -k:].reshape(-1, 3),
                              rgb[-k:, :k].reshape(-1, 3), rgb[-k:, -k:].reshape(-1, 3)]).astype(float)
    bgc = np.median(corners, axis=0)
    white = np.linalg.norm(rgb.astype(float) - bgc, axis=2) <= tol * 0.6
    lab, _ = ndimage.label(white)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border))
    bg = ndimage.binary_opening(bg, iterations=1)
    fg = ndimage.binary_erosion(~bg, iterations=erode)
    # 가장 큰 덩어리(인물)만 남김
    lab_f, n = ndimage.label(fg)
    if n > 1:
        sizes = ndimage.sum(fg, lab_f, range(1, n + 1))
        fg = lab_f == (np.argmax(sizes) + 1)
    return fg


def bbox(mask):
    ys, xs = np.where(mask)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def block_mode(idx, alpha, out_w, out_h):
    """idx: 팔레트 인덱스(H,W), alpha: 불리언. 칸마다 최빈 인덱스, 칸의 절반 이상이 투명이면 투명(-1)."""
    H, W = idx.shape
    ys = np.linspace(0, H, out_h + 1).astype(int)
    xs = np.linspace(0, W, out_w + 1).astype(int)
    out = np.full((out_h, out_w), -1, dtype=int)
    for j in range(out_h):
        for i in range(out_w):
            a = alpha[ys[j]:ys[j + 1], xs[i]:xs[i + 1]]
            if a.size == 0 or a.mean() < 0.5:
                continue
            v = idx[ys[j]:ys[j + 1], xs[i]:xs[i + 1]][a]
            out[j, i] = np.bincount(v).argmax()
    return out


def peel_white(px, pal, lum_min=232, rounds=4):
    """바깥(투명)에 닿은 거의 흰 칸을 바깥부터 벗겨 낸다.
    머리카락 가닥 사이에 갇힌 흰 배경 조각이 흰 테두리로 남는 것을 막는다.
    옷의 흰 부분은 원본의 외곽선에서 멈추므로 남는다."""
    lum = pal @ np.array([0.299, 0.587, 0.114])
    out = px.copy()
    cross = np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]])
    for _ in range(rounds):
        clear = out < 0
        near = ndimage.binary_dilation(clear, structure=cross) & ~clear
        whiteish = np.zeros_like(clear)
        whiteish[~clear] = lum[out[~clear]] >= lum_min
        kill = near & whiteish
        if not kill.any():
            break
        out[kill] = -1
    # 투명에 둘러싸인 1~2칸짜리 조각 제거
    lab, n = ndimage.label(out >= 0)
    if n:
        sizes = ndimage.sum(out >= 0, lab, range(1, n + 1))
        out[np.isin(lab, np.where(sizes <= 3)[0] + 1)] = -1
    return out


def clean_isolated(px):
    """상하좌우 4칸이 모두 같은 다른 색이면 그 색으로 바꾼다 (고립 픽셀)."""
    h, w = px.shape
    out = px.copy()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            c = px[y, x]
            n = [px[y - 1, x], px[y + 1, x], px[y, x - 1], px[y, x + 1]]
            if all(v == n[0] for v in n) and n[0] != c:
                out[y, x] = n[0]
    return out


def outline(px, pal):
    """투명과 맞닿은 바깥 칸을, 그 색과 색상이 가까운 팔레트 중 가장 어두운 톤으로 바꾼다."""
    lum = pal @ np.array([0.299, 0.587, 0.114])
    solid = px >= 0
    edge = solid & ~ndimage.binary_erosion(solid, structure=np.array([[0, 1, 0], [1, 1, 1], [0, 1, 0]]))
    out = px.copy()
    h, w = px.shape
    for y, x in zip(*np.where(edge)):
        # 기준 색: 바로 안쪽 이웃 중 가장 흔한 색 (가장자리 자신은 번짐일 수 있음)
        nb = [px[yy, xx] for yy, xx in ((y-1, x), (y+1, x), (y, x-1), (y, x+1))
              if 0 <= yy < h and 0 <= xx < w and px[yy, xx] >= 0 and not edge[yy, xx]]
        base = np.bincount(nb).argmax() if nb else px[y, x]
        c = pal[base].astype(float)
        # 색 방향이 비슷하고 더 어두운 후보 중 가장 어두운 것
        d = np.linalg.norm((pal - pal.mean(1, keepdims=True)) - (c - c.mean()), axis=1)
        cand = np.where((d < 60) & (lum <= lum[base]))[0]
        if len(cand):
            out[y, x] = cand[np.argmin(lum[cand])]
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out")
    ap.add_argument("--h", type=int, default=300)
    ap.add_argument("--colors", type=int, default=28)
    ap.add_argument("--crop", default="0,0,1,0.72")
    a = ap.parse_args()

    img = Image.open(a.src).convert("RGB")
    rgb = np.asarray(img)
    fg = remove_bg(rgb)
    x0, y0, x1, y1 = bbox(fg)
    cx0, cy0, cx1, cy1 = [float(v) for v in a.crop.split(",")]
    bw, bh = x1 - x0, y1 - y0
    box = (int(x0 + bw * cx0), int(y0 + bh * cy0), int(x0 + bw * cx1), int(y0 + bh * cy1))
    rgb_c = rgb[box[1]:box[3], box[0]:box[2]]
    fg_c = fg[box[1]:box[3], box[0]:box[2]]

    # 팔레트: 전경 픽셀만으로 median cut
    pim = Image.fromarray(rgb_c).quantize(colors=a.colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    pal = np.array(pim.getpalette()[:a.colors * 3]).reshape(-1, 3)
    idx = np.asarray(pim).astype(int)

    out_h = a.h
    out_w = round(rgb_c.shape[1] * out_h / rgb_c.shape[0])
    px = block_mode(idx, fg_c, out_w, out_h)
    px = peel_white(px, pal)
    px = clean_isolated(px)
    px = outline(px, pal)

    rgba = np.zeros((out_h, out_w, 4), dtype=np.uint8)
    m = px >= 0
    rgba[m, :3] = pal[px[m]]
    rgba[m, 3] = 255
    out = pathlib.Path(a.out); out.mkdir(parents=True, exist_ok=True)
    stem = pathlib.Path(a.src).stem
    im = Image.fromarray(rgba, "RGBA")
    im.save(out / f"{stem}_1x.png")
    im.resize((out_w * 4, out_h * 4), Image.NEAREST).save(out / f"{stem}_4x.png")
    used = len(np.unique(px[m]))
    print(f"{stem}: {out_w}x{out_h}, 색 {used}개, 원본 자르기 {box}, 축소 비율 {rgb_c.shape[0] / out_h:.2f}")


if __name__ == "__main__":
    main()
