using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;

/// <summary>머리 위의 줄(72번): 높이, 벽을 뚫지 않음, 창과 간판을 비킴, 개수와 몰리지 않음, 면 수, 길 한가운데와 상자 위를 비움, 지도마다 다름, 지문.</summary>
static class OverheadTests
{
    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var said = new string[maps.Count];
        var bad = new List<string>[maps.Count];
        Parallel.For(0, maps.Count, i => said[i] = Walk(maps[i], bad[i] = new List<string>()));
        for (int i = 0; i < maps.Count; i++)
        {
            Console.WriteLine(said[i]);
            check(bad[i].Count == 0, $"{maps[i].Id} 머리 위의 줄 잘못 {bad[i].Count}: {string.Join(" / ", bad[i].Take(6))}");
        }
    }

    /// <summary>설계도의 벽을 꾸며 보고 줄을 건다. 게임은 실제로 단 장식과 선 기둥을 넘긴다.</summary>
    public static OverheadRules Lay(MapDefinition map, out List<(PlanWall wall, float mid, float side, FacadeWall w, List<FacadeMark> marks)> walls)
    {
        var plan = map.Plan;
        var rules = new OverheadRules(plan, map.Layout);
        var index = new FacadeIndex(plan);
        walls = new List<(PlanWall, float, float, FacadeWall, List<FacadeMark>)>();
        foreach (var b in plan.Buildings)
        {
            var state = new FacadeState(); int order = 0;
            var place = plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout);
            var style = HouseRules.StyleOf(b, place, map.Layout); var paint = HouseRules.PaintOf(b, style, place);
            foreach (var line in b.Walls)
            {
                if (!line.Outer) continue;
                float side = line.AlongX ? (line.Line < (b.Z0 + b.Z1) * 0.5f ? 1f : -1f) : (line.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f);
                foreach (var (from, to) in line.Solids())
                {
                    var w = index.Wall(b, line, from, to, side, FacadeTests.StripWindows(b.Look) ? 2 : 1, place, map.Layout == MapLayout.Snow);
                    HouseRules.Lay(w, style, paint, 0.45f, order++);
                    var marks = FacadeRules.Lay(w, state);
                    rules.Note(line, (from + to) * 0.5f, side, w, marks);
                    walls.Add((line, (from + to) * 0.5f, side, w, marks));
                }
                order += line.Doors.Length;
            }
        }
        var posts = new List<PlanPoint>(plan.Lamps);
        foreach (var (a, b) in plan.PoleLines)
            for (float s = 0f, len = a.To(b); s <= len; s += 16f) posts.Add(new PlanPoint(a.X + (b.X - a.X) * s / len, a.Z + (b.Z - a.Z) * s / len));
        posts.RemoveAll(p => plan.Hits(p.X, p.Z, 0.3f));
        rules.Lay(posts, plan.Trees());
        return rules;
    }

    static string Walk(MapDefinition map, List<string> bad)
    {
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        var rules = Lay(map, out var walls);
        var clock = Stopwatch.StartNew();
        var again = Lay(map, out _);
        double ms = clock.Elapsed.TotalMilliseconds;
        var lines = rules.Lines;
        void Must(bool ok, string what) { if (!ok) bad.Add(what); }

        int want = OverheadRules.TargetOf(map.Layout);
        Must(lines.Count >= (map.Layout == MapLayout.Downtown ? 80 : 30) && lines.Count <= want, $"줄 {lines.Count}개");
        Must(again.Lines.Count == lines.Count && again.Lines.Zip(lines, (p, q) => p.A == q.A && p.B == q.B && p.Kind == q.Kind).All(x => x), "다시 고르면 달라짐");
        var cells = lines.GroupBy(OverheadRules.CellOf).ToList();
        int crowd = cells.Max(c => c.Count());
        Must(crowd <= Math.Max(3, want / 12) && cells.Count >= 9, $"몰림: 한 칸에 {crowd}, 칸 {cells.Count}");
        var trees = plan.Trees();
        int faces = 0, worst = 0; float lowHook = 99f, lowRope = 99f, lowHem = 99f;
        foreach (var l in lines)
        {
            string id = $"{l.Kind}({l.Mid.X:0},{l.Mid.Y:0})";
            float flat = Vector2.Distance(new Vector2(l.A.X, l.A.Z), new Vector2(l.B.X, l.B.Z));
            lowHook = Math.Min(lowHook, Math.Min(l.A.Y, l.B.Y)); lowRope = Math.Min(lowRope, l.Lowest());
            Must(l.A.Y >= OverheadRules.HookLow && l.B.Y >= OverheadRules.HookLow, id + $" 거는 높이 {Math.Min(l.A.Y, l.B.Y):0.00}");
            Must(l.Lowest() >= OverheadRules.RopeLow, id + $" 처진 높이 {l.Lowest():0.00}");
            Must(flat >= OverheadRules.Shortest && flat <= OverheadRules.Longest, id + $" 길이 {flat:0.0}");
            Must(OverheadRules.MixOf(l.Zone).Any(k => k.kind == l.Kind), id + " 구역에 맞지 않음 " + l.Zone);
            for (int i = 0; i <= 64; i++)
            {
                var p = l.At(i / 64f);
                Must(!plan.Buildings.Any(b => p.X > b.X0 - 0.15f && p.X < b.X1 + 0.15f && p.Z > b.Z0 - 0.15f && p.Z < b.Z1 + 0.15f), id + " 벽을 뚫음");
                Must(plan.Exits.All(e => Flat(p, e.At) > 6.9f) && plan.Spawns.All(s => Flat(p, s.At) > 4.9f), id + " 탈출 지점이나 출발 자리를 가림");
            }
            foreach (var (p, end) in new[] { (l.A, l.EndA), (l.B, l.EndB) })
            {
                if (end == OverheadEnd.Tree) { Must(trees.Any(t => Flat(p, t) < 0.1f), id + " 나무가 없음"); continue; }
                if (end == OverheadEnd.Post) { Must(Math.Min(plan.Lamps.Count == 0 ? 99f : plan.Lamps.Min(q => Flat(p, q)), 99f) < 0.1f || plan.PoleLines.Count > 0, id + " 기둥이 없음"); continue; }
                // 벽에 닿고, 지붕 밑이고, 창·문·간판·계단과 겹치지 않는다
                bool held = false;
                foreach (var (wall, mid, side, w, marks) in walls)
                {
                    float s = wall.AlongX ? p.X : p.Z, off = Math.Abs((wall.AlongX ? p.Z : p.X) - wall.Line), u = side * (s - mid);
                    if (off > 0.25f || Math.Abs(u) > w.Len * 0.5f) continue;
                    held = true;
                    Must(p.Y < w.Of.Height - 0.1f, id + " 지붕보다 높이 걸림");
                    var q = FacadeRect.At(u, p.Y, 0.2f, 0.2f);
                    Must(!w.Panes().Any(q.Hits), id + " 창과 겹침");
                    foreach (var m in marks) Must(!m.Rect.Hits(q), id + " 장식과 겹침 " + m.Kind);
                }
                Must(held, id + " 벽에 닿지 않음");
            }
            // 길 한가운데와 상자 위의 칸은 하나도 빠짐없이 비운다 (짧은 줄에서 칸을 건너뛰었다)
            for (int i = 0; i < OverheadLine.Slots; i++)
            {
                var p = l.Chord((i + 0.5f) / OverheadLine.Slots);
                if (!l.Bare[i]) Must(!plan.OnRoad(p.X, p.Z, -OverheadRules.RoadEdge - 0.05f) && !plan.Crates.Any(c => Math.Abs(c.X - p.X) < 2f && Math.Abs(c.Z - p.Z) < 2f), id + $" 비워야 할 칸 {i} 을 놓침");
            }
            // 모양
            var mesh = new StirMesh(); OverheadShapes.Draw(mesh, l);
            faces += mesh.Faces; worst = Math.Max(worst, mesh.Faces);
            bool plain = OverheadRules.Plain(l.Kind);
            for (int i = 0; i < mesh.V.Count; i++)
            {
                var v = mesh.V[i];
                if (!(Math.Abs(v.X) + Math.Abs(v.Y) + Math.Abs(v.Z) + mesh.N[i].LengthSquared() < 1e6f)) { Must(false, id + " 수가 아님"); break; }
                lowHem = Math.Min(lowHem, v.Y);
                if (v.Y < OverheadRules.HemLow - 0.01f) { Must(false, id + $" 머리에 닿음 {v.Y:0.00}"); break; }
                float along = Vector3.Dot(v - l.A, Vector3.Normalize(l.B - l.A));
                // 벽 가까이의 고리는 벽에 닿는다
                if (along > 0.3f && along < l.Length - 0.3f && plan.Indoors(v.X, v.Z, 0f)) { Must(false, id + " 걸린 것이 벽을 뚫음"); break; }
                // 길 한가운데에는 줄만
                if (!plain && v.Y < l.At(Math.Clamp(along / l.Length, 0f, 1f)).Y - 0.13f && plan.OnRoad(v.X, v.Z, -OverheadRules.RoadEdge - 0.75f)) { Must(false, id + " 길 한가운데에 걸린 것"); break; }
            }
            Must(mesh.T.All(t => t >= 0 && t < mesh.V.Count), id + " 꼭짓점 번호");
        }
        Must(faces < 45000, $"면 {faces}");
        Must(OverheadShapes.Widest <= 0.9f && OverheadShapes.Rope * 2f >= 0.025f, "천의 너비와 줄의 굵기");
        foreach (var (kind, _) in OverheadRules.MixOf(map.Layout)) Must(lines.Any(l => l.Kind == kind), "한 번도 걸리지 않음: " + kind);
        Must(MapPlan.Seal(plan.Save()) == seal, "지문이 바뀜");
        string Ends(OverheadEnd e) => lines.Count(l => l.EndB == e).ToString();
        return $"머리 위의 줄 {map.Id}: {lines.Count}개 (벽 {Ends(OverheadEnd.Wall)}, 기둥 {Ends(OverheadEnd.Post)}, 나무 {Ends(OverheadEnd.Tree)}), 칸 {cells.Count} 가장 많게 {crowd}, 면 {faces} (한 줄 {worst}), 고리 {lowHook:0.00} 줄 {lowRope:0.00} 밑단 {lowHem:0.00}, {ms:0}ms, "
            + string.Join(" ", lines.GroupBy(l => l.Kind).OrderByDescending(g => g.Count()).Select(g => $"{g.Key}:{g.Count()}({g.First().Mid.X:0},{g.First().Mid.Y:0})"));
    }

    static float Flat(Vector3 p, PlanPoint q) => MathF.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Z - q.Z) * (p.Z - q.Z));
}
