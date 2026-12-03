using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelVN
{
    /// <summary>알아듣기 단어 (words.json).</summary>
    [Serializable]
    public class WordEntry
    {
        public string key;          // 원고의 [[원문=번역=키]]에서 쓰는 키. 사전형으로 붙인다 (mamoru, kuru)
        public string ja;           // 사전형 원문
        public string ko;           // 뜻
        public string note;         // 단어장에 보일 한 줄 (선택)
        public string lockedUntil;  // "true"이면 진 루트에서만 배울 수 있음 (yakusoku)
        public bool required;       // 이야기에서 반드시 배우는 단어인지 (해석률 점검용)
    }

    /// <summary>유실물 (items.json).</summary>
    [Serializable]
    public class ItemEntry
    {
        public string id;
        public string name;
        public string story;        // 조사하면 열리는 사연 (2~4줄)
        public string hint;         // 사연을 읽은 뒤 건네주기 후보 옆에 보일 한 줄
        public string[] words;      // 조사하면 배우는 단어키 (유실물 단어)
    }

    /// <summary>인물 수첩의 한 줄. when: "" 늘 / "ch2" 2장 이후 / "route:haru" 그 루트에 들어간 뒤 / "clear:haru" 해피 엔딩 뒤 / "end:T" 그 엔딩 뒤.</summary>
    [Serializable]
    public class CharNote
    {
        public string when;
        public string text;
    }

    /// <summary>인물 (characters.json). 인물 수첩에 보인다.</summary>
    [Serializable]
    public class CharEntry
    {
        public string id;           // 화자 ID (haru, teacher ...). 그림은 Art/ch/{id}/default/neutral
        public string name;         // 수첩 제목에 쓰는 이름
        public string role;         // 한 줄 소개
        public string color;        // 이름 색 (#RRGGBB)
        public bool heroine;        // 호감 칸과 돌려준 것 칸을 보일지
        public string[] profile;    // "항목|내용"
        public string[] items;      // 이 사람에게 돌려주는 물건 ID
        public CharNote[] notes;    // 알게 된 것. 조건이 맞는 줄만 보인다
    }

    [Serializable] class CharFile { public List<CharEntry> chars = new List<CharEntry>(); }

    public sealed class CharacterDatabase
    {
        public readonly List<CharEntry> all = new List<CharEntry>();

        public static CharacterDatabase FromJson(string json)
        {
            var db = new CharacterDatabase();
            if (string.IsNullOrEmpty(json)) return db;
            var file = JsonUtility.FromJson<CharFile>(json);
            foreach (var c in file.chars) if (!string.IsNullOrEmpty(c.id)) db.all.Add(c);
            return db;
        }

        public CharEntry Find(string id) => all.Find(c => c.id == id);
    }

    [Serializable] class WordFile { public List<WordEntry> words = new List<WordEntry>(); }
    [Serializable] class ItemFile { public List<ItemEntry> items = new List<ItemEntry>(); }

    public sealed class WordDatabase
    {
        readonly Dictionary<string, WordEntry> byKey = new Dictionary<string, WordEntry>();
        public readonly List<WordEntry> all = new List<WordEntry>();

        public static WordDatabase FromJson(string json)
        {
            var db = new WordDatabase();
            if (string.IsNullOrEmpty(json)) return db;
            var file = JsonUtility.FromJson<WordFile>(json);
            foreach (var w in file.words)
            {
                if (string.IsNullOrEmpty(w.key)) continue;
                if (db.byKey.ContainsKey(w.key)) throw new FormatException("words.json: 키가 겹칩니다: " + w.key);
                db.byKey[w.key] = w;
                db.all.Add(w);
            }
            return db;
        }

        public WordEntry Find(string key) => key != null && byKey.TryGetValue(key, out var w) ? w : null;
        public int Count => all.Count;
    }

    public sealed class ItemDatabase
    {
        readonly Dictionary<string, ItemEntry> byId = new Dictionary<string, ItemEntry>();
        public readonly List<ItemEntry> all = new List<ItemEntry>();

        public static ItemDatabase FromJson(string json)
        {
            var db = new ItemDatabase();
            if (string.IsNullOrEmpty(json)) return db;
            var file = JsonUtility.FromJson<ItemFile>(json);
            foreach (var it in file.items)
            {
                if (string.IsNullOrEmpty(it.id)) continue;
                if (db.byId.ContainsKey(it.id)) throw new FormatException("items.json: ID가 겹칩니다: " + it.id);
                db.byId[it.id] = it;
                db.all.Add(it);
            }
            return db;
        }

        public ItemEntry Find(string id) => id != null && byId.TryGetValue(id, out var it) ? it : null;
        public int Count => all.Count;
    }
}
