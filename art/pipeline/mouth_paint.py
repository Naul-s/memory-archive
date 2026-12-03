# -*- coding: utf-8 -*-
"""표정의 입·눈꺼풀을 손으로 찍는다 (크레딧 0). AI가 그린 '작대기 입'을 지우고 작은 도장 그림으로 바꾼다.
사용: python art/pipeline/mouth_paint.py  → records/chars/final/expr_redo/hand/*.png + 비교 그림
도장 글자: d 입 선(진한 장밋빛) r 입 안(붉은색) p 입술 분홍 s 피부 그늘 . 그대로
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(__file__))
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
F = os.path.join(ROOT, "records", "chars", "final")
OUT = os.path.join(F, "expr_redo", "hand")

COL = {
    "gaeul": {"d": (150, 84, 102), "r": (206, 104, 118), "p": (236, 168, 172), "s": (236, 204, 202)},
    "haru": {"d": (140, 78, 88), "r": (204, 98, 108), "p": (240, 170, 170), "s": (238, 210, 204)},
}
MOUTH = {
    # 가을: 다문 입(작은 미소 곡선), 살짝 벌린 입, 고양이 입(ω), 작은 세모 입
    "smallsmile": ["d...d", ".ddd.", "..s.."],
    "open": [".dd.", "drrd", ".pp."],
    "cat": ["d.d.d", ".d.d."],
    "tri": ["dddd", ".rr.", "..."],
    # 진지: 내려간 입꼬리, 꾹 다문 입, 살짝 벌린 진지한 입
    "frown": [".ddd.", "d...d"],
    "press": ["dddd", ".ss."],
    "openflat": ["dddd", "drrd", ".pp."],
}


def stamp(a, ch, rows, x0, y0, tilt=0.0):
    """tilt: 오른쪽으로 갈수록 올라가는 기울기(가을처럼 얼굴이 기운 경우). 열 i는 int(i*tilt)만큼 위로."""
    for j, row in enumerate(rows):
        for i, c in enumerate(row):
            if c in COL[ch]:
                y = y0 + j - int(i * tilt + 0.5)
                a[y, x0 + i, :3] = COL[ch][c]
                a[y, x0 + i, 3] = 255


def erase(a, base, box):
    """상자 안에서 피부(가장 많은 색)와 크게 다른 픽셀을 피부색으로 덮어 원래 입을 지운다."""
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1]
    cols, cnt = np.unique(sub[..., :3].reshape(-1, 3), axis=0, return_counts=True)
    skin = cols[cnt.argmax()].astype(int)
    far = np.abs(sub[..., :3].astype(int) - skin).sum(-1) > 30
    sub[far, :3] = skin


def lower_lids(a, eyes, y):
    """눈꺼풀을 1px 내림: 그 줄의 눈동자·흰자 픽셀을 속눈썹 색으로."""
    for x0, x1 in eyes:
        row = a[y, x0:x1, :3].astype(int)
        lash = a[y - 1, x0:x1, :3].astype(int)
        dark = lash[lash.sum(1).argmin()]
        for i in range(x1 - x0):
            r, g, b = row[i]
            if not (r > 220 and g > 200 and b > 190 and r - b < 40) or (r > 240 and g > 240 and b > 240):
                # 피부가 아닌 픽셀(눈동자·흰자·별)만 덮음
                if abs(r - 248) + abs(g - 232) + abs(b - 222) > 40:
                    a[y, x0 + i, :3] = dark


def load(p):
    return np.array(Image.open(p).convert("RGBA"))


def main():
    os.makedirs(OUT, exist_ok=True)
    gbase = load(os.path.join(F, "base", "gaeul.png"))
    hbase = load(os.path.join(F, "base", "haru.png"))
    made = []
    # 가을 기본(s23 눈) / 진지(s5 눈): 기존 입 자리를 기준 그림 피부로 지우고 도장
    for expr, src, kinds in (("neutral", "gaeul_neutral_s23", ["smallsmile", "open", "cat", "tri"]),
                             ("serious", "gaeul_serious_s5", ["frown", "press", "openflat"])):
        if os.environ.get("ONLY") == "haru": break
        for k in kinds:
            a = load(os.path.join(F, "expr_redo", src + ".png"))
            erase(a, gbase, (40, 50, 52, 57))
            rows = MOUTH[k]
            stamp(a, "gaeul", rows, 44 - len(rows[0]) // 2, 54, tilt=0.3)
            n = "gaeul_%s_%s" % (expr, k)
            Image.fromarray(a).save(os.path.join(OUT, n + ".png")); made.append(n)
    # 하루 진지: v1 눈 그대로 + 입 / v1 눈꺼풀 1px 내림 + 입
    for lids in (0, 1):
        for k in ("frown", "press", "openflat"):
            a = load(os.path.join(F, "expr", "old", "haru_serious_v1.png"))
            erase(a, hbase, (46, 48, 57, 54))
            if lids:
                lower_lids(a, [(36, 46), (58, 68)], 37)
            rows = MOUTH[k]
            stamp(a, "haru", rows, 51 - len(rows[0]) // 2, 49)
            n = "haru_serious_%s%s" % ("lid_" if lids else "", k)
            Image.fromarray(a).save(os.path.join(OUT, n + ".png")); made.append(n)
    print("\n".join(made))


if __name__ == "__main__":
    main()
