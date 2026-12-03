using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>단어장, 선반, 기록에 쓰는 공용 창: 제목 + 스크롤 목록 + 아래 설명 + 닫기.</summary>
    public sealed class ListPanel : MonoBehaviour
    {
        RectTransform root;
        RectTransform content;
        TextMeshProUGUI title;
        TextMeshProUGUI footer;
        RectTransform listBox, rule2;
        float panelH, headH, baseFootH;
        bool open;

        public bool IsOpen => open;
        public RectTransform Content => content;

        public static ListPanel Create(Transform screen, string name)
        {
            var rt = Ui.Fill(screen, name);
            var view = rt.gameObject.AddComponent<ListPanel>();
            view.root = rt;
            view.Build();
            rt.gameObject.SetActive(false);
            return view;
        }

        void Build()
        {
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.45f);

            int pad = Ui.Pad;
            float w = Mathf.Round(Ui.W * 0.56f), h = Mathf.Round(Ui.H * 0.76f);
            float x = (Ui.W - w) / 2f, y = Mathf.Round((Ui.H - h) / 2f) + 4;
            var panel = Ui.Frame(root, "Panel", x, y, w, h, Ui.Panel, Ui.LineSoft);

            headH = Ui.RowH + pad;
            baseFootH = Ui.LineH * 2 + pad;
            panelH = h;
            float closeW = Mathf.Round(Ui.F * 3.6f);
            title = Ui.Text(panel, "Title", pad, pad - 1, w - closeW - pad * 3, Ui.RowH, "", Ui.Accent, TextAlignmentOptions.MidlineLeft);
            Ui.Btn(panel, "Close", w - pad - closeW - 2, pad - 1, closeW, Ui.RowH, "닫기", Close);
            Ui.Box(panel, "Rule", pad, headH + 2, w - pad * 2 - 2, 1, Ui.LineSoft);
            content = Ui.ScrollList(panel, "List", pad, headH + 5, w - pad * 2 - 2, h - headH - baseFootH - 12);
            listBox = (RectTransform)content.parent.parent;
            rule2 = Ui.Box(panel, "Rule2", pad, h - baseFootH - 4, w - pad * 2 - 2, 1, Ui.LineSoft).rectTransform;
            footer = Ui.Text(panel, "Footer", pad, h - baseFootH, w - pad * 2 - 2, baseFootH - pad / 2f, "", Ui.TextDim);
            Ui.Paragraph(footer);
        }

        /// <summary>아래 설명 칸 높이를 바꾸고 그만큼 목록을 줄인다 (긴 사연이 창 밖으로 넘치지 않게, 2026-12-01).</summary>
        void LayoutFooter(float footH)
        {
            float top = headH + 5;
            listBox.sizeDelta = new Vector2(listBox.sizeDelta.x, Mathf.Round(panelH - headH - footH - 12));
            rule2.anchoredPosition = new Vector2(rule2.anchoredPosition.x, -Mathf.Round(panelH - footH - 4));
            var frt = footer.rectTransform;
            frt.anchoredPosition = new Vector2(frt.anchoredPosition.x, -Mathf.Round(panelH - footH));
            frt.sizeDelta = new Vector2(frt.sizeDelta.x, Mathf.Round(footH - Ui.Pad / 2f));
        }

        void FitFooter()
        {
            float need = footer.GetPreferredValues(footer.text, footer.rectTransform.sizeDelta.x, 0).y;
            float footH = Mathf.Clamp(Mathf.Ceil(need) + Ui.Pad + 4, baseFootH, Mathf.Round(panelH * 0.58f));
            LayoutFooter(footH);
        }

        public void Open(string titleText, string footerText = "")
        {
            if (!open) Modal.OpenCount++;
            open = true;
            root.gameObject.SetActive(true);
            title.text = titleText;
            footer.text = footerText;
            footer.color = Ui.TextDim;
            FitFooter();
            Ui.ClearChildren(content);
        }

        /// <summary>목록 칸 전체에 공책 줄을 깐다 (ListButton 줄과 같은 간격, 목록과 함께 스크롤). Open 다음에 부른다.</summary>
        public void RuledBackground()
        {
            var viewport = content.parent as RectTransform;
            float vh = viewport != null ? viewport.rect.height : 200f;
            var lines = Ui.Rect(content, "NbLines", 0, 0, content.rect.width, vh);
            lines.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            lines.anchorMin = new Vector2(0, 1); lines.anchorMax = new Vector2(1, 1);
            lines.offsetMin = new Vector2(0, -vh); lines.offsetMax = new Vector2(0, 0);
            float pitch = Ui.RowH + 2;
            for (float y = 2 + Ui.RowH - 1; y < vh; y += pitch)
            {
                var r = Ui.Box(lines, "NbRule", 0, y, 10, 1, Notebook.RuleBlue);
                var rt = r.rectTransform;
                rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
                rt.offsetMin = new Vector2(0, -y - 1); rt.offsetMax = new Vector2(0, -y);
            }
        }

        public void SetFooter(string text, bool bright = true)
        {
            footer.text = text;
            footer.color = bright ? (Color)Ui.TextColor : (Color)Ui.TextDim;
            FitFooter();
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            Modal.OpenCount--;
            root.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (open) Modal.OpenCount--;
        }
    }
}
