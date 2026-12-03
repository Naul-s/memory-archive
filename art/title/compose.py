# -*- coding: utf-8 -*-
"""타이틀 일러스트 2단계: 인물 없는 배경 위에 우리 캐릭터(게임 스탠딩 기준 그림)를 얹은 밑그림 (2026-12-02).
화면 배치: 인물은 왼쪽 60%, 오른쪽 40%는 제목과 메뉴 자리(TitleView 일러스트 배치).
배율 4.2: 1344×756을 320×180 픽셀로 줄였을 때 인물이 게임 스탠딩(약 100×148)과 같은 해상도가 되게.
결과: records/title/v1/collage_{a,b}.png → records/comfy/input/title_collage_{a,b}.png (다음 단계 img2img의 시작 그림)
"""
import os, shutil
from PIL import Image, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CH = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "ch")
V = os.path.join(ROOT, "records", "title", "v1")
S = 4.2


def sprite(cid, expr, scale=S):
    im = Image.open(os.path.join(CH, cid, "default", expr + ".png")).convert("RGBA")
    w, h = im.size
    big = im.resize((round(w * scale), round(h * scale)), Image.NEAREST)
    # 계단 모서리를 조금 눌러 img2img가 블록이 아닌 그림으로 읽게
    rgb = big.convert("RGB").filter(ImageFilter.GaussianBlur(1.6))
    a = big.split()[3].filter(ImageFilter.GaussianBlur(1.0))
    rgb.putalpha(a)
    return rgb


def place(canvas, im, cx, top):
    canvas.alpha_composite(im, (round(cx - im.width / 2), round(top)))


def title_a():
    bg = Image.open(os.path.join(V, "title_a_bg_s11.png")).convert("RGBA")
    c = bg.copy()
    # 뒤에서 앞으로: 선배(오른쪽) → 반장(왼쪽) → 하루(가운데, 맨 앞)
    place(c, sprite("gaeul", "smile"), 740, 140)
    place(c, sprite("yeoreum", "smile"), 250, 125)
    place(c, sprite("haru", "smile"), 500, 150)
    place(c, sprite("bori", "neutral", 2.6), 140, 768 - 72 * 2.6 + 6)
    return c


def title_b():
    bg = Image.open(os.path.join(V, "title_b_bg_s22.png")).convert("RGBA")
    c = bg.copy()
    place(c, sprite("gaeul", "smile"), 740, 95)
    place(c, sprite("yeoreum", "smile"), 250, 85)
    place(c, sprite("haru", "smile"), 500, 105)
    # 책상이 인물 앞에 오게: 책상 뒤쪽 모서리(y≈566) 아래는 배경을 다시 덮는다
    desk_y = 566
    c.alpha_composite(bg.crop((0, desk_y, bg.width, bg.height)), (0, desk_y))
    # 보리는 책상 위, 하루와 선배 사이
    place(c, sprite("bori", "neutral", 2.4), 640, desk_y + 30 - 72 * 2.4)
    return c


if __name__ == "__main__":
    inp = os.path.join(ROOT, "records", "comfy", "input")
    for name, fn in (("a", title_a), ("b", title_b)):
        im = fn().convert("RGB")
        p = os.path.join(V, "collage_%s.png" % name)
        im.save(p)
        shutil.copy(p, os.path.join(inp, "title_collage_%s.png" % name))
        print(p)
