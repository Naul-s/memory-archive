# -*- coding: utf-8 -*-
"""타이틀 일러스트 1단계: 인물 없는 배경 (2026-12-02).
사용자가 고른 구도(타이틀 A = cg_comp v4 title_a s33, 타이틀 B = v3 title_b s707)를 참고하되,
실제 그림에는 우리 캐릭터(게임 스탠딩 기준 그림)를 넣는다. 그래서 배경을 따로 뽑고 그 위에 캐릭터를 얹은 뒤 한 번에 녹인다.
타이틀 화면 배치: 제목은 왼쪽 위, 메뉴는 오른쪽 아래. 인물은 가운데에서 왼쪽으로 조금 치우치게.
"""
import json, pathlib
HERE = pathlib.Path(__file__).parent
QA = "masterpiece, best quality, safe, highres, newest, year 2025, scenery, no humans, anime screenshot"
NEG = "worst quality, low quality, artist name, blurry, jpeg artifacts, signature, watermark, text, letters, sign text, 1girl, 1boy, person, people, character, human, crowd, realistic, 3d"
def bg(desc, tags, sent, seeds):
    return {"model": "anima", "wh": [1344, 768], "steps": 35, "cfg": 4.5, "sampler": "er_sde", "scheduler": "simple",
            "seeds": seeds, "pos": QA + ", " + tags + ". " + sent + " Clean anime lineart, flat two-tone cel shading, warm light.", "neg": NEG, "desc": desc}
ARMS = {
    "title_a_bg": bg("타이틀 A 배경: 노을의 구관 앞마당, 양옆 벚나무",
        "outdoors, school, old school building, red brick, courtyard, cherry blossoms, sunset, orange sky, petals, wide shot",
        "The front courtyard of an old red-brick Korean high school building at sunset, seen at eye level from the center of a brick-paved path. "
        "Cherry blossom trees frame both sides, petals drifting. The building's windows glow orange. The upper left sky is open and simple, with a few soft clouds and no birds or objects.",
        [11, 22, 33]),
    "title_b_bg": bg("타이틀 B 배경: 보관함 안, 정면의 나무 책상, 왼쪽 창으로 드는 봄볕",
        "indoors, school, lost and found room, wooden desk, window, sunlight, light rays, shelves, cardboard boxes, spring",
        "Inside a small lost-and-found room of an old school, seen straight on at seated eye level. A long wooden desk runs across the foreground with an open ledger and a few lost items on it. "
        "Behind it, a window on the left lets in warm spring sunlight in rays; wooden shelves with labeled cardboard boxes stand on the right. The space above and behind the desk is empty.",
        [11, 22, 33]),
}
out = HERE / "title_v1.json"
out.write_text(json.dumps({"round": "title_v1", "seed": 11, "out": "records/title/v1", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out)
