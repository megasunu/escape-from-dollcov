using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Nature
{
    /// <summary>
    /// 잎 무리 모으기: 뭉치 하나를 크고 작은 무리 몇으로 나누고 사이를 잔가지로 잇는다.
    /// 잎은 작은 세모 하나씩이고, 다른 무리 속에 묻히는 자리는 건너뛰므로 겹쳐 칠하는 데가 적다.
    /// 빛깔은 나무 전체를 보고 정한다: 위와 바깥은 밝고 속과 밑은 어둡다.
    /// </summary>
    public sealed partial class Foliage
    {
        struct Lobe
        {
            public Vector3 C, R, Col;
            /// <summary>잎의 몫과 크기, 흔들림, 그늘의 짙기.</summary>
            public float Leaves, Leaf, Sway, Shade;
            public bool Main;
        }

        readonly List<Lobe> m_Lobes = new List<Lobe>();
        readonly PlantMesh m_G;
        int m_Seed;

        public Foliage(PlantMesh near, int seed) { m_G = near; m_Seed = seed; }

        /// <summary>속의 크기 (무리의 크기가 1). 작을수록 하늘이 많이 비친다.</summary>
        public float Core = 0.7f;
        /// <summary>위를 보는 잎에 얹을 눈의 빛깔.</summary>
        public Vector3? Snow;

        /// <summary>나뉜 무리의 수.</summary>
        public int Count => m_Lobes.Count;

        float H(int i) => PlantMesh.Hash(i, m_Seed);

        /// <summary>
        /// 뭉치 하나: 가운데 무리와 둘레의 작은 무리 split 개. 둘레의 것은 out 쪽(없으면 사방)으로 돌아가며 놓인다.
        /// leaves 는 뭉치 전체의 잎 수, twig 는 잔가지의 빛깔(없으면 잇지 않는다).
        /// </summary>
        public void Add(Vector3 c, Vector3 r, Vector3 col, int split, int leaves, float leaf, float sway, float shade, Vector3? twig = null)
        {
            m_Seed++;
            float main = split == 0 ? 1f : 0.76f;
            var at = c - Vector3.UnitY * (split == 0 ? 0f : r.Y * 0.06f);
            float sum = main * main;
            var side = new float[split];
            for (int i = 0; i < split; i++) { side[i] = 0.46f + 0.2f * H(i + 3); sum += side[i] * side[i]; }
            m_Lobes.Add(new Lobe { C = at, R = r * main, Col = col, Leaves = leaves * main * main / sum, Leaf = leaf, Sway = sway, Shade = shade, Main = true });
            float yaw = H(1) * 360f;
            for (int i = 0; i < split; i++)
            {
                // 가장자리를 따라 돌되 높낮이를 어긋나게: 둘레가 둥글게 이어지지 않는다
                var d = PlantMesh.Turn(yaw + i * 360f / split + (H(i + 20) - 0.5f) * 50f);
                float lift = (i % 2 == 0 ? 0.38f : -0.3f) + (H(i + 30) - 0.5f) * 0.3f, k = 0.78f + 0.24f * H(i + 40);
                var o = c + new Vector3(d.X * r.X, lift * r.Y / k, d.Z * r.Z) * k;
                m_Lobes.Add(new Lobe { C = o, R = r * side[i], Col = col * (0.92f + 0.18f * H(i + 50)), Leaves = leaves * side[i] * side[i] / sum, Leaf = leaf * (0.86f + 0.2f * H(i + 60)), Sway = MathF.Min(1f, sway * 1.15f), Shade = shade });
                if (twig.HasValue) m_G.Limb(at - Vector3.UnitY * r.Y * 0.35f, o - Vector3.UnitY * r.Y * side[i] * 0.3f, 0.011f, 0f, 3, twig.Value * 0.85f, sway * 0.3f, sway * 0.7f);
            }
        }

        /// <summary>모은 무리에 속과 잎을 입힌다.</summary>
        public void Grow()
        {
            if (m_Lobes.Count == 0) return;
            Vector3 lo = new Vector3(1e9f, 1e9f, 1e9f), hi = -lo;
            foreach (var l in m_Lobes) { lo = Vector3.Min(lo, l.C - l.R); hi = Vector3.Max(hi, l.C + l.R); }
            Vector3 mid = (lo + hi) * 0.5f, half = Vector3.Max((hi - lo) * 0.5f, new Vector3(0.05f, 0.05f, 0.05f));
            // 그 자리가 받는 빛 (0 속 … 1 꼭대기)
            float Light(Vector3 p, Vector3 d)
            {
                var q = (p - mid) / half;
                float rim = MathF.Min(1f, MathF.Sqrt(q.X * q.X + q.Z * q.Z));
                return Math.Clamp(0.3f + q.Y * 0.3f + d.Y * 0.42f + (rim - 0.6f) * 0.2f, 0f, 1f);
            }
            for (int n = 0; n < m_Lobes.Count; n++)
            {
                var l = m_Lobes[n];
                int seed = m_Seed * 31 + n * 7;
                int at = m_G.V.Count;
                m_G.Puff(l.C, l.R * Core * (l.Main ? 1f : 0.9f), l.Col, l.Col, seed, l.Main ? 3 : 2, l.Main ? 6 : 5, 0.2f, l.Sway * 0.7f);
                for (int i = at; i < m_G.V.Count; i++)
                    m_G.C[i] = l.Col * (l.Shade * (0.5f + 0.75f * Light(m_G.V[i], m_G.N[i])));
                int want = Math.Max(5, (int)MathF.Round(l.Leaves));
                for (int i = 0, put = 0; i < want * 3 && put < want; i++)
                {
                    float a = PlantMesh.Hash(i, seed + 11), b = PlantMesh.Hash(i, seed + 23), c = PlantMesh.Hash(i, seed + 37), e = PlantMesh.Hash(i, seed + 53);
                    // 서로 맞아떨어지지 않는 두 걸음으로 돌아 겉에 고르게 퍼진다. 밑바닥은 비운다
                    float y = 1f - (i * 0.7549f + a * 0.12f) % 1f * 1.6f, q = MathF.Sqrt(MathF.Max(0f, 1f - y * y)), ph = (i * 0.5698f + b * 0.08f) * MathF.PI * 2f + seed;
                    var d = new Vector3(MathF.Cos(ph) * q, y, MathF.Sin(ph) * q);
                    var round = Vector3.Normalize(new Vector3(-d.Z, 0.001f, d.X));
                    var fall = Vector3.Normalize(Vector3.Cross(round, d)); if (fall.Y > 0f) fall = -fall;
                    // 잎은 바깥으로 뻗으며 아래로 처진다. 제멋대로 비틀려 가장자리가 들쑥날쑥하다
                    var along = Vector3.Normalize(fall * (0.35f + 0.5f * a) + round * (b - 0.5f) * 2.2f + d * (0.25f + 0.6f * e));
                    var across = Vector3.Cross(along, d);
                    across = Vector3.Normalize(across + d * (c - 0.5f) * 0.7f);
                    float len = l.Leaf * (0.8f + 0.75f * e * e + 0.2f * a), wide = l.Leaf * (0.42f + 0.1f * b + 0.14f * e);
                    var root = l.C + d * l.R * (Core + 0.24f * c) - along * len * 0.25f;
                    if (Buried(root + d * l.Leaf * 0.3f, n)) continue;
                    put++;
                    var face = Vector3.Normalize(Vector3.Cross(across, along)); if (Vector3.Dot(face, d) < 0f) face = -face;
                    var nor = Vector3.Normalize(Vector3.Normalize(d / l.R) + face * 0.55f);
                    float k = Light(root, d);
                    var tone = l.Col * ((l.Shade + (1.24f - l.Shade) * k) * (0.82f + 0.36f * c));
                    // 볕을 받은 잎은 누르스름하게 바랜다
                    if (e > 0.72f) tone += l.Col * new Vector3(0.14f, 0.1f, 0f) * k;
                    if (Snow.HasValue && d.Y > 0.3f && e > 0.25f) tone = Vector3.Lerp(tone, Snow.Value * (0.9f + 0.1f * c), 0.55f + 0.45f * a);
                    int p0 = m_G.Vert(root + across * wide, nor, tone * 0.8f, l.Sway * 0.8f, 0.5f), p1 = m_G.Vert(root - across * wide, nor, tone * 0.86f, l.Sway * 0.8f, 0.5f);
                    int p2 = m_G.Vert(root + along * len, nor, tone * 1.16f, l.Sway, 0.5f);
                    m_G.Face(p0, p1, p2, face);
                }
            }
        }

        /// <summary>다른 무리 속에 묻혀 보이지 않을 자리인가.</summary>
        bool Buried(Vector3 p, int self)
        {
            for (int i = 0; i < m_Lobes.Count; i++)
                if (i != self && ((p - m_Lobes[i].C) / m_Lobes[i].R).LengthSquared() < 0.8f) return true;
            return false;
        }
    }
}
