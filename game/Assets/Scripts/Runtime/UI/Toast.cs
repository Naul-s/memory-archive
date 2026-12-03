using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>화면 왼쪽 위에 잠깐 뜨는 알림 ("단어를 배웠다", "저장했다").</summary>
    public sealed class Toast : MonoBehaviour
    {
        TextMeshProUGUI text;
        Image box;
        float until;

        public static Toast Create(Transform screen)
        {
            float w = Mathf.Round(Ui.W * 0.5f), h = Ui.RowH;
            var img = Ui.Box(screen, "Toast", Ui.Margin, Ui.Margin / 2f, w, h, Ui.Panel);
            var view = img.gameObject.AddComponent<Toast>();
            view.box = img;
            view.text = Ui.Text(img.transform, "Text", Ui.Pad, 0, w - Ui.Pad * 2, h, "", Ui.Accent, TextAlignmentOptions.MidlineLeft);
            view.text.textWrappingMode = TextWrappingModes.NoWrap;
            img.gameObject.SetActive(false);
            return view;
        }

        public void Show(string message, float seconds = 2.2f)
        {
            text.text = message;
            until = Time.unscaledTime + seconds;
            box.gameObject.SetActive(true);
        }

        public void Hide() => box.gameObject.SetActive(false);

        void Update()
        {
            if (Time.unscaledTime > until) box.gameObject.SetActive(false);
        }
    }
}
