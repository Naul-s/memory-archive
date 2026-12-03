# -*- coding: utf-8 -*-
"""표정 후보 비교: 게임에 들어갈 모양(정리+외곽선)으로 얼굴만 크게. 사용: python face_compare.py 출력.png 줄이름=캐릭터:그림,그림,... ..."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(__file__))
from install_chars import clean
from pixedge import face_box
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
F = os.path.join(ROOT, "records", "chars", "final")
CROP = {"haru": (18, 8, 86, 72), "gaeul": (12, 10, 80, 74), "yeoreum": (20, 4, 84, 68)}
SC = 5
rows = []
for a in sys.argv[2:]:
    label, rest = a.split("=")
    ch, files = rest.split(":")
    box = face_box(np.array(Image.open(os.path.join(F, "base", ch + ".png")).convert("RGBA")))
    rows.append((label, ch, [(f, clean(os.path.join(ROOT, f), box)) for f in files.split(",")]))
cw = max((CROP[r[1]][2] - CROP[r[1]][0]) for r in rows) * SC + 10
ch_ = max((CROP[r[1]][3] - CROP[r[1]][1]) for r in rows) * SC + 24
S = Image.new("RGB", (10 + max(len(r[2]) for r in rows) * cw, 10 + len(rows) * ch_), (92, 96, 110))
d = ImageDraw.Draw(S)
for i, (label, ch, ims) in enumerate(rows):
    for j, (f, a) in enumerate(ims):
        x, y = 10 + j * cw, 10 + i * ch_
        im = Image.fromarray(a).crop(CROP[ch])
        im = im.resize((im.width * SC, im.height * SC), Image.NEAREST)
        S.paste(im, (x, y + 14), im)
        d.text((x, y), ("%s  %s" % (label, os.path.basename(f)[:-4])) if j == 0 else os.path.basename(f)[:-4], fill=(255, 240, 160))
S.save(sys.argv[1]); print(sys.argv[1], S.size)
