using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>설정 값 (PlayerPrefs). 게임을 다시 켜도 남는다.</summary>
    public static class Settings
    {
        public static float Bgm { get => PlayerPrefs.GetFloat("vol_bgm", 0.8f); set => PlayerPrefs.SetFloat("vol_bgm", value); }
        public static float Ambient { get => PlayerPrefs.GetFloat("vol_amb", 0.8f); set => PlayerPrefs.SetFloat("vol_amb", value); }
        public static float Effects { get => PlayerPrefs.GetFloat("vol_se", 0.8f); set => PlayerPrefs.SetFloat("vol_se", value); }
        /// <summary>글자 속도 1~5 (3이 보통).</summary>
        public static int TextSpeed { get => PlayerPrefs.GetInt("text_speed", 3); set => PlayerPrefs.SetInt("text_speed", value); }
        public static bool Fullscreen { get => PlayerPrefs.GetInt("fullscreen", 1) == 1; set => PlayerPrefs.SetInt("fullscreen", value ? 1 : 0); }
        public static float CharsPerSecond => new[] { 20f, 32f, 45f, 70f, 140f }[Mathf.Clamp(TextSpeed, 1, 5) - 1];

        /// <summary>창 모드에서 640×360의 몇 배로 띄울지 (2~).</summary>
        public static int WindowScale { get => PlayerPrefs.GetInt("window_scale", 3); set => PlayerPrefs.SetInt("window_scale", value); }
        /// <summary>대사창 진하기 1~5 (5가 기본, 가장 진함).</summary>
        public static int PanelOpacity { get => PlayerPrefs.GetInt("panel_opacity", 5); set => PlayerPrefs.SetInt("panel_opacity", value); }
        public static float OpacityOf(int level) => new[] { 0.5f, 0.65f, 0.8f, 0.9f, 1f }[Mathf.Clamp(level, 1, 5) - 1];

        public const int MinScale = 2;
        /// <summary>모니터에 들어가는 가장 큰 배율 (창 테두리·작업 표시줄 자리를 조금 남김).</summary>
        public static int MaxScale
        {
            get
            {
                var r = Screen.currentResolution;
                int k = Mathf.Min(r.width / Ui.W, (r.height - 80) / Ui.H);
                return Mathf.Max(MinScale, k);
            }
        }
        public static int ClampScale(int k) => Mathf.Clamp(k, MinScale, MaxScale);

        public static void Apply(DialogueView dialogue)
        {
            AudioDirector.Instance?.SetVolumes(Bgm, Ambient, Effects);
            if (dialogue != null)
            {
                dialogue.charsPerSecond = CharsPerSecond;
                dialogue.SetPanelOpacity(OpacityOf(PanelOpacity));
            }
            if (Application.isPlaying && !Application.isEditor) ApplyScreen();
        }

        /// <summary>전체 화면은 모니터 해상도 그대로(그림은 정수 배율, 남는 곳은 검은 띠), 창은 정수 배율 크기.</summary>
        static void ApplyScreen()
        {
            if (Fullscreen)
            {
                var r = Screen.currentResolution;
                if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow || Screen.width != r.width || Screen.height != r.height)
                    Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                int k = ClampScale(WindowScale);
                int ww = Ui.W * k, wh = Ui.H * k;
                if (Screen.fullScreenMode != FullScreenMode.Windowed || Screen.width != ww || Screen.height != wh)
                    Screen.SetResolution(ww, wh, FullScreenMode.Windowed);
            }
        }
    }

    /// <summary>
    /// ESC 메뉴, 설정, 저장·불러오기 칸. 모두 종이 테마.
    /// ESC: 열린 창이 있으면 그 창을 닫고, 없으면 일시 정지 메뉴를 연다.
    /// </summary>
    public sealed class SystemMenus : MonoBehaviour
    {
        public const int SlotCount = 9;
        static readonly Color32 Red = new Color32(0xB2, 0x45, 0x3A, 0xFF);

        RectTransform root;
        Func<GameState> state;
        Func<string, bool> save;          // 칸 이름 → 저장 성공
        Action<string> load;
        Action toTitle, quit;
        Func<DialogueView> dialogue;
        string saveDir;
        Texture2D lastShot;
        enum Kind { None, Pause, Settings, Slots }
        Kind kind = Kind.None;
        bool slotSaveMode;
        bool inGame;

        public bool IsOpen => kind != Kind.None;

        public static SystemMenus Create(Transform screen, string saveDir, Func<GameState> state, Func<string, bool> save, Action<string> load,
            Action toTitle, Action quit, Func<DialogueView> dialogue)
        {
            var rt = Ui.Fill(screen, "SystemMenus");
            var m = rt.gameObject.AddComponent<SystemMenus>();
            m.root = rt; m.saveDir = saveDir; m.state = state; m.save = save; m.load = load;
            m.toTitle = toTitle; m.quit = quit; m.dialogue = dialogue;
            return m;
        }

        // ================= 공통 =================
        RectTransform Sheet(string title, float w, float h)
        {
            Ui.ClearChildren(root);
            var dim = Ui.Fill(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.62f);
            float x = Mathf.Round((Ui.W - w) / 2f), y = Mathf.Round((Ui.H - h) / 2f);
            // 종이 한 장 + 제목 꼬리표
            Ui.Box(root, "Shadow", x + 3, y + 4, w, h, new Color(0, 0, 0, 0.35f));
            var page = Ui.Frame(root, "Sheet", x, y, w, h, Ui.Panel, Ui.Line, rings: false);
            var plate = Ui.Box(root, "TitlePlate", x + 12, y - 9, Ui.F * title.Length + 26, Ui.RowH + 2, Color.white);
            var ps = Ui.UiSprite("nameplate_default");
            if (ps != null) Ui.Slice(plate, ps); else plate.color = Ui.Line;
            Ui.Text(plate.rectTransform, "T", 10, 0, Ui.F * title.Length + 12, Ui.RowH + 1, title, Ui.LightText, TextAlignmentOptions.Center);
            root.gameObject.SetActive(true);
            return page;
        }

        void Show(Kind k)
        {
            if (kind == Kind.None) Modal.OpenCount++;
            kind = k;
            AudioDirector.Ui("open");
        }

        public void Close()
        {
            if (kind == Kind.None) return;
            kind = Kind.None;
            Modal.OpenCount--;
            Ui.ClearChildren(root);
            AudioDirector.Ui("close");
        }

        /// <summary>ESC를 눌렀다. 열린 창이 있으면 한 단계 뒤로, 없으면 일시 정지.</summary>
        public void Escape(bool playing)
        {
            inGame = playing;
            if (kind == Kind.Settings || kind == Kind.Slots) { if (inGame) OpenPause(); else Close(); return; }
            if (kind == Kind.Pause) { Close(); return; }
            if (playing) StartCoroutine(CaptureThen(OpenPause));
        }

        /// <summary>지금 화면을 작게 찍어 두고(저장 칸의 그림) 다음 일을 한다.</summary>
        IEnumerator CaptureThen(Action next)
        {
            yield return new WaitForEndOfFrame();
            try
            {
                var full = ScreenCapture.CaptureScreenshotAsTexture();
                var rt = RenderTexture.GetTemporary(128, 72);
                Graphics.Blit(full, rt);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                if (lastShot == null) lastShot = new Texture2D(128, 72, TextureFormat.RGB24, false);
                lastShot.ReadPixels(new Rect(0, 0, 128, 72), 0, 0);
                lastShot.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(full);
            }
            catch (Exception e) { Debug.LogWarning("화면을 찍지 못했습니다: " + e.Message); }
            next();
        }

        public void PreviewPause() { inGame = true; OpenPause(); }

        // ================= 일시 정지 =================
        void OpenPause()
        {
            Show(Kind.Pause);
            float w = 172, h = 8 + 6 * (Ui.RowH + 8) + 14;
            var page = Sheet("쉬는 중", w, h);
            float y = 16;
            void Row(string icon, string label, Action a, bool enabled = true)
            {
                var b = Ui.Btn(page, label, 14, y, w - 30, Ui.RowH + 3, label, a);
                b.interactable = enabled;
                var sp = Ui.UiSprite(icon);
                if (sp != null) { var i = Ui.Box(b.transform, "Icon", 8, (Ui.RowH + 3 - 9) / 2f, 9, 9, Color.white); i.sprite = sp; }
                y += Ui.RowH + 8;
            }
            Row("icon_play", "계속하기", Close);
            Row("icon_save", "저장하기", () => OpenSlots(true), inGame);
            Row("icon_load", "불러오기", () => OpenSlots(false));
            Row("icon_settings", "설정", OpenSettings);
            Row("icon_title", "처음 화면으로", () => { Close(); toTitle(); }, inGame);
            Row("icon_quit", "게임 끝내기", quit);
        }

        // ================= 설정 =================
        // 2026-12-01 다시 만듦: 공책에 연필로 그린 눈금(끌거나 눌러서), 갈래 제목(소리·화면·글), 아이콘, 화면 모드·창 크기·대사창 진하기 추가
        public void OpenSettings()
        {
            Show(Kind.Settings);
            float w = 360, h = 300;
            var page = Sheet("설정", w, h);
            float y = 16;
            Section(page, ref y, w, "소리");
            Meter(page, ref y, "icon_music", "배경 음악", 10, () => Mathf.RoundToInt(Settings.Bgm * 10f), v => Settings.Bgm = v / 10f, v => v * 10 + "%");
            Meter(page, ref y, "icon_wind", "환경음", 10, () => Mathf.RoundToInt(Settings.Ambient * 10f), v => Settings.Ambient = v / 10f, v => v * 10 + "%");
            Meter(page, ref y, "icon_bell", "효과음", 10, () => Mathf.RoundToInt(Settings.Effects * 10f), v => { Settings.Effects = v / 10f; AudioDirector.Ui("pop"); }, v => v * 10 + "%");
            Section(page, ref y, w, "화면");
            TextMeshProUGUI sizeText = null;
            Button sizePrev = null, sizeNext = null;
            void RefreshSize()
            {
                if (sizeText == null) return;
                bool win = !Settings.Fullscreen;
                int k = Settings.ClampScale(Settings.WindowScale);
                sizeText.text = win ? (Ui.W * k) + " × " + (Ui.H * k) : "화면에 맞춤";
                sizeText.color = win ? (Color)Ui.TextColor : (Color)Ui.TextDim;
                sizePrev.interactable = win && k > Settings.MinScale;
                sizeNext.interactable = win && k < Settings.MaxScale;
            }
            Radio(page, ref y, "icon_screen", "화면 모드", new[] { "전체 화면", "창" }, () => Settings.Fullscreen ? 0 : 1, v => { Settings.Fullscreen = v == 0; RefreshSize(); });
            Cycle(page, ref y, "icon_box", "창 크기", out sizeText, out sizePrev, out sizeNext,
                () => { Settings.WindowScale = Settings.ClampScale(Settings.WindowScale - 1); RefreshSize(); },
                () => { Settings.WindowScale = Settings.ClampScale(Settings.WindowScale + 1); RefreshSize(); });
            RefreshSize();
            Meter(page, ref y, "icon_log", "대사창 진하기", 5, () => Settings.PanelOpacity, v => Settings.PanelOpacity = v, v => Mathf.RoundToInt(Settings.OpacityOf(v) * 100) + "%", 1);
            Section(page, ref y, w, "글");
            Meter(page, ref y, "icon_pen", "글자 속도", 5, () => Settings.TextSpeed, v => Settings.TextSpeed = v, v => new[] { "", "느림", "조금 느림", "보통", "빠름", "바로" }[Mathf.Clamp(v, 1, 5)], 1);
            Ui.Btn(page, "Back", w - 92, h - Ui.RowH - 14, 76, Ui.RowH + 2, "돌아가기", () => Escape(inGame));
        }

        const float SetLabelX = 28, SetCtrlX = 128, SetCtrlW = 150;

        /// <summary>갈래 제목: 빨간 글씨와 손으로 그은 밑줄.</summary>
        void Section(RectTransform page, ref float y, float w, string title)
        {
            var t = Ui.Text(page, "Sec" + title, 14, y, 80, Ui.RowH, title, Red, TextAlignmentOptions.MidlineLeft);
            t.ForceMeshUpdate();
            Notebook.Underline(page, 13, y + Ui.RowH - 3, Mathf.Round(t.preferredWidth) + 4, (Color)Red);
            Notebook.Rule(page, 14 + Mathf.Round(t.preferredWidth) + 10, y + Ui.RowH / 2f, w - 40 - Mathf.Round(t.preferredWidth) - 10);
            y += Ui.RowH + 2;
        }

        void RowLabel(RectTransform page, float y, string icon, string label)
        {
            var sp = Ui.UiSprite(icon);
            if (sp != null) { var i = Ui.Box(page, "Icon", 16, y + (Ui.RowH - 9) / 2f, 9, 9, Color.white); i.sprite = sp; }
            Ui.Text(page, label, SetLabelX + 2, y, SetCtrlX - SetLabelX - 4, Ui.RowH, label, Ui.TextColor, TextAlignmentOptions.MidlineLeft);
        }

        /// <summary>연필로 그린 눈금: 가는 줄 위에 눈금, 채운 만큼 빨간 펜 줄, 종이 꼬리표 손잡이. 누르거나 끌어서 정한다.</summary>
        void Meter(RectTransform page, ref float y, string icon, string label, int steps, Func<int> get, Action<int> set, Func<int, string> show, int min = 0)
        {
            RowLabel(page, y, icon, label);
            float tx = SetCtrlX, tw = SetCtrlW, cy = y + Mathf.Round(Ui.RowH / 2f);
            int span = steps - min;
            var area = Ui.Box(page, label + "Track", tx - 4, y, tw + 8, Ui.RowH, new Color(1, 1, 1, 0), true);
            Ui.Box(page, "Line", tx, cy, tw, 1, Ui.LineSoft).raycastTarget = false;
            for (int i = 0; i <= span; i++)
            {
                float px = tx + Mathf.Round(tw * i / span);
                bool big = i == 0 || i == span || (span == 10 && i == 5);
                Ui.Box(page, "Tick", px, cy - (big ? 3 : 2), 1, big ? 7 : 5, big ? Ui.Line : Ui.LineSoft).raycastTarget = false;
            }
            var fill = Ui.Box(page, "Fill", tx, cy - 1, 0, 2, Red);
            fill.raycastTarget = false;
            Image knob = null;
            var ks = Ui.UiSprite("nb_knob");
            if (ks != null) { knob = Ui.Box(page, "Knob", tx, cy - 6, 7, 11, Color.white); knob.sprite = ks; knob.raycastTarget = false; }
            var valueText = Ui.Text(page, label + "V", tx + tw + 10, y, 80, Ui.RowH, "", Ui.TextDim, TextAlignmentOptions.MidlineLeft);
            int last = -999;
            void Paint()
            {
                int cur = Mathf.Clamp(get(), min, steps);
                float px = Mathf.Round(tw * (cur - min) / span);
                fill.rectTransform.sizeDelta = new Vector2(px, 2);
                if (knob != null) knob.rectTransform.anchoredPosition = new Vector2(tx + px - 3, -(cy - 6));
                valueText.text = show(cur);
            }
            var drag = area.gameObject.AddComponent<PencilMeter>();
            drag.track = area.rectTransform;
            drag.onPick = fx =>
            {
                int v = Mathf.Clamp(min + Mathf.RoundToInt(Mathf.Clamp01((fx - 4f) / tw) * span), min, steps);
                if (v == last) return;
                last = v;
                set(v);
                Settings.Apply(dialogue());
                Paint();
                AudioDirector.Ui("hover");
            };
            Paint();
            y += Ui.RowH + 5;
        }

        /// <summary>둘 중 하나: 고른 쪽에 빨간 동그라미와 형광펜.</summary>
        void Radio(RectTransform page, ref float y, string icon, string label, string[] opts, Func<int> get, Action<int> set)
        {
            RowLabel(page, y, icon, label);
            float x = SetCtrlX;
            var marks = new List<(TextMeshProUGUI t, Image dot, RectTransform hl)>();
            void Paint()
            {
                int cur = get();
                for (int i = 0; i < marks.Count; i++)
                {
                    bool on = i == cur;
                    marks[i].t.color = on ? (Color)Red : (Color)Ui.TextDim;
                    marks[i].dot.color = on ? (Color)Red : new Color(0, 0, 0, 0);
                    marks[i].hl.gameObject.SetActive(on);
                }
            }
            for (int i = 0; i < opts.Length; i++)
            {
                int v = i;
                float ow = opts[i].Length * Ui.F + 18;
                var hl = Notebook.Highlight(page, x + 11, y + 4, ow - 12, Ui.RowH - 7);
                // 동그라미 (7×7 테두리 + 가운데 점)
                var ring = Ui.Rect(page, "Ring", x, y + (Ui.RowH - 7) / 2f, 7, 7);
                Ui.Box(ring, "T", 2, 0, 3, 1, Ui.Line); Ui.Box(ring, "B", 2, 6, 3, 1, Ui.Line);
                Ui.Box(ring, "L", 0, 2, 1, 3, Ui.Line); Ui.Box(ring, "R", 6, 2, 1, 3, Ui.Line);
                Ui.Box(ring, "TL", 1, 1, 1, 1, Ui.Line); Ui.Box(ring, "TR", 5, 1, 1, 1, Ui.Line);
                Ui.Box(ring, "BL", 1, 5, 1, 1, Ui.Line); Ui.Box(ring, "BR", 5, 5, 1, 1, Ui.Line);
                var dot = Ui.Box(ring, "Dot", 2, 2, 3, 3, Red);
                var t = Ui.Text(page, "Opt" + i, x + 12, y, ow, Ui.RowH, opts[i], Ui.TextDim, TextAlignmentOptions.MidlineLeft);
                var hit = Ui.Box(page, "OptHit" + i, x - 2, y, ow + 4, Ui.RowH, new Color(1, 1, 1, 0), true);
                var b = hit.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                hit.gameObject.AddComponent<UiSound>().clickSound = "toggle";
                b.onClick.AddListener(() => { set(v); Settings.Apply(dialogue()); Paint(); });
                marks.Add((t, dot, hl));
                x += ow + 14;
            }
            Paint();
            y += Ui.RowH + 5;
        }

        /// <summary>◀ 값 ▶ 로 넘기는 칸.</summary>
        void Cycle(RectTransform page, ref float y, string icon, string label, out TextMeshProUGUI valueText, out Button prev, out Button next, Action onPrev, Action onNext)
        {
            RowLabel(page, y, icon, label);
            float bw = Ui.RowH + 2;
            prev = Ui.Btn(page, label + "Prev", SetCtrlX, y + 1, bw, Ui.RowH - 1, "◀", () => { onPrev(); Settings.Apply(dialogue()); });
            valueText = Ui.Text(page, label + "V", SetCtrlX + bw, y, SetCtrlW - bw * 2, Ui.RowH, "", Ui.TextColor, TextAlignmentOptions.Center);
            next = Ui.Btn(page, label + "Next", SetCtrlX + SetCtrlW - bw, y + 1, bw, Ui.RowH - 1, "▶", () => { onNext(); Settings.Apply(dialogue()); });
            Notebook.Rule(page, SetCtrlX + bw + 4, y + Ui.RowH - 2, SetCtrlW - bw * 2 - 8);
            y += Ui.RowH + 5;
        }

        // ================= 저장·불러오기 칸 =================
        /// <summary>오른쪽 위 탭에서 바로 연다 (게임 중).</summary>
        public void OpenSlotsFromTab(bool saveMode)
        {
            if (kind != Kind.None) return;
            inGame = true;
            OpenSlots(saveMode);
        }

        public void OpenSlots(bool saveMode)
        {
            if (saveMode && kind == Kind.None) { inGame = true; StartCoroutine(CaptureThen(() => OpenSlotsNow(true))); return; }
            OpenSlotsNow(saveMode);
        }

        void OpenSlotsNow(bool saveMode)
        {
            slotSaveMode = saveMode;
            Show(Kind.Slots);
            float w = Ui.W - 70, h = Ui.H - 46;
            var page = Sheet(saveMode ? "저장하기" : "불러오기", w, h);
            int cols = 3;
            float gap = 8, cw = Mathf.Floor((w - 28 - gap * (cols - 1)) / cols), ch = Mathf.Floor((h - 50 - gap * 2) / 3);
            for (int i = 0; i < SlotCount; i++)
            {
                int n = i + 1;
                float x = 14 + (i % cols) * (cw + gap), y = 16 + (i / cols) * (ch + gap);
                SlotCard(page, n, x, y, cw, ch);
            }
            Ui.Btn(page, "Back", w - 92, h - 26, 76, Ui.RowH + 2, "돌아가기", () => Escape(inGame));
        }

        string SlotName(int n) => SaveNames.Slot(n);
        string ThumbPath(int n) => Path.Combine(saveDir, "slot_" + n + ".png");

        void SlotCard(RectTransform page, int n, float x, float y, float w, float h)
        {
            var st = state();
            var data = st.SlotExists(SlotName(n)) ? st.ReadSlot(SlotName(n)) : null;
            var card = Ui.Btn(page, "Slot" + n, x, y, w, h, "", null);
            var label = card.GetComponentInChildren<TextMeshProUGUI>();
            label.gameObject.SetActive(false);
            // 그림은 왼쪽 위, 번호와 날짜는 그림 오른쪽, 마지막 대사는 그림 아래 한 줄 (카드 안에 다 들어가게)
            float th = Mathf.Max(30, h - 12 - Ui.RowH), tw = Mathf.Round(th * 16f / 9f);
            if (tw > w - 80) { tw = w - 80; th = Mathf.Round(tw * 9f / 16f); }
            var thumb = Ui.Box(card.transform, "Thumb", 6, 6, tw, th, new Color32(0xD9, 0xCC, 0xAB, 0xFF));
            Ui.Box(card.transform, "ThumbEdge", 5, 5, tw + 2, 1, Ui.LineSoft); Ui.Box(card.transform, "ThumbEdge", 5, 6 + th, tw + 2, 1, Ui.LineSoft);
            float sx = 6 + tw + 6, sw = w - sx - 6;
            Ui.Text(card.transform, "No", sx, 4, sw, Ui.RowH, n.ToString("00"), Red, TextAlignmentOptions.MidlineLeft);
            if (data != null)
            {
                var tex = LoadThumb(n);
                if (tex != null) { thumb.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)); thumb.color = Color.white; }
                string at = data.savedAt ?? "";
                int sp = at.IndexOf(' ');
                string day = sp > 0 ? at.Substring(0, sp) : at, time = sp > 0 ? at.Substring(sp + 1) : "";
                Ui.Text(card.transform, "Date", sx, 4 + Ui.RowH, sw, Ui.RowH, day, Ui.TextDim, TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;
                Ui.Text(card.transform, "Time", sx, 4 + Ui.RowH * 2 - 2, sw, Ui.RowH, time, Ui.TextDim, TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;
                var line = Ui.Text(card.transform, "Line", 6, 6 + th + 2, w - 12, Ui.RowH, data.label, Ui.TextColor, TextAlignmentOptions.MidlineLeft);
                line.textWrappingMode = TextWrappingModes.NoWrap;
                line.overflowMode = TextOverflowModes.Ellipsis;
            }
            else
            {
                Ui.Text(card.transform, "Empty", 6, 6, tw, th, "빈 칸", new Color32(0xA8, 0x9C, 0x82, 0xFF), TextAlignmentOptions.Center);
                if (!slotSaveMode) card.interactable = false;
            }
            card.onClick.AddListener(() =>
            {
                if (slotSaveMode)
                {
                    if (data != null) Confirm("이 칸에 덮어쓸까?", () => DoSave(n));
                    else DoSave(n);
                }
                else if (data != null) { Close(); load(SlotName(n)); }
            });
        }

        void DoSave(int n)
        {
            if (!save(SlotName(n))) return;
            try { if (lastShot != null) File.WriteAllBytes(ThumbPath(n), lastShot.EncodeToPNG()); } catch (Exception e) { Debug.LogWarning(e.Message); }
            AudioDirector.Ui("save");
            OpenSlotsNow(true);   // 칸을 새로 그린다
        }

        Texture2D LoadThumb(int n)
        {
            try
            {
                if (!File.Exists(ThumbPath(n))) return null;
                var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point };
                tex.LoadImage(File.ReadAllBytes(ThumbPath(n)));
                return tex;
            }
            catch { return null; }
        }

        void Confirm(string question, Action yes)
        {
            var box = Ui.Box(root, "ConfirmDim", 0, 0, Ui.W, Ui.H, new Color(0, 0, 0, 0.4f), true);
            float w = 190, h = 74, x = (Ui.W - w) / 2f, y = (Ui.H - h) / 2f;
            var page = Ui.Frame(box.transform, "Confirm", x, y, w, h, Ui.Panel, Ui.Line, rings: false);
            Ui.Text(page, "Q", 0, 12, w, Ui.RowH, question, Ui.TextColor, TextAlignmentOptions.Center);
            Ui.Btn(page, "Yes", w / 2f - 70, h - Ui.RowH - 14, 64, Ui.RowH + 2, "예", () => { Destroy(box.gameObject); yes(); });
            Ui.Btn(page, "No", w / 2f + 6, h - Ui.RowH - 14, 64, Ui.RowH + 2, "아니요", () => Destroy(box.gameObject));
        }
    }

    /// <summary>설정 눈금: 누르거나 끄는 자리의 x(눈금 칸 왼쪽 기준)를 알려 준다.</summary>
    public sealed class PencilMeter : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler
    {
        public RectTransform track;
        public Action<float> onPick;
        void Pick(UnityEngine.EventSystems.PointerEventData e)
        {
            if (track == null || onPick == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out var lp))
                onPick(lp.x - track.rect.xMin);
        }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => Pick(e);
        public void OnDrag(UnityEngine.EventSystems.PointerEventData e) => Pick(e);
    }
}
