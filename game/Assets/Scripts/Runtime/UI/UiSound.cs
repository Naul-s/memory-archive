using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 단추에 붙는다: 마우스를 올리면 작은 소리와 함께 글자가 1px 오르고, 누르면 딸깍.
    /// 누를 수 없는 단추는 그림과 글자를 흐리게 한다(그림 바꾸기 방식은 비활성 색을 따로 칠하지 않으므로).
    /// </summary>
    public sealed class UiSound : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public string clickSound = "click";
        Selectable sel;
        Image img;
        TextMeshProUGUI label;
        Vector2 labelPos;
        bool hovered, lastInteractable = true;

        void Awake()
        {
            sel = GetComponent<Selectable>();
            img = GetComponent<Image>();
            label = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        // 글자 자리는 만든 쪽이 옮긴 뒤(다음 프레임)에 기억한다
        void Start()
        {
            if (label != null) labelPos = label.rectTransform.anchoredPosition;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (sel != null && !sel.interactable) return;
            hovered = true;
            AudioDirector.Ui("hover");
            if (label != null) label.rectTransform.anchoredPosition = labelPos + new Vector2(0, 1);
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovered = false;
            if (label != null) label.rectTransform.anchoredPosition = labelPos;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (sel != null && !sel.interactable) return;
            AudioDirector.Ui(clickSound);
        }

        void Update()
        {
            if (sel == null) return;
            bool on = sel.interactable;
            if (on == lastInteractable) return;
            lastInteractable = on;
            if (img != null && img.sprite != null) img.color = on ? Color.white : new Color(0.6f, 0.6f, 0.66f, 0.85f);
            if (label != null) label.alpha = on ? 1f : 0.45f;
            if (!on && hovered) OnPointerExit(null);
        }
    }
}
