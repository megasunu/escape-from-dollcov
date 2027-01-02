using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>
/// 칸마다 나눠 짓는 바깥 바닥과 경계와 싸움의 흔적과 담이 꼭짓점 하나까지 그대로인지 지문 하나로 견준다.
/// 빠르게 고치는 작업이 모양을 바꾸지 않았는지 보는 검사다. 일부러 모양을 바꿨으면 실패 줄에 적힌 새 값으로 <see cref="Known"/> 만 고친다.
/// 건물 안의 바닥은 넣지 않는다.
/// </summary>
static class CellSealTests
{
    const ulong Known = 0x69812B17DF3B734EUL;

    /// <summary>그린 것을 차례대로 섞는 붓. 건물 안에 걸친 면은 뺀다.</summary>
    public sealed class SealPen : IGroundPen
    {
        readonly MapPlan m_Plan;
        readonly List<ulong> m_V = new List<ulong>();
        public ulong Sum = 14695981039346656037UL;
        /// <summary>plan 이 없으면 건물 안까지 모두 섞는다.</summary>
        public SealPen(MapPlan plan) { m_Plan = plan; }
        public void Clear() => m_V.Clear();
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex)
        {
            ulong h = 14695981039346656037UL;
            h = Blend(Blend(Blend(Blend(Blend(Blend(h, x), y), z), nx), ny), nz);
            h = Blend(Blend(Blend(Blend(h, c.R), c.G), c.B), tex);
            m_V.Add(m_Plan != null && m_Plan.Indoors(x, z, 0.3f) ? 0UL : h | 1UL);
            return m_V.Count - 1;
        }
        public void Face(GroundSurf s, int a, int b, int c)
        {
            if (m_V[a] == 0UL || m_V[b] == 0UL || m_V[c] == 0UL) return;
            unchecked { Sum = ((((Sum ^ (ulong)s) * 1099511628211UL ^ m_V[a]) * 1099511628211UL ^ m_V[b]) * 1099511628211UL ^ m_V[c]) * 1099511628211UL; }
        }
    }

    static ulong Blend(ulong h, float f) { unchecked { return (h ^ (uint)BitConverter.SingleToInt32Bits(f)) * 1099511628211UL; } }
    static ulong Blend(ulong h, ulong v) { unchecked { return (h ^ v) * 1099511628211UL; } }

    public static void Run(Action<bool, string> check)
    {
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var seals = new ulong[maps.Count];
        Parallel.For(0, maps.Count, i => seals[i] = Seal(maps[i], maps[i].Plan));
        ulong all = 14695981039346656037UL;
        foreach (ulong s in seals) all = Blend(all, s);
        check(all == Known, $"칸마다 짓는 바깥 바닥·흔적·담의 지문이 0x{all:X}UL (일부러 바꿨으면 CellSealTests.Known 을 이 값으로): {string.Join(", ", maps.Select((m, i) => $"{m.Id} {seals[i]:X}"))}");
    }

    /// <summary>지도 하나의 지문. outside 가 없으면 건물 안의 바닥까지 섞는다.</summary>
    public static ulong Seal(MapDefinition map, MapPlan outside)
    {
        var plan = map.Plan; var tints = GroundTests.Look(map.Layout);
        var paint = new GroundPaint(plan, map.Layout, tints);
        var rules = new ScarRules(plan, map.Layout, map.Id);
        var scars = new ScarPaint(plan, rules, tints, map.Layout == MapLayout.Snow);
        var pen = new SealPen(outside);
        for (int cx = 0; cx < 15; cx++)
            for (int cz = 0; cz < 15; cz++)
            {
                float x0 = (cx - 7.5f) * 50f, z0 = (cz - 7.5f) * 50f;
                pen.Clear();
                foreach (int _ in paint.Fringe(pen, x0, z0, x0 + 50f, z0 + 50f)) { }
                foreach (int _ in paint.Draw(pen, x0, z0, x0 + 50f, z0 + 50f)) { }
                foreach (int _ in scars.Draw(pen, GroundSurf.Dirt, x0, z0, x0 + 50f, z0 + 50f)) { }
            }
        ulong sum = pen.Sum;
        var walls = new YardWalls(plan, map.Layout, rules); var m = new LandMesh();
        foreach (var i in plan.Items)
        {
            if (i.Kind != PlanProp.GardenWall) continue;
            // 게임처럼 그릇 하나를 비워 가며 쓰고, 몸의 면 수를 적어 둔 것으로 잔손질을 그린다
            walls.Body(i, m.Clear()); sum = Pour(sum, m);
            walls.Trim(i, m.Clear()); sum = Pour(sum, m);
        }
        return sum;
    }

    static ulong Pour(ulong sum, LandMesh m)
    {
        for (int s = 0; s < LandMesh.Surfs; s++)
        {
            var p = m[(LandSurf)s];
            if (p == null) continue;
            sum = Blend(sum, (ulong)s);
            for (int v = 0; v < p.V.Count; v++)
            {
                sum = Blend(Blend(Blend(Blend(Blend(Blend(sum, p.V[v].X), p.V[v].Y), p.V[v].Z), p.N[v].X), p.N[v].Y), p.N[v].Z);
                sum = Blend(Blend(Blend(Blend(sum, p.C[v].R), p.C[v].G), p.C[v].B), p.Tex[v]);
            }
            foreach (int t in p.T) sum = Blend(sum, (ulong)t);
        }
        return sum;
    }
}
