<div align="center">

# 추억 보관함

*The Memory Archive*

한국어 · [English](README.en.md)

</div>

<br>

## 이야기

봄에 시작해서 겨울에 끝나는 1년입니다. 유실물 보관함 당번이 된 당신은 무언가를 잃어버린 세 사람과 함께 그 물건을 찾습니다.

세 사람의 이름은 계절에서 따왔습니다.

| 계절 | 이름 | |
|---|---|---|
| 봄 | 미즈키 하루 | 일본 자매학교에서 온 교환학생. 단어장을 만들며 한국어를 배운다. 표정이 안 보이는 전화는 싫다 |
| 여름 | 강여름 | 반장이자 육상부 400m. 사람 이름 외우기가 특기. 혼자 밥 먹는 걸 못 견딘다 |
| 가을 | 백가을 | 3학년 도서위원장. 농담을 진지한 얼굴로 해서 아무도 농담인 줄 모른다. 매일 손으로 일기를 쓴다 |
| | 보리 | 구관에 사는 길고양이 |

## 저장소

```
game/Assets/Scripts/
  Core/        상태, 저장, 원고 해석, 흐름 지도, 엔딩 판정
  Runtime/     화면, 대사창, 연출, 날씨, 소리
  Editor/      에셋 가져오기 규칙, 화면 캡처, 자동 진행
  Tests/       EditMode 테스트 (원고의 단어키·물건 ID 검사 포함)
  PlayTests/   PlayMode 테스트
game/Assets/Resources/Story/
               Ink 원고 약 13,000줄, 단어장·유실물·인물 수첩 JSON
art/
  pipeline/    생성 레시피, 픽셀 정리, 팔레트 맞춤
  cg/          CG 부분 보정
  core/        린트·외곽선 엔진 (Node)
tools/
  audio/       효과음·환경음 다듬기
  qa/          대사 점검
```

이 저장소에는 그림, 소리, 글꼴이 없습니다. 그대로 열면 배경과 캐릭터 자리에 이름표가 붙은 단색 상자가 나오지만, 처음부터 끝까지 진행은 됩니다.

## 만든 방식

혼자 만드는 게임입니다. 방향을 정하고, 결과를 보고, 고칠 점을 말하는 건 사람이 합니다. 기획 초안, 원고, 코드, 그림 작업은 [Claude Code](https://claude.com/claude-code)와 함께 합니다.

## 크레디트

- 글꼴: [물마루](https://github.com/mushsooni/mulmaru) (Mushsooni), [Galmuri](https://github.com/quiple/galmuri) (quiple). 모두 SIL OFL 1.1
- 원고 엔진: [Ink](https://github.com/inkle/ink) (inkle)
- 음악: Kevin MacLeod ([incompetech.com](https://incompetech.com), CC BY 4.0), Roskovair (CC0)
- 효과음: [Kenney](https://kenney.nl) (CC0), Wikimedia Commons (CC0)

## 라이선스

All rights reserved. 코드와 원고는 읽어 보시라고 공개해 두었습니다. 복제, 재배포, 상업적 이용은 먼저 허락을 받아 주세요.
