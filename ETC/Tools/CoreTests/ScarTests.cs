using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>싸움의 흔적: 자리의 수와 갈래, 상자와 탈출 지점을 피하는지, 트인 바닥에서 솟지 않는지, 벽의 창과 장식을 가리지 않는지, 면 수와 시간, 더하는 그리기 횟수, 지문.</summary>
static class ScarTests
{
    sealed class Tally : IGroundPen
    {
        public readonly List<(float x, float y, float z)> V = new List<(float, float, float)>();
        public readonly HashSet<GroundSurf> Surfs = new HashSet<GroundSurf>();
        public int Faces, Bad;
        public ulong Sum = 14695981039346656037UL;
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex)
        {
            Surfs.Add(s);
            if (float.IsNaN(x + y + z + nx + ny + nz + c.R + c.G + c.B) || c.R < 0f || c.R > 1f || c.G < 0f || c.B < 0f || Math.Abs(nx * nx + ny * ny + nz * nz - 1f) > 0.01f) Bad++;
            unchecked { Sum = (Sum ^ (uint)BitConverter.SingleToInt32Bits(x + y * 3f + z * 7f + c.R)) * 1099511628211UL; }
            V.Add((x, y, z));
            return V.Count - 1;
        }
        public void Face(GroundSurf s, int a, int b, int c) => Faces++;
    }

    sealed class WallTally : IFacadePen
    {
        public int Faces;
        public readonly List<WallPoint> P = new List<WallPoint>();
        public void Box(WallPoint at, float w, float h, float d, Tint c, float tex) { Faces += 12; foreach (float i in new[] { -0.5f, 0.5f }) P.Add(new WallPoint(at.U + i * w, at.Y + i * h, at.O + i * d)); }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint t, float tex) { Faces += 2; P.Add(a); P.Add(b); P.Add(c); P.Add(d); }
        public void Beam(WallPoint a, WallPoint b, float thick, Tint c) => throw new NotSupportedException();
        public void Spike(WallPoint r, float l, float rad, Tint c) => throw new NotSupportedException();
    }

    sealed class Sum
    {
        public readonly List<string> Bad = new List<string>();
        public int BadCount, Faces, Worst, Near, Draws, Cells, WallFaces, Holes, Chips, Soots, Walls, Tall, New;
        public double PickMs, DrawMs, WorstMs, WallMs;
        public List<ScarSite> Sites;
        public void Fail(string s) { BadCount++; if (Bad.Count < 6) Bad.Add(s); }
    }

    const float Cell = 50f;
    const int Cells = 15;

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            check(s.BadCount == 0, $"{id} 싸움의 흔적 잘못 {s.BadCount}: {string.Join(" / ", s.Bad)}");
            check(s.Sites.Count >= 90 && s.Sites.Count <= ScarRules.Most, $"{id} 싸움의 자리 {s.Sites.Count}");
            foreach (ScarKind k in Enum.GetValues(typeof(ScarKind))) check(s.Sites.Count(q => q.Kind == k) >= 8, $"{id} 싸움의 자리 {k} {s.Sites.Count(q => q.Kind == k)}");
            check(s.New > s.Sites.Count / 5 && s.New < s.Sites.Count * 4 / 5, $"{id} 새 흔적 {s.New}/{s.Sites.Count}");
            check(s.Holes > 150 && s.Chips >= 8 && s.Soots >= 3, $"{id} 벽의 탄흔 {s.Holes}, 떨어진 모서리 {s.Chips}, 그을음 {s.Soots}");
            check(s.Worst < 9000 && s.Near < 22000, $"{id} 흔적의 면: 한 칸 {s.Worst}, 한눈에 {s.Near}");
            check(s.Draws <= s.Cells / 5, $"{id} 흔적이 더하는 그물 {s.Draws}/{s.Cells}");
            Console.WriteLine($"싸움의 흔적 {id}: 자리 {s.Sites.Count} ({string.Join(" ", s.Sites.GroupBy(q => q.Kind).OrderBy(q => q.Key).Select(q => q.Key + ":" + q.Count()))}, 새것 {s.New}), 바닥 면 {s.Faces}, 한 칸 가장 많게 {s.Worst}, 한눈에(52m) 가장 많게 {s.Near}, 더한 그물 {s.Draws}(자리가 든 칸 {s.Cells}), 벽 {s.Walls}면의 탄흔 {s.Holes} 모서리 {s.Chips} 그을음 {s.Soots} (면 {s.WallFaces}), 높은 것의 꼭짓점 {s.Tall}, 고르기 {s.PickMs:0}ms, 벽 {s.WallMs:0}ms, 바닥 {s.DrawMs:0}ms (한 칸 가장 길게 {s.WorstMs:0.0}ms)");
        }
        check(sums.Select(s => s.Sites[0].X).Distinct().Count() == maps.Count, "지도마다 다른 싸움의 자리");
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum();
        var plan = map.Plan;
        bool snow = map.Layout == MapLayout.Snow;
        string seal = MapPlan.Seal(plan.Save());
        var t = Stopwatch.StartNew();
        var rules = new ScarRules(plan, map.Layout, map.Id);
        sum.PickMs = t.Elapsed.TotalMilliseconds;
        sum.Sites = rules.Sites;
        var again = new ScarRules(plan, map.Layout, map.Id);
        if (again.Sites.Count != rules.Sites.Count || again.Sites.Where((s, i) => s.X != rules.Sites[i].X || s.Seed != rules.Sites[i].Seed).Any()) sum.Fail("다시 고르면 달라짐");
        for (int i = 0; i < rules.Sites.Count; i++)
        {
            var s = rules.Sites[i];
            string n = $"{s.Kind}({s.X:0.0},{s.Z:0.0})";
            if (s.Age < 0.4f) sum.New++;
            if (plan.Hits(s.X, s.Z, 0.25f)) sum.Fail(n + " 막힌 자리");
            if (plan.Crates.Any(c => Dist(c.X, c.Z, s) < 1.3f)) sum.Fail(n + " 상자를 덮음");
            if (plan.Exits.Any(e => Dist(e.At.X, e.At.Z, s) < 10f)) sum.Fail(n + " 탈출 지점에 너무 가까움");
            for (int k = 0; k < i; k++) if (Dist(rules.Sites[k].X, rules.Sites[k].Z, s) < ScarRules.Apart - 0.01f) sum.Fail(n + " 다른 자리와 너무 가까움");
        }

        // 바닥
        var tints = GroundTests.Look(map.Layout);
        var paint = new ScarPaint(plan, rules, tints, snow);
        var ground = new GroundPaint(plan, map.Layout, tints);
        var faces = new int[Cells * Cells];
        for (int cx = 0; cx < Cells; cx++)
            for (int cz = 0; cz < Cells; cz++)
            {
                float x0 = (cx - Cells * 0.5f) * Cell, z0 = (cz - Cells * 0.5f) * Cell;
                if (!rules.Sites.Any(s => s.X >= x0 && s.X < x0 + Cell && s.Z >= z0 && s.Z < z0 + Cell)) continue;
                // 게임처럼 그 칸에 이미 있는 그물에 얹는다 (하나라도 나오면 그만 본다)
                var under = new Tally();
                foreach (int _ in ground.Draw(under, x0, z0, x0 + Cell, z0 + Cell)) if (under.Surfs.Count > 0) break;
                if (under.Surfs.Count == 0) sum.Draws++;
                var into = under.Surfs.Count > 0 ? under.Surfs.First() : GroundSurf.Dirt;
                var pen = new Tally();
                t.Restart();
                foreach (int _ in paint.Draw(pen, into, x0, z0, x0 + Cell, z0 + Cell)) { }
                double ms = t.Elapsed.TotalMilliseconds;
                sum.DrawMs += ms; sum.WorstMs = Math.Max(sum.WorstMs, ms);
                if (pen.Faces == 0) continue;
                sum.Cells++; sum.Faces += pen.Faces; faces[cx * Cells + cz] = pen.Faces; sum.Worst = Math.Max(sum.Worst, pen.Faces);
                if (pen.Surfs.Count != 1) sum.Fail("그물이 여럿");
                if (pen.Bad > 0) sum.Fail($"잘못된 값 {pen.Bad}");
                var twice = new Tally();
                foreach (int _ in paint.Draw(twice, into, x0, z0, x0 + Cell, z0 + Cell)) { }
                if (twice.Sum != pen.Sum) sum.Fail($"다시 그리면 달라지는 칸 {cx},{cz}");
                foreach (var (x, y, z) in pen.V)
                {
                    if (x < x0 - ScarRules.Reach || x > x0 + Cell + ScarRules.Reach || z < z0 - ScarRules.Reach || z > z0 + Cell + ScarRules.Reach) sum.Fail($"자리를 벗어남 ({x:0.0},{z:0.0})");
                    if (y < ScarPaint.GrassY - 0.0001f || y > 0.6f) sum.Fail($"높이 {y:0.000} ({x:0.0},{z:0.0})");
                    // 포장이 가까우면 바탕이 PavedY 다
                    if (y <= ScarPaint.PavedY + ScarPaint.Low) continue;
                    sum.Tall++;
                    if (!plan.HitsWall(x, z, ScarPaint.Hug) && !plan.HitsItem(x, z, ScarPaint.Hug)) sum.Fail($"트인 바닥에서 솟음 {y:0.00} ({x:0.0},{z:0.0})");
                }
            }
        for (float x = -325f; x <= 325f; x += 25f)
            for (float z = -325f; z <= 325f; z += 25f)
            {
                int n = 0;
                for (int c = 0; c < faces.Length; c++)
                {
                    if (faces[c] == 0) continue;
                    float x0 = (c / Cells - Cells * 0.5f) * Cell, z0 = (c % Cells - Cells * 0.5f) * Cell, dx = Math.Max(0f, Math.Max(x0 - x, x - x0 - Cell)), dz = Math.Max(0f, Math.Max(z0 - z, z - z0 - Cell));
                    if (dx * dx + dz * dz < 52f * 52f) n += faces[c];
                }
                sum.Near = Math.Max(sum.Near, n);
            }

        // 벽
        var index = new FacadeIndex(plan);
        t.Reset();
        foreach (var b in plan.Buildings)
        {
            var state = new FacadeState();
            var place = plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout);
            foreach (var line in b.Walls)
            {
                if (!line.Outer) continue;
                float side = line.AlongX ? (line.Line < (b.Z0 + b.Z1) * 0.5f ? 1f : -1f) : (line.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f);
                foreach (var (from, to) in line.Solids())
                {
                    var w = index.Wall(b, line, from, to, side, FacadeTests.StripWindows(b.Look) ? 2 : 1, place, snow);
                    var marks = FacadeRules.Lay(w, state);
                    t.Start();
                    var l = rules.OnWall(w, line, from, to, side, marks);
                    var pen = new WallTally();
                    ScarPaint.Wall(pen, l, new Tint(0.6f, 0.6f, 0.6f), b.Look);
                    t.Stop();
                    if (l.Count == 0) continue;
                    sum.Walls++; sum.WallFaces += pen.Faces;
                    sum.Holes += l.Count(k => k.Kind == ScarMarkKind.Hole); sum.Chips += l.Count(k => k.Kind == ScarMarkKind.Chip); sum.Soots += l.Count(k => k.Kind == ScarMarkKind.Soot);
                    string n = $"{b.Name}({b.X0},{b.Z0}) {from}~{to}";
                    foreach (var k in l)
                    {
                        foreach (var p in w.Panes()) if (k.Rect.Hits(p)) sum.Fail(n + " 창을 가림");
                        foreach (var m in marks) if (k.Rect.Hits(m.Rect)) sum.Fail(n + " 벽 장식을 가림");
                    }
                    foreach (var p in pen.P) if (Math.Abs(p.U) > w.Len * 0.5f + (l.Any(k => k.Kind == ScarMarkKind.Chip) ? ScarPaint.Wrap : 0f) + 0.002f || p.Y < 0f || p.Y > w.Height || p.O < 0.03f || p.O > ScarPaint.WallDeep) sum.Fail($"{n} 벽을 벗어남 {p.U:0.00},{p.Y:0.00},{p.O:0.000}");
                }
            }
        }
        sum.WallMs = t.Elapsed.TotalMilliseconds;
        if (MapPlan.Seal(plan.Save()) != seal) sum.Fail("지문이 바뀜");
        return sum;
    }

    static float Dist(float x, float z, ScarSite s) => (float)Math.Sqrt((x - s.X) * (x - s.X) + (z - s.Z) * (z - s.Z));
}
