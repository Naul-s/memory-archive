# -*- coding: utf-8 -*-
"""타이틀용 세 사람을 게임 스탠딩과 같은 규칙으로 정리한다 (2026-12-02).
Pro Flash 변환본(records/title/chars_v1/pf/{c}.png)
 → 테두리에서 시작해 배경색과 같은 색을 지움(Pro Flash가 팔레트로 칠한 평평한 회색)
 → install_chars.clean과 같은 정리: 반투명 없애기, (여름만) 1.15배, pixclean2 adopt(얼굴 상자 보호) + 진한 1px 외곽선
 → records/title/chars_v1/clean/{c}.png
"""
import os, sys
from collections import deque
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "art", "pipeline"))
from pixedge import face_box
from pixclean2 import adopt, outline
from install_chars import rescale

V = os.path.join(ROOT, "records", "title", "chars_v1")
SCALE = {"yeoreum": 1.15}   # install_chars와 같게: 여름 얼굴 폭을 다른 둘에 맞춤


def drop_bg(a, tol=14):
    """네 테두리에서 이어진, 테두리 색과 가까운 픽셀을 투명하게."""
    h, w = a.shape[:2]
    rgb = a[..., :3].astype(int)
    border = np.concatenate([rgb[0], rgb[-1], rgb[:, 0], rgb[:, -1]])
    vals, counts = np.unique(border, axis=0, return_counts=True)
    bg = vals[counts.argmax()]
    near = (np.abs(rgb - bg).sum(-1) <= tol)
    seen = np.zeros((h, w), bool)
    q = deque()
    for y in range(h):
        for x in (0, w - 1):
            if near[y, x] and not seen[y, x]: seen[y, x] = True; q.append((y, x))
    for x in range(w):
        for y in (0, h - 1):
            if near[y, x] and not seen[y, x]: seen[y, x] = True; q.append((y, x))
    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and not seen[ny, nx] and near[ny, nx]:
                seen[ny, nx] = True; q.append((ny, nx))
    out = a.copy()
    out[seen] = 0
    return out


def clean(c):
    a = np.array(Image.open(os.path.join(V, "pf", c + ".png")).convert("RGBA"))
    a = drop_bg(a)
    a[..., 3] = np.where(a[..., 3] >= 128, 255, 0)
    a = rescale(a, SCALE.get(c, 1))
    a[a[..., 3] == 0] = 0
    box = face_box(a)
    return outline(adopt(a, box, keep_lines=45))


if __name__ == "__main__":
    os.makedirs(os.path.join(V, "clean"), exist_ok=True)
    for c in ("haru", "yeoreum", "gaeul"):
        im = Image.fromarray(clean(c))
        im.save(os.path.join(V, "clean", c + ".png"))
        print(c, im.size)
