# -*- coding: utf-8 -*-
"""배경 글 생성 명세 (docs/14 9절: Pixen 글만, 320×180, 1크레딧). 첫 시험에서 사용자가 좋다고 한 문장 틀을 그대로 쓴다.
틀: "Pixel art visual novel background, empty {장소 배치}. {빛}. {마무리}"
- 사람·글자 없음, 가운데 아래는 캐릭터 자리라 비워 둠, 소품은 적게, 눈높이 1점 투시.
- 같은 장소의 시간대 변형은 같은 시드 + 빛 문장만 바꿔 뽑는다 (구도가 어긋나면 코드 색 보정으로 대체).
사용: python art/bg/pixen_specs.py <배경ID ...>  → 생성 문장 출력
"""
import sys

HEAD = "Pixel art visual novel background, "
TAIL_IN = "Clean pixel art, large simple shapes, flat cel shading, low detail, blank walls."
TAIL_OUT = "Clean pixel art, large simple shapes, flat cel shading, low detail, uncluttered."

# 장소: (실내 여부, 배치 문장)
PLACE = {
    "lostfound": (1, "empty small lost and found room in an old Korean school, eye-level view from the doorway, one-point perspective. "
                     "Left wall: two tall wooden shelves of plain unlabeled cardboard boxes. Back wall: a wooden reception counter. "
                     "Right wall: two tall windows. A metal umbrella bucket in the front left. Empty wooden floor in the center."),
    "lostfound_new": (1, "empty small storage room in a new Korean school building, eye-level view from the doorway, one-point perspective. "
                         "White walls, two short grey metal shelves with a few plain boxes on the left, a plain desk under a wide window on the right. Empty pale floor in the center."),
    "classroom": (1, "empty Korean high school classroom seen from the back corner at eye level. "
                     "Rows of wooden desks and chairs, a green chalkboard on the front wall, tall windows along the left wall. Empty aisle in the center foreground."),
    "library": (1, "empty quiet school library at eye level, one-point perspective down the middle aisle. "
                   "Tall wooden bookshelves on both sides, one long reading table, windows on the back wall. Empty floor in the center."),
    "library_prep": (1, "empty narrow library preparation room at eye level. Grey steel bookshelves along both walls, one book cart, a small window at the far end. Empty floor in the center."),
    "oldbuilding_hall": (1, "empty long hallway of an old wooden Korean school building, eye-level one-point perspective. "
                            "Worn wooden floorboards, classroom sliding doors along the left wall, tall windows along the right wall."),
    "oldbuilding_2f": (1, "empty abandoned second-floor hallway of an old wooden school building, eye-level one-point perspective. "
                          "Dusty wooden floor, closed sliding doors on the left, windows on the right, the far end boarded up with plain plywood sheets."),
    "oldbuilding_stairs": (1, "wide wooden staircase inside an old school building, seen from the bottom at eye level. "
                              "Seven steps rise to a landing with one tall window, a worn wooden handrail on the right side."),
    "oldbuilding_stairs_cover": (1, "the bottom of an old wooden school staircase closed off by a construction barrier, eye level. "
                                    "A metal pipe frame wrapped in a plain grey sheet with a plywood door in the middle, yellow and black striped tape."),
    "oldbuilding_hall_cover": (1, "empty hallway of an old wooden school building being emptied, eye-level one-point perspective. "
                                  "A few stacked cardboard boxes by the left wall, at the far end a plain grey construction sheet on a pipe frame blocks the way."),
    "oldbuilding_entrance": (1, "empty entrance hall of an old school building at eye level. Rows of wooden shoe lockers on the left, a glass double door on the back wall."),
    "oldbuilding_back": (0, "the back side of an old two-story school building at eye level. Plain plaster wall, a steel ladder fixed to the wall up to a second-floor window, weeds along the base of the wall, a narrow dirt path."),
    "oldbuilding_locked": (0, "the front door of an old school building at eye level. A glass double door locked with a heavy chain and padlock, a plain white paper notice taped to the glass, bare concrete steps."),
    "storage_2f": (1, "dusty second-floor storage room at eye level. A wooden vaulting box, a coiled thick rope, old stacked desks against the walls, one small window. Empty floor in the center."),
    "newbuilding_hall": (1, "empty bright hallway of a modern Korean school building, eye-level one-point perspective. White walls, pale linoleum floor, a long row of windows on the right."),
    "teachers_room": (1, "empty high school teachers' office at eye level. Rows of grey office desks with a few stacks of papers, filing cabinets on the back wall, windows on the right."),
    "track": (0, "empty high school dirt running track at eye level. White lane lines curving away, low concrete bleachers on the left, the school building small in the distance, wide sky."),
    "stand": (0, "the top row of empty concrete bleachers overlooking a school field at eye level. Plain concrete steps in the foreground, the field and a low fence below, wide sky."),
    "ground": (0, "empty school ground at night at eye level. A row of white festival tents on the left, strings of paper lanterns overhead, the dark school building in the distance."),
    "festival": (0, "small school summer festival ground at eye level, no people. Food stalls under white tents on both sides, strings of paper lanterns overhead, a small stage in the distance."),
    "festival_stage": (0, "simple outdoor stage at a school festival at eye level, no people. A low wooden stage with a plain cloth banner, two stage lights on poles, empty ground in front."),
    "gym": (1, "school gymnasium set for a graduation ceremony at eye level, no people. Rows of folding chairs, a stage with flower pots and a plain cloth banner, high windows."),
    "hospital_room": (1, "quiet single hospital room at eye level. A hospital bed on the left half hidden by a pale curtain, a window on the right with a small vase of flowers on the sill, a monitor on a stand by the bed."),
    "hospital_hall": (1, "empty long hospital corridor, eye-level one-point perspective. Pale doors along both walls, a wall handrail, polished floor reflecting ceiling lights."),
    "hospital_lobby": (1, "empty hospital lobby at eye level. A reception counter on the left, rows of blue waiting chairs on the right, glass entrance doors on the back wall."),
    "hospital_ceiling": (1, "plain white hospital ceiling seen from a bed looking straight up. One rectangular ceiling light, the top edge of a curtain rail along one side, large empty white surface."),
    "snackbar": (1, "tiny old Korean snack bar interior at eye level, no people. A steel counter on the left with two big pots of red rice cakes, blank menu boards on the wall, round stools, a sliding glass door on the right."),
    "snackbar_alley": (0, "narrow market alley at eye level. Closed metal shop shutters on both sides, plain blank signboards, tangled power lines overhead."),
    "market": (0, "Korean traditional market street at eye level, no people. Small shops with striped awnings on both sides, crates of fruit, plain blank signboards, power lines overhead."),
    "street": (0, "quiet residential street in a small Korean coastal town at eye level. Low houses with tiled roofs, utility poles and wires, a crosswalk in the foreground."),
    "bus_stop": (0, "small bus stop by a road in a Korean town at eye level. A bus shelter with a bench on the left, a street lamp, low buildings across the road."),
    "bus": (1, "inside an empty city bus at eye level, looking down the aisle. Rows of blue seats on both sides, hanging hand straps, wide windows showing the town outside."),
    "train": (1, "inside an empty train car at eye level. Window seats on both sides, wide windows showing fields and a river outside."),
    "station": (0, "small Korean train station platform at eye level. A long platform edge, rails on the right, a small shelter, blooming plum trees at the end of the platform."),
    "station_japan": (0, "small Japanese countryside train station platform at eye level. A short platform, a wooden fence with cherry blossom trees over it, rails on the right."),
    "breakwater": (0, "concrete breakwater stretching into the sea at eye level. Tetrapods along the side, a small red lighthouse at the far end, calm sea and wide horizon."),
    "airplane": (1, "view through an oval airplane window. The window frame around the edge, a wing outside, a sea of clouds below."),
    "school_gate": (0, "the front gate of a Korean high school at eye level. A low wall with an open sliding metal gate, bare trees behind the wall, the school building in the distance."),
    "night_sky": (0, "dark summer night sky above the low silhouette of a school building, one firework blooming high in the sky, a few stars."),
    "snow": (0, "school ground covered in fresh snow at eye level. A single line of footprints toward the school gate, the school building in the distance, bare trees."),
}

# 빛 문장
TIME = {
    "evening": "Warm late-afternoon sunlight from the right, long soft shadows.",
    "sunset": "Orange sunset sky, warm low light, long soft shadows.",
    "morning": "Soft clear morning light, cool fresh colors.",
    "day": "Bright even daylight.",
    "spring": "Bright spring daylight, a few pink petals in the air.",
    "night": "Night, dim blue moonlight, deep soft shadows.",
    "night_lit": "Night, the ceiling fluorescent lights are on, the windows are dark blue.",
    "rain": "Rainy overcast day, grey soft light, rain streaks on the windows.",
    "winter": "Cold pale winter afternoon light, muted colors.",
    "dawn": "Pale blue light just before sunrise.",
    "blackout": "Power outage at night, all lights off, only faint blue light from the windows.",
}

# 원고의 배경 ID → (장소, 시간). bg_specs.py와 같은 짝
BG = {
    "lostfound_evening": ("lostfound", "evening"), "lostfound_night": ("lostfound", "night_lit"),
    "lostfound_winter": ("lostfound", "winter"), "lostfound_morning": ("lostfound", "morning"),
    "lostfound_rain": ("lostfound", "rain"), "lostfound_new": ("lostfound_new", "day"),
    "hospital_room": ("hospital_room", "day"), "hospital_hall": ("hospital_hall", "day"),
    "hospital_lobby": ("hospital_lobby", "day"), "hospital_ceiling": ("hospital_ceiling", "morning"),
    "oldbuilding_stairs_inside": ("oldbuilding_stairs", "evening"), "oldbuilding_stairs": ("oldbuilding_stairs", "day"),
    "oldbuilding_stairs_night": ("oldbuilding_stairs", "night"), "oldbuilding_stairs_cover": ("oldbuilding_stairs_cover", "winter"),
    "oldbuilding_hall": ("oldbuilding_hall", "day"), "oldbuilding_hall_winter": ("oldbuilding_hall", "winter"),
    "oldbuilding_hall_cover": ("oldbuilding_hall_cover", "winter"), "oldbuilding_back": ("oldbuilding_back", "evening"),
    "oldbuilding_back_night": ("oldbuilding_back", "night"), "oldbuilding_2f_hall": ("oldbuilding_2f", "night"),
    "oldbuilding_entrance": ("oldbuilding_entrance", "day"), "oldbuilding_entrance_sunset": ("oldbuilding_entrance", "sunset"),
    "oldbuilding_locked": ("oldbuilding_locked", "winter"), "storage_2f": ("storage_2f", "night"),
    "newbuilding_hall": ("newbuilding_hall", "day"), "newbuilding_hall_spring": ("newbuilding_hall", "spring"),
    "classroom_spring": ("classroom", "spring"), "classroom_morning": ("classroom", "morning"),
    "classroom_evening": ("classroom", "evening"), "classroom_rain": ("classroom", "rain"),
    "library_evening": ("library", "evening"), "library_night": ("library", "night_lit"), "library_day": ("library", "day"),
    "library_rain": ("library", "rain"), "library_blackout": ("library", "blackout"), "library_prep_room": ("library_prep", "day"),
    "teachers_room": ("teachers_room", "day"), "staffroom": ("teachers_room", "evening"),
    "track_day": ("track", "day"), "track_sunset": ("track", "sunset"), "track_spring": ("track", "spring"),
    "track_rain": ("track", "rain"), "track_dawn": ("track", "dawn"), "stand_night": ("stand", "night"),
    "ground_night": ("ground", "night"), "festival_day": ("festival", "day"), "festival_evening": ("festival", "evening"),
    "festival_night": ("festival", "night"), "festival_stage": ("festival_stage", "evening"),
    "gym_graduation": ("gym", "winter"), "snackbar": ("snackbar", "evening"), "snackbar_alley": ("snackbar_alley", "night"),
    "market_evening": ("market", "evening"), "street_morning": ("street", "morning"), "street_evening": ("street", "evening"),
    "bus_stop_evening": ("bus_stop", "evening"), "bus_inside": ("bus", "day"), "bus_evening": ("bus", "evening"),
    "bus_day": ("bus", "day"), "bus_dawn": ("bus", "dawn"), "train_inside": ("train", "day"),
    "station_spring": ("station", "spring"), "station_japan_spring": ("station_japan", "spring"),
    "breakwater_sunset": ("breakwater", "sunset"), "breakwater_night": ("breakwater", "night"),
    "airplane_window": ("airplane", "day"), "school_gate_winter": ("school_gate", "winter"),
    "night_sky": ("night_sky", "night"), "snow_dawn": ("snow", "dawn"),
    "title": ("lostfound", "evening"),
}


def desc(bg):
    place, time = BG[bg]
    indoor, body = PLACE[place]
    return HEAD + body + " " + TIME[time] + " " + (TAIL_IN if indoor else TAIL_OUT)


if __name__ == "__main__":
    for b in sys.argv[1:]:
        print(b, "|", desc(b))
