using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Enemies;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>적이 머무는 자리: 진지와 은거지의 수, 꼭 있어야 할 살림, 상자·문간·출발 자리를 비키는지, 트인 바닥에서 솟지 않는지, 벽의 창을 가리지 않는지, 면 수와 시간, 더하는 그리기 횟수, 지문.</summary>
static class CampTests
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
            if (float.IsNaN(x + y + z + nx + ny + nz + c.R + c.G + c.B) || c.R < 0f || c.R > 1f || c.G < 0f || c.G > 1f || c.B < 0f || c.B > 1f || Math.Abs(nx * nx + ny * ny + nz * nz - 1f) > 0.01f) Bad++;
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
        public int BadCount, Faces, Worst, Near, Draws, Cells, Walls, WallFaces, Tall, Elites;
        public double PickMs, DrawMs, StepMs, WallMs;
        public List<CampSite> Sites;
        public void Fail(string s) { BadCount++; if (Bad.Count < 6) Bad.Add(s); }
    }

    const float Cell = 50f;
    const int Cells = 15;
    static readonly object s_Turn = new object();

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            var camps = s.Sites.Where(q => !q.Elite).ToList();
            var dens = s.Sites.Where(q => q.Elite).ToList();
            check(s.BadCount == 0, $"{id} 적의 살림 잘못 {s.BadCount}: {string.Join(" / ", s.Bad)}");
            check(camps.Count == CampRules.Camps, $"{id} 진지 {camps.Count}");
            check(dens.Count == s.Elites, $"{id} 정예의 은거지 {dens.Count}/{s.Elites}");
            check(camps.Select(q => q.Band).Distinct().Count() == EnemyWardrobe.Bands(id).Count, $"{id} 진지를 둔 무리 {camps.Select(q => q.Band).Distinct().Count()}");
            check(camps.Any(q => q.Indoors) && camps.Any(q => !q.Indoors), id + " 진지가 안과 밖에 모두 있음");
            check(s.Walls >= 3, $"{id} 표식을 남긴 벽 {s.Walls}");
            check(s.Worst < 10000 && s.Near < 18000, $"{id} 살림의 면: 한 칸 {s.Worst}, 한눈에 {s.Near}");
            check(s.Draws == 0, $"{id} 살림이 더하는 그물 {s.Draws}");
            Console.WriteLine($"적의 살림 {id}: 진지 {camps.Count} (안 {camps.Count(q => q.Indoors)}), 은거지 {dens.Count}, 살림 {s.Sites.Sum(q => q.Pieces.Count)} (가장 적은 진지 {camps.Min(q => q.Pieces.Count)}, 은거지 {(dens.Count > 0 ? dens.Min(q => q.Pieces.Count) : 0)}), 바닥 면 {s.Faces}, 한 칸 가장 많게 {s.Worst}, 한눈에(52m) 가장 많게 {s.Near}, 더한 그물 {s.Draws}, 벽 {s.Walls}면 (면 {s.WallFaces}), 높은 꼭짓점 {s.Tall}, 고르기 {s.PickMs:0}ms, 벽 {s.WallMs:0}ms, 바닥 {s.DrawMs:0}ms (한 걸음 가장 길게 {s.StepMs:0.0}ms)");
            Console.WriteLine($"적의 살림 자리 {id}: " + string.Join(" ", s.Sites.Select(q => $"{(q.Elite ? "정예" : q.Indoors ? "안" : "밖")}({q.X:0},{q.Z:0}){q.Band.Name}:{q.Pieces.Count}")));
        }
        check(sums.Select(s => s.Sites[0].X).Distinct().Count() == maps.Count, "지도마다 다른 진지");
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum();
        var plan = map.Plan;
        bool snow = map.Layout == MapLayout.Snow;
        string seal = MapPlan.Seal(plan.Save());
        plan.Trees();
        var scars = new ScarRules(plan, map.Layout, map.Id);
        var t = new Stopwatch();
        CampRules rules, again;
        // 쉴 자리를 찾는 쪽(LifeSpots)이 지붕 목록을 하나로 갈무리하므로 여기만 차례대로 한다 (게임에서는 지도가 하나뿐이다)
        lock (s_Turn)
        {
            t.Start();
            rules = new CampRules(plan, map.Layout, map.Id, scars);
            sum.PickMs = t.Elapsed.TotalMilliseconds;
            again = new CampRules(plan, map.Layout, map.Id, scars);
        }
        sum.Sites = rules.Sites;
        sum.Elites = plan.EliteSpots.Count;
        if (again.Sites.Count != rules.Sites.Count || again.Sites.Where((s, i) => s.X != rules.Sites[i].X || s.Pieces.Count != rules.Sites[i].Pieces.Count).Any()) sum.Fail("다시 고르면 달라짐");

        var doors = new List<(float x, float z, bool outer)>();
        foreach (var b in plan.Buildings) foreach (var w in b.Walls) foreach (var d in w.Doors) doors.Add((w.AlongX ? d.At : w.Line, w.AlongX ? w.Line : d.At, w.Outer));
        var notes = NoteDatabase.OfMap(map.Id).Select(n => NoteLogic.SpotOf(plan, n)).Where(s => s.OnFloor).ToList();
        foreach (var s in rules.Sites)
        {
            string n = $"{(s.Elite ? "은거지" : "진지")}({s.X:0.0},{s.Z:0.0})";
            bool Has(params CampThing[] k) => k.All(q => s.Pieces.Any(p => p.Kind == q));
            if (!Has(CampThing.Bed, CampThing.Table)) sum.Fail(n + " 잠자리나 탁자가 없음");
            if (!s.Elite && !Has(CampThing.Radio, CampThing.Flag)) sum.Fail(n + " 무전기나 깃발이 없음");
            if (s.Elite && s.Pieces.Count(p => p.Kind == CampThing.Dolls || p.Kind == CampThing.Springs || p.Kind == CampThing.Buttons || p.Kind == CampThing.Oddities) < 2) sum.Fail(n + " 모은 물건이 적음");
            if (Dist(s.X, s.Z, s.SpotX, s.SpotZ) > 10f) sum.Fail(n + " 적 자리에서 너무 멂");
            for (int i = 0; i < s.Pieces.Count; i++)
            {
                var p = s.Pieces[i];
                string m = $"{n} {p.Kind}";
                // 네모의 아홉 점으로 본다
                for (int a = -1; a <= 1; a++) for (int c = -1; c <= 1; c++)
                {
                    float sn = (float)Math.Sin(p.Yaw), cs = (float)Math.Cos(p.Yaw), x = p.X + a * p.Hx * cs + c * p.Hz * sn, z = p.Z - a * p.Hx * sn + c * p.Hz * cs;
                    if (plan.Hits(x, z, 0.01f)) sum.Fail(m + " 막힌 자리");
                    if (plan.Indoors(x, z, 0f) != s.Indoors) sum.Fail(m + " 안팎에 걸침");
                    if (plan.Crates.Any(q => Dist(q.X, q.Z, x, z) < 1.2f)) sum.Fail(m + " 상자를 가림");
                    if (notes.Any(q => Dist(q.X, q.Z, x, z) < 1.1f)) sum.Fail(m + " 쪽지를 가림");
                    if (plan.Exits.Any(q => Dist(q.At.X, q.At.Z, x, z) < 9.9f)) sum.Fail(m + " 탈출 지점에 너무 가까움");
                    if (plan.Spawns.Any(q => Dist(q.At.X, q.At.Z, x, z) < 4.9f)) sum.Fail(m + " 출발 자리에 너무 가까움");
                    if (doors.Any(q => Dist(q.x, q.z, x, z) < (q.outer ? 2f : 1.4f))) sum.Fail(m + " 문간을 막음");
                    if (!s.Indoors && plan.OnRail(x, z, 0f)) sum.Fail(m + " 철로 위");
                    for (int k = 0; k < i; k++) if (s.Pieces[k].Kind != CampThing.Carpet && s.Pieces[k].Covers(x, z, 0f)) sum.Fail(m + " 다른 살림과 겹침");
                }
            }
        }

        // 바닥
        var paint = new CampPaint(plan, rules, scars.Ground, snow);
        var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
        var faces = new int[Cells * Cells];
        for (int cx = 0; cx < Cells; cx++)
            for (int cz = 0; cz < Cells; cz++)
            {
                float x0 = (cx - Cells * 0.5f) * Cell, z0 = (cz - Cells * 0.5f) * Cell;
                var here = rules.Sites.Where(s => s.X >= x0 && s.X < x0 + Cell && s.Z >= z0 && s.Z < z0 + Cell).ToList();
                if (here.Count == 0) continue;
                // 게임처럼 그 칸에 이미 있는 그물에 얹는다 (하나라도 나오면 그만 본다)
                var under = new Tally();
                foreach (int _ in ground.Draw(under, x0, z0, x0 + Cell, z0 + Cell)) if (under.Surfs.Count > 0) break;
                if (under.Surfs.Count == 0 && !scars.Sites.Any(s => s.X >= x0 && s.X < x0 + Cell && s.Z >= z0 && s.Z < z0 + Cell)) sum.Draws++;
                var pen = new Tally();
                var steps = paint.Draw(pen, GroundSurf.Dirt, x0, z0, x0 + Cell, z0 + Cell).GetEnumerator();
                for (bool more = true; more;)
                {
                    t.Restart();
                    more = steps.MoveNext();
                    double ms = t.Elapsed.TotalMilliseconds;
                    sum.DrawMs += ms; sum.StepMs = Math.Max(sum.StepMs, ms);
                }
                sum.Cells++; sum.Faces += pen.Faces; faces[cx * Cells + cz] = pen.Faces; sum.Worst = Math.Max(sum.Worst, pen.Faces);
                if (pen.Surfs.Count != 1) sum.Fail("그물이 여럿");
                if (pen.Bad > 0) sum.Fail($"잘못된 값 {pen.Bad}");
                var twice = new Tally();
                foreach (int _ in paint.Draw(twice, GroundSurf.Dirt, x0, z0, x0 + Cell, z0 + Cell)) { }
                if (twice.Sum != pen.Sum) sum.Fail($"다시 그리면 달라지는 칸 {cx},{cz}");
                foreach (var (x, y, z) in pen.V)
                {
                    var s = here.OrderBy(q => Dist(q.X, q.Z, x, z)).First();
                    var top = scars.Ground.TopAt(s.X, s.Z);
                    float floor = s.Indoors ? CampPaint.FloorTop : top == GroundPaint.Top.Slab || top == GroundPaint.Top.Paved ? CampPaint.PavedTop : CampPaint.BareTop;
                    if (Dist(s.X, s.Z, x, z) > CampRules.Reach + 0.1f) sum.Fail($"자리를 벗어남 ({x:0.0},{z:0.0})");
                    if (y < (s.Indoors ? floor : 0f) || y > floor + CampPaint.High + 0.1f) sum.Fail($"높이 {y:0.000} ({x:0.0},{z:0.0})");
                    if (plan.HitsWall(x, z, -0.01f) || plan.HitsItem(x, z, -0.01f)) sum.Fail($"벽이나 물건에 묻힘 ({x:0.0},{y:0.00},{z:0.0})");
                    if (y <= floor + CampPaint.Low) continue;
                    sum.Tall++;
                    if (!plan.HitsWall(x, z, CampRules.Hug) && !plan.HitsItem(x, z, CampRules.Hug)) sum.Fail($"트인 바닥에서 솟음 {y:0.00} ({x:0.0},{z:0.0}) {s.Pieces.OrderBy(q => Dist(q.X, q.Z, x, z)).First().Kind}");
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
                    CampPaint.Wall(pen, l, new Tint(0.6f, 0.6f, 0.6f));
                    t.Stop();
                    if (l.Count == 0) continue;
                    sum.Walls++; sum.WallFaces += pen.Faces;
                    string n = $"{b.Name}({b.X0},{b.Z0}) {from}~{to}";
                    var holes = scars.OnWall(w, line, from, to, side, marks);
                    foreach (var k in l)
                    {
                        foreach (var p in w.Panes()) if (k.Rect.Hits(p)) sum.Fail(n + " 창을 가림");
                        foreach (var m in marks) if (k.Rect.Hits(m.Rect)) sum.Fail(n + " 벽 장식을 가림");
                        foreach (var m in holes) if (k.Rect.Hits(m.Rect)) sum.Fail(n + " 벽의 흔적과 겹침");
                    }
                    foreach (var p in pen.P) if (!l.Any(k => p.U > k.Rect.U0 - 0.01f && p.U < k.Rect.U1 + 0.01f && p.Y > k.Rect.Y0 - 0.01f && p.Y < k.Rect.Y1 + 0.01f) || p.O < 0.03f || p.O > ScarPaint.WallDeep) sum.Fail($"{n} 네모를 벗어남 {p.U:0.00},{p.Y:0.00},{p.O:0.000}");
                }
            }
        }
        sum.WallMs = t.Elapsed.TotalMilliseconds;
        if (MapPlan.Seal(plan.Save()) != seal) sum.Fail("지문이 바뀜");
        return sum;
    }

    static float Dist(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));
}
