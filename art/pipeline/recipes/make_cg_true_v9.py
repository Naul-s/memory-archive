# -*- coding: utf-8 -*-
"""진 루트 4장 v9 (2026-12-02, 사용자: wake A·name B 채택, together·photo 다시. 하루 말고는 눈동자 문양 빼고 스탠딩과 똑같은 느낌).
v8 WAI 다듬기에서 별 눈동자가 셋 모두에게 번졌다(공통 태그에 star-shaped pupils). v9는
 1) 채택한 Anima 원본(wake s22, name s55)을 WAI로 다시 다듬되 별·X핀·떨림선 태그를 빼고 부정에 넣는다. 하루 별은 픽셀 단계에서 넣는다.
 2) together는 원고대로 밤·여름옷, 여름이 사진을 손바닥으로 누르는 구도. photo는 삼각대 단체 사진, 남자 머리는 화면 위로 잘림.
"""
import json, pathlib
HERE = pathlib.Path(__file__).parent
ROOT_OUT = HERE.parents[2] / "records" / "cg" / "v9"
ROOT_IN = HERE.parents[2] / "records" / "comfy" / "input"

# ---- Anima (새 구도) ----
QA = "masterpiece, best quality, safe, highres, newest, year 2025, original, anime screenshot, game cg"
NEGA = ("worst quality, low quality, artist name, blurry, jpeg artifacts, chromatic aberration, signature, watermark, text, letters, "
        "border, frame, bad hands, extra fingers, extra arms, nsfw, glasses, realistic, 3d, cropped head, out of frame, "
        "star-shaped pupils, symbol-shaped pupils, x hair ornament, emphasis lines")
HARU = "Haru: long straight jet-black hair to her waist, blunt straight-cut bangs, one thin braid beside her left cheek, round blue eyes"
YEO = "Yeoreum: warm chestnut brown hair in a high ponytail tied with an orange scrunchie, side-swept bangs, amber brown eyes, thick eyebrows, cheerful face"
GAE = "Gaeul: long soft pale lavender hair whose long side bangs cover her right eye, one loose braid over her left shoulder, sleepy half-closed lavender eyes, no hairclip"
STYLE = "Clean anime lineart, flat two-tone cel shading, plain eyes without any symbols."

def anima(tags, text, neg="", seeds=(11, 22, 33, 44, 55, 66)):
    return {"model": "anima", "wh": [1344, 768], "steps": 35, "cfg": 4.5, "sampler": "er_sde", "scheduler": "simple", "seeds": list(seeds),
            "face": {"denoise": 0.3}, "pos": QA + ", " + tags + ". " + text + " " + STYLE, "neg": NEGA + (", " + neg if neg else "")}

ANIMA = {
 "a_together": anima("3girls, night, lost and found room, fluorescent light, counter, leaning forward, determined, upper body, looking at viewer",
    "At night in a small lost-and-found room of an old school, lit by a single fluorescent lamp, with wooden shelves of cardboard boxes behind. "
    f"In the center, {YEO}, wearing a white short-sleeved school shirt, leans forward over a wooden reception counter toward the viewer with a determined, slightly teary face, "
    "pressing an old photograph flat on the counter with her right palm. Three paper forms lie on the counter. "
    f"Standing just behind her on the left, {HARU}, in a white short-sleeved sailor uniform with a navy collar and a light blue neckerchief, looks at her in surprise. "
    f"Standing just behind her on the right, {GAE}, in a cream cardigan with a yellow ribbon, looks down at the photograph calmly."),
 "a_photo": anima("3girls, 1boy, group photo, summer festival, evening, paper lanterns, festival banner, laughing, blush, peace sign, cowboy shot, looking at viewer",
    "A group photo taken by a camera on a tripod at a school summer festival in the evening, in front of a blank hand-made cloth banner hung between poles, with paper lanterns glowing. "
    "A tall boy in a plain white short-sleeved shirt stands in the middle; he is so tall that his head is cut off by the top edge of the picture, only his shoulders, chest and hands are visible. "
    f"Three girls crowd around him and laugh at the camera: on the left, {YEO}, in a white short-sleeved school shirt, hugging his arm and making a peace sign; "
    f"in front of him in the center, {HARU}, in a cream short-sleeved knit top and a light blue skirt, holding his sleeve and smiling with a blush; "
    f"on the right, {GAE}, in a loose light grey knit top, resting her hand on his shoulder with a small shy smile.",
    "boy's face, boy's head, text, sign, kanji"),
}
ARMS = {}
for k, v in ANIMA.items():
    ARMS[k] = v

# ---- WAI 다듬기 (채택한 원본) ----
QW = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, 3girls, multiple girls, original, game cg, official art"
NEGW = ("bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, "
        "multiple views, border, chibi, loli, child, glasses, 4girls, gradient, glossy, dark skin, 1boy, "
        "(star-shaped pupils:1.3), (symbol-shaped pupils:1.3), (sparkling eyes:1.2), +_+, heart-shaped pupils, "
        "(x hair ornament:1.2), (hairclip:1.1), emphasis lines, trembling, motion lines, squiggle, (purple eyes:0.8)")
G_W = "girl with light purple hair, hair over one eye, single braid over shoulder, half-closed eyes"
H_W = "girl with black hair, very long straight hair, hime cut, blunt bangs, blue eyes"
Y_W = "girl with brown hair, chestnut hair, high ponytail, orange scrunchie, brown eyes"
STY_W = "anime coloring, cel shading, clean lineart"

def wai(init, tags, neg_extra=""):
    return {"model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [11],
            "face": {"denoise": 0.25}, "init": init, "init_denoise": 0.38,
            "pos": QW + ", " + tags + ", " + STY_W, "neg": NEGW + (", " + neg_extra if neg_extra else "")}

ARMS["w9_wake_22"] = wai("cgv8_wake_22.png",
    f"pov, from below, three girls leaning over viewer, looking down at viewer, girl on left: {G_W}, cream cardigan, "
    f"girl in center: {H_W}, serafuku, girl on right: {Y_W}, white track jacket, tears of joy, smile, blush, hospital ceiling, morning light")
ARMS["w9_name_55"] = wai("cgv8_name_55.png",
    f"night, snow, three girls, duffel coat, girl on left: {Y_W}, orange scarf, girl in center: {H_W}, white scarf, own hands together, "
    f"girl on right: {G_W}, lavender scarf, crying, tears, smile, blush, window, snowing")

(HERE / "cg_true_v9.json").write_text(json.dumps({"round": "cg_true_v9", "seed": 11, "out": "records/cg/v9", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
print(list(ARMS))

# ---- 2차: 새 구도 후보를 WAI로 다듬기 (python make_cg_true_v9.py w2 together:11,33 photo:22,55) ----
import sys, shutil
if len(sys.argv) > 2 and sys.argv[1] == "w2":
    W2 = {}
    TAGS = {
     "together": f"night, lost and found room, fluorescent light, girl in center: {Y_W}, white shirt, short sleeves, leaning forward over counter, hand on photo, determined, open mouth, "
                 f"girl on left: {H_W}, serafuku, short sleeves, surprised, girl on right: {G_W}, cream cardigan, yellow ribbon, calm",
     "photo": f"1boy, group photo, summer festival, evening, paper lanterns, banner, head out of frame, girl on left: {Y_W}, white shirt, peace sign, laughing, "
              f"girl in center: {H_W}, cream top, light blue skirt, smile, blush, girl on right: {G_W}, grey knit top, shy smile",
    }
    for spec in sys.argv[2:]:
        scene, seeds = spec.split(":")
        for s in seeds.split(","):
            src = ROOT_OUT / f"a_{scene}_s{s}.png"; dst = ROOT_IN / f"cgv9_{scene}_{s}.png"
            shutil.copy(src, dst)
            W2[f"w9_{scene}_{s}"] = wai(dst.name, TAGS[scene], "boy's face" if scene == "photo" else "")
    (HERE / "cg_true_v9w.json").write_text(json.dumps({"round": "cg_true_v9w", "seed": 11, "out": "records/cg/v9/wai", "arms": W2}, ensure_ascii=False, indent=1), encoding="utf-8")
    print(list(W2))
