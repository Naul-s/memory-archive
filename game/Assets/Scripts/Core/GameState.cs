using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelVN
{
    /// <summary>
    /// Ink 바깥에 두는 게임 상태. 단어장·엔딩 기록은 회차를 넘어 남고(meta),
    /// 가진 유실물과 조사 기록은 회차마다 처음부터 다시 모은다 (docs/10 1절).
    /// </summary>
    public sealed class GameState
    {
        public readonly WordDatabase words;
        public readonly ItemDatabase items;
        readonly ISaveStorage storage;

        public MetaSave meta = new MetaSave();
        public readonly List<string> inventory = new List<string>();
        public readonly List<string> examined = new List<string>();
        public readonly List<string> returned = new List<string>();     // 이번 회차에 돌려준 물건
        public CharacterDatabase characters = new CharacterDatabase();
        public string playerName = "";
        public bool nameRevealed;

        /// <summary>Ink의 route 변수. 잠긴 단어(yakusoku)를 배울 수 있는지 판단할 때 쓴다.</summary>
        public Func<string> currentRoute = () => "";

        // 배웠지만 아직 화면에 번역으로 뜬 적이 없는 단어 (처음 한 번 색이 다르게 뜬다)
        readonly HashSet<string> freshWords = new HashSet<string>();

        public event Action<WordEntry> WordLearned;
        public event Action<ItemEntry> ItemGained;
        public event Action<ItemEntry> ItemReturned;
        public event Action<string> EndingRecorded;

        public GameState(WordDatabase words, ItemDatabase items, ISaveStorage storage)
        {
            this.words = words ?? new WordDatabase();
            this.items = items ?? new ItemDatabase();
            this.storage = storage ?? new MemorySaveStorage();
            LoadMeta();
        }

        // ---------- 알아듣기 ----------
        public bool Knows(string key) => meta.knownWords.Contains(key);

        /// <summary>단어를 배운다. 새로 배웠으면 true.</summary>
        public bool Learn(string key)
        {
            if (string.IsNullOrEmpty(key) || Knows(key)) return false;
            var entry = words.Find(key);
            if (entry == null)
            {
                Debug.LogWarning("[알아듣기] words.json에 없는 단어키: " + key);
                return false;
            }
            if (entry.lockedUntil == "true" && currentRoute() != "true") return false; // 진엔딩까지 잠금
            meta.knownWords.Add(key);
            freshWords.Add(key);
            SaveMeta();
            WordLearned?.Invoke(entry);
            return true;
        }

        public bool IsFresh(string key) => freshWords.Contains(key);
        public void MarkShown(IEnumerable<string> keys)
        {
            foreach (var k in keys) freshWords.Remove(k);
        }

        // ---------- 건네주기 ----------
        public bool HasItem(string id) => inventory.Contains(id);

        public bool GetItem(string id)
        {
            if (string.IsNullOrEmpty(id) || HasItem(id)) return false;
            var entry = items.Find(id);
            if (entry == null) Debug.LogWarning("[건네주기] items.json에 없는 아이템 ID: " + id);
            inventory.Add(id);
            if (entry != null) ItemGained?.Invoke(entry);
            return true;
        }

        /// <summary>물건을 주인에게 돌려주었다. 선반에서 사라진다.</summary>
        public bool ReturnItem(string id)
        {
            if (!inventory.Remove(id)) return false;
            if (!returned.Contains(id)) returned.Add(id);
            ItemReturned?.Invoke(items.Find(id));
            return true;
        }

        /// <summary>안내를 처음 보는 것이면 true를 돌려주고 본 것으로 적어 둔다.</summary>
        public bool FirstTimeTip(string id)
        {
            if (meta.tipsSeen.Contains(id)) return false;
            meta.tipsSeen.Add(id);
            SaveMeta();
            return true;
        }

        public bool IsExamined(string id) => examined.Contains(id);

        /// <summary>선반에서 물건을 조사한다. 사연이 열리고, 일본어가 적힌 물건이면 단어를 배운다.</summary>
        public void Examine(string id)
        {
            if (!HasItem(id)) return;
            if (!examined.Contains(id)) examined.Add(id);
            if (!meta.itemsEverExamined.Contains(id))
            {
                meta.itemsEverExamined.Add(id);
                SaveMeta();
            }
            var entry = items.Find(id);
            if (entry?.words != null)
                foreach (var w in entry.words) Learn(w);
        }

        // ---------- 엔딩 ----------
        public bool Cleared(string route) => meta.clearedRoutes.Contains(route);
        public bool TrueRouteUnlocked => Cleared("haru") && Cleared("yeoreum") && Cleared("gaeul");

        /// <summary>본 엔딩을 기록한다. 해피 엔딩(H1, Y1, G1)이면 그 루트를 클리어로 표시한다.</summary>
        public void RecordEnding(string endingId)
        {
            if (string.IsNullOrEmpty(endingId)) return;
            if (!meta.seenEndings.Contains(endingId)) meta.seenEndings.Add(endingId);
            meta.anyRouteFinished = true;
            string route = endingId == "H1" ? "haru" : endingId == "Y1" ? "yeoreum" : endingId == "G1" ? "gaeul" : null;
            if (route != null && !meta.clearedRoutes.Contains(route)) meta.clearedRoutes.Add(route);
            SaveMeta();
            EndingRecorded?.Invoke(endingId);
        }

        /// <summary>조각 수로 엔딩 종류를 정한다 (docs/10 3-2절). Ink 쪽 분기와 같은 규칙.</summary>
        public static string JudgeEnding(int piece) => piece >= 4 ? "happy" : piece >= 2 ? "normal" : "bad";

        // ---------- 인물 수첩·흐름 지도 ----------
        /// <summary>인물을 처음 만났으면 true.</summary>
        public bool Meet(string id)
        {
            if (string.IsNullOrEmpty(id) || meta.metChars.Contains(id) || characters.Find(id) == null) return false;
            meta.metChars.Add(id);
            SaveMeta();
            return true;
        }
        public bool HasMet(string id) => meta.metChars.Contains(id);

        public void ReachChapter(int n)
        {
            if (n <= meta.maxChapter) return;
            meta.maxChapter = n;
            SaveMeta();
        }

        public void EnterRoute(string route)
        {
            if (string.IsNullOrEmpty(route) || meta.routesEntered.Contains(route)) return;
            meta.routesEntered.Add(route);
            SaveMeta();
        }

        /// <summary>장면을 지나갔다고 적는다. 새 장면이면 true.</summary>
        public bool SeeScene(string knot)
        {
            if (string.IsNullOrEmpty(knot) || meta.scenesSeen.Contains(knot)) return false;
            meta.scenesSeen.Add(knot);
            return true;
        }
        public bool SceneSeen(string knot) => meta.scenesSeen.Contains(knot);

        /// <summary>고른 선택지를 적는다 (흐름 지도에 고른 말로 남는다).</summary>
        public void RecordPick(string knot, string text)
        {
            if (string.IsNullOrEmpty(knot) || string.IsNullOrEmpty(text)) return;
            var key = knot + "|" + text.Trim();
            if (meta.picks.Contains(key)) return;
            meta.picks.Add(key);
            SaveMeta();
        }
        public bool Picked(string knot, string text) => meta.picks.Contains(knot + "|" + (text ?? "").Trim());

        /// <summary>갈림길 저장이 하나라도 있는지 (처음 화면의 [갈림길부터]).</summary>
        public bool AnyBranchSaved()
        {
            foreach (var id in SaveNames.BranchIds) if (SlotExists(SaveNames.BranchAt(id))) return true;
            return false;
        }

        /// <summary>선반에 있지만 아직 살펴보지 않은 물건이 있는지 (선반 단추의 빨간 점).</summary>
        public bool HasUnexaminedItem()
        {
            foreach (var id in inventory) if (!examined.Contains(id)) return true;
            return false;
        }

        /// <summary>호감(0~21쯤)을 하트 다섯 칸으로. 공통 루트에서 한 사람에게 몰아주면 다 찬다 (2026-12-01 세 번째: 4마다 한 칸).</summary>
        public static int Hearts(int aff) => aff < 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(aff / 4f), 0, 5);

        /// <summary>인물 수첩 한 줄의 조건 (CharNote.when).</summary>
        public bool NoteUnlocked(string when)
        {
            if (string.IsNullOrEmpty(when)) return true;
            if (when.StartsWith("ch") && int.TryParse(when.Substring(2), out var n)) return meta.maxChapter >= n;
            if (when.StartsWith("route:")) return meta.routesEntered.Contains(when.Substring(6));
            if (when.StartsWith("clear:")) return Cleared(when.Substring(6));
            if (when.StartsWith("end:")) return meta.seenEndings.Contains(when.Substring(4));
            if (when.StartsWith("scene:")) return SceneSeen(when.Substring(6));
            return false;
        }

        // ---------- 읽은 문장 ----------
        public bool IsRead(int lineHash) => meta.readLines.Contains(lineHash);
        public void MarkRead(int lineHash)
        {
            if (!meta.readLines.Contains(lineHash)) meta.readLines.Add(lineHash);
        }

        // ---------- 저장 ----------
        public void ResetRun()
        {
            inventory.Clear();
            examined.Clear();
            returned.Clear();
            freshWords.Clear();
            nameRevealed = false;
        }

        void LoadMeta()
        {
            var json = storage.Read(SaveNames.Meta);
            if (!string.IsNullOrEmpty(json))
            {
                try { meta = JsonUtility.FromJson<MetaSave>(json) ?? new MetaSave(); }
                catch (Exception e) { Debug.LogError("meta.json을 읽지 못했습니다: " + e.Message); meta = new MetaSave(); }
            }
        }

        public void SaveMeta() => storage.Write(SaveNames.Meta, JsonUtility.ToJson(meta));

        public void WriteSlot(string name, SlotSave slot)
        {
            slot.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            slot.playerName = playerName;
            slot.nameRevealed = nameRevealed;
            slot.inventory = new List<string>(inventory);
            slot.examined = new List<string>(examined);
            slot.returned = new List<string>(returned);
            storage.Write(name, JsonUtility.ToJson(slot));
            SaveMeta();
        }

        public SlotSave ReadSlot(string name)
        {
            var json = storage.Read(name);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<SlotSave>(json); }
            catch (Exception e) { Debug.LogError(name + "을 읽지 못했습니다: " + e.Message); return null; }
        }

        public bool SlotExists(string name) => storage.Exists(name);

        public void ApplySlot(SlotSave slot)
        {
            ResetRun();
            playerName = slot.playerName ?? "";
            nameRevealed = slot.nameRevealed;
            inventory.AddRange(slot.inventory);
            examined.AddRange(slot.examined);
            if (slot.returned != null) returned.AddRange(slot.returned);
        }
    }
}
