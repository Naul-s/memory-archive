<div align="center">

# 🏷️ 추억 보관함

**구관 1층, 아무도 찾으러 오지 않는 유실물 보관함에서 시작되는 이야기**

픽셀아트 학원 연애 비주얼 노벨 · 반전이 있는 감동 엔딩

**한국어** · [English](README.en.md)

![Unity](https://img.shields.io/badge/Unity-6000.6-black?logo=unity)
![Ink](https://img.shields.io/badge/Script-Ink-5b4a8b)
![C#](https://img.shields.io/badge/C%23-URP%202D-239120?logo=csharp)
![Python](https://img.shields.io/badge/Art%20pipeline-Python-3776AB?logo=python&logoColor=white)
![Platform](https://img.shields.io/badge/Target-PC%20(Steam)-1b2838?logo=steam)
![Status](https://img.shields.io/badge/Status-개발%20중-orange)

</div>

---

## 📖 소개

봄, 낡은 구관 1층의 유실물 보관함. 당신을 볼 수 있는 사람은 이 학교에 단 세 명뿐입니다.
무언가를 잃어버린 세 소녀와 고양이 한 마리, 그리고 한 해 동안의 계절.
그들이 잃어버린 물건을 함께 찾아 주는 동안, 당신이 잃어버린 것도 조금씩 모습을 드러냅니다.

| | 이름 | 한 줄 소개 |
|:-:|---|---|
| 🌸 | **미즈키 하루** | 일본 자매학교에서 온 교환학생. 단어장을 만들며 한국어를 배운다 |
| ☀️ | **강여름** | 반장이자 육상부. 누구에게나 먼저 손을 내미는 사람 |
| 🍂 | **백가을** | 3학년 도서위원장. 진지한 얼굴로 농담을 하고, 매일 손글씨 일기를 쓴다 |
| 🐈 | **보리** | 구관에 사는 길고양이 |

> ⚠️ 스포일러 주의: `game/Assets/Resources/Story/`의 Ink 원고에는 이야기의 결말이 들어 있습니다.

## ✨ 특징

- **사람을 고르지 않는 선택지.** 누구에게 갈지가 아니라 *어떻게 대할지*를 고릅니다. 쌓인 마음에 따라 방과 후 장면과 루트가 저절로 갈립니다.
- **알아듣기.** 하루의 일본어는 처음엔 들리는 대로만 나옵니다. 이야기가 진행되며 배운 단어부터 하나씩 뜻이 보입니다.
- **건네주기.** 찾은 유실물을 알맞은 때에 돌려주는 것이 루트의 결말을 바꿉니다.
- **흐름 지도.** 갈림길을 한눈에 보고, 지나온 갈림길로 돌아가 다른 길을 걸어 볼 수 있습니다.
- **엔딩 10개.** 루트마다 세 가지 결말과 하나의 진엔딩.
- **640×360 픽셀 화면**을 정수 배율로만 키워(FHD 3배, QHD 4배, 4K 6배) 픽셀이 번지지 않습니다.

## 🗂️ 저장소 구성

```
game/        Unity 프로젝트
  Assets/Scripts/          런타임(C#), 에디터 도구, EditMode·PlayMode 테스트
  Assets/Resources/Story/  Ink 원고와 데이터(단어장, 유실물, 인물 수첩)
art/         픽셀아트 파이프라인 (Python·Node): 생성 레시피, 정리, 팔레트, CG 보정
tools/       소리 다듬기, 대사 점검 도구
```

> ⚠️ **그림·소리·글꼴 파일과 기획 문서는 이 저장소에 들어 있지 않습니다.** 코드와 원고만 공개합니다.
> 에셋 없이 열면 배경·캐릭터·CG가 이름표가 붙은 단색 상자로 나옵니다(게임은 그대로 진행됩니다).

## 🛠️ 기술 스택

| 영역 | 사용 |
|---|---|
| 엔진 | Unity 6000.6.8f1, 2D URP |
| 시나리오 | [Ink](https://github.com/inkle/ink) + ink-unity-integration |
| 화면 | 코드로 조립하는 UI (`Game` 컴포넌트), 장면 하나(`Main.unity`) |
| 테스트 | Unity Test Framework (EditMode: 원고의 단어키·아이템 ID 검사 포함, PlayMode) |
| 아트 | ComfyUI(로컬) 일러스트 → PixelLab 픽셀 변환 → Python으로 팔레트·외곽선 정리 |
| 글꼴 | 물마루, Galmuri (SIL OFL) |

## 🚀 열어 보기

1. Unity **6000.6.8f1**을 설치합니다.
2. Unity Hub에서 `game/` 폴더를 프로젝트로 엽니다. 패키지(ink-unity-integration 포함)는 자동으로 받아집니다.
3. `Assets/Scenes/Main.unity`를 열고 재생합니다.

명령줄 테스트 (저장소 최상위에서):

```powershell
Unity.exe -batchmode -projectPath game -runTests -testPlatform EditMode -testResults Logs/tests.xml
```

## 🎨 아트 파이프라인

캐릭터와 CG는 외부 AI 도구로 원본을 만들고, 코드로 다듬습니다.

1. **원본 일러스트**: 로컬 ComfyUI (상업 이용이 가능한 모델만 사용)
2. **픽셀 변환**: PixelLab
3. **정리**: `art/pipeline/pixclean.py` 등으로 외톨이 픽셀 제거, 팔레트 맞춤, 1px 외곽선
4. **부분 보정**: 마음에 든 그림은 고정하고 잘못된 부분만 마스크로 다시 그림 (`art/cg/repaint_local.py`)

> 출시판은 Steam 규정에 따라 AI 생성 콘텐츠 사용을 고지합니다.

## 🤝 만든 방식

기획·피드백은 사람이, 기획 초안·시나리오·코드·아트 작업은 [Claude Code](https://claude.com/claude-code)가 맡는 1인 개발 + AI 협업 프로젝트입니다.
기획 문서, 작업 규칙, 에이전트·스킬 정의는 스포일러가 많아 비공개로 두었습니다.

## 📄 라이선스

All rights reserved. 이 저장소의 코드와 원고는 열람용으로 공개되어 있으며, 별도 허락 없이 복제·배포·상업적 이용을 할 수 없습니다.
사용한 글꼴과 소리의 출처·라이선스는 각 에셋 폴더의 크레디트 파일에 정리되어 있습니다(에셋과 함께 비공개).
