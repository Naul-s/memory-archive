using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PixelVN.Tests
{
    /// <summary>
    /// 개별 루트와 진 루트를 끝까지 돌려 본다.
    /// "가장 잘 고르는 플레이어"와 "가장 못 고르는 플레이어"를 흉내 내어, 조각 판정이 기획(docs/10 3절)대로
    /// 해피·노멀·배드로 갈리는지 확인한다. 어느 선택지가 정답인지는 원고를 한 수 앞까지 돌려 보고 안다.
    /// </summary>
    public class RouteTests
    {
        static string StoryDir => Path.Combine(Application.dataPath, "Resources/Story");

        sealed class FileHandler : Ink.IFileHandler
        {
            public string ResolveInkFilename(string includeName) => Path.Combine(StoryDir, includeName);
            public string LoadInkFileContents(string fullFilename) => File.ReadAllText(fullFilename);
        }

        static string compiled;

        static string Compile()
        {
            if (compiled != null) return compiled;
            var errors = new List<string>();
            var compiler = new Ink.Compiler(File.ReadAllText(Path.Combine(StoryDir, "main.ink")), new Ink.Compiler.Options
            {
                sourceFilename = "main.ink",
                fileHandler = new FileHandler(),
                errorHandler = (msg, type) => { if (type == Ink.ErrorType.Error) errors.Add(msg); },
            });
            var story = compiler.Compile();
            Assert.IsEmpty(errors, "Ink 컴파일 오류:\n" + string.Join("\n", errors));
            compiled = story.ToJson();
            return compiled;
        }

        static GameState NewState(ISaveStorage storage = null) => new GameState(
            WordDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "words.json"))),
            ItemDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "items.json"))),
            storage ?? new MemorySaveStorage());

        // 2장이 끝났을 때 아는 단어 (docs/13 3-2절)
        static readonly string[] Chapter2Words =
        {
            "arigatou", "touban", "neko", "karai", "oishii", "gomen", "daijoubu", "mamoru", "kuru", "demo",
            "zutto", "aitai", "tomodachi", "hanabi", "tegami", "issho", "ashita", "mata", "kirei", "tanoshii", "wakaru", "matsuri",
        };

        /// <summary>2장 끝의 상태를 만들어 루트의 첫 장면으로 들어간다.</summary>
        static StoryEngine EnterRoute(GameState state, string route, string knot, int aff = 3)
        {
            var engine = new StoryEngine(Compile(), state);
            foreach (var w in Chapter2Words) state.Learn(w);
            foreach (var item in new[] { "umbrella_blue", "news_clip", "photo_festival" }) state.GetItem(item);
            engine.SetVar("aff_haru", aff);
            engine.SetVar("aff_yeoreum", aff);
            engine.SetVar("aff_gaeul", aff);
            engine.SetVar("fw_partner", route == "true" ? "haru" : route);
            engine.SetVar("route", route);
            engine.SetVar("piece", 0);
            engine.SetVar("rescued", false);
            engine.JumpTo(knot);
            return engine;
        }

        /// <summary>선택지 하나를 골랐을 때 다음 선택지(또는 끝)까지 가서 조각이 몇 개가 되는지 본다. 실제 상태는 건드리지 않는다.</summary>
        static int PieceAfter(StoryEngine engine, GameState real, int choiceIndex)
        {
            var scratchState = NewState();
            foreach (var w in real.meta.knownWords) scratchState.meta.knownWords.Add(w);
            foreach (var r in real.meta.clearedRoutes) scratchState.meta.clearedRoutes.Add(r);
            scratchState.inventory.AddRange(real.inventory);
            var scratch = new StoryEngine(Compile(), scratchState);
            scratch.LoadState(engine.SaveState());
            scratch.Choose(choiceIndex);
            int guard = 0;
            while (scratch.CanContinue && guard++ < 400) scratch.Next();
            return scratch.GetInt("piece");
        }

        /// <summary>
        /// 끝까지 플레이한다. pick(선택지 목록, 지금 조각 수, 각 선택지를 골랐을 때의 조각 수) → 고를 번호.
        /// 같은 선택지 묶음이 되풀이되면(진 루트의 "틀리면 다시") 다음 것을 고른다.
        /// </summary>
        /// <summary>마지막 Play가 지나간 장면 (knot).</summary>
        static readonly HashSet<string> Visited = new HashSet<string>();

        static List<StoryStep> Play(StoryEngine engine, GameState state, Func<List<ChoiceOption>, int, int[], int> pick, int maxSteps = 20000)
        {
            var steps = new List<StoryStep>();
            var seen = new Dictionary<string, int>();
            Visited.Clear();
            int guard = 0;
            while (guard++ < maxSteps)
            {
                if (engine.CanContinue) { steps.Add(engine.Next()); Visited.Add(engine.CurrentKnot); continue; }
                if (!engine.HasChoices) break;
                var options = engine.Choices();
                string signature = string.Join("/", options.Select(o => o.text));
                seen.TryGetValue(signature, out int times);
                seen[signature] = times + 1;
                int chosen;
                if (times > 0) chosen = options[times % options.Count].index;
                else
                {
                    int now = engine.GetInt("piece");
                    var after = options.Select(o => PieceAfter(engine, state, o.index)).ToArray();
                    chosen = pick(options, now, after);
                }
                engine.Choose(chosen);
            }
            Assert.Less(guard, maxSteps, "이야기가 끝나지 않습니다");
            Assert.IsEmpty(engine.errors, "Ink 실행 오류:\n" + string.Join("\n", engine.errors));
            return steps;
        }

        /// <summary>선택지 하나를 골랐을 때 다음 선택지까지 가서 그 변수가 무엇이 되는지 본다 (갈림길 찾기). 실제 상태는 건드리지 않는다.</summary>
        static string VarAfter(StoryEngine engine, GameState real, int choiceIndex, string name)
        {
            var scratchState = NewState();
            foreach (var w in real.meta.knownWords) scratchState.meta.knownWords.Add(w);
            scratchState.inventory.AddRange(real.inventory);
            var scratch = new StoryEngine(Compile(), scratchState);
            scratch.LoadState(engine.SaveState());
            scratch.Choose(choiceIndex);
            int guard = 0;
            while (scratch.CanContinue && guard++ < 400) scratch.Next();
            var v = scratch.story.variablesState[name];
            return v == null ? "" : v.ToString();
        }

        static int Best(List<ChoiceOption> options, int now, int[] after)
        {
            int best = 0;
            for (int i = 1; i < after.Length; i++) if (after[i] > after[best]) best = i;
            return options[best].index;
        }

        static int Worst(List<ChoiceOption> options, int now, int[] after)
        {
            int worst = 0;
            for (int i = 1; i < after.Length; i++) if (after[i] < after[worst]) worst = i;
            // 조각이 안 오르는 것이 여럿이면 마지막 것(대개 엉뚱한 선택)을 고른다
            for (int i = after.Length - 1; i >= 0; i--) if (after[i] == after[worst]) return options[i].index;
            return options[worst].index;
        }

        /// <summary>맞는 것을 n번만 고르고 그 뒤로는 전부 틀린다.</summary>
        static Func<List<ChoiceOption>, int, int[], int> BestUntil(int n) => (options, now, after) =>
            now < n ? Best(options, now, after) : Worst(options, now, after);

        static readonly object[] Routes =
        {
            new object[] { "haru", "h3_01_search", "H" },
            new object[] { "yeoreum", "y3_01_report", "Y" },
            new object[] { "gaeul", "g3_01_missing", "G" },
        };

        static void AssertNoName(IEnumerable<StoryStep> steps, GameState state, string where)
        {
            foreach (var s in steps)
                if (s.HasText)
                    StringAssert.DoesNotContain("한결", LineRenderer.ToPlainText(s.line, state.Knows), where + ": 진엔딩 전에 이름이 나오면 안 된다");
        }

        [TestCaseSource(nameof(Routes))]
        public void Route_AllRight_IsHappy(string route, string knot, string letter)
        {
            var state = NewState();
            var engine = EnterRoute(state, route, knot);
            var steps = Play(engine, state, Best);
            Assert.GreaterOrEqual(engine.GetInt("piece"), 4, "잘 고르면 조각이 4개 이상이어야 한다");
            Assert.LessOrEqual(engine.GetInt("piece"), 7, "조각은 여섯 기회와 구제 하나를 넘을 수 없다");
            Assert.Contains(letter + "1", state.meta.seenEndings, "해피 엔딩이어야 한다");
            Assert.IsTrue(state.Cleared(route), "해피로 끝내면 루트가 클리어로 기록된다");
            Assert.IsFalse(state.Knows("yakusoku"), "개별 루트에서는 yakusoku가 풀리지 않는다");
            AssertNoName(steps, state, route + " 해피");
            Assert.IsTrue(steps.Any(s => s.HasText && s.line.speaker == "mom"), "병원에서 어머니가 나와야 한다");
        }

        [TestCaseSource(nameof(Routes))]
        public void Route_AllWrong_IsBad(string route, string knot, string letter)
        {
            var state = NewState();
            var engine = EnterRoute(state, route, knot);
            var steps = Play(engine, state, Worst);
            Assert.LessOrEqual(engine.GetInt("piece"), 1);
            Assert.Contains(letter + "3", state.meta.seenEndings, "전부 틀리면 배드 엔딩이어야 한다");
            Assert.IsFalse(state.Cleared(route), "배드로는 루트가 클리어되지 않는다");
            AssertNoName(steps, state, route + " 배드");
        }

        [TestCaseSource(nameof(Routes))]
        public void Route_HalfRight_IsNormal(string route, string knot, string letter)
        {
            var state = NewState();
            var engine = EnterRoute(state, route, knot);
            var steps = Play(engine, state, BestUntil(3));
            int piece = engine.GetInt("piece");
            Assert.IsTrue(piece == 2 || piece == 3, "세 번만 맞히면 조각이 2~3개여야 한다 (실제 " + piece + ")");
            Assert.Contains(letter + "2", state.meta.seenEndings, "노멀 엔딩이어야 한다");
            Assert.IsFalse(state.Cleared(route));
            AssertNoName(steps, state, route + " 노멀");
        }

        [TestCaseSource(nameof(Routes))]
        public void Route_RescueGivesOneMoreChance(string route, string knot, string letter)
        {
            // 3장에서 전부 틀리면 보리의 구제가 나온다. 그 뒤로 전부 맞히면 해피까지 갈 수 있어야 한다 (공략 없이도 닿게)
            var state = NewState();
            var engine = EnterRoute(state, route, knot);
            int choicesSeen = 0;
            Play(engine, state, (options, now, after) =>
            {
                bool scoring = after.Any(a => a > now);
                if (scoring) choicesSeen++;
                // 조각이 걸린 처음 세 번(3장의 ①②③)은 틀리고, 그 뒤로는 맞힌다
                return scoring && choicesSeen <= 3 ? Worst(options, now, after) : Best(options, now, after);
            });
            Assert.IsTrue(engine.story.variablesState["rescued"] is bool b && b, "3장을 전부 틀리면 보리의 구제가 나와야 한다");
            Assert.GreaterOrEqual(engine.GetInt("piece"), 4, "구제와 4장의 세 기회로 해피에 닿을 수 있어야 한다");
            Assert.Contains(letter + "1", state.meta.seenEndings);
        }

        static readonly object[] Arcs =
        {
            new object[] { "haru", "h3_01_search", "H", "h_arc", "h3_06k_kimjang" },
            new object[] { "yeoreum", "y3_01_report", "Y", "y_arc", "y3_06k_dawn" },
            new object[] { "gaeul", "g3_01_missing", "G", "g_arc", "g3_06k_today" },
        };

        [TestCaseSource(nameof(Arcs))]
        public void Route_KeepArc_IsADifferentStory_AndEndsNormal(string route, string knot, string letter, string arcVar, string firstKeep)
        {
            // 루트 안의 갈림길 (docs/17 3절): 곁에 두기를 고르면 다른 장면들을 지나고, 다 맞혀도 해피가 아니라 노멀로 끝난다
            var state = NewState();
            var engine = EnterRoute(state, route, knot);
            var steps = Play(engine, state, (options, now, after) =>
            {
                if (engine.GetString(arcVar) == "")
                    foreach (var o in options)
                        if (VarAfter(engine, state, o.index, arcVar) == "keep") return o.index;
                return Best(options, now, after);
            });
            Assert.AreEqual("keep", engine.GetString(arcVar), "곁에 두기 갈래를 골랐어야 한다");
            Assert.IsTrue(Visited.Contains(firstKeep), "곁에 두기의 첫 장면을 지나야 한다: " + firstKeep);
            Assert.GreaterOrEqual(engine.GetInt("piece"), 2, "곁에 두기에서도 잘 고르면 조각이 2개 이상");
            Assert.IsFalse(state.meta.seenEndings.Contains(letter + "1"), "곁에 두기는 해피에 닿지 않는다");
            Assert.Contains(letter + "2", state.meta.seenEndings, "곁에 두기를 잘 걸으면 노멀 엔딩");
            AssertNoName(steps, state, route + " 곁에 두기");
        }

        [Test]
        public void TrueRoute_Waiting_StillReturnsTheName()
        {
            // 진 루트의 갈림길: 병원에 같이 가지 못하고 보관함에서 기다려도 진엔딩은 하나다
            var state = NewState();
            state.playerName = "한결";
            var engine = EnterRoute(state, "true", "t3_01_together");
            engine.SetVar("player_name", "한결");
            Play(engine, state, (options, now, after) =>
            {
                foreach (var o in options)
                    if (string.Equals(VarAfter(engine, state, o.index, "t_waited"), "true", StringComparison.OrdinalIgnoreCase) && !(engine.story.variablesState["t_waited"] is bool tw && tw)) return o.index;
                return options[0].index;
            });
            Assert.IsTrue(engine.story.variablesState["t_waited"] is bool w && w, "기다리는 갈래를 골랐어야 한다");
            Assert.IsTrue(Visited.Contains("t3_06b_wait"), "기다리는 보관함을 지나야 한다");
            Assert.IsFalse(Visited.Contains("t3_06_ward"), "기다리는 갈래에서는 병원 장면을 지나지 않는다");
            Assert.Contains("T", state.meta.seenEndings, "진엔딩에 닿아야 한다");
        }

        [Test]
        public void TrueRoute_ReturnsTheName()
        {
            var storage = new MemorySaveStorage();
            var state = NewState(storage);

            state.playerName = "한결";
            var engine = EnterRoute(state, "true", "t3_01_together");
            engine.SetVar("player_name", "한결");
            var steps = Play(engine, state, (options, now, after) => options[0].index);

            Assert.Contains("T", state.meta.seenEndings, "진엔딩에 닿아야 한다");
            Assert.IsTrue(state.Knows("yakusoku"), "진엔딩에서 yakusoku가 풀려야 한다");
            int reveal = steps.FindIndex(s => s.commands.Any(c => c.name == "name" && c.Arg(0) == "reveal"));
            Assert.GreaterOrEqual(reveal, 0, "#name:reveal 이 있어야 한다");
            for (int i = 0; i < reveal; i++)
                if (steps[i].HasText)
                    StringAssert.DoesNotContain("한결", LineRenderer.ToPlainText(steps[i].line, state.Knows), "이름을 부르기 전에 이름이 나오면 안 된다");
            Assert.IsTrue(steps.Skip(reveal).Any(s => s.HasText && LineRenderer.ToPlainText(s.line, state.Knows).Contains("한결")),
                "이름을 부르는 대사가 있어야 한다");
            Assert.AreEqual(0, engine.GetInt("piece"), "진 루트는 조각을 쓰지 않는다");
        }

        [Test]
        public void Branch_EveryoneClose_GoesTrueRoute_WithoutClears()
        {
            // 3장 끝: 세 사람의 호감이 고르게 높으면 셋이 같이 돌아와 진 루트로. 클리어 기록은 필요 없다 (2026-12-01 세 번째)
            var engine = new StoryEngine(Compile(), NewState());
            engine.JumpTo("ch2_11_return");
            engine.SetVar("aff_haru", 14); engine.SetVar("aff_yeoreum", 13); engine.SetVar("aff_gaeul", 13);
            int guard = 0;
            while (engine.CanContinue && engine.GetString("route") == "" && guard++ < 3000) engine.Next();
            Assert.IsFalse(engine.HasChoices && engine.GetString("route") == "", "3장 끝에는 고르는 선택지가 없다");
            Assert.AreEqual("true", engine.GetString("route"));

            // 한 사람이 많이 앞서면 그 사람이 돌아온다
            var e2 = new StoryEngine(Compile(), NewState());
            e2.JumpTo("ch2_11_return");
            e2.SetVar("aff_haru", 9); e2.SetVar("aff_yeoreum", 16); e2.SetVar("aff_gaeul", 12);
            guard = 0;
            while (e2.CanContinue && e2.GetString("route") == "" && guard++ < 3000) e2.Next();
            Assert.AreEqual("yeoreum", e2.GetString("route"));

            // 세 루트를 다 끝냈어도 한 사람에게 치우쳤으면 진 루트가 아니다
            var cleared = NewState();
            cleared.RecordEnding("H1"); cleared.RecordEnding("Y1"); cleared.RecordEnding("G1");
            var e3 = new StoryEngine(Compile(), cleared);
            e3.JumpTo("ch2_11_return");
            e3.SetVar("aff_haru", 18); e3.SetVar("aff_yeoreum", 4); e3.SetVar("aff_gaeul", 4);
            guard = 0;
            while (e3.CanContinue && e3.GetString("route") == "" && guard++ < 3000) e3.Next();
            Assert.AreEqual("haru", e3.GetString("route"));
        }

        [Test]
        public void ChapterSaves_AreMadeAtChapterStartsAndTheLock()
        {
            // 흐름 지도의 [여기서 다시]가 여는 저장: 2장의 첫머리(c2), 3장의 첫머리(c3), 3장 끝의 갈림(return)
            var engine = new StoryEngine(Compile(), NewState());
            var seen = new List<string>();
            int guard = 0;
            while (guard++ < 30000 && engine.GetString("route") == "")
            {
                if (engine.CanContinue)
                {
                    var step = engine.Next();
                    foreach (var c in step.commands) if (c.name == "save" && c.Arg(0) == "branch") seen.Add(c.Arg(1, "return"));
                }
                else if (engine.HasChoices) engine.Choose(0);
                else break;
            }
            CollectionAssert.AreEqual(new[] { "c2", "c3", "return" }, seen);
            foreach (var id in seen) CollectionAssert.Contains(SaveNames.BranchIds, id);
        }
    }
}
