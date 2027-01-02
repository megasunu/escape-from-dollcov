using System;
using System.Linq;
using System.Numerics;

namespace Dollcov.Core.Nature
{
    /// <summary>
    /// 먼 나무의 잎: 가까운 모양의 큰 무리를 자리와 크기 그대로 가져와 적은 면으로 짓는다.
    /// 속은 모난 덩이 하나씩이고, 남은 면은 가장자리로 삐져나온 큰 잎이 되어 윤곽을 들쑥날쑥하게 한다.
    /// </summary>
    public sealed partial class Foliage
    {
        /// <summary>먼 모양에 잎을 입힌다. faces 는 쓸 수 있는 면 수.</summary>
        public void GrowFar(PlantMesh g, int faces)
        {
            if (m_Lobes.Count == 0 || faces < 8) return;
            Vector3 lo = new Vector3(1e9f, 1e9f, 1e9f), hi = -lo;
            foreach (var l in m_Lobes) { lo = Vector3.Min(lo, l.C - l.R); hi = Vector3.Max(hi, l.C + l.R); }
            Vector3 mid = (lo + hi) * 0.5f, half = Vector3.Max((hi - lo) * 0.5f, new Vector3(0.05f, 0.05f, 0.05f));
            float Light(Vector3 p, Vector3 d)
            {
                var q = (p - mid) / half;
                float rim = MathF.Min(1f, MathF.Sqrt(q.X * q.X + q.Z * q.Z));
                return Math.Clamp(0.3f + q.Y * 0.3f + d.Y * 0.42f + (rim - 0.6f) * 0.2f, 0f, 1f);
            }
            float Size(Lobe l) => l.R.Y * (l.R.X + l.R.Z);
            // 큰 무리부터 덩이를 주되, 정한 몫까지만 쓴다
            var order = Enumerable.Range(0, m_Lobes.Count).OrderByDescending(i => Size(m_Lobes[i])).ThenBy(i => i).ToArray();
            int solid = 0, spent = 0;
            for (; solid < order.Length && spent + 8 <= faces * FarSolid; solid++) spent += 8;
            for (int o = 0; o < solid; o++)
            {
                var l = m_Lobes[order[o]];
                int at = g.V.Count, seed = m_Seed * 31 + order[o] * 7;
                g.Puff(l.C, l.R * FarCore, l.Col, l.Col, seed, 2, 4, 0.2f, l.Sway * 0.7f);
                for (int i = at; i < g.V.Count; i++)
                    g.C[i] = l.Col * (l.Shade * (0.7f + 0.85f * Light(g.V[i], g.N[i])));
            }
            // 남은 면은 무리의 크기대로 나눈다. 덩이가 없는 작은 무리는 잎만으로 선다
            int left = faces - spent;
            float sum = m_Lobes.Sum(Size), owed = 0f;
            foreach (int n in order)
            {
                var l = m_Lobes[n];
                int seed = m_Seed * 31 + n * 7;
                owed += left * Size(l) / sum;
                int want = (int)MathF.Round(owed); owed -= want;
                float big = MathF.Sqrt(l.R.Y * (l.R.X + l.R.Z) * 0.5f);
                for (int i = 0, put = 0; i < want * 6 && put < want; i++)
                {
                    float a = PlantMesh.Hash(i, seed + 11), b = PlantMesh.Hash(i, seed + 23), c = PlantMesh.Hash(i, seed + 37), e = PlantMesh.Hash(i, seed + 53);
                    float y = 1f - (i * 0.7549f + a * 0.12f) % 1f * 1.6f, q = MathF.Sqrt(MathF.Max(0f, 1f - y * y)), ph = (i * 0.5698f + b * 0.08f) * MathF.PI * 2f + seed;
                    var d = new Vector3(MathF.Cos(ph) * q, y, MathF.Sin(ph) * q);
                    var round = Vector3.Normalize(new Vector3(-d.Z, 0.001f, d.X));
                    var fall = Vector3.Normalize(Vector3.Cross(round, d)); if (fall.Y > 0f) fall = -fall;
                    var along = Vector3.Normalize(fall * (0.2f + 0.5f * a) + round * (b - 0.5f) * 2.2f + d * (0.3f + 0.4f * e));
                    var across = Vector3.Normalize(Vector3.Cross(along, d) + d * (c - 0.5f) * 0.5f);
                    float len = big * (0.75f + 0.35f * e) * FarLeaf, wide = big * (0.44f + 0.14f * b) * FarLeaf;
                    var root = l.C + d * l.R * (FarRoot + 0.16f * c) - along * len * 0.35f;
                    if (i < want * 5 && Buried(l.C + d * l.R, n)) continue;
                    put++;
                    var face = Vector3.Normalize(Vector3.Cross(across, along)); if (Vector3.Dot(face, d) < 0f) face = -face;
                    var nor = Vector3.Normalize(Vector3.Normalize(d / l.R) + face * 0.55f);
                    var tone = l.Col * ((l.Shade + (1.24f - l.Shade) * Light(root, d)) * (0.82f + 0.36f * c));
                    int p0 = g.Vert(root + across * wide, nor, tone * 0.8f, l.Sway * 0.8f, 0.5f), p1 = g.Vert(root - across * wide, nor, tone * 0.86f, l.Sway * 0.8f, 0.5f);
                    int p2 = g.Vert(root + along * len, nor, tone * 1.16f, l.Sway, 0.5f);
                    g.Face(p0, p1, p2, face);
                }
            }
        }

        /// <summary>먼 모양에서 덩이에 쓰는 면의 몫, 덩이의 크기, 잎의 크기와 뿌리내린 깊이 (무리의 크기가 1).</summary>
        const float FarSolid = 0.4f, FarCore = 1f, FarLeaf = 1.8f, FarRoot = 0.3f;
    }
}
