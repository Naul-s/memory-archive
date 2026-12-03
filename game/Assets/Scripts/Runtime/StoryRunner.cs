using System;
using System.Collections;
using System.Collections.Generic;
using PixelVN.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PixelVN
{
    /// <summary>
    /// 이야기를 화면에 흘려보낸다: Ink에서 한 줄을 받고 → 연출 태그를 실행하고 → 대사를 보여 주고 →
    /// 선택지(또는 건네주기)를 받는다. 진행 로직은 StoryEngine에 있고, 여기는 화면과 기다림만 맡는다.
    /// </summary>
    public sealed class StoryRunner : MonoBehaviour
    {
        public StoryEngine Engine { get; private set; }
        public readonly List<string> backlog = new List<string>();
        public const int BacklogLimit = 200;

        GameState state;
        StageDirector stage;
        AudioDirector sound;
        DialogueView dialogue;
        ChoiceView choices;
        GiveView give;
        NameInputView nameInput;
        Toast toast;
        Moments moments;
        string chapterBg;
        public void SetMoments(Moments m) => moments = m;

        // 지금 보이는 줄을 다시 보여 줄 수 있는 저장 지점 (줄을 읽기 직전의 상태)
        SlotSave checkpoint;
        Coroutine loop;

        public event Action Finished;
        /// <summary>이번 플레이에서 닿은 엔딩 (없으면 빈 문자열). 이야기가 끝나면 Game이 엔딩 카드를 띄운다.</summary>
        public string LastEnding { get; private set; } = "";
        /// <summary>Ctrl을 누르고 있는 동안 대사를 빨리 넘긴다.</summary>
        public bool Skipping { get; private set; }
        JournalView journal;
        RouteChoiceView routeChoice;
        int[] lastAff;
        static readonly string[] Heroines = { "haru", "yeoreum", "gaeul" };
        public void SetRouteChoice(RouteChoiceView v) => routeChoice = v;
        public bool Running => loop != null;

        /// <summary>진행 중인 이야기의 호감 (aff_ID). 진행 중이 아니면 -1.</summary>
        public int AffectionOf(string id) => Engine == null ? -1 : Engine.GetInt("aff_" + id);

        /// <summary>한 줄을 읽을 때마다: 지나간 장면, 만난 사람, 들어간 루트를 적고, 호감이 올랐으면 알린다.</summary>
        void Track(StoryStep step, bool announce)
        {
            state.SeeScene(Engine.CurrentKnot);
            state.SeeScene(Engine.CurrentPath);   // 불꽃놀이처럼 한 장면 안에서 갈리는 곳 (knot.stitch)
            foreach (var c in step.commands)
                if (c.name == "show" || c.name == "expr") state.Meet(c.Arg(0));
            if (step.HasText && !string.IsNullOrEmpty(step.line.speaker)) state.Meet(step.line.speaker);
            state.EnterRoute(Engine.GetString("route"));
            var now = new int[Heroines.Length];
            for (int i = 0; i < Heroines.Length; i++) now[i] = Engine.GetInt("aff_" + Heroines[i]);
            if (lastAff != null && announce)
                for (int i = 0; i < Heroines.Length; i++)
                    if (now[i] > lastAff[i])
                    {
                        string id = Heroines[i];
                        var ch = state.characters.Find(id);
                        if (moments != null && !Skipping)
                            moments.Affection(StageDirector.DisplayNames.TryGetValue(id, out var n) ? n : id, PeopleView.ParseColor(ch?.color));
                        stage.Emote(id, "heart");
                    }
            lastAff = now;
        }
        public bool HasCheckpoint => checkpoint != null;

        public void Init(GameState state, StageDirector stage, AudioDirector sound, DialogueView dialogue,
            ChoiceView choices, GiveView give, NameInputView nameInput, Toast toast)
        {
            this.state = state;
            this.stage = stage;
            this.sound = sound;
            this.dialogue = dialogue;
            this.choices = choices;
            this.give = give;
            this.nameInput = nameInput;
            this.toast = toast;
            state.EndingRecorded += id => LastEnding = id;
        }

        public void Begin(StoryEngine engine)
        {
            Stop();
            Engine = engine;
            checkpoint = null;
            LastEnding = "";
            lastAff = null;
            loop = StartCoroutine(Run());
        }

        public void Stop()
        {
            if (loop != null) StopCoroutine(loop);
            StopAllCoroutines();
            loop = null;
        }

        void Update()
        {
            Skipping = false;
            if (loop == null || Modal.AnyOpen) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            Skipping = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            dialogue.instantAdvance = Skipping;
            if (Skipping) dialogue.RequestAdvance();
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                dialogue.RequestAdvance();
        }

        /// <summary>화면을 누르면 다음 줄로 (Game이 깐 투명 버튼에서 부른다).</summary>
        public void OnScreenClicked()
        {
            if (loop != null && !Modal.AnyOpen) dialogue.RequestAdvance();
        }

        IEnumerator Run()
        {
            while (true)
            {
                while (Engine.CanContinue)
                {
                    TakeCheckpoint("");
                    var step = Engine.Next();
                    Track(step, true);
                    stage.Fast = Skipping;
                    Moments.Fast = Skipping;
                    // 장 제목 카드에 깔 배경: 같은 줄의 #bg
                    int bgAt = step.commands.FindIndex(c => c.name == "bg");
                    chapterBg = bgAt >= 0 ? step.commands[bgAt].Arg(0) : stage.Background;
                    yield return stage.PlayStep(step.commands, Execute, v => dialogue.SetVisible(v));
                    sound.SetAmbientFor(stage.Background);
                    // 장면이 시작되면(자동 저장 지점) 왼쪽 위에 장소 꼬리표
                    if (moments != null && step.commands.Exists(c => c.name == "save") && step.commands.Exists(c => c.name == "bg"))
                    {
                        var d = Moments.Describe(stage.Background);
                        moments.Caption(d.place, d.time);
                    }
                    if (step.HasText && journal != null && journal.IsOpen)
                    {
                        // 당번 일지가 펼쳐져 있으면 지문은 공책에 한 줄씩 적힌다
                        string jr = LineRenderer.ToRichText(step.line, state.Knows, state.IsFresh);
                        string jp = LineRenderer.ToPlainText(step.line, state.Knows);
                        AddBacklog("", jp);
                        if (checkpoint != null) checkpoint.label = jp;
                        yield return journal.Write(jr, dialogue, Skipping);
                        state.MarkRead(step.lineHash);
                        continue;
                    }
                    if (step.HasText)
                    {
                        stage.SetSpeaker(step.line.speaker);
                        string speaker = SpeakerName(step.line.speaker);
                        string rich = LineRenderer.ToRichText(step.line, state.Knows, state.IsFresh);
                        string plain = LineRenderer.ToPlainText(step.line, state.Knows);
                        AddBacklog(speaker, plain);
                        if (checkpoint != null) checkpoint.label = plain;
                        // 짧게 외치는 대사(!로 끝남): 대사창이 톡, 말하는 사람이 들썩
                        string trimmed = plain.TrimEnd('」', ' ', '…');
                        if (!Skipping && trimmed.EndsWith("!") && plain.Length <= 28 && !string.IsNullOrEmpty(step.line.speaker))
                        {
                            dialogue.Bump();
                            stage.Shout(step.line.speaker);
                        }
                        yield return dialogue.Show(speaker, rich);
                        state.MarkShown(step.line.WordKeys());
                        state.MarkRead(step.lineHash);
                    }
                }

                if (!Engine.HasChoices) break;

                TakeCheckpoint("(선택)");
                var options = Engine.Choices();
                bool isGive = options.Exists(o => o.IsGive);
                // 건네주기는 다시 고를 수 없으므로 직전에 자동 저장한다 (docs/10 8절)
                if (isGive) Save(SaveNames.Auto, silent: true);
                int picked = -1;
                bool isRoute = !isGive && routeChoice != null && options.Exists(o => o.IsRoute);
                if (isGive) yield return give.Pick(options, state, i => picked = i);
                else if (isRoute) yield return routeChoice.Pick(options, state, AffectionOf, i => picked = i);
                else yield return choices.Pick(options, i => picked = i, state);
                var chosen = options.Find(o => o.index == picked);
                if (chosen != null) state.RecordPick(chosen.knot, chosen.text);
                Engine.Choose(picked);
            }

            loop = null;
            dialogue.SetVisible(false);
            Finished?.Invoke();
        }

        IEnumerator Execute(TagCommand cmd)
        {
            if (stage.Apply(cmd)) yield break;
            switch (cmd.name)
            {
                case "bgm":
                    stage.Bgm = cmd.Arg(0) == "stop" ? "" : cmd.Arg(0);
                    sound.PlayBgm(cmd.Arg(0));
                    break;
                case "se":
                    sound.PlaySe(cmd.Arg(0));
                    // 소리에 맞춘 화면 효과. 원고에 #fx를 일일이 달지 않아도 문이 쾅 닫히면 화면이 흔들린다
                    if (!Skipping)
                        switch (cmd.Arg(0))
                        {
                            case "door_slam": case "desk_slam": case "vase_drop": case "bucket_drop":
                                StartCoroutine(stage.Shake(1, 0.2f)); break;
                            case "thunder":
                                StartCoroutine(stage.Flash(0.6f, 0.45f)); StartCoroutine(stage.Shake(1, 0.3f)); break;
                            case "firework":
                                StartCoroutine(stage.Flash(0.35f, 0.6f)); break;
                            case "rumble_low":
                                StartCoroutine(stage.Shake(1, 0.4f)); break;
                            case "shutter":
                                StartCoroutine(stage.Flash(0.7f, 0.25f)); break;
                        }
                    break;
                case "chapter":
                    // #chapter:번호:계절:제목  → 검은 화면 위의 장 제목 카드
                    if (int.TryParse(cmd.Arg(0), out var chapterNo)) state.ReachChapter(chapterNo);
                    if (moments != null && !Skipping)
                    {
                        dialogue.SetVisible(false);
                        yield return moments.Chapter(cmd.Arg(0), cmd.Arg(1, ""), cmd.Arg(2, ""), chapterBg);
                    }
                    break;
                case "journal":
                    // #journal:open:제목 / #journal:close  (UI/JournalView.cs)
                    if (journal == null)
                    {
                        journal = JournalView.Create(dialogue.transform.parent);
                        journal.transform.SetSiblingIndex(dialogue.transform.GetSiblingIndex() + 1);
                    }
                    if (cmd.Arg(0) == "open") { dialogue.SetVisible(false); yield return journal.Open(cmd.Arg(1, "당번 일지")); }
                    else if (journal.IsOpen) yield return journal.Close(dialogue, Skipping);
                    break;
                case "wait":
                    float seconds;
                    if (float.TryParse(cmd.Arg(0, "0"), System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out seconds) && seconds > 0 && !Skipping)
                        yield return new WaitForSecondsRealtime(seconds);
                    break;
                case "input":
                    if (cmd.Arg(0) == "name")
                        yield return nameInput.Ask(n =>
                        {
                            state.playerName = n;
                            Engine.SetVar("player_name", n);   // 원고에서 {player_name}으로 쓴다 (진 루트 t10부터)
                        });
                    break;
                case "name":
                    // 진엔딩 t10: 이름칸이 "???"에서 입력한 이름으로 바뀐다
                    if (cmd.Arg(0) == "reveal") state.nameRevealed = true;
                    break;
                case "shelf":
                    stage.ShelfOpen = cmd.Arg(0, "on") != "off";
                    break;
                case "save":
                    Save(SaveNames.Auto, silent: true);
                    if (cmd.Arg(0) == "branch") Save(SaveNames.BranchAt(cmd.Arg(1, "return")), silent: true);
                    break;
                case "routein":
                    // #routein:haru  그 사람의 이야기로 들어가는 순간 (2장 끝, ch2_lock.ink). 카드가 내려와 화면이 그 사람의 색으로 물든다
                    if (routeChoice != null && !Skipping)
                    {
                        dialogue.SetVisible(false);
                        yield return routeChoice.Announce(cmd.Arg(0), state, AffectionOf);
                    }
                    break;
                case "tip":
                    // 처음 나오는 기능을 한 번만 알려 준다. 대사창을 쓰지 않고 위쪽 알림으로 띄운다
                    if (Tips.TryGetValue(cmd.Arg(0), out var tipText) && state.FirstTimeTip(cmd.Arg(0)) && toast != null)
                        toast.Show(tipText, 6f);
                    break;
                default:
                    Debug.LogWarning("[연출] 모르는 태그: #" + cmd);
                    break;
            }
        }

        static readonly Dictionary<string, string> Tips = new Dictionary<string, string>
        {
            { "shelf", "[선반]에서 물건을 살펴볼 수 있다" },
            { "give", "살펴본 물건은 건넬 때 사연이 보인다" },
            { "word", "배운 말은 [단어장]에 쌓인다" },
            { "log", "지나간 말은 [기록]에서 다시 본다" },
        };

        /// <summary>화자 ID를 이름칸에 보일 이름으로 바꾼다. 주인공은 진엔딩 전까지 "???"다.</summary>
        public string SpeakerName(string speakerId)
        {
            if (string.IsNullOrEmpty(speakerId)) return "";
            if (speakerId == "me")
                return state.nameRevealed && !string.IsNullOrEmpty(state.playerName) ? state.playerName : "???";
            if (speakerId[0] == '@') return speakerId.Substring(1);
            return StageDirector.DisplayNames.TryGetValue(speakerId, out var n) ? n : speakerId;
        }

        void AddBacklog(string speaker, string plain)
        {
            backlog.Add(string.IsNullOrEmpty(speaker) ? plain : "<color=#B2453A>" + speaker + "</color>  " + plain);
            if (backlog.Count > BacklogLimit) backlog.RemoveAt(0);
        }

        // ---------- 저장·불러오기 ----------
        void TakeCheckpoint(string label)
        {
            checkpoint = new SlotSave
            {
                inkState = Engine.SaveState(),
                stage = stage.Snapshot(),
                label = label,
            };
        }

        public bool Save(string slotName, bool silent = false)
        {
            if (checkpoint == null) return false;
            state.WriteSlot(slotName, checkpoint);
            if (!silent && toast != null) toast.Show("저장했다.");
            return true;
        }

        /// <summary>저장한 곳에서 이어 간다. 저장할 때 보이던 줄부터 다시 나온다.</summary>
        public bool Load(string slotName, Func<StoryEngine> newEngine)
        {
            var slot = state.ReadSlot(slotName);
            if (slot == null || string.IsNullOrEmpty(slot.inkState)) return false;
            Stop();
            state.ApplySlot(slot);
            var engine = newEngine();
            engine.LoadState(slot.inkState);
            stage.Restore(slot.stage);
            sound.PlayBgm(string.IsNullOrEmpty(slot.stage.bgm) ? "stop" : slot.stage.bgm);
            backlog.Clear();
            Engine = engine;
            checkpoint = null;
            LastEnding = "";
            lastAff = null;
            loop = StartCoroutine(Run());
            return true;
        }

        /// <summary>미리보기용: 지금 걸려 있는 선택지(또는 건네주기) 창을 띄워 둔다.</summary>
        public void PreviewShowChoices()
        {
            if (Engine == null || !Engine.HasChoices) return;
            var options = Engine.Choices();
            IEnumerator e = options.Exists(o => o.IsGive) ? give.Pick(options, state, _ => { })
                : options.Exists(o => o.IsRoute) && routeChoice != null ? routeChoice.Pick(options, state, AffectionOf, _ => { })
                : choices.Pick(options, _ => { }, state);
            e.MoveNext();              // 창을 조립하는 데까지만 실행한다
            if (options.Exists(o => o.IsGive))   // 건네주기는 첫 물건을 고른 모습으로
                foreach (var b in give.GetComponentsInChildren<UnityEngine.UI.Button>())
                    if (b.name.StartsWith("Item")) { b.onClick.Invoke(); break; }
            Modal.OpenCount = 0;       // 미리보기는 닫는 단계가 없으므로 되돌려 둔다
        }

        // ---------- 미리보기 (에디터 캡처, 테스트) ----------
        /// <summary>기다림 없이 n줄을 진행하고 마지막 줄을 대사창에 띄운다. 선택지는 첫 번째를 고른다. n이 음수면 첫 선택지 앞에서 멈춘다.</summary>
        public void PreviewAdvance(StoryEngine engine, int lines)
        {
            Engine = engine;
            bool untilChoice = lines < 0;
            if (untilChoice) lines = int.MaxValue;
            int shown = 0;
            while (shown < lines)
            {
                if (Engine.CanContinue)
                {
                    var step = Engine.Next();
                    Track(step, false);
                    foreach (var cmd in step.commands)
                    {
                        if (cmd.name == "chapter" && int.TryParse(cmd.Arg(0), out var cno)) state.ReachChapter(cno);
                        if (stage.Apply(cmd)) continue;
                        if (cmd.name == "name" && cmd.Arg(0) == "reveal") state.nameRevealed = true;
                    }
                    if (!step.HasText) continue;
                    dialogue.ShowImmediate(SpeakerName(step.line.speaker),
                        LineRenderer.ToRichText(step.line, state.Knows, state.IsFresh));
                    state.MarkShown(step.line.WordKeys());
                    shown++;
                }
                else if (Engine.HasChoices && !untilChoice) Engine.Choose(0);
                else break;
            }
            stage.Settle();
        }
    }
}
