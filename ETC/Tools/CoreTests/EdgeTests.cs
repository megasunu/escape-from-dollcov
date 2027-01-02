using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>땅과 땅의 경계: 풀 띠가 모든 지도에 있고, 선이 곧지도 톱니 같지도 않고, 흔적과 발자국보다 낮고, 벽이나 물을 덮지 않고, 칸이 나뉘어도 이어지는지.</summary>
static class EdgeTests
{
    /// <summary>풀 띠의 꼭짓점과 면.</summary>
    sealed class Band : IGroundPen
    {
        public readonly List<(float x, float y, float z)> V = new List<(float, float, float)>();
        public int Faces, Turned, Bad, Other; public float Top; public double Sum;
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex)
        {
            if (s != GroundSurf.Grass) Other++;
            if (float.IsNaN(x + y + z + c.R + c.G + c.B) || tex < 0f || tex > 1f) Bad++;
            Top = Math.Max(Top, y); Sum += x * 3.1 + y * 7.7 + z * 1.3 + c.R; V.Add((x, y, z));
            return V.Count - 1;
        }
        public void Face(GroundSurf s, int a, int b, int c)
        {
            Faces++;
            var p = V[a]; var q = V[b]; var r = V[c];
            if ((double)(q.z - p.z) * (r.x - p.x) - (double)(q.x - p.x) * (r.z - p.z) < -1e-3) Turned++;
        }
    }

    sealed class Sum { public int Faces, Turned, Bad, Other, Buried, Lines, Flat, Saw, Worst, Differ, Seams, Torn, Tails, Mouths, Elbows, Off; public float Top; public bool Same; }

    public static void Run(Action<bool, string> check)
    {
        check(GroundPaint.FringeTop + GroundPaint.Gap < ScarPaint.BareY && GroundPaint.FringeTop < ScarPaint.PavedY, "경계의 띠가 싸움의 흔적보다 낮음");
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var sums = new Sum[maps.Count];
        Parallel.For(0, maps.Count, i => sums[i] = Walk(maps[i]));
        int tails = 0, mouths = 0, elbows = 0;
        for (int i = 0; i < maps.Count; i++)
        {
            string id = maps[i].Id; var s = sums[i];
            check(s.Same, id + " 경계가 설계도를 바꾸지 않음 (지문)");
            check(s.Faces > 300, $"{id} 경계의 띠 면 {s.Faces}");
            check(s.Other == 0, $"{id} 경계의 띠가 땅 빛깔 그물에만 담김 {s.Other}");
            check(s.Turned == 0 && s.Bad == 0, $"{id} 경계의 뒤집힌 면 {s.Turned}, 잘못된 값 {s.Bad}");
            check(s.Top <= GroundPaint.FringeTop + 1e-5f, $"{id} 경계의 띠 높이 {s.Top:0.0000}");
            check(s.Buried == 0, $"{id} 건물이나 물을 덮은 띠 {s.Buried}");
            check(s.Lines > 0 && s.Flat == 0, $"{id} 자로 그은 듯 곧은 경계 {s.Flat}/{s.Lines}");
            check(s.Saw < s.Lines * 0.02f, $"{id} 톱니처럼 같은 폭으로 오가는 경계 {s.Saw}/{s.Lines}");
            check(s.Differ == 0, $"{id} 다시 만들면 달라지는 경계 {s.Differ}");
            check(s.Torn == 0, $"{id} 칸이 나뉘는 곳에서 끊긴 경계 {s.Torn}/{s.Seams}");
            check(s.Off == 0, $"{id} 길과 포장이 없는 데 놓인 길 끝·어귀·모퉁이 {s.Off}");
            tails += s.Tails; mouths += s.Mouths; elbows += s.Elbows;
            Console.WriteLine($"경계 {id}: 띠 {s.Faces}면, 한 칸 가장 많게 {s.Worst}, 길 끝 {s.Tails}, 흙 어귀 {s.Mouths}, 둥근 모퉁이 {s.Elbows}");
        }
        check(tails > 0 && mouths > 0 && elbows > 0, $"길 끝 {tails}, 어귀 {mouths}, 모퉁이 {elbows}");
        int town = maps.FindIndex(m => m.Id == "downtown");
        check(town >= 0 && sums[town].Elbows >= 2, "도심지 사거리의 둥근 보도 모퉁이");
    }

    static Sum Walk(MapDefinition map)
    {
        var sum = new Sum(); var plan = map.Plan; string seal = MapPlan.Seal(plan.Save());
        var paint = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
        Band Lay(float x0, float z0, float size) { var b = new Band(); foreach (int _ in paint.Fringe(b, x0, z0, x0 + size, z0 + size)) { } return b; }
        const int Cells = 15; const float Cell = 50f;
        for (int cx = 0; cx < Cells; cx++)
            for (int cz = 0; cz < Cells; cz++)
            {
                float x0 = (cx - Cells * 0.5f) * Cell, z0 = (cz - Cells * 0.5f) * Cell;
                var b = Lay(x0, z0, Cell);
                sum.Faces += b.Faces; sum.Turned += b.Turned; sum.Bad += b.Bad; sum.Other += b.Other; sum.Top = Math.Max(sum.Top, b.Top); sum.Worst = Math.Max(sum.Worst, b.Faces);
                foreach (var v in b.V) if (v.y > 0.02f && (plan.Indoors(v.x, v.z, -0.3f) || plan.InWater(v.x, v.z, -0.5f))) sum.Buried++;
                if ((cx + cz) % 7 == 0)
                {
                    if (Lay(x0, z0, Cell).Sum != b.Sum) sum.Differ++;
                    // 넷으로 나눠 그려도 면의 수가 같아야 칸이 만나는 곳에 빈틈도 겹침도 없다
                    int parts = 0; for (int q = 0; q < 4; q++) parts += Lay(x0 + q % 2 * 25f, z0 + q / 2 * 25f, 25f).Faces;
                    sum.Seams++; if (parts != b.Faces) sum.Torn++;
                }
            }
        // 포장의 변마다 파고든 깊이를 재어 선의 모양을 본다
        for (int n = 0; n < plan.Paved.Count + plan.Roads.Count; n++)
            for (int side = 0; side < 4; side++)
            {
                var deep = paint.Bites(n, side);
                if (deep.Count < 24) continue;
                sum.Lines++;
                float lo = deep.Min(), hi = deep.Max(); int turns = 0;
                if (hi - lo < 0.06f) sum.Flat++;
                for (int i = 2; i < deep.Count; i++) if ((deep[i] - deep[i - 1]) * (deep[i - 1] - deep[i - 2]) < 0f) turns++;
                if (turns > deep.Count * 0.8f) sum.Saw++;
            }
        sum.Tails = paint.TailCount; sum.Mouths = paint.MouthCount; sum.Elbows = paint.ElbowCount;
        for (int i = 0; i < sum.Tails; i++) { var p = paint.TailAt(i); if (!plan.OnRoad(p.x, p.z, 0.3f)) sum.Off++; }
        for (int i = 0; i < sum.Mouths; i++) { var p = paint.MouthAt(i); if (!plan.OnRoad(p.x, p.z, 0.3f)) sum.Off++; }
        for (int i = 0; i < sum.Elbows; i++) { var p = paint.ElbowAt(i); if (!plan.OnRoad(p.x, p.z, 0.3f)) sum.Off++; }
        sum.Same = MapPlan.Seal(plan.Save()) == seal;
        return sum;
    }
}
