# -*- coding: utf-8 -*-
"""CG 픽셀판 2차 시험(480×270, 0.75배) 색 손질: 가을 정전 (2026-12-02).
PixelLab이 진한 보라로 낸 머리를 스탠딩 회보라 팔레트로 1:1 바꾼다. 밤 장면이라 스탠딩의 어두운 쪽 색을 쓴다.
눈은 보라빛 회색(GAE), 코끝 흰 점은 피부색으로.
사용: python art/cg/fix_cg_v2.py records/cg/v2/px/gaeul_blackout_hand.png records/cg/v2/out/gaeul_blackout_hand.png
"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.join(os.path.dirname(__file__)))
from fix_cg_v1 import iris, nose, PURP, GAE, hx

HAIR_MAP = {"b47e9b": "8a7fa3", "864976": "6d6088", "432c57": "4a3f60", "311c43": "3b3350", "1f0f2d": "252036"}
GAEUL_BOX = (110, 0, 330, 210)
EYES = [(209, 78, 232, 93), (254, 78, 277, 93)]
NOSE = (234, 90, 250, 105)

if __name__ == "__main__":
    a = np.array(Image.open(sys.argv[1]).convert("RGB"))
    for box in EYES:
        print("eye", iris(a, box, GAE, PURP))
    x0, y0, x1, y1 = GAEUL_BOX
    sub = a[y0:y1, x0:x1]
    n = 0
    for s, d in HAIR_MAP.items():
        m = np.all(sub == hx(s), axis=-1); n += int(m.sum()); sub[m] = hx(d)
    print("hair", n)
    nose(a, NOSE)
    os.makedirs(os.path.dirname(sys.argv[2]), exist_ok=True)
    Image.fromarray(a).save(sys.argv[2])
