"""표정·옷·장식 바꾸기 시험 시트.
python art/pipeline/variant_sheet.py
출력: records/pixellab/compare/haru_expr_sheet.png, haru_outfit_sheet.png
"""
import sys, pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from compare_sheet import REC, OUT, FONT

O = REC / "pixellab" / "output"
BASE = REC / "pixellab" / "input" / "base"
BG = (196, 214, 226, 255)
f_h = ImageFont.truetype(FONT, 24); f_s = ImageFont.truetype(FONT, 17)


def changed(a, b):
    a, b = np.asarray(a).astype(int), np.asarray(b).astype(int)
    return (a != b).any(2).mean() * 100


def row(sheet, d, y, title, items, k, crop=None):
    d.text((10, y + 4), title, font=f_h, fill=(15, 20, 35))
    x = 10
    for label, path, base in items:
        im = Image.open(path).convert("RGBA")
        note = ""
        if base is not None:
            note = f" · {changed(Image.open(base).convert('RGBA'), im):.0f}% 바뀜"
        if crop:
            im = im.crop(crop)
        sheet.alpha_composite(im.resize((im.width * k, im.height * k), Image.NEAREST), (x, y + 40))
        d.text((x, y + 44 + im.height * k), label + note, font=f_s, fill=(15, 20, 35))
        x += im.width * k + 14
    return x


def main():
    E = O / "30_expr"
    b1, b2 = BASE / "haru_1.png", BASE / "haru_2.png"
    ex1 = [("기준 (살짝 웃음)", b1, None)] + [(lab, E / f"haru_1_{n}_inpaint.png", b1) for lab, n in
          [("무표정", "neutral"), ("활짝 웃음", "bigsmile"), ("놀람", "surprised"), ("당황", "flustered"),
           ("삐짐", "pout"), ("울음", "cry"), ("진지", "serious"), ("수줍음", "blush")]]
    ex2 = [("기준 (웃음)", b2, None)] + [(lab, E / f"haru_2_{n}_inpaint.png", b2) for lab, n in
          [("무표정", "neutral"), ("놀람", "surprised"), ("울음", "cry")]]
    k = 5
    c1, c2 = (10, 6, 70, 66), (30, 12, 96, 70)
    sheet = Image.new("RGBA", (10 + 9 * (60 * k + 14), 2 * (60 * k + 90) + 20), BG)
    d = ImageDraw.Draw(sheet)
    row(sheet, d, 0, "1번 그림: 얼굴만 다시 그리기 (얼굴 밖은 한 픽셀도 안 바뀜)", ex1, k, c1)
    row(sheet, d, 60 * k + 90, "2번 그림", ex2, k, c2)
    sheet.convert("RGB").save(OUT / "haru_expr_sheet.png")

    V = O / "31_outfit"
    it = [("기준 (세일러복)", b1, None), ("하복 (반팔)", V / "haru_1_summer.png", b1), ("동복 (카디건+목도리)", V / "haru_1_winter.png", b1),
          ("한국 교복 (녹색 블레이저)", V / "haru_1_blazer.png", b1), ("장식: 머리 리본", V / "haru_1_acc_ribbon.png", b1),
          ("장식: 꽃 머리핀", V / "haru_1_acc_hairpin.png", b1), ("소품: 단어장 들기", V / "haru_1_acc_notebook.png", b1)]
    k = 4
    sheet = Image.new("RGBA", (10 + 7 * (92 * k + 14), 136 * k + 90), BG)
    d = ImageDraw.Draw(sheet)
    row(sheet, d, 0, "1번 그림: 글로 지시해서 고치기 (그림 전체를 다시 그림)", it, k)
    sheet.convert("RGB").save(OUT / "haru_outfit_sheet.png")
    print("ok")


if __name__ == "__main__":
    main()
