# -*- coding: utf-8 -*-
"""진 루트 4장 밑그림 v7 (2026-12-02). v6 실패 원인(얼굴 잘림, 뻗은 손, 붙잡지 않음)을 피한 배치.
머리는 모두 화면 안(위에서 50px 이상), 손은 화면 아래나 접수대 뒤로. → records/cg/v7/collage, records/comfy/input/cgv7_{scene}.png"""
import os, sys, shutil
import numpy as np
from PIL import Image, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "art", "pipeline"))
from pixelize import remove_bg
V6 = os.path.join(ROOT, "records", "cg", "v6", "parts"); V7 = os.path.join(ROOT, "records", "cg", "v7", "parts")
OUT = os.path.join(ROOT, "records", "cg", "v7", "collage")


def cut(path, s, mirror=False, crop=None):
    im = Image.open(path).convert("RGB")
    if crop: im = im.crop(crop)
    fg = remove_bg(np.asarray(im)) & ~flat_bg(np.asarray(im))
    a = Image.fromarray((fg * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1.2))
    rgba = im.copy(); rgba.putalpha(a)
    if mirror: rgba = rgba.transpose(Image.FLIP_LEFT_RIGHT)
    return rgba.resize((round(rgba.width * s), round(rgba.height * s)), Image.LANCZOS)


def flat_bg(a, tol=26):
    """테두리에서 이어진, 테두리 색과 가까운 픽셀 (remove_bg가 놓치는 진한 회색 배경)."""
    from collections import deque
    h, w = a.shape[:2]; rgb = a.astype(int)
    border = np.concatenate([rgb[0], rgb[:, 0], rgb[:, -1]])
    v, n = np.unique(border, axis=0, return_counts=True); bgc = v[n.argmax()]
    near = np.abs(rgb - bgc).sum(-1) <= tol * 3
    seen = np.zeros((h, w), bool); q = deque()
    for y in range(h):
        for x in (0, w - 1):
            if near[y, x]: seen[y, x] = True; q.append((y, x))
    for x in range(w):
        if near[0, x] and not seen[0, x]: seen[0, x] = True; q.append((0, x))
    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and near[ny, nx] and not seen[ny, nx]: seen[ny, nx] = True; q.append((ny, nx))
    return seen


p7 = lambda f: os.path.join(V7, f); p6 = lambda f: os.path.join(V6, f)
SCENES = {
 "wake": (p6("bg_wake_s11.png"), [(p7("wake_g_s22.png"), 0.62, (-10, 70), False, None),
                                  (p7("wake_y_s22.png"), 0.62, (840, 70), False, None),
                                  (p7("wake_h_s22.png"), 0.64, (410, 110), False, None)], None),
 "together": (p6("bg_together_s11.png"), [(p7("together_y_s22.png"), 0.58, (40, 110), False, None),
                                          (p7("together_g_s11.png"), 0.58, (820, 110), False, None),
                                          (p7("together_h_s22.png"), 0.58, (430, 100), False, None)], 600),
 "name": (p6("bg_name_s33.png"), [(p7("name_y_s22.png"), 0.58, (30, 100), False, None),
                                  (p7("name_g_s33.png"), 0.58, (830, 100), False, None),
                                  (p7("name_h_s22.png"), 0.70, (381, 40), False, None)], None),
 "photo": (p6("bg_photo_s22.png"), [(p6("photo_g_s22.png"), 0.58, (-20, 110), False, None),
                                    (p7("photo2_y_s22.png"), 0.62, (230, 120), False, (0, 0, 600, 1216)),
                                    (p6("photo_boy_s22.png"), 0.72, (372, 70), False, None),
                                    (p7("photo2_h_s22.png"), 0.62, (770, 120), False, (40, 0, 832, 1216))], None),
}
if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for scene, (bgp, lay, fg_y) in SCENES.items():
        bg = Image.open(bgp).convert("RGBA").resize((1344, 768)); c = bg.copy()
        for path, s, pos, mir, crop in lay: c.alpha_composite(cut(path, s, mir, crop), pos)
        if fg_y: c.alpha_composite(bg.crop((0, fg_y, 1344, 768)), (0, fg_y))
        c = c.convert("RGB"); p = os.path.join(OUT, scene + ".png"); c.save(p)
        shutil.copy(p, os.path.join(ROOT, "records", "comfy", "input", f"cgv7_{scene}.png")); print(p)
