# -*- coding: utf-8 -*-
"""이벤트 CG 나머지 29장 WAI 단계 (2026-12-02, 사용자: 나머지 진행, 하나하나 검수해서 장면·게임에 안 맞으면 고치기).
확정 구도 원본(art/cg/cg_sources.py)에서 img2img: 스탠딩 화풍 블록 + 스탠딩 색 태그 + 귀여운 얼굴 태그, 얼굴 보정 0.4.
장면 검수로 고친 것:
- 진 루트 6장: 외형이 우리 캐릭터와 다름(하루 단발 등) → 위치별 인물 묘사 + 0.6. true_wake는 침대에 여름이 누워 있어 구도부터 새로(text2img)
- 여름 빗속 트랙: 젖은 셔츠가 비침(15세) → 지퍼 올린 트랙 재킷
- 여름 계단 고백: 원고는 해 질 녘 빛, 그림은 밤 → 미리 노을빛으로 칠하고 0.55
- 가을 첫 장: 원고는 병실 침대 옆에 서서 수첩을 읽음, 그림은 교실 책상 → 새로(text2img)
"""
import json, pathlib, shutil, sys
HERE = pathlib.Path(__file__).parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / "art" / "cg"))
from cg_sources import source, IDS
v3 = json.loads((HERE / "cg_comp_v3.json").read_text(encoding="utf-8"))["arms"]
FLAT = "flat color, cel shading, thick outlines, clean lineart, simple coloring, two-tone shading"
FLAT_NEG = "gradient, soft shading, glossy, detailed hair strands"
CUTE = "cute, round face, large eyes, blush, pale skin"
CUTE_NEG = "mature female, sharp face, long face, tan, dark skin"
SWAPS = [("grey eyes, star-shaped pupils", "blue eyes, star-shaped pupils, sparkling eyes"),
         ("brown hair, chestnut hair", "brown hair, (orange hair:0.5), auburn hair"), ("brown eyes, thick eyebrows", "amber eyes, thick eyebrows"),
         ("grey hair, light purple hair", "(light purple hair:1.1), lavender hair, grey hair")]
STILL = {"bad_spring_hall", "spring_hall_back", "ledger_nextline", "ward_window_bobbypin", "ward_window_crane", "ward_window_flowers"}
# 진 루트: 원본(Anima) 속 자리별로 우리 캐릭터를 적는다
WHO = {"y": "girl with brown hair, (orange hair:0.5), high ponytail, orange scrunchie, hairclip, amber eyes",
       "h": "girl with black hair, very long straight hair, hime cut, blunt bangs, single side braid, blue eyes, star-shaped pupils",
       "g": "girl with (light purple hair:1.1), lavender hair, single braid over shoulder, half-closed eyes, purple eyes"}
TRUE = {"true_confess": "on left: " + WHO["g"] + ", in center: " + WHO["h"] + ", crying, on right: " + WHO["y"] + ", blanket",
        "true_name": "on left: " + WHO["y"] + ", orange scarf, in center: " + WHO["h"] + ", on right: " + WHO["g"] + ", light purple scarf",
        "true_photo": "on left: " + WHO["g"] + ", second from left: " + WHO["y"] + ", on right: " + WHO["h"] + ", serafuku",
        "true_together": "on left: " + WHO["y"] + ", white track jacket, in center: " + WHO["h"] + ", serafuku, on right: " + WHO["g"] + ", cream cardigan",
        "true_ward": "from behind, on left: girl with brown hair, (orange hair:0.5), high ponytail, orange scrunchie, white track jacket, in center: girl with black hair, very long straight hair reaching waist, sailor collar, on right: girl with (light purple hair:1.1), single braid, cream cardigan"}
NEW = {  # 구도부터 새로 (init 없음)
    "true_wake": ("masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, original, game cg, official art, " + FLAT + ", "
                  "3girls, multiple girls, pov, from below, viewer lying in hospital bed, three girls leaning over viewer, faces in a circle, looking down at viewer, "
                  "on left: " + WHO["h"] + ", serafuku, in center: " + WHO["y"] + ", on right: " + WHO["g"] + ", "
                  "tears of joy, smile, blush, hospital ceiling, ceiling light, morning light, " + CUTE,
                  "1boy, person lying in bed, girl lying in bed, solo"),
    "gaeul_first_page": ("masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, original, game cg, official art, " + FLAT + ", "
                         "1girl, solo, (light purple hair:1.1), lavender hair, grey hair, long hair, single braid, braid over shoulder, swept bangs, half-closed eyes, purple eyes, mole under eye, "
                         "school uniform, oversized cardigan, cream cardigan, sleeves past fingers, yellow neck ribbon, green blazer, green plaid skirt, "
                         "standing beside hospital bed, holding open notebook, reading notebook, looking down, gentle smile, hospital room, white sheets, window, "
                         "curtain half open, empty windowsill, winter morning light, upper body, " + CUTE, "sitting, desk, chair, flower"),
}
arms = {}
for cid in IDS:
    neg_base = v3[cid]["neg"] + ", " + FLAT_NEG
    if cid in NEW:
        pos, nadd = NEW[cid]
        arms[cid] = dict(model="wai", wh=[1344, 768], steps=28, cfg=6.0, sampler="euler_ancestral", scheduler="normal",
                         loras=[["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]], face={"denoise": 0.4},
                         seeds=[11, 22, 33], pos=pos, neg=neg_base + ", " + CUTE_NEG + ", " + nadd, desc=f"CG 새 구도: {cid}")
        continue
    a = dict(v3[cid])
    pos = a["pos"].replace("cinematic lighting, depth of field, anime coloring, cel shading", FLAT)
    for o, n in SWAPS: pos = pos.replace(o, n)
    neg = neg_base
    d, seeds = 0.40, [11, 22]
    init = f"cgpx4_{cid}.png"
    shutil.copy(source(cid), ROOT / "records" / "comfy" / "input" / init)
    if cid not in STILL:
        pos += ", " + CUTE; neg += ", " + CUTE_NEG
    if cid in TRUE:
        pos = pos.replace("different hairstyles, different hair colors", "different hairstyles, different hair colors, " + TRUE[cid])
        assert TRUE[cid] in pos, cid
        d, seeds = 0.60, [11, 22, 33]
    if cid == "yeoreum_rain_track":
        pos = pos.replace("gym uniform, white t-shirt, track jacket tied around waist, wet hair, wet clothes", "white track jacket, zipped track jacket, high collar, wet hair")
        neg += ", see-through, wet shirt, bra, cleavage, t-shirt"; d = 0.5
    if cid == "yeoreum_stairs_confess":
        pos = pos.replace("night, dim light", "sunset, warm orange sunlight, light on stairs, yellow flowers, holding hairpin")
        neg += ", night, darkness"; d, seeds, init = 0.55, [11, 22, 33], "cgpx4_yeoreum_stairs_confess_warm.png"
    if cid == "haru_after_kiss":
        d = 0.45
    a.update(pos=pos, neg=neg, init=init, init_denoise=d, seeds=seeds, face=None if cid in STILL else {"denoise": 0.4},
             loras=[["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]], desc=f"CG 픽셀판 원본: {cid} ({d})")
    if a["face"] is None: a.pop("face")
    arms[cid] = a
(HERE / "cg_px_v4.json").write_text(json.dumps({"round": "cg_px_v4", "seed": 11, "out": "records/cg/v4/wai", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
print(len(arms))
