# -*- coding: utf-8 -*-
"""이벤트 CG 나머지 29장 색 손질 (2026-12-02). 480×270 PixelLab 결과(records/cg/v4/px) → records/cg/v4/fix.
- 머리: 머리 한 점(시작점)에서 이어진 머리색 덩어리만 스탠딩 팔레트로(밝기가 가장 가까운 색). 배경의 벚꽃·그늘은 안 건드림
  하루: 무채색 검정 → 남흑(가장 어두운 색은 바탕 남색으로 한 칸 올림) / 가을: 분홍·보라 → 회보라
- 하루 눈: 파랑·보라 홍채를 스탠딩 파랑으로 + 노란 별
- 하루 치마: 빨간 체크 → 우리 학교 초록 체크 (마지막 밤·아침 병실)
- 여름 빗속 트랙: PixelLab이 비를 지워 맑아짐 → 흐린 색으로 낮추고 1px 빗줄기
"""
import os, sys, json
from collections import deque
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v1 import HAIR, HARU, STAR, SMALL, ramp, lum

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
V = os.path.join(ROOT, "records", "cg", "v4")
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
GREEN = [hx(c) for c in "141c17 1f2822 1e3329 2e5142 2f6e50 4a7d62 6f9c82".split()]


def cond(a, who, dark=72):
    r, g, b = (a[..., i].astype(int) for i in range(3))
    if who == "haru":
        return (lum(a.astype(float)) < dark) & (np.abs(b - r) < 26) & (np.abs(g - r) < 20) & (g <= np.maximum(b, r) + 4)   # 초록 블레이저 그늘은 뺌 (갈색 기 도는 검정 머리는 둠)
    return (r > g + 14) & (b > g + 4) & (r - b < 60) & (lum(a.astype(float)) > 40)   # 회색 코트는 뺌   # 가을: 분홍·보라 머리 (피부는 r-b가 커서 빠짐)


def flood(m, seed, rad=8):
    sx, sy = seed
    if not m[sy, sx]:   # 시작점이 조금 빗나가면 가까운 머리 픽셀로
        ys, xs = np.nonzero(m[max(sy - rad, 0):sy + rad, max(sx - rad, 0):sx + rad])
        if len(ys) == 0: return None
        k = ((ys - rad) ** 2 + (xs - rad) ** 2).argmin(); sy, sx = ys[k] + max(sy - rad, 0), xs[k] + max(sx - rad, 0)
    keep = np.zeros_like(m); keep[sy, sx] = True; q = deque([(sy, sx)])
    H, W = m.shape
    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < H and 0 <= nx < W and m[ny, nx] and not keep[ny, nx]:
                keep[ny, nx] = True; q.append((ny, nx))
    return keep


def recolor_hair(a, who, seed, box=None, dark=72, warm=False):
    c = cond(a, who, dark)
    if warm:   # 거의 검정인 배경과 회갈색 머리를 가른다: 하한보다 밝은 것만 머리 (외곽선은 그대로)
        c &= lum(a.astype(float)) > warm
    if box:
        keep = np.zeros_like(c); x0, y0, x1, y1 = box; keep[y0:y1, x0:x1] = True; c &= keep
    m = flood(c, seed)
    if m is None: return 0
    pal = np.array(HAIR[who]); pl = lum(pal.astype(float))
    idx = np.abs(lum(a.astype(float))[..., None] - pl).argmin(-1)
    a[m] = pal[idx[m]]
    if who == "haru":
        a[m & np.all(a == hx("11141f"), -1)] = hx("171d39")
    return int(m.sum())


def haru_eye(a, cx, cy, rx=9, ry=6):
    x0, y0, x1, y1 = cx - rx, cy - ry, cx + rx, cy + ry
    sub = a[y0:y1, x0:x1]
    r, g, b = (sub[..., i].astype(int) for i in range(3))
    m = (b > g + 12) & (b > r + 5)
    if m.sum() < 3: return None
    ramp(sub, m, HARU)
    ys, xs = np.nonzero(m); c = (int(round(xs.mean())) + x0, int(round(ys.mean())) + y0)
    for dy, dx in SMALL: a[c[1] + dy, c[0] + dx] = STAR
    return c


def skirt_green(a, box):
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1]
    r, g, b = (sub[..., i].astype(int) for i in range(3))
    m = (r > g + 40) & (r > b + 25)
    pal = np.array(GREEN); pl = lum(pal.astype(float))
    idx = np.abs(lum(sub.astype(float))[..., None] * 0.75 - pl).argmin(-1)
    sub[m] = pal[idx[m]]
    return int(m.sum())


def rain(a, seed=3):
    f = a.astype(float) / 255
    H, W, _ = f.shape
    L = f.mean(-1, keepdims=True)
    # 하늘(위쪽의 파랑·흰 구름)을 흐린 회색 하늘로
    yy = np.mgrid[0:H, 0:W][0]
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    sky = (yy < 100) & (((b > r + 0.1) & (L[..., 0] > 0.45)) | (L[..., 0] > 0.8)) & (yy < 60 + 0 * yy)
    sky |= (yy < 100) & (b > r + 0.12) & (L[..., 0] > 0.5)
    grey = np.array([0.60, 0.64, 0.70])
    f[sky] = grey * (0.75 + 0.3 * L[sky])
    f = (f * 0.5 + L * 0.5) * np.array([0.74, 0.79, 0.88])   # 흐린 날로
    rng = np.random.default_rng(seed)
    for _ in range(800):
        x, y, n = rng.integers(-20, W), rng.integers(-10, H), rng.integers(5, 12)
        for k in range(n):
            yy2, xx = y + k, x + k // 3
            if 0 <= yy2 < H and 0 <= xx < W:
                f[yy2, xx] = f[yy2, xx] * 0.35 + np.array([0.84, 0.88, 0.94]) * 0.65
    return (np.clip(f, 0, 1) * 255).astype(np.uint8)


# (누구, 시작점) / 하루 눈 가운데 / 치마 상자. 좌표는 480×270 기준
CFG = {
    "gaeul_first_page": dict(hair=[("gaeul", (235, 60))]),
    "gaeul_first_page_wake": dict(hair=[("gaeul", (300, 50))]),
    "gaeul_stairs_two": dict(hair=[("gaeul", (220, 50))]),
    "gaeul_station_kiss": dict(hair=[("gaeul", (180, 40))]),
    "gaeul_train_page": dict(hair=[("gaeul", (260, 50))]),
    "gaeul_ward_door": dict(hair=[("gaeul", (255, 40))]),
    "haru_after": dict(hair=[("haru", (250, 70), (190, 60, 330, 270))], eyes=[(240, 125), (268, 125)]),
    "haru_after_kiss": dict(hair=[("haru", (230, 50))]),
    "haru_lastnight": dict(hair=[("haru", (240, 30), (195, 25, 285, 215))], eyes=[(223, 85), (265, 85)], skirt=(180, 215, 310, 270)),
    "haru_morning_ward": dict(hair=[("haru", (220, 20))], eyes=[(207, 82), (250, 82)], skirt=(140, 235, 340, 270)),
    "haru_ward_door": dict(hair=[("haru", (290, 150))], eyes=[(253, 80)]),
    "true_confess": dict(hair=[("haru", (240, 40), (180, 0, 275, 200), 72, 30), ("gaeul", (140, 40))], eyes=[(225, 80), (255, 80)]),
    "true_name": dict(hair=[("haru", (240, 30)), ("gaeul", (370, 30))], eyes=[(225, 65), (265, 65)]),
    "true_photo": dict(hair=[("haru", (400, 50), (330, 40, 480, 200)), ("gaeul", (60, 70))], eyes=[(395, 70), (420, 70)]),
    "true_together": dict(hair=[("haru", (215, 60), (205, 40, 280, 140)), ("gaeul", (370, 40))], eyes=[(225, 100), (260, 100)]),
    "true_wake": dict(hair=[("haru", (240, 130), (180, 100, 300, 270)), ("gaeul", (420, 70))], eyes=[(225, 160), (262, 160)]),
    "true_ward": dict(hair=[("haru", (230, 95), (190, 40, 300, 160)), ("gaeul", (380, 70))]),
    "yeoreum_rain_track": dict(rain=True),
}

if __name__ == "__main__":
    os.makedirs(os.path.join(V, "fix"), exist_ok=True)
    for cid in json.load(open(os.path.join(V, "picks.json"))):
        a = np.array(Image.open(os.path.join(V, "px", cid + ".png")).convert("RGB"))
        cfg = CFG.get(cid, {})
        log = []
        for (cx, cy) in cfg.get("eyes", []):
            log.append(("eye", haru_eye(a, cx, cy)))
        for h in cfg.get("hair", []):
            log.append((h[0], recolor_hair(a, h[0], h[1], h[2] if len(h) > 2 else None, h[3] if len(h) > 3 else 72, h[4] if len(h) > 4 else False)))
        if "skirt" in cfg: log.append(("skirt", skirt_green(a, cfg["skirt"])))
        if cfg.get("rain"): a = rain(a)
        if log: print(cid, log)
        Image.fromarray(a).save(os.path.join(V, "fix", cid + ".png"))
