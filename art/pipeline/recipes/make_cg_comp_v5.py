# -*- coding: utf-8 -*-
"""구도 5차 (2026-12-02): 3차 선택에서 '다시 뽑기'가 남은 4장면만 (고른 장면은 더 뽑지 않음, 사용자 지시).
사용자 메모:
- 하루 키스: 4차 Anima 1번(노을 역광 실루엣) 느낌으로, 그는 검은 실루엣이 아닌 임의의 학생으로
- 선배 키스, 반장 키스: 가리지 말고 그냥 키스하는 장면으로
- 진 t6 병실: 다시 (메모 없음. 4차는 웃는 얼굴이 섞여 장면 분위기와 안 맞았음 → 뒷모습, 조용한 슬픔)
그(주인공)는 특징 없는 학생(짧은 흑갈색 머리, 학교 블레이저)으로 그린다. 옆얼굴은 그녀의 머리에 반쯤 가려지게.
"""
import json, pathlib, shutil, importlib.util
HERE = pathlib.Path(__file__).parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("v4", HERE / "make_cg_comp_v4.py")
v4 = importlib.util.module_from_spec(spec); spec.loader.exec_module(v4)
anima, YEO, GAE = v4.anima, v4.YEO, v4.GAE

BOY = ("a plain high school boy with short dark brown hair, wearing a dark green school blazer and white shirt, an ordinary student with no distinctive features; "
       "his face is turned toward her and mostly hidden behind her head")

inp = ROOT / "records" / "comfy" / "input"
shutil.copy(ROOT / "records/cg_comp/v4/haru_after_kiss_s11.png", inp / "cgpick_haru_after_kiss_n1.png")

ARMS = {
    "haru_after_kiss": dict(anima("하루 H1 키스: 4차 1번(노을 역광) 구도 그대로, 실루엣 대신 색이 있는 두 사람",
        "1girl, 1boy, kiss, side view, sunset, backlighting, rim light, train station, cherry blossoms, petals",
        "Side view at a small train station platform at sunset, the same framing as a silhouette shot but now in full color with warm rim light. "
        "Haru, a girl with waist-length straight black hair, blunt bangs and one thin braid, wearing a white blouse and a light blue cardigan, stands on tiptoes and kisses " + BOY + ". "
        "Warm orange sky behind them, falling cherry petals.", "silhouette, black figures, completely dark", seeds=(11, 22, 33)),
        init="cgpick_haru_after_kiss_n1.png", init_denoise=0.72),
    "haru_after_kiss_free": anima("하루 H1 키스: 같은 장면을 처음부터 (색이 있는 두 사람)",
        "1girl, 1boy, kiss, side view, sunset, rim light, train station platform, cherry blossoms, petals, cowboy shot",
        "Side view at a small train station platform at sunset. Haru, a girl with waist-length straight black hair, blunt bangs and one thin braid, wearing a white blouse and a light blue cardigan, "
        "stands on tiptoes and kisses " + BOY + ". Warm orange light, falling cherry petals.", "silhouette", seeds=(44, 55)),
    "yeoreum_after_kiss": anima("여름 Y1 키스: 가리지 않고 그냥 키스하는 장면 (봄의 트랙)",
        "1girl, 1boy, kiss, side view, running track, spring, cherry blossoms, petals, blush, cowboy shot",
        "Side view on a school running track in spring under cherry blossoms. " + YEO + " stands on tiptoes and kisses " + BOY + ". "
        "She holds her name notebook against her chest with one hand. Soft spring daylight, falling petals.", "notebook covering face", seeds=(11, 22, 33)),
    "gaeul_station_kiss": anima("가을 G1 키스: 봄의 기차역, 가리지 않고 그냥 키스하는 장면",
        "1girl, 1boy, kiss, side view, train station platform, spring, cherry blossoms, petals, cowboy shot",
        "Side view on a train station platform in spring with cherry blossoms. " + GAE.replace("over a green blazer", "over a white blouse") + " leans up and kisses " + BOY + ", "
        "her sleeve-covered hands resting on his chest. A train waits at the platform. Soft spring light.", "covering mouth", seeds=(11, 22, 33)),
    "true_ward": anima("진 t6: 병실, 세 사람의 뒷모습 (얼굴 없이, 조용한 슬픔)",
        "3girls, from behind, back view, hospital room, curtain, hospital bed, afternoon, quiet, sad",
        "A quiet hospital room in the afternoon. Three girls stand side by side with their backs fully to the viewer, no faces visible, looking at a hospital bed whose occupant is hidden behind a half-drawn pale curtain. "
        "Left: a girl with a chestnut high ponytail and orange scrunchie in a white track jacket. Center: a girl with waist-length straight black hair in a white sailor uniform with a navy collar. "
        "Right: a girl with a pale lavender braid in an oversized cream cardigan. Soft window light, a hushed sad mood.", "smile, looking at viewer, face", seeds=(11, 22, 33, 44)),
}
out = HERE / "cg_comp_v5.json"
out.write_text(json.dumps({"round": "cg_comp_v5", "seed": 11, "out": "records/cg_comp/v5", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out, len(ARMS))
