# -*- coding: utf-8 -*-
"""확정 구도(picks_v3/v4)의 선택 코드를 원본 파일로 바꾼다 (2026-12-02).
o=2차에서 고른 원본(records/comfy/input/cgpick_), rN=3차 다듬기(v3 s606/707), wN=3차 WAI 새로(v3 s606/707/808),
nN=3차 Anima(v4 s11/22/33), 4차 vN=v5 s11/22/33/44, c2=v5 *_free_s55."""
import json, os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
R = os.path.join(ROOT, "records", "cg_comp")

def source(cid):
    p3 = json.load(open(os.path.join(R, "picks", "picks_v3", cid + ".json"), encoding="utf-8"))
    p4f = os.path.join(R, "picks", "picks_v4", cid + ".json")
    ch = p3["choice"]
    if os.path.exists(p4f):
        c4 = json.load(open(p4f, encoding="utf-8"))["choice"]
        if c4 == "c2": return os.path.join(R, "v5", f"{cid}_free_s55.png")
        return os.path.join(R, "v5", f"{cid}_s{[11, 22, 33, 44][int(c4[1]) - 1]}.png")
    if ch == "o": return os.path.join(ROOT, "records", "comfy", "input", f"cgpick_{cid}.png")
    n = int(ch[1]) - 1
    if ch[0] in "rw": return os.path.join(R, "v3", f"{cid}_s{[606, 707, 808][n]}.png")
    if ch[0] == "n": return os.path.join(R, "v4", f"{cid}_s{[11, 22, 33][n]}.png")
    raise ValueError(cid + " " + ch)

IDS = ("bad_spring_hall gaeul_first_page gaeul_first_page_wake gaeul_stairs_two gaeul_station_kiss gaeul_train_page gaeul_ward_door "
       "haru_after haru_after_kiss haru_lastnight haru_morning_ward haru_ward_door ledger_nextline spring_hall_back "
       "true_confess true_name true_photo true_together true_wake true_ward ward_window_bobbypin ward_window_crane ward_window_flowers "
       "yeoreum_after_kiss yeoreum_after_notebook yeoreum_first_here yeoreum_rain_track yeoreum_stairs_confess yeoreum_ward_door").split()
