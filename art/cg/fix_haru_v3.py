# -*- coding: utf-8 -*-
"""하루 CG 2장 귀엽게 (2026-12-02, 사용자: 하루랑 안 맞음, 더 귀엽게, 볼터치, 우는 장면에 눈물).
WAI 얼굴 보정 0.55로 귀엽게 다시 그린 원본 → PixelLab 480×270(기본 변환) → 얼굴 둘레 96×96만 Pro Flash 얼굴 인페인트
(별 눈·볼터치·눈물, 5회분씩) → 제자리에 붙이기 → 머리 남흑(fix_cg_v1.hair).
사용: python art/cg/fix_haru_v3.py"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v1 import hair

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v3")
# (기본 변환, 고른 인페인트, 붙일 자리, 머리 상자, 어둡기 한계, 머리 덩어리 시작점)
CFG = {"haru_cranes": ("haru_cranes_i22", (148, 22), (70, 0, 216, 270), 72, (150, 30)),
       "haru_sea_cry": ("haru_sea_cry_i11", (170, 20), (185, 0, 420, 270), 46, None)}
if __name__ == "__main__":
    os.makedirs(os.path.join(V, "out"), exist_ok=True)
    for cid, (pick, (x, y), box, dark, seed) in CFG.items():
        a = np.array(Image.open(os.path.join(V, "px", cid + ".png")).convert("RGB"))
        f = np.array(Image.open(os.path.join(V, "inpaint", pick + ".png")).convert("RGB"))
        a[y:y + 96, x:x + 96] = f
        print(cid, "hair", hair(a, box, "haru", dark=dark, seed=seed))
        # 이 판의 머리는 거의 순흑이라 전부 가장 어두운 색(11141f)이 된다 → 스탠딩 머리 바탕색(171d39)으로 한 칸 올림
        x0, y0, x1, y1 = box
        sub = a[y0:y1, x0:x1]
        sub[np.all(sub == (0x11, 0x14, 0x1f), axis=-1)] = (0x17, 0x1d, 0x39)
        Image.fromarray(a).save(os.path.join(V, "out", cid + ".png"))
