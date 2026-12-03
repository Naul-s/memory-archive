# -*- coding: utf-8 -*-
"""타이틀 5차 픽셀판 잇기 (2026-12-02).
image_to_pixelart는 최대 512px까지만 내므로 640x360을 두 조각으로 변환했다.
  A = 원본 x 0~1075 -> 512x360 (세 사람 모두 들어감, 얼굴 정리는 fix_faces_v6.py)
  B = 원본 x 806~1344 -> 256x360 (오른쪽 건물·벚나무. 화면에서는 제목·메뉴 열 아래)
겹치는 x 384~512 구간에서 두 그림 차이가 가장 작은 세로 이음선(동적 계획법)을 찾아 그 선을 따라 잇는다.
사용: python art/title/stitch_v6.py <A.png> <B.png> <출력.png>
"""
import sys
import numpy as np
from PIL import Image

OFF = 384          # B가 시작하는 x (806 * 640 / 1344)
LO, HI = 404, 500  # 이음선이 지나갈 수 있는 구간 (인물은 x 400 왼쪽에서 끝남)

def match_colors(A, B):
    """B의 색을 A에 맞춘다: 겹치는 구간에서 RGB 아핀 변환(3x4)을 최소제곱으로 구해 B의 색마다 적용.
    두 조각을 따로 변환해서 B가 더 진하고 붉게 나왔다. 색 수는 그대로(색 하나가 색 하나로)."""
    a = A[:, OFF:512].reshape(-1, 3).astype(float)
    b = B[:, :512 - OFF].reshape(-1, 3).astype(float)
    X = np.hstack([b, np.ones((len(b), 1))])
    M, *_ = np.linalg.lstsq(X, a, rcond=None)
    res = np.abs(X @ M - a).mean()
    flat = B.reshape(-1, 3).astype(float)
    out = np.clip(np.hstack([flat, np.ones((len(flat), 1))]) @ M, 0, 255).round().astype(np.uint8)
    return out.reshape(B.shape), res

def stitch(A, B):
    B, res = match_colors(A, B)
    print("color fit residual", round(res, 1))
    H = A.shape[0]
    a = A[:, LO:HI].astype(int); b = B[:, LO - OFF:HI - OFF].astype(int)
    cost = np.abs(a - b).sum(-1).astype(float)
    acc = cost.copy(); back = np.zeros_like(cost, dtype=int)
    W = cost.shape[1]
    for y in range(1, H):
        for x in range(W):
            lo, hi = max(0, x - 1), min(W, x + 2)
            k = lo + int(np.argmin(acc[y - 1, lo:hi]))
            acc[y, x] += acc[y - 1, k]; back[y, x] = k
    seam = np.zeros(H, int); seam[-1] = int(np.argmin(acc[-1]))
    for y in range(H - 1, 0, -1):
        seam[y - 1] = back[y, seam[y]]
    # 이음선 근처 남은 색 차이(줄마다)를 B 쪽에 더하되, 이음선에서 오른쪽으로 갈수록 줄인다 (하늘 띠가 보이지 않게)
    seamx = LO + seam
    diff = np.zeros((H, 3))
    for y in range(H):
        x = seamx[y]
        diff[y] = A[y, x - 12:x + 12].astype(float).mean(0) - B[y, x - 12 - OFF:x + 12 - OFF].astype(float).mean(0)   # 같은 자리끼리
    k = np.ones(9) / 9
    diff = np.stack([np.convolve(np.pad(diff[:, c], 4, mode="edge"), k, "valid") for c in range(3)], 1)
    Bf = B.astype(float)
    xs = np.arange(B.shape[1]) + OFF
    for y in range(H):
        fall = np.clip(1 - (xs - seamx[y]) / 120.0, 0, 1)[:, None]
        Bf[y] += np.round(diff[y] * fall / 3) * 3
    B = np.clip(Bf, 0, 255).astype(np.uint8)
    out = np.zeros((H, 640, 3), np.uint8)
    for y in range(H):
        s = LO + seam[y]
        out[y, :s] = A[y, :s]
        out[y, s:] = B[y, s - OFF:]
    return out, seam + LO

if __name__ == "__main__":
    A = np.array(Image.open(sys.argv[1]).convert("RGB"))
    B = np.array(Image.open(sys.argv[2]).convert("RGB"))
    out, seam = stitch(A, B)
    Image.fromarray(out).save(sys.argv[3])
    print(sys.argv[3], "seam x", seam.min(), "~", seam.max())
