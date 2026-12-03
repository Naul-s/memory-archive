using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 휠로 굴리면 한 번에 휙 내려가지 않고, 목표 자리까지 짧게 미끄러져 가는 스크롤 (2026-12-02, 사용자: "휠 드래그 했을 때 너무 휙휙 내려간다").
    /// 휠 한 칸 = 글 한 줄 반 정도. 끌기는 ScrollRect 그대로.
    /// </summary>
    public class SmoothScroll : ScrollRect
    {
        public float wheelStep = 18f;      // 휠 한 칸에 움직이는 거리 (화면 픽셀, 640×360 기준)
        public float glide = 14f;          // 따라가는 빠르기 (클수록 빨리 멈춤)
        float? target;

        public override void OnScroll(PointerEventData data)
        {
            if (!IsActive() || content == null || viewport == null) return;
            float over = content.rect.height - viewport.rect.height;
            if (!vertical || over <= 0f) { base.OnScroll(data); return; }
            float d = Mathf.Abs(data.scrollDelta.y) > Mathf.Abs(data.scrollDelta.x) ? data.scrollDelta.y : data.scrollDelta.x;
            float now = target ?? content.anchoredPosition.y;
            target = Mathf.Clamp(now - Mathf.Sign(d) * wheelStep * Mathf.Min(3f, Mathf.Abs(d)), 0f, over);
        }

        public override void OnBeginDrag(PointerEventData eventData) { target = null; base.OnBeginDrag(eventData); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (target == null || content == null) return;
            var p = content.anchoredPosition;
            float y = Mathf.Lerp(p.y, target.Value, 1f - Mathf.Exp(-glide * Time.unscaledDeltaTime));
            if (Mathf.Abs(y - target.Value) < 0.5f) { y = target.Value; target = null; }
            content.anchoredPosition = new Vector2(p.x, Mathf.Round(y));
            velocity = Vector2.zero;
        }
    }
}
