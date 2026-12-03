// 방과 후 (2026-12-01 세 번째, docs/16 3절)
// 사용자: "선택지로 한 명을 골라서 가는 느낌이 싫다. 호감도에 따라 자동으로."
// 1장과 2장에 두 번씩, 그동안 가장 가까워진 사람이 먼저 찾아온다. 같은 사람이 또 오면 그 사람의 다음 이야기(①→②).
// 장면은 free_haru.ink, free_yeoreum.ink, free_gaeul.ink 에 있다 (터널, 끝은 ->->).
// 3장의 축제 준비 사흘(ch2_days.ink)도 같은 함수로 고른다.

VAR f1_h = 0       // 1장에서 하루와 보낸 방과 후
VAR f1_y = 0
VAR f1_g = 0
VAR f2_h = 0       // 2장
VAR f2_y = 0
VAR f2_g = 0
VAR free_slot = 0  // 지금이 그 장의 몇 번째 방과 후인지 (1: 4월 말·6월 하순, 2: 5월 중순·7월 중순). ① 장면이 두 번째 칸에 올 수도 있어서 날짜를 이걸로 가른다

// 점수 = 2 × 호감 − 5 × (지금까지 그 사람과 보낸 방과 후 수). 가장 높은 사람.
// 방과 후 한 번에 호감이 2 오르므로(들어올 때 1, 장면 안 선택 1) 같은 사람이 이어서 오려면 그만큼 앞서 있어야 한다.
// 같으면 덜 본 사람, 그래도 같으면 하루 > 반장 > 선배.
// 한 사람에게 마음을 쓴 플레이어는 그 사람과 계속 보내고, 고르게 대한 플레이어는 세 사람을 돌아가며 본다.
=== function free_pick(nh, ny, ng) ===
~ temp sh = 2 * aff_haru - 5 * nh
~ temp sy = 2 * aff_yeoreum - 5 * ny
~ temp sg = 2 * aff_gaeul - 5 * ng
~ temp best = "haru"
~ temp bs = sh
~ temp bn = nh
{ sy > bs || (sy == bs && ny < bn):
    ~ best = "yeoreum"
    ~ bs = sy
    ~ bn = ny
}
{ sg > bs || (sg == bs && ng < bn):
    ~ best = "gaeul"
}
~ return best


=== ch1_free ===
// 1장 방과 후 (터널). 4월 말(#7 다음)과 5월 중순(#8 다음)
~ free_slot = f1_h + f1_y + f1_g + 1
~ temp who = free_pick(f1_h, f1_y, f1_g)
{ who == "haru": -> haru }
{ who == "yeoreum": -> yeoreum }
-> gaeul

= haru
~ f1_h += 1
~ aff_haru += 1
{ f1_h == 1:
    -> ch1_fh1 ->
- else:
    -> ch1_fh2 ->
}
->->

= yeoreum
~ f1_y += 1
~ aff_yeoreum += 1
{ f1_y == 1:
    -> ch1_fy1 ->
- else:
    -> ch1_fy2 ->
}
->->

= gaeul
~ f1_g += 1
~ aff_gaeul += 1
{ f1_g == 1:
    -> ch1_fg1 ->
- else:
    -> ch1_fg2 ->
}
->->


=== ch2_free ===
// 2장 방과 후 (터널). 6월 하순(#12 다음)과 7월 중순(#13 다음)
~ free_slot = f2_h + f2_y + f2_g + 1
~ temp who = free_pick(f1_h + f2_h, f1_y + f2_y, f1_g + f2_g)
{ who == "haru": -> haru }
{ who == "yeoreum": -> yeoreum }
-> gaeul

= haru
~ f2_h += 1
~ aff_haru += 1
{ f2_h == 1:
    -> ch2_fh1 ->
- else:
    -> ch2_fh2 ->
}
->->

= yeoreum
~ f2_y += 1
~ aff_yeoreum += 1
{ f2_y == 1:
    -> ch2_fy1 ->
- else:
    -> ch2_fy2 ->
}
->->

= gaeul
~ f2_g += 1
~ aff_gaeul += 1
{ f2_g == 1:
    -> ch2_fg1 ->
- else:
    -> ch2_fg2 ->
}
->->
