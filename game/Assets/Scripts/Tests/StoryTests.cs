using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace PixelVN.Tests
{
    /// <summary>
    /// 원고(Assets/Resources/Story)를 실제로 컴파일하고 끝까지 돌려 본다.
    /// 원고를 고친 뒤 이 테스트를 돌리면 Ink 문법 오류, 없는 단어키, 없는 아이템 ID가 바로 드러난다.
    /// </summary>
    public class StoryTests
    {
        static string StoryDir => Path.Combine(Application.dataPath, "Resources/Story");

        sealed class FileHandler : Ink.IFileHandler
        {
            public string ResolveInkFilename(string includeName) => Path.Combine(StoryDir, includeName);
            public string LoadInkFileContents(string fullFilename) => File.ReadAllText(fullFilename);
        }

        static string compiledCache;

        static string Compile()
        {
            if (compiledCache != null) return compiledCache;
            var errors = new List<string>();
            var compiler = new Ink.Compiler(File.ReadAllText(Path.Combine(StoryDir, "main.ink")), new Ink.Compiler.Options
            {
                sourceFilename = "main.ink",
                fileHandler = new FileHandler(),
                errorHandler = (msg, type) => { if (type == Ink.ErrorType.Error) errors.Add(msg); },
            });
            var story = compiler.Compile();
            Assert.IsEmpty(errors, "Ink 컴파일 오류:\n" + string.Join("\n", errors));
            Assert.NotNull(story);
            compiledCache = story.ToJson();
            return compiledCache;
        }

        static GameState NewState(ISaveStorage storage = null) => new GameState(
            WordDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "words.json"))),
            ItemDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "items.json"))),
            storage ?? new MemorySaveStorage());

        /// <summary>선택지마다 pick이 정한 번호를 골라 끝까지 간다. 지나간 줄을 돌려준다.</summary>
        /// <summary>공통 루트(1~2장)만 플레이한다. 2장 끝의 갈림길에서 루트를 고른 데서 멈춘다.</summary>
        static List<StoryStep> PlayCommon(StoryEngine engine, System.Func<List<ChoiceOption>, int> pick) => Play(engine, pick, 20000, true);

        static List<StoryStep> Play(StoryEngine engine, System.Func<List<ChoiceOption>, int> pick, int maxSteps = 20000, bool untilRoute = false)
        {
            var steps = new List<StoryStep>();
            int guard = 0;
            while (guard++ < maxSteps)
            {
                if (untilRoute && engine.GetString("route") != "") break;
                if (engine.CanContinue) steps.Add(engine.Next());
                else if (engine.HasChoices) engine.Choose(pick(engine.Choices()));
                else break;
            }
            Assert.Less(guard, maxSteps, "이야기가 끝나지 않습니다 (무한 반복?)");
            return steps;
        }

        [Test]
        public void Story_Compiles()
        {
            Assert.IsNotEmpty(Compile());
        }

        [Test]
        public void DevScene_RightItem_GivesPieceAndWord()
        {
            var state = NewState();
            var engine = new StoryEngine(Compile(), state);
            engine.JumpTo("dev_test");
            var steps = Play(engine, choices => 0);

            Assert.IsEmpty(engine.errors);
            Assert.AreEqual(1, engine.GetInt("piece"), "맞는 물건을 건네면 조각이 하나 오른다");
            Assert.IsTrue(state.Knows("arigatou"));
            Assert.IsTrue(state.HasItem("wordbook_haru"));
            Assert.Contains("DEV", state.meta.seenEndings);
            Assert.IsTrue(steps.Any(s => s.HasText && s.line.speaker == "haru"));
            Assert.IsTrue(steps.Any(s => s.commands.Any(c => c.name == "show" && c.Arg(0) == "haru")));
        }

        [Test]
        public void DevScene_WrongItem_IsNotADeadEnd()
        {
            var state = NewState();
            var engine = new StoryEngine(Compile(), state);
            engine.JumpTo("dev_test");
            // 건네주기에서는 마지막 후보(엉뚱한 물건)를 고른다
            Play(engine, choices => choices.Any(c => c.IsGive) ? choices.Last().index : 0);
            Assert.IsEmpty(engine.errors);
            Assert.AreEqual(0, engine.GetInt("piece"));
            Assert.IsTrue(engine.Finished, "틀려도 장면은 끝까지 이어져야 한다");
        }

        [Test]
        public void FirstDayLine_KeepsYakusokuLocked()
        {
            var state = NewState();
            var engine = new StoryEngine(Compile(), state);
            Play(engine, choices => 0);                 // 본편을 처음부터 끝까지
            engine.JumpTo("dev_test");
            Play(engine, choices => 0);                 // 시험 장면도
            Assert.IsFalse(state.Knows("yakusoku"), "yakusoku는 진엔딩 전에 풀리면 안 된다");
            Assert.IsFalse(state.Learn("yakusoku"));
        }

        [Test]
        public void GiveChoices_AreMarkedAsGive()
        {
            var engine = new StoryEngine(Compile(), NewState());
            engine.JumpTo("dev_test");
            while (engine.CanContinue) engine.Next();
            var choices = engine.Choices();
            Assert.AreEqual(3, choices.Count);
            Assert.IsTrue(choices.All(c => c.IsGive));
            Assert.AreEqual("wordbook_haru", choices[0].giveItemId);
            StringAssert.DoesNotContain("#", choices[0].text);
        }

        [Test]
        public void SaveAndLoad_ContinuesFromTheSameLine()
        {
            var storage = new MemorySaveStorage();
            var state = NewState(storage);
            var engine = new StoryEngine(Compile(), state);
            engine.JumpTo("dev_test");
            for (int i = 0; i < 5; i++) engine.Next();
            string saved = engine.SaveState();
            string expected = engine.Next().line.segs[0].text;

            var state2 = NewState(storage);
            var engine2 = new StoryEngine(Compile(), state2);
            engine2.LoadState(saved);
            Assert.AreEqual(expected, engine2.Next().line.segs[0].text);
        }

        // ---------- 본편 ----------
        [Test]
        public void Chapter1_PlaysToTheEnd_WhicheverChoice([Values(0, 1, 2)] int pickMode)
        {
            // 0: 늘 첫 선택지, 1: 늘 마지막 선택지, 2: 번갈아
            var state = NewState();
            var engine = new StoryEngine(Compile(), state);
            int n = 0;
            var steps = PlayCommon(engine, choices =>
                pickMode == 0 ? choices[0].index : pickMode == 1 ? choices.Last().index : choices[n++ % choices.Count].index);
            Assert.IsEmpty(engine.errors);
            Assert.AreNotEqual("", engine.GetString("route"), "2장 끝의 갈림길까지 가야 한다");
            Assert.IsTrue(state.Knows("arigatou"), "1장 #3에서 arigatou를 배워야 한다");
            Assert.IsTrue(state.Knows("touban"));
            Assert.IsTrue(state.Knows("neko"));
            Assert.IsTrue(state.Knows("karai") && state.Knows("oishii") && state.Knows("gomen") && state.Knows("daijoubu"), "1장의 필수 단어를 모두 배워야 한다");
            Assert.IsFalse(state.HasItem("wordbook_haru"), "돌려준 수첩은 선반에서 사라져야 한다");
            Assert.IsFalse(state.HasItem("nametag_pe"), "돌려준 이름표는 선반에서 사라져야 한다");
            Assert.IsTrue(state.HasItem("umbrella_blue"));
            Assert.AreEqual(0, engine.GetInt("piece"), "공통 루트에서는 조각이 오르지 않는다");
            int aff = engine.GetInt("aff_haru") + engine.GetInt("aff_yeoreum") + engine.GetInt("aff_gaeul");
            Assert.LessOrEqual(aff, 80, "공통 루트의 호감도 합 (2026-12-01 세 번째: 방과 후 장면이 들어와 한 사람에게 몰면 20 남짓)");
            foreach (var key in new[] { "mamoru", "kuru", "demo", "zutto", "aitai", "tomodachi", "hanabi", "tegami", "issho", "ashita", "mata", "kirei", "tanoshii", "wakaru", "matsuri" })
                Assert.IsTrue(state.Knows(key), "2장이 끝나면 알아야 하는 단어: " + key + " (docs/13 3-2절)");
            Assert.IsTrue(state.HasItem("news_clip") && state.HasItem("photo_festival"), "2장이 끝나면 선반에 기사와 사진이 있어야 한다 (docs/13 3-3절)");
            Assert.IsFalse(state.HasItem("old_letter_jp") || state.HasItem("letter_note"), "편지는 선생님에게 돌아갔다");
            Assert.AreNotEqual("", engine.GetString("fw_partner"), "불꽃놀이 상대가 정해져야 한다");
            Assert.AreNotEqual("", engine.GetString("route"), "2장 끝에서 루트가 정해져야 한다");
            Assert.IsTrue(steps.Any(s => s.HasText && s.line.speaker == "gaeul"), "가을이 나와야 한다");
            Assert.IsTrue(steps.Any(s => s.HasText && s.line.speaker == "grandma"), "할머니가 나와야 한다");
            var shown = steps.Where(s => s.HasText).Select(s => LineRenderer.ToPlainText(s.line, k => false)).ToList();
            Assert.AreEqual(3, shown.Count(l => l == "やくそく、まもりにきたよ"), "첫날 대사는 #2, #9, #12에서 세 번 나온다");
            var seen = steps.Where(s => s.HasText).Select(s => LineRenderer.ToPlainText(s.line, state.Knows)).ToList();
            Assert.Contains("쭉, 만나고 싶었어.", seen, "#16에서 뜻을 배운 뒤 그 말이 끝까지 들려야 한다");
            // 주인공에게 말을 거는 것은 하루, 여름, 가을, 보리뿐이다. 다른 화자가 그를 "당번"이라고 불러 세우면 안 된다
            // ("당번이 없는 줄 알았는데"처럼 당번 이야기를 하는 것은 괜찮다)
            foreach (var s in steps)
            {
                if (!s.HasText || !(s.line.speaker == "teacher" || s.line.speaker == "mom" || s.line.speaker == "grandma")) continue;
                string said = LineRenderer.ToPlainText(s.line, k => true);
                Assert.IsFalse(said.StartsWith("당번,") || said.StartsWith("당번.") || said.Contains("당번아") || said.Contains("당번 군"),
                    "그를 볼 수 없는 사람이 그를 부른다: " + said);
            }
        }

        [Test]
        public void Chapter1_FirstDayLine_IsAllJapanese()
        {
            // 1장 #2의 첫날 대사는 전부 원문으로 들려야 한다 (아직 배운 단어가 없다)
            var state = NewState();
            var engine = new StoryEngine(Compile(), state);
            StoryStep first = null;
            int guard = 0;
            while (first == null && guard++ < 500)
            {
                if (engine.CanContinue)
                {
                    var step = engine.Next();
                    if (step.HasText && step.line.WordKeys().Contains("yakusoku")) first = step;
                }
                else if (engine.HasChoices) engine.Choose(0);
                else break;
            }
            Assert.NotNull(first, "첫날 대사를 찾지 못했습니다");
            Assert.AreEqual("haru", first.line.speaker);
            Assert.AreEqual("やくそく、まもりにきたよ", LineRenderer.ToPlainText(first.line, state.Knows));
        }

        [Test]
        public void Chapter1_SecondRun_HearsMoreFromTheStart()
        {
            // 2회차: 단어장이 남아 있으면 첫날 대사가 더 들리고, 독백과 안내문도 그에 맞게 달라진다
            var storage = new MemorySaveStorage();
            var first = NewState(storage);
            first.Learn("mamoru");
            first.Learn("kuru");
            first.Learn("arigatou");

            var state = NewState(storage);
            var engine = new StoryEngine(Compile(), state);
            var steps = PlayCommon(engine, choices => 0);
            var lines = steps.Where(s => s.HasText).Select(s => LineRenderer.ToPlainText(s.line, state.Knows)).ToList();

            Assert.Contains("やくそく、지키러 왔어", lines, "첫날 대사에서 아는 단어는 번역으로 들려야 한다");
            Assert.IsTrue(lines.Any(l => l.StartsWith("지키러 왔다고 했다")), "2회차용 독백이 나와야 한다");
            Assert.IsFalse(lines.Any(l => l.Contains("제대로 듣지도 못했다")), "1회차용 독백이 나오면 안 된다");
            Assert.IsTrue(lines.Any(l => l == "당번. とうばん. ……소리, 비슷해."), "단어를 가르치는 줄은 배운 뒤에도 원문으로 남는다");
            Assert.IsTrue(lines.Any(l => l.StartsWith("지키러 왔다는 것까지는 알아듣는다")), "#9의 독백도 2회차용으로 바뀌어야 한다");
            Assert.AreEqual(3, lines.Count(l => l == "やくそく、지키러 왔어"), "첫날 대사는 #2, #9, #12에서 세 번 나온다");
            Assert.IsTrue(lines.Any(l => l == "고양이. "  || l == "ねこ."), "고양이를 가르치는 줄은 원문으로 남는다");
            Assert.IsFalse(state.Knows("yakusoku"));
        }

        // ---------- 원고 점검 ----------
        static IEnumerable<string> InkFiles() => Directory.GetFiles(StoryDir, "*.ink");

        [Test]
        public void EveryWordKeyInScript_ExistsInWordsJson()
        {
            var words = WordDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "words.json")));
            var rx = new Regex(@"\[\[[^=\]]+=[^=\]]+=([^=\]]+)\]\]");
            var learnRx = new Regex("learn\\(\"([^\"]+)\"\\)");
            var missing = new List<string>();
            foreach (var file in InkFiles())
            {
                string text = File.ReadAllText(file);
                foreach (Match m in rx.Matches(text))
                    if (words.Find(m.Groups[1].Value.Trim()) == null) missing.Add(Path.GetFileName(file) + ": " + m.Groups[1].Value);
                foreach (Match m in learnRx.Matches(text))
                    if (words.Find(m.Groups[1].Value) == null) missing.Add(Path.GetFileName(file) + ": learn " + m.Groups[1].Value);
            }
            Assert.IsEmpty(missing, "words.json에 없는 단어키:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EveryItemIdInScript_ExistsInItemsJson()
        {
            var items = ItemDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "items.json")));
            var rx = new Regex("(?:#give:|get_item\\(\"|has_item\\(\")([a-z0-9_]+)");
            var missing = new List<string>();
            foreach (var file in InkFiles())
                foreach (Match m in rx.Matches(File.ReadAllText(file)))
                    if (items.Find(m.Groups[1].Value) == null) missing.Add(Path.GetFileName(file) + ": " + m.Groups[1].Value);
            Assert.IsEmpty(missing, "items.json에 없는 아이템 ID:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EveryItemWord_ExistsInWordsJson()
        {
            var words = WordDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "words.json")));
            var items = ItemDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "items.json")));
            foreach (var item in items.all)
                foreach (var key in item.words ?? new string[0])
                    Assert.NotNull(words.Find(key), item.id + "의 단어 " + key + "가 words.json에 없습니다");
        }

        [Test]
        public void Script_DoesNotUsePipeInText()
        {
            // Ink는 본문의 | 를 문법 오류로 처리한다. 알아듣기 표기는 [[원문=번역=키]] 로 쓴다
            foreach (var file in InkFiles())
                foreach (var line in File.ReadAllLines(file))
                    if (line.Contains("[[")) StringAssert.DoesNotContain("|", line, Path.GetFileName(file) + ": " + line);
        }

        [Test]
        public void ProtagonistName_NeverAppearsInScript()
        {
            // 진엔딩 전까지 주인공의 이름은 원고에 나오지 않는다. 기본값 "한결"이 대사에 박혀 있으면 안 된다
            foreach (var file in InkFiles())
                foreach (var line in File.ReadAllLines(file))
                    if (!line.StartsWith("VAR player_name"))   // 기본값 선언 한 줄만 예외
                        StringAssert.DoesNotContain("한결", line, Path.GetFileName(file));
        }
    
        // ---------- 인물 수첩·갈림길 (2026-12-01) ----------
        [Test]
        public void Characters_JsonIsValid()
        {
            var chars = CharacterDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "characters.json")));
            var items = ItemDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "items.json")));
            Assert.GreaterOrEqual(chars.all.Count, 5);
            var state = NewState();
            foreach (var c in chars.all)
            {
                Assert.IsNotEmpty(c.name, c.id);
                Assert.IsTrue(ColorUtility.TryParseHtmlString(c.color, out _), c.id + " 색: " + c.color);
                if (c.items != null)
                    foreach (var id in c.items) Assert.NotNull(items.Find(id), c.id + ": items.json에 없는 물건 " + id);
                if (c.notes != null)
                    foreach (var n in c.notes)
                    {
                        string w = n.when ?? "";
                        bool known = w == "" || Regex.IsMatch(w, "^(ch[1-4]|route:(haru|yeoreum|gaeul|true)|clear:(haru|yeoreum|gaeul)|end:[HYGT][123]?|scene:[a-z0-9_]+)$");
                        Assert.IsTrue(known, c.id + ": 모르는 조건 " + w);
                        StringAssert.DoesNotContain("조각", n.text, "조각은 작중에 쓰지 않는 말");
                    }
            }
        }

        [Test]
        public void Characters_ScenesInConditionsExist()
        {
            var engine = new StoryEngine(Compile(), NewState());
            var knots = new HashSet<string>(engine.KnotNames());
            var chars = CharacterDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "characters.json")));
            foreach (var c in chars.all)
                if (c.notes != null)
                    foreach (var n in c.notes)
                        if (n.when != null && n.when.StartsWith("scene:"))
                            Assert.IsTrue(knots.Contains(n.when.Substring(6)), c.id + ": 없는 장면 " + n.when);
            Assert.IsTrue(knots.Contains("h3_01_search") && knots.Contains("ch2_11_return"), "KnotNames가 장면을 못 찾음");
        }

        // ---------- 호감으로 저절로 갈림 (2026-12-01 세 번째, docs/16) ----------
        static Dictionary<string, string> whoCache;
        /// <summary>선택지 "knot|문구" → 그 선택지가 호감을 올리는 사람 (원고에서 뽑음).</summary>
        static Dictionary<string, string> Who()
        {
            if (whoCache != null) return whoCache;
            whoCache = new Dictionary<string, string>();
            foreach (var f in Directory.GetFiles(StoryDir, "*.ink"))
                foreach (var p in FlowChoices.Parse(File.ReadAllText(f)))
                    for (int i = 0; i < p.texts.Count; i++) whoCache[p.knot + "|" + p.texts[i]] = p.who[i];
            return whoCache;
        }
        static string WhoOf(ChoiceOption o) => Who().TryGetValue(o.knot + "|" + o.text, out var w) ? w : "";

        /// <summary>한 사람에게만 다가가는 선택을 하면(다른 사람에게는 무난한 선택), 3장 끝에 그 사람이 돌아와 그 사람의 루트로 들어간다.</summary>
        [Test]
        public void CommonRoute_AffectionDecidesWhoComesBack([Values("haru", "yeoreum", "gaeul")] string who)
        {
            var state = NewState();
            var engine = new StoryEngine(Compile(), state);
            bool sawPersonPick = false;
            PlayCommon(engine, choices =>
            {
                if (choices.Any(c => c.IsRoute || (c.IsBranch && c.branchId != "fork"))) sawPersonPick = true;   // #branch:fork 는 사람이 아니라 갈래를 고르는 갈림길 (docs/17)
                var mine = choices.FirstOrDefault(c => WhoOf(c) == who);
                if (mine != null) return mine.index;
                var plain = choices.FirstOrDefault(c => WhoOf(c) == "");
                return (plain ?? choices[0]).index;
            });
            Assert.IsEmpty(engine.errors);
            Assert.IsFalse(sawPersonPick, "누구에게 갈지, 누구의 루트로 갈지 직접 고르는 선택지는 없어야 한다");
            Assert.AreEqual(who, engine.GetString("route"), "가장 가까워진 사람의 루트로 들어가야 한다");
            Assert.AreEqual(who, engine.GetString("fw_partner"), "불꽃놀이도 그 사람과 본다");
            foreach (var other in new[] { "haru", "yeoreum", "gaeul" })
                if (other != who) Assert.Greater(engine.GetInt("aff_" + who), engine.GetInt("aff_" + other), who + "의 호감이 가장 높아야 한다");
        }

        /// <summary>세 사람 모두에게 다가가는 선택을 하면 셋이 같이 돌아와 진 루트로 간다. 클리어 기록은 필요 없다.</summary>
        [Test]
        public void CommonRoute_EveryoneClose_GoesTrueRoute()
        {
            var state = NewState();
            var engine = new StoryEngine(Compile(), state);
            PlayCommon(engine, choices =>
            {
                // 지금 호감이 가장 낮은 사람에게 다가가는 말을 고른다
                ChoiceOption best = null; int bestAff = int.MaxValue;
                foreach (var c in choices)
                {
                    var w = WhoOf(c);
                    if (w == "") continue;
                    int a = engine.GetInt("aff_" + w);
                    if (a < bestAff) { best = c; bestAff = a; }
                }
                return (best ?? choices[0]).index;
            });
            Assert.IsEmpty(engine.errors);
            Assert.AreEqual("true", engine.GetString("route"), "세 사람과 고르게 가까워지면 진 루트로 가야 한다 (h/y/g = "
                + engine.GetInt("aff_haru") + "/" + engine.GetInt("aff_yeoreum") + "/" + engine.GetInt("aff_gaeul") + ")");
        }

        [Test]
        public void CommonRoute_FirstChoicesOnly_DoesNotReachTrueRoute()
        {
            // 아무 생각 없이 첫 선택지만 고르면 진 루트에 닿지 않는다 (진 루트는 세 사람 모두에게 다가가야 열린다)
            var engine = new StoryEngine(Compile(), NewState());
            PlayCommon(engine, choices => choices[0].index);
            Assert.AreNotEqual("true", engine.GetString("route"));
            Assert.AreNotEqual("", engine.GetString("route"));
        }

        [Test]
        public void FreeTime_GoesToTheClosestPerson()
        {
            var engine = new StoryEngine(Compile(), NewState());
            engine.SetVar("aff_haru", 2); engine.SetVar("aff_yeoreum", 5); engine.SetVar("aff_gaeul", 3);
            Assert.AreEqual("yeoreum", engine.story.EvaluateFunction("free_pick", 0, 0, 0));
            // 반장과 한 번 보냈으면 점수가 2 깎여서 선배 차례
            Assert.AreEqual("gaeul", engine.story.EvaluateFunction("free_pick", 0, 1, 0));
            // 반장에게 훨씬 마음을 썼으면 또 반장
            engine.SetVar("aff_yeoreum", 9);
            Assert.AreEqual("yeoreum", engine.story.EvaluateFunction("free_pick", 0, 1, 0));
            // 모두 같으면 하루부터
            engine.SetVar("aff_haru", 3); engine.SetVar("aff_yeoreum", 3); engine.SetVar("aff_gaeul", 3);
            Assert.AreEqual("haru", engine.story.EvaluateFunction("free_pick", 0, 0, 0));
        }

        [Test]
        public void FlowChoices_FileIsUpToDate()
        {
            // 흐름 지도의 선택지 문구는 준비 도구(ProjectSetup)가 원고에서 뽑아 둔 파일이다. 원고를 고친 뒤 다시 뽑지 않으면 어긋난다
            var all = new List<FlowChoicePoint>();
            foreach (var f in Directory.GetFiles(StoryDir, "*.ink")) all.AddRange(FlowChoices.Parse(File.ReadAllText(f)));
            var path = Path.Combine(StoryDir, "flow_choices.json");
            Assert.IsTrue(File.Exists(path), "flow_choices.json 이 없습니다. 준비 도구를 돌리세요");
            Assert.AreEqual(FlowChoices.ToJson(all), File.ReadAllText(path), "flow_choices.json 이 원고와 다릅니다. 준비 도구를 다시 돌리세요");
            // 사람을 고르는 선택지가 없어야 한다
            foreach (var p in all)
                foreach (var t in p.texts)
                    Assert.IsFalse(Regex.IsMatch(t, "(하루|반장|선배)(에게 간다| 옆에 앉는다|와 .*본다|과 .*돈다)"), "사람을 고르는 선택지: " + p.knot + " " + t);
        }

        [Test]
        public void FlowGraph_ScenesExistInScript()
        {
            var all = new List<FlowChoicePoint>();
            foreach (var f in Directory.GetFiles(StoryDir, "*.ink")) all.AddRange(FlowChoices.Parse(File.ReadAllText(f)));
            FlowChoices.Use(all);
            FlowGraph.Rebuild();
            var engine = new StoryEngine(Compile(), NewState());
            var knots = new HashSet<string>(engine.KnotNames());
            foreach (var n in FlowGraph.Nodes)
            {
                if (n.kind == FlowKind.Ending) { Assert.IsTrue(Endings.Exists(n.id), "없는 엔딩: " + n.id); continue; }
                foreach (var k in n.knots)
                    Assert.IsTrue(knots.Contains(k.Split('.')[0]), "흐름 지도의 장면이 원고에 없다: " + k + " (" + n.id + ")");
            }
            foreach (var e in FlowGraph.Edges)
                Assert.IsTrue(FlowGraph.Find(e.a) != null && FlowGraph.Find(e.b) != null, "이어지지 않는 선: " + e.a + " → " + e.b);
            // 노드 안에 글이 있다: 장면은 제목, 선택지는 문구
            Assert.IsTrue(FlowGraph.Nodes.Any(n => n.kind == FlowKind.Option && n.title.Length > 0), "선택지 문구 노드가 있어야 한다");
            Assert.AreEqual(FlowKind.Affection, FlowGraph.Find("pool_c1").kind);
            Assert.AreEqual(FlowKind.Affection, FlowGraph.Find("d_lock").kind);
            Assert.AreEqual("return", FlowGraph.Find("d_lock").jump);
            Assert.AreEqual("ch2_10_fireworks.with_haru", FlowGraph.NodeAt("ch2_10_fireworks", "ch2_10_fireworks.with_haru").id);
            // 갈림길: 고른 말 상자(Option)에서 서로 다른 장면으로 선이 갈라진다 (docs/17)
            foreach (var branch in new[] { "ch1_06a_trace", "ch1_06b_owner", "ch2_02a_roster", "ch2_02b_desk", "ch2_06a_low", "ch2_06b_out", "ch2_06c_store",
                "h3_06_photo", "h3_06k_kimjang", "y3_06_halfpin", "y3_06k_dawn", "g3_06_bookmark", "g3_06k_today", "t3_06_ward", "t3_06b_wait" })
            {
                Assert.IsNotNull(FlowGraph.Find(branch), "흐름 지도에 갈래 장면이 없다: " + branch);
                Assert.IsTrue(FlowGraph.Edges.Any(e => e.b == branch && FlowGraph.Find(e.a)?.kind == FlowKind.Option),
                    "갈래 장면 앞에 고른 말 상자가 없다 (원고의 선택지가 그 장면으로 가는지 확인): " + branch);
            }
            // 판정 마름모에서 엔딩 셋으로 갈라진다
            Assert.AreEqual(3, FlowGraph.Edges.Count(e => e.a == "judge_haru"));
            // 노드끼리 겹치지 않는다
            var boxes = FlowGraph.Nodes.Where(n => !n.IsDiamond).ToList();
            for (int i = 0; i < boxes.Count; i++)
                for (int j = i + 1; j < boxes.Count; j++)
                {
                    var p = boxes[i]; var q = boxes[j];
                    bool overlap = p.x < q.Right && q.x < p.Right && p.y - p.h / 2 < q.y + q.h / 2 && q.y - q.h / 2 < p.y + p.h / 2;
                    Assert.IsFalse(overlap, "흐름 지도의 노드가 겹친다: " + p.id + " / " + q.id);
                }
        }
    }
}
