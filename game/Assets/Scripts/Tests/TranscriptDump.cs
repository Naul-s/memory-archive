using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace PixelVN.Tests
{
    /// <summary>
    /// 원고 검토용: 게임을 여러 번 플레이한 것처럼 돌려서, 플레이어가 보는 글(알아듣기 반영)을 회차별 텍스트 파일로 남긴다.
    /// 회차 사이에 단어장과 엔딩 기록(meta)이 이어진다. 출력: game/Logs/transcripts/*.txt
    /// 평소 테스트에서는 돌지 않는다(-testFilter PixelVN.Tests.TranscriptDump 로 돌린다).
    /// </summary>
    [Explicit("원고 검토용 기록 뽑기")]
    public class TranscriptDump
    {
        static string StoryDir => Path.Combine(Application.dataPath, "Resources/Story");
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/transcripts"));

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
            Assert.IsEmpty(errors, string.Join("\n", errors));
            compiled = story.ToJson();
            return compiled;
        }

        static GameState NewState(ISaveStorage storage) => new GameState(
            WordDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "words.json"))),
            ItemDatabase.FromJson(File.ReadAllText(Path.Combine(StoryDir, "items.json"))),
            storage);

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "haru", "하루" }, { "yeoreum", "여름" }, { "gaeul", "가을" }, { "bori", "보리" },
            { "teacher", "최 선생님" }, { "mom", "어머니" }, { "grandma", "할머니" },
        };

        static readonly HashSet<string> QuietTags = new HashSet<string> { "bgm", "se", "save", "wait", "expr" };

        int PieceAfter(StoryEngine engine, GameState real, int choiceIndex)
        {
            var scratchState = NewState(new MemorySaveStorage());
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

        delegate int Policy(List<ChoiceOption> options, int now, int[] after, int scoringSeen);

        static int Best(List<ChoiceOption> o, int now, int[] after)
        {
            int best = 0;
            for (int i = 1; i < after.Length; i++) if (after[i] > after[best]) best = i;
            return o[best].index;
        }

        static int Worst(List<ChoiceOption> o, int now, int[] after)
        {
            int worst = 0;
            for (int i = 1; i < after.Length; i++) if (after[i] < after[worst]) worst = i;
            for (int i = after.Length - 1; i >= 0; i--) if (after[i] == after[worst]) return o[i].index;
            return o[worst].index;
        }

        /// <summary>한 회차를 끝까지(또는 갈림길까지) 돌리며 기록한다.</summary>
        string Run(StoryEngine engine, GameState state, Policy pick, Func<List<ChoiceOption>, int> commonPick, bool stopAtBranch, out string branchState, out List<string> branchInv)
        {
            branchState = null; branchInv = null;
            var sb = new StringBuilder();
            Action<WordEntry> onWord = w => sb.AppendLine("      (단어장에 적힘: " + w.ja + " = " + w.ko + ")");
            Action<ItemEntry> onGain = i => sb.AppendLine("      (선반에 올림: " + i.name + ")");
            Action<ItemEntry> onRet = i => sb.AppendLine("      (돌려줌: " + i.name + ")");
            Action<string> onEnd = id => sb.AppendLine("\n========== 엔딩 " + id + " " + Endings.Title(id) + " ==========");
            state.WordLearned += onWord; state.ItemGained += onGain; state.ItemReturned += onRet; state.EndingRecorded += onEnd;
            var seen = new Dictionary<string, int>();
            int scoringSeen = 0, lastPiece = engine.GetInt("piece"), guard = 0;
            try
            {
                while (guard++ < 30000)
                {
                    if (engine.CanContinue)
                    {
                        var step = engine.Next();
                        var tags = step.commands.Where(c => !QuietTags.Contains(c.name)).Select(c => c.ToString()).ToList();
                        if (step.commands.Any(c => c.name == "save" && c.Arg(0) == "branch" && c.Arg(1, "return") == "return"))
                        {
                            branchState = engine.SaveState();
                            branchInv = new List<string>(state.inventory);
                            if (stopAtBranch) { sb.AppendLine("\n----- 갈림길 (여기서 멈춤) -----"); }
                        }
                        if (tags.Count > 0) sb.AppendLine("   〔" + string.Join(" · ", tags) + "〕");
                        if (step.commands.Any(c => c.name == "name" && c.Arg(0) == "reveal")) state.nameRevealed = true;
                        if (step.HasText)
                        {
                            string who = step.line.speaker;
                            string label = who == "" ? "" : who == "me" ? (state.nameRevealed ? state.playerName : "???")
                                : who.StartsWith("@") ? who.Substring(1) : (Names.TryGetValue(who, out var n) ? n : who);
                            string text = LineRenderer.ToPlainText(step.line, state.Knows);
                            sb.AppendLine(label == "" ? text : label + "「" + text + "」");
                        }
                        int p = engine.GetInt("piece");
                        if (p != lastPiece) { sb.AppendLine("      (조각 " + lastPiece + " → " + p + ")"); lastPiece = p; }
                        if (stopAtBranch && branchState != null && !engine.CanContinue) break;
                        continue;
                    }
                    if (!engine.HasChoices) break;
                    var options = engine.Choices();
                    int chosen;
                    if (engine.GetString("route") == "")
                        chosen = commonPick(options);
                    else
                    {
                        string sig = string.Join("/", options.Select(o => o.text));
                        seen.TryGetValue(sig, out int times);
                        seen[sig] = times + 1;
                        if (times > 0) chosen = options[times % options.Count].index;
                        else
                        {
                            int now = engine.GetInt("piece");
                            var after = options.Select(o => PieceAfter(engine, state, o.index)).ToArray();
                            bool scoring = after.Any(a => a > now);
                            if (scoring) scoringSeen++;
                            chosen = pick(options, now, after, scoringSeen);
                        }
                    }
                    sb.AppendLine("  ┌ 선택");
                    foreach (var o in options)
                        sb.AppendLine("  │ " + (o.index == chosen ? "▶ " : "　 ") + o.text + (o.IsGive ? "  [건네기:" + o.giveItemId + "]" : ""));
                    sb.AppendLine("  └");
                    engine.Choose(chosen);
                }
            }
            finally
            {
                state.WordLearned -= onWord; state.ItemGained -= onGain; state.ItemReturned -= onRet; state.EndingRecorded -= onEnd;
            }
            Assert.IsEmpty(engine.errors, string.Join("\n", engine.errors));
            return sb.ToString();
        }

        [Test]
        public void Dump()
        {
            Directory.CreateDirectory(OutDir);
            var storage = new MemorySaveStorage();
            Policy best = (o, n, a, s) => Best(o, n, a);
            Policy worst = (o, n, a, s) => Worst(o, n, a);
            Policy half = (o, n, a, s) => n < 3 ? Best(o, n, a) : Worst(o, n, a);
            Policy rescue = (o, n, a, s) => a.Any(x => x > n) && s <= 3 ? Worst(o, n, a) : Best(o, n, a);
            Policy first = (o, n, a, s) => o[0].index;

            // 1회차: 처음부터. 공통 루트는 늘 첫 선택지 → 하루 루트 전부 맞힘
            var state = NewState(storage);
            state.playerName = "한결";
            var engine = new StoryEngine(Compile(), state);
            engine.JumpTo("ch1_01_lostfound");
            string common = Run(engine, state, best, o => o[0].index, true, out string branch, out List<string> inv);
            File.WriteAllText(Path.Combine(OutDir, "00_common_first.txt"), common);
            Assert.NotNull(branch, "갈림길 저장을 찾지 못했습니다");

            var runs = new (string file, int routeIndex, Policy policy)[]
            {
                ("01_haru_best.txt", 0, best),
                ("02_yeoreum_worst.txt", 1, worst),
                ("03_yeoreum_best.txt", 1, best),
                ("04_gaeul_half.txt", 2, half),
                ("05_gaeul_rescue.txt", 2, rescue),
                ("06_haru_worst.txt", 0, worst),
                ("07_haru_half.txt", 0, half),
                ("08_gaeul_worst.txt", 2, worst),
                ("09_yeoreum_half.txt", 1, half),
                ("10_true.txt", 3, first),
            };
            var summary = new StringBuilder();
            foreach (var r in runs)
            {
                var s = NewState(storage);
                s.playerName = "한결";
                s.inventory.AddRange(inv);
                var e = new StoryEngine(Compile(), s);
                e.LoadState(branch);
                // 2026-12-01: 2장 끝은 메뉴가 아니라 호감으로 갈린다. 기록용으로 그 사람의 호감을 올려서 들어간다
                string[] ids = { "haru", "yeoreum", "gaeul" };
                if (r.routeIndex < 3) e.SetVar("aff_" + ids[r.routeIndex], 99);
                else foreach (var id in ids) e.SetVar("aff_" + id, 20);   // 세 사람과 고르게 가까우면 진 루트
                string text = "갈림길 → " + (r.routeIndex < 3 ? ids[r.routeIndex] : "true") + "\n"
                    + Run(e, s, r.policy, o => o[0].index, false, out _, out _);
                File.WriteAllText(Path.Combine(OutDir, r.file), text);
                summary.AppendLine(r.file + ": 조각 " + e.GetInt("piece") + ", 본 엔딩 " + string.Join(",", s.meta.seenEndings));
            }

            // 2회차 공통 루트: 단어장이 남은 채로 처음부터, 늘 마지막 선택지
            var s2 = NewState(storage);
            s2.playerName = "한결";
            var e2 = new StoryEngine(Compile(), s2);
            e2.JumpTo("ch1_01_lostfound");
            File.WriteAllText(Path.Combine(OutDir, "11_common_second_last.txt"), Run(e2, s2, best, o => o.Last().index, true, out _, out _));
            File.WriteAllText(Path.Combine(OutDir, "summary.txt"), summary.ToString());
            Debug.Log(summary.ToString());
        }
    }
}
