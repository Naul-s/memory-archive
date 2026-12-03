using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 공책 장식 (2026-11-30). 창을 공책 한 장처럼 보이게 하는 작은 부품들.
    /// 그림은 art/ui/make_ui_paper.py 의 notebook()이 만든다 (nb_*.png).
    /// 좌표는 모두 내부 해상도, 부모의 왼쪽 위 기준.
    /// </summary>
    public static class Notebook
    {
        public static readonly Color32 RuleBlue = new Color32(0xBF, 0xCF, 0xDF, 0xFF);   // 공책 줄
        public static readonly Color32 MarginRed = new Color32(0xE2, 0xA8, 0x9C, 0xFF);  // 왼쪽 여백선
        public static readonly Color32 Marker = new Color32(0xFF, 0xE2, 0x6E, 0xE0);     // 형광펜
        const float CoilStep = 14f;

        static Image Sprite(Transform parent, string name, string sprite, float x, float y)
        {
            var sp = Ui.UiSprite(sprite);
            if (sp == null) return null;
            var img = Ui.Box(parent, name, x, y, sp.rect.width, sp.rect.height, Color.white);
            img.sprite = sp;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>창 윗변에 스프링 고리를 단다. 고리 위쪽 6px이 종이 밖으로 나온다.</summary>
        public static void Rings(Transform frame, float w)
        {
            int n = Mathf.Max(2, Mathf.FloorToInt((w - 24f) / CoilStep) + 1);
            float span = (n - 1) * CoilStep;
            float x0 = Mathf.Round((w - 3f - span) / 2f) - 4f;   // 오른쪽 3px은 밑장이라 빼고 가운데 맞춤
            for (int i = 0; i < n; i++) Sprite(frame, "Coil", "nb_coil", x0 + i * CoilStep, -6f);
        }

        /// <summary>가로 공책 줄.</summary>
        public static void Rule(Transform parent, float x, float y, float w) => Ui.Box(parent, "NbRule", x, y, w, 1, RuleBlue).raycastTarget = false;

        /// <summary>세로 빨간 여백선 (두 줄).</summary>
        public static void Margin(Transform parent, float x, float y, float h)
        {
            Ui.Box(parent, "NbMargin", x, y, 1, h, MarginRed).raycastTarget = false;
            Ui.Box(parent, "NbMargin2", x + 2, y, 1, h, MarginRed).raycastTarget = false;
        }

        /// <summary>손으로 그은 밑줄.</summary>
        public static void Underline(Transform parent, float x, float y, float w, Color color)
        {
            // 펜으로 그은 듯: 가운데쯤 한 번 내려갔다 끝에서 살짝 올라간다
            float a = Mathf.Round(w * 0.45f), b = Mathf.Round(w * 0.85f);
            Ui.Box(parent, "NbUnder", x, y, a, 1, color).raycastTarget = false;
            Ui.Box(parent, "NbUnder", x + a, y + 1, b - a, 1, color).raycastTarget = false;
            Ui.Box(parent, "NbUnder", x + b, y, w - b, 1, color).raycastTarget = false;
        }

        /// <summary>형광펜: 글자 뒤에 칠한 노란 띠, 양 끝은 들쭉날쭉.</summary>
        public static RectTransform Highlight(Transform parent, float x, float y, float w, float h)
        {
            var holder = Ui.Rect(parent, "NbMarker", x, y, w, h);
            Ui.Box(holder, "Body", 2, 0, w - 4, h, Marker).raycastTarget = false;
            Ui.Box(holder, "L", 0, 2, 2, h - 3, Marker).raycastTarget = false;
            Ui.Box(holder, "R", w - 2, 1, 2, h - 3, Marker).raycastTarget = false;
            return holder;
        }

        /// <summary>연필로 그은 점선 밑줄 (2px 긋고 1px 띄움, 가끔 1px 내려감).</summary>
        public static RectTransform PencilLine(Transform parent, float x, float y, float w)
        {
            var holder = Ui.Rect(parent, "NbPencil", x, y, w, 2);
            var lead = new Color32(0x7E, 0x7A, 0x8C, 0xFF);
            for (int i = 0, k = 0; i < w; i += 3, k++)
                Ui.Box(holder, "D", i, (k % 5 == 3) ? 1 : 0, Mathf.Min(2, w - i), 1, lead).raycastTarget = false;
            return holder;
        }

        public static Image Tape(Transform parent, float x, float y) => Sprite(parent, "Tape", "nb_tape", x, y);
        public static Image Box(Transform parent, float x, float y) => Sprite(parent, "CheckBox", "nb_box", x, y);
        public static Image Check(Transform parent, float x, float y) => Sprite(parent, "Check", "nb_check", x, y);

        /// <summary>포스트잇 (9조각). 돌려주는 것은 글을 붙일 자리.</summary>
        public static RectTransform PostIt(Transform parent, float x, float y, float w, float h)
        {
            var img = Ui.Box(parent, "PostIt", x, y, w, h, new Color32(0xFF, 0xF0, 0xA0, 0xFF));
            img.raycastTarget = false;
            var sp = Ui.UiSprite("nb_postit");
            if (sp != null) Ui.Slice(img, sp);
            return img.rectTransform;
        }
    }

    /// <summary>마우스가 들어오고 나갈 때 알려 준다.</summary>
    public sealed class HoverHook : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action<bool> onHover;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => onHover?.Invoke(true);
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => onHover?.Invoke(false);
    }
}
