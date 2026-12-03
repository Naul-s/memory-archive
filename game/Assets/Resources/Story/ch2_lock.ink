// 3장 끝: 누가 돌아오나 (2026-12-01 추가, 같은 날 세 번째로 고침. docs/16 5절)
// 축제 다음 날 저녁, 세 사람이 하나씩 보관함을 나간 뒤. 그동안 가장 가까워진 사람이 돌아온다.
// 정하는 법: 호감이 가장 높은 사람. 같으면 불꽃놀이를 같이 본 사람. 그래도 같으면 하루 > 반장 > 선배.
// 세 사람과 고르게 가까워졌으면(셋 다 TRUE_MIN 이상, 가장 높은 사람과 낮은 사람의 차가 TRUE_GAP 이하) 셋이 같이 돌아온다 → 진 루트.
// 사용자: "모두 엔딩도 선택해서 하는 게 아니라 호감이 고르게 분포됐을 때 자연스럽게". 클리어 조건은 없다.

CONST TRUE_MIN = 8   // 세 사람 모두에게 다가가면 각 8~10 (Ink 검사, 2026-12-01). 첫 선택지만 고르거나 무작위면 닿지 않는다
CONST TRUE_GAP = 3   // 마지막 방과 후가 한 사람에게 +2를 주므로 3까지 본다

=== function all_close() ===
~ temp lo = aff_haru
~ temp hi = aff_haru
{ aff_yeoreum < lo:
    ~ lo = aff_yeoreum
}
{ aff_gaeul < lo:
    ~ lo = aff_gaeul
}
{ aff_yeoreum > hi:
    ~ hi = aff_yeoreum
}
{ aff_gaeul > hi:
    ~ hi = aff_gaeul
}
~ return lo >= TRUE_MIN && hi - lo <= TRUE_GAP

=== function top_heroine() ===
~ temp h = aff_haru * 10
~ temp y = aff_yeoreum * 10
~ temp g = aff_gaeul * 10
{ fw_partner == "haru":
    ~ h += 5
}
{ fw_partner == "yeoreum":
    ~ y += 5
}
{ fw_partner == "gaeul":
    ~ g += 5
}
{ h >= y && h >= g:
    ~ return "haru"
}
{ y >= g:
    ~ return "yeoreum"
}
~ return "gaeul"


=== ch2_12_back ===
// 장면: ch2_12_back (3장 끝의 갈림: 호감으로 정해진다. 글은 없다)
{ all_close(): -> ch2_12_all }
~ temp who = top_heroine()
{ who == "haru": -> ch2_12_haru }
{ who == "yeoreum": -> ch2_12_yeoreum }
-> ch2_12_gaeul


=== ch2_12_haru ===
// 장면: ch2_12_haru (3장 끝, 하루가 돌아온다)
// 목적: 하루 이야기로 들어가는 문. 문턱에서 돌아본 하루가 다시 와서 찾아 달라고 한다
// 등장: me, haru
// 복선: 하루 r1의 신고서(품명 칸), "내가 찾을게"(r9)
#save
#bg:lostfound_night
#shelf:on
장부를 덮고 불을 끄려는데 복도에서 발소리가 돌아온다. 작고 빠른 발소리다.
#show:haru:serious:center
하루다. 아까 문턱에서 한 번 돌아보던 그 자리에 다시 서 있다. 숨이 차다. 교문까지 갔다가 뛰어온 모양이다.
haru: 당번. 사진, 선반에 있어요?
꼬리표를 달아서 올려 두었다고 대답한다. 하루는 선반 쪽을 보지만 가까이 가지는 않는다.
haru: 사진이 뭐라고 해도, 나는 봤어요. 그건 내 거예요. 내가 본 거.
haru: ……근데, 무서워요. 하나 더 없어질까 봐.
하루가 접수대 위에 손을 얹는다. 장부 비고란, 6월의 그 줄 위다. 말 한마디. 접수 불가.
{ c2_h >= 3:
    정문 벤치에서 버스를 세 대 보낸 저녁이 떠오른다. 하루가 그 말을 하지 못한 곳은 거기다.
}
haru: 2학기가 되면. 그거, 같이 찾아 줄 수 있어요?
haru: 혼자서는…… 어디부터 찾아야 하는지, 몰라요.
대답은 금방 나온다. 누구 것부터 찾을지는 지금 정해졌다.
2학기 첫날부터 찾자고 대답한다.
#expr:haru:surprised
하루가 접수대에서 손을 뗀다. 그러고는 고개를 깊이 숙인다.
#expr:haru:neutral
haru: <ja>[[ありがとう=고마워=arigatou]]</ja>. ……고마워요. 한국말로도.
#hide:haru
~ route = "haru"
~ piece = 0
~ rescued = false
#routein:haru
-> h3_01_search


=== ch2_12_yeoreum ===
// 장면: ch2_12_yeoreum (3장 끝, 반장이 돌아온다)
// 목적: 여름 이야기로 들어가는 문. 까먹은 걸 분실물처럼 찾겠다고 한다
// 등장: me, yeoreum
// 복선: 여름 r1의 신고서("준 사람: 모름"). 오른쪽 머리(ch2_dy3)
#save
#bg:lostfound_night
#shelf:on
복도 불이 하나씩 꺼진다. 문을 닫으려는데 문이 먼저 발에 차여 열린다.
#se:door_slam
#show:yeoreum:serious:center
반장이다. 아까 들고 나간 빈 상자를 그대로 안고 있다.
yeoreum: 상자 버리러 갔다가 왔어. 분리수거장 닫혔더라.
분리수거장에는 문이 없다.
반장이 상자를 내려놓고 오른손으로 귀 위를 만진다.
{ c2_y >= 3:
    소나기 오던 날, 천막 밑에서 만지던 자리다.
}
yeoreum: 사진 보고 생각했어. 나 자꾸 뭘 까먹는 거 같아. 사진에서는 너를 까먹고, 머리에서는 뭘 까먹고.
yeoreum: 까먹은 건 찾으면 되잖아. 분실물처럼. 그치?
yeoreum: 2학기 되면 신고할 거야. 정식으로, 종이에 써서. 받아 줄 거지?
받아 주겠다고 대답한다.
{ fw_partner == "yeoreum":
    당번이니까, 라는 말은 붙이지 않았다. 반장이 그런 대답은 싫다고 했으니까.
}
#expr:yeoreum:smile
yeoreum: 좋아. 접수 1번이다. 누가 먼저 와 있으면 새치기할 거야.
반장은 상자를 다시 안고 간다. 버리러 간다던 그 상자를.
#hide:yeoreum
~ route = "yeoreum"
~ piece = 0
~ rescued = false
#routein:yeoreum
-> y3_01_report


=== ch2_12_gaeul ===
// 장면: ch2_12_gaeul (3장 끝, 선배가 돌아온다)
// 목적: 가을 이야기로 들어가는 문. 지난겨울의 수첩에 뭐가 적혀 있었는지 알고 싶어졌다
// 등장: me, gaeul
// 복선: 가을 r1의 신고서(특징 칸). "수능 전에"
#save
#bg:lostfound_night
#shelf:on
불을 끄려는데 뒷문에서 노크 소리가 난다. 그 문을 두드리는 사람은 한 명뿐이다.
#se:door_slide
#show:gaeul:neutral:center
gaeul: 깜빡하고 안 적은 게 있어서.
선배가 접수대 앞에 서서 수첩을 편다. 펜을 꺼내 놓고, 쓰지는 않는다.
gaeul: 오늘 기록. 사진 한 장. 사람 하나가 없음. 찍은 사람은 봤음.
gaeul: 여기까지는 적었어. 그다음을 모르겠어.
{ c2_g >= 2:
    초점은 당번 군, 이라고 적던 도서실의 오후가 떠오른다. 그날 선배는 화면을 오래 봤다.
}
#expr:gaeul:serious
gaeul: 작년 겨울 수첩. 한 권만 없다고 했지.
gaeul: 잃어버렸다는 기록도 없어서 찾을 생각이 없었어. 그런데 오늘 사진을 보니까, 그 한 권에 뭐가 적혀 있었는지 알고 싶어.
gaeul: 2학기에. 수능 전에. 같이 찾아 줄 수 있어?
찾겠다고 대답한다. 수능 전에.
#expr:gaeul:surprised
선배가 그제야 펜을 든다.
#expr:gaeul:neutral
gaeul: 기록할게. 8월 11일. 당번 군이 그러겠다고 함.
그 줄을 다 적고 나서야 펜 뚜껑을 닫는다. 선배는 뒷문으로 나간다. 들어온 길로.
#hide:gaeul
~ route = "gaeul"
~ piece = 0
~ rescued = false
#routein:gaeul
-> g3_01_missing
