using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>지도 종이 한 갈래의 빛깔. 배치마다 어울리는 종이와 잉크를 고른다.</summary>
    public sealed class MapPaper
    {
        public enum Sign { Grid, Plain, Tuft, Stripe, Cross, Dot, Reed }

        /// <summary>종이, 잉크(윤곽과 글), 숲, 물, 포장길, 흙길, 포장한 땅.</summary>
        public int Paper, Ink, Wood, Water, Road, Dirt, Paved;
        /// <summary>바탕에 옅게 찍는 무늬와 때가 탄 정도 (0~1).</summary>
        public Sign Print;
        public float Wear;

        static MapPaper Make(int paper, int ink, int wood, int water, int road, int dirt, int paved, Sign print, float wear)
            => new MapPaper { Paper = paper, Ink = ink, Wood = wood, Water = water, Road = road, Dirt = dirt, Paved = paved, Print = print, Wear = wear };

        static readonly MapPaper
            s_Works = Make(0xC9D0CC, 0x2C3A44, 0x9DB39A, 0x7FA6BA, 0xF0EFE4, 0xD3BE98, 0xB4BBBA, Sign.Grid, 0.75f),      // 공장 도면
            s_Town = Make(0xE2D8BC, 0x43352A, 0xB3BF8E, 0x8DB3BE, 0xFBF5E2, 0xD2B587, 0xCCC3AC, Sign.Plain, 0.6f),       // 동네 약도
            s_Woods = Make(0xD2D2AC, 0x2F3A26, 0x93AC76, 0x7EAAB2, 0xF1EBCF, 0xC9A978, 0xBDBC9F, Sign.Tuft, 0.7f),       // 산림 지도
            s_Resort = Make(0xEADDC4, 0x4B3340, 0xA9C193, 0x7FBCC6, 0xFFF9EA, 0xDDBB8C, 0xD8CBB6, Sign.Stripe, 0.35f),   // 관광 안내지
            s_City = Make(0xDAD9D3, 0x30323A, 0xA9BF9B, 0x89B0C8, 0xFFFFFA, 0xCFB995, 0xC2C2BF, Sign.Cross, 0.4f),       // 시가 지도
            s_Snow = Make(0xDCE4EA, 0x2B3B4E, 0xA4BAB8, 0x7C9FBD, 0xFBFDFF, 0xC7BBAA, 0xBFC9D2, Sign.Dot, 0.5f),         // 눈밭의 군용 지도
            s_Marsh = Make(0xCBC6A0, 0x35351F, 0x98A56F, 0x6E9C9D, 0xEEE6C4, 0xBE9E6C, 0xB4AF91, Sign.Reed, 1f);         // 물에 젖은 지도

        public static MapPaper Of(MapLayout l)
        {
            switch (l)
            {
                case MapLayout.Residential: return s_Town;
                case MapLayout.Woods: return s_Woods;
                case MapLayout.Resort: return s_Resort;
                case MapLayout.Downtown: return s_City;
                case MapLayout.Snow: return s_Snow;
                case MapLayout.Marsh: return s_Marsh;
                default: return s_Works;
            }
        }
    }

    /// <summary>
    /// 펼쳐 보는 지도(M)의 밑그림. 설계도를 한 장의 종이 지도로 그려 두고 화면은 그 그림만 늘려 보인다.
    /// 숲, 찻길과 흙길과 오솔길, 철길, 물, 건물, 큰 물건만 그린다 (상자나 적, 집 안은 그리지 않는다).
    /// 한 번에 그리면 화면이 멈칫하므로 <see cref="Step"/> 으로 조금씩 나눠 그린다. 엔진 기능을 쓰지 않아 편집기 밖에서도 그려 볼 수 있다.
    /// </summary>
    public sealed class MapSheet
    {
        readonly MapPlan m_Plan;
        readonly MapPaper m_Look;
        readonly int m_N;
        readonly float m_Scale;      // 1m 가 몇 화소인지
        readonly byte[] m_Rgb;       // 붉은빛·초록빛·푸른빛·불투명 차례, 아래 줄부터
        readonly byte[] m_Small;     // 절반으로 줄인 그림
        readonly IEnumerator<float> m_Work;

        public int Size => m_N;
        public byte[] Pixels => m_Rgb;
        /// <summary>한 변이 절반인 그림. 지도를 작게 볼 때 쓰면 가는 줄이 어른거리지 않는다.</summary>
        public byte[] Small => m_Small;
        public bool Done { get; private set; }
        /// <summary>얼마나 그렸는지 (0~1, 대강).</summary>
        public float Progress { get; private set; }

        /// <summary>한 변 n 화소의 그림을 그릴 채비. 첫 줄이 지도의 남쪽 끝이다.</summary>
        public MapSheet(MapPlan plan, int n, MapLayout layout)
        {
            m_Plan = plan; m_N = n; m_Scale = n / (plan.Half * 2f); m_Look = MapPaper.Of(layout);
            m_Rgb = new byte[n * n * 4];
            m_Small = new byte[n / 2 * (n / 2) * 4];
            m_Work = Draw();
        }

        /// <summary>한 걸음 그린다 (길어도 천분의 몇 초). 다 그렸으면 참.</summary>
        public bool Step()
        {
            if (Done) return true;
            if (m_Work.MoveNext()) Progress = m_Work.Current; else { Done = true; Progress = 1f; }
            return Done;
        }

        /// <summary>끝까지 한 번에 그린다 (도구와 검사용).</summary>
        public static MapSheet Paint(MapPlan plan, int n, MapLayout layout)
        {
            var s = new MapSheet(plan, n, layout);
            while (!s.Step()) { }
            return s;
        }

        IEnumerator<float> Draw()
        {
            foreach (var _ in Ground()) yield return 0.05f;
            foreach (var _ in Forest()) yield return 0.15f;
            foreach (var q in m_Plan.Paved) { Box(q.X0, q.Z0, q.X1, q.Z1, Mix(m_Look.Paved, m_Look.Ink, 0.25f)); Box(q.X0 + 0.6f, q.Z0 + 0.6f, q.X1 - 0.6f, q.Z1 - 0.6f, m_Look.Paved); yield return 0.25f; }
            foreach (var q in m_Plan.Ice) { Ice(q); yield return 0.27f; }
            foreach (var l in m_Plan.Paths) { Footpath(l); yield return 0.3f; }
            foreach (var _ in Streets()) yield return 0.35f;
            foreach (var k in m_Plan.Marks) if (Yard(k)) yield return 0.45f;
            foreach (var r in m_Plan.Rails) { Rail(r); yield return 0.47f; }
            foreach (var _ in Water()) yield return 0.5f;
            foreach (var b in m_Plan.Bridges)
            {
                int c = b.Stone ? m_Look.Road : Mix(m_Look.Dirt, 0x8A6238, 0.45f);
                Box(b.X0 - 0.5f, b.Z0 - 0.5f, b.X1 + 0.5f, b.Z1 + 0.5f, m_Look.Ink);
                Box(b.X0, b.Z0, b.X1, b.Z1, c);
            }
            yield return 0.6f;
            int done = 0;
            foreach (var i in m_Plan.Items) { Item(i); if (++done % 64 == 0) yield return 0.65f; }
            foreach (var b in m_Plan.Buildings) { Shadow(b); if (++done % 16 == 0) yield return 0.7f; }
            foreach (var b in m_Plan.Buildings) { Building(b); if (++done % 8 == 0) yield return 0.73f; }
            foreach (var _ in Finish()) yield return 0.8f;
            foreach (var _ in Shrink()) yield return 0.95f;
        }

        // ── 점과 네모 ──

        /// <summary>끌어올림: 지도 밖은 0 아래거나 m_N 위가 된다.</summary>
        int Px(float v) => (int)Math.Floor((v + m_Plan.Half) * m_Scale);

        static int Mix(int a, int b, float t)
        {
            int k = (int)(t * 256f);
            int r = (a >> 16 & 255) + (((b >> 16 & 255) - (a >> 16 & 255)) * k >> 8), g = (a >> 8 & 255) + (((b >> 8 & 255) - (a >> 8 & 255)) * k >> 8), l = (a & 255) + (((b & 255) - (a & 255)) * k >> 8);
            return r << 16 | g << 8 | l;
        }

        void Dot(int x, int y, int c)
        {
            if ((uint)x >= (uint)m_N || (uint)y >= (uint)m_N) return;
            int i = (y * m_N + x) * 4;
            m_Rgb[i] = (byte)(c >> 16); m_Rgb[i + 1] = (byte)(c >> 8); m_Rgb[i + 2] = (byte)c; m_Rgb[i + 3] = 255;
        }

        /// <summary>있던 색에 c 를 t 만큼 섞는다.</summary>
        void Tint(int x, int y, int c, float t)
        {
            if ((uint)x >= (uint)m_N || (uint)y >= (uint)m_N) return;
            int i = (y * m_N + x) * 4;
            int o = Mix(m_Rgb[i] << 16 | m_Rgb[i + 1] << 8 | m_Rgb[i + 2], c, t);
            m_Rgb[i] = (byte)(o >> 16); m_Rgb[i + 1] = (byte)(o >> 8); m_Rgb[i + 2] = (byte)o;
        }

        void Box(float x0, float z0, float x1, float z1, int c)
        {
            int ax = Math.Max(0, Px(x0)), bx = Math.Min(m_N - 1, Math.Max(Px(x0), Px(x1) - 1)), az = Math.Max(0, Px(z0)), bz = Math.Min(m_N - 1, Math.Max(Px(z0), Px(z1) - 1));
            for (int y = az; y <= bz; y++) for (int x = ax; x <= bx; x++) Dot(x, y, c);
        }

        static int Hash(int x, int y)
        {
            unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) & 255; }
        }

        /// <summary>부드러운 얼룩 (0~1).</summary>
        static float Cloud(int x, int y, int cell, int seed)
        {
            int cx = x / cell, cy = y / cell + seed;
            float u = x % cell / (float)cell, v = y % cell / (float)cell;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
            float a = Hash(cx, cy) + (Hash(cx + 1, cy) - Hash(cx, cy)) * u, b = Hash(cx, cy + 1) + (Hash(cx + 1, cy + 1) - Hash(cx, cy + 1)) * u;
            return (a + (b - a) * v) / 255f;
        }

        // ── 바탕 ──

        IEnumerable<int> Ground()
        {
            for (int y = 0; y < m_N; y++)
            {
                for (int x = 0; x < m_N; x++) Dot(x, y, m_Look.Paper);
                if (y % 16 == 15) yield return 0;
            }
            // 지도 갈래마다 다른 옅은 무늬
            int ink = m_Look.Ink;
            int gap = m_Look.Print == MapPaper.Sign.Grid ? 40 : m_Look.Print == MapPaper.Sign.Stripe ? 18 : m_Look.Print == MapPaper.Sign.Cross ? 50 : m_Look.Print == MapPaper.Sign.Dot ? 9 : 26;
            if (m_Look.Print == MapPaper.Sign.Plain) yield break;
            if (m_Look.Print == MapPaper.Sign.Grid || m_Look.Print == MapPaper.Sign.Stripe)
            {
                for (int y = 0; y < m_N; y++)
                {
                    bool stripe = m_Look.Print == MapPaper.Sign.Stripe;
                    for (int x = 0; x < m_N; x++)
                        if (stripe ? (x + y) % gap < 7 : x % gap == 0 || y % gap == 0) Tint(x, y, stripe ? 0xFFFFFF : 0x4C7C98, stripe ? 0.16f : 0.2f);
                    if (y % 16 == 15) yield return 0;
                }
                yield break;
            }
            for (int cy = 0; cy * gap < m_N; cy++)
            {
                for (int cx = 0; cx * gap < m_N; cx++)
                {
                    int h = Hash(cx * 7 + 3, cy * 5 + 1), x = cx * gap + h % gap, y = cy * gap + h * 7 % gap;
                    switch (m_Look.Print)
                    {
                        case MapPaper.Sign.Cross:
                            for (int k = -2; k <= 2; k++) { Tint(cx * gap + k, cy * gap, ink, 0.2f); Tint(cx * gap, cy * gap + k, ink, 0.2f); }
                            break;
                        case MapPaper.Sign.Dot: Tint(x, y, ink, 0.2f); if (h > 200) Tint(x + 1, y, ink, 0.2f); break;
                        case MapPaper.Sign.Tuft:   // 풀포기
                            for (int k = 0; k < 4; k++) { Tint(x, y + k, ink, 0.24f); Tint(x - 2 - k / 2, y + k, ink, 0.2f); Tint(x + 2 + k / 2, y + k, ink, 0.2f); }
                            break;
                        case MapPaper.Sign.Reed:   // 늪 표시: 짧은 가로줄 위에 솟은 풀
                            for (int k = -6; k <= 6; k++) Tint(x + k, y, 0x3C6C74, 0.4f);
                            for (int k = -3; k <= 3; k++) Tint(x + k, y - 3, 0x3C6C74, 0.34f);
                            for (int k = 1; k < 5; k++) { Tint(x, y + k, ink, 0.3f); Tint(x - 3, y + k - 1, ink, 0.26f); Tint(x + 3, y + k - 1, ink, 0.26f); }
                            break;
                    }
                }
                if (cy % 8 == 7) yield return 0;
            }
        }

        /// <summary>숲: 나무 둘레를 이어 한 덩이로 칠하고 가장자리를 두른 뒤, 나무마다 작은 수관을 찍는다.</summary>
        IEnumerable<int> Forest()
        {
            var trees = m_Plan.Trees();
            yield return 0;
            var wood = new bool[m_N * m_N];
            float r = 4.6f * m_Scale;
            int done = 0;
            foreach (var t in trees)
            {
                float cx = (t.X + m_Plan.Half) * m_Scale, cy = (t.Z + m_Plan.Half) * m_Scale;
                for (int y = Math.Max(0, (int)(cy - r)); y <= Math.Min(m_N - 1, cy + r); y++)
                    for (int x = Math.Max(0, (int)(cx - r)); x <= Math.Min(m_N - 1, cx + r); x++)
                        if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r) wood[y * m_N + x] = true;
                if (++done % 64 == 0) yield return 0;
            }
            int fill = m_Look.Wood, edge = Mix(m_Look.Wood, m_Look.Ink, 0.35f);
            for (int y = 0; y < m_N; y++)
            {
                for (int x = 0; x < m_N; x++)
                {
                    int i = y * m_N + x;
                    if (!wood[i]) continue;
                    bool rim = (x > 0 && !wood[i - 1]) || (x < m_N - 1 && !wood[i + 1]) || (y > 0 && !wood[i - m_N]) || (y < m_N - 1 && !wood[i + m_N]);
                    if (rim) Tint(x, y, edge, 0.7f); else Tint(x, y, fill, 0.8f);
                }
                if (y % 16 == 15) yield return 0;
            }
            float c = 1.55f * m_Scale;
            int lit = Mix(m_Look.Wood, m_Look.Ink, 0.22f), dark = Mix(m_Look.Wood, m_Look.Ink, 0.5f);
            foreach (var t in trees)
            {
                float cx = (t.X + m_Plan.Half) * m_Scale, cy = (t.Z + m_Plan.Half) * m_Scale;
                for (int y = (int)(cy - c); y <= cy + c; y++)
                    for (int x = (int)(cx - c); x <= cx + c; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        if (dx * dx + dy * dy <= c * c) Dot(x, y, dx - dy > c * 0.35f ? dark : lit);   // 북서쪽에서 빛을 받는다
                    }
                if (++done % 64 == 0) yield return 0;
            }
        }

        void Ice(PlanRoad q)
        {
            int c = Mix(m_Look.Water, 0xFFFFFF, 0.55f), line = Mix(m_Look.Water, 0xFFFFFF, 0.1f);
            for (int y = Math.Max(0, Px(q.Z0)); y < Math.Min(m_N, Px(q.Z1)); y++)
                for (int x = Math.Max(0, Px(q.X0)); x < Math.Min(m_N, Px(q.X1)); x++) Dot(x, y, (x + y) % 11 == 0 ? line : c);
        }

        /// <summary>오솔길: 점선.</summary>
        void Footpath(List<PlanPoint> l)
        {
            int c = Mix(m_Look.Dirt, m_Look.Ink, 0.55f);
            float r = Math.Max(0.7f, 0.5f * m_Scale);
            for (int i = 0; i < l.Count; i++)
            {
                if (i % 5 > 2) continue;
                float cx = (l[i].X + m_Plan.Half) * m_Scale, cy = (l[i].Z + m_Plan.Half) * m_Scale;
                for (int y = (int)(cy - r); y <= cy + r; y++) for (int x = (int)(cx - r); x <= cx + r; x++) Dot(x, y, c);
            }
        }

        /// <summary>길: 테두리를 모두 먼저 깔고 속을 덮어 네거리가 트여 보이게 한다.</summary>
        IEnumerable<int> Streets()
        {
            int n = 0;
            foreach (var r in m_Plan.Roads)
            {
                float e = r.Dirt ? 0.5f : 1f;
                Box(r.X0 - e, r.Z0 - e, r.X1 + e, r.Z1 + e, r.Dirt ? Mix(m_Look.Dirt, m_Look.Ink, 0.5f) : Mix(m_Look.Road, m_Look.Ink, r.Asphalt ? 0.8f : 0.5f));
                if (++n % 8 == 0) yield return 0;
            }
            for (int pass = 0; pass < 3; pass++)
                foreach (var r in m_Plan.Roads)
                {
                    if (pass != (r.Dirt ? 0 : r.Asphalt ? 2 : 1)) continue;
                    Box(r.X0, r.Z0, r.X1, r.Z1, r.Dirt ? m_Look.Dirt : r.Asphalt ? m_Look.Road : Mix(m_Look.Road, m_Look.Paved, 0.5f));
                    if (++n % 8 == 0) yield return 0;
                }
            // 넓은 찻길 가운데의 끊어진 줄
            int dash = Mix(m_Look.Road, m_Look.Ink, 0.4f);
            foreach (var r in m_Plan.Roads)
            {
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                if (!r.Asphalt || r.Dirt || Math.Min(w, d) < 5.5f || Math.Min(w, d) > 14f || Math.Max(w, d) < 60f) continue;
                for (float s = 3f; s < Math.Max(w, d) - 6f; s += 9f)
                {
                    float x = w > d ? r.X0 + s : (r.X0 + r.X1) * 0.5f, z = w > d ? (r.Z0 + r.Z1) * 0.5f : r.Z0 + s;
                    for (int i = 0; i <= (int)(4.5f * m_Scale); i++) Dot(Px(x) + (w > d ? i : 0), Px(z) + (w > d ? 0 : i), dash);
                }
            }
        }

        /// <summary>바닥에 깐 것 가운데 멀리서도 보이는 것: 잔디, 모래, 경기장 바닥, 타일과 붉은 깔개. 건물 안의 것은 지붕에 가린다.</summary>
        bool Yard(PlanMark k)
        {
            if (k.X1 - k.X0 < 1f || k.Z1 - k.Z0 < 1f) return false;
            int c;
            switch (k.Look)
            {
                case MarkLook.Turf: c = 0xA2C27C; break;
                case MarkLook.Sand: c = 0xE6D29A; break;
                case MarkLook.Green: c = 0x92B896; break;
                case MarkLook.Tile: c = 0xC9C2B2; break;
                case MarkLook.Carpet: c = 0xBE7468; break;
                default: return false;
            }
            c = Mix(c, m_Look.Paper, 0.2f);
            if (k.Look != MarkLook.Turf && k.Look != MarkLook.Sand) { Box(k.X0, k.Z0, k.X1, k.Z1, c); return true; }
            float cx = (k.X0 + k.X1) * 0.5f, cz = (k.Z0 + k.Z1) * 0.5f, hw = (k.X1 - k.X0) * 0.5f, hd = (k.Z1 - k.Z0) * 0.5f;
            for (int y = Px(k.Z0); y <= Px(k.Z1); y++)
                for (int x = Px(k.X0); x <= Px(k.X1); x++)
                {
                    float u = ((x + 0.5f) / m_Scale - m_Plan.Half - cx) / hw, v = ((y + 0.5f) / m_Scale - m_Plan.Half - cz) / hd;
                    if (u * u + v * v <= 1f) Dot(x, y, c);
                }
            return true;
        }

        /// <summary>철길: 두 줄과 침목.</summary>
        void Rail(PlanRoad r)
        {
            bool alongX = r.X1 - r.X0 > r.Z1 - r.Z0;
            float mid = alongX ? (r.Z0 + r.Z1) * 0.5f : (r.X0 + r.X1) * 0.5f;
            int a = Px(alongX ? r.X0 : r.Z0), b = Px(alongX ? r.X1 : r.Z1) - 1, c = Px(mid), light = Mix(m_Look.Paper, 0xFFFFFF, 0.3f);
            for (int s = a; s <= b; s++)
                for (int k = -2; k <= 2; k++)
                {
                    bool tie = (s - a) % 6 < 2;
                    if (Math.Abs(k) == 2 && !tie) continue;
                    Dot(alongX ? s : c + k, alongX ? c + k : s, k == 0 && !tie ? light : m_Look.Ink);
                }
        }

        /// <summary>물: 물가에서 떨어진 만큼 짙어지고, 물가를 따라 잔물결 줄이 둘 돈다.</summary>
        IEnumerable<int> Water()
        {
            if (m_Plan.Waters.Count == 0) yield break;
            // 물가까지의 거리 (화소). 지도 밖은 물로 쳐서 가장자리에 물가가 생기지 않는다
            const byte Far = 60;
            var off = new byte[m_N * m_N];
            int n = 0;
            foreach (var q in m_Plan.Waters)
            {
                for (int y = Math.Max(0, Px(q.Z0)); y <= Math.Min(m_N - 1, Px(q.Z1)); y++)
                    for (int x = Math.Max(0, Px(q.X0)); x <= Math.Min(m_N - 1, Px(q.X1)); x++) off[y * m_N + x] = Far;
                if (++n % 16 == 0) yield return 0;
            }
            int At(int x, int y) => x < 0 || y < 0 || x >= m_N || y >= m_N ? Far : off[y * m_N + x];
            for (int y = 0; y < m_N; y++)
            {
                for (int x = 0; x < m_N; x++) if (off[y * m_N + x] > 0) off[y * m_N + x] = (byte)Math.Min(off[y * m_N + x], 1 + Math.Min(Math.Min(At(x - 1, y), At(x, y - 1)), 1 + Math.Min(At(x - 1, y - 1), At(x + 1, y - 1))));
                if (y % 16 == 15) yield return 0;
            }
            int shallow = Mix(m_Look.Water, 0xFFFFFF, 0.3f), deep = Mix(m_Look.Water, 0x1F4A66, 0.22f), shore = Mix(m_Look.Water, m_Look.Ink, 0.75f), ripple = Mix(m_Look.Water, m_Look.Ink, 0.3f);
            for (int y = m_N - 1; y >= 0; y--)
            {
                for (int x = m_N - 1; x >= 0; x--)
                {
                    int i = y * m_N + x;
                    if (off[i] == 0) continue;
                    int d = Math.Min(off[i], 1 + Math.Min(Math.Min(At(x + 1, y), At(x, y + 1)), 1 + Math.Min(At(x + 1, y + 1), At(x - 1, y + 1))));
                    off[i] = (byte)d;
                    Dot(x, y, d == 1 ? shore : d == 6 ? Mix(ripple, shallow, 0.3f) : d == 12 ? Mix(ripple, shallow, 0.6f) : Mix(shallow, deep, Math.Min(1f, d / 34f)));
                }
                if (y % 16 == 0) yield return 0;
            }
        }

        /// <summary>바깥에 놓인 큰 물건: 화차, 컨테이너, 바위 언덕, 배, 자동차.</summary>
        void Item(PlanItem i)
        {
            var (w, h, d) = PlanItem.SizeOf(i.Kind);
            if (h < 1.2f || Math.Max(w, d) < 2.5f || w * d < 3.2f || m_Plan.Indoors(i.X, i.Z, 0f)) return;
            int c;
            switch (i.Kind)
            {
                case PlanProp.Cliff: case PlanProp.Rock: case PlanProp.GravelHeap: case PlanProp.StoneBlocks: case PlanProp.MineMouth: c = 0x9A968A; break;
                case PlanProp.Container: case PlanProp.ContainerStack: case PlanProp.Boxcar: c = 0xB0705A; break;
                case PlanProp.Car: case PlanProp.Truck: case PlanProp.Bus: case PlanProp.Ambulance: case PlanProp.FireTruck: c = 0xB49A62; break;
                case PlanProp.Hedge: case PlanProp.GreatTree: c = 0x6C8A58; break;
                case PlanProp.Tent: case PlanProp.Stall: case PlanProp.HayBale: c = 0xC8A860; break;
                case PlanProp.GiantDoll: case PlanProp.FallenBalloon: c = 0xCE8E86; break;
                case PlanProp.Boat: case PlanProp.LogPile: case PlanProp.FallenTree: case PlanProp.StiltHut: case PlanProp.Shed: c = 0x96714A; break;
                default: c = 0x9C9C96; break;
            }
            // 큰 것은 잉크로 둘러 알아보게 하고, 작은 것은 색만 찍는다
            bool big = w * d > 24f;
            if (big) Turned(i.X, i.Z, w + 1f, d + 1f, i.Yaw, Mix(c, m_Look.Ink, 0.7f));
            Turned(i.X, i.Z, w, d, i.Yaw, big ? c : Mix(c, m_Look.Ink, 0.18f));
        }

        void Turned(float px, float pz, float w, float d, float yaw, int c)
        {
            double a = yaw * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a), reach = (w + d) * 0.5f;
            for (int y = Px(pz - reach); y <= Px(pz + reach); y++)
                for (int x = Px(px - reach); x <= Px(px + reach); x++)
                {
                    float dx = (x + 0.5f) / m_Scale - m_Plan.Half - px, dz = (y + 0.5f) / m_Scale - m_Plan.Half - pz;
                    if (Math.Abs(dx * cos - dz * sin) <= w * 0.5f && Math.Abs(dx * sin + dz * cos) <= d * 0.5f) Dot(x, y, c);
                }
        }

        void Shadow(PlanBuilding b)
        {
            int lift = Math.Max(1, (int)(1.3f * m_Scale));
            for (int y = Px(b.Z0) - lift; y <= Px(b.Z1) - lift; y++)
                for (int x = Px(b.X0) + lift; x <= Px(b.X1) + lift; x++) Tint(x, y, m_Look.Ink, 0.34f);
        }

        void Building(PlanBuilding b)
        {
            int c = Mix(Roof(b.Look), m_Look.Paper, 0.14f), lit = Mix(c, 0xFFFFFF, 0.14f), dark = Mix(c, m_Look.Ink, 0.12f);
            int x0 = Px(b.X0), x1 = Px(b.X1), y0 = Px(b.Z0), y1 = Px(b.Z1);
            bool wide = x1 - x0 >= y1 - y0;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    bool edge = x == x0 || x == x1 || y == y0 || y == y1;
                    // 용마루를 가운데 두고 북쪽(서쪽) 지붕면이 조금 밝다
                    Dot(x, y, edge ? m_Look.Ink : (wide ? y * 2 >= y0 + y1 : x * 2 <= x0 + x1) ? lit : dark);
                }
        }

        static int Roof(PlanLook k)
        {
            switch (k)
            {
                case PlanLook.Brick: return 0xBC7B68;
                case PlanLook.Metal: case PlanLook.Factory: return 0x8C9DA8;
                case PlanLook.Glasshouse: case PlanLook.Glass: return 0x8FBCC4;
                case PlanLook.Cabin: return 0xA9835C;
                case PlanLook.Hospital: case PlanLook.Lab: return 0xDAD9D0;
                case PlanLook.BlueHouse: return 0x8AA0BC;
                case PlanLook.GreenHouse: return 0x96AE84;
                case PlanLook.Chapel: case PlanLook.Stone: case PlanLook.Manor: return 0xB2A48E;
                default: return 0xC2AE8C;
            }
        }

        // ── 마무리 ──

        /// <summary>100m 칸 줄을 얹고, 온 그림에 종이의 결과 접힌 자국, 얼룩과 바랜 가장자리를 입힌다.</summary>
        IEnumerable<int> Finish()
        {
            for (int k = -4; k <= 4; k++)
            {
                int c = Px(k * 100f - 50f);
                for (int s = 0; s < m_N; s++) { Tint(c, s, m_Look.Ink, 0.22f); Tint(s, c, m_Look.Ink, 0.22f); }
            }
            yield return 0;
            float wear = m_Look.Wear;
            // 접힌 자국은 세로 셋, 가로 둘. 자국 한쪽은 어둡고 한쪽은 밝다
            var across = new float[m_N]; var along = new float[m_N];
            for (int i = 0; i < m_N; i++)
            {
                float u = (i + 0.5f) / m_N, rim = Math.Max(0f, 1f - Math.Min(u, 1f - u) / 0.09f);
                across[i] = along[i] = 1f - rim * rim * 0.13f * (0.5f + wear);
                foreach (float f in new[] { 0.25f, 0.5f, 0.75f }) across[i] += Fold((u - f) * m_N) * wear;
                foreach (float f in new[] { 1f / 3f, 2f / 3f }) along[i] += Fold((u - f) * m_N) * wear;
            }
            for (int y = 0; y < m_N; y++)
            {
                for (int x = 0; x < m_N; x++)
                {
                    int i = (y * m_N + x) * 4;
                    float stain = Math.Max(0f, Cloud(x, y, 210, 31) * 0.7f + Cloud(x, y, 74, 77) * 0.3f - 0.52f) * 0.5f * wear;
                    float k = across[x] * along[y] * (1f - stain) + (Hash(x, y) - 128) * 0.00022f + (Cloud(x, y, 7, 3) - 0.5f) * 0.03f;
                    m_Rgb[i] = Level(m_Rgb[i] * k); m_Rgb[i + 1] = Level(m_Rgb[i + 1] * (k - stain * 0.06f)); m_Rgb[i + 2] = Level(m_Rgb[i + 2] * (k - stain * 0.22f));
                }
                if (y % 8 == 7) yield return 0;
            }
        }

        static byte Level(float v) => v <= 0f ? (byte)0 : v >= 255f ? (byte)255 : (byte)v;

        static float Fold(float px)
        {
            if (px < -16f || px > 16f) return 0f;
            float a = 1f - Math.Abs(px) / 16f;
            return Math.Abs(px) < 1f ? -0.16f : px < 0f ? -0.07f * a * a : 0.06f * a * a;
        }

        IEnumerable<int> Shrink()
        {
            int s = m_N, h = s / 2;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < h; x++)
                {
                    int a = (y * 2 * s + x * 2) * 4, b = a + s * 4, o = (y * h + x) * 4;
                    for (int c = 0; c < 4; c++) m_Small[o + c] = (byte)(m_Rgb[a + c] + m_Rgb[a + 4 + c] + m_Rgb[b + c] + m_Rgb[b + 4 + c] + 2 >> 2);
                }
                if (y % 16 == 15) yield return 0;
            }
        }
    }
}
