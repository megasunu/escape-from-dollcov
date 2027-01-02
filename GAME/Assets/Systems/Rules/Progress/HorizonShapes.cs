using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 지도 가장자리 너머의 먼 풍경: 지도마다 다른 실루엣과 하늘, 별, 해와 달을 그물 하나로 만든다.
    /// 점은 보는 이에게서 뻗은 쪽(길이 1)만 지닌다. 얼마나 먼지는 겹(<see cref="Pt.Layer"/>)이 정한다.
    /// 조각은 가까운 겹부터 늘어놓고 하늘을 맨 끝에 두어, 가려진 자리는 깊이에서 걸러져 칠하지 않는다.
    /// 각도는 모두 도(°)이고 0 이 북쪽(+z), 90 이 동쪽(+x)이다. 지평선 밑은 만들지 않는다 (배경색이 안개와 같은 빛깔이라 이어진다).
    /// </summary>
    public static class HorizonShapes
    {
        /// <summary>점의 갈래. 셰이더(Dollcov/Horizon)와 같은 수를 쓴다.</summary>
        public const int Land = 0, Sky = 1, Star = 2, Orb = 3;
        /// <summary>겹: 하늘, 별, 해와 달, 먼 겹, 가운데 겹, 가까운 겹, 그 앞의 살림(배와 기중기).</summary>
        public const int LSky = 0, LStar = 1, LOrb = 2, LFar = 3, LMid = 4, LNear = 5, LFront = 6;
        public const int MaxVertices = 12000;

        public struct Pt
        {
            /// <summary>바라보는 쪽 (길이 1). 해와 달은 원반 위의 자리(-1~1)이다.</summary>
            public float X, Y, Z;
            public int Layer, Kind;
            /// <summary>그리는 깊이의 차례: 클수록 앞. 겹쳐 선 것끼리는 다른 수라 번쩍이지 않는다.</summary>
            public int Rank;
            /// <summary>하늘빛 위에 제 빛깔이 드러나는 정도 (0~1). 멀수록, 지평선에 가까울수록 옅다. 별은 밝기.</summary>
            public float Ink;
            /// <summary>별마다 다른 수와 귀퉁이 (깜박임과 크기).</summary>
            public float Seed, CornerX, CornerY;
            public float R, G, B;
        }

        public sealed class Shape
        {
            public readonly List<Pt> Points = new List<Pt>();
            public readonly List<int> Tris = new List<int>();
        }

        /// <summary>지도의 먼 풍경. 같은 지도는 늘 같다. openSea 면 남쪽이 트인 바다다.</summary>
        public static Shape Build(MapLayout layout, bool openSea)
        {
            var p = new Pen(4700 + (int)layout * 31);
            switch (layout)
            {
                case MapLayout.Factory:
                case MapLayout.Port: Harbor(p, openSea); break;
                case MapLayout.Woods: Forest(p); break;
                case MapLayout.Resort: Lakeside(p); break;
                case MapLayout.Downtown: City(p); break;
                case MapLayout.Snow: Peaks(p); break;
                case MapLayout.Marsh: Swamp(p); break;
                default: Suburb(p); break;
            }
            var s = p.Finish();
            OrbDisc(s);
            Stars(s, new Random(977));
            Dome(s);
            return s;
        }

        // ── 지도마다 ─────────────────────────────

        static void Harbor(Pen p, bool sea)
        {
            // 남쪽은 트인 바다: 양쪽 끝에서 뭍이 낮아지며 물에 잠긴다
            float Shore(float az) => sea ? Step(68f, 88f, Math.Abs(Turn(az - 180f))) : 1f;
            p.Ridge(LFar, 2f, az => (2.6f + 2.4f * Roll(az, 3, 1.1f)) * Shore(az), 0.3f, 0x6E7B86);
            p.Ridge(LMid, 1.5f, az => (1.5f + 0.9f * Roll(az, 11, 4f)) * Shore(az), 0.42f, 0x5C6468);
            // 공장 지붕과 창고의 낮은 줄
            p.Blocks(LMid, az => Shore(az) > 0.9f, 2.2f, 5.5f, 2f, 4.2f, 0.5f, 0x565C62, 0.15f);
            p.Blocks(LNear, az => Shore(az) > 0.95f && Roll(az, 5, 2f) > 0.42f, 3f, 7f, 2.4f, 4.6f, 0.62f, 0x4A4E53, 0.1f);
            foreach (float az in new[] { -74f, -69.5f, -38f, 12f, 16.5f, 21f, 63f, 84f })
                if (Shore(az) > 0.7f) p.Chimney(LNear, az, p.R(8f, 12.5f), p.R(0.75f, 1.05f), 0.62f, 0x5A5452);
            p.Tank(LNear, -52f, 4.6f, 3.4f, 0.58f, 0x6A6C6C);
            p.Tank(LNear, 42f, 5.2f, 3.2f, 0.58f, 0x6A6C6C);
            if (!sea) return;
            // 바닷가 양쪽의 부두 기중기와 수평선의 배
            foreach (float az in new[] { 97f, 103.5f, 110f, -96f, -103f }) p.Crane(az, p.R(6.2f, 7.6f), az > 0f ? 1f : -1f, 0.6f, 0x6A4A3E);
            p.Wharf(103f, 20f, 1.1f, 0.5f, 0x4E5256);
            p.Wharf(-99f, 15f, 1.1f, 0.5f, 0x4E5256);
            p.Ship(136f, 7.5f, 1f, true, 0.55f);
            p.Ship(163f, 3.4f, -1f, false, 0.42f);
            p.Ship(188f, 5.2f, -1f, true, 0.48f);
            p.Ship(221f, 8.5f, 1f, false, 0.55f);
            p.Ship(243f, 3f, 1f, true, 0.4f);
        }

        static void Suburb(Pen p)
        {
            p.Ridge(LFar, 2f, az => 4.2f + 4f * Roll(az, 3, 0.4f), 0.3f, 0x76808C);
            p.Ridge(LMid, 1.5f, az => 2.6f + 2.4f * Roll(az, 5, 2.3f), 0.42f, 0x66705F);
            // 언덕 앞에 무리 지어 선 아파트
            foreach (float c in new[] { -150f, -104f, -58f, -12f, 33f, 82f, 128f, 171f })
            {
                int n = p.N(4, 7);
                float az = c - n * 2.3f, tall = p.R(5.2f, 8.2f);
                for (int i = 0; i < n; i++)
                {
                    float w = p.R(2.4f, 3.6f), h = tall * p.R(0.86f, 1.06f);
                    p.Flat(LMid, az, w, h, 0.52f, i % 2 == 0 ? 0x8A817A : 0x7C746F);
                    az += w + p.R(0.7f, 1.8f);
                }
            }
            p.Trees(LNear, 1.1f, az => 2.3f + 1.5f * Roll(az, 7, 5f), 0.55f, 0.5f, 0x4C5545);
        }

        static void Forest(Pen p)
        {
            p.Ridge(LFar, 1.5f, az => 8.5f + 6.5f * Roll(az, 4, 0.9f) + 0.9f * Roll(az, 23, 3f), 0.28f, 0x5E7470);
            p.Ridge(LMid, 1.5f, az => 5.5f + 5f * Roll(az, 5, 3.6f) + 0.7f * Roll(az, 29, 1f), 0.42f, 0x4C6257);
            p.Trees(LMid, 0.9f, az => 4.2f + 2.6f * Roll(az, 6, 0.2f), 1.1f, 0.5f, 0x435A4B);
            p.Trees(LNear, 1.5f, az => 4.2f + 1.6f * Roll(az, 9, 2f), 2.5f, 0.66f, 0x34483B);
        }

        static void Lakeside(Pen p)
        {
            // 호수는 남서쪽: 그쪽은 앞산이 낮아져 물 건너 먼 산이 보인다
            const float lake = -128f;
            float Open(float az) => Step(24f, 46f, Math.Abs(Turn(az - lake)));
            p.Mountains(LFar, 1.5f, az => 9f + 8f * Crag(az, 5, 0.6f), 0.36f, 0x67788C, 12.5f, 0xDDE4EA);
            p.Ridge(LMid, 1.5f, az => 1.5f + (4f + 5f * Roll(az, 4, 2.7f)) * Open(az), 0.42f, 0x56705F);
            // 물: 산 밑에 깔린 밝은 띠
            p.Band(lake - 27f, lake + 27f, 0f, 1.2f, 0.75f, 0x86ACC6);
            p.Trees(LNear, 1.3f, az => 0.2f + (3.2f + 1.7f * Roll(az, 7, 1f)) * Open(az), 1.6f, 0.58f, 0x3F5645);
        }

        static void City(Pen p)
        {
            p.Ridge(LFar, 2f, az => 2.5f + 1.5f * Roll(az, 5, 1f), 0.25f, 0x7C828A);
            p.Blocks(LFar, az => true, 2f, 4.5f, 4.5f, 12f, 0.3f, 0x7A818B, 0.3f);
            p.Blocks(LMid, az => Roll(az, 7, 1.7f) > 0.25f, 2.6f, 5.5f, 5f, 15f, 0.44f, 0x676C74, 0.45f);
            p.Blocks(LNear, az => Roll(az, 5, 4.1f) > 0.45f, 4f, 8f, 4.5f, 11f, 0.6f, 0x53565B, 0.6f);
        }

        static void Peaks(Pen p)
        {
            p.Mountains(LFar, 1.25f, az => 10f + 9f * Crag(az, 6, 0.2f), 0.4f, 0x74859B, 8f, 0xF2F6FA);
            p.Mountains(LMid, 1.5f, az => 5f + 6.5f * Crag(az, 7, 2.9f), 0.5f, 0x66768A, 5.5f, 0xE6EDF4);
            p.Ridge(LNear, 2f, az => 2.2f + 1.8f * Roll(az, 6, 1.4f), 0.55f, 0xC9D4DF);
            p.Trees(LNear, 1.4f, az => 1.2f + 2.6f * Roll(az, 8, 3.3f), 1.3f, 0.6f, 0x56656C);
        }

        static void Swamp(Pen p)
        {
            p.Ridge(LFar, 2f, az => 3f + 2.2f * Roll(az, 4, 0.3f), 0.22f, 0x74806C);
            p.Trees(LMid, 1f, az => 3.4f + 2f * Roll(az, 6, 2.2f), 1.1f, 0.34f, 0x5E6A54);
            p.Trees(LNear, 1.7f, az => 2.4f + 2.4f * Roll(az, 7, 4.4f), 1.9f, 0.5f, 0x475242);
            // 늪을 가로지르는 송전 철탑: 멀어질수록 작아지고 전선이 처진다
            void Line(float from, float step, float tall, int n)
            {
                float az = from, h = tall, lastAz = 0f, lastH = 0f;
                for (int i = 0; i < n; i++)
                {
                    p.Pylon(az, h, 0.52f - 0.03f * i, 0x4B4E49);
                    if (i > 0) p.Wire(lastAz, lastH * 0.9f, az, h * 0.9f, 0.45f);
                    lastAz = az; lastH = h;
                    az += step; step *= 0.78f; h *= 0.84f;
                }
            }
            Line(-64f, 21f, 12.5f, 6);
            Line(118f, 24f, 11f, 6);
        }

        // ── 하늘 ────────────────────────────────

        static void OrbDisc(Shape s)
        {
            const int n = 20;
            int b = s.Points.Count;
            s.Points.Add(new Pt { Layer = LOrb, Rank = LOrb, Kind = Orb, Ink = 1f });
            for (int i = 0; i < n; i++)
            {
                double a = i * Math.PI * 2 / n;
                s.Points.Add(new Pt { X = (float)Math.Cos(a), Y = (float)Math.Sin(a), Layer = LOrb, Rank = LOrb, Kind = Orb, Ink = 1f });
                s.Tris.Add(b); s.Tris.Add(b + 1 + i); s.Tris.Add(b + 1 + (i + 1) % n);
            }
        }

        public const int StarCount = 320;

        static void Stars(Shape s, Random r)
        {
            for (int i = 0; i < StarCount; i++)
            {
                // 하늘에 고르게, 지평선 바로 위는 비운다
                double y = 0.1 + 0.88 * r.NextDouble(), az = r.NextDouble() * 360;
                double el = Math.Asin(y) / Rad, glow = 0.25 + 0.75 * Math.Pow(r.NextDouble(), 3);
                float seed = (float)r.NextDouble();
                int b = s.Points.Count;
                for (int k = 0; k < 4; k++)
                {
                    var q = At((float)az, (float)el);
                    q.Layer = q.Rank = LStar; q.Kind = Star; q.Ink = (float)glow; q.Seed = seed;
                    q.CornerX = k == 0 ? 1 : k == 2 ? -1 : 0; q.CornerY = k == 1 ? 1 : k == 3 ? -1 : 0;
                    s.Points.Add(q);
                }
                Quad(s.Tris, b, b + 1, b + 2, b + 3);
            }
        }

        static readonly float[] s_Rings = { 0f, 2f, 4.5f, 8f, 13f, 20f, 29f, 41f, 56f, 73f };

        static void Dome(Shape s)
        {
            const int n = 36;
            int b = s.Points.Count;
            foreach (float el in s_Rings)
                for (int i = 0; i < n; i++)
                {
                    var q = At(i * 360f / n, el);
                    q.Layer = LSky; q.Kind = Sky;
                    s.Points.Add(q);
                }
            int top = s.Points.Count;
            s.Points.Add(new Pt { Y = 1f, Layer = LSky, Kind = Sky });
            for (int k = 0; k < s_Rings.Length; k++)
                for (int i = 0; i < n; i++)
                {
                    int a = b + k * n + i, c = b + k * n + (i + 1) % n;
                    if (k == s_Rings.Length - 1) { s.Tris.Add(a); s.Tris.Add(c); s.Tris.Add(top); }
                    else Quad(s.Tris, a, c, c + n, a + n);
                }
        }

        // ── 셈 ────────────────────────────────

        const double Rad = Math.PI / 180;

        static Pt At(float az, float el)
        {
            double a = az * Rad, e = el * Rad, c = Math.Cos(e);
            return new Pt { X = (float)(Math.Sin(a) * c), Y = (float)Math.Sin(e), Z = (float)(Math.Cos(a) * c) };
        }

        static void Quad(List<int> t, int a, int b, int c, int d) { t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d); }

        /// <summary>-180 이상 180 미만으로 돌린다.</summary>
        static float Turn(float az) { az = (az + 180f) % 360f; return (az < 0f ? az + 360f : az) - 180f; }

        static float Step(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        /// <summary>한 바퀴 돌아 이어지는 둥근 굴곡 (0~1). waves 는 한 바퀴의 물결 수.</summary>
        static float Roll(float az, int waves, float shift)
        {
            double a = az * Rad;
            double v = Math.Sin(a * waves + shift) * 0.5 + Math.Sin(a * (waves * 2 + 1) + shift * 2.7) * 0.3 + Math.Sin(a * (waves * 4 + 1) + shift * 5.1) * 0.2;
            return (float)(v * 0.5 + 0.5);
        }

        /// <summary>한 바퀴 돌아 이어지는 뾰족한 봉우리 (0~1).</summary>
        static float Crag(float az, int waves, float shift)
        {
            double a = az * Rad * 0.5;
            double v = (1 - Math.Abs(Math.Sin(a * waves + shift))) * 0.55 + (1 - Math.Abs(Math.Sin(a * (waves * 2 + 3) + shift * 3.1))) * 0.3
                + (1 - Math.Abs(Math.Sin(a * (waves * 5 + 2) + shift * 1.7))) * 0.15;
            return (float)v;
        }

        /// <summary>겹마다 조각을 모았다가 가까운 겹부터 잇는다.</summary>
        sealed class Pen
        {
            sealed class Group { public int Layer; public string Tag; public readonly List<Pt> P = new List<Pt>(); public readonly List<int> T = new List<int>(); }

            readonly Random m_R;
            readonly List<Group> m_All = new List<Group>();
            Group m_G;

            public Pen(int seed) { m_R = new Random(seed); }

            public float R(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
            public int N(int a, int b) => m_R.Next(a, b + 1);

            /// <summary>이제부터 그릴 묶음. 같은 겹에서는 나중에 시작한 묶음이 앞에 선다. tag 가 있으면 같은 이름의 묶음에 이어 그린다.</summary>
            void In(int layer, string tag = null)
            {
                m_G = tag == null ? null : m_All.Find(g => g.Layer == layer && g.Tag == tag);
                if (m_G == null) m_All.Add(m_G = new Group { Layer = layer, Tag = tag });
            }

            public Shape Finish()
            {
                var s = new Shape();
                int rank = LFar + m_All.Count;
                for (int l = LFront; l >= LFar; l--)
                    for (int i = m_All.Count - 1; i >= 0; i--)
                    {
                        var g = m_All[i];
                        if (g.Layer != l) continue;
                        int b = s.Points.Count;
                        rank--;
                        foreach (var p in g.P) { var q = p; q.Rank = rank; s.Points.Add(q); }
                        foreach (int t in g.T) s.Tris.Add(t + b);
                    }
                return s;
            }

            /// <summary>점 하나. 지평선 가까이는 안개에 잠겨 옅다 (foot: 지평선에서 남는 몫).</summary>
            int P(float az, float el, float ink, int rgb, float foot = 0.06f)
            {
                el = Math.Max(0f, el);
                var q = At(az, el);
                q.Layer = m_G.Layer; q.Kind = Land;
                q.Ink = ink * (foot + (1f - foot) * Step(0f, 4f, el));
                q.R = (rgb >> 16 & 255) / 255f; q.G = (rgb >> 8 & 255) / 255f; q.B = (rgb & 255) / 255f;
                m_G.P.Add(q);
                return m_G.P.Count - 1;
            }

            /// <summary>네 점으로 된 조각 (방위와 높이).</summary>
            void Four(float ink, int rgb, float foot, float a0, float e0, float a1, float e1, float a2, float e2, float a3, float e3)
                => Quad(m_G.T, P(a0, e0, ink, rgb, foot), P(a1, e1, ink, rgb, foot), P(a2, e2, ink, rgb, foot), P(a3, e3, ink, rgb, foot));

            void Box(float az, float w, float lo, float hi, float ink, int rgb, float foot = 0.06f)
                => Four(ink, rgb, foot, az - w / 2, lo, az - w / 2, hi, az + w / 2, hi, az + w / 2, lo);

            /// <summary>굵기가 있는 곧은 줄.</summary>
            void Bar(float a0, float e0, float a1, float e1, float w0, float w1, float ink, int rgb, float foot = 0.06f)
            {
                float dx = a1 - a0, dy = e1 - e0, len = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dy * dy));
                float nx = -dy / len * 0.5f, ny = dx / len * 0.5f;
                Four(ink, rgb, foot, a0 - nx * w0, e0 - ny * w0, a0 + nx * w0, e0 + ny * w0, a1 + nx * w1, e1 + ny * w1, a1 - nx * w1, e1 - ny * w1);
            }

            /// <summary>한 바퀴 도는 둥근 산줄기.</summary>
            public void Ridge(int layer, float step, Func<float, float> h, float ink, int rgb)
            {
                In(layer);
                int n = (int)Math.Round(360f / step), b = m_G.P.Count;
                for (int i = 0; i < n; i++)
                {
                    float az = i * 360f / n, top = h(az);
                    P(az, 0f, ink, rgb); P(az, top, ink, rgb);
                }
                for (int i = 0; i < n; i++)
                {
                    int a = b + i * 2, c = b + (i + 1) % n * 2;
                    Quad(m_G.T, a, a + 1, c + 1, c);
                }
            }

            /// <summary>눈 덮인 봉우리: 눈금(snow) 위로 흰 빛이 들쭉날쭉 내려온다.</summary>
            public void Mountains(int layer, float step, Func<float, float> h, float ink, int rgb, float snow, int white)
            {
                In(layer);
                int n = (int)Math.Round(360f / step), b = m_G.P.Count;
                for (int i = 0; i < n; i++)
                {
                    float az = i * 360f / n, top = h(az);
                    top += R(-0.3f, 0.3f);
                    // 눈금보다 낮은 봉우리에서는 흰 면이 꼭대기에서 넓이 없이 오므라든다
                    float at = Math.Min(top, snow + R(-1.3f, 1.3f));
                    P(az, 0f, ink, rgb); P(az, at, ink, rgb);
                    P(az, at, ink, white); P(az, top, ink, white);
                }
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < 3; k += 2)
                    {
                        int a = b + i * 4 + k, c = b + (i + 1) % n * 4 + k;
                        Quad(m_G.T, a, a + 1, c + 1, c);
                    }
            }

            /// <summary>나무 끝의 톱니: 뾰족한 끝(spike 만큼)과 사이의 골이 번갈아 선다.</summary>
            public void Trees(int layer, float step, Func<float, float> h, float spike, float ink, int rgb)
            {
                In(layer);
                int n = (int)Math.Round(360f / step), b = m_G.P.Count;
                for (int i = 0; i < n; i++)
                {
                    float az = i * 360f / n, top = Math.Max(0f, h(az));
                    float full = top < 0.8f ? top / 0.8f : 1f;   // 나무가 끊기는 곳은 서서히 사라진다
                    float tip = az + R(-0.2f, 0.2f) * step;
                    P(az - step * 0.5f, 0f, ink, rgb);
                    P(az - step * 0.5f, top * R(0.72f, 0.9f), ink, rgb);
                    P(tip - step * 0.2f, (top + spike * 0.35f) * full, ink, rgb);
                    P(tip, (top + spike * R(0.5f, 1f)) * full, ink, rgb);
                    P(tip + step * 0.2f, (top + spike * 0.3f) * full, ink, rgb);
                }
                for (int i = 0; i < n; i++)
                {
                    int a = b + i * 5, c = b + (i + 1) % n * 5;
                    var t = m_G.T;
                    t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a); t.Add(a + 2); t.Add(a + 4); t.Add(a + 2); t.Add(a + 3); t.Add(a + 4);
                    t.Add(a); t.Add(a + 4); t.Add(c); t.Add(a + 4); t.Add(c + 1); t.Add(c);
                }
            }

            /// <summary>멀리 누운 물.</summary>
            public void Band(float from, float to, float lo, float hi, float ink, int rgb)
            {
                // 양 끝은 가늘어져 기슭에 묻힌다
                const int n = 18;
                In(LFront, "물");
                int b = m_G.P.Count;
                for (int i = 0; i <= n; i++)
                {
                    float k = i / (float)n, az = from + (to - from) * k, t = hi * Step(0f, 0.2f, Math.Min(k, 1f - k));
                    P(az, lo, ink, rgb, 0.7f); P(az, t, ink, rgb, 0.9f);
                }
                for (int i = 0; i < n; i++) Quad(m_G.T, b + i * 2, b + i * 2 + 1, b + i * 2 + 3, b + i * 2 + 2);
            }

            /// <summary>아파트 한 동: 옥상에 물탱크실이 얹힌다.</summary>
            public void Flat(int layer, float az, float w, float h, float ink, int rgb)
            {
                In(layer, "아파트");
                Box(az, w, 0f, h, ink, rgb);
                Box(az + R(-0.25f, 0.25f) * w, w * 0.28f, h, h + 0.45f, ink, rgb);
            }

            /// <summary>늘어선 건물. ruin 만큼은 윗부분이 부서져 비스듬하고 뼈대가 남는다.</summary>
            public void Blocks(int layer, Func<float, bool> where, float w0, float w1, float h0, float h1, float ink, int rgb, float ruin)
            {
                In(layer);
                for (float az = -180f; az < 176f;)
                {
                    float w = R(w0, w1), h = h0 + (h1 - h0) * (float)Math.Pow(m_R.NextDouble(), 1.7), gap = R(0f, 1.6f);
                    bool broken = R(0f, 1f) < ruin;
                    float cut = R(0.1f, 0.35f), lean = R(0f, 1f);
                    if (where(az) && where(az + w))
                    {
                        float l = az, r = az + w;
                        if (!broken) { Box(az + w / 2, w, 0f, h, ink, rgb); if (lean > 0.6f) Box(az + w * 0.4f, w * 0.3f, h, h + 0.5f, ink, rgb); }
                        else
                        {
                            // 부서진 윗면은 세 토막으로 꺾인다
                            float a = h * (1f - cut * lean), d = h * (1f - cut * (1f - lean));
                            float m0 = l + w * 0.35f, m1 = l + w * 0.6f, e0 = h * (1f - cut * 1.25f), e1 = h * (1f - cut * 0.5f);
                            Four(ink, rgb, 0.06f, l, 0f, l, a, m0, e0, m0, 0f);
                            Four(ink, rgb, 0.06f, m0, 0f, m0, e0, m1, e1, m1, 0f);
                            Four(ink, rgb, 0.06f, m1, 0f, m1, e1, r, d, r, 0f);
                            float bar = lean > 0.5f ? r - w * 0.12f : l + w * 0.12f;
                            Bar(bar, h * 0.6f, bar, h * 1.06f, w * 0.05f, w * 0.03f, ink, rgb);
                        }
                    }
                    az += w + gap;
                }
            }

            /// <summary>부두와 창고의 낮은 둑.</summary>
            public void Wharf(float az, float w, float h, float ink, int rgb) { In(LNear, "둑"); Box(az, w, 0f, h, ink, rgb); }

            public void Chimney(int layer, float az, float h, float w, float ink, int rgb)
            {
                In(layer, "굴뚝");
                Bar(az, 0f, az, h, w * 1.35f, w * 0.8f, ink, rgb);
                Box(az, w, h - 0.35f, h, ink, rgb);
                // 끝의 붉은 띠
                In(LFront, "띠");
                Box(az, w * 0.94f, h - 1.7f, h - 1f, ink, 0x8A5048);
            }

            public void Tank(int layer, float az, float w, float h, float ink, int rgb)
            {
                In(layer, "통");
                Box(az, w, 0f, h, ink, rgb);
                Four(ink, rgb, 0.06f, az - w / 2, h, az - w * 0.2f, h + 0.5f, az + w * 0.2f, h + 0.5f, az + w / 2, h);
            }

            /// <summary>부두 기중기: 네모 다리, 바다 쪽으로 뻗은 팔, 팔을 당기는 줄.</summary>
            public void Crane(float az, float h, float sea, float ink, int rgb)
            {
                In(LFront, "살림");
                float t = 0.22f, deck = h * 0.62f;
                Bar(az - 1f, 0f, az - 0.8f, deck, t, t, ink, rgb); Bar(az + 1f, 0f, az + 0.8f, deck, t, t, ink, rgb);
                Bar(az - 0.95f, deck * 0.45f, az + 0.95f, deck * 0.45f, t * 0.7f, t * 0.7f, ink, rgb);
                Bar(az - sea * 2f, deck, az + sea * 4.6f, deck + 0.1f, t * 1.5f, t, ink, rgb);
                Bar(az + sea * 0.6f, deck, az + sea * 0.2f, h, t, t * 0.7f, ink, rgb);
                Bar(az + sea * 0.2f, h, az + sea * 4f, deck, 0.07f, 0.07f, ink, rgb); Bar(az + sea * 0.2f, h, az - sea * 1.8f, deck, 0.07f, 0.07f, ink, rgb);
                Box(az - sea * 1.5f, 0.9f, deck, deck + 0.7f, ink, rgb);
            }

            /// <summary>수평선의 배. w 는 길이, bow 는 뱃머리가 향한 쪽. 짐배는 컨테이너가 쌓여 있다.</summary>
            public void Ship(float az, float w, float bow, bool boxes, float ink)
            {
                In(LFront, "살림");
                const float foot = 0.8f;
                float h = w * 0.075f, s = bow * w;
                Four(ink, 0x4A4650, foot, az - s * 0.48f, 0f, az - s * 0.5f, h, az + s * 0.5f, h * 1.25f, az + s * 0.44f, 0f);
                Box(az - s * 0.37f, w * 0.13f, h, h + w * 0.13f, ink, 0xA7A59E, foot);
                Box(az - s * 0.44f, w * 0.04f, h, h + w * 0.17f, ink, 0x7A4B42, foot);
                if (boxes)
                {
                    int[] paint = { 0x7C5148, 0x56707C, 0x8A7B58, 0x5F7360 };
                    for (int i = 0; i < 7; i++) Box(az + s * (-0.24f + i * 0.1f), w * 0.088f, h, h + w * 0.03f * N(1, 3), ink, paint[N(0, 3)], foot);
                }
                else
                {
                    Bar(az - s * 0.05f, h, az - s * 0.05f, h + w * 0.1f, w * 0.012f, w * 0.01f, ink, 0x5A5A5A, foot);
                    Bar(az + s * 0.3f, h, az + s * 0.3f, h + w * 0.08f, w * 0.012f, w * 0.01f, ink, 0x5A5A5A, foot);
                }
            }

            /// <summary>송전 철탑: 위로 좁아지는 두 다리, 엇갈린 살, 팔 셋.</summary>
            public void Pylon(float az, float h, float ink, int rgb)
            {
                In(LFront, "살림");
                float t = h * 0.014f, w = h * 0.11f;
                Bar(az - w, 0f, az - w * 0.22f, h * 0.68f, t, t, ink, rgb); Bar(az + w, 0f, az + w * 0.22f, h * 0.68f, t, t, ink, rgb);
                Bar(az - w * 0.22f, h * 0.68f, az, h, t, t * 0.6f, ink, rgb); Bar(az + w * 0.22f, h * 0.68f, az, h, t, t * 0.6f, ink, rgb);
                float[] at = { 0f, 0.26f, 0.46f, 0.6f, 0.7f };
                for (int i = 0; i + 1 < at.Length; i++)
                {
                    float a = w * (1f - at[i] * 1.147f), b = w * (1f - Math.Min(0.68f, at[i + 1]) * 1.147f);
                    Bar(az - a, h * at[i], az + b, h * at[i + 1], t * 0.6f, t * 0.6f, ink, rgb);
                    Bar(az + a, h * at[i], az - b, h * at[i + 1], t * 0.6f, t * 0.6f, ink, rgb);
                }
                for (int i = 0; i < 3; i++)
                {
                    float e = h * (0.7f + 0.1f * i), arm = h * (0.17f - 0.035f * i);
                    Bar(az - arm, e, az + arm, e, t * 0.8f, t * 0.8f, ink, rgb);
                }
            }

            /// <summary>두 철탑 사이에 처진 전선.</summary>
            public void Wire(float a0, float e0, float a1, float e1, float ink)
            {
                const int n = 8;
                In(LFront, "살림");
                float Sag(float k) => e0 + (e1 - e0) * k - 4f * k * (1f - k) * Math.Abs(a1 - a0) * 0.06f;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (float)n, m = (i + 1) / (float)n;
                    Bar(a0 + (a1 - a0) * k, Sag(k), a0 + (a1 - a0) * m, Sag(m), 0.05f, 0.05f, ink, 0x4B4E49);
                }
            }
        }
    }

    /// <summary>먼 풍경과 하늘이 시각과 날씨를 따르는 셈. 빛깔 자체는 조명(SceneLighting)이 정한 하늘빛과 안개 빛깔에서 나온다.</summary>
    public static class HorizonRules
    {
        /// <summary>풍경이 안개 밖으로 드러나는 정도. 안개와 눈보라에서는 0: 아무것도 그리지 않는다.</summary>
        public static float Show(Weather w) => w == Weather.Clear ? 1f : w == Weather.Cloudy ? 0.85f : w == Weather.Rain ? 0.4f : 0f;

        /// <summary>별의 밝기: 맑은 밤에만, 구름 낀 밤은 아주 옅게.</summary>
        public static float Stars(Weather w, float darkness)
            => (w == Weather.Clear ? 1f : w == Weather.Cloudy ? 0.3f : 0f) * Math.Max(0f, Math.Min(1f, (darkness - 0.6f) / 0.4f));

        /// <summary>해와 달이 보이는 정도. 뜨고 지며 자리를 바꾸는 순간(밝기 절반)에는 0 이라 튀지 않는다.</summary>
        public static float Orb(Weather w, float darkness)
            => (w == Weather.Clear ? 1f : w == Weather.Cloudy ? 0.25f : 0f) * Math.Min(1f, Math.Abs(darkness * 2f - 1f) * 2.5f);

        /// <summary>구름의 짙기와, 구름이 시작하는 잡음의 높이 (낮을수록 하늘을 많이 덮는다).</summary>
        public static float CloudInk(Weather w) => w == Weather.Clear ? 0.4f : w == Weather.Cloudy ? 0.7f : w == Weather.Rain ? 0.5f : 0f;
        public static float CloudFrom(Weather w) => w == Weather.Clear ? 0.52f : w == Weather.Cloudy ? 0.33f : 0.25f;

        /// <summary>천정의 빛깔에 하늘빛(주변광)을 쓰는 배수: 낮은 그대로, 밤은 깊고 어둡게.</summary>
        public static float ZenithGain(float darkness) => 0.92f - 0.72f * Math.Max(0f, Math.Min(1f, darkness));

        /// <summary>
        /// 화면에 지평선 위가 들어오는지. pitch: 카메라가 내려다보는 각(아래가 +), fov: 세로 시야각 (도).
        /// 기울지 않은 화면에서는 네 귀퉁이도 위쪽 가장자리의 가운데와 함께 지평선을 넘으므로 이것만 보면 된다.
        /// </summary>
        public static bool InView(float pitch, float fov) => pitch - fov * 0.5f < 3f;
    }
}
