using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 넓은 공공 건물의 벽: 천장에서 늘어뜨린 깃발, 큰 그림, 벽감, 안내판을 번갈아 둔다. 벽의 꾸밈과 같은 그물에 들어가 그리기가 늘지 않고,
    /// 벽이 비치면 함께 비친다. 창과 문짝과 가구를 비켜 가며, 튀어나오는 정도는 <see cref="Reach"/> 를 넘지 않는다.
    /// </summary>
    public sealed partial class InnerWallPaint
    {
        void Hall()
        {
            var theme = HallShow.Of(m_In.Of);
            if (theme == HallTheme.None || m_S.Room.Area < HallShow.Least(theme)) return;
            if (theme == HallTheme.Chapel) FloodMarks();
            var set = HangSet(theme);
            const float Step = 3.7f;
            var col = HallShow.Colors(theme);
            int wall = InnerWalls.Seed((int)Math.Round(m_P.Wall.Line * 10f), m_P.Wall.AlongX ? 1 : 2, 701) % 4;
            for (int k = (int)Math.Ceiling((m_S.U0 + m_P.Mid) / Step); k * Step - m_P.Mid < m_S.U1; k++)
            {
                float u = k * Step - m_P.Mid;
                int turn = ((k + wall) % 4 + 4) % 4, seed = InnerWalls.Seed(k, (int)Math.Round(m_P.Wall.Line * 10f), 702);
                // 제 차례의 것이 들어갈 자리가 없으면 옆으로 조금씩 비켜 보고, 그래도 없으면 다음 것을 대 본다. 깃발만 줄지어 서지 않게 깃발과 번호와 긴 관은 제 차례에만 건다
                bool done = false;
                for (int t = 0; t < 4 && !done; t++)
                    for (int s = 0; s < 7 && !done && (t == 0 || set[(turn + t) % 4] != 0 && set[(turn + t) % 4] != 16 && set[(turn + t) % 4] != 22); s++)
                        done = Hang(set[(turn + t) % 4], u + (s % 2 == 0 ? 1f : -1f) * ((s + 1) / 2) * 0.55f, theme, col, seed);
            }
        }

        bool Room(float u, float y, float wide, float high)
        {
            var q = FacadeRect.At(u, y, wide, high);
            if (!Clear(q.U0 - 0.08f, q.Y0, q.U1 + 0.08f, q.Y1) || Hits(q)) return false;
            m_Busy.Add(new FacadeRect(q.U0 - 0.1f, q.Y0 - 0.08f, q.U1 + 0.1f, q.Y1 + 0.08f));
            return true;
        }

        bool Hang(int kind, float u, HallTheme theme, HallShow.Palette col, int seed)
        {
            switch (kind)
            {
                case 0:
                {
                    // 깃발: 위의 막대에서 늘어지고 밑단이 해졌다
                    float wide = 1.25f, top = m_Top - 0.2f, low = Math.Max(2.15f, top - 2.9f);
                    if (top - low < 1f || !Room(u, (top + low) * 0.5f, wide + 0.2f, top - low + 0.1f)) return false;
                    var c = seed % 3 == 0 ? Tint.Mix(col.Flag, col.Line, 0.55f) : col.Flag;
                    Box(u, top, wide + 0.16f, 0.06f, 0.02f, 0.13f, col.Line, 0.3f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = u - wide * 0.5f + wide * 0.2f * i, o = i % 2 == 0 ? 0.1f : 0.075f, end = low + (seed >> i) % 5 * 0.09f;
                        Tint hi = c * (i % 2 == 0 ? 1.05f : 0.86f), lo = hi * 0.72f;
                        m_Pen.Quad(new WallPoint(a, end, o), new WallPoint(a, top, 0.08f), new WallPoint(a + wide * 0.2f, top, 0.08f), new WallPoint(a + wide * 0.2f, end + 0.1f, o), s_Front, lo, hi, hi, lo, 0.4f);
                    }
                    float e = (top + low) * 0.5f + 0.2f;
                    for (int i = 0; i < 4; i++) Panel(u, e, 0.56f, 0.13f, 0.104f + i * 0.001f, col.Line, i * 0.7854f, 0.2f);
                    Panel(u, e, 0.3f, 0.3f, 0.109f, c * 0.7f, 0.39f, 0.2f); Panel(u, e, 0.3f, 0.3f, 0.11f, c * 0.7f, 1.18f, 0.2f);
                    Tell("깃발");
                    return true;
                }
                case 1:
                {
                    // 큰 그림: 풍경, 인형의 초상, 무늬. 몇은 비뚤어지거나 틀만 남았다
                    float wide = seed % 5 == 0 ? 1.5f : 2.5f, high = seed % 5 == 0 ? 1.9f : 1.55f, y = 2.35f;
                    if (!Room(u, y, wide, high) && !Room(u, y = 2.3f, wide = 1.3f, high = 1.7f)) return false;
                    var frame = seed % 2 == 0 ? col.Line : m_Wood * 0.8f;
                    Box(u, y, wide, high, 0.01f, 0.07f, frame);
                    float w = wide - 0.24f, h = high - 0.24f, o = 0.073f;
                    if (seed / 7 % 6 == 0) { Panel(u, y, w, h, o, m_A * 0.55f); Panel(u - w * 0.36f, y + h * 0.1f, w * 0.14f, h * 0.7f, o + 0.004f, new Tint(0.6f, 0.56f, 0.46f), 0.12f); Panel(u + w * 0.4f, y - h * 0.3f, w * 0.1f, h * 0.3f, o + 0.004f, new Tint(0.56f, 0.5f, 0.4f), -0.2f); Tell("빈 틀"); return true; }
                    var sky = new[] { new Tint(0.5f, 0.57f, 0.6f), new Tint(0.7f, 0.56f, 0.4f), new Tint(0.3f, 0.35f, 0.42f) }[seed / 3 % 3];
                    Panel(u, y, w, h, o, sky);
                    if (wide < 2f) { Doll(u, y - h * 0.08f, h * 0.44f, o + 0.006f, new Tint(0.78f, 0.7f, 0.6f)); Panel(u, y - h * 0.42f, w, h * 0.16f, o + 0.004f, sky * 0.55f); }
                    else
                    {
                        Blob(u + w * 0.24f, y + h * 0.2f, h * 0.13f, h * 0.13f, o + 0.002f, new Tint(0.86f, 0.76f, 0.54f), new Tint(0.8f, 0.68f, 0.46f), 0.2f, 12, 0f);
                        for (int i = 0; i < 3; i++) { float a = u + (i - 1) * w * 0.28f, peak = y - h * 0.1f + (seed >> i) % 4 * h * 0.07f, b = w * 0.21f; m_Pen.Quad(new WallPoint(a - b, y - h * 0.3f, o + 0.004f), new WallPoint(a, peak, o + 0.004f), new WallPoint(a, peak, o + 0.004f), new WallPoint(a + b, y - h * 0.3f, o + 0.004f), s_Front, sky * 0.55f, sky * 0.75f, sky * 0.75f, sky * 0.5f, 0.2f); }
                        Panel(u, y - h * 0.4f, w, h * 0.2f, o + 0.006f, new Tint(0.34f, 0.4f, 0.28f)); Panel(u - w * 0.3f, y - h * 0.27f, w * 0.05f, h * 0.24f, o + 0.008f, new Tint(0.66f, 0.6f, 0.5f)); Panel(u - w * 0.3f, y - h * 0.13f, w * 0.06f, w * 0.06f, o + 0.009f, new Tint(0.5f, 0.24f, 0.2f), 0.7854f);
                    }
                    Box(u, y - high * 0.5f - 0.13f, 0.44f, 0.12f, 0.01f, 0.03f, col.Line * 0.9f); Line(u - 0.15f, y - high * 0.5f - 0.13f, u + 0.15f, y - high * 0.5f - 0.13f, 0.02f, 0.02f, 0.033f, s_Iron);
                    Tell("큰 그림");
                    return true;
                }
                case 2:
                {
                    // 벽감: 어두운 안쪽과 돌 테, 그 안의 단지나 작은 인형. 넷에 하나는 비었다
                    float wide = 1.3f, y0 = 0.95f, y1 = 2.95f;
                    if (theme == HallTheme.Hangar || !Room(u, (y0 + y1) * 0.5f, wide + 0.2f, y1 - y0)) return false;
                    float b = m_Band > y0 ? BandO : 0f, o = b + 0.012f;
                    var stone = m_A * 0.9f; var deep = m_A * 0.34f;
                    Put(u - wide * 0.5f, y0, u + wide * 0.5f, y1 - 0.4f, o, deep, 0.5f);
                    for (int i = 0; i < 4; i++) { float q = 1f - (i + 1) * 0.19f; Put(u - wide * 0.5f * q, y1 - 0.4f + i * 0.1f, u + wide * 0.5f * q, y1 - 0.3f + i * 0.1f, o, deep * (0.95f - i * 0.05f), 0.5f); }
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Box(u + s * (wide * 0.5f + 0.03f), (y0 + y1 - 0.4f) * 0.5f, 0.14f, y1 - 0.4f - y0, 0.01f, o + 0.06f, stone);
                        for (int i = 0; i < 4; i++) { float q = 1f - (i + 0.5f) * 0.19f; Box(u + s * wide * 0.5f * q, y1 - 0.35f + i * 0.1f, 0.2f, 0.1f, 0.01f, o + 0.06f, stone * (1f + i * 0.02f)); }
                    }
                    Box(u, y1 + 0.03f, 0.34f, 0.14f, 0.01f, o + 0.08f, stone * 1.1f); Box(u, y0, wide + 0.24f, 0.11f, 0.01f, 0.17f, stone * 1.08f);
                    float f = y0 + 0.055f, d = o + 0.02f;
                    var clay = new[] { new Tint(0.36f, 0.5f, 0.54f), new Tint(0.62f, 0.38f, 0.26f), new Tint(0.7f, 0.67f, 0.58f) }[seed / 5 % 3];
                    if (seed % 4 == 0) { for (int i = 0; i < 4; i++) Panel(u - 0.3f + i * 0.19f, f + 0.05f, 0.14f, 0.07f, d + i * 0.002f, clay * (0.8f + i * 0.08f), i * 0.8f); }
                    else if (seed % 4 == 1) Doll(u, f + 0.52f, 0.52f, d, new Tint(0.74f, 0.66f, 0.58f));
                    else { Blob(u, f + 0.44f, 0.33f, 0.4f, d, clay * 1.12f, clay * 0.72f, 0.3f, 14, 0f); Panel(u, f + 0.07f, 0.3f, 0.14f, d + 0.002f, clay * 0.8f); Panel(u, f + 0.9f, 0.22f, 0.2f, d + 0.002f, clay); Panel(u, f + 1f, 0.34f, 0.06f, d + 0.004f, clay * 1.15f); Panel(u, f + 0.5f, 0.6f, 0.07f, d + 0.004f, col.Line); }
                    Tell("벽감");
                    return true;
                }
                case 3:
                {
                    // 안내판: 머리띠, 층 그림, 글줄. 귀퉁이가 뜯긴 것도 있다
                    float wide = 1.5f, high = 1.1f, y = 1.75f;
                    if (!Room(u, y, wide, high)) return false;
                    Box(u, y, wide, high, 0.01f, 0.06f, new Tint(0.3f, 0.32f, 0.33f));
                    var sheet = new Tint(0.78f, 0.76f, 0.68f); float o = 0.063f;
                    Panel(u, y - 0.08f, wide - 0.1f, high - 0.26f, o, sheet); Panel(u, y + high * 0.5f - 0.12f, wide - 0.1f, 0.15f, o, col.Flag);
                    Line(u - 0.34f, y + high * 0.5f - 0.12f, u + 0.34f, y + high * 0.5f - 0.12f, 0.05f, 0.05f, o + 0.003f, sheet);
                    for (int i = 0; i < 6; i++) Panel(u - 0.52f + i % 3 * 0.25f, y + 0.1f - i / 3 * 0.33f, 0.23f, 0.28f, o + 0.003f, Tint.Mix(sheet, i % 3 == seed % 3 ? col.Flag : col.Line, 0.25f + (seed >> i) % 3 * 0.17f));
                    for (int i = 0; i < 5; i++) Line(u + 0.26f, y + 0.18f - i * 0.13f, u + 0.44f + (seed >> i) % 4 * 0.07f, y + 0.18f - i * 0.13f, 0.03f, 0.03f, o + 0.003f, s_Iron);
                    if (seed % 3 == 0) Panel(u + wide * 0.4f, y - high * 0.36f, 0.3f, 0.16f, o + 0.006f, new Tint(0.45f, 0.4f, 0.34f), 0.6f);
                    Tell("안내판");
                    return true;
                }
                default: return HangWork(kind, u, col, seed);
            }
        }
    }
}
