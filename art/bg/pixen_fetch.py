# -*- coding: utf-8 -*-
"""PixelLab 작업 결과를 내려받고 비교 시트를 만든다.
사용: python art/bg/pixen_fetch.py <출력폴더> 이름=작업ID [...]   → <출력폴더>/이름.png, 마지막에 _sheet.png
     python art/bg/pixen_fetch.py --sheet <출력폴더> 이름 [...]   → 이미 받은 그림으로 시트만
"""
import os, sys, time, urllib.request
from PIL import Image, ImageDraw

URL = "https://api.pixellab.ai/mcp/images/%s/download"


def fetch(job, dst):
    for _ in range(40):
        try:
            with urllib.request.urlopen(URL % job, timeout=60) as r:
                open(dst, "wb").write(r.read())
            return True
        except urllib.error.HTTPError as e:
            if e.code == 423:
                time.sleep(5)
                continue
            print("실패", job, e.code)
            return False
    return False


def sheet(outdir, names, scale=2, cols=2):
    ims = [Image.open(os.path.join(outdir, n + ".png")).convert("RGB") for n in names]
    w, h = ims[0].width * scale, ims[0].height * scale
    rows = (len(ims) + cols - 1) // cols
    S = Image.new("RGB", (cols * (w + 8) + 8, rows * (h + 22) + 8), (20, 20, 24))
    d = ImageDraw.Draw(S)
    for i, (n, im) in enumerate(zip(names, ims)):
        x, y = 8 + (i % cols) * (w + 8), 8 + (i // cols) * (h + 22)
        d.text((x, y), n, fill=(255, 230, 120))
        S.paste(im.resize((w, h), Image.NEAREST), (x, y + 14))
    p = os.path.join(outdir, "_sheet_%s.png" % names[0])
    S.save(p)
    print("sheet", p)


if __name__ == "__main__":
    if sys.argv[1] == "--sheet":
        sheet(sys.argv[2], sys.argv[3:])
        sys.exit()
    outdir = sys.argv[1]
    os.makedirs(outdir, exist_ok=True)
    names = []
    for a in sys.argv[2:]:
        n, j = a.split("=")
        if fetch(j, os.path.join(outdir, n + ".png")):
            names.append(n)
            print("ok", n)
    if names:
        sheet(outdir, names)
