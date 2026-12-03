# -*- coding: utf-8 -*-
"""장 제목 카드의 인장 그림 (2026-11-30). 기울어진 동그란 인장: 이중 테두리, 가운데 큰 숫자와 "장",
잉크가 덜 묻은 자국. 크게 그린 뒤 기울이고 줄여서 픽셀로 만든다. 출력: Art/ui/stamp_1~4.png (52×52)
사용: python art/ui/make_stamps.py"""
import os, random
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "Assets", "Resources", "Art", "ui")
FONT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "Assets", "Fonts", "Mulmaru", "Mulmaru.ttf")
RED = (192, 58, 48)
S, N = 52, 8   # 결과 크기, 그릴 때 배율


def stamp(no, seed):
    W = S * N
    im = Image.new("L", (W, W), 0)
    d = ImageDraw.Draw(im)
    c, r = W / 2, W / 2 - 2 * N
    d.ellipse([c - r, c - r, c + r, c + r], fill=255)
    d.ellipse([c - r + 3 * N, c - r + 3 * N, c + r - 3 * N, c + r - 3 * N], fill=0)
    d.ellipse([c - r + 4.5 * N, c - r + 4.5 * N, c + r - 4.5 * N, c + r - 4.5 * N], fill=255)
    d.ellipse([c - r + 5.5 * N, c - r + 5.5 * N, c + r - 5.5 * N, c + r - 5.5 * N], fill=0)
    big = ImageFont.truetype(FONT, 24 * N // 1)
    small = ImageFont.truetype(FONT, 12 * N)
    tw = d.textlength(no, font=big)
    d.text((c - tw / 2, c - 17 * N), no, font=big, fill=255)
    tw2 = d.textlength("장", font=small)
    d.text((c - tw2 / 2, c + 5 * N), "장", font=small, fill=255)
    im = im.rotate(-9 + seed % 5, resample=Image.BICUBIC, center=(c, c))
    small_im = im.resize((S, S), Image.BOX)
    rnd = random.Random(seed)
    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    px = out.load()
    for y in range(S):
        for x in range(S):
            v = small_im.getpixel((x, y))
            if v < 110:
                continue
            # 잉크가 덜 묻은 자국: 한쪽(오른쪽 아래)이 조금 더 비고, 군데군데 점이 빠진다
            fade = 0.06 + 0.10 * max(0, (x + y) / (2 * S) - 0.45)
            if rnd.random() < fade:
                continue
            a = 255 if v > 170 else 200
            px[x, y] = RED + (a,)
    return out


def main():
    for i, no in enumerate(["1", "2", "3", "4"]):
        stamp(no, 11 + i * 7).save(os.path.join(OUT, "stamp_%s.png" % no))
    print("ok")


if __name__ == "__main__":
    main()
