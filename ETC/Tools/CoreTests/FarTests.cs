using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;

/// <summary>멀리서 보는 간단한 모습(윤곽은 그대로, 면은 적게)과, 바닥 꾸밈끼리 같은 높이로 겹쳐 번쩍이지 않는지 (40번).</summary>
static class FarTests
{
    public static void Run(Action<bool, string> check)
    {
        check(FarDetail.Lost(0.008f, 0.3f, 0.004f) && FarDetail.Lost(0.05f, 0.05f, 0.05f) && !FarDetail.Lost(0.045f, 1.9f, 0.045f) && !FarDetail.Lost(0.5f, 0.3f, 0.01f), "먼 모습: 책등의 금은 빼고 기둥과 판은 남김");
        check(FarDetail.Sides(18, 0.55f) == 12 && FarDetail.Sides(5, 0.3f) == 5 && FarDetail.Sides(12, 0.05f) == 4, "먼 모습: 모의 수");

        long near = 0, far = 0;
        foreach (PlanProp kind in Enum.GetValues(typeof(PlanProp)))
            for (int form = 0; form < 3; form++)
                for (int worn = 0; worn < 2; worn++)
                {
                    var look = new FurnitureLook(form, 1, worn == 1, 5 + form * 7);
                    FurnitureGauge a = new FurnitureGauge(), b = new FurnitureGauge();
                    if (!new FurnitureForms(a).Body(kind, look)) continue;
                    new FurnitureForms(new FarPen(b)).Body(kind, look);
                    near += a.Tris.Count; far += b.Tris.Count;
                    string id = $"먼 모습 {kind} [{form}{(worn == 1 ? " 낡음" : "")}]";
                    check(b.Tris.Count > 0 && b.Tris.Count <= a.Tris.Count, $"{id}: 면 {a.Tris.Count} → {b.Tris.Count}");
                    // 텔레비전은 가는 안테나가 빠진다
                    var (ax, ay, az, _) = a.Reach(); var (bx, by, bz, _) = b.Reach();
                    check(Math.Abs(ax - bx) < 0.09f && Math.Abs(ay - by) < (kind == PlanProp.Television ? 0.35f : 0.09f) && Math.Abs(az - bz) < 0.09f, $"{id}: 윤곽이 {bx - ax:0.00}, {by - ay:0.00}, {bz - az:0.00} 달라짐");
                }
        check(far < near * 0.68f, $"먼 모습: 가구 면 {near} → {far}");
        Console.WriteLine($"먼 모습: 가구 면 {near} → {far}");
    }

    sealed class Flats : IGroundPen
    {
        public struct Tri { public float Ax, Az, Bx, Bz, Cx, Cz, Y; public Tint C; }
        readonly List<(float x, float y, float z, Tint c)>[] m_V = Enumerable.Range(0, 4).Select(_ => new List<(float, float, float, Tint)>()).ToArray();
        public readonly Dictionary<(int, int), List<Tri>> Bins = new Dictionary<(int, int), List<Tri>>();
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex) { m_V[(int)s].Add((x, y, z, c)); return m_V[(int)s].Count - 1; }
        public void Face(GroundSurf s, int ia, int ib, int ic)
        {
            var l = m_V[(int)s]; var a = l[ia]; var b = l[ib]; var c = l[ic];
            if (a.y != b.y || b.y != c.y) return;
            var t = new Tri { Ax = a.x, Az = a.z, Bx = b.x, Bz = b.z, Cx = c.x, Cz = c.z, Y = a.y, C = a.c };
            for (int x = (int)Math.Floor(Math.Min(a.x, Math.Min(b.x, c.x))); x <= Math.Max(a.x, Math.Max(b.x, c.x)); x++)
                for (int z = (int)Math.Floor(Math.Min(a.z, Math.Min(b.z, c.z))); z <= Math.Max(a.z, Math.Max(b.z, c.z)); z++)
                {
                    if (!Bins.TryGetValue((x, z), out var bin)) Bins[(x, z)] = bin = new List<Tri>();
                    bin.Add(t);
                }
        }
    }

    /// <summary>지도의 칸을 골라 바닥을 촘촘히 찍어, 맨 위 두 면의 높이가 Gap 보다 가까우면서 색이 다른 점을 센다.</summary>
    public static void Ground(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var bad = new int[maps.Count]; var all = new int[maps.Count]; var where = new string[maps.Count];
        Parallel.For(0, maps.Count, i =>
        {
            var paint = new GroundPaint(maps[i].Plan, maps[i].Layout, GroundTests.Look(maps[i].Layout));
            for (int cell = 0; cell < 225; cell += 4)
            {
                float x0 = (cell / 15 - 7.5f) * 50f, z0 = (cell % 15 - 7.5f) * 50f;
                var pen = new Flats();
                foreach (int _ in paint.Draw(pen, x0, z0, x0 + 50f, z0 + 50f)) { }
                foreach (var kv in pen.Bins)
                    for (int k = 0; k < 9; k++)
                    {
                        float x = kv.Key.Item1 + (k % 3 + 0.37f) / 3f, z = kv.Key.Item2 + (k / 3 + 0.41f) / 3f, top = -1f, next = -1f;
                        Tint ct = default, cn = default;
                        foreach (var t in kv.Value)
                        {
                            float d0 = (t.Bx - t.Ax) * (z - t.Az) - (t.Bz - t.Az) * (x - t.Ax), d1 = (t.Cx - t.Bx) * (z - t.Bz) - (t.Cz - t.Bz) * (x - t.Bx), d2 = (t.Ax - t.Cx) * (z - t.Cz) - (t.Az - t.Cz) * (x - t.Cx);
                            if (!(d0 <= 0f && d1 <= 0f && d2 <= 0f || d0 >= 0f && d1 >= 0f && d2 >= 0f)) continue;
                            if (t.Y > top) { next = top; cn = ct; top = t.Y; ct = t.C; } else if (t.Y > next) { next = t.Y; cn = t.C; }
                        }
                        if (next < 0f) continue;
                        all[i]++;
                        if (top - next >= GroundPaint.Gap - 1e-5f || Math.Abs(ct.R - cn.R) + Math.Abs(ct.G - cn.G) + Math.Abs(ct.B - cn.B) < 0.06f) continue;
                        bad[i]++; where[i] = $"({x:0.0}, {z:0.0}) {next:0.0000}~{top:0.0000}";
                    }
            }
        });
        for (int i = 0; i < maps.Count; i++)
        {
            // 설계도에서 같은 쪽으로 포개진 흙길처럼 몇 군데는 남는다 (고치기 전에는 0.4~2.8% 였다)
            check(bad[i] < all[i] * 0.003f, $"{maps[i].Id} 바닥 꾸밈끼리 같은 높이로 겹침 {bad[i]}/{all[i]}, 예 {where[i]}");
            Console.WriteLine($"바닥의 겹침 {maps[i].Id}: {bad[i]}/{all[i]} {where[i]}");
        }
    }
}
