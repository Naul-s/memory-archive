using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 이름 입력 (1장 #1). 당번 장부의 한 쪽을 펼쳐 보여 주고, 오늘 날짜의 당번 칸에 직접 이름을 적는다.
    /// 적고 나면 잉크가 번져 이름을 읽을 수 없게 된다. 앞의 날짜들도 당번 칸이 전부 얼룩이다.
    /// 원고에서는 #input:name 태그로 부른다. 입력한 이름은 진엔딩 전까지 화면에 나오지 않는다.
    /// </summary>
    public sealed class NameInputView : MonoBehaviour
    {
        public const string DefaultName = "한결";   // 05 캐릭터 시트의 기본값
        public const int MaxLength = 6;

        // 장부의 색 (종이, 줄, 잉크)
        static readonly Color32 Paper = new Color32(0xEA, 0xE0, 0xC6, 0xFF);
        static readonly Color32 PaperEdge = new Color32(0xB8, 0xA7, 0x80, 0xFF);
        static readonly Color32 Rule = new Color32(0xCB, 0xBD, 0x99, 0xFF);
        static readonly Color32 RedRule = new Color32(0xC9, 0x7B, 0x6C, 0xFF);
        static readonly Color32 InkBlue = new Color32(0x2A, 0x33, 0x55, 0xFF);
        static readonly Color32 InkFaint = new Color32(0x6E, 0x7A, 0x94, 0xFF);

        // 장부에 이미 적혀 있는 줄: 날짜, 날씨, 들어온 물건. 당번 칸은 전부 번져 있다
        static readonly string[][] PastRows =
        {
            new[] { "3. 19.", "맑음", "실내화 한 짝" },
            new[] { "3. 20.", "흐림", "없음" },
            new[] { "3. 21.", "비", "우산 2" },
            new[] { "3. 22.", "맑음", "필통 1" },
        };
        static readonly string[] TodayRow = { "3. 25.", "맑음", "우산 1, 이름표 1" };

        RectTransform root;

        public static NameInputView Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "NameInput");
            var view = rt.gameObject.AddComponent<NameInputView>();
            view.root = rt;
            rt.gameObject.SetActive(false);
            return view;
        }

        public IEnumerator Ask(Action<string> done)
        {
            TMP_InputField input;
            RectTransform nameCell;
            Button ok;
            bool submitted = false;
            Build(out input, out nameCell, out ok, () => submitted = true);
            Modal.OpenCount++;
            input.onSubmit.AddListener(_ => submitted = true);
            input.onValueChanged.AddListener(_ => AudioDirector.Ui("blip"));   // 펜으로 한 자씩 적는 소리
            input.ActivateInputField();

            while (!submitted) yield return null;
            string name = (input.text ?? "").Trim();
            if (name.Length == 0) name = DefaultName;

            // 적은 이름을 잠깐 보여 준 뒤, 잉크가 번진다
            input.text = name;
            input.DeactivateInputField();
            input.interactable = false;
            ok.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Smear(nameCell, input.textComponent);
            yield return new WaitForSecondsRealtime(0.7f);

            Modal.OpenCount--;
            root.gameObject.SetActive(false);
            Ui.ClearChildren(root);
            done(name);
        }

        /// <summary>장부 화면을 조립한다. 미리보기 캡처에서도 쓴다.</summary>
        public void Build(out TMP_InputField input, out RectTransform nameCell, out Button ok, Action onSubmit)
        {
            Ui.ClearChildren(root);
            root.gameObject.SetActive(true);
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.55f);

            int rowH = Ui.RowH + 2;
            float[] colW = { Ui.F * 5f, Ui.F * 4f, Ui.F * 11f, Ui.F * 8f };   // 날짜, 날씨, 들어온 물건, 당번
            float tableW = colW[0] + colW[1] + colW[2] + colW[3];
            int pad = Ui.Pad + 3;
            float marginX = pad + 1;            // 빨간 여백선
            float left = marginX + 9;           // 표가 시작하는 x (여백선 왼쪽은 오늘 표시 자리)
            float footH = Ui.RowH;
            // 종이(윗장) 안쪽 크기. 그림 'ledger'는 오른쪽·아래 7px이 밑장 두 장과 그림자라 창은 그만큼 크다
            float paperW = left + tableW + pad, paperH = pad + Ui.LineH + 6 + rowH * (PastRows.Length + 2) + footH + 4;
            float w = paperW + 8, h = paperH + 8;
            float x = Mathf.Round((Ui.W - w) / 2f);
            float y = Mathf.Max(Ui.Margin + 6, Mathf.Round((DialogueView.PanelTop - h) / 2f));

            // 종이: 누렇게 바랜 장부 한 장 + 밑장 둘 + 스프링 고리
            // 남색 창 그림을 쓰지 않고 종이색 그대로: 잉크 글씨가 읽히게

            var page = Ui.Frame(root, "Ledger", x, y, w, h, Paper, PaperEdge, skin: "ledger", rings: false);
            Notebook.Rings(page.parent, Mathf.Round(w) - 3);
            IndexTab(root, x + paperW - 3, y + pad + Ui.LineH + 6 + rowH, "3월");
            Decorate(page, paperW, paperH, left, tableW);
            Notebook.Margin(page, marginX, 0, paperH);
            var title = Ui.Text(page, "Title", left, pad - 2, tableW, Ui.LineH, "유실물 보관함  당번 장부", InkBlue);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Stamp(page, left + tableW - 74, pad - 4, "구관 1층", 5);
            float top = pad + Ui.LineH + 4;
            Ui.Box(page, "TopRule", left, top - 2, tableW, 1, InkBlue);
            Ui.Box(page, "TopRule2", left, top - 4, tableW, 1, new Color32(0x2A, 0x33, 0x55, 0x60));

            // 머리줄: 인쇄된 칸이라 옅은 파란 띠
            Ui.Box(page, "HeadBand", left, top, tableW, rowH - 1, HeadBand).raycastTarget = false;
            string[] head = { "날짜", "날씨", "들어온 물건", "당번" };
            float cx = left;
            for (int c = 0; c < 4; c++)
            {
                Ui.Text(page, "Head" + c, cx + 4, top, colW[c] - 6, rowH, head[c], InkFaint, TextAlignmentOptions.MidlineLeft);
                if (c > 0) Ui.Box(page, "Col" + c, cx, top, 1, rowH * (PastRows.Length + 2), c == 3 ? (Color)RedRule : (Color)Rule);
                cx += colW[c];
            }
            Ui.Box(page, "HeadRule", left, top + rowH - 1, tableW, 1, InkBlue);

            // 지나간 날: 당번 칸의 이름은 물에 젖어 바래고 군데군데 지워져 읽을 수 없다
            float ry = top + rowH;
            float dutyX = left + colW[0] + colW[1] + colW[2];
            for (int r = 0; r < PastRows.Length; r++)
            {
                DrawRow(page, left, ry, colW, rowH, PastRows[r], InkBlue);
                var wash = new WashStain(Mathf.RoundToInt(colW[3] - 3), rowH - 1, 100 + r * 31, 5 + r % 2,
                    Mathf.RoundToInt(DefaultName.Length * Ui.F), Paper, InkBlue, 0.55f);
                wash.PlaceUnder(page, dutyX + 1, ry);
                var duty = Ui.Text(page, "Duty", dutyX + 6 + r % 2, ry, colW[3] - 8, rowH, DefaultName, wash.FadedInk, TextAlignmentOptions.MidlineLeft);
                duty.textWrappingMode = TextWrappingModes.NoWrap;
                wash.PlaceOver(page, dutyX + 1, ry);
                Ui.Box(page, "Rule" + r, left, ry + rowH - 1, tableW, 1, Rule);
                ry += rowH;
            }

            // 오늘: 여백에 빨간 펜 화살표, 당번 칸에는 형광펜을 칠해 두고 거기에 적는다
            DrawRow(page, left, ry, colW, rowH, TodayRow, InkBlue);
            Ui.Box(page, "RuleToday", left, ry + rowH - 1, tableW, 1, Rule);
            PenArrow(page, 3, ry + Mathf.Round(rowH / 2f) - 3);
            float nameX = dutyX + 2;
            Notebook.Highlight(page, nameX, ry + 3, colW[3] - 6, rowH - 6);
            var cell = Ui.Box(page, "Field", nameX, ry + 1, colW[3] - 4, rowH - 3, new Color(1, 1, 1, 0), true);
            nameCell = cell.rectTransform;

            // 쪽 번호
            Ui.Text(page, "PageNo", left, ry + rowH + 1, tableW, footH, "- 12 -", InkFaint, TextAlignmentOptions.Center);
            var area = Ui.Fill(cell.transform, "Text Area");
            area.offsetMin = new Vector2(4, 0);
            area.offsetMax = new Vector2(-2, 0);
            area.gameObject.AddComponent<RectMask2D>();
            var placeholder = Ui.Fill(area, "Placeholder").gameObject.AddComponent<TextMeshProUGUI>();
            Ui.Style(placeholder, new Color32(0xA9, 0x9C, 0x7C, 0xFF), TextAlignmentOptions.MidlineLeft);
            placeholder.text = DefaultName;
            var text = Ui.Fill(area, "Text").gameObject.AddComponent<TextMeshProUGUI>();
            Ui.Style(text, InkBlue, TextAlignmentOptions.MidlineLeft);
            text.textWrappingMode = TextWrappingModes.NoWrap;

            input = cell.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            if (Ui.Font != null) input.fontAsset = Ui.Font;
            input.pointSize = Ui.F;
            input.characterLimit = MaxLength;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.caretColor = InkBlue;
            input.customCaretColor = true;
            input.caretWidth = 1;
            input.selectionColor = new Color32(0x8F, 0xA2, 0xC2, 0x90);

            // 종이 아래: 안내와 확인
            float below = y + h + 5;
            // 안내 줄 뒤에 어두운 띠를 깔아서 뒤의 그림과 겹쳐도 읽히게 한다
            Ui.Box(root, "HintBar", x, below - 2, w, Ui.RowH + 4, new Color32(0x11, 0x14, 0x1F, 0xE0));
            Ui.Text(root, "Hint", x + Ui.Pad, below, w * 0.7f, Ui.RowH, "당번 칸에 이름을 적는다.  비워 두면 \"" + DefaultName + "\"",
                Ui.LightDim, TextAlignmentOptions.MidlineLeft);
            float okW = Mathf.Round(Ui.F * 5.5f);
            ok = Ui.Btn(root, "OK", x + w - okW, below, okW, Ui.RowH, "적는다", onSubmit);
        }

        static void DrawRow(Transform page, float x, float y, float[] colW, int rowH, string[] cells, Color ink)
        {
            float cx = x;
            for (int c = 0; c < cells.Length; c++)
            {
                var t = Ui.Text(page, "Cell", cx + 4, y, colW[c] - 6, rowH, cells[c], ink, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                cx += colW[c];
            }
        }

        static readonly Color32 HeadBand = new Color32(0x9F, 0xB4, 0xCC, 0x48);

        /// <summary>낡은 장부: 종이 티끌과 누런 점, 커피 자국, 아래 오른쪽 접힌 귀퉁이.</summary>
        static void Decorate(RectTransform page, float w, float h, float left, float tableW)
        {
            int tw = Mathf.RoundToInt(w), th = Mathf.RoundToInt(h);
            var px = new Color32[tw * th];
            var rng = new System.Random(12);
            void Put(int px0, int py0, Color32 col)
            {
                if (px0 < 0 || py0 < 0 || px0 >= tw || py0 >= th) return;
                px[(th - 1 - py0) * tw + px0] = col;
            }
            // 티끌: 종이 섬유 같은 옅은 점
            var speck = new Color32(0x8A, 0x76, 0x58, 0x30);
            var speck2 = new Color32(0xFF, 0xFB, 0xEE, 0x50);
            for (int i = 0; i < tw * th / 160; i++)
            {
                int sx = rng.Next(tw), sy = rng.Next(th);
                Put(sx, sy, rng.NextDouble() < 0.7 ? speck : speck2);
                if (rng.NextDouble() < 0.25) Put(sx + 1, sy, speck);
            }
            // 누런 점 (오래된 종이에 피는 얼룩)
            var fox = new Color32(0xB8, 0x95, 0x62, 0x38);
            for (int i = 0; i < 5; i++)
            {
                int fx = rng.Next(4, tw - 6), fy = rng.Next(4, th - 6);
                for (int dy = 0; dy < 3; dy++)
                    for (int dx = 0; dx < 3; dx++)
                        if ((dx != 1 || dy != 1 || rng.NextDouble() < 0.5) && rng.NextDouble() < 0.75) Put(fx + dx, fy + dy, fox);
            }
            // 커피 자국: 표 아래쪽에 걸친 옅은 갈색 고리. 한쪽이 진하고 군데군데 끊긴다
            var ringDark = new Color32(0xA8, 0x80, 0x4C, 0x90);
            var ringLight = new Color32(0xB8, 0x95, 0x62, 0x58);
            var ringFill = new Color32(0xC9, 0xAA, 0x78, 0x24);
            float rcx = left + tableW * 0.17f, rcy = th - 9f, r = 11f;
            for (int yy = 0; yy < th; yy++)
                for (int xx = 0; xx < tw; xx++)
                {
                    float dx = xx + 0.5f - rcx, dy = (yy + 0.5f - rcy) / 0.82f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < r - 1.5f) { if (px[(th - 1 - yy) * tw + xx].a == 0) Put(xx, yy, ringFill); continue; }
                    if (d > r + 0.5f) continue;
                    float ang = Mathf.Atan2(dy, dx);
                    if (Mathf.Sin(ang * 3f + 1f) > 0.85f) continue;          // 끊긴 데
                    Put(xx, yy, Mathf.Sin(ang - 0.6f) > 0f ? ringDark : ringLight);
                }
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply();
            var img = Ui.Box(page, "Grain", 0, 0, tw, th, Color.white);
            img.sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f);
            img.raycastTarget = false;

            // 접힌 귀퉁이 (오른쪽 아래): 접혀 올라간 자리는 밑장이 보이고, 접힌 날개는 종이 뒷면
            var under = new Color32(0xE1, 0xD5, 0xB6, 0xFF);
            var flap = new Color32(0xD8, 0xCA, 0xA6, 0xFF);
            var fold = new Color32(0x8A, 0x76, 0x58, 0xFF);
            const int E = 10;
            for (int i = 0; i < E; i++)
            {
                // i: 아래에서 위로 한 줄씩. 오른쪽은 밑장, 왼쪽은 접힌 날개, 사이에 접힌 선
                float rowY = h - 1 - i;
                int flapW = E - 1 - i;
                Ui.Box(page, "EarU", w - E + flapW + 1, rowY, i + 1, 1, under).raycastTarget = false;
                if (flapW > 0) Ui.Box(page, "EarF", w - E, rowY, flapW, 1, flap).raycastTarget = false;
                Ui.Box(page, "EarL", w - E + flapW, rowY, 1, 1, fold).raycastTarget = false;
            }
        }

        /// <summary>빨간 네모 도장 글씨. 도장이라 테두리 군데군데 잉크가 덜 묻었다.</summary>
        static void Stamp(RectTransform page, float x, float y, string text, int seed)
        {
            var red = new Color32(0xB8, 0x48, 0x3C, 0xD0);
            var worn = new Color32(0xEA, 0xE0, 0xC6, 0xA0);   // 잉크가 덜 묻은 자리 (종이색을 덧칠)
            float w = Mathf.Round(text.Length * Ui.F + 8), h = Ui.RowH;
            var rng = new System.Random(seed);
            void Side(float sx, float sy, float len, bool horiz, int spots)
            {
                Ui.Box(page, "St", sx, sy, horiz ? len : 1, horiz ? 1 : len, red).raycastTarget = false;
                for (int k = 0; k < spots; k++)
                {
                    int at = rng.Next(2, Mathf.Max(3, (int)len - 4)), n = rng.Next(2, 4);
                    Ui.Box(page, "StWorn", horiz ? sx + at : sx, horiz ? sy : sy + at, horiz ? n : 1, horiz ? 1 : n, worn).raycastTarget = false;
                }
            }
            Side(x, y, w, true, 2); Side(x, y + h - 1, w, true, 1);
            Side(x, y + 1, h - 2, false, 0); Side(x + w - 1, y + 1, h - 2, false, 1);
            Ui.Text(page, "St", x, y, w, h, text, red, TextAlignmentOptions.Center);
        }

        /// <summary>여백의 빨간 펜 화살표 (오늘 줄을 가리킴).</summary>
        static void PenArrow(RectTransform page, float x, float y)
        {
            var red = new Color32(0xC0, 0x39, 0x2F, 0xFF);
            Ui.Box(page, "Arrow", x, y + 3, 6, 1, red).raycastTarget = false;
            Ui.Box(page, "Arrow", x + 3, y, 1, 1, red).raycastTarget = false;
            Ui.Box(page, "Arrow", x + 4, y + 1, 1, 5, red).raycastTarget = false;
            Ui.Box(page, "Arrow", x + 5, y + 2, 1, 3, red).raycastTarget = false;
            Ui.Box(page, "Arrow", x + 6, y + 3, 1, 1, red).raycastTarget = false;
            Ui.Box(page, "Arrow", x + 3, y + 6, 1, 1, red).raycastTarget = false;
        }

        /// <summary>종이 오른쪽 가장자리에 붙인 색인 꼬리표. 왼쪽 4px은 종이 위에 풀로 붙어 있다.</summary>
        static void IndexTab(Transform root, float x, float y, string text)
        {
            float tw = 34, th = Ui.RowH - 2;
            Ui.Box(root, "TabShadow", x + 2, y + 2, tw, th, new Color(0, 0, 0, 0.3f)).raycastTarget = false;
            Ui.Box(root, "Tab", x, y, tw, th, new Color32(0x6E, 0x7F, 0x99, 0xFF)).raycastTarget = false;
            Ui.Box(root, "TabFill", x + 1, y + 1, tw - 2, th - 2, new Color32(0xB9, 0xD4, 0xE6, 0xFF)).raycastTarget = false;
            Ui.Box(root, "TabHi", x + 1, y + 1, tw - 2, 1, new Color32(0xD8, 0xE8, 0xF2, 0xFF)).raycastTarget = false;
            var t = Ui.Text(root, "TabText", x + 9, y, tw - 9, th, text, InkBlue, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // 형광펜을 칠한 종이색 (물 자국의 바탕)
        static readonly Color32 FieldPaper = Color32.Lerp(Paper, new Color32(0xFF, 0xE2, 0x6E, 0xFF), 0xE0 / 255f);

        /// <summary>적은 이름 위로 물이 번져, 글씨가 바래고 군데군데 지워진다.</summary>
        static WashStain WashName(RectTransform cell, TMP_Text text)
        {
            int w = Mathf.RoundToInt(cell.sizeDelta.x - 2), h = Mathf.RoundToInt(cell.sizeDelta.y - 2);
            text.ForceMeshUpdate();
            int textW = Mathf.RoundToInt(Mathf.Min(text.preferredWidth, w - 4));
            var wash = new WashStain(w, h, 777, 3, textW, FieldPaper, InkBlue, 0.55f);
            wash.PlaceUnder(cell, 1, 1).transform.SetSiblingIndex(0);
            wash.PlaceOver(cell, 1, 1);
            return wash;
        }

        IEnumerator Smear(RectTransform cell, TMP_Text text)
        {
            const float duration = 1.4f;
            var wash = WashName(cell, text);
            wash.Show(0f);
            AudioDirector.Ui("page2");
            Color32 from = InkBlue;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = 1f - (1f - k) * (1f - k);
                wash.Show(e);
                text.color = Color32.Lerp(from, wash.FadedInk, Mathf.Round(e * 4f) / 4f);
                yield return null;
            }
            wash.Show(1f);
            text.color = wash.FadedInk;
        }

        /// <summary>미리보기용: 이름을 적고 번진 뒤의 모습을 그대로 만든다.</summary>
        public void PreviewSmeared(string name, float amount)
        {
            TMP_InputField input;
            RectTransform cell;
            Button ok;
            Build(out input, out cell, out ok, null);
            input.text = name;
            if (amount > 0f)
            {
                var wash = WashName(cell, input.textComponent);
                wash.Show(amount);
                input.textComponent.color = Color32.Lerp(InkBlue, wash.FadedInk, amount);
                ok.gameObject.SetActive(false);
            }
        }
    }
}
