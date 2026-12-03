# -*- coding: utf-8 -*-
"""타이틀 일러스트 3단계: 밑그림(배경 + 게임 스탠딩)을 Anima img2img로 한 장의 일러스트로 녹인다 (2026-12-02).
외형은 밑그림의 색과 형태를 따르고(denoise 0.45 / 0.6 두 단계), 프롬프트는 docs/08 디자인 그대로.
"""
import json, pathlib
HERE = pathlib.Path(__file__).parent
QA = "masterpiece, best quality, safe, highres, newest, year 2025, original, anime screenshot, game cg, 3girls, cat"
NEG = ("worst quality, low quality, artist name, blurry, jpeg artifacts, signature, watermark, text, letters, pixel art, pixelated, "
       "nsfw, glasses, realistic, 3d, extra people, 1boy, bad hands, extra fingers")
GIRLS = ("Left: Yeoreum, a cheerful tanned girl with chestnut brown hair in a high ponytail tied with an orange scrunchie and a green hair clip, open-mouthed grin, "
         "white shirt with a loose wine-red bow and an open white track jacket with green trim. "
         "Center, in front: Haru, a quiet girl with very long straight black hair, blunt bangs and one thin braid, blue-grey eyes with small yellow star highlights, gentle smile, "
         "white Japanese sailor uniform with a navy collar and a light blue neckerchief. "
         "Right: Gaeul, a sleepy-eyed older girl with pale lavender-grey hair in one loose braid over her left shoulder, a mole under her eye, soft smile, "
         "oversized cream cardigan with sleeves covering her hands and a mustard-yellow bow.")
STYLE = "Clean anime lineart, flat two-tone cel shading, warm light, the right side of the picture kept simple for a title menu."

def arm(desc, init, tags, scene, denoise, seeds=(11, 22)):
    return {"model": "anima", "wh": [1344, 768], "steps": 35, "cfg": 4.5, "sampler": "er_sde", "scheduler": "simple",
            "seeds": list(seeds), "init": init, "init_denoise": denoise, "face": {"denoise": 0.25},
            "pos": QA + ", " + tags + ". " + scene + " " + GIRLS + " " + STYLE, "neg": NEG, "desc": desc}

A_TAGS = "standing close together, upper body, looking at viewer, smile, outdoors, school, red brick, cherry blossoms, sunset, petals"
A_SCENE = ("Three high school girls stand close together on the left side of the picture in front of an old red-brick school building at sunset, under cherry blossom trees, looking at the viewer. "
           "An orange tabby cat sits at the bottom left.")
B_TAGS = "sitting side by side, behind desk, upper body, looking at viewer, smile, indoors, lost and found room, sunlight, window"
B_SCENE = ("Inside a small lost-and-found room of an old school, three high school girls sit side by side behind a long wooden desk on the left side of the picture, leaning forward and looking at the viewer with smiles. "
           "Warm spring sunlight comes through the window on the left; shelves of cardboard boxes stand on the right. An orange tabby cat sits on the desk next to an open ledger.")
ARMS = {
    "title_a_45": arm("타이틀 A: 밑그림을 녹임 (0.45, 원래 모습 많이 남김)", "title_collage_a.png", A_TAGS, A_SCENE, 0.45),
    "title_a_60": arm("타이틀 A: 밑그림을 녹임 (0.6, 더 일러스트답게)", "title_collage_a.png", A_TAGS, A_SCENE, 0.6),
    "title_b_45": arm("타이틀 B: 밑그림을 녹임 (0.45)", "title_collage_b.png", B_TAGS, B_SCENE, 0.45),
    "title_b_60": arm("타이틀 B: 밑그림을 녹임 (0.6)", "title_collage_b.png", B_TAGS, B_SCENE, 0.6),
}
out = HERE / "title_v2.json"
out.write_text(json.dumps({"round": "title_v2", "seed": 11, "out": "records/title/v2", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out)
