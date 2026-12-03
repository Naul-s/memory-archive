# -*- coding: utf-8 -*-
"""타이틀용 세 사람 (2026-12-02, 사용자: 기존 스탠딩을 그대로 쓰는 건 별로, 그림체는 게임과 같게).
게임 스탠딩과 같은 제작 흐름(WAI 회색 배경 허리 위 → Pro Flash + 캐릭터 팔레트 → 배경 지우기 → pixclean2 정리·외곽선)을 따르되
포즈만 타이틀용으로 새로 그린다. 프롬프트와 시드는 확정 원본(chars_v1 하루 s96·가을 s55, chars_v1b 여름 s66)에서 포즈 태그만 바꿨다.
"""
import json, pathlib
HERE = pathlib.Path(__file__).parent
v1 = json.loads((HERE / "chars_v1.json").read_text(encoding="utf-8"))["arms"]
v1b = json.loads((HERE / "chars_v1b.json").read_text(encoding="utf-8"))["arms"]

def swap(a, old, new, seeds, desc, neg_add=""):
    b = dict(a)
    for o, n in zip(old, new):
        assert o in b["pos"], o
        b["pos"] = b["pos"].replace(o, n)
    b["seeds"] = seeds
    b["neg"] = b["neg"] + (", " + neg_add if neg_add else "")
    b["neg"] = b["neg"].replace(", holding", "")      # 하루 원본은 손에 든 것을 막았다. 이번엔 수첩을 든다
    b["desc"] = desc
    return b

ARMS = {
    "haru_title": swap(v1["haru_c2"], ["arms at sides", "light smile, closed mouth"],
        ["holding notebook to chest with both hands, light blue notebook, spiral notebook, head tilt", "gentle smile, closed mouth"],
        [96, 74, 11], "하루 타이틀 포즈: 수첩을 품에 안고 살짝 고개를 기울임", "pink notebook, black notebook"),
    "yeoreum_title": swap(v1b["yeoreum2"], ["hand on hip"], ["waving, hand up, other hand on hip"],
        [66, 77, 88], "여름 타이틀 포즈: 한 손을 들어 흔들고 한 손은 허리에"),
    "gaeul_title": swap(v1["gaeul"], ["hands together, head tilt, expressionless, closed mouth"],
        ["hands together near chin, sleeves past fingers, head tilt, gentle smile, closed mouth"],
        [55, 66, 11], "가을 타이틀 포즈: 소매 속 두 손을 턱 아래에 모으고 옅게 웃음"),
}
out = HERE / "title_chars_v1.json"
out.write_text(json.dumps({"round": "title_chars_v1", "seed": 96, "out": "records/title/chars_v1", "arms": ARMS}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out)
