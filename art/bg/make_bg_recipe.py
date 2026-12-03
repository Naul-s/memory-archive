# -*- coding: utf-8 -*-
"""bg_specs.py → ComfyUI(Anima) 레시피. 사용: python art/bg/make_bg_recipe.py [ID ...] > recipe.json"""
import json, os, sys

sys.path.insert(0, os.path.dirname(__file__))
import bg_specs as b

STYLE = ("Clean anime background art for a visual novel, with flat colors, hard-edged cel shadows, bold simple shapes and few small details. "
         "Nobody is in the picture. The lower middle of the picture is open floor or ground.")
NEG = ("worst quality, low quality, artist name, blurry, jpeg artifacts, signature, watermark, text, letters, writing, sign text, "
       "1girl, 1boy, person, people, character, human, crowd, photo, realistic, 3d, noise, cluttered")

ids = sys.argv[1:] or list(b.BG)
arms = {}
for i in ids:
    place, time = b.BG[i]
    pt, ps = b.PLACE[place]
    tt, ts = b.TIME[time]
    pos = ("masterpiece, best quality, safe, highres, newest, year 2025, scenery, no humans, anime screenshot, "
           + pt + ", " + tt + ". " + ps + " " + ts + " " + STYLE)
    arms[i] = {"model": "anima", "pos": pos, "neg": NEG, "wh": [1344, 768], "steps": 35, "cfg": 4.5,
               "sampler": "er_sde", "scheduler": "simple", "seeds": [22]}
print(json.dumps({"round": "bg_v1", "seed": 22, "out": "records/bg/v1/src", "arms": arms}, ensure_ascii=False, indent=1))
