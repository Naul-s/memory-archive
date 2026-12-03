using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 일반 선택지. 종이 꼬리표가 오른쪽에서 하나씩 미끄러져 들어온다.
    /// 고르면 그 꼬리표가 통 튀어 오르고(2026-12-01, 도장 대신), 나머지는 아래로 떨어져 사라진다.
    /// 갈림길(#branch:누구)이 붙은 선택지는 위에 "갈림길" 띠가 붙고, 꼬리표마다 그 사람의 이름표가 달린다.
    /// 고른 쪽의 장면만 보게 된다는 걸 알리려는 것 (2026-12-01 두 번째, 사용자: "선택지에 따라 자연스럽게 분기가 나뉘어야").
    /// </summary>
    public sealed class ChoiceView : MonoBehaviour
    {
        RectTransform root;
        /// <summary>미리보기 캡처용: 떨어지는 연출 없이 제자리에.</summary>
        public static bool Instant;
        static readonly Color32 TagInk = new Color32(0x2A, 0x24, 0x38, 0xFF);

        public static ChoiceView Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "Choices");
            var view = rt.gameObject.AddComponent<ChoiceView>();
            view.root = rt;
            rt.gameObject.SetActive(false);
            return view;
        }

        static readonly Dictionary<string, string> BranchNames = new Dictionary<string, string>
        {
            { "haru", "하루" }, { "yeoreum", "반장" }, { "gaeul", "선배" }, { "true", "모두" },
        };

        static Color BranchColor(string id, GameState state)
        {
            if (id == "true") return Ui.Accent;
            var c = state?.characters?.Find(id);
            return c != null ? (Color)PeopleView.ParseColor(c.color) : (Color)Ui.Accent;
        }

        static readonly Color32 Ink = new Color32(0x8A, 0x7A, 0x62, 0xFF);

        /// <summary>
        /// 선택지 묶음 위에 붙는 갈림길 표시 (2026-12-02 확정, 사용자: 리본 그대로, Y자 그림은 빼고 옆 설명 띠의 높이를 리본과 맞추기).
        /// 끝이 V자로 파인 붉은 리본에 "갈림길", 같은 높이의 종이 띠에 설명, 띠 아래쪽 바느질 점선, 오른쪽 끝 압정.
        /// x, y, w는 첫 꼬리표의 자리.
        /// </summary>
        CanvasGroup BranchHead(float x, float y, float w)
        {
            const float bh = 22f;
            var head = Ui.Rect(root, "BranchHead", x, y - bh - 8, w, bh);
            var g = head.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            g.blocksRaycasts = false;
            var dark = new Color32(0x8E, 0x2E, 0x26, 0xFF);
            var light = new Color32(0xD9, 0x6A, 0x5C, 0xFF);
            // 설명 띠: 리본과 같은 높이
            Ui.Box(head, "Shadow", 2, 2, w, bh, new Color(0, 0, 0, 0.35f));
            Ui.Box(head, "Edge", 0, 0, w, bh, Ui.LineSoft);
            Ui.Box(head, "Paper", 1, 1, w - 2, bh - 2, Ui.Panel);
            for (float sx = 74; sx < w - 14; sx += 4) Ui.Box(head, "Stitch", sx, bh - 4, 2, 1, new Color32(0xC9, 0xB9, 0x96, 0xFF));
            // 리본: 띠 왼쪽 밖으로 조금 나와 아래로 접혀 들어간다
            float rx = -6, rw = 72;
            Ui.Box(head, "RibbonFold", rx, bh, 6, 3, dark);
            Ui.Box(head, "Ribbon", rx, 0, rw, bh, Ui.Accent);
            Ui.Box(head, "RibbonHi", rx, 0, rw, 1, light);
            Ui.Box(head, "RibbonLo", rx, bh - 1, rw, 1, dark);
            // 오른쪽 끝 V자 홈 (띠 종이색으로 파낸다)
            int half = Mathf.RoundToInt(bh / 2f);
            for (int i = 0; i < half; i++)
            {
                float d = Mathf.Round((half - i) * 0.5f);
                Ui.Box(head, "Notch", rx + rw - d, i, d, 1, Ui.Panel);
                Ui.Box(head, "Notch", rx + rw - d, bh - 1 - i, d, 1, Ui.Panel);
            }
            var tt = Ui.Text(head, "T", rx, 0, rw - 5, bh, "갈림길", Ui.LightText, TextAlignmentOptions.Center);
            tt.textWrappingMode = TextWrappingModes.NoWrap;
            var sub = Ui.Text(head, "Sub", 76, 0, w - 96, bh - 1, "고른 쪽의 장면만 보게 된다", Ink, TextAlignmentOptions.MidlineLeft);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            // 압정
            float py = Mathf.Round(bh / 2f) - 3;
            Ui.Box(head, "PinShadow", w - 11, py + 1, 6, 6, new Color(0, 0, 0, 0.25f));
            Ui.Box(head, "Pin", w - 12, py, 6, 6, Ui.Accent);
            Ui.Box(head, "PinHi", w - 11, py + 1, 2, 2, light);
            return g;
        }

        public IEnumerator Pick(IList<ChoiceOption> options, Action<int> done, GameState state = null)
        {
            bool branch = false;
            foreach (var o in options) if (o.IsBranch) branch = true;
            Ui.ClearChildren(root);
            root.gameObject.SetActive(true);
            Modal.OpenCount++;
            // 뒤의 화면을 살짝 어둡게 하고 클릭이 대사창으로 새지 않게 막는다
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, branch ? 0.45f : 0.3f);
            var tint = Ui.Fill(root, "Tint").gameObject.AddComponent<Image>();
            tint.color = Color.clear;
            tint.raycastTarget = false;

            float w = Mathf.Round(Ui.W * 0.52f), h = Ui.RowH + 8, gap = Mathf.Round(Ui.F * 0.5f);
            float total = options.Count * h + (options.Count - 1) * gap;
            float y = Mathf.Round((DialogueView.PanelTop - total) / 2f);   // 대사창 위 영역의 가운데
            float x = (Ui.W - w) / 2f;
            int picked = -1;
            var tag = Ui.UiSprite("tag");
            var tagHover = Ui.UiSprite("tag_hover");
            var rows = new List<(RectTransform rt, CanvasGroup g, float x)>();
            var targetsY = new List<float>();
            CanvasGroup headG = null;
            if (branch) headG = BranchHead(x, y, w);
            foreach (var opt in options)
            {
                int index = opt.index;
                var btn = Ui.Btn(root, "Choice" + index, x, y, w, h, opt.text, () => picked = index);
                btn.GetComponent<UiSound>().clickSound = "choose";
                if (tag != null)
                {
                    var img = (Image)btn.targetGraphic;
                    Ui.Slice(img, tag);
                    btn.spriteState = new SpriteState { highlightedSprite = tagHover, pressedSprite = tagHover, selectedSprite = tag, disabledSprite = tag };
                    var label = btn.GetComponentInChildren<TextMeshProUGUI>();
                    label.color = TagInk;
                    // 꼬리표 구멍 자리만큼 글을 오른쪽으로 민다
                    label.rectTransform.anchoredPosition += new Vector2(6, 0);
                    label.rectTransform.sizeDelta -= new Vector2(10, 0);
                }
                if (opt.IsBranch && BranchNames.TryGetValue(opt.branchId, out var who))
                {
                    // 오른쪽 끝에 그 사람의 이름표
                    var col = BranchColor(opt.branchId, state);
                    float cw = 34, ch = h - 8;
                    var chip = Ui.Box(btn.transform, "Who", w - cw - 6, 4, cw, ch, col);
                    var ct = Ui.Text(chip.transform, "T", 0, 0, cw, ch, who, Ui.LightText, TextAlignmentOptions.Center);
                    ct.textWrappingMode = TextWrappingModes.NoWrap;
                    var lb = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (lb != null && lb != ct) lb.rectTransform.sizeDelta -= new Vector2(cw + 6, 0);
                }
                var g = btn.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                targetsY.Add(y);
                rows.Add(((RectTransform)btn.transform, g, x));
                y += h + gap;
            }
            AudioDirector.Ui("open");

            // 들어오는 연출: 오른쪽에서 하나씩 미끄러져 들어와 살짝 지나쳤다가 제자리에
            float start = Time.unscaledTime;
            while (picked < 0)
            {
                if (headG != null) headG.alpha = Instant ? 1f : Mathf.Round(Mathf.Clamp01((Time.unscaledTime - start) / 0.2f) * 4f) / 4f;
                for (int i = 0; i < rows.Count; i++)
                {
                    float age = Instant ? 10f : Time.unscaledTime - start - i * 0.08f;
                    float t = Mathf.Clamp01(age / 0.28f);
                    float s = 1.5f, u = t - 1f;
                    float e = u * u * ((s + 1) * u + s) + 1f;           // 튕기며 멈춤
                    var r = rows[i];
                    float rx = Mathf.LerpUnclamped(r.x + 48f, r.x, e);
                    r.rt.anchoredPosition = new Vector2(Mathf.Round(rx / 2f) * 2f, -targetsY[i]);
                    r.g.alpha = age > 0 ? Mathf.Round(Mathf.Clamp01(t * 2f) * 4f) / 4f : 0f;
                }
                yield return null;
            }

            // 고른 꼬리표는 통 튀어 오르고(위로 솟으며 커졌다가 납작하게 내려앉음), 나머지는 떨어진다
            int chosenRow = 0;
            for (int i = 0; i < options.Count; i++) if (options[i].index == picked) chosenRow = i;
            var chosen = rows[chosenRow].rt;
            var chosenBtn = chosen.GetComponent<Button>();
            foreach (var r in rows) r.g.blocksRaycasts = false;          // 튀는 동안 다른 꼬리표를 못 누르게
            chosenBtn.transition = Selectable.Transition.None;
            if (tagHover != null) ((Image)chosenBtn.targetGraphic).sprite = tagHover;   // 고른 꼬리표는 밝은 채로
            // 가운데를 축으로 커지게: 피벗을 가운데로 옮기고 자리를 그만큼 보정
            var size = chosen.sizeDelta;
            var basePos = chosen.anchoredPosition + new Vector2(size.x / 2f, -size.y / 2f);
            chosen.pivot = new Vector2(0.5f, 0.5f);
            chosen.anchoredPosition = basePos;
            chosen.SetAsLastSibling();
            AudioDirector.Ui("pop");
            ChoiceOption pickedOpt = null;
            foreach (var o in options) if (o.index == picked) pickedOpt = o;
            Color flash = pickedOpt != null && pickedOpt.IsBranch && BranchNames.ContainsKey(pickedOpt.branchId) ? BranchColor(pickedOpt.branchId, state) : Color.clear;
            if (flash.a > 0) AudioDirector.Ui("sparkle");
            float t0 = Time.unscaledTime;
            const float popTime = 0.5f;
            while (Time.unscaledTime - t0 < popTime && !DialogueView.NoDelays)
            {
                float k = (Time.unscaledTime - t0) / popTime;
                // 0~0.35: 위로 튀며 세로로 늘어남, 0.35~0.55: 내려앉으며 납작, 이후 제자리
                float jump, sx, sy;
                if (k < 0.35f) { float u = k / 0.35f; jump = Mathf.Sin(u * Mathf.PI * 0.5f) * 7f; sx = 1f + 0.06f * u; sy = 1f + 0.12f * u; }
                else if (k < 0.55f) { float u = (k - 0.35f) / 0.2f; jump = Mathf.Cos(u * Mathf.PI * 0.5f) * 7f; sx = Mathf.Lerp(1.06f, 1.08f, u); sy = Mathf.Lerp(1.12f, 0.9f, u); }
                else { float u = (k - 0.55f) / 0.45f; float wob = Mathf.Sin(u * Mathf.PI * 2f) * (1f - u); jump = wob * 1.5f; sx = 1f + 0.08f * (1f - u) * Mathf.Cos(u * Mathf.PI * 1.5f); sy = 1f - 0.1f * (1f - u) * Mathf.Cos(u * Mathf.PI * 1.5f); }
                chosen.localScale = new Vector3(sx, sy, 1f);
                // 갈림길이면 고른 사람의 색으로 화면이 한 번 물든다
                if (flash.a > 0) tint.color = new Color(flash.r, flash.g, flash.b, Mathf.Round(Mathf.Sin(k * Mathf.PI) * 0.3f * 8f) / 8f);
                if (headG != null) headG.alpha = Mathf.Round((1f - k) * 4f) / 4f;
                chosen.anchoredPosition = basePos + new Vector2(0, Mathf.Round(jump));
                for (int i = 0; i < rows.Count; i++)
                {
                    if (i == chosenRow) continue;
                    var r = rows[i];
                    float fk = Mathf.Clamp01(k * 1.3f);
                    r.rt.anchoredPosition = new Vector2(r.rt.anchoredPosition.x, -Mathf.Round(targetsY[i] + fk * fk * 120f));
                    r.g.alpha = 1f - fk;
                }
                yield return null;
            }
            chosen.localScale = Vector3.one;
            chosen.anchoredPosition = basePos;
            if (!DialogueView.NoDelays) yield return new WaitForSecondsRealtime(0.12f);
            Modal.OpenCount--;
            root.gameObject.SetActive(false);
            Ui.ClearChildren(root);
            done(picked);
        }
    }
}
