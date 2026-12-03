# -*- coding: utf-8 -*-
"""타이틀 4차 밑그림 (2026-12-02, 사용자: 크기가 안 맞고 기본 일러스트를 따온 느낌, 해상도는 키워도 됨).
타이틀 포즈 WAI 원본 셋(records/title/chars_v1/*_title_s*.png, 회색 배경)을 **같은 배율**로 한 장면에 모은다.
같은 화면 크기(832×1216)에서 같은 구도(cowboy shot)로 그렸으므로 같은 배율이면 머리 크기가 맞는다.
서로 기대게 겹치고(반장은 왼쪽 뒤, 하루는 가운데 앞, 선배는 오른쪽에서 하루 쪽으로 기울임), 오른쪽 38%는 제목·메뉴 자리로 비운다.
→ records/title/v5/group_collage.png, records/comfy/input/title_group.png (다음 단계 WAI img2img의 시작 그림)
"""
import os, shutil, sys
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "art", "pipeline"))
from pixelize import remove_bg

SRC = os.path.join(ROOT, "records", "title", "chars_v1")
OUT = os.path.join(ROOT, "records", "title", "v5")
W, H = 1344, 768
S = 0.70        # 832×1216 원본 → 장면 배율 (세 사람 모두 같게)


def cut(name, mirror=False):
    im = Image.open(os.path.join(SRC, name)).convert("RGB")
    fg = remove_bg(np.asarray(im))                      # 회색 배경 지우기 (불리언 마스크)
    a = Image.fromarray((fg * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
    rgba = im.copy(); rgba.putalpha(a)
    if mirror:
        rgba = rgba.transpose(Image.FLIP_LEFT_RIGHT)
    return rgba.resize((round(rgba.width * S), round(rgba.height * S)), Image.LANCZOS)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    bg = Image.open(os.path.join(ROOT, "records", "title", "v1", "title_a_bg_s11.png")).convert("RGBA").resize((W, H))
    yeo = cut("yeoreum_title_s66.png", mirror=True)     # 바깥(왼쪽)으로 손을 흔들게
    haru = cut("haru_title_s74.png")
    gae = cut("gaeul_title_s66.png")
    c = bg.copy()
    # 발밑은 화면 밖. 머리끝이 화면 위에서 약 12~16% 아래에 오게
    c.alpha_composite(yeo, (-30, 120))
    c.alpha_composite(gae, (356, 124))
    c.alpha_composite(haru, (160, 138))
    c = c.convert("RGB")
    p = os.path.join(OUT, "group_collage.png")
    c.save(p)
    shutil.copy(p, os.path.join(ROOT, "records", "comfy", "input", "title_group.png"))
    print(p, yeo.size, haru.size, gae.size)
