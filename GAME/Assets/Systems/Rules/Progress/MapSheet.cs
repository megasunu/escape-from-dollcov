using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 펼쳐 보는 지도(M)의 밑그림. 설계도를 한 장의 그림으로 그려 두고 화면은 그 그림만 늘려 보인다.
    /// 숲, 흙길과 포장길, 철길, 물가, 건물, 큰 물건이 보인다. 엔진 기능을 쓰지 않아 편집기 밖에서도 그려 볼 수 있다.
    /// </summary>
    public sealed class MapSheet
    {
        readonly MapPlan m_Plan;
        readonly int m_N;
        readonly float m_Scale;      // 1m 가 몇 화소인지
        readonly bool m_Snow;
        readonly byte[] m_Rgb;       // 붉은빛·초록빛·푸른빛·불투명 차례, 아래 줄부터

        MapSheet(MapPlan plan, int n, bool snow)
        {
            m_Plan = plan; m_N = n; m_Scale = n / (plan.Half * 2f); m_Snow = snow;
            m_Rgb = new byte[n * n * 4];
        }

        /// <summary>한 변 n 화소의 그림. 첫 줄이 지도의 남쪽 끝이다.</summary>
        public static byte[] Paint(MapPlan plan, int n, bool snow)
        {
            var s = new MapSheet(plan, n, snow);
            s.Ground();
            s.Forest();
            foreach (var q in plan.Paved) s.Box(q.X0, q.Z0, q.X1, q.Z1, 88, 89, 87);
            foreach (var q in plan.Ice) s.Box(q.X0, q.Z0, q.X1, q.Z1, 96, 128, 148);
            s.Footpaths();
            s.Streets();
            s.Grounds();
            s.Rails();
            s.Water();
            foreach (var b in plan.Bridges) s.Box(b.X0, b.Z0, b.X1, b.Z1, b.Stone ? 118 : 122, b.Stone ? 114 : 99, b.Stone ? 106 : 70);
            s.Items();
            s.Buildings();
            return s.m_Rgb;
        }

        int Px(float v) => (int)Math.Floor((v + m_Plan.Half) * m_Scale);

        void Dot(int x, int y, int r, int g, int b)
        {
            if ((uint)x >= (uint)m_N || (uint)y >= (uint)m_N) return;
            int i = (y * m_N + x) * 4;
            m_Rgb[i] = (byte)r; m_Rgb[i + 1] = (byte)g; m_Rgb[i + 2] = (byte)b; m_Rgb[i + 3] = 255;
        }

        /// <summary>있던 색을 k 배로 어둡게(1 보다 크면 밝게).</summary>
        void Shade(int x, int y, float k)
        {
            if ((uint)x >= (uint)m_N || (uint)y >= (uint)m_N) return;
            int i = (y * m_N + x) * 4;
            for (int c = 0; c < 3; c++) m_Rgb[i + c] = (byte)Math.Min(255f, m_Rgb[i + c] * k);
        }

        void Box(float x0, float z0, float x1, float z1, int r, int g, int b)
        {
            for (int y = Px(z0); y <= Math.Max(Px(z0), Px(z1) - 1); y++)
                for (int x = Px(x0); x <= Math.Max(Px(x0), Px(x1) - 1); x++) Dot(x, y, r, g, b);
        }

        static int Hash(int x, int y)
        {
            unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) & 255; }
        }

        /// <summary>바탕: 부드러운 얼룩이 진 풀밭이나 눈밭.</summary>
        void Ground()
        {
            const int cell = 24;
            for (int y = 0; y < m_N; y++)
                for (int x = 0; x < m_N; x++)
                {
                    int cx = x / cell, cy = y / cell;
                    float u = x % cell / (float)cell, v = y % cell / (float)cell;
                    u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
                    float a = Hash(cx, cy) + (Hash(cx + 1, cy) - Hash(cx, cy)) * u, b = Hash(cx, cy + 1) + (Hash(cx + 1, cy + 1) - Hash(cx, cy + 1)) * u;
                    float k = 0.93f + (a + (b - a) * v) / 255f * 0.14f + (Hash(x, y) - 128) * 0.00016f;
                    if (m_Snow) Dot(x, y, (int)(118 * k), (int)(128 * k), (int)(141 * k));
                    else Dot(x, y, (int)(68 * k), (int)(81 * k), (int)(58 * k));
                }
        }

        void Forest()
        {
            foreach (var t in m_Plan.Trees())
            {
                float cx = (t.X + m_Plan.Half) * m_Scale, cy = (t.Z + m_Plan.Half) * m_Scale, r = 2.1f * m_Scale;
                for (int y = (int)(cy - r - 1f); y <= cy + r + 1f; y++)
                    for (int x = (int)(cx - r); x <= cx + r + 1f; x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        if (dx * dx + dy * dy > r * r) continue;
                        // 북서쪽에서 빛을 받는 둥근 나무
                        float lit = 1f + (dy - dx) / r * 0.16f;
                        if (m_Snow) Dot(x, y, (int)(78 * lit), (int)(96 * lit), (int)(98 * lit));
                        else Dot(x, y, (int)(44 * lit), (int)(63 * lit), (int)(39 * lit));
                    }
            }
        }

        void Footpaths()
        {
            float r = Math.Max(0.7f, 0.8f * m_Scale);
            foreach (var l in m_Plan.Paths)
                foreach (var p in l)
                {
                    float cx = (p.X + m_Plan.Half) * m_Scale, cy = (p.Z + m_Plan.Half) * m_Scale;
                    for (int y = (int)(cy - r); y <= cy + r; y++)
                        for (int x = (int)(cx - r); x <= cx + r; x++)
                            if (m_Snow) Dot(x, y, 98, 103, 112); else Dot(x, y, 101, 91, 68);
                }
        }

        void Streets()
        {
            // 흙길, 콘크리트 길, 찻길 차례로 덮는다
            foreach (var r in m_Plan.Roads) if (r.Dirt) Box(r.X0, r.Z0, r.X1, r.Z1, 108, 92, 68);
            foreach (var r in m_Plan.Roads) if (!r.Dirt && !r.Asphalt) Box(r.X0, r.Z0, r.X1, r.Z1, 104, 104, 99);
            foreach (var r in m_Plan.Roads) if (r.Asphalt && !r.Dirt) Box(r.X0 - 0.8f, r.Z0 - 0.8f, r.X1 + 0.8f, r.Z1 + 0.8f, 84, 85, 84);   // 연석
            foreach (var r in m_Plan.Roads) if (r.Asphalt && !r.Dirt) Box(r.X0, r.Z0, r.X1, r.Z1, 45, 47, 49);
            // 넓은 찻길 가운데의 끊어진 줄
            foreach (var r in m_Plan.Roads)
            {
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                if (!r.Asphalt || r.Dirt || Math.Min(w, d) < 5.5f || Math.Min(w, d) > 14f || Math.Max(w, d) < 60f) continue;
                for (float s = 3f; s < Math.Max(w, d) - 6f; s += 9f)
                {
                    float x = w > d ? r.X0 + s : (r.X0 + r.X1) * 0.5f, z = w > d ? (r.Z0 + r.Z1) * 0.5f : r.Z0 + s;
                    int len = (int)(4.5f * m_Scale);
                    for (int i = 0; i <= len; i++) Dot(Px(x) + (w > d ? i : 0), Px(z) + (w > d ? 0 : i), 112, 109, 92);
                }
            }
        }

        /// <summary>바닥에 깐 것 가운데 멀리서도 보이는 것: 잔디, 모래, 경기장 바닥, 타일과 붉은 깔개. 건물 안의 것은 지붕에 가린다.</summary>
        void Grounds()
        {
            foreach (var k in m_Plan.Marks)
            {
                if (k.X1 - k.X0 < 1f || k.Z1 - k.Z0 < 1f) continue;
                int r, g, b;
                switch (k.Look)
                {
                    case MarkLook.Turf: r = 92; g = 122; b = 66; break;
                    case MarkLook.Sand: r = 152; g = 136; b = 98; break;
                    case MarkLook.Green: r = 78; g = 110; b = 84; break;
                    case MarkLook.Tile: r = 122; g = 119; b = 110; break;
                    case MarkLook.Carpet: r = 126; g = 62; b = 56; break;
                    default: continue;
                }
                if (k.Look != MarkLook.Turf && k.Look != MarkLook.Sand) { Box(k.X0, k.Z0, k.X1, k.Z1, r, g, b); continue; }
                float cx = (k.X0 + k.X1) * 0.5f, cz = (k.Z0 + k.Z1) * 0.5f, hw = (k.X1 - k.X0) * 0.5f, hd = (k.Z1 - k.Z0) * 0.5f;
                for (int y = Px(k.Z0); y <= Px(k.Z1); y++)
                    for (int x = Px(k.X0); x <= Px(k.X1); x++)
                    {
                        float u = ((x + 0.5f) / m_Scale - m_Plan.Half - cx) / hw, v = ((y + 0.5f) / m_Scale - m_Plan.Half - cz) / hd;
                        if (u * u + v * v <= 1f) Dot(x, y, r, g, b);
                    }
            }
        }

        void Rails()
        {
            foreach (var r in m_Plan.Rails)
            {
                Box(r.X0, r.Z0, r.X1, r.Z1, 84, 78, 70);
                bool alongX = r.X1 - r.X0 > r.Z1 - r.Z0;
                float mid = alongX ? (r.Z0 + r.Z1) * 0.5f : (r.X0 + r.X1) * 0.5f, from = alongX ? r.X0 : r.Z0, to = alongX ? r.X1 : r.Z1;
                int a = Px(from), b = Px(to) - 1, c = Px(mid);
                for (int s = a; s <= b; s++)
                {
                    if ((s - a) % 4 == 0) for (int k = -2; k <= 2; k++) Dot(alongX ? s : c + k, alongX ? c + k : s, 52, 44, 37);
                    foreach (int k in new[] { -1, 1 }) Dot(alongX ? s : c + k, alongX ? c + k : s, 136, 136, 134);
                }
            }
        }

        /// <summary>물: 먼저 어디가 물인지 칠하고, 물가는 밝은 띠로 두른다.</summary>
        void Water()
        {
            if (m_Plan.Waters.Count == 0) return;
            var wet = new bool[m_N * m_N];
            foreach (var q in m_Plan.Waters)
                for (int y = Math.Max(0, Px(q.Z0)); y <= Math.Min(m_N - 1, Px(q.Z1)); y++)
                    for (int x = Math.Max(0, Px(q.X0)); x <= Math.Min(m_N - 1, Px(q.X1)); x++) wet[y * m_N + x] = true;
            bool Wet(int x, int y) => x < 0 || y < 0 || x >= m_N || y >= m_N || wet[y * m_N + x];
            for (int y = 0; y < m_N; y++)
                for (int x = 0; x < m_N; x++)
                {
                    if (!wet[y * m_N + x]) continue;
                    bool shore = !(Wet(x - 1, y) && Wet(x + 1, y) && Wet(x, y - 1) && Wet(x, y + 1));
                    bool near = !(Wet(x - 3, y) && Wet(x + 3, y) && Wet(x, y - 3) && Wet(x, y + 3));
                    if (shore) Dot(x, y, 88, 118, 124); else if (near) Dot(x, y, 44, 76, 94); else Dot(x, y, 34, 62, 82);
                }
        }

        /// <summary>바깥에 놓인 큰 물건: 화차, 컨테이너, 바위 언덕, 배, 자동차.</summary>
        void Items()
        {
            foreach (var i in m_Plan.Items)
            {
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                if (h < 1.2f || Math.Max(w, d) < 2.5f || w * d < 3.2f || m_Plan.Indoors(i.X, i.Z, 0f)) continue;
                int r, g, b;
                switch (i.Kind)
                {
                    case PlanProp.Cliff: case PlanProp.Rock: case PlanProp.GravelHeap: case PlanProp.StoneBlocks: case PlanProp.MineMouth: r = 112; g = 110; b = 102; break;
                    case PlanProp.Container: case PlanProp.ContainerStack: case PlanProp.Boxcar: r = 124; g = 82; b = 66; break;
                    case PlanProp.Car: case PlanProp.Truck: case PlanProp.Bus: case PlanProp.Ambulance: case PlanProp.FireTruck: r = 134; g = 124; b = 98; break;
                    case PlanProp.Hedge: case PlanProp.GreatTree: r = 40; g = 60; b = 36; break;
                    case PlanProp.Tent: case PlanProp.Stall: case PlanProp.HayBale: r = 136; g = 120; b = 82; break;
                    case PlanProp.GiantDoll: case PlanProp.FallenBalloon: r = 176; g = 142; b = 134; break;
                    case PlanProp.Boat: case PlanProp.LogPile: case PlanProp.FallenTree: case PlanProp.StiltHut: case PlanProp.Shed: r = 98; g = 78; b = 56; break;
                    default: r = 116; g = 116; b = 112; break;
                }
                Turned(i.X, i.Z, w, d, i.Yaw, r, g, b);
            }
        }

        void Turned(float px, float pz, float w, float d, float yaw, int r, int g, int b)
        {
            double a = yaw * Math.PI / 180.0;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a), reach = (w + d) * 0.5f;
            for (int y = Px(pz - reach); y <= Px(pz + reach); y++)
                for (int x = Px(px - reach); x <= Px(px + reach); x++)
                {
                    float dx = (x + 0.5f) / m_Scale - m_Plan.Half - px, dz = (y + 0.5f) / m_Scale - m_Plan.Half - pz;
                    if (Math.Abs(dx * cos - dz * sin) <= w * 0.5f && Math.Abs(dx * sin + dz * cos) <= d * 0.5f) Dot(x, y, r, g, b);
                }
        }

        void Buildings()
        {
            int lift = Math.Max(1, (int)(1.6f * m_Scale));
            foreach (var b in m_Plan.Buildings)
                for (int y = Px(b.Z0) - lift; y < Px(b.Z1) - lift; y++)
                    for (int x = Px(b.X0) + lift; x <= Px(b.X1) + lift; x++) Shade(x, y, 0.62f);        // 그림자
            foreach (var b in m_Plan.Buildings)
            {
                var (r, g, l) = Roof(b.Look);
                int x0 = Px(b.X0), x1 = Px(b.X1), y0 = Px(b.Z0), y1 = Px(b.Z1);
                bool wide = x1 - x0 >= y1 - y0;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        bool edge = x == x0 || x == x1 || y == y0 || y == y1;
                        // 용마루를 가운데 두고 북쪽(서쪽) 지붕면이 조금 밝다
                        float k = edge ? 0.45f : (wide ? y * 2 >= y0 + y1 : x * 2 <= x0 + x1) ? 1.06f : 0.92f;
                        Dot(x, y, (int)(r * k), (int)(g * k), (int)(l * k));
                    }
            }
        }

        static (int r, int g, int b) Roof(PlanLook k)
        {
            switch (k)
            {
                case PlanLook.Brick: return (146, 104, 90);
                case PlanLook.Metal: case PlanLook.Factory: return (120, 132, 140);
                case PlanLook.Glasshouse: case PlanLook.Glass: return (112, 146, 152);
                case PlanLook.Cabin: return (134, 106, 78);
                case PlanLook.Hospital: case PlanLook.Lab: return (166, 170, 164);
                case PlanLook.BlueHouse: return (116, 130, 146);
                case PlanLook.GreenHouse: return (122, 138, 112);
                case PlanLook.Chapel: case PlanLook.Stone: case PlanLook.Manor: return (150, 140, 126);
                default: return (152, 142, 124);
            }
        }
    }
}
