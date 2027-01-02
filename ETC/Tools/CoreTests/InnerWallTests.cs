using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>건물 안벽의 꾸밈: 문 구멍과 창유리와 가구를 가리지 않는지, 지나가는 사람에게 닿지 않는지, 지도마다 다른지, 면 수와 만드는 시간, 지문.</summary>
static class InnerWallTests
{
    sealed class Tally : ILiningPen
    {
        public int Faces;
        public ulong Sum = 14695981039346656037UL;
        public float Side = 1f;
        /// <summary>네모마다 어느 쪽 면인지, 벽에서 본 자리, 튀어나온 거리.</summary>
        public readonly List<(float side, FacadeRect r, float back, float front, WallPoint[] at)> Bits = new List<(float, FacadeRect, float, float, WallPoint[])>();
        public void Turn(float side) => Side = side;
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex)
        {
            Faces += c.U == d.U && c.Y == d.Y && c.O == d.O ? 1 : 2;
            float Lo(float p, float q, float r, float s) => Math.Min(Math.Min(p, q), Math.Min(r, s));
            float Hi(float p, float q, float r, float s) => Math.Max(Math.Max(p, q), Math.Max(r, s));
            Bits.Add((Side, new FacadeRect(Lo(a.U, b.U, c.U, d.U), Lo(a.Y, b.Y, c.Y, d.Y), Hi(a.U, b.U, c.U, d.U), Hi(a.Y, b.Y, c.Y, d.Y)), Lo(a.O, b.O, c.O, d.O), Hi(a.O, b.O, c.O, d.O), new[] { a, b, c, d }));
            unchecked { Sum = (Sum ^ (uint)BitConverter.SingleToInt32Bits(a.U + a.Y * 3f + c.O * 7f + c.U * 11f + ca.R + cc.G)) * 1099511628211UL; }
        }
    }

    /// <summary>RaidWorld.PlanLookOf 의 띠 높이와 창 갈래.</summary>
    public static InnerLook Look(PlanLook k)
    {
        float band = k switch
        {
            PlanLook.Hospital => 0.9f, PlanLook.Factory => 1.1f, PlanLook.Stone => 1.1f, PlanLook.Shop => 1f, PlanLook.Hotel => 1f, PlanLook.Cabin => 0.5f, PlanLook.Lab => 0.6f, PlanLook.Villa => 0.9f,
            PlanLook.Glass => 0.8f, PlanLook.Metal => 0.8f, PlanLook.Chapel => 0.7f, PlanLook.CreamHouse => 0.4f, PlanLook.BlueHouse => 0.4f, PlanLook.GreenHouse => 0.4f, PlanLook.Manor => 0.4f, _ => 0.45f,
        };
        return new InnerLook { BandH = band, Windows = FacadeTests.StripWindows(k) ? 2 : 1 };
    }

    sealed class Sum
    {
        public int Houses, Pieces, Spans, Doors, Leaves, Faces, Worst, WorstWall, Panes, Before, BadCount, Near;
        public float WorstX, WorstZ; public string WorstName = "";
        public double Ms, WorstMs, WorstStep;
        public readonly List<string> Bad = new List<string>();
        public readonly Dictionary<WallFinish, int> Finishes = new Dictionary<WallFinish, int>();
        public readonly Dictionary<string, int> Count = new Dictionary<string, int>();
        public void Fail(string s) { BadCount++; if (Bad.Count < 8) Bad.Add(s); }
    }

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            check(s.BadCount == 0, $"{id} 안벽 꾸밈 잘못 {s.BadCount}: {string.Join(" / ", s.Bad)}");
            check(s.Leaves > s.Doors * 0.5f, $"{id} 문짝 {s.Leaves}, 문 {s.Doors}");
            check(s.Finishes.Count >= 5, $"{id} 마감 갈래 {s.Finishes.Count}");
            check(s.Count.Keys.Count(k => Enum.TryParse<WallFitting>(k, out _)) >= 20, $"{id} 벽에 단 것의 갈래");
            check(s.Worst < 90000, $"{id} 한 건물의 안벽 면 {s.Worst} {s.WorstName}");
            check(s.Near < 220000, $"{id} 둘레 30m 에 만들어 두는 안벽 면 {s.Near}");
            Console.WriteLine($"안벽 {id}: 건물 {s.Houses}, 벽 토막 {s.Pieces}, 벽면 {s.Spans}, 창 {s.Panes}, 문 {s.Doors} (문짝 {s.Leaves}), 지금까지의 벽과 창 면 {s.Before}, 더한 면 {s.Faces} (한 건물 가장 많게 {s.Worst} {s.WorstName} ({s.WorstX:0}, {s.WorstZ:0}), 한 토막 {s.WorstWall}, 둘레 30m {s.Near}), {s.Ms:0}ms (한 건물 {s.WorstMs:0.0}ms, 한 걸음 {s.WorstStep:0.0}ms), {string.Join(" ", s.Finishes.OrderByDescending(k => k.Value).Select(k => k.Key + ":" + k.Value))} | {string.Join(" ", s.Count.OrderByDescending(k => k.Value).Select(k => k.Key + ":" + k.Value))}");
        }
        // 지도마다 분위기가 다르다: 흔한 낡은 자리 넷이 똑같은 두 지도가 없다
        var tops = sums.Select(s => string.Join(",", s.Count.Where(k => k.Key.StartsWith("낡음") || k.Key == "커튼" || k.Key == "판자" || k.Key == "가림살").OrderByDescending(k => k.Value).Take(4).Select(k => k.Key).OrderBy(k => k))).ToList();
        check(tops.Distinct().Count() == tops.Count, "지도마다 안벽의 낡은 모양이 다름: " + string.Join(" | ", tops));
        foreach (MapLayout l in Enum.GetValues(typeof(MapLayout))) check(WallMood.Of(l).Papers.Length > 0 && (l == MapLayout.Residential || WallMood.Of(l) != WallMood.Of(MapLayout.Residential)), "지도마다 제 벽 빛깔이 있음: " + l);
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum();
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
        var t = new Stopwatch();
        var at = new List<(PlanBuilding b, int faces)>();
        foreach (var b in plan.Buildings)
        {
            var place = plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout);
            ground.RoomsOf(b);
            t.Restart();
            var inner = new InnerWalls(plan, b, ground, Look(b.Look), place);
            var paint = new InnerWallPaint(inner);
            double ms = t.Elapsed.TotalMilliseconds, step = ms;
            int faces = 0;
            sum.Houses++;
            sum.Doors += inner.Pieces.Count(p => p.Lintel && p.To - p.From <= 3f);
            sum.Before += Before(b, inner);
            foreach (var p in inner.Pieces)
            {
                t.Restart();
                var pen = new Tally();
                paint.Draw(p, pen);
                double one = t.Elapsed.TotalMilliseconds; ms += one; step = Math.Max(step, one);
                sum.Pieces++; faces += pen.Faces; sum.WorstWall = Math.Max(sum.WorstWall, pen.Faces);
                foreach (var s in p.Spans) { sum.Spans++; if (!p.Lintel) { sum.Finishes.TryGetValue(s.Finish, out int c); sum.Finishes[s.Finish] = c + 1; } if (s.Leaf0.Wide > 0f) sum.Leaves++; if (s.Leaf1.Wide > 0f) sum.Leaves++; }
                Inspect(plan, b, p, pen, sum, map.Id);
                if (sum.Pieces % 23 == 0) { var two = new Tally(); new InnerWallPaint(new InnerWalls(plan, b, ground, Look(b.Look), place)).Draw(p, two); if (two.Sum != pen.Sum) sum.Fail(b.Name + " 다시 만들면 달라짐"); }
            }
            foreach (var k in paint.Count) { sum.Count.TryGetValue(k.Key, out int c); sum.Count[k.Key] = c + k.Value; }
            sum.Ms += ms; sum.WorstMs = Math.Max(sum.WorstMs, ms); sum.WorstStep = Math.Max(sum.WorstStep, step);
            sum.Faces += faces; at.Add((b, faces));
            if (faces > sum.Worst) { sum.Worst = faces; sum.WorstName = b.Name; sum.WorstX = (b.X0 + b.X1) * 0.5f; sum.WorstZ = (b.Z0 + b.Z1) * 0.5f; }
        }
        for (float x = -340f; x <= 340f; x += 20f)
            for (float z = -340f; z <= 340f; z += 20f)
                sum.Near = Math.Max(sum.Near, at.Where(h => { float dx = Math.Max(0f, Math.Max(h.b.X0 - x, x - h.b.X1)), dz = Math.Max(0f, Math.Max(h.b.Z0 - z, z - h.b.Z1)); return dx * dx + dz * dz < 900f; }).Sum(h => h.faces));
        if (MapPlan.Seal(plan.Save()) != seal) sum.Fail("지문이 바뀜");
        return sum;
    }

    /// <summary>지금까지 벽 그물에 들어 있던 벽, 띠, 테두리, 문틀, 창의 면 (RaidWorld.Wall 과 같은 셈, 바깥 장식은 뺀다).</summary>
    static int Before(PlanBuilding b, InnerWalls inner)
    {
        int n = 0;
        foreach (var p in inner.Pieces)
        {
            n += p.Lintel ? 60 : 36;
            foreach (var s in p.Spans) foreach (var q in s.Panes) n += 60 + (inner.Look.Windows == 2 ? 12 * (int)Math.Ceiling((q.U1 - q.U0 - 0.75f) / 0.65f) : 24);
        }
        return n;
    }

    static bool Inside(WallPoint[] q, float u, float y)
    {
        bool more = false, less = false;
        for (int i = 0; i < 4; i++) { var a = q[i]; var b = q[(i + 1) % 4]; float c = (b.U - a.U) * (y - a.Y) - (b.Y - a.Y) * (u - a.U); more |= c > 1e-6f; less |= c < -1e-6f; }
        return !(more && less);
    }

    static void Inspect(MapPlan plan, PlanBuilding b, InnerPiece p, Tally pen, Sum sum, string id)
    {
        string n = $"{id} {b.Name} {(p.Wall.AlongX ? "x" : "z")}{p.Wall.Line} {p.From:0.0}~{p.To:0.0}";
        float half = (p.To - p.From) * 0.5f;
        foreach (var (side, r, back, front, _) in pen.Bits)
        {
            if (float.IsNaN(r.U0 + r.U1 + r.Y0 + r.Y1 + back + front)) { sum.Fail(n + " 수가 아님"); continue; }
            // 모서리 기둥: 벽을 감싼다
            if ((back < -0.34f || front == 0.047f) && Math.Abs(Math.Abs((r.U0 + r.U1) * 0.5f) - half) < 0.2f && r.U1 - r.U0 < 0.4f && r.Y1 <= b.Height && front <= 0.0471f) continue;
            if (r.U0 < -half - 0.085f || r.U1 > half + 0.085f) sum.Fail($"{n} 벽 밖으로 나감 {r.U0 + half:0.00} {half - r.U1:0.00} (높이 {r.Y0:0.00}, 거리 {front:0.00})");
            if (r.Y0 < (p.Lintel ? InnerWalls.DoorTop - 0.001f : 0.09f) || r.Y1 > b.Height + 0.03f) sum.Fail($"{n} 높이 {r.Y0:0.00}~{r.Y1:0.00} (벽 {b.Height})");
            if (back < -PlanBuilding.WallThickness - 0.001f || front > 0.31f) sum.Fail($"{n} 깊이 {back:0.00}~{front:0.00}");
            if (front > InnerWallPaint.Reach + 0.001f && r.Y0 < 2.25f) sum.Fail($"{n} 걷는 높이에 {front:0.00} 튀어나옴 (높이 {r.Y0:0.00})");
            if (front <= 0.0001f) continue;
            bool held = false;
            foreach (var s in p.Spans)
            {
                if (s.Side != side || r.U1 < s.U0 - 0.085f || r.U0 > s.U1 + 0.085f) continue;
                if (r.U0 > s.U0 - 0.085f && r.U1 < s.U1 + 0.085f) held = true;
                // 벽에 바짝 붙은 마감과 얼룩은 유리를 한 뼘도 가리지 않는다
                if (front < 0.03f) foreach (var q in s.Panes) if (new FacadeRect(q.U0 + 0.004f, q.Y0 + 0.004f, q.U1 - 0.004f, q.Y1 - 0.004f).Hits(r)) sum.Fail($"{n} 마감이 창을 덮음 {front:0.000}");
            }
            if (!held) sum.Fail($"{n} 방의 벽면을 벗어남 {r.U0:0.00}~{r.U1:0.00} 높이 {r.Y0:0.00}");
        }
        foreach (var s in p.Spans)
            foreach (var q in s.Panes)
            {
                sum.Panes++;
                // 유리는 절반 넘게 보인다 (깨지는 모습이 보이게)
                int shut = 0;
                for (int i = 0; i < 12; i++) for (int j = 0; j < 12; j++)
                {
                    float u = q.U0 + (q.U1 - q.U0) * (i + 0.5f) / 12f, y = q.Y0 + (q.Y1 - q.Y0) * (j + 0.5f) / 12f;
                    foreach (var (side, r, _, front, quad) in pen.Bits) if (side == s.Side && front > 0.012f && u > r.U0 && u < r.U1 && y > r.Y0 && y < r.Y1 && Inside(quad, u, y)) { shut++; break; }
                }
                if (shut > 144 * 0.56f) sum.Fail($"{n} 창유리를 {shut * 100 / 144}% 가림");
            }
        // 가구와 상자에 파묻히지 않는다: 벽에서 6cm 넘게 나온 것만 본다
        foreach (var i in plan.Items.Select(i => { var z = PlanItem.SizeOf(i.Kind); return (i.X, i.Z, z.w, z.h, z.d, i.Yaw, i.Kind.ToString()); }).Concat(plan.Crates.Select(c => (c.X, c.Z, 1f, 1f, 1f, 0f, "상자"))))
        {
            if (i.Item4 < 0.5f || i.X < b.X0 || i.X > b.X1 || i.Z < b.Z0 || i.Z > b.Z1 || Math.Abs(i.Item6 % 90f) > 1f) continue;
            bool turn = Math.Abs(Math.Round(i.Item6 / 90f)) % 2 == 1;
            float hx = (turn ? i.Item5 : i.Item3) * 0.5f - 0.03f, hz = (turn ? i.Item3 : i.Item5) * 0.5f - 0.03f;
            float u = (p.Wall.AlongX ? i.X : i.Z) - p.Mid, off = (p.Wall.AlongX ? i.Z : i.X) - p.Wall.Line, wide = p.Wall.AlongX ? hx : hz, deep = p.Wall.AlongX ? hz : hx;
            if (Math.Abs(off) > deep + 0.4f || Math.Abs(u) > half + wide) continue;
            foreach (var (side, r, back, front, _) in pen.Bits)
                if (front > 0.06f && off * side > 0f && off * side - deep < 0.15f + front && r.U0 < u + wide && r.U1 > u - wide && r.Y0 < i.Item4 - 0.03f) { sum.Fail($"{n} {i.Item7}({i.X}, {i.Z}) 에 파묻힘: 높이 {r.Y0:0.00} 너비 {r.U0:0.00}~{r.U1:0.00} ({u:0.00}±{wide:0.00}) 거리 {back:0.00}~{front:0.00}"); break; }
        }
    }
}
