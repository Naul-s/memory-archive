# -*- coding: utf-8 -*-
"""진 루트 v10 (2026-12-02, 사용자: v6·v7 픽셀 그림체가 좋다, 잘못된 포즈만 바꾸면 된다, v8·v9 일러스트 그림체는 별로).
같이 찾자·사진: v9 Anima에서 연기·구도가 좋은 판을 v6·v7과 같은 'WAI 미연시 그림체'로 강하게 다시 칠한다(0.5~0.6, 눈 LoRA, 스탠딩 태그).
별 태그는 넣지 않고 부정에. 이후 PixelLab 기본 변환 → fix_cg_v10.py로 눈 손질."""
import json, pathlib
HERE = pathlib.Path(__file__).parent
Q = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, 3girls, multiple girls, original, game cg, official art"
NEG = ("bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, "
       "multiple views, border, chibi, loli, child, glasses, 4girls, dark skin, (star-shaped pupils:1.3), (symbol-shaped pupils:1.3), heart-shaped pupils, "
       "flat color, anime screenshot")
Y = "girl with brown hair, chestnut hair, high ponytail, orange scrunchie, swept bangs, brown eyes, thick eyebrows"
H = "girl with black hair, very long straight hair, hime cut, blunt bangs, single side braid, blue eyes"
G = "girl with light purple hair, grey hair, long hair, hair over one eye, single braid over shoulder, half-closed eyes, purple eyes"
STY = "shiny hair, soft shading, detailed eyes, blush"

def wai(init, tags, den, extra_neg=""):
    return {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [11],
            "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]], "face": {"denoise": 0.4},
            "init": init, "init_denoise": den, "pos": Q + ", " + tags + ", " + STY, "neg": NEG + (", " + extra_neg if extra_neg else "")}

TOG = (f"night, lost and found room, fluorescent light, cardboard boxes on shelves, wooden counter, "
       f"girl in center: {Y}, white shirt, short sleeves, leaning forward over counter, hand on photo, teary eyes, open mouth, earnest, "
       f"girl on left: {H}, serafuku, short sleeves, sailor collar, light blue neckerchief, surprised, "
       f"girl on right: {G}, cream cardigan, yellow neck ribbon, calm")
ARMS = {}
for den in (0.5, 0.6):
    ARMS[f"t10_together_11_{int(den*100)}"] = wai("cgv9_together_11.png", TOG, den, "angry, shouting")
(HERE / "cg_true_v10.json").write_text(json.dumps({"round": "cg_true_v10", "seed": 11, "out": "records/cg/v10/wai", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
print(list(ARMS))
