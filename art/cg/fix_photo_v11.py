# -*- coding: utf-8 -*-
"""진 루트 '다시 찍은 사진' v11 손질 (2026-12-02). 1인칭 구도(Anima s66 → WAI 0.45 s11 → PixelLab 480×270)
- 하루 눈 갈색 → 스탠딩 파랑 + 노란 별, 가을 눈 파랑 → 보라빛 회색
- 초롱의 글자 같은 무늬(일본풍)를 초롱 색으로 지움
records/cg/v11/photo/px/photo_px.png → records/cg/v11/photo/px/true_photo.png"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v1 import HARU, GAE
from fix_cg_v10 import iris, star, specks

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
P = os.path.join(ROOT, "records", "cg", "v11", "photo", "px")
GLYPH = lambda r, g, b, L: (r > 150) & (r > g + 60) & (g > b - 10)   # 노랑 초롱 위 주황·빨강 획

if __name__ == "__main__":
    a = np.array(Image.open(os.path.join(P, "photo_px.png")).convert("RGB"))
    log = [iris(a, (307, 91, 320, 100), HARU, sat=30), iris(a, (339, 91, 353, 100), HARU, sat=30),
           star(a, (307, 91, 320, 100)), star(a, (339, 91, 353, 100)),
           iris(a, (414, 63, 431, 71), GAE, sat=40)]
    # 초롱 상자만 (여름 머리·곱창끈과 겹치지 않게 좁힘)
    for box in [(0, 5, 33, 62), (150, 45, 215, 85), (345, 28, 372, 62), (452, 0, 480, 55), (33, 8, 47, 32), (428, 10, 452, 38)]:
        log.append(specks(a, box, GLYPH))
    log.append(specks(a, (31, 12, 37, 37), lambda r, g, b, L: (L < 150) & (r > g)))   # 왼쪽 초롱 가운데 남은 점선
    print(log)
    Image.fromarray(a).save(os.path.join(P, "true_photo.png"))
    Image.fromarray(a).resize((1440, 810), Image.NEAREST).save(os.path.join(P, "true_photo_x3.png"))
