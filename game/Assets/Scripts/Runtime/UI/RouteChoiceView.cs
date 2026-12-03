using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 갈림길 (2026-12-01, 사용자: "루트를 바꾸는 특별한 선택지는 디자인이 다르다던지 연출이 다르다던지").
    /// 원고에서 #route:ID 가 붙은 선택지가 하나라도 있으면 일반 꼬리표 대신 이 화면이 뜬다.
    /// 사람마다 카드 한 장: 얼굴, 이름, 호감, 잃어버린 것, 엔딩을 몇 개 봤는지. 잠긴 갈래는 자물쇠 카드로 보인다.
    /// 고르면 나머지 카드가 떨어지고, 고른 카드가 가운데로 와서 커지며 그 사람의 색으로 화면이 한 번 물든다.
    /// </summary>
    public sealed class RouteChoiceView : MonoBehaviour
    {
        RectTransform root;
        public static bool Instant;

        static readonly Dictionary<string, string[]> RouteEndings = new Dictionary<string, string[]>
        {
            { "haru", new[] { "H1", "H2", "H3" } }, { "yeoreum", new[] { "Y1", "Y2", "Y3" } },
            { "gaeul", new[] { "G1", "G2", "G3" } }, { "true", new[] { "T" } },
        };
        static readonly string[] Order = { "haru", "yeoreum", "gaeul", "true" };
        static readonly Color32 Paper = new Color32(0xFB, 0xF6, 0xE6, 0xFF);
        static readonly Color32 LockedPaper = new Color32(0xB9, 0xAE, 0x96, 0xFF);

        public static RouteChoiceView Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "RouteChoice");
            var v = rt.gameObject.AddComponent<RouteChoiceView>();
            v.root = rt;
            rt.gameObject.SetActive(false);
            return v;
        }

        sealed class Card
        {
            public RectTransform rt;
            public CanvasGroup g;
            public Vector2 home;
            public int index = -1;     // 선택지 번호 (잠긴 카드는 -1)
            public string route;
            public RectTransform glow;
        }

        public IEnumerator Pick(IList<ChoiceOption> options, GameState state, Func<string, int> affection, Action<int> done)
        {
            Ui.ClearChildren(root);
            root.gameObject.SetActive(true);
            Modal.OpenCount++;
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.07f, 0.88f);
            var tint = Ui.Fill(root, "Tint").gameObject.AddComponent<Image>();
            tint.color = Color.clear;
            tint.raycastTarget = false;

            // 제목
            var head = Ui.Rect(root, "Head", 0, 0, Ui.W, 64);
            var headG = head.gameObject.AddComponent<CanvasGroup>();
            var tag = Ui.Box(head, "Tag", Ui.W / 2f - 26, 14, 52, 14, Ui.Accent);
            Ui.Text(tag.transform, "T", 0, 0, 52, 14, "갈림길", Ui.LightText, TextAlignmentOptions.Center);
            Ui.Text(head, "Title", 0, 30, Ui.W, Ui.RowH, "누구의 것부터 찾을까", Ui.LightText, TextAlignmentOptions.Center);
            Ui.Text(head, "Sub", 0, 30 + Ui.RowH, Ui.W, Ui.RowH, "고른 사람의 이야기로 갈라진다. 다른 갈래는 처음 화면의 [갈림길부터]에서.", Ui.LightDim, TextAlignmentOptions.Center);

            // 카드: 하루·여름·가을·모두 순서. 원고에 없는 갈래(잠긴 진 루트)는 자물쇠 카드
            var byRoute = new Dictionary<string, ChoiceOption>();
            foreach (var o in options) if (o.IsRoute) byRoute[o.routeId] = o;
            var routes = new List<string>();
            foreach (var r in Order) if (byRoute.ContainsKey(r) || r == "true") routes.Add(r);
            foreach (var o in options) if (o.IsRoute && !routes.Contains(o.routeId)) routes.Add(o.routeId);

            float cw = 128, ch = 220, gap = 12;
            float total = routes.Count * cw + (routes.Count - 1) * gap;
            float x0 = Mathf.Round((Ui.W - total) / 2f), cy = 84;
            int picked = -1;
            var cards = new List<Card>();
            for (int i = 0; i < routes.Count; i++)
            {
                string r = routes[i];
                var card = new Card { route = r, home = new Vector2(x0 + i * (cw + gap), cy) };
                if (byRoute.TryGetValue(r, out var opt))
                {
                    card.index = opt.index;
                    BuildCard(card, opt.text, state, affection, cw, ch, () => picked = card.index);
                }
                else BuildLocked(card, cw, ch);
                cards.Add(card);
            }
            AudioDirector.Ui("open");

            // 들어오는 연출: 위에서 한 장씩 떨어져 살짝 튕긴다
            float start = Time.unscaledTime;
            while (picked < 0)
            {
                float ht = Instant ? 1f : Mathf.Clamp01((Time.unscaledTime - start) / 0.3f);
                headG.alpha = Mathf.Round(ht * 4f) / 4f;
                for (int i = 0; i < cards.Count; i++)
                {
                    var c = cards[i];
                    float age = Instant ? 10f : Time.unscaledTime - start - 0.15f - i * 0.09f;
                    float t = Mathf.Clamp01(age / 0.32f);
                    float s = 1.6f, u = t - 1f;
                    float e = u * u * ((s + 1) * u + s) + 1f;
                    float hover = c.glow != null && c.glow.gameObject.activeSelf ? 4f : 0f;
                    c.rt.anchoredPosition = new Vector2(c.home.x, -Mathf.Round(Mathf.LerpUnclamped(c.home.y - 40f, c.home.y - hover, e)));
                    c.g.alpha = age > 0 ? Mathf.Round(Mathf.Clamp01(t * 2f) * 4f) / 4f : 0f;
                }
                yield return null;
            }

            // 고른 카드는 가운데로 와서 커지고, 나머지는 떨어진다
            Card chosen = cards.Find(c => c.index == picked);
            foreach (var c in cards) c.g.blocksRaycasts = false;
            chosen.rt.SetAsLastSibling();
            var col = (Color)PeopleView.ParseColor(state.characters.Find(chosen.route)?.color ?? "#B2453A");
            AudioDirector.Ui("pop");
            var size = chosen.rt.sizeDelta;
            Vector2 from = chosen.rt.anchoredPosition + new Vector2(size.x / 2f, -size.y / 2f);
            chosen.rt.pivot = new Vector2(0.5f, 0.5f);
            chosen.rt.anchoredPosition = from;
            Vector2 to = new Vector2(Ui.W / 2f, -(cy + ch / 2f) + 6);
            if (!DialogueView.NoDelays)
            {
                for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.45f)
                {
                    float e = 1f - (1f - k) * (1f - k);
                    var p = Vector2.Lerp(from, to, e) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 10f);
                    chosen.rt.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
                    float sc = 1f + 0.12f * e;
                    chosen.rt.localScale = new Vector3(sc, sc, 1);
                    foreach (var c in cards)
                    {
                        if (c == chosen) continue;
                        c.rt.anchoredPosition = new Vector2(c.rt.anchoredPosition.x, -Mathf.Round(c.home.y + k * k * 160f));
                        c.g.alpha = Mathf.Round((1f - k) * 4f) / 4f;
                    }
                    headG.alpha = Mathf.Round((1f - k) * 4f) / 4f;
                    yield return null;
                }
                foreach (var c in cards) if (c != chosen) c.g.alpha = 0f;
                // 그 사람의 색으로 화면이 한 번 물든다
                AudioDirector.Ui("sparkle");
                var label = Ui.Text(root, "RouteName", 0, cy + ch + 14, Ui.W, Ui.RowH, "— " + RouteLabel(chosen.route, state) + " —", col, TextAlignmentOptions.Center);
                label.maxVisibleCharacters = 0;
                for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.5f)
                {
                    float a = k < 0.3f ? k / 0.3f : 1f - (k - 0.3f) / 0.7f;
                    tint.color = new Color(col.r, col.g, col.b, Mathf.Round(a * 0.35f * 8f) / 8f);
                    label.maxVisibleCharacters = Mathf.FloorToInt(k * 2f * 12f);
                    yield return null;
                }
                tint.color = Color.clear;
                label.maxVisibleCharacters = 99;
                yield return new WaitForSecondsRealtime(0.7f);
                var all = root.gameObject.AddComponent<CanvasGroup>();
                for (float k = 1f; k > 0f; k -= Time.unscaledDeltaTime / 0.3f)
                {
                    all.alpha = Mathf.Round(k * 4f) / 4f;
                    yield return null;
                }
                Destroy(all);
            }
            Modal.OpenCount--;
            root.gameObject.SetActive(false);
            Ui.ClearChildren(root);
            done(picked);
        }

        static readonly Dictionary<string, string> LostThing = new Dictionary<string, string>
        {
            { "haru", "하루가 잃어버린 말 한마디" }, { "yeoreum", "반장이 잃어버린 해바라기 머리핀" },
            { "gaeul", "선배가 잃어버린 지난겨울의 수첩" }, { "true", "세 사람이 잃어버린 것, 한꺼번에" },
        };

        /// <summary>
        /// 그 사람의 이야기로 들어가는 순간 (#routein:ID, 2026-12-01 두 번째). 고르는 화면이 아니라 알리는 화면이다.
        /// 그동안의 선택으로 돌아온 사람의 카드가 내려오고, 화면이 그 사람의 색으로 물들고, "— 하루의 이야기 —"가 적힌다.
        /// 누르거나 잠시 기다리면 넘어간다.
        /// </summary>
        public IEnumerator Announce(string route, GameState state, Func<string, int> affection)
        {
            Ui.ClearChildren(root);
            root.gameObject.SetActive(true);
            Modal.OpenCount++;
            bool skip = false;
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.03f, 0.07f, 0.85f);
            var btn = dim.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => skip = true);
            var tint = Ui.Fill(root, "Tint").gameObject.AddComponent<Image>();
            tint.color = Color.clear;
            tint.raycastTarget = false;
            var col = (Color)PeopleView.ParseColor(route == "true" ? "#B2453A" : state.characters.Find(route)?.color ?? "#B2453A");
            var head = Ui.Text(root, "Head", 0, 20, Ui.W, Ui.RowH, "지금까지의 선택으로 이야기가 갈라졌다", Ui.LightDim, TextAlignmentOptions.Center);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            // 이름은 카드 위에 둔다. 카드 아래는 대사창이라 겹친다
            float cw = 128, ch = 204, cardY = 60;
            var card = new Card { route = route, index = -2, home = new Vector2(Mathf.Round((Ui.W - cw) / 2f), cardY) };
            LostThing.TryGetValue(route, out var lost);
            BuildCard(card, lost ?? "", state, affection, cw, ch, () => { });
            // 알리는 화면이라 카드는 누르는 것이 아니다
            var cb = card.rt.GetComponent<Button>(); if (cb != null) Destroy(cb);
            var hh = card.rt.GetComponent<HoverHook>(); if (hh != null) Destroy(hh);
            card.rt.GetComponent<Image>().raycastTarget = false;
            var label = Ui.Text(root, "RouteName", 0, 38, Ui.W, Ui.RowH, "— " + RouteLabel(route, state) + " —", col, TextAlignmentOptions.Center);
            label.maxVisibleCharacters = 0;
            AudioDirector.Ui("open");
            float start = Time.unscaledTime;
            bool instant = Instant || DialogueView.NoDelays;
            // 카드가 위에서 내려와 살짝 튕긴다
            while (!instant)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - start) / 0.4f);
                float s = 1.6f, u = t - 1f;
                float e = u * u * ((s + 1) * u + s) + 1f;
                card.rt.anchoredPosition = new Vector2(card.home.x, -Mathf.Round(Mathf.LerpUnclamped(card.home.y - 60f, card.home.y, e)));
                card.g.alpha = Mathf.Round(Mathf.Clamp01(t * 2f) * 4f) / 4f;
                if (t >= 1f || skip) break;
                yield return null;
            }
            card.rt.anchoredPosition = new Vector2(card.home.x, -card.home.y);
            card.g.alpha = 1f;
            if (!instant)
            {
                AudioDirector.Ui("sparkle");
                for (float k = 0; k < 1f && !skip; k += Time.unscaledDeltaTime / 0.6f)
                {
                    float a = k < 0.3f ? k / 0.3f : 1f - (k - 0.3f) / 0.7f;
                    tint.color = new Color(col.r, col.g, col.b, Mathf.Round(a * 0.35f * 8f) / 8f);
                    label.maxVisibleCharacters = Mathf.FloorToInt(k * 2f * 12f);
                    yield return null;
                }
            }
            tint.color = Color.clear;
            label.maxVisibleCharacters = 99;
            if (!instant)
            {
                skip = false;
                float until = Time.unscaledTime + 2.2f;
                while (!skip && Time.unscaledTime < until) yield return null;
                var all = root.gameObject.AddComponent<CanvasGroup>();
                for (float k = 1f; k > 0f; k -= Time.unscaledDeltaTime / 0.3f)
                {
                    all.alpha = Mathf.Round(k * 4f) / 4f;
                    yield return null;
                }
                Destroy(all);
            }
            if (Instant) yield break;   // 미리보기는 띄운 채로 둔다
            Modal.OpenCount--;
            root.gameObject.SetActive(false);
            Ui.ClearChildren(root);
        }

        static string RouteLabel(string route, GameState state)
        {
            if (route == "true") return "세 사람 모두";
            var c = state.characters.Find(route);
            return (c != null && StageDirector.DisplayNames.TryGetValue(route, out var n) ? n : route) + "의 이야기";
        }

        void BuildCard(Card card, string text, GameState state, Func<string, int> affection, float cw, float ch, Action onPick)
        {
            var c = state.characters.Find(card.route);
            var col = (Color)PeopleView.ParseColor(c?.color ?? "#B2453A");
            var shadow = Ui.Box(root, "Choice" + card.index, card.home.x, card.home.y, cw, ch, new Color(0, 0, 0, 0.35f), true);
            card.rt = shadow.rectTransform;
            card.g = shadow.gameObject.AddComponent<CanvasGroup>();
            card.g.alpha = 0f;
            // 그림자 위에 종이 (오른쪽 아래로 2px 그림자)
            shadow.color = Color.clear;
            Ui.Box(card.rt, "Shadow", 2, 2, cw, ch, new Color(0, 0, 0, 0.35f));
            var glow = Ui.Box(card.rt, "Glow", -2, -2, cw + 4, ch + 4, col);
            card.glow = glow.rectTransform;
            glow.gameObject.SetActive(false);
            Ui.Box(card.rt, "Edge", 0, 0, cw, ch, Ui.Line);
            var paper = Ui.Box(card.rt, "Paper", 1, 1, cw - 2, ch - 2, Paper).rectTransform;
            Ui.Box(paper, "Band", 0, 0, cw - 2, 4, col);
            float pw = cw - 2;

            // 얼굴
            Ui.Box(paper, "PhotoEdge", 6, 10, pw - 12, 106, Ui.LineSoft);
            Ui.Box(paper, "PhotoFill", 7, 11, pw - 14, 104, new Color32(0xE6, 0xDB, 0xBF, 0xFF));
            if (card.route == "true")
            {
                float fw = Mathf.Floor((pw - 14) / 3f);
                string[] ids = { "haru", "yeoreum", "gaeul" };
                for (int i = 0; i < 3; i++) PeopleView.Portrait(paper, ids[i], 7 + i * fw, 11, fw, 104, Ui.Profile.characterScale, 0.42f);
            }
            else PeopleView.Portrait(paper, card.route, 7, 11, pw - 14, 104, Ui.Profile.characterScale, 0.42f);

            // 이름과 호감
            string nm = card.route == "true" ? "세 사람 모두" : (StageDirector.DisplayNames.TryGetValue(card.route, out var dn) ? dn : card.route);
            var name = Ui.Text(paper, "Name", 8, 120, pw - 16, Ui.RowH, nm, col, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            if (card.route != "true" && affection != null)
            {
                int aff = GameState.Hearts(affection(card.route));
                var full = Ui.UiSprite("pip_heart");
                var empty = Ui.UiSprite("pip_heart_empty");
                for (int i = 0; i < 5; i++)
                {
                    var hi = Ui.Box(paper, "Heart", pw - 8 - (5 - i) * 9, 120 + (Ui.RowH - 6) / 2f, 7, 6, Color.white);
                    hi.sprite = i < aff ? full : empty;
                }
            }
            Notebook.Rule(paper, 8, 120 + Ui.RowH + 1, pw - 16);
            // 잃어버린 것 (선택지 글)
            var body = Ui.Text(paper, "Lost", 8, 120 + Ui.RowH + 5, pw - 16, Ui.LineH * 3, text, Ui.TextColor);
            Ui.Paragraph(body);
            body.lineSpacing = 18f;
            // 아래: 이 갈래의 엔딩을 몇 개 봤는지
            int seen = 0, all = 0;
            if (RouteEndings.TryGetValue(card.route, out var ends)) foreach (var e in ends) { all++; if (state.meta.seenEndings.Contains(e)) seen++; }
            bool cleared = card.route != "true" && state.Cleared(card.route);
            if (cleared)
            {
                float sw = 52, sx = pw - sw - 8, sy = ch - 2 - Ui.RowH - 6;
                Ui.Text(paper, "Stamp", sx, sy, sw, Ui.RowH, "돌려줌", Ui.Accent, TextAlignmentOptions.Center);
                Ui.Box(paper, "ST", sx, sy, sw, 1, Ui.Accent); Ui.Box(paper, "SB", sx, sy + Ui.RowH - 1, sw, 1, Ui.Accent);
                Ui.Box(paper, "SL", sx, sy, 1, Ui.RowH, Ui.Accent); Ui.Box(paper, "SR", sx + sw - 1, sy, 1, Ui.RowH, Ui.Accent);
            }
            if (all > 0)
                Ui.Text(paper, "Seen", 8, ch - 2 - Ui.RowH - 6, 70, Ui.RowH, "엔딩 " + seen + "/" + all, Ui.TextDim, TextAlignmentOptions.MidlineLeft);

            // 누르기: 마우스를 올리면 카드가 들리고 그 사람의 색 테두리
            var btn = shadow.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            shadow.raycastTarget = true;
            shadow.gameObject.AddComponent<UiSound>().clickSound = "choose";
            var hook = shadow.gameObject.AddComponent<HoverHook>();
            hook.onHover = over => glow.gameObject.SetActive(over);
            btn.onClick.AddListener(() => onPick());
        }

        void BuildLocked(Card card, float cw, float ch)
        {
            var box = Ui.Box(root, "CardLocked", card.home.x, card.home.y, cw, ch, Color.clear);
            card.rt = box.rectTransform;
            card.g = box.gameObject.AddComponent<CanvasGroup>();
            card.g.alpha = 0f;
            Ui.Box(card.rt, "Shadow", 2, 2, cw, ch, new Color(0, 0, 0, 0.35f));
            Ui.Box(card.rt, "Edge", 0, 0, cw, ch, new Color32(0x6E, 0x64, 0x52, 0xFF));
            var paper = Ui.Box(card.rt, "Paper", 1, 1, cw - 2, ch - 2, LockedPaper).rectTransform;
            // 대각선 줄무늬 (봉인): 그림 한 장으로
            int tw = Mathf.RoundToInt(cw - 2), th = Mathf.RoundToInt(ch - 2);
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[tw * th];
            var line = new Color32(0xA8, 0x9C, 0x82, 0xFF);
            for (int yy = 0; yy < th; yy++)
                for (int xx = 0; xx < tw; xx++)
                    px[yy * tw + xx] = ((xx + yy) % 10 == 0 && (yy % 2 == 0)) ? line : LockedPaper;
            tex.SetPixels32(px);
            tex.Apply();
            var hatch = Ui.Rect(paper, "Hatch", 0, 0, tw, th).gameObject.AddComponent<RawImage>();
            hatch.texture = tex;
            hatch.raycastTarget = false;
            var lk = Ui.UiSprite("lock");
            float pw = cw - 2;
            if (lk != null)
            {
                var i = Ui.Box(paper, "Lock", Mathf.Round(pw / 2f - 7), 56, 14, 18, Color.white);
                i.sprite = lk;
            }
            Ui.Text(paper, "Q", 0, 86, pw, Ui.RowH, "？？？", new Color32(0x4A, 0x42, 0x36, 0xFF), TextAlignmentOptions.Center);
            var t = Ui.Text(paper, "Hint", 10, 112, pw - 20, Ui.LineH * 4, "세 사람의 것을 모두 끝까지 돌려주면 열린다.", new Color32(0x4A, 0x42, 0x36, 0xFF), TextAlignmentOptions.Top);
            Ui.Paragraph(t);
            t.lineSpacing = 18f;
        }
    }
}
