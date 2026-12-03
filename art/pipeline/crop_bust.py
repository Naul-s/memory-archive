"""원본 일러스트를 허리 위 구도로 자르고 PixelLab Pro Flash에 맞는 크기로 맞춘다.

python art/pipeline/crop_bust.py <원본.png> <출력.png> [--h 1102] [--keep 0.72]
- 인물 bbox의 위에서 keep 비율까지 자름 (pixelize.py와 같은 구도)
- 높이를 h로 맞춤. ④ 시험에서 높이 약 1100px 원본이 약 97×133px 픽셀아트가 됐다 (약 8.2 : 1).
  확대 단계 없이 만든 832×1216 원본도 이 크기로 키워서 넣으면 선이 상대적으로 굵어져 잔가닥이 줄어든다
"""
import argparse, pathlib, sys
import numpy as np
from PIL import Image
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from pixelize import remove_bg, bbox

ap = argparse.ArgumentParser()
ap.add_argument("src"); ap.add_argument("out")
ap.add_argument("--h", type=int, default=1102)
ap.add_argument("--keep", type=float, default=0.72)
a = ap.parse_args()
img = Image.open(a.src).convert("RGB")
fg = remove_bg(np.asarray(img))
x0, y0, x1, y1 = bbox(fg)
box = (int(x0), int(y0), int(x1), int(y0 + (y1 - y0) * a.keep))
c = img.crop(box)
w = round(c.width * a.h / c.height)
c = c.resize((w, a.h), Image.LANCZOS)
pathlib.Path(a.out).parent.mkdir(parents=True, exist_ok=True)
c.save(a.out)
print(pathlib.Path(a.src).name, "자르기", box, "→", c.size)
