"""새 원본(ComfyUI) → 픽셀 결과 후보 시트 + 화면 목업.
python art/pipeline/pixsrc_sheet.py
출력: records/pixellab/compare/haru_pixsrc_sheet.png, haru_pixsrc_screen.png
"""
import sys, pathlib
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from compare_sheet import n_colors, REC, OUT, FONT
from screen_mock import screen

O = REC / "pixellab" / "output"
CANDS = [
    ("1번", "b_clean_s22", "b_clean_s22_seed21"),
    ("2번", "b_clean_s11", "b_clean_s11_seed31"),
    ("3번", "c_bold_s22", "c_bold_s22_seed11"),
]
BG = (196, 214, 226, 255)
f_h = ImageFont.truetype(FONT, 26); f_s = ImageFont.truetype(FONT, 18)
k, cw, H = 4, 760, 700
sheet = Image.new("RGBA", (cw * len(CANDS) + 420, H + 60), BG)
d = ImageDraw.Draw(sheet)
# 맨 왼쪽: 이전 ④ (비교 기준)
old = Image.open(O / "26_before_nobg" / "d1_galge_s11.png").convert("RGBA")
d.text((10, 12), "이전 ④ (비교 기준)", font=f_h, fill=(15, 20, 35))
sheet.alpha_composite(old.resize((old.width * k, old.height * k), Image.NEAREST), (10, 56))
for i, (label, src, pix) in enumerate(CANDS):
    x = 420 + i * cw
    s = Image.open(REC / "pixellab" / "input" / "pixsrc" / f"{src}.png").convert("RGBA")
    p = Image.open(O / "28_pixsrc_clean" / f"{pix}.png").convert("RGBA")
    sh = 420
    s = s.resize((round(s.width * sh / s.height), sh), Image.LANCZOS)
    d.text((x + 6, 12), f"{label}  새 원본 → 픽셀 ({p.width}×{p.height}px · {n_colors(p)}색)", font=f_h, fill=(15, 20, 35))
    sheet.alpha_composite(s, (x + 6, 56))
    sheet.alpha_composite(p.resize((p.width * k, p.height * k), Image.NEAREST), (x + 6 + s.width + 14, 56))
sheet.convert("RGB").save(OUT / "haru_pixsrc_sheet.png")

a = Image.open(O / "28_pixsrc_clean" / "b_clean_s22_seed21.png").convert("RGBA")
b = Image.open(O / "28_pixsrc_clean" / "b_clean_s11_seed31.png").convert("RGBA")
m = Image.new("RGB", (1920, 1080 * 2 + 20), (255, 255, 255))
m.paste(screen(a, 2, f"1번: {a.width}×{a.height}px, 2배 표시").convert("RGB"), (0, 0))
m.paste(screen(b, 2, f"2번: {b.width}×{b.height}px, 2배 표시").convert("RGB"), (0, 1100))
m.save(OUT / "haru_pixsrc_screen.png")
print("ok")
