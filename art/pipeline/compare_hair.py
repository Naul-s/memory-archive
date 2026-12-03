"""머리카락 개선 전후 비교 시트 + 화면 목업.

python art/pipeline/compare_hair.py
출력: records/pixellab/compare/haru_hair_fix_sheet.png, haru_hair_fix_screen.png
"""
import sys, pathlib
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from compare_sheet import strip_bg, n_colors, REFS, REC, OUT, FONT
from screen_mock import screen

O = REC / "pixellab" / "output"
COLS = [
    ("전: ④ 그대로", O / "26_before_nobg", False),
    ("후: ④ + 머리 고쳐 그리기", O / "25_hair_edit", False),
]
BG = (150, 170, 190, 255)


def main():
    k, cw, rh, left, top = 5, 560, 760, 130, 56
    f_h = ImageFont.truetype(FONT, 22)
    f_s = ImageFont.truetype(FONT, 17)
    sheet = Image.new("RGBA", (left + cw * len(COLS), top + rh * len(REFS)), BG)
    d = ImageDraw.Draw(sheet)
    for ci, (label, _, _) in enumerate(COLS):
        d.text((left + ci * cw + 6, 14), label, font=f_h, fill=(15, 20, 35))
    for ri, n in enumerate(REFS):
        y = top + ri * rh
        d.text((8, y + 8), n.replace("_", "\n", 1), font=f_s, fill=(15, 20, 35))
        for ci, (label, folder, need_strip) in enumerate(COLS):
            p = folder / f"{n}.png"
            x = left + ci * cw
            if not p.exists():
                d.text((x + 20, y + 250), "(시험 안 함)", font=f_s, fill=(70, 80, 100))
                continue
            im = Image.open(p).convert("RGBA")
            if need_strip:
                im = strip_bg(im)[0]
            sheet.alpha_composite(im.resize((im.width * k, im.height * k), Image.NEAREST), (x + 6, y + 6))
            d.text((x + 6, y + rh - 28), f"{im.width}×{im.height}px · {n_colors(im)}색", font=f_s, fill=(15, 20, 35))
    sheet.convert("RGB").save(OUT / "haru_hair_fix_sheet.png")

    a = Image.open(O / "26_before_nobg" / "d2_modern_s11.png").convert("RGBA")
    b = Image.open(O / "25_hair_edit" / "d2_modern_s11.png").convert("RGBA")
    top_s = screen(a, 2, f"전: ④ 그대로 {a.width}×{a.height}px, 2배 표시")
    bot_s = screen(b, 2, f"후: ④ + 머리 고쳐 그리기 {b.width}×{b.height}px, 2배 표시")
    m = Image.new("RGB", (1920, 1080 * 2 + 20), (255, 255, 255))
    m.paste(top_s.convert("RGB"), (0, 0)); m.paste(bot_s.convert("RGB"), (0, 1100))
    m.save(OUT / "haru_hair_fix_screen.png")
    print("ok")


if __name__ == "__main__":
    main()
