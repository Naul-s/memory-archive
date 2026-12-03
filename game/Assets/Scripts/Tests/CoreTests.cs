using System.Linq;
using NUnit.Framework;

namespace PixelVN.Tests
{
    public class LineParserTests
    {
        [Test]
        public void Speaker_IsSplitFromBody()
        {
            var line = LineParser.Parse("haru: 이거…… 당번 거?");
            Assert.AreEqual("haru", line.speaker);
            Assert.AreEqual("이거…… 당번 거?", line.segs[0].text);
        }

        [Test]
        public void Narration_HasNoSpeaker()
        {
            var line = LineParser.Parse("아무도 내 이름을 부르지 않는다.");
            Assert.AreEqual("", line.speaker);
            Assert.AreEqual(1, line.segs.Count);
        }

        [Test]
        public void UnknownWordBeforeColon_IsNotASpeaker()
        {
            // 화자 목록에 없는 영문 뒤의 쌍점은 본문이다
            var line = LineParser.Parse("note: 이건 본문");
            Assert.AreEqual("", line.speaker);
        }

        [Test]
        public void GuestSpeaker_UsesAtSign()
        {
            var line = LineParser.Parse("@간호사: 손목은 다 나았니?");
            Assert.AreEqual("@간호사", line.speaker);
            Assert.AreEqual("손목은 다 나았니?", line.segs[0].text);
        }

        [Test]
        public void Japanese_IsSplitIntoWords()
        {
            var line = LineParser.Parse("haru: <ja>[[ずっと=계속=zutto]]、[[会いたかった=만나고 싶었어=aitai]]</ja>");
            Assert.AreEqual(3, line.segs.Count);
            Assert.AreEqual(SegKind.JaWord, line.segs[0].kind);
            Assert.AreEqual("zutto", line.segs[0].key);
            Assert.AreEqual(SegKind.JaPlain, line.segs[1].kind);
            Assert.AreEqual("aitai", line.segs[2].key);
        }

        [Test]
        public void Understanding_ShowsOnlyKnownWordsTranslated()
        {
            var line = LineParser.Parse("haru: <ja>[[ずっと=계속=zutto]]、[[会いたかった=만나고 싶었어=aitai]]</ja>");
            Assert.AreEqual("ずっと、会いたかった", LineRenderer.ToPlainText(line, k => false));
            Assert.AreEqual("ずっと、만나고 싶었어", LineRenderer.ToPlainText(line, k => k == "aitai"));
            Assert.AreEqual("계속, 만나고 싶었어", LineRenderer.ToPlainText(line, k => true), "번역된 단어 뒤의 쉼표는 한국어 쉼표로");
        }

        [Test]
        public void Understanding_AddsSpaceBetweenTranslatedWords()
        {
            var line = LineParser.Parse("haru: <ja>[[やくそく=약속=yakusoku]]、[[まもりに=지키러=mamoru]][[きたよ=왔어=kuru]]</ja>");
            Assert.AreEqual("やくそく、지키러 왔어", LineRenderer.ToPlainText(line, k => k != "yakusoku"));
        }

        [Test]
        public void RawJapanese_WithoutBrackets_AlwaysStaysJapanese()
        {
            // 단어를 가르치는 줄은 [[ ]] 없이 써서, 배운 뒤에도 원문으로 남게 한다
            var line = LineParser.Parse("haru: 이거. <ja>ありがとう</ja>. 고마, 워요.");
            Assert.AreEqual("이거. ありがとう. 고마, 워요.", LineRenderer.ToPlainText(line, k => true));
        }

        [Test]
        public void FreshWord_GetsItsOwnColorOnce()
        {
            var line = LineParser.Parse("haru: <ja>[[ありがとう=고마워=arigatou]]</ja>");
            string fresh = LineRenderer.ToRichText(line, k => true, k => true);
            string old = LineRenderer.ToRichText(line, k => true, k => false);
            StringAssert.Contains(LineRenderer.NewColor, fresh);
            StringAssert.Contains(LineRenderer.KnownColor, old);
        }

        [Test]
        public void MixedKoreanAndJapanese_KeepsOrder()
        {
            var line = LineParser.Parse("haru: 그래도, <ja>[[ありがとう=고마워=arigatou]]</ja>.");
            Assert.AreEqual("그래도, ありがとう.", LineRenderer.ToPlainText(line, k => false));
            Assert.AreEqual(1f, LineRenderer.UnderstoodRatio(line, k => true));
        }
    }

    public class TagCommandTests
    {
        [Test]
        public void Show_HasThreeArguments()
        {
            var c = TagCommand.Parse("show:haru:neutral:center");
            Assert.AreEqual("show", c.name);
            CollectionAssert.AreEqual(new[] { "haru", "neutral", "center" }, c.args);
        }

        [Test]
        public void MissingArgument_FallsBack()
        {
            var c = TagCommand.Parse("show:haru");
            Assert.AreEqual("haru", c.Arg(0));
            Assert.AreEqual("center", c.Arg(2, "center"));
        }

        [Test]
        public void Give_IsFoundInChoiceTags()
        {
            Assert.AreEqual("hairpin_half", TagCommand.FindGiveItem(new[] { "give:hairpin_half" }));
            Assert.IsNull(TagCommand.FindGiveItem(new[] { "se:door" }));
            Assert.IsNull(TagCommand.FindGiveItem(null));
        }
    }

    public class GameStateTests
    {
        const string Words = "{\"words\":[" +
            "{\"key\":\"yakusoku\",\"ja\":\"やくそく\",\"ko\":\"약속\",\"lockedUntil\":\"true\"}," +
            "{\"key\":\"touban\",\"ja\":\"とうばん\",\"ko\":\"당번\"}," +
            "{\"key\":\"arigatou\",\"ja\":\"ありがとう\",\"ko\":\"고마워\"}]}";
        const string Items = "{\"items\":[{\"id\":\"wordbook\",\"name\":\"단어장\",\"story\":\"…\",\"words\":[\"touban\"]}]}";

        static GameState New(ISaveStorage storage = null) =>
            new GameState(WordDatabase.FromJson(Words), ItemDatabase.FromJson(Items), storage ?? new MemorySaveStorage());

        [Test]
        public void Learn_AddsWordOnce()
        {
            var s = New();
            Assert.IsTrue(s.Learn("arigatou"));
            Assert.IsFalse(s.Learn("arigatou"));
            Assert.IsTrue(s.Knows("arigatou"));
            Assert.IsTrue(s.IsFresh("arigatou"));
            s.MarkShown(new[] { "arigatou" });
            Assert.IsFalse(s.IsFresh("arigatou"));
        }

        [Test]
        public void LockedWord_CanOnlyBeLearnedInTrueRoute()
        {
            var s = New();
            s.currentRoute = () => "haru";
            Assert.IsFalse(s.Learn("yakusoku"), "진엔딩 전에는 yakusoku를 배울 수 없어야 한다");
            s.currentRoute = () => "true";
            Assert.IsTrue(s.Learn("yakusoku"));
        }

        [Test]
        public void Examine_LearnsWordsWrittenOnItem()
        {
            var s = New();
            s.GetItem("wordbook");
            Assert.IsFalse(s.IsExamined("wordbook"));
            s.Examine("wordbook");
            Assert.IsTrue(s.IsExamined("wordbook"));
            Assert.IsTrue(s.Knows("touban"));
        }

        [Test]
        public void Examine_NeedsTheItem()
        {
            var s = New();
            s.Examine("wordbook");
            Assert.IsFalse(s.Knows("touban"));
        }

        [Test]
        public void Wordbook_SurvivesNewRun_ButInventoryDoesNot()
        {
            var storage = new MemorySaveStorage();
            var first = New(storage);
            first.Learn("arigatou");
            first.GetItem("wordbook");

            var second = New(storage);   // 게임을 껐다 켬
            Assert.IsTrue(second.Knows("arigatou"), "단어장은 회차를 넘어 남아야 한다");
            Assert.IsFalse(second.HasItem("wordbook"), "유실물은 회차마다 다시 모은다");
        }

        [Test]
        public void OnlyHappyEndings_ClearARoute()
        {
            var s = New();
            s.RecordEnding("H2");
            s.RecordEnding("Y3");
            Assert.IsFalse(s.Cleared("haru"));
            Assert.IsFalse(s.Cleared("yeoreum"));
            s.RecordEnding("H1");
            s.RecordEnding("Y1");
            Assert.IsTrue(s.Cleared("haru"));
            Assert.IsFalse(s.TrueRouteUnlocked);
            s.RecordEnding("G1");
            Assert.IsTrue(s.TrueRouteUnlocked, "세 루트를 해피로 끝내면 진 루트가 열린다");
            Assert.AreEqual(5, s.meta.seenEndings.Count);
        }

        [TestCase(6, "happy")]
        [TestCase(4, "happy")]
        [TestCase(3, "normal")]
        [TestCase(2, "normal")]
        [TestCase(1, "bad")]
        [TestCase(0, "bad")]
        public void Pieces_DecideTheEnding(int piece, string expected)
        {
            Assert.AreEqual(expected, GameState.JudgeEnding(piece));
        }

        [Test]
        public void Slot_RoundTrips()
        {
            var storage = new MemorySaveStorage();
            var s = New(storage);
            s.playerName = "한결";
            s.GetItem("wordbook");
            s.Examine("wordbook");
            var slot = new SlotSave { inkState = "{}", label = "테스트" };
            slot.stage.bg = "lostfound_evening";
            slot.stage.chars.Add(new CharState { id = "haru", expr = "smile", pos = "left" });
            s.WriteSlot(SaveNames.Slot(1), slot);

            var other = New(storage);
            var loaded = other.ReadSlot(SaveNames.Slot(1));
            other.ApplySlot(loaded);
            Assert.AreEqual("한결", other.playerName);
            Assert.IsTrue(other.HasItem("wordbook"));
            Assert.IsTrue(other.IsExamined("wordbook"));
            Assert.AreEqual("lostfound_evening", loaded.stage.bg);
            Assert.AreEqual("smile", loaded.stage.chars.Single().expr);
        }
    }
}
