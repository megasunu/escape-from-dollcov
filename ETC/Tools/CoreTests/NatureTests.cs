using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>
/// 나무·덤불·바위 모양: 예전 나무보다 사람을 더 가리지 않는지, 면 수가 넘치지 않는지, 그물이 성한지.
/// NATURE=1 이면 지도마다 면 수의 전후를 적는다.
/// </summary>
static class NatureTests
{
    const float Cell = 0.02f;
    const int Grid = 220;   // 한 변 4.4 (나무 크기의 배)

    /// <summary>화면에 비친 넓이 (나무 크기의 제곱이 1). pitch 는 내려다보는 각도이고, low 보다 낮은 데만 재려면 그 높이를 준다.</summary>
    static float Cover(PlantMesh[] parts, float pitch, float low, float wide = 1f, float tall = 1f)
    {
        var hit = new bool[Grid * Grid];
        float c = MathF.Cos(pitch * PlantMesh.Rad), s = MathF.Sin(pitch * PlantMesh.Rad);
        (float x, float y) At(Vector3 v) => ((v.X * wide) / Cell + Grid * 0.5f, (v.Y * tall * c + v.Z * wide * s) / Cell + Grid * 0.3f);
        foreach (var m in parts)
            for (int i = 0; i < m.T.Count; i += 3)
            {
                Vector3 va = m.V[m.T[i]], vb = m.V[m.T[i + 1]], vc = m.V[m.T[i + 2]];
                var (ax, ay) = At(va); var (bx, by) = At(vb); var (cx, cy) = At(vc);
                float area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                if (MathF.Abs(area) < 1e-5f) continue;
                int x0 = Math.Max(0, (int)Math.Min(ax, Math.Min(bx, cx))), x1 = Math.Min(Grid - 1, (int)Math.Max(ax, Math.Max(bx, cx)) + 1);
                int y0 = Math.Max(0, (int)Math.Min(ay, Math.Min(by, cy))), y1 = Math.Min(Grid - 1, (int)Math.Max(ay, Math.Max(by, cy)) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        if (hit[y * Grid + x]) continue;
                        float u = ((bx - x) * (cy - y) - (by - y) * (cx - x)) / area, v = ((cx - x) * (ay - y) - (cy - y) * (ax - x)) / area, w = 1f - u - v;
                        if (u < 0f || v < 0f || w < 0f) continue;
                        if (low > 0f && (va.Y * u + vb.Y * v + vc.Y * w) * tall > low) continue;
                        hit[y * Grid + x] = true;
                    }
            }
        return hit.Count(h => h) * Cell * Cell;
    }

    // ── 예전 나무 (지우기 전의 RaidProps.BakeCrown 을 그대로 옮긴 것) ──

    static PlantMesh OldTree(bool conifer, int seed)
    {
        var rng = new Random(seed);
        float D(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var m = new PlantMesh();
        var col = Vector3.One * 0.5f;
        if (conifer)
        {
            float h0 = D(1.7f, 2.2f);
            int tiers = rng.Next(3, 5);
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (float)tiers, h = h0 * (0.42f - t * 0.08f), y = h0 * 0.22f + h0 * 0.62f * t;
                m.Limb(Vector3.UnitY * y, Vector3.UnitY * (y + h), 0.58f * (1f - t * 0.72f) * D(0.92f, 1.08f), 0f, 9, col, 0f, 0f);
            }
        }
        else
        {
            var mid = Vector3.UnitY * 1.12f;
            void Clump(Vector3 c, float w, float h) => m.Puff(c, new Vector3(w, h, w) * 0.5f, col, col, rng.Next(99999), 5, 9, 0.18f, 0f);
            Clump(mid, 0.95f, 0.72f);
            int n = rng.Next(4, 7);
            for (int i = 0; i < n; i++)
            {
                float a = (i * 360f / n + D(-25, 25)) * PlantMesh.Rad, r = D(0.3f, 0.45f), sz = D(0.5f, 0.72f);
                Clump(mid + new Vector3(MathF.Cos(a) * r, D(-0.22f, 0.25f), MathF.Sin(a) * r), sz, sz * D(0.7f, 0.85f));
            }
            Clump(mid + Vector3.UnitY * 0.34f, 0.6f, 0.48f);
        }
        m.Limb(Vector3.Zero, Vector3.UnitY * (conifer ? 0.8f : 0.95f), conifer ? 0.065f : 0.074f, 0.039f, 6, col, 0f, 0f);
        return m;
    }

    /// <summary>예전에 바늘잎나무가 나오던 몫.</summary>
    static float OldConifer(MapLayout z) => z == MapLayout.Woods ? 0.6f : z == MapLayout.Snow ? 0.88f : z == MapLayout.Residential || z == MapLayout.Downtown || z == MapLayout.Marsh ? 0.08f : 0.18f;
    /// <summary>예전 면 수: 뿔 3~4층(밑면까지 27면)과 줄기 18면, 공 6~8개(72면)와 줄기 18면.</summary>
    const float OldConiferFaces = 3.5f * 27f + 18f, OldBroadFaces = 7f * 72f + 18f;

    static PlantMesh TrunkOf(TreeShape s)
    {
        var m = new PlantMesh();
        foreach (var l in s.Trunk) m.Limb(l.A, l.B, l.R0, l.R1, l.Sides, s.Bark, 0f, 0f);
        return m;
    }

    public static void Run(Action<bool, string> check)
    {
        var kinds = (TreeKind[])Enum.GetValues(typeof(TreeKind));
        var shapes = kinds.ToDictionary(k => k, k => Enumerable.Range(0, TreeShapes.Variants).Select(v => TreeShapes.Make(k, v)).ToArray());
        var trunks = shapes.ToDictionary(p => p.Key, p => p.Value.Select(TrunkOf).ToArray());

        foreach (var k in kinds)
            foreach (var s in shapes[k])
            {
                check(Sound(s.Near) && Sound(s.Far), $"나무 {k}: 그물이 성하다");
                check(s.Near.Faces <= 820 && s.Far.Faces <= 260 && s.Far.Faces < s.Near.Faces, $"나무 {k}: 면 수 (가까이 {s.Near.Faces}, 멀리 {s.Far.Faces})");
                check(s.Near.V.Max(v => v.Y) < 2.45f, $"나무 {k}: 키 {s.Near.V.Max(v => v.Y):0.00}");
                // 충돌체(반지름 0.2m)가 선 자리에 줄기가 보인다
                check(s.Trunk.Any(l => new Vector2(l.A.X, l.A.Z).Length() < 0.08f && l.B.Y > 0.3f), $"나무 {k}: 밑동이 제자리에 있다");
            }
        check(TreeShapes.Make(TreeKind.Oak, 1).Near.V.SequenceEqual(shapes[TreeKind.Oak][1].Near.V), "같은 나무는 늘 같은 모양");

        // ── 가리는 넓이: 위에서 볼 때(게임 화면), 비스듬히 볼 때, 눈높이에서 사람 키까지 ──
        var views = new[] { (58f, 0f, "위에서"), (40f, 0f, "비스듬히"), (4f, 0.58f, "눈높이 사람 키") };
        var cover = new Dictionary<(TreeKind, int), float>();
        var old = new float[2, views.Length];
        for (int v = 0; v < views.Length; v++)
        {
            foreach (var k in kinds) cover[(k, v)] = Enumerable.Range(0, TreeShapes.Variants).Average(i => Cover(new[] { shapes[k][i].Near, trunks[k][i] }, views[v].Item1, views[v].Item2));
            for (int c = 0; c < 2; c++) old[c, v] = Enumerable.Range(0, 12).Average(i => Cover(new[] { OldTree(c == 1, 100 + i) }, views[v].Item1, views[v].Item2));
        }
        bool talk = Environment.GetEnvironmentVariable("NATURE") != null;
        if (talk) foreach (var k in kinds) Console.WriteLine($"  {k,-11} 가림 {string.Join(" ", views.Select((w, v) => $"{w.Item3} {cover[(k, v)]:0.00}"))}  면 {shapes[k].Average(s => s.Near.Faces):0} / {shapes[k].Average(s => s.Far.Faces):0} + 줄기 {shapes[k].Average(s => s.Trunk.Sum(l => l.Faces)):0}");
        foreach (MapLayout z in Enum.GetValues(typeof(MapLayout)))
            foreach (bool paved in new[] { false, true })
            {
                var mix = TreeShapes.Mix(z, paved);
                check(MathF.Abs(mix.Sum(x => x.share) - 1f) < 1e-3f, $"{z}: 나무 섞임의 합이 1");
                for (int v = 0; v < views.Length; v++)
                {
                    float was = old[1, v] * OldConifer(z) + old[0, v] * (1f - OldConifer(z)), now = mix.Sum(x => x.share * cover[(x.kind, v)]);
                    if (talk) Console.WriteLine($"  {z}{(paved ? "(포장)" : "")} {views[v].Item3}: {was:0.000} → {now:0.000}");
                    check(now <= was, $"{z}{(paved ? "(포장)" : "")}: {views[v].Item3} 나무가 예전보다 더 가리지 않는다 ({was:0.000} → {now:0.000})");
                }
            }

        foreach (BushKind k in Enum.GetValues(typeof(BushKind)))
            for (int v = 0; v < BushShapes.Variants; v++)
            {
                var b = BushShapes.Make(k, v);
                check(Sound(b) && b.Faces <= 240, $"덤불 {k}: 성하고 {b.Faces}면");
                check(b.V.Max(p => p.Y) <= (k == BushKind.Reed ? 0.85f : 0.72f) && b.V.Max(p => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z))) <= 0.72f, $"덤불 {k}: 크기");
            }
        for (int i = 0; i < 40; i++)
        {
            var r = RockShapes.Boulder(i, Vector3.One * 0.5f, Vector3.UnitY, i % 3 * 0.3f, i % 2 == 0);
            check(Sound(r) && r.Faces <= 240, $"바위 {i}: 성하고 {r.Faces}면");
            check(r.V.Max(p => p.Length()) < 0.68f && r.V.Max(p => p.Y) > 0.33f, $"바위 {i}: 충돌체와 크기가 맞는다 ({r.V.Max(p => p.Length()):0.00}, {r.V.Max(p => p.Y):0.00})");
        }

        // ── 지도마다 면 수 ──
        foreach (var map in MapDatabase.All)
        {
            var plan = map.Plan;
            if (plan == null) continue;
            var trees = plan.Trees();
            var faces = new float[trees.Count]; var far = new float[trees.Count]; var was = new float[trees.Count];
            for (int i = 0; i < trees.Count; i++)
            {
                var zone = plan.LayoutAt(trees[i].X, trees[i].Z, map.Layout);
                var s = new TreeShapes.Sown(trees[i].X, trees[i].Z, zone, plan.OnPaved(trees[i].X, trees[i].Z, 0f));
                float trunk = shapes[s.Kind][s.Variant].Trunk.Sum(l => l.Faces);
                faces[i] = shapes[s.Kind][s.Variant].Near.Faces + trunk; far[i] = shapes[s.Kind][s.Variant].Far.Faces + trunk;
                was[i] = OldConifer(zone) * OldConiferFaces + (1f - OldConifer(zone)) * OldBroadFaces;
            }
            // 주인공이 나무마다 그 곁에 섰을 때 화면에 드는 둘레(가까운 모양)와 안개 끝(130m)까지의 평균
            double seenWas = 0, seenNow = 0, allWas = 0, allNow = 0, most = 0;
            int steps = 0;
            for (int i = 0; i < trees.Count; i += 9, steps++)
            {
                double w = 0, n = 0;
                for (int j = 0; j < trees.Count; j++)
                {
                    float d = trees[i].To(trees[j]);
                    if (d < 32f) { w += was[j]; n += faces[j]; }
                    if (d < 130f) { allWas += was[j]; allNow += d < TreeShapes.NearRange ? faces[j] : far[j]; }
                }
                seenWas += w; seenNow += n; most = Math.Max(most, n);
            }
            steps = Math.Max(1, steps);
            if (talk) Console.WriteLine($"  {map.Id}: 나무 {trees.Count}그루, 모두 더한 면 {was.Sum():#,0} → {far.Sum():#,0}(멀리)·{faces.Sum():#,0}(모두 가까이) | 둘레 32m {seenWas / steps:#,0} → {seenNow / steps:#,0} (가장 많은 곳 {most:#,0}) | 130m 안 {allWas / steps:#,0} → {allNow / steps:#,0}");
            check(allNow <= allWas * 1.1, $"{map.Id}: 안개 안에서 그리는 나무 면이 예전과 비슷하다 ({allWas / steps:#,0} → {allNow / steps:#,0})");
            check(trees.Select(t => new TreeShapes.Sown(t.X, t.Z, plan.LayoutAt(t.X, t.Z, map.Layout), plan.OnPaved(t.X, t.Z, 0f)).Kind).Distinct().Count() >= 3, $"{map.Id}: 나무가 세 갈래를 넘는다");
        }
    }

    static bool Sound(PlantMesh m)
    {
        if (m.T.Count == 0 || m.T.Count % 3 != 0 || m.N.Count != m.V.Count || m.C.Count != m.V.Count || m.Sway.Count != m.V.Count || m.Tex.Count != m.V.Count) return false;
        foreach (int i in m.T) if (i < 0 || i >= m.V.Count) return false;
        for (int i = 0; i < m.V.Count; i++)
        {
            float a = m.V[i].Length(), n = m.N[i].Length(), c = m.C[i].X + m.C[i].Y + m.C[i].Z;
            if (float.IsNaN(a) || a > 4f || MathF.Abs(n - 1f) > 0.02f || float.IsNaN(c) || m.C[i].X < 0f || m.Sway[i] < 0f || m.Sway[i] > 1f) return false;
        }
        return true;
    }
}
