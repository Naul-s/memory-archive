using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 인물 수첩 (2026-12-01, 사용자: "캐릭터별 호감도나 설정, 설명 등을 볼 수 있는 패널").
    /// 왼쪽은 만난 사람 목록, 오른쪽은 고른 사람의 얼굴·소개·호감·알게 된 것.
    /// 내용은 Resources/Story/characters.json 에서 읽고, 줄마다 조건(장, 루트, 엔딩)이 맞을 때만 보인다.
    /// 아직 만나지 않은 사람은 "？？？"로 남는다.
    /// </summary>
    public sealed class PeopleView : MonoBehaviour
    {
        RectTransform root, page;
        GameState state;
        Func<string, int> affection;   // 진행 중이 아니면 -1
        string current;
        bool open;
        public bool IsOpen => open;

        const float PW = 520, PH = 300, ListW = 118, RightX = 134;

        public static PeopleView Create(Transform screen, GameState state, Func<string, int> affection)
        {
            var rt = Ui.Fill(screen, "People");
            var v = rt.gameObject.AddComponent<PeopleView>();
            v.root = rt;
            v.state = state;
            v.affection = affection;
            rt.gameObject.SetActive(false);
            return v;
        }

        public void Open(string select = null)
        {
            if (!open) Modal.OpenCount++;
            open = true;
            root.gameObject.SetActive(true);
            AudioDirector.Ui("book_open");
            current = select;
            if (current == null || !state.HasMet(current))
            {
                current = null;
                foreach (var c in state.characters.all) if (state.HasMet(c.id)) { current = c.id; break; }
            }
            Build();
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            Modal.OpenCount--;
            AudioDirector.Ui("book_close");
            root.gameObject.SetActive(false);
        }

        void OnDestroy() { if (open) Modal.OpenCount--; }

        void Build()
        {
            Ui.ClearChildren(root);
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.45f);
            float x = Mathf.Round((Ui.W - PW) / 2f), y = Mathf.Round((Ui.H - PH) / 2f) + 6;
            page = Ui.Frame(root, "Page", x, y, PW, PH, Ui.Panel, Ui.LineSoft);
            float w = PW - 2, h = PH - 2;

            // 왼쪽: 목록
            var title = Ui.Text(page, "Title", 12, 8, ListW, Ui.RowH, "인물 수첩", Ui.Accent, TextAlignmentOptions.MidlineLeft);
            title.ForceMeshUpdate();
            Notebook.Underline(page, 11, 8 + Ui.RowH - 3, Mathf.Round(title.preferredWidth) + 4, Ui.Accent);
            Ui.Box(page, "Divider", ListW + 8, 8, 1, h - 16, Ui.LineSoft);
            float ry = 32;
            foreach (var c in state.characters.all)
            {
                bool met = state.HasMet(c.id);
                ListRow(c, met, ry);
                ry += RowStep;
            }
            Ui.Btn(page, "Close", w - 54, 8, 44, Ui.RowH, "닫기", Close);

            if (current == null)
            {
                Ui.Text(page, "Empty", RightX, 40, w - RightX - 12, Ui.LineH * 2, "아직 아무도 만나지 않았다.", Ui.TextDim);
                return;
            }
            var ch = state.characters.Find(current);
            if (ch != null) Detail(ch, w, h);
        }

        const float RowStep = 37, RowH2 = 34, Thumb = 28;

        /// <summary>
        /// 목록 한 줄 (2026-12-02, 사용자: "캐릭터 나오는 부분 디테일 추가"): 얼굴 작은 액자, 이름, 한 줄 소개.
        /// 지금 고른 사람의 줄은 눌러도·올려도 소리가 나지 않는다 (이미 펼쳐져 있으니까).
        /// </summary>
        void ListRow(CharEntry c, bool met, float y)
        {
            bool on = c.id == current;
            var col = met ? ParseColor(c.color) : (Color)new Color32(0xC9, 0xB9, 0x96, 0xFF);
            if (on)
            {
                // 고른 줄: 그 사람 색이 아주 옅게 깔린 종이 쪽지 + 오른쪽 끝 화살 자리
                Ui.Box(page, "SelShadow", 9, y + 2, ListW - 4, RowH2, new Color(0, 0, 0, 0.12f));
                Ui.Box(page, "Sel", 8, y + 1, ListW - 4, RowH2, Color.Lerp(col, Color.white, 0.8f));
                Ui.Box(page, "SelEdge", 8, y + 1, ListW - 4, 1, Color.Lerp(col, Color.white, 0.45f));
                Ui.Box(page, "SelEdgeB", 8, y + RowH2, ListW - 4, 1, Color.Lerp(col, Color.white, 0.45f));
            }
            // 이름 앞의 색 꼬리표
            Ui.Box(page, "Swatch", 10, y + 4, 3, RowH2 - 6, col);
            // 얼굴 액자
            float fx = 16, fy = y + 4;
            Ui.Box(page, "ThumbEdge", fx, fy, Thumb, Thumb, met ? Color.Lerp(col, Ui.Line, 0.4f) : (Color)Ui.LineSoft);
            Ui.Box(page, "ThumbFill", fx + 1, fy + 1, Thumb - 2, Thumb - 2, met ? (Color)new Color32(0xEF, 0xE6, 0xCF, 0xFF) : (Color)new Color32(0xDD, 0xD2, 0xBA, 0xFF));
            if (met) Portrait(page, c.id, fx + 1, fy + 1, Thumb - 2, Thumb - 2, 1, 0.42f);
            else
            {
                var q = Ui.Text(page, "Q", fx + 1, fy + 1, Thumb - 2, Thumb - 2, "?", new Color32(0xB0, 0xA2, 0x86, 0xFF), TextAlignmentOptions.Center);
                q.textWrappingMode = TextWrappingModes.NoWrap;
            }
            // 이름과 한 줄 소개
            float tx = fx + Thumb + 5, tw = ListW - tx + 2;
            string label = met ? ShortName(c) : "？？？";
            var t = Ui.Text(page, "Name" + c.id, tx, y + 2, tw, 16, label, met ? (on ? Color.Lerp(col, Ui.TextColor, 0.35f) : (Color)Ui.TextColor) : (Color)Ui.TextDim, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var r = Ui.Text(page, "Role" + c.id, tx, y + 17, tw, 14, met ? ShortRole(c) : "아직 모른다", new Color32(0x8A, 0x7E, 0x6C, 0xFF), TextAlignmentOptions.MidlineLeft);
            r.textWrappingMode = TextWrappingModes.NoWrap;
            r.overflowMode = TextOverflowModes.Ellipsis;
            if (!met || on) return;
            var hit = Ui.Box(page, "Hit" + c.id, 8, y + 1, ListW - 4, RowH2, Ui.Clear, true);
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            hit.gameObject.AddComponent<UiSound>().clickSound = "page2";
            var hook = hit.gameObject.AddComponent<HoverHook>();
            var basePos = t.rectTransform.anchoredPosition;
            var rolePos = r.rectTransform.anchoredPosition;
            var glow = Ui.Box(page, "Hover", 8, y + 1, ListW - 4, RowH2, new Color(1f, 0.92f, 0.6f, 0f));
            glow.raycastTarget = false;
            glow.transform.SetSiblingIndex(hit.transform.GetSiblingIndex() - 1);
            hook.onHover = over =>
            {
                t.rectTransform.anchoredPosition = basePos + new Vector2(over ? 2 : 0, 0);
                r.rectTransform.anchoredPosition = rolePos + new Vector2(over ? 2 : 0, 0);
                glow.color = new Color(1f, 0.92f, 0.6f, over ? 0.45f : 0f);
            };
            string id = c.id;
            b.onClick.AddListener(() => { current = id; Build(); });
        }

        /// <summary>목록에 쓰는 짧은 꼬리말 (좁은 칸에 들어가게). 없으면 역할 줄의 앞부분.</summary>
        static readonly Dictionary<string, string> ShortRoles = new Dictionary<string, string>
        {
            { "haru", "교환학생" }, { "yeoreum", "반장 · 육상부" }, { "gaeul", "도서위원" }, { "bori", "구관 고양이" },
            { "teacher", "우리 반 담임" }, { "grandma", "분식집" }, { "mom", "병원" },
        };

        static string ShortRole(CharEntry c)
        {
            if (ShortRoles.TryGetValue(c.id, out var sr)) return sr;
            var role = c.role ?? "";
            int cut = role.IndexOfAny(new[] { ',', '·', '(' });
            return (cut > 0 ? role.Substring(0, cut) : role).Trim();
        }

        static string ShortName(CharEntry c) => StageDirector.DisplayNames.TryGetValue(c.id, out var n) ? n : c.name;

        void Detail(CharEntry c, float w, float h)
        {
            var col = ParseColor(c.color);
            // 얼굴: 액자 안에 캐릭터 그림을 게임과 같은 배율로
            Ui.Box(page, "FrameShadow", RightX + 2, 12, 96, 112, new Color(0, 0, 0, 0.18f));
            Ui.Box(page, "FrameEdge", RightX, 10, 96, 112, Ui.Line);
            Ui.Box(page, "FrameFill", RightX + 1, 11, 94, 110, new Color32(0xE6, 0xDB, 0xBF, 0xFF));
            Ui.Box(page, "FrameBand", RightX + 1, 11, 94, 3, col);
            Portrait(page, c.id, RightX + 1, 14, 94, 107, Ui.Profile.characterScale, 0.42f);

            float tx = RightX + 108, tw = w - tx - 12;
            var name = Ui.Text(page, "Name", tx, 10, tw - 50, Ui.RowH, c.name, col, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.ForceMeshUpdate();
            Notebook.Underline(page, tx - 1, 10 + Ui.RowH - 3, Mathf.Round(name.preferredWidth) + 4, col);
            Ui.Text(page, "Role", tx, 10 + Ui.RowH + 2, tw, Ui.LineH, c.role ?? "", Ui.TextDim, TextAlignmentOptions.MidlineLeft);
            float py = 10 + Ui.RowH + Ui.LineH + 8;
            if (c.profile != null)
                foreach (var row in c.profile)
                {
                    var parts = row.Split('|');
                    Ui.Text(page, "K", tx, py, 64, Ui.LineH, parts[0], Ui.Accent, TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;
                    var v = Ui.Text(page, "V", tx + 66, py, tw - 66, Ui.LineH, parts.Length > 1 ? parts[1] : "", Ui.TextColor, TextAlignmentOptions.MidlineLeft);
                    v.textWrappingMode = TextWrappingModes.NoWrap;
                    v.overflowMode = TextOverflowModes.Ellipsis;
                    Notebook.Rule(page, tx, py + Ui.LineH - 1, tw);
                    py += Ui.LineH;
                }

            float ny = 132;
            if (c.heroine)
            {
                // 호감: 하트 다섯 칸. 이야기를 진행하는 중에만 값이 있다
                Ui.Text(page, "AffK", RightX, ny, 40, Ui.RowH, "호감", Ui.Accent, TextAlignmentOptions.MidlineLeft);
                int aff = affection != null ? affection(c.id) : -1;
                var full = Ui.UiSprite("pip_heart");
                var empty = Ui.UiSprite("pip_heart_empty");
                if (aff < 0)
                    Ui.Text(page, "AffNone", RightX + 36, ny, 120, Ui.RowH, "(이야기 밖)", Ui.TextDim, TextAlignmentOptions.MidlineLeft);
                else
                    for (int i = 0; i < 5; i++)
                    {
                        var hi = Ui.Box(page, "Heart", RightX + 36 + i * 10, ny + (Ui.RowH - 6) / 2f, 7, 6, Color.white);
                        hi.sprite = i < GameState.Hearts(aff) ? full : empty;
                    }
                // 돌려준 것 (이번 회차)
                int n = 0;
                if (c.items != null) foreach (var id in c.items) if (state.returned.Contains(id)) n++;
                Ui.Text(page, "RetK", RightX + 108, ny, 70, Ui.RowH, "돌려준 것", Ui.Accent, TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;
                Ui.Text(page, "RetV", RightX + 170, ny, 80, Ui.RowH, n + "개", Ui.TextColor, TextAlignmentOptions.MidlineLeft);
                if (state.Cleared(c.id))
                {
                    var st = Ui.Text(page, "Cleared", w - 70, ny, 58, Ui.RowH, "돌려줌", Ui.Accent, TextAlignmentOptions.Center);
                    Ui.Box(page, "StampT", w - 70, ny + 1, 58, 1, Ui.Accent); Ui.Box(page, "StampB", w - 70, ny + Ui.RowH - 2, 58, 1, Ui.Accent);
                    Ui.Box(page, "StampL", w - 70, ny + 1, 1, Ui.RowH - 2, Ui.Accent); Ui.Box(page, "StampR", w - 13, ny + 1, 1, Ui.RowH - 2, Ui.Accent);
                }
                ny += Ui.RowH + 4;
            }

            var head = Ui.Text(page, "NotesHead", RightX, ny, 120, Ui.RowH, "알게 된 것", Ui.Accent, TextAlignmentOptions.MidlineLeft);
            head.ForceMeshUpdate();
            Notebook.Underline(page, RightX - 1, ny + Ui.RowH - 3, Mathf.Round(head.preferredWidth) + 4, Ui.Accent);
            ny += Ui.RowH + 2;
            var list = Ui.ScrollList(page, "Notes", RightX, ny, w - RightX - 10, h - ny - 8);
            ((VerticalLayoutGroup)list.GetComponent<VerticalLayoutGroup>()).spacing = 3;
            int shown = 0, hidden = 0;
            if (c.heroine && c.items != null)
            {
                var names = new List<string>();
                foreach (var id in c.items) if (state.returned.Contains(id)) names.Add(state.items.Find(id)?.name ?? id);
                if (names.Count > 0) { Note(list, "<color=#B2453A>돌려준 것</color>  " + string.Join(", ", names), col, shown); shown++; }
            }
            if (c.notes != null)
                foreach (var note in c.notes)
                {
                    if (state.NoteUnlocked(note.when)) { Note(list, note.text, col, shown); shown++; }
                    else hidden++;
                }
            if (hidden > 0)
            {
                var more = Ui.ListText(list, "…… 아직 모르는 것이 " + hidden + "줄 남았다.", Ui.TextDim);
                more.margin = new Vector4(4, 2, 4, 2);
            }
            // 목록이 넘치면: 아래쪽을 종이색으로 흐리게 하고 ▼ 표시 (스크롤해서 더 본다)
            Canvas.ForceUpdateCanvases();
            var viewport = list.parent as RectTransform;
            if (viewport != null && list.rect.height > viewport.rect.height + 1)
            {
                float lw = w - RightX - 10, by = h - 8 - 10;
                var tex = new Texture2D(1, 10, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var paper = (Color)Ui.Panel;
                for (int i = 0; i < 10; i++) tex.SetPixel(0, i, new Color(paper.r, paper.g, paper.b, Mathf.Round((1f - i / 10f) * 4f) / 4f));
                tex.Apply();
                var fade = Ui.Rect(page, "Fade", RightX, by, lw, 10).gameObject.AddComponent<RawImage>();
                fade.texture = tex;
                fade.raycastTarget = false;
                var arrow = Ui.UiSprite("arrow");
                if (arrow != null) { var ai = Ui.Box(page, "More", w - 20, h - 12, 7, 5, Color.white); ai.sprite = arrow; }
                var scroll = list.GetComponentInParent<ScrollRect>();
                if (scroll != null && arrow != null)
                {
                    var moreImg = page.Find("More").gameObject;
                    scroll.onValueChanged.AddListener(v => moreImg.SetActive(v.y > 0.02f));
                }
            }
        }

        /// <summary>알게 된 것 한 줄 = 카드 하나 (기록 창처럼). 왼쪽에 그 사람 색 띠, 카드마다 바탕이 조금씩 다르다.</summary>
        static void Note(Transform list, string text, Color col, int n)
        {
            var card = new GameObject("Note", typeof(RectTransform)) { layer = Ui.UiLayer };
            card.transform.SetParent(list, false);
            var bg = card.AddComponent<Image>();
            bg.color = n % 2 == 0 ? new Color32(0xEE, 0xE7, 0xD6, 0xFF) : new Color32(0xEA, 0xE2, 0xD0, 0xFF);
            bg.raycastTarget = false;
            var lay = card.AddComponent<VerticalLayoutGroup>();
            lay.padding = new RectOffset(8, 5, 3, 4);
            lay.childControlWidth = true; lay.childControlHeight = true;
            lay.childForceExpandWidth = true; lay.childForceExpandHeight = false;
            var bar = Ui.Box(card.transform, "Bar", 0, 0, 3, 10, Color.Lerp(col, Color.white, 0.15f));
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var brt = bar.rectTransform;
            brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(0, 1);
            brt.offsetMin = new Vector2(0, 1); brt.offsetMax = new Vector2(3, -1);
            var t = Ui.ListText(card.transform, text, Ui.TextColor);
            t.lineSpacing = 0f;
            t.margin = Vector4.zero;
        }

        public static Color ParseColor(string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            return Ui.Accent;
        }

        // ---------- 얼굴 ----------
        // 그림(1배) 안에서 얼굴 가운데 x와 눈 높이 y. 액자에 얼굴이 오게 맞춘다.
        static readonly Dictionary<string, Vector2> Faces = new Dictionary<string, Vector2>
        {
            { "haru", new Vector2(50, 41) }, { "yeoreum", new Vector2(54, 39) }, { "gaeul", new Vector2(41, 43) },
            { "bori", new Vector2(44, 37) }, { "teacher", new Vector2(45, 43) }, { "mom", new Vector2(45, 47) },
            { "grandma", new Vector2(48, 39) },
        };

        /// <summary>캐릭터 그림을 잘라 얼굴 쪽만 보여 준다. scale: 그림 배율(게임과 같게 2), eyeAt: 액자 높이에서 눈이 올 자리(0~1).</summary>
        public static RectTransform Portrait(Transform parent, string id, float x, float y, float w, float h, int scale, float eyeAt, string pose = "neutral")
        {
            var mask = Ui.Rect(parent, "Portrait", x, y, w, h);
            mask.gameObject.AddComponent<RectMask2D>();
            var sp = Resources.Load<Sprite>("Art/ch/" + id + "/default/" + pose) ?? Resources.Load<Sprite>("Art/ch/" + id + "/default/neutral");
            if (sp == null) return mask;
            var f = Faces.TryGetValue(id, out var v) ? v : new Vector2(sp.rect.width / 2f, sp.rect.height * 0.3f);
            var img = Ui.Box(mask, "Img", Mathf.Round(w / 2f - f.x * scale), Mathf.Round(h * eyeAt - f.y * scale), sp.rect.width * scale, sp.rect.height * scale, Color.white);
            img.sprite = sp;
            img.raycastTarget = false;
            return mask;
        }
    }
}
