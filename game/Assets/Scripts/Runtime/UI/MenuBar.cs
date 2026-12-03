using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 메뉴: 화면 오른쪽 위 가장자리에 매달린 작은 종이 탭들. 마우스를 올리면 노란 종이로 바뀐다.
    /// </summary>
    public sealed class MenuBar : MonoBehaviour
    {
        RectTransform root;
        readonly Dictionary<string, Button> buttons = new Dictionary<string, Button>();
        float nextRight;

        public static MenuBar Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "Menu");
            var view = rt.gameObject.AddComponent<MenuBar>();
            view.root = rt;
            view.nextRight = Ui.W - Ui.Margin;
            return view;
        }

        /// <summary>오른쪽부터 차례로 놓인다.</summary>
        public void Add(string id, string label, Action onClick)
        {
            var iconSprite = Ui.UiSprite("icon_" + id);
            int iconW = iconSprite != null ? 12 : 0;
            float w = Mathf.Round(label.Length * Ui.F + Ui.F * 0.8f + iconW), h = Ui.RowH + 1;
            float x = nextRight - w;
            nextRight = x - 2;

            // 화면 윗변에 매달린다 (대사창 위에 앉는 보리를 가리지 않게)
            var hit = Ui.Box(root, id, x, 0, w, h, Ui.Panel, true);
            var btn = hit.gameObject.AddComponent<Button>();
            if (iconSprite != null)
            {
                var icon = Ui.Box(hit.transform, "Icon", 5, Mathf.Round((h - 3 - 9) / 2f), 9, 9, Color.white);
                icon.sprite = iconSprite;
            }
            var text = Ui.Text(hit.transform, "Label", iconW, 0, w - 1 - iconW, h - 3, label, Ui.TextDim, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var tab = Ui.UiSprite("tab");
            if (tab != null)
            {
                Ui.Slice(hit, tab);
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState { highlightedSprite = Ui.UiSprite("tab_hover"), pressedSprite = Ui.UiSprite("tab_hover"), selectedSprite = tab, disabledSprite = tab };
            }
            btn.targetGraphic = hit;
            btn.gameObject.AddComponent<UiSound>();
            var colors = btn.colors;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.6f);
            colors.fadeDuration = 0.05f;
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            buttons[id] = btn;
        }

        public void SetEnabled(string id, bool enabled)
        {
            if (buttons.TryGetValue(id, out var b)) b.interactable = enabled;
        }

        public void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        // ---------- 새 물건 표시 (2026-12-01 두 번째, 사용자: "새 물건이 있으면 선반 버튼에 빨간 점, 다 확인하면 없어지게") ----------
        readonly Dictionary<string, RectTransform> badges = new Dictionary<string, RectTransform>();

        /// <summary>단추 오른쪽 위의 빨간 점. 켜져 있는 동안 가끔 톡 튄다.</summary>
        public void SetBadge(string id, bool on)
        {
            if (!buttons.TryGetValue(id, out var b)) return;
            if (!badges.TryGetValue(id, out var dot) || dot == null)
            {
                if (!on) return;
                var tab = (RectTransform)b.transform;
                // 단추 오른쪽 모서리에 걸친 8px 점 (글자를 가리지 않게 반쯤 바깥으로)
                var edge = Ui.Box(tab, "Badge", tab.sizeDelta.x - 5, 2, 8, 8, new Color32(0x7A, 0x1E, 0x18, 0xFF));
                Ui.Box(edge.transform, "Fill", 1, 1, 6, 6, new Color32(0xE0, 0x3A, 0x2E, 0xFF));
                Ui.Box(edge.transform, "Shine", 2, 2, 2, 1, new Color(1, 1, 1, 0.85f));
                dot = edge.rectTransform;
                badges[id] = dot;
            }
            if (dot.gameObject.activeSelf != on) dot.gameObject.SetActive(on);
            if (on)
            {
                float t = Time.unscaledTime % 1.2f;
                dot.anchoredPosition = new Vector2(dot.anchoredPosition.x, t < 0.12f ? -1 : -2);
            }
        }

        public bool BadgeOn(string id) => badges.TryGetValue(id, out var d) && d != null && d.gameObject.activeSelf;

        /// <summary>단추의 가운데 (화면 왼쪽 위 기준, y는 아래로). 물건 꼬리표가 날아갈 곳.</summary>
        public Vector2 PointOf(string id)
        {
            if (!buttons.TryGetValue(id, out var b)) return new Vector2(Ui.W - 40, 10);
            var rt = (RectTransform)b.transform;
            return new Vector2(rt.anchoredPosition.x + rt.sizeDelta.x / 2f, -rt.anchoredPosition.y + rt.sizeDelta.y / 2f);
        }

        /// <summary>물건이 도착했을 때 단추가 톡 내려왔다가 올라간다.</summary>
        public void Bounce(string id)
        {
            if (!buttons.TryGetValue(id, out var b) || !isActiveAndEnabled) return;
            StartCoroutine(BounceRoutine((RectTransform)b.transform));
        }

        System.Collections.IEnumerator BounceRoutine(RectTransform rt)
        {
            var home = rt.anchoredPosition;
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.3f;
                rt.anchoredPosition = home + new Vector2(0, -Mathf.Round(Mathf.Sin(k * Mathf.PI) * 3f));
                yield return null;
            }
            rt.anchoredPosition = home;
        }
    }
}
