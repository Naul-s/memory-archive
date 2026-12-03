# -*- coding: utf-8 -*-
"""CG 픽셀판 2차 시험 (2026-12-02, 사용자: 픽셀 수 0.75배, 정전 장면은 창문 빛 없이 조금 어둡게; 가을 정전 한 장만 먼저).
1차 WAI 결과(gaeul_blackout_hand_s11)를 미리 어둡게(차갑게, 왼쪽 창문 쪽을 더 어둡게, 바닥 손전등 빛) 칠한 뒤 WAI img2img 0.45."""
import json, pathlib
HERE = pathlib.Path(__file__).parent
a = json.loads((HERE / "cg_px_v1.json").read_text(encoding="utf-8"))["arms"]["gaeul_blackout_hand"]
pos = a["pos"].replace("blackout, darkness, flashlight on floor, faint light on face",
                       "blackout, power outage, dark room, darkness, dim lighting, night, low light, flashlight on floor, faint light from below, faint light on face, dark window")
assert pos != a["pos"]
neg = a["neg"] + ", sunlight, window light, light rays, sunbeam, light shafts, bright, glowing window, daylight, lamp, lens flare"
arm = dict(a, pos=pos, neg=neg, init="cgpx_gaeul_blackout_dark.png", init_denoise=0.45, seeds=[11, 22, 33],
           desc="가을 정전 어둡게 (미리 어둡게 칠한 그림에서 img2img 0.45)")
(HERE / "cg_px_v2.json").write_text(json.dumps({"round": "cg_px_v2", "seed": 11, "out": "records/cg/v2/wai", "arms": {"gaeul_blackout_dark": arm}}, ensure_ascii=False, indent=1), encoding="utf-8")
