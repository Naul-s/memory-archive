using System.Collections.Generic;

namespace PixelVN
{
    /// <summary>엔딩 10개의 이름과 종류 (docs/10 7절).</summary>
    public static class Endings
    {
        public const int Count = 10;

        static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
        {
            { "H1", "알아볼게" }, { "H2", "빈칸" }, { "H3", "처음 뵙겠습니다" },
            { "Y1", "이번엔 내가 먼저" }, { "Y2", "지워진 칸" }, { "Y3", "서른세 명" },
            { "G1", "첫 장" }, { "G2", "적지 않은 페이지" }, { "G3", "기록 없음" },
            { "T", "너에게 돌려줄 말" },
        };

        public static bool Exists(string id) => id != null && Titles.ContainsKey(id);
        public static string Title(string id) => Exists(id) ? "「" + Titles[id] + "」" : "";

        /// <summary>happy, normal, bad, true 중 하나.</summary>
        public static string Kind(string id)
        {
            if (id == "T") return "true";
            if (string.IsNullOrEmpty(id) || id.Length < 2) return "";
            return id[1] == '1' ? "happy" : id[1] == '2' ? "normal" : "bad";
        }

        /// <summary>엔딩 카드 아래에 붙는 한 줄. 다음에 무엇을 할 수 있는지 알려 준다 (공략을 말하지는 않는다).</summary>
        public static string Hint(string id, int clearedRoutes, bool branchSaved)
        {
            string again = branchSaved ? "처음 화면의 [갈림길부터]에서 다시 고를 수 있다." : "";
            switch (Kind(id))
            {
                case "true": return "돌려주었다.";
                case "happy":
                    return clearedRoutes >= 3
                        ? "세 사람의 것을 모두 돌려주었다. 갈림길에 줄이 하나 더 생겼다.\n" + again
                        : "보관함에는 아직 주인을 못 찾은 것이 남아 있다.\n" + again;
                case "normal": return "돌려주지 못한 것이 남았다. 물건의 사연과 그 사람의 말을 다시 맞춰 보자.\n" + again;
                case "bad": return "거의 아무것도 돌려주지 못했다. 선반의 물건을 먼저 살펴보자.\n" + again;
                default: return "";
            }
        }
    }
}
