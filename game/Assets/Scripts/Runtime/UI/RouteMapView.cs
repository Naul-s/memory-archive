using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 흐름 지도 (2026-12-01 네 번째. 사용자: "선택지에 따라 다른 장면으로 갈라져야 한다").
    /// 노드 안에 글이 적힌다 (Core/FlowGraph.cs). 왼쪽에서 오른쪽으로 읽는다. 휠은 가로, Shift+휠이나 끌기로 세로.
    ///   장면 상자: 제목, 그 장면에서 고른 말이 둘째 줄("▸ 고른 말"). 갈림길 상자: 고르면 다른 장면으로 가는 말.
    ///   고른 말은 칠해지고, 고르지 않은 말은 흐리게, 아직 닿지 않은 곳은 "？？？".
    ///   분홍 하트 마름모: 그동안의 호감으로 저절로 갈리는 곳 (방과 후, 불꽃놀이, 3장 끝). 갈색: 결말 판정.
    /// 장 머리글(2장, 3장)과 3장 끝의 갈림을 누르면, 지나간 적이 있을 때 [여기서 다시]로 거기부터 다시 할 수 있다.
    /// </summary>
    public sealed class RouteMapView : MonoBehaviour
    {
        RectTransform root, page, content;
        ScrollRect scroll;
        RectTransform thumb, vthumb;
        TextMeshProUGUI footTitle, footBody;
        RectTransform footButtons;
        GameState state;
        Func<string> currentKnot, currentPath;
        Func<string, bool> branchSaved;
        Action<string> loadBranch;
        Func<bool> playing;
        bool open;
        public bool IsOpen => open;

        const float PW = 616, PH = 316;
        const float VH = 198;          // 지도 창의 높이
        static readonly Color32 Paper = new Color32(0xFB, 0xF6, 0xE6, 0xFF);
        static readonly Color32 Unseen = new Color32(0xB9, 0xAE, 0x96, 0xFF);
        static readonly Color32 Pink = new Color32(0xD0, 0x5A, 0x78, 0xFF);
        static readonly Color32 Brown = new Color32(0x8A, 0x6A, 0x40, 0xFF);
        static readonly Color32 Gold = new Color32(0xD9, 0xA4, 0x2E, 0xFF);
        static readonly Color32 Rescue = new Color32(0x4E, 0x8A, 0x5A, 0xFF);
        static readonly Color32 EdgeSeen = new Color32(0x5A, 0x50, 0x48, 0xFF);
        static readonly Color32 CommonInk = new Color32(0x4A, 0x44, 0x52, 0xFF);
        static readonly Color32 SceneFill = new Color32(0xFF, 0xFC, 0xF2, 0xFF);

        static readonly Dictionary<string, string> LaneNames = new Dictionary<string, string>
        {
            { "haru", "하루" }, { "yeoreum", "반장" }, { "gaeul", "선배" }, { "true", "모두" },
        };

        public static RouteMapView Create(Transform screen, GameState state, Func<string> currentKnot, Func<string> currentPath,
            Func<string, bool> branchSaved, Action<string> loadBranch, Func<bool> playing)
        {
            var rt = Ui.Fill(screen, "RouteMap");
            var v = rt.gameObject.AddComponent<RouteMapView>();
            v.root = rt;
            v.state = state;
            v.currentKnot = currentKnot;
            v.currentPath = currentPath;
            v.branchSaved = branchSaved;
            v.loadBranch = loadBranch;
            v.playing = playing;
            rt.gameObject.SetActive(false);
            return v;
        }

        public void Open()
        {
            if (!open) Modal.OpenCount++;
            open = true;
            root.gameObject.SetActive(true);
            // 처음 화면([갈림길부터])보다 나중에 만들어졌어도 그 위에 떠야 한다
            root.SetAsLastSibling();
            AudioDirector.Ui("book_open");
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

        // ---------- 노드의 상태 ----------
        bool Reached(FlowNode n)
        {
            if (n.kind == FlowKind.Ending) return state.meta.seenEndings.Contains(n.id);
            foreach (var k in n.knots) if (state.SceneSeen(k)) return true;
            return false;
        }

        bool OptionPicked(FlowNode n) => n.point != null && n.option >= 0 && state.Picked(n.point.knot, n.point.texts[n.option]);

        /// <summary>접힌 선택지 상자: 고른 적 있는 말 (여러 회차면 첫 번째).</summary>
        string PickedText(FlowChoicePoint p)
        {
            if (p == null) return null;
            foreach (var t in p.texts) if (state.Picked(p.knot, t)) return t;
            return null;
        }

        /// <summary>선이 진하게 그려지는 노드: 지나간 장면, 고른 말.</summary>
        bool Lit(FlowNode n)
        {
            switch (n.kind)
            {
                case FlowKind.Option: return OptionPicked(n);
                case FlowKind.Picked: return PickedText(n.point) != null;
                default: return Reached(n);
            }
        }

        Color LaneColor(string lane)
        {
            if (lane == null || lane == "") return CommonInk;
            if (lane == "true") return Ui.Accent;
            var c = state.characters.Find(lane);
            return c != null ? (Color)PeopleView.ParseColor(c.color) : (Color)CommonInk;
        }

        // ---------- 그리기 ----------
        void Build()
        {
            Ui.ClearChildren(root);
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.45f);
            float x0 = Mathf.Round((Ui.W - PW) / 2f), y0 = Mathf.Round((Ui.H - PH) / 2f) + 6;
            page = Ui.Frame(root, "Page", x0, y0, PW, PH, Ui.Panel, Ui.LineSoft);
            float w = PW - 2;

            var title = Ui.Text(page, "Title", 12, 8, 80, Ui.RowH, "흐름 지도", Ui.Accent, TextAlignmentOptions.MidlineLeft);
            title.ForceMeshUpdate();
            Notebook.Underline(page, 11, 8 + Ui.RowH - 3, Mathf.Round(title.preferredWidth) + 4, Ui.Accent);
            Ui.Text(page, "Endings", w - 150, 8, 90, Ui.RowH, "엔딩 " + state.meta.seenEndings.Count + " / " + Endings.Count, Ui.TextDim, TextAlignmentOptions.MidlineRight);
            Ui.Btn(page, "Close", w - 54, 8, 44, Ui.RowH, "닫기", Close);
            Ui.Box(page, "Rule", 10, 8 + Ui.RowH + 4, w - 20, 1, Ui.LineSoft);

            // 스크롤되는 지도
            float vx = 10, vy = 32, vw = w - 20, vh = VH;
            var vp = Ui.Box(page, "Viewport", vx, vy, vw, vh, new Color32(0xF8, 0xF2, 0xE0, 0xFF), true);
            vp.gameObject.AddComponent<RectMask2D>();
            float cwidth = Mathf.Max(vw, FlowGraph.Width + 20);
            float cheight = Mathf.Max(vh, FlowGraph.Height);
            content = Ui.Rect(vp.transform, "Content", 0, 0, cwidth, cheight);
            scroll = vp.gameObject.AddComponent<MapScroll>();
            scroll.viewport = vp.rectTransform;
            scroll.content = content;
            scroll.horizontal = true;
            scroll.vertical = cheight > vh;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = FlowGraph.CW * 0.6f;
            ((MapScroll)scroll).ResetZoom();
            // 스크롤바는 두지 않는다 (2026-12-02, 사용자). 끌어서 움직이고, 휠은 확대·축소
            thumb = null; vthumb = null;
            float tw = 0;

            // 장으로 건너뛰기 (머리줄)
            float tx = 96;
            foreach (var s in FlowGraph.Sections)
            {
                string label = s.text.Split(' ')[0];
                var sec = s;
                var b = Ui.Btn(page, "Tab_" + label, tx, 8, 36, Ui.RowH, label, () => ScrollTo(sec.x - 8, 0));
                tx += 39;
            }

            DrawGraph();

            // 아래 설명
            Ui.Box(page, "FootRule", 10, vy + vh + 8, w - 20, 1, Ui.LineSoft);
            float fy = vy + vh + 11;
            footTitle = Ui.Text(page, "FootTitle", 14, fy, w - 170, Ui.RowH, "", Ui.TextColor, TextAlignmentOptions.MidlineLeft);
            footTitle.textWrappingMode = TextWrappingModes.NoWrap;
            footTitle.overflowMode = TextOverflowModes.Ellipsis;
            footBody = Ui.Text(page, "FootBody", 14, fy + Ui.RowH, w - 28, PH - (fy + Ui.RowH) - 6, "", Ui.TextDim, TextAlignmentOptions.TopLeft);
            footBody.overflowMode = TextOverflowModes.Ellipsis;
            footButtons = Ui.Rect(page, "FootButtons", w - 156, fy, 146, Ui.RowH);

            // 처음 보이는 곳: 지금 읽는 노드, 없으면 가장 멀리 간 노드
            var now = FlowGraph.NodeAt(currentKnot?.Invoke(), currentPath?.Invoke());
            FlowNode focus = now;
            if (focus == null)
                foreach (var n in FlowGraph.Nodes) if (Lit(n) && (focus == null || n.x > focus.x)) focus = n;
            Canvas.ForceUpdateCanvases();
            if (focus != null)
            {
                ScrollTo(focus.CenterX - vw / 2f, focus.y - vh / 2f);
                Describe(focus, focus == now);
            }
            else ShowHelp();
            MoveThumb(vw, tw);
        }

        void ScrollTo(float left, float top = float.NaN)
        {
            if (scroll == null) return;
            float vw = scroll.viewport.rect.width, cw = content.sizeDelta.x;
            scroll.horizontalNormalizedPosition = Mathf.Clamp01(left / Mathf.Max(1, cw - vw));
            if (!float.IsNaN(top) && scroll.vertical)
            {
                float vh = scroll.viewport.rect.height, ch = content.sizeDelta.y;
                top = Mathf.Max(0, Mathf.Round(top / FlowGraph.RowGap) * FlowGraph.RowGap);   // 줄이 반쯤 잘리지 않게 줄 단위로
                scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(top / Mathf.Max(1, ch - vh));
            }
        }

        void MoveThumb(float vw, float tw)
        {
            if (thumb == null || scroll == null) return;
            thumb.anchoredPosition = new Vector2(Mathf.Round((vw - tw) * scroll.horizontalNormalizedPosition), 0);
            if (vthumb != null)
            {
                float vh = scroll.viewport.rect.height, th = vthumb.sizeDelta.y;
                vthumb.anchoredPosition = new Vector2(0, -Mathf.Round((vh - th) * (scroll.vertical ? 1f - scroll.verticalNormalizedPosition : 0f)));
            }
        }

        void DrawGraph()
        {
            // 장 머리글: 세로 줄과 이름. 다시 하기 저장이 있으면 누를 수 있다
            foreach (var s in FlowGraph.Sections)
            {
                float sx = Mathf.Round(s.x) - 4;
                Ui.Box(content, "SecTick", sx, 0, 1, content.sizeDelta.y, new Color32(0xE6, 0xDB, 0xBF, 0xFF));
                bool canJump = !string.IsNullOrEmpty(s.jump) && branchSaved != null && branchSaved(s.jump);
                var t = Ui.Text(content, "Section", sx + 3, 0, 90, 16, s.text + (canJump ? " ↺" : ""), canJump ? (Color)Ui.Accent : (Color)Ui.TextDim, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                var hit = Ui.Box(content, "Hit_sec_" + s.text.Split(' ')[0], sx, 0, 90, 16, Color.clear, true);
                var sec = s;
                var btn = hit.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { AudioDirector.Ui("click"); DescribeSection(sec); });
                hit.gameObject.AddComponent<HoverHook>().onHover = over => { if (over) DescribeSection(sec); };
                hit.gameObject.AddComponent<DragPass>().target = scroll;
            }
            // 루트의 줄 이름: 3장 끝 갈림 뒤 첫 노드 앞
            foreach (var id in new[] { "ch2_12_haru", "ch2_12_yeoreum", "ch2_12_gaeul", "ch2_12_all" })
            {
                var n = FlowGraph.Find(id);
                if (n == null) continue;
                var nm = Ui.Text(content, "LaneName", n.x, n.y - n.h / 2f - 13, 40, 12, LaneNames[n.lane], LaneColor(n.lane), TextAlignmentOptions.MidlineLeft);
                nm.textWrappingMode = TextWrappingModes.NoWrap;
            }
            // 선 먼저, 노드는 그 위에
            foreach (var e in FlowGraph.Edges) DrawEdge(FlowGraph.Find(e.a), FlowGraph.Find(e.b), e.detour);
            var now = FlowGraph.NodeAt(currentKnot?.Invoke(), currentPath?.Invoke());
            foreach (var n in FlowGraph.Nodes) DrawNode(n, n == now);
        }

        void DrawEdge(FlowNode a, FlowNode b, bool detour)
        {
            if (a == null || b == null) return;
            bool lit = Lit(a) && Lit(b);
            Color c = lit ? (Color)EdgeSeen : (Color)Unseen;
            float ax = Mathf.Round(a.Right) + 1, ay = Mathf.Round(a.y), bx = Mathf.Round(b.x) - 1, by = Mathf.Round(b.y);
            if (Mathf.Approximately(ay, by)) { HLine(ax, bx, ay, c, lit && !detour); return; }
            // 갈라지는 쪽(마름모)은 마름모 바로 뒤에서, 그 밖에는 받는 노드 바로 앞에서 꺾는다
            float mx = a.IsDiamond ? Mathf.Round(a.Right + 6) : Mathf.Round(b.x - 6);
            HLine(ax, mx, ay, c, lit && !detour);
            VLine(mx, ay, by, c, lit && !detour);
            HLine(mx, bx, by, c, lit && !detour);
        }

        void HLine(float x1, float x2, float y, Color c, bool solid)
        {
            if (x2 < x1) { var t = x1; x1 = x2; x2 = t; }
            float len = Mathf.Round(x2 - x1) + 1;
            if (len <= 0) return;
            if (solid) { Ui.Box(content, "E", Mathf.Round(x1), Mathf.Round(y), len, 1, c); return; }
            var r = Ui.Rect(content, "E", Mathf.Round(x1), Mathf.Round(y), len, 1).gameObject.AddComponent<RawImage>();
            r.texture = Dash(true);
            r.color = c;
            r.uvRect = new Rect(0, 0, len / 4f, 1);
            r.raycastTarget = false;
        }

        void VLine(float x, float y1, float y2, Color c, bool solid)
        {
            if (y2 < y1) { var t = y1; y1 = y2; y2 = t; }
            float len = Mathf.Round(y2 - y1) + 1;
            if (solid) { Ui.Box(content, "E", Mathf.Round(x), Mathf.Round(y1), 1, len, c); return; }
            var r = Ui.Rect(content, "E", Mathf.Round(x), Mathf.Round(y1), 1, len).gameObject.AddComponent<RawImage>();
            r.texture = Dash(false);
            r.color = c;
            r.uvRect = new Rect(0, 0, 1, len / 4f);
            r.raycastTarget = false;
        }

        static Texture2D dashH, dashV;
        static Texture2D Dash(bool horizontal)
        {
            var t = horizontal ? dashH : dashV;
            if (t != null) return t;
            t = new Texture2D(horizontal ? 4 : 1, horizontal ? 1 : 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[4];
            for (int i = 0; i < 4; i++) px[i] = i < 2 ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            t.SetPixels32(px);
            t.Apply();
            if (horizontal) dashH = t; else dashV = t;
            return t;
        }

        /// <summary>글이 든 상자. 테두리와 바탕, 글자색을 받는다. dashed면 점선 테두리.</summary>
        RectTransform TextBox(FlowNode n, Color border, Color fill, Color ink, string text, bool dashed, int lines)
        {
            float x = Mathf.Round(n.x), y = Mathf.Round(n.y - n.h / 2f), w = Mathf.Round(n.w), h = Mathf.Round(n.h);
            RectTransform box;
            if (dashed)
            {
                box = Ui.Rect(content, "Node", x, y, w, h);
                Ui.Box(box, "Fill", 0, 0, w, h, fill);
                HLineIn(box, 0, 0, w, border); HLineIn(box, 0, h - 1, w, border);
                VLineIn(box, 0, 0, h, border); VLineIn(box, w - 1, 0, h, border);
            }
            else
            {
                // 종이 쪽지처럼: 오른쪽 아래로 그림자, 위쪽 1px 밝게, 아래쪽 1px 그늘
                Ui.Box(content, "Shadow", x + 2, y + 2, w, h, new Color(0.35f, 0.27f, 0.18f, 0.22f));
                box = Ui.Box(content, "Node", x, y, w, h, border).rectTransform;
                Ui.Box(box, "Fill", 1, 1, w - 2, h - 2, fill);
                Ui.Box(box, "Hi", 1, 1, w - 2, 1, Color.Lerp(fill, Color.white, 0.7f));
                Ui.Box(box, "Lo", 1, h - 2, w - 2, 1, Color.Lerp(fill, new Color(0.45f, 0.36f, 0.25f), 0.18f));
            }
            var t = Ui.Text(box, "T", 4, 0, w - 8, h, text, ink, TextAlignmentOptions.Center);
            t.textWrappingMode = lines > 1 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            if (lines > 1) t.lineSpacing = -10f;
            return box;
        }

        static void HLineIn(RectTransform p, float x, float y, float len, Color c)
        {
            var r = Ui.Rect(p, "D", x, y, len, 1).gameObject.AddComponent<RawImage>();
            r.texture = Dash(true); r.color = c; r.uvRect = new Rect(0, 0, len / 4f, 1); r.raycastTarget = false;
        }

        static void VLineIn(RectTransform p, float x, float y, float len, Color c)
        {
            var r = Ui.Rect(p, "D", x, y, 1, len).gameObject.AddComponent<RawImage>();
            r.texture = Dash(false); r.color = c; r.uvRect = new Rect(0, 0, 1, len / 4f); r.raycastTarget = false;
        }

        void DrawNode(FlowNode n, bool isNow)
        {
            bool reached = Reached(n);
            Color laneCol = LaneColor(n.lane);
            switch (n.kind)
            {
                case FlowKind.Ending:
                {
                    var t = TextBox(n, reached ? laneCol : (Color)Unseen, reached ? laneCol : (Color)Paper, reached ? (Color)Ui.LightText : (Color)Unseen,
                        reached ? n.id + " " + KindLabel(n.id) : "？？？", !reached, 1);
                    break;
                }
                case FlowKind.Affection:
                case FlowKind.Judge:
                {
                    Color c = n.kind == FlowKind.Affection ? (Color)Pink : (Color)Brown;
                    if (!reached) c = Color.Lerp(c, (Color)Unseen, 0.5f);
                    DiamondAt(content, Mathf.Round(n.x + 6), Mathf.Round(n.y), c, reached, n.kind == FlowKind.Affection);
                    break;
                }
                case FlowKind.Option:
                {
                    bool picked = OptionPicked(n);
                    string who = n.point.who.Count > n.option ? n.point.who[n.option] : "";
                    // 갈림길 상자: 그 줄의 색 (공통 루트는 붉은 먹), 호감이 걸린 말이면 그 사람 색
                    Color mark = !string.IsNullOrEmpty(who) ? LaneColor(who) : n.lane != null ? LaneColor(n.lane) : (Color)new Color32(0xA8, 0x4A, 0x3E, 0xFF);
                    if (picked) TextBox(n, mark, Color.Lerp(mark, Color.white, 0.82f), Ui.TextColor, n.title, false, 2);
                    else if (reached) TextBox(n, Unseen, Paper, Ui.TextDim, n.title, false, 2);
                    else TextBox(n, Unseen, Paper, Unseen, "？？？", true, 1);
                    if (picked) Ui.Box(content, "Mark", Mathf.Round(n.x) + 1, Mathf.Round(n.y - n.h / 2f) + 1, 2, Mathf.Round(n.h) - 2, mark);
                    break;
                }
                case FlowKind.Picked:
                {
                    string pt = PickedText(n.point);
                    if (pt != null) TextBox(n, laneCol, Color.Lerp(laneCol, Color.white, 0.82f), Ui.TextColor, (n.point.give ? "건넴: " : "▸ ") + pt, false, 2);
                    else if (reached) TextBox(n, Unseen, Paper, Ui.TextDim, "선택지", false, 1);
                    else TextBox(n, Unseen, Paper, Unseen, "？？？", true, 1);
                    break;
                }
                default:
                {
                    Color c = n.kind == FlowKind.Bonus ? (Color)Gold : n.kind == FlowKind.Rescue ? (Color)Rescue : laneCol;
                    if (reached && n.folded.Count > 0) TextBox(n, c, SceneFill, Ui.TextColor, n.title + "\n" + FoldedLine(n), false, 2);
                    else if (reached) TextBox(n, c, SceneFill, Ui.TextColor, n.title, false, 1);
                    else TextBox(n, Unseen, Paper, Unseen, n.kind == FlowKind.Bonus ? "＋？？？" : "？？？", true, 1);
                    if (reached)
                    {
                        // 왼쪽에 그 줄의 색 띠 (공통 루트는 먹색). 띠 위아래 1px은 밝게 해서 끼운 책갈피처럼
                        Color band = n.lane != null ? laneCol : Color.Lerp(laneCol, Color.white, 0.25f);
                        if (n.kind == FlowKind.Bonus) band = Gold;
                        if (n.kind == FlowKind.Rescue) band = Rescue;
                        float bx = Mathf.Round(n.x) + 1, by = Mathf.Round(n.y - n.h / 2f) + 1, bhh = Mathf.Round(n.h) - 2;
                        Ui.Box(content, "Band", bx, by, 3, bhh, band);
                        Ui.Box(content, "BandHi", bx, by, 3, 1, Color.Lerp(band, Color.white, 0.5f));
                    }
                    break;
                }
            }
            if (isNow) NowMark(n);
            // 누르거나 올리면 아래에 설명
            float hw = Mathf.Max(14, n.w), hh = Mathf.Max(14, n.h);
            var big = Ui.Box(content, "Hit_" + n.id, Mathf.Round(n.IsDiamond ? n.x - 1 : n.x), Mathf.Round(n.y - hh / 2f), hw, hh, Color.clear, true);
            var btn = big.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var node = n;
            bool locked = !Lit(n) && !Reached(n);
            btn.onClick.AddListener(() => { if (!locked) AudioDirector.Ui("click"); Describe(node, isNow); });
            big.gameObject.AddComponent<HoverHook>().onHover = over => { if (over) Describe(node, isNow); };
            big.gameObject.AddComponent<DragPass>().target = scroll;
        }

        /// <summary>장면 상자의 둘째 줄: 그 장면에서 고른 말 (건네주기면 건넨 것). 고른 적이 없으면 흐린 "말 고르기".</summary>
        string FoldedLine(FlowNode n)
        {
            FlowChoicePoint best = null;
            string text = null;
            foreach (var p in n.folded)
            {
                var t = PickedText(p);
                if (t == null) continue;
                if (text == null || (p.give && !best.give)) { best = p; text = t; }
            }
            if (text == null) return "<color=#A89C84>말 고르기 " + n.folded.Count + "</color>";
            return "<color=#6A5E50>" + (best.give ? "건넴: " : "▸ ") + text + "</color>";
        }

        /// <summary>
        /// 지금 읽는 노드 (2026-12-02 다시 그림): 네 모서리에 빨간 꺾쇠, 위에 "지금" 말풍선(아래로 꼬리)이 천천히 오르내린다.
        /// </summary>
        void NowMark(FlowNode n)
        {
            float x = Mathf.Round(n.x) - 3, y = Mathf.Round(n.y - n.h / 2f) - 3, w = Mathf.Round(n.w) + 6, h = Mathf.Round(n.h) + 6;
            Color a = Ui.Accent;
            const float L = 6;
            foreach (var (cx, cy, sx, sy) in new[] { (x, y, 1, 1), (x + w - 1, y, -1, 1), (x, y + h - 1, 1, -1), (x + w - 1, y + h - 1, -1, -1) })
            {
                // 두께 2px의 ㄱ자 꺾쇠 (cx, cy는 바깥 모서리 픽셀)
                Ui.Box(content, "NowC", sx > 0 ? cx : cx - L + 1, sy > 0 ? cy : cy - 1, L, 2, a);
                Ui.Box(content, "NowC", sx > 0 ? cx : cx - 1, sy > 0 ? cy : cy - L + 1, 2, L, a);
            }
            // 말풍선
            const float bw = 30, bh = 13;
            float bx = Mathf.Round(n.CenterX - bw / 2f), byy = y - bh - 5;
            var bub = Ui.Rect(content, "Now", bx, byy, bw, bh + 4);
            Ui.Box(bub, "Shadow", 1, 1, bw, bh, new Color(0, 0, 0, 0.25f));
            Ui.Box(bub, "Edge", 0, 0, bw, bh, new Color32(0x8E, 0x2E, 0x26, 0xFF));
            Ui.Box(bub, "Fill", 1, 1, bw - 2, bh - 2, a);
            Ui.Box(bub, "Hi", 1, 1, bw - 2, 1, new Color32(0xD9, 0x6A, 0x5C, 0xFF));
            for (int i = 0; i < 3; i++) Ui.Box(bub, "Tail", bw / 2f - 3 + i, bh + i, 6 - i * 2, 1, i == 0 ? (Color)a : (Color)new Color32(0x8E, 0x2E, 0x26, 0xFF));
            var tt = Ui.Text(bub, "T", 0, 0, bw, bh, "지금", Ui.LightText, TextAlignmentOptions.Center);
            tt.textWrappingMode = TextWrappingModes.NoWrap;
            bub.gameObject.AddComponent<Bob>();
        }

        static void Outline(RectTransform r, Color c)
        {
            var s = r.sizeDelta;
            Ui.Box(r, "T", 0, 0, s.x, 1, c); Ui.Box(r, "B", 0, s.y - 1, s.x, 1, c);
            Ui.Box(r, "L", 0, 0, 1, s.y, c); Ui.Box(r, "R", s.x - 1, 0, 1, s.y, c);
        }

        static Sprite diamondEdge, diamondFill;
        static Sprite DiamondSprite(bool fill)
        {
            if (fill && diamondFill != null) return diamondFill;
            if (!fill && diamondEdge != null) return diamondEdge;
            const int S = 13, C = 6;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int d = Mathf.Abs(x - C) + Mathf.Abs(y - C);
                    bool on = fill ? d <= C - 1 : d == C;
                    px[y * S + x] = on ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 1);
            if (fill) diamondFill = sp; else diamondEdge = sp;
            return sp;
        }

        static RectTransform DiamondAt(Transform parent, float cx, float cy, Color c, bool filled, bool heart)
        {
            var e = Ui.Box(parent, "Diamond", cx - 6, cy - 6, 13, 13, c);
            e.sprite = DiamondSprite(false);
            var f = Ui.Box(e.transform, "Fill", 0, 0, 13, 13, filled ? c : (Color)Paper);
            f.sprite = DiamondSprite(true);
            if (heart)
            {
                var h = Ui.UiSprite("pip_heart");
                if (h != null)
                {
                    var hi = Ui.Box(e.transform, "Heart", 3, 4, 7, 6, filled ? Color.white : c);
                    hi.sprite = h;
                }
            }
            else if (filled) Ui.Box(e.transform, "Dot", 6, 6, 1, 1, new Color(1, 1, 1, 0.8f));
            return e.rectTransform;
        }

        static string KindLabel(string endingId)
        {
            switch (Endings.Kind(endingId))
            {
                case "happy": return "해피";
                case "normal": return "노멀";
                case "bad": return "배드";
                case "true": return "진";
                default: return "?";
            }
        }

        // ---------- 아래 설명 ----------
        string SectionOf(FlowNode n)
        {
            string sec = "";
            foreach (var s in FlowGraph.Sections) if (n.x >= s.x - 0.01f) sec = s.text;
            if (!string.IsNullOrEmpty(n.lane) && LaneNames.TryGetValue(n.lane, out var nm)) sec += " · " + nm;
            return sec;
        }

        string SceneTitleOf(string knot)
        {
            foreach (var n in FlowGraph.Nodes) if (n.kind == FlowKind.Scene && Array.IndexOf(n.knots, knot) >= 0) return n.title;
            return knot;
        }

        /// <summary>그 장면의 선택지들: 고른 말 ●, 고르지 않은 말 ○.</summary>
        string ChoicesOf(string[] knots)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var k in knots)
                foreach (var p in FlowChoices.In(k))
                {
                    if (sb.Length > 0) sb.Append("\n");
                    for (int i = 0; i < p.texts.Count; i++)
                    {
                        if (i > 0) sb.Append("  ");
                        bool picked = state.Picked(p.knot, p.texts[i]);
                        sb.Append(picked ? "<color=#2E2A38>● " : "○ ").Append(p.texts[i]).Append(picked ? "</color>" : "");
                    }
                }
            return sb.ToString();
        }

        void ShowHelp()
        {
            footTitle.text = "고른 말에 따라 갈라지는 지도";
            footBody.text = "줄이 갈라지는 상자는 고르면 다른 장면으로 가는 말이다. 장면 상자의 둘째 줄은 그 장면에서 고른 말. 하트 마름모는 그동안의 호감으로 저절로 갈리는 곳. 끌어서 움직이고, 휠로 크게·작게 본다.";
            Ui.ClearChildren(footButtons);
        }

        void DescribeSection(FlowSection s)
        {
            if (footTitle == null) return;
            Ui.ClearChildren(footButtons);
            footTitle.text = s.text;
            bool canJump = !string.IsNullOrEmpty(s.jump) && branchSaved != null && branchSaved(s.jump);
            footBody.text = canJump ? "이 장의 첫머리부터 다시 할 수 있다. 그때까지의 호감과 선반은 그대로다."
                : !string.IsNullOrEmpty(s.jump) ? "이 장에 닿으면 여기서부터 다시 할 수 있다." : "";
            if (canJump) JumpButton(s.jump, s.text + "의 첫머리");
        }

        void Describe(FlowNode n, bool isNow)
        {
            if (footTitle == null) return;
            Ui.ClearChildren(footButtons);
            bool reached = Reached(n);
            string head, body;
            switch (n.kind)
            {
                case FlowKind.Ending:
                    head = reached ? n.id + " " + n.title : "？？？";
                    body = (n.id == "T" ? "진엔딩" : KindLabel(n.id) + " 엔딩") + (reached ? ". 본 엔딩이다." : ". 아직 보지 못했다.");
                    break;
                case FlowKind.Affection:
                case FlowKind.Judge:
                    head = n.title;
                    body = n.desc + (reached ? "" : " 아직 닿지 않았다.");
                    break;
                case FlowKind.Option:
                    head = reached ? "갈림길 · " + SceneTitleOf(n.point.knot) : "？？？";
                    body = !reached ? "아직 이 갈림길에 닿지 않았다."
                        : (OptionPicked(n) ? "「" + n.title + "」를 고른 적이 있다." : "「" + n.title + "」는 아직 고른 적이 없다.")
                          + (OptionPicked(n) && !string.IsNullOrEmpty(n.desc) ? " 그래서 「" + n.desc + "」(으)로 갔다." : " 고르면 다른 장면으로 간다.");
                    break;
                case FlowKind.Picked:
                    head = reached ? "선택지 · " + SceneTitleOf(n.point.knot) : "？？？";
                    body = reached ? ChoicesOf(new[] { n.point.knot }) : "아직 이 장면에 닿지 않았다.";
                    break;
                default:
                    head = reached ? n.title : "？？？";
                    body = n.kind == FlowKind.Bonus || n.kind == FlowKind.Rescue ? n.desc
                        : isNow ? "지금 여기를 읽고 있다." : reached ? "지나간 장면." : "아직 보지 못한 장면.";
                    if (reached)
                    {
                        var ch = ChoicesOf(n.knots);
                        if (ch.Length > 0) body += "\n" + ch;
                    }
                    break;
            }
            footTitle.text = "<color=#8A7658>" + SectionOf(n) + "</color>   " + head;
            footBody.text = body;
            if ((n.IsDiamond || n.kind == FlowKind.Option) && !string.IsNullOrEmpty(n.jump) && branchSaved != null && branchSaved(n.jump))
                JumpButton(n.jump, "이 갈림");
        }

        void JumpButton(string jump, string where)
        {
            var b = Ui.Btn(footButtons, "Jump", 0, 0, 146, Ui.RowH, "여기서 다시", () => AskJump(jump, where));
            b.GetComponentInChildren<TextMeshProUGUI>().color = Ui.Accent;
        }

        void AskJump(string jump, string where)
        {
            bool running = playing != null && playing();
            if (!running) { Jump(jump); return; }
            Ui.ClearChildren(footButtons);
            footBody.text = "지금 읽던 이야기는 마지막 자동 저장까지만 남는다. " + where + "(으)로 돌아갈까?";
            Ui.Btn(footButtons, "Yes", 0, 0, 70, Ui.RowH, "돌아간다", () => Jump(jump));
            Ui.Btn(footButtons, "No", 76, 0, 70, Ui.RowH, "그만", () => { Ui.ClearChildren(footButtons); ShowHelp(); });
        }

        void Jump(string jump)
        {
            Close();
            loadBranch?.Invoke(jump);
        }

        /// <summary>미리보기용: 그 노드를 고른 모습.</summary>
        public void PreviewSelect(string id)
        {
            var n = FlowGraph.Find(id);
            if (n == null || scroll == null) return;
            Describe(n, false);
            ScrollTo(n.CenterX - scroll.viewport.rect.width / 2f, n.y - scroll.viewport.rect.height / 2f);
        }

        /// <summary>미리보기용: 그 장의 머리로.</summary>
        public void PreviewSection(string label)
        {
            foreach (var s in FlowGraph.Sections)
                if (s.text.StartsWith(label)) { ScrollTo(s.x - 8); DescribeSection(s); return; }
        }
    }

    /// <summary>
    /// 지도 스크롤 (2026-12-02, 사용자: "휠로 노드 전체를 확대·축소, 이동은 끌기로").
    /// 휠 한 칸마다 정해진 단계로 커지거나 작아지고, 마우스가 가리키던 자리가 그대로 남도록 지도를 옮긴다.
    /// </summary>
    public sealed class MapScroll : ScrollRect
    {
        static readonly float[] Steps = { 0.5f, 0.625f, 0.75f, 0.875f, 1f, 1.25f, 1.5f };
        int step = 4;
        float zoom = 1f;
        Vector2 anchorLocal, anchorScreen;
        Camera cam;
        bool zooming;

        public float Zoom => zoom;

        public void ResetZoom() { step = 4; zoom = 1f; zooming = false; if (content != null) content.localScale = Vector3.one; }

        public override void OnScroll(UnityEngine.EventSystems.PointerEventData data)
        {
            if (content == null) return;
            var d = data.scrollDelta;
            float v = Mathf.Abs(d.y) > Mathf.Abs(d.x) ? d.y : d.x;
            if (Mathf.Approximately(v, 0f)) return;
            int next = Mathf.Clamp(step + (v > 0 ? 1 : -1), 0, Steps.Length - 1);
            if (next == step) return;
            step = next;
            cam = data.enterEventCamera ?? data.pressEventCamera;
            anchorScreen = data.position;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(content, anchorScreen, cam, out anchorLocal);
            zooming = true;
            StopMovement();
        }

        protected override void LateUpdate()
        {
            if (zooming && content != null)
            {
                float target = Steps[step];
                zoom = Mathf.MoveTowards(zoom, target, Time.unscaledDeltaTime * 4f);
                if (Mathf.Abs(zoom - target) < 0.001f) { zoom = target; zooming = false; }
                content.localScale = new Vector3(zoom, zoom, 1f);
                // 마우스 밑의 지도 자리가 그대로 남게
                var parent = (RectTransform)content.parent;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, anchorScreen, cam, out var pp))
                {
                    var lp = content.localPosition;
                    content.localPosition = new Vector3(pp.x - anchorLocal.x * zoom, pp.y - anchorLocal.y * zoom, lp.z);
                }
            }
            base.LateUpdate();
        }
    }

    /// <summary>천천히 1px 오르내린다 ("지금" 말풍선).</summary>
    public sealed class Bob : MonoBehaviour
    {
        RectTransform rt; Vector2 basePos;
        void Start() { rt = (RectTransform)transform; basePos = rt.anchoredPosition; }
        void Update() { if (rt != null) rt.anchoredPosition = basePos + new Vector2(0, Mathf.Round(Mathf.Sin(Time.unscaledTime * 3f) * 1.2f)); }
    }

    /// <summary>버튼 위에서 끌거나 휠을 굴려도 스크롤이 움직이게 넘긴다.</summary>
    public sealed class DragPass : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler,
        UnityEngine.EventSystems.IEndDragHandler, UnityEngine.EventSystems.IScrollHandler
    {
        public ScrollRect target;
        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) { if (target != null) target.OnBeginDrag(e); }
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e) { if (target != null) target.OnDrag(e); }
        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e) { if (target != null) target.OnEndDrag(e); }
        public void OnScroll(UnityEngine.EventSystems.PointerEventData e) { if (target != null) target.OnScroll(e); }
    }
}
