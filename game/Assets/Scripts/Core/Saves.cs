using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PixelVN
{
    /// <summary>회차를 넘어 남는 값 (docs/10 1-2절). 파일: meta.json</summary>
    [Serializable]
    public class MetaSave
    {
        public int version = 1;
        public List<string> knownWords = new List<string>();     // 단어장 (회차 유지)
        public List<string> clearedRoutes = new List<string>();  // 해피 엔딩으로 끝낸 루트
        public List<string> seenEndings = new List<string>();    // 본 엔딩 (H1~H3, Y1~Y3, G1~G3, T)
        public List<string> itemsEverExamined = new List<string>(); // 보관함 도감
        public List<int> readLines = new List<int>();            // 읽은 문장 (빨리 넘기기용 해시)
        public List<string> tipsSeen = new List<string>();       // 이미 보여 준 안내 (#tip)
        public int[] lastAffection = new int[3];                 // 마지막으로 공통 루트를 끝낸 호감도 (분기에서 시작)
        public bool anyRouteFinished;                            // "여름 끝에서 시작" 해금
        // 인물 수첩·흐름 지도 (2026-12-01)
        public List<string> metChars = new List<string>();       // 만난 인물 (무대에 나오거나 말한 적 있음)
        public int maxChapter;                                   // 가장 멀리 간 장 (#chapter)
        public List<string> routesEntered = new List<string>();  // 들어가 본 루트
        public List<string> scenesSeen = new List<string>();     // 지나간 장면(knot) 이름
        public List<string> picks = new List<string>();          // 고른 선택지 "knot|문구" (흐름 지도, 회차 유지)
    }

    [Serializable]
    public class CharState
    {
        public string id;
        public string expr = "neutral";
        public string pos = "center";
        public string outfit = "default";
    }

    /// <summary>무대의 현재 모습. 불러오기 때 그대로 되살린다.</summary>
    [Serializable]
    public class StageState
    {
        public string bg = "";
        public string cg = "";
        public string bgm = "";
        public bool shelfOpen;
        public List<CharState> chars = new List<CharState>();

        public StageState Clone() => JsonUtility.FromJson<StageState>(JsonUtility.ToJson(this));
    }

    /// <summary>한 회차 안의 저장. 파일: slot_auto.json, slot_1.json ...</summary>
    [Serializable]
    public class SlotSave
    {
        public int version = 1;
        public string savedAt = "";
        public string label = "";            // 저장 화면에 보일 한 줄 (마지막 대사)
        public string playerName = "";
        public bool nameRevealed;            // 진엔딩 t10 이후 참
        public string inkState = "";         // Ink Story.state.ToJson()
        public List<string> inventory = new List<string>();
        public List<string> examined = new List<string>();
        public List<string> returned = new List<string>();   // 이번 회차에 돌려준 물건 (인물 수첩)
        public StageState stage = new StageState();
    }

    public interface ISaveStorage
    {
        bool Exists(string name);
        string Read(string name);
        void Write(string name, string text);
        void Delete(string name);
    }

    public sealed class FileSaveStorage : ISaveStorage
    {
        readonly string dir;

        public FileSaveStorage(string dir)
        {
            this.dir = dir;
            Directory.CreateDirectory(dir);
        }

        string PathOf(string name) => Path.Combine(dir, name);
        public bool Exists(string name) => File.Exists(PathOf(name));
        public string Read(string name) => File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name)) : null;

        public void Write(string name, string text)
        {
            // 쓰는 도중 꺼져도 이전 저장이 깨지지 않게 임시 파일에 쓰고 바꿔치기한다
            var tmp = PathOf(name) + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(PathOf(name))) File.Delete(PathOf(name));
            File.Move(tmp, PathOf(name));
        }

        public void Delete(string name)
        {
            if (File.Exists(PathOf(name))) File.Delete(PathOf(name));
        }
    }

    /// <summary>테스트와 미리보기용.</summary>
    public sealed class MemorySaveStorage : ISaveStorage
    {
        readonly Dictionary<string, string> files = new Dictionary<string, string>();
        public bool Exists(string name) => files.ContainsKey(name);
        public string Read(string name) => files.TryGetValue(name, out var t) ? t : null;
        public void Write(string name, string text) => files[name] = text;
        public void Delete(string name) => files.Remove(name);
    }

    public static class SaveNames
    {
        public const string Meta = "meta.json";
        public const string Auto = "slot_auto.json";
        /// <summary>2장 끝의 갈림길. 엔딩을 본 뒤 여기서부터 다른 루트를 고를 수 있다 (#save:branch).</summary>
        public const string Branch = "slot_branch.json";
        public static string Slot(int n) => "slot_" + n + ".json";
        /// <summary>다시 하기 저장 (#save:branch:ID). 흐름 지도의 [여기서 다시]가 연다. "return"은 예전 이름(slot_branch.json)을 그대로 쓴다.
        /// c2·c3은 2장·3장의 첫머리, return은 3장 끝의 갈림 (2026-12-01 세 번째).</summary>
        public static string BranchAt(string id) => string.IsNullOrEmpty(id) || id == "return" ? Branch : "slot_branch_" + id + ".json";
        public static readonly string[] BranchIds = { "c2", "c3", "return", "h_arc", "y_arc", "g_arc", "t_arc" };
    }
}
