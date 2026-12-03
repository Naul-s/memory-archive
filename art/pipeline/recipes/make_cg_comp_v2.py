# -*- coding: utf-8 -*-
"""구도 초안 2차: 1차(cg_comp_v1)에서 실패한 장면만 다시 (2026-12-02).
- 셋이 나오는 장면: 문장 대신 머리색 태그로 세 사람을 가른다 (문장으로 쓰면 한 사람으로 뭉개짐)
- 그가 나오는 장면: 앞쪽에 등을 돌린 채 서게 해서 얼굴이 보이지 않게 (옆얼굴도 안 됨)
"""
import json, pathlib, importlib.util
spec = importlib.util.spec_from_file_location("v1", pathlib.Path(__file__).with_name("make_cg_comp_v1.py"))
v1 = importlib.util.module_from_spec(spec); spec.loader.exec_module(v1)
Q, NEG, H, H_SAILOR, H_KR, Y, Y_UNI, G, G_UNI, G_COAT, POV, LF, WARD = (v1.Q, v1.NEG, v1.H, v1.H_SAILOR, v1.H_KR, v1.Y, v1.Y_UNI, v1.G, v1.G_UNI, v1.G_COAT, v1.POV, v1.LF, v1.WARD)

THREE = ("3girls, multiple girls, black hair, very long hair, blunt bangs, brown hair, high ponytail, light purple hair, single braid, "
         "girl in sailor uniform, girl in white track jacket, girl in cream cardigan, different hairstyles, different hair colors")
THREE_W = ("3girls, multiple girls, black hair, very long hair, blunt bangs, brown hair, high ponytail, light purple hair, single braid, "
           "duffel coats, scarves, different hairstyles, different hair colors")
BOY = "1boy, boy in foreground, from behind boy, boy facing away from viewer, back view, back of head, short dark brown hair, dark green blazer"
NO_BOY_FACE = "male face, boy looking at viewer, profile, side view of boy"
TEXT = "japanese text, sign, kanji"

CG = {
    "title_a": ("타이틀 A: 노을의 구관 앞, 세 사람과 보리, 가운데 한 자리가 비어 있음",
                f"{THREE}, cat, orange tabby cat, standing in a row, gap in the middle, empty space, wide shot, from below, old school building, red brick, sunset, orange sky, cherry blossoms, petals, wind, looking at viewer, nostalgic", "2girls, black cat"),
    "title_b": ("타이틀 B: 보관함 안, 창으로 드는 봄볕, 접수대의 장부와 보리, 세 사람",
                f"{THREE}, cat, orange tabby cat sitting on counter, {LF}, open ledger book on counter, empty chair behind counter, window, spring, sunlight, light rays, dust particles, cowboy shot, smile, peaceful", "2girls"),
    "haru_cranes": ("하루 r2: 종이학 101마리를 펴는 하루",
                    f"1girl, solo, {H}, {H_SAILOR}, sitting at counter, unfolding paper crane, many paper cranes, origami cranes piled on counter, {LF}, evening, warm lamp light, upper body, looking down, gentle smile", "2girls, multiple girls, twins"),
    "haru_morning_ward": ("하루 H1: 병원의 아침, 침대 곁에서 손을 잡은 하루",
                          f"1girl, solo focus, {H}, {H_KR}, sitting beside hospital bed, holding hands, {POV}, lying in bed, {WARD}, tears of joy, smile, close-up", "red hair, streaked hair, colored inner hair"),
    "haru_after_kiss": ("하루 H1 그 뒤 키스: 그의 뒷모습이 얼굴을 가림",
                        f"1girl, {BOY}, {H}, white blouse, light blue cardigan, girl facing viewer, on tiptoes, face partially hidden behind boy's head, hands on his shoulders, cherry blossoms, train station platform, spring, romantic, cowboy shot", f"2girls, {NO_BOY_FACE}"),
    "yeoreum_after_kiss": ("여름 Y1 그 뒤 키스: 노트가 두 사람의 얼굴을 가림",
                           f"1girl, {BOY}, {Y}, {Y_UNI}, girl facing viewer, holding notebook up to hide faces, open notebook covering faces, ponytail swaying, running track, spring, cherry blossoms, romantic", f"2girls, {NO_BOY_FACE}"),
    "gaeul_stairs_two": ("가을 r12: 졸업식 전날, 처음으로 계단을 오르는 두 사람 (구관 실내 계단)",
                         f"1girl, {BOY}, {G}, {G_COAT}, climbing stairs together, girl holding boy's sleeve, indoors, old school building, wooden staircase, handrail, from below, from behind, winter, evening light through window, together", f"outdoors, snow, {NO_BOY_FACE}"),
    "gaeul_station_kiss": ("가을 G1 그 뒤 키스: 봄의 기차역, 그는 등을 돌리고 소매가 입을 가림",
                           f"1girl, {BOY}, {G}, casual clothes, cream cardigan, sleeves past fingers, girl facing viewer, covering mouth with sleeve, blush, train station platform, spring, cherry blossoms, romantic, cowboy shot", f"2girls, {NO_BOY_FACE}"),
    "true_together": ("진 t1: 같이 찾자, 접수대에 모인 세 사람",
                      f"{THREE}, {LF}, standing behind counter, three paper forms on counter, evening light, determined, looking at viewer, cowboy shot", "2girls"),
    "true_ward": ("진 t6: 병실의 세 사람",
                  f"{THREE}, hospital room, standing beside hospital bed, white sheets, window, curtain, afternoon, sad, quiet, from behind, wide shot", "2girls"),
    "true_confess": ("진 t7: 세 개의 고백, 한 장에 함께 적는 세 사람",
                     f"{THREE}, {LF}, night, desk lamp, sitting together at counter, writing on one sheet of paper, from above, emotional", "2girls"),
    "true_name": ("진 t10: 이름을 부르는 순간",
                  f"{THREE_W}, {LF}, night, moonlight, snow outside window, calling out, open mouth, tears, reaching toward viewer, {POV}, emotional, light particles", "2girls"),
    "true_wake": ("진 t11: 눈을 뜬 아침, 위에서 들여다보는 세 사람",
                  f"{THREE}, {POV}, from below, lying in bed, looking down at viewer, hospital ceiling, morning light, tears of joy, smile", "2girls"),
    "true_photo": ("진 t12: 다시 찍은 사진, 그의 얼굴은 팔과 머리에 가려짐",
                   f"{THREE}, {BOY}, group photo, festival, summer evening, paper lanterns, girls pulling boy, girls hugging boy's arms, laughing, blush, wide shot", f"{NO_BOY_FACE}, {TEXT}"),
}
arms = {}
for cid, (desc, scene, neg) in CG.items():
    group = scene.startswith("3girls")
    arms[cid] = {
        "model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0, "sampler": "euler_ancestral", "scheduler": "normal",
        "seeds": [303, 404, 505] if group else [303, 404],
        "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]],
        "face": {"denoise": 0.3},
        "pos": Q + ", " + scene,
        "neg": NEG.replace(", twin braids", "") + (", " + neg if neg else ""),
        "desc": desc,
    }
out = pathlib.Path(__file__).with_name("cg_comp_v2.json")
out.write_text(json.dumps({"round": "cg_comp_v2", "seed": 303, "out": "records/cg_comp/v2", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out, len(arms))
