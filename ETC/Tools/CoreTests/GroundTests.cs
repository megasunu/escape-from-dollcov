using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>길과 바닥의 꾸밈: 면 수와 만드는 시간, 높이(겹쳐 번쩍이지 않게), 제 칸을 벗어나지 않는지, 다시 만들어도 같은지, 지문이 그대로인지.</summary>
static class GroundTests
{
    sealed class Tally : IGroundPen
    {
        readonly List<(float x, float y, float z, float ny)>[] m_V = { new List<(float, float, float, float)>(), new List<(float, float, float, float)>(), new List<(float, float, float, float)>(), new List<(float, float, float, float)>(), new List<(float, float, float, float)>() };
        public int Faces, Verts, Turned, Bad, HighOut, HighIn, Far;
        public ulong Sum = 14695981039346656037UL;
        public float X0, Z0, X1, Z1;
        public MapPlan Plan;
        public readonly HashSet<GroundSurf> Surfs = new HashSet<GroundSurf>();
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex)
        {
            Verts++; Surfs.Add(s);
            if (float.IsNaN(x + y + z + nx + ny + nz + c.R + c.G + c.B) || c.R < 0f || c.R > 1f || tex < 0f || tex > 1f) Bad++;
            if (x < X0 - 9f || x > X1 + 9f || z < Z0 - 9f || z > Z1 + 9f) Far++;
            unchecked { Sum = (Sum ^ (uint)BitConverter.SingleToInt32Bits(x + y * 3f + z * 7f + c.R)) * 1099511628211UL; }
            m_V[(int)s].Add((x, y, z, ny));
            return m_V[(int)s].Count - 1;
        }
        public void Face(GroundSurf s, int ia, int ib, int ic)
        {
            Faces++;
            var l = m_V[(int)s]; var a = l[ia]; var b = l[ib]; var c = l[ic];
            if (a.y != b.y || b.y != c.y) return;   // 풀잎, 자갈, 들뜬 판
            double up = (double)(b.z - a.z) * (c.x - a.x) - (double)(b.x - a.x) * (c.z - a.z);
            if (up < -1e-6) Turned++;
            if (a.ny < 0.9f) return;
            bool inside = Plan.Indoors((a.x + b.x + c.x) / 3f, (a.z + b.z + c.z) / 3f, -0.2f);
            if (inside && a.y < 0.1f) HighIn++;
            if (a.y > (inside ? GroundPaint.IndoorTop : Math.Max(GroundPaint.OutdoorTop, GroundPaint.IndoorTop)) + 0.005f) HighOut++;
        }
    }

    /// <summary>검사용 바닥 색 (높이와 면 수에는 상관없다).</summary>
    public static GroundTints Look(MapLayout l)
    {
        var k = new GroundTints { Grass = new Tint(0.34f, 0.39f, 0.27f), Asphalt = new Tint(0.25f, 0.25f, 0.27f), Dirt = new Tint(0.45f, 0.37f, 0.27f), Concrete = new Tint(0.55f, 0.54f, 0.5f), Pier = new Tint(0.47f, 0.47f, 0.46f) };
        if (l == MapLayout.Residential) { k.Grass = new Tint(0.36f, 0.42f, 0.25f); k.Concrete = new Tint(0.6f, 0.56f, 0.5f); }
        if (l == MapLayout.Resort) { k.Grass = new Tint(0.31f, 0.41f, 0.24f); k.Concrete = new Tint(0.66f, 0.63f, 0.56f); k.Pier = new Tint(0.6f, 0.57f, 0.5f); }
        if (l == MapLayout.Downtown) { k.Asphalt = new Tint(0.23f, 0.23f, 0.25f); k.Concrete = new Tint(0.57f, 0.56f, 0.54f); k.Pier = new Tint(0.52f, 0.51f, 0.49f); }
        if (l == MapLayout.Snow) { k.Grass = new Tint(0.44f, 0.42f, 0.34f); k.Asphalt = new Tint(0.27f, 0.28f, 0.3f); k.Pier = new Tint(0.49f, 0.5f, 0.52f); }
        return k;
    }

    const float Cell = 50f;
    const int Cells = 15;

    sealed class Sum { public int Faces, Verts, Worst, Near, Turned, Bad, High, Low, Far, Meshes, Differ, Rooms; public float WorstX, WorstZ; public double Ms, WorstMs; public bool Same; public Dictionary<FloorKind, int> Kinds = new Dictionary<FloorKind, int>(); }

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            check(s.Same, id + " 바닥 꾸밈이 설계도를 바꾸지 않음 (지문)");
            check(s.Turned == 0, $"{id} 바닥 꾸밈의 뒤집힌 면 {s.Turned}");
            check(s.Bad == 0, $"{id} 바닥 꾸밈의 잘못된 값 {s.Bad}");
            check(s.High == 0 && s.Low == 0, $"{id} 바닥 꾸밈의 높이: 너무 높음 {s.High}, 바닥에 묻힘 {s.Low}");
            check(s.Far == 0, $"{id} 제 칸을 벗어난 꼭짓점 {s.Far}");
            check(s.Differ == 0, $"{id} 다시 만들면 달라지는 칸 {s.Differ}");
            check(s.Worst < 40000, $"{id} 한 칸의 바닥 면 {s.Worst}");
            check(s.Near < 200000, $"{id} 한눈에 그리는 바닥 면 {s.Near}");
            check(s.Kinds.Count >= 5, $"{id} 바닥재 갈래 {s.Kinds.Count}");
            Console.WriteLine($"바닥 꾸밈 {id}: 면 {s.Faces}, 꼭짓점 {s.Verts}, 한 칸 가장 많게 {s.Worst} ({s.WorstX:0}, {s.WorstZ:0}), 한눈에(52m) 가장 많게 {s.Near}, 그물 {s.Meshes}, {s.Ms:0}ms (한 칸 가장 길게 {s.WorstMs:0}ms), 방 {s.Rooms}: {string.Join(" ", s.Kinds.OrderByDescending(k => k.Value).Select(k => k.Key + ":" + k.Value))}");
        }
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum();
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        var paint = new GroundPaint(plan, map.Layout, Look(map.Layout));
        var faces = new int[Cells * Cells];
        var t = new Stopwatch();
        Tally Make(int cx, int cz)
        {
            float x0 = (cx - Cells * 0.5f) * Cell, z0 = (cz - Cells * 0.5f) * Cell;
            var pen = new Tally { X0 = x0, Z0 = z0, X1 = x0 + Cell, Z1 = z0 + Cell, Plan = plan };
            foreach (int _ in paint.Draw(pen, x0, z0, x0 + Cell, z0 + Cell)) { }
            foreach (int _ in paint.Fringe(pen, x0, z0, x0 + Cell, z0 + Cell)) { }   // 경계의 띠도 같은 한도 안에서 센다
            return pen;
        }
        for (int cx = 0; cx < Cells; cx++)
            for (int cz = 0; cz < Cells; cz++)
            {
                t.Restart();
                var p = Make(cx, cz);
                double ms = t.Elapsed.TotalMilliseconds;
                sum.Ms += ms; sum.WorstMs = Math.Max(sum.WorstMs, ms);
                faces[cx * Cells + cz] = p.Faces;
                sum.Faces += p.Faces; sum.Verts += p.Verts; sum.Turned += p.Turned; sum.Bad += p.Bad; sum.High += p.HighOut; sum.Low += p.HighIn; sum.Far += p.Far; sum.Meshes += p.Surfs.Count(s => s != GroundSurf.Grass);   // 띠는 이미 있는 땅 빛깔 그물에 담긴다
                if (p.Faces > sum.Worst) { sum.Worst = p.Faces; sum.WorstX = (cx + 0.5f - Cells * 0.5f) * Cell; sum.WorstZ = (cz + 0.5f - Cells * 0.5f) * Cell; }
                if ((cx + cz) % 9 == 0 && Make(cx, cz).Sum != p.Sum) sum.Differ++;
            }
        // 주인공 둘레 52m (NearOnly.Floor) 에 닿는 칸들의 합
        for (float x = -325f; x <= 325f; x += 25f)
            for (float z = -325f; z <= 325f; z += 25f)
            {
                int n = 0;
                for (int cx = 0; cx < Cells; cx++)
                    for (int cz = 0; cz < Cells; cz++)
                    {
                        float x0 = (cx - Cells * 0.5f) * Cell, z0 = (cz - Cells * 0.5f) * Cell;
                        float dx = Math.Max(0f, Math.Max(x0 - x, x - x0 - Cell)), dz = Math.Max(0f, Math.Max(z0 - z, z - z0 - Cell));
                        if (dx * dx + dz * dz < 52f * 52f) n += faces[cx * Cells + cz];
                    }
                sum.Near = Math.Max(sum.Near, n);
            }
        foreach (var b in plan.Buildings) foreach (var r in paint.RoomsOf(b)) { sum.Rooms++; sum.Kinds.TryGetValue(r.Kind, out int n); sum.Kinds[r.Kind] = n + 1; }
        sum.Same = MapPlan.Seal(plan.Save()) == seal;
        return sum;
    }
}
