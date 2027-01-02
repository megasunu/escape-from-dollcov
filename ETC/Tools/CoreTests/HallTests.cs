using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>넓은 공공 건물의 꾸밈: 전시품이 예전 물건의 둘레 안에 들고 막는 자리에 늘 무언가 보이는지, 잇달아 같은 모습이 없는지, 벽과 바닥이 높이를 지키는지.</summary>
static class HallTests
{
    /// <summary>바닥의 평평한 면 가운데 가장 높은 것과 면의 수.</summary>
    sealed class Flat : IGroundPen
    {
        readonly Dictionary<GroundSurf, List<(float x, float y, float z, Tint c)>> m_V = new Dictionary<GroundSurf, List<(float, float, float, Tint)>>();
        public PlanBuilding Of;
        public int Faces;
        public float Top;
        public readonly HashSet<int> Colors = new HashSet<int>();
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex)
        {
            if (!m_V.TryGetValue(s, out var l)) m_V[s] = l = new List<(float, float, float, Tint)>();
            l.Add((x, y, z, c));
            return l.Count - 1;
        }
        public void Face(GroundSurf s, int a, int b, int c)
        {
            var l = m_V[s]; var p = l[a]; var q = l[b]; var r = l[c];
            float x = (p.x + q.x + r.x) / 3f, z = (p.z + q.z + r.z) / 3f;
            if (x < Of.X0 || x > Of.X1 || z < Of.Z0 || z > Of.Z1) return;
            Faces++;
            if (p.y != q.y || q.y != r.y) return;
            Top = Math.Max(Top, p.y);
            Colors.Add((int)(p.c.R * 12f) * 400 + (int)(p.c.G * 12f) * 20 + (int)(p.c.B * 12f));
        }
    }

    sealed class Wall : ILiningPen
    {
        public int Faces; public float Out;
        public void Turn(float side) { }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex) { Faces += 2; Out = Math.Max(Out, Math.Max(Math.Max(a.O, b.O), Math.Max(c.O, d.O))); }
    }

    public static void Run(Action<bool, string> check)
    {
        foreach (var kind in new[] { PlanProp.Statue, PlanProp.Capsule, PlanProp.Aquarium, PlanProp.Mannequin })
        {
            var (w, h, d) = PlanItem.SizeOf(kind);
            int most = 0;
            for (int v = 0; v < HallForms.Kinds(kind); v++)
            {
                var g = new FurnitureGauge();
                check(new HallForms(g).Exhibit(kind, v), $"전시품 {kind} {v} 없음");
                float x = 0f, z = 0f, lo = 9f, hi = 0f;
                foreach (var t in g.Tris) for (int k = 0; k < 9; k += 3) { x = Math.Max(x, Math.Abs(t.P[k])); z = Math.Max(z, Math.Abs(t.P[k + 2])); lo = Math.Min(lo, t.P[k + 1]); hi = Math.Max(hi, t.P[k + 1]); }
                check(x < w * 0.5f + 0.2f && z < d * 0.5f + 0.2f, $"전시품 {kind} {v} 이 막힌 자리를 벗어남 ({x:0.00}, {z:0.00})");
                check(lo > -0.05f && lo < 0.1f && hi < h + 0.35f, $"전시품 {kind} {v} 의 높이 {lo:0.00}~{hi:0.00}");
                // 총알을 막는 꼭대기까지 무언가 보여야 한다 (석상의 막힌 자리는 2m 까지다)
                float stop = kind == PlanProp.Statue ? 2f : h;
                check(hi > stop - 0.16f, $"전시품 {kind} {v} 위의 허공이 막힘 ({hi:0.00} < {stop})");
                check(g.Stuffs.Count == 1, $"전시품 {kind} {v} 의 겉면 {g.Stuffs.Count}");
                most = Math.Max(most, g.Tris.Count);
            }
            check(most < 2200, $"전시품 {kind} 의 면 {most}");
            Console.WriteLine($"전시품 {kind}: {HallForms.Kinds(kind)}가지, 면 최대 {most}");
        }
        foreach (PlanProp kind in Enum.GetValues(typeof(PlanProp)))
            for (int v = 0; v < 5; v++)
            {
                var g = new FurnitureGauge();
                if (!new HallForms(g).Topper(kind, HallTheme.Store, v)) continue;
                var (w, h, d) = PlanItem.SizeOf(kind);
                float x = 0f, z = 0f, hi = 0f;
                foreach (var t in g.Tris) for (int k = 0; k < 9; k += 3) { x = Math.Max(x, Math.Abs(t.P[k])); z = Math.Max(z, Math.Abs(t.P[k + 2])); hi = Math.Max(hi, t.P[k + 1]); }
                check(x < w * 0.5f + 0.1f && z < d * 0.5f + 0.1f && hi < h + 0.55f, $"{kind} 위에 얹은 것 {v} 이 가구를 벗어남 ({x:0.00}, {hi:0.00}, {z:0.00})");
            }

        var found = new List<string>();
        foreach (var map in MapDatabase.All.Where(m => m.Plan != null).ToList())
        {
            var plan = map.Plan;
            var halls = plan.Buildings.Where(b => HallShow.Of(b) != HallTheme.None).ToList();
            if (halls.Count == 0) continue;
            string seal = MapPlan.Seal(plan.Save());
            var pieces = HallShow.Pieces(plan);
            foreach (var b in halls)
            {
                string id = map.Id + " " + b.Name;
                found.Add(b.Name);
                var theme = HallShow.Of(b);
                if (HallShow.Shows(theme))
                    foreach (var group in pieces.Where(p => p.theme == theme && HallForms.Kinds(p.item.Kind) > 0).GroupBy(p => p.item.Kind))
                    {
                        var looks = group.Select(p => HallForms.Pick(p.item.Kind, p.theme, p.turn)).ToList();
                        check(looks.Distinct().Count() == Math.Min(looks.Count, HallForms.Kinds(group.Key)), $"{id} 의 {group.Key} {looks.Count}개가 {looks.Distinct().Count()}가지뿐");
                    }
                var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
                var main = HallShow.Main(ground.RoomsOf(b));
                check(main.Area > 200f, $"{id} 의 방이 좁음 {main.Area}");
                var flat = new Flat { Of = b };
                for (float x = (float)Math.Floor(b.X0 / 50f) * 50f; x < b.X1; x += 50f) for (float z = (float)Math.Floor(b.Z0 / 50f) * 50f; z < b.Z1; z += 50f) foreach (int _ in ground.Draw(flat, x, z, x + 50f, z + 50f)) { }
                check(flat.Top < InnerLight.FloorY - 0.005f, $"{id} 의 바닥이 빛 자국을 덮음 {flat.Top}");
                check(flat.Colors.Count >= 6, $"{id} 바닥의 빛깔 {flat.Colors.Count}");
                var inner = new InnerWalls(plan, b, ground, InnerWallTests.Look(b.Look), plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout));
                var paint = new InnerWallPaint(inner);
                var told = paint.Count;
                var wall = new Wall();
                foreach (var p in inner.Pieces) paint.Draw(p, wall);
                int hung = new[] { "깃발", "큰 그림", "빈 틀", "벽감", "안내판" }.Count(told.ContainsKey);
                check(hung >= 3, $"{id} 벽에 새로 둔 것이 {hung}가지뿐");
                check(wall.Out < 0.7f, $"{id} 벽에서 튀어나온 정도 {wall.Out}");
                Console.WriteLine($"넓은 방 {id} ({(b.X0 + b.X1) * 0.5f:0}, {(b.Z0 + b.Z1) * 0.5f:0}): 바닥 면 {flat.Faces}, 벽 면 {wall.Faces}, 벽에 둔 것 {string.Join(" ", told.Where(p => "깃발 큰 그림 빈 틀 벽감 안내판".Contains(p.Key)).Select(p => p.Key + " " + p.Value))}");
            }
            check(MapPlan.Seal(plan.Save()) == seal, map.Id + " 넓은 방의 꾸밈이 설계도를 바꾸지 않음 (지문)");
        }
        foreach (var n in HallShow.Names) check(found.Count(f => f == n) == 1, $"넓은 방 {n} 이 {found.Count(f => f == n)}곳");
    }
}
