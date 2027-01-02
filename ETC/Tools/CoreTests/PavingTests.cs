using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>넓은 포장의 무늬: 한 화면에 드는 갈래 수, 낮은 대비, 흔적과 발자국보다 낮은 높이, 같은 높이로 겹치지 않는지, 탈출 지점의 표시와 헷갈리지 않는지.</summary>
static class PavingTests
{
    /// <summary>트인 포장 위에서 위를 보는 면만 담는다.</summary>
    sealed class Flat : IGroundPen
    {
        public readonly List<(float x, float y, float z, Tint c)>[] V = Enumerable.Range(0, 4).Select(_ => new List<(float, float, float, Tint)>()).ToArray();
        public readonly List<(float ax, float az, float bx, float bz, float cx, float cz, float y, Tint c)> Faces = new List<(float, float, float, float, float, float, float, Tint)>();
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex) { V[(int)s].Add((x, y, z, c)); return V[(int)s].Count - 1; }
        public void Face(GroundSurf s, int i, int j, int k)
        {
            if (s != GroundSurf.Concrete) return;
            var a = V[1][i]; var b = V[1][j]; var c = V[1][k];
            if (a.y == b.y && b.y == c.y) Faces.Add((a.x, a.z, b.x, b.z, c.x, c.z, a.y, a.c));
        }
    }

    sealed class Sum { public int Views, Rich, High, Twice, Spots, Loud, Green, Layers, Flash; public HashSet<GroundPaint.Pave> Kinds = new HashSet<GroundPaint.Pave>(); }

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            bool main = id == "downtown" || id == "resort" || id == "factory";
            check(s.Kinds.Count >= (main ? 5 : 2), $"{id} 포장의 갈래 {string.Join(" ", s.Kinds)}");
            check(!main || s.Rich > s.Views * 0.7f, $"{id} 한 화면에 세 가지 넘는 포장이 보이는 자리 {s.Rich}/{s.Views}");
            check(s.High == 0, $"{id} 흔적(55번)과 발자국(57번)을 가리는 포장 면 {s.High}");
            check(s.Twice == 0, $"{id} 같은 높이로 겹친 돌 {s.Twice}/{s.Spots}");
            check(s.Loud == 0, $"{id} 바탕보다 너무 밝거나 짙은 넓은 돌 {s.Loud}");
            check(s.Green == 0, $"{id} 탈출 표시와 헷갈릴 초록·빨강 {s.Green}");
            check(s.Flash == 0, $"{id} 탈출 지점 곁의 칠 {s.Flash}");
            check(s.Spots == 0 || s.Layers < s.Spots * 1.35f, $"{id} 포장의 겹 수 {(float)s.Layers / Math.Max(1, s.Spots):0.00}");
            Console.WriteLine($"포장 {id}: {string.Join(" ", s.Kinds.OrderBy(k => k))}, 세 가지 넘는 화면 {s.Rich}/{s.Views}, 겹 수 {(float)s.Layers / Math.Max(1, s.Spots):0.00}");
        }
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum(); var plan = map.Plan; var look = GroundTests.Look(map.Layout);
        var paint = new GroundPaint(plan, map.Layout, look);
        float Lum(Tint c) => c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;
        float pier = Lum(look.Pier);
        // 한 화면 (너비 36m, 깊이 24m)
        for (float x = -320f; x <= 320f; x += 40f)
            for (float z = -320f; z <= 320f; z += 40f)
            {
                var seen = new HashSet<GroundPaint.Pave>(); int on = 0, all = 0;
                for (float a = -18f; a <= 18f; a += 3f) for (float b = -12f; b <= 12f; b += 3f) { all++; if (paint.PaveAt(x + a, z + b, out var k)) { on++; seen.Add(k); } }
                sum.Kinds.UnionWith(seen);
                if (on < all * 0.5f) continue;
                sum.Views++; if (seen.Count >= 3) sum.Rich++;
            }
        var rng = new Random(59);
        for (int cx = -7; cx <= 7; cx++)
            for (int cz = -7; cz <= 7; cz++)
            {
                if ((cx + cz * 2) % 3 != 0) continue;
                var pen = new Flat(); float x0 = cx * 50f - 25f, z0 = cz * 50f - 25f;
                foreach (int _ in paint.Draw(pen, x0, z0, x0 + 50f, z0 + 50f)) { }
                // 2m 통에 나눠 담아 찍은 자리를 덮는 면만 본다
                var at = new Dictionary<int, List<int>>();
                for (int n = 0; n < pen.Faces.Count; n++)
                {
                    var f = pen.Faces[n];
                    float mx = (f.ax + f.bx + f.cx) / 3f, mz = (f.az + f.bz + f.cz) / 3f, size = Math.Abs((f.bx - f.ax) * (f.cz - f.az) - (f.cx - f.ax) * (f.bz - f.az)) * 0.5f;
                    if (paint.TopAt(mx, mz) == GroundPaint.Top.Paved)
                    {
                        if (f.y > ScarPaint.PavedY + 0.0001f && f.y < 0.08f && !plan.OnRoad(mx, mz, 3f)) sum.High++;   // 길가의 인도는 본디 더 높다
                        float l = Lum(f.c) / pier;
                        if (size > 0.3f && f.y < 0.0435f && (l < 0.55f || l > 1.35f)) sum.Loud++;
                        if (size > 0.05f && (f.c.G - Math.Max(f.c.R, f.c.B) > 0.16f || f.c.R - Math.Max(f.c.G, f.c.B) > 0.2f && f.c.G < f.c.R * 0.6f)) sum.Green++;
                        if (f.y > 0.0478f && f.y < 0.048f) foreach (var e in plan.Exits) if ((e.At.X - mx) * (e.At.X - mx) + (e.At.Z - mz) * (e.At.Z - mz) < GroundPaint.ExitClear * GroundPaint.ExitClear) { sum.Flash++; break; }
                    }
                    if (f.y > 0.0435f) continue;
                    for (int i = (int)((Math.Min(f.ax, Math.Min(f.bx, f.cx)) - x0 + 20f) / 2f); i <= (int)((Math.Max(f.ax, Math.Max(f.bx, f.cx)) - x0 + 20f) / 2f); i++)
                        for (int k = (int)((Math.Min(f.az, Math.Min(f.bz, f.cz)) - z0 + 20f) / 2f); k <= (int)((Math.Max(f.az, Math.Max(f.bz, f.cz)) - z0 + 20f) / 2f); k++)
                        { if (!at.TryGetValue(i * 100 + k, out var l)) at[i * 100 + k] = l = new List<int>(); l.Add(n); }
                }
                for (int t = 0; t < 1500; t++)
                {
                    float x = x0 + 50f * (float)rng.NextDouble(), z = z0 + 50f * (float)rng.NextDouble();
                    if (paint.TopAt(x, z) != GroundPaint.Top.Paved || !at.TryGetValue((int)((x - x0 + 20f) / 2f) * 100 + (int)((z - z0 + 20f) / 2f), out var l)) continue;
                    int n = 0;
                    foreach (int i in l) if (Covers(pen.Faces[i], x, z)) n++;
                    if (n == 0) continue;
                    sum.Spots++; sum.Layers += n; if (n > 1) sum.Twice++;
                }
            }
        return sum;
    }

    static bool Covers((float ax, float az, float bx, float bz, float cx, float cz, float y, Tint c) f, float x, float z)
    {
        float S(float ax, float az, float bx, float bz) => (bx - ax) * (z - az) - (bz - az) * (x - ax);
        float a = S(f.ax, f.az, f.bx, f.bz), b = S(f.bx, f.bz, f.cx, f.cz), c = S(f.cx, f.cz, f.ax, f.az);
        const float e = 1e-4f;
        return a > e && b > e && c > e || a < -e && b < -e && c < -e;
    }
}
