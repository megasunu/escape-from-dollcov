using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>건물 안의 빛 자국: 건물 밖과 벽 속으로 새지 않는지, 시각과 날씨를 따르는지, 서로 겹쳐 하얗게 뜨지 않는지, 면 수와 넓이와 만드는 시간, 지문.</summary>
static class InnerLightTests
{
    sealed class NoPen : ILiningPen
    {
        public void Turn(float side) { }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex) { }
    }

    sealed class Sum
    {
        public int Houses, Windows, Gaps, Lamps, Faces, Worst, BadCount, Sunny, DuskWall, NoonWall;
        public double Ms, WorstMs, Make, Floor, Lit, WorstShare, Warm, Cool;
        public string WorstName = "", WorstShareName = "";
        public readonly List<string> Bad = new List<string>();
        public void Fail(string s) { BadCount++; if (Bad.Count < 6) Bad.Add(s); }
    }

    static readonly (float hour, Weather w)[] s_When = { (12f, Weather.Clear), (7f, Weather.Clear), (17.8f, Weather.Clear), (0f, Weather.Clear), (12f, Weather.Rain), (12f, Weather.Cloudy), (23f, Weather.Blizzard) };

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            check(s.BadCount == 0, $"{id} 안의 빛 잘못 {s.BadCount}: {string.Join(" / ", s.Bad)}");
            check(s.Windows > 50 && s.Sunny > s.Houses / 3, $"{id} 볕이 드는 건물 {s.Sunny}/{s.Houses}, 창 {s.Windows}");
            check(s.Gaps > 0, $"{id} 지붕 틈 {s.Gaps}");
            check(s.DuskWall > s.NoonWall, $"{id} 해가 낮으면 볕이 맞은편 벽까지 듦: 한낮 {s.NoonWall}, 저녁 {s.DuskWall}");
            check(s.Warm > s.Cool * 1.3, $"{id} 저녁의 볕이 붉음: {s.Warm:0.0} > {s.Cool:0.0}");
            check(s.Worst < 9000, $"{id} 한 건물의 빛 자국 면 {s.Worst} {s.WorstName}");
            Console.WriteLine($"안의 빛 {id}: 건물 {s.Houses}, 창 {s.Windows}, 지붕 틈 {s.Gaps}, 등 {s.Lamps}, 면 평균 {s.Faces / s.Houses} 최대 {s.Worst} ({s.WorstName}), 한낮에 덮는 바닥 {s.Lit / s.Floor:P0} (가장 넓은 곳 {s.WorstShare:P0} {s.WorstShareName}), 마련 {s.Make / s.Houses:0.00}ms, 짜기 평균 {s.Ms / s.Houses / s_When.Length:0.00}ms 최대 {s.WorstMs:0.0}ms");
        }
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum();
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
        var t = new Stopwatch();
        var street = plan.Lamps.Select(l => (l.X, 6.25f, l.Z)).ToList();
        foreach (var b in plan.Buildings)
        {
            var inner = new InnerWalls(plan, b, ground, InnerWallTests.Look(b.Look), plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout));
            if (inner.Pieces.Count == 0) continue;
            var site = new InnerLightSite { Skylights = FacadeTests.StripWindows(b.Look) || b.Look == PlanLook.Hospital, Street = street, Rooms = new List<(float, float, float)> { ((b.X0 + b.X1) * 0.5f, 3f, (b.Z0 + b.Z1) * 0.5f) } };
            InnerLight Made()
            {
                var paint = new InnerWallPaint(inner);
                foreach (var p in inner.Pieces) paint.Draw(p, new NoPen());
                t.Restart();
                return new InnerLight(plan, inner, paint, ground.RoomsOf(b), site);
            }
            var light = Made();
            sum.Make += t.Elapsed.TotalMilliseconds;
            sum.Houses++; sum.Windows += light.Windows; sum.Gaps += light.Gaps; sum.Lamps += light.Lamps;
            if (light.Windows == 0 && inner.Pieces.Any(p => p.Spans.Any(s => s.Panes.Count > 0))) sum.Fail(b.Name + " 창이 있는데 빛이 없음");
            var sheet = new LightSheet(); var again = new LightSheet();
            int most = 0, clear = 0;
            foreach (var (hour, w) in s_When)
            {
                var sky = new HideoutSky(hour, w);
                float lamps = Math.Max(0f, Math.Min(1f, (sky.Dark - 0.25f) / 0.6f));
                t.Restart();
                light.Draw(sky, lamps, sheet);
                double ms = t.Elapsed.TotalMilliseconds; sum.Ms += ms; sum.WorstMs = Math.Max(sum.WorstMs, ms);
                int faces = sheet.Faces.Count / 3;
                most = Math.Max(most, faces);
                string where = $"{b.Name} {hour:0.#}시 {w}";
                Inspect(b, sheet, where, sum, out double area, out int wall, out float top);
                if (hour == 12f && w == Weather.Clear)
                {
                    clear = faces; sum.NoonWall += wall; sum.Lit += area;
                    double floor = (b.X1 - b.X0) * (b.Z1 - b.Z0); sum.Floor += floor;
                    if (area / floor > sum.WorstShare) { sum.WorstShare = area / floor; sum.WorstShareName = b.Name; }
                    if (top > 0.6f) sum.Sunny++;
                    Made().Draw(sky, lamps, again);
                    if (!again.Points.SequenceEqual(sheet.Points) || !again.Faces.SequenceEqual(sheet.Faces)) sum.Fail(where + " 다시 만들면 달라짐");
                }
                if (hour == 17.8f)
                {
                    sum.DuskWall += wall;
                    foreach (var p in sheet.Points) if (p.r > 0.3f) { sum.Warm += p.r; sum.Cool += p.b; }
                }
                if (w != Weather.Clear && (top > 0.45f || wall > 0 && hour == 12f)) sum.Fail($"{where} 볕 자국이 남음 {top:0.00}");
                if (w != Weather.Clear && hour == 12f && faces > clear) sum.Fail(where + " 맑은 날보다 면이 많음");
                if (hour == 0f && top > 0.5f) sum.Fail($"{where} 밤의 자국이 너무 밝음 {top:0.00}");
            }
            sum.Faces += most;
            if (most > sum.Worst) { sum.Worst = most; sum.WorstName = b.Name; }
        }
        if (MapPlan.Seal(plan.Save()) != seal) sum.Fail("지문이 바뀜");
        return sum;
    }

    static void Inspect(PlanBuilding b, LightSheet s, string where, Sum sum, out double area, out int wall, out float top)
    {
        area = 0; wall = 0; top = 0f;
        foreach (var p in s.Points)
        {
            top = Math.Max(top, Math.Max(p.r, p.b));
            if (float.IsNaN(p.x + p.y + p.z + p.r + p.g + p.b) || p.r < -0.9f || p.r > 1f) { sum.Fail(where + " 수가 잘못됨"); return; }
            if (p.x < b.X0 + 0.14f || p.x > b.X1 - 0.14f || p.z < b.Z0 + 0.14f || p.z > b.Z1 - 0.14f || p.y < InnerLight.FloorY - 0.001f || p.y > InnerLight.WallTop + 0.01f)
            {
                // 문간의 벽 두께 안까지는 바닥의 빛이 이어진다
                bool door = p.y < InnerLight.FloorY + 0.001f && p.x >= b.X0 - 0.001f && p.x <= b.X1 + 0.001f && p.z >= b.Z0 - 0.001f && p.z <= b.Z1 + 0.001f
                    && b.Walls.Any(w => w.Outer && Math.Abs((w.AlongX ? p.z : p.x) - w.Line) < 0.16f && w.Doors.Any(d => Math.Abs((w.AlongX ? p.x : p.z) - d.At) < d.Width * 0.5f + 0.01f));
                if (!door) { sum.Fail($"{where} 밖으로 샘 ({p.x:0.00}, {p.y:0.00}, {p.z:0.00})"); return; }
            }
        }
        for (int i = 0; i < s.Faces.Count; i += 3)
        {
            var (a, c, d) = (s.Points[s.Faces[i]], s.Points[s.Faces[i + 1]], s.Points[s.Faces[i + 2]]);
            float x = (a.x + c.x + d.x) / 3f, z = (a.z + c.z + d.z) / 3f;
            bool flat = a.y < InnerLight.FloorY + 0.001f && c.y < InnerLight.FloorY + 0.001f && d.y < InnerLight.FloorY + 0.001f;
            if (!flat)
            {
                wall++;
                foreach (var w in b.Walls)
                    if (Math.Abs((w.AlongX ? z : x) - w.Line) < 0.14f) foreach (var (from, to) in w.Solids()) { float u = w.AlongX ? x : z; if (u > from && u < to) sum.Fail($"{where} 벽에 든 자국이 벽 속에 묻힘 ({x:0.00}, {z:0.00})"); }
                continue;
            }
            float up = (c.z - a.z) * (d.x - a.x) - (c.x - a.x) * (d.z - a.z);
            if (up < -1e-5f) sum.Fail(where + " 뒤집힌 면");
            area += Math.Abs(up) * 0.5f;
            foreach (var w in b.Walls)
                if (Math.Abs((w.AlongX ? z : x) - w.Line) < 0.145f)
                    foreach (var (from, to) in w.Solids()) { float u = w.AlongX ? x : z; if (u > from + 0.005f && u < to - 0.005f) sum.Fail($"{where} 벽 속 ({x:0.00}, {z:0.00})"); }
        }
    }
}
