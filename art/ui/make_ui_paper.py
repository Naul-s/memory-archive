# -*- coding: utf-8 -*-
"""UI 시안 A(꼬리표와 장부)의 UI 그림. 공책 종이 대사창, 종이 창·단추, 유실물 꼬리표 선택지, 인물 색 이름표.
출력: game/Assets/Resources/Art/ui/*.png (예전 남색 그림은 같은 이름으로 덮는다)
9조각 테두리는 Editor/AssetImportRules.cs 의 UiBorders 와 맞춘다 (왼, 아래, 오른, 위).
사용: python art/ui/make_ui_paper.py
"""
import os
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "Assets", "Resources", "Art", "ui")
T = (0, 0, 0, 0)


def c(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


PAPER, PAPER_HI, PAPER_SH = c("f4edd9"), c("fbf7ea"), c("e3d7ba")
EDGE = c("8a7658")
SHADOW = (20, 14, 10, 70)
MARGIN = c("e2a89c")
RULE = c("dccfb0")
HOVER, HOVER_SH = c("fff1c4"), c("ecd690")
PRESS = c("e4d8ba")
STAMP = c("b2453a")
STRING = c("b84a3a")

# 말하는 사람별 이름표 색 (흰 글씨가 읽히게 조금 진하게)
PLATES = {
    "haru": "5e7fa6", "yeoreum": "d9733a", "gaeul": "8f7db8", "bori": "c98b3e",
    "teacher": "6f8060", "mom": "b27272", "grandma": "85745a", "default": "7a6a50",
}


def new(w, h):
    return Image.new("RGBA", (w, h), T)


def rect(im, x0, y0, x1, y1, col):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            im.putpixel((x, y), col)


def sheet(w, h, fill=PAPER, hi=PAPER_HI, sh=PAPER_SH, edge=EDGE, shadow=2):
    """종이 한 장: 갈색 테두리, 위 하이라이트, 아래 그늘, 오른쪽·아래 그림자."""
    im = new(w, h)
    pw, ph = w - shadow, h - shadow
    if shadow:
        rect(im, shadow, shadow, w - 1, h - 1, SHADOW)
    rect(im, 0, 0, pw - 1, ph - 1, edge)
    rect(im, 1, 1, pw - 2, ph - 2, fill)
    rect(im, 1, 1, pw - 2, 1, hi)
    rect(im, 1, ph - 2, pw - 2, ph - 2, sh)
    for p in ((0, 0), (pw - 1, 0), (0, ph - 1), (pw - 1, ph - 1)):
        im.putpixel(p, T)
    return im


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))


def dialogue():
    # 48×32, 왼쪽 빨간 여백선(x=14). 테두리: 왼 16, 아래 4, 오른 4, 위 4
    im = sheet(48, 32)
    for y in range(2, 28):
        im.putpixel((14, y), MARGIN)
    save(im, "dialogue")


def ruled(line_h=18):
    # 공책 줄: 세로로 반복되는 4×LineH 무늬, 맨 아랫줄만 선
    im = new(4, line_h)
    for x in range(4):
        im.putpixel((x, line_h - 1), RULE)
    save(im, "ruled")


def window():
    # 창(선반·기록·건네주기·메뉴): 공책 한 장 밑에 한 장이 더 비죽 나온 모습. 위쪽 스프링 고리는 코드(Notebook.Rings)가 단다.
    # 27×27, 테두리 왼6 아래8 오른8 위6 (AssetImportRules.UiBorders)
    im = new(27, 27)
    rect(im, 4, 4, 26, 26, SHADOW)
    rect(im, 2, 2, 25, 25, EDGE)                    # 밑장
    rect(im, 3, 3, 24, 24, c("e9dfc4"))
    rect(im, 3, 24, 24, 24, c("d8caa8"))
    rect(im, 0, 0, 23, 23, EDGE)                    # 윗장
    rect(im, 1, 1, 22, 22, PAPER)
    rect(im, 1, 1, 22, 1, PAPER_HI)
    rect(im, 1, 22, 22, 22, PAPER_SH)
    for p in ((0, 0), (23, 0), (0, 23), (23, 23), (25, 2), (2, 25), (25, 25)):
        im.putpixel(p, T if p != (25, 25) else SHADOW)
    save(im, "window")


def button():
    for name, fill, top, bot, edge in (("button", PAPER, PAPER_HI, c("d9ccab"), EDGE),
                                       ("button_hover", HOVER, c("fffbe8"), HOVER_SH, STAMP),
                                       ("button_press", PRESS, PRESS, c("cdbf9c"), STAMP)):
        im = sheet(16, 16, fill, top, bot, edge, shadow=1)
        save(im, name)


def tag_shape(w, h, fill, edge, hi, sh, hole=True):
    """유실물 꼬리표: 왼쪽 모서리가 잘린 종이, 구멍, 빨간 실. 아래·오른쪽 1px 그림자."""
    im = new(w, h)
    pw, ph, cut = w - 1, h - 1, 5
    for y in range(ph):
        d = cut - y if y < cut else (y - (ph - 1 - cut) if y > ph - 1 - cut else 0)
        for x in range(max(0, d), pw):
            im.putpixel((x, y), fill)
    # 그림자
    for y in range(1, h):
        for x in range(1, w):
            if im.getpixel((x, y))[3] == 0 and im.getpixel((x - 1, y - 1))[3] > 0 and im.getpixel((x - 1, y - 1)) != SHADOW:
                im.putpixel((x, y), SHADOW)
    # 하이라이트·그늘
    for x in range(cut, pw - 1):
        im.putpixel((x, 1), hi)
        im.putpixel((x, ph - 2), sh)
    # 테두리
    src = im.copy()
    for y in range(ph):
        for x in range(pw):
            if src.getpixel((x, y)) in (T, SHADOW):
                continue
            if any(not (0 <= x + dx < pw and 0 <= y + dy < ph) or src.getpixel((x + dx, y + dy)) in (T, SHADOW)
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                im.putpixel((x, y), edge)
    if hole:
        cy = ph // 2
        rect(im, 6, cy - 1, 7, cy, edge)
        for x in range(0, 6):
            if im.getpixel((x, cy)) in (T, SHADOW) or x > 2:
                im.putpixel((x, cy), STRING)
    return im


def tags():
    save(tag_shape(40, 20, PAPER, EDGE, PAPER_HI, PAPER_SH), "tag")
    save(tag_shape(40, 20, HOVER, STAMP, c("fffbe8"), HOVER_SH), "tag_hover")


def plates():
    for k, h in PLATES.items():
        col = c(h)
        edge = tuple(int(v * 0.55) for v in col[:3]) + (255,)
        hi = tuple(min(255, int(v * 1.25)) for v in col[:3]) + (255,)
        sh = tuple(int(v * 0.85) for v in col[:3]) + (255,)
        im = tag_shape(28, 17, col, edge, hi, sh)
        # 구멍은 종이색으로 뚫어 보이게
        cy = 16 // 2
        rect(im, 6, cy - 1, 7, cy, PAPER)
        save(im, "nameplate_" + k)
    save(Image.open(os.path.join(OUT, "nameplate_default.png")), "nameplate")


def tab():
    # 메뉴 탭: 화면 위쪽 가장자리에 매달린 작은 종이 탭 (위가 열려 있음, 아래 그림자). 테두리 3
    for name, fill, edge in (("tab", PAPER, EDGE), ("tab_hover", HOVER, STAMP)):
        im = new(12, 13)
        rect(im, 1, 1, 11, 12, SHADOW)
        rect(im, 0, 0, 10, 11, edge)
        rect(im, 1, 0, 9, 10, fill)
        rect(im, 1, 9, 9, 9, PAPER_SH if fill == PAPER else HOVER_SH)
        im.putpixel((0, 11), T); im.putpixel((10, 11), T)
        save(im, name)


def arrow():
    im = new(7, 5)
    for y, (a, b) in enumerate(((0, 6), (1, 5), (2, 4), (3, 3))):
        for x in range(a, b + 1):
            im.putpixel((x, y), STAMP)
    save(im, "arrow")


ICONS = {
    # 인물 수첩·흐름 지도 (2026-12-01)
    "people": [
        "..dd.....",
        ".drrd.dd.",
        ".drrddbbd",
        "..dd.dbbd",
        "......dd.",
        ".dddd.dd.",
        "drrrrdbbd",
        "drrrrdbbd",
        "ddddddddd",
    ],
    "map": [
        "dd.......",
        "dd.......",
        ".d.......",
        ".ddddd.rr",
        ".d...d.rr",
        ".d...ddd.",
        ".d.......",
        ".dddd.bb.",
        "......bb.",
    ],
    # 설정 창 (2026-12-01)
    "music": [
        "....dddd.",
        "..dddd.d.",
        "..d....d.",
        "..d....d.",
        "..d..ddd.",
        "..d.drrd.",
        "ddd.dddd.",
        "drrd.....",
        "dddd.....",
    ],
    "wind": [
        ".....dd..",
        "......d..",
        "ddddddd..",
        ".........",
        "dddddddd.",
        ".......d.",
        "..bbbbb..",
        ".........",
        ".........",
    ],
    "bell": [
        "....d....",
        "...ddd...",
        "..dpppd..",
        "..dpppd..",
        "..dpppd..",
        ".dppppd..",
        "ddddddddd",
        "....r....",
        ".........",
    ],
    "pen": [
        ".......dd",
        "......drd",
        ".....drd.",
        "....drd..",
        "...drd...",
        "..drd....",
        ".dpd.....",
        ".dd......",
        "d........",
    ],
    "screen": [
        "ddddddddd",
        "dbbbbbbbd",
        "dbppbbbbd",
        "dbbbbbbbd",
        "dbbbbbbbd",
        "ddddddddd",
        "....d....",
        "..ddddd..",
        ".........",
    ],
    "box": [
        ".........",
        "ddddddddd",
        "dpppppppd",
        "dpddddddd",
        "dpppppppd",
        "dpddddpdd",
        "dpppppppd",
        "ddddddddd",
        ".........",
    ],
    # 9×9 메뉴 아이콘. d 잉크, r 빨강, p 종이, b 파랑
    "log": [
        "ddddddd..",
        "dpppppd..",
        "dpdddpd..",
        "dpppppd..",
        "dpdddpd..",
        "dpppppd..",
        "dpddppd..",
        "dpppppd..",
        "ddddddd..",
    ],
    "words": [
        ".ddd.ddd.",
        "dpppdpppd",
        "dpddddddd",
        "dpppdpppd",
        "dpddddddd",
        "dpppdpppd",
        "dpppdpppd",
        "dddddddd.",
        "....r....",
    ],
    "shelf": [
        "ddddddddd",
        "d.......d",
        "d.rr.bb.d",
        "ddddddddd",
        "d.......d",
        "d.ppp.r.d",
        "ddddddddd",
        "d.......d",
        "d.......d",
    ],
    "save": [
        ".......dd",
        "......drd",
        ".....drd.",
        "....drd..",
        "...drd...",
        "..ddd....",
        ".dpd.....",
        ".dd......",
        "ddddddddd",
    ],
    "load": [
        "ddd......",
        "dppd.....",
        "dpppddddd",
        "dpppppppd",
        "dpddddddd",
        "dpdpppppd",
        "ddpppppd.",
        "ddppppd..",
        "dddddd...",
    ],
    "play": [
        ".dd......",
        ".drdd....",
        ".drrrdd..",
        ".drrrrrd.",
        ".drrrrrrd",
        ".drrrrrd.",
        ".drrrdd..",
        ".drdd....",
        ".dd......",
    ],
    "settings": [
        "...ddd...",
        ".d.dpd.d.",
        "..ddpdd..",
        "ddpp.ppdd",
        "dpp...ppd",
        "ddpp.ppdd",
        "..ddpdd..",
        ".d.dpd.d.",
        "...ddd...",
    ],
    "quit": [
        "dddddd...",
        "dpppd....",
        "dpppd..r.",
        "dpppd.rr.",
        "dpppdrrrr",
        "dpppd.rr.",
        "dpppd..r.",
        "dpppd....",
        "dddddd...",
    ],
    "title": [
        "....d....",
        "...drd...",
        "..drrrd..",
        ".drrrrrd.",
        "ddddddddd",
        ".dpppppd.",
        ".dpdddpd.",
        ".dpd.dpd.",
        ".ddd.ddd.",
    ],
}


def icons():
    ink, light = c("4a4256"), c("fbf7ea")
    cols = {"d": ink, "r": STAMP, "p": c("f4edd9"), "b": c("5e7fa6")}
    for k, rows in ICONS.items():
        for suffix, dcol in (("", ink), ("_light", light)):
            im = new(9, 9)
            for y, row in enumerate(rows):
                for x, ch in enumerate(row):
                    if ch in cols:
                        col = dcol if ch == "d" else cols[ch]
                        if suffix and ch == "p":
                            col = c("3e5a86")
                        im.putpixel((x, y), col)
            save(im, "icon_" + k + suffix)


def small_glyphs():
    # 7×7 넘김 화살표, 16×16 닫기 단추
    red, dark = STAMP, c("7a2a22")
    nxt = ["d......", "dd.....", "drd....", "drrd...", "drd....", "dd.....", "d......"]
    for name, rows in (("icon_next", nxt), ("icon_prev", [r[::-1] for r in nxt])):
        im = new(7, 7)
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch == "d": im.putpixel((x, y), dark)
                elif ch == "r": im.putpixel((x, y), red)
        save(im, name)
    # 닫기: 종이 동그라미 딱지에 빨간 X
    im = new(16, 16)
    for y in range(16):
        for x in range(16):
            d = ((x - 7.5) ** 2 + (y - 7.5) ** 2) ** 0.5
            if d <= 7.6: im.putpixel((x, y), EDGE)
            if d <= 6.6: im.putpixel((x, y), PAPER)
    for i in range(4, 12):
        for dx in (0, 1):
            if 0 <= i + dx < 16:
                im.putpixel((i + dx - 0, i), STAMP); im.putpixel((15 - i - dx, i), STAMP)
    save(im, "close")


def ribbon():
    # 누운 책갈피 리본 30×18 (2026-11-30: 가로는 짧게, 세로는 두툼하게). 오른쪽 4px은 책 속, 왼쪽 끝은 제비꼬리
    w, h = 30, 18
    im = new(w, h)
    body, dark, hi = STAMP, c("7a2a22"), c("d8705e")
    cut = 7
    for y in range(h):
        for x in range(w):
            notch = x < cut and abs(y - (h - 1) / 2) < (cut - x) * 1.25
            if not notch:
                im.putpixel((x, y), body)
    for x in range(w):
        if im.getpixel((x, 0))[3]: im.putpixel((x, 0), dark)
        if im.getpixel((x, h - 1))[3]: im.putpixel((x, h - 1), dark)
        if im.getpixel((x, 1))[3]: im.putpixel((x, 1), hi)
        if im.getpixel((x, h - 2))[3]: im.putpixel((x, h - 2), c("962f26"))
    for y in range(h):
        for x in range(cut + 2):
            if im.getpixel((x, y))[3] and (x == 0 or not im.getpixel((x - 1, y))[3]):
                im.putpixel((x, y), dark)
    for x in range(cut + 2, w - 2, 3):
        im.putpixel((x, 3), hi); im.putpixel((x, h - 4), hi)
    save(im, "ribbon")


def bookmark():
    # 단어장 책갈피: 오른쪽 가장자리에서 비죽 나온 리본, 아래는 V자로 갈라짐. 18×62
    w, h = 18, 62
    im = new(w, h)
    body, dark, hi = STAMP, c("7a2a22"), c("d8705e")
    for y in range(h):
        for x in range(w):
            notch = y > h - 8 and abs(x - (w - 1) / 2) < (y - (h - 8))
            if not notch:
                im.putpixel((x, y), body)
    for y in range(h):
        if im.getpixel((0, y))[3]:
            im.putpixel((0, y), dark)
        if im.getpixel((1, y))[3]:
            im.putpixel((1, y), hi)
    for x in range(w):
        im.putpixel((x, 0), dark)
    # 아래 V 가장자리 진하게
    for y in range(h - 8, h):
        for x in range(w):
            if im.getpixel((x, y))[3] and (x + 1 < w and not im.getpixel((x + 1, y))[3] or x > 0 and not im.getpixel((x - 1, y))[3] or y == h - 1):
                im.putpixel((x, y), dark)
    # 바느질 점선
    for y in range(3, h - 10, 3):
        im.putpixel((3, y), hi)
        im.putpixel((w - 3, y), hi)
    save(im, "bookmark")


def pattern(rows, pal):
    """글자 그림 → 이미지. 공백·점은 투명."""
    im = new(len(rows[0]), len(rows))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch not in " .":
                im.putpixel((x, y), pal[ch])
    return im


def notebook():
    """공책 장식 (2026-11-30): 스프링 고리, 마스킹 테이프, 포스트잇, 빨간 펜 체크, 빈 네모 칸, 겹친 종이 창."""
    metal = {"o": c("3e3a46"), "m": c("8e8b98"), "h": c("d9d7e0"), "s": c("5f5b68"), "k": c("2a241f"), "e": c("8a7658")}
    # 스프링 고리: 종이 위로 솟은 고리. 왼쪽 다리는 종이 구멍으로 들어가고 오른쪽 다리는 종이 뒤로 (종이 윗변 = 6번째 줄)
    save(pattern([
        "..oooo..",
        ".ohhhmo.",
        "ohoooomo",
        "oho..oso",
        "oho..oso",
        "oho..oso",
        "oho...o.",
        "okkk....",
        ".kkk....",
    ], metal), "nb_coil")
    # 마스킹 테이프: 반투명 민트, 줄무늬, 양 끝은 찢긴 톱니
    tape = new(26, 9)
    base, stripe, edge = c("a8d8c8", 225), c("86c2ae", 235), c("72a896", 240)
    for y in range(9):
        for x in range(26):
            lcut = (0, 1, 0, 2, 1, 0, 1, 2, 0)[y]
            rcut = (1, 0, 2, 0, 1, 2, 0, 1, 0)[y]
            if x < lcut or x > 25 - rcut:
                continue
            col = stripe if (x + y) % 6 < 2 else base
            if y in (0, 8):
                col = edge
            tape.putpixel((x, y), col)
    save(tape, "nb_tape")
    # 포스트잇: 연노랑, 아래쪽이 살짝 들려 그늘, 9조각 (왼3 아래5 오른3 위3)
    pi = new(16, 16)
    rect(pi, 1, 1, 15, 15, (20, 14, 10, 60))               # 그림자
    rect(pi, 0, 0, 14, 14, c("fff0a0"))
    rect(pi, 0, 0, 14, 1, c("f5e07a"))                      # 풀 묻은 윗부분
    rect(pi, 0, 12, 14, 14, c("f7e68e"))
    rect(pi, 0, 14, 14, 14, c("e2cc6a"))
    for x in range(10, 15):                                 # 오른쪽 아래가 들림
        pi.putpixel((x, 14), T)
    pi.putpixel((14, 13), T)
    rect(pi, 10, 15, 15, 15, T)
    save(pi, "nb_postit")
    # 빨간 펜 체크
    red = {"r": c("c0392f"), "d": c("8e2a24")}
    save(pattern([
        ".........r",
        "........rd",
        ".......rd.",
        "r.....rd..",
        "rr...rd...",
        ".rr.rd....",
        "..rrd.....",
        "...d......",
    ], red), "nb_check")
    # 설정 눈금 손잡이: 종이 꼬리표에 빨간 줄 (7×11)
    kn = {"e": EDGE, "p": PAPER_HI, "s": PAPER_SH, "r": STAMP, "k": (20, 14, 10, 70)}
    save(pattern([
        ".eeeee.",
        "eppppe.",
        "epprpse",
        "epprpse",
        "epprpse",
        "epprpse",
        "epprpse",
        "eppppse",
        ".essse.",
        "..ese..",
        "...e...",
    ], kn), "nb_knob")
    # 빈 네모 칸 (흐린 잉크)
    box = {"b": c("8c8597")}
    save(pattern([
        "bbbbbbb",
        "b.....b",
        "b.....b",
        "b.....b",
        "b.....b",
        "b.....b",
        "bbbbbbb",
    ], box), "nb_box")


def ledger():
    """당번 장부 (2026-11-30): 누렇게 바랜 종이 한 장 밑에 두 장이 더 비죽 나온 모습. 위쪽 스프링 고리는 코드가 단다.
    30×30, 테두리 왼6 아래9 오른9 위6 (AssetImportRules.UiBorders)"""
    lp, aged, aged2 = c("eae0c6"), c("dfd2b0"), c("e4d8bb")
    im = new(30, 30)
    rect(im, 6, 6, 29, 29, SHADOW)
    for off, fill, low in ((4, c("d6c8a4"), c("c9b993")), (2, c("e1d5b6"), c("d2c4a0"))):
        rect(im, off, off, off + 23, off + 23, EDGE)
        rect(im, off + 1, off + 1, off + 22, off + 22, fill)
        rect(im, off + 1, off + 22, off + 22, off + 22, low)
        for q in ((off + 23, off), (off, off + 23)):
            im.putpixel(q, T)
    rect(im, 0, 0, 23, 23, EDGE)                    # 윗장
    rect(im, 1, 1, 22, 22, aged)                    # 가장자리 2px가 더 바램
    rect(im, 2, 2, 21, 21, aged2)
    rect(im, 3, 3, 20, 20, lp)
    rect(im, 1, 22, 22, 22, c("d2c4a0"))
    for q in ((0, 0), (23, 0), (0, 23), (23, 23)):
        im.putpixel(q, T)
    save(im, "ledger")


def pips():
    """호감 하트 칸과 자물쇠 (2026-12-01, 인물 수첩·갈림길)."""
    red = {"o": c("6e2230"), "r": STAMP, "h": c("f2a3a0"), "w": c("fbf7ea")}
    save(pattern([
        ".oo.oo.",
        "orhorro",
        "orrrrro",
        ".orrro.",
        "..oro..",
        "...o...",
    ], red), "pip_heart")
    save(pattern([
        ".oo.oo.",
        "o..o..o",
        "o.....o",
        ".o...o.",
        "..o.o..",
        "...o...",
    ], {"o": c("b9a888")}), "pip_heart_empty")
    lock = {"o": c("3e3a46"), "m": c("8e8b98"), "h": c("d9d7e0"), "y": c("c9a24a"), "Y": c("f0d27a")}
    save(pattern([
        "..ooo..",
        ".o...o.",
        ".o...o.",
        "ooooooo",
        "oYYyYYo",
        "oYyoyYo",
        "oYYoYYo",
        "oyyyyyo",
        "ooooooo",
    ], lock), "lock")


def main():
    os.makedirs(OUT, exist_ok=True)
    dialogue(); ruled(); window(); button(); tags(); plates(); tab(); arrow(); icons(); bookmark(); small_glyphs(); ribbon(); notebook(); ledger(); pips()
    print("ok", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
