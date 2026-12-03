# -*- coding: utf-8 -*-
"""배경 원근 밑그림(블록아웃)을 코드로 그린다. AI 그림이 아니라 면과 상자뿐인 320×180 그림.
PixelLab create_image_pixflux 의 init 으로 넣어 소실점과 큰 배치를 고정한다 (docs/14 5절).
사용: python art/bg/blockout.py lostfound <출력.png>
"""
import sys
from PIL import Image, ImageDraw

W, H = 320, 180


def poly(d, pts, c):
    d.polygon(pts, fill=c)


def lostfound(out):
    """구관 1층 분실물 보관함, 문간에서 본 1점 투시. 빛: 오른쪽 창의 늦은 오후 햇빛."""
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    vx, vy = 150, 78                     # 소실점 (가로 47%, 세로 43%)
    bx0, by0, bx1, by1 = 92, 40, 216, 118   # 뒷벽
    # 천장·바닥·벽 면
    poly(d, [(0, 0), (W, 0), (bx1, by0), (bx0, by0)], (86, 62, 52))          # 천장
    poly(d, [(0, H), (W, H), (bx1, by1), (bx0, by1)], (150, 104, 70))        # 바닥 (나무)
    poly(d, [(0, 0), (bx0, by0), (bx0, by1), (0, H)], (120, 82, 62))         # 왼쪽 벽 (그늘)
    poly(d, [(W, 0), (bx1, by0), (bx1, by1), (W, H)], (196, 140, 92))        # 오른쪽 벽 (빛)
    d.rectangle([bx0, by0, bx1, by1], fill=(168, 118, 84))                   # 뒷벽
    # 오른쪽 벽의 키 큰 창 두 개 (투시로 줄어듦)
    for x0, x1 in ((240, 266), (282, 316)):
        def wy(x, y):  # 오른쪽 벽 위의 점: x에서의 천장선~바닥선 사이 비율 y
            top = by0 + (0 - by0) * (x - bx1) / (W - bx1)
            bot = by1 + (H - by1) * (x - bx1) / (W - bx1)
            return top + (bot - top) * y
        poly(d, [(x0, wy(x0, 0.18)), (x1, wy(x1, 0.18)), (x1, wy(x1, 0.62)), (x0, wy(x0, 0.62))], (255, 200, 120))
    # 왼쪽 벽을 따라 선반 두 칸 (상자 줄은 면으로만)
    poly(d, [(8, 34), (bx0 - 4, by0 + 8), (bx0 - 4, by1 - 4), (8, 150)], (96, 64, 46))
    for t in (0.25, 0.5, 0.75):
        y0 = 34 + (150 - 34) * t
        y1 = (by0 + 8) + ((by1 - 4) - (by0 + 8)) * t
        d.line([(8, y0), (bx0 - 4, y1)], fill=(70, 46, 34), width=2)
    # 뒷벽 앞 접수대
    d.rectangle([118, 96, 190, 124], fill=(110, 74, 50))
    d.rectangle([116, 92, 192, 97], fill=(136, 94, 62))
    # 우산 통 (앞쪽 왼편)
    d.rectangle([60, 132, 76, 156], fill=(120, 130, 138))
    # 바닥의 햇빛 자국 (오른쪽 창에서 왼쪽으로)
    poly(d, [(150, 150), (210, 140), (250, 172), (176, 178)], (196, 146, 96))
    im.save(out)
    print("saved", out)


if __name__ == "__main__":
    {"lostfound": lostfound}[sys.argv[1]](sys.argv[2])
