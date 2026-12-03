using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PixelVN
{
    /// <summary>원고 속 선택지 한 무리 (한 번에 함께 뜨는 선택지들).</summary>
    [Serializable]
    public sealed class FlowChoicePoint
    {
        public string knot;
        public string stitch = "";                        // knot 안의 stitch (= 이름). 없으면 ""
        public List<string> texts = new List<string>();
        public List<string> who = new List<string>();     // 그 선택지가 호감을 올리는 사람 (없으면 "")
        public bool give;                                 // 건네주기
        public bool fork;                                 // 갈림길 (#branch 태그): 고른 쪽의 장면만 본다
        public List<string> targets = new List<string>(); // 그 선택지가 넘어가는 곳 (knot 또는 같은 knot 안의 stitch 이름). 없으면 "". 흐름 지도가 갈림길을 찾을 때 쓴다
    }

    [Serializable]
    sealed class FlowChoiceFile { public List<FlowChoicePoint> points = new List<FlowChoicePoint>(); }

    /// <summary>
    /// 흐름 지도에 선택지 문구를 띄우려고 Ink 원고에서 선택지를 뽑는다 (2026-12-01 세 번째).
    /// 에디터의 준비 도구가 원고를 읽어 Resources/Story/flow_choices.json 으로 남기고, 게임은 그 파일을 읽는다.
    /// 규칙: 들여쓰기 없이 시작하는 선택지 줄이 이어지면 한 무리. 들여쓰기 없는 다른 줄이나 stitch·knot 머리가 나오면 무리가 끝난다.
    /// 보이지 않는 기본 선택지("* -> 어디")는 뺀다.
    /// </summary>
    public static class FlowChoices
    {
        static readonly Regex Knot = new Regex(@"^===\s*(\w+)\s*===");
        static readonly Regex Choice = new Regex(@"^(\s*)([*+])\s*(\([^)]*\)\s*)?((?:\{[^}]*\}\s*)*)(.*)$");
        static readonly Regex Aff = new Regex(@"aff_(haru|yeoreum|gaeul)\s*\+=");
        static readonly Regex Divert = new Regex(@"->\s*([A-Za-z_][\w]*)(\.[\w]+)?\s*(->)?\s*$");

        static List<FlowChoicePoint> loaded;

        /// <summary>게임에서: Resources의 뽑아 둔 파일. 없으면 빈 목록.</summary>
        public static List<FlowChoicePoint> All
        {
            get
            {
                if (loaded != null) return loaded;
                var ta = Resources.Load<TextAsset>("Story/flow_choices");
                loaded = ta != null ? FromJson(ta.text) : new List<FlowChoicePoint>();
                return loaded;
            }
        }

        public static void Use(List<FlowChoicePoint> points) => loaded = points;

        public static List<FlowChoicePoint> FromJson(string json)
        {
            try { return JsonUtility.FromJson<FlowChoiceFile>(json)?.points ?? new List<FlowChoicePoint>(); }
            catch (Exception) { return new List<FlowChoicePoint>(); }
        }

        public static string ToJson(List<FlowChoicePoint> points) => JsonUtility.ToJson(new FlowChoiceFile { points = points }, true);

        /// <summary>그 장면의 선택지 무리들 (원고 순서).</summary>
        public static List<FlowChoicePoint> In(string knot)
        {
            var list = new List<FlowChoicePoint>();
            foreach (var p in All) if (p.knot == knot) list.Add(p);
            return list;
        }

        /// <summary>원고 파일 하나를 읽어 선택지 무리를 뽑는다.</summary>
        public static List<FlowChoicePoint> Parse(string source)
        {
            var result = new List<FlowChoicePoint>();
            string knot = null, stitch = "";
            var open = new Dictionary<int, FlowChoicePoint>();   // 들여쓰기 → 열려 있는 무리
            var lines = source.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i];
                string t = raw.Trim();
                if (t.Length == 0 || t.StartsWith("//")) continue;
                var km = Knot.Match(t);
                if (km.Success || t.StartsWith("=== function"))
                {
                    knot = km.Success && !t.StartsWith("=== function") ? km.Groups[1].Value : null;
                    stitch = "";
                    open.Clear();
                    continue;
                }
                if (t.StartsWith("=") && !t.StartsWith("=="))
                {
                    var sn = t.Substring(1).Trim();
                    int sp = sn.IndexOfAny(new[] { ' ', '(' });
                    stitch = sp < 0 ? sn : sn.Substring(0, sp);
                    open.Clear();
                    continue;
                }
                var cm = Choice.Match(raw);
                if (cm.Success && knot != null && !raw.TrimStart().StartsWith("->"))
                {
                    int indent = cm.Groups[1].Value.Replace("\t", "    ").Length;
                    string rest = cm.Groups[5].Value;
                    int lb = rest.IndexOf('['), rb = rest.IndexOf(']');
                    if (lb < 0 || rb < lb) continue;            // 보이지 않는 기본 선택지
                    string text = rest.Substring(lb + 1, rb - lb - 1);
                    bool give = text.Contains("#give:");
                    bool fork = text.Contains("#branch:");
                    int hash = text.IndexOf('#');
                    if (hash >= 0) text = text.Substring(0, hash);
                    text = (rest.Substring(0, lb) + text).Trim();
                    if (text.Length == 0) continue;
                    if (!open.TryGetValue(indent, out var cur))
                    {
                        cur = new FlowChoicePoint { knot = knot, stitch = stitch };
                        open[indent] = cur;
                        result.Add(cur);
                    }
                    // 더 깊은 무리(이 선택지 앞 선택지 안의 선택지)는 끝났다
                    foreach (var k in new List<int>(open.Keys)) if (k > indent) open.Remove(k);
                    cur.texts.Add(text);
                    cur.who.Add(AffAfter(lines, i, indent));
                    cur.targets.Add(DivertAfter(lines, i, indent, rest.Substring(rb + 1), knot));
                    if (give) cur.give = true;
                    if (fork) cur.fork = true;
                    continue;
                }
                // 선택지 무리와 같은 깊이(또는 더 얕은) 줄이 나오면 무리가 끝난다
                int ind = raw.Length - raw.TrimStart().Length;
                foreach (var k in new List<int>(open.Keys)) if (k >= ind) open.Remove(k);
            }
            return result;
        }

        /// <summary>선택지 줄(뒤) 또는 그 아래 몸통에서 다른 knot로 넘어가는 첫 줄 (터널 호출과 ->-> 는 뺀다). 없으면 "".</summary>
        static string DivertAfter(string[] lines, int at, int indent, string sameLine, string knot)
        {
            string hit = DivertIn(sameLine, knot);
            if (hit != null) return hit;
            for (int j = at + 1; j < lines.Length; j++)
            {
                string raw = lines[j];
                string t = raw.Trim();
                if (t.Length == 0 || t.StartsWith("//")) continue;
                int ind = raw.Length - raw.TrimStart().Length;
                if (ind <= indent) break;
                hit = DivertIn(t, knot);
                if (hit != null) return hit;
            }
            return "";
        }

        static string DivertIn(string t, string knot)
        {
            int c = t.IndexOf("//");
            if (c >= 0) t = t.Substring(0, c);
            t = t.Trim();
            if (t.Length == 0 || t.EndsWith("->->")) return null;
            var m = Divert.Match(t);
            if (!m.Success || m.Groups[3].Success) return null;     // 터널 호출(-> x ->)은 돌아오므로 갈림이 아니다
            string k = m.Groups[1].Value;
            if (k == knot || k == "END" || k == "DONE") return null; // 같은 장면 안의 stitch로 가는 건 갈림이 아니다
            return k;
        }

        /// <summary>선택지 줄 아래, 다음 선택지나 같은 깊이의 줄이 나오기 전까지 호감을 올리는 사람.</summary>
        static string AffAfter(string[] lines, int at, int indent)
        {
            for (int j = at + 1; j < lines.Length; j++)
            {
                string raw = lines[j];
                string t = raw.Trim();
                if (t.Length == 0 || t.StartsWith("//")) continue;
                int ind = raw.Length - raw.TrimStart().Length;
                if (ind <= indent) break;
                var m = Aff.Match(t);
                if (m.Success) return m.Groups[1].Value;
            }
            return "";
        }
    }
}
