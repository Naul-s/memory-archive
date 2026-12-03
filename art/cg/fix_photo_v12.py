# -*- coding: utf-8 -*-
"""진 루트 '다시 찍은 사진' v12 (2026-12-02, 사용자: 여름은 갸루 같고 하루·가을도 우리 캐릭터 느낌이 아님).
v11 픽셀판(초롱 글자 지운 것)에서 인물마다 얼굴만 따로 로컬 WAI 인페인트(스탠딩 ID 패킷 + 미연시 화풍 블록, 갸루·화장·태닝 부정, 0.55 s22)
→ 480×270으로 줄여 그림 전체 색 + 그 인물 스탠딩 색으로만 칠함 → 얼굴 칸만 붙임(records/cg/v12/photo_v12.png). 가을은 눈이 검은 줄처럼 나와 보라 눈동자·옅은 속눈썹으로 한 번 더(0.6, s11, photo_v12b.png). 사용자: 가을 키가 너무 큼, 얼굴은 전(v11)이 나음 → 가을 얼굴을 v11로 되돌리고(`photo_v13_base.png`), 가을 쪽을 18px 내린 뒤(`art/cg/shift_gaeul_photo.py`) 하루 어깨 위 손·위쪽 빈 줄을 로컬 WAI 0.5 s22로 이어 그림(`photo_v13.png`).
여기서는 하루 눈에 노란 별만 넣는다."""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v10 import star

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v12")
if __name__ == "__main__":
    a = np.array(Image.open(os.path.join(V, "photo_v13.png")).convert("RGB"))
    print([star(a, (309, 90, 320, 101)), star(a, (340, 89, 352, 100))])
    Image.fromarray(a).save(os.path.join(V, "true_photo.png"))
    Image.fromarray(a).resize((1440, 810), Image.NEAREST).save(os.path.join(V, "true_photo_x3.png"))
