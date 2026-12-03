# -*- coding: utf-8 -*-
"""타이틀 4차 색 맞추기 (2026-12-02, 사용자: 머리색이 게임 캐릭터와 안 맞음).
이은 640x360 그림에서 사람별 영역(masks_v6.py) 안의 색을 게임 스탠딩(Art/ch/*/default)의 색으로 1:1 바꾼다.
  여름: 올리브 갈색 머리 -> 스탠딩의 주황빛 갈색, 남색 운동복 테·치마 -> 초록
  하루: 순흑 머리 -> 스탠딩의 남흑색, 갈색 윤기 -> 청회색 윤기 (얼굴 둘레는 선을 지키려고 뺌)
  가을: 짙은 라벤더 -> 스탠딩의 회보라, 남색 스카프 -> 겨자색 리본 색
사용: python art/title/recolor_v6.py <입력.png> <출력.png>
"""
import os, sys
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
M = os.path.join(ROOT, "records", "title", "v6", "masks.npz")

def h(s): return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))

# (원래 색 -> 새 색), 얼굴 상자(이 안은 바꾸지 않을 색 목록)
MAP = {
    "yeoreum": {
        "all": {"5e462a": "94583f", "4a3123": "7f4529", "2c1b10": "58301e", "1b0e09": "3a1e14",
                "9a6e5d": "b8612e", "b5836b": "e8894a",
                "11394e": "2f6e50", "0c293b": "2e5142", "04192a": "1e3329", "06151f": "1f2822",
                "030b15": "17150e", "040709": "17150e", "010206": "17150e"},
        "face": (85, 120, 165, 185), "face_keep": {"2c1b10", "1b0e09", "4a3123", "9a6e5d", "b5836b"},
        # 눈 속 남색 점은 초록이 아니라 짙은 갈색으로 (원래 회청 눈동자의 그림자)
        "face_map": {"11394e": "3a1e14", "0c293b": "3a1e14", "04192a": "24140c", "06151f": "24140c",
                     "030b15": "24140c", "040709": "24140c", "010206": "24140c", "5f6671": "7f4529",
                     "8d919f": "a9653f", "42434e": "58301e"},
    },
    "haru": {
        "all": {"010100": "11141f", "050201": "11141f", "0c0201": "171c2a", "090307": "171c2a",
                "050602": "11141f", "0e0704": "171c2a", "6d4137": "3f4b68", "4a3123": "2a3a55",
                "2c1b10": "1a2438", "1b0e09": "171d39"},
        "face": (183, 112, 258, 172), "face_keep": {"6d4137", "4a3123", "2c1b10", "1b0e09", "0e0704", "0c0201"},
    },
    "gaeul": {
        "all": {"d5beda": "bdb4ce", "b295ba": "a498b6", "7e5e88": "8a7fa3", "63436c": "6d6088",
                "754050": "5a5071", "4a3f60": "4a3f60", "fddce6": "ece4f3", "fde2e9": "ece4f3",
                "77a0a7": "c9a443", "5d8fa4": "9a7a2a", "11394e": "6b5420"},
        "face": (276, 112, 350, 172), "face_keep": {"fddce6", "fde2e9", "754050", "5d8fa4", "77a0a7"},
    },
}

def recolor(a):
    a = a.copy()
    m = np.load(M)
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    for who, spec in MAP.items():
        x0, y0, x1, y1 = spec["face"]
        face = (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)
        src = a.copy()
        for s, t in spec["all"].items():
            hit = m[who] & np.all(src == h(s), axis=-1)
            if s in spec["face_keep"]:
                hit &= ~face
            a[hit] = h(t)
        for s, t in spec.get("face_map", {}).items():
            a[m[who] & face & np.all(src == h(s), axis=-1)] = h(t)
    return a

if __name__ == "__main__":
    a = np.array(Image.open(sys.argv[1]).convert("RGB"))
    Image.fromarray(recolor(a)).save(sys.argv[2]); print(sys.argv[2])
