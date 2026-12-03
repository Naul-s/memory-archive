# -*- coding: utf-8 -*-
"""타이틀 5차 픽셀판 얼굴 정리 (2026-12-02).
image_to_pixelart(512x360) 결과에서 눈 색이 설정과 어긋난 것을 픽셀 단위로 고친다.
 - 하루: 보라 눈 -> 청회색 + 노란 별(설정·사용자 선호). 별 모양은 원래 여름 눈에 잘못 들어간 별을 그대로 옮겨 쓴다
 - 여름: 회청색+별 -> 호박색, 별은 지우고 작은 흰 반짝임만 (별은 하루만, 사용자 지적 2026-12-02)
 - 가을: 청록+별 -> 보라, 별 없음
 - 세 사람 코끝의 흰 점(애니 하이라이트)은 피부로 (게임 스탠딩에는 없음)
 - 하루 땋은 머리끈: 빨강 -> 하늘색
사용: python art/title/fix_faces_v6.py <입력.png> <출력.png>
"""
import sys
import numpy as np
from PIL import Image

def hx(s): return np.array([int(s[i:i+2], 16) for i in (1, 3, 5)])
HARU = [hx(c) for c in ("#1A2438", "#2A3A55", "#46607F", "#5D94BE", "#7CBFDE")]   # 게임 스탠딩 하루 눈 색
YEO = [hx(c) for c in ("#3A1E14", "#7F4529", "#A9653F", "#E08658", "#E8A57F")]   # 게임 스탠딩 여름 눈(호박색)
GAE = [hx(c) for c in ("#3B3448", "#5A5071", "#75698B", "#9789B0", "#A498B6")]
STAR = hx("#FFE27A")
SKYTIE = [hx(c) for c in ("#3F80B1", "#5D94BE", "#7CBFDE")]

def lum(p): return 0.3 * p[..., 0] + 0.59 * p[..., 1] + 0.11 * p[..., 2]

def kinds(a):
    r, g, b = [a[..., i].astype(int) for i in range(3)]
    L = lum(a.astype(float))
    skin = (r > 195) & (r - b > 35) & (g > 140)
    yellow = (r > 190) & (g > 170) & (b < 170) & (r - b > 70)
    white = (r > 225) & (g > 225) & (b > 225)
    dark = L < 55
    iris = ~skin & ~yellow & ~white & ~dark
    return iris, yellow, white

def ramp(a, mask, pal):
    if not mask.any(): return
    L = lum(a.astype(float))
    v = L[mask]; lo, hi = np.percentile(v, 5), np.percentile(v, 95)
    t = np.clip((v - lo) / max(hi - lo, 1), 0, 0.999)
    a[mask] = np.array(pal)[(t * len(pal)).astype(int)]

def eye(a, ell, pal, star=None):
    """ell = (가운데 x, 가운데 y, 반지름 x, 반지름 y): 눈동자 타원 안에서만 바꾼다 (볼·눈꺼풀로 번지지 않게)."""
    cx, cy, rx, ry = ell
    x0, y0, x1, y1 = int(cx - rx - 1), int(cy - ry - 1), int(cx + rx + 2), int(cy + ry + 2)
    sub = a[y0:y1, x0:x1]
    yy, xx = np.mgrid[y0:y1, x0:x1]
    inside = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 <= 1
    iris, yellow, white = kinds(sub)
    iris &= inside; yellow &= inside
    ramp(sub, iris | yellow, pal)      # 원래 별(노랑)도 눈동자 색으로 덮는다
    a[y0:y1, x0:x1] = sub
    if star == "dot":                   # 여름: 별 대신 왼쪽 위에 흰 반짝임 2x2
        hx0, hy0 = int(cx - rx * 0.45), int(cy - ry * 0.5)
        a[hy0:hy0 + 2, hx0:hx0 + 2] = 255

PLUS = [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)]
# 네 갈래 반짝이 별 (하루 왼눈, 눈동자가 커서 9px)
SPARK = [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1), (-2, 0), (2, 0), (0, -2), (0, 2)]
SPARK_FLAT = [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1), (0, -2), (0, 2)]   # 오른눈은 눈이 납작해 가로 팔만 길게 (dy, dx)

def put_star(a, x, y, offs=PLUS):
    for dy, dx in offs:
        a[y + dy, x + dx] = STAR

def nose(a, box):
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1].astype(int)
    r, g, b = sub[..., 0], sub[..., 1], sub[..., 2]
    hot = (r > 240) & (g > 225) & (b > 200) & (r - b < 45)
    skin = (r > 195) & (r - b > 35) & ~hot
    if hot.any() and skin.any():
        sub[hot] = np.median(sub[skin], axis=0)
        # 흰 점 아래 붙은 진한 점(콧구멍처럼 보이는 것)은 둔다
    a[y0:y1, x0:x1] = sub

def tie(a, box):
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1]
    r, g, b = [sub[..., i].astype(int) for i in range(3)]
    red = (r > 140) & (g < 100) & (b < 100) & (r - g > 70)
    ramp(sub, red, SKYTIE)
    a[y0:y1, x0:x1] = sub

def fix(a):
    a = a.copy()
    # 눈동자 타원 (512x360 좌표, records/title/v6/g_*.png 격자에서 잼)
    eye(a, (102, 147, 8, 7), YEO, "dot"); eye(a, (144, 151, 8.5, 6.5), YEO, "dot")
    eye(a, (199.5, 141.5, 6, 4.5), HARU); eye(a, (236, 131, 6.5, 3.5), HARU)
    put_star(a, 199, 141, SPARK); put_star(a, 236, 131, SPARK_FLAT)
    eye(a, (292, 145.5, 6.5, 4), GAE)
    eye(a, (327.5, 130.5, 5.5, 3), GAE)
    for nb in ((116, 154, 128, 166), (212, 139, 226, 151), (303, 137, 317, 152)):
        nose(a, nb)
    tie(a, (236, 168, 262, 192))
    return a

if __name__ == "__main__":
    im = Image.open(sys.argv[1]).convert("RGB")
    Image.fromarray(fix(np.array(im)).astype(np.uint8)).save(sys.argv[2])
    print(sys.argv[2])
