using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dollcov.Core.Nature;

/// <summary>
/// 잎 무리 (58번): 면 수가 그전의 1.5배를 넘지 않는지, 윤곽이 공이나 상자처럼 꽉 차지 않는지, 겹쳐 칠하는 몫, 위는 밝고 속은 어두운지.
/// FOLIAGE=1 이면 갈래마다 잰 값을 적는다.
/// </summary>
static class FoliageTests
{
    /// <summary>잎 모양을 바꾸기 전의 면 수: 가까운 모양과 먼 모양 (모양 다섯, 줄기 빼고).</summary>
    static readonly Dictionary<TreeKind, (int near, int far)[]> s_Was = new Dictionary<TreeKind, (int, int)[]>
    {
        [TreeKind.Spruce] = new[] { (168, 44), (232, 52), (196, 52), (168, 44), (232, 52) },
        [TreeKind.SnowSpruce] = new[] { (196, 52), (168, 44), (232, 52), (196, 52), (168, 44) },
        [TreeKind.Pine] = new[] { (466, 126), (558, 150), (466, 126), (558, 150), (466, 126) },
        [TreeKind.DeadSpruce] = new[] { (352, 30), (289, 36), (316, 24), (289, 24), (298, 42) },
        [TreeKind.Oak] = new[] { (456, 96), (634, 144), (566, 120), (524, 120), (634, 144) },
        [TreeKind.Birch] = new[] { (738, 234), (492, 156), (492, 156), (738, 234), (492, 156) },
        [TreeKind.Maple] = new[] { (634, 144), (524, 120), (634, 144), (456, 96), (566, 120) },
        [TreeKind.Willow] = new[] { (548, 168), (700, 216), (548, 168), (700, 216), (548, 168) },
        [TreeKind.Stilt] = new[] { (426, 102), (530, 126), (426, 102), (426, 102), (530, 126) },
        [TreeKind.TrimRound] = Enumerable.Repeat((364, 56), 5).ToArray(),
        [TreeKind.TrimEgg] = Enumerable.Repeat((364, 56), 5).ToArray(),
        [TreeKind.TrimBox] = Enumerable.Repeat((424, 48), 5).ToArray(),
        [TreeKind.Poplar] = Enumerable.Repeat((488, 120), 5).ToArray(),
        [TreeKind.Bare] = new[] { (276, 144), (230, 120), (276, 144), (230, 120), (230, 120) },
        [TreeKind.Scrub] = new[] { (608, 216), (456, 162), (608, 216), (608, 216), (456, 162) },
    };

    /// <summary>게임 화면처럼 58도로 내려다본 그림: 칠해진 칸, 칸마다 겹친 횟수의 합, 윤곽을 감싼 볼록한 테두리의 넓이.</summary>
    static (float cover, float drawn, float hull) Look(PlantMesh m)
    {
        const float Cell = 0.02f; const int Grid = 200;
        float c = MathF.Cos(58f * PlantMesh.Rad), s = MathF.Sin(58f * PlantMesh.Rad);
        var at = m.V.Select(v => new Vector2(v.X / Cell + Grid / 2, (v.Y * c + v.Z * s) / Cell + Grid * 0.3f)).ToArray();
        var hit = new bool[Grid * Grid]; int drawn = 0;
        for (int i = 0; i < m.T.Count; i += 3)
        {
            Vector2 p = at[m.T[i]], q = at[m.T[i + 1]], r = at[m.T[i + 2]];
            float area = (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X);
            if (area > -1e-4f) continue;   // 등진 면은 그리지 않는다
            for (int y = Math.Max(0, (int)Math.Min(p.Y, Math.Min(q.Y, r.Y))); y <= Math.Min(Grid - 1, (int)Math.Max(p.Y, Math.Max(q.Y, r.Y)) + 1); y++)
                for (int x = Math.Max(0, (int)Math.Min(p.X, Math.Min(q.X, r.X))); x <= Math.Min(Grid - 1, (int)Math.Max(p.X, Math.Max(q.X, r.X)) + 1); x++)
                {
                    float u = ((q.X - x) * (r.Y - y) - (q.Y - y) * (r.X - x)) / area, v = ((r.X - x) * (p.Y - y) - (r.Y - y) * (p.X - x)) / area;
                    if (u < 0f || v < 0f || u + v > 1f) continue;
                    drawn++; hit[y * Grid + x] = true;
                }
        }
        // 볼록한 테두리
        var l = at.OrderBy(a => a.X).ThenBy(a => a.Y).ToList(); var h = new List<Vector2>();
        foreach (var side in new[] { l, Enumerable.Reverse(l).ToList() })
        {
            int b = h.Count;
            foreach (var a in side)
            {
                while (h.Count >= b + 2 && (h[h.Count - 1].X - h[h.Count - 2].X) * (a.Y - h[h.Count - 2].Y) - (h[h.Count - 1].Y - h[h.Count - 2].Y) * (a.X - h[h.Count - 2].X) <= 0f) h.RemoveAt(h.Count - 1);
                h.Add(a);
            }
            h.RemoveAt(h.Count - 1);
        }
        float hull = 0f;
        for (int i = 0; i < h.Count; i++) { var a = h[i]; var b = h[(i + 1) % h.Count]; hull += a.X * b.Y - a.Y * b.X; }
        return (hit.Count(x => x), drawn, MathF.Abs(hull) * 0.5f);
    }

    static float Bright(Vector3 c) => c.X * 0.3f + c.Y * 0.59f + c.Z * 0.11f;

    public static void Run(Action<bool, string> check)
    {
        bool talk = Environment.GetEnvironmentVariable("FOLIAGE") != null;
        var leafy = new[] { TreeKind.Oak, TreeKind.Maple, TreeKind.Birch, TreeKind.Pine, TreeKind.Stilt, TreeKind.TrimRound, TreeKind.TrimEgg, TreeKind.TrimBox, TreeKind.Poplar, TreeKind.Scrub, TreeKind.Willow };
        foreach (TreeKind k in Enum.GetValues(typeof(TreeKind)))
        {
            float fill = 0f, over = 0f, top = 0f, low = 0f;
            for (int v = 0; v < TreeShapes.Variants; v++)
            {
                var s = TreeShapes.Make(k, v);
                var was = s_Was[k][v];
                check(s.Near.Faces <= was.near * 1.5f && s.Far.Faces <= was.far * 1.5f + 0.5f, $"나무 {k} {v}: 면이 그전의 1.5배를 넘지 않는다 (가까이 {was.near} → {s.Near.Faces}, 멀리 {was.far} → {s.Far.Faces})");
                if (Array.IndexOf(leafy, k) < 0) continue;
                var (cover, drawn, hull) = Look(s.Near);
                fill += cover / hull / TreeShapes.Variants; over += drawn / cover / TreeShapes.Variants;
                // 잎만 골라 (흔들리는 것) 높이로 나눈다
                var leaves = Enumerable.Range(0, s.Near.V.Count).Where(i => s.Near.Sway[i] > 0.29f).OrderBy(i => s.Near.V[i].Y).ToArray();
                int third = leaves.Length / 3;
                low += leaves.Take(third).Average(i => Bright(s.Near.C[i])); top += leaves.Skip(leaves.Length - third).Average(i => Bright(s.Near.C[i]));
                check(s.Near.Sway.Max() >= 0.3f, $"나무 {k} {v}: 잎이 바람에 흔들린다");
            }
            if (Array.IndexOf(leafy, k) < 0) continue;
            if (talk) Console.WriteLine($"  {k,-10} 윤곽을 채운 몫 {fill:0.00}  겹쳐 칠함 {over:0.00}  밝기 위/아래 {top / low:0.00}");
            check(fill < 0.86f, $"나무 {k}: 윤곽이 들쑥날쑥하다 (채운 몫 {fill:0.00})");
            check(over < 3.2f, $"나무 {k}: 겹쳐 칠하는 몫 {over:0.00}");
            check(top > low * 1.12f, $"나무 {k}: 위가 아래보다 밝다 ({top / low:0.00}배)");
        }
        for (int v = 0; v < BushShapes.Variants; v++)
        {
            var h = BushShapes.Hedge(v);
            check(h.Faces <= 396, $"생울타리 {v}: {h.Faces}면 (그전 264)");
            check(h.V.Max(p => MathF.Abs(p.X)) < BushShapes.HedgeLong * 0.5f + 0.3f && h.V.Max(p => MathF.Abs(p.Z)) < BushShapes.HedgeThick * 0.5f + 0.3f && h.V.Max(p => p.Y) < BushShapes.HedgeTall + 0.2f, $"생울타리 {v}: 충돌 상자에 맞는다");
            check(h.T.All(i => i >= 0 && i < h.V.Count) && h.V.All(p => !float.IsNaN(p.X + p.Y + p.Z)), $"생울타리 {v}: 그물이 성하다");
        }
    }
}
