# -*- coding: utf-8 -*-
"""구도 3차 (2026-12-02): 사용자가 고르기 페이지에서 고른 결과(picks)를 반영해 전체를 다시 뽑는다.
- 고른 장면: 고른 그림에서 시작(img2img, denoise 0.55)해 구도는 지키고 캐릭터 외형(ID 패킷 전체)과 세부를 다시 그린다.
- 다시 뽑기: 사용자 메모대로 구도를 새로 잡아 시드 3개.
picks는 art/pipeline/recipes/cg_picks_v2.json (고르기 페이지 저장소를 내려받은 것).
"""
import json, pathlib, shutil, importlib.util
HERE = pathlib.Path(__file__).parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("v1", HERE / "make_cg_comp_v1.py")
v1 = importlib.util.module_from_spec(spec); spec.loader.exec_module(v1)
Q, NEG = v1.Q, v1.NEG
H, H_SAILOR, H_KR, Y, Y_UNI, Y_PE, G, G_UNI, G_COAT = v1.H, v1.H_SAILOR, v1.H_KR, v1.Y, v1.Y_UNI, v1.Y_PE, v1.G, v1.G_UNI, v1.G_COAT
POV, LF, WARD, HOSP_DOOR = v1.POV, v1.LF, v1.WARD, v1.HOSP_DOOR
THREE = ("3girls, multiple girls, black hair, very long hair, blunt bangs, brown hair, high ponytail, light purple hair, single braid, "
         "girl in sailor uniform, girl in white track jacket, girl in cream cardigan, different hairstyles, different hair colors")
THREE_W = ("3girls, multiple girls, black hair, very long hair, blunt bangs, brown hair, high ponytail, light purple hair, single braid, "
           "duffel coats, scarves, different hairstyles, different hair colors")
BOY = "1boy, boy in foreground, from behind boy, boy facing away from viewer, back view, back of head, short dark brown hair, dark green blazer"
NO_BOY_FACE = "male face, boy looking at viewer, side view of boy"
SOLO_NEG = "2girls, multiple girls, twins, streaked hair, colored inner hair"

picks = json.loads((HERE / "cg_picks_v2.json").read_text(encoding="utf-8"))
merged = json.loads((HERE / "cg_comp_merged.json").read_text(encoding="utf-8"))
spec2 = importlib.util.spec_from_file_location("v2", HERE / "make_cg_comp_v2.py")
v2 = importlib.util.module_from_spec(spec2); spec2.loader.exec_module(v2)
v1_cg = dict(v1.CG); v1_cg.update(v2.CG)   # 2차에서 고친 장면은 2차 프롬프트로

# 다시 뽑기: 메모를 반영한 새 구도 (id: 설명, 장면, 부정)
REDO = {
    "title_a": ("타이틀 A: 노을의 구관 앞, 세 사람과 보리 (인물을 크게, 하늘의 검은 물체 없앰)",
                f"{THREE}, cat, orange tabby cat at feet, standing in a row, medium shot, gap in the middle, empty space between girls, old school building, red brick, sunset, orange sky, cherry blossoms, petals, wind, looking at viewer, gentle smile, nostalgic", "kite, bird, flying object, black object in sky, black cat"),
    "title_b": ("타이틀 B: 접수대에 나란히 앉은 세 사람이 화면(나)을 본다 (사용자 메모)",
                f"{THREE}, sitting side by side at desk, sitting in a row, behind counter, facing viewer, looking at viewer, smile, arms on desk, cat, orange tabby cat sitting on desk, {LF}, open ledger book on desk, spring, sunlight through window, light rays, cowboy shot, symmetrical composition", "standing, from behind"),
    "haru_ward_door": ("하루 r7: 병실 문을 바라보는 하루 (화면이 아니라 문을 봄, 사용자 메모)",
                       f"1girl, solo, {H}, {H_SAILOR}, from side, profile, looking at door, hand reaching for door handle, hesitant, standing in front of door, {HOSP_DOOR}, dim, tense", f"{SOLO_NEG}, looking at viewer"),
    "haru_lastnight": ("하루 r12: 마지막 밤, 한국 교복을 입고 보관함 문턱에 선 하루 (인물을 크게)",
                       f"1girl, solo, {H}, {H_KR}, sleeves past wrists, standing in doorway, holding key ring, {LF}, night, moonlight from window, blue moonlight, looking at viewer, shy smile, blush, cowboy shot", SOLO_NEG),
    "haru_after_kiss": ("하루 H1 그 뒤 키스: 옆에서 본 키스, 역광 실루엣이라 그의 얼굴은 보이지 않음 (사용자 메모)",
                        f"1girl, 1boy, {H}, white blouse, light blue cardigan, kiss, side view, from side, silhouette, backlighting, sunset, on tiptoes, train station platform, cherry blossoms, petals, romantic, cowboy shot", "2girls, detailed male face"),
    "ward_window_crane": ("하루 노멀/배드: 병실 침대 옆 책상 위의 종이학 한 마리 (사용자 메모)",
                          "no humans, still life, hospital room, bedside table next to hospital bed, single white paper crane on bedside table, window, winter, soft morning light, curtain, quiet, close-up", "paper crane on bed, multiple paper cranes"),
    "ward_window_bobbypin": ("여름 노멀/배드: 병실 침대 옆 책상의 실핀 하나 (가까이)",
                             "no humans, still life, close-up, hospital bedside table, single black bobby pin on table, hairpin, glass of water, window, winter, soft light, blurry background, quiet", ""),
    "ledger_nextline": ("가을 배드: 보관함 접수대의 장부, 빈 다음 줄 (가까이)",
                        "no humans, still life, close-up, open ledger book on wooden counter, ruled lines, table columns, last line empty, fountain pen resting on page, lost and found room, warm evening light, quiet", "readable text, letters"),
    "gaeul_blackout_hand": ("가을 r4: 정전된 도서실, 소매에 덮인 손이 내 손을 잡음 (가까이)",
                            f"1girl, solo focus, {G}, {G_UNI}, close-up, holding hands, {POV}, sleeves past fingers, library, bookshelves, blackout, darkness, flashlight on floor, faint light on face, looking down, blush", SOLO_NEG),
    "yeoreum_baton_hand": ("여름 r2: 바통은 내민 손에만, 다른 손은 비어 있음 (사용자 메모)",
                           f"1girl, solo, {Y}, {Y_PE}, running toward viewer, holding one red baton in right hand, outstretched arm, empty left hand, {POV}, reaching hand, running track, sports festival, sunny, motion blur, dynamic angle, determined", f"{SOLO_NEG}, holding two batons, multiple batons, baton in both hands"),
    "yeoreum_after_kiss": ("여름 Y1 그 뒤 키스: 옆에서 본 키스, 노트가 두 얼굴을 가림",
                           f"1girl, 1boy, {Y}, {Y_UNI}, kiss, side view, from side, holding open notebook up beside faces, notebook covering faces, ponytail, running track, spring, cherry blossoms, romantic, cowboy shot", f"2girls, {NO_BOY_FACE}"),
    "true_together": ("진 t1: 같이 찾자, 접수대 뒤에 나란히 서서 신고서를 든 세 사람",
                      f"{THREE}, standing side by side behind counter, each holding a paper form, {LF}, evening, warm light, determined, looking at viewer, cowboy shot", ""),
    "true_ward": ("진 t6: 병실 침대 곁의 세 사람 (뒷모습, 침대의 사람은 커튼에 가려짐)",
                  f"{THREE}, from behind, standing beside hospital bed, curtain partially closed, hospital room, white sheets, window, afternoon light, sad, quiet, wide shot", ""),
    "true_confess": ("진 t7: 세 개의 고백, 한 장 위로 머리를 맞댄 세 사람 (위에서)",
                     f"{THREE}, sitting together at counter, heads close together, writing on one sheet of paper, from above, {LF}, night, desk lamp, warm light, emotional", ""),
    "true_name": ("진 t10: 눈 오는 밤, 코트 차림의 세 사람이 나를 향해 손을 뻗으며 이름을 부름",
                  f"{THREE_W}, {LF}, night, snow outside window, moonlight, calling out, open mouth, tears, reaching toward viewer, outstretched hands, {POV}, emotional, light particles, cowboy shot", ""),
    "true_wake": ("진 t11: 병실 침대에서 올려다본 세 얼굴 (둘레로 들여다봄)",
                  f"{THREE}, {POV}, from below, lying in bed, three girls leaning over viewer, faces in a circle, looking down at viewer, hospital ceiling, morning light, tears of joy, smile", "1girl, solo"),
    "true_photo": ("진 t12: 다시 찍은 사진, 세 사람이 그의 양팔을 끌어안음 (그는 뒷모습)",
                   f"{THREE}, {BOY}, group photo, festival, summer evening, paper lanterns, girls hugging boy's arms from both sides, girl on boy's back, laughing, blush, wide shot", f"{NO_BOY_FACE}, japanese text, sign, kanji"),
}

inp = ROOT / "records" / "comfy" / "input"
inp.mkdir(parents=True, exist_ok=True)
arms = {}
for cid, a in merged["arms"].items():
    p = picks.get(cid, {})
    choice = p.get("choice", "")
    base = dict(model="wai", wh=[1344, 768], steps=28, cfg=6.0, sampler="euler_ancestral", scheduler="normal",
                loras=[["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]], face={"denoise": 0.3})
    if choice in ("a", "b", "c"):
        seed = a["seeds"]["abc".index(choice)]
        src = ROOT / merged["out"] / f"{cid}_s{seed}.png"
        shutil.copy(src, inp / f"cgpick_{cid}.png")
        desc, scene, neg = v1_cg[cid]
        solo = "solo" in scene and "1girl" in scene
        arms[cid] = dict(base, seeds=[606, 707], init=f"cgpick_{cid}.png", init_denoise=0.55,
                         pos=Q + ", " + scene, neg=NEG + (", " + neg if neg else "") + (", " + SOLO_NEG if solo else ""),
                         desc=desc.split(":")[0] + ": " + desc.split(":", 1)[1].strip() + f" (고른 {choice}안을 다듬음)", picked=choice)
    else:
        desc, scene, neg = REDO[cid]
        group = scene.startswith("3girls")
        arms[cid] = dict(base, seeds=[606, 707, 808],
                         pos=Q + ", " + scene, neg=NEG.replace(", twin braids", "") + (", " + neg if neg else ""),
                         desc=desc, picked="redo", note=p.get("note", ""))
out = HERE / "cg_comp_v3.json"
out.write_text(json.dumps({"round": "cg_comp_v3", "seed": 606, "out": "records/cg_comp/v3", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out, len(arms), sum(1 for a in arms.values() if a.get("init")), "refine")
