// 시스템 시험용 장면입니다. 본편 원고가 아닙니다.
// 대사창, 연출 태그, 이름 입력, 알아듣기, 유실물 획득, 선반 조사, 건네주기, 일반 선택지, 저장을 한 번씩 지나갑니다.

=== dev_test ===
#bg:lostfound_evening
#shelf:on
(시스템 시험 장면입니다. 화면을 누르거나 스페이스 키로 넘깁니다.)
구관 1층, 유실물 보관함. 오늘도 복도의 학생들은 나를 지나쳐 간다.
당번 장부의 이름 칸이 비어 있다.
#input:name
이름을 적었다. 잉크가 번져서 읽을 수 없게 됐다.
~ get_item("umbrella_blue")
~ get_item("nametag_pe")
접수 바구니에 물건이 들어와 있다. 파란 우산, 체육복 이름표.
~ get_item("wordbook_haru")
그리고 손바닥만 한 단어장.
(오른쪽 위의 "선반"에서 물건을 살펴볼 수 있습니다. 살펴본 물건은 건넬 때 사연이 함께 보입니다.)
#show:haru:neutral:center
문이 열리고, 세일러복 차림의 교환학생이 들어온다.
haru: <ja>[[やくそく=약속=yakusoku]]、[[まもりに=지키러=mamoru]][[きたよ=왔어=kuru]]</ja>
무슨 말인지 하나도 알아듣지 못했다.
#expr:haru:flustered
haru: ……저기. 내 거, 여기…… 있어요?
haru: 작은…… 책. 단어, 적는 거.
-> give_tutorial

= give_tutorial
* [단어장을 내민다 #give:wordbook_haru]
    ~ piece += 1
    #expr:haru:smile
    haru: <ja>[[ありがとう=고마워=arigatou]]</ja>
    ~ learn("arigatou")
    아리가토. 그 말은 안다. 고맙다는 뜻이다.
    haru: <ja>[[ありがとう=고마워=arigatou]]</ja>……. 당번.
* [파란 우산을 내민다 #give:umbrella_blue]
    #expr:haru:surprised
    haru: 비…… 안 와요.
    haru: 그래도, <ja>[[ありがとう=고마워=arigatou]]</ja>.
    ~ learn("arigatou")
    결국 단어장은 그녀가 선반에서 직접 찾아갔다.
* [체육복 이름표를 내민다 #give:nametag_pe]
    #expr:haru:pout
    haru: ……이거, 내 이름 아니에요.
    결국 단어장은 그녀가 선반에서 직접 찾아갔다.
- -> after_give

= after_give
#expr:haru:neutral
haru: 너, 보여. 다른 사람…… 안 보여?
* [보인다고 한다]
    me: ……나 보여?
    #expr:haru:smile
    haru: 응. 보여.
* [얼버무린다]
    #expr:haru:pout
    haru: ……이상한 사람.
-
~ learn("mamoru")
~ learn("kuru")
(시험용으로 단어 두 개를 배웠습니다. 첫날의 그 말을 다시 들어 봅니다.)
#expr:haru:serious
haru: <ja>[[やくそく=약속=yakusoku]]、[[まもりに=지키러=mamoru]][[きたよ=왔어=kuru]]</ja>
마지막 한 단어만 아직 들리지 않는다.
#expr:haru:neutral
haru: <ja>[[またね=또 봐=matane]]</ja>
#hide:haru
{ piece > 0:
    돌려준 것은 단어장 하나였는데, 방이 조금 덜 조용해진 것 같았다.
- else:
    단어장이 있던 자리가 비어 있다.
}
~ ending("DEV")
(시험 장면 끝. 다음 줄에서 타이틀로 돌아갑니다.)
-> END

=== dev_fork ===
// 미리보기용: 갈림길 띠 (#branch:fork)
#bg:lostfound_evening
#shelf:on
선배가 책갈피를 끼운 쪽을 다시 펼친다. 낯선 글씨의 줄이 이어진다.
* [낯선 글씨가 적힌 줄들을 따라가 본다 #branch:fork]
    -> END
* [오늘 들어온 물건부터 주인을 찾아 준다 #branch:fork]
    -> END
