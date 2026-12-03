# -*- coding: utf-8 -*-
"""타이틀 화면 단추 그림 (9조각, 2026-12-03, 사용자: 더 디자인된 단추).
로고 A의 남색 리본과 맞춘 남색 판 + 금테 + 양끝 금 마름모 장식. 보통/올림/누름/못 씀 4장.
9조각 테두리(왼, 아래, 오른, 위) = (9, 4, 9, 4) → Editor/AssetImportRules.cs UiBorders 와 맞춘다.
출력: game/Assets/Resources/Art/ui/title_btn*.png, 미리보기 records/title_logo/buttons.png"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "ui")


def hx(h, a=255):
    h = h.lstrip("#"); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


W, H = 28, 18
STATES = {
    #            외곽선     금테       위 밝은줄   채움 위    채움 아래   아래 그늘   마름모
    "title_btn":       ("11142a", "c9a352", "4d5986", "343c66", "262d50", "171b33", "ffe27a"),
    "title_btn_hover": ("11142a", "ffe27a", "6b78ad", "46508a", "353e6e", "1f2546", "fff4c9"),
    "title_btn_press": ("11142a", "ffe27a", "1f2546", "262d50", "2b3358", "343c66", "ffe27a"),
    "title_btn_off":   ("1a1d2c", "5c5a66", "3a3f55", "2c3046", "252839", "1b1e2c", "5c5a66"),
}


def make(name, line, gold, hi, top, bot, shade, gem):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
    L, G, HI, T, B, S, GEM = (hx(c) for c in (line, gold, hi, top, bot, shade, gem))
    for y in range(H):
        for x in range(W):
            # 모서리 1px 깎기
            if (x in (0, W - 1)) and (y in (0, H - 1)): continue
            edge = x in (0, W - 1) or y in (0, H - 1)
            if edge: px[x, y] = L; continue
            if x in (1, W - 2) or y in (1, H - 2): px[x, y] = G; continue
            if y == 2: px[x, y] = HI; continue
            if y == H - 3: px[x, y] = S; continue
            px[x, y] = T if y < H // 2 else B
    # 양끝 금 마름모 (세로 가운데)
    cy = H // 2
    for cx in (5, W - 6):
        for dx, dy in [(0, -2), (-1, -1), (0, -1), (1, -1), (-2, 0), (-1, 0), (0, 0), (1, 0), (2, 0), (-1, 1), (0, 1), (1, 1), (0, 2)]:
            px[cx + dx, cy + dy] = GEM
        px[cx, cy] = L if name != "title_btn_off" else GEM   # 가운데 한 점은 어둡게: 보석 느낌
    im.save(os.path.join(OUT, name + ".png"))
    return im


if __name__ == "__main__":
    ims = [make(k, *v) for k, v in STATES.items()]
    # 미리보기: 9조각을 120×20으로 늘려 4가지 상태
    from PIL import Image as I
    sh = I.new("RGBA", (130, 24 * 4), (60, 50, 70, 255))
    for i, im in enumerate(ims):
        l, r, t, b = 9, 9, 4, 4; w, h = 120, 20
        out = I.new("RGBA", (w, h))
        src = im
        def part(sx0, sy0, sx1, sy1, dx0, dy0, dx1, dy1):
            p = src.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), I.NEAREST); out.paste(p, (dx0, dy0))
        xs = [(0, l, 0, l), (l, W - r, l, w - r), (W - r, W, w - r, w)]
        ys = [(0, t, 0, t), (t, H - b, t, h - b), (H - b, H, h - b, h)]
        for sx0, sx1, dx0, dx1 in xs:
            for sy0, sy1, dy0, dy1 in ys: part(sx0, sy0, sx1, sy1, dx0, dy0, dx1, dy1)
        sh.alpha_composite(out, (5, 2 + i * 24))
    os.makedirs(os.path.join(ROOT, "records", "title_logo"), exist_ok=True)
    sh.resize((130 * 4, 96 * 4), I.NEAREST).save(os.path.join(ROOT, "records", "title_logo", "buttons.png"))
    print("ok")
