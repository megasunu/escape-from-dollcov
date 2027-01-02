using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>작은 집의 바깥: 지도마다 갈래가 다른지, 문과 창과 상자를 막지 않는지, 걷는 높이에서 깊이 튀어나오지 않는지, 면 수.</summary>
static class HouseTests
{
    struct Bit { public float U0, Y0, U1, Y1, Back, Front; }

    /// <summary>그리는 대신 조각의 자리와 면 수를 잰다.</summary>
    sealed class Tally : IFacadePen
    {
        public int Faces, Bad;
        /// <summary>벽과 문 위의 붓은 묻힌 면을 뺀다 (지붕의 붓은 다 그린다).</summary>
        public bool Wall = true;
        public readonly List<Bit> Bits = new List<Bit>();
        void Add(float pad, params WallPoint[] p)
        {
            var b = new Bit { U0 = p.Min(q => q.U) - pad, U1 = p.Max(q => q.U) + pad, Y0 = p.Min(q => q.Y) - pad, Y1 = p.Max(q => q.Y) + pad, Back = p.Min(q => q.O) - pad, Front = p.Max(q => q.O) + pad };
            if (!(Math.Abs(b.U0 + b.U1 + b.Y0 + b.Y1 + b.Back + b.Front) < 1000f)) Bad++;
            Bits.Add(b);
        }
        public void Box(WallPoint at, float w, float h, float d, Tint c, float tex) { var (back, bottom) = HouseRules.Buried(at, h, d); Faces += Wall ? 12 - (back ? 2 : 0) - (bottom ? 2 : 0) : 12; if (w <= 0f || h <= 0f || d <= 0f) Bad++; Add(0f, new WallPoint(at.U - w * 0.5f, at.Y - h * 0.5f, at.O - d * 0.5f), new WallPoint(at.U + w * 0.5f, at.Y + h * 0.5f, at.O + d * 0.5f)); }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint t, float tex) { Faces += 2; Add(0f, a, b, c, d); }
        public void Beam(WallPoint a, WallPoint b, float k, Tint c) { Faces += 12; Add(k * 0.5f, a, b); }
        public void Spike(WallPoint r, float l, float rad, Tint c) { Faces += 10; Add(0f, r); }
    }

    sealed class Sum
    {
        public int Houses, Near, Far, Worst, Windows, Boarded, Cracked, Flowers, Parts, BadCount;
        public readonly Dictionary<HouseStyle, int> Styles = new Dictionary<HouseStyle, int>();
        public readonly HashSet<HouseKind> Kinds = new HashSet<HouseKind>();
        public readonly List<string> Bad = new List<string>();
        public void Fail(string s) { BadCount++; if (Bad.Count < 5) Bad.Add(s); }
    }

    static bool Tiled(PlanLook k) => k == PlanLook.Brick || FacadeRules.Homely(k);

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        var want = new Dictionary<string, HouseStyle> { ["woods"] = HouseStyle.Log, ["marsh"] = HouseStyle.Stilt, ["airfield"] = HouseStyle.Tin, ["resort"] = HouseStyle.Bungalow, ["residential"] = HouseStyle.Town, ["factory"] = HouseStyle.Works, ["downtown"] = HouseStyle.Corner };
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            check(s.BadCount == 0, $"{id} 작은 집 잘못 {s.BadCount}: {string.Join(" / ", s.Bad)}");
            var top = s.Styles.OrderByDescending(k => k.Value).First();
            check(want.TryGetValue(id, out var w) && top.Key == w && top.Value * 2 >= s.Houses, $"{id} 가장 흔한 집 {top.Key} {top.Value}/{s.Houses}");
            check(s.Near < s.Houses * 4200 && s.Far < s.Near * 0.8f && s.Worst < 6500, $"{id} 작은 집 면 가까이 {s.Near}, 멀리 {s.Far}, 한 채 가장 많게 {s.Worst}");
            check(s.Boarded > 0 && s.Cracked > 0 && s.Kinds.Count >= 4, $"{id} 막은 창 {s.Boarded}, 금 간 창 {s.Cracked}, 기댄 것 {s.Kinds.Count} 가지");
            Console.WriteLine($"작은 집 {id}: {s.Houses}채 ({string.Join(" ", s.Styles.OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value))}), 면 가까이 {s.Near} 멀리 {s.Far} (한 채 가장 많게 {s.Worst}), 창 {s.Windows} (막음 {s.Boarded}, 금 {s.Cracked}, 꽃 {s.Flowers}), 기댄 것 {s.Parts}");
        }
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum(); var plan = map.Plan; string seal = MapPlan.Seal(plan.Save()); bool snow = map.Layout == MapLayout.Snow;
        var index = new FacadeIndex(plan);
        foreach (var b in plan.Buildings)
        {
            var place = plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout);
            var style = HouseRules.StyleOf(b, place, map.Layout);
            if (style == HouseStyle.None) continue;
            sum.Houses++; sum.Styles[style] = (sum.Styles.TryGetValue(style, out int c) ? c : 0) + 1;
            var paint = HouseRules.PaintOf(b, style, place);
            int order = 0, near = 0, far = 0; string name = $"{b.Name}({b.X0},{b.Z0}) {style}";
            Tally Draw(Action<HouseShapes> draw, Action<HouseShapes> fine, bool along, bool wall = true)
            {
                var whole = new Tally { Wall = wall }; draw(new HouseShapes(whole).Along(along));
                var big = new Tally { Wall = wall }; draw(new HouseShapes(new HouseSieve(big, false)).Along(along));
                var small = new Tally { Wall = wall }; draw(new HouseShapes(new HouseSieve(small, true)).Along(along));
                if (big.Faces + small.Faces != whole.Faces) sum.Fail(name + " 크고 작은 조각이 어긋남");
                fine?.Invoke(new HouseShapes(whole).Along(along));
                near += whole.Faces; far += big.Faces;
                if (whole.Bad > 0) sum.Fail($"{name} 잘못된 조각 {whole.Bad}");
                return whole;
            }
            foreach (var line in b.Walls)
            {
                if (!line.Outer) continue;
                float side = line.AlongX ? (line.Line < (b.Z0 + b.Z1) * 0.5f ? 1f : -1f) : (line.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f);
                foreach (var (from, to) in line.Solids())
                {
                    var w = index.Wall(b, line, from, to, side, FacadeTests.StripWindows(b.Look) ? 2 : 1, place, snow);
                    var before = new List<FacadeRect>(w.Taken);
                    var f = HouseRules.Lay(w, style, paint, 0.45f, order++);
                    string n = $"{name} {(line.AlongX ? "x" : "z")}{line.Line} {from}~{to}";
                    sum.Windows += f.Windows.Count; sum.Boarded += f.Windows.Count(v => v.Boarded); sum.Cracked += f.Windows.Count(v => v.Cracked); sum.Flowers += f.Windows.Count(v => v.Flowers);
                    foreach (var p in f.Parts)
                    {
                        sum.Parts++; sum.Kinds.Add(p.Kind);
                        if (p.Deep > FacadeRules.Shallow) sum.Fail($"{n} {p.Kind} 깊이 {p.Deep}");
                        if (before.Any(t => t.Hits(p.Rect)) || w.Panes().Any(t => t.Hits(p.Rect)) || f.Parts.Any(o => o != p && o.Rect.Hits(p.Rect))) sum.Fail($"{n} {p.Kind} 겹침");
                        if (w.DoorLeft && p.Rect.U0 < -w.Len * 0.5f + 1f || w.DoorRight && p.Rect.U1 > w.Len * 0.5f - 1f) sum.Fail($"{n} {p.Kind} 문을 가림");
                    }
                    var t0 = Draw(s => s.Coarse(f), s => s.Fine(f), line.AlongX);
                    foreach (var q in t0.Bits)
                    {
                        // 걷는 높이에서는 얕게, 창 위의 천막과 처마만 더 나온다
                        if (q.Front > 0.34f && q.Y0 < FacadeRules.Overhead) sum.Fail($"{n} 걷는 높이에 {q.Front:0.00} 튀어나옴 y{q.Y0:0.00}");
                        if (q.Front > 0.8f || q.Y1 > b.Height + 0.02f || q.Y0 < -0.02f) sum.Fail($"{n} 벽 밖으로 나감 y{q.Y0:0.00}~{q.Y1:0.00} 깊이 {q.Front:0.00}");
                        if (w.DoorLeft && q.U0 < -w.Len * 0.5f - 0.1f || w.DoorRight && q.U1 > w.Len * 0.5f + 0.1f) sum.Fail($"{n} 문 쪽으로 나감 {q.U0:0.00}~{q.U1:0.00} y{q.Y0:0.00}");
                    }
                    // 막지 않은 창의 유리는 반 넘게 보인다 (깨지는 것이 보이도록)
                    foreach (var v in f.Windows)
                    {
                        if (v.Boarded) continue;
                        int hid = 0; const int N = 9;
                        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                        {
                            float u = v.Pane.U0 + (v.Pane.U1 - v.Pane.U0) * (i + 0.5f) / N, y = v.Pane.Y0 + (v.Pane.Y1 - v.Pane.Y0) * (j + 0.5f) / N;
                            foreach (var q in t0.Bits) if (q.Front > 0.03f && q.U0 < u && q.U1 > u && q.Y0 < y && q.Y1 > y) { hid++; break; }
                        }
                        if (hid > N * N * 0.45f) sum.Fail($"{n} 창을 가림 {hid}/{N * N}");
                    }
                }
                foreach (var d in line.Doors)
                {
                    int seed = FacadeRules.SeedOf(b, 4100 + order++);
                    var t = Draw(s => s.Porch(b, style, paint, d.Width, place, seed), null, false);
                    foreach (var q in t.Bits)
                    {
                        // 드나드는 길: 문 너비 안, 발밑의 디딤돌 위로 2.25m 까지
                        if (q.U0 < d.Width * 0.5f - 0.05f && q.U1 > -d.Width * 0.5f + 0.05f && q.Y1 > 0.14f && q.Y0 < 2.25f) sum.Fail($"{name} 현관이 문을 막음 {q.U0:0.00}~{q.U1:0.00} y{q.Y0:0.00}~{q.Y1:0.00}");
                        if (q.Front > HouseRules.PorchDeep + 0.03f || q.Y1 > b.Height + 0.05f) sum.Fail($"{name} 현관이 나감 깊이 {q.Front:0.00} 높이 {q.Y1:0.00}");
                    }
                }
            }
            bool flat = !Tiled(b.Look);
            for (int k = 0; k < 4; k++)
            {
                float len = (k % 2 == 0 ? b.X1 - b.X0 : b.Z1 - b.Z0) + 0.6f; int seed = FacadeRules.SeedOf(b, 4200 + k);
                var t = Draw(s => s.Eave(style, paint, len, flat, snow, seed), null, false, false);
                foreach (var q in t.Bits) if (q.Front > 0.3f || q.Y0 < -0.42f || q.Y1 > 0.6f) sum.Fail($"{name} 처마가 나감 깊이 {q.Front:0.00} y{q.Y0:0.00}~{q.Y1:0.00}");
            }
            sum.Near += near; sum.Far += far; sum.Worst = Math.Max(sum.Worst, near);
        }
        if (MapPlan.Seal(plan.Save()) != seal) sum.Fail("지문이 바뀜");
        return sum;
    }
}
