# -*- coding: utf-8 -*-
"""보리 그림을 1.5배로 키우고(install_chars.rescale), 1.5배에서 깨지는 눈을 손으로 다시 찍는다.
원본: records/chars/bori/installed_v1/*.png (64x48) → game/Assets/Resources/Art/ch/bori/default/*.png
사용: python bori_scale.py"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from install_chars import rescale

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC = os.path.join(ROOT, 'records', 'chars', 'bori', 'installed_v1')
DST = os.path.join(ROOT, 'game', 'Assets', 'Resources', 'Art', 'ch', 'bori', 'default')

C = {'q': (0x41, 0x26, 0x27), 'p': (0xFB, 0xFB, 0xFA), 'A': (0xF1, 0xEB, 0xDD)}
# 눈 모양 (. = 비움: 둘레 털색으로 메움)
EYE4 = ["  qq ",
        " qppq",
        " qpqq",
        " qqqA",
        "  qq "]
EYE5 = [" qqq ",
        "qppqq",
        "qpqqq",
        "qqqqA",
        " qqq "]
# 포즈별: 지울 칸(x0,y0,x1,y1 포함) 목록과 찍을 눈 (그림, x, y)
FIX = {
    'curious': {
        'clear': [(34, 33, 38, 38), (43, 37, 48, 42)],
        'eyes': [(EYE4, 33, 33), (EYE5, 44, 38)],
    },
}

def fix_face(a, spec):
    a = a.copy()
    H, W = a.shape[:2]
    cleared = np.zeros((H, W), bool)
    for x0, y0, x1, y1 in spec['clear']:
        cleared[y0:y1 + 1, x0:x1 + 1] = True
    stamp = {}
    for pat, ex, ey in spec['eyes']:
        for j, row in enumerate(pat):
            for i, ch in enumerate(row):
                if ch != ' ':
                    stamp[(ex + i, ey + j)] = C[ch]
    # 지운 칸 중 눈이 아닌 곳: 둘레(지우지 않은, 어둡지 않은) 칸의 가장 흔한 색으로
    def dark(p): return int(p[0]) + int(p[1]) + int(p[2]) < 260
    todo = [(x, y) for y in range(H) for x in range(W) if cleared[y, x] and (x, y) not in stamp]
    for _ in range(6):
        left = []
        for x, y in todo:
            votes = {}
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    xx, yy = x + dx, y + dy
                    if (dx or dy) and 0 <= xx < W and 0 <= yy < H and not cleared[yy, xx] and (xx, yy) not in stamp:
                        p = tuple(a[yy, xx])
                        if p[3] and not dark(p):
                            votes[p] = votes.get(p, 0) + (2 if dx == 0 or dy == 0 else 1)
            if votes:
                a[y, x] = max(votes, key=votes.get)
            else:
                left.append((x, y))
        for x, y in todo:
            if (x, y) not in left: cleared[y, x] = False
        todo = left
        if not todo: break
    for (x, y), c in stamp.items():
        a[y, x] = (*c, 255)
    return a

def main():
    for f in sorted(os.listdir(SRC)):
        if not f.endswith('.png'): continue
        a = np.array(Image.open(os.path.join(SRC, f)).convert('RGBA'))
        b = rescale(a, 1.5)
        name = f[:-4]
        if name in FIX: b = fix_face(b, FIX[name])
        Image.fromarray(b).save(os.path.join(DST, f))
        print(f, b.shape[1], 'x', b.shape[0])

if __name__ == '__main__':
    main()
