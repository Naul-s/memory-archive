using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 단어장 (2026-11-30 다시 만듦). 하루의 일본식 단어 수첩: 책등이 오른쪽, 책갈피 리본은 왼쪽 앞마구리에서 나온다.
    ///  닫힘   : 책은 화면 오른쪽 밖에 있고, 뾰족한 끝을 왼쪽으로 내민 빨간 리본만 화면 가장자리에 보인다.
    ///  열기   : 리본을 누르면 리본이 끌려오며 닫힌 책(표지)이 쓱 들어온다 → 표지가 책등을 축으로 젖혀지며 두 쪽이 펼쳐진다.
    ///  닫기   : X, 바깥, ESC. 거꾸로 덮이고 오른쪽으로 빠져나간다.
    ///  넘기기 : 종이 한 장이 책등을 넘어가며 다음 쪽이 드러난다.
    ///  단어는 배운 순서대로 첫 쪽부터 채워진다.
    /// </summary>
    public sealed class WordbookView : MonoBehaviour
    {
        const int PerPage = 5;
        static readonly Color32 Cloth = new Color32(0x3E, 0x5A, 0x86, 0xFF);
        static readonly Color32 ClothDark = new Color32(0x24, 0x33, 0x52, 0xFF);
        static readonly Color32 ClothLight = new Color32(0x5E, 0x7F, 0xA6, 0xFF);
        static readonly Color32 Page = new Color32(0xF8, 0xF2, 0xDF, 0xFF);
        static readonly Color32 PageShade = new Color32(0xE9, 0xDF, 0xC6, 0xFF);
        static readonly Color32 PageShade2 = new Color32(0xDB, 0xCF, 0xB2, 0xFF);
        static readonly Color32 PageLine = new Color32(0xE6, 0xDB, 0xC1, 0xFF);
        static readonly Color32 Edge = new Color32(0xB8, 0xA7, 0x80, 0xFF);
        static readonly Color32 Gold = new Color32(0xD8, 0xB4, 0x5A, 0xFF);
        static readonly Color32 Red = new Color32(0xB2, 0x45, 0x3A, 0xFF);

        GameState state;
        RectTransform root, book, leftHalf, rightHalf, leftPaper, rightPaper, cover, sheet, ribbon, closeBtn;
        RectTransform leftList, rightList, prevBtn, nextBtn;
        TextMeshProUGUI countText, leftNo, rightNo, noteText;
        Image dim;
        float pw, ph;
        int spread;
        bool open, busy;
        float wiggleT;

        public bool IsOpen => open;

        /// <summary>단어 쪽지가 날아갈 자리 (리본 끝, 내부 좌표·왼쪽 위 기준).</summary>
        public Vector2 BookmarkPoint => new Vector2(Ui.W - 12, RibbonScreenY + 9);

        float BookCenterY => Mathf.Round((DialogueView.PanelTop - 4) / 2f);          // 대사창 위 공간의 가운데 (위에서부터)
        float RibbonScreenY => BookCenterY - ph / 2f + 14;
        float HiddenX => pw + 5 + Ui.W / 2f;               // 책은 화면 밖, 리본 끝 약 36px만 보이는 자리 (책등 x, 화면 가운데 기준)
        float ClosedX => Mathf.Round(pw / 2f);             // 닫힌 책이 가운데
        const float OpenX = 0f;                            // 펼친 책이 가운데

        public static WordbookView Create(Transform screen, GameState state)
        {
            var rt = Ui.Fill(screen, "Wordbook");
            var view = rt.gameObject.AddComponent<WordbookView>();
            view.root = rt;
            view.state = state;
            view.Build();
            return view;
        }

        // ================= 조립 =================
        void Build()
        {
            pw = Mathf.Round(Ui.W * 0.33f);
            ph = Mathf.Round(DialogueView.PanelTop - 50);

            dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(Close);
            dim.raycastTarget = false;

            // 책 뿌리: 책등(가운데 세로선)이 원점
            book = Ui.Rect(root, "Book", 0, 0, 0, 0);
            book.anchorMin = book.anchorMax = new Vector2(0.5f, 1f);
            book.pivot = new Vector2(0.5f, 0.5f);

            rightHalf = HalfGroup("Right", false, out rightPaper);
            leftHalf = HalfGroup("Left", true, out leftPaper);

            // 쪽 내용
            int pad = Ui.Pad;
            countText = Ui.Text(leftPaper, "Count", pad + 6, pad, pw - pad * 2 - 6, Ui.LineH, "", Red);
            Ui.Box(leftPaper, "HeadRule", pad + 6, pad + Ui.LineH + 1, pw - pad * 2 - 10, 1, Edge);
            Ui.Text(rightPaper, "Head", pad, pad, pw - pad * 2 - 6, Ui.LineH, "ミズキ ハル の たんごちょう", new Color32(0x9A, 0x8E, 0x76, 0xFF), TextAlignmentOptions.Right);
            Ui.Box(rightPaper, "HeadRule", pad + 4, pad + Ui.LineH + 1, pw - pad * 2 - 10, 1, Edge);
            leftList = Ui.Rect(leftPaper, "List", pad + 6, pad + Ui.LineH + 6, pw - pad * 2 - 10, (Ui.RowH + 4) * PerPage);
            rightList = Ui.Rect(rightPaper, "List", pad + 4, pad + Ui.LineH + 6, pw - pad * 2 - 10, (Ui.RowH + 4) * PerPage);
            noteText = Ui.Text(leftPaper, "Note", pad + 6, ph - pad - Ui.LineH * 3 - 2, pw - pad * 2 - 10, Ui.LineH * 2, "", Ui.TextDim);
            leftNo = Ui.Text(leftPaper, "No", pad + 6, ph - pad - Ui.LineH + 2, 30, Ui.LineH, "", new Color32(0xA8, 0x9C, 0x82, 0xFF));
            rightNo = Ui.Text(rightPaper, "No", pw - pad - 36, ph - pad - Ui.LineH + 2, 30, Ui.LineH, "", new Color32(0xA8, 0x9C, 0x82, 0xFF), TextAlignmentOptions.Right);
            prevBtn = PageButton(leftPaper, "Prev", pad + 30, ph - pad - Ui.LineH + 1, "icon_prev", -1);
            nextBtn = PageButton(rightPaper, "Next", pw - pad - 64, ph - pad - Ui.LineH + 1, "icon_next", 1);

            // 넘어가는 종이 한 장 (넘길 때만 보임)
            sheet = Ui.Box(book, "Sheet", 0, -ph / 2f, pw - 2, ph, Page).rectTransform;
            sheet.gameObject.SetActive(false);

            cover = BuildCover();

            // 리본: 왼쪽 앞마구리에서 왼쪽으로 비죽 나온 빨간 책갈피. 뾰족한 끝이 왼쪽
            var rb = Ui.Box(book, "Ribbon", -pw - 29, -ph / 2f + 14, 30, 18, Red, true);   // 오른쪽 4px은 책 속에 묻힘
            var rs = Ui.UiSprite("ribbon");
            if (rs != null) { rb.sprite = rs; rb.color = Color.white; }
            ribbon = rb.rectTransform;
            var ic = Ui.UiSprite("icon_words_light");
            if (ic != null) { var i = Ui.Box(ribbon, "Icon", 11, 4, 9, 9, Color.white); i.sprite = ic; }
            var rbtn = rb.gameObject.AddComponent<Button>();
            rbtn.transition = Selectable.Transition.None;
            rbtn.navigation = new Navigation { mode = Navigation.Mode.None };
            rbtn.onClick.AddListener(Toggle);
            rb.gameObject.AddComponent<HoverNudge>().onHover = h => { if (!open && !busy) SetX(h ? HiddenX - 5 : HiddenX); if (h && !open) AudioDirector.Ui("hover"); };

            // 닫기 X: 펼친 책 오른쪽 위 모서리
            var cb = Ui.Box(book, "Close", pw - 8, -ph / 2f - 10, 16, 16, Page, true);
            var cs = Ui.UiSprite("close");
            if (cs != null) { cb.sprite = cs; cb.color = Color.white; }
            closeBtn = cb.rectTransform;
            var cbb = cb.gameObject.AddComponent<Button>();
            cbb.navigation = new Navigation { mode = Navigation.Mode.None };
            cbb.onClick.AddListener(Close);
            cb.gameObject.AddComponent<HoverNudge>().onHover = h => closeBtn.localScale = h ? new Vector3(1.15f, 1.15f, 1) : Vector3.one;
            closeBtn.gameObject.SetActive(false);

            SetX(HiddenX);
            rightHalf.gameObject.SetActive(false);
        }

        /// <summary>반쪽: 천(표지 안쪽) 위에 종이. 왼쪽 반은 책등(오른쪽 끝)이 축, 오른쪽 반은 왼쪽 끝이 축.</summary>
        RectTransform HalfGroup(string name, bool left, out RectTransform paper)
        {
            var g = Ui.Rect(book, name, left ? -pw - 3 : 0, -ph / 2f - 3, pw + 3, ph + 6);
            if (left) { g.pivot = new Vector2(1, 1); g.anchoredPosition += new Vector2(pw + 3, 0); }
            Ui.Box(g, "Shadow", left ? 3 : 2, 4, pw + 1, ph + 4, new Color(0, 0, 0, 0.28f));
            Ui.Box(g, "ClothEdge", 0, 0, pw + 3, ph + 6, ClothDark);
            Ui.Box(g, "Cloth", 1, 1, pw + 1, ph + 4, Cloth);
            float px = left ? 4 : 0;
            Ui.Box(g, "Stack", px, 2, pw - 1, ph + 2, Edge);
            paper = Ui.Box(g, "Paper", px, 3, pw - 2, ph, Page).rectTransform;
            // 책등 쪽 그늘
            Ui.Box(paper, "Gutter1", left ? pw - 6 : 0, 0, 4, ph, PageShade);
            Ui.Box(paper, "Gutter2", left ? pw - 3 : 0, 0, 1, ph, PageShade2);
            // 쪽 줄
            float top = Ui.Pad + Ui.LineH + 6;
            for (int i = 1; i <= PerPage; i++)
                Ui.Box(paper, "Line", left ? 12 : 6, top + (Ui.RowH + 4) * i - 2, pw - 24, 1, PageLine);
            if (left) Ui.Box(paper, "Margin", 9, 0, 1, ph, new Color32(0xE6, 0xB8, 0xAC, 0xFF));
            return g;
        }

        RectTransform BuildCover()
        {
            var c = Ui.Box(book, "Cover", -pw - 3, -ph / 2f - 3, pw + 3, ph + 6, ClothDark).rectTransform;
            c.pivot = new Vector2(1, 1);
            c.anchoredPosition += new Vector2(pw + 3, 0);
            Ui.Box(c, "Cloth", 1, 1, pw + 1, ph + 4, Cloth);
            Ui.Box(c, "Spine", pw - 6, 1, 7, ph + 4, ClothDark);
            Ui.Box(c, "SpineHi", pw - 7, 1, 1, ph + 4, ClothLight);
            for (float x = 10; x < pw - 14; x += 4) { Ui.Box(c, "St", x, 6, 2, 1, ClothLight); Ui.Box(c, "Sb", x, ph - 1, 2, 1, ClothLight); }
            for (float y = 8; y < ph - 2; y += 4) Ui.Box(c, "Sl", 6, y, 1, 2, ClothLight);
            for (int i = 0; i < 6; i++)
            {
                Ui.Box(c, "Ct", 1, 1 + i, 6 - i, 1, Gold);
                Ui.Box(c, "Cb", 1, ph + 4 - i, 6 - i, 1, Gold);
            }
            float lw = 92, lh = Ui.LineH * 2 + 10, lx = (pw - 6 - lw) / 2f, ly = Mathf.Round(ph * 0.26f);
            Ui.Box(c, "LabelEdge", lx - 1, ly - 1, lw + 2, lh + 2, Edge);
            Ui.Box(c, "Label", lx, ly, lw, lh, Page);
            Ui.Box(c, "LabelLine", lx + 6, ly + Ui.LineH + 4, lw - 12, 1, Edge);
            Ui.Text(c, "Title", lx, ly + 3, lw, Ui.LineH, "たんごちょう", Ui.TextColor, TextAlignmentOptions.Center);
            Ui.Text(c, "Owner", lx, ly + Ui.LineH + 6, lw, Ui.LineH, "ミズキ ハル", Ui.TextDim, TextAlignmentOptions.Center);
            Ui.Text(c, "Star", lx + lw - 12, ly + lh - 8, 16, Ui.LineH, "★", Ui.Gold, TextAlignmentOptions.Center);
            return c;
        }

        RectTransform PageButton(Transform parent, string name, float x, float y, string icon, int dir)
        {
            var img = Ui.Box(parent, name, x, y, 24, Ui.LineH, Color.clear, true);
            var sp = Ui.UiSprite(icon);
            Image iconImg = null;
            if (sp != null)
            {
                iconImg = Ui.Box(img.rectTransform, "Icon", 8, (Ui.LineH - 7) / 2f, 7, 7, Color.white);
                iconImg.sprite = sp;
            }
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => Flip(dir));
            img.gameObject.AddComponent<HoverNudge>().onHover = h => { if (iconImg != null) iconImg.rectTransform.anchoredPosition = new Vector2(8 + (h ? dir * 2 : 0), -(Ui.LineH - 7) / 2f); };
            return img.rectTransform;
        }

        // ================= 내용 =================
        int Spreads => Mathf.Max(1, Mathf.CeilToInt(state.words.Count / (float)(PerPage * 2)));

        void Fill()
        {
            Ui.ClearChildren(leftList);
            Ui.ClearChildren(rightList);
            // 배운 순서대로 앞에서부터, 나머지는 빈칸
            var known = new List<WordEntry>();
            foreach (var key in state.meta.knownWords)
            {
                var w = state.words.all.Find(x => x.key == key);
                if (w != null) known.Add(w);
            }
            countText.text = "단어장  " + known.Count + " / " + state.words.Count;
            leftNo.text = (spread * 2 + 1).ToString();
            rightNo.text = (spread * 2 + 2).ToString();
            noteText.text = "";
            prevBtn.gameObject.SetActive(spread > 0);
            nextBtn.gameObject.SetActive(spread < Spreads - 1);
            for (int i = 0; i < PerPage * 2; i++)
            {
                int idx = spread * PerPage * 2 + i;
                if (idx >= state.words.Count) break;
                var parent = i < PerPage ? leftList : rightList;
                float y = (i % PerPage) * (Ui.RowH + 4);
                if (idx < known.Count)
                {
                    var w = known[idx];
                    var t = Ui.Text(parent, "W", 0, y, parent.sizeDelta.x, Ui.RowH, "<color=#2F6FB0>" + w.ja + "</color>   " + w.ko, Ui.TextColor, TextAlignmentOptions.MidlineLeft);
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.raycastTarget = true;
                    var b = t.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.navigation = new Navigation { mode = Navigation.Mode.None };
                    var word = w;
                    b.onClick.AddListener(() => { noteText.text = word.ja + " = " + word.ko + (string.IsNullOrEmpty(word.note) ? "" : "\n" + word.note); AudioDirector.Ui("click"); });
                    t.gameObject.AddComponent<HoverNudge>().onHover = h => t.color = h ? (Color)Red : (Color)Ui.TextColor;
                }
                else
                {
                    Ui.Text(parent, "W", 0, y, parent.sizeDelta.x, Ui.RowH, "· · ·", new Color32(0xC9, 0xBD, 0xA2, 0xFF), TextAlignmentOptions.MidlineLeft);
                }
            }
        }

        // ================= 움직임 =================
        void SetX(float x) => book.anchoredPosition = new Vector2(Mathf.Round(x / 2f) * 2f, -BookCenterY);

        public void Toggle()
        {
            if (busy) return;
            if (open) Close(); else StartCoroutine(OpenRoutine());
        }

        public void Close()
        {
            if (!open || busy) return;
            StartCoroutine(CloseRoutine());
        }

        IEnumerator OpenRoutine()
        {
            busy = true; open = true;
            Modal.OpenCount++;
            spread = 0;
            Fill();
            dim.raycastTarget = true;
            cover.gameObject.SetActive(true);
            cover.localScale = Vector3.one;
            rightHalf.gameObject.SetActive(false);
            AudioDirector.Ui("whoosh");
            // 1) 리본이 쫙 당겨지며 닫힌 책이 들어온다
            yield return Tween(0.3f, t =>
            {
                SetX(Mathf.LerpUnclamped(HiddenX, ClosedX, EaseOutBack(t, 1.1f)));
                dim.color = new Color(0, 0, 0, 0.5f * t);
            });
            yield return Wait(0.06f);
            // 2) 앞표지가 책등을 축으로 젖혀지고 오른쪽 쪽이 펼쳐진다. 책은 가운데로
            AudioDirector.Ui("book_open");
            rightHalf.gameObject.SetActive(true);
            rightHalf.localScale = new Vector3(0, 1, 1);
            float mid = (ClosedX + OpenX) / 2f;
            yield return Tween(0.13f, t =>
            {
                cover.localScale = new Vector3(1f - EaseIn(t), 1, 1);
                SetX(Mathf.Lerp(ClosedX, mid, t));
            });
            cover.gameObject.SetActive(false);
            yield return Tween(0.15f, t =>
            {
                rightHalf.localScale = new Vector3(EaseOut(t), 1, 1);
                SetX(Mathf.Lerp(mid, OpenX, EaseOut(t)));
            });
            closeBtn.gameObject.SetActive(true);
            busy = false;
        }

        IEnumerator CloseRoutine()
        {
            busy = true;
            closeBtn.gameObject.SetActive(false);
            AudioDirector.Ui("book_close");
            float mid = (ClosedX + OpenX) / 2f;
            yield return Tween(0.12f, t =>
            {
                rightHalf.localScale = new Vector3(1f - EaseIn(t), 1, 1);
                SetX(Mathf.Lerp(OpenX, mid, t));
            });
            rightHalf.gameObject.SetActive(false);
            cover.gameObject.SetActive(true);
            yield return Tween(0.12f, t =>
            {
                cover.localScale = new Vector3(EaseOut(t), 1, 1);
                SetX(Mathf.Lerp(mid, ClosedX, t));
            });
            AudioDirector.Ui("whoosh");
            yield return Tween(0.24f, t =>
            {
                SetX(Mathf.Lerp(ClosedX, HiddenX, EaseIn(t)));
                dim.color = new Color(0, 0, 0, 0.5f * (1f - t));
            });
            dim.raycastTarget = false;
            open = false; busy = false;
            Modal.OpenCount--;
        }

        void Flip(int dir)
        {
            int next = Mathf.Clamp(spread + dir, 0, Spreads - 1);
            if (next == spread || busy) return;
            StartCoroutine(FlipRoutine(next, dir));
        }

        /// <summary>종이 한 장이 책등을 넘어간다: 한쪽에서 책등 쪽으로 접히듯 좁아지고, 반대쪽에서 펴진다.</summary>
        IEnumerator FlipRoutine(int next, int dir)
        {
            busy = true;
            AudioDirector.Ui(dir > 0 ? "page" : "page2");
            spread = next;
            Fill();   // 아래 쪽들은 이미 다음 내용 (넘어가는 종이가 잠깐 가린다)
            sheet.gameObject.SetActive(true);
            sheet.SetAsLastSibling();
            ribbon.SetAsLastSibling();
            closeBtn.SetAsLastSibling();
            var img = sheet.GetComponent<Image>();
            bool fromRight = dir > 0;
            void Place(bool rightSide, float scale, float shade)
            {
                sheet.pivot = rightSide ? new Vector2(0, 1) : new Vector2(1, 1);
                sheet.anchoredPosition = new Vector2(0, ph / 2f);
                sheet.localScale = new Vector3(Mathf.Max(0.02f, scale), 1, 1);
                img.color = Color.Lerp(Page, PageShade2, shade);
            }
            yield return Tween(0.13f, t => Place(fromRight, 1f - EaseIn(t), t * 0.9f));
            yield return Tween(0.13f, t => Place(!fromRight, EaseOut(t), (1f - t) * 0.9f));
            sheet.gameObject.SetActive(false);
            busy = false;
        }

        /// <summary>새 단어가 도착했을 때 리본이 까딱인다.</summary>
        public void Wiggle() => wiggleT = 0.5f;

        void Update()
        {
            if (wiggleT > 0f && !open && !busy)
            {
                wiggleT -= Time.unscaledDeltaTime;
                float k = Mathf.Max(0, wiggleT) / 0.5f;
                SetX(HiddenX - Mathf.Abs(Mathf.Round(Mathf.Sin((0.5f - wiggleT) * 30f) * 6f * k)));
                if (wiggleT <= 0f) SetX(HiddenX);
            }
        }

        public void SetVisible(bool v) => book.gameObject.SetActive(v);

        /// <summary>미리보기 캡처용: 연출 없이 펼친 상태로.</summary>
        public void ShowInstant()
        {
            if (!open) Modal.OpenCount++;
            open = true; busy = false; spread = 0;
            Fill();
            dim.color = new Color(0, 0, 0, 0.5f); dim.raycastTarget = true;
            cover.gameObject.SetActive(false);
            rightHalf.gameObject.SetActive(true);
            rightHalf.localScale = Vector3.one;
            closeBtn.gameObject.SetActive(true);
            SetX(OpenX);
        }

        static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
        static float EaseIn(float t) => t * t;
        static float EaseOutBack(float t, float s = 1.4f) { t -= 1f; return t * t * ((s + 1) * t + s) + 1f; }
        static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        static IEnumerator Tween(float seconds, Action<float> step)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }
    }

    /// <summary>마우스를 올리고 내릴 때 부르는 작은 반응.</summary>
    public sealed class HoverNudge : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public Action<bool> onHover;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => onHover?.Invoke(true);
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => onHover?.Invoke(false);
    }
}
