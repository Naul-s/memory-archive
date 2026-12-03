# -*- coding: utf-8 -*-
"""진 루트 '다시 찍은 사진' v11 (2026-12-02, 사용자: 예전 판이 너무 기괴함).
원고(t4_05): 다음 해 8월 자매축제 저녁 8시 반, 작년 그 자리 현수막 앞, 삼각대 타이머. 반장이 내 팔을 끌어당기고, 하루가 소매를 잡아 내리고, 선배 손이 어깨에.
구도: 1인칭(내 눈) — 남자를 그리지 않는다(얼굴·몸이 이상해지는 원인 제거). 내 팔·소매만 화면 아래에.
옷: 여름 summer(흰 반팔 교복+붉은 리본), 하루 casual(크림 니트+하늘 치마), 가을 casual(연회색 니트).
로컬 후보만(PixelLab 0): Anima(구도) 6장, WAI(그림체) 6장."""
import json, pathlib
HERE = pathlib.Path(__file__).parent

QA = "masterpiece, best quality, safe, highres, newest, year 2025, original, anime screenshot, game cg"
NEGA = ("worst quality, low quality, artist name, blurry, jpeg artifacts, signature, watermark, text, letters, border, frame, "
        "bad hands, extra fingers, extra arms, fused fingers, nsfw, glasses, realistic, 3d, boy's face, cropped head, "
        "star-shaped pupils, x hair ornament, 4girls")
HARU = "Haru: long straight jet-black hair to her waist, blunt straight-cut bangs, one thin braid, round blue eyes, wearing a cream short-sleeved knit top and a light blue skirt"
YEO = "Yeoreum: warm chestnut brown hair in a high ponytail with an orange scrunchie, amber brown eyes, wearing a white short-sleeved school shirt with a dark red ribbon"
GAE = "Gaeul: long soft pale lavender-grey hair, long side bangs covering her right eye, one loose braid over her left shoulder, sleepy half-closed eyes, wearing a loose light grey short-sleeved knit top"
TXT = ("First-person point of view of a boy standing at a summer school festival at night, warm paper lanterns glowing above, a small camera on a tripod a few steps ahead with its red self-timer light. "
       "Only the boy's own arms in white short sleeves are visible at the bottom of the picture; his face is never shown. "
       f"On the left, {YEO}, hugs his left arm tightly with both arms, laughing with a blush and making a peace sign toward the camera ahead. "
       f"In the center right, {HARU}, stands close in front and pulls down on his right sleeve, smiling shyly at the viewer. "
       f"On the right behind her, {GAE}, rests one hand on his right shoulder and smiles softly at the viewer. All three faces fully in the picture. "
       "Clean anime lineart, flat two-tone cel shading.")
ARMS = {"p11_anima": {"model": "anima", "wh": [1344, 768], "steps": 35, "cfg": 4.5, "sampler": "er_sde", "scheduler": "simple",
                      "seeds": [11, 22, 33, 44, 55, 66], "face": {"denoise": 0.3},
                      "pos": QA + ", 3girls, pov, pov hands, summer festival, night, paper lanterns, laughing, blush, peace sign, arm hug, upper body. " + TXT,
                      "neg": NEGA}}
QW = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, 3girls, multiple girls, original, game cg, official art"
TW = ("pov, pov hands, summer festival, night, paper lanterns, tripod camera, arm hug, holding another's sleeve, hand on another's shoulder, "
      "girl on left: brown hair, chestnut hair, high ponytail, orange scrunchie, brown eyes, white shirt, short sleeves, red neck ribbon, laughing, peace sign, hugging viewer's arm, "
      "girl in center: black hair, very long straight hair, hime cut, blunt bangs, single side braid, blue eyes, cream sweater, short sleeves, light blue skirt, shy smile, "
      "girl on right: light purple hair, grey hair, hair over one eye, single braid over shoulder, half-closed eyes, grey sweater, gentle smile, "
      "blush, looking at viewer, upper body, shiny hair, soft shading, detailed eyes")
NW = ("bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, extra arms, fused fingers, text, watermark, signature, "
      "chibi, loli, child, glasses, 4girls, 1boy, male face, (star-shaped pupils:1.2), x hair ornament")
ARMS["p11_wai"] = {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal",
                   "seeds": [11, 22, 33, 44, 55, 66], "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]],
                   "face": {"denoise": 0.35}, "pos": QW + ", " + TW, "neg": NW}
(HERE / "cg_true_v11p.json").write_text(json.dumps({"round": "cg_true_v11p", "seed": 11, "out": "records/cg/v11/photo", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
