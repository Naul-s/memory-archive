# -*- coding: utf-8 -*-
"""이벤트 CG 픽셀판 1차 5장 (2026-12-02, 사용자: "일단 5장만").
확정 구도(picks_v3)의 WAI 그림을 타이틀과 같은 흐름으로: WAI img2img 0.40(스탠딩과 같은 화풍 블록 + 스탠딩 색 태그) → PixelLab → 이어 붙이기 → 색 맞추기.
고른 그림: 하루 종이학(r1=v3 s606), 하루 바다(o=2차 b), 여름 바통(w1=v3 s606), 가을 정전(w2=v3 s707, 얼굴에 묻은 것 빼기), 가을 책갈피(o=2차 b).
"""
import json, pathlib, shutil
HERE = pathlib.Path(__file__).parent
ROOT = HERE.parents[2]
v3 = json.loads((HERE / "cg_comp_v3.json").read_text(encoding="utf-8"))["arms"]
SRC = {"haru_cranes": "records/cg_comp/v3/haru_cranes_s606.png",
       "haru_sea_cry": "records/comfy/input/cgpick_haru_sea_cry.png",
       "yeoreum_baton_hand": "records/cg_comp/v3/yeoreum_baton_hand_s606.png",
       "gaeul_blackout_hand": "records/cg_comp/v3/gaeul_blackout_hand_s707.png",
       "gaeul_bookmark_window": "records/comfy/input/cgpick_gaeul_bookmark_window.png"}
FLAT = "flat color, cel shading, thick outlines, clean lineart, simple coloring, two-tone shading"
FLAT_NEG = "gradient, soft shading, glossy, detailed hair strands"
# 스탠딩 색에 가깝게 (하루 남흑 머리·파란 눈+별, 여름 주황빛 갈색 머리·호박색 눈, 가을 회보라 머리)
SWAP = {"haru": [("grey eyes, star-shaped pupils", "blue eyes, star-shaped pupils, sparkling eyes")],
        "yeoreum": [("brown hair, chestnut hair", "brown hair, (orange hair:0.5), auburn hair"), ("brown eyes", "amber eyes, orange eyes")],
        "gaeul": [("grey hair, light purple hair", "(light purple hair:1.1), lavender hair, grey hair")]}
EXTRA_NEG = {"gaeul_blackout_hand": "dirty face, facial mark, stain on face, white liquid, tears, face paint"}
inp = ROOT / "records" / "comfy" / "input"
arms = {}
for cid, src in SRC.items():
    shutil.copy(ROOT / src, inp / f"cgpx_{cid}.png")
    a = v3[cid]
    pos = a["pos"].replace("cinematic lighting, depth of field, anime coloring, cel shading", FLAT)
    for o, n in SWAP[cid.split("_")[0]]:
        assert o in pos, (cid, o); pos = pos.replace(o, n)
    neg = a["neg"] + ", " + FLAT_NEG + (", " + EXTRA_NEG[cid] if cid in EXTRA_NEG else "")
    arms[cid] = {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal",
                 "seeds": [11, 22], "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]],
                 "face": {"denoise": 0.25}, "init": f"cgpx_{cid}.png", "init_denoise": 0.40, "pos": pos, "neg": neg,
                 "desc": f"CG 픽셀판 원본: {cid} (img2img 0.40)"}
out = HERE / "cg_px_v1.json"
out.write_text(json.dumps({"round": "cg_px_v1", "seed": 11, "out": "records/cg/v1/wai", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out)
