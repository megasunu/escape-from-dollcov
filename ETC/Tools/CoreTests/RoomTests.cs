using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>중간 크기 방의 꾸밈: 비킬 자리, 트인 바닥의 높이, 비워 둔 몫과 길, 이웃한 방이 다른지, 면 수와 시간, 더하는 그리기 횟수, 지문.</summary>
static class RoomTests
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

    sealed class Sum
    {
        public readonly List<string> Bad = new List<string>();
        public int BadCount, Rooms, Pieces, Faces, Worst, Worst32, Thin, Pairs, Steps;
        public float WorstX, WorstZ, Bare = 1f;
        public double LayMs, LayStep, DrawMs, DrawStep;
        public readonly Dictionary<RoomTrade, int> Trades = new Dictionary<RoomTrade, int>();
        public readonly HashSet<RoomThing> Kinds = new HashSet<RoomThing>();
        public void Fail(string s) { BadCount++; if (Bad.Count < 6) Bad.Add(s); }
    }

    const float Cell = 50f;
    const int Cells = 15;

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        // 진지 고르기는 지붕 목록을 하나로 갈무리하므로 차례대로 마련한다
        var camps = maps.Select(m => { m.Plan.Trees(); var s = new ScarRules(m.Plan, m.Layout, m.Id); return (s, new CampRules(m.Plan, m.Layout, m.Id, s)); }).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i], camps[i].Item1, camps[i].Item2));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            check(s.BadCount == 0, $"{id} 중간 방 잘못 {s.BadCount}: {string.Join(" / ", s.Bad)}");
            check(s.Rooms >= 50, $"{id} 꾸민 중간 방 {s.Rooms}");
            check(s.Thin * 12 <= s.Rooms, $"{id} 놓은 것이 다섯보다 적은 방 {s.Thin}/{s.Rooms}");
            check(s.Worst32 <= 5000 && s.Worst <= 5000, $"{id} 중간 방의 면: 32m 칸 {s.Worst32}, 50m 칸 {s.Worst} ({s.WorstX:0},{s.WorstZ:0})");
            check(s.Kinds.Count >= 24, $"{id} 놓은 것의 갈래 {s.Kinds.Count}");
            Console.WriteLine($"중간 방 {id}: 방 {s.Rooms}, 놓은 것 {s.Pieces}, 닳은 걸음 {s.Steps}, 적은 방 {s.Thin}, 맞닿은 쌍 {s.Pairs}, 가장 덜 빈 방의 빈 몫 {s.Bare:0.00}, 면 {s.Faces} (32m 칸 {s.Worst32}, 50m 칸 {s.Worst} ({s.WorstX:0},{s.WorstZ:0})), 자리 {s.LayMs:0}ms (한 걸음 {s.LayStep:0.0}), 그리기 {s.DrawMs:0}ms (한 걸음 {s.DrawStep:0.0}), {string.Join(" ", s.Trades.OrderByDescending(t => t.Value).Select(t => t.Key + ":" + t.Value))}");
        }
        check(sums.SelectMany(s => s.Trades.Keys).Distinct().Count() == Enum.GetValues(typeof(RoomTrade)).Length, "방의 쓰임이 모두 나옴");
        check(sums.SelectMany(s => s.Kinds).Distinct().Count() == Enum.GetValues(typeof(RoomThing)).Length, "놓을 것이 모두 나옴");
    }

    static Sum Walk(MapDefinition map, ScarRules scars, CampRules camps)
    {
        var sum = new Sum();
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
        var dress = new RoomDress(plan, map.Layout, map.Id, ground, camps, scars);
        var t = new Stopwatch();
        void Time(IEnumerable<int> work, ref double all, ref double step)
        {
            var e = work.GetEnumerator();
            for (bool more = true; more;) { t.Restart(); more = e.MoveNext(); double ms = t.Elapsed.TotalMilliseconds; all += ms; step = Math.Max(step, ms); }
        }
        var notes = NoteDatabase.OfMap(map.Id).Select(n => NoteLogic.SpotOf(plan, n)).Where(s => s.OnFloor).ToList();
        var faces32 = new Dictionary<(int, int), int>();
        foreach (var b in plan.Buildings)
        {
            ground.RoomsOf(b);
            Time(dress.Lay(b), ref sum.LayMs, ref sum.LayStep);
            var sets = dress.Of(b);
            if (ground.RoomsOf(b).Count(r => dress.Mine(b, r)) != sets.Count) sum.Fail(b.Name + " 빠진 방");
            var doors = new List<(float x, float z, bool outer)>();
            foreach (var w in b.Walls) foreach (var d in w.Doors) doors.Add((w.AlongX ? d.At : w.Line, w.AlongX ? w.Line : d.At, w.Outer));
            foreach (var s in sets)
            {
                string n = $"{b.Name}({b.X0:0},{b.Z0:0}) 방 {s.Room.Id}";
                sum.Rooms++; sum.Pieces += s.Pieces.Count; sum.Steps += s.Steps.Count;
                sum.Trades.TryGetValue(s.Trade, out int c); sum.Trades[s.Trade] = c + 1;
                if (s.Pieces.Count < 5) sum.Thin++;
                foreach (var o in sets)
                    if (o != s && RoomDress.Touch(o.Room, s.Room))
                    {
                        sum.Pairs++;
                        if (o.Turn == s.Turn) sum.Fail(n + " 이웃한 방과 차림이 같음");
                        string Kit(RoomSet q) => string.Join(",", q.Pieces.Where(p => p.Kind > RoomThing.Drift).Select(p => p.Kind).Distinct().OrderBy(k => k));
                        if (Kit(o).Length > 0 && Kit(o) == Kit(s)) sum.Fail(n + " 이웃한 방과 놓은 것이 같음 " + Kit(s));
                    }
                // 걸을 수 있는 바닥의 3분의 1은 비어 있다 (고르는 쪽과 다른 눈금으로 잰다)
                int open = 0, bare = 0;
                foreach (var q in s.Room.Parts) for (float x = q.X0 + 0.15f; x < q.X1; x += 0.3f) for (float z = q.Z0 + 0.15f; z < q.Z1; z += 0.3f)
                {
                    if (plan.Hits(x, z, 0.05f)) continue;
                    open++; if (!s.Pieces.Exists(p => p.Covers(x, z, 0f))) bare++;
                }
                if (open > 0) { sum.Bare = Math.Min(sum.Bare, bare / (float)open); if (bare * 3 < open) sum.Fail($"{n} 빈 몫 {bare / (float)open:0.00}"); }
                foreach (var p in s.Pieces)
                {
                    string m = n + " " + p.Kind;
                    sum.Kinds.Add(p.Kind);
                    foreach (var q in s.Steps) if (p.Covers(q.x, q.z, 0.4f)) sum.Fail(m + " 닳은 길을 막음");
                    for (int i = -2; i <= 2; i++) for (int k = -2; k <= 2; k++)
                    {
                        float u = p.Hx * i * 0.5f, v = p.Hz * k * 0.5f, x = p.X + u * p.C + v * p.S, z = p.Z - u * p.S + v * p.C;
                        if (!s.Room.Holds(x, z, -0.01f)) sum.Fail(m + " 방을 벗어남");
                        if (plan.Hits(x, z, 0f)) sum.Fail(m + " 막힌 자리");
                        if (plan.Crates.Any(q => Dist(q.X, q.Z, x, z) < 1.25f)) sum.Fail(m + " 상자를 가림");
                        if (notes.Any(q => Dist(q.X, q.Z, x, z) < 1.1f)) sum.Fail(m + " 쪽지를 가림");
                        if (plan.Exits.Any(q => Dist(q.At.X, q.At.Z, x, z) < 9.9f)) sum.Fail(m + " 탈출 지점에 너무 가까움");
                        if (plan.Spawns.Any(q => Dist(q.At.X, q.At.Z, x, z) < 4.9f)) sum.Fail(m + " 출발 자리에 너무 가까움");
                        if (doors.Any(q => Dist(q.x, q.z, x, z) < (q.outer ? 2f : 1.4f))) sum.Fail(m + " 문간을 막음");
                        foreach (var h in camps.Sites) if (Dist(h.X, h.Z, x, z) < 8f) foreach (var q in h.Pieces) if (q.Covers(x, z, 0f)) sum.Fail(m + " 진지의 살림과 겹침");
                        if (scars.Sites.Any(q => Dist(q.X, q.Z, x, z) < 0.55f)) sum.Fail(m + " 싸움의 흔적과 겹침");
                        foreach (var q in s.Pieces) if (!q.Equals(p) && q.Covers(x, z, -0.005f)) sum.Fail($"{m} 이 {q.Kind} 과 겹침");
                    }
                }
            }
        }

        var paint = new CampPaint(plan, camps, scars.Ground, false);
        for (int cx = 0; cx < Cells; cx++)
            for (int cz = 0; cz < Cells; cz++)
            {
                float x0 = (cx - Cells * 0.5f) * Cell, z0 = (cz - Cells * 0.5f) * Cell, x1 = x0 + Cell, z1 = z0 + Cell;
                int all = 0;
                foreach (var b in plan.Buildings)
                {
                    if (b.X0 >= x1 || b.X1 <= x0 || b.Z0 >= z1 || b.Z1 <= z0 || dress.Of(b).Count == 0) continue;
                    foreach (var set in dress.Of(b))
                    {
                        var one = new List<RoomSet> { set };
                        var pen = new Tally(); var again = new Tally();
                        Time(paint.Rooms(pen, one, x0, z0, x1, z1), ref sum.DrawMs, ref sum.DrawStep);
                        if (pen.Faces == 0) continue;
                        foreach (int _ in paint.Rooms(again, one, x0, z0, x1, z1)) { }
                        if (again.Sum != pen.Sum) sum.Fail(b.Name + " 다시 그리면 달라짐");
                        if (pen.Bad > 0) sum.Fail($"{b.Name} 잘못된 값 {pen.Bad} ({set.Trade} {set.Turn})");
                        all += pen.Faces;
                        // 방바닥이 쓰는 그물에만 담아 그리기 횟수를 늘리지 않는다
                        var k = set.Room.Kind;
                        var floor = k == FloorKind.Boards || k == FloorKind.Parquet ? GroundSurf.Wood : k == FloorKind.Earth ? GroundSurf.Dirt : GroundSurf.Concrete;
                        if (pen.Surfs.Count != 1 || !pen.Surfs.Contains(floor)) sum.Fail(b.Name + " 바닥과 다른 그물");
                        foreach (var (x, y, z) in pen.V)
                        {
                            if (y < CampPaint.FloorTop - 0.02f || y > CampPaint.FloorTop + CampPaint.High) sum.Fail($"{b.Name} 높이 {y:0.000}");
                            if (plan.HitsWall(x, z, -0.01f) || plan.HitsItem(x, z, -0.01f)) sum.Fail($"{b.Name} 벽이나 물건에 묻힘 ({x:0.0},{y:0.00},{z:0.0}) {Name(set, x, z)}");
                            if (y > CampPaint.FloorTop + CampPaint.Low && !plan.HitsWall(x, z, CampRules.Hug)) sum.Fail($"{b.Name} 트인 바닥에서 솟음 {y:0.00} {Name(set, x, z)}");
                            if (!set.Pieces.Exists(p => p.Covers(x, z, 0.09f)) && !set.Steps.Exists(q => Dist(q.x, q.z, x, z) < 0.7f)) sum.Fail($"{b.Name} 자리를 벗어남 {Name(set, x, z)}");
                        }
                    }
                }
                sum.Faces += all;
                if (all > sum.Worst) { sum.Worst = all; sum.WorstX = x0 + 25f; sum.WorstZ = z0 + 25f; }
            }
        for (int cx = -12; cx < 12; cx++) for (int cz = -12; cz < 12; cz++)
        {
            int all = 0;
            foreach (var b in plan.Buildings)
            {
                if (b.X0 >= cx * 32f + 32f || b.X1 <= cx * 32f || b.Z0 >= cz * 32f + 32f || b.Z1 <= cz * 32f || dress.Of(b).Count == 0) continue;
                var pen = new Tally();
                foreach (int _ in paint.Rooms(pen, dress.Of(b), cx * 32f, cz * 32f, cx * 32f + 32f, cz * 32f + 32f)) { }
                all += pen.Faces;
            }
            sum.Worst32 = Math.Max(sum.Worst32, all);
        }
        if (MapPlan.Seal(plan.Save()) != seal) sum.Fail("지문이 바뀜");
        return sum;
    }

    static string Name(RoomSet s, float x, float z) => s.Pieces.Count == 0 ? "길" : s.Pieces.OrderBy(p => Dist(p.X, p.Z, x, z)).First().Kind.ToString();
    static float Dist(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));
}
