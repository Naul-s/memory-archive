using System.IO;
using Ink.UnityIntegration;
using PixelVN.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PixelVN
{
    /// <summary>
    /// 게임의 시작점. 장면에는 이 컴포넌트 하나만 있고, 화면은 전부 여기서 코드로 조립한다.
    /// 원고와 데이터는 Assets/Resources/Story/ 에 있다 (main.ink, words.json, items.json).
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        [Header("비워 두면 Resources/Story 에서 찾는다")]
        public InkFile storyFile;
        public TextAsset wordsJson;
        public TextAsset itemsJson;
        public TMP_FontAsset font;

        [Header("화면")]
        [Tooltip("640 = 640×360 (기본). 960 = 960×540 (UI가 더 가늘다). docs/12 4절")]
        public string profile = "640";

        [Header("개발용")]
        [Tooltip("새 게임을 이 장면(knot)에서 시작한다. 비우면 main.ink의 처음부터.")]
        public string startKnot = "";

        public GameState State { get; private set; }
        public StoryRunner Runner { get; private set; }
        public StageDirector Stage { get; private set; }
        public Canvas Canvas { get; private set; }

        AudioDirector sound;
        DialogueView dialogue;
        ChoiceView choices;
        GiveView give;
        NameInputView nameInput;
        ListPanel panel;
        MenuBar menu;
        Toast toast;
        TitleView title;
        EndingCard endingCard;
        string storyJson;

        /// <summary>테스트에서 실제 저장 폴더를 건드리지 않게 바꿔 끼우는 저장소.</summary>
        public static ISaveStorage StorageOverride;

        void Awake()
        {
            Boot(StorageOverride);
            ShowTitle();
        }

        void Update()
        {
            if (menu != null && Stage != null) menu.SetEnabled("shelf", Stage.ShelfOpen);
            // 아직 살펴보지 않은 물건이 있으면 선반 단추에 빨간 점. 날아오는 꼬리표가 도착한 뒤에 켜진다
            if (menu != null && State != null && moments != null) menu.SetBadge("shelf", State.HasUnexaminedItem() && !moments.GainPending);
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && system != null) OnEscape();
        }

        /// <summary>ESC: 단어장·목록 창이 열려 있으면 닫고, 아니면 쉬는 중 메뉴(계속·저장·불러오기·설정·처음 화면·끝내기).</summary>
        void OnEscape()
        {
            if (wordbook != null && wordbook.IsOpen) { wordbook.Close(); return; }
            if (panel != null && panel.IsOpen) { panel.Close(); return; }
            if (people != null && people.IsOpen) { people.Close(); return; }
            if (routeMap != null && routeMap.IsOpen) { routeMap.Close(); return; }
            bool playing = Runner != null && Runner.Running;
            if (system.IsOpen || playing) { system.Escape(playing); return; }
            system.OpenSettings();   // 처음 화면에서는 설정
        }

        string saveDir;

        /// <summary>데이터를 읽고 화면을 조립한다. storage를 주면 그곳에 저장한다(테스트·미리보기).</summary>
        public void Boot(ISaveStorage storage)
        {
            if (storyFile == null) storyFile = Resources.Load<InkFile>("Story/main");
            if (wordsJson == null) wordsJson = Resources.Load<TextAsset>("Story/words");
            if (itemsJson == null) itemsJson = Resources.Load<TextAsset>("Story/items");
            Ui.Apply(ScreenProfile.Find(profile));
            // 폰트는 프로필이 정한다 (글자 크기와 폰트의 기준 크기가 맞아야 선명하다). 없을 때만 지정한 것을 쓴다
            var profileFont = Resources.Load<TMP_FontAsset>(Ui.Profile.fontResource);
            if (profileFont != null) font = profileFont;
            Ui.Font = font;
            // 한글은 띄어쓰기 자리에서만 줄을 바꾼다. 기본값은 글자 사이 아무 데서나 끊어서 "티 / 가 안 난다"처럼 된다
            TMP_Settings.useModernHangulLineBreakingRules = true;

            if (storyFile == null || !storyFile.isCompiled)
                Debug.LogError("원고를 찾지 못했습니다: Assets/Resources/Story/main.ink (Ink 컴파일 오류가 없는지 확인하세요)");
            storyJson = storyFile != null ? storyFile.storyJson : null;

            saveDir = Path.Combine(Application.persistentDataPath, "save");
            if (storage == null) storage = new FileSaveStorage(saveDir);
            State = new GameState(
                WordDatabase.FromJson(wordsJson != null ? wordsJson.text : null),
                ItemDatabase.FromJson(itemsJson != null ? itemsJson.text : null),
                storage);
            var charsJson = Resources.Load<TextAsset>("Story/characters");
            State.characters = CharacterDatabase.FromJson(charsJson != null ? charsJson.text : null);

            BuildScreen();

            // 게임의 순간들: 단어 쪽지가 책갈피로 날아가고, 돌려준 물건에는 도장이 찍힌다
            State.WordLearned += w => moments.Word(w.ja, w.ko);
            State.ItemGained += it => moments.Gained(it.name);
            State.ItemReturned += it => { if (it != null) moments.Returned(it.name); };
            Runner.Finished += OnStoryFinished;
            Settings.Apply(dialogue);
        }

        void BuildScreen()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform)) { layer = 5 };
            canvasGo.transform.SetParent(transform, false);
            Canvas = canvasGo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<PixelCanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            // 480×270 고정 화면. 정수 배율로 남는 바깥은 가려진다
            var screen = Ui.Rect(canvasGo.transform, "Screen", 0, 0, Ui.W, Ui.H);
            screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(0.5f, 0.5f);
            screen.anchoredPosition = Vector2.zero;
            screen.gameObject.AddComponent<RectMask2D>();

            // 뒤에서 앞 순서
            Stage = StageDirector.Create(screen);
            var click = Ui.Fill(screen, "ClickCatcher").gameObject.AddComponent<Image>();
            click.color = Ui.Clear;
            click.raycastTarget = true;
            var clickButton = click.gameObject.AddComponent<Button>();
            clickButton.transition = Selectable.Transition.None;
            clickButton.navigation = new Navigation { mode = Navigation.Mode.None };
            dialogue = DialogueView.Create(screen);
            dialogue.SetVisible(false);
            menu = MenuBar.Create(screen);
            choices = ChoiceView.Create(screen);
            give = GiveView.Create(screen);
            routeChoice = RouteChoiceView.Create(screen);
            nameInput = NameInputView.Create(screen);
            panel = ListPanel.Create(screen, "Panel");
            people = PeopleView.Create(screen, State, id => Runner != null && Runner.Engine != null ? Runner.AffectionOf(id) : -1);
            routeMap = RouteMapView.Create(screen, State,
                () => Runner != null && Runner.Engine != null && !title.IsShown ? Runner.Engine.CurrentKnot : null,
                () => Runner != null && Runner.Engine != null && !title.IsShown ? Runner.Engine.CurrentPath : null,
                id => State.SlotExists(SaveNames.BranchAt(id)),
                id => LoadSlot(SaveNames.BranchAt(id)),
                () => Runner != null && Runner.Running);
            wordbook = WordbookView.Create(screen, State);
            moments = Moments.Create(screen, () => wordbook.BookmarkPoint, () => wordbook.Wiggle());
            moments.SetShelfTarget(() => menu.PointOf("shelf"), () => menu.Bounce("shelf"));
            toast = Toast.Create(screen);
            system = SystemMenus.Create(screen, saveDir ?? Path.Combine(Application.persistentDataPath, "save"), () => State,
                slot => Runner.Save(slot, silent: true), LoadSlot, ShowTitle, Quit, () => dialogue);

            sound = gameObject.AddComponent<AudioDirector>();
            Runner = gameObject.AddComponent<StoryRunner>();
            Runner.Init(State, Stage, sound, dialogue, choices, give, nameInput, toast);
            Runner.SetMoments(moments);
            Runner.SetRouteChoice(routeChoice);
            moments.ShakeOnce = () => StartCoroutine(Stage.Shake(1, 0.15f));
            // 보리를 누르면 쓰다듬는다 (대사는 넘기지 않음)
            clickButton.onClick.AddListener(() =>
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null && !Modal.AnyOpen && Stage.TryPet(mouse.position.ReadValue())) return;
                Runner.OnScreenClicked();
            });

            // 오른쪽부터 차례로 놓인다
            menu.Add("load", "열기", () => system.OpenSlotsFromTab(false));
            menu.Add("save", "저장", () => system.OpenSlotsFromTab(true));
            menu.Add("shelf", "선반", () => Panels.ShowShelf(panel, State));
            menu.Add("log", "기록", () => Panels.ShowBacklog(panel, Runner.backlog));
            menu.Add("people", "인물", () => people.Open());
            menu.Add("map", "지도", () => routeMap.Open());

            title = TitleView.Create(screen, StartNew, Continue, StartFromBranch, Quit);
            title.Hide();
            endingCard = EndingCard.Create(screen);
        }

        WordbookView wordbook;
        RouteChoiceView routeChoice;
        PeopleView people;
        RouteMapView routeMap;
        Moments moments;
        SystemMenus system;

        void SetMenuVisible(bool v)
        {
            menu.SetVisible(v);
            if (wordbook != null) wordbook.SetVisible(v);
            if (!v && moments != null) moments.Clear();
        }

        StoryEngine NewEngine() => new StoryEngine(storyJson, State);

        // ---------- 흐름 ----------
        public void ShowTitle()
        {
            Runner.Stop();
            panel.Close();
            people.Close();
            routeMap.Close();
            dialogue.SetVisible(false);
            SetMenuVisible(false);
            Stage.Restore(null);
            sound.PlayAmbient("");
            sound.PlayBgm("title");
            title.Show(State.SlotExists(SaveNames.Auto) || State.SlotExists(SaveNames.Slot(1)), State.AnyBranchSaved());
        }

        /// <summary>이야기가 끝났다. 엔딩에 닿았으면 엔딩 카드를 보여 주고 처음 화면으로 간다.</summary>
        void OnStoryFinished()
        {
            string ending = Runner.LastEnding;
            if (!Endings.Exists(ending)) { ShowTitle(); return; }
            SetMenuVisible(false);
            panel.Close();
            sound.PlayAmbient("");
            sound.PlayBgm("ending_card");
            AudioDirector.Ui("ending");
            endingCard.Show(ending, State.meta.seenEndings.Count, State.meta.clearedRoutes.Count, State.AnyBranchSaved(), ShowTitle);
        }

        /// <summary>갈림길부터: 흐름 지도를 열어 지나간 갈림길 중 하나를 고른다 (2026-12-01 두 번째).</summary>
        public void StartFromBranch() => routeMap.Open();

        public void StartNew()
        {
            if (string.IsNullOrEmpty(storyJson)) return;
            title.Hide();
            SetMenuVisible(true);
            State.ResetRun();
            State.playerName = "";
            Stage.Restore(null);
            Runner.backlog.Clear();
            var engine = NewEngine();
            if (!string.IsNullOrEmpty(startKnot)) engine.JumpTo(startKnot);
            Runner.Begin(engine);
        }

        public void Continue()
        {
            // 직접 저장한 것이 있으면 그것을, 없으면 자동 저장을 연다
            string slot = State.SlotExists(SaveNames.Slot(1)) ? SaveNames.Slot(1) : SaveNames.Auto;
            LoadSlot(slot);
        }

        void LoadSlot(string slot)
        {
            if (string.IsNullOrEmpty(storyJson)) return;
            panel.Close();
            if (Runner.Load(slot, NewEngine))
            {
                title.Hide();
                SetMenuVisible(true);
                toast.Show("불러왔다.");
            }
            else toast.Show("저장한 것이 없다.");
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- 미리보기 (에디터에서 화면을 그림 파일로 뽑을 때) ----------
        /// <summary>플레이하지 않고 화면을 조립해 이야기를 n줄 진행한 모습을 만든다.</summary>
        public void BootPreview(Camera cam, int scale, int lines, string knot = "")
        {
            Boot(new MemorySaveStorage());
            Canvas.renderMode = RenderMode.ScreenSpaceCamera;
            Canvas.worldCamera = cam;
            Canvas.planeDistance = 1f;
            var scaler = Canvas.GetComponent<PixelCanvasScaler>();
            scaler.forcedScale = scale;
            scaler.Apply();
            SetMenuVisible(true);
            if (lines == 0 || string.IsNullOrEmpty(storyJson))
            {
                ShowTitle();
                return;
            }
            var engine = NewEngine();
            if (!string.IsNullOrEmpty(knot)) engine.JumpTo(knot);
            Runner.PreviewAdvance(engine, lines);
        }

        public void PreviewOpenPanel(string which)
        {
            toast.Hide();
            if (which == "ledger") nameInput.PreviewSmeared("", 0f);
            else if (which == "ledger_done") nameInput.PreviewSmeared(NameInputView.DefaultName, 1f);
            else if (which == "choices") { ChoiceView.Instant = true; Runner.PreviewShowChoices(); }
            else if (which == "words") wordbook.ShowInstant();
            else if (which == "pause") system.PreviewPause();
            else if (which == "chapter") moments.PreviewChapter("1", "봄", "당번", "lostfound_morning");
            else if (which == "settings") system.OpenSettings();
            else if (which == "slots") system.OpenSlotsFromTab(false);
            else if (which == "shelf") Panels.ShowShelf(panel, State);
            else if (which == "shelf_story")
            {
                // 가장 긴 사연을 펼친 모습 (설명 칸이 넘치지 않는지 보는 용도)
                Panels.ShowShelf(panel, State);
                string longest = "";
                foreach (var it in State.items.all) if (it.story != null && it.story.Length > longest.Length) longest = it.story;
                panel.SetFooter(longest);
            }
            else if (which == "journal")
            {
                var jv = JournalView.Create(Canvas.transform.Find("Screen"));
                jv.PreviewInstant("당번 일지 · 봄", new[]
                {
                    "【본 것】",
                    "개학 날부터 아무도 나를 보지 못한다. 출석부에는 내 번호만 빈 줄로 남는다.",
                    "나를 보는 사람은 셋. 교환학생 미즈키 하루, 반장 강여름, 3학년 백가을 선배. 그리고 고양이 보리.",
                    "장부 당번 칸에 이름을 쓰면 번진다. 3월 4일부터 하루도 빠짐없이.",
                    "【모르는 것】",
                    "겨울방학에 나한테 무슨 일이 있었는지. 방학이 통째로 떠오르지 않는다.",
                    "왜 하필 그 셋인지.",
                    "【남은 시간】",
                    "겨울방학에 구관이 헐린다. 주인을 못 찾은 물건은 12월까지 반출 아니면 폐기.",
                });
            }
            else if (which == "log")
            {
                // 미리보기는 대사를 건너뛰어 기록이 비므로, 비었으면 본편 대사 몇 줄로 채워 보여 준다
                var lines = Runner.backlog.Count > 0 ? (System.Collections.Generic.IList<string>)Runner.backlog : new[]
                {
                    "확인하고, 연체 일수를 세고, 나를 본다.",
                    "<color=#B2453A>가을</color>  21일 연체. 당번 군이 빌린 건 아니지?",
                    "<color=#B2453A>가을</color>  농담이야. 대출 기록은 2학년 4반으로 되어 있어.",
                    "농담이라고 말해 주지 않았으면 끝까지 몰랐을 거다.",
                    "문이 열리고 하루가 들어온다. 어깨가 젖었다. 나를 보고 걸음이 빨라지려다, 대출대의 3학년을 보고 멈춘다.",
                    "<color=#B2453A>하루</color>  저기. 한국말, 공부하는 책…… 있어요?",
                };
                Panels.ShowBacklog(panel, lines);
            }
            else if (which == "item_gain")
            {
                // 물건이 들어온 순간: 도장이 찍힌 꼬리표와, 선반 단추의 빨간 점
                State.GetItem("umbrella_blue");
                moments.PreviewGained("파란 우산");
                menu.SetBadge("shelf", true);
            }
            else if (which == "people" || which == "people_yeoreum" || which == "map" || which == "map_title" || which == "map_ch1" || which == "map_route" || which == "route_choice")
            {
                // 미리보기용 진행 기록: 2장까지 지나고, 하루 루트를 해피로 끝낸 뒤 여름 루트 3장 중간
                var m = State.meta;
                foreach (var c in State.characters.all) if (c.id != "mom") State.Meet(c.id);
                State.ReachChapter(3);
                foreach (var k in new[] { "ch1_01_lostfound", "ch1_02_arrival", "ch1_03_wordbook", "ch1_04_track", "ch1_05_snackbar", "ch1_06_handover", "ch1_06a_trace", "ch1_06b_owner", "ch1_07_library", "ch1_08_shelter", "ch1_09_notice", "ch1_end",
                    "ch1_free", "ch1_fh1", "ch1_fy1", "ch2_free", "ch2_fh1", "ch2_fg1", "ch2_04b_rain",
                    "ch2_01_committee", "ch2_02_seat34", "ch2_02b_desk", "ch2_03_exchange", "ch2_04_archive", "ch2_05_birthday", "ch2_06_bori", "ch2_06a_low", "ch2_06_bori.stairs", "ch2_07_letter", "ch2_days", "ch2_dh1", "ch2_dh2", "ch2_dy1",
                    "ch2_08_eve", "ch2_09_festival", "ch2_10_fireworks", "ch2_10_fireworks.with_haru", "ch2_11_return", "ch2_12_back", "ch2_12_haru", "ch2_dy2", "ch2_dy3", "ch2_10_fireworks.with_yeoreum", "ch2_12_yeoreum",
                    "h3_01_search", "h3_02_cranes", "h3_03_dictation", "h3_03b_palm", "h3_04_sea", "h3_05_drift", "h3_06_photo", "h3_07_hospital", "h3_08_phantom", "h3_06k_kimjang", "h3_07k_alone", "h3_08k_lie", "h3_09_resolve",
                    "h4_01_call", "h4_02_promise", "h4_03_lastnight", "h4_03_words", "y3_01_report", "y3_02_relay", "y3_03_tteokbokki", "y3_04_notebook" })
                    State.SeeScene(k);
                // 지나간 장면의 선택지는 회차마다 한 가지씩 고른 것으로 (지도에 칠한 말과 흐린 말이 섞이게)
                int pi = 0;
                foreach (var p in FlowChoices.All)
                    if (State.SceneSeen(p.knot) && p.texts.Count > 0) State.RecordPick(p.knot, p.texts[(pi++) % p.texts.Count]);
                // 갈림길은 지나간 갈래의 말을 고른 것으로 (하루 루트는 두 회차: 마주하기와 곁에 두기)
                foreach (var (knot, target) in new[] { ("ch1_06_handover", "ch1_06a_trace"), ("ch1_06_handover", "ch1_06b_owner"), ("ch2_02_seat34", "ch2_02b_desk"),
                    ("ch2_06_bori", "ch2_06a_low"), ("h3_05_drift", "h3_06_photo"), ("h3_05_drift", "h3_06k_kimjang") })
                    foreach (var p in FlowChoices.In(knot))
                    {
                        if (!p.fork) continue;
                        int i = p.targets.IndexOf(target);
                        if (i < 0) i = target.Contains("k_") ? 1 : 0;   // 선택지 뒤에서 변수로 갈리는 루트 갈림길: 위가 마주하기, 아래가 곁에 두기
                        State.RecordPick(knot, p.texts[i]);
                    }
                State.EnterRoute("haru"); State.EnterRoute("yeoreum");
                State.RecordEnding("H2"); State.RecordEnding("H1");
                State.returned.Add("baton");
                if (Runner.Engine != null) { Runner.Engine.SetVar("aff_haru", 5); Runner.Engine.SetVar("aff_yeoreum", 3); Runner.Engine.SetVar("aff_gaeul", 2); Runner.Engine.SetVar("route", "yeoreum"); }
                if (which == "people") people.Open("haru");
                else if (which == "people_yeoreum") people.Open("yeoreum");
                else if (which == "map") routeMap.Open();
                else if (which == "map_ch1") { routeMap.Open(); routeMap.PreviewSelect("ch1_06a_trace"); }
                else if (which == "map_route") { routeMap.Open(); routeMap.PreviewSelect("h3_06k_kimjang"); }
                else if (which == "map_title")
                {
                    // 처음 화면의 [갈림길부터]로 연 지도: 2장의 첫머리부터 다시 하기
                    title.Show(true, true);
                    State.WriteSlot(SaveNames.BranchAt("c2"), new SlotSave { inkState = "{}", label = "" });
                    routeMap.Open();
                    routeMap.PreviewSection("2장");
                }
                else
                {
                    // 2장 끝, 반장이 돌아온 순간 (#routein:yeoreum)
                    RouteChoiceView.Instant = true;
                    var e = routeChoice.Announce("yeoreum", State, id => id == "haru" ? 5 : id == "yeoreum" ? 9 : 4);
                    while (e.MoveNext()) { }
                }
                Modal.OpenCount = 0;
            }
            else if (which == "ending") { SetMenuVisible(false); endingCard.Show("H2", 1, 0, true, null); Modal.OpenCount = 0; }
        }
    }
}
