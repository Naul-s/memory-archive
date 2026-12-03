# -*- coding: utf-8 -*-
"""CG 픽셀판 고르기 페이지 자료 만들기 (2026-12-02, 사용자: 컷씬마다 선택할 수 있게).
A = 지금 게임에 들어간 판, B·C = 같은 구도의 다른 시드를 같은 방식으로 픽셀화·색 손질한 판.
→ records/cg/pick_page/img/{ID}_{키}.png, scenes.json"""
import os, json, shutil
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "records", "cg", "pick_page")
GAME = os.path.join(ROOT, "game", "Assets", "Resources", "Art", "cg")
ALT = os.path.join(ROOT, "records", "cg", "alt", "fix")
# (구역, ID, 짧은 이름, 원고 속 장면)
S = [
 ("하루 루트", "haru_cranes", "종이학", "보관함 상자를 열자 종이학이 쏟아진다. 하루가 한 마리를 손에 올린다"),
 ("하루 루트", "haru_sea_cry", "바다", "노을 진 방파제. 하루가 말을 잃고 운다"),
 ("하루 루트", "haru_ward_door", "병실 문", "병원 5층 복도. 하루가 반쯤 열린 병실 문 앞에 선다"),
 ("하루 루트", "haru_lastnight", "마지막 밤", "우리 학교 교복을 빌려 입은 하루가 밤의 보관함 문 앞에 선다"),
 ("하루 루트", "haru_morning_ward", "아침 병실", "1주기 다음 날 아침. 하루가 이불 위의 손을 두 손으로 감싼다"),
 ("하루 루트", "haru_after", "1년 뒤 역", "일본의 작은 역, 벚꽃이 지는 봄. 하루가 손을 흔든다"),
 ("하루 루트", "haru_after_kiss", "키스 (해피)", "하루가 발돋움을 한다. 그림자 둘이 겹친다"),
 ("하루 루트", "ward_window_crane", "창가 종이학 (노멀·배드)", "병실 창가 꽃병 옆에 날개 한쪽이 짧은 종이학"),
 ("하루 루트", "ward_window_flowers", "창가 꽃 (배드)", "금요일, 어머니가 프리지어를 꽂는다"),
 ("하루 루트", "bad_spring_hall", "봄 복도 (배드)", "새 학기 복도. 아무도 나를 보지 않는다"),
 ("여름 루트", "yeoreum_baton_hand", "바통", "체육대회 계주. 반장이 바통을 내민다"),
 ("여름 루트", "yeoreum_ward_door", "병실 문", "병원 복도. 반장의 눈이 열린 문틈으로 간다"),
 ("여름 루트", "yeoreum_rain_track", "빗속 트랙", "둘이 나란히 서서 비를 맞는다"),
 ("여름 루트", "yeoreum_stairs_confess", "계단 고백", "해가 계단에 내려온다. 반장이 1년 늦은 고백을 한다"),
 ("여름 루트", "yeoreum_first_here", "먼저 왔어", "\"이번엔 내가 먼저 왔어.\" 숨이 턱까지 찬 반장"),
 ("여름 루트", "yeoreum_after_notebook", "노트의 빈칸", "1년 넘게 비워 둔 칸. \"이름은 네가 직접 써.\""),
 ("여름 루트", "yeoreum_after_kiss", "키스 (해피)", "포니테일이 시야를 가린다. 입술이 닿았다 떨어진다"),
 ("여름 루트", "ward_window_bobbypin", "창가 실핀 (노멀·배드)", "꽃병 옆에 겨울부터 놓인 실핀 하나"),
 ("가을 루트", "gaeul_blackout_hand", "정전", "정전된 도서실. 소매에 덮인 손이 내 손을 잡는다"),
 ("가을 루트", "gaeul_bookmark_window", "책갈피", "단풍 창가에서 선배가 단풍잎 책갈피를 든다"),
 ("가을 루트", "gaeul_ward_door", "병실 문", "선배는 병실 문턱까지만 간다"),
 ("가을 루트", "gaeul_stairs_two", "계단 둘", "선배가 1년 만에 구관 계단을 한 단 밟는다"),
 ("가을 루트", "gaeul_first_page", "새 수첩 첫 장", "병실 침대 옆. 선배가 새 수첩 첫 장을 읽는다"),
 ("가을 루트", "gaeul_first_page_wake", "깨어남", "천장이 하얗다. 옆에서 누가 숨을 들이쉰다"),
 ("가을 루트", "gaeul_station_kiss", "역 키스 (해피)", "발차 벨. 카디건 소매가 눈앞을 가리고 입술이 닿는다"),
 ("가을 루트", "gaeul_train_page", "기차 (노멀)", "2월 말 상행 기차. 선배가 새 수첩에 오늘 줄을 쓴다"),
 ("가을 루트", "ledger_nextline", "장부 다음 줄 (배드)", "당번 장부. 마지막 줄 밑에 다음 줄이 비어 있다"),
 ("가을 루트", "spring_hall_back", "봄 복도 (배드)", "구관 자리에 가림벽. 신관 복도를 아무도 돌아보지 않는다"),
 ("진 루트", "true_together", "같이 찾자", "접수대 뒤에 나란히 선 세 사람. \"우리, 같이 찾자.\""),
 ("진 루트", "true_ward", "병실", "침대 곁의 세 사람. 커튼 너머로 누운 사람의 윤곽"),
 ("진 루트", "true_confess", "세 개의 고백", "밤의 보관함. 담요를 둘러쓰고 한 장 위로 머리를 맞댄다"),
 ("진 루트", "true_name", "이름", "눈 오는 밤. 처음으로 내 이름이 불린다"),
 ("진 루트", "true_wake", "깨어남", "병실 천장. 세 얼굴이 나를 들여다본다"),
 ("진 루트", "true_photo", "다시 찍은 사진", "여름 축제. 셋이 내 팔을 끌어안고 플래시가 터진다"),
]
alts = json.load(open(os.path.join(ROOT, "records", "cg", "alt", "alts.json")))
os.makedirs(os.path.join(OUT, "img"), exist_ok=True)
scenes = []
for n, (sec, cid, head, desc) in enumerate(S, 1):
    shutil.copy(os.path.join(GAME, cid + ".png"), os.path.join(OUT, "img", f"{cid}_A.png"))
    opts = [{"key": "A", "label": "A · 지금 게임", "src": f"img/{cid}_A.png"}]
    for i, k in enumerate(alts.get(cid, [])):
        f = os.path.join(ALT, f"{cid}__{k}.png")
        if not os.path.exists(f): continue
        key = "BC"[i]
        shutil.copy(f, os.path.join(OUT, "img", f"{cid}_{key}.png"))
        opts.append({"key": key, "label": key + " · 다른 판", "src": f"img/{cid}_{key}.png"})
    scenes.append({"n": n, "sec": sec, "id": cid, "head": head, "desc": desc, "opts": opts})
json.dump(scenes, open(os.path.join(OUT, "scenes.json"), "w", encoding="utf-8"), ensure_ascii=False)
print(len(scenes), sum(len(s["opts"]) for s in scenes))
