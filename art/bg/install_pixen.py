# -*- coding: utf-8 -*-
"""Pixen 글 생성 배경(records/bg_pixen)에서 고른 그림을 게임에 넣는다 (docs/14 9~10절).
- 가짜 글자가 든 간판은 그 칸 안에서 바탕색과 크게 다른 픽셀을 바탕색으로 덮는다 (글자만 지움).
- 320×180을 최근접 2배로 키워 game/Assets/Resources/Art/bg/{ID}.png (기존 그림과 같은 640×360).
- 이전 그림은 records/bg_v1_installed/ 에 한 번만 보관한다.
사용: python art/bg/install_pixen.py
"""
import os, shutil
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "records", "bg_pixen")
DST = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "bg")
OLD = os.path.join(ROOT, "records", "bg_v1_installed")

# 배경 ID → 고른 파일 (records/bg_pixen/*.png)
PICK = {
    "lostfound_evening": "lostfound_evening_s1", "title": "lostfound_evening_s1",
    "lostfound_morning": "lostfound_morning_s1", "lostfound_night": "lostfound_night_s1",
    "lostfound_rain": "lostfound_rain_s1", "lostfound_winter": "lostfound_winter_s1",
    "lostfound_new": "lostfound_new_s2",
    "hospital_room": "hospital_room_s2", "hospital_hall": "hospital_hall_s1",
    "hospital_lobby": "hospital_lobby_s2", "hospital_ceiling": "hospital_ceiling_s2",
    "oldbuilding_stairs_inside": "oldbuilding_stairs_inside_s2", "oldbuilding_stairs": "oldbuilding_stairs_s2",
    "oldbuilding_stairs_night": "oldbuilding_stairs_night_s2", "oldbuilding_stairs_cover": "oldbuilding_stairs_cover_s2",
    "oldbuilding_hall": "oldbuilding_hall_s2", "oldbuilding_hall_winter": "oldbuilding_hall_winter_s2",
    "oldbuilding_hall_cover": "oldbuilding_hall_cover_s2", "oldbuilding_back": "oldbuilding_back_s2",
    "oldbuilding_back_night": "oldbuilding_back_night_s2", "oldbuilding_2f_hall": "oldbuilding_2f_hall_s2",
    "oldbuilding_entrance": "oldbuilding_entrance_s2", "oldbuilding_entrance_sunset": "oldbuilding_entrance_sunset_s2",
    "oldbuilding_locked": "oldbuilding_locked_s2", "storage_2f": "storage_2f_s2",
    "newbuilding_hall": "newbuilding_hall_s2", "newbuilding_hall_spring": "newbuilding_hall_s2",
    "classroom_spring": "classroom_spring_s2", "classroom_morning": "classroom_morning_s2",
    "classroom_evening": "classroom_evening_s2", "classroom_rain": "classroom_rain_s2",
    "library_evening": "library_evening_s2", "library_night": "library_night_s2", "library_day": "library_day_s2",
    "library_rain": "library_rain_s2", "library_blackout": "library_blackout_s2", "library_prep_room": "library_prep_room_s2",
    "teachers_room": "teachers_room_s2", "staffroom": "staffroom_s2",
    "track_day": "track_day_s2", "track_sunset": "track_sunset_s2", "track_spring": "track_spring_s1",
    "track_rain": "track_rain_s2", "track_dawn": "track_dawn_s2", "stand_night": "stand_night_s1",
    "ground_night": "ground_night_s2", "festival_day": "festival_day_s2", "festival_evening": "festival_evening_s3",
    "festival_night": "festival_night_s3", "festival_stage": "festival_stage_s2",
    "gym_graduation": "gym_graduation_s2", "snackbar": "snackbar_s2", "snackbar_alley": "snackbar_alley_s2",
    "market_evening": "market_evening_s2", "street_morning": "street_morning_s2", "street_evening": "street_evening_s2",
    "bus_stop_evening": "bus_stop_evening_s2", "bus_inside": "bus_inside_s2", "bus_day": "bus_inside_s2",
    "bus_evening": "bus_evening_s2", "bus_dawn": "bus_dawn_s2", "train_inside": "train_inside_s2",
    "station_spring": "station_spring_s2", "station_japan_spring": "station_japan_spring_s2",
    "breakwater_sunset": "breakwater_sunset_s2", "breakwater_night": "breakwater_night_s2",
    "airplane_window": "airplane_window_s2", "school_gate_winter": "school_gate_winter_s2",
    "night_sky": "night_sky_s2", "snow_dawn": "snow_dawn_s2",
}

# 가짜 글자 지우기: 파일 → [(x0, y0, x1, y1, 거리 기준)]  (320×180 좌표, 끝 포함)
BLANK = {
    "station_spring_s2": [(64, 42, 86, 90, 40)],
    "snow_dawn_s2": [(234, 78, 277, 94, 30)],
    "festival_night_s3": [(25, 95, 46, 106, 60)],
}


def blank(a, x0, y0, x1, y1, t):
    reg = a[y0:y1 + 1, x0:x1 + 1, :3].reshape(-1, 3)
    cols, cnt = np.unique(reg, axis=0, return_counts=True)
    base = cols[cnt.argmax()].astype(int)
    sub = a[y0:y1 + 1, x0:x1 + 1, :3]
    far = np.abs(sub.astype(int) - base).sum(axis=2) > t
    sub[far] = base
    return int(far.sum())


def main():
    if not os.path.isdir(OLD):
        os.makedirs(OLD)
        for f in os.listdir(DST):
            if f.endswith(".png"):
                shutil.copy2(os.path.join(DST, f), os.path.join(OLD, f))
        print("이전 배경 보관:", OLD)
    for bg, name in PICK.items():
        a = np.array(Image.open(os.path.join(SRC, name + ".png")).convert("RGB"))
        for r in BLANK.get(name, []):
            n = blank(a, *r)
            print("글자 지움", bg, n, "px")
        im = Image.fromarray(a)
        im.resize((im.width * 2, im.height * 2), Image.NEAREST).save(os.path.join(DST, bg + ".png"))
    print("설치", len(PICK), "장")


if __name__ == "__main__":
    main()
