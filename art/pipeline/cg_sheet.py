# -*- coding: utf-8 -*-
"""구도 초안을 번호 붙은 시트로 묶는다. 사용: python art/pipeline/cg_sheet.py <레시피.json> <출력 폴더>
한 시트에 장면 6개(장면마다 시드 2장 나란히), 장면 설명을 위에 적는다."""
import json, sys, pathlib
from PIL import Image, ImageDraw, ImageFont

recipe = json.loads(pathlib.Path(sys.argv[1]).read_text(encoding="utf-8"))
src = pathlib.Path(recipe["out"])
out = pathlib.Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True)
font = ImageFont.truetype("C:/Windows/Fonts/malgunbd.ttf", 20)
small = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 15)
TW, TH, HEAD, PAD = 480, 274, 34, 8
ids = list(recipe["arms"].keys())
per = 6
for si in range(0, len(ids), per):
    chunk = ids[si:si + per]
    cols = max(len(recipe["arms"][c]["seeds"]) for c in chunk)
    W = PAD + cols * (TW + PAD)
    H = PAD + len(chunk) * (HEAD + TH + PAD)
    sheet = Image.new("RGB", (W, H), (34, 31, 38))
    d = ImageDraw.Draw(sheet)
    y = PAD
    for k, cid in enumerate(chunk):
        n = si + k + 1
        a = recipe["arms"][cid]
        d.text((PAD, y + 4), "%02d  %s" % (n, a.get("desc", cid)), font=font, fill=(250, 238, 214))
        for j, seed in enumerate(a["seeds"]):
            f = src / ("%s_s%d.png" % (cid, seed))
            x = PAD + j * (TW + PAD)
            if f.exists():
                im = Image.open(f).convert("RGB").resize((TW, TH), Image.LANCZOS)
                sheet.paste(im, (x, y + HEAD))
            d.rectangle([x, y + HEAD, x + 34, y + HEAD + 22], fill=(178, 69, 58))
            d.text((x + 6, y + HEAD + 1), "abcdef"[j], font=font, fill=(255, 255, 255))
        y += HEAD + TH + PAD
    p = out / ("cg_comp_sheet_%d.png" % (si // per + 1))
    sheet.save(p)
    print(p)
