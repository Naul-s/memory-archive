using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>대사창. 이름칸, 본문(한 글자씩 나옴), 다음 줄 표시.</summary>
    public sealed class DialogueView : MonoBehaviour
    {
        public const int BodyLines = 3;
        public float charsPerSecond = 45f;

        RectTransform root;
        Image nameBox;
        TextMeshProUGUI nameText;
        TextMeshProUGUI bodyText;
        TextMeshProUGUI arrow;
        Image arrowImage;
        CanvasGroup group;
        RectTransform panelRt;
        float shownAt;
        bool advanceRequested;

        /// <summary>대사창의 높이. 본문 세 줄과 위아래 여백.</summary>
        public static int PanelHeight => BodyLines * Ui.LineH + Ui.Pad * 2 - (Ui.LineH - Mathf.RoundToInt(Ui.F)) + 2 + ExtraH;
        /// <summary>대사창을 조금 더 넉넉하게 (2026-11-30 사용자: "세로가 좀 더 길어도").</summary>
        const int ExtraH = 14;
        /// <summary>대사창 윗변의 y. 캐릭터의 아래쪽은 여기서부터 가려진다.</summary>
        public static int PanelTop => Ui.H - Ui.Margin - PanelHeight;

        public static DialogueView Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "Dialogue");
            var view = rt.gameObject.AddComponent<DialogueView>();
            view.root = rt;
            view.Build();
            return view;
        }

        /// <summary>대사창 종이의 진하기 (설정). 글자는 그대로 진하다.</summary>
        public void SetPanelOpacity(float a)
        {
            if (panelRt == null) return;
            var img = panelRt.GetComponent<Image>();
            if (img != null) img.color = new Color(1, 1, 1, a);
        }

        void Build()
        {
            int x = Ui.Margin * 2, w = Ui.W - Ui.Margin * 4, h = PanelHeight, y = PanelTop;
            int inset = Mathf.RoundToInt(Ui.F * 1.5f);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var panel = Ui.Frame(root, "Panel", x, y, w, h, Ui.Panel, Ui.LineSoft, false, "dialogue");
            panelRt = (RectTransform)panel.parent;
            // 공책 줄: 글줄마다 밑줄이 하나씩 (빨간 여백선 오른쪽부터)
            var ruledSprite = Ui.UiSprite("ruled");
            if (ruledSprite != null)
            {
                var ruled = Ui.Box(panel, "Ruled", 15, Ui.Pad + 5, w - 22, Ui.LineH * BodyLines, Color.white);
                ruled.sprite = ruledSprite;
                ruled.type = Image.Type.Tiled;
                ruled.pixelsPerUnitMultiplier = 1f;
            }
            bodyText = Ui.Text(panel, "Body", inset, Ui.Pad + 7, w - inset * 2, h - Ui.Pad * 2, "", Ui.TextColor);
            Ui.Paragraph(bodyText);
            arrow = Ui.Text(panel, "Arrow", w - inset - 2, h - Ui.F - 5, Ui.F, Ui.F, "▼", Ui.Accent, TextAlignmentOptions.Center);
            var arrowSprite = Ui.UiSprite("arrow");
            if (arrowSprite != null)
            {
                // 글자 대신 작은 화살표 그림이 위아래로 까딱인다
                arrow.text = "";
                arrowImage = Ui.Box(arrow.transform, "Img", (Ui.F - 7) / 2f, Ui.F - 7, 7, 5, Color.white);
                arrowImage.sprite = arrowSprite;
            }

            // 이름칸: 대사창 윗변에 걸친 꼬리표
            int nameW = Mathf.RoundToInt(Ui.F * 6.5f), nameH = Ui.RowH + 2;
            nameBox = Ui.Box(root, "NameBox", x + inset - 8, y - nameH + 4, nameW, nameH, Ui.LineSoft);
            var plate = Ui.UiSprite("nameplate");
            Transform nameParent;
            if (plate != null)
            {
                Ui.Slice(nameBox, plate);
                nameParent = Ui.Rect(nameBox.transform, "Fill", 6, 1, nameW - 8, nameH - 2);
            }
            else nameParent = Ui.Box(nameBox.transform, "Fill", 1, 1, nameW - 2, nameH - 2, Ui.PanelLight).transform;
            nameText = Ui.Text(nameParent, "Name", 0, 0, nameW - 8, nameH - 2, "", Ui.LightText, TextAlignmentOptions.Center);
            arrow.gameObject.SetActive(false);
        }

        static readonly System.Collections.Generic.Dictionary<string, string> PlateIds = new System.Collections.Generic.Dictionary<string, string>
        {
            { "하루", "haru" }, { "여름", "yeoreum" }, { "가을", "gaeul" }, { "보리", "bori" },
            { "최 선생님", "teacher" }, { "어머니", "mom" }, { "할머니", "grandma" },
        };

        /// <summary>보이기·숨기기. 숨었다가 다시 나올 때는 아래에서 살짝 올라오며 나타난다.</summary>
        public void SetVisible(bool visible)
        {
            bool was = root.gameObject.activeSelf;
            root.gameObject.SetActive(visible);
            if (visible && !was) shownAt = Time.unscaledTime;
        }

        void Update()
        {
            if (group == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - shownAt) / 0.22f);
            group.alpha = Mathf.Round(t * 6f) / 6f;
            float bump = 0f;
            if (bumpT > 0f) { bumpT -= Time.unscaledDeltaTime; bump = Mathf.Round(Mathf.Sin(Mathf.Clamp01(1f - bumpT / 0.2f) * Mathf.PI) * 3f); }
            if (panelRt != null) panelRt.anchoredPosition = new Vector2(panelRt.anchoredPosition.x, -(DialogueView.PanelTop + Mathf.Round((1f - t) * 6f / 2f) * 2f - bump));
            if (arrowImage != null && arrow.gameObject.activeSelf)
                arrowImage.rectTransform.anchoredPosition = new Vector2((Ui.F - 7) / 2f, -(Ui.F - 7) - ((int)(Time.unscaledTime * 3f) % 2));
        }

        float bumpT;
        /// <summary>외치는 줄: 대사창이 톡 튄다.</summary>
        public void Bump() => bumpT = 0.2f;

        /// <summary>다음 줄로. 글자가 나오는 중이면 한 번에 다 보여 준다.</summary>
        public void RequestAdvance() => advanceRequested = true;

        /// <summary>쌓인 "다음" 요청을 꺼내 쓴다 (당번 일지처럼 대사창 밖에서 누르기를 받을 때).</summary>
        public bool TakeAdvance()
        {
            if (!advanceRequested) return false;
            advanceRequested = false;
            return true;
        }
        /// <summary>Ctrl 넘기기 중에는 텀 없이.</summary>
        public bool instantAdvance;
        /// <summary>자동 테스트용: 넘김 텀·문장부호 쉼·장 제목 카드 같은 기다림을 모두 끈다.</summary>
        public static bool NoDelays;

        static readonly System.Collections.Generic.Dictionary<string, float> Voices = new System.Collections.Generic.Dictionary<string, float>
        {
            { "하루", 1.28f }, { "여름", 1.12f }, { "가을", 0.96f }, { "보리", 1.6f },
            { "최 선생님", 0.86f }, { "어머니", 0.9f }, { "할머니", 0.78f },
        };
        float voice;   // 0이면 블립 없음 (지문)

        void SetLine(string speakerName, string richText)
        {
            voice = !string.IsNullOrEmpty(speakerName) && Voices.TryGetValue(speakerName, out var v) ? v : (!string.IsNullOrEmpty(speakerName) ? 1.0f : 0f);
            SetVisible(true);
            bool hasName = !string.IsNullOrEmpty(speakerName);
            nameBox.gameObject.SetActive(hasName);
            nameText.text = hasName ? speakerName : "";
            // 이름표는 말하는 사람의 색 꼬리표
            if (hasName)
            {
                var plate = Ui.UiSprite("nameplate_" + (PlateIds.TryGetValue(speakerName, out var pid) ? pid : "default"));
                if (plate != null) Ui.Slice(nameBox, plate);
            }
            bodyText.text = richText;
            // 지문·독백은 살짝 흐리게 해서 대사와 구분한다
            bodyText.color = hasName ? (Color)Ui.TextColor : (Color)Ui.TextDim;
        }

        /// <summary>기다림 없이 한 줄을 전부 보여 준다 (불러오기 직후, 미리보기 캡처).</summary>
        public void ShowImmediate(string speakerName, string richText)
        {
            SetLine(speakerName, richText);
            bodyText.maxVisibleCharacters = 99999;
            arrow.gameObject.SetActive(true);
        }

        /// <summary>한 글자씩 보여 주고, 플레이어가 넘길 때까지 기다린다.</summary>
        public IEnumerator Show(string speakerName, string richText, bool instant = false)
        {
            SetLine(speakerName, richText);
            arrow.gameObject.SetActive(false);
            bodyText.maxVisibleCharacters = 0;
            bodyText.ForceMeshUpdate();
            int total = bodyText.textInfo.characterCount;
            advanceRequested = false;

            float shown = 0f, lineStart = Time.unscaledTime;
            while (!instant && shown < total)
            {
                if (advanceRequested)
                {
                    // 연타로 줄을 건너뛰지 않게: 나오기 시작하고 0.15초 안의 누름은 버린다
                    if (NoDelays || Time.unscaledTime - lineStart > 0.15f) break;
                    advanceRequested = false;
                }
                int before = Mathf.FloorToInt(shown);
                shown += charsPerSecond * Time.unscaledDeltaTime;
                int now = Mathf.Min(total, Mathf.FloorToInt(shown));
                bodyText.maxVisibleCharacters = now;
                if (now > before && now > 0)
                {
                    char c = bodyText.textInfo.characterInfo[now - 1].character;
                    // 목소리 블립: 글자 두 개마다, 빈칸·문장부호는 빼고
                    if (voice > 0f && now % 2 == 0 && !char.IsWhiteSpace(c) && !char.IsPunctuation(c)) AudioDirector.Blip(voice);
                    // 문장부호 뒤에서 잠깐 숨을 쉰다 (말하는 박자)
                    float pause = c == '…' ? 0.22f : (c == '.' || c == '?' || c == '!' || c == '。') ? 0.16f : (c == ',' || c == '、') ? 0.08f : 0f;
                    if (pause > 0f && now < total && charsPerSecond < 100f && !NoDelays)
                    {
                        float until = Time.unscaledTime + pause;
                        while (Time.unscaledTime < until && !advanceRequested) yield return null;
                    }
                }
                yield return null;
            }
            bodyText.maxVisibleCharacters = 99999;
            advanceRequested = false;
            arrow.gameObject.SetActive(true);
            float fullAt = Time.unscaledTime;

            float t = 0f;
            while (true)
            {
                // 다 나온 뒤 0.22초는 숨을 고른다 (그 사이의 누름은 버림)
                if (advanceRequested)
                {
                    if (NoDelays || Time.unscaledTime - fullAt >= 0.22f || instantAdvance) { if (!instantAdvance) AudioDirector.Ui("advance"); break; }
                    advanceRequested = false;
                }
                // 다음 줄 표시를 깜빡인다
                t += Time.unscaledDeltaTime;
                if (arrowImage == null) arrow.alpha = Mathf.PingPong(t * 2f, 1f) > 0.5f ? 1f : 0.3f;
                yield return null;
            }
            advanceRequested = false;
            arrow.gameObject.SetActive(false);
        }
    }
}
