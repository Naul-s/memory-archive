# -*- coding: utf-8 -*-
"""다시 찍은 사진: 가을이 너무 커 보임 → 가을 쪽 영역을 아래로 D px 내린다 (2026-12-02).
경계(왼쪽 끝 x)는 줄마다 다르다: 머리는 371부터, 하루 어깨 위 손은 362부터, 아래 몸은 376부터.
내려서 생긴 위쪽 빈 줄과 경계 띠는 다음 단계(로컬 WAI 인페인트)로 이어 그린다.
사용: python art/cg/shift_gaeul_photo.py <입력> <출력> <마스크출력(1344×768)> D"""
import sys
import numpy as np
from PIL import Image, ImageDraw


def left_edge(y):
    if y < 120: return 371
    if y < 160: return 362
    return 376


def shift(a, D):
    H, W = a.shape[:2]; out = a.copy()
    for y in range(H - 1, -1, -1):
        sy = y - D
        x0 = left_edge(sy if sy >= 0 else 0)
        if sy >= 0:
            out[y, x0:] = a[sy, x0:]
        else:
            out[y, 371:] = a[0, 371:]   # 위쪽 빈 줄: 임시로 맨 윗줄 복사 (인페인트로 다시 그림)
    # 원래 손 자리 중 내려간 뒤 비게 된 칸(손이 있던 362~371, 원래 줄 120~160 → 지금 줄 120~138)은 그대로 두고 인페인트
    return out


if __name__ == "__main__":
    src, dst, mdst, D = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4])
    a = np.array(Image.open(src).convert("RGB")); o = shift(a, D)
    Image.fromarray(o).save(dst)
    m = Image.new("RGB", (1344, 768), (0, 0, 0)); d = ImageDraw.Draw(m)
    for (x0, y0, x1, y1) in [(352, 104, 398, 228), (366, 0, 480, D + 8)]:
        d.rectangle([x0 * 2.8, y0 * 2.8 + 6, x1 * 2.8, y1 * 2.8 + 6], fill=(255, 255, 255))
    m.save(mdst)
