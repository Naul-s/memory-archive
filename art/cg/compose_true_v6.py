# -*- coding: utf-8 -*-
"""진 루트 CG 밑그림: 따로 그린 인물(회색 배경)을 배경 위에 같은 배율로 모은다 (2026-12-02, 타이틀 compose_group.py와 같은 방식).
사용: python art/cg/compose_true_v6.py <picks.json> → records/cg/v6/collage/{scene}.png, records/comfy/input/cgv6_{scene}.png
picks.json: {"wake": {"bg": 11, "h": 22, "y": 11, "g": 33}, ...}"""
import os, sys, json, shutil
import numpy as np
from PIL import Image, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "art", "pipeline"))
from pixelize import remove_bg
P = os.path.join(ROOT, "records", "cg", "v6", "parts")
OUT = os.path.join(ROOT, "records", "cg", "v6", "collage")


def cut(name, s, mirror=False, crop=None):
    im = Image.open(os.path.join(P, name)).convert("RGB")
    if crop: im = im.crop(crop)
    fg = remove_bg(np.asarray(im))
    a = Image.fromarray((fg * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1.2))   # 회색 테두리가 남지 않게 2px 깎음
    rgba = im.copy(); rgba.putalpha(a)
    if mirror: rgba = rgba.transpose(Image.FLIP_LEFT_RIGHT)
    return rgba.resize((round(rgba.width * s), round(rgba.height * s)), Image.LANCZOS)


# 장면별 배치: (인물, 배율, 위치, 좌우 뒤집기, 원본 자르기). 뒤에서 앞으로 그린다
LAYOUT = {
 "wake": [("g", 1.05, (-150, -40), False, (0, 0, 832, 760)), ("y", 1.05, (790, -40), True, (0, 0, 832, 760)), ("h", 0.95, (300, 30), False, (0, 0, 832, 760))],
 "together": [("y", 0.62, (40, 90), False, None), ("g", 0.62, (840, 90), False, None), ("h", 0.62, (440, 80), False, None)],
 "name": [("y", 0.66, (-60, 40), False, None), ("g", 0.66, (790, 40), True, None), ("h", 0.66, (360, 20), False, None)],
 "photo": [("g", 0.6, (-20, 80), False, None), ("boy", 0.66, (420, 60), False, None), ("y", 0.6, (250, 70), False, None), ("h", 0.6, (800, 70), True, None)],
}
FG_COUNTER = {"together": 600}   # 이 y 아래의 배경(접수대)을 인물 위에 다시 깐다

if __name__ == "__main__":
    picks = json.load(open(sys.argv[1]))
    os.makedirs(OUT, exist_ok=True)
    for scene, lay in LAYOUT.items():
        pk = picks[scene]
        bg = Image.open(os.path.join(P, f"bg_{scene}_s{pk['bg']}.png")).convert("RGBA").resize((1344, 768))
        c = bg.copy()
        for who, s, pos, mir, crop in lay:
            name = f"photo_boy_s{pk['boy']}.png" if who == "boy" else f"{scene}_{who}_s{pk[who]}.png"
            c.alpha_composite(cut(name, s, mir, crop), pos)
        if scene in FG_COUNTER:
            y = FG_COUNTER[scene]; c.alpha_composite(bg.crop((0, y, 1344, 768)), (0, y))
        c = c.convert("RGB")
        p = os.path.join(OUT, scene + ".png"); c.save(p)
        shutil.copy(p, os.path.join(ROOT, "records", "comfy", "input", f"cgv6_{scene}.png"))
        print(p)
