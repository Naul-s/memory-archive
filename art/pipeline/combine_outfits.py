# 의상 그림 × 표정: 표정 그림의 얼굴 사각형(인페인트 마스크와 같은 자리)을 의상 그림에 그대로 붙인다 (비용 0, docs/09 8-7)
import glob, os
import numpy as np
from PIL import Image
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
F = os.path.join(ROOT, "records", "chars", "final")
RECT = {"haru": (33, 30, 36, 30), "yeoreum": (36, 24, 32, 30), "gaeul": (27, 30, 34, 32)}   # x, y, w, h
BASE_EXPR = {"haru": "smile", "yeoreum": "smile", "gaeul": "neutral"}
EXPRS = ["neutral", "smile", "surprised", "serious", "cry", "flustered", "blush", "pout"]
os.makedirs(os.path.join(F, "outfit"), exist_ok=True)
for p in sorted(glob.glob(os.path.join(F, "outfit_raw", "*.png"))):
    ch, outfit = os.path.basename(p)[:-4].split("_", 1)
    body = np.array(Image.open(p).convert("RGBA"))
    base = np.array(Image.open(os.path.join(F, "base", ch + ".png")).convert("RGBA"))
    x, y, w, h = RECT[ch]
    diff = (np.abs(body[y:y+h, x:x+w].astype(int) - base[y:y+h, x:x+w].astype(int)).sum(-1) > 30).mean()
    for e in EXPRS:
        src = os.path.join(F, "expr", "%s_%s.png" % (ch, e))
        if not os.path.exists(src):  # 기준 표정은 표정 그림이 따로 없으면 기준 그림을 씀
            src = os.path.join(F, "base", ch + ".png")
        face = np.array(Image.open(src).convert("RGBA"))
        out = body.copy()
        out[y:y+h, x:x+w] = face[y:y+h, x:x+w]
        Image.fromarray(out).save(os.path.join(F, "outfit", "%s_%s_%s.png" % (ch, outfit, e)))
    print(ch, outfit, "얼굴 자리 차이 %.0f%%" % (diff * 100))
