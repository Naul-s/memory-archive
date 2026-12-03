using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace PixelVN
{
    /// <summary>대사 한 줄을 이루는 조각의 종류.</summary>
    public enum SegKind
    {
        /// <summary>한국어 본문.</summary>
        Plain,
        /// <summary>&lt;ja&gt; 구간 안의, 단어로 묶이지 않은 일본어(조사, 문장부호).</summary>
        JaPlain,
        /// <summary>[[원문=번역=키]]로 적은 일본어 단어.</summary>
        JaWord,
    }

    public readonly struct TextSeg
    {
        public readonly SegKind kind;
        public readonly string text;   // Plain·JaPlain: 그대로 보일 글. JaWord: 원문
        public readonly string trans;  // JaWord: 번역
        public readonly string key;    // JaWord: 단어키

        public TextSeg(SegKind kind, string text, string trans = null, string key = null)
        {
            this.kind = kind;
            this.text = text;
            this.trans = trans;
            this.key = key;
        }
    }

    /// <summary>스크립트 규격(docs/06) 2·4절의 대사 한 줄.</summary>
    public sealed class DialogueLine
    {
        /// <summary>화자 ID. 빈 문자열이면 지문·독백. "@이름"이면 한 번만 나오는 조연.</summary>
        public string speaker = "";
        public readonly List<TextSeg> segs = new List<TextSeg>();

        public bool IsEmpty => segs.Count == 0;

        public IEnumerable<string> WordKeys()
        {
            foreach (var s in segs)
                if (s.kind == SegKind.JaWord) yield return s.key;
        }
    }

    public static class LineParser
    {
        public static readonly HashSet<string> SpeakerIds = new HashSet<string>
        {
            "haru", "yeoreum", "gaeul", "me", "bori", "teacher", "mom", "grandma",
        };

        static readonly Regex SpeakerRx = new Regex(@"^([a-z_]+)\s*:\s*(.*)$", RegexOptions.Singleline);
        static readonly Regex GuestRx = new Regex(@"^@([^:：]{1,12})\s*:\s*(.*)$", RegexOptions.Singleline);
        static readonly Regex JaRx = new Regex(@"<ja>(.*?)</ja>", RegexOptions.Singleline);
        // 구분자는 = 가 표준이다. Ink는 본문의 | 를 문법 오류로 처리한다 (docs/06 4절)
        static readonly Regex WordRx = new Regex(@"\[\[([^=\|\]]+)[=\|]([^=\|\]]+)[=\|]([^=\|\]]+)\]\]");

        public static DialogueLine Parse(string raw)
        {
            var line = new DialogueLine();
            if (raw == null) return line;
            var body = raw.Trim();
            if (body.Length == 0) return line;

            var m = SpeakerRx.Match(body);
            if (m.Success && SpeakerIds.Contains(m.Groups[1].Value))
            {
                line.speaker = m.Groups[1].Value;
                body = m.Groups[2].Value;
            }
            else
            {
                var g = GuestRx.Match(body);
                if (g.Success)
                {
                    line.speaker = "@" + g.Groups[1].Value.Trim();
                    body = g.Groups[2].Value;
                }
            }

            int pos = 0;
            foreach (Match ja in JaRx.Matches(body))
            {
                if (ja.Index > pos)
                    line.segs.Add(new TextSeg(SegKind.Plain, body.Substring(pos, ja.Index - pos)));
                ParseJa(ja.Groups[1].Value, line.segs);
                pos = ja.Index + ja.Length;
            }
            if (pos < body.Length)
                line.segs.Add(new TextSeg(SegKind.Plain, body.Substring(pos)));
            return line;
        }

        static void ParseJa(string inner, List<TextSeg> segs)
        {
            int pos = 0;
            foreach (Match w in WordRx.Matches(inner))
            {
                if (w.Index > pos)
                    segs.Add(new TextSeg(SegKind.JaPlain, inner.Substring(pos, w.Index - pos)));
                segs.Add(new TextSeg(SegKind.JaWord,
                    w.Groups[1].Value.Trim(), w.Groups[2].Value.Trim(), w.Groups[3].Value.Trim()));
                pos = w.Index + w.Length;
            }
            if (pos < inner.Length)
                segs.Add(new TextSeg(SegKind.JaPlain, inner.Substring(pos)));
        }
    }

    /// <summary>알아듣기: 아는 단어는 번역으로, 모르는 단어는 원문으로 보여 준다.</summary>
    public static class LineRenderer
    {
        /// <summary>이미 아는 단어의 번역 색(하루의 하늘색).</summary>
        public const string KnownColor = "#2F6FB0";   // 종이 위에서 읽히는 하루의 파랑
        /// <summary>방금 배운 단어가 처음 번역으로 뜰 때의 색.</summary>
        public const string NewColor = "#C8552E";

        public static string ToRichText(DialogueLine line, Func<string, bool> knows, Func<string, bool> isNew = null)
        {
            var sb = new StringBuilder();
            bool prevTranslated = false;
            foreach (var s in line.segs)
            {
                switch (s.kind)
                {
                    case SegKind.Plain:
                        sb.Append(s.text);
                        prevTranslated = false;
                        break;
                    case SegKind.JaPlain:
                        sb.Append(prevTranslated ? KoreanPunctuation(s.text) : s.text);
                        prevTranslated = false;
                        break;
                    case SegKind.JaWord:
                        if (knows != null && knows(s.key))
                        {
                            // 번역된 단어가 이어지면 한국어 띄어쓰기를 넣는다 (일본어 원문에는 띄어쓰기가 없다)
                            if (prevTranslated) sb.Append(' ');
                            bool fresh = isNew != null && isNew(s.key);
                            sb.Append("<color=").Append(fresh ? NewColor : KnownColor).Append('>');
                            sb.Append(s.trans).Append("</color>");
                            prevTranslated = true;
                        }
                        else
                        {
                            sb.Append(s.text);
                            prevTranslated = false;
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        /// <summary>기록(백로그)과 테스트용. 색 태그 없이 같은 규칙으로 만든다.</summary>
        public static string ToPlainText(DialogueLine line, Func<string, bool> knows)
        {
            var sb = new StringBuilder();
            bool prevTranslated = false;
            foreach (var s in line.segs)
            {
                if (s.kind == SegKind.JaWord && knows != null && knows(s.key))
                {
                    if (prevTranslated) sb.Append(' ');
                    sb.Append(s.trans);
                    prevTranslated = true;
                }
                else
                {
                    sb.Append(s.kind == SegKind.JaPlain && prevTranslated ? KoreanPunctuation(s.text) : s.text);
                    prevTranslated = false;
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// 번역된 단어 바로 뒤에 오는 일본어 문장부호를 한국어 문장부호로 바꾼다.
        /// 「약속、지키러 왔어。」가 아니라 「약속, 지키러 왔어.」로 보이게 한다.
        /// </summary>
        static string KoreanPunctuation(string jaText)
        {
            return jaText.Replace("、", ", ").Replace("。", ". ").Replace("！", "!").Replace("？", "?");
        }

        /// <summary>이 줄의 일본어 단어 가운데 아는 단어의 비율(0~1). 단어가 없으면 -1.</summary>
        public static float UnderstoodRatio(DialogueLine line, Func<string, bool> knows)
        {
            int total = 0, known = 0;
            foreach (var key in line.WordKeys())
            {
                total++;
                if (knows(key)) known++;
            }
            return total == 0 ? -1f : (float)known / total;
        }
    }

    /// <summary>연출 태그(docs/06 3절). "show:haru:neutral:center" → name=show, args=[haru, neutral, center]</summary>
    public readonly struct TagCommand
    {
        public readonly string name;
        public readonly string[] args;

        public TagCommand(string name, string[] args)
        {
            this.name = name;
            this.args = args;
        }

        public string Arg(int i, string fallback = "") =>
            args != null && i < args.Length && args[i].Length > 0 ? args[i] : fallback;

        public static TagCommand Parse(string tag)
        {
            var parts = (tag ?? "").Trim().TrimStart('#').Split(':');
            var args = new string[Math.Max(0, parts.Length - 1)];
            for (int i = 1; i < parts.Length; i++) args[i - 1] = parts[i].Trim();
            return new TagCommand(parts[0].Trim().ToLowerInvariant(), args);
        }

        /// <summary>선택지 태그에서 건네주기 아이템 ID를 찾는다 (#give:아이템ID).</summary>
        public static string FindArg(IList<string> tags, string name)
        {
            if (tags == null) return null;
            foreach (var t in tags)
            {
                var c = Parse(t);
                if (c.name == name && c.args.Length > 0) return c.args[0];
            }
            return null;
        }

        public static string FindGiveItem(IList<string> tags)
        {
            if (tags == null) return null;
            foreach (var t in tags)
            {
                var c = Parse(t);
                if (c.name == "give" && c.args.Length > 0) return c.args[0];
            }
            return null;
        }

        public override string ToString() => args == null || args.Length == 0 ? name : name + ":" + string.Join(":", args);
    }
}
