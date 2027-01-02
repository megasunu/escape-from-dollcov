using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;

/// <summary>밤의 작은 불빛(77번): 낮에는 없음, 가로등보다 약함, 켜진 몫, 면 수, 벽 너머로 새지 않음, 판마다 같음, 지문.</summary>
static class NightGlowTests
{
    sealed class NoPen : IGroundPen
    {
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex) => 0;
        public void Face(GroundSurf s, int a, int b, int c) { }
    }

    public static void Run(Action<bool, string> check)
    {
        check(NightGlow.LevelAt(0f) == 0f && NightGlow.LevelAt(0.25f) == 0f && NightGlow.LevelAt(0.5f) > 0.3f && NightGlow.LevelAt(1f) == 1f, "작은 불빛은 낮에 없고 해 질 녘부터 켜진다");
        check(NightGlow.SpreadOf(Weather.Fog) > 1f && NightGlow.SpreadOf(Weather.Rain) > 1f && NightGlow.DimOf(Weather.Fog) < 1f && NightGlow.DimOf(Weather.Rain) < 1f, "안개와 비에는 번짐이 커지고 옅어진다");
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var said = new string[maps.Count];
        var bad = new List<string>[maps.Count];
        var all = new int[maps.Count, 6];
        // 진지를 고르는 셈은 앞서 만든 것을 함께 쓰므로 차례대로 만든다
        var camps = maps.Select(m => { var scars = new ScarRules(m.Plan, m.Layout, m.Id); return (new CampRules(m.Plan, m.Layout, m.Id, scars), scars); }).ToList();
        Parallel.For(0, maps.Count, i => said[i] = Walk(maps[i], camps[i].Item1, camps[i].Item2, bad[i] = new List<string>(), all, i));
        for (int i = 0; i < maps.Count; i++)
        {
            Console.WriteLine(said[i]);
            check(bad[i].Count == 0, $"{maps[i].Id} 밤의 작은 불빛 잘못 {bad[i].Count}: {string.Join(" / ", bad[i].Take(6))}");
        }
        int Sum(int k) => Enumerable.Range(0, maps.Count).Sum(i => all[i, k]);
        check(Sum(0) > 0 && Sum(0) < Sum(1) * 0.75f && Sum(0) > Sum(1) * 0.45f, $"켜진 전구 {Sum(0)}/{Sum(1)}");
        check(Sum(2) > 0 && Sum(2) < Sum(3) && Sum(2) > Sum(3) * 0.5f, $"켜진 진지의 등불 {Sum(2)}/{Sum(3)}");
        check(Sum(4) > 0 && Sum(4) < Sum(5) * 0.55f, $"불이 남은 간판 {Sum(4)}/{Sum(5)}");
    }

    static string Walk(MapDefinition map, CampRules sites, ScarRules scars, List<string> bad, int[,] all, int row)
    {
        var plan = map.Plan;
        bool snow = map.Layout == MapLayout.Snow;
        string seal = MapPlan.Seal(plan.Save());
        void Must(bool ok, string what) { if (!ok) bad.Add(what); }
        var lines = OverheadTests.Lay(map, out var walls).Lines;
        var paint = new CampPaint(plan, sites, scars.Ground, snow);
        foreach (int _ in paint.Draw(new NoPen(), GroundSurf.Dirt, -999f, -999f, 999f, 999f)) { }
        var signs = new List<(float x, float z, string text)>();
        NightGlow Make(Weather w)
        {
            var g = new NightGlow(plan, w, snow);
            foreach (var l in lines) g.Line(l);
            foreach (var (x, y, z) in paint.Lamps) g.Camp(x, y, z);
            foreach (var (wall, mid, side, f, marks) in walls)
                if (f.Place == MapLayout.Downtown)
                    foreach (var k in marks)
                    {
                        int had = g.Letters;
                        g.Sign(wall, mid, side, k, 0f);
                        if (g.Letters - had > 2) Must(false, "간판에 켜진 글자가 셋 이상");
                        if (w == Weather.Clear && g.Letters > had) signs.Add((wall.AlongX ? mid + side * k.U : wall.Line, wall.AlongX ? wall.Line : mid + side * k.U, k.Text));
                    }
            return g;
        }
        var glow = Make(Weather.Clear);
        int lit = signs.Count;
        var twin = Make(Weather.Clear); var fog = Make(Weather.Fog);
        Must(twin.V.SequenceEqual(glow.V) && twin.C.SequenceEqual(glow.C) && twin.Fault.SequenceEqual(glow.Fault), "다시 지으면 달라짐");
        Must(glow.Faces <= 6000, $"면 {glow.Faces}");
        Must(glow.T.All(t => t >= 0 && t < glow.V.Count) && new[] { glow.C.Count, glow.Uv.Count, glow.Fault.Count, glow.Sway.Count }.All(n => n == glow.V.Count), "꼭짓점 번호와 수");
        Must(glow.V.All(v => Math.Abs(v.X) + Math.Abs(v.Y) + Math.Abs(v.Z) < 1e5f), "수가 아님");
        Must(glow.C.All(c => Math.Min(c.X, Math.Min(c.Y, c.Z)) >= 0f && Math.Max(c.X, Math.Max(c.Y, c.Z)) <= 1f), "색이 넘침");
        // 가로등보다 약하다: 빛나는 면 하나하나와, 겹친 바닥의 번짐
        float shine = glow.Fault.Count == 0 ? 0f : glow.Fault.Max(f => f.Y) * NightGlow.PoolAdd, most = 0f;
        Must(shine < NightGlow.StreetHalo * 0.8f, $"빛나는 면 {shine:0.00}");
        foreach (var p in glow.Pools)
        {
            Must(p.Z < NightGlow.StreetRadius * 0.5f, $"번짐의 반지름 {p.Z:0.0}");
            float here = glow.Pools.Sum(q => { float d = 1f - ((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y)) / (q.Z * q.Z); return d > 0f ? q.W * d * d : 0f; });
            if (here > most) most = here;
        }
        Must(most < NightGlow.StreetPool * 0.6f, $"겹친 바닥의 번짐 {most:0.00}");
        Must(fog.Pools.Count == glow.Pools.Count && fog.Pools.Zip(glow.Pools, (a, b) => a.Z > b.Z && a.W < b.W).All(x => x), "안개의 번짐");
        // 번짐은 켜진 등이 있는 쪽에만 깔린다
        for (int i = 0; i < glow.T.Count; i += 6)
        {
            int n = glow.T[i];
            if (glow.Fault[n].Y > 0f) continue;
            Vector3 a = glow.V[n], b = glow.V[n + 2]; Vector2 u = glow.Uv[n], v = glow.Uv[n + 2];
            Must(a.X < b.X && a.Z < b.Z, $"뒤집힌 번짐 ({a.X:0},{a.Z:0})");
            float r = (b.X - a.X) / (v.X - u.X), x = a.X - u.X * r, z = a.Z - u.Y * r;
            var home = plan.Buildings.FirstOrDefault(q => x > q.X0 && x < q.X1 && z > q.Z0 && z < q.Z1);
            foreach (var q in plan.Buildings)
                if (q != home && a.X < q.X1 - 0.01f && b.X > q.X0 + 0.01f && a.Z < q.Z1 - 0.01f && b.Z > q.Z0 + 0.01f) Must(false, $"벽 너머로 새는 번짐 ({x:0},{z:0})");
            if (home != null) Must(a.X >= home.X0 && b.X <= home.X1 && a.Z >= home.Z0 && b.Z <= home.Z1, $"집 밖으로 새는 번짐 ({x:0},{z:0})");
        }
        // 등이 걸린 줄에서만 흔들리고, 등의 자리는 그 줄의 모양 안이다
        int bulbs = 0;
        foreach (var l in lines.Where(l => l.Kind == OverheadKind.Lamps))
        {
            var on = new List<Vector3>(); var m = new StirMesh(); OverheadShapes.Draw(m, l, on);
            var plain = new StirMesh(); OverheadShapes.Draw(plain, l);
            Must(plain.V.SequenceEqual(m.V), "켜진 등을 적으면 모양이 달라짐");
            Must(on.All(p => m.V.Any(v => Vector3.Distance(v, p) < 0.08f)), "전구가 없는 자리의 불빛");
            bulbs += Math.Max(1, (int)((l.Length - 0.9f) / 1.05f)) - Gaps(l);
        }
        all[row, 0] = glow.Bulbs; all[row, 1] = bulbs; all[row, 2] = glow.Camps; all[row, 3] = paint.Lamps.Count; all[row, 4] = lit;
        all[row, 5] = walls.Where(w => w.w.Place == MapLayout.Downtown).Sum(w => w.marks.Count(k => k.Kind == FacadeKind.Sign));
        Must(MapPlan.Seal(plan.Save()) == seal, "지문이 바뀜");
        string At(IEnumerable<OverheadLine> l) => string.Join(" ", l.Take(3).Select(q => $"({q.Mid.X:0},{q.Mid.Y:0})"));
        return $"밤의 작은 불빛 {map.Id}: 전구 {glow.Bulbs}/{bulbs} {At(lines.Where(l => l.Kind == OverheadKind.Lamps))}, 등잔 {glow.Lanterns} {At(lines.Where(l => l.Kind == OverheadKind.Lantern))}, 진지의 등불 {glow.Camps}/{paint.Lamps.Count} {string.Join(" ", paint.Lamps.Where(p => LivingRules.Pick(p.X, p.Z, 61, 5) != 0).Take(3).Select(p => $"({p.X:0},{p.Z:0})"))}, "
            + $"간판 {lit}/{all[row, 5]} {string.Join(" ", signs.Take(lit).Take(4).Select(s => $"{s.text}({s.x:0},{s.z:0})"))}, 면 {glow.Faces}, 겹친 번짐 {most:0.00}/{NightGlow.StreetPool}, 빛나는 면 {shine:0.00}/{NightGlow.StreetHalo}";
    }

    /// <summary>길 한가운데라 비운 자리.</summary>
    static int Gaps(OverheadLine l)
    {
        int n = Math.Max(1, (int)((l.Length - 0.9f) / 1.05f)), gone = 0;
        for (int i = 0; i < n; i++) { float t = (0.45f + (l.Length - 0.9f) * (i + 0.5f) / n) / l.Length; if (!l.Free(t - 0.12f / l.Length, t + 0.12f / l.Length)) gone++; }
        return gone;
    }
}
