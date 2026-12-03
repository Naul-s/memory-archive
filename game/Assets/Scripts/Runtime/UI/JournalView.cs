using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 당번 일지 (2026-12-01, 사용자: "스토리가 이해가 확 되는 부분이 없다, 이어지는 느낌이 안 든다").
    /// 장이 끝날 때 주인공이 장부 맨 뒷장에 지금까지 알게 된 것과 모르는 것을 적는다. 플레이어가 줄거리를 한 번 정리하고 다음 장으로 넘어가게 한다.
    /// 원고: #journal:open:제목  → 이어지는 지문 줄이 한 줄씩 공책에 적힌다 (누를 때마다 한 줄)  → #journal:close
    ///   "【...】"로 시작하는 줄은 빨간 소제목, 나머지는 "— " 붙은 줄.
    /// 규칙을 설명하지 않는다: 본 것(사실)과 물음만 적는다 (CLAUDE.md "판타지는 현실 쪽으로").
    /// </summary>
    public sealed class JournalView : MonoBehaviour
    {
        RectTransform root, list;
        CanvasGroup group;
        public bool IsOpen { get; private set; }

        public static JournalView Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "Journal");
            var v = rt.gameObject.AddComponent<JournalView>();
            v.root = rt;
            v.group = rt.gameObject.AddComponent<CanvasGroup>();
            v.group.blocksRaycasts = false;   // 누르기는 뒤의 화면 버튼이 받는다
            rt.gameObject.SetActive(false);
            return v;
        }

        public IEnumerator Open(string title)
        {
            var page = BuildPage(title);
            AudioDirector.Ui("book_open");
            // 펼치는 동안 살짝 떠오름
            group.alpha = 0f;
            var prt = (RectTransform)page.parent;
            var basePos = prt.anchoredPosition;
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.25f)
            {
                group.alpha = Mathf.Round(k * 4f) / 4f;
                prt.anchoredPosition = basePos + new Vector2(0, -Mathf.Round((1f - k) * 6f));
                yield return null;
            }
            group.alpha = 1f;
            prt.anchoredPosition = basePos;
        }

        /// <summary>미리보기용: 일지 한 쪽을 다 적힌 모습으로.</summary>
        public void PreviewInstant(string title, IList<string> lines)
        {
            BuildPage(title);
            foreach (var l in lines) AddLine(l);
        }

        RectTransform BuildPage(string title)
        {
            Ui.ClearChildren(root);
            root.gameObject.SetActive(true);
            IsOpen = true;
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.55f);
            dim.raycastTarget = false;
            float w = 380, h = Ui.H - 56;
            float x = Mathf.Round((Ui.W - w) / 2f), y = 30;
            var page = Ui.Frame(root, "Page", x, y, w, h, Ui.Panel, Ui.Line, raycast: false);
            float pw = w - 6;
            Notebook.Margin(page, 22, 1, h - 8);
            var t = Ui.Text(page, "Title", 30, 10, pw - 40, Ui.LineH, title, Ui.Accent, TextAlignmentOptions.MidlineLeft);
            t.ForceMeshUpdate();
            Notebook.Underline(page, 29, 10 + Ui.LineH - 3, Mathf.Round(t.preferredWidth) + 4, Ui.Accent);
            // 공책 줄
            for (float ry = 10 + Ui.LineH + 6 + Ui.LineH - 1; ry < h - 10; ry += Ui.LineH)
                Notebook.Rule(page, 2, ry, pw - 4);
            list = Ui.Rect(page, "Lines", 30, 10 + Ui.LineH + 6, pw - 42, h - Ui.LineH - 26);
            var lay = list.gameObject.AddComponent<VerticalLayoutGroup>();
            lay.childControlWidth = true; lay.childControlHeight = true;
            lay.childForceExpandWidth = true; lay.childForceExpandHeight = false;
            lay.spacing = 0;
            return page;
        }

        TextMeshProUGUI AddLine(string rich)
        {
            bool heading = rich.StartsWith("【");
            var go = new GameObject(heading ? "Head" : "Line", typeof(RectTransform)) { layer = Ui.UiLayer };
            go.transform.SetParent(list, false);
            var tx = go.AddComponent<TextMeshProUGUI>();
            Ui.Style(tx, heading ? (Color)Ui.Accent : (Color)Ui.TextColor, TextAlignmentOptions.TopLeft);
            Ui.Paragraph(tx);                        // 대사창과 같은 줄 간격 = 공책 줄 간격
            tx.text = heading ? rich : "— " + rich;
            tx.margin = new Vector4(heading ? 0 : 4, 5, 0, 0);   // 글자 아랫선이 공책 줄 바로 위에 오게 (2026-12-02: 미리보기에서 재어 보니 -2면 줄이 다음 글줄 머리를 지나서 7px 내림)
            // 폭을 먼저 정해야 줄 수가 맞게 나온다 (레이아웃은 다음 프레임에 폭을 준다)
            ((RectTransform)go.transform).sizeDelta = new Vector2(list.sizeDelta.x, Ui.LineH * 4);
            tx.ForceMeshUpdate();
            // 두 줄 이상이면 실제 줄 간격을 재서 공책 줄 간격(LineH)과 똑같아지게 맞춘다
            if (tx.textInfo.lineCount >= 2)
            {
                float pitch = tx.textInfo.lineInfo[0].baseline - tx.textInfo.lineInfo[1].baseline;
                if (Mathf.Abs(pitch - Ui.LineH) > 0.5f)
                {
                    tx.lineSpacing += (Ui.LineH - pitch) / (tx.fontSize * 0.01f);
                    tx.ForceMeshUpdate();
                }
            }
            // 줄 높이를 공책 줄 간격(LineH)의 배수로 맞춘다
            var le = go.AddComponent<LayoutElement>();
            int lines = Mathf.Max(1, tx.textInfo.lineCount);
            le.preferredHeight = lines * Ui.LineH;
            return tx;
        }

        /// <summary>한 줄을 펜으로 적듯 보여 주고, 누를 때까지 기다린다.</summary>
        public IEnumerator Write(string rich, DialogueView dialogue, bool fast)
        {
            bool heading = rich.StartsWith("【");
            var tx = AddLine(rich);
            int total = tx.textInfo.characterCount;
            dialogue.TakeAdvance();
            if (!fast)
            {
                AudioDirector.Ui(heading ? "pen" : "page2");
                float cps = 60f;
                for (float c = 0; c < total; c += Time.unscaledDeltaTime * cps)
                {
                    tx.maxVisibleCharacters = Mathf.FloorToInt(c);
                    if (dialogue.TakeAdvance()) break;
                    yield return null;
                }
            }
            tx.maxVisibleCharacters = 99999;
            if (fast) { yield return null; yield break; }
            // 소제목은 바로 다음 줄로, 내용 줄은 누를 때까지
            if (heading) { yield return new WaitForSecondsRealtime(0.15f); yield break; }
            while (!dialogue.TakeAdvance()) yield return null;
            AudioDirector.Ui("advance");
        }

        public IEnumerator Close(DialogueView dialogue, bool fast)
        {
            if (!fast)
            {
                dialogue.TakeAdvance();
                while (!dialogue.TakeAdvance()) yield return null;
                AudioDirector.Ui("book_close");
                for (float k = 1; k > 0f; k -= Time.unscaledDeltaTime / 0.2f)
                {
                    group.alpha = Mathf.Round(k * 4f) / 4f;
                    yield return null;
                }
            }
            IsOpen = false;
            root.gameObject.SetActive(false);
            Ui.ClearChildren(root);
            group.alpha = 1f;
        }
    }
}
