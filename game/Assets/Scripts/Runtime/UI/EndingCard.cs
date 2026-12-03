using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>엔딩을 본 뒤에 뜨는 카드 (임시 디자인). 엔딩 이름, 본 엔딩 수, 다음에 할 수 있는 일 한 줄.</summary>
    public sealed class EndingCard : MonoBehaviour
    {
        RectTransform root;
        TextMeshProUGUI count, title, hint;
        Action onClose;
        bool open;
        CanvasGroup group;
        float openedAt;

        public static EndingCard Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "EndingCard");
            var view = rt.gameObject.AddComponent<EndingCard>();
            view.root = rt;
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = Ui.Ink;
            bg.raycastTarget = true;
            view.group = rt.gameObject.AddComponent<CanvasGroup>();

            float y = Mathf.Round(Ui.H * 0.3f);
            view.count = Ui.Text(rt, "Count", 0, y, Ui.W, Ui.LineH, "", Ui.LightDim, TextAlignmentOptions.Center);
            view.title = Ui.Text(rt, "Title", 0, y + Ui.LineH + 6, Ui.W, Ui.F * 2 + 4, "", Ui.LightText, TextAlignmentOptions.Center, Ui.F * 2);
            view.hint = Ui.Text(rt, "Hint", Ui.W * 0.15f, y + Ui.LineH + Ui.F * 2 + 24, Ui.W * 0.7f, Ui.LineH * 3, "", Ui.LightDim, TextAlignmentOptions.Top);
            Ui.Paragraph(view.hint);
            view.hint.alignment = TextAlignmentOptions.Top;
            float w = Mathf.Round(Ui.F * 9f), h = Ui.RowH + 2;
            Ui.Btn(rt, "EndOK", (Ui.W - w) / 2f, Mathf.Round(Ui.H * 0.72f), w, h, "처음 화면으로", view.Close);
            rt.gameObject.SetActive(false);
            return view;
        }

        public void Show(string endingId, int seen, int clearedRoutes, bool branchSaved, Action onClose)
        {
            this.onClose = onClose;
            count.text = "엔딩  " + seen + " / " + Endings.Count;
            title.text = Endings.Title(endingId);
            hint.text = Endings.Hint(endingId, clearedRoutes, branchSaved);
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            openedAt = Time.unscaledTime;
            if (!open) Modal.OpenCount++;
            open = true;
        }

        void Update()
        {
            // 천천히 밝아지고, 엔딩 이름은 반 박자 늦게 나온다
            float t = Time.unscaledTime - openedAt;
            group.alpha = Mathf.Round(Mathf.Clamp01(t / 1.2f) * 8f) / 8f;
            title.alpha = Mathf.Round(Mathf.Clamp01((t - 0.8f) / 1.0f) * 8f) / 8f;
            hint.alpha = Mathf.Round(Mathf.Clamp01((t - 1.6f) / 1.0f) * 8f) / 8f;
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            Modal.OpenCount = Mathf.Max(0, Modal.OpenCount - 1);
            root.gameObject.SetActive(false);
            var cb = onClose;
            onClose = null;
            cb?.Invoke();
        }
    }
}
