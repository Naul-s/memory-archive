using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 타이틀 화면. 배경은 Art/bg/title(없으면 보관함 저녁), 위에 어두운 막과 제목.
    /// 2026-12-03: 게임 제목을 「추억 보관함」으로 바꿈(사용자). 「너에게 돌려줄 말」은 진엔딩·5장 이름으로 남는다.
    /// 2026-12-02: 타이틀 일러스트(세 사람이 왼쪽)에 맞춰 제목과 메뉴를 오른쪽 열로 옮기고, 오른쪽만 어둡게 한다.
    /// 열릴 때 검은 화면에서 밝아지고, 제목이 천천히 떠오른다. 완성판은 엔딩마다 선반에 변화가 생긴다 (docs/10 8절).
    /// </summary>
    public sealed class TitleView : MonoBehaviour
    {
        RectTransform root;
        CanvasGroup group;
        RectTransform logo;
        const float LogoAt = 0.03f;   // 꼬리표 로고(끈 포함 164px 높이)가 단추 위에 들어가게
        float logoX;
        float openedAt;
        Button continueButton, branchButton;
        readonly System.Collections.Generic.List<Button> buttons = new System.Collections.Generic.List<Button>();
        readonly System.Collections.Generic.Dictionary<Button, (Image img, Sprite on, Sprite off)> icons = new System.Collections.Generic.Dictionary<Button, (Image img, Sprite on, Sprite off)>();

        public static TitleView Create(Transform screen, Action onNew, Action onContinue, Action onBranch, Action onQuit)
        {
            var rt = Ui.Fill(screen, "Title");
            var view = rt.gameObject.AddComponent<TitleView>();
            view.root = rt;
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = Ui.Ink;
            var art = Resources.Load<Sprite>("Art/bg/title") ?? Resources.Load<Sprite>("Art/bg/lostfound_evening");
            if (art != null)
            {
                var pic = Ui.Box(rt, "Art", 0, 0, Ui.W, Ui.H, Color.white);
                pic.sprite = art;
                // 글이 읽히게 오른쪽 열만 어둡게: 왼쪽(인물)은 그대로, 가운데에서 오른쪽으로 갈수록 4단계로 짙어진다
                // 단계 경계가 세로 줄로 보이지 않게 부드럽게 (2026-12-02)
                var shadeTex = new Texture2D(8, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                float[] steps = { 0f, 0f, 0f, 0.02f, 0.16f, 0.32f, 0.46f, 0.54f };
                for (int i = 0; i < 8; i++) shadeTex.SetPixel(i, 0, new Color(0.04f, 0.05f, 0.09f, steps[i]));
                shadeTex.Apply();
                var shade = Ui.Rect(rt, "Shade", 0, 0, Ui.W, Ui.H).gameObject.AddComponent<RawImage>();
                shade.texture = shadeTex;
                shade.raycastTarget = false;
            }
            view.group = rt.gameObject.AddComponent<CanvasGroup>();

            // 오른쪽 열: 가로 가운데가 ColX
            float colW = Mathf.Round(Ui.W * 0.30f), colX = Ui.W - colW - Ui.Margin * 2;
            float logoY = Mathf.Round(Ui.H * LogoAt);
            view.logoX = colX;
            // 2026-12-03: 글자 제목 대신 픽셀 로고 그림(분실물 꼬리표, art/title/make_logo_tag.py). 밑의 문구 「구관 1층, 유실물 보관함」은 뺐다 (사용자)
            var logoArt = Ui.UiSprite("title_logo");
            if (logoArt != null)
            {
                int k = Mathf.Max(1, Ui.W / 640);   // 640 화면에서 1배 (게임 픽셀과 같은 격자), 960에서도 1배
                float lw = logoArt.rect.width * k, lh = logoArt.rect.height * k;
                view.logo = Ui.Rect(rt, "LogoBlock", colX, logoY, colW, lh);
                // 열 가운데에 두되 오른쪽 화면 끝을 넘지 않게
                float lx = Mathf.Min(Mathf.Round((colW - lw) / 2f), Ui.W - Ui.Margin - colX - lw);
                var img = Ui.Box(view.logo, "Logo", lx, 0, lw, lh, Color.white);
                img.sprite = logoArt;
            }
            else
            {
                view.logo = Ui.Rect(rt, "LogoBlock", colX, logoY, colW, Ui.F * 2 + 4);
                Ui.Text(view.logo, "LogoShadow", 1, 1, colW, Ui.F * 2 + 4, "추억 보관함", Ui.Ink, TextAlignmentOptions.Center, Ui.F * 2);
                Ui.Text(view.logo, "Logo", 0, 0, colW, Ui.F * 2 + 4, "추억 보관함", Ui.LightText, TextAlignmentOptions.Center, Ui.F * 2);
            }

            // 단추: 기차표 모양 (둥근 모서리 + 양끝 반원 홈 + 왼쪽 아이콘 칸, art/title/make_logo_tag.py)
            float w = Mathf.Round(Ui.F * 9.5f), h = Ui.RowH + 4, gap = 5;
            float x = Mathf.Round(colX + (colW - w) / 2f), y = Mathf.Round(Ui.H * 0.52f);
            view.AddButton(rt, "New", x, y, w, h, "처음부터", onNew, "new");
            view.continueButton = view.AddButton(rt, "Continue", x, y + h + gap, w, h, "이어서", onContinue, "continue");
            // 2장 끝의 갈림길까지 가 본 뒤에 켜진다. 엔딩을 본 뒤 다른 사람의 물건을 찾으러 갈 때 쓴다
            view.branchButton = view.AddButton(rt, "Branch", x, y + (h + gap) * 2, w, h, "갈림길부터", onBranch, "branch");
            view.AddButton(rt, "Quit", x, y + (h + gap) * 3, w, h, "끝내기", onQuit, "quit");
            view.Recolor();
            // 2026-12-03: 오른쪽 아래의 진행 수(단어·엔딩)는 뺐다 (사용자 요청). 엔딩 수는 흐름 지도와 엔딩 카드에서 본다
            return view;
        }

        public void Show(bool canContinue, bool canBranch)
        {
            root.gameObject.SetActive(true);
            openedAt = Time.unscaledTime;
            continueButton.interactable = canContinue;
            branchButton.interactable = canBranch;
            Recolor();
        }

        const int Stub = 13;   // 단추 왼쪽 아이콘 칸 너비 (그림과 맞춤)

        /// <summary>기차표 단추 + 왼쪽 칸 아이콘(Art/ui/title_icon_*). 글자는 아이콘 칸을 뺀 나머지의 가운데.</summary>
        Button AddButton(RectTransform parent, string name, float x, float y, float w, float h, string label, Action onClick, string icon)
        {
            var b = Ui.Btn(parent, name, x, y, w, h, label, onClick, "title_btn");
            var text = b.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.margin = new Vector4(Stub - 2, 0, 0, 0);
            var on = Ui.UiSprite("title_icon_" + icon);
            if (on != null)
            {
                var img = Ui.Box(b.transform, "Icon", 3, Mathf.Floor((h - 1 - 7) / 2f), 7, 7, Color.white);
                img.sprite = on;
                icons[b] = (img, on, Ui.UiSprite("title_icon_" + icon + "_off") ?? on);
            }
            buttons.Add(b);
            return b;
        }

        /// <summary>종이 위 글자는 남색 잉크, 못 누르는 단추는 흐린 회갈색 글자와 회색 아이콘.</summary>
        void Recolor()
        {
            foreach (var b in buttons)
            {
                var label = b.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = b.interactable ? new Color32(0x26, 0x30, 0x5A, 0xFF) : new Color32(0x6E, 0x68, 0x5C, 0xFF);
                if (icons.TryGetValue(b, out var ic)) ic.img.sprite = b.interactable ? ic.on : ic.off;
            }
        }

        public void Hide() => root.gameObject.SetActive(false);
        public bool IsShown => root != null && root.gameObject.activeSelf;

        void Update()
        {
            float t = Time.unscaledTime - openedAt;
            group.alpha = Mathf.Round(Mathf.Clamp01(t / 0.8f) * 8f) / 8f;
            // 제목은 조금 늦게, 4px 아래에서 떠오른다
            float k = Mathf.Clamp01((t - 0.3f) / 0.9f);
            k = 1f - (1f - k) * (1f - k);
            float baseY = Mathf.Round(Ui.H * LogoAt);
            logo.anchoredPosition = new Vector2(logoX, -(baseY + Mathf.Round((1f - k) * 4f)));
        }
    }
}
