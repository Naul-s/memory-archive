using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 화면의 기준 치수. 내부 해상도와 글자 크기, 캐릭터 배율을 한 묶음으로 바꿀 수 있다.
    /// 모든 화면 부품은 여기의 값(W, H, F)에서 크기를 구하므로, 프로필만 바꾸면 전체 비율이 함께 바뀐다.
    /// </summary>
    public sealed class ScreenProfile
    {
        public string id;
        public int width, height;
        public float fontSize;       // 본문 글자 크기 (폰트의 기준 픽셀 크기와 같아야 선명하다)
        public string fontResource;  // Resources 아래의 TMP 폰트 에셋
        public int characterScale;   // 캐릭터 그림(약 100×140)을 몇 배로 띄울지

        /// <summary>640×360. FHD 3배, QHD 4배, 4K 6배, 720p 2배로 모두 화면을 가득 채운다. 글자는 FHD에서 36px.</summary>
        public static readonly ScreenProfile P640 = new ScreenProfile
        { id = "640", width = 640, height = 360, fontSize = 12, fontResource = "Fonts/Mulmaru12", characterScale = 2 };

        /// <summary>960×540. FHD 2배, 4K 4배. UI가 가장 가늘다. 글자는 FHD에서 30px. 캐릭터 크기는 480×270 때와 같다.</summary>
        public static readonly ScreenProfile P960 = new ScreenProfile
        { id = "960", width = 960, height = 540, fontSize = 15, fontResource = "Fonts/Galmuri14", characterScale = 4 };

        public static ScreenProfile Find(string id) => id == "960" ? P960 : P640;
    }

    /// <summary>
    /// 화면을 코드로 조립하는 도우미. 좌표는 내부 해상도 기준이고 왼쪽 위가 (0,0)이다.
    /// 완성 UI 아트가 나오기 전까지 모든 창은 단색 상자로 그린다.
    /// </summary>
    public static class Ui
    {
        public static ScreenProfile Profile { get; private set; } = ScreenProfile.P640;
        public static int W => Profile.width;
        public static int H => Profile.height;
        /// <summary>본문 글자 크기.</summary>
        public static float F => Profile.fontSize;
        /// <summary>줄 간격을 포함한 한 줄 높이.</summary>
        public static int LineH => Mathf.RoundToInt(F * 1.5f);
        /// <summary>버튼과 목록 한 줄의 높이.</summary>
        public static int RowH => Mathf.RoundToInt(F + 6);
        /// <summary>창 안쪽 여백.</summary>
        public static int Pad => Mathf.RoundToInt(F * 0.75f);
        /// <summary>화면 가장자리 여백.</summary>
        public static int Margin => Mathf.RoundToInt(W * 0.0125f);

        public static TMP_FontAsset Font;

        public static void Apply(ScreenProfile profile) => Profile = profile ?? ScreenProfile.P640;

        // UI 시안 A "꼬리표와 장부" (2026-11-29): 종이 바탕에 잉크 글씨, 강조는 도장 빨강.
        // 그림 위나 어두운 바탕에 바로 쓰는 글자는 Light* 를 쓴다.
        public static readonly Color32 Ink = new Color32(0x11, 0x14, 0x1F, 0xFF);
        public static readonly Color32 Panel = new Color32(0xF4, 0xED, 0xD9, 0xF8);        // 종이
        public static readonly Color32 PanelLight = new Color32(0xE6, 0xDB, 0xBF, 0xFF);   // 조금 진한 종이 (목록 줄)
        public static readonly Color32 PanelPick = new Color32(0xFF, 0xF1, 0xC4, 0xFF);    // 고른 줄
        public static readonly Color32 Line = new Color32(0x8A, 0x76, 0x58, 0xFF);         // 종이 테두리 갈색
        public static readonly Color32 LineSoft = new Color32(0xC9, 0xB9, 0x96, 0xFF);
        public static readonly Color32 TextColor = new Color32(0x2E, 0x2A, 0x38, 0xFF);    // 잉크
        public static readonly Color32 TextDim = new Color32(0x6E, 0x66, 0x70, 0xFF);      // 흐린 잉크 (지문)
        public static readonly Color32 Accent = new Color32(0xB2, 0x45, 0x3A, 0xFF);       // 도장 빨강
        public static readonly Color32 LightText = new Color32(0xF5, 0xF7, 0xFB, 0xFF);
        public static readonly Color32 LightDim = new Color32(0xC4, 0xCB, 0xDA, 0xFF);
        public static readonly Color32 Gold = new Color32(0xFF, 0xE2, 0x7A, 0xFF);
        public static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public const int UiLayer = 5;

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = UiLayer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            return rt;
        }

        /// <summary>부모를 가득 채우는 사각형.</summary>
        public static RectTransform Fill(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = UiLayer };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color, bool raycast = false)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> sprites = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>UI 그림 (Resources/Art/ui/{name}). 없으면 null이고, 그때는 단색 상자로 그린다.</summary>
        public static Sprite UiSprite(string name)
        {
            if (!sprites.TryGetValue(name, out var s))
            {
                s = Resources.Load<Sprite>("Art/ui/" + name);
                sprites[name] = s;
            }
            return s;
        }

        /// <summary>그림을 9조각으로 늘려 붙인다.</summary>
        public static void Slice(Image img, Sprite sprite)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = Color.white;
        }

        /// <summary>테두리가 있는 창. 돌려주는 것은 안쪽 채움이고, 자식은 여기에 붙인다. skin: Art/ui의 그림 이름.</summary>
        public static RectTransform Frame(Transform parent, string name, float x, float y, float w, float h, Color fill, Color border, bool raycast = true, string skin = "window", bool rings = true)
        {
            var sprite = skin == null ? null : UiSprite(skin);
            if (sprite != null)
            {
                var framed = Box(parent, name, x, y, w, h, Color.white, raycast);
                Slice(framed, sprite);
                if (skin == "window" && rings) Notebook.Rings(framed.transform, Mathf.Round(w));   // 공책 스프링
                var content = Rect(framed.transform, "Fill", 1, 1, Mathf.Round(w) - 2, Mathf.Round(h) - 2);
                return content;
            }
            var outer = Box(parent, name, x, y, w, h, border, raycast);
            var inner = Box(outer.transform, "Fill", 1, 1, Mathf.Round(w) - 2, Mathf.Round(h) - 2, fill);
            return inner.rectTransform;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, float x, float y, float w, float h, string text,
            Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, float size = 0)
        {
            var rt = Rect(parent, name, x, y, w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            Style(t, color, align, size);
            t.text = text;
            return t;
        }

        public static void Style(TextMeshProUGUI t, Color color, TextAlignmentOptions align, float size = 0)
        {
            if (Font != null) t.font = Font;
            t.fontSize = size > 0 ? size : F;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.richText = true;
            t.raycastTarget = false;
            t.lineSpacing = 0;
            t.margin = Vector4.zero;
        }

        /// <summary>여러 줄이 들어가는 글의 줄 간격을 넉넉하게 한다.</summary>
        public static void Paragraph(TextMeshProUGUI t)
        {
            // TMP의 lineSpacing 단위는 글자 크기의 1/100
            t.lineSpacing = 40f;
        }

        /// <param name="skinName">Art/ui의 단추 그림 이름. _hover, _press, (있으면) _off 그림을 함께 쓴다. 타이틀은 "title_btn".</param>
        public static Button Btn(Transform parent, string name, float x, float y, float w, float h, string label, Action onClick, string skinName = "button")
        {
            w = Mathf.Round(w);
            h = Mathf.Round(h);
            var outer = Box(parent, name, x, y, w, h, LineSoft, true);
            var inner = Box(outer.transform, "Fill", 1, 1, w - 2, h - 2, PanelLight);
            var btn = outer.gameObject.AddComponent<Button>();
            btn.targetGraphic = inner;
            btn.gameObject.AddComponent<UiSound>();
            var skin = UiSprite(skinName);
            if (skin != null)
            {
                // 그림 단추: 마우스를 올리면 노란 테두리 그림으로 바뀐다
                Slice(outer, skin);
                inner.color = Clear;
                btn.targetGraphic = outer;
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = UiSprite(skinName + "_hover"),
                    pressedSprite = UiSprite(skinName + "_press"),
                    selectedSprite = skin,
                    disabledSprite = UiSprite(skinName + "_off") ?? skin,
                };
            }
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.5f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var text = Text(inner.transform, "Label", 0, 0, w - 2, h - 2, label, TextColor, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;   // 버튼 글은 줄을 바꾸지 않는다
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        /// <summary>세로로 쌓이는 스크롤 목록. 돌려주는 것은 항목을 붙일 Content.</summary>
        public static RectTransform ScrollList(Transform parent, string name, float x, float y, float w, float h)
        {
            var root = Box(parent, name, x, y, w, h, Clear, true);
            var scroll = root.gameObject.AddComponent<SmoothScroll>();   // 휠은 부드럽게 미끄러지듯
            var viewport = Fill(root.transform, "Viewport");
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect(viewport, "Content", 0, 0, w, 0);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            content.offsetMin = new Vector2(0, 0);
            content.offsetMax = new Vector2(0, 0);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 2;
            layout.padding = new RectOffset(2, 2, 2, 12);   // 끝까지 내렸을 때 마지막 줄 밑에 여백
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = F * 1.2f;
            return content;
        }

        /// <summary>스크롤 목록에 넣는 글 한 줄. 높이는 글 길이에 맞춰진다.</summary>
        public static TextMeshProUGUI ListText(Transform content, string text, Color color)
        {
            var go = new GameObject("Row", typeof(RectTransform)) { layer = UiLayer };
            go.transform.SetParent(content, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            Style(t, color, TextAlignmentOptions.TopLeft);
            t.margin = new Vector4(4, 2, 4, 2);
            t.text = text;
            return t;
        }

        /// <summary>스크롤 목록에 넣는 누를 수 있는 줄.</summary>
        public static Button ListButton(Transform content, string label, Action onClick)
        {
            var go = new GameObject("RowButton", typeof(RectTransform)) { layer = UiLayer };
            go.transform.SetParent(content, false);
            // 공책 한 줄: 바탕 없이 글자와 밑줄. 마우스를 올리면 형광펜처럼 노랗게 비친다
            var img = go.AddComponent<Image>();
            img.color = new Color32(0xFF, 0xEA, 0x9A, 0xFF);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = RowH;
            le.minHeight = RowH;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = btn.colors;
            colors.normalColor = new Color(1, 1, 1, 0);
            colors.highlightedColor = new Color(1, 1, 1, 0.6f);
            colors.pressedColor = new Color(1, 1, 1, 0.85f);
            colors.selectedColor = new Color(1, 1, 1, 0);
            colors.fadeDuration = 0.05f;
            btn.colors = colors;
            img.canvasRenderer.SetColor(new Color(1, 1, 1, 0));
            var rule = new GameObject("NbRule", typeof(RectTransform)) { layer = UiLayer };
            rule.transform.SetParent(go.transform, false);
            var rrt = (RectTransform)rule.transform;
            rrt.anchorMin = new Vector2(0, 0); rrt.anchorMax = new Vector2(1, 0);
            rrt.pivot = new Vector2(0.5f, 0); rrt.offsetMin = new Vector2(0, 0); rrt.offsetMax = new Vector2(0, 1);
            var ri = rule.AddComponent<Image>(); ri.color = Notebook.RuleBlue; ri.raycastTarget = false;
            var textRt = Fill(go.transform, "Label");
            textRt.offsetMin = new Vector2(Pad, 0);
            textRt.offsetMax = new Vector2(-Pad, 0);
            var t = textRt.gameObject.AddComponent<TextMeshProUGUI>();
            Style(t, TextColor, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.text = label;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            go.AddComponent<UiSound>().clickSound = "page2";   // 목록 줄을 누르면 종이 넘기는 소리
            return btn;
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(c);
                else UnityEngine.Object.DestroyImmediate(c);
            }
        }
    }
}
