using System;

namespace Dollcov.Core.Progress
{
    /// <summary>지도 기호. 열린 탈출구는 동그라미, 조건부는 마름모, 닫힌 곳은 네모라 빛깔을 가리기 어려워도 모양으로 구별된다.</summary>
    public enum MapIcon { ExitOpen, ExitTerms, ExitShut, Cache, Rescue, RescueDone, Drop, North, MarkGo, MarkWarn, MarkLoot, MarkDone }

    /// <summary>지도 기호와 주인공 화살표를 한 장씩에 모아 그린다. 엔진 기능을 쓰지 않는다.</summary>
    public static class MapIcons
    {
        /// <summary>기호 한 칸의 화소와 가로세로 칸 수.</summary>
        public const int Cell = 64, Cols = 4, Rows = 3;
        /// <summary>화살표 한 칸의 화소, 가로세로 칸 수. 방향은 북쪽부터 시계 방향으로 Turns 갈래다.</summary>
        public const int ArrowCell = 96, ArrowCols = 8, ArrowRows = 4, Turns = ArrowCols * ArrowRows;

        /// <summary>방향(도, 북 0·동 90)에 가장 가까운 화살표 번호.</summary>
        public static int TurnOf(float yaw)
        {
            int k = (int)Math.Floor(yaw / 360f * Turns + 0.5f) % Turns;
            return k < 0 ? k + Turns : k;
        }

        const int Ink = 0x22262B, White = 0xFFFFFF;

        /// <summary>모두 한 번에 그린다 (도구와 검사용). 게임은 한 칸씩 나눠 그린다.</summary>
        public static byte[] PaintIcons() { var px = new byte[Cell * Cols * Cell * Rows * 4]; for (int k = 0; k < Cols * Rows; k++) PaintIcon(px, k); return px; }
        public static byte[] PaintArrows() { var px = new byte[ArrowCell * ArrowCols * ArrowCell * ArrowRows * 4]; for (int k = 0; k < Turns; k++) PaintArrow(px, k); return px; }

        /// <summary>기호 한 칸. k 번째 기호는 아래에서 k / Cols 줄, 왼쪽에서 k % Cols 칸.</summary>
        public static void PaintIcon(byte[] px, int k)
        {
            int w = Cell * Cols;
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    float u = (x + 0.5f) / Cell * 2f - 1f, v = (y + 0.5f) / Cell * 2f - 1f;
                    var p = new Pen(2.2f / Cell);
                    Icon((MapIcon)k, u, v, ref p);
                    p.Put(px, ((k / Cols * Cell + y) * w + k % Cols * Cell + x) * 4);
                }
        }

        /// <summary>주인공: 바라보는 쪽의 옅은 부채꼴과 화살촉. 방향마다 한 칸.</summary>
        public static void PaintArrow(byte[] px, int k)
        {
            int w = ArrowCell * ArrowCols;
            double a = k * Math.PI * 2 / Turns;
            float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
            for (int y = 0; y < ArrowCell; y++)
                for (int x = 0; x < ArrowCell; x++)
                {
                    float u = (x + 0.5f) / ArrowCell * 2f - 1f, v = (y + 0.5f) / ArrowCell * 2f - 1f;
                    // 앞을 위쪽으로 돌려놓고 본다
                    float f = u * sin + v * cos, r = u * cos - v * sin;
                    var p = new Pen(2.2f / ArrowCell);
                    float far = (float)Math.Sqrt(f * f + r * r);
                    if (f > 0f) p.Add(Math.Abs(r) - f * 0.6f, 0xD8487A, 0.38f * Math.Max(0f, 1f - far));
                    float tip = Math.Max(Math.Abs(r) * 1.25f + f * 0.62f - 0.27f, -f - 0.12f - Math.Abs(r) * 0.75f);
                    p.Add(tip - 0.075f, White); p.Add(tip - 0.03f, Ink); p.Add(tip, 0xE8477C);
                    p.Put(px, ((k / ArrowCols * ArrowCell + y) * w + k % ArrowCols * ArrowCell + x) * 4);
                }
        }

        static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);

        /// <summary>두 점을 잇는 굵은 줄까지의 거리 (안쪽이 음수).</summary>
        static float Bar(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float dx = bx - ax, dy = by - ay, t = ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return Len(x - ax - dx * t, y - ay - dy * t) - r;
        }

        static void Plate(float d, int c, ref Pen p) { p.Add(d - 0.16f, White); p.Add(d - 0.08f, Ink); p.Add(d, c); }

        static void Cross(float x, float y, float s, float r, int c, ref Pen p)
        { p.Add(Math.Min(Bar(x, y, -s, -s, s, s, r), Bar(x, y, -s, s, s, -s, r)), c); }

        static void Icon(MapIcon k, float x, float y, ref Pen p)
        {
            switch (k)
            {
                case MapIcon.ExitOpen:   // 동그라미와 밖으로 나가는 화살표
                    Plate(Len(x, y) - 0.76f, 0x2F9E57, ref p);
                    p.Add(Math.Min(Bar(x, y, -0.4f, 0f, 0.38f, 0f, 0.1f), Math.Min(Bar(x, y, 0.38f, 0f, 0.06f, 0.34f, 0.1f), Bar(x, y, 0.38f, 0f, 0.06f, -0.34f, 0.1f))), White);
                    break;
                case MapIcon.ExitTerms:  // 마름모와 느낌표
                    Plate((Math.Abs(x) + Math.Abs(y) - 0.82f) * 0.75f, 0xE8A52C, ref p);
                    p.Add(Math.Min(Bar(x, y, 0f, 0.36f, 0f, -0.06f, 0.1f), Len(x, y + 0.36f) - 0.11f), Ink);
                    break;
                case MapIcon.ExitShut:   // 네모와 가위표
                    Plate(Math.Max(Math.Abs(x), Math.Abs(y)) - 0.62f, 0xB5443F, ref p);
                    Cross(x, y, 0.34f, 0.1f, White, ref p);
                    break;
                case MapIcon.Cache:      // 자물쇠
                    p.Add(Math.Abs(Len(x, y - 0.18f) - 0.34f) - 0.2f, White);
                    Plate(Math.Max(Math.Abs(x) - 0.52f, Math.Abs(y + 0.26f) - 0.42f), 0xF2C230, ref p);
                    if (y > 0.16f) p.Add(Math.Abs(Len(x, y - 0.18f) - 0.34f) - 0.09f, Ink);
                    p.Add(Math.Min(Len(x, y + 0.16f) - 0.12f, Bar(x, y, 0f, -0.18f, 0f, -0.44f, 0.06f)), Ink);
                    break;
                case MapIcon.Rescue: case MapIcon.RescueDone:   // 십자
                    Plate(Len(x, y) - 0.7f, k == MapIcon.Rescue ? 0x2C9CC4 : 0x8A97A2, ref p);
                    if (k == MapIcon.Rescue) p.Add(Math.Min(Math.Max(Math.Abs(x) - 0.13f, Math.Abs(y) - 0.42f), Math.Max(Math.Abs(y) - 0.13f, Math.Abs(x) - 0.42f)), White);
                    else p.Add(Math.Min(Bar(x, y, -0.32f, 0f, -0.08f, -0.26f, 0.09f), Bar(x, y, -0.08f, -0.26f, 0.36f, 0.26f, 0.09f)), White);
                    break;
                case MapIcon.Drop:       // 낙하산과 상자
                    p.Add(Math.Min(Bar(x, y, -0.66f, 0.2f, 0f, -0.5f, 0.1f), Bar(x, y, 0.66f, 0.2f, 0f, -0.5f, 0.1f)), White);
                    p.Add(Math.Min(Bar(x, y, -0.66f, 0.2f, 0f, -0.5f, 0.04f), Bar(x, y, 0.66f, 0.2f, 0f, -0.5f, 0.04f)), Ink);
                    Plate(Math.Max(Len(x, y - 0.14f) - 0.68f, 0.18f - y), 0xE2663A, ref p);
                    Plate(Math.Max(Math.Abs(x), Math.Abs(y + 0.56f)) - 0.22f, 0xE2663A, ref p);
                    break;
                case MapIcon.North:      // 방위 바늘
                    p.Add(Math.Abs(Len(x, y) - 0.84f) - 0.05f, 0xD8D4C4);
                    float n = (Math.Abs(x) / 0.3f + Math.Abs(y) / 0.72f - 1f) * 0.26f;
                    p.Add(n, y > 0f ? 0xE8477C : 0xD8D4C4);
                    break;
                case MapIcon.MarkGo:     // 깃발
                    p.Add(Bar(x, y, -0.4f, -0.78f, -0.4f, 0.74f, 0.17f), White);
                    Plate(Math.Max(Math.Max(-0.36f - x, y - 0.7f), Math.Max(-0.06f - y, x - 0.58f + Math.Abs(y - 0.32f) * 0.35f)), 0x3C72D0, ref p);
                    p.Add(Bar(x, y, -0.4f, -0.78f, -0.4f, 0.74f, 0.08f), Ink);
                    break;
                case MapIcon.MarkWarn:   // 세모와 느낌표
                    Plate(Math.Max(-0.5f - y, (Math.Abs(x) * 1.7f + y - 0.72f) * 0.5f), 0xF0B429, ref p);
                    p.Add(Math.Min(Bar(x, y, 0f, 0.24f, 0f, -0.1f, 0.08f), Len(x, y + 0.32f) - 0.09f), Ink);
                    break;
                case MapIcon.MarkLoot:   // 꾸러미
                    Plate(Math.Max(Math.Abs(x), Math.Abs(y)) - 0.56f, 0x9A6BC4, ref p);
                    p.Add(Math.Max(Math.Min(Math.Abs(x), Math.Abs(y - 0.1f)) - 0.08f, Math.Max(Math.Abs(x), Math.Abs(y)) - 0.56f), White);
                    break;
                case MapIcon.MarkDone:   // 가위표
                    Cross(x, y, 0.5f, 0.3f, White, ref p); Cross(x, y, 0.5f, 0.22f, Ink, ref p); Cross(x, y, 0.5f, 0.14f, 0xC23B36, ref p);
                    break;
            }
        }

        /// <summary>한 화소에 모양을 차례로 겹쳐 얹는다. 가장자리는 한 화소 너비로 부드럽다.</summary>
        struct Pen
        {
            readonly float m_Soft;
            float m_R, m_G, m_B, m_A;
            public Pen(float soft) { m_Soft = soft; m_R = m_G = m_B = m_A = 0f; }

            public void Add(float dist, int c, float alpha = 1f)
            {
                float k = (0.5f - dist / m_Soft) * alpha;
                if (dist > m_Soft * 0.5f || k <= 0f) return;
                if (k > alpha) k = alpha;
                float a = k + m_A * (1f - k);
                m_R = ((c >> 16 & 255) * k + m_R * m_A * (1f - k)) / a; m_G = ((c >> 8 & 255) * k + m_G * m_A * (1f - k)) / a; m_B = ((c & 255) * k + m_B * m_A * (1f - k)) / a;
                m_A = a;
            }

            public void Put(byte[] to, int i) { to[i] = (byte)m_R; to[i + 1] = (byte)m_G; to[i + 2] = (byte)m_B; to[i + 3] = (byte)(m_A * 255f); }
        }
    }
}
