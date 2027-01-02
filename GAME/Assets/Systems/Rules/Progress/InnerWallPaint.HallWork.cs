using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 병원, 공장, 창고, 체육관, 강당, 터미널, 성당, 연구소의 벽에 거는 것. <see cref="Hall"/> 이 벽마다 차례로 대 본다.
    /// 사람의 모습이나 실제 상표는 쓰지 않고, 글은 줄로만 그린다.
    /// </summary>
    public sealed partial class InnerWallPaint
    {
        static readonly int[] s_HallOld = { 0, 1, 2, 3 }, s_HallClinic = { 10, 12, 11, 3 }, s_HallWorks = { 15, 16, 22, 12 }, s_HallDepot = { 16, 15, 12, 22 }, s_HallGym = { 18, 19, 17, 0 },
            s_HallSchool = { 13, 14, 12, 0 }, s_HallStation = { 11, 16, 22, 3 }, s_HallChapel = { 20, 2, 21, 0 }, s_HallLab = { 13, 15, 10, 12 };

        /// <summary>벽에 번갈아 두는 네 가지.</summary>
        static int[] HangSet(HallTheme t)
        {
            switch (t)
            {
                case HallTheme.Clinic: return s_HallClinic;
                case HallTheme.Works: return s_HallWorks;
                case HallTheme.Depot: return s_HallDepot;
                case HallTheme.Gym: return s_HallGym;
                case HallTheme.School: return s_HallSchool;
                case HallTheme.Station: return s_HallStation;
                case HallTheme.Chapel: return s_HallChapel;
                case HallTheme.Lab: return s_HallLab;
                default: return s_HallOld;
            }
        }

        static readonly Tint s_Sheet = new Tint(0.76f, 0.74f, 0.66f);
        static readonly Tint[] s_Chalks = { new Tint(0.6f, 0.3f, 0.26f), new Tint(0.28f, 0.44f, 0.56f), new Tint(0.6f, 0.5f, 0.26f), new Tint(0.32f, 0.48f, 0.34f), new Tint(0.46f, 0.36f, 0.5f) };

        /// <summary>물이 찼던 높이마다 남은 줄.</summary>
        void FloodMarks()
        {
            for (int i = 0; i < 3; i++) Fill(m_S.U0, 1.02f - i * 0.17f, m_S.U1, 1.05f - i * 0.17f + i * 0.02f, WearO, Tint.Mix(m_A, new Tint(0.27f, 0.3f, 0.2f), 0.6f - i * 0.1f), 0.5f);
        }

        /// <summary>글 대신 긋는 줄들.</summary>
        void Scribble(float u, float y, float wide, int rows, float step, float o, Tint c, int seed)
        {
            for (int i = 0; i < rows; i++) { float l = wide * (0.55f + (seed >> i) % 4 * 0.14f); Panel(u - (wide - l) * 0.5f, y - i * step, l, step * 0.26f, o, c, 0f, 0.1f); }
        }

        /// <summary>일곱 토막으로 그린 숫자.</summary>
        void Digit(float u, float y, float s, int n, float o, Tint c)
        {
            int on = new[] { 0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F }[n % 10];
            float w = s * 0.5f, t = s * 0.15f;
            void Seg(int bit, float x, float v, bool flat) { if ((on & bit) != 0) Panel(u + x, y + v, flat ? w - t * 0.3f : t, flat ? t : s * 0.5f - t * 0.3f, o + (flat ? 0.001f : 0f), c); }
            Seg(1, 0f, s * 0.5f, true); Seg(2, -w * 0.5f, s * 0.25f, false); Seg(4, w * 0.5f, s * 0.25f, false); Seg(8, 0f, 0f, true); Seg(16, -w * 0.5f, -s * 0.25f, false); Seg(32, w * 0.5f, -s * 0.25f, false); Seg(64, 0f, -s * 0.5f, true);
        }

        /// <summary>둥근 눈금판.</summary>
        void Dial(float u, float y, float r, float o, int seed)
        {
            Blob(u, y, r, r, o, s_Iron, s_Iron, 0.2f, 14, 0f); Blob(u, y, r * 0.82f, r * 0.82f, o + 0.002f, s_Sheet, s_Sheet * 0.9f, 0.1f, 14, 0f);
            for (int i = 0; i < 5; i++) { double a = 3.7 - i * 1.07; Panel(u + (float)Math.Cos(a) * r * 0.64f, y + (float)Math.Sin(a) * r * 0.64f, r * 0.2f, r * 0.07f, o + 0.004f, i > 3 ? s_Chalks[0] : s_Iron, (float)a, 0.1f); }
            double n = 3.5 - seed % 5 * 0.7;
            Line(u, y, u + (float)Math.Cos(n) * r * 0.6f, y + (float)Math.Sin(n) * r * 0.6f, r * 0.12f, r * 0.04f, o + 0.005f, s_Chalks[0]);
        }

        bool HangWork(int kind, float u, HallShow.Palette col, int seed)
        {
            switch (kind)
            {
                case 10:
                {
                    // 눈금표 두 장: 갈수록 작아지는 시력표와, 둥근 것들을 이은 도표
                    if (!Room(u, 1.8f, 1.5f, 1.1f)) return false;
                    float a = u - 0.4f, b = u + 0.38f, o = 0.02f;
                    Box(a, 1.8f, 0.6f, 1.05f, 0.01f, 0.018f, s_Sheet); Box(b, 1.78f, 0.7f, 0.95f, 0.01f, 0.018f, Tint.Mix(s_Sheet, col.Flag, 0.18f));
                    for (int i = 0; i < 5; i++) { float s = 0.15f - i * 0.024f; for (int k = 0; k <= Math.Min(3, i); k++) { float x = a + (k - Math.Min(3, i) * 0.5f) * (s + 0.035f), y = 2.19f - i * 0.18f; Panel(x - s * 0.3f, y, s * 0.26f, s, o, s_Iron); for (int q = -1; q < 2; q++) if ((seed >> (i + k)) % 2 == 0 || q != 0) Panel(x + s * 0.08f, y + q * s * 0.38f, s * 0.6f, s * 0.2f, o + 0.001f, s_Iron); } }
                    for (int i = 0; i < 5; i++) { float x = b + (i % 2 == 0 ? -0.17f : 0.16f), y = 2.1f - i * 0.15f; if (i > 0) Line(b + (i % 2 == 0 ? 0.16f : -0.17f), y + 0.15f, x, y, 0.014f, 0.014f, o, s_Iron); Blob(x, y, 0.065f, 0.065f, o + 0.002f, s_Chalks[(seed + i) % 5], s_Chalks[(seed + i) % 5] * 0.8f, 0.1f, 9, 0f); }
                    Scribble(b, 1.4f, 0.5f, 2, 0.05f, o, s_Iron, seed);
                    Tell("눈금표");
                    return true;
                }
                case 11:
                {
                    // 노선도: 빛깔 줄 넷과 동그란 자리. 한 줄은 벗겨졌다
                    float wide = 2.6f, high = 1.25f, y = 1.85f;
                    if (!Room(u, y, wide, high) && !Room(u, y, wide = 1.7f, high)) return false;
                    Box(u, y, wide, high, 0.01f, 0.05f, new Tint(0.32f, 0.35f, 0.37f)); Panel(u, y - 0.05f, wide - 0.1f, high - 0.2f, 0.053f, s_Sheet); Panel(u, y + high * 0.5f - 0.1f, wide - 0.1f, 0.11f, 0.054f, col.Flag);
                    float w = wide * 0.42f, o = 0.056f;
                    for (int i = 0; i < 4; i++)
                    {
                        var c = s_Chalks[(seed + i) % 5]; float l = y + 0.28f - i * 0.2f, turn = l + ((seed >> i) % 2 == 0 ? 0.16f : -0.16f), m = u + (i - 1.5f) * w * 0.3f, e = o + i * 0.001f;
                        Line(u - w, l, m, l, 0.035f, 0.035f, e, c); Line(m, l, m + 0.16f, turn, 0.035f, 0.035f, e, c);
                        if (seed % 4 != i) Line(m + 0.16f, turn, u + w, turn, 0.035f, 0.035f, e, c);
                        for (int k = 0; k < 4; k++) { float x = u - w + k * w * 0.62f; if (x > m - 0.03f && x < m + 0.2f) continue; if (seed % 4 == i && x > m) continue; Panel(x, x < m ? l : turn, 0.07f, 0.07f, o + 0.006f, s_Iron, 0.7854f); Panel(x, x < m ? l : turn, 0.04f, 0.04f, o + 0.007f, s_Sheet, 0.7854f); }
                    }
                    Tell("노선도");
                    return true;
                }
                case 12:
                {
                    // 게시판: 코르크 위에 겹쳐 꽂은 종이
                    float wide = 1.8f, high = 1.1f, y = 1.75f;
                    if (!Room(u, y, wide, high) && !Room(u, y, wide = 1.2f, high)) return false;
                    Box(u, y, wide, high, 0.01f, 0.045f, m_Wood * 0.85f); Panel(u, y, wide - 0.12f, high - 0.12f, 0.047f, new Tint(0.52f, 0.4f, 0.28f), 0f, 0.8f);
                    int n = wide > 1.5f ? 6 : 4;
                    for (int i = 0; i < n; i++)
                    {
                        float x = u + ((i % (n / 2)) - (n / 2 - 1) * 0.5f) * 0.5f + ((seed >> i) % 3 - 1) * 0.03f, v = y + (i < n / 2 ? 0.23f : -0.24f), lean = ((seed >> i) % 5 - 2) * 0.05f, o = 0.049f + i * 0.0012f;
                        var c = (seed >> i) % 3 == 0 ? Tint.Mix(s_Sheet, s_Chalks[i % 5], 0.3f) : s_Sheet * (0.86f + i % 3 * 0.07f);
                        Panel(x, v, 0.3f, 0.4f, o, c, lean); Panel(x, v + 0.17f, 0.035f, 0.035f, 0.06f, s_Chalks[(seed + i) % 5], 0.7854f);
                        Scribble(x, v + 0.09f, 0.22f, 4, 0.065f, o + 0.0008f, s_Iron * 1.6f, seed >> i);
                    }
                    Tell("게시판");
                    return true;
                }
                case 13:
                {
                    // 칠판: 분필로 그린 도형과 줄, 지우다 만 자국, 받침 턱의 분필
                    float wide = 3.2f, high = 1.35f, y = 1.75f;
                    if (!Room(u, y, wide, high + 0.1f) && !Room(u, y, wide = 2f, high + 0.1f)) return false;
                    var green = new Tint(0.17f, 0.27f, 0.23f); var chalk = new Tint(0.62f, 0.64f, 0.58f); float o = 0.048f, l = u - wide * 0.5f;
                    Box(u, y, wide, high, 0.01f, 0.045f, m_Wood * 0.9f); Panel(u, y, wide - 0.12f, high - 0.12f, 0.046f, green);
                    Panel(u + wide * 0.16f, y + 0.08f, wide * 0.4f, 0.34f, 0.047f, green * 1.35f, 0.12f);
                    Scribble(l + wide * 0.28f, y + 0.42f, wide * 0.34f, 5, 0.17f, o, chalk, seed);
                    float cx = u + wide * 0.28f, cy = y - 0.12f;
                    if (seed % 2 == 0) { Line(cx - 0.3f, cy - 0.25f, cx + 0.3f, cy - 0.25f, 0.016f, 0.016f, o, chalk); Line(cx + 0.3f, cy - 0.25f, cx - 0.3f, cy + 0.25f, 0.016f, 0.016f, o, chalk); Line(cx - 0.3f, cy + 0.25f, cx - 0.3f, cy - 0.25f, 0.016f, 0.016f, o, chalk); }
                    else for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6.0, e = a + Math.PI / 6.0; Line(cx + (float)Math.Cos(a) * 0.28f, cy + (float)Math.Sin(a) * 0.28f, cx + (float)Math.Cos(e) * 0.28f, cy + (float)Math.Sin(e) * 0.28f, 0.016f, 0.016f, o, chalk); }
                    Box(u, y - high * 0.5f - 0.02f, wide * 0.94f, 0.035f, 0.01f, 0.11f, m_Wood);
                    for (int i = 0; i < 3; i++) Box(l + wide * (0.2f + i * 0.13f), y - high * 0.5f + 0.01f, 0.08f, 0.02f, 0.07f, 0.09f, i == 1 ? s_Chalks[2] : chalk); Box(u + wide * 0.3f, y - high * 0.5f + 0.02f, 0.16f, 0.045f, 0.06f, 0.1f, s_Chalks[1] * 0.8f);
                    Tell("칠판");
                    return true;
                }
                case 14:
                {
                    // 아이들이 그린 그림 여섯: 집, 해, 꽃, 인형. 한 장은 한쪽이 떨어졌다
                    if (!Room(u, 1.7f, 1.7f, 1.1f)) return false;
                    Line(u - 0.82f, 2.2f, u + 0.82f, 2.2f, 0.014f, 0.014f, 0.012f, m_Wood);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = u + (i % 3 - 1) * 0.54f, y = i < 3 ? 1.96f : 1.45f, lean = i == seed % 6 ? 0.3f : ((seed >> i) % 3 - 1) * 0.04f, o = 0.014f + i * 0.0012f; var c = s_Chalks[(seed + i) % 5]; var d = s_Chalks[(seed + i + 2) % 5];
                        Panel(x, y, 0.46f, 0.36f, o, s_Sheet * (0.9f + i % 3 * 0.05f), lean); o += 0.0005f + 0.008f;
                        if (i == seed % 6) { Panel(x, y, 0.2f, 0.16f, o, c, lean); continue; }
                        switch ((seed + i) % 4)
                        {
                            case 0: Panel(x, y - 0.06f, 0.18f, 0.14f, o, c); Panel(x, y + 0.02f, 0.14f, 0.14f, o + 0.001f, d, 0.7854f); Panel(x, y - 0.14f, 0.38f, 0.03f, o + 0.002f, s_Chalks[3]); break;
                            case 1: Blob(x, y, 0.08f, 0.08f, o, s_Chalks[2], s_Chalks[2], 0.1f, 9, 0f); for (int k = 0; k < 6; k++) { double a = k * 1.047; Panel(x + (float)Math.Cos(a) * 0.125f, y + (float)Math.Sin(a) * 0.125f, 0.05f, 0.016f, o, s_Chalks[2], (float)a); } break;
                            case 2: for (int k = -1; k < 2; k++) { Panel(x + k * 0.12f, y - 0.07f, 0.014f, 0.16f, o, s_Chalks[3]); Panel(x + k * 0.12f, y + 0.04f, 0.075f, 0.075f, o + 0.001f, s_Chalks[(seed + i + k + 1) % 5], 0.4f); } break;
                            default: Blob(x, y + 0.07f, 0.055f, 0.055f, o, c, c, 0.1f, 9, 0f); Panel(x, y - 0.05f, 0.11f, 0.14f, o, d); Panel(x, y - 0.01f, 0.24f, 0.022f, o + 0.001f, c); break;
                        }
                    }
                    Tell("아이 그림");
                    return true;
                }
                case 15:
                {
                    // 관 셋과 이음 고리, 밸브, 눈금판. 관 밑에는 녹물이 흘렀다
                    float y0 = 1.25f, y1 = Math.Min(m_Top - 0.15f, 3.6f);
                    if (!Room(u, (y0 + y1) * 0.5f, 1.15f, y1 - y0)) return false;
                    var rust = new Tint(0.4f, 0.27f, 0.19f); var paint = new[] { s_Steel * 0.75f, col.Flag * 0.9f, Tint.Mix(rust, s_Steel, 0.4f) };
                    for (int i = 0; i < 3; i++)
                    {
                        float x = u - 0.4f + i * 0.26f, low = y0 + 0.16f + i * 0.1f;
                        Box(x, (low + y1) * 0.5f, 0.1f, y1 - low, 0.03f, 0.13f, paint[(seed + i) % 3]);
                        for (float v = low + 0.45f; v < y1 - 0.1f; v += 0.95f) Box(x, v, 0.15f, 0.06f, 0.012f, 0.15f, s_Iron);
                        Panel(x, low - 0.2f, 0.06f, 0.3f, 0.014f, Tint.Mix(rust, m_A, 0.35f));
                    }
                    Box(u - 0.14f, y0 + 0.34f, 0.72f, 0.12f, 0.03f, 0.14f, paint[seed % 3] * 0.9f);
                    Box(u + 0.38f, y0 + 0.36f, 0.26f, 0.3f, 0.01f, 0.07f, s_Steel * 0.8f); Dial(u + 0.38f, y0 + 0.4f, 0.1f, 0.075f, seed); Dial(u + 0.38f, y0 + 0.86f, 0.15f, 0.06f, seed / 5);
                    for (int i = 0; i < 4; i++) Panel(u - 0.14f, y0 + 0.62f, 0.26f, 0.032f, 0.16f + i * 0.001f, s_Chalks[0], i * 0.7854f); Blob(u - 0.14f, y0 + 0.62f, 0.045f, 0.045f, 0.166f, s_Iron, s_Iron, 0.1f, 8, 0f);
                    Tell("관");
                    return true;
                }
                case 16:
                {
                    // 벽에 칠한 구역 번호와 화살표, 그 밑의 빗금 띠
                    float y = Math.Min(2.75f, m_Top - 0.95f);
                    if (!Room(u, y, 2f, 1.5f)) return false;
                    Panel(u, y + 0.12f, 1.9f, 1.1f, 0.012f, Tint.Mix(col.Flag, m_A, 0.25f), 0f, 0.7f);
                    var c = s_Sheet * 0.94f; float o = 0.015f; int n = seed % 29 + 1;
                    Digit(u - 0.6f, y + 0.12f, 0.72f, n / 10, o, c); Digit(u - 0.1f, y + 0.12f, 0.72f, n % 10, o, c);
                    float s = seed % 2 == 0 ? 1f : -1f, x = u + 0.58f; Panel(x, y + 0.12f, 0.42f, 0.09f, o, c); foreach (float q in new[] { -1f, 1f }) Panel(x + s * 0.13f, y + 0.12f + q * 0.075f, 0.26f, 0.08f, o + 0.001f, c, -s * q * 0.7854f);
                    Panel(u, y - 0.6f, 1.9f, 0.18f, 0.012f, Tint.Mix(col.Line, m_A, 0.15f)); for (int i = 0; i < 8; i++) Panel(u - 0.8f + i * 0.23f, y - 0.6f, 0.08f, 0.2f, o, s_Iron * 1.1f, -0.6f);
                    Tell("구역 번호");
                    return true;
                }
                case 17:
                {
                    // 점수판: 꺼진 숫자와 두 편의 이름 줄
                    float y = Math.Min(3f, m_Top - 0.85f);
                    if (!Room(u, y, 2.3f, 1.2f)) return false;
                    Box(u, y, 2.3f, 1.2f, 0.01f, 0.12f, new Tint(0.2f, 0.23f, 0.25f)); float o = 0.123f; var lamp = new Tint(0.56f, 0.42f, 0.24f);
                    foreach (float s in new[] { -1f, 1f }) { Panel(u + s * 0.66f, y - 0.08f, 0.8f, 0.66f, o, s_Iron * 0.6f); Digit(u + s * 0.66f - 0.18f, y - 0.08f, 0.44f, seed / 3 % 7, o + 0.002f, lamp); Digit(u + s * 0.66f + 0.2f, y - 0.08f, 0.44f, (seed / 11 + (s > 0f ? 4 : 0)) % 10, o + 0.002f, s > 0f ? lamp * 0.7f : lamp); Panel(u + s * 0.66f, y + 0.42f, 0.6f, 0.1f, o, s_Sheet * 0.8f); }
                    for (int i = 0; i < 2; i++) Panel(u, y - 0.18f + i * 0.2f, 0.07f, 0.07f, o, lamp); Scribble(u, y - 0.5f, 1.4f, 1, 0.1f, o, s_Sheet * 0.7f, seed);
                    Tell("점수판");
                    return true;
                }
                case 18:
                {
                    // 벽에 접어 붙인 농구대: 판, 겨냥 네모, 납작하게 접힌 테와 해진 그물
                    float y = Math.Min(3.1f, m_Top - 0.75f);
                    if (!Room(u, y - 0.15f, 1.9f, 1.4f)) return false;
                    Box(u, y, 1.8f, 1.05f, 0.05f, 0.1f, s_Sheet * 0.95f); foreach (float s in new[] { -1f, 1f }) Box(u + s * 0.5f, y - 0.1f, 0.08f, 1.25f, 0.01f, 0.05f, s_Iron);
                    var red = s_Chalks[0]; float o = 0.103f;
                    foreach (float s in new[] { -1f, 1f }) { Panel(u + s * 0.86f, y, 0.05f, 1f, o, red); Panel(u, y + s * 0.49f, 1.7f, 0.05f, o + 0.001f, red); Panel(u + s * 0.28f, y - 0.08f, 0.045f, 0.42f, o, red); Panel(u, y - 0.08f + s * 0.2f, 0.56f, 0.045f, o + 0.001f, red); }
                    Box(u, y - 0.42f, 0.5f, 0.045f, 0.1f, 0.19f, red * 1.05f); for (int i = 0; i < 6; i++) Line(u - 0.22f + i * 0.088f, y - 0.44f, u - 0.14f + i * 0.056f + (i % 2 == 0 ? 0.03f : -0.03f), y - 0.72f - (seed >> i) % 3 * 0.04f, 0.014f, 0.01f, 0.17f, s_Sheet * 0.85f);
                    Tell("농구대");
                    return true;
                }
                case 19:
                {
                    // 벽에 붙인 오르기 살. 둘은 빠졌다
                    float y1 = Math.Min(m_Top - 0.2f, 2.85f);
                    if (!Room(u, (0.35f + y1) * 0.5f, 1.9f, y1 - 0.35f)) return false;
                    foreach (float s in new[] { -1f, 0f, 1f }) Box(u + s * 0.88f, (0.35f + y1) * 0.5f, 0.07f, y1 - 0.35f, 0.01f, 0.13f, m_Wood);
                    int n = (int)((y1 - 0.5f) / 0.2f);
                    for (int i = 0; i < n; i++) foreach (float s in new[] { -1f, 1f }) if ((i * 2 + (s > 0f ? 1 : 0) + seed) % 11 != 0) Box(u + s * 0.44f, 0.5f + i * 0.2f, 0.82f, 0.045f, 0.07f, 0.115f, m_Wood * (1.1f + i % 3 * 0.06f));
                    Tell("오르기 살");
                    return true;
                }
                case 22:
                {
                    // 가구 위로 지나가는 굵은 관: 이음 고리, 걸개, 눈금판, 떨어진 녹물
                    float wide = 3f, y = Math.Min(3f, m_Top - 0.6f);
                    if (!Room(u, y, wide, 0.8f) && !Room(u, y, wide = 1.8f, 0.8f)) return false;
                    var c = seed % 2 == 0 ? col.Flag * 0.9f : s_Steel * 0.72f; var rust = new Tint(0.4f, 0.27f, 0.19f);
                    Box(u, y + 0.16f, wide, 0.17f, 0.02f, 0.18f, c); Box(u, y - 0.1f, wide * 0.86f, 0.08f, 0.03f, 0.11f, Tint.Mix(rust, s_Steel, 0.45f));
                    for (float q = -wide * 0.5f + 0.15f; q < wide * 0.5f; q += 0.85f) { Box(u + q, y + 0.16f, 0.07f, 0.24f, 0.01f, 0.19f, s_Iron); Box(u + q + 0.3f, y - 0.1f, 0.04f, 0.13f, 0.01f, 0.13f, s_Iron); }
                    Panel(u + wide * 0.28f, y + 0.16f, 0.34f, 0.1f, 0.184f, s_Sheet * 0.9f); Panel(u + wide * 0.28f + 0.1f, y + 0.16f, 0.07f, 0.07f, 0.186f, s_Chalks[seed % 5], 0.7854f);
                    Dial(u - wide * 0.2f, y - 0.2f, 0.15f, 0.135f, seed); Panel(u + wide * 0.1f, y - 0.27f, 0.05f, 0.26f, 0.013f, Tint.Mix(rust, m_A, 0.4f));
                    Tell("관");
                    return true;
                }
                case 20:
                {
                    // 빛바랜 색유리 그림: 뾰족한 틀 안의 마름모 조각들. 몇은 빠져 어둡다
                    float wide = 1.3f, y0 = 1.35f, y1 = Math.Min(m_Top - 0.15f, 3.9f), body = y1 - 0.6f;
                    if (y1 - y0 < 1.5f || !Room(u, (y0 + y1) * 0.5f, wide + 0.2f, y1 - y0)) return false;
                    var stone = m_A * 0.86f; var lead = s_Iron * 0.8f;
                    Box(u, (y0 + body) * 0.5f, wide, body - y0, 0.01f, 0.06f, stone); for (int i = 0; i < 4; i++) Box(u, body + 0.07f + i * 0.14f, wide * (0.92f - i * 0.22f), 0.14f, 0.01f, 0.06f, stone);
                    Panel(u, (y0 + body) * 0.5f, wide - 0.2f, body - y0 - 0.16f, 0.063f, lead); for (int i = 0; i < 3; i++) Panel(u, body + 0.03f + i * 0.13f, wide * (0.74f - i * 0.22f), 0.14f, 0.064f + i * 0.0005f, lead);
                    int rows = (int)((body - y0 - 0.2f) / 0.3f);
                    for (int i = 0; i < rows; i++) for (int k = 0; k < 4; k++)
                    {
                        int q = (i * 5 + k * 3 + seed) % 13; if (q == 0) continue;
                        var c = s_Chalks[(Math.Abs(k * 2 - 3) + i + seed) % 5] * (0.8f + q % 4 * 0.08f);
                        Panel(u - 0.39f + k * 0.26f, y0 + 0.24f + i * 0.3f, 0.17f, 0.17f, 0.067f, c, 0.7854f, 0.1f);
                    }
                    for (int k = 0; k < 6; k++) { double a = k * 1.047; Panel(u + (float)Math.Cos(a) * 0.13f, body + 0.16f + (float)Math.Sin(a) * 0.1f, 0.09f, 0.07f, 0.068f, s_Chalks[(k + seed) % 5], (float)a); }
                    Box(u, y0 - 0.03f, wide + 0.16f, 0.09f, 0.01f, 0.15f, stone * 1.08f);
                    Tell("색유리 그림");
                    return true;
                }
                default:
                {
                    // 촛대 선반: 키가 저마다 다른 초 다섯과 흘러내린 밀랍, 벽의 그을음
                    if (!Room(u, 1.85f, 1.3f, 1f)) return false;
                    var wax = new Tint(0.72f, 0.67f, 0.54f); Blob(u, 2.1f, 0.5f, 0.3f, 0.012f, m_A * 0.55f, m_A * 0.9f, 0.5f);
                    Box(u, 1.5f, 1.2f, 0.06f, 0.01f, 0.18f, m_Wood); foreach (float s in new[] { -1f, 1f }) Box(u + s * 0.45f, 1.4f, 0.05f, 0.14f, 0.01f, 0.12f, m_Wood * 0.8f);
                    for (int i = 0; i < 5; i++) { float h = 0.1f + (seed >> i) % 4 * 0.06f, x = u - 0.44f + i * 0.22f; Box(x, 1.53f + h * 0.5f, 0.06f, h, 0.07f, 0.13f, wax); Box(x, 1.535f + h + 0.012f, 0.01f, 0.03f, 0.095f, 0.105f, s_Iron); Panel(x + 0.01f, 1.46f - i % 2 * 0.02f, 0.03f, 0.1f, 0.184f, wax * 0.95f); }
                    Tell("촛대");
                    return true;
                }
            }
        }
    }
}
