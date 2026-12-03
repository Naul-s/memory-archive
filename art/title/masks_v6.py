# -*- coding: utf-8 -*-
"""타이틀 4차 인물 영역 (640x360 좌표). compose_group.py가 놓은 세 사람 자리(가려짐 순서 반영)를 픽셀 화면 크기로 줄인다.
WAI img2img 0.40은 위치를 거의 지키므로 색을 고칠 때 '누구의 픽셀인지' 가르는 데 쓴다. 가장자리는 2px 넓힌다."""
import os, sys
import numpy as np
from PIL import Image, ImageFilter
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "art", "title"))
import compose_group as cg

def masks():
    W, H = 1344, 768
    lay = {}
    for key, name, mirror, pos in (("yeoreum", "yeoreum_title_s66.png", True, (-30, 120)),
                                   ("gaeul", "gaeul_title_s66.png", False, (356, 124)),
                                   ("haru", "haru_title_s74.png", False, (160, 138))):
        im = cg.cut(name, mirror)
        canvas = Image.new("L", (W, H), 0)
        canvas.paste(im.getchannel("A"), pos)
        lay[key] = np.array(canvas.crop((0, 6, 1344, 762)).resize((640, 360), Image.BILINEAR)) > 100
    # 앞에 있는 사람이 뒤를 가린다: 반장 < 선배 < 하루
    out = {"haru": lay["haru"]}
    out["gaeul"] = lay["gaeul"] & ~lay["haru"]
    out["yeoreum"] = lay["yeoreum"] & ~lay["haru"] & ~lay["gaeul"]
    return out

if __name__ == "__main__":
    m = masks()
    vis = np.zeros((360, 640, 3), np.uint8)
    vis[m["yeoreum"]] = (230, 120, 40); vis[m["haru"]] = (40, 60, 200); vis[m["gaeul"]] = (170, 140, 220)
    base = np.array(Image.open(os.path.join(ROOT, "records/title/v6/title_v6_640.png")).convert("RGB"))
    Image.fromarray((base * 0.5 + vis * 0.5).astype(np.uint8)).resize((1280, 720), Image.NEAREST).save(os.path.join(ROOT, "records/title/v6/masks_vis.png"))
    np.savez_compressed(os.path.join(ROOT, "records/title/v6/masks.npz"), **m)
