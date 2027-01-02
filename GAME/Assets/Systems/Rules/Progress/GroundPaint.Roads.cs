using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>찻길과 흙길: 금, 때운 자리, 팬 곳, 바랜 선, 맨홀, 배수구, 얼룩, 바퀴 자국, 길가에 쌓인 것.</summary>
    public sealed partial class GroundPaint
    {
        /// <summary>구역의 분위기: 찻길 한 구간(5m 남짓)에 그것이 있을 만한 정도와 쌓이는 것의 색.</summary>
        struct Mood
        {
            public float Pit, Mend, Net, Crack, Oil, Skid, Lid, Leaf, Paper, Weed, Seal;
            public Tint LeafA, LeafB, Grime;
        }

        Mood MoodAt(float x, float z)
        {
            var m = new Mood { Pit = 0.05f, Mend = 0.1f, Net = 0.07f, Crack = 0.16f, Oil = 0.06f, Skid = 0.05f, Lid = 0.05f, Leaf = 0.2f, Paper = 0.1f, Weed = 0.25f, Seal = 0.5f,
                LeafA = new Tint(0.5f, 0.36f, 0.18f), LeafB = new Tint(0.62f, 0.5f, 0.22f), Grime = Tint.Mix(m_C.Asphalt, m_C.Dirt, 0.4f) };
            switch (Zone(x, z))
            {
                // 공장 거리: 무거운 차에 눌려 팬 길과 기름
                case MapLayout.Factory: m.Pit = 0.1f; m.Mend = 0.14f; m.Net = 0.11f; m.Oil = 0.14f; m.Skid = 0.08f; m.Lid = 0.07f; m.Leaf = 0.06f; m.Paper = 0.1f; m.Grime = Tint.Mix(m_C.Asphalt, new Tint(0.34f, 0.27f, 0.22f), 0.5f); break;
                case MapLayout.Port: m.Oil = 0.16f; m.Skid = 0.09f; m.Pit = 0.08f; m.Lid = 0.03f; m.Leaf = 0.02f; m.Grime = Tint.Mix(m_C.Asphalt, new Tint(0.46f, 0.42f, 0.34f), 0.4f); break;
                // 주택가: 꽃잎과 마른 잎, 여러 번 때운 골목
                case MapLayout.Residential: m.Mend = 0.17f; m.Seal = 0.7f; m.Leaf = 0.34f; m.Lid = 0.05f; m.LeafA = new Tint(0.84f, 0.6f, 0.58f); m.LeafB = new Tint(0.66f, 0.5f, 0.24f); break;
                // 도심: 급히 멈춘 자국과 날리는 종이, 촘촘한 맨홀
                case MapLayout.Downtown: m.Skid = 0.13f; m.Lid = 0.06f; m.Paper = 0.34f; m.Mend = 0.14f; m.Pit = 0.06f; m.Weed = 0.14f; m.Leaf = 0.12f; m.Grime = m_C.Asphalt * 0.66f; break;
                case MapLayout.Hospital: m.Leaf = 0.4f; m.Lid = 0.06f; m.Weed = 0.4f; m.LeafA = new Tint(0.8f, 0.68f, 0.26f); m.LeafB = new Tint(0.6f, 0.56f, 0.26f); m.Grime = Tint.Mix(m_C.Asphalt, s_Moss, 0.4f); break;
                // 휴양지: 손질하던 길이라 덜 상했고 단풍이 쌓였다
                case MapLayout.Resort: m.Pit = 0.02f; m.Mend = 0.05f; m.Net = 0.03f; m.Oil = 0.03f; m.Lid = 0.03f; m.Leaf = 0.5f; m.Paper = 0.03f; m.LeafA = new Tint(0.82f, 0.56f, 0.2f); m.LeafB = new Tint(0.7f, 0.3f, 0.16f); break;
                case MapLayout.Woods: m.Leaf = 0.5f; m.Paper = 0.01f; m.Lid = 0f; m.LeafA = new Tint(0.46f, 0.32f, 0.16f); m.LeafB = new Tint(0.42f, 0.42f, 0.2f); break;
                case MapLayout.Marsh: m.Leaf = 0.2f; m.Paper = 0.03f; m.Lid = 0f; m.Weed = 0.5f; m.LeafA = new Tint(0.5f, 0.46f, 0.28f); m.LeafB = new Tint(0.36f, 0.34f, 0.2f); m.Grime = Tint.Mix(m_C.Asphalt, s_Moss, 0.45f); break;
                // 고원: 얼었다 녹으며 벌어진 금과 메운 이음매
                case MapLayout.Snow: m.Net = 0.12f; m.Crack = 0.26f; m.Seal = 0.9f; m.Skid = 0.08f; m.Lid = 0.02f; m.Leaf = 0f; m.Paper = 0.03f; m.Weed = 0f; m.Grime = Tint.Mix(m_C.Asphalt, s_Snow, 0.5f); break;
            }
            return m;
        }

        /// <summary>길 하나의 눈금: 길을 따라 S, 가로질러 U.</summary>
        readonly struct Way
        {
            public readonly bool X;
            public readonly float S0, S1, U0, U1;
            public float Mid => (U0 + U1) * 0.5f;
            public float Wide => U1 - U0;
            public Way(PlanRoad r) { X = r.X1 - r.X0 > r.Z1 - r.Z0; S0 = X ? r.X0 : r.Z0; S1 = X ? r.X1 : r.Z1; U0 = X ? r.Z0 : r.X0; U1 = X ? r.Z1 : r.X1; }
            public void At(float s, float u, out float x, out float z) { x = X ? s : u; z = X ? u : s; }
        }

        static bool Main(PlanRoad r)
        {
            float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
            return r.Asphalt && !r.Dirt && Math.Min(w, d) >= 5.5f && Math.Min(w, d) <= 14f && Math.Max(w, d) >= 60f;
        }

        IEnumerable<int> Road(int i, PlanRoad r)
        {
            var w = new Way(r);
            if (r.Dirt) { foreach (int k in Trail(i, w)) yield return k; yield break; }
            if (!r.Asphalt) yield break;   // 콘크리트 길은 포장(Paving)이 맡는다
            m_S = GroundSurf.Asphalt;
            bool main = Main(r);
            // 한 구간에 하나씩: 구간보다 작게 그려 이웃과 겹치지 않는다
            const float Step = 5.2f;
            int lanes = Math.Max(1, (int)Math.Round(w.Wide / 3.6f));
            float lane = w.Wide / lanes;
            Range(w, Step, out int a, out int b);
            for (int k = a; k <= b; k++)
            {
                for (int n = 0; n < lanes; n++)
                {
                    float s = w.S0 + (k + 0.5f) * Step, u = w.U0 + (n + 0.5f) * lane;
                    w.At(s, u, out float x, out float z);
                    if (s > w.S1 || !Mine(x, z)) continue;
                    Seed(i, k, 7 + n);
                    Slot(w, s, u, lane, MoodAt(x, z));
                }
                yield return 3;
            }
            m_S = GroundSurf.Asphalt;
            Edges(i, w, main);
            yield return 3;
            if (main || w.Wide > 14f) { Seals(i, w); yield return 3; }
            if (main) { Wheels(i, w); ChipLines(i, w); yield return 3; Sidewalks(i, w); }
            yield return 3;
        }

        /// <summary>이 칸에 걸리는 눈금의 번호들.</summary>
        void Range(Way w, float step, out int a, out int b)
        {
            float lo = Math.Max(w.S0, w.X ? m_X0 : m_Z0), hi = Math.Min(w.S1, w.X ? m_X1 : m_Z1);
            a = Math.Max(0, Floor((lo - w.S0) / step) - 1); b = Floor((hi - w.S0) / step) + 1;
        }

        void Slot(Way w, float s, float u, float lane, Mood m)
        {
            var road = m_C.Asphalt;
            var dark = road * 0.5f;
            float roll = Next();
            s += F(-0.8f, 0.8f); u += F(-0.3f, 0.3f);
            w.At(s, u, out float x, out float z);
            float yaw = w.X ? 0f : 1.5708f;
            bool room = Lies(Top.Asphalt, x, z, 1.5f, 1.5f);
            bool Pick(float p) { roll -= p; return roll < 0f; }
            if (Pick(m.Pit)) { if (room) Pit(x, z, F(0.4f, 1.1f), road); }
            else if (Pick(m.Mend)) { if (room) Mend(x, z, yaw + F(-0.05f, 0.05f), F(0.6f, 1.45f), F(0.45f, Math.Min(1.1f, lane * 0.4f)), road); }
            else if (Pick(m.Net)) { if (room) Net(x, z, yaw, F(0.8f, 1.4f), F(0.6f, 1.1f), road, CrackY); }
            else if (Pick(m.Crack)) { if (TopAt(x, z) == Top.Asphalt) Crack(x, z, F(0f, 6.28f), N(5, 10), 0.45f, 0.045f, CrackY + F(0f, 0.0006f), dark, Top.Asphalt, m.Weed); }
            else if (Pick(m.Oil)) { if (room) Oil(x, z, F(0.35f, 0.95f), road); }
            else if (Pick(m.Skid)) Skid(w, s, u, road);
            else if (Pick(m.Lid)) { if (room) Lid(x, z, yaw, C(0.3f), road); }
            if (C(m.Paper)) Papers(x + F(-1.5f, 1.5f), z + F(-1.5f, 1.5f), N(1, 5), 1.2f, Top.Asphalt);
            if (C(m.Leaf * 0.6f)) Leaves(x + F(-1.5f, 1.5f), z + F(-1.5f, 1.5f), N(3, 9), 1.1f, m, Top.Asphalt);
        }

        /// <summary>움푹 팬 곳: 부서진 가장자리, 드러난 자갈, 바닥의 젖은 흙이나 고인 물, 둘레로 뻗은 금.</summary>
        void Pit(float x, float z, float r, Tint road)
        {
            float yaw = F(0f, 3.14f), rz = r * F(0.6f, 0.9f);
            for (int n = N(3, 6); n > 0; n--)
            {
                float a = F(0f, 6.28f);
                Crack(x + Cos(a) * r * 0.8f, z + Sin(a) * rz * 0.8f, a, N(2, 5), 0.3f, 0.04f, CrackY, road * 0.52f, Top.Asphalt, 0f, 1);
            }
            uint keep = m_R;
            Blot(x, z, r * 1.25f, rz * 1.25f, yaw, 11, ChipY, Tint.Mix(road, s_Grit, 0.25f), road, 1f);
            m_R = keep; Spot(x, z, r * 0.86f, rz * 0.86f, yaw, 11, 0.2f, CrackY + 0.0002f, road * 0.42f, 0.4f);
            m_R = keep; Spot(x + 0.02f, z - 0.03f, r * 0.74f, rz * 0.74f, yaw, 11, 0.2f, PitY, m_Snow ? s_Snow * 0.82f : Tint.Mix(m_C.Dirt, road, 0.35f) * 0.85f, 1f);
            if (!m_Snow && C(0.45f)) Spot(x + F(-0.05f, 0.05f), z, r * 0.5f, rz * 0.46f, yaw, 10, 0.18f, PitY + 0.0012f, s_Puddle, 0f);
            Grit(x, z, PitY, N(5, 10), r * 0.8f, 0.09f, s_Grit);
            Grit(x, z, CrackY, N(2, 6), r * 1.6f, 0.06f, road * 1.5f);
        }

        /// <summary>네모로 잘라 때운 자리: 새 아스팔트와 둘레의 이음매.</summary>
        void Mend(float x, float z, float yaw, float hx, float hz, Tint road)
        {
            var c = road * (C(0.65f) ? F(0.72f, 0.84f) : F(1.12f, 1.24f));
            Plate(x, z, hx, hz, yaw, PatchY, c, 1f);
            float ca = Cos(yaw), sa = Sin(yaw);
            for (int k = 0; k < 4; k++)
            {
                if (C(0.12f)) continue;
                bool side = k < 2; float g = k % 2 == 0 ? 1f : -1f;
                float ax = side ? -hx : g * hx, az = side ? g * hz : -hz, bx = side ? hx : g * hx, bz = side ? g * hz : hz;
                // 가운데에서 살짝 어긋나 손으로 메운 티가 난다
                float mx = (ax + bx) * 0.5f + (side ? 0f : F(-0.04f, 0.04f)), mz = (az + bz) * 0.5f + (side ? F(-0.04f, 0.04f) : 0f);
                void Seg(float px, float pz, float qx, float qz) => Bar(x + px * ca - pz * sa, z + px * sa + pz * ca, x + qx * ca - qz * sa, z + qx * sa + qz * ca, 0.07f, JointY, road * 0.5f, 0.3f);
                Seg(ax, az, mx, mz); Seg(mx, mz, bx, bz);
            }
            if (C(0.4f)) Crack(x, z, F(0f, 6.28f), N(2, 5), 0.3f, 0.03f, CrackY, road * 0.5f, Top.Asphalt, 0f, 1);
        }

        /// <summary>거북 등처럼 잘게 갈라진 자리.</summary>
        void Net(float x, float z, float yaw, float hx, float hz, Tint road, float y)
        {
            const float Cell = 0.36f;
            int nx = Math.Max(2, (int)(hx * 2f / Cell)), nz = Math.Max(2, (int)(hz * 2f / Cell)), id = (int)(m_R & 0xfffff);
            float ca = Cos(yaw), sa = Sin(yaw);
            Blot(x, z, hx * 1.1f, hz * 1.1f, yaw, 10, ToneY + 0.0006f, road * 0.84f, road, 1f);
            void P(int a, int b, out float px, out float pz)
            {
                float lx = (a - nx * 0.5f) * Cell + (Hash01(id, a, b) - 0.5f) * 0.24f, lz = (b - nz * 0.5f) * Cell + (Hash01(id, b, a + 77) - 0.5f) * 0.24f;
                px = x + lx * ca - lz * sa; pz = z + lx * sa + lz * ca;
            }
            var c = road * 0.5f;
            for (int a = 0; a <= nx; a++)
                for (int b = 0; b <= nz; b++)
                {
                    float ex = (a - nx * 0.5f) / (nx * 0.5f), ez = (b - nz * 0.5f) / (nz * 0.5f);
                    if (ex * ex + ez * ez > 1.15f) continue;
                    P(a, b, out float ax, out float az);
                    if (a < nx && !C(0.18f)) { P(a + 1, b, out float bx, out float bz); Bar(ax, az, bx, bz, F(0.018f, 0.04f), y, c, 0.2f); }
                    if (b < nz && !C(0.18f)) { P(a, b + 1, out float bx, out float bz); Bar(ax, az, bx, bz, F(0.018f, 0.04f), y, c, 0.2f); }
                }
        }

        /// <summary>기름 얼룩: 짙은 가운데와 번진 둘레, 떨어진 방울.</summary>
        void Oil(float x, float z, float r, Tint road)
        {
            Blot(x, z, r * 1.3f, r, F(0f, 3.14f), 11, StainY, road * 0.5f, road, 0.7f);
            Blot(x + F(-0.1f, 0.1f), z, r * 0.55f, r * 0.45f, F(0f, 3.14f), 8, StainY + 0.0006f, road * 0.3f, road * 0.5f, 0.3f, 0.7f);
            for (int n = N(3, 8); n > 0; n--) { float a = F(0f, 6.28f), d = r * F(1f, 2.1f); Spot(x + Cos(a) * d, z + Sin(a) * d, F(0.03f, 0.1f), F(0.03f, 0.08f), 0f, 6, 0.2f, StainY + 0.0003f, road * 0.45f, 0.4f); }
        }

        /// <summary>급히 멈춘 자국: 옅게 시작해 짙어지다 뚝 끊기는 두 줄.</summary>
        void Skid(Way w, float s, float u, Tint road)
        {
            float len = F(4f, 11f), way = C(0.5f) ? 1f : -1f, bend = C(0.4f) ? F(-1.6f, 1.6f) : F(-0.3f, 0.3f), gap = 0.76f, y = SkidY + F(0f, 0.0006f);
            const int Parts = 7;
            foreach (float off in new[] { -gap, gap })
            {
                float from = F(0f, 0.15f);
                for (int k = 0; k < Parts; k++)
                {
                    float t0 = from + (1f - from) * k / Parts, t1 = from + (1f - from) * (k + 1) / Parts;
                    w.At(s + way * (t0 - 0.5f) * len, u + off + bend * t0 * t0, out float ax, out float az);
                    w.At(s + way * (t1 - 0.5f) * len, u + off + bend * t1 * t1, out float bx, out float bz);
                    if (TopAt(ax, az) != Top.Asphalt || TopAt(bx, bz) != Top.Asphalt) continue;
                    Bar(ax, az, bx, bz, 0.17f, 0.2f, y, Tint.Mix(road, road * 0.38f, t0), Tint.Mix(road, road * 0.38f, t1), 0.85f);
                }
            }
        }

        /// <summary>그린 둥근 맨홀의 자리 (김이 오르는 곳을 고른다). 그린 쪽에서 읽고 비운다.</summary>
        public readonly List<(float x, float z)> Lids = new List<(float, float)>();

        /// <summary>맨홀: 네모로 때운 둘레, 테, 무늬 있는 뚜껑. 더러는 뚜껑이 비껴 열려 있다.</summary>
        void Lid(float x, float z, float yaw, bool square, Tint road)
        {
            if (!square) Lids.Add((x, z));
            var iron = Tint.Mix(s_Iron, new Tint(0.4f, 0.26f, 0.18f), F(0f, 0.35f));
            Plate(x, z, 0.62f, 0.62f, yaw + F(-0.1f, 0.1f), PatchY, road * 0.8f, 1f);
            if (square)
            {
                Plate(x, z, 0.44f, 0.36f, yaw, ChipY, road * 0.45f, 0.2f);
                foreach (float g in new[] { -0.205f, 0.205f })
                {
                    float px = x + Cos(yaw) * g, pz = z + Sin(yaw) * g;
                    Plate(px, pz, 0.19f, 0.32f, yaw, CrackY, iron, 0.5f);
                    for (int k = -2; k <= 2; k++) Plate(px - Sin(yaw) * k * 0.11f, pz + Cos(yaw) * k * 0.11f, 0.15f, 0.018f, yaw, PitY, iron * 1.35f, 0.2f);
                }
                return;
            }
            Spot(x, z, 0.47f, 0.47f, 0f, 16, 0f, StainY, m_C.Concrete * 0.72f, 0.8f);
            Spot(x, z, 0.41f, 0.41f, 0f, 16, 0f, ChipY, s_Black, 0f);
            if (C(0.08f))
            {
                // 비껴 열린 뚜껑
                float a = F(0f, 6.28f); x += Cos(a) * 0.34f; z += Sin(a) * 0.34f;
            }
            Spot(x, z, 0.385f, 0.385f, 0f, 16, 0f, CrackY, iron, 0.5f);
            float t = F(0f, 1.5f);
            for (int k = 0; k < 8; k++) { float a = t + k * 0.7854f; Plate(x + Cos(a) * 0.27f, z + Sin(a) * 0.27f, 0.06f, 0.035f, a, PitY, iron * 1.4f, 0.2f); }
            for (int k = 0; k < 4; k++) { float a = t + 0.39f + k * 1.5708f; Plate(x + Cos(a) * 0.12f, z + Sin(a) * 0.12f, 0.045f, 0.025f, a, PitY, iron * 1.4f, 0.2f); }
            Spot(x + Cos(t) * 0.33f, z + Sin(t) * 0.33f, 0.025f, 0.025f, 0f, 5, 0f, PitY + 0.001f, s_Black, 0f);
        }

        /// <summary>바랜 종잇장.</summary>
        void Papers(float x, float z, int n, float spread, Top on)
        {
            for (; n > 0; n--)
            {
                float px = x + F(-spread, spread), pz = z + F(-spread, spread), a = F(0f, 3.14f), w = F(0.07f, 0.12f);
                if (on != Top.Other && TopAt(px, pz) != on) continue;
                var c = new Tint(0.78f, 0.76f, 0.69f) * F(0.78f, 1.04f);
                float y = PitY + 0.002f + n * 0.0006f;
                Plate(px, pz, w, w * 1.38f, a, y, c, 0.1f);
                // 활자
                if (C(0.5f)) for (int k = -1; k <= 1; k++) Plate(px + Sin(a) * k * w * 0.6f, pz - Cos(a) * k * w * 0.6f, w * 0.72f, 0.008f, a, y + 0.0005f, c * 0.55f, 0f);
            }
        }

        void Leaves(float x, float z, int n, float spread, Mood m, Top on)
        {
            for (; n > 0; n--)
            {
                float px = x + F(-spread, spread), pz = z + F(-spread, spread), a = F(0f, 3.14f), l = F(0.05f, 0.1f);
                if (on != Top.Other && TopAt(px, pz) != on) continue;
                float ca = Cos(a), sa = Sin(a), b = l * F(0.35f, 0.6f);
                var c = Tint.Mix(m.LeafA, m.LeafB, Next()) * F(0.75f, 1.1f);
                Quad(px - ca * l, pz - sa * l, px - sa * b, pz + ca * b, px + ca * l, pz + sa * l, px + sa * b, pz - ca * b, PitY + 0.0016f + n % 4 * 0.0008f, c, c * 1.1f, c, c * 0.85f, 0.1f);
            }
        }

        // ── 길을 따라 이어지는 것 ───────────────────

        /// <summary>양옆이 바탕으로 스며드는 띠를 길을 따라 한 토막 그린다. k 는 짙은 정도.</summary>
        void Ribbon(Way w, Top on, float s0, float s1, float a0, float a1, float half0, float half1, float y, Tint rim, Tint core, float k0, float k1)
        {
            if (k0 <= 0.01f && k1 <= 0.01f) return;
            w.At(s0, a0, out float ax, out float az); w.At(s1, a1, out float bx, out float bz);
            if (!Mine((ax + bx) * 0.5f, (az + bz) * 0.5f) || TopAt(ax, az) != on || TopAt(bx, bz) != on) return;
            w.At(s0, a0 - half0, out float al, out float alz); w.At(s0, a0 + half0, out float ar, out float arz);
            w.At(s1, a1 - half1, out float bl, out float blz); w.At(s1, a1 + half1, out float br, out float brz);
            Tint c0 = Tint.Mix(rim, core, k0), c1 = Tint.Mix(rim, core, k1);
            Quad(al, alz, bl, blz, bx, bz, ax, az, y, rim, rim, c1, c0, 1f);
            Quad(ax, az, bx, bz, br, brz, ar, arz, y, c0, c1, rim, rim, 1f);
        }

        /// <summary>두 줄로 난 바퀴 자리: 기름때로 조금 짙고, 눈밭에서는 다져진 눈이다.</summary>
        void Wheels(int i, Way w)
        {
            const float Step = 4f;
            Range(w, Step, out int a, out int b);
            int lanes = w.Wide > 11f ? 4 : 2;
            float lane = w.Wide / lanes;
            var core = m_Snow ? Tint.Mix(m_C.Asphalt, s_Snow, 0.62f) : m_C.Asphalt * 0.74f;
            for (int k = a; k <= b; k++)
                for (int n = 0; n < lanes; n++)
                    foreach (float side in new[] { -0.78f, 0.78f })
                    {
                        float s0 = w.S0 + k * Step, s1 = Math.Min(w.S1, s0 + Step);
                        if (s0 >= w.S1) continue;
                        float U(float s) => w.U0 + (n + 0.5f) * lane + side + Wave(i * 31 + n, s * 0.045f) * 0.28f;
                        float K(float s) => Clamp(0.55f + Wave(i * 17 + n + (side > 0 ? 400 : 0), s * 0.06f) * 0.75f);
                        Ribbon(w, Top.Asphalt, s0, s1, U(s0), U(s1), 0.24f, 0.24f, w.X ? ToneY : ToneY + 0.0003f, m_C.Asphalt, core, K(s0), K(s1));
                        if (!m_Snow || K(s0) < 0.55f) continue;
                        // 바퀴 무늬
                        Seed(i * 9 + n, k, side > 0 ? 3 : 4);
                        for (int q = 0; q < 9; q++) { float s = s0 + (q + 0.5f) * Step / 9f; w.At(s, U(s), out float x, out float z); if (Mine(x, z) && TopAt(x, z) == Top.Asphalt) Plate(x, z, w.X ? 0.035f : 0.12f, w.X ? 0.12f : 0.035f, 0.35f * (q % 2 * 2 - 1), JointY, Tint.Mix(m_C.Asphalt, s_Snow, 0.3f), 0.5f); }
                    }
        }

        /// <summary>길 가장자리에 쌓인 흙먼지(눈밭은 눈)와 그 위의 잎, 빗물받이.</summary>
        void Edges(int i, Way w, bool main)
        {
            const float Step = 2.6f;
            Range(w, Step, out int a, out int b);
            for (int k = a; k <= b; k++)
                foreach (float side in new[] { -1f, 1f })
                {
                    float s0 = w.S0 + k * Step, s1 = Math.Min(w.S1, s0 + Step), edge = side < 0f ? w.U0 : w.U1;
                    if (s1 - s0 < 0.1f) continue;
                    w.At((s0 + s1) * 0.5f, edge - side * 0.3f, out float x, out float z);
                    if (!Mine(x, z) || TopAt(x, z) != Top.Asphalt) continue;
                    w.At((s0 + s1) * 0.5f, edge + side * 0.5f, out float ox, out float oz);
                    if (TopAt(ox, oz) == Top.Asphalt) continue;   // 이어진 찻길 사이에는 쌓이지 않는다
                    var m = MoodAt(x, z);
                    int id = i * 2 + (side > 0f ? 1 : 0);
                    float G(float s) => 0.5f + 0.38f * Wave(id + 5000, s * 0.31f);
                    w.At(s0, edge, out float ax, out float az); w.At(s1, edge, out float bx, out float bz);
                    w.At(s0, edge - side * G(s0), out float cx, out float cz); w.At(s1, edge - side * G(s1), out float dx, out float dz);
                    if (TopAt(cx, cz) == Top.Asphalt && TopAt(dx, dz) == Top.Asphalt)
                        Quad(ax, az, bx, bz, dx, dz, cx, cz, ToneY + 0.0006f, m.Grime, m.Grime, m_C.Asphalt, m_C.Asphalt, 1f);
                    Seed(id, k, 23);
                    if (C(m.Leaf)) Leaves(x, z, N(5, 14), 0.8f, m, Top.Asphalt);
                    if (C(m.Paper * 0.4f)) Papers(x, z, N(1, 3), 0.5f, Top.Asphalt);
                    if (C(0.12f)) Grit(x, z, ChipY, N(3, 8), 0.5f, 0.06f, s_Grit);
                    if (main && Town(Zone(x, z)) && C(0.075f)) Drain(w, (s0 + s1) * 0.5f, edge - side * 0.3f);
                }
        }

        /// <summary>빗물받이: 쇠테와 어두운 구멍, 창살, 그리로 흘러든 자국.</summary>
        void Drain(Way w, float s, float u)
        {
            w.At(s, u, out float x, out float z);
            void Put(float ds, float du, float hs, float hu, float y, Tint c, float tex) { w.At(s + ds, u + du, out float px, out float pz); Plate(px, pz, w.X ? hs : hu, w.X ? hu : hs, 0f, y, c, tex); }
            Blot(x, z, w.X ? 1.5f : 0.45f, w.X ? 0.45f : 1.5f, 0f, 10, StainY, m_C.Asphalt * 0.55f, m_C.Asphalt, 0.8f);
            Put(0f, 0f, 0.52f, 0.25f, PaintY, m_C.Concrete * 0.8f, 0.7f);
            Put(0f, 0f, 0.46f, 0.2f, ChipY, s_Black, 0f);
            for (int k = 0; k < 8; k++) Put(-0.4f + k * 0.114f, 0f, 0.026f, 0.195f, CrackY, new Tint(0.4f, 0.37f, 0.34f), 0.3f);
            Put(0f, 0f, 0.46f, 0.022f, CrackY + 0.0008f, new Tint(0.36f, 0.33f, 0.3f), 0.3f);
        }

        /// <summary>메운 이음매: 길을 따라 구불구불 이어지는 줄과, 드문드문 길을 가로지르는 줄.</summary>
        void Seals(int i, Way w)
        {
            const float Step = 1.3f;
            Range(w, Step, out int a, out int b);
            var tar = m_C.Asphalt * 0.52f;
            int lines = Math.Max(1, (int)(w.Wide / 5f));
            for (int n = 0; n < lines; n++)
            {
                float u0 = w.U0 + w.Wide * (n + 0.5f) / lines + (Hash01(i, n, 61) - 0.5f) * 1.4f;
                float U(float s) => u0 + Wave(i * 7 + n + 9000, s * 0.12f) * 0.5f + Wave(i * 7 + n + 9500, s * 0.7f) * 0.1f;
                for (int k = a; k <= b; k++)
                {
                    float s0 = w.S0 + k * Step, s1 = s0 + Step;
                    if (s1 > w.S1) break;
                    w.At(s0, U(s0), out float x, out float z); w.At(s1, U(s1), out float x1, out float z1);
                    if (!Mine(x, z) || Wave(i * 7 + n + 9900, s0 * 0.035f) * 0.5f + 0.5f > MoodAt(x, z).Seal || TopAt(x, z) != Top.Asphalt || TopAt(x1, z1) != Top.Asphalt) continue;
                    Bar(x, z, x1, z1, 0.05f + 0.03f * Hash01(k, n, 5), 0.05f + 0.03f * Hash01(k + 1, n, 5), ChipY + 0.0008f, tar, tar, 0.25f);
                }
            }
            // 가로지르는 금
            const float Apart = 17f;
            Range(w, Apart, out a, out b);
            for (int k = a; k <= b; k++)
            {
                float at = w.S0 + (k + 0.2f + 0.6f * Hash01(i, k, 63)) * Apart;
                if (at > w.S1 - 1f) break;
                float from = w.U0 + 0.1f, to = Math.Min(w.U1 - 0.1f, from + w.Wide * (Hash01(i, k, 64) < 0.6f ? 1f : 0.55f));
                for (int q = 0; from + q * 0.9f < to; q++)
                {
                    float v0 = from + q * 0.9f, v1 = Math.Min(to, v0 + 0.9f), e0 = Wave(i * 3 + k, v0 * 0.9f) * 0.3f, e1 = Wave(i * 3 + k, v1 * 0.9f) * 0.3f;
                    w.At(at + e0, v0, out float x, out float z); w.At(at + e1, v1, out float x1, out float z1);
                    if (!Mine(x, z) || TopAt(x, z) != Top.Asphalt || TopAt(x1, z1) != Top.Asphalt) continue;
                    Bar(x, z, x1, z1, 0.05f, ChipY + 0.0012f, tar, 0.25f);
                    Seed(i * 5 + k, q, 65);
                    if (C(MoodAt(x, z).Weed * 0.5f)) Sprout(x, z, 0.04f, N(3, 6), F(0.06f, 0.16f));
                }
            }
        }

        /// <summary>닳아 군데군데 떨어져 나간 차선: 길과 같은 색 조각으로 칠을 가린다.</summary>
        void ChipLines(int i, Way w)
        {
            const float Step = 3f;
            Range(w, Step, out int a, out int b);
            bool lanes = w.Wide > 11f;
            for (int k = a; k <= b; k++)
                for (int n = 0; n < (lanes ? 5 : 3); n++)
                {
                    float u = n == 0 ? w.Mid : n == 1 ? w.U0 + 0.35f : n == 2 ? w.U1 - 0.35f : w.Mid + (n == 3 ? -0.25f : 0.25f) * w.Wide;
                    float s = w.S0 + (k + 0.5f) * Step;
                    w.At(s, u, out float x, out float z);
                    if (s > w.S1 || !Mine(x, z)) continue;
                    Seed(i * 11 + n, k, 41);
                    for (int q = N(2, 6); q > 0; q--) Chip(w, s + F(-1.5f, 1.5f), u + F(-0.07f, 0.07f));
                }
        }

        void Chip(Way w, float s, float u)
        {
            w.At(s, u, out float x, out float z);
            if (TopAt(x, z) != Top.Asphalt) return;
            float l = F(0.05f, 0.3f), t = F(0.02f, 0.07f), yaw = (w.X ? 0f : 1.5708f) + F(-0.5f, 0.5f);
            Fleck(x, z, l, t, yaw, 5, 0.35f, ChipY + 0.0004f, m_C.Asphalt, 1f);
        }

        // ── 교차로 ──────────────────────────────

        /// <summary>교차로로 들어오는 한 갈래 (횡단보도가 있는 쪽).</summary>
        struct Arm
        {
            public bool X;
            public float From, Side, U0, U1;
            public int Id;
            public bool Near(float x0, float z0, float x1, float z1)
            {
                float a = Math.Min(From, From + Side * 24f), b = Math.Max(From, From + Side * 24f);
                return X ? a < x1 && b > x0 && U0 < z1 && U1 > z0 : a < z1 && b > z0 && U0 < x1 && U1 > x0;
            }
            public void At(float s, float u, out float x, out float z) { x = X ? s : u; z = X ? u : s; }
        }

        readonly List<Arm> m_Arms = new List<Arm>();

        /// <summary>RaidWorld.DressCrossing 과 같은 자리를 찾는다.</summary>
        void FindArms()
        {
            const float Room = 9f;
            for (int i = 0; i < m_Plan.Roads.Count; i++)
                for (int k = 0; k < m_Plan.Roads.Count; k++)
                {
                    PlanRoad a = m_Plan.Roads[i], b = m_Plan.Roads[k];
                    if (!Main(a) || !Main(b) || a.X1 - a.X0 < a.Z1 - a.Z0 || b.X1 - b.X0 > b.Z1 - b.Z0) continue;
                    if (a.X0 >= b.X1 || a.X1 <= b.X0 || a.Z0 >= b.Z1 || a.Z1 <= b.Z0) continue;
                    if (!Town(Zone((b.X0 + b.X1) * 0.5f, (a.Z0 + a.Z1) * 0.5f))) continue;
                    void Add(bool x, float from, float side, float u0, float u1) => m_Arms.Add(new Arm { X = x, From = from, Side = side, U0 = u0, U1 = u1, Id = m_Arms.Count });
                    if (a.X0 < b.X0 - Room) Add(true, b.X0, -1f, a.Z0, a.Z1);
                    if (a.X1 > b.X1 + Room) Add(true, b.X1, 1f, a.Z0, a.Z1);
                    if (b.Z0 < a.Z0 - Room) Add(false, a.Z0, -1f, b.X0, b.X1);
                    if (b.Z1 > a.Z1 + Room) Add(false, a.Z1, 1f, b.X0, b.X1);
                }
        }

        /// <summary>횡단보도의 닳은 자리와, 들어오는 차로의 마름모와 화살표.</summary>
        void Crossing(Arm a)
        {
            m_S = GroundSurf.Asphalt;
            Seed(a.Id, 3, 71);
            float mid = (a.U0 + a.U1) * 0.5f, half = (a.U1 - a.U0) * 0.5f;
            for (int n = (int)(half * 9f); n > 0; n--)
            {
                float s = a.From + a.Side * F(0.5f, 3f), u = F(a.U0 + 0.4f, a.U1 - 0.4f), l = F(0.08f, 0.42f), t = F(0.04f, 0.13f), yaw = F(0f, 3.14f);
                uint keep = m_R;
                a.At(s, u, out float x, out float z);
                if (Mine(x, z) && TopAt(x, z) == Top.Asphalt) Fleck(x, z, l, t, yaw, 6, 0.32f, ChipY + 0.0004f, m_C.Asphalt, 1f);
                m_R = keep; Next();
            }
            float lane = (a.X ? -a.Side : a.Side) * -1f;
            int lanes = half * 2f > 11f ? 2 : 1;
            for (int n = 0; n < lanes; n++)
            {
                float u = mid + lane * half * (n + 0.5f) / lanes;
                Arrow(a, u, 8.6f, lanes == 1 ? N(0, 3) : n == 0 ? N(0, 2) : 2 - N(0, 2));
                if (n == 0) Diamond(a, mid + lane * half * 0.5f, 17.5f);
            }
        }

        Tint Faded(float k) => Tint.Mix(s_White, m_C.Asphalt, k);

        /// <summary>차로의 화살표 (0 곧장, 1 곧장과 왼쪽, 2 곧장과 오른쪽).</summary>
        void Arrow(Arm a, float u, float back, int kind)
        {
            float s = a.From + a.Side * back, wear = F(0.15f, 0.5f);
            a.At(s, u, out float cx, out float cz);
            if (!Mine(cx, cz) || !Lies(Top.Asphalt, cx, cz, 1.1f, 1.1f)) return;
            a.At(s + a.Side * 2.2f, u, out float ex, out float ez);
            if (TopAt(ex, ez) != Top.Asphalt) return;
            var c = Faded(wear);
            // f: 달리는 쪽, r: 달리는 쪽의 오른쪽
            float fx = a.X ? -a.Side : 0f, fz = a.X ? 0f : -a.Side, rx = fz, rz = -fx;
            void P(float f, float r, out float x, out float z) { x = cx + fx * f + rx * r; z = cz + fz * f + rz * r; }
            void Q(float f0, float r0, float f1, float r1, float f2, float r2, float f3, float r3)
            {
                P(f0, r0, out float ax, out float az); P(f1, r1, out float bx, out float bz); P(f2, r2, out float dx, out float dz); P(f3, r3, out float gx, out float gz);
                Quad(ax, az, bx, bz, dx, dz, gx, gz, PaintY, c, c, c, c, 0.7f);
            }
            Q(-1.9f, -0.09f, 0.7f, -0.09f, 0.7f, 0.09f, -1.9f, 0.09f);
            Q(0.7f, -0.36f, 1.8f, 0f, 1.8f, 0f, 0.7f, 0.36f);
            if (kind > 0)
            {
                float g = kind == 1 ? -1f : 1f;
                Q(-0.95f, g * 0.09f, -0.34f, g * 0.55f, -0.16f, g * 0.55f, -0.6f, g * 0.09f);
                Q(-0.56f, g * 0.55f, -0.25f, g * 1.15f, -0.25f, g * 1.15f, 0.06f, g * 0.55f);
            }
            for (int n = 0; n < 11; n++)
            {
                P(F(-1.9f, 1.6f), F(-0.3f, 0.3f), out float x, out float z);
                Fleck(x, z, F(0.05f, 0.2f), F(0.03f, 0.08f), F(0f, 3.14f), 5, 0.35f, ChipY, m_C.Asphalt, 1f);
            }
        }

        /// <summary>건널목이 가깝다고 알리는 마름모.</summary>
        void Diamond(Arm a, float u, float back)
        {
            float s = a.From + a.Side * back;
            a.At(s, u, out float cx, out float cz);
            a.At(s + a.Side * 2f, u, out float ex, out float ez);
            if (!Mine(cx, cz) || !Lies(Top.Asphalt, cx, cz, 0.9f, 0.9f) || TopAt(ex, ez) != Top.Asphalt) return;
            var c = Faded(F(0.2f, 0.55f));
            for (int k = 0; k < 4; k++)
            {
                float s0 = k == 0 ? 1.6f : k == 2 ? -1.6f : 0f, u0 = k == 1 ? 0.55f : k == 3 ? -0.55f : 0f; int n = (k + 1) % 4;
                float s1 = n == 0 ? 1.6f : n == 2 ? -1.6f : 0f, u1 = n == 1 ? 0.55f : n == 3 ? -0.55f : 0f;
                a.At(s + s0, u + u0, out float ax, out float az); a.At(s + s1, u + u1, out float bx, out float bz);
                Bar(ax, az, bx, bz, 0.13f, PaintY, c, 0.7f);
            }
        }

        // ── 흙길 ───────────────────────────────

        /// <summary>흙길: 깊게 팬 바퀴 자국과 타이어 무늬, 질척한 자리, 흩어진 돌과 잎.</summary>
        IEnumerable<int> Trail(int i, Way w)
        {
            m_S = GroundSurf.Dirt;
            bool ruts = w.Wide >= 4f && w.S1 - w.S0 >= 40f;
            w.At((w.S0 + w.S1) * 0.5f, w.Mid, out float cx, out float cz);
            var zone = Zone(cx, cz);
            bool wet = zone == MapLayout.Marsh;
            var soil = m_C.Dirt;
            var deep = m_Snow ? Tint.Mix(soil, s_Snow, 0.45f) : soil * (wet ? 0.5f : 0.64f);
            if (ruts)
            {
                const float Step = 1.5f;
                Range(w, Step, out int a, out int b);
                for (int k = a; k <= b; k++)
                {
                    float s0 = w.S0 + k * Step, s1 = Math.Min(w.S1, s0 + Step);
                    if (s1 - s0 < 0.1f) continue;
                    foreach (float side in new[] { -0.8f, 0.8f })
                    {
                        int id = i * 2 + (side > 0f ? 1 : 0);
                        float U(float s) => w.Mid + side + Wave(i + 700, s * 0.06f) * Math.Min(0.9f, w.Wide * 0.14f) + Wave(id + 720, s * 0.4f) * 0.07f;
                        float K(float s) => Clamp(0.85f + Wave(id + 740, s * 0.11f) * 0.5f);
                        float H(float s) => 0.27f + 0.07f * Wave(id + 760, s * 0.5f);
                        Ribbon(w, Top.Dirt, s0, s1, U(s0), U(s1), H(s0), H(s1), w.X ? ToneY : ToneY + 0.0003f, soil, deep, K(s0), K(s1));
                        float mid = (s0 + s1) * 0.5f;
                        w.At(mid, U(mid), out float x, out float z);
                        if (!Mine(x, z) || TopAt(x, z) != Top.Dirt) continue;
                        // 눌린 흙의 밝은 둑
                        float lip = side > 0f ? 0.3f : -0.3f;
                        Ribbon(w, Top.Dirt, s0, s1, U(s0) + lip, U(s1) + lip, 0.09f, 0.09f, w.X ? PatchY : PatchY + 0.0003f, soil, soil * 1.22f, K(s0) * 0.8f, K(s1) * 0.8f);
                        if (Wave(id + 780, mid * 0.16f) > 0.1f)
                            for (int q = 0; q < 5; q++)
                            {
                                float s = s0 + (q + 0.5f) * Step / 5f; w.At(s, U(s), out float tx, out float tz);
                                Plate(tx, tz, w.X ? 0.03f : 0.1f, w.X ? 0.1f : 0.03f, 0.4f * (q % 2 * 2 - 1), JointY, deep * (m_Snow ? 0.8f : 0.72f), 0.6f);
                            }
                        Seed(id, k, 81);
                        // 자국에 고인 물
                        if (!m_Snow && C(wet ? 0.3f : 0.07f)) Blot(x, z, w.X ? F(0.5f, 0.75f) : 0.16f, w.X ? 0.16f : F(0.5f, 0.75f), 0f, 9, StainY, s_Puddle * 0.9f, deep, 0f, 0.8f);
                    }
                    if (k % 12 == 0) yield return 3;
                }
            }
            // 질척한 자리와 마른 금, 돌과 잎
            {
                const float Step = 4.2f;
                Range(w, Step, out int a, out int b);
                int rows = Math.Max(1, (int)(w.Wide / 4.5f));
                for (int k = a; k <= b; k++)
                {
                    for (int n = 0; n < rows; n++)
                    {
                        Seed(i, k, 90 + n);
                        float s = w.S0 + (k + F(0.3f, 0.7f)) * Step, u = w.U0 + w.Wide * (n + F(0.2f, 0.8f)) / rows;
                        w.At(s, u, out float x, out float z);
                        if (s > w.S1 || !Mine(x, z) || !Lies(Top.Dirt, x, z, 0.8f, 0.8f)) continue;
                        float roll = Next();
                        if (roll < 0.2f) Blot(x, z, F(0.5f, 1.1f), F(0.3f, 0.6f), F(0f, 3.14f), 10, ToneY + 0.0006f, m_Snow ? Tint.Mix(soil, s_Snow, 0.6f) : soil * F(0.72f, 0.85f), soil, 1f);
                        else if (roll < 0.34f) Blot(x, z, F(0.5f, 1f), F(0.3f, 0.6f), F(0f, 3.14f), 10, ToneY + 0.0006f, soil * 1.16f, soil, 1f);
                        else if (roll < 0.42f && !wet) Net(x, z, 0f, F(0.5f, 0.8f), F(0.4f, 0.7f), soil, CrackY);
                        else if (roll < 0.52f) Prints(x, z, F(0f, 6.28f), N(5, 10), StainY, Top.Dirt, soil * 0.62f);
                        if (C(0.35f)) Grit(x, z, 0.04f, N(3, 9), 1f, 0.09f, s_Grit);
                        var m = MoodAt(x, z);
                        if (C(m.Leaf)) Leaves(x, z, N(4, 11), 1.1f, m, Top.Dirt);
                    }
                    if (k % 6 == 0) yield return 3;
                }
            }
        }

        /// <summary>좌우로 번갈아 난 발자국.</summary>
        void Prints(float x, float z, float yaw, int n, float y, Top on, Tint c)
        {
            float turn = F(-0.1f, 0.1f);
            for (int k = 0; k < n; k++)
            {
                float dx = Cos(yaw), dz = Sin(yaw), g = k % 2 == 0 ? 0.12f : -0.12f, px = x - dz * g, pz = z + dx * g;
                if (on != Top.Other && TopAt(px, pz) != on) return;
                // 앞꿈치와 뒤꿈치
                Spot(px + dx * 0.05f, pz + dz * 0.05f, 0.085f, 0.05f, yaw, 7, 0.06f, y, c, 0.5f);
                Plate(px - dx * 0.095f, pz - dz * 0.095f, 0.04f, 0.04f, yaw, y, c, 0.5f);
                x += dx * 0.36f; z += dz * 0.36f; yaw += turn;
            }
        }

        // ── 눈밭 ───────────────────────────────

        /// <summary>눈 덮인 맨땅에서 제 빛깔이 보이게 크게 눕힌 법선 (셰이더는 위를 보는 면만 눈으로 덮는다).</summary>
        const float LeanX = 0.473f, LeanY = 0.263f, LeanZ = 0.841f;

        /// <summary>길에서 벗어나 눈밭을 돌아간 차의 바퀴 자국.</summary>
        IEnumerable<int> SnowTracks()
        {
            m_S = GroundSurf.Dirt;
            var tone = new Tint(0.58f, 0.65f, 0.76f);
            for (int i = 0; i < m_Plan.Roads.Count; i++)
            {
                var r = m_Plan.Roads[i];
                if (Math.Max(r.X1 - r.X0, r.Z1 - r.Z0) < 30f || r.X0 - 20f > m_X1 || r.X1 + 20f < m_X0 || r.Z0 - 20f > m_Z1 || r.Z1 + 20f < m_Z0) continue;
                var w = new Way(r);
                const float Apart = 34f;
                for (int k = 0; w.S0 + (k + 1) * Apart < w.S1; k++)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Seed(i, k, side > 0f ? 101 : 102);
                        if (C(0.3f)) continue;
                        float s = w.S0 + k * Apart + F(0f, 8f), len = F(18f, 32f), far = F(3.5f, 11f), edge = side > 0f ? w.U1 : w.U0;
                        const int Parts = 30;
                        foreach (float off in new[] { -0.78f, 0.78f })
                        {
                            bool had = false; float px = 0f, pz = 0f;
                            for (int q = 0; q <= Parts; q++)
                            {
                                float t = q / (float)Parts, h = Sin(t * 3.1416f);
                                w.At(s + t * len - off * Cos(t * 3.1416f) * side * 0.5f, edge + side * (h * far - 0.4f + off * 0.9f), out float x, out float z);
                                bool ok = TopAt(x, z) == Top.Bare && !m_Plan.HitsItem(x, z, 0.2f) && !m_Plan.OnPath(x, z, 0.4f);
                                if (ok && had && Mine((x + px) * 0.5f, (z + pz) * 0.5f)) Pressed(px, pz, x, z, tone, q);
                                had = ok; px = x; pz = z;
                            }
                        }
                    }
                yield return 3;
            }
        }

        /// <summary>눈에 눌린 바퀴 자국 한 토막과 그 무늬.</summary>
        void Pressed(float ax, float az, float bx, float bz, Tint c, int q)
        {
            float dx = bx - ax, dz = bz - az, l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 0.01f) return;
            dx /= l; dz /= l;
            void Strip(float x0, float z0, float x1, float z1, float half, float y, Tint t)
            {
                float sx = dz * half, sz = -dx * half;
                int i = m_Pen.Vert(m_S, x0 - sx, y, z0 - sz, LeanX, LeanY, LeanZ, t, 0.2f);
                m_Pen.Vert(m_S, x1 - sx, y, z1 - sz, LeanX, LeanY, LeanZ, t, 0.2f); m_Pen.Vert(m_S, x1 + sx, y, z1 + sz, LeanX, LeanY, LeanZ, t, 0.2f); m_Pen.Vert(m_S, x0 + sx, y, z0 + sz, LeanX, LeanY, LeanZ, t, 0.2f);
                Close4(i, true);
            }
            Strip(ax, az, bx, bz, 0.13f, 0.0256f, c * 1.06f);
            int n = Math.Max(1, (int)(l / 0.22f));
            for (int k = 0; k < n; k++) { float t = (k + 0.25f) * l / n; Strip(ax + dx * t, az + dz * t, ax + dx * (t + 0.07f), az + dz * (t + 0.07f), 0.11f, 0.0268f, c * 0.84f); }
        }
    }
}
