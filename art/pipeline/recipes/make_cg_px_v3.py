# -*- coding: utf-8 -*-
"""하루 CG 2장 다시 (2026-12-02, 사용자: 하루 컷씬이 하루랑 안 맞음, 더 귀엽게, 볼터치, 우는 장면에 눈물).
게임 스탠딩의 하루: 둥근 얼굴, 흰 피부, 큰 둥근 눈(처진 눈꼬리), 분홍 볼터치, 작은 입.
1차 WAI 결과에서 img2img 0.40(구도 유지) + 얼굴 보정 0.55(얼굴만 크게 다시 그림)."""
import json, pathlib
HERE = pathlib.Path(__file__).parent
v1 = json.loads((HERE / "cg_px_v1.json").read_text(encoding="utf-8"))["arms"]
CUTE = "cute, round face, large eyes, round eyes, tareme, pale skin, blush, blush stickers, small mouth, soft face"
CUTE_NEG = "mature female, sharp face, long face, narrow eyes, tan, dark skin, tsurime"
arms = {}
for cid, swaps in (("haru_cranes", [("gentle smile", "gentle smile, happy")]),
                   ("haru_sea_cry", [("crying, tears", "crying, (tears:1.3), streaming tears, tears on cheeks, teary eyes, sad, trembling lips")])):
    a = dict(v1[cid])
    pos = a["pos"].replace("blue eyes, star-shaped pupils, sparkling eyes", "blue eyes, star-shaped pupils, sparkling eyes, " + CUTE)
    for o, n in swaps:
        assert o in pos, o; pos = pos.replace(o, n)
    neg = a["neg"] + ", " + CUTE_NEG + (", smile" if cid == "haru_sea_cry" else "")
    arms[cid] = dict(a, pos=pos, neg=neg, init=f"cgpx_{cid}_v1.png", init_denoise=0.40, seeds=[11, 22, 33],
                     face={"denoise": 0.55}, desc=f"하루 CG 귀엽게: {cid}")
(HERE / "cg_px_v3.json").write_text(json.dumps({"round": "cg_px_v3", "seed": 11, "out": "records/cg/v3/wai", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
