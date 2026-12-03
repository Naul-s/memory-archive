# -*- coding: utf-8 -*-
"""진 루트 4장 일러스트만 다시 (2026-12-02, 사용자: v6·v7 모두 별로, 일러스트만 다시 뽑기).
Anima(세 사람 장면을 문장으로 자리별로 나눠 적으면 따라옴) txt2img, 인물 묘사는 게임 스탠딩에 맞춤.
구도는 손이 꼬이거나 얼굴이 잘리지 않게: 머리가 모두 화면 안, 뻗은 손 없음."""
import json, pathlib
HERE = pathlib.Path(__file__).parent
QA = "masterpiece, best quality, safe, highres, newest, year 2025, original, anime screenshot, game cg"
NEGA = ("worst quality, low quality, artist name, blurry, jpeg artifacts, chromatic aberration, signature, watermark, text, letters, "
        "border, frame, bad hands, extra fingers, extra arms, nsfw, glasses, realistic, 3d, cropped head, out of frame")
HARU = "Haru: long straight jet-black hair to her waist, blunt straight-cut bangs, one thin braid beside her right cheek, round blue eyes"
YEO = "Yeoreum: chestnut brown hair in a high ponytail tied with an orange scrunchie, a small yellow X-shaped hairclip in her side-swept bangs, brown eyes, thick eyebrows"
GAE = "Gaeul: long soft pale lavender-grey hair whose long side bangs cover her right eye, one loose braid over her left shoulder, sleepy half-closed purple eyes, no hairclip"
U_H = "white long-sleeved sailor uniform with a navy collar and a light blue neckerchief"
U_Y = "white track jacket with green stripes open over a white shirt with a dark red neck ribbon"
U_G = "oversized cream cardigan with sleeves covering her hands over a white shirt with a yellow ribbon"
STYLE = "Clean anime lineart, flat two-tone cel shading."

def anima(tags, text, neg="", seeds=(11, 22, 33, 44, 55, 66)):
    return {"model": "anima", "wh": [1344, 768], "steps": 35, "cfg": 4.5, "sampler": "er_sde", "scheduler": "simple", "seeds": list(seeds),
            "face": {"denoise": 0.3}, "pos": QA + ", " + tags + ". " + text + " " + STYLE, "neg": NEGA + (", " + neg if neg else "")}

ARMS = {
 "a_wake": anima("3girls, pov, from below, looking down at viewer, hospital ceiling, morning light, tears of joy, smile, upper body",
    "Point of view of a patient lying in a hospital bed and looking up at the white ceiling. Three girls lean over the bed and look down at the viewer with tears of joy and gentle smiles. "
    f"All three heads are fully inside the picture, with ceiling visible above them; no hands are visible. Left: {GAE}, wearing an {U_G}. Center, slightly closer: {HARU}, wearing a {U_H}. Right: {YEO}, wearing a {U_Y}."),
 "a_together": anima("3girls, standing side by side, behind counter, lost and found room, evening, upper body, looking at viewer",
    "Inside a small lost-and-found room of an old school with wooden shelves of cardboard boxes, three girls stand side by side behind a long wooden reception counter, looking at the viewer with determined faces. "
    "Three paper forms and one old photograph lie flat on the counter in front of them. Their arms are lowered and their hands are hidden behind the counter. "
    f"Left: {YEO}, wearing a {U_Y}. Center: {HARU}, wearing a {U_H}. Right: {GAE}, wearing an {U_G}. Warm evening sunlight through the window."),
 "a_name": anima("3girls, night, snow, lost and found room, tears, smile, upper body, looking at viewer, duffel coat, scarf",
    "On a snowy night in a dark lost-and-found room lit by moonlight from the window, three girls in navy duffel coats face the viewer. "
    f"In the center front, larger: {HARU}, with a white scarf, both hands clasped together at her chest, tears in her eyes, calling out a name with a trembling smile. "
    f"Behind her on the left: {YEO}, with an orange scarf, crying and smiling. Behind her on the right: {GAE}, with a lavender scarf, smiling softly with tears. Their arms are down."),
 "a_photo": anima("3girls, 1boy, summer festival, night, paper lanterns, group photo, laughing, boy from behind, cowboy shot",
    "A summer night festival lit by rows of paper lanterns. A boy in a white short-sleeved shirt stands in the center with his back to the viewer, his face never visible. "
    f"Three girls crowd around him for a photo, laughing and blushing at the camera: on his left, {YEO}, in a white short-sleeved shirt with a dark red ribbon, hugging his arm and making a peace sign; "
    f"on his right, {HARU}, in a white short-sleeved sailor uniform with a navy collar, holding his sleeve; peeking over his shoulder from behind, {GAE}, in a cream cardigan.", "boy's face, text, sign, kanji"),
}
(HERE / "cg_true_v8.json").write_text(json.dumps({"round": "cg_true_v8", "seed": 11, "out": "records/cg/v8/anima", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
