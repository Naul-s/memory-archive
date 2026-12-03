# -*- coding: utf-8 -*-
"""타이틀·이벤트 CG의 구도 초안 레시피를 만든다 (2026-12-02, 사용자: PixelLab 전에 어떤 구도로 갈지 ComfyUI로 먼저).
규칙: .claude/skills/image-prompt/SKILL.md. 작가명·IP명 없음, original, general(SFW).
주인공은 얼굴을 그리지 않는다(docs/08 7절): 뒷모습, 손(pov hands), 화면 밖.
실행: python art/pipeline/recipes/make_cg_comp_v1.py  → cg_comp_v1.json 생성 → python art/pipeline/gen.py art/pipeline/recipes/cg_comp_v1.json
"""
import json, pathlib

Q = "masterpiece, best quality, amazing quality, very aesthetic, absurdres, newest, general, original, game cg, official art, scenery, cinematic lighting, depth of field, anime coloring, cel shading"
NEG = ("bad quality, worst quality, worst detail, sketch, censor, nsfw, lowres, bad anatomy, bad hands, extra fingers, "
       "text, watermark, signature, speech bubble, multiple views, border, chibi, loli, child, glasses, "
       "(blue hair:1.2), multicolored hair, twin braids")

# 캐릭터 ID 패킷 (chars_v1.json과 같은 단어, 같은 순서)
H = "black hair, very long hair, straight hair, hime cut, blunt bangs, single braid, side braid, hair tie, grey eyes, star-shaped pupils"
H_SAILOR = "serafuku, white shirt, blue sailor collar, light blue neckerchief, blue pleated skirt"
H_KR = "school uniform, dark green blazer, dark red neck ribbon, green plaid skirt"
Y = "brown hair, chestnut hair, high ponytail, long hair, swept bangs, hairclip, orange scrunchie, brown eyes, thick eyebrows"
Y_UNI = "school uniform, white shirt, dark red neck ribbon, white track jacket, green plaid skirt"
Y_PE = "gym uniform, white t-shirt, track jacket tied around waist"
G = "grey hair, light purple hair, long hair, single braid, braid over shoulder, swept bangs, half-closed eyes, purple eyes, mole under eye"
G_UNI = "school uniform, oversized cardigan, cream cardigan, sleeves past fingers, yellow neck ribbon, green blazer, green plaid skirt"
G_COAT = "duffel coat, grey duffel coat, light purple scarf, sleeves past fingers"
BOY_BACK = "1boy, from behind, back of head, short dark brown hair, faceless male, school uniform, dark green blazer"
POV = "pov, pov hands, first-person view"
# 여럿이 나오는 그림: 특징이 서로 번지지 않게 사람마다 짧게
H3 = "girl with long straight black hair and blunt bangs in white sailor uniform"
Y3 = "girl with brown high ponytail in white track jacket"
G3 = "girl with light purple braid over shoulder in cream cardigan"

LF = "lost and found room, old school building, wooden shelves, cardboard boxes, reception counter, wooden floor"
HOSP_DOOR = "hospital corridor, hospital room door, sliding door, blank name plate, linoleum floor, fluorescent light"
WARD = "hospital room, hospital bed, white sheets, window, curtain, morning light"

# id: (설명, 프롬프트 장면 블록, 추가 부정)
CG = {
    # ---------- 타이틀 ----------
    "title_a": ("타이틀 A: 노을의 구관 앞, 세 사람과 보리, 가운데 한 자리가 비어 있음",
                f"3girls, multiple girls, cat, orange tabby cat, standing in a row, wide shot, from below, old school building, red brick, sunset, orange sky, cherry blossoms, petals, wind, "
                f"girl on left: {Y}, {Y_UNI}, girl in center: {H}, {H_SAILOR}, girl on right: {G}, {G_UNI}, empty space between girls, looking at viewer, nostalgic, emotional", ""),
    "title_b": ("타이틀 B: 보관함 안, 창으로 드는 봄볕, 접수대의 장부와 보리, 세 사람이 접수대를 둘러쌈",
                f"3girls, multiple girls, cat, orange tabby cat sitting on counter, {LF}, open ledger book on counter, empty chair behind counter, window, spring, sunlight, light rays, dust particles, "
                f"{H}, {H_SAILOR}, {Y}, {Y_UNI}, {G}, {G_UNI}, wide shot, peaceful, nostalgic", ""),
    # ---------- 하루 ----------
    "haru_cranes": ("하루 r2: 종이학 101마리를 펴는 하루", f"1girl, solo, {H}, {H_SAILOR}, sitting at counter, unfolding paper crane, many paper cranes, origami cranes scattered on counter, {LF}, evening, warm lamp light, upper body, looking down, gentle smile", ""),
    "haru_sea_cry": ("하루 r4: 가을 바다 방파제에서 우는 하루", f"1girl, solo, {H}, {H_SAILOR}, crying, tears, standing on breakwater, concrete pier, autumn sea, sunset, wind, hair blowing, from side, wide shot, emotional", ""),
    "haru_ward_door": ("하루 r7: 병실 문 앞에 선 하루 (세 루트 같은 구도)", f"1girl, solo, {H}, {H_SAILOR}, standing in front of door, hand on door handle, from behind, looking back over shoulder, {HOSP_DOOR}, tense, dim", ""),
    "haru_lastnight": ("하루 r12: 마지막 밤, 한국 교복을 입고 보관함 문에 선 하루", f"1girl, solo, {H}, {H_KR}, sleeves slightly long, standing in doorway, holding keys, {LF}, night, moonlight from window, dark room, looking at viewer, shy smile, full body", ""),
    "haru_morning_ward": ("하루 H1: 병원의 아침, 침대 곁에서 손을 잡은 하루 (그의 얼굴은 화면 밖)", f"1girl, solo focus, {H}, {H_KR}, sitting beside hospital bed, holding hands, {POV}, lying in bed, {WARD}, tears of joy, smile, close-up", ""),
    "haru_after": ("하루 H1 그 뒤: 1년 뒤 일본의 역 앞, 벚꽃", f"1girl, solo, {H}, casual clothes, white blouse, light blue cardigan, standing in front of train station, japanese town, cherry blossoms, spring, waving, looking at viewer, smile, wide shot", ""),
    "haru_after_kiss": ("하루 H1 그 뒤 키스: 그의 뒷모습이 얼굴을 가림", f"1girl, {BOY_BACK}, {H}, casual clothes, on tiptoes, face hidden by boy's head, hands on his shoulders, cherry blossoms, train station, spring, romantic, cowboy shot", ""),
    "ward_window_crane": ("하루 노멀/배드: 병실 창틀의 종이학 한 마리 (사람 없음)", "no humans, still life, hospital room window sill, single paper crane, white origami crane, window, winter, soft light, curtain, quiet", ""),
    "bad_spring_hall": ("공용 배드: 다시 온 봄, 신관 복도를 걸어가는 그의 뒷모습", f"{BOY_BACK}, solo, walking away, school hallway, new building, spring, cherry blossoms outside window, sunlight, long corridor, lonely, wide shot", ""),
    "ward_window_flowers": ("하루 배드: 병실 창가의 꽃", "no humans, still life, hospital room window sill, small flower vase, white flowers, window, winter, soft light, quiet", ""),
    # ---------- 여름 ----------
    "yeoreum_baton_hand": ("여름 r2: 계주에서 바통을 내민 손 (그의 시점)", f"1girl, solo, {Y}, {Y_PE}, running toward viewer, holding baton, outstretched arm, relay baton, red baton, {POV}, running track, sports festival, sunny, motion blur, dynamic angle, determined", ""),
    "yeoreum_ward_door": ("여름 r7: 병실 문 앞의 반장", f"1girl, solo, {Y}, {Y_UNI}, standing in front of door, hand on door, from behind, looking back over shoulder, {HOSP_DOOR}, tense, out of breath", ""),
    "yeoreum_rain_track": ("여름 r8: 비 오는 트랙의 반장", f"1girl, solo, {Y}, {Y_PE}, wet hair, wet clothes, standing on running track, heavy rain, overcast, crying, smiling, looking up, wide shot, emotional", ""),
    "yeoreum_stairs_confess": ("여름 r12: 같은 계단에서의 고백", f"1girl, solo, {Y}, {G_COAT.replace('light purple scarf', 'orange scarf')}, standing on stairs, old school building stairs, night, dim light, from below, blush, tears, holding chest, confession", ""),
    "yeoreum_first_here": ("여름 Y1: 이번엔 내가 먼저 왔어, 병실에 뛰어든 반장", f"1girl, solo focus, {Y}, {Y_UNI}, leaning on hospital bed, {POV}, lying in bed, {WARD}, out of breath, big smile, tears, close-up", ""),
    "yeoreum_after_notebook": ("여름 Y1 그 뒤: 봄의 트랙, 이름 외우기 노트 첫 장", f"1girl, solo, {Y}, {Y_UNI}, holding open notebook, showing notebook to viewer, spiral notebook, running track, spring, cherry blossoms, grin, looking at viewer", ""),
    "yeoreum_after_kiss": ("여름 Y1 그 뒤 키스: 노트와 포니테일이 얼굴을 가림", f"1girl, 1boy, {Y}, {Y_UNI}, faces hidden behind notebook, holding notebook up, ponytail, running track, spring, cherry blossoms, romantic, from side", ""),
    "ward_window_bobbypin": ("여름 노멀/배드: 병실 창틀의 실핀", "no humans, still life, hospital room window sill, single black bobby pin, hairpin, window, winter, soft light, quiet", ""),
    # ---------- 가을 ----------
    "gaeul_blackout_hand": ("가을 r4: 정전된 도서실, 소매 속 손이 내 손을 찾음", f"1girl, solo focus, {G}, {G_UNI}, library, bookshelves, blackout, dark, flashlight beam on floor, {POV}, reaching hand, holding hands, sleeves past fingers, close-up", ""),
    "gaeul_bookmark_window": ("가을 r6: 가을 창가, 낙엽 책갈피", f"1girl, solo, {G}, {G_UNI}, sitting by window, library, holding maple leaf bookmark, red maple leaf, autumn, autumn leaves outside, warm afternoon light, looking at viewer, slight smile, upper body", ""),
    "gaeul_ward_door": ("가을 r7: 병실 문 앞의 선배", f"1girl, solo, {G}, {G_UNI}, standing in front of door, hand on door, from behind, looking back over shoulder, {HOSP_DOOR}, tense", ""),
    "gaeul_stairs_two": ("가을 r12: 졸업식 전날, 처음으로 계단을 오르는 두 사람", f"1girl, {BOY_BACK}, {G}, {G_COAT}, climbing stairs, holding his sleeve, old school building stairs, from below, from behind, winter, evening light, together", ""),
    "gaeul_first_page": ("가을 G1: 졸업식 날의 첫 장", f"1girl, solo, {G}, {G_UNI}, writing in notebook, fountain pen, new notebook, first page, sitting at desk, graduation, flower corsage, winter morning light, gentle smile", ""),
    "gaeul_first_page_wake": ("가을 G1: 깨어난 그에게 보여 주는 첫 장 (병실)", f"1girl, solo focus, {G}, {G_COAT}, showing notebook to viewer, open notebook, {POV}, lying in bed, {WARD}, smile, tears", ""),
    "gaeul_station_kiss": ("가을 G1 그 뒤 키스: 봄의 기차역, 소매가 얼굴을 가림", f"1girl, 1boy, {G}, casual clothes, cream cardigan, sleeves past fingers, face hidden by sleeve, train station platform, spring, cherry blossoms, romantic, from side", ""),
    "gaeul_train_page": ("가을 노멀: 기차 안에서 수첩을 읽는 선배", f"1girl, solo, {G}, {G_COAT}, sitting in train, train interior, window, reading notebook, looking down, winter landscape outside, quiet, melancholic", ""),
    "spring_hall_back": ("가을 배드: 봄의 복도와 그의 뒷모습", f"{BOY_BACK}, solo, standing in hallway, school hallway, spring, sunlight through windows, cherry blossoms, lonely, wide shot", ""),
    "ledger_nextline": ("가을 배드: 장부의 다음 줄 (사람 없음)", "no humans, still life, open ledger book, handwriting, fountain pen, wooden desk, close-up, soft light, quiet", ""),
    # ---------- 진 루트 ----------
    "true_together": ("진 t1: 같이 찾자, 접수대에 모인 세 사람", f"3girls, multiple girls, {LF}, standing around counter, three paper forms on counter, evening, {Y}, {Y_UNI}, {H}, {H_SAILOR}, {G}, {G_UNI}, determined, looking at viewer, cowboy shot", ""),
    "true_ward": ("진 t6: 병실의 세 사람", f"3girls, multiple girls, {WARD}, standing beside hospital bed, empty bed sheets, {Y}, {Y_UNI}, {H}, {H_SAILOR}, {G}, {G_UNI}, sad, quiet, wide shot", ""),
    "true_confess": ("진 t7: 세 개의 고백, 한 장에 함께 적는 세 사람", f"3girls, multiple girls, {LF}, night, desk lamp, writing on one sheet of paper, sitting together at counter, {Y}, {Y_UNI}, {H}, {H_SAILOR}, {G}, {G_UNI}, from above, emotional", ""),
    "true_name": ("진 t10: 이름을 부르는 순간", f"3girls, multiple girls, {LF}, night, moonlight, snow outside window, calling out, open mouth, tears, reaching out, {Y}, {G_COAT.replace('light purple scarf', 'orange scarf')}, {H}, {H_KR}, {G}, {G_COAT}, {POV}, emotional, light particles", ""),
    "true_wake": ("진 t11: 눈을 뜬 아침, 위에서 들여다보는 세 사람", f"3girls, multiple girls, {POV}, from below, lying in bed, looking down at viewer, hospital ceiling, morning light, {Y}, {H}, {G}, tears of joy, smile", ""),
    "true_photo": ("진 t12: 다시 찍은 사진, 그의 얼굴은 팔과 머리에 가려짐", f"3girls, 1boy, multiple girls, group photo, festival, summer evening, paper lanterns, {Y}, {Y_UNI}, {H}, {H_SAILOR}, {G}, cream cardigan, girls pulling boy, boy's face hidden by arm, laughing, blush, wide shot", ""),
}

# 여럿이 나오는 장면은 짧은 패킷으로 바꾼다
for cid, v in list(CG.items()):
    d, sc, ng = v
    if "3girls" in sc:
        for long, short in ((f"{Y}, {Y_UNI}", Y3), (f"{H}, {H_SAILOR}", H3), (f"{G}, {G_UNI}", G3), (f"{H}, {H_KR}", "girl with long straight black hair in dark green blazer"),
                            (f"{G}, {G_COAT}", "girl with light purple braid in grey duffel coat"), (f"{Y}, {G_COAT.replace('light purple scarf', 'orange scarf')}", "girl with brown ponytail in grey duffel coat"),
                            (f"{Y}, {H}, {G}", f"{Y3}, {H3}, {G3}"), (f"{G}, cream cardigan", G3), (f"girl on left: {Y3}", f"girl on left: {Y3}")):
            sc = sc.replace(long, short)
        CG[cid] = (d, sc, ng)

arms = {}
for cid, (desc, scene, neg) in CG.items():
    arms[cid] = {
        "model": "wai", "wh": [1344, 768], "steps": 28, "cfg": 6.0,
        "sampler": "euler_ancestral", "scheduler": "normal", "seeds": [101, 202],
        "loras": [["Eyes_for_Illustrious_Lora_Perfect_anime_eyes.safetensors", 0.5, 0.5]],
        "face": {"denoise": 0.3},
        "pos": Q + ", " + scene,
        "neg": NEG + (", " + neg if neg else "") + (", 2girls, multiple girls, twins" if "solo" in scene and "1girl" in scene else ""),
        "desc": desc,
    }
out = pathlib.Path(__file__).with_name("cg_comp_v1.json")
out.write_text(json.dumps({"round": "cg_comp_v1", "seed": 101, "out": "records/cg_comp/v1", "arms": arms}, ensure_ascii=False, indent=1), encoding="utf-8")
print(out, len(arms), "arms")
