# -*- coding: utf-8 -*-
"""UI 디자인 시안 세 가지를 실제 배경·캐릭터·폰트로 그린다 (640×360을 3배 = FHD).
사용: python art/ui/ui_concepts.py → records/ui_concepts/concept_{A,B,C}.png
 A 꼬리표와 장부: 공책 종이 대사창, 유실물 꼬리표 이름표, 매달린 꼬리표 선택지 (작품 소재를 UI로)
 B 투명 그라데이션: 상자 없이 아래쪽 어둠 띠, 히로인 색 이름 밑줄, 얇은 선택 막대 (현대적·미니멀)
 C 레트로 픽셀 창: 두꺼운 픽셀 테두리를 말하는 히로인 색으로, 이름 탭, ▶ 커서 선택지 (게임다운 손맛)
"""
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
A = os.path.join(ROOT, "game", "Assets")
OUT = os.path.join(ROOT, "records", "ui_concepts")
FONT = ImageFont.truetype(os.path.join(A, "Fonts", "Galmuri", "Galmuri11.ttf"), 12)
FONTB = ImageFont.truetype(os.path.join(A, "Fonts", "Galmuri", "Galmuri11-Bold.ttf"), 12)
W, H = 640, 360
HARU, YEO = (0x78, 0x95, 0xB4), (0xE8, 0x89, 0x4A)
INK = (0x2A, 0x2A, 0x3A)
LINE1 = "당번. 저거, 예뻐."
LINE2 = "등을 올려다보며 한 말이니 예쁘다는 뜻이겠지."
CHOICES = ["하루 옆에 앉는다", "반장 옆에 앉는다", "선배 옆에 앉는다"]
MENU = ["기록", "단어장", "선반", "저장", "설정"]


def stage():
    im = Image.open(os.path.join(A, "Resources", "Art", "bg", "lostfound_evening.png")).convert("RGBA").resize((W, H), Image.NEAREST)
    def put(path, cx, dim):
        sp = Image.open(path).convert("RGBA")
        sp = sp.resize((sp.width * 2, sp.height * 2), Image.NEAREST)
        if dim < 1:
            px = sp.load()
            for y in range(sp.height):
                for x in range(sp.width):
                    r, g, b, a = px[x, y]
                    px[x, y] = (int(r * dim), int(g * dim), int(b * dim), a)
        im.alpha_composite(sp, (cx - sp.width // 2, H - sp.height))
    put(os.path.join(A, "Resources", "Art", "ch", "yeoreum", "default", "smile.png"), int(W * 0.22), 0.72)
    put(os.path.join(A, "Resources", "Art", "ch", "haru", "default", "blush.png"), int(W * 0.5), 1.0)
    return im


def text(d, xy, s, fill, bold=False, shadow=None):
    if shadow:
        d.text((xy[0] + 1, xy[1] + 1), s, font=FONTB if bold else FONT, fill=shadow)
    d.text(xy, s, font=FONTB if bold else FONT, fill=fill)


def tw(s, bold=False):
    return int((FONTB if bold else FONT).getlength(s))


def concept_a(choice):
    im = stage(); d = ImageDraw.Draw(im); d.fontmode = "1"
    if choice:
        # 매달린 꼬리표 선택지: 위에서 실이 내려오고 종이 꼬리표가 흔들린다
        for i, c in enumerate(CHOICES):
            w = tw(c) + 34; x = (W - w) // 2 + (i - 1) * 6; y = 70 + i * 34
            d.line([(x + 10, y - 10), (x + 10, y + 3)], fill=(0xC9, 0xB8, 0x92), width=1)
            d.polygon([(x, y + 6), (x + 8, y), (x + w, y), (x + w, y + 22), (x + 8, y + 22), (x, y + 16)], fill=(0xF3, 0xEA, 0xD2), outline=(0x8A, 0x76, 0x58))
            d.ellipse([x + 7, y + 8, x + 12, y + 13], fill=(0xC9, 0xB8, 0x92), outline=(0x8A, 0x76, 0x58))
            if i == 0:
                d.rectangle([x + w - 6, y + 2, x + w - 2, y + 20], fill=HARU)
            text(d, (x + 20, y + 5), c, INK)
    # 공책 종이 대사창
    x0, y0, x1, y1 = 24, 272, W - 24, H - 10
    d.rectangle([x0 + 3, y0 + 3, x1 + 3, y1 + 3], fill=(0, 0, 0, 90))
    d.rectangle([x0, y0, x1, y1], fill=(0xF5, 0xEE, 0xDB), outline=(0x8A, 0x76, 0x58))
    for yy in range(y0 + 22, y1 - 2, 16):
        d.line([(x0 + 8, yy), (x1 - 8, yy)], fill=(0xD9, 0xCF, 0xB4))
    d.line([(x0 + 30, y0 + 2), (x0 + 30, y1 - 2)], fill=(0xE2, 0xA8, 0x9C))
    # 마스킹 테이프
    d.rectangle([x1 - 54, y0 - 5, x1 - 20, y0 + 5], fill=(0xE8, 0xD6, 0x8E, 230))
    # 꼬리표 이름표
    nx, ny = x0 + 10, y0 - 15
    nw = tw("하루", True) + 30
    d.polygon([(nx, ny + 8), (nx + 8, ny), (nx + nw, ny), (nx + nw, ny + 18), (nx + 8, ny + 18), (nx, ny + 10)], fill=HARU, outline=INK)
    d.ellipse([nx + 6, ny + 6, nx + 11, ny + 11], fill=(0xF5, 0xEE, 0xDB), outline=INK)
    text(d, (nx + 16, ny + 3), "하루", (255, 255, 255), True)
    text(d, (x0 + 40, y0 + 8), LINE1, INK)
    text(d, (x0 + 40, y0 + 24), LINE2, (0x5A, 0x55, 0x66))
    d.polygon([(x1 - 18, y1 - 12), (x1 - 10, y1 - 12), (x1 - 14, y1 - 7)], fill=(0xC9, 0x7B, 0x6C))
    # 메뉴: 대사창 위 오른쪽, 작은 종이 탭
    mx = x1
    for m in reversed(MENU):
        w = tw(m) + 10; mx -= w + 2
        d.rectangle([mx, y0 - 13, mx + w, y0 - 1], fill=(0xF5, 0xEE, 0xDB, 235), outline=(0x8A, 0x76, 0x58))
        text(d, (mx + 5, y0 - 12), m, (0x5A, 0x55, 0x66))
    return im


def concept_b(choice):
    im = stage()
    # 아래쪽 어둠 띠 (그라데이션): 따로 그려서 겹친다
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0)); od = ImageDraw.Draw(ov)
    for y in range(230, H):
        od.line([(0, y), (W, y)], fill=(10, 10, 18, int(min(1, (y - 230) / 60) * 205)))
    im.alpha_composite(ov)
    d = ImageDraw.Draw(im, "RGBA"); d.fontmode = "1"
    if choice:
        for i, c in enumerate(CHOICES):
            y = 96 + i * 30; x = 170; w = 300
            ov2 = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            ImageDraw.Draw(ov2).rectangle([x, y, x + w, y + 22], fill=(12, 14, 24, 170 if i else 215))
            im.alpha_composite(ov2)
            d.rectangle([x, y, x + 2, y + 22], fill=HARU if i == 0 else (120, 120, 140, 255))
            text(d, (x + (w - tw(c)) // 2, y + 5), c, (255, 255, 255) if i == 0 else (200, 204, 214))
    x0 = 56
    text(d, (x0, 284), "하루", (0xB4, 0xCC, 0xE8), True, (0, 0, 0))
    d.line([(x0, 299), (x0 + 60, 299)], fill=HARU, width=1)
    text(d, (x0, 306), LINE1, (255, 255, 255), False, (0, 0, 0))
    text(d, (x0, 322), LINE2, (214, 218, 228), False, (0, 0, 0))
    d.polygon([(W - 60, 338), (W - 52, 338), (W - 56, 343)], fill=(255, 255, 255, 200))
    mx = W - 14
    for m in reversed(MENU):
        w = tw(m); mx -= w + 12
        text(d, (mx, 346), m, (170, 176, 190), False, (0, 0, 0))
    return im


def pixel_frame(d, x0, y0, x1, y1, col, fill, corners=True):
    dark = tuple(int(c * 0.45) for c in col)
    d.rectangle([x0, y0, x1, y1], fill=dark)
    d.rectangle([x0 + 1, y0 + 1, x1 - 1, y1 - 1], fill=col)
    d.rectangle([x0 + 3, y0 + 3, x1 - 3, y1 - 3], fill=dark)
    d.rectangle([x0 + 4, y0 + 4, x1 - 4, y1 - 4], fill=fill)
    for cx, cy in (((x0, y0), (x1 - 5, y0), (x0, y1 - 5), (x1 - 5, y1 - 5)) if corners else ()):   # 모서리 장식
        d.rectangle([cx, cy, cx + 5, cy + 5], fill=(255, 236, 170))
        d.rectangle([cx + 1, cy + 1, cx + 4, cy + 4], fill=col)


def concept_c(choice):
    im = stage(); d = ImageDraw.Draw(im, "RGBA"); d.fontmode = "1"
    if choice:
        x, y, w = 196, 84, 248
        pixel_frame(d, x, y, x + w, y + 102, (0x7E, 0x8C, 0xB8), (24, 28, 48, 235))
        for i, c in enumerate(CHOICES):
            yy = y + 14 + i * 28
            if i == 0:
                d.rectangle([x + 10, yy - 3, x + w - 10, yy + 17], fill=(0x78, 0x95, 0xB4, 120))
                text(d, (x + 14, yy), "▶", (255, 226, 122))
            text(d, (x + 30, yy), c, (255, 255, 255) if i == 0 else (196, 202, 220))
    x0, y0, x1, y1 = 20, 270, W - 20, H - 8
    pixel_frame(d, x0, y0, x1, y1, HARU, (20, 24, 40, 225))
    # 이름 탭
    nw = tw("하루", True) + 20
    d.rectangle([x0 + 12, y0 - 14, x0 + 12 + nw, y0 + 2], fill=tuple(int(c * 0.45) for c in HARU))
    d.rectangle([x0 + 13, y0 - 13, x0 + 11 + nw, y0 + 2], fill=HARU)
    text(d, (x0 + 22, y0 - 11), "하루", (255, 255, 255), True, (40, 50, 70))
    text(d, (x0 + 16, y0 + 12), LINE1, (255, 255, 255), False, (0, 0, 0))
    text(d, (x0 + 16, y0 + 28), LINE2, (200, 206, 224), False, (0, 0, 0))
    d.polygon([(x1 - 20, y1 - 14), (x1 - 12, y1 - 14), (x1 - 16, y1 - 9)], fill=(255, 226, 122))
    # 메뉴: 오른쪽 위 픽셀 버튼
    mx = W - 8
    for m in reversed(MENU):
        w = tw(m) + 12; mx -= w + 3
        pixel_frame(d, mx, 6, mx + w, 24, (0x5A, 0x64, 0x8A), (22, 26, 44, 235), corners=False)
        text(d, (mx + 6, 9), m, (220, 224, 236))
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    for k, f in (("A", concept_a), ("B", concept_b), ("C", concept_c)):
        top = f(False).convert("RGB").resize((W * 3, H * 3), Image.NEAREST)
        bot = f(True).convert("RGB").resize((W * 3, H * 3), Image.NEAREST)
        top.save(os.path.join(OUT, "concept_%s.png" % k))
        bot.save(os.path.join(OUT, "concept_%s_choice.png" % k))
        S = Image.new("RGB", (W * 2 + 4, H), (20, 20, 20))
        S.paste(f(False).convert("RGB"), (0, 0)); S.paste(f(True).convert("RGB"), (W + 4, 0))
        S.resize((S.width * 2, S.height * 2), Image.NEAREST).save(os.path.join(OUT, "_pair_%s.png" % k))
    print("ok", OUT)


if __name__ == "__main__":
    main()
