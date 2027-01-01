using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>벽 장식: 창·문·벽 앞의 상자를 가리지 않는지, 제자리 밖으로 삐져나오지 않는지, 지도마다 다른지, 면 수와 만드는 시간, 밤에 켜진 창.</summary>
static class FacadeTests
{
    /// <summary>그리는 대신 면 수와 차지한 자리를 잰다.</summary>
    sealed class Tally : IFacadePen
    {
        public int Faces;
        /// <summary>조각마다 앞에서 본 네모와 튀어나온 거리.</summary>
        public readonly List<(FacadeRect r, float back, float front)> Bits = new List<(FacadeRect, float, float)>();
        void Add(float pad, params WallPoint[] p) => Bits.Add((new FacadeRect(p.Min(q => q.U) - pad, p.Min(q => q.Y) - pad, p.Max(q => q.U) + pad, p.Max(q => q.Y) + pad), p.Min(q => q.O) - pad, p.Max(q => q.O) + pad));
        public void Box(WallPoint at, float w, float h, float d, Tint c, float tex) { Faces += 12; Bits.Add((FacadeRect.At(at.U, at.Y, w, h), at.O - d * 0.5f, at.O + d * 0.5f)); }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint t, float tex) { Faces += 2; Add(0f, a, b, c, d); }
        public void Beam(WallPoint a, WallPoint b, float thick, Tint c) { Faces += 12; Add(thick * 0.5f, a, b); }
        public void Spike(WallPoint r, float l, float rad, Tint c) { Faces += 10; Bits.Add((new FacadeRect(r.U - rad, r.Y - l, r.U + rad, r.Y), r.O - rad, r.O + rad)); }
    }

    /// <summary>띠 창을 쓰는 건물 (RaidWorld.PlanLookOf 의 Windows = 2).</summary>
    public static bool StripWindows(PlanLook k) => k == PlanLook.Factory || k == PlanLook.Metal || k == PlanLook.Lab || k == PlanLook.Stone || k == PlanLook.Chapel;

    sealed class Sum
    {
        public int Walls, Dressed, Marks, Faces, Worst, LitWalls, LitHouses, Panes, LitPanes;
        public double Ms;
        public readonly Dictionary<FacadeKind, int> Kinds = new Dictionary<FacadeKind, int>();
        public readonly List<string> Bad = new List<string>();
        public int BadCount;
        public void Fail(string s) { BadCount++; if (Bad.Count < 6) Bad.Add(s); }
    }

    public static void Run(Action<bool, string> check)
    {
        Words(check);
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        check(maps.Count == 7, "벽 장식: 지도 일곱");
        var sums = new Sum[maps.Count];
        // 지도마다 따로 재고 알림은 차례대로
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i], false));
        var odd = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => odd[i] = Walk(maps[i], true));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id;
            var s = sums[i];
            check(s.BadCount == 0, $"{id} 벽 장식 잘못 {s.BadCount}: {string.Join(" / ", s.Bad)}");
            check(odd[i].BadCount == 0, $"{id} 벽 장식(창 갈래를 바꾸어) 잘못 {odd[i].BadCount}: {string.Join(" / ", odd[i].Bad)}");
            check(s.Dressed > s.Walls * 0.55f, $"{id} 꾸민 벽 {s.Dressed}/{s.Walls}");
            check(s.Kinds.Count >= 10, $"{id} 장식 갈래 {s.Kinds.Count}");
            check(s.Faces < 420000 && s.Worst < 2600, $"{id} 벽 장식 면 {s.Faces}, 한 벽 가장 많게 {s.Worst}");
            int houses = maps[i].Plan.Buildings.Count;
            check(s.LitHouses > houses * 0.05f && s.LitHouses < houses * 0.3f, $"{id} 불 켜진 건물 {s.LitHouses}/{houses}");
            check(s.LitPanes < s.Panes * 0.09f, $"{id} 불 켜진 창 {s.LitPanes}/{s.Panes}");
            Console.WriteLine($"벽 장식 {id}: 벽 {s.Walls} 가운데 {s.Dressed}, 장식 {s.Marks}, 면 {s.Faces} (한 벽 가장 많게 {s.Worst}), 불 켜진 창 {s.LitPanes}/{s.Panes} (벽 {s.LitWalls}, 건물 {s.LitHouses}/{houses}), {s.Ms:0}ms, {string.Join(" ", s.Kinds.OrderByDescending(k => k.Value).Select(k => k.Key + ":" + k.Value))}");
        }
        // 지도마다 성격이 다르다: 가장 흔한 장식 넷이 똑같은 두 지도가 없다
        var tops = sums.Select(s => string.Join(",", s.Kinds.OrderByDescending(k => k.Value).Take(4).Select(k => k.Key).OrderBy(k => k))).ToList();
        check(tops.Distinct().Count() == tops.Count, "지도마다 흔한 장식이 다름: " + string.Join(" | ", tops));
        check(sums[maps.FindIndex(m => m.Id == "airfield")].Kinds.ContainsKey(FacadeKind.Icicles) && !sums[maps.FindIndex(m => m.Id == "factory")].Kinds.ContainsKey(FacadeKind.Icicles), "고드름은 눈 지도에만");
        check(FacadeRules.GlowMax <= 0.45f, "켜진 창은 등불보다 훨씬 어둡다");
    }

    static void Words(Action<bool, string> check)
    {
        // 실제 상표와 헷갈릴 말
        string[] real = { "삼성", "엘지", "현대", "기아", "롯데", "신세계", "이마트", "홈플러스", "스타벅스", "맥도날드", "버거킹", "파리바게", "뚜레쥬르", "국민은행", "신한", "우리은행", "하나은행", "농협", "올리브영", "다이소", "나이키", "아디다스", "코카", "펩시", "농심", "오뚜기", "카카오", "네이버", "한국", "서울" };
        foreach (var w in FacadeRules.AllWords())
        {
            check(w.Length >= 1 && w.Length <= 8 && w.All(FacadeText.Knows), "간판 글: " + w);
            check(!real.Any(w.Contains), "지어낸 이름: " + w);
        }
        var shapes = new HashSet<string>();
        int drawn = 0;
        foreach (char c in FacadeRules.AllWords().SelectMany(w => w).Distinct().Concat("0123456789제호동창고안전일"))
        {
            var l = FacadeText.Of(c);
            check(l.Count >= 2 && l.Count <= 26, $"글자 획 {c} {l.Count}");
            check(l.All(s => Math.Min(Math.Min(s.X0, s.X1), Math.Min(s.Y0, s.Y1)) > -0.02f && Math.Max(Math.Max(s.X0, s.X1), Math.Max(s.Y0, s.Y1)) < 1.02f), "글자가 네모 안에 듦: " + c);
            if (shapes.Add(string.Join(";", l.Select(s => $"{s.X0:0.00},{s.Y0:0.00},{s.X1:0.00},{s.Y1:0.00}")) + (FacadeRules.AllWords().Any(w => w.IndexOf(c) >= 0) ? "" : c.ToString()))) drawn++;
        }
        check(drawn > 100, "서로 다른 글자 " + drawn);
    }

    static Sum Walk(MapDefinition map, bool swap)
    {
        var sum = new Sum();
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        bool snow = map.Layout == MapLayout.Snow;
        var t = new Stopwatch();
        t.Start();
        var index = new FacadeIndex(plan);
        t.Stop();
        foreach (var b in plan.Buildings)
        {
            var state = new FacadeState();
            bool lit = false;
            string last = null;
            foreach (var line in b.Walls)
            {
                if (!line.Outer) continue;
                float side = line.AlongX ? (line.Line < (b.Z0 + b.Z1) * 0.5f ? 1f : -1f) : (line.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f);
                var place = plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout);
                foreach (var (from, to) in line.Solids())
                {
                    sum.Walls++;
                    string n = $"{map.Id} {b.Name}({b.X0},{b.Z0}) {(line.AlongX ? "x" : "z")}{line.Line} {from}~{to}";
                    t.Start();
                    var w = index.Wall(b, line, from, to, side, StripWindows(b.Look) != swap ? 2 : 1, place, snow);
                    var marks = FacadeRules.Lay(w, state);
                    var glow = FacadeRules.Glow(w, state);
                    var tally = new Tally();
                    var shapes = new FacadeShapes(tally, w, new Tint(0.6f, 0.6f, 0.6f));
                    var ends = new int[marks.Count];
                    for (int i = 0; i < marks.Count; i++) { shapes.Draw(marks[i]); ends[i] = tally.Bits.Count; }
                    t.Stop();
                    var panes = w.Panes();
                    sum.Panes += panes.Count;
                    for (int i = 0, at = 0; i < marks.Count; i++)
                    {
                        var m = marks[i];
                        string k = $"{n} {m.Kind} {m.Seed}";
                        sum.Kinds[m.Kind] = (sum.Kinds.TryGetValue(m.Kind, out int c) ? c : 0) + 1;
                        const float e = 0.012f;
                        var q = m.Rect;
                        for (; at < ends[i]; at++)
                        {
                            var (r, back, front) = tally.Bits[at];
                            if (float.IsNaN(r.U0 + r.U1 + r.Y0 + r.Y1 + back + front)) { sum.Fail(k + " 수가 아님"); continue; }
                            if (r.U0 < q.U0 - e || r.U1 > q.U1 + e || r.Y0 < q.Y0 - e || r.Y1 > q.Y1 + e) sum.Fail($"{k} 제자리를 벗어남 ({r.U0 - q.U0:0.00},{r.Y0 - q.Y0:0.00},{q.U1 - r.U1:0.00},{q.Y1 - r.Y1:0.00})");
                            if (front > m.Deep + e || back < -0.03f) sum.Fail($"{k} 깊이 {back:0.00}~{front:0.00} (정한 것 {m.Deep:0.00})");
                            if (front < 0.03f && r.Y0 < 1.1f) sum.Fail(k + " 벽 아래 띠에 묻힘");
                            foreach (var p in panes)
                            {
                                if (r.Hits(p)) sum.Fail(k + " 창을 가림");
                                if (front > FacadeRules.Shallow + e && r.U0 < p.U1 && r.U1 > p.U0 && p.Y0 < r.Y0) sum.Fail(k + " 창 위로 깊이 튀어나옴");
                            }
                            if (front > FacadeRules.Shallow + e && r.Y0 < 2.2f) sum.Fail(k + " 걷는 높이에 튀어나옴");
                            // 문: 문 자리로도, 문 둘레의 차양과 문등으로도 들어가지 않는다
                            if (w.DoorLeft && r.U0 < -w.Len * 0.5f + 1f || w.DoorRight && r.U1 > w.Len * 0.5f - 1f) sum.Fail(k + " 문을 가림");
                            if (r.U0 < -w.Len * 0.5f || r.U1 > w.Len * 0.5f || r.Y1 > b.Height - 0.1f || r.Y0 < -0.01f) sum.Fail(k + " 벽 밖으로 나감");
                        }
                        for (int j = 0; j < i; j++)
                        {
                            if (marks[j].Rect.Hits(q)) sum.Fail($"{k} 이 {marks[j].Kind} 와 겹침");
                            if (marks[j].Kind == m.Kind && Math.Abs(marks[j].U - m.U) < 5f) sum.Fail(k + " 같은 것이 나란함");
                        }
                        // 벽에 바짝 놓인 상자는 둘레째 비운다
                        foreach (var cr in plan.Crates)
                        {
                            float dx = line.AlongX ? cr.X : cr.Z, dz = line.AlongX ? cr.Z : cr.X, off = (dz - line.Line) * (line.Line < (line.AlongX ? b.Z0 + b.Z1 : b.X0 + b.X1) * 0.5f ? -1f : 1f);
                            if (off < 0f || off > 2f) continue;
                            float u = side * (dx - (from + to) * 0.5f);
                            if (q.U0 < u + 0.6f && q.U1 > u - 0.6f) sum.Fail(k + " 상자 위");
                        }
                    }
                    // 같은 벽을 다시 꾸미면 같은 모습이고, 이어진 벽과 짜임이 똑같지 않다
                    string look = string.Join(",", marks.Select(m => $"{m.Kind}{m.U:0.0}{m.Variant}"));
                    if (marks.Count > 1 && look == last) sum.Fail(n + " 앞 벽과 똑같음");
                    last = look;
                    foreach (var g in glow)
                    {
                        if (!panes.Exists(p => Math.Abs((p.U0 + p.U1) * 0.5f - g.U) < 0.01f && Math.Abs(p.U1 - p.U0 - g.W) < 0.01f)) sum.Fail(n + " 창이 아닌 곳에 불빛");
                        if (g.Power > FacadeRules.GlowMax) sum.Fail(n + " 불빛이 밝음");
                    }
                    if (glow.Count > 0) { sum.LitWalls++; sum.LitPanes += glow.Count; lit = true; }
                    if (marks.Count > 0) sum.Dressed++;
                    sum.Marks += marks.Count; sum.Faces += tally.Faces; sum.Worst = Math.Max(sum.Worst, tally.Faces);
                }
            }
            if (lit) sum.LitHouses++;
            if (state.Glows > 4) sum.Fail(b.Name + " 불 켜진 창이 많음");
        }
        sum.Ms = t.Elapsed.TotalMilliseconds;
        if (MapPlan.Seal(plan.Save()) != seal) sum.Fail("지문이 바뀜");
        return sum;
    }
}
