using UnityEngine;

namespace PixelVN.UI
{
    /// <summary>
    /// 내부 해상도 480×270을 화면에 정수 배율로만 키운다 (1080p에서 4배).
    /// 배율이 딱 떨어지지 않는 창 크기에서는 남는 곳이 검은 띠가 된다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Canvas))]
    public sealed class PixelCanvasScaler : MonoBehaviour
    {
        [Tooltip("0이면 화면 크기에서 자동으로 구한다. 캡처용으로 고정할 때만 쓴다.")]
        public int forcedScale;

        Canvas canvas;
        int lastW, lastH, lastForced = -1;

        void OnEnable()
        {
            canvas = GetComponent<Canvas>();
            Apply();
        }

        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH || forcedScale != lastForced) Apply();
        }

        public void Apply()
        {
            if (canvas == null) canvas = GetComponent<Canvas>();
            lastW = Screen.width;
            lastH = Screen.height;
            lastForced = forcedScale;
            int scale = forcedScale > 0 ? forcedScale : Mathf.Max(1, Mathf.Min(Screen.width / Ui.W, Screen.height / Ui.H));
            canvas.scaleFactor = scale;
        }
    }
}
