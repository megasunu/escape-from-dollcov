using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dollcov.Core.Nature;

/// <summary>
/// 먼 나무 (63번): 한 그루의 면이 110 을 넘지 않는지, 눈높이에서 본 윤곽과 밝기가 가까운 모양에서 얼마나 벗어나는지.
/// FARTREE=1 이면 갈래마다 잰 값을 적는다.
/// </summary>
static class FarTreeTests
{
    const float Cell = 0.04f; const int Wide = 50, Tall = 70, Views = 6;
    const int MostFaces = 110;

    /// <summary>눈높이에서 옆으로 본 그림: 칸마다 맨 앞 면의 밝기 (빈 칸은 음수).</summary>
    static float[] Look(PlantMesh m, float yaw)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
        var at = m.V.Select(v => new Vector3((v.X * c - v.Z * s) / Cell + Wide / 2, v.Y / Cell, v.X * s + v.Z * c)).ToArray();
        var tone = Enumerable.Repeat(-1f, Wide * Tall).ToArray();
        var deep = Enumerable.Repeat(1e9f, Wide * Tall).ToArray();
        for (int i = 0; i < m.T.Count; i += 3)
        {
            int a = m.T[i], b = m.T[i + 1], d = m.T[i + 2];
            Vector3 p = at[a], q = at[b], r = at[d];
            float area = (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X);
            if (area > -1e-4f) continue;   // 등진 면은 그리지 않는다
            for (int y = Math.Max(0, (int)Math.Min(p.Y, Math.Min(q.Y, r.Y))); y <= Math.Min(Tall - 1, (int)Math.Max(p.Y, Math.Max(q.Y, r.Y)) + 1); y++)
                for (int x = Math.Max(0, (int)Math.Min(p.X, Math.Min(q.X, r.X))); x <= Math.Min(Wide - 1, (int)Math.Max(p.X, Math.Max(q.X, r.X)) + 1); x++)
                {
                    float u = ((q.X - x) * (r.Y - y) - (q.Y - y) * (r.X - x)) / area, v = ((r.X - x) * (p.Y - y) - (r.Y - y) * (p.X - x)) / area, w = 1f - u - v;
                    if (u < 0f || v < 0f || w < 0f) continue;
                    float z = p.Z * u + q.Z * v + r.Z * w;
                    if (z >= deep[y * Wide + x]) continue;
                    deep[y * Wide + x] = z;
                    tone[y * Wide + x] = Bright(m.C[a]) * u + Bright(m.C[b]) * v + Bright(m.C[d]) * w;
                }
        }
        return tone;
    }

    static float Bright(Vector3 c) => c.X * 0.3f + c.Y * 0.59f + c.Z * 0.11f;

    /// <summary>그 높이 구간(0~1)에서 보이는 칸의 평균 밝기.</summary>
    static float Mean(float[] tone, float from, float to)
    {
        var rows = Enumerable.Range(0, Tall).Where(y => Enumerable.Range(0, Wide).Any(x => tone[y * Wide + x] >= 0f)).ToArray();
        int lo = rows.First(), n = rows.Last() - lo + 1;
        return Enumerable.Range(0, tone.Length).Where(i => tone[i] >= 0f && i / Wide >= lo + n * from && i / Wide < lo + n * to).Select(i => tone[i]).DefaultIfEmpty(0f).Average();
    }

    public static void Run(Action<bool, string> check)
    {
        bool talk = Environment.GetEnvironmentVariable("FARTREE") != null;
        foreach (TreeKind k in Enum.GetValues(typeof(TreeKind)))
        {
            // 가지뿐인 나무는 칸보다 가늘어 윤곽을 겹쳐 재는 뜻이 없다
            bool thin = k == TreeKind.Bare || k == TreeKind.DeadSpruce;
            float off = 0f, size = 0f, top = 0f, low = 0f; int most = 0;
            for (int v = 0; v < TreeShapes.Variants; v++)
            {
                var s = TreeShapes.Make(k, v);
                most = Math.Max(most, s.Far.Faces);
                for (int i = 0; i < Views; i++)
                {
                    float yaw = i * MathF.PI * 2f / Views + 0.2f;
                    float[] near = Look(s.Near, yaw), far = Look(s.Far, yaw);
                    int both = 0, any = 0;
                    for (int j = 0; j < near.Length; j++) { if (near[j] >= 0f && far[j] >= 0f) both++; if (near[j] >= 0f || far[j] >= 0f) any++; }
                    const float One = 1f / (TreeShapes.Variants * Views);
                    off += (1f - both / (float)any) * One;
                    size += far.Count(x => x >= 0f) / (float)near.Count(x => x >= 0f) * One;
                    top += Mean(far, 0.6f, 1.01f) / Mean(near, 0.6f, 1.01f) * One; low += Mean(far, 0f, 0.4f) / Mean(near, 0f, 0.4f) * One;
                }
            }
            if (talk) Console.WriteLine($"  {k,-10} 면 {most,3}  윤곽 어긋남 {off:0.00}  넓이 {size:0.00}배  밝기 위 {top:0.00}배 아래 {low:0.00}배");
            check(most <= MostFaces, $"먼 나무 {k}: 많아야 {MostFaces}면 ({most})");
            if (thin) continue;
            check(off < 0.4f, $"먼 나무 {k}: 윤곽이 가까운 모양에 맞는다 (어긋남 {off:0.00})");
            check(size > 0.8f && size < 1.2f, $"먼 나무 {k}: 크기가 가까운 모양과 같다 ({size:0.00}배)");
            check(MathF.Abs(top - 1f) < 0.2f && MathF.Abs(low - 1f) < 0.25f, $"먼 나무 {k}: 밝기가 가까운 모양과 같다 (위 {top:0.00}배, 아래 {low:0.00}배)");
        }
    }
}
