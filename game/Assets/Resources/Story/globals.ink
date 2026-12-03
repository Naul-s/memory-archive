// 전역 변수와 EXTERNAL 함수 (docs/06 6절)
VAR aff_haru = 0
VAR aff_yeoreum = 0
VAR aff_gaeul = 0
VAR route = ""            // "", "haru", "yeoreum", "gaeul", "true"
VAR fw_partner = ""       // 2장 불꽃놀이 상대
VAR piece = 0             // 조각: 4 이상 해피, 2~3 노멀, 1 이하 배드
VAR rescued = false       // 3장 끝 보리의 구제를 썼는지
VAR player_name = "한결"  // 장부에 적은 이름. 런타임이 넣는다. 진 루트 t10 전에는 원고에서 쓰지 않는다

EXTERNAL learn(word_key)
EXTERNAL knows(word_key)
EXTERNAL get_item(item_id)
EXTERNAL has_item(item_id)
EXTERNAL return_item(item_id)   // 주인에게 돌려줌: 선반에서 사라진다
EXTERNAL cleared(route_id)
EXTERNAL ending(ending_id)

// 아래는 Inky 같은 Ink 편집기에서 혼자 돌려 볼 때 쓰는 대체 함수입니다. 게임에서는 Unity 쪽 함수가 불립니다.
=== function learn(word_key) ===
~ return

=== function knows(word_key) ===
~ return false

=== function get_item(item_id) ===
~ return

=== function has_item(item_id) ===
~ return true

=== function return_item(item_id) ===
~ return

=== function cleared(route_id) ===
~ return false

=== function ending(ending_id) ===
~ return
