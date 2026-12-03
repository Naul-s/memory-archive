# -*- coding: utf-8 -*-
"""CG 픽셀판 0.75배(480×270) 색 손질: 하루 종이학·바다, 여름 바통, 가을 책갈피 (2026-12-02).
fix_cg_v1.py와 같은 규칙을 480×270 좌표로 (가을 정전은 fix_cg_v2.py).
사용: python art/cg/fix_cg_v3.py  (records/cg/v2/px/{ID}.png → records/cg/v2/out/{ID}.png)
"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v1 import hair, iris, star, nose, BLUE, SMALL, HARU, GAE

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v2")
eb = lambda cx, cy, rx=10, ry=7: (cx - rx, cy - ry, cx + rx, cy + ry)
# hair: (누구, 상자, 어둡기 한계, 이어진 덩어리 시작점)
CFG = {
    "haru_cranes": dict(eyes=[("haru", eb(181, 66)), ("haru", eb(200, 73, 8, 7))], hair=[("haru", (70, 0, 250, 270), 72, None)]),
    "haru_sea_cry": dict(eyes=[("haru", eb(226, 62, 9, 7))], hair=[("haru", (185, 0, 420, 270), 46, None)]),
    "yeoreum_baton_hand": dict(),
    "gaeul_bookmark_window": dict(eyes=[("gaeul_b", eb(241, 73)), ("gaeul_b", eb(272, 64, 9, 7))], hair=[("gaeul", (185, 0, 335, 215), 72, None)],
                                  nose=[(248, 70, 270, 95)]),
}

if __name__ == "__main__":
    os.makedirs(os.path.join(V, "out"), exist_ok=True)
    for cid, cfg in CFG.items():
        a = np.array(Image.open(os.path.join(V, "px", cid + ".png")).convert("RGB"))
        for who, box in cfg.get("eyes", []):
            c = iris(a, box, HARU if who == "haru" else GAE, BLUE)
            if who == "haru" and c: star(a, *c, SMALL)
            print(cid, "eye", who, c)
        for who, box, dark, seed in cfg.get("hair", []):
            print(cid, "hair", who, hair(a, box, who, dark=dark, seed=seed))
        for nb in cfg.get("nose", []):
            nose(a, nb)
        Image.fromarray(a).save(os.path.join(V, "out", cid + ".png"))
