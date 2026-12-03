using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>단어장, 선반, 기록 창의 내용을 채운다.</summary>
    public static class Panels
    {
        /// <summary>단어장: 배운 단어와 뜻. 아직 모르는 칸은 "？？？"로 보인다.</summary>
        public static void ShowWordbook(ListPanel panel, GameState state)
        {
            int known = 0;
            foreach (var w in state.words.all) if (state.Knows(w.key)) known++;
            panel.Open("단어장  " + known + " / " + state.words.Count, "하루와 지내며 배운 말이 여기에 쌓인다.");
            foreach (var w in state.words.all)
            {
                if (state.Knows(w.key))
                {
                    var word = w;
                    Ui.ListButton(panel.Content, w.ja + "    " + w.ko,
                        () => panel.SetFooter(word.ja + " = " + word.ko + (string.IsNullOrEmpty(word.note) ? "" : "\n" + word.note)));
                }
                else
                {
                    var row = Ui.ListText(panel.Content, "？？？", Ui.TextDim);
                    row.margin = new Vector4(Ui.Pad, 3, 0, 3);
                }
            }
        }

        /// <summary>선반 보기: 가진 유실물을 살펴보고 사연을 읽는다 (docs/10 4-3절).</summary>
        public static void ShowShelf(ListPanel panel, GameState state, Action onChanged = null)
        {
            int fresh = 0;
            foreach (var id in state.inventory) if (!state.IsExamined(id)) fresh++;
            panel.Open("유실물 선반  " + state.inventory.Count + "개" + (fresh > 0 ? "   <color=#B2453A>● 새 물건 " + fresh + "</color>" : ""),
                state.inventory.Count == 0 ? "선반이 비어 있다." : fresh > 0 ? "빨간 점이 붙은 물건은 아직 살펴보지 않은 것이다. 눌러서 사연을 본다." : "");
            panel.RuledBackground();
            foreach (var id in state.inventory)
            {
                var item = state.items.Find(id);
                string itemId = id;
                string plain = item != null ? item.name : id;
                string label = state.IsExamined(id) ? plain : "<color=#E03A2E>●</color> " + plain + "   <color=#B2453A>새 물건</color>";
                TMPro.TextMeshProUGUI labelText = null;
                var row = Ui.ListButton(panel.Content, label, () =>
                {
                    state.Examine(itemId);
                    if (labelText != null) labelText.text = plain;   // 살펴본 물건은 빨간 점이 사라진다
                    panel.SetFooter(item != null ? item.story : "(사연이 아직 적혀 있지 않다)");
                    onChanged?.Invoke();
                });
                labelText = row.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            }
        }

        /// <summary>기록(백로그): 지나간 대사.</summary>
        public static void ShowBacklog(ListPanel panel, IList<string> lines)
        {
            panel.Open("기록", "");
            // 줄마다 옅은 회색 카드에 담아 구분한다. 대사(이름이 붙은 줄)는 왼쪽에 빨간 띠, 지문은 띠 없이 조금 더 옅게
            int n = 0;
            foreach (var line in lines)
            {
                bool spoken = line.StartsWith("<color=");
                var card = new GameObject("Entry", typeof(RectTransform)) { layer = Ui.UiLayer };
                card.transform.SetParent(panel.Content, false);
                var bg = card.AddComponent<Image>();
                bg.color = spoken ? new Color32(0xE8, 0xE1, 0xD0, 0xFF) : ((n % 2 == 0) ? new Color32(0xEE, 0xE8, 0xD9, 0xFF) : new Color32(0xEB, 0xE4, 0xD4, 0xFF));
                bg.raycastTarget = false;
                var lay = card.AddComponent<VerticalLayoutGroup>();
                lay.padding = new RectOffset(spoken ? 7 : 5, 5, 2, 3);
                lay.childControlWidth = true; lay.childControlHeight = true;
                lay.childForceExpandWidth = true; lay.childForceExpandHeight = false;
                if (spoken)
                {
                    var bar = Ui.Box(card.transform, "Bar", 0, 0, 2, 10, Ui.Accent);
                    bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                    var brt = bar.rectTransform;
                    brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(0, 1);
                    brt.offsetMin = new Vector2(0, 1); brt.offsetMax = new Vector2(2, -1);
                }
                var t = Ui.ListText(card.transform, line, spoken ? Ui.TextColor : (Color)new Color32(0x4A, 0x44, 0x52, 0xFF));
                t.margin = Vector4.zero;
                n++;
            }
            // 가장 최근 줄이 보이게 맨 아래로 내린다
            Canvas.ForceUpdateCanvases();
            var scroll = panel.Content.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 0f;
        }
    }
}
