using System;
using System.Collections.Generic;
using Ink.Runtime;
using UnityEngine;

namespace PixelVN
{
    /// <summary>Ink가 한 번 Continue해서 나온 것: 연출 명령과 대사 한 줄.</summary>
    public sealed class StoryStep
    {
        public readonly List<TagCommand> commands = new List<TagCommand>();
        public DialogueLine line;          // 글이 없는 줄이면 null
        public int lineHash;               // 읽은 문장 기록용
        public bool HasText => line != null && !line.IsEmpty;
    }

    public sealed class ChoiceOption
    {
        public int index;
        public string text;
        public string giveItemId;          // #give:아이템ID 가 붙은 선택지면 그 ID
        public bool IsGive => !string.IsNullOrEmpty(giveItemId);
        public string routeId;             // #route:haru 가 붙은 선택지면 그 루트 (갈림길 화면)
        public bool IsRoute => !string.IsNullOrEmpty(routeId);
        public string branchId;            // #branch:누구 가 붙은 선택지면 그 사람 (고른 쪽의 장면만 보는 갈림길)
        public bool IsBranch => branchId != null;
        public string knot;                // 이 선택지가 있는 장면(knot). 흐름 지도가 고른 말을 기억할 때 쓴다
    }

    /// <summary>
    /// Ink Story를 감싼다. 화면과 무관한 순수 진행기라서 에디터 테스트에서 그대로 돌릴 수 있다.
    /// EXTERNAL 함수(docs/06 6절)는 여기서 GameState에 잇는다.
    /// </summary>
    public sealed class StoryEngine
    {
        public readonly Story story;
        readonly GameState state;
        public readonly List<string> errors = new List<string>();

        public StoryEngine(string compiledJson, GameState state)
        {
            this.state = state;
            story = new Story(compiledJson);
            story.onError += (msg, type) =>
            {
                if (type == Ink.ErrorType.Warning) Debug.LogWarning("[Ink] " + msg);
                else { errors.Add(msg); Debug.LogError("[Ink] " + msg); }
            };
            state.currentRoute = () => GetString("route");
            Bind();
        }

        void Bind()
        {
            story.BindExternalFunction("learn", (string key) => { state.Learn(key); });
            story.BindExternalFunction("knows", (string key) => (object)state.Knows(key), true);
            story.BindExternalFunction("get_item", (string id) => { state.GetItem(id); });
            story.BindExternalFunction("has_item", (string id) => (object)state.HasItem(id), true);
            story.BindExternalFunction("return_item", (string id) => { state.ReturnItem(id); });
            story.BindExternalFunction("cleared", (string route) => (object)state.Cleared(route), true);
            story.BindExternalFunction("ending", (string id) => { state.RecordEnding(id); });
        }

        public bool CanContinue => story.canContinue;
        public bool HasChoices => story.currentChoices.Count > 0;
        public bool Finished => !story.canContinue && story.currentChoices.Count == 0;

        public StoryStep Next()
        {
            var step = new StoryStep();
            string text = story.Continue();
            var tags = story.currentTags;
            if (tags != null)
                foreach (var t in tags) step.commands.Add(TagCommand.Parse(t));
            var line = LineParser.Parse(text);
            if (!line.IsEmpty)
            {
                step.line = line;
                step.lineHash = StableHash(text.Trim());
            }
            return step;
        }

        /// <summary>실행할 때마다 같은 값이 나오는 문자열 해시(FNV-1a). string.GetHashCode는 실행마다 달라질 수 있다.</summary>
        public static int StableHash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) { h ^= c; h *= 16777619; }
                return (int)h;
            }
        }

        public List<ChoiceOption> Choices()
        {
            var list = new List<ChoiceOption>();
            foreach (var c in story.currentChoices)
            {
                list.Add(new ChoiceOption
                {
                    index = c.index,
                    text = c.text.Trim(),
                    giveItemId = TagCommand.FindGiveItem(c.tags),
                    routeId = TagCommand.FindArg(c.tags, "route"),
                    branchId = TagCommand.FindArg(c.tags, "branch"),
                    knot = KnotOf(c.sourcePath),
                });
            }
            return list;
        }

        public void Choose(int index) => story.ChooseChoiceIndex(index);

        static string KnotOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            int i = path.IndexOf('.');
            return i < 0 ? path : path.Substring(0, i);
        }

        /// <summary>장면(knot)으로 바로 간다. "3장부터 다시", "여름 끝에서 시작", 개발용 장면 이동에 쓴다.</summary>
        public void JumpTo(string knot) => story.ChoosePathString(knot);

        public string SaveState() => story.state.ToJson();
        public void LoadState(string json) => story.state.LoadJson(json);

        public int GetInt(string name)
        {
            var v = story.variablesState[name];
            return v is int i ? i : 0;
        }

        public string GetString(string name)
        {
            try { return story.variablesState[name] as string ?? ""; }
            catch (Exception) { return ""; }
        }

        public void SetVar(string name, object value) => story.variablesState[name] = value;

        /// <summary>지금 읽고 있는 장면(knot) 이름. 흐름 지도에서 지나간 장면을 표시할 때 쓴다.</summary>
        public string CurrentKnot
        {
            get
            {
                string p;
                try { p = story.state.currentPathString; } catch (Exception) { return null; }
                if (string.IsNullOrEmpty(p)) return null;
                int i = p.IndexOf('.');
                return i < 0 ? p : p.Substring(0, i);
            }
        }

        /// <summary>지금 읽고 있는 stitch까지의 경로 ("ch2_10_fireworks.with_haru"). stitch 밖이면 knot 이름.</summary>
        public string CurrentPath
        {
            get
            {
                string p;
                try { p = story.state.currentPathString; } catch (Exception) { return null; }
                if (string.IsNullOrEmpty(p)) return null;
                var parts = p.Split('.');
                if (parts.Length < 2 || parts[1].Length == 0 || !(char.IsLetter(parts[1][0]) || parts[1][0] == '_') || parts[1].Contains("-")) return parts[0];
                return parts[0] + "." + parts[1];
            }
        }

        /// <summary>원고에 있는 모든 장면(knot) 이름 (함수는 빼고).</summary>
        public List<string> KnotNames()
        {
            var list = new List<string>();
            var named = story.mainContentContainer.namedContent;
            if (named == null) return list;
            foreach (var kv in named)
            {
                var c = kv.Value as Ink.Runtime.Container;
                if (c == null || kv.Key.StartsWith("global")) continue;
                list.Add(kv.Key);
            }
            return list;
        }
    }
}
