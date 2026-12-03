# -*- coding: utf-8 -*-
"""타이틀 A 픽셀판 2차 (2026-12-02, 사용자: "그림체·볼터치·색감이 게임 캐릭터와 너무 다르다").
게임 스탠딩 픽셀(Resources/Art/ch/*/default/*.png)을 다시 그리지 않고 1배 그대로 320×180 노을 배경 위에 놓는다.
얼굴·볼터치·선·팔레트가 게임 속과 똑같다. 더하는 것은 빛뿐:
  - 노을빛: 인물에 아주 옅은 주황을 곱한다 (배경과 같은 시간대로)
  - 역광: 실루엣 가장자리 중 해 쪽(왼쪽 위에서 오는 빛)에 1px 밝은 주황 테
  - 접지: 아래쪽 가장자리를 배경 쪽으로 살짝 어둡게
배치는 사용자가 고른 구도(셋이 나란히, 보리는 발치)를 따르되 오른쪽 열(제목·메뉴)을 비운다.
사용: python art/title/compose_pixel.py [배경.png] → records/title/v4/title_a_px.png(320×180), _640.png(2배)
"""
import os, sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CH = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "ch")
OUT = os.path.join(ROOT, "records", "title", "v4")
SUN = (255, 196, 120)      # 노을빛
RIM = (255, 226, 168)      # 역광 테


def load(cid, expr):
    return Image.open(os.path.join(CH, cid, "default", expr + ".png")).convert("RGBA")


def warm(im, k=0.10):
    """옅은 노을빛을 곱한다 (k=0이면 그대로)."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            r = round(r * (1 - k) + r * SUN[0] / 255 * k)
            g = round(g * (1 - k) + g * SUN[1] / 255 * k)
            b = round(b * (1 - k) + b * SUN[2] / 255 * k)
            px[x, y] = (r, g, b, a)
    return im


def rim(im, side="left", strength=0.55):
    """해가 오는 쪽 실루엣 가장자리 1px을 밝힌다. 외곽선(가장 바깥 픽셀)은 두고 그 안쪽 한 픽셀을."""
    src = im.copy().load()
    px = im.load()
    W, H = im.size
    dx = -1 if side == "left" else 1
    for y in range(H):
        for x in range(W):
            if src[x, y][3] == 0:
                continue
            # 바깥(dx 쪽)으로 두 칸 안에 투명이 있으면 가장자리
            nx1, nx2 = x + dx, x + 2 * dx
            out1 = not (0 <= nx1 < W) or src[nx1, y][3] == 0
            out2 = not (0 <= nx2 < W) or src[nx2, y][3] == 0
            up = y - 1 < 0 or src[x, y - 1][3] == 0
            if (out2 and not out1) or (up and y < H * 0.5):
                r, g, b, a = src[x, y]
                px[x, y] = (round(r + (RIM[0] - r) * strength), round(g + (RIM[1] - g) * strength), round(b + (RIM[2] - b) * strength), a)
    return im


def ground(im, rows=10, k=0.35):
    """아래쪽이 화면 밖으로 이어지는 느낌: 맨 아래 몇 줄을 조금 어둡게."""
    px = im.load()
    W, H = im.size
    for y in range(H - rows, H):
        t = (y - (H - rows)) / rows * k
        for x in range(W):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (round(r * (1 - t)), round(g * (1 - t)), round(b * (1 - t) * 0.95), a)
    return im


TITLE_CH = os.path.join(ROOT, "records", "title", "chars_v1", "clean")


def load_title(cid):
    """타이틀용으로 새로 그린 인물 (art/title/title_chars.py가 정리한 것)."""
    return Image.open(os.path.join(TITLE_CH, cid + ".png")).convert("RGBA")


def build(bg_path, warm_k=0.10, new_poses=True):
    bg = Image.open(bg_path).convert("RGBA").resize((320, 180), Image.NEAREST)
    c = bg.copy()
    H = 180
    if new_poses:
        # 3차(2026-12-02): 게임 스탠딩과 같은 흐름으로 새로 그린 타이틀 포즈. 반장은 좌우를 뒤집어 화면 바깥쪽으로 손을 흔든다
        yeo = load_title("yeoreum").transpose(Image.FLIP_LEFT_RIGHT)
        haru, gae = load_title("haru"), load_title("gaeul")
        pos = {"yeo": (-4, H - yeo.height + 2), "gae": (130, H - gae.height + 4), "haru": (62, H - haru.height + 3), "bori": (112, H - 72 + 12)}
    else:
        yeo, haru, gae = load("yeoreum", "smile"), load("haru", "smile"), load("gaeul", "smile")
        pos = {"yeo": (-14, H - yeo.height + 2), "gae": (124, H - gae.height + 4), "haru": (56, H - haru.height + 6), "bori": (-14, H - 72 + 10)}
    bori = load("bori", "neutral")
    # 해는 건물 뒤 가운데 위 → 왼쪽 사람은 오른쪽 테, 오른쪽 사람은 왼쪽 테, 가운데는 위쪽만
    yeo = ground(rim(warm(yeo, warm_k), "right"))
    gae = ground(rim(warm(gae, warm_k), "left"))
    haru = ground(rim(warm(haru, warm_k), "left", 0.35))
    bori = rim(warm(bori, warm_k), "left", 0.4)
    # 뒤에서 앞으로: 반장 → 선배 → 하루 → 보리
    c.alpha_composite(yeo, pos["yeo"])
    c.alpha_composite(gae, pos["gae"])
    c.alpha_composite(haru, pos["haru"])
    c.alpha_composite(bori, pos["bori"])
    return c.convert("RGB")


if __name__ == "__main__":
    bg = sys.argv[1] if len(sys.argv) > 1 else os.path.join(OUT, "bg_a_px.png")
    os.makedirs(OUT, exist_ok=True)
    for name, k, new in (("title_a_px3", 0.10, True), ("title_a_px", 0.10, False)):
        im = build(bg, warm_k=k, new_poses=new)
        im.save(os.path.join(OUT, name + ".png"))
        im.resize((640, 360), Image.NEAREST).save(os.path.join(OUT, name + "_640.png"))
        print(name)
