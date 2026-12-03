# -*- coding: utf-8 -*-
"""CG 고르기용 다른 후보(다른 시드) 색 손질 (2026-12-02). records/cg/alt/px/{ID}__{시드}.png → records/cg/alt/fix/.
fix_cg_v4.py와 같은 규칙과 좌표(구도가 같은 원본에서 시드만 다름). 처음 5장은 여기서 좌표를 준다."""
import os, sys, json
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from fix_cg_v4 import CFG as CFG4, recolor_hair, haru_eye, skirt_green, rain
from fix_cg_v1 import GAE, ramp

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
A = os.path.join(ROOT, "records", "cg", "alt")


def gaeul_eye(a, cx, cy, rx=9, ry=6):
    sub = a[cy - ry:cy + ry, cx - rx:cx + rx]
    r, g, b = (sub[..., i].astype(int) for i in range(3))
    m = (b > g + 12) & (b > r - 30) & ~((r > 200) & (g > 200) & (b > 200))
    if m.sum() < 3: return None
    ramp(sub, m, GAE); return int(m.sum())


def purple_box(a, box):
    """상자 안의 보라·분홍 머리를 회보라 팔레트로 (진한 보라는 이어진 덩어리 찾기가 끊겨서 상자로)."""
    from fix_cg_v1 import HAIR, lum
    x0, y0, x1, y1 = box
    sub = a[y0:y1, x0:x1]
    r, g, b = (sub[..., i].astype(int) for i in range(3))
    m = (b > g + 15) & (r > g + 5) & (r - b < 60)
    pal = np.array(HAIR["gaeul"]); pl = lum(pal.astype(float))
    idx = np.abs(lum(sub.astype(float))[..., None] - pl).argmin(-1)
    sub[m] = pal[idx[m]]
    return int(m.sum())


CFG = dict(CFG4)
CFG.update({
    "haru_cranes": dict(hair=[("haru", (150, 30), (70, 0, 216, 270))], eyes=[(181, 66), (200, 73)]),
    "haru_sea_cry": dict(hair=[("haru", (225, 30), (185, 0, 420, 270), 46)], eyes=[(226, 62)]),
    "gaeul_blackout_hand": dict(geyes=[(220, 87), (264, 85)], pbox=(150, 0, 330, 210)),
    "gaeul_first_page": dict(hair=[("gaeul", (230, 40))]),
    "gaeul_bookmark_window": dict(hair=[("gaeul", (250, 30))], geyes=[(241, 73), (272, 64)]),
})

if __name__ == "__main__":
    os.makedirs(os.path.join(A, "fix"), exist_ok=True)
    for f in sorted(os.listdir(os.path.join(A, "px"))):
        cid = f.split("__")[0]
        a = np.array(Image.open(os.path.join(A, "px", f)).convert("RGB"))
        cfg = CFG.get(cid, {}); log = []
        for (cx, cy) in cfg.get("eyes", []): log.append(("eye", haru_eye(a, cx, cy)))
        for (cx, cy) in cfg.get("geyes", []): log.append(("geye", gaeul_eye(a, cx, cy)))
        for h in cfg.get("hair", []):
            log.append((h[0], recolor_hair(a, h[0], h[1], h[2] if len(h) > 2 else None, h[3] if len(h) > 3 else 72, h[4] if len(h) > 4 else False)))
        if "pbox" in cfg: log.append(("pbox", purple_box(a, cfg["pbox"])))
        if "skirt" in cfg: log.append(("skirt", skirt_green(a, cfg["skirt"])))
        if cfg.get("rain"): a = rain(a)
        if log: print(f, log)
        Image.fromarray(a).save(os.path.join(A, "fix", f))
