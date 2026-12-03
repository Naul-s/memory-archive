# -*- coding: utf-8 -*-
"""진 루트 CG 4장 + 가을 책갈피 다시 (2026-12-02, 사용자: 머리 스타일이 다르거나 얼굴 왜곡·얼굴이 다름).
타이틀 4차 방식: 게임 스탠딩을 만든 프롬프트(chars_v1 haru_c2 / chars_v1b yeoreum2 / chars_v1 gaeul)에서 포즈·표정·옷만 바꿔
인물을 한 명씩 회색 배경에 그린다 → (다음 단계) 인물 없는 배경 위에 같은 배율로 모아 WAI img2img로 녹인다."""
import json, pathlib
HERE = pathlib.Path(__file__).parent
Q = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, 1girl, solo, original, "
TAIL = ", shiny hair, game cg, official art, soft shading, detailed eyes, simple background, grey background"
ID = {"h": "black hair, very long hair, straight hair, hime cut, blunt bangs, single braid, side braid, hair tie, blue eyes, tareme, star-shaped pupils, sparkling eyes",
      "y": "brown hair, chestnut hair, high ponytail, long hair, swept bangs, x hair ornament, hairclip, orange scrunchie, brown eyes, round eyes, thick eyebrows, (tan:0.4)",
      "g": "grey hair, light purple hair, long hair, single braid, braid over shoulder, swept bangs, hair over one eye, half-closed eyes, sleepy eyes, purple eyes, mole under eye"}
UNI = {"h": "serafuku, white shirt, long sleeves, blue sailor collar, light blue neckerchief, blue skirt, pleated skirt",
       "y": "school uniform, white shirt, collared shirt, dark red neck ribbon, open jacket, white track jacket, green stripes, green plaid skirt, pleated skirt",
       "g": "school uniform, oversized cardigan, cream cardigan, sleeves past fingers, yellow neck ribbon, green blazer, green plaid skirt, pleated skirt"}
SUMMER = {"h": "serafuku, white shirt, short sleeves, blue sailor collar, light blue neckerchief, blue skirt, pleated skirt",
          "y": "school uniform, white shirt, short sleeves, collared shirt, dark red neck ribbon, green plaid skirt, pleated skirt",
          "g": "school uniform, cream cardigan, sleeves past fingers, yellow neck ribbon, white shirt, green plaid skirt, pleated skirt"}
COAT = {"h": "navy duffel coat, white scarf", "y": "navy duffel coat, orange scarf", "g": "navy duffel coat, light purple scarf, sleeves past fingers"}
NEG = {"h": "bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, multiple views, border, chibi, loli, child, glasses, messy hair, floating hair, hair strand, ahoge, antenna hair, wind, wavy hair, hair spread out, hair flaps, (blue hair:1.2), multicolored hair, twin braids, thick braid, short hair, brown hair",
       "y": "bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, multiple views, border, chibi, loli, child, glasses, messy hair, floating hair, hair strand, ahoge, antenna hair, wind, wavy hair, hair spread out, hair flaps, twin tails, low ponytail, braid, blonde hair, red hair, orange hair, dark skin, dark-skinned female",
       "g": "bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, multiple views, border, chibi, loli, child, glasses, messy hair, floating hair, hair strand, ahoge, antenna hair, wind, hair spread out, hair flaps, twin braids, short hair, white hair, pink hair, blunt bangs, hairclip, hair ornament"}
# 장면별 (인물, 옷, 포즈·표정)
POSE = {
 "wake": {"h": (UNI, "upper body, from below, leaning over viewer, looking down at viewer, tears of joy, smile, closed mouth, blush"),
          "y": (UNI, "upper body, from below, leaning over viewer, looking down at viewer, tears of joy, big smile, blush, head tilt"),
          "g": (UNI, "upper body, from below, leaning over viewer, looking down at viewer, tears, gentle smile, closed mouth, blush, head tilt")},
 "together": {"h": (UNI, "upper body, standing, holding paper with both hands, holding form in front of chest, serious, closed mouth, looking at viewer"),
              "y": (UNI, "upper body, standing, holding paper with both hands, holding form in front of chest, determined, open mouth, looking at viewer"),
              "g": (UNI, "upper body, standing, holding paper with both hands, holding form in front of chest, calm, closed mouth, looking at viewer")},
 "name": {"h": (COAT, "upper body, reaching toward viewer, outstretched hand, calling out, open mouth, tears, looking at viewer"),
          "y": (COAT, "upper body, reaching toward viewer, outstretched hand, calling out, open mouth, tears, looking at viewer"),
          "g": (COAT, "upper body, reaching toward viewer, outstretched hand, calling out, open mouth, tears, looking at viewer")},
 "photo": {"h": (SUMMER, "cowboy shot, standing, hugging arm, leaning on someone, smile, open mouth, blush, looking at viewer, from side"),
           "y": (SUMMER, "cowboy shot, standing, hugging arm, laughing, open mouth, closed eyes, blush, looking at viewer"),
           "g": (SUMMER, "cowboy shot, standing, hands near mouth, sleeves past fingers, laughing, closed eyes, blush, looking at viewer")},
}
arms = {}
for scene, ppl in POSE.items():
    for c, (cloth, pose) in ppl.items():
        arms[f"{scene}_{c}"] = {"model": "wai", "wh": [832, 1216], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal",
            "seeds": [11, 22, 33], "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.6, 0.6]], "face": {"denoise": 0.35},
            "pos": Q + ID[c] + ", " + cloth[c] + ", " + pose + TAIL, "neg": NEG[c], "desc": f"진 루트 {scene}: {c} 따로"}
arms["photo_boy"] = {"model": "wai", "wh": [832, 1216], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [11, 22],
    "pos": "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, 1boy, solo, original, from behind, back view, short dark brown hair, white shirt, short sleeves, black pants, cowboy shot, standing, arms slightly apart, simple background, grey background, game cg, official art",
    "neg": "bad quality, worst quality, nsfw, lowres, text, watermark, face, looking at viewer, looking back, 1girl", "desc": "진 사진: 그 (뒷모습)"}
BGQ = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, original, game cg, official art, scenery, no humans, anime coloring, cel shading, "
BG = {"wake": "hospital room ceiling, view from below, from below, ceiling light, fluorescent light, white ceiling, curtain rail, morning light",
      "together": "lost and found room, old school building, wooden shelves with cardboard boxes, wooden reception counter in foreground, evening, warm sunlight from window",
      "name": "lost and found room at night, old school building, wooden shelves, window, snow falling outside, moonlight, dark blue night",
      "photo": "summer festival at night, paper lanterns, festival stalls, crowd in distance, warm orange light, stone path"}
for k, v in BG.items():
    arms[f"bg_{k}"] = {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [11, 22],
        "pos": BGQ + v, "neg": "bad quality, worst quality, nsfw, lowres, text, watermark, 1girl, 1boy, people, person", "desc": f"배경 {k}"}
(HERE / "cg_true_v6.json").write_text(json.dumps({"round": "cg_true_v6", "seed": 11, "out": "records/cg/v6/parts", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
print(len(arms))
