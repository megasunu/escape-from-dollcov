using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 작은 집 바깥벽의 모양. 벽의 결·모서리·창 둘레·기댄 것의 몸은 <see cref="Coarse"/> 가 그려 멀리서도 보이고,
    /// 낱장 벽돌과 못, 꽃과 금 따위는 <see cref="Fine"/> 가 그려 가까이에서만 보인다.
    /// 좌표는 밖에서 본 벽 기준(<see cref="WallPoint"/>)이고, 벽 겉면에서 5cm 안쪽은 결, 그보다 나온 것은 덧댄 것이다.
    /// </summary>
    public sealed partial class HouseShapes
    {
        static readonly WallPoint s_Out = new WallPoint(0f, 0f, 1f), s_Up = new WallPoint(0f, 1f, 0f), s_Down = new WallPoint(0f, -1f, 0f);
        static readonly Tint Iron = new Tint(0.19f, 0.2f, 0.21f), Steel = new Tint(0.47f, 0.5f, 0.51f), Rust = new Tint(0.45f, 0.26f, 0.15f), Dark = new Tint(0.09f, 0.085f, 0.08f), Wood = new Tint(0.44f, 0.32f, 0.21f), Grey = new Tint(0.5f, 0.47f, 0.41f),
            Snow = new Tint(0.84f, 0.88f, 0.93f), White = new Tint(0.84f, 0.83f, 0.78f), Stone = new Tint(0.55f, 0.54f, 0.5f), Leaf = new Tint(0.27f, 0.4f, 0.2f), Clay = new Tint(0.62f, 0.36f, 0.24f), Lamp = new Tint(1f, 0.86f, 0.58f), End = new Tint(0.72f, 0.56f, 0.37f), Straw = new Tint(0.76f, 0.62f, 0.37f);
        static readonly Tint[] s_Petal = { new Tint(0.78f, 0.3f, 0.34f), new Tint(0.88f, 0.76f, 0.36f), new Tint(0.84f, 0.8f, 0.78f), new Tint(0.6f, 0.42f, 0.68f) };

        readonly IFacadePen m_Pen;
        HouseFace m;
        Random m_R;

        public HouseShapes(IFacadePen pen) { m_Pen = pen; }

        float Rnd(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
        bool Luck(float p) => m_R.NextDouble() < p;
        static float Hold(float v, float a, float b) => v < a ? a : v > b ? b : v;
        static Tint Mix(Tint a, Tint b, float t) => Tint.Mix(a, b, t);

        void Box(float u, float y, float o, float w, float h, float d, Tint c, float tex = 0.2f) => m_Pen.Box(new WallPoint(u, y, o), w, h, d, c, tex);
        void Beam(float u0, float y0, float o0, float u1, float y1, float o1, float thick, Tint c) => m_Pen.Beam(new WallPoint(u0, y0, o0), new WallPoint(u1, y1, o1), thick, c);
        /// <summary>밖을 보는 얇은 네모.</summary>
        void Flat(float u0, float y0, float u1, float y1, float o, Tint c, float tex = 0f) => Slope(u0, u1, y0, o, y1, o, c, tex);
        /// <summary>벽을 따라 뻗은 비탈: 아래(y0, o0)에서 위(y1, o1)까지.</summary>
        void Slope(float u0, float u1, float y0, float o0, float y1, float o1, Tint c, float tex = 0f)
        {
            if (u1 - u0 < 0.004f) return;
            // 바깥쪽: 비탈에 수직이고 벽에서 멀어지는 쪽
            m_Pen.Quad(new WallPoint(u0, y0, o0), new WallPoint(u0, y1, o1), new WallPoint(u1, y1, o1), new WallPoint(u1, y0, o0), new WallPoint(0f, o0 - o1, Math.Max(0.0001f, y1 - y0)), c, tex);
        }
        /// <summary>위를 보는 비탈 지붕과 그 아랫면, 앞 끝의 두께.</summary>
        void Shed(float u0, float u1, float y0, float o0, float y1, float o1, float thick, Tint c, Tint edge, float tex = 0.4f)
        {
            m_Pen.Quad(new WallPoint(u0, y0, o0), new WallPoint(u0, y1, o1), new WallPoint(u1, y1, o1), new WallPoint(u1, y0, o0), s_Up, c, tex);
            m_Pen.Quad(new WallPoint(u0, y0 - thick, o0), new WallPoint(u0, y1 - thick, o1), new WallPoint(u1, y1 - thick, o1), new WallPoint(u1, y0 - thick, o0), s_Down, edge * 0.7f, tex);
            m_Pen.Quad(new WallPoint(u0, y0 - thick, o0), new WallPoint(u0, y0, o0), new WallPoint(u1, y0, o0), new WallPoint(u1, y0 - thick, o0), s_Out, edge, tex * 0.5f);
            foreach (float s in new[] { -1f, 1f })
            {
                float u = s < 0f ? u0 : u1;
                m_Pen.Quad(new WallPoint(u, y0 - thick, o0), new WallPoint(u, y0, o0), new WallPoint(u, y1, o1), new WallPoint(u, y1 - thick, o1), new WallPoint(s, 0f, 0f), edge, tex * 0.5f);
            }
        }
        void Line(float u0, float y0, float u1, float y1, float t, float o, Tint c)
        {
            float du = u1 - u0, dy = y1 - y0, n = (float)Math.Sqrt(du * du + dy * dy);
            if (n < 0.004f) return;
            float su = -dy / n * t * 0.5f, sy = du / n * t * 0.5f;
            m_Pen.Quad(new WallPoint(u0 - su, y0 - sy, o), new WallPoint(u0 + su, y0 + sy, o), new WallPoint(u1 + su, y1 + sy, o), new WallPoint(u1 - su, y1 - sy, o), s_Out, c, 0f);
        }
        /// <summary>벽을 보고 선 고리 (바퀴).</summary>
        void Ring(float u, float y, float o, float r, float t, int n, Tint c)
        {
            for (int i = 0; i < n; i++)
            {
                double a = Math.PI * 2 * i / n, b = Math.PI * 2 * (i + 1) / n;
                Line(u + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, u + (float)Math.Cos(b) * r, y + (float)Math.Sin(b) * r, t, o, c);
            }
        }
        /// <summary>벽을 보는 둥근 판.</summary>
        void Disc(float u, float y, float o, float r, int n, Tint c)
        {
            WallPoint P(int i) => new WallPoint(u + (float)Math.Cos(Math.PI * 2 * i / n) * r, y + (float)Math.Sin(Math.PI * 2 * i / n) * r, o);
            for (int i = 1; i + 1 < n; i += 2) m_Pen.Quad(P(0), P(i), P(i + 1), P(Math.Min(i + 2, n)), s_Out, c, 0f);
        }
        /// <summary>세로로 선 반쪽 통: 벽 쪽은 그리지 않는다. bulge 는 배가 부른 정도.</summary>
        void Tub(float u, float y0, float y1, float o, float r, float bulge, Tint c, Tint top, float tex = 0.3f, int n = 5, int rows = 2)
        {
            float R(float k) => r + bulge * (1f - (2f * k - 1f) * (2f * k - 1f));
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < n; i++)
                {
                    float k0 = j / (float)rows, k1 = (j + 1f) / rows; double a = Math.PI * i / n, b = Math.PI * (i + 1) / n;
                    WallPoint P(double t, float k) => new WallPoint(u - (float)Math.Cos(t) * R(k), y0 + (y1 - y0) * k, o + (float)Math.Sin(t) * R(k));
                    double mid = (a + b) * 0.5;
                    m_Pen.Quad(P(a, k0), P(a, k1), P(b, k1), P(b, k0), new WallPoint(-(float)Math.Cos(mid), 0f, (float)Math.Sin(mid)), c, tex);
                }
            for (int i = 1; i + 1 <= n; i += 2)
            {
                WallPoint Q(int t) { double a = Math.PI * Math.Min(t, n) / n; return new WallPoint(u - (float)Math.Cos(a) * r, y1, o + (float)Math.Sin(a) * r); }
                m_Pen.Quad(Q(0), Q(i), Q(i + 1), Q(i + 2), s_Up, top, 0f);
            }
        }

        // ── 창을 비운 줄 ─────────────────────

        readonly List<(float a, float b)> m_Spans = new List<(float, float)>();
        /// <summary>y0~y1 줄에서 창(창틀까지)에 걸리지 않는 구간들.</summary>
        List<(float a, float b)> Spans(float y0, float y1, float a, float b)
        {
            m_Spans.Clear();
            float at = a;
            foreach (var w in m.Windows)
            {
                var p = w.Pane;
                if (p.Y0 - 0.1f >= y1 - 0.01f || p.Y1 + 0.1f <= y0 + 0.01f) continue;
                if (p.U0 - 0.1f > at) m_Spans.Add((at, Math.Min(b, p.U0 - 0.1f)));
                at = Math.Max(at, p.U1 + 0.1f);
            }
            if (b > at) m_Spans.Add((at, b));
            return m_Spans;
        }

        float L => -m.Wall.Len * 0.5f;
        float R1 => m.Wall.Len * 0.5f;
        /// <summary>지붕 바로 밑 (윗면 테두리 아래).</summary>
        float Top => m.Wall.Height - 0.12f;
        bool CornerL => !m.Wall.DoorLeft;
        bool CornerR => !m.Wall.DoorRight;

        /// <summary>창 아래와 위에서 줄이 끊기도록 벽을 나눈다.</summary>
        void Courses(float from, float high, Action<float, float, int> row)
        {
            var cuts = new List<float> { from };
            foreach (var w in m.Windows) { if (!cuts.Contains(w.Pane.Y0 - 0.1f) && w.Pane.Y0 - 0.1f > from + 0.1f) cuts.Add(w.Pane.Y0 - 0.1f); if (!cuts.Contains(w.Pane.Y1 + 0.1f) && w.Pane.Y1 + 0.1f < Top - 0.1f) cuts.Add(w.Pane.Y1 + 0.1f); }
            cuts.Add(Top);
            cuts.Sort();
            int k = 0;
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1];
                int n = Math.Max(1, (int)Math.Round((b - a) / high));
                for (int j = 0; j < n; j++) row(a + (b - a) * j / n, a + (b - a) * (j + 1) / n, k++);
            }
        }

        // ── 벽의 결과 모서리 (멀리서도 보이는 것) ─────────────────────

        public void Coarse(HouseFace f)
        {
            if (f.Style == HouseStyle.None) return;
            m = f; m_R = new Random(f.Seed);
            switch (f.Style)
            {
                case HouseStyle.Log: Logs(); break;
                case HouseStyle.Stone: Rubble(); break;
                case HouseStyle.Stilt: Boards(); break;
                case HouseStyle.Tin: Sheets(); break;
                case HouseStyle.Barrack: Barrack(); break;
                case HouseStyle.Bungalow: Clapboards(); break;
                case HouseStyle.Town: TownBricks(); break;
                case HouseStyle.Works: Piers(); break;
                default: ShopFront(); break;
            }
            foreach (var w in f.Windows) { m_R = new Random(w.Seed); WindowBody(w); }
            foreach (var p in f.Parts) { m_R = new Random(p.Seed); Leaning(p); }
        }

        Tint Body => m.Paint.Body;
        Tint Trim => m.Paint.Trim;

        void Logs()
        {
            // 밑돌: 띠 위에 굵은 돌을 늘어놓는다
            for (float u = L; u < R1 - 0.15f;) { float w = Math.Min(R1 - u, Rnd(0.42f, 0.8f)); Flat(u + 0.02f, 0.05f, u + w - 0.02f, m.BandH - Rnd(0.02f, 0.1f), 0.05f, m.Paint.Band * Rnd(0.75f, 1.3f), 0.25f); u += w; }
            Courses(m.BandH, 0.29f, (y0, y1, k) =>
            {
                var c = Body * Rnd(0.84f, 1.16f);
                float mid = y0 + (y1 - y0) * 0.5f;
                foreach (var (a, b) in Spans(y0, y1, L, R1)) { Slope(a, b, y0 + 0.02f, 0.008f, mid, 0.05f, c * 0.92f, 0.35f); Slope(a, b, mid, 0.05f, y1, 0.008f, c * 1.08f, 0.35f); Flat(a, y0 - 0.014f, b, y0 + 0.02f, 0.009f, c * 0.3f); }
                // 모서리에서 엇갈려 튀어나온 통나무 끝: 만나는 두 벽이 한 단씩 번갈아 내민다
                if ((k % 2 == 0) != m_Long) return;
                foreach (int s in new[] { -1, 1 })
                {
                    if (!(s < 0 ? CornerL : CornerR)) continue;
                    float u = s * (R1 + 0.24f), h = (y1 - y0) * 0.86f;
                    Box(u, mid, -0.14f, 0.3f, h, 0.24f, c * 0.95f, 0.35f);
                    float e = u + s * 0.152f;
                    m_Pen.Quad(new WallPoint(e, mid - h * 0.4f, -0.24f), new WallPoint(e, mid + h * 0.4f, -0.24f), new WallPoint(e, mid + h * 0.4f, -0.04f), new WallPoint(e, mid - h * 0.4f, -0.04f), new WallPoint(s, 0f, 0f), End * Rnd(0.85f, 1.05f), 0.1f);
                }
            });
        }
        /// <summary>이 벽의 통나무가 짝수 단에서 모서리 밖으로 나가는지.</summary>
        bool m_Long;
        public HouseShapes Along(bool alongX) { m_Long = alongX; return this; }

        void Rubble()
        {
            // 큰 돌 몇 장만 도드라지게: 나머지는 바탕 돌무늬에 맡긴다
            Courses(0.03f, 0.37f, (y0, y1, k) =>
            {
                foreach (var (a, b) in new List<(float, float)>(Spans(y0, y1, L, R1)))
                    for (float u = a - (k % 2) * 0.18f; u < b - 0.12f;)
                    {
                        float w = Rnd(0.38f, 0.82f), s = Math.Max(a, u) + 0.02f, e = Math.Min(b, u + w) - 0.02f;
                        u += w;
                        if (e - s < 0.12f || Luck(0.4f)) continue;
                        var c = Mix(Body * Rnd(0.72f, 1.26f), m.Paint.Accent, y0 < 0.6f && Luck(0.4f) ? 0.4f : Luck(0.1f) ? 0.22f : 0f);
                        // 네 귀가 고르지 않은 돌
                        float j = 0.04f;
                        m_Pen.Quad(new WallPoint(s + Rnd(0f, j), y0 + 0.02f + Rnd(0f, j), 0.045f), new WallPoint(s + Rnd(0f, j), y1 - 0.02f - Rnd(0f, j), 0.04f), new WallPoint(e - Rnd(0f, j), y1 - 0.02f - Rnd(0f, j), 0.04f), new WallPoint(e - Rnd(0f, j), y0 + 0.02f + Rnd(0f, j), 0.045f), s_Out, c, 0.45f);
                    }
            });
            Quoins(0.44f, 0.3f, 0.36f, Body * 1.18f, 0.07f);
        }

        /// <summary>모서리 돌: 길고 짧은 돌을 번갈아 쌓는다.</summary>
        void Quoins(float big, float small, float high, Tint c, float deep)
        {
            foreach (int s in new[] { -1, 1 })
            {
                if (!(s < 0 ? CornerL : CornerR)) continue;
                int n = (int)((Top - 0.02f) / high);
                float h = (Top - 0.02f) / n;
                for (int i = 0; i < n; i++)
                {
                    float w = (i + (m_Long ? 1 : 0)) % 2 == 0 ? big : small;
                    Box(s * (R1 + 0.15f + deep - 0.01f - w * 0.5f), (i + 0.5f) * h, deep * 0.5f - 0.02f, w, h - 0.035f, deep + 0.04f, c * Rnd(0.9f, 1.08f), 0.3f);
                }
            }
        }

        void Boards()
        {
            // 물 위로 들린 집: 어두운 밑 빈틈, 말뚝과 엇댄 버팀목
            float foot = Math.Min(0.52f, m.BandH + 0.02f);
            Flat(L, 0f, R1, foot, 0.036f, m.Paint.Band * 0.6f);
            Box(0f, foot, 0.06f, m.Wall.Len + 0.16f, 0.12f, 0.12f, Trim * 0.9f, 0.4f);
            int n = Math.Max(1, (int)(m.Wall.Len / 1.5f));
            for (int i = 0; i <= n; i++)
            {
                float u = L + 0.1f + (m.Wall.Len - 0.2f) * i / n;
                Box(u, foot * 0.5f, 0.1f, 0.16f, foot, 0.16f, Trim * Rnd(0.75f, 1f), 0.4f);
                if (i < n && i % 2 == 0) { float e = L + 0.1f + (m.Wall.Len - 0.2f) * (i + 1) / n; Line(u, 0.03f, e, foot - 0.05f, 0.06f, 0.08f, Trim * 0.8f); Line(u, foot - 0.05f, e, 0.03f, 0.06f, 0.075f, Trim * 0.7f); }
            }
            // 세로 널: 빛깔이 제각각이고 몇 장은 새것이나 칠한 것
            float y0 = foot + 0.05f;
            for (float u = L; u < R1 - 0.04f;)
            {
                float w = Math.Min(R1 - u, Rnd(0.2f, 0.3f)), low = Rnd(0f, 0.07f);
                var c = Luck(0.07f) ? Mix(Body, m.Paint.Accent, 0.55f) : Luck(0.07f) ? Body * 1.28f : Body * Rnd(0.76f, 1.12f);
                Column(u + 0.012f, u + w - 0.012f, y0 - low, Top, 0.036f, c, 0.45f);
                u += w;
            }
            foreach (int s in new[] { -1, 1 }) if (s < 0 ? CornerL : CornerR) Box(s * (R1 + 0.11f), (Top + y0) * 0.5f, 0.02f, 0.16f, Top - y0, 0.1f, Trim, 0.4f);
        }

        /// <summary>창을 비우고 세운 띠.</summary>
        void Column(float u0, float u1, float y0, float y1, float o, Tint c, float tex)
        {
            float at = y0;
            foreach (var w in m.Windows)
            {
                var p = w.Pane;
                if (u1 <= p.U0 - 0.1f || u0 >= p.U1 + 0.1f) continue;
                // 창에 조금 걸친 띠는 창 쪽을 깎지 않고 위아래로만 나눈다
                if (p.Y0 - 0.1f > at) Flat(u0, at, u1, p.Y0 - 0.1f, o, c, tex);
                at = p.Y1 + 0.1f;
            }
            if (y1 > at) Flat(u0, at, u1, y1, o, c, tex);
        }

        void Sheets()
        {
            // 골함석: 이어 붙인 판마다 빛깔이 다르고, 둥근 갈빗대가 벽을 나눈다
            int n = Math.Max(1, (int)Math.Round(m.Wall.Len / 1.05f));
            for (int i = 0; i < n; i++)
            {
                float a = L + m.Wall.Len * i / n, b = L + m.Wall.Len * (i + 1) / n;
                if (!Luck(0.55f)) continue;
                Column(a, b, m.BandH, Top, 0.012f, Body * (Luck(0.5f) ? Rnd(0.8f, 0.92f) : Rnd(1.06f, 1.16f)), 0.8f);
            }
            int ribs = Math.Max(1, (int)Math.Round(m.Wall.Len / 2.4f));
            for (int i = 0; i <= ribs; i++)
            {
                float u = L + m.Wall.Len * i / ribs;
                if (i == 0 && !CornerL || i == ribs && !CornerR) continue;
                if (i > 0 && i < ribs && Blocks(u, 0.16f)) continue;
                // 아래는 땅으로 벌어진 발
                float s = i == 0 ? L - 0.06f : i == ribs ? R1 + 0.06f : u;
                Box(s, Top * 0.5f, 0.05f, 0.15f, Top, 0.1f, Trim, 0.3f); Box(s, 0.09f, 0.1f, 0.26f, 0.18f, 0.2f, m.Paint.Band * 1.1f, 0.3f);
            }
            // 칠한 띠 하나: 멀리서 막사를 알아본다
            foreach (var (a, b) in Spans(2.52f, 2.66f, L, R1)) Flat(a, 2.52f, b, 2.66f, 0.016f, m.Paint.Accent, 0.3f);
            // 눈 더미에 묻힌 밑단
            for (float u = L; u < R1 - 0.1f;) { float w = Math.Min(R1 - u, Rnd(0.5f, 1.1f)), h = Rnd(0.1f, 0.3f); Slope(u, u + w, 0f, 0.28f, h, 0.04f, Snow * Rnd(0.95f, 1.02f)); u += w; }
        }

        /// <summary>u 둘레에 창이나 기댄 것이 있는지.</summary>
        bool Blocks(float u, float half)
        {
            foreach (var w in m.Windows) if (w.Room.U0 - half < u && w.Room.U1 + half > u) return true;
            foreach (var p in m.Parts) if (p.Rect.U0 - half < u && p.Rect.U1 + half > u) return true;
            return false;
        }

        void Barrack()
        {
            Quoins(0.34f, 0.34f, 0.8f, m.Paint.Band * 1.1f, 0.08f);
            foreach (var (a, b) in new List<(float, float)>(Spans(2.5f, 2.62f, L, R1))) Box((a + b) * 0.5f, 2.56f, 0.03f, b - a, 0.12f, 0.06f, Trim, 0.3f);
            for (float u = L; u < R1 - 0.1f;) { float w = Math.Min(R1 - u, Rnd(0.6f, 1.3f)), h = Rnd(0.14f, 0.4f); Slope(u, u + w, 0f, 0.3f, h, 0.04f, Snow * Rnd(0.95f, 1.02f)); u += w; }
        }

        void Clapboards()
        {
            // 가로로 겹친 널: 단마다 아래가 조금 들려 그늘이 진다
            Courses(m.BandH, 0.27f, (y0, y1, k) =>
            {
                var c = Body * (k % 2 == 0 ? 1.02f : 0.95f);
                foreach (var (a, b) in Spans(y0, y1, L, R1)) { Slope(a, b, y0 + 0.022f, 0.036f, y1, 0.008f, c, 0.25f); Flat(a, y0 - 0.004f, b, y0 + 0.022f, 0.012f, Body * 0.48f); }
            });
            // 대나무를 엮은 밑단
            for (float u = L + 0.07f; u < R1; u += 0.19f) Flat(u - 0.08f, 0f, u + 0.08f, m.BandH - 0.03f, 0.042f, Trim * (Luck(0.5f) ? 0.95f : 1.12f) * Rnd(0.92f, 1.06f), 0.2f);
            Box(0f, m.BandH, 0.05f, m.Wall.Len + 0.1f, 0.07f, 0.08f, Trim * 0.8f, 0.2f);
            foreach (int s in new[] { -1, 1 })
            {
                if (!(s < 0 ? CornerL : CornerR)) continue;
                Box(s * (R1 + 0.1f), Top * 0.5f, 0.03f, 0.2f, Top, 0.14f, White, 0.15f);
            }
        }

        void TownBricks()
        {
            Quoins(0.46f, 0.3f, 0.3f, Mix(Trim, Stone, 0.25f), 0.05f);
            // 밑돌 위의 물끊기 턱과 창 위 벽돌 띠
            Box(0f, m.BandH + 0.02f, 0.04f, m.Wall.Len + 0.02f, 0.07f, 0.1f, Mix(Trim, Stone, 0.4f), 0.3f);
            foreach (var (a, b) in new List<(float, float)>(Spans(2.62f, 2.76f, L, R1))) Box((a + b) * 0.5f, 2.69f, 0.025f, b - a, 0.13f, 0.06f, Mix(Body, Trim, 0.35f), 0.5f);
        }

        void Piers()
        {
            // 벽돌 기둥: 창 사이마다 벽을 받치고, 위에는 내쌓은 벽돌 턱
            var at = new List<float>();
            if (CornerL) at.Add(L + 0.1f);
            if (CornerR) at.Add(R1 - 0.1f);
            int n = (int)Math.Floor((m.Wall.Len - 0.8f) / 4.6f);
            if (m.Wall.Windows == 2) for (int i = 1; i < n; i++) at.Add(L + m.Wall.Len * i / n);
            foreach (float u in at)
            {
                if (Math.Abs(u) < R1 - 0.2f && Blocks(u, 0.2f)) continue;
                float w = Math.Abs(u) < R1 - 0.2f ? 0.44f : 0.5f;
                Box(u, Top * 0.5f, 0.06f, w, Top, 0.16f, Body * 0.9f, 1f); Box(u, 0.24f, 0.07f, w + 0.1f, 0.48f, 0.2f, m.Paint.Band, 0.5f); Box(u, Top - 0.1f, 0.08f, w + 0.1f, 0.14f, 0.2f, Trim, 0.4f);
            }
            Box(0f, Top - 0.05f, 0.05f, m.Wall.Len, 0.1f, 0.12f, Body * 1.1f, 0.8f);
            // 기둥 옆을 타고 내려오는 홈통
            foreach (int s in new[] { -1, 1 }) if ((s < 0 ? CornerL : CornerR) && m.Wall.Len > 3f) { Box(s * (R1 - 0.43f), Top * 0.5f, 0.07f, 0.1f, Top, 0.1f, Steel * 0.72f, 0.2f); Box(s * (R1 - 0.43f), Top - 0.14f, 0.1f, 0.26f, 0.22f, 0.18f, Steel * 0.65f, 0.2f); }
            // 그을음: 처마 밑이 검다
            for (float u = L + 0.3f; u < R1 - 0.3f;) { float w = Rnd(0.3f, 0.7f); foreach (var (a, b) in Spans(Top - 0.4f, Top - 0.12f, u, Math.Min(R1 - 0.3f, u + w))) Flat(a, Top - Rnd(0.2f, 0.4f), b, Top - 0.1f, 0.006f, Body * 0.68f, 1f); u += w; }
        }

        void ShopFront()
        {
            // 타일 밑단, 색 띠를 두른 이마, 기둥머리가 있는 얇은 기둥
            var tile = Mix(m.Paint.Accent, White, 0.12f);
            float h = Math.Min(0.84f, m.BandH);
            for (float u = L; u < R1 - 0.02f; u += 0.42f) Flat(u + 0.012f, 0.13f, Math.Min(R1, u + 0.42f) - 0.012f, h, 0.038f, tile * Rnd(0.82f, 1.08f), 0.05f);
            Box(0f, h + 0.01f, 0.05f, m.Wall.Len + 0.02f, 0.07f, 0.1f, Trim, 0.15f);
            Box(0f, Top - 0.06f, 0.06f, m.Wall.Len + 0.1f, 0.12f, 0.16f, Trim, 0.15f);
            foreach (var (a, b) in new List<(float, float)>(Spans(Top - 0.34f, Top - 0.13f, L, R1))) Flat(a, Top - 0.34f, b, Top - 0.13f, 0.012f, m.Paint.Accent, 0.1f);
            foreach (int s in new[] { -1, 1 })
            {
                if (!(s < 0 ? CornerL : CornerR)) continue;
                float u = s * (R1 - 0.02f);
                Box(u, Top * 0.5f, 0.03f, 0.34f, Top, 0.1f, Trim * 0.94f, 0.15f); Box(u, 0.2f, 0.05f, 0.42f, 0.4f, 0.14f, m.Paint.Accent * 0.6f, 0.1f); Box(u, Top - 0.24f, 0.05f, 0.42f, 0.12f, 0.14f, Trim, 0.1f);
            }
        }

        // ── 창 ─────────────────────

        void WindowBody(HouseWindow w)
        {
            var p = w.Pane;
            float u = (p.U0 + p.U1) * 0.5f, y = (p.Y0 + p.Y1) * 0.5f, ww = p.U1 - p.U0, wh = p.Y1 - p.Y0;
            bool strip = m.Wall.Windows == 2;
            switch (m.Style)
            {
                case HouseStyle.Log:
                    Casing(p, 0.13f, 0.08f, Trim * 1.2f); Shutters(w, 0);
                    break;
                case HouseStyle.Stone:
                    Box(u, p.Y1 + 0.17f, 0.05f, ww + 0.42f, 0.2f, 0.12f, m.Paint.Frame, 0.4f); Box(u, p.Y0 - 0.1f, 0.08f, ww + 0.3f, 0.1f, 0.2f, Body * 1.25f, 0.4f);
                    for (int i = 1; i < (strip ? 7 : 4); i++) Box(p.U0 + ww * i / (strip ? 7f : 4f), y, 0.05f, 0.028f, wh, 0.028f, Iron, 0f);
                    break;
                case HouseStyle.Stilt:
                    Casing(p, 0.1f, 0.07f, m.Paint.Frame);
                    if (!strip && !w.Boarded && p.Y1 + 0.3f < Top && Luck(0.6f))
                    {
                        // 위에 경첩을 달아 막대로 받친 덧문
                        Shed(p.U0 - 0.06f, p.U1 + 0.06f, p.Y1 - 0.02f, 0.3f, p.Y1 + 0.2f, 0.06f, 0.03f, m.Paint.Accent * 0.9f, m.Paint.Accent * 0.7f, 0.3f);
                        foreach (float s in new[] { p.U0 + 0.05f, p.U1 - 0.05f }) Beam(s, p.Y0 + 0.5f, 0.06f, s, p.Y1 - 0.04f, 0.28f, 0.03f, Grey);
                    }
                    else Shutters(w, 0);
                    break;
                case HouseStyle.Tin:
                    Casing(p, 0.09f, 0.08f, m.Paint.Accent * 0.72f);
                    Shed(p.U0 - 0.14f, p.U1 + 0.14f, p.Y1 + 0.12f, 0.24f, Math.Min(Top, p.Y1 + 0.24f), 0.03f, 0.03f, Snow, Trim, 0.2f);
                    Slope(p.U0 - 0.08f, p.U1 + 0.08f, p.Y0 - 0.02f, 0.14f, p.Y0 + 0.1f, 0.03f, Snow);
                    if (!strip) Shutters(w, 3);
                    break;
                case HouseStyle.Barrack:
                    Box(u, p.Y1 + 0.17f, 0.05f, ww + 0.4f, 0.18f, 0.12f, Trim, 0.3f); Box(u, p.Y0 - 0.1f, 0.08f, ww + 0.3f, 0.1f, 0.2f, Trim, 0.3f);
                    Slope(p.U0 - 0.12f, p.U1 + 0.12f, p.Y0 - 0.05f, 0.17f, p.Y0 + 0.08f, 0.03f, Snow); Shutters(w, 3);
                    break;
                case HouseStyle.Bungalow:
                    Casing(p, 0.12f, 0.06f, White); Shutters(w, 1);
                    if (!strip && p.Y1 + 0.3f < Top)
                    {
                        // 반쯤 걷어 올린 대발
                        Box(u, p.Y1 + 0.16f, 0.12f, ww + 0.34f, 0.13f, 0.13f, Straw * 0.95f, 0.5f);
                        if (!w.Boarded) Flat(p.U0 + 0.03f, p.Y1 - wh * 0.2f, p.U1 - 0.03f, p.Y1 + 0.1f, 0.07f, Straw * 0.86f, 0.5f);
                    }
                    break;
                case HouseStyle.Town:
                    if (strip) { Casing(p, 0.1f, 0.06f, Trim); break; }
                    // 벽돌을 부채꼴로 세운 창머리와 이맛돌
                    for (int i = -3; i <= 3; i++)
                    {
                        float a = u + i * (ww + 0.2f) / 7f, half = (ww + 0.2f) / 14f - 0.008f, lean = i * 0.022f;
                        m_Pen.Quad(new WallPoint(a - half, p.Y1 + 0.09f, 0.052f), new WallPoint(a - half + lean, p.Y1 + 0.33f - Math.Abs(i) * 0.012f, 0.052f), new WallPoint(a + half + lean, p.Y1 + 0.33f - Math.Abs(i) * 0.012f, 0.052f), new WallPoint(a + half, p.Y1 + 0.09f, 0.052f), s_Out, i == 0 ? Trim : Mix(Body, Clay, 0.5f) * (i % 2 == 0 ? 1.1f : 0.92f), i == 0 ? 0f : 0.3f);
                    }
                    Box(u, p.Y0 - 0.1f, 0.09f, ww + 0.34f, 0.08f, 0.22f, Trim, 0.2f); Shutters(w, 2);
                    break;
                case HouseStyle.Works:
                    Box(u, p.Y1 + 0.13f, 0.04f, ww + 0.36f, 0.12f, 0.1f, m.Paint.Accent * 0.8f, 0.2f); Box(u, p.Y0 - 0.1f, 0.06f, ww + 0.26f, 0.1f, 0.16f, Trim, 0.4f);
                    for (int i = 1; i < (strip ? 9 : 5); i++) Box(p.U0 + ww * i / (strip ? 9f : 5f), y, 0.06f, 0.022f, wh + 0.04f, 0.022f, Iron, 0f);
                    Box(u, y, 0.072f, ww + 0.04f, 0.03f, 0.02f, Iron, 0f);
                    break;
                default:
                    Casing(p, 0.11f, 0.07f, m.Paint.Accent);
                    if (strip || p.Y1 + 0.33f > Top) break;
                    if (w.Awning)
                    {
                        for (int i = 0; i < 6; i++) { float a = p.U0 - 0.2f + (ww + 0.4f) * i / 6f; Shed(a, a + (ww + 0.4f) / 6f, 2.36f, 0.72f, 2.7f, 0.04f, 0.1f, i % 2 == 0 ? m.Paint.Accent : White, i % 2 == 0 ? m.Paint.Accent : White, 0.1f); }
                        break;
                    }
                    // 덧문 통과 조금 내려온 덧문 (유리 아래쪽은 늘 보인다)
                    Box(u, p.Y1 + 0.2f, 0.09f, ww + 0.2f, 0.2f, 0.18f, Steel * 0.9f, 0.2f);
                    { float drop = w.Boarded ? 0.5f : Rnd(0f, 0.3f); int n = (int)(drop * wh / 0.1f); for (int i = 0; i < n; i++) Slope(p.U0, p.U1, p.Y1 - (i + 1) * 0.1f, 0.072f, p.Y1 - i * 0.1f, 0.05f, Steel * (i % 2 == 0 ? 0.92f : 0.84f)); }
                    break;
            }
            if (w.Boarded && m.Style != HouseStyle.Corner)
            {
                // 판자 두세 장: 사이로 유리가 보여 쏘면 깨지는 것이 그대로 보인다
                int n = strip ? 4 : 2 + m_R.Next(2);
                for (int i = 0; i < n; i++)
                {
                    var c = Grey * Rnd(0.8f, 1.2f);
                    if (strip) { float a = p.U0 + ww * (i + 0.5f) / n + Rnd(-0.1f, 0.1f); Line(a - 0.06f, p.Y0 - 0.1f, a + Rnd(-0.1f, 0.14f), p.Y1 + 0.08f, 0.15f, 0.085f, c); }
                    else { float a = p.Y0 + wh * (i + 0.5f) / n + Rnd(-0.05f, 0.05f), tilt = Rnd(-0.16f, 0.16f); Line(p.U0 - 0.16f, a - tilt * 0.5f, p.U1 + 0.16f, a + tilt * 0.5f, 0.15f, 0.085f, c); }
                }
            }
            if (w.Flowers)
            {
                float fy = p.Y0 - 0.2f;
                var box = m.Style == HouseStyle.Town ? Trim : m.Style == HouseStyle.Bungalow ? Clay : Wood;
                Box(u, fy, 0.18f, ww + 0.02f, 0.2f, 0.2f, box * 0.95f, 0.2f);
                for (int i = 0; i < 5; i++) { float a = p.U0 + ww * (i + 0.5f) / 5f, h = Rnd(0.14f, 0.24f); Box(a, fy + 0.1f + h * 0.5f, 0.18f, ww / 5f * Rnd(0.8f, 1.05f), h, Rnd(0.15f, 0.22f), Leaf * Rnd(0.8f, 1.2f), 0.3f); }
            }
        }

        /// <summary>창을 두른 틀 널 넷.</summary>
        void Casing(FacadeRect p, float t, float deep, Tint c)
        {
            float u = (p.U0 + p.U1) * 0.5f, y = (p.Y0 + p.Y1) * 0.5f, w = p.U1 - p.U0, h = p.Y1 - p.Y0, o = deep * 0.5f;
            Box(u, p.Y1 + t * 0.5f + 0.02f, o, w + t * 2f + 0.08f, t, deep, c, 0.3f); Box(u, p.Y0 - t * 0.5f - 0.03f, o + 0.02f, w + t * 2f + 0.08f, t * 0.9f, deep + 0.05f, c * 0.92f, 0.3f);
            foreach (float s in new[] { p.U0 - t * 0.5f - 0.02f, p.U1 + t * 0.5f + 0.02f }) Box(s, y, o, t, h + 0.02f, deep, c, 0.3f);
        }

        /// <summary>덧문 두 짝. kind 0: 널에 빗장, 1: 살을 댄 것, 2: 판을 짠 것, 3: 철판. 가끔 한 짝이 없거나 기울었다.</summary>
        void Shutters(HouseWindow w, int kind)
        {
            var p = w.Pane;
            float y = (p.Y0 + p.Y1) * 0.5f, h = p.Y1 - p.Y0 + 0.06f, wide = HouseRules.Shutter - 0.16f;
            bool both = w.Left && w.Right;
            int lost = both && Luck(0.18f) ? (Luck(0.5f) ? -1 : 1) : 0, loose = Luck(0.16f) ? (Luck(0.5f) ? -1 : 1) : 0;
            var c = kind == 3 ? Mix(m.Paint.Accent, Iron, 0.45f) : m.Paint.Accent * Rnd(0.9f, 1.06f);
            foreach (int s in new[] { -1, 1 })
            {
                if (!(s < 0 ? w.Left : w.Right) || s == lost) continue;
                float u = s < 0 ? p.U0 - 0.14f - wide * 0.5f : p.U1 + 0.14f + wide * 0.5f, drop = s == loose ? 0.05f : 0f;
                if (drop > 0f)
                {
                    // 경첩 하나가 빠져 기운 덧문
                    Line(u - 0.05f, y - h * 0.5f, u + 0.05f, y + h * 0.5f - drop, wide, 0.07f, c * 0.85f);
                    Line(u - 0.05f, y - h * 0.22f, u - 0.01f, y - h * 0.1f, wide, 0.074f, c * 0.62f);
                    continue;
                }
                Box(u, y, 0.05f, wide, h, 0.05f, c, kind == 3 ? 0.3f : 0.25f);
                if (kind == 1) for (int i = 0; i < 7; i++) Slope(u - wide * 0.4f, u + wide * 0.4f, p.Y0 + 0.06f + i * (h - 0.16f) / 7f, 0.095f, p.Y0 + 0.02f + (i + 0.95f) * (h - 0.16f) / 7f, 0.077f, c * 0.74f);
                else if (kind == 2) foreach (float q in new[] { -0.25f, 0.25f }) Flat(u - wide * 0.34f, y + q * h - h * 0.17f, u + wide * 0.34f, y + q * h + h * 0.17f, 0.077f, c * 0.72f);
                else { Flat(u - wide * 0.48f, y + h * 0.28f, u + wide * 0.48f, y + h * 0.4f, 0.08f, c * 0.62f); Flat(u - wide * 0.48f, y - h * 0.4f, u + wide * 0.48f, y - h * 0.28f, 0.08f, c * 0.62f); if (kind == 0) Line(u - s * wide * 0.4f, y - h * 0.28f, u + s * wide * 0.4f, y + h * 0.28f, 0.08f, 0.079f, c * 0.66f); }
            }
        }

        // ── 기댄 것 ─────────────────────

        void Leaning(HousePart p)
        {
            var q = p.Rect;
            float u = p.U, w = p.W;
            switch (p.Kind)
            {
                case HouseKind.Firewood:
                {
                    // 나무 장작: 마구리가 밖을 본다
                    foreach (float s in new[] { q.U0 + 0.04f, q.U1 - 0.04f }) Box(s, 0.5f, 0.17f, 0.07f, 1f, 0.24f, Wood * 0.8f);
                    Box(u, 0.44f, 0.15f, w - 0.14f, 0.82f, 0.2f, Mix(Wood, Dark, 0.45f));
                    for (int j = 0; j < 5; j++)
                        for (float a = q.U0 + 0.16f + j % 2 * 0.08f; a < q.U1 - 0.12f; a += 0.17f)
                            if (!Luck(j == 4 ? 0.3f : 0.04f)) { float r = Rnd(0.07f, 0.088f); Disc(a, 0.13f + j * 0.16f, 0.255f + Rnd(0f, 0.035f), r, 6, Mix(End, Wood, Rnd(0f, 0.55f))); }
                    Shed(q.U0, q.U1, 0.93f, 0.3f, 1.01f, 0.05f, 0.03f, m.Wall.Snow ? Snow : Rust * 1.1f, Rust * 0.8f);
                    break;
                }
                case HouseKind.Barrel:
                {
                    var c = m.Style == HouseStyle.Stilt ? m.Paint.Accent * 0.85f : Wood;
                    Tub(u, 0f, 0.86f, 0.01f, 0.25f, 0.04f, c, m.Wall.Snow ? Snow : new Tint(0.2f, 0.27f, 0.28f));
                    foreach (float y in new[] { 0.16f, 0.7f }) Tub(u, y - 0.03f, y + 0.03f, 0.01f, 0.278f, 0f, Iron, Iron, 0f, 5, 1);
                    break;
                }
                case HouseKind.Ladder:
                    foreach (int s in new[] { -1, 1 }) Beam(u + s * 0.21f, 0.03f, 0.26f, u + s * 0.19f, q.Y1 - 0.03f, 0.07f, 0.05f, Wood * 1.1f);
                    for (int i = 0; i < 7; i++) { float k = (i + 0.6f) / 7.2f; Box(u, k * q.Y1, 0.26f - 0.19f * k, 0.4f, 0.04f, 0.035f, Wood * 1.2f); }
                    break;
                case HouseKind.Oars:
                    foreach (int s in new[] { -1, 1 })
                    {
                        float a = u + s * 0.22f, b = u - s * 0.12f;
                        Beam(a, 0.03f, 0.2f, b, q.Y1 - 0.5f, 0.08f, 0.04f, Wood * 1.25f);
                        Line(b, q.Y1 - 0.52f, b - s * 0.05f, q.Y1 - 0.06f, 0.16f, 0.1f + s * 0.012f, s < 0 ? m.Paint.Accent : White); Line(b - s * 0.035f, q.Y1 - 0.2f, b - s * 0.05f, q.Y1 - 0.06f, 0.16f, 0.104f + s * 0.012f, m.Paint.Accent * 0.7f);
                    }
                    break;
                case HouseKind.Floats:
                    // 줄에 꿴 부표
                    Beam(q.U0 + 0.03f, q.Y1 - 0.03f, 0.07f, q.U1 - 0.03f, q.Y1 - 0.05f, 0.07f, 0.04f, Grey * 0.8f);
                    for (float a = q.U0 + 0.16f; a < q.U1 - 0.1f; a += 0.24f)
                    {
                        float y = q.Y1 - Rnd(0.26f, 0.62f), r = Rnd(0.07f, 0.1f); var c = Luck(0.4f) ? White : Luck(0.6f) ? m.Paint.Accent : new Tint(0.7f, 0.22f, 0.16f);
                        Box(a, (y + q.Y1) * 0.5f, 0.07f, 0.015f, q.Y1 - y, 0.015f, Grey); Tub(a, y - 0.17f, y + 0.07f, 0.04f, r * 0.7f, r * 0.5f, c, c * 0.8f, 0f, 4);
                        Tub(a, y - 0.07f, y - 0.01f, 0.04f, r * 1.2f, 0f, White, White, 0f, 4, 1);
                    }
                    break;
                case HouseKind.Sandbags:
                    for (int j = 0; j < 3; j++)
                    {
                        float wide = w - j * 0.3f; int n = (int)Math.Round(wide / 0.42f);
                        for (int i = 0; i < n; i++)
                        {
                            float a = u - wide * 0.5f + wide * (i + 0.5f) / n, y = j * 0.19f, hw = wide / n * 0.5f - 0.01f; var c = new Tint(0.55f, 0.5f, 0.38f) * Rnd(0.82f, 1.08f);
                            Slope(a - hw, a + hw, y, 0.27f, y + 0.1f, 0.315f - j * 0.02f, c * 0.8f, 0.2f); Slope(a - hw, a + hw, y + 0.1f, 0.315f - j * 0.02f, y + 0.2f, 0.2f - j * 0.02f, j == 2 || Luck(0.3f) ? Snow : c * 1.1f, 0.2f);
                        }
                        m_Pen.Quad(new WallPoint(u - wide * 0.5f, j * 0.19f + 0.19f, 0.03f), new WallPoint(u + wide * 0.5f, j * 0.19f + 0.19f, 0.03f), new WallPoint(u + wide * 0.5f, j * 0.19f + 0.19f, 0.24f), new WallPoint(u - wide * 0.5f, j * 0.19f + 0.19f, 0.24f), s_Up, Snow, 0f);
                        foreach (int s in new[] { -1, 1 }) { float e = u + s * (wide * 0.5f - 0.01f); m_Pen.Quad(new WallPoint(e, j * 0.19f, 0.02f), new WallPoint(e, j * 0.19f + 0.19f, 0.02f), new WallPoint(e, j * 0.19f + 0.19f, 0.22f), new WallPoint(e, j * 0.19f, 0.27f), new WallPoint(s, 0f, 0f), new Tint(0.45f, 0.41f, 0.32f), 0.2f); }
                    }
                    break;
                case HouseKind.Shovel:
                    Beam(u - 0.18f, 0.42f, 0.17f, u - 0.06f, 1.62f, 0.07f, 0.04f, Wood * 1.2f); Box(u - 0.06f, 1.65f, 0.07f, 0.16f, 0.05f, 0.04f, Iron); Line(u - 0.22f, 0.04f, u - 0.18f, 0.5f, 0.3f, 0.19f, m.Paint.Accent * 0.9f);
                    Beam(u + 0.2f, 0.03f, 0.18f, u + 0.14f, 1.45f, 0.07f, 0.04f, Wood); for (int i = 0; i < 6; i++) Box(u + 0.08f + i * 0.045f, 0.1f, 0.18f, 0.02f, 0.2f, 0.05f, Straw * 0.8f);
                    break;
                case HouseKind.Cans:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = u - 0.32f + i * 0.32f; var c = i == m_R.Next(3) ? new Tint(0.6f, 0.2f, 0.15f) : new Tint(0.3f, 0.35f, 0.22f);
                        Box(a, 0.2f, 0.14f, 0.27f, 0.4f, 0.17f, c * Rnd(0.9f, 1.1f)); Box(a, 0.44f, 0.14f, 0.16f, 0.07f, 0.05f, c * 0.7f); Line(a - 0.09f, 0.07f, a + 0.09f, 0.33f, 0.025f, 0.228f, c * 0.65f); Line(a - 0.09f, 0.33f, a + 0.09f, 0.07f, 0.025f, 0.228f, c * 0.65f);
                    }
                    break;
                case HouseKind.Board:
                {
                    // 기대 세운 물놀이 판
                    var c = Luck(0.5f) ? m.Paint.Accent : new Tint(0.88f, 0.66f, 0.3f);
                    float[] y = { 0.02f, 0.3f, 1f, 1.7f, 2.05f, 2.22f }, half = { 0.13f, 0.22f, 0.265f, 0.23f, 0.14f, 0.03f };
                    for (int i = 0; i < 5; i++)
                    {
                        float O(float t) => 0.22f - t * 0.07f;
                        m_Pen.Quad(new WallPoint(u - half[i], y[i], O(y[i])), new WallPoint(u - half[i + 1], y[i + 1], O(y[i + 1])), new WallPoint(u + half[i + 1], y[i + 1], O(y[i + 1])), new WallPoint(u + half[i], y[i], O(y[i])), s_Out, i == 2 ? White : c, 0f);
                        foreach (int s in new[] { -1, 1 }) m_Pen.Quad(new WallPoint(u + s * half[i], y[i], O(y[i])), new WallPoint(u + s * half[i + 1], y[i + 1], O(y[i + 1])), new WallPoint(u + s * half[i + 1], y[i + 1], O(y[i + 1]) - 0.05f), new WallPoint(u + s * half[i], y[i], O(y[i]) - 0.05f), new WallPoint(s, 0f, 0f), c * 0.7f, 0f);
                    }
                    Flat(u - 0.015f, 0.1f, u + 0.015f, 1.9f, 0.225f, c * 0.55f);
                    break;
                }
                case HouseKind.Pots:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = u - 0.33f + i * 0.33f, r = Rnd(0.1f, 0.135f), h = Rnd(0.2f, 0.32f); var c = i == 1 ? m.Paint.Accent : Clay;
                        Tub(a, 0f, h, 0.15f, r, 0.012f, c * Rnd(0.9f, 1.1f), new Tint(0.25f, 0.18f, 0.13f), 0.1f, 5, 1);
                        for (int k = 0; k < 7; k++) { double t = k * 0.9 + i; float ru = (float)Math.Cos(t) * r * 1.1f, ro = Math.Min(0.14f, (float)Math.Abs(Math.Sin(t)) * r); m_Pen.Quad(new WallPoint(a, h, 0.15f), new WallPoint(a + ru - 0.04f, h + 0.2f, 0.15f + ro * 0.8f), new WallPoint(a + ru * 1.2f, h + Rnd(0.24f, 0.38f), 0.16f + ro), new WallPoint(a + ru + 0.04f, h + 0.18f, 0.15f + ro * 0.8f), new WallPoint(0f, 0.4f, 1f), Leaf * Rnd(0.8f, 1.3f), 0f); }
                    }
                    break;
                case HouseKind.Bike:
                {
                    var c = m.Paint.Accent * 1.1f;
                    foreach (int s in new[] { -1, 1 }) { Ring(u + s * 0.5f, 0.32f, 0.14f, 0.28f, 0.05f, 10, Iron); for (int i = 0; i < 3; i++) { float a = i * 1.047f; Line(u + s * 0.5f - (float)Math.Cos(a) * 0.26f, 0.32f - (float)Math.Sin(a) * 0.26f, u + s * 0.5f + (float)Math.Cos(a) * 0.26f, 0.32f + (float)Math.Sin(a) * 0.26f, 0.012f, 0.138f, Steel); } }
                    Beam(u - 0.5f, 0.32f, 0.15f, u - 0.14f, 0.72f, 0.13f, 0.035f, c); Beam(u - 0.14f, 0.72f, 0.13f, u + 0.34f, 0.76f, 0.13f, 0.035f, c); Beam(u - 0.05f, 0.32f, 0.15f, u + 0.36f, 0.74f, 0.14f, 0.035f, c); Beam(u - 0.18f, 0.86f, 0.13f, u - 0.05f, 0.32f, 0.15f, 0.035f, c); Beam(u - 0.5f, 0.32f, 0.15f, u - 0.05f, 0.32f, 0.15f, 0.03f, c * 0.8f); Beam(u + 0.5f, 0.32f, 0.15f, u + 0.33f, 0.94f, 0.13f, 0.035f, c);
                    Box(u - 0.2f, 0.89f, 0.13f, 0.24f, 0.05f, 0.13f, Dark * 2f, 0f); Box(u + 0.33f, 0.96f, 0.13f, 0.05f, 0.04f, 0.24f, Iron, 0f); Box(u + 0.55f, 0.82f, 0.13f, 0.26f, 0.2f, 0.2f, Straw * 0.8f, 0.2f);
                    break;
                }
                case HouseKind.Pallet:
                    for (int k = 0; k < 2; k++)
                    {
                        float lean = 0.13f - k * 0.1f; var c = Grey * (k == 0 ? 1.1f : 0.85f);
                        for (int i = 0; i < 5; i++) { float y = 0.1f + i * 0.23f; Box(u + k * 0.05f, y, 0.06f + lean + (1f - y) * 0.1f, 1.08f, 0.13f, 0.03f, c * Rnd(0.85f, 1.1f), 0.3f); }
                        foreach (float s in new[] { -0.48f, 0f, 0.48f }) Beam(u + k * 0.05f + s, 0.02f, 0.02f + lean + 0.1f, u + k * 0.05f + s, 1.1f, 0.02f + lean, 0.07f, c * 0.75f);
                    }
                    break;
                case HouseKind.Bottles:
                    foreach (int s in new[] { -1, 1 })
                    {
                        float a = u + s * 0.15f, h = s < 0 ? 1.1f : 0.98f; var c = s < 0 ? m.Paint.Accent : Steel * 0.9f;
                        Tub(a, 0f, h, 0.14f, 0.115f, 0f, c, c * 1.1f, 0.1f, 5, 1); Box(a, h + 0.06f, 0.16f, 0.07f, 0.12f, 0.07f, Iron);
                    }
                    Beam(q.U0 + 0.02f, 0.72f, 0.27f, q.U1 - 0.02f, 0.72f, 0.27f, 0.025f, Iron);
                    break;
                case HouseKind.Tires:
                    for (int i = 0; i < 3; i++) Tub(u - 0.24f, i * 0.2f + 0.01f, i * 0.2f + 0.19f, 0.01f, 0.2f, 0.03f, Dark * Rnd(1.5f, 2f), Dark * 1.2f, 0f, 6);
                    Ring(u + 0.24f, 0.25f, 0.18f, 0.18f, 0.12f, 9, Dark * 1.8f); Ring(u + 0.24f, 0.25f, 0.18f, 0.11f, 0.02f, 9, Steel * 0.7f);
                    break;
                case HouseKind.Crates:
                    Crate(u - 0.2f, 0f, 0.46f, 0.36f, m.Paint.Accent); Crate(u + 0.24f, 0f, 0.4f, 0.3f, Wood * 1.2f); Crate(u - 0.16f, 0.37f, 0.44f, 0.34f, Wood * 1.1f);
                    break;
                case HouseKind.Menu:
                    // 세워 둔 차림판
                    m_Pen.Quad(new WallPoint(q.U0 + 0.02f, 0.02f, 0.23f), new WallPoint(q.U0 + 0.02f, q.Y1 - 0.02f, 0.09f), new WallPoint(q.U1 - 0.02f, q.Y1 - 0.02f, 0.09f), new WallPoint(q.U1 - 0.02f, 0.02f, 0.23f), s_Out, Wood * 1.1f, 0.2f);
                    m_Pen.Quad(new WallPoint(q.U0 + 0.07f, 0.2f, 0.212f), new WallPoint(q.U0 + 0.07f, q.Y1 - 0.07f, 0.104f), new WallPoint(q.U1 - 0.07f, q.Y1 - 0.07f, 0.104f), new WallPoint(q.U1 - 0.07f, 0.2f, 0.212f), s_Out, new Tint(0.12f, 0.2f, 0.17f), 0f);
                    foreach (int s in new[] { -1, 1 }) Beam(u + s * 0.25f, 0.02f, 0.03f, u + s * 0.25f, 0.9f, 0.08f, 0.03f, Wood * 0.8f);
                    for (int i = 0; i < 5; i++) { float y = 0.3f + i * 0.12f, o = 0.233f - y * 0.143f; float half = Rnd(0.07f, 0.18f); m_Pen.Quad(new WallPoint(u - half, y, o), new WallPoint(u - half, y + 0.035f, o - 0.004f), new WallPoint(u + half, y + 0.035f, o - 0.004f), new WallPoint(u + half, y, o), s_Out, i == 4 ? m.Paint.Accent * 1.3f : White, 0f); }
                    break;
                case HouseKind.Wheel:
                    Ring(u, 0.52f, 0.12f, 0.46f, 0.09f, 12, Wood); Ring(u, 0.52f, 0.126f, 0.495f, 0.025f, 12, Iron); Box(u, 0.52f, 0.1f, 0.16f, 0.16f, 0.14f, Wood * 0.8f);
                    for (int i = 0; i < 4; i++) { float a = i * 0.785f + 0.2f; Line(u - (float)Math.Cos(a) * 0.44f, 0.52f - (float)Math.Sin(a) * 0.44f, u + (float)Math.Cos(a) * 0.44f, 0.52f + (float)Math.Sin(a) * 0.44f, 0.05f, 0.11f + i * 0.002f, Wood * 1.1f); }
                    break;
                case HouseKind.Hooks:
                {
                    // 빨랫줄 고리와 감아 둔 줄
                    Box(u, q.Y1 - 0.06f, 0.05f, w, 0.09f, 0.05f, Wood); foreach (float s in new[] { -0.34f, 0f, 0.34f }) Box(u + s, q.Y1 - 0.09f, 0.14f, 0.03f, 0.03f, 0.16f, Iron, 0f);
                    Ring(u - 0.34f, q.Y1 - 0.22f, 0.14f, 0.11f, 0.05f, 8, Straw * 0.8f); Ring(u - 0.33f, q.Y1 - 0.23f, 0.15f, 0.09f, 0.03f, 8, Straw);
                    Box(u + 0.34f, q.Y1 - 0.24f, 0.14f, 0.13f, 0.26f, 0.05f, m.Paint.Accent, 0.1f);
                    break;
                }
                default: Crumble(p); break;
            }
        }

        void Crate(float u, float y, float w, float h, Tint c)
        {
            Box(u, y + h * 0.5f, 0.16f, w, h, 0.28f, c * 0.7f, 0.2f);
            for (int i = 0; i < 3; i++) Flat(u - w * 0.5f, y + 0.02f + i * h / 3f, u + w * 0.5f, y + (i + 1) * h / 3f - 0.02f, 0.305f, c * Rnd(0.92f, 1.12f), 0.2f);
        }

        /// <summary>무너지거나 벗겨져 속이 드러난 자리. 집의 재료에 맞는 속이 보인다.</summary>
        void Crumble(HousePart p)
        {
            var q = p.Rect;
            const int N = 8;
            var ring = new WallPoint[N];
            for (int i = 0; i < N; i++) { double a = Math.PI * 2 * i / N + 0.3; float k = Rnd(0.72f, 1f); ring[i] = new WallPoint(p.U + (float)Math.Cos(a) * p.W * 0.5f * k, p.Y + (float)Math.Sin(a) * p.H * 0.5f * k, 0.053f); }
            void Fill(float o, Tint c, float s, float tex) { WallPoint P(int i) => new WallPoint(p.U + (ring[i % N].U - p.U) * s, p.Y + (ring[i % N].Y - p.Y) * s, o); for (int i = 1; i + 2 <= N; i += 2) m_Pen.Quad(P(0), P(i), P(i + 1), P(Math.Min(i + 2, N - 1)), s_Out, c, tex); }
            bool tin = m.Style == HouseStyle.Tin, board = m.Style == HouseStyle.Stilt || m.Style == HouseStyle.Bungalow, brick = m.Paint.Wall == HouseSkin.Brick;
            Fill(0.05f, tin ? Rust : brick ? Mix(Body, White, 0.45f) : board ? Body * 0.6f : Body * 0.7f, 1f, 0.3f);
            Fill(0.053f, tin ? Dark * 1.5f : Dark * 1.9f, tin ? 0.6f : 0.84f, 0f);
            if (tin) return;
            // 속: 회벽이면 벽돌, 벽돌이면 잡석, 널이면 살대
            float w = p.W * 0.56f, h = p.H * 0.56f;
            if (board) { for (int i = 0; i < 4; i++) { float y = p.Y - h * 0.5f + h * (i + 0.5f) / 4f; Line(p.U - w * 0.5f, y, p.U + w * 0.5f, y + Rnd(-0.02f, 0.02f), 0.04f, 0.056f, Wood * Rnd(0.9f, 1.25f)); } return; }
            var inner = brick || m.Style == HouseStyle.Stone ? Mix(Stone, Body, 0.3f) : new Tint(0.55f, 0.31f, 0.24f);
            int rows = Math.Max(2, (int)(h / 0.1f));
            for (int j = 0; j < rows; j++) for (int i = 0; i < 3; i++) { if (Luck(0.15f)) continue; float a = p.U - w * 0.5f + w * (i + (j % 2) * 0.35f) / 3.35f, y = p.Y - h * 0.5f + h * j / rows; Flat(a + 0.01f, y + 0.008f, a + w / 3.35f - 0.01f, y + h / rows - 0.008f, 0.056f, inner * Rnd(0.8f, 1.2f), 0.1f); }
        }

        // ── 가까이에서만 보이는 잔손질 ─────────────────────

        public void Fine(HouseFace f)
        {
            if (f.Style == HouseStyle.None) return;
            m = f; m_R = new Random(f.Seed ^ 77);
            float area = f.Wall.Len * Top;
            int N(float per, int most) => Math.Min(most, (int)Math.Round(area * per));
            bool Spot(float w, float h, float y0, float y1, out float u, out float y)
            {
                u = y = 0f;
                if (f.Wall.Len < w + 0.3f) return false;
                for (int t = 0; t < 4; t++)
                {
                    u = Rnd(L + w * 0.5f + 0.1f, R1 - w * 0.5f - 0.1f); y = Rnd(y0 + h * 0.5f, y1 - h * 0.5f);
                    var q = FacadeRect.At(u, y, w, h);
                    bool free = true;
                    foreach (var o in f.Windows) if (o.Room.Hits(q)) free = false;
                    foreach (var o in f.Parts) if (o.Rect.Hits(q)) free = false;
                    if (free) return true;
                }
                return false;
            }
            switch (f.Style)
            {
                case HouseStyle.Town: case HouseStyle.Works: case HouseStyle.Barrack:
                    // 빛바래거나 그을린 낱장 벽돌
                    for (int i = N(1.5f, 44); i > 0; i--) if (Spot(0.22f, 0.07f, f.BandH + 0.1f, Top - 0.1f, out float u, out float y)) Flat(u - 0.1f, y - 0.033f, u + 0.1f, y + 0.033f, 0.009f, Luck(0.5f) ? Body * Rnd(0.62f, 0.8f) : Mix(Body, Clay, 0.5f) * Rnd(1.05f, 1.25f), 0.2f);
                    break;
                case HouseStyle.Log:
                    // 옹이와 갈라진 금
                    for (int i = N(0.7f, 20); i > 0; i--) if (Spot(0.3f, 0.05f, f.BandH + 0.1f, Top - 0.1f, out float u, out float y)) { if (Luck(0.4f)) Disc(u, y, 0.056f, 0.035f, 6, Body * 0.42f); else Line(u - 0.14f, y, u + 0.14f, y + Rnd(-0.01f, 0.01f), 0.014f, 0.056f, Body * 0.38f); }
                    break;
                case HouseStyle.Stone:
                    for (int i = N(0.7f, 20); i > 0; i--) if (Spot(0.3f, 0.16f, 0f, 1.5f, out float u, out float y)) Disc(u, y, 0.05f, Rnd(0.04f, 0.09f), 6, f.Paint.Accent * Rnd(0.8f, 1.25f));
                    break;
                case HouseStyle.Stilt:
                    for (int i = N(0.9f, 26); i > 0; i--) if (Spot(0.1f, 0.4f, 0.6f, Top - 0.05f, out float u, out float y)) { if (Luck(0.5f)) { Flat(u - 0.01f, y + 0.1f, u + 0.01f, y + 0.12f, 0.04f, Iron); Line(u, y + 0.1f, u + 0.01f, y - 0.16f, 0.02f, 0.039f, Mix(Body, Rust, 0.5f)); } else Line(u, y - 0.18f, u + 0.01f, y + 0.18f, 0.012f, 0.04f, Body * 0.4f); }
                    break;
                case HouseStyle.Tin:
                    for (int i = N(0.5f, 16); i > 0; i--) if (Spot(0.24f, 0.7f, 0.5f, Top - 0.05f, out float u, out float y)) { float w = Rnd(0.05f, 0.11f); m_Pen.Quad(new WallPoint(u - w * 0.3f, y - 0.33f, 0.018f), new WallPoint(u - w, y + 0.3f, 0.018f), new WallPoint(u + w, y + 0.3f, 0.018f), new WallPoint(u + w * 0.2f, y - 0.3f, 0.018f), s_Out, Mix(Body, Rust, Rnd(0.45f, 0.85f)), 0.5f); }
                    for (float u = L + 0.3f; u < R1 - 0.2f; u += 0.6f) foreach (float y in new[] { f.BandH + 0.12f, 2.44f }) foreach (var (a, b) in Spans(y, y + 0.03f, u, u + 0.03f)) if (b - a > 0.02f) Flat(a, y, b, y + 0.03f, 0.018f, Steel * 1.2f);
                    break;
                case HouseStyle.Bungalow:
                    for (int i = N(0.5f, 14); i > 0; i--) if (Spot(0.5f, 0.1f, f.BandH + 0.1f, Top - 0.1f, out float u, out float y)) Flat(u - Rnd(0.08f, 0.24f), y - 0.04f, u + Rnd(0.08f, 0.24f), y + 0.04f, 0.04f, Mix(Body, Wood, Rnd(0.25f, 0.5f)), 0.3f);
                    for (float u = L + 0.1f; u < R1 - 0.5f; u += 0.57f) { Line(u, 0.05f, u + 0.5f, f.BandH - 0.06f, 0.02f, 0.046f, Trim * 0.6f); Line(u, f.BandH - 0.06f, u + 0.5f, 0.05f, 0.02f, 0.046f, Trim * 0.6f); }
                    break;
                default:
                    // 깨져 떨어진 타일과 이마의 단추 무늬
                    for (float u = L + 0.4f; u < R1 - 0.3f; u += 0.5f) foreach (var (a, b) in Spans(Top - 0.27f, Top - 0.2f, u, u + 0.08f)) if (b - a > 0.06f) Disc(a + 0.04f, Top - 0.235f, 0.016f, 0.04f, 6, Trim);
                    for (int i = N(0.2f, 6); i > 0; i--) { float u = L + 0.42f * m_R.Next(Math.Max(1, (int)(f.Wall.Len / 0.42f))); Flat(u + 0.02f, Rnd(0.14f, 0.4f), Math.Min(R1, u + 0.4f), Math.Min(0.84f, f.BandH) - Rnd(0.02f, 0.2f), 0.041f, Stone * 0.8f, 0.4f); }
                    break;
            }
            // 처마와 창턱에서 흘러내린 물때
            if (f.Style != HouseStyle.Log) foreach (var w in f.Windows)
            {
                if (w.Flowers || f.Wall.Windows == 2 && !Luck(0.5f)) continue;
                foreach (float u in new[] { w.Pane.U0 - 0.06f, w.Pane.U1 + 0.04f }) { float y = w.Pane.Y0 - 0.17f, low = Math.Max(f.BandH + 0.02f, y - Rnd(0.15f, 0.5f)); if (y - low > 0.08f) m_Pen.Quad(new WallPoint(u, low, 0.04f), new WallPoint(u - 0.03f, y, 0.04f), new WallPoint(u + 0.05f, y, 0.04f), new WallPoint(u + 0.015f, low, 0.04f), s_Out, Body * 0.72f, 0.3f); }
            }
            foreach (var w in f.Windows)
            {
                m_R = new Random(w.Seed ^ 31);
                var p = w.Pane;
                float ww = p.U1 - p.U0, wh = p.Y1 - p.Y0;
                if (w.Cracked)
                {
                    // 유리 겉면(1cm)과 깨진 구멍(1.3cm) 사이에 그은 금: 총에 맞아 새로 난 금과 구멍이 그 위에 그려진다
                    float cu = p.U0 + ww * Rnd(0.2f, 0.8f), cy = p.Y0 + wh * Rnd(0.25f, 0.75f);
                    for (int i = 0; i < 7; i++) { double a = i * 0.9 + Rnd(0f, 0.5f); float r = Rnd(0.14f, 0.42f); Line(cu, cy, Hold(cu + (float)Math.Cos(a) * r, p.U0 + 0.01f, p.U1 - 0.01f), Hold(cy + (float)Math.Sin(a) * r, p.Y0 + 0.01f, p.Y1 - 0.01f), 0.007f, 0.0118f, new Tint(0.62f, 0.7f, 0.74f)); }
                }
                if (w.Flowers) for (int i = 0; i < 9; i++) { var c = s_Petal[(w.Seed + i / 3) % s_Petal.Length]; float a = p.U0 + ww * (i + Rnd(0.2f, 0.8f)) / 9f; Box(a, p.Y0 + Rnd(0f, 0.1f), 0.2f + Rnd(0f, 0.08f), 0.07f, 0.06f, 0.07f, c, 0f); }
                if (f.Style == HouseStyle.Barrack || f.Style == HouseStyle.Tin) if (f.Wall.Windows == 1) { Line(p.U0 + 0.02f, p.Y0 + 0.02f, p.U1 - 0.02f, p.Y1 - 0.02f, 0.04f, 0.0275f, Straw * 1.1f); Line(p.U0 + 0.02f, p.Y1 - 0.02f, p.U1 - 0.02f, p.Y0 + 0.02f, 0.04f, 0.028f, Straw * 1.1f); }
                if (w.Boarded && f.Style != HouseStyle.Corner && f.Wall.Windows == 1) foreach (float s in new[] { p.U0 - 0.1f, p.U1 + 0.1f }) for (int i = 0; i < 2; i++) Flat(s - 0.012f, p.Y0 + wh * (0.25f + i * 0.5f) - 0.012f, s + 0.012f, p.Y0 + wh * (0.25f + i * 0.5f) + 0.012f, 0.089f, Iron);
            }
        }
    }
}
