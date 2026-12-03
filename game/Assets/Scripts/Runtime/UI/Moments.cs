using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 게임의 "순간"을 크게 보여 주는 연출 모음.
    ///  단어를 배움   → 종이 쪽지가 화면 위쪽에 톡 나타났다가 단어장 책갈피로 날아가 꽂힌다
    ///  물건을 돌려줌 → 꼬리표 카드가 가운데에 떨어지고 빨간 "반환" 도장이 쾅 찍힌다
    ///  물건이 들어옴 → 작은 꼬리표가 왼쪽 위에서 미끄러져 들어온다
    ///  장면 시작     → 왼쪽 위에 장소 꼬리표 자막
    ///  장 시작       → 검은 화면 위 장 제목 카드
    /// </summary>
    public sealed class Moments : MonoBehaviour
    {
        RectTransform root;
        Func<Vector2> bookmarkPoint;
        Action onWordArrived;
        readonly Queue<IEnumerator> queue = new Queue<IEnumerator>();
        bool playing;
        RectTransform caption;
        Coroutine captionCo;

        static readonly Color32 Paper = new Color32(0xF8, 0xF2, 0xDF, 0xFF);
        static readonly Color32 Edge = new Color32(0x8A, 0x76, 0x58, 0xFF);
        static readonly Color32 Stamp = new Color32(0xC0, 0x3A, 0x30, 0xFF);

        public static Moments Create(Transform screen, Func<Vector2> bookmarkPoint, Action onWordArrived)
        {
            var rt = Ui.Fill(screen, "Moments");
            var m = rt.gameObject.AddComponent<Moments>();
            m.root = rt;
            m.bookmarkPoint = bookmarkPoint;
            m.onWordArrived = onWordArrived;
            return m;
        }

        Func<Vector2> shelfPoint;
        Action onShelfArrived;
        /// <summary>새 물건 꼬리표가 날아갈 곳 (메뉴의 선반 단추)과 도착했을 때 할 일.</summary>
        public void SetShelfTarget(Func<Vector2> point, Action arrived) { shelfPoint = point; onShelfArrived = arrived; }

        public static bool Fast;
        /// <summary>미리보기 캡처용: 움직임 없이 끝 모습에서 멈춘다.</summary>
        public static bool PreviewMode;

        /// <summary>미리보기: 장 제목 카드를 완성된 모습으로 띄워 둔다.</summary>
        public void PreviewChapter(string no, string season, string title, string bg)
        {
            PreviewMode = true;
            RunSync(Chapter(no, season, title, bg));
        }

        static void RunSync(IEnumerator e)
        {
            int guard = 0;
            while (e.MoveNext() && guard++ < 10000)
                if (e.Current is IEnumerator inner) RunSync(inner);
        }

        void Enqueue(IEnumerator e)
        {
            if (Fast || !Application.isPlaying) return;   // 에디터 미리보기에서는 코루틴이 돌지 않아 쪽지가 화면에 남는다
            queue.Enqueue(e);
            if (!playing) StartCoroutine(Pump());
        }

        IEnumerator Pump()
        {
            playing = true;
            while (queue.Count > 0) yield return queue.Dequeue();
            playing = false;
        }

        public void Clear()
        {
            StopAllCoroutines();
            queue.Clear();
            playing = false;
            Ui.ClearChildren(root);
            caption = null;
            gainPending = 0;
        }

        // ---------- 종이 조각 ----------
        RectTransform Slip(string name, float w, float h, Color32 fill, Color32 edge)
        {
            var shadow = Ui.Box(root, name, 0, 0, w + 2, h + 2, new Color(0, 0, 0, 0.3f));
            var rt = shadow.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            Ui.Box(rt, "Edge", 0, 0, w, h, edge);
            Ui.Box(rt, "Fill", 1, 1, w - 2, h - 2, fill);
            return rt;
        }

        static void Place(RectTransform rt, Vector2 topLeftPoint)
        {
            if (rt == null) return;   // 다음 연출이 먼저 지웠으면 그냥 둔다
            rt.anchoredPosition = new Vector2(Mathf.Round(topLeftPoint.x / 2f) * 2f, -Mathf.Round(topLeftPoint.y / 2f) * 2f);
        }

        // ---------- 단어 ----------
        public void Word(string ja, string ko) => Enqueue(WordRoutine(ja, ko));

        IEnumerator WordRoutine(string ja, string ko)
        {
            AudioDirector.Ui("sparkle");
            string s = "<color=#2F6FB0>" + ja + "</color>  " + ko;
            float w = Mathf.Max(90, (ja.Length + ko.Length) * Ui.F + 30), h = Ui.RowH + 6;
            var rt = Slip("WordSlip", w, h, Paper, Edge);
            var t = Ui.Text(rt, "Text", 0, 2, w, h - 4, s, Ui.TextColor, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Text(rt, "New", -8, -10, 40, Ui.LineH, "NEW", Stamp, TextAlignmentOptions.Left, Ui.F * 0.75f);
            var start = new Vector2(Ui.W * 0.5f, 52);
            // 톡 튀어 오르며 나타남
            yield return Tween(0.18f, k => { Place(rt, start + new Vector2(0, (1 - EaseOutBack(k)) * 14)); rt.localScale = Vector3.one; });
            yield return Wait(0.75f);
            // 책갈피로 날아가며 작아짐
            var end = bookmarkPoint();
            yield return Tween(0.32f, k =>
            {
                float e = k * k;
                var p = Vector2.Lerp(start, end, e) + new Vector2(0, -Mathf.Sin(k * Mathf.PI) * 24);
                Place(rt, p);
                float sc = Mathf.Lerp(1f, 0.25f, e);
                rt.localScale = new Vector3(sc, sc, 1);
            });
            Destroy(rt.gameObject);
            onWordArrived?.Invoke();
        }

        // ---------- 물건 돌려줌 ----------
        public void Returned(string itemName) => Enqueue(ReturnRoutine(itemName));

        IEnumerator ReturnRoutine(string itemName)
        {
            // 돌려준 물건의 꼬리표가 대사창 위에서 떠올라, 받는 사람 쪽으로 작아지며 날아가 빛 알갱이로 흩어진다
            float w = Mathf.Max(96, itemName.Length * Ui.F + 40), h = Ui.RowH + 8;
            var rt = Slip("ReturnTag", w, h, Paper, Edge);
            var tagSprite = Ui.UiSprite("tag");
            var fill = rt.Find("Fill")?.GetComponent<Image>();
            if (tagSprite != null && fill != null)
            {
                rt.Find("Edge").gameObject.SetActive(false);
                fill.rectTransform.anchoredPosition = new Vector2(0, 0);
                fill.rectTransform.sizeDelta = new Vector2(w, h);
                Ui.Slice(fill, tagSprite);
            }
            var name = Ui.Text(rt, "Name", 14, 3, w - 18, h - 6, itemName, Ui.TextColor, TextAlignmentOptions.Center);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            var head = Ui.Text(rt, "Head", 0, -Ui.LineH - 2, w, Ui.LineH, "돌려주었다", new Color32(0xFF, 0xF1, 0xC4, 0xFF), TextAlignmentOptions.Center);
            var from = new Vector2(Ui.W * 0.5f, DialogueView.PanelTop - 14);
            var mid = new Vector2(Ui.W * 0.5f, DialogueView.PanelTop - 56);
            var to = new Vector2(Ui.W * 0.5f, Ui.H * 0.3f);
            AudioDirector.Ui("return");
            yield return Tween(0.32f, k => { Place(rt, Vector2.Lerp(from, mid, EaseOut(k))); SetAlpha(rt, Mathf.Round(k * 4f) / 4f); });
            yield return Tween(0.6f, k => Place(rt, mid + new Vector2(0, Mathf.Sin(k * Mathf.PI * 2f) * 2f)));
            yield return Tween(0.32f, k =>
            {
                float e = k * k;
                Place(rt, Vector2.Lerp(mid, to, e));
                float sc = Mathf.Lerp(1f, 0.2f, e);
                rt.localScale = new Vector3(sc, sc, 1);
                SetAlpha(rt, 1f - Mathf.Round(k * 3f) / 4f);
            });
            Destroy(rt.gameObject);
            AudioDirector.Ui("sparkle");
            yield return Sparkles(to, 12);
        }

        static void SetAlpha(RectTransform rt, float a)
        {
            foreach (var g in rt.GetComponentsInChildren<Graphic>())
            {
                var c = g.color;
                c.a = g.name == "Shadow" || g is Image && g.rectTransform == rt ? Mathf.Min(0.3f, a * 0.3f) : a;
                g.color = c;
            }
        }

        /// <summary>작은 빛 알갱이가 사방으로 튀었다가 사라진다.</summary>
        IEnumerator Sparkles(Vector2 at, int count)
        {
            var bits = new List<(RectTransform rt, Vector2 v, Image img)>();
            var rng = new System.Random();
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                float sp = 30f + (float)rng.NextDouble() * 40f;
                var img = Ui.Box(root, "Spark", 0, 0, 2, 2, i % 3 == 0 ? (Color)Color.white : new Color32(0xFF, 0xE2, 0x7A, 0xFF));
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0, 1);
                bits.Add((img.rectTransform, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp, img));
            }
            yield return Tween(0.55f, k =>
            {
                foreach (var b in bits)
                {
                    Place(b.rt, at + b.v * EaseOut(k) * 0.9f + new Vector2(0, k * k * 10f));
                    var c = b.img.color; c.a = k < 0.5f ? 1f : Mathf.Round((1f - (k - 0.5f) * 2f) * 4f) / 4f; b.img.color = c;
                }
            });
            foreach (var b in bits) Destroy(b.rt.gameObject);
        }

        /// <summary>도장이 찍히는 순간 화면을 1px 흔든다 (Game이 StageDirector와 이어 준다).</summary>
        public Action ShakeOnce;

        // ---------- 호감 ----------
        /// <summary>선택지 뒤에 호감이 올랐을 때: 하트가 달린 쪽지가 왼쪽에서 들어온다 (2026-12-01, "선택에 따라 달라지는 걸 알아차리기 어렵다").</summary>
        public void Affection(string name, Color color) => Enqueue(AffectionRoutine(name, color));

        IEnumerator AffectionRoutine(string name, Color color)
        {
            AudioDirector.Ui("sparkle2");
            string hex = ColorUtility.ToHtmlStringRGB(color);
            string text = "<color=#" + hex + ">" + name + "</color>" + (HasBatchim(name) ? "과" : "와") + " 조금 가까워졌다";
            float w = Mathf.Max(120, (name.Length + 10) * Ui.F + 30), h = Ui.RowH + 4;
            var rt = Slip("AffTag", w, h, Paper, Edge);
            var heart = Ui.UiSprite("pip_heart");
            if (heart != null) { var hi = Ui.Box(rt, "Heart", 7, (h - 6) / 2f, 7, 6, Color.white); hi.sprite = heart; }
            var t = Ui.Text(rt, "Text", 18, 2, w - 22, h - 4, text, Ui.TextColor, TextAlignmentOptions.Left);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            float y = 40;
            yield return Tween(0.2f, k => Place(rt, new Vector2(Mathf.Lerp(-w, w / 2f + 8, EaseOut(k)), y)));
            // 하트가 한 번 콩 뛴다
            var hrt = rt.Find("Heart") as RectTransform;
            yield return Tween(0.3f, k => { if (hrt != null) { float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.6f; hrt.localScale = new Vector3(Mathf.Round(s * 2f) / 2f, Mathf.Round(s * 2f) / 2f, 1); } });
            yield return Wait(1.1f);
            yield return Tween(0.18f, k => Place(rt, new Vector2(Mathf.Lerp(w / 2f + 8, -w, k * k), y)));
            Destroy(rt.gameObject);
        }

        static bool HasBatchim(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            char c = s[s.Length - 1];
            return c >= 0xAC00 && c <= 0xD7A3 && (c - 0xAC00) % 28 != 0;
        }

        // ---------- 물건 들어옴 ----------
        /// <summary>
        /// 물건이 들어옴 (2026-12-01 두 번째로 키움, 사용자: "물건을 받으면 받았다는 피드백을 더"):
        /// 꼬리표가 화면 위쪽 가운데로 떨어져 튕기고, 빨간 "접수" 도장이 쾅 찍히고, 빛이 튄 뒤
        /// 작아지며 메뉴의 [선반] 단추로 날아가 꽂힌다. 단추가 톡 내려앉고 빨간 점이 켜진다.
        /// </summary>
        public void Gained(string itemName)
        {
            if (Fast || !Application.isPlaying) return;
            gainPending++;
            Enqueue(GainThenCount(itemName));
        }

        int gainPending;
        /// <summary>날아가는 중인(또는 줄 서 있는) 물건 꼬리표가 있는지. 선반의 빨간 점은 도착한 뒤에 켠다.</summary>
        public bool GainPending => gainPending > 0;

        IEnumerator GainThenCount(string itemName)
        {
            yield return GainRoutine(itemName);
            gainPending = Mathf.Max(0, gainPending - 1);
        }

        /// <summary>미리보기: 도장이 찍힌 순간의 꼬리표를 띄워 둔다.</summary>
        public void PreviewGained(string itemName)
        {
            var e = GainRoutine(itemName, true);
            int guard = 0;
            while (e.MoveNext() && guard++ < 10000) { }
        }

        IEnumerator GainRoutine(string itemName, bool stopAtStamp = false)
        {
            float w = Mathf.Max(132, itemName.Length * Ui.F + 64), h = 38;
            var rt = Slip("GainTag", w, h, Paper, Edge);
            var tagSprite = Ui.UiSprite("tag");
            var fill = rt.Find("Fill")?.GetComponent<Image>();
            if (tagSprite != null && fill != null)
            {
                rt.Find("Edge").gameObject.SetActive(false);
                fill.rectTransform.anchoredPosition = Vector2.zero;
                fill.rectTransform.sizeDelta = new Vector2(w, h);
                Ui.Slice(fill, tagSprite);
            }
            var head = Ui.Text(rt, "Head", 16, 3, w - 64, 14, "유실물 접수", new Color32(0x8A, 0x76, 0x58, 0xFF), TextAlignmentOptions.MidlineLeft);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            var name = Ui.Text(rt, "Name", 16, 18, w - 62, 16, itemName, Ui.TextColor, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            // 도장 (처음엔 숨김)
            var stamp = Ui.Rect(rt, "Stamp", w - 44, 9, 36, 20);
            Ui.Box(stamp, "T", 0, 0, 36, 1, Stamp); Ui.Box(stamp, "B", 0, 19, 36, 1, Stamp);
            Ui.Box(stamp, "L", 0, 0, 1, 20, Stamp); Ui.Box(stamp, "R", 35, 0, 1, 20, Stamp);
            Ui.Box(stamp, "L2", 2, 2, 1, 16, Stamp); Ui.Box(stamp, "R2", 33, 2, 1, 16, Stamp);
            var st = Ui.Text(stamp, "Text", 0, 0, 36, 20, "접수", Stamp, TextAlignmentOptions.Center);
            st.textWrappingMode = TextWrappingModes.NoWrap;
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.anchoredPosition += new Vector2(18, -10);
            stamp.gameObject.SetActive(false);
            var sub = Ui.Text(rt, "Sub", 0, h + 4, w, 14, "선반에 올렸다", new Color32(0xFF, 0xF1, 0xC4, 0xFF), TextAlignmentOptions.Center);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.gameObject.SetActive(false);

            var at = new Vector2(Ui.W * 0.5f, 62);
            if (stopAtStamp)
            {
                Place(rt, at);
                stamp.gameObject.SetActive(true);
                sub.gameObject.SetActive(true);
                yield break;
            }
            AudioDirector.Ui("page");
            // 위에서 떨어져 살짝 튕기며 멈춤
            yield return Tween(0.3f, k => { Place(rt, new Vector2(at.x, Mathf.LerpUnclamped(at.y - 50, at.y, EaseOutBack(k)))); SetAlpha(rt, Mathf.Round(Mathf.Clamp01(k * 2f) * 4f) / 4f); });
            yield return Wait(0.12f);
            // 쾅: 도장이 크게 내려와 찍히고 종이가 눌린다
            stamp.gameObject.SetActive(true);
            yield return Tween(0.12f, k => { float s = Mathf.Lerp(2.2f, 1f, k * k); stamp.localScale = new Vector3(s, s, 1); });
            AudioDirector.SeOnce("stamp");
            stamp.localScale = Vector3.one;
            yield return Tween(0.1f, k => Place(rt, at + new Vector2(0, Mathf.Round(Mathf.Sin(k * Mathf.PI) * 2f))));
            sub.gameObject.SetActive(true);
            StartCoroutine(Sparkles(at + new Vector2(w / 2f - 26, 0), 10));
            yield return Wait(0.75f);
            sub.gameObject.SetActive(false);
            // 선반 단추로 날아간다 (포물선, 작아지면서)
            var to = shelfPoint != null ? shelfPoint() : new Vector2(Ui.W - 40, 10);
            AudioDirector.Ui("whoosh");
            yield return Tween(0.42f, k =>
            {
                float e = k * k;
                var p = Vector2.Lerp(at, to, e) + new Vector2(0, -Mathf.Sin(k * Mathf.PI) * 24f);
                Place(rt, p);
                float sc = Mathf.Lerp(1f, 0.15f, e);
                rt.localScale = new Vector3(sc, sc, 1);
            });
            Destroy(rt.gameObject);
            onShelfArrived?.Invoke();
            yield return Sparkles(to + new Vector2(0, 6), 6);
        }

        // ---------- 장소 자막 ----------
        public void Caption(string place, string time)
        {
            if (Fast || string.IsNullOrEmpty(place)) return;
            if (captionCo != null) StopCoroutine(captionCo);
            captionCo = StartCoroutine(CaptionRoutine(place, time));
        }

        IEnumerator CaptionRoutine(string place, string time)
        {
            if (caption != null) Destroy(caption.gameObject);
            string s = place + (string.IsNullOrEmpty(time) ? "" : "  <color=#8A7658>" + time + "</color>");
            float w = (place.Length + (time ?? "").Length) * Ui.F + 40, h = Ui.RowH + 4;
            var rt = Slip("Caption", w, h, Paper, Edge);
            caption = rt;
            Ui.Box(rt, "Stripe", 1, 1, 4, h - 2, new Color32(0xB2, 0x45, 0x3A, 0xFF));
            var t = Ui.Text(rt, "Text", 12, 2, w - 16, h - 4, s, Ui.TextColor, TextAlignmentOptions.Left);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            float y = 16, x1 = w / 2f + 6, x0 = -w;
            yield return Wait(0.35f);
            yield return Tween(0.24f, k => Place(rt, new Vector2(Mathf.Lerp(x0, x1, EaseOutBack(k)), y)));
            yield return Wait(2.2f);
            yield return Tween(0.2f, k => Place(rt, new Vector2(Mathf.Lerp(x1, x0, k * k), y)));
            if (rt != null) Destroy(rt.gameObject);
            if (caption == rt) caption = null;
            captionCo = null;
        }

        // ---------- 장 제목 ----------
        /// <summary>
        /// 장 제목 (2026-11-30 다시 만듦). 그 장의 첫 배경이 어둡게 깔려 천천히 다가오고, 계절 입자가 흩날린다.
        /// 종이 띠가 미끄러져 들어와 빨간 "N장" 도장이 쾅 찍히고, 제목이 한 글자씩 써지고, 밑줄이 그어진다.
        /// 누르면 바로 다음으로.
        /// </summary>
        public IEnumerator Chapter(string no, string season, string title, string bgId = null)
        {
            if (Fast || DialogueView.NoDelays) yield break;
            skipRequested = false;
            var rootImg = Ui.Fill(root, "ChapterCard").gameObject.AddComponent<Image>();
            rootImg.color = new Color(0.02f, 0.02f, 0.04f, 1f);
            rootImg.raycastTarget = true;
            var btn = rootImg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => skipRequested = true);
            var card = rootImg.rectTransform;

            // 1) 배경: 그 장의 첫 장소, 어둡게, 천천히 다가옴
            Image bg = null;
            var sp = string.IsNullOrEmpty(bgId) ? null : Resources.Load<Sprite>("Art/bg/" + bgId);
            if (sp != null)
            {
                bg = Ui.Box(card, "Bg", 0, 0, Ui.W, Ui.H, new Color(0.32f, 0.3f, 0.34f, 0f));
                bg.sprite = sp;
                bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                bg.rectTransform.anchoredPosition = new Vector2(Ui.W / 2f, -Ui.H / 2f);
            }
            var vignette = Ui.Box(card, "Shade", 0, Ui.H * 0.34f, Ui.W, Ui.H * 0.32f, new Color(0, 0, 0, 0.0f));

            // 2) 계절 입자
            var parts = SeasonParticles(card, season);

            // 3) 종이 띠
            float bandH = 78, bandY = Mathf.Round(Ui.H / 2f - bandH / 2f - 6);
            var band = Ui.Box(card, "Band", 0, bandY, Ui.W, bandH, new Color32(0xF4, 0xED, 0xD9, 0xF4)).rectTransform;
            Ui.Box(band, "EdgeT", 0, 0, Ui.W, 1, new Color32(0x8A, 0x76, 0x58, 0xFF));
            Ui.Box(band, "EdgeB", 0, bandH - 1, Ui.W, 1, new Color32(0x8A, 0x76, 0x58, 0xFF));
            Ui.Box(band, "Shadow", 0, bandH, Ui.W, 3, new Color(0, 0, 0, 0.35f));
            for (float x = 0; x < Ui.W; x += 6) Ui.Box(band, "Rule", x, bandH - 14, 3, 1, new Color32(0xDC, 0xCF, 0xB0, 0xFF));
            // 도장(52) + 틈(14) + 제목 묶음을 화면 가운데에 둔다
            float titleW = Mathf.Max(Ui.F * 2 * title.Length, Ui.F * 7);
            float left = Mathf.Round((Ui.W - (52 + 14 + titleW)) / 2f);
            float cx = left + 150;   // 아래 좌표들은 cx - 150(도장), cx - 86(제목) 기준
            // 도장
            // 인장: 기울어진 동그란 도장 그림 (art/ui/make_stamps.py). 없으면 네모 도장으로
            var red = new Color32(0xC0, 0x3A, 0x30, 0xFF);
            var stampImg = Ui.Box(band, "Stamp", cx - 150, 13, 52, 52, Color.white);
            var stamp = stampImg.rectTransform;
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.anchoredPosition += new Vector2(26, -26);
            var stampSprite = Ui.UiSprite("stamp_" + no);
            if (stampSprite != null) stampImg.sprite = stampSprite;
            else
            {
                stampImg.color = Color.clear;
                Ui.Box(stamp, "T", 0, 0, 52, 2, red); Ui.Box(stamp, "B", 0, 50, 52, 2, red);
                Ui.Box(stamp, "L", 0, 0, 2, 52, red); Ui.Box(stamp, "R", 50, 0, 2, 52, red);
                Ui.Text(stamp, "No", 0, 4, 52, Ui.F * 2 + 4, no, red, TextAlignmentOptions.Center, Ui.F * 2);
            }
            stamp.gameObject.SetActive(false);
            // 계절·달
            string month = season == "봄" ? "3월" : season == "여름" ? "7월" : season == "가을" ? "9월" : season == "겨울" ? "12월" : "";
            var head = Ui.Text(band, "Season", cx - 86, 12, 240, Ui.LineH, season + (month != "" ? "  ·  " + month : ""), new Color32(0x9A, 0x7A, 0x50, 0xFF), TextAlignmentOptions.Left);
            head.alpha = 0f;
            // 제목 (한 글자씩)
            var big = Ui.Text(band, "Title", cx - 86, 30, 260, Ui.F * 2 + 6, title, new Color32(0x2E, 0x2A, 0x38, 0xFF), TextAlignmentOptions.Left, Ui.F * 2);
            big.maxVisibleCharacters = 0;
            var line = Ui.Box(band, "Underline", cx - 86, 62, 0, 2, red).rectTransform;

            AudioDirector.Ui("chapter");
            // 배경이 떠오르고, 띠가 왼쪽에서 들어온다
            yield return Tween(0.5f, k =>
            {
                if (bg != null) bg.color = new Color(0.32f, 0.3f, 0.34f, k);
                vignette.color = new Color(0, 0, 0, 0.35f * k);
                band.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(-Ui.W, 0, EaseOut(Mathf.Clamp01(k * 1.4f))) / 2f) * 2f, -bandY);
            });
            // 도장 쾅
            stamp.gameObject.SetActive(true);
            yield return Tween(0.12f, k => { float sc = Mathf.Lerp(1.8f, 1f, k); stamp.localScale = new Vector3(sc, sc, 1); });
            AudioDirector.Instance?.PlaySe("stamp");
            ShakeOnce?.Invoke();
            yield return Tween(0.25f, k => head.alpha = Mathf.Round(k * 4) / 4f);
            // 손글씨처럼 한 글자씩
            big.ForceMeshUpdate();
            int total = big.textInfo.characterCount;
            for (int i = 1; i <= total && !skipRequested; i++)
            {
                big.maxVisibleCharacters = i;
                if (!char.IsWhiteSpace(big.textInfo.characterInfo[i - 1].character)) AudioDirector.Ui("pen");
                yield return Wait(0.11f);
            }
            big.maxVisibleCharacters = 9999;
            float lw = Mathf.Max(60, big.preferredWidth + 6);
            yield return Tween(0.3f, k => line.sizeDelta = new Vector2(Mathf.Round(lw * EaseOut(k)), 2));
            // 머무름 (입자와 배경은 계속 움직인다)
            float hold = 1.4f, t0 = Time.unscaledTime;
            if (PreviewMode) yield break;   // 미리보기: 띠가 걸린 채로 멈춤
            while (Time.unscaledTime - t0 < hold && !skipRequested)
            {
                float z = 1f + 0.04f * (Time.unscaledTime - t0) / hold;
                if (bg != null) bg.rectTransform.localScale = new Vector3(z, z, 1);
                yield return null;
            }
            // 띠가 오른쪽으로 빠지고 배경이 어두워진다
            yield return Tween(0.4f, k =>
            {
                band.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(0, Ui.W, k * k) / 2f) * 2f, -bandY);
                if (bg != null) bg.color = new Color(0.32f, 0.3f, 0.34f, 1f - k);
                foreach (var pp in parts) { var c = pp.img.color; c.a = Mathf.Min(c.a, 1f - k); pp.img.color = c; }
            });
            Destroy(card.gameObject);
        }

        bool skipRequested;

        sealed class Part { public Image img; public Vector2 pos, vel; public float phase; }

        /// <summary>계절 입자: 봄 꽃잎, 여름 반딧불, 가을 낙엽, 겨울 눈. 카드가 사라질 때까지 움직인다.</summary>
        List<Part> SeasonParticles(RectTransform parent, string season)
        {
            var list = new List<Part>();
            var rng = new System.Random(season.GetHashCode());
            int n = season == "여름" ? 22 : 34;
            for (int i = 0; i < n; i++)
            {
                Color c; float w = 2, h = 2;
                switch (season)
                {
                    case "봄": c = i % 3 == 0 ? new Color(1f, 0.92f, 0.95f) : new Color(1f, 0.74f, 0.84f); w = 3; break;
                    case "여름": c = new Color(0.92f, 1f, 0.55f, 0.9f); break;
                    case "가을": c = i % 2 == 0 ? new Color(0.92f, 0.52f, 0.22f) : new Color(0.8f, 0.3f, 0.2f); w = 3; h = 2; break;
                    default: c = Color.white; w = h = i % 4 == 0 ? 3 : 2; break;
                }
                var img = Ui.Box(parent, "P", 0, 0, w, h, c);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0, 1);
                var part = new Part
                {
                    img = img,
                    pos = new Vector2((float)rng.NextDouble() * Ui.W, (float)rng.NextDouble() * Ui.H),
                    phase = (float)rng.NextDouble() * 10f,
                    vel = season == "여름" ? new Vector2((float)rng.NextDouble() * 6 - 3, (float)rng.NextDouble() * 6 - 3)
                        : season == "겨울" ? new Vector2((float)rng.NextDouble() * 6 - 3, 12 + (float)rng.NextDouble() * 14)
                        : new Vector2(10 + (float)rng.NextDouble() * 16, 14 + (float)rng.NextDouble() * 16),
                };
                list.Add(part);
            }
            StartCoroutine(MoveParticles(list, season));
            return list;
        }

        IEnumerator MoveParticles(List<Part> list, string season)
        {
            while (list.Count > 0 && list[0].img != null)
            {
                float dt = Time.unscaledDeltaTime;
                foreach (var p in list)
                {
                    if (p.img == null) yield break;
                    p.phase += dt;
                    var v = p.vel;
                    if (season != "여름") v.x += Mathf.Sin(p.phase * 2f) * 10f;
                    else v += new Vector2(Mathf.Sin(p.phase * 0.9f), Mathf.Cos(p.phase * 0.7f)) * 6f;
                    p.pos += v * dt;
                    if (p.pos.y > Ui.H + 6) p.pos.y = -6;
                    if (p.pos.x > Ui.W + 6) p.pos.x = -6;
                    if (p.pos.x < -6) p.pos.x = Ui.W + 6;
                    if (p.pos.y < -6) p.pos.y = Ui.H + 6;
                    p.img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.pos.x), -Mathf.Round(p.pos.y));
                    if (season == "여름") { var c = p.img.color; c.a = 0.3f + 0.7f * Mathf.Abs(Mathf.Sin(p.phase * 1.7f)); p.img.color = c; }
                }
                yield return null;
            }
        }

        // ---------- 도우미 ----------
        static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
        static float EaseOutBack(float t) { const float s = 1.6f; t -= 1f; return t * t * ((s + 1) * t + s) + 1f; }
        static IEnumerator Wait(float s) { if (PreviewMode) yield break; yield return new WaitForSecondsRealtime(s); }

        static IEnumerator Tween(float seconds, Action<float> step)
        {
            if (PreviewMode) { step(1f); yield break; }
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }

        // ---------- 장소 이름 ----------
        static readonly Dictionary<string, string> Places = new Dictionary<string, string>
        {
            { "lostfound", "구관 1층 · 유실물 보관함" }, { "classroom", "2학년 2반 교실" }, { "library", "신관 1층 · 도서실" },
            { "oldbuilding", "구관" }, { "newbuilding", "신관 복도" }, { "teachers", "교무실" }, { "staffroom", "교무실" },
            { "track", "운동장 트랙" }, { "stand", "운동장 스탠드" }, { "ground", "운동장" }, { "festival", "자매축제" },
            { "gym", "체육관" }, { "hospital", "시립병원" }, { "snackbar", "할머니네 분식집" }, { "market", "시장 골목" },
            { "street", "동네 골목" }, { "bus", "버스" }, { "train", "기차" }, { "station", "기차역" },
            { "breakwater", "방파제" }, { "airplane", "비행기" }, { "school", "교문" }, { "snow", "눈 내린 운동장" },
            { "storage", "구관 2층 창고" }, { "night", "밤하늘" },
        };
        static readonly Dictionary<string, string> Sub = new Dictionary<string, string>
        {
            { "oldbuilding_stairs", "구관 · 계단" }, { "oldbuilding_hall", "구관 복도" }, { "oldbuilding_2f", "구관 2층 복도" },
            { "oldbuilding_back", "구관 뒤편" }, { "oldbuilding_entrance", "구관 현관" }, { "oldbuilding_locked", "구관 현관" },
            { "library_prep", "도서실 준비실" }, { "hospital_room", "시립병원 · 병실" }, { "hospital_hall", "시립병원 · 5층 복도" },
            { "hospital_lobby", "시립병원 · 로비" }, { "hospital_ceiling", "" }, { "station_japan", "일본 · 시골 역" },
            { "lostfound_new", "신관 · 유실물 보관함" }, { "bus_stop", "버스 정류장" }, { "festival_stage", "자매축제 · 무대" },
            { "snackbar_alley", "분식집 뒷골목" }, { "night_sky", "" },
        };
        static readonly Dictionary<string, string> Times = new Dictionary<string, string>
        {
            { "evening", "방과 후" }, { "morning", "아침" }, { "night", "밤" }, { "rain", "비" }, { "winter", "겨울" },
            { "spring", "봄" }, { "sunset", "해 질 녘" }, { "dawn", "새벽" }, { "day", "낮" }, { "blackout", "정전" },
        };

        /// <summary>배경 ID → (장소, 시간). 모르는 것이면 빈 문자열.</summary>
        public static (string place, string time) Describe(string bg)
        {
            if (string.IsNullOrEmpty(bg) || bg == "black" || bg == "white" || bg == "title") return ("", "");
            string place = null;
            foreach (var kv in Sub) if (bg.StartsWith(kv.Key)) { place = kv.Value; break; }
            if (place == null)
            {
                string head = bg.Split('_')[0];
                Places.TryGetValue(head, out place);
            }
            string time = "";
            foreach (var kv in Times) if (bg.EndsWith("_" + kv.Key)) { time = kv.Value; break; }
            return (place ?? "", time);
        }
    }
}
