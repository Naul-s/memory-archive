# -*- coding: utf-8 -*-
"""감정 기호(만화 기호) 픽셀 그림. 채움만 글자로 적고, 진한 1px 테두리는 코드가 두른다.
사용: python art/ui/make_emotes.py → game/Assets/Resources/Art/ui/emote/*.png
"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "Assets", "Resources", "Art", "ui", "emote")
EDGE = (42, 34, 51, 255)
COL = {
    "y": (255, 214, 74, 255), "o": (240, 150, 50, 255),   # 노랑, 주황(그늘)
    "b": (120, 196, 240, 255), "w": (255, 255, 255, 255), "B": (70, 140, 210, 255),
    "r": (232, 67, 74, 255), "p": (246, 128, 160, 255), "P": (214, 84, 122, 255),
    "d": (42, 34, 51, 255), "g": (214, 220, 232, 255),
}
ICONS = {
    "exclaim": [
        ".yy.",
        ".yy.",
        ".yy.",
        ".yo.",
        ".yo.",
        ".oo.",
        "....",
        ".yy.",
        ".oo.",
    ],
    "question": [
        ".yyyy.",
        "yy..yo",
        "....yo",
        "...yo.",
        "..yo..",
        "..oo..",
        "......",
        "..yy..",
        "..oo..",
    ],
    "sweat": [
        "...b...",
        "...b...",
        "..bbb..",
        ".bbbbb.",
        ".wbbbB.",
        ".wbbbB.",
        ".bbbBB.",
        "..BBB..",
    ],
    "anger": [
        "..r..r..",
        "..r..r..",
        "rrr..rrr",
        "........",
        "........",
        "rrr..rrr",
        "..r..r..",
        "..r..r..",
    ],
    "heart": [
        ".pp.pp.",
        "pwpppPp",
        "pppppPp",
        ".pppPP.",
        "..pPP..",
        "...P...",
    ],
    "note": [
        "...ddd",
        "...d.d",
        "...d..",
        "...d..",
        ".ddd..",
        "dddd..",
        ".dd...",
    ],
    "dots": [
        ".wwwwwwwww.",
        "wwwwwwwwwww",
        "wwdwwdwwdww",
        "wwwwwwwwwww",
        ".wwwwwwwww.",
        "..ww.......",
        ".w.........",
    ],
}


def build(rows):
    h, w = len(rows), max(len(r) for r in rows)
    a = np.zeros((h + 2, w + 2, 4), np.uint8)
    for j, row in enumerate(rows):
        for i, c in enumerate(row):
            if c in COL:
                a[j + 1, i + 1] = COL[c]
    fill = a[..., 3] > 0
    edge = ndimage.binary_dilation(fill, structure=np.ones((3, 3))) & ~fill
    a[edge] = EDGE
    return a


def main():
    os.makedirs(OUT, exist_ok=True)
    for k, rows in ICONS.items():
        Image.fromarray(build(rows)).save(os.path.join(OUT, k + ".png"))
    print(len(ICONS), "개 →", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
