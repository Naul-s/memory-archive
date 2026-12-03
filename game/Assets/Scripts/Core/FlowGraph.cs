using System.Collections.Generic;

namespace PixelVN
{
    public enum FlowKind { Scene, Option, Picked, Bonus, Rescue, Affection, Judge, Ending }

    /// <summary>흐름 지도의 노드 하나. 장면이면 장면 제목이, 선택지면 그 말이 노드 안에 적힌다.</summary>
    public sealed class FlowNode
    {
        public string id;
        public string title;         // 장면 제목, 선택지 문구, 엔딩 이름
        public FlowKind kind;
        public string lane;          // haru / yeoreum / gaeul / true. 공통이면 null
        public string[] knots;       // 이 중 하나라도 지나갔으면 본 노드
        public float x, y;           // x: 왼쪽 끝, y: 가운데
        public float w, h;
        public string desc;          // 아래 설명 줄 (갈림, 엔딩)
        public string jump;          // 여기서 다시 하기 저장 이름 (#save:branch:ID)
        public FlowChoicePoint point;// 갈림길 노드(Option)의 무리
        public int option = -1;      // Option: 무리 안의 몇 번째 말
        public List<FlowChoicePoint> folded = new List<FlowChoicePoint>(); // 장면 상자 안에 접힌 말 고르기 (갈림길이 아닌 선택지)
        public bool IsDiamond => kind == FlowKind.Affection || kind == FlowKind.Judge;
        public float Right => x + w;
        public float CenterX => x + w / 2f;
    }

    public sealed class FlowEdge
    {
        public string a, b;
        public bool detour;          // 보너스·구제처럼 조건이 맞을 때만 들르는 길
    }

    public sealed class FlowSection
    {
        public float x;
        public string text;
        public string jump;          // 이 장의 첫머리에서 다시 하기 (#save:branch:c2 ...)
    }

    /// <summary>
    /// 흐름 지도의 모양 (2026-12-01 네 번째, 사용자: "선택지는 많은데 분기는 1자다. 선택지에 따라 다른 장면으로 흘러가야 한다").
    /// 왼쪽에서 오른쪽으로 읽는다. 지도에서 갈라지는 곳은 두 가지뿐이다.
    ///   갈림길: 고른 말에 따라 다음 장면이 달라지는 선택지. 위아래 줄로 갈라져 "고른 말" 상자 → 그 갈래의 장면 → 다시 모인다.
    ///   호감 갈림: 방과 후, 불꽃놀이, 3장 끝. 분홍 하트 마름모 뒤로 사람마다 줄이 갈라진다.
    /// 장면 안에서 반응만 바뀌는 말 고르기는 장면 상자 안 둘째 줄("▸ 고른 말")로 접힌다.
    /// 루트(4장, 5장)는 사람마다 두 줄: 위는 마주하기, 아래는 곁에 두기. 끝에서 판정 마름모가 해피·노멀·배드로 갈라진다.
    /// 선택지 문구와 갈림길의 행선지는 원고에서 뽑은 Resources/Story/flow_choices.json 에서 온다 (FlowChoices).
    /// </summary>
    public static class FlowGraph
    {
        public const float CW = 112;      // 한 칸의 너비 (다음 노드까지)
        public const float BoxW = 100;
        public const float SceneH = 22, FoldH = 34, OptH = 34;
        public const float TopY = 34, RowGap = 42;
        public static float RowY(float r) => TopY + r * RowGap;
        public static readonly string[] LaneIds = { "haru", "yeoreum", "gaeul", "true" };
        /// <summary>루트에서 사람마다의 줄 (아래 줄은 곁에 두기·기다리기 갈래).</summary>
        public static readonly int[] LaneRows = { 0, 2, 4, 6 };

        static List<FlowNode> nodes;
        static List<FlowEdge> edges;
        static List<FlowSection> sections;
        static Dictionary<string, FlowNode> byId;
        static HashSet<FlowChoicePoint> forkPoints;
        static float width;

        public static List<FlowNode> Nodes { get { Ensure(); return nodes; } }
        public static List<FlowEdge> Edges { get { Ensure(); return edges; } }
        public static List<FlowSection> Sections { get { Ensure(); return sections; } }
        public static float Width { get { Ensure(); return width; } }
        public static float Height => RowY(7) + 24;

        public static FlowNode Find(string id) { Ensure(); return id != null && byId.TryGetValue(id, out var n) ? n : null; }

        /// <summary>선택지 목록이 바뀌었을 때 (테스트) 다시 짠다.</summary>
        public static void Rebuild() { nodes = null; Ensure(); }

        static void Ensure()
        {
            if (nodes != null) return;
            nodes = new List<FlowNode>();
            edges = new List<FlowEdge>();
            sections = new List<FlowSection>();
            byId = new Dictionary<string, FlowNode>();
            forkPoints = new HashSet<FlowChoicePoint>();
            width = 0;
            Build();
            Fold();
        }

        static FlowNode Add(string id, string title, FlowKind kind, float x, float y, float w, float h, string lane = null, string[] knots = null)
        {
            var n = new FlowNode { id = id, title = title, kind = kind, x = x, y = y, w = w, h = h, lane = lane, knots = knots ?? new[] { id } };
            nodes.Add(n);
            byId[id] = n;
            if (x + w + 16 > width) width = x + w + 16;
            return n;
        }

        static void Link(IEnumerable<string> from, string b, bool detour = false)
        {
            foreach (var a in from) edges.Add(new FlowEdge { a = a, b = b, detour = detour || IsDetour(a) });
        }

        /// <summary>장면 상자에 말 고르기를 접어 넣는다 (갈림길로 그려진 선택지는 뺀다). 접힌 말이 있으면 상자가 두 줄 높이가 된다.</summary>
        static void Fold()
        {
            foreach (var n in nodes)
            {
                if (n.kind != FlowKind.Scene && n.kind != FlowKind.Bonus && n.kind != FlowKind.Rescue) continue;
                foreach (var k in n.knots)
                {
                    int dot = k.IndexOf('.');
                    string kn = dot < 0 ? k : k.Substring(0, dot), st = dot < 0 ? null : k.Substring(dot + 1);
                    foreach (var p in FlowChoices.In(kn))
                    {
                        if (forkPoints.Contains(p) || n.folded.Contains(p)) continue;
                        if (st != null ? p.stitch == st : Owns(n, p)) n.folded.Add(p);
                    }
                }
                if (n.folded.Count > 0) n.h = FoldH;
            }
        }

        /// <summary>stitch 노드(knot.stitch)가 따로 있으면 그 stitch의 선택지는 그 노드 몫이다.</summary>
        static bool Owns(FlowNode n, FlowChoicePoint p)
        {
            if (string.IsNullOrEmpty(p.stitch)) return true;
            var own = Find(p.knot + "." + p.stitch);
            return own == null || own == n;
        }

        // ---------- 공통 루트 ----------
        sealed class Cursor
        {
            public float x;
            public List<string> prev = new List<string>();
        }

        static void Scene(Cursor c, string id, string title, string[] knots = null)
        {
            Add(id, title, FlowKind.Scene, c.x, RowY(1), BoxW, SceneH, null, knots);
            Link(c.prev, id);
            c.prev = new List<string> { id };
            c.x += CW;
        }

        /// <summary>그 knot의 선택지 가운데 행선지에 이 장면들이 들어 있는 무리.</summary>
        static FlowChoicePoint ForkPoint(string knot, IEnumerable<string> heads)
        {
            var list = FlowChoices.In(knot);
            foreach (var p in list)
                foreach (var h in heads)
                    if (p.targets.Contains(h.Split('.')[0]) || p.targets.Contains(Tail(h))) return p;
            // 선택지 뒤에서 변수로 갈리는 곳: #branch 가 붙은 무리 가운데 말 수가 갈래 수와 같은 것
            int n = 0;
            foreach (var h in heads) n++;
            for (int i = list.Count - 1; i >= 0; i--)
                if (list[i].fork && list[i].texts.Count == n) return list[i];
            return null;
        }

        static string Tail(string id) { int d = id.IndexOf('.'); return d < 0 ? id : id.Substring(d + 1); }

        /// <summary>
        /// 갈림길: knot 안의 선택지가 서로 다른 장면으로 간다. 갈래마다 줄(row) 하나: 고른 말 상자 → 그 갈래의 장면들.
        /// 갈래 장면은 "id|제목". 행선지를 원고에서 못 찾으면 고른 말 상자 없이 장면만 잇는다.
        /// </summary>
        static List<string> Fork(float x, List<string> prev, string knot, int[] rows, string[][] branches, string lane, out float endX, string jump = null)
        {
            var heads = new List<string>();
            foreach (var b in branches) heads.Add(b[0].Split('|')[0]);
            var p = ForkPoint(knot, heads);
            if (p != null) forkPoints.Add(p);
            // 갈래마다 선택지 번호. 원고에서 행선지가 그 장면인 말, 없으면 행선지 없이 아래로 흘러가는 말 (하나만 남았을 때)
            var optOf = new int[branches.Length];
            var used = new HashSet<int>();
            for (int bi = 0; bi < branches.Length; bi++)
            {
                optOf[bi] = -1;
                if (p == null) continue;
                string head = heads[bi];
                for (int i = 0; i < p.targets.Count; i++)
                    if (p.targets[i] == head.Split('.')[0] || p.targets[i] == Tail(head)) { optOf[bi] = i; used.Add(i); break; }
            }
            if (p != null)
            {
                // 행선지가 원고에 바로 적혀 있지 않은 말(선택지 뒤에서 변수로 갈리는 곳)은 남은 갈래에 차례대로 맞춘다
                var free = new List<int>();
                for (int i = 0; i < p.targets.Count; i++) if (!used.Contains(i) && string.IsNullOrEmpty(p.targets[i])) free.Add(i);
                var missing = new List<int>();
                for (int bi = 0; bi < branches.Length; bi++) if (optOf[bi] < 0) missing.Add(bi);
                if (missing.Count == free.Count)
                    for (int m = 0; m < missing.Count; m++) optOf[missing[m]] = free[m];
            }
            var ends = new List<string>();
            int longest = 0;
            for (int bi = 0; bi < branches.Length; bi++)
            {
                float bx = x;
                float y = RowY(rows[bi]);
                var from = new List<string>(prev);
                int opt = optOf[bi];
                if (opt >= 0)
                {
                    string oid = "fork:" + knot + ":" + opt;
                    var on = Add(oid, p.texts[opt], FlowKind.Option, bx, y, BoxW, OptH, lane, new[] { knot });
                    on.point = p;
                    on.option = opt;
                    on.desc = branches[bi][0].Split('|')[1];
                    on.jump = jump;
                    Link(from, oid);
                    from = new List<string> { oid };
                    bx += CW;
                }
                foreach (var it in branches[bi])
                {
                    var parts = it.Split('|');
                    string[] knots = parts.Length > 2 ? parts[2].Split(',') : null;
                    Add(parts[0], parts[1], FlowKind.Scene, bx, y, BoxW, SceneH, lane, knots);
                    Link(from, parts[0]);
                    from = new List<string> { parts[0] };
                    bx += CW;
                }
                ends.AddRange(from);
                int len = branches[bi].Length + (opt >= 0 ? 1 : 0);
                if (len > longest) longest = len;
            }
            endX = x + longest * CW;
            return ends;
        }

        static void CommonFork(Cursor c, string knot, string[][] branches)
        {
            int[] rows = branches.Length == 2 ? new[] { 0, 2 } : new[] { 0, 1, 2 };
            c.prev = Fork(c.x, c.prev, knot, rows, branches, null, out float end);
            c.x = end;
        }

        /// <summary>호감으로 저절로 갈리는 곳: 하트 마름모 뒤로 사람마다 줄. 줄마다 장면이 이어진다.</summary>
        static void Pool(Cursor c, string id, string title, string desc, string[][] lanes, string jump = null, int[] rows = null)
        {
            var d = Add(id, title, FlowKind.Affection, c.x, RowY(1), 12, 12, null, Flatten(lanes));
            d.desc = desc;
            d.jump = jump;
            Link(c.prev, id);
            float x0 = c.x + 30;
            var ends = new List<string>();
            int longest = 0;
            for (int r = 0; r < lanes.Length; r++)
            {
                string prev = id;
                float x = x0;
                int row = rows != null ? rows[r] : r;
                foreach (var it in lanes[r])
                {
                    var parts = it.Split('|');
                    string[] knots = parts.Length > 2 ? parts[2].Split(',') : null;
                    Add(parts[0], parts[1], FlowKind.Scene, x, RowY(row), BoxW, SceneH, LaneIds[r], knots);
                    edges.Add(new FlowEdge { a = prev, b = parts[0] });
                    prev = parts[0];
                    x += CW;
                }
                ends.Add(prev);
                if (lanes[r].Length > longest) longest = lanes[r].Length;
            }
            c.prev = ends;
            c.x = x0 + longest * CW;
        }

        static string[] Flatten(string[][] lanes)
        {
            var l = new List<string>();
            foreach (var lane in lanes) foreach (var it in lane) { var p = it.Split('|'); l.AddRange(p.Length > 2 ? p[2].Split(',') : new[] { p[0] }); }
            return l.ToArray();
        }

        // ---------- 루트 ----------
        /// <summary>한 사람의 줄에 장면을 잇는다. "id|제목". 제목 앞에 +는 보너스, !는 보리의 구제(조건이 맞을 때만 들르는 곁길).</summary>
        static float Lane(float x, int row, string lane, ref List<string> prev, params string[] items)
        {
            string pendingDetour = null;
            List<string> mainPrev = prev;
            float y = RowY(row);
            foreach (var it in items)
            {
                var parts = it.Split('|');
                string id = parts[0], title = parts[1];
                if (title.StartsWith("+") || title.StartsWith("!"))
                {
                    var kind = title[0] == '+' ? FlowKind.Bonus : FlowKind.Rescue;
                    var b = Add(id, title.Substring(1), kind, x, y, BoxW, SceneH, lane);
                    b.desc = kind == FlowKind.Bonus ? "보너스 장면. 이 사람과 많이 가까워졌을 때만 들른다." : "보리가 도와주는 장면. 일이 잘 안 풀렸을 때 한 번만 들른다.";
                    Link(mainPrev, id, true);
                    pendingDetour = id;
                    x += CW;
                    continue;
                }
                string[] knots = parts.Length > 2 ? parts[2].Split(',') : null;
                Add(id, title, FlowKind.Scene, x, y, BoxW, SceneH, lane, knots);
                foreach (var a in mainPrev) edges.Add(new FlowEdge { a = a, b = id, detour = IsDetour(a) });
                if (pendingDetour != null) { edges.Add(new FlowEdge { a = pendingDetour, b = id, detour = true }); pendingDetour = null; }
                mainPrev = new List<string> { id };
                x += CW;
            }
            // 마지막이 곁길이면 다음 장면으로도 점선이 이어지게 남긴다
            prev = pendingDetour != null ? new List<string>(mainPrev) { pendingDetour } : mainPrev;
            return x;
        }

        static bool IsDetour(string id)
        {
            var n = Find(id);
            return n != null && (n.kind == FlowKind.Bonus || n.kind == FlowKind.Rescue);
        }

        /// <summary>루트 4장: 앞 장면들 → 갈림길(마주하기 / 곁에 두기) → 다시 모이는 장면들.</summary>
        static readonly string[] ArcJumps = { "h_arc", "y_arc", "g_arc", "t_arc" };

        static float RouteAutumn(float x, int r, string entry, string[] before, string forkKnot, string[] face, string[] keep, string[] after, out List<string> tail)
        {
            string lane = LaneIds[r];
            int row = LaneRows[r];
            var prev = new List<string> { entry };
            x = Lane(x, row, lane, ref prev, before);
            var ends = Fork(x, prev, forkKnot, new[] { row, row + 1 }, new[] { face, keep }, lane, out float end, ArcJumps[r]);
            x = end;
            x = Lane(x, row, lane, ref ends, after);
            tail = ends;
            return x;
        }

        static void Build()
        {
            var c = new Cursor { x = 8 };
            // ---------- 1장 봄 ----------
            sections.Add(new FlowSection { x = c.x, text = "1장 봄" });
            Scene(c, "ch1_01_lostfound", "보관함의 봄");
            Scene(c, "ch1_02_arrival", "교환학생");
            Scene(c, "ch1_03_wordbook", "단어장");
            Scene(c, "ch1_04_track", "트랙의 반장");
            Scene(c, "ch1_05_snackbar", "분식집 할머니");
            Scene(c, "ch1_06_handover", "전 당번");
            CommonFork(c, "ch1_06_handover", new[]
            {
                new[] { "ch1_06a_trace|낯선 글씨를 따라" },
                new[] { "ch1_06b_owner|오늘의 주인" },
            });
            Scene(c, "ch1_07_library", "도서실의 기록");
            Pool(c, "pool_c1", "방과 후, 누가 먼저 올까", "4월 말과 5월 중순의 방과 후. 그동안 가장 가까워진 사람이 먼저 찾아온다. 같은 사람이 두 번 오면 그 사람의 다음 이야기.",
                new[]
                {
                    new[] { "ch1_fh1|일기 숙제", "ch1_fh2|전화가 싫은 이유" },
                    new[] { "ch1_fy1|출석 부르기", "ch1_fy2|벼락치기" },
                    new[] { "ch1_fg1|홍차와 대출 카드", "ch1_fg2|졸업 사진" },
                });
            Scene(c, "ch1_08_shelter", "셋이 피한 비");
            Scene(c, "ch1_09_notice", "철거 공고");
            Scene(c, "ch1_end", "봄의 끝");

            // ---------- 2장 장마 ----------
            sections.Add(new FlowSection { x = c.x, text = "2장 장마", jump = "c2" });
            Scene(c, "ch2_01_committee", "축제 준비 위원");
            Scene(c, "ch2_02_seat34", "34번째 자리");
            CommonFork(c, "ch2_02_seat34", new[]
            {
                new[] { "ch2_02a_roster|작년의 출석부" },
                new[] { "ch2_02b_desk|서른네 번째 책상" },
            });
            Scene(c, "ch2_03_exchange", "단어 교환");
            Pool(c, "pool_c2", "방과 후, 누가 먼저 올까", "6월 하순과 7월 중순의 방과 후. 그동안 가장 가까워진 사람이 먼저 찾아온다.",
                new[]
                {
                    new[] { "ch2_fh1|종이학", "ch2_fh2|발표 연습" },
                    new[] { "ch2_fy1|비 오는 트랙", "ch2_fy2|우는 후배" },
                    new[] { "ch2_fg1|장마의 도서실", "ch2_fg2|모의고사 성적표" },
                });
            Scene(c, "ch2_04b_rain", "장마 정전");
            Scene(c, "ch2_04_archive", "축제의 역사");
            Scene(c, "ch2_05_birthday", "반장의 생일");

            // ---------- 3장 여름 ----------
            sections.Add(new FlowSection { x = c.x, text = "3장 여름", jump = "c3" });
            Scene(c, "ch2_06_bori", "보리가 없어졌다");
            CommonFork(c, "ch2_06_bori", new[]
            {
                new[] { "ch2_06a_low|낮은 데" },
                new[] { "ch2_06b_out|실외기 그늘" },
                new[] { "ch2_06c_store|닫힌 창고" },
            });
            Scene(c, "ch2_06_bori.stairs", "2층 계단 앞");
            Scene(c, "ch2_07_letter", "30년 전의 편지");
            Pool(c, "pool_days", "축제 준비 사흘", "8월 첫째 주의 사흘. 오후마다 그동안 가장 가까워진 사람이 찾아온다.",
                new[]
                {
                    new[] { "ch2_dh1|탁구공 백 개", "ch2_dh2|할머니의 국물", "ch2_dh3|정문 벤치" },
                    new[] { "ch2_dy1|바통", "ch2_dy2|현수막", "ch2_dy3|소나기" },
                    new[] { "ch2_dg1|장서 점검", "ch2_dg2|셔터", "ch2_dg3|돌아가는 길" },
                });
            Scene(c, "ch2_08_eve", "축제 전야");
            Scene(c, "ch2_09_festival", "자매축제");
            Pool(c, "d_fw", "불꽃놀이, 누가 찾으러 올까", "그날 밤 나를 찾으러 오는 사람은 그동안 가장 가까워진 사람이다.",
                new[]
                {
                    new[] { "ch2_10_fireworks.with_haru|방파제" },
                    new[] { "ch2_10_fireworks.with_yeoreum|스탠드 맨 윗단" },
                    new[] { "ch2_10_fireworks.with_gaeul|도서실 창가" },
                });
            Scene(c, "ch2_11_return", "돌려주자");
            Pool(c, "d_lock", "누가 돌아올까", "가장 가까워진 사람이 보관함에 돌아와 그 사람의 이야기로 들어간다. 세 사람과 고르게 가까워졌다면 셋이 같이 돌아온다.",
                new[]
                {
                    new[] { "ch2_12_haru|하루가 돌아온다" },
                    new[] { "ch2_12_yeoreum|반장이 돌아온다" },
                    new[] { "ch2_12_gaeul|선배가 돌아온다" },
                    new[] { "ch2_12_all|셋이 돌아온다" },
                }, jump: "return", rows: LaneRows);
            byId["d_lock"].knots = new[] { "ch2_12_back", "ch2_12_haru", "ch2_12_yeoreum", "ch2_12_gaeul", "ch2_12_all" };

            // ---------- 4장 가을 (루트: 다섯째 장면 뒤에서 두 갈래) ----------
            float r4 = c.x;
            sections.Add(new FlowSection { x = r4, text = "4장 가을" });
            var tails = new List<string>[4];
            float e1 = RouteAutumn(r4, 0, "ch2_12_haru",
                new[] { "h3_01_search|말 한마디", "h3_02_cranes|종이학 101마리", "h3_03_dictation|받아쓰기", "h3_03b_palm|+손바닥", "h3_04_sea|가을 바다", "h3_05_drift|한 권이면 되지" },
                "h3_05_drift",
                new[] { "h3_06_photo|10년 전의 사진", "h3_07_hospital|시립병원 5층", "h3_08_phantom|환상" },
                new[] { "h3_06k_kimjang|김장", "h3_07k_alone|혼자 간 병원", "h3_08k_lie|알고 있었어요?" },
                new[] { "h3_09_resolve|그래도", "h3_09_bori|!보리" }, out tails[0]);
            float e2 = RouteAutumn(r4, 1, "ch2_12_yeoreum",
                new[] { "y3_01_report|분실 신고", "y3_02_relay|계주", "y3_03_tteokbokki|떡볶이 2인분", "y3_03b_stopwatch|+스톱워치", "y3_04_notebook|지워진 칸", "y3_05_drift|여기 있잖아" },
                "y3_05_drift",
                new[] { "y3_06_halfpin|반쪽", "y3_07_hospital|달리는 반장", "y3_08_rain|비 오는 트랙" },
                new[] { "y3_06k_dawn|새벽 기록", "y3_07k_notebook|버리려던 노트", "y3_08k_ward|혼자 달린 길" },
                new[] { "y3_09_resolve|그만 버틸래", "y3_09_bori|!보리" }, out tails[1]);
            float e3 = RouteAutumn(r4, 2, "ch2_12_gaeul",
                new[] { "g3_01_missing|한 권이 비는 책장", "g3_02_ledger|두 사람의 글씨", "g3_03_birthday|10월 30일", "g3_03b_nap|+낮잠", "g3_04_blackout|정전", "g3_05_drift|아직" },
                "g3_05_drift",
                new[] { "g3_06_bookmark|낙엽 책갈피", "g3_07_hospital|같은 구급차", "g3_08_unwritten|적지 않은 날" },
                new[] { "g3_06k_today|오늘만 적는 수첩", "g3_07k_exam|수능 날", "g3_08k_clip|스크랩 한 장" },
                new[] { "g3_09_resolve|없어지지 마", "g3_09_bori|!보리" }, out tails[2]);
            float e4 = RouteAutumn(r4, 3, "ch2_12_all",
                new[] { "t3_01_together|같이 찾자", "t3_02_window|여름이 가을의 수첩을", "t3_03_syllables|가을이 하루의 종이학을", "t3_04_gap|하루가 여름의 머리핀을", "t3_05_records|기록은 한 곳을" },
                "t3_05_records",
                new[] { "t3_06_ward|병원" },
                new[] { "t3_06b_wait|기다리는 보관함" },
                new[] { "t3_07_confess|세 개의 고백" }, out tails[3]);

            // ---------- 5장 겨울 ----------
            float r5 = System.Math.Max(System.Math.Max(e1, e2), System.Math.Max(e3, e4));
            sections.Add(new FlowSection { x = r5, text = "5장 겨울" });
            string[][] winter =
            {
                new[] { "h4_01_call|전화", "h4_02_promise|약속의 절반", "h4_03|마지막 밤|h4_03_lastnight,h4_03_dim,h4_03_words" },
                new[] { "y4_01_stairs|계단 아래", "y4_02_called|그날 하려던 말", "y4_03|같은 시각, 같은 계단|y4_03_sametime,y4_03_dim" },
                new[] { "g4_01_boxes|2층에서 내려온 상자", "g4_02_letter|부치지 못한 편지", "g4_03|졸업식 전날의 계단|g4_03_stairs,g4_03_dim" },
                new[] { "t4_01_fading|출입 금지", "t4_02_gather|이번에는 세 사람이", "t4_03_name|약속, 지키러 왔어", "t4_04_wake|병원의 아침", "t4_05_festival|다음 해 여름" },
            };
            float re = r5;
            for (int r = 0; r < 4; r++)
            {
                var prev = tails[r];
                float xe = Lane(r5, LaneRows[r], LaneIds[r], ref prev, winter[r]);
                tails[r] = prev;
                if (xe > re) re = xe;
            }

            // ---------- 엔딩: 판정 마름모 → 해피·노멀·배드 ----------
            sections.Add(new FlowSection { x = re, text = "엔딩" });
            string[][] ends = { new[] { "H1", "H2", "H3" }, new[] { "Y1", "Y2", "Y3" }, new[] { "G1", "G2", "G3" } };
            for (int r = 0; r < 3; r++)
            {
                string lane = LaneIds[r];
                float y = RowY(LaneRows[r]);
                string judge = "judge_" + lane;
                var j = Add(judge, "결말", FlowKind.Judge, re, y, 12, 12, lane, Find(winter[r][2].Split('|')[0]).knots);
                j.desc = "그 가을에 무엇을 함께 마주했는지, 건넨 것이 그 사람에게 얼마나 닿았는지에 따라 결말이 갈린다.";
                foreach (var a in tails[r]) edges.Add(new FlowEdge { a = a, b = judge, detour = IsDetour(a) });
                for (int i = 0; i < 3; i++)
                {
                    Add(ends[r][i], Endings.Title(ends[r][i]), FlowKind.Ending, re + 30, y - 4 + i * 22, 64, 16, lane, new string[0]);
                    edges.Add(new FlowEdge { a = judge, b = ends[r][i] });
                }
            }
            Add("T", Endings.Title("T"), FlowKind.Ending, re + 30, RowY(LaneRows[3]), 64, 16, "true", new string[0]);
            Link(tails[3], "T");
        }

        /// <summary>지금 읽는 자리(knot 또는 knot.stitch)가 들어 있는 장면 노드.</summary>
        public static FlowNode NodeAt(string knot, string path)
        {
            if (string.IsNullOrEmpty(knot)) return null;
            FlowNode hit = null;
            foreach (var n in Nodes)
            {
                if (n.kind != FlowKind.Scene && n.kind != FlowKind.Bonus && n.kind != FlowKind.Rescue) continue;
                foreach (var k in n.knots)
                {
                    if (k == path || (path != null && k.Contains(".") && path.StartsWith(k + "."))) return n;
                    if (k == knot && hit == null) hit = n;
                }
            }
            if (hit != null) return hit;
            // 사흘의 아침(ch2_days)이나 갈림 장면(ch2_12_back)처럼 노드가 따로 없는 곳은 그 갈림으로
            foreach (var n in Nodes)
                if (n.IsDiamond && System.Array.IndexOf(n.knots, knot) >= 0) return n;
            return null;
        }
    }
}
