using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Nature
{
    /// <summary>
    /// 깎인 바위: 둥근 자리를 여러 평면으로 잘라 낸 볼록한 덩이. 금이 간 바위는 두 쪽으로 가른 뒤 조금 벌려 놓아 틈이 들여다보인다.
    /// 반지름 0.5 인 공 안팎의 크기다.
    /// </summary>
    public static class RockShapes
    {
        readonly struct Cut { public readonly Vector3 N; public readonly float D; public readonly bool Inner; public Cut(Vector3 n, float d, bool inner = false) { N = n; D = d; Inner = inner; } }

        /// <param name="moss">이끼가 덮인 정도 (0 없음 … 1 윗면이 거의 이끼).</param>
        /// <param name="cracked">두 쪽으로 갈라졌는가.</param>
        public static PlantMesh Boulder(int seed, Vector3 stone, Vector3 mossCol, float moss, bool cracked, int faces = 22)
        {
            var mesh = new PlantMesh();
            var rng = new Random(seed * 7919 + 31);
            float D(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var cuts = new List<Cut>();
            for (int i = 0; i < faces; i++)
            {
                float y = 1f - (i + 0.5f) / faces * 2f, q = MathF.Sqrt(1f - y * y), ph = i * 2.39996f + seed;
                var n = Vector3.Normalize(new Vector3(MathF.Cos(ph) * q, y, MathF.Sin(ph) * q) + new Vector3(D(-0.35f, 0.35f), D(-0.35f, 0.35f), D(-0.35f, 0.35f)));
                cuts.Add(new Cut(n, D(0.39f, 0.49f)));
            }
            // 너무 뾰족하게 솟은 모서리는 한 번 더 깎아 낸다 (충돌체 밖으로 크게 나가지 않게)
            for (int i = 0; i < 14; i++)
            {
                var n = i < 6 ? new Vector3(i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0, i == 4 ? 1 : i == 5 ? -1 : 0) : Vector3.Normalize(new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i - 6 >> 2) * 2 - 1));
                cuts.Add(new Cut(n, D(0.51f, 0.55f)));
            }
            if (!cracked) { Carve(mesh, cuts, seed, stone, mossCol, moss, Vector3.Zero); return mesh; }
            var split = Vector3.Normalize(new Vector3(D(-1, 1), D(-0.3f, 0.3f), D(-1, 1)) + new Vector3(0.01f, 0, 0));
            float off = D(-0.12f, 0.12f), gap = D(0.006f, 0.012f);
            foreach (float s in new[] { 1f, -1f })
            {
                var half = new List<Cut>(cuts) { new Cut(split * s, off * s, true) };
                Carve(mesh, half, seed + (s > 0 ? 0 : 50), stone * (s > 0 ? 1f : 0.95f), mossCol, moss, -split * s * gap);
            }
            return mesh;
        }

        static void Carve(PlantMesh mesh, List<Cut> cuts, int seed, Vector3 stone, Vector3 mossCol, float moss, Vector3 move)
        {
            var poly = new List<Vector3>();
            var next = new List<Vector3>();
            for (int f = 0; f < cuts.Count; f++)
            {
                var cut = cuts[f];
                // 넓은 네모에서 시작해 다른 평면들로 잘라 낸다
                var x = Vector3.Normalize(Vector3.Cross(cut.N, MathF.Abs(cut.N.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
                var z = Vector3.Cross(cut.N, x);
                var c = cut.N * cut.D;
                poly.Clear();
                poly.Add(c + x * 2f + z * 2f); poly.Add(c - x * 2f + z * 2f); poly.Add(c - x * 2f - z * 2f); poly.Add(c + x * 2f - z * 2f);
                for (int g = 0; g < cuts.Count && poly.Count > 2; g++)
                {
                    if (g == f) continue;
                    next.Clear();
                    for (int i = 0; i < poly.Count; i++)
                    {
                        Vector3 a = poly[i], b = poly[(i + 1) % poly.Count];
                        float da = Vector3.Dot(a, cuts[g].N) - cuts[g].D, db = Vector3.Dot(b, cuts[g].N) - cuts[g].D;
                        if (da <= 0f) next.Add(a);
                        if (da < 0f != db < 0f) next.Add(Vector3.Lerp(a, b, da / (da - db)));
                    }
                    (poly, next) = (next, poly);
                }
                if (poly.Count < 3) continue;
                var mid = Vector3.Zero;
                foreach (var p in poly) mid += p;
                mid /= poly.Count;
                float tone = 0.9f + 0.2f * PlantMesh.Hash(f, seed + 3);
                Vector3 Paint(Vector3 p, float more)
                {
                    if (cut.Inner) return stone * (p.Y > 0.15f ? 0.66f : 0.45f);
                    // 아래로 갈수록 어둡고, 모서리는 닳아 조금 밝다
                    var s = stone * tone * (0.78f + 0.3f * Math.Clamp(p.Y + 0.5f, 0f, 1f)) * (1f + more * 0.06f);
                    float m = Math.Clamp((cut.N.Y * 0.9f + p.Y * 0.6f - 0.75f + moss * 1.1f + (PlantMesh.Hash((int)(p.X * 40f) * 57 + (int)(p.Z * 40f), seed) - 0.5f) * 0.5f) * 2.2f, 0f, 1f);
                    return Vector3.Lerp(s, mossCol * (0.9f + 0.2f * tone - 0.1f), moss <= 0f ? 0f : m * 0.72f);
                }
                int at = mesh.V.Count;
                mesh.Vert(mid + move, cut.N, Paint(mid, -1f), 0f, 1f);
                foreach (var p in poly) mesh.Vert(p + move, cut.N, Paint(p, 1f), 0f, 1f);
                for (int i = 0; i < poly.Count; i++) mesh.Face(at, at + 1 + i, at + 1 + (i + 1) % poly.Count, cut.N);
            }
        }
    }
}
