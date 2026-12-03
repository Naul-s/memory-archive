# -*- coding: utf-8 -*-
"""진 루트 4장 다시 (2026-12-02, 사용자: 왜곡·구도 이상·잘림). v6의 문제와 이번 구도:
- 깨어남: 얼굴이 양끝에서 잘리고 너무 가까움 → 세 얼굴을 조금 작게, 머리가 모두 화면 안, 손은 보이지 않게(가슴 위 초상)
- 같이 찾자: 종이를 든 손이 뭉개짐 → 손은 접수대 아래로(팔을 내림), 종이 석 장은 접수대 위에 놓인 배경으로
- 이름: 뻗은 손 여섯 개가 뒤틀림 → 하루만 앞에서 두 손을 가슴에 모으고 이름을 부름, 여름·가을은 뒤에서 팔을 내리고 울며 웃음
- 사진: 아무도 그를 붙잡지 않음 → 그(뒷모습, 어깨 위)에게 셋이 바짝 붙어 카메라를 봄. 여름은 그의 팔에 팔짱, 하루는 그의 소매를 잡음,
  가을은 그 뒤에서 어깨 너머로 얼굴을 내밂 — 이 장면만 셋+그를 한 번에 그리고(접촉이 필요), 얼굴은 나중에 인페인트로 맞춘다
인물은 스탠딩 프롬프트(make_cg_true_v6.ID/UNI/COAT/NEG)를 그대로 쓴다."""
import json, pathlib, importlib.util
HERE = pathlib.Path(__file__).parent
spec = importlib.util.spec_from_file_location("m", HERE / "make_cg_true_v6.py"); m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
Q, TAIL, ID, UNI, COAT, NEG, SUMMER = m.Q, m.TAIL, m.ID, m.UNI, m.COAT, m.NEG, m.SUMMER
NOHAND = ", hands out of frame, no hands"
POSE = {
 "wake": {c: (UNI, "portrait, upper body, from below, leaning forward, looking down at viewer, head tilt, " + e + NOHAND)
          for c, e in (("h", "tears of joy, gentle smile, closed mouth, blush"), ("y", "tears of joy, big smile, open mouth, blush"), ("g", "tears, soft smile, closed mouth, blush"))},
 "together": {c: (UNI, "upper body, standing, arms at sides, facing viewer, looking at viewer, " + e)
              for c, e in (("h", "serious, closed mouth"), ("y", "determined, slight smile, closed mouth"), ("g", "calm, slight smile, closed mouth"))},
 "name": {"h": (COAT, "upper body, standing, hands clasped together at chest, own hands together, tears, crying, smile, open mouth, calling out, looking at viewer"),
          "y": (COAT, "upper body, standing, arms at sides, tears, crying, smile, looking at viewer" + NOHAND),
          "g": (COAT, "upper body, standing, arms at sides, tears, gentle smile, looking at viewer" + NOHAND)},
}
arms = {}
for scene, ppl in POSE.items():
    for c, (cloth, pose) in ppl.items():
        arms[f"{scene}_{c}"] = {"model": "wai", "wh": [832, 1216], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal",
            "seeds": [11, 22, 33], "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.6, 0.6]], "face": {"denoise": 0.35},
            "pos": Q + ID[c] + ", " + cloth[c] + ", " + pose + TAIL, "neg": NEG[c] + ", bad hands, extra hands, extra arms", "desc": f"진 {scene}: {c}"}
BGQ = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, original, game cg, official art, scenery, no humans, anime coloring, cel shading, "
arms["bg_together"] = {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [11, 22, 33],
    "pos": BGQ + "lost and found room in an old school building, wooden shelves with cardboard boxes in background, long wooden reception counter across the bottom of the image in foreground, three sheets of paper lying on the counter, one old photograph on the counter, evening, warm sunlight from window, eye level",
    "neg": "bad quality, worst quality, nsfw, lowres, text, watermark, 1girl, 1boy, people, person, readable text", "desc": "같이 찾자 배경: 접수대가 앞"}
P_POS = (Q.replace("1girl, solo, ", "3girls, 1boy, multiple girls, ") + "group photo, summer festival at night, paper lanterns, "
         "boy in center seen from behind, back view, back of head, short dark brown hair, white short-sleeved shirt, faceless male, "
         "girl on left of boy: brown hair, high ponytail, orange scrunchie, hairclip, white shirt, dark red neck ribbon, green plaid skirt, hugging boy's arm, laughing, "
         "girl on right of boy: black hair, very long straight hair, hime cut, blunt bangs, serafuku, white shirt, short sleeves, blue sailor collar, holding boy's sleeve, smile, "
         "girl behind boy: light purple hair, grey hair, hair over one eye, single braid, cream cardigan, peeking over boy's shoulder, hand on boy's shoulder, laughing, "
         "everyone looking at viewer, camera flash, cowboy shot, anime coloring, cel shading")
arms["photo_group"] = {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [11, 22, 33, 44, 55, 66],
    "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]],
    "pos": P_POS, "neg": "bad quality, worst quality, worst detail, sketch, nsfw, lowres, bad anatomy, bad hands, extra fingers, extra arms, text, watermark, signature, multiple views, chibi, loli, child, male face, boy looking at viewer, looking back, 4girls, japanese text, sign, kanji, red hair, orange hair, white hair",
    "desc": "진 사진: 셋+그 한 번에 (접촉 때문에)"}
(HERE / "cg_true_v7.json").write_text(json.dumps({"round": "cg_true_v7", "seed": 11, "out": "records/cg/v7/parts", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
print(len(arms))
