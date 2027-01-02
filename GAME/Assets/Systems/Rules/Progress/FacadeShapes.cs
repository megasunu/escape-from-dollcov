using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>장식의 빛깔 (0~1).</summary>
    public readonly struct Tint
    {
        public readonly float R, G, B;
        public Tint(float r, float g, float b) { R = r; G = g; B = b; }
        public static Tint operator *(Tint c, float k) => new Tint(Math.Min(1f, c.R * k), Math.Min(1f, c.G * k), Math.Min(1f, c.B * k));
        public static Tint Mix(Tint a, Tint b, float t) => new Tint(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    }

    /// <summary>벽 기준의 점: 오른쪽(U), 땅에서의 높이(Y), 벽 겉면에서 튀어나온 거리(O).</summary>
    public readonly struct WallPoint
    {
        public readonly float U, Y, O;
        public WallPoint(float u, float y, float o) { U = u; Y = y; O = o; }
    }

    /// <summary>장식을 받아 그리는 곳. 게임에서는 벽 그물에 담고, 검사에서는 면 수와 차지한 자리를 잰다.</summary>
    public interface IFacadePen
    {
        /// <summary>벽에 나란한 상자 (면 12).</summary>
        void Box(WallPoint at, float wide, float high, float deep, Tint c, float tex);
        /// <summary>facing 쪽을 보는 네모 (면 2).</summary>
        void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint facing, Tint col, float tex);
        /// <summary>두 점을 잇는 각진 막대 (면 12).</summary>
        void Beam(WallPoint a, WallPoint b, float thick, Tint c);
        /// <summary>아래로 뾰족한 뿔 (면 10).</summary>
        void Spike(WallPoint root, float length, float radius, Tint c);
    }

    /// <summary>
    /// 벽 장식의 모양. 모두 <see cref="FacadeMark"/> 의 네모와 튀어나온 거리 안에만 그린다 (검사가 확인한다).
    /// 글과 그림은 얇은 네모로 그려 면을 아끼고, 씨앗마다 짜임이 달라 같은 모양이 나란히 서지 않는다.
    /// </summary>
    public sealed class FacadeShapes
    {
        static readonly Tint Paper = new Tint(0.82f, 0.78f, 0.68f), Ink = new Tint(0.16f, 0.15f, 0.15f), Iron = new Tint(0.19f, 0.2f, 0.21f), Steel = new Tint(0.47f, 0.5f, 0.51f), Rust = new Tint(0.43f, 0.25f, 0.15f),
            Wood = new Tint(0.42f, 0.31f, 0.21f), OldWood = new Tint(0.45f, 0.41f, 0.35f), White = new Tint(0.76f, 0.76f, 0.72f), Skin = new Tint(0.84f, 0.71f, 0.61f), Ice = new Tint(0.72f, 0.83f, 0.91f), Snow = new Tint(0.83f, 0.87f, 0.92f), Brick = new Tint(0.5f, 0.31f, 0.25f);
        static readonly Tint[] s_Cloth = { new Tint(0.6f, 0.22f, 0.19f), new Tint(0.2f, 0.4f, 0.38f), new Tint(0.25f, 0.33f, 0.5f), new Tint(0.68f, 0.5f, 0.2f), new Tint(0.44f, 0.27f, 0.4f), new Tint(0.3f, 0.42f, 0.26f) };
        static readonly Tint[] s_Spray = { new Tint(0.68f, 0.27f, 0.25f), new Tint(0.24f, 0.46f, 0.56f), new Tint(0.76f, 0.62f, 0.26f), new Tint(0.7f, 0.42f, 0.52f), new Tint(0.8f, 0.79f, 0.74f), new Tint(0.2f, 0.2f, 0.22f) };
        static readonly Tint[] s_Petal = { new Tint(0.76f, 0.34f, 0.38f), new Tint(0.84f, 0.74f, 0.7f), new Tint(0.78f, 0.56f, 0.3f) };
        static readonly WallPoint s_Out = new WallPoint(0f, 0f, 1f);
        /// <summary>벽 아래 띠가 3cm 튀어나와 있어 그보다 앞에 칠한다.</summary>
        const float Skin0 = 0.034f;

        readonly IFacadePen m_Pen;
        readonly FacadeWall m_Wall;
        readonly Tint m_Body;
        FacadeMark m;
        Random m_R;
        float U0, U1, Y0, Y1;

        /// <summary>참이면 바람에 움직이는 것(도는 날개, 늘어뜨린 천)은 그리지 않는다.</summary>
        public bool Live;

        public FacadeShapes(IFacadePen pen, FacadeWall wall, Tint body) { m_Pen = pen; m_Wall = wall; m_Body = body; }

        float Rnd(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
        bool Luck(float p) => m_R.NextDouble() < p;
        Tint Any(Tint[] l) => l[m_R.Next(l.Length)];
        static float Hold(float v, float a, float b) => v < a ? a : v > b ? b : v;

        void Box(float u, float y, float o, float w, float h, float d, Tint c, float tex = 0.25f) => m_Pen.Box(new WallPoint(u, y, o), w, h, d, c, tex);
        void Flat(float u, float y, float w, float h, float o, Tint c, float tex = 0f)
            => m_Pen.Quad(new WallPoint(u - w * 0.5f, y - h * 0.5f, o), new WallPoint(u - w * 0.5f, y + h * 0.5f, o), new WallPoint(u + w * 0.5f, y + h * 0.5f, o), new WallPoint(u + w * 0.5f, y - h * 0.5f, o), s_Out, c, tex);
        /// <summary>벽 위의 굵은 줄. 장식의 네모 밖으로 나가지 않게 자른다.</summary>
        void Line(float u0, float y0, float u1, float y1, float t0, float t1, float o, Tint c)
        {
            float du = u1 - u0, dy = y1 - y0, n = (float)Math.Sqrt(du * du + dy * dy);
            if (n < 0.004f) return;
            float su = -dy / n * 0.5f, sy = du / n * 0.5f;
            m_Pen.Quad(In(u0 - su * t0, y0 - sy * t0, o), In(u0 + su * t0, y0 + sy * t0, o), In(u1 + su * t1, y1 + sy * t1, o), In(u1 - su * t1, y1 - sy * t1, o), s_Out, c, 0f);
        }
        WallPoint In(float u, float y, float o) => new WallPoint(Hold(u, U0, U1), Hold(y, Y0, Y1), o);

        /// <summary>찌그러진 얼룩: n 모(짝수). 네모 안에 든다.</summary>
        void Blot(float u, float y, float ru, float ry, int n, float rough, float o, Tint c, float tex = 0f)
        {
            var p = new WallPoint[n];
            float turn = Rnd(0f, 6.28f);
            for (int i = 0; i < n; i++)
            {
                float a = turn + 6.2832f * i / n, k = 1f - Rnd(0f, rough);
                p[i] = In(u + (float)Math.Cos(a) * ru * k, y + (float)Math.Sin(a) * ry * k, o);
            }
            for (int i = 0; i + 2 <= n; i += 2) m_Pen.Quad(new WallPoint(Hold(u, U0, U1), Hold(y, Y0, Y1), o), p[i], p[i + 1], p[(i + 2) % n], s_Out, c, tex);
        }

        /// <summary>글 한 줄 (가운데 맞춤). high 는 글자 높이, step 은 글자 사이. slant 는 기울임.</summary>
        void Write(string t, float u, float y, float high, float step, float thick, float o, Tint c, float slant = 0f)
        {
            float w = high * 0.88f, x = u - step * (t.Length - 1) * 0.5f - w * 0.5f;
            foreach (char k in t)
            {
                foreach (var s in FacadeText.Of(k))
                {
                    Line(x + s.X0 * w + slant * s.Y0 * high, y + (s.Y0 - 0.5f) * high, x + s.X1 * w + slant * s.Y1 * high, y + (s.Y1 - 0.5f) * high, thick * s.Weight, thick * s.Weight, o, c);
                }
                x += step;
            }
        }

        public void Draw(FacadeMark mark)
        {
            m = mark;
            m_R = new Random(mark.Seed);
            var q = mark.Rect;
            U0 = q.U0; U1 = q.U1; Y0 = q.Y0; Y1 = q.Y1;
            switch (mark.Kind)
            {
                case FacadeKind.Sign: Sign(); break;
                case FacadeKind.Blade: Blade(); break;
                case FacadeKind.Stencil: Stencil(); break;
                case FacadeKind.Poster: Posters(); break;
                case FacadeKind.Notice: Notice(); break;
                case FacadeKind.Graffiti: Graffiti(); break;
                case FacadeKind.Crack: Crack(); break;
                case FacadeKind.Peel: Peel(); break;
                case FacadeKind.Stain: Stain(); break;
                case FacadeKind.Pipes: Pipes(); break;
                case FacadeKind.Vent: Vent(); break;
                case FacadeKind.Duct: Duct(); break;
                case FacadeKind.Ladder: Ladder(); break;
                case FacadeKind.FireStair: FireStair(); break;
                case FacadeKind.Ivy: Ivy(); break;
                case FacadeKind.Icicles: Icicles(); break;
                case FacadeKind.Frost: Frost(); break;
                case FacadeKind.Cooler: Cooler(); break;
                case FacadeKind.Planks: Planks(); break;
                case FacadeKind.Hood: Hood(); break;
                case FacadeKind.Trellis: Trellis(); break;
                case FacadeKind.Net: Net(); break;
                case FacadeKind.Tide: Tide(); break;
                case FacadeKind.Plate: Plate(); break;
                case FacadeKind.Cable: Cable(); break;
                case FacadeKind.Banner: Banner(); break;
            }
        }

        // ── 간판과 글 ─────────────────────

        bool Rustic => m_Wall.Place == MapLayout.Woods || m_Wall.Place == MapLayout.Marsh || m_Wall.Of.Look == PlanLook.Cabin;

        void Sign()
        {
            float u = m.U, y = m.Y, w = m.W, h = m.H;
            var c = Any(s_Cloth);
            int kind = Rustic ? 0 : 1 + m_R.Next(3);
            Tint ink;
            if (kind == 0)
            {
                // 널빤지 세 장에 쓴 글
                for (int i = 0; i < 3; i++) Box(u + Rnd(-0.03f, 0.03f), y + (i - 1) * h / 3f, 0.05f, w - 0.07f, h / 3f - 0.015f, 0.05f, Wood * Rnd(0.85f, 1.15f), 0.6f);
                ink = Paper;
            }
            else if (kind == 1)
            {
                // 틀을 두른 판
                Box(u, y, 0.05f, w, h, 0.1f, c * 0.62f); Flat(u, y, w - 0.09f, h - 0.09f, 0.103f, Paper);
                ink = c * 0.75f;
            }
            else if (kind == 2)
            {
                // 짙은 판에 밝은 글, 아래 등 가리개
                Box(u, y, 0.045f, w, h, 0.09f, c * 0.7f); Flat(u, Y0 + 0.045f, w - 0.1f, 0.025f, 0.093f, Paper * 0.9f); Flat(u, Y1 - 0.045f, w - 0.1f, 0.025f, 0.093f, Paper * 0.9f);
                ink = Paper;
            }
            else
            {
                // 가로대 둘에 붙인 낱글자
                Box(u, y + h * 0.28f, 0.035f, w, 0.045f, 0.05f, Iron); Box(u, y - h * 0.28f, 0.035f, w, 0.045f, 0.05f, Iron);
                ink = Paper;
            }
            float front = kind == 0 ? 0.084f : kind == 3 ? 0.075f : 0.112f, high = h - 0.16f, mark = h - 0.1f;
            if (kind == 3) for (int i = 0; i < m.Text.Length; i++) Flat(u + mark * 0.5f + (i - (m.Text.Length - 1) * 0.5f) * high * 1.06f, y, high * 1.02f, high + 0.08f, front - 0.008f, c * 0.8f);
            Write(m.Text, u + mark * 0.5f, y, high * 0.92f, high * 1.06f, high * 0.11f, front, ink);
            // 왼쪽 무늬: 단추, 바늘과 실, 태엽
            float mu = U0 + 0.08f + mark * 0.42f, rr = mark * 0.36f;
            var tone = kind == 1 || kind == 3 ? c : Paper * 0.95f;
            Ring(mu, y, rr, front, tone);
            switch (m.Seed / 7 % 3)
            {
                case 0: foreach (float a in new[] { -0.3f, 0.3f }) foreach (float b in new[] { -0.3f, 0.3f }) Flat(mu + a * rr, y + b * rr, rr * 0.2f, rr * 0.2f, front + 0.004f, tone); break;
                case 1: Line(mu - rr * 0.5f, y - rr * 0.5f, mu + rr * 0.5f, y + rr * 0.55f, 0.012f, 0.03f, front + 0.004f, tone); Line(mu - rr * 0.5f, y + rr * 0.3f, mu + rr * 0.1f, y - rr * 0.5f, 0.014f, 0.014f, front + 0.005f, tone); break;
                default: Line(mu, y, mu, y + rr * 0.6f, 0.03f, 0.02f, front + 0.004f, tone); Line(mu, y, mu + rr * 0.42f, y - rr * 0.2f, 0.03f, 0.02f, front + 0.004f, tone); break;
            }
        }

        void Ring(float u, float y, float r, float o, Tint c, float thick = 0.03f)
        {
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4, b = (i + 1) * Math.PI / 4;
                Line(u + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, u + (float)Math.Cos(b) * r, y + (float)Math.Sin(b) * r, thick, thick, o, c);
            }
        }

        void Blade()
        {
            var c = Any(s_Cloth);
            float u = m.U, h = m.H, o0 = 0.14f, o1 = 0.64f, mid = (o0 + o1) * 0.5f;
            Box(u, Y1 - 0.09f, 0.08f, 0.05f, 0.05f, 0.16f, Iron); Box(u, Y0 + 0.09f, 0.08f, 0.05f, 0.05f, 0.16f, Iron);
            Box(u, m.Y, mid, 0.13f, h, o1 - o0, c * 0.72f);
            int n = m.Text.Length;
            float cell = (h - 0.08f) / n, high = Math.Min(cell * 0.86f, 0.4f);
            // 양쪽 옆면에 세로로 쓴다
            foreach (float s in new[] { -1f, 1f })
            {
                float face = u + s * 0.068f;
                var f = new WallPoint(s, 0f, 0f);
                void Side(float a0, float b0, float a1, float b1, float off, Tint col)
                    => m_Pen.Quad(new WallPoint(face + s * off, b0, a0), new WallPoint(face + s * off, b1, a0), new WallPoint(face + s * off, b1, a1), new WallPoint(face + s * off, b0, a1), f, col, 0f);
                Side(o0 + 0.035f, Y0 + 0.035f, o1 - 0.035f, Y1 - 0.035f, 0f, Paper);
                for (int i = 0; i < n; i++)
                {
                    float y = Y1 - 0.04f - cell * (i + 0.5f);
                    foreach (var k in FacadeText.Of(m.Text[i]))
                    {
                        // 밖에서 볼 때: 오른쪽 면은 벽에서 먼 쪽이 왼쪽, 왼쪽 면은 가까운 쪽이 왼쪽이 아니라 거꾸로다
                        float A(float x) => mid - s * (x - 0.5f) * high;
                        float ax = A(k.X0), bx = A(k.X1), ay = y + (k.Y0 - 0.5f) * high, by = y + (k.Y1 - 0.5f) * high, dx = bx - ax, dy = by - ay, l = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (l < 0.004f) continue;
                        float t = high * 0.055f * k.Weight, nx = -dy / l * t, ny = dx / l * t, e = face + s * 0.006f;
                        m_Pen.Quad(new WallPoint(e, ay - ny, ax - nx), new WallPoint(e, ay + ny, ax + nx), new WallPoint(e, by + ny, bx + nx), new WallPoint(e, by - ny, bx - nx), f, c * 0.7f, 0f);
                    }
                }
            }
        }

        void Stencil()
        {
            float high = m.H - 0.1f;
            bool dark = (m_Body.R + m_Body.G + m_Body.B) / 3f > 0.62f;
            var c = Tint.Mix(m_Body, dark ? new Tint(0.2f, 0.24f, 0.3f) : Luck(0.3f) ? new Tint(0.78f, 0.6f, 0.2f) : White, 0.72f);
            Write(m.Text, m.U, m.Y, high, high * 1.05f, high * 0.13f, Skin0 + 0.002f, c);
        }

        void Posters()
        {
            float u = U0;
            var old = Paper * 0.8f;
            int n = 0;
            while (u < U1 - 0.3f && n < 4)
            {
                float w = Math.Min(Rnd(0.46f, 0.72f), U1 - u - 0.04f);
                if (w < 0.3f) break;
                float h = Math.Min(w * Rnd(1.25f, 1.5f), m.H - 0.1f), y = m.Y + Rnd(-1f, 1f) * (m.H - h - 0.06f) * 0.5f, c = u + w * 0.5f + 0.02f, lean = Rnd(-0.035f, 0.035f);
                // 밑에 남은 옛 벽보 조각
                if (Luck(0.45f)) Blot(c + Rnd(-0.1f, 0.1f), y + Rnd(-0.1f, 0.1f), w * 0.56f, h * 0.56f, 6, 0.45f, Skin0 + 0.001f, old * Rnd(0.8f, 1f));
                if (n > 0 && Luck(0.18f)) Scrap(c, y, w, h);
                else Poster(c, y, w, h, lean, n == 0);
                u += w * Rnd(0.92f, 1.15f);
                n++;
            }
        }

        void Scrap(float u, float y, float w, float h)
        {
            Blot(u, y + h * 0.2f, w * 0.48f, h * 0.24f, 6, 0.5f, Skin0 + 0.004f, Paper * 0.94f); Blot(u - w * 0.2f, y - h * 0.3f, w * 0.2f, h * 0.14f, 4, 0.4f, Skin0 + 0.004f, Paper * 0.86f);
        }

        void Poster(float u, float y, float w, float h, float lean, bool first)
        {
            const float o = Skin0 + 0.006f;
            var c = Any(s_Cloth);
            var paper = Paper * Rnd(0.86f, 1.08f);
            WallPoint P(float a, float b, float lift) => In(u + a * w - b * h * lean, y + b * h + a * w * lean, o + lift);
            void Patch(float a0, float b0, float a1, float b1, float lift, Tint t) => m_Pen.Quad(P(a0, b0, lift), P(a0, b1, lift), P(a1, b1, lift), P(a1, b0, lift), s_Out, t, 0f);
            // 귀퉁이 하나가 찢기거나 말려 있다
            if (Luck(0.4f)) { m_Pen.Quad(P(-0.5f, -0.5f, 0), P(-0.5f, 0.5f, 0), P(0.5f, 0.5f, 0), P(0.5f, -0.22f, 0), s_Out, paper, 0f); m_Pen.Quad(P(-0.5f, -0.5f, 0), P(0.5f, -0.22f, 0), P(0.24f, -0.44f, 0), P(0.1f, -0.5f, 0), s_Out, paper, 0f); }
            else Patch(-0.5f, -0.5f, 0.5f, 0.5f, 0f, paper);
            string t = first ? m.Text : FacadeRules.Posters[m_R.Next(FacadeRules.Posters.Length)];
            float high = Math.Min(h * 0.17f, w * 0.86f / t.Length);
            int kind = m_R.Next(4);
            void Head(float at, Tint ink) => Write(t, u - at * h * lean, y + at * h, high, high * 1.04f, high * 0.13f, o + 0.008f, ink);
            if (kind == 0)
            {
                // 사람 찾는 벽보: 얼굴과 글줄
                Head(0.39f, c * 0.8f);
                Patch(-0.3f, -0.12f, 0.3f, 0.26f, 0.004f, Tint.Mix(paper, Ink, 0.22f)); Face(u, y + h * 0.08f, w * 0.17f, o + 0.006f);
                Patch(-0.38f, -0.24f, 0.38f, -0.2f, 0.004f, Ink); Patch(-0.38f, -0.33f, 0.2f, -0.29f, 0.004f, Ink);
            }
            else if (kind == 1)
            {
                // 온통 물들인 공연 벽보
                Patch(-0.46f, -0.46f, 0.46f, 0.46f, 0.003f, c); Patch(-0.46f, -0.1f, 0.46f, 0f, 0.005f, paper);
                Head(0.3f, paper); Ring(u, y - h * 0.27f, w * 0.15f, o + 0.006f, paper, 0.03f);
            }
            else if (kind == 2)
            {
                // 글뿐인 알림
                Patch(-0.5f, 0.3f, 0.5f, 0.5f, 0.003f, c * 0.8f); Head(0.4f, paper);
                for (int i = 0; i < 4; i++) Patch(-0.38f, 0.18f - i * 0.13f, Rnd(0.05f, 0.4f), 0.215f - i * 0.13f, 0.004f, Ink * 1.4f);
                Patch(0.16f, -0.42f, 0.38f, -0.3f, 0.005f, new Tint(0.62f, 0.2f, 0.18f));
            }
            else
            {
                // 아래에 뜯어 가는 쪽지가 달린 종이
                Head(0.34f, Ink);
                for (int i = 0; i < 3; i++) Patch(-0.36f, 0.12f - i * 0.11f, Rnd(0.1f, 0.36f), 0.15f - i * 0.11f, 0.004f, Ink * 1.6f);
                for (int i = 0; i < 6; i++) if (Luck(0.5f)) Patch(-0.47f + i * 0.16f, -0.5f, -0.35f + i * 0.16f, -0.3f, 0.004f, m_Body * 0.8f); else Patch(-0.5f + i * 0.16f, -0.5f, -0.49f + i * 0.16f, -0.3f, 0.004f, Ink);
            }
        }

        /// <summary>인형 얼굴: 머리칼, 얼굴, 단추 눈, 꿰맨 입.</summary>
        void Face(float u, float y, float r, float o)
        {
            var hair = new[] { new Tint(0.34f, 0.23f, 0.17f), new Tint(0.6f, 0.45f, 0.25f), new Tint(0.2f, 0.19f, 0.22f) }[m_R.Next(3)];
            Flat(u, y + r * 0.12f, r * 1.9f, r * 2.1f, o, hair); Flat(u, y - r * 0.12f, r * 1.4f, r * 1.5f, o + 0.002f, Skin);
            foreach (float s in new[] { -0.36f, 0.36f }) Flat(u + s * r, y, r * 0.26f, r * 0.26f, o + 0.004f, Ink);
            Flat(u, y - r * 0.52f, r * 0.6f, r * 0.08f, o + 0.004f, new Tint(0.5f, 0.2f, 0.18f));
        }

        void Notice()
        {
            bool warm = Luck(0.6f);
            var c = warm ? new Tint(0.74f, 0.58f, 0.18f) : White;
            float front = 0.042f + 0.012f;
            Box(m.U, m.Y, 0.025f + 0.012f, m.W, m.H, 0.03f, c);
            Write(m.Text, m.U, m.Y + m.H * 0.13f, 0.25f, 0.27f, 0.034f, front + 0.002f, warm ? Ink : new Tint(0.62f, 0.18f, 0.16f));
            if (warm) for (int i = 0; i < 6; i++) { float a = U0 + 0.05f + (m.W - 0.1f) * i / 6f; Line(a, Y0 + 0.05f, a + 0.07f, Y0 + 0.16f, 0.05f, 0.05f, front + 0.002f, Ink); }
            else { Flat(m.U, Y0 + 0.16f, m.W - 0.16f, 0.025f, front + 0.002f, Ink); Flat(m.U, Y0 + 0.09f, m.W * 0.5f, 0.025f, front + 0.002f, Ink); }
            // 녹슨 못과 흘러내린 녹
            foreach (float s in new[] { -1f, 1f }) Flat(m.U + s * (m.W * 0.5f - 0.05f), Y1 - 0.06f, 0.035f, 0.09f, front + 0.004f, Rust);
        }

        /// <summary>벽 빛깔과 갈라 보이는 물감.</summary>
        Tint Spray()
        {
            var c = Any(s_Spray);
            for (int i = 0; i < 6 && Math.Abs(c.R - m_Body.R) + Math.Abs(c.G - m_Body.G) + Math.Abs(c.B - m_Body.B) < 0.5f; i++) c = Any(s_Spray);
            return c;
        }

        void Graffiti()
        {
            const float o = Skin0 + 0.003f;
            var c = Spray();
            float w = m.W, h = m.H;
            bool words = m.Text.Length > 0 && m.W >= m.Text.Length * 0.44f + 0.4f;
            bool kids = m_Wall.Place == MapLayout.Residential && Luck(0.6f);
            if (words)
            {
                float high = Math.Min(0.42f, (h - 0.3f) * 0.6f), slant = Rnd(0f, 0.22f);
                var under = Any(s_Spray);
                float y = Y1 - 0.06f - high * 0.5f;
                Write(m.Text, m.U - slant * high * 0.5f + 0.02f, y - 0.02f, high, 0.43f, 0.085f, o, under * 0.6f, slant);
                Write(m.Text, m.U - slant * high * 0.5f, y, high, 0.43f, 0.05f, o + 0.003f, c, slant);
                // 밑줄과 흘러내린 물감
                float b = y - high * 0.5f - 0.1f;
                Line(U0 + 0.1f, b, U1 - 0.14f, b + Rnd(-0.03f, 0.05f), 0.05f, 0.02f, o + 0.003f, c);
                for (int i = m_R.Next(2, 5); i > 0; i--) { float a = Rnd(U0 + 0.2f, U1 - 0.2f); Line(a, b, a, b - Rnd(0.1f, 0.3f), 0.018f, 0.01f, o + 0.003f, c); }
                return;
            }
            float u = m.U, mid = m.Y, r = Math.Min(w, h) * 0.36f;
            switch (kids ? m_R.Next(3) : 3 + m_R.Next(4))
            {
                case 0: // 해와 집
                    Ring(u - r * 0.7f, mid + r * 0.9f, r * 0.24f, o, s_Spray[2]);
                    for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3; Line(u - r * 0.7f + (float)Math.Cos(a) * r * 0.34f, mid + r * 0.9f + (float)Math.Sin(a) * r * 0.34f, u - r * 0.7f + (float)Math.Cos(a) * r * 0.5f, mid + r * 0.9f + (float)Math.Sin(a) * r * 0.5f, 0.02f, 0.02f, o, s_Spray[2]); }
                    Line(u - r * 0.5f, mid - r, u - r * 0.5f, mid - r * 0.1f, 0.03f, 0.03f, o, c); Line(u + r * 0.8f, mid - r, u + r * 0.8f, mid - r * 0.1f, 0.03f, 0.03f, o, c); Line(u - r * 0.5f, mid - r, u + r * 0.8f, mid - r, 0.03f, 0.03f, o, c);
                    Line(u - r * 0.7f, mid - r * 0.15f, u + r * 0.15f, mid + r * 0.5f, 0.03f, 0.03f, o, c); Line(u + r, mid - r * 0.15f, u + r * 0.15f, mid + r * 0.5f, 0.03f, 0.03f, o, c);
                    break;
                case 1: // 손잡은 인형 둘
                    foreach (float s in new[] { -0.6f, 0.6f })
                    {
                        float x = u + s * r; var k = Spray();
                        Ring(x, mid + r * 0.7f, r * 0.28f, o, k, 0.025f); Line(x, mid + r * 0.42f, x, mid - r * 0.3f, 0.025f, 0.025f, o, k); Line(x, mid - r * 0.3f, x - r * 0.25f, mid - r, 0.025f, 0.025f, o, k); Line(x, mid - r * 0.3f, x + r * 0.25f, mid - r, 0.025f, 0.025f, o, k); Line(x - r * 0.55f, mid, x + r * 0.55f, mid + r * 0.1f, 0.025f, 0.025f, o, k);
                    }
                    break;
                case 2: // 키 재던 눈금
                    Line(u, mid - r * 1.2f, u, mid + r * 1.2f, 0.02f, 0.02f, o, c);
                    for (int i = 0; i < 7; i++) { float y = mid - r * 0.9f + i * r * 0.32f + Rnd(-0.02f, 0.02f); Line(u - r * 0.12f, y, u + r * (i % 2 == 0 ? 0.5f : 0.3f), y, 0.016f, 0.016f, o, Spray()); }
                    break;
                case 3: // 단추 눈 얼굴
                    Ring(u, mid, r, o, c, 0.05f);
                    Ring(u - r * 0.35f, mid + r * 0.2f, r * 0.16f, o, c, 0.025f); Line(u + r * 0.22f, mid + r * 0.34f, u + r * 0.5f, mid + r * 0.06f, 0.035f, 0.035f, o, c); Line(u + r * 0.5f, mid + r * 0.34f, u + r * 0.22f, mid + r * 0.06f, 0.035f, 0.035f, o, c);
                    Line(u - r * 0.45f, mid - r * 0.35f, u + r * 0.45f, mid - r * 0.35f, 0.03f, 0.03f, o, c); for (int i = -2; i <= 2; i++) Line(u + i * r * 0.18f, mid - r * 0.46f, u + i * r * 0.18f, mid - r * 0.24f, 0.02f, 0.02f, o, c);
                    break;
                case 4: // 날짜를 센 금
                    for (int g = 0; g < 4; g++) { float x = U0 + 0.1f + g % 2 * w * 0.46f, y = mid + (g < 2 ? r * 0.5f : -r * 0.6f); int n = g == 3 ? m_R.Next(1, 4) : 4; for (int i = 0; i < n; i++) Line(x + i * 0.08f, y - 0.14f, x + i * 0.08f + 0.01f, y + 0.14f, 0.022f, 0.016f, o, c); if (n == 4) Line(x - 0.03f, y - 0.1f, x + 0.29f, y + 0.1f, 0.022f, 0.016f, o, c); }
                    break;
                case 5: // 가위표와 화살표
                    Line(u - r * 0.9f, mid, u + r * 0.8f, mid + 0.02f, 0.06f, 0.05f, o, c); Line(u + r * 0.8f, mid + 0.02f, u + r * 0.3f, mid + r * 0.45f, 0.06f, 0.04f, o, c); Line(u + r * 0.8f, mid + 0.02f, u + r * 0.3f, mid - r * 0.45f, 0.06f, 0.04f, o, c);
                    for (int i = 0; i < 3; i++) { float a = Rnd(u - r * 0.8f, u + r * 0.5f); Line(a, mid, a, mid - Rnd(0.1f, 0.35f), 0.018f, 0.01f, o, c); }
                    break;
                default: // 실에 매달린 마음
                    Line(u, mid + r * 0.3f, u + r * 0.06f, mid + r * 1.3f, 0.015f, 0.015f, o, c);
                    Line(u, mid - r * 0.8f, u - r * 0.75f, mid + r * 0.05f, 0.05f, 0.05f, o, c); Line(u - r * 0.75f, mid + r * 0.05f, u - r * 0.4f, mid + r * 0.5f, 0.05f, 0.05f, o, c); Line(u - r * 0.4f, mid + r * 0.5f, u, mid + r * 0.2f, 0.05f, 0.05f, o, c);
                    Line(u, mid - r * 0.8f, u + r * 0.75f, mid + r * 0.05f, 0.05f, 0.05f, o, c); Line(u + r * 0.75f, mid + r * 0.05f, u + r * 0.4f, mid + r * 0.5f, 0.05f, 0.05f, o, c); Line(u + r * 0.4f, mid + r * 0.5f, u, mid + r * 0.2f, 0.05f, 0.05f, o, c);
                    break;
            }
        }

        // ── 세월 ─────────────────────

        void Crack()
        {
            var c = m_Body * 0.42f;
            float u = m.U + Rnd(-0.3f, 0.3f) * m.W, y = Y1, drift = Rnd(-0.1f, 0.1f);
            int n = 6 + m_R.Next(3);
            float t = 0.032f;
            for (int i = 0; i < n; i++)
            {
                float nu = Hold(u + drift + Rnd(-0.16f, 0.16f), U0 + 0.04f, U1 - 0.04f), ny = y - m.H / n, nt = t * 0.84f;
                Line(u, y, nu, ny, t, nt, Skin0, c);
                // 곁가지
                if (i > 0 && ny > Y0 + 0.34f && Luck(0.55f)) { float s = Luck(0.5f) ? 1f : -1f, bu = nu + s * Rnd(0.12f, 0.3f), by = ny - Rnd(0.02f, 0.2f); Line(nu, ny, bu, by, nt * 0.7f, 0.008f, Skin0, c); if (Luck(0.4f)) Line(bu, by, bu + s * 0.1f, by - 0.12f, 0.01f, 0.004f, Skin0, c); }
                u = nu; y = ny; t = nt;
            }
            // 금이 만난 자리에서 떨어진 조각
            if (Luck(0.6f)) { float py = Rnd(Y0 + 0.3f, Y1 - 0.3f); Blot(m.U, py, 0.17f, 0.13f, 6, 0.4f, Skin0 + 0.002f, m_Body * 0.66f, 0.5f); }
        }

        void Peel()
        {
            bool bricky = m_Wall.Of.Look != PlanLook.Brick && !FacadeRules.Works(m_Wall.Of.Look) && m_Wall.Of.Look != PlanLook.Stone;
            var raw = FacadeRules.Works(m_Wall.Of.Look) ? Rust : bricky ? Tint.Mix(Brick, m_Body, 0.25f) : m_Body * 0.7f;
            float ru = m.W * 0.5f, ry = m.H * 0.5f;
            int seed = m_R.Next(9999);
            m_R = new Random(seed); Blot(m.U, m.Y, ru, ry, 12, 0.34f, Skin0, Tint.Mix(m_Body, White, 0.4f));
            m_R = new Random(seed); Blot(m.U, m.Y - 0.012f, ru * 0.92f, ry * 0.92f, 12, 0.34f, Skin0 + 0.002f, raw, 0.6f);
            if (bricky)
                for (int row = 0; row < (int)(m.H / 0.13f); row++)
                {
                    // 드러난 벽돌의 줄눈
                    float y = m.Y - ry * 0.55f + row * 0.13f;
                    if (y > m.Y + ry * 0.55f) break;
                    float half = ru * 0.56f * (float)Math.Sqrt(Math.Max(0.05f, 1f - (y - m.Y) * (y - m.Y) / (ry * ry)));
                    Flat(m.U, y, half * 2f, 0.016f, Skin0 + 0.004f, raw * 1.35f);
                    for (float a = -half + (row % 2 == 0 ? 0.08f : 0.2f); a < half - 0.03f; a += 0.25f) Line(m.U + a, y, m.U + a, Math.Min(y + 0.13f, m.Y + ry * 0.6f), 0.014f, 0.014f, Skin0 + 0.004f, raw * 1.35f);
                }
            else for (int i = 0; i < 3; i++) Blot(m.U + Rnd(-0.3f, 0.3f) * m.W, m.Y + Rnd(-0.3f, 0.3f) * m.H, ru * 0.25f, ry * 0.2f, 6, 0.4f, Skin0 + 0.004f, raw * Rnd(0.75f, 1.2f));
        }

        void Stain()
        {
            bool metal = FacadeRules.Works(m_Wall.Of.Look) || m_Wall.Place == MapLayout.Port;
            var c = metal ? Tint.Mix(m_Body, Rust, 0.62f) : m_Wall.Place == MapLayout.Marsh || m_Wall.Place == MapLayout.Woods ? Tint.Mix(m_Body, new Tint(0.2f, 0.26f, 0.14f), 0.55f) : m_Body * 0.72f;
            int n = 3 + m_R.Next(4);
            for (int i = 0; i < n; i++)
            {
                float u = U0 + m.W * (i + 0.5f) / n + Rnd(-0.05f, 0.05f), w = m.W / n * Rnd(0.5f, 0.95f), l = m.H * Rnd(0.35f, 1f);
                float o = Skin0 + i % 3 * 0.0015f;
                Line(u, Y1, u + Rnd(-0.02f, 0.02f), Y1 - l * 0.55f, w, w * 0.6f, o, c * Rnd(0.92f, 1.06f)); Line(u, Y1 - l * 0.55f, u, Y1 - l, w * 0.6f, w * 0.3f, o, Tint.Mix(c, m_Body, 0.35f));
            }
            if (metal) Box(m.U, Y1 - 0.05f, 0.03f, m.W * 0.9f, 0.05f, 0.03f, Rust * 0.8f);
        }

        // ── 달린 것 ─────────────────────

        void Pipes()
        {
            bool lagged = m_Wall.Snow;
            var c = lagged ? White * 0.94f : Luck(0.35f) ? Rust * 1.15f : Luck(0.5f) ? Steel : Tint.Mix(m_Body, Iron, 0.3f);
            float t = lagged ? 0.17f : Rnd(0.08f, 0.13f), a = U0 + 0.1f + t * 0.5f, b = U1 - 0.1f - t * 0.5f, turn = Y0 + m.H * Rnd(0.35f, 0.7f), o = t * 0.5f + 0.05f;
            bool swap = Luck(0.5f);
            if (swap) { float k = a; a = b; b = k; }
            // 아래에서 올라와 한 번 꺾이고 다시 오른다
            Box(a, (Y0 + turn) * 0.5f, o, t, turn - Y0, t, c); Box(b, (turn + Y1) * 0.5f, o, t, Y1 - turn, t, c);
            Box((a + b) * 0.5f, turn, o, Math.Abs(a - b) + t * 1.5f, t * 1.15f, t * 1.15f, c * 0.94f);
            foreach (var (u, y) in new[] { (a, Y0 + (turn - Y0) * 0.45f), (b, turn + (Y1 - turn) * 0.6f) }) Box(u, y, t * 0.5f + 0.04f, t + 0.07f, 0.05f, t + 0.07f, Iron);
            // 지붕까지 가지 않는 관은 벽 속으로 들어간다
            if (m.H < m_Wall.Height - 0.4f) Box(b, Y1 - t * 0.9f, 0.05f, t * 1.7f, t * 1.7f, 0.06f, Iron);
            switch (m_R.Next(3))
            {
                case 0: // 밸브
                    Box(a, Y0 + (turn - Y0) * 0.7f, o + t * 0.5f + 0.02f, 0.05f, 0.05f, 0.04f, Iron); Ring(a, Y0 + (turn - Y0) * 0.7f, 0.09f, 0.23f, new Tint(0.6f, 0.2f, 0.16f), 0.03f);
                    break;
                case 1: // 나란한 가는 관
                    Box(Hold(a + (a < b ? t : -t), U0 + 0.03f, U1 - 0.03f), (Y0 + turn - 0.1f) * 0.5f, 0.05f, 0.04f, Math.Max(0.1f, turn - 0.1f - Y0), 0.04f, c * 0.8f);
                    break;
                default: // 이음매에서 샌 자국
                    Line(b, turn - t * 0.6f, b, Math.Max(Y0, turn - 0.7f), 0.1f, 0.02f, Skin0, m_Body * 0.7f);
                    break;
            }
        }

        void Vent()
        {
            float h = 0.5f, y = Y0 + h * 0.5f + 0.02f;
            var c = Luck(0.5f) ? Steel : Tint.Mix(m_Body, White, 0.3f);
            if (m.Variant < 3)
            {
                // 살을 댄 네모 환풍구
                Box(m.U, y, 0.06f, m.W - 0.06f, h, 0.1f, c); Flat(m.U, y, m.W - 0.16f, h - 0.1f, 0.112f, Ink * 0.7f);
                for (int i = 0; i < 4; i++) m_Pen.Quad(new WallPoint(U0 + 0.08f, y - 0.15f + i * 0.1f, 0.116f), new WallPoint(U0 + 0.08f, y - 0.1f + i * 0.1f, 0.15f), new WallPoint(U1 - 0.08f, y - 0.1f + i * 0.1f, 0.15f), new WallPoint(U1 - 0.08f, y - 0.15f + i * 0.1f, 0.116f), s_Out, c * 0.85f, 0f);
            }
            else
            {
                // 바람개비 환풍기: 날개 셋이 멈춰 있다
                float s = Math.Min(m.W - 0.06f, h);
                Box(m.U, y, 0.06f, s, s, 0.1f, c); Flat(m.U, y, s - 0.08f, s - 0.08f, 0.112f, Ink * 0.7f);
                float turn = Rnd(0f, 2f);
                if (!Live || !LivingRules.FanTurns(m.Seed))   // 도는 날개는 게임이 따로 단다 (World/LivingMap.cs)
                    for (int i = 0; i < 3; i++) { double a = turn + i * Math.PI * 2 / 3; Line(m.U, y, m.U + (float)Math.Cos(a) * s * 0.38f, y + (float)Math.Sin(a) * s * 0.38f, 0.05f, 0.13f, 0.118f, c * 0.8f); }
                Flat(m.U, y, 0.08f, 0.08f, 0.124f, Iron);
            }
            // 위로 밴 그을음
            Blot(m.U, Y1 - 0.14f, m.W * 0.42f, 0.13f, 6, 0.4f, Skin0, m_Body * 0.6f);
        }

        void Duct()
        {
            var c = Luck(0.5f) ? Steel : Steel * 0.82f;
            float w = 0.42f;
            Box(m.U, Y0 + 0.2f, 0.15f, 0.7f, 0.4f, 0.28f, c * 0.9f); Flat(m.U, Y0 + 0.2f, 0.52f, 0.24f, 0.294f, Ink * 0.8f); for (int i = 0; i < 3; i++) Flat(m.U, Y0 + 0.12f + i * 0.08f, 0.52f, 0.02f, 0.297f, c);
            Box(m.U, (Y0 + 0.4f + Y1) * 0.5f, 0.14f, w, Y1 - Y0 - 0.4f, 0.24f, c);
            for (float y = Y0 + 0.75f; y < Y1 - 0.1f; y += 0.95f) Box(m.U, y, 0.14f, w + 0.07f, 0.05f, 0.29f, c * 0.7f);
            if (Luck(0.6f)) Flat(m.U + 0.05f, Y0 + 0.62f + Rnd(0f, 0.3f), 0.26f, 0.2f, 0.264f, Rust);
        }

        void Ladder()
        {
            bool wood = Rustic;
            var c = wood ? OldWood : Luck(0.4f) ? Rust : Iron * 1.4f;
            float t = wood ? 0.07f : 0.045f, o = 0.19f;
            foreach (float s in new[] { -1f, 1f })
            {
                Box(m.U + s * 0.24f, m.Y, o, t, m.H, t, c, 0.3f);
                if (!wood) foreach (float y in new[] { Y0 + 0.35f, Y1 - 0.3f }) Box(m.U + s * 0.24f, y, 0.09f, 0.04f, 0.04f, 0.18f, c * 0.8f);
            }
            int n = (int)((m.H - 0.2f) / 0.34f), gone = wood && Luck(0.6f) ? m_R.Next(1, Math.Max(2, n)) : -1;
            for (int i = 0; i < n; i++) if (i != gone) Box(m.U, Y0 + 0.2f + i * 0.34f, o, 0.46f, 0.04f, 0.04f, c * 0.92f);
        }

        void FireStair()
        {
            // 높은 층의 쇠 발코니: 성긴 바닥살, 난간, 지붕으로 오르는 비낀 계단, 접어 올린 아래 사다리
            var c = Luck(0.5f) ? Iron * 1.25f : Rust * 0.9f;
            float y = Y0 + 0.16f, w = m.W - 0.1f, a = m.U - w * 0.5f, b = m.U + w * 0.5f;
            for (int i = 0; i < 5; i++) Box(m.U, y, 0.08f + i * 0.17f, w, 0.035f, 0.035f, c);
            foreach (float u in new[] { a + 0.02f, m.U, b - 0.02f }) { Box(u, y - 0.03f, 0.4f, 0.04f, 0.05f, 0.78f, c * 0.85f); }
            float rail = Math.Min(y + 0.85f, Y1 - 0.03f);
            Box(m.U, rail, 0.76f, w, 0.04f, 0.04f, c); Box(m.U, (y + rail) * 0.5f, 0.76f, w, 0.025f, 0.025f, c);
            for (int i = 0; i < 6; i++) Box(a + 0.02f + (w - 0.04f) * i / 5f, (y + rail) * 0.5f, 0.76f, 0.03f, rail - y, 0.03f, c);
            bool flip = Luck(0.5f);
            float s0 = flip ? b - 0.35f : a + 0.35f, s1 = flip ? a + 0.5f : b - 0.5f, top = Y1 - 0.06f;
            foreach (float o in new[] { 0.14f, 0.5f }) m_Pen.Beam(new WallPoint(s0, y + 0.03f, o), new WallPoint(s1, top, o), 0.045f, c);
            int n = (int)((top - y) / 0.27f);
            for (int i = 1; i < n; i++) { float k = i / (float)n; Box(s0 + (s1 - s0) * k, y + (top - y) * k, 0.32f, 0.2f, 0.03f, 0.36f, c * 0.9f); }
        }

        void Cooler()
        {
            bool two = m.Variant > 2;
            var c = Tint.Mix(White, Rust, Rnd(0f, 0.22f));
            float y = Y0 + 0.42f, w = two ? 0.94f : 0.8f, h = two ? 0.66f : 0.56f;
            Box(m.U, y, 0.17f, w, h, 0.24f, c);
            foreach (float s in two ? new[] { -0.23f, 0.23f } : new[] { -0.1f })
            {
                float r = two ? 0.17f : 0.21f;
                Blot(m.U + s, y, r, r, 8, 0f, 0.293f, Ink);
                float turn = Rnd(0f, 2f);
                for (int i = 0; i < 3; i++) { double a = turn + i * Math.PI * 2 / 3; Line(m.U + s, y, m.U + s + (float)Math.Cos(a) * r * 0.85f, y + (float)Math.Sin(a) * r * 0.85f, 0.04f, 0.09f, 0.297f, Steel * 0.8f); }
                Line(m.U + s - r, y, m.U + s + r, y, 0.015f, 0.015f, 0.301f, c); Line(m.U + s, y - r, m.U + s, y + r, 0.015f, 0.015f, 0.301f, c);
            }
            if (!two) for (int i = 0; i < 4; i++) Flat(m.U + 0.27f, y - 0.15f + i * 0.1f, 0.18f, 0.02f, 0.293f, Steel);
            foreach (float s in new[] { -0.3f, 0.3f }) Box(m.U + s, y - h * 0.5f - 0.03f, 0.15f, 0.05f, 0.05f, 0.3f, Iron);
            // 물이 떨어져 생긴 자국
            Line(m.U + 0.2f, y - h * 0.5f, m.U + 0.22f, Y0, 0.07f, 0.02f, Skin0, m_Body * 0.68f);
        }

        void Planks()
        {
            Blot(m.U, m.Y, m.W * 0.46f, m.H * 0.46f, 8, 0.25f, Skin0, Ink);
            int n = 3 + m_R.Next(2);
            for (int i = 0; i < n; i++)
            {
                float y = Y0 + m.H * (i + 0.5f) / n, tilt = Rnd(-0.06f, 0.06f), hw = m.W * Rnd(0.4f, 0.47f), t = 0.1f;
                var c = (Rustic ? OldWood : Wood) * Rnd(0.8f, 1.2f);
                float o = 0.05f + i % 2 * 0.014f;
                // 얇은 널: 앞면과 윗면만
                WallPoint A(float s, float up) => In(m.U + s * hw, y + s * tilt + up, o + 0.03f);
                m_Pen.Quad(A(-1f, -t), A(-1f, t), A(1f, t), A(1f, -t), s_Out, c, 0.6f);
                var p = A(-1f, t); var q = A(1f, t);
                m_Pen.Quad(p, new WallPoint(p.U, p.Y, 0.01f), new WallPoint(q.U, q.Y, 0.01f), q, new WallPoint(0f, 1f, 0f), c * 1.1f, 0.6f);
                foreach (float s in new[] { -0.88f, 0.88f }) Flat(m.U + s * hw, Hold(y + s * tilt, Y0 + 0.02f, Y1 - 0.02f), 0.03f, 0.03f, o + 0.033f, Iron);
            }
        }

        void Hood()
        {
            bool snow = m_Wall.Snow;
            var c = Rustic ? Wood : m.Variant < 3 ? Any(s_Cloth) * 0.85f : Steel * 0.8f;
            // 비낀 판 하나에 옆 받침 둘
            WallPoint a = new WallPoint(U0, Y1, 0.01f), b = new WallPoint(U1, Y1, 0.01f), d = new WallPoint(U0, Y0 + 0.05f, 0.29f), e = new WallPoint(U1, Y0 + 0.05f, 0.29f);
            var up = new WallPoint(0f, 1f, 0.6f);
            if (m.Variant % 2 == 0 && !snow) for (int i = 0; i < 6; i++) { float k0 = U0 + m.W * i / 6f, k1 = k0 + m.W / 6f; m_Pen.Quad(new WallPoint(k0, Y1, 0.01f), new WallPoint(k1, Y1, 0.01f), new WallPoint(k1, Y0 + 0.05f, 0.29f), new WallPoint(k0, Y0 + 0.05f, 0.29f), up, i % 2 == 0 ? c : Paper, 0f); }
            else m_Pen.Quad(a, b, e, d, up, snow ? Snow : c, 0.3f);
            m_Pen.Quad(a, b, e, d, new WallPoint(0f, -1f, -0.6f), c * 0.6f, 0f);
            Box(m.U, Y0 + 0.03f, 0.285f, m.W, 0.05f, 0.02f, c * 0.8f);
            foreach (float s in new[] { U0 + 0.03f, U1 - 0.03f }) m_Pen.Beam(new WallPoint(s, Y0 + 0.03f, 0.03f), new WallPoint(s, Y0 + 0.05f, 0.26f), 0.03f, Iron);
        }

        void Banner()
        {
            var c = Any(s_Cloth);
            Box(m.U, Y1 - 0.04f, 0.08f, m.W, 0.045f, 0.045f, new Tint(0.55f, 0.43f, 0.22f)); foreach (float s in new[] { -0.3f, 0.3f }) Box(m.U + s, Y1 - 0.04f, 0.03f, 0.04f, 0.04f, 0.06f, Iron);
            if (Live) return;   // 천은 나부끼는 그물로 따로 단다 (World/LivingMap.cs)
            const float w = 0.28f, o = 0.08f;
            float foot = Y0 + 0.2f, torn = Luck(0.35f) ? Rnd(0.1f, 0.3f) : 0f;
            WallPoint P(float u, float y, float lift = 0f) => new WallPoint(m.U + u, y, o + lift);
            m_Pen.Quad(P(-w, foot + torn), P(-w, Y1 - 0.06f), P(w, Y1 - 0.06f), P(w, foot), s_Out, c, 0.2f);
            // 제비꼬리
            m_Pen.Quad(P(-w, foot + torn), P(0f, foot + torn * 0.5f), P(-w * 0.6f, Y0 + torn), P(-w, Y0 + torn), s_Out, c, 0.2f); m_Pen.Quad(P(w, foot), P(0f, foot + torn * 0.5f), P(w * 0.6f, Y0), P(w, Y0), s_Out, c, 0.2f);
            foreach (float s in new[] { -1f, 1f }) Flat(m.U + s * (w - 0.04f), (foot + torn + Y1 - 0.06f) * 0.5f, 0.025f, Y1 - 0.06f - foot - torn, o + 0.004f, new Tint(0.72f, 0.58f, 0.3f));
            float y = Y1 - 0.5f; var g = new Tint(0.76f, 0.64f, 0.38f);
            Ring(m.U, y, 0.16f, o + 0.005f, g); for (int i = 0; i < 4; i++) Flat(m.U + (i % 2 == 0 ? -0.05f : 0.05f), y + (i < 2 ? 0.05f : -0.05f), 0.035f, 0.035f, o + 0.005f, g);
            if (m.Variant > 2) for (int i = 0; i < 3; i++) Line(m.U - 0.14f, y - 0.35f - i * 0.1f, m.U + 0.14f, y - 0.35f - i * 0.1f, 0.03f, 0.03f, o + 0.005f, g);
        }

        void Cable()
        {
            int n = 1 + m_R.Next(3);
            for (int k = 0; k < n; k++)
            {
                float y = Y1 - 0.06f - k * 0.05f, sag = Rnd(0.1f, 0.24f), o = 0.05f + k * 0.02f;
                int parts = 2 * Math.Max(1, (int)Math.Round(m.W / 2f));
                for (int i = 0; i < parts * 2; i++)
                {
                    float A(int j) => U0 + 0.04f + (m.W - 0.08f) * j / (parts * 2f);
                    float H(int j) { float f = j % 4 / 4f; return y - sag * 4f * f * (1f - f); }
                    Line(A(i), H(i), A(i + 1), i % 4 == 3 ? y : H(i + 1), 0.028f, 0.028f, o, Ink);
                }
            }
            for (int i = 0; i <= (int)Math.Round(m.W / 2f); i++) Box(Hold(U0 + 0.04f + i * (m.W - 0.08f) / Math.Max(1, (int)Math.Round(m.W / 2f)), U0 + 0.04f, U1 - 0.04f), Y1 - 0.09f, 0.05f, 0.07f, 0.16f, 0.09f, White * 0.8f);
            if (Luck(0.5f)) Box(m.U, Y0 + 0.14f, 0.07f, 0.28f, 0.2f, 0.12f, Steel * 0.9f);
        }

        void Plate()
        {
            var c = Any(s_Cloth);
            Box(m.U, Y1 - 0.12f, 0.03f, 0.4f, 0.2f, 0.05f, Rustic ? Wood : White);
            Write((1 + m.Seed % 98).ToString(), m.U, Y1 - 0.12f, 0.14f, 0.15f, 0.022f, 0.06f, Rustic ? Paper : Ink);
            Box(m.U, Y0 + 0.2f, 0.1f, 0.36f, 0.28f, 0.16f, c * 0.8f); Box(m.U, Y0 + 0.35f, 0.1f, 0.42f, 0.03f, 0.19f, c * 0.6f); Flat(m.U, Y0 + 0.26f, 0.24f, 0.03f, 0.184f, Ink);
            if (Luck(0.5f)) m_Pen.Quad(new WallPoint(m.U - 0.07f, Y0 + 0.25f, 0.186f), new WallPoint(m.U - 0.07f, Y0 + 0.33f, 0.188f), new WallPoint(m.U + 0.09f, Y0 + 0.31f, 0.188f), new WallPoint(m.U + 0.09f, Y0 + 0.25f, 0.186f), s_Out, Paper, 0f);
        }

        // ── 풀과 물과 눈 ─────────────────────

        void Ivy()
        {
            bool dry = m_Wall.Snow || Luck(m_Wall.Place == MapLayout.Residential ? 0.3f : 0.12f);
            var leaf = dry ? new Tint(0.44f, 0.31f, 0.17f) : m_Wall.Place == MapLayout.Marsh ? new Tint(0.29f, 0.35f, 0.17f) : new Tint(0.24f, 0.37f, 0.18f);
            var stem = new Tint(0.27f, 0.21f, 0.15f);
            int vines = 2 + m_R.Next(2), leaves = (int)(m.W * m.H * (dry ? 7f : 13f)) + 8;
            var spine = new List<(float u, float y)>();
            for (int v = 0; v < vines; v++)
            {
                float u = m.U + Rnd(-0.34f, 0.34f) * m.W, y = Y0, reach = Y0 + m.H * (v == 0 ? 0.97f : Rnd(0.5f, 0.9f));
                while (y < reach - 0.05f)
                {
                    float ny = Math.Min(reach, y + Rnd(0.28f, 0.5f)), nu = Hold(u + Rnd(-0.22f, 0.22f), U0 + 0.1f, U1 - 0.1f);
                    Line(u, y, nu, ny, 0.035f, 0.022f, Skin0 + 0.002f, stem);
                    spine.Add((nu, ny)); spine.Add(((u + nu) * 0.5f, (y + ny) * 0.5f));
                    u = nu; y = ny;
                }
            }
            // 아래는 우거지고 위로 갈수록 성기다
            for (int i = 0; i < leaves; i++)
            {
                var (su, sy) = spine[m_R.Next(spine.Count)];
                float up = (sy - Y0) / Math.Max(0.1f, m.H), s = Rnd(0.1f, 0.17f) * (1.25f - 0.45f * up), u = Hold(su + Rnd(-0.26f, 0.26f) * (1.2f - up), U0 + s, U1 - s), y = Hold(sy + Rnd(-0.2f, 0.2f), Y0 + s, Y1 - s), a = Rnd(0f, 6.28f), o = Skin0 + Rnd(0.01f, 0.07f);
                float ca = (float)Math.Cos(a) * s, sa = (float)Math.Sin(a) * s;
                // 끝이 들린 마름모 잎
                m_Pen.Quad(new WallPoint(u - ca, y - sa, o), new WallPoint(u - sa * 0.62f, y + ca * 0.62f, o + 0.03f), new WallPoint(u + ca, y + sa, o + 0.015f), new WallPoint(u + sa * 0.62f, y - ca * 0.62f, o + 0.03f), s_Out, leaf * Rnd(0.72f, 1.28f), 0f);
            }
            if (m_Wall.Place == MapLayout.Resort && !dry) Blossoms(8);
        }

        void Blossoms(int n)
        {
            var c = Any(s_Petal);
            for (; n > 0; n--) { float u = Rnd(U0 + 0.07f, U1 - 0.07f), y = Rnd(Y0 + 0.3f, Y1 - 0.07f); Blot(u, y, 0.055f, 0.055f, 4, 0.1f, 0.15f, c * Rnd(0.85f, 1.1f)); }
        }

        void Trellis()
        {
            var c = m.Variant < 3 ? White : Wood;
            foreach (float s in new[] { -1f, 0f, 1f }) Box(m.U + s * (m.W * 0.5f - 0.05f), m.Y, 0.05f, 0.04f, m.H, 0.035f, c);
            int rows = (int)(m.H / 0.42f);
            for (int i = 0; i <= rows; i++) Box(m.U, Y0 + 0.03f + (m.H - 0.06f) * i / rows, 0.075f, m.W, 0.035f, 0.025f, c * 0.95f);
            bool dry = m_Wall.Snow || Luck(0.15f);
            var leaf = dry ? new Tint(0.42f, 0.3f, 0.18f) : new Tint(0.26f, 0.4f, 0.2f);
            float side = Luck(0.5f) ? -1f : 1f;
            for (int i = 0; i < (int)(m.W * m.H * (dry ? 7f : 16f)); i++)
            {
                float up = (float)Math.Pow(m_R.NextDouble(), 1.4), s = Rnd(0.08f, 0.13f), u = Hold(m.U + side * (up - 0.4f) * m.W * 0.5f + Rnd(-0.45f, 0.45f) * m.W, U0 + s, U1 - s), y = Hold(Y0 + up * m.H, Y0 + s, Y1 - s), a = Rnd(0f, 6.28f), ca = (float)Math.Cos(a) * s, sa = (float)Math.Sin(a) * s, o = Rnd(0.1f, 0.13f);
                m_Pen.Quad(new WallPoint(u - ca, y - sa, o), new WallPoint(u - sa * 0.6f, y + ca * 0.6f, o + 0.02f), new WallPoint(u + ca, y + sa, o + 0.01f), new WallPoint(u + sa * 0.6f, y - ca * 0.6f, o + 0.02f), s_Out, leaf * Rnd(0.75f, 1.25f), 0f);
            }
            if (!dry) Blossoms(10);
        }

        void Icicles()
        {
            // 얼어붙은 관과 그 위에 쌓인 눈, 길이가 저마다 다른 고드름
            float y = Y1 - 0.12f;
            Box(m.U, y, 0.1f, m.W - 0.04f, 0.1f, 0.1f, Steel * 0.9f); Box(m.U, y + 0.075f, 0.1f, m.W - 0.1f, 0.06f, 0.14f, Snow, 0.1f);
            int n = Math.Max(4, (int)(m.W / 0.15f));
            float swell = Rnd(0f, 6f);
            for (int i = 0; i < n; i++)
            {
                if (Luck(0.16f)) continue;
                float u = U0 + 0.07f + (m.W - 0.14f) * (i + 0.5f) / n, l = Hold((0.16f + 0.15f * (float)Math.Sin(swell + i * 0.8f)) + Rnd(0.02f, 0.2f), 0.07f, m.H - 0.2f);
                m_Pen.Spike(new WallPoint(u, y - 0.05f, 0.1f), l, Rnd(0.022f, 0.04f), Ice * Rnd(0.92f, 1.06f));
            }
        }

        void Frost()
        {
            // 바람이 몰아 붙인 눈: 벽에 기댄 비탈과 그 위로 번진 서리
            int n = Math.Max(3, (int)(m.W / 0.35f));
            float last = 0.04f;
            for (int i = 0; i < n; i++)
            {
                float a = U0 + m.W * i / n, b = U0 + m.W * (i + 1) / n, h = i == n - 1 ? 0.04f : 0.14f + 0.22f * (float)Math.Sin(Math.PI * (i + 1f) / n) * Rnd(0.6f, 1f);
                m_Pen.Quad(new WallPoint(a, last, 0.036f), new WallPoint(b, h, 0.036f), new WallPoint(b, 0.005f, 0.06f + h * 0.6f), new WallPoint(a, 0.005f, 0.06f + last * 0.6f), new WallPoint(0f, 0.6f, 1f), Snow, 0.1f);
                last = h;
            }
            for (int i = 0; i < n; i++) { float u = Rnd(U0 + 0.15f, U1 - 0.15f); Blot(u, Rnd(0.16f, 0.4f), Rnd(0.14f, 0.3f), Rnd(0.12f, 0.28f), 8, 0.5f, Skin0 + i % 3 * 0.001f, Tint.Mix(m_Body, Ice, 0.8f)); }
        }

        void Net()
        {
            var c = Luck(0.5f) ? new Tint(0.33f, 0.41f, 0.36f) : new Tint(0.52f, 0.45f, 0.33f);
            Box(m.U, Y1 - 0.05f, 0.06f, m.W, 0.06f, 0.06f, OldWood);
            int n = Math.Max(3, (int)(m.W / 0.2f));
            float Foot(float k) => Y0 + 0.12f + 0.3f * (float)Math.Abs(Math.Sin(k * 3.1f + m.Seed));
            for (int i = 0; i < n; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    // 마름모 그물: 비낀 줄 두 방향
                    float k0 = (i + 0.5f) / n, k1 = Hold(k0 + s * 0.42f * m.H / m.W, 0.02f, 0.98f), f = Foot(k1);
                    Line(U0 + k0 * m.W, Y1 - 0.08f, U0 + k1 * m.W, f, 0.014f, 0.014f, 0.07f + (s > 0f ? 0.004f : 0f), c);
                }
            for (int i = 0; i < n; i++) { float a = i / (float)n, b = (i + 1f) / n; Line(U0 + a * m.W, Foot(a), U0 + b * m.W, Foot(b), 0.03f, 0.03f, 0.08f, c * 0.8f); }
            for (int i = 0; i < 3; i++) { float k = (i + 0.5f + Rnd(-0.2f, 0.2f)) / 3f; Box(Hold(U0 + k * m.W, U0 + 0.06f, U1 - 0.06f), Foot(k), 0.11f, 0.1f, 0.1f, 0.1f, i % 2 == 0 ? new Tint(0.68f, 0.36f, 0.2f) : White); }
        }

        void Tide()
        {
            // 물이 빠진 자국: 짙은 진흙 띠, 그 위의 옅은 소금 줄
            var mud = Tint.Mix(m_Body, new Tint(0.2f, 0.19f, 0.12f), 0.66f);
            int n = Math.Max(4, (int)(m.W / 0.45f));
            float last = Rnd(0.3f, 0.5f);
            for (int i = 0; i < n; i++)
            {
                float a = U0 + m.W * i / n, b = U0 + m.W * (i + 1) / n, h = Hold(last + Rnd(-0.1f, 0.1f), 0.24f, 0.52f);
                m_Pen.Quad(In(a, Y0, Skin0), In(a, last, Skin0), In(b, h, Skin0), In(b, Y0, Skin0), s_Out, mud * Rnd(0.94f, 1.06f), 0.3f);
                Line(a, last + 0.03f, b, h + 0.03f, 0.02f, 0.02f, Skin0 + 0.002f, Tint.Mix(m_Body, White, 0.35f));
                last = h;
            }
            for (int i = 0; i < n; i++) { float u = Rnd(U0 + 0.1f, U1 - 0.1f); Line(u, Rnd(0.2f, 0.34f), u + Rnd(-0.03f, 0.03f), Y0, 0.05f, 0.02f, Skin0 + 0.004f, new Tint(0.26f, 0.33f, 0.16f) * Rnd(0.8f, 1.2f)); }
        }
    }
}
