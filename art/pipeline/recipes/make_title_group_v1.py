# -*- coding: utf-8 -*-
"""타이틀 4차 2단계: 같은 배율로 모은 밑그림(title_group.png)을 WAI img2img로 한 장의 일러스트로 녹인다 (2026-12-02).
스탠딩 원본과 같은 모델·같은 화풍 블록(chars_flat: flat color, thick outlines, two-tone shading)이라 픽셀로 바꿨을 때 게임 캐릭터와 이어진다."""
import json, pathlib
HERE = pathlib.Path(__file__).parent
POS = ("masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, 3girls, multiple girls, original, "
       "girl on left: brown hair, high ponytail, orange scrunchie, hairclip, waving, open mouth, smile, white track jacket, dark red neck ribbon, "
       "girl in center: black hair, very long hair, hime cut, blunt bangs, single braid, grey eyes, blue eyes, star-shaped pupils, serafuku, light blue neckerchief, holding light blue notebook, gentle smile, "
       "girl on right: (light purple hair:1.2), lavender hair, purple eyes, single braid over shoulder, half-closed eyes, cream cardigan, sleeves past fingers, hands near chin, head tilt, smile, "
       "standing close together, upper body, looking at viewer, outdoors, school, red brick building, cherry blossoms, sunset, petals, warm rim light, "
       "official art, flat color, cel shading, thick outlines, clean lineart, simple coloring, two-tone shading")
NEG = ("bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, "
       "multiple views, border, chibi, loli, child, glasses, 4girls, extra people, 1boy, gradient, soft shading, glossy, detailed hair strands, dark skin, (blue hair:1.2), red eyes, white hair, silver hair, (pink hair:1.1)")
def arm(d, s): return {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal",
    "seeds": [11, 22, 33], "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]], "face": {"denoise": 0.25},
    "init": "title_group.png", "init_denoise": d, "pos": POS, "neg": NEG, "desc": s}
ARMS = {"group_40": arm(0.40, "타이틀 4차: 밑그림을 WAI로 녹임 (0.40, 눈·머리색 고정)")}
(HERE / "title_group_v1.json").write_text(json.dumps({"round": "title_group_v1", "seed": 11, "out": "records/title/v5", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
