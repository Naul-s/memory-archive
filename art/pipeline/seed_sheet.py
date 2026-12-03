"""같은 설정을 시드만 바꿔 뽑은 후보를 참조별로 한 줄씩 모은 시트.
python art/pipeline/seed_sheet.py <후보 폴더> <출력.png>
파일 이름: <참조>_seed<번호>.png. 배경은 표시용으로만 지움(배경색이 어두우면 라벨에 표시)."""
import sys, pathlib, re
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from compare_sheet import strip_bg, n_colors, REFS, FONT

src, out = pathlib.Path(sys.argv[1]), sys.argv[2]
k, cw, rh, left, top = 4, 470, 620, 130, 10
seeds = sorted({int(re.search(r"seed(\d+)", p.stem).group(1)) for p in src.glob("*_seed*.png")})
sheet = Image.new("RGBA", (left + cw * len(seeds), top + rh * len(REFS)), (150, 170, 190, 255))
d = ImageDraw.Draw(sheet); f = ImageFont.truetype(FONT, 20)
for ri, n in enumerate(REFS):
    y = top + ri * rh
    d.text((8, y + 8), n.replace("_", "\n", 1), font=f, fill=(15, 20, 35))
    for ci, s in enumerate(seeds):
        p = src / f"{n}_seed{s}.png"
        if not p.exists():
            continue
        raw = Image.open(p).convert("RGBA")
        bgc = raw.getpixel((0, 0))
        im, _ = strip_bg(raw)
        x = left + ci * cw
        sheet.alpha_composite(im.resize((im.width * k, im.height * k), Image.NEAREST), (x + 6, y + 6))
        dark = " · 배경 어두움" if sum(bgc[:3]) < 200 else ""
        d.text((x + 6, y + rh - 30), f"시드 {s} · {raw.width}×{raw.height}{dark}", font=f, fill=(150, 20, 20) if dark else (15, 20, 35))
sheet.convert("RGB").save(out)
print(out)
