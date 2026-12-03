# -*- coding: utf-8 -*-
"""구도 4차 (2026-12-02): 3차에서 WAI가 끝내 못 한 장면을 Anima로.
- 셋이 함께인 장면(타이틀 A, 진 루트 6장): Anima는 문장으로 사람마다 자리와 외형을 나눠 적으면 따라온다 [미확인 → 이번에 시험]
- 키스 장면: 그는 역광 실루엣(하루 c안에서 성공)이나 노트 뒤로
- 소품(종이학, 실핀): 가까이에서 소품 하나에 초점
"""
import json, pathlib
HERE = pathlib.Path(__file__).parent
QA = "masterpiece, best quality, safe, highres, newest, year 2025, original, anime screenshot, game cg"
NEGA = ("worst quality, low quality, artist name, blurry, jpeg artifacts, chromatic aberration, signature, watermark, text, letters, "
        "border, frame, bad hands, extra fingers, nsfw, glasses, realistic, 3d")
HARU = "Haru, a Japanese girl with waist-length straight black hair, blunt bangs and one thin braid beside her right cheek, wearing a white sailor uniform with a navy collar and a light blue neckerchief"
HARU_KR = "Haru, a girl with waist-length straight black hair, blunt bangs and one thin braid, wearing a dark green school blazer with a wine-red ribbon"
YEO = "Yeoreum, a cheerful girl with chestnut brown hair in a high ponytail tied with an orange scrunchie and a hairclip in her bangs, wearing a white track jacket over a white shirt and a green plaid skirt"
GAE = "Gaeul, a sleepy-eyed older girl with pale lavender-grey hair in one loose braid over her left shoulder, wearing an oversized cream cardigan with sleeves covering her hands over a green blazer"
WINTER = "All three wear charcoal duffel coats and scarves: Yeoreum an orange scarf, Haru a white scarf, Gaeul a lavender scarf."
STYLE = "Clean anime lineart, flat two-tone cel shading, soft warm lighting."

def anima(desc, tags, sentences, neg="", seeds=(11, 22, 33)):
    return {"model": "anima", "wh": [1344, 768], "steps": 35, "cfg": 4.5, "sampler": "er_sde", "scheduler": "simple",
            "seeds": list(seeds), "face": {"denoise": 0.3},
            "pos": QA + ", " + tags + ". " + sentences + " " + STYLE, "neg": NEGA + (", " + neg if neg else ""), "desc": desc}

ARMS = {
    "title_a": anima("타이틀 A (Anima): 노을의 구관 앞, 세 사람과 보리, 가운데가 비어 있음",
        "3girls, cat, standing in a row, medium shot, old school building, red brick, sunset, cherry blossoms, petals",
        f"Three high school girls stand in a row in front of an old red-brick school building at sunset, under cherry blossom trees, looking at the viewer with gentle smiles. "
        f"On the left: {YEO}. In the middle, with a clear empty space beside her as if someone is missing: {HARU}. On the right: {GAE}. "
        "An orange tabby cat sits at their feet. The sky is clear orange with no birds or objects.", "kite, bird, flying object"),
    "true_together": anima("진 t1 (Anima): 같이 찾자, 접수대 뒤에 나란히 선 세 사람이 신고서를 든다",
        "3girls, standing side by side, behind counter, lost and found room, evening, holding paper",
        f"Inside a small lost-and-found room of an old school, with wooden shelves of cardboard boxes, three girls stand side by side behind a wooden reception counter, each holding a paper report form, looking at the viewer with determined faces. "
        f"Left: {YEO}. Center: {HARU}. Right: {GAE}. Warm evening light through the window."),
    "true_ward": anima("진 t6 (Anima): 병실 침대 곁, 세 사람의 뒷모습 (침대의 사람은 커튼에 가려짐)",
        "3girls, from behind, hospital room, curtain, bed, afternoon",
        f"A quiet hospital room in the afternoon. Three girls stand with their backs to the viewer beside a hospital bed whose occupant is hidden behind a half-drawn pale curtain. "
        f"Left: {YEO}. Center: {HARU}. Right: {GAE}. Soft light from the window, a sad quiet mood."),
    "true_confess": anima("진 t7 (Anima): 밤의 접수대, 한 장의 종이 위로 머리를 맞댄 세 사람 (위에서)",
        "3girls, from above, sitting at desk, writing, night, desk lamp, lost and found room",
        f"Seen from above at night, three girls sit close together at a wooden counter under a single desk lamp, heads almost touching, all writing on one shared sheet of paper. "
        f"{YEO}. {HARU}. {GAE}. Cardboard boxes and shelves fade into the dark around them."),
    "true_name": anima("진 t10 (Anima): 눈 오는 밤, 코트 차림의 세 사람이 손을 뻗으며 이름을 부름",
        "3girls, pov, reaching out, night, snow, lost and found room, tears, open mouth",
        "Point of view of someone standing in a dark lost-and-found room on a snowy night. Three girls in front of the viewer reach their hands toward the viewer and call out with tears in their eyes. "
        "Left: Yeoreum with a chestnut high ponytail. Center: Haru with long straight black hair and blunt bangs. Right: Gaeul with a pale lavender braid. "
        f"{WINTER} Moonlight and falling snow outside the window."),
    "true_wake": anima("진 t11 (Anima): 병실 침대에서 올려다본 세 얼굴",
        "3girls, pov, from below, looking down at viewer, hospital ceiling, morning, tears of joy, smile",
        "Point of view of a patient lying in a hospital bed, looking up. Three girls lean over the bed in a circle and look down at the viewer with tears of joy and smiles, morning light and the hospital ceiling behind them. "
        "Left: Yeoreum with a chestnut high ponytail and orange scrunchie. Top: Haru with long straight black hair and blunt bangs. Right: Gaeul with pale lavender hair and sleepy eyes."),
    "true_photo": anima("진 t12 (Anima): 축제의 단체 사진, 세 사람이 그의 양팔에 매달림 (그는 뒷모습)",
        "3girls, 1boy, festival, night, paper lanterns, group photo, laughing, from behind boy",
        "A summer night festival lit by rows of paper lanterns. A boy in a dark green school blazer stands with his back to the viewer, his face never visible. "
        f"Three girls cling to him for a photo, laughing and blushing: {YEO} hugs his right arm, {GAE} hugs his left arm, and {HARU} leans on his shoulder from behind.", "boy's face, text, sign"),
    "haru_after_kiss": anima("하루 H1 키스 (Anima): 옆에서 본 키스, 노을 역광 실루엣",
        "1girl, 1boy, kiss, side view, silhouette, backlighting, sunset, train station, cherry blossoms",
        "Side view at a small train station platform at sunset. A girl with waist-length straight black hair stands on tiptoes and kisses a boy. "
        "Both are dark silhouettes against the bright orange sunset, so no facial features are visible, only their outlines, her long hair and falling cherry petals.", "detailed face, boy's face"),
    "yeoreum_after_kiss": anima("여름 Y1 키스 (Anima): 그는 등을 돌리고, 반장이 노트로 두 얼굴을 가림",
        "1girl, 1boy, kiss, from behind boy, notebook covering faces, running track, spring, cherry blossoms",
        "On a school running track in spring under cherry blossoms. A boy in a dark green blazer stands with his back to the viewer. "
        "Facing him and the viewer, a girl with a chestnut high ponytail and orange scrunchie raises an open spiral notebook so it covers both of their faces as they kiss behind it. Only her ponytail and blushing ears show.", "boy's face"),
    "ward_window_crane": anima("하루 노멀/배드 (Anima): 침대 옆 책상 위 종이학 한 마리 (가까이)",
        "no humans, still life, close-up, paper crane, bedside table, hospital room, winter",
        "Close-up of a single small white origami paper crane standing on a hospital bedside table, in sharp focus. Behind it, out of focus, an empty hospital bed and a window with winter light.", "1girl, 1boy, person"),
    "ward_window_bobbypin": anima("여름 노멀/배드 (Anima): 침대 옆 책상 위 실핀 하나 (가까이)",
        "no humans, still life, close-up, hairpin, bedside table, hospital room, winter",
        "Extreme close-up of one thin black bobby pin lying alone on a white hospital bedside table, in sharp focus. Behind it, out of focus, a hospital bed and a window with pale winter light.", "1girl, 1boy, person, glass, cup"),
}
out = HERE / "cg_comp_v4.json"
out.write_text(json.dumps({"round": "cg_comp_v4", "seed": 11, "out": "records/cg_comp/v4", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out, len(ARMS))
