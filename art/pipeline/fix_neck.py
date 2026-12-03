# -*- coding: utf-8 -*-
"""여름 목 손질 (2026-11-30). 원본 변환본에서 턱 밑 목에 검붉은 점들이 끼어 띠처럼 지저분했다.
목 상자 안에서 '피부와 이어진 검붉은 점'을 찾아 목 그림자 색으로 칠하고, 목 피부를 두 톤(턱 밑 그림자, 아래쪽 밝은 목)으로 고른다.
옷(교복 리본 등)의 검붉은 색은 피부와 이어지지 않으므로 건드리지 않는다.
python art/pipeline/fix_neck.py <입력.png> <출력.png>   (원본 1배 그림 기준 좌표)
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

BOX = (49, 62, 44, 63)          # y0, y1, x0, x1 (원본 96×148 기준)
SHADOW = (0xDD, 0xA8, 0x85)     # 턱 밑 그림자 (팔레트에 있는 색)
NECK = (0xE7, 0xAB, 0x81)       # 아래쪽 목


def is_skin(c):
    r, g, b = int(c[0]), int(c[1]), int(c[2])
    return r > 200 and g > 140 and b > 100 and r - b > 30 and r >= g


def is_maroon(c):
    r, g, b = int(c[0]), int(c[1]), int(c[2])
    return 0x48 <= r <= 0xA0 and g < 0x45 and 0x20 <= b <= 0x60 and r > b


def fix(a):
    a = a.copy()
    y0, y1, x0, x1 = BOX
    sub = a[y0:y1, x0:x1]
    al = sub[..., 3] > 0
    skin = np.array([[al[y, x] and is_skin(sub[y, x]) for x in range(sub.shape[1])] for y in range(sub.shape[0])])
    mar = np.array([[al[y, x] and is_maroon(sub[y, x]) for x in range(sub.shape[1])] for y in range(sub.shape[0])])
    # 얼굴의 밝은 피부(턱)는 빼고, 목에 해당하는 피부+검붉은 덩어리만
    light = np.array([[al[y, x] and sub[y, x, 0] > 0xF5 and sub[y, x, 1] > 0xD8 for x in range(sub.shape[1])] for y in range(sub.shape[0])])
    neck = (skin & ~light) | mar
    lab, n = ndimage.label(neck, structure=np.ones((3, 3)))
    keep = np.zeros_like(neck)
    for i in range(1, n + 1):
        m = lab == i
        if (m & skin & ~light).any():
            keep |= m
    if not keep.any():
        return a, 0
    # 턱 밑 그림자: 목 덩어리의 위쪽 3줄, 그 아래는 밝은 목
    ys = np.where(keep.any(1))[0]
    top = ys.min()
    changed = 0
    for y, x in zip(*np.where(keep)):
        col = SHADOW if y - top < 3 else NECK
        if tuple(sub[y, x, :3]) != col:
            sub[y, x, :3] = col; changed += 1
    return a, changed


if __name__ == "__main__":
    a = np.array(Image.open(sys.argv[1]).convert("RGBA"))
    b, n = fix(a)
    Image.fromarray(b).save(sys.argv[2])
    print(n, "px")
