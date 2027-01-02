using System;

namespace Dollcov.Core.Progress
{
    /// <summary>작은 집의 현관과 처마 끝.</summary>
    public sealed partial class HouseShapes
    {
        /// <summary>
        /// 문 하나의 현관. 가운데가 문이고 wide 는 문의 너비다. 문 앞(너비 전체, 2.3m 아래)은 비우고 기둥은 그 밖에만 세운다.
        /// 깊이는 <see cref="HouseRules.PorchDeep"/> 을 넘지 않는다 (위에서 볼 때 문 앞을 더 가리지 않는다).
        /// </summary>
        public void Porch(PlanBuilding b, HouseStyle style, HousePaint paint, float wide, MapLayout place, int seed)
        {
            m_R = new Random(seed);
            bool snow = place == MapLayout.Snow;
            float half = wide * 0.5f, post = half + 0.3f, deep = HouseRules.PorchDeep;
            var trim = paint.Trim;
            // 디딤돌: 풀이 눕는 자리(RaidMeadow)와 같은 크기
            void Step(Tint c, float tex) => Box(0f, 0.05f, 0.5f, wide + 0.4f, 0.1f, 1f, c, tex);
            void Mat(Tint c) { Box(0f, 0.11f, 0.45f, wide * 0.6f, 0.02f, 0.6f, c, 0.1f); foreach (float o in new[] { 0.2f, 0.7f }) m_Pen.Quad(new WallPoint(-wide * 0.27f, 0.122f, o - 0.02f), new WallPoint(-wide * 0.27f, 0.122f, o + 0.02f), new WallPoint(wide * 0.27f, 0.122f, o + 0.02f), new WallPoint(wide * 0.27f, 0.122f, o - 0.02f), s_Up, c * 1.5f, 0f); }
            void Lantern(float u, float y, Tint c) { Box(u, y + 0.13f, 0.14f, 0.18f, 0.04f, 0.18f, c); Box(u, y, 0.14f, 0.12f, 0.22f, 0.12f, Lamp, 0f); Box(u, y - 0.13f, 0.12f, 0.16f, 0.04f, 0.2f, c); }
            // 집 번호판과 우편함
            void Number(float u, Tint back) { Box(u, 1.78f, 0.05f, 0.24f, 0.16f, 0.04f, back, 0f); int n = seed % 90 + 10; Digit(u - 0.05f, 1.78f, n / 10, White); Digit(u + 0.05f, 1.78f, n % 10, White); }
            void Mail(float u, Tint c) { Box(u, 1.3f, 0.12f, 0.3f, 0.34f, 0.16f, c, 0.1f); Shed(u - 0.17f, u + 0.17f, 1.47f, 0.22f, 1.55f, 0.03f, 0.02f, c * 1.15f, c * 0.8f, 0f); Flat(u - 0.1f, 1.36f, u + 0.1f, 1.39f, 0.204f, Dark); if (Luck(0.5f)) Box(u + 0.02f, 1.39f, 0.2f, 0.14f, 0.07f, 0.05f, White, 0f); }
            switch (style)
            {
                case HouseStyle.Log:
                    Step(Wood * 0.9f, 0.4f);
                    for (int i = 0; i < 3; i++) Box(0f, 0.105f, 0.2f + i * 0.33f, wide + 0.36f, 0.02f, 0.28f, Wood * (i % 2 == 0 ? 1.15f : 1f), 0.5f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Trunk(s * post, 0f, 2.34f, 1.1f, 0.1f, paint.Body); Beam(s * post, 2.06f, 1.1f, s * (post - 0.26f), 2.34f, 1.1f, 0.07f, paint.Body * 0.8f);
                        Beam(s * post, 2.36f, 1.22f, s * post, 2.66f, 0.02f, 0.13f, paint.Body * 0.85f);
                    }
                    Box(0f, 2.38f, 1.1f, post * 2f + 0.36f, 0.15f, 0.15f, paint.Body * 0.9f, 0.4f);
                    // 널로 이은 지붕: 단마다 겹친다
                    for (int i = 0; i < 3; i++) { float k0 = i / 3f, k1 = (i + 1.12f) / 3f; Shed(-post - 0.24f, post + 0.24f, 2.5f + 0.34f * k0 + 0.03f, deep - 1.24f * k0, 2.5f + 0.34f * Math.Min(1f, k1), deep - 1.24f * Math.Min(1f, k1), 0.05f, paint.Tile * (i % 2 == 0 ? 1.1f : 0.94f), trim, 0.5f); }
                    Lantern(half + 0.26f, 1.95f, Iron);
                    // 문 위의 뿔
                    foreach (int s in new[] { -1, 1 }) { Line(s * 0.04f, 2.5f, s * 0.3f, 2.72f, 0.04f, 0.06f, End); Line(s * 0.18f, 2.62f, s * 0.16f, 2.8f, 0.03f, 0.062f, End); Line(s * 0.3f, 2.72f, s * 0.28f, 2.88f, 0.03f, 0.062f, End); }
                    break;
                case HouseStyle.Stone:
                    Step(paint.Body * 1.1f, 0.5f); Box(0f, 0.11f, 0.3f, wide + 0.1f, 0.03f, 0.56f, paint.Body * 1.25f, 0.5f);
                    // 통돌 이맛돌과 돌 받침 위의 납작한 돌 처마
                    Box(0f, 2.62f, 0.06f, wide + 0.7f, 0.26f, 0.16f, paint.Body * 1.2f, 0.4f);
                    foreach (int s in new[] { -1, 1 }) { Box(s * (half + 0.16f), 2.34f, 0.16f, 0.2f, 0.3f, 0.36f, paint.Body * 0.95f, 0.4f); Box(s * (half + 0.2f), 1.1f, 0.03f, 0.28f, 2.2f, 0.1f, paint.Body * (s < 0 ? 1.12f : 1.05f), 0.5f); }
                    Shed(-half - 0.45f, half + 0.45f, 2.72f, 0.82f, 2.84f, 0.02f, 0.1f, paint.Tile * 1.05f, paint.Tile * 0.8f, 0.5f);
                    for (int i = 0; i < 5; i++) { float u = Rnd(-half - 0.3f, half + 0.3f), o = Rnd(0.15f, 0.68f), r = Rnd(0.05f, 0.1f), y = 2.84f - 0.15f * (o - 0.02f) + 0.006f; m_Pen.Quad(new WallPoint(u - r, y, o), new WallPoint(u, y, o + r), new WallPoint(u + r, y, o), new WallPoint(u, y, o - r), s_Up, place == MapLayout.Resort ? Straw : paint.Accent, 0.3f); }
                    Lantern(-half - 0.3f, 1.9f, Iron);
                    break;
                case HouseStyle.Stilt:
                    // 틈이 벌어진 널 다리
                    for (int i = 0; i < 6; i++) Box(Rnd(-0.04f, 0.04f), 0.08f, 0.1f + i * 0.17f, wide + 0.34f + Rnd(-0.1f, 0.1f), 0.06f, 0.14f, paint.Body * Rnd(0.8f, 1.2f), 0.5f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Beam(s * (post + 0.04f), 0f, 1.16f, s * (post - 0.03f), 2.5f, 1.1f, 0.11f, trim); Box(s * (post + 0.04f), 0.2f, 1.16f, 0.15f, 0.06f, 0.15f, Straw * 0.8f, 0f);
                        Beam(s * post, 2.38f, 1.22f, s * post, 2.6f, 0.02f, 0.08f, trim);
                    }
                    // 삐뚤게 얹은 함석 석 장
                    for (int i = 0; i < 3; i++) { float w = (post * 2f + 0.4f) / 3f, u = -post - 0.2f + i * w, d = deep - Rnd(0f, 0.16f); Shed(u - 0.02f, u + w + 0.03f, 2.5f + Rnd(-0.03f, 0.03f), d, 2.74f + i * 0.008f, 0.02f, 0.02f, Mix(paint.Tile, i == 1 ? Steel : Rust, Rnd(0.1f, 0.6f)), Rust * 0.8f, 0.5f); }
                    // 기둥에 건 구명환
                    Ring(half + 0.3f, 1.55f, 0.1f, 0.18f, 0.09f, 8, paint.Accent); Ring(half + 0.3f, 1.55f, 0.104f, 0.18f, 0.09f, 2, White); Lantern(-half - 0.28f, 1.9f, Rust);
                    break;
                case HouseStyle.Tin:
                {
                    Step(Steel * 0.8f, 0.5f); for (int i = 0; i < 5; i++) Box(0f, 0.106f, 0.14f + i * 0.18f, wide + 0.3f, 0.012f, 0.03f, Iron, 0f);
                    // 반원으로 굽힌 함석 덮개
                    const int N = 7; float r = half + 0.28f, rise = 0.5f, y0 = 2.34f;
                    for (int i = 0; i < N; i++)
                    {
                        double a = Math.PI * i / N, c = Math.PI * (i + 1) / N;
                        WallPoint P(double t, float o, float s) => new WallPoint(-(float)Math.Cos(t) * r * s, y0 + (float)Math.Sin(t) * rise * s, o);
                        double mid = (a + c) * 0.5; var up = new WallPoint(-(float)Math.Cos(mid), (float)Math.Sin(mid) * 1.5f, 0f);
                        bool top = i > 1 && i < N - 2;
                        m_Pen.Quad(P(a, 0f, 1f), P(c, 0f, 1f), P(c, 1f, 1f), P(a, 1f, 1f), up, top && snow ? Snow : paint.Body * (i % 2 == 0 ? 1.1f : 0.94f), top && snow ? 0f : 0.7f);
                        m_Pen.Quad(P(a, 0f, 0.97f), P(c, 0f, 0.97f), P(c, 1f, 0.97f), P(a, 1f, 0.97f), new WallPoint(-up.U, -up.Y, 0f), paint.Body * 0.5f, 0.4f);
                        m_Pen.Quad(P(a, 1.002f, 0.92f), P(a, 1.002f, 1.02f), P(c, 1.002f, 1.02f), P(c, 1.002f, 0.92f), s_Out, paint.Accent, 0f);
                    }
                    foreach (int s in new[] { -1, 1 }) { Box(s * r, 1.17f, 0.05f, 0.1f, 2.34f, 0.12f, paint.Accent * 0.8f, 0.2f); Beam(s * r, 2.34f, 0.96f, s * r, 1.8f, 0.06f, 0.05f, Iron); }
                    Box(0f, 2.62f, 0.07f, 0.34f, 0.12f, 0.12f, Lamp, 0f); Number(half + 0.34f + 0.1f, paint.Trim);
                    break;
                }
                case HouseStyle.Barrack:
                    Step(Stone * 0.9f, 0.4f); Box(0f, 0.11f, 0.45f, wide * 0.7f, 0.02f, 0.6f, Iron * 1.3f, 0.1f);
                    Box(0f, 2.66f, 0.5f, wide + 0.8f, 0.14f, 1f, paint.Trim, 0.3f);
                    if (snow) { m_Pen.Quad(new WallPoint(-half - 0.36f, 2.8f, 0.05f), new WallPoint(half + 0.36f, 2.8f, 0.05f), new WallPoint(half + 0.34f, 2.79f, 0.94f), new WallPoint(-half - 0.34f, 2.79f, 0.94f), s_Up, Snow, 0f); Slope(-half - 0.34f, half + 0.34f, 2.73f, 1.005f, 2.79f, 0.94f, Snow); }
                    foreach (int s in new[] { -1, 1 }) { Box(s * (half + 0.28f), 1.3f, 0.12f, 0.2f, 2.6f, 0.26f, paint.Band * 1.15f, 0.3f); Beam(s * (half + 0.28f), 2.58f, 0.9f, s * (half + 0.28f), 2f, 0.16f, 0.07f, Iron); }
                    Box(0f, 2.52f, 0.5f, 0.3f, 0.08f, 0.2f, Lamp, 0f); Number(half + 0.28f + 0.02f, paint.Trim * 0.4f);
                    break;
                case HouseStyle.Bungalow:
                    Step(Wood * 1.15f, 0.4f); Mat(paint.Accent * 0.8f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        // 대나무 기둥: 마디가 있다
                        Trunk(s * post, 0f, 2.5f, 1.12f, 0.055f, paint.Trim * 1.1f); Trunk(s * (post + 0.11f), 0f, 2.42f, 1.08f, 0.045f, paint.Trim * 0.95f);
                        foreach (float y in new[] { 0.5f, 1.1f, 1.7f, 2.2f }) Box(s * (post + 0.05f), y, 1.1f, 0.2f, 0.035f, 0.13f, Straw * 0.7f, 0f);
                    }
                    Thatch(-post - 0.28f, post + 0.28f, 2.5f, deep, 2.92f, 0.02f);
                    Beam(-post - 0.1f, 2.46f, 1.12f, post + 0.1f, 2.46f, 1.12f, 0.08f, paint.Trim);
                    // 줄에 매단 꼬마 등
                    for (int i = 0; i <= 6; i++) { float k = i / 6f, u = -post + post * 2f * k, y = 2.42f - 0.06f * (float)Math.Sin(Math.PI * k); Box(u, y - 0.04f, 1.2f, 0.07f, 0.09f, 0.07f, i % 3 == 0 ? paint.Accent : i % 3 == 1 ? Lamp : s_Petal[0], 0f); }
                    if (!FacadeRules.Homely(b.Look)) Number(-half - 0.3f, paint.Accent * 0.8f);
                    break;
                case HouseStyle.Town:
                {
                    Step(new Tint(0.55f, 0.33f, 0.27f), 0.8f); Box(0f, 0.11f, 0.5f, wide + 0.46f, 0.025f, 1.02f, Stone * 1.15f, 0.3f); Mat(paint.Accent * 0.7f);
                    foreach (int s in new[] { -1, 1 }) { Trunk(s * post, 0.1f, 2.44f, 1.06f, 0.075f, White); Box(s * post, 0.16f, 1.06f, 0.24f, 0.16f, 0.24f, White * 0.92f, 0.1f); Box(s * post, 2.42f, 1.06f, 0.24f, 0.1f, 0.24f, White, 0.1f); Box(s * (half + 0.12f), 1.25f, 0.05f, 0.18f, 2.5f, 0.08f, White, 0.1f); }
                    // 박공 지붕: 앞에서 보면 세모
                    float e = post + 0.22f, y0 = 2.5f, y1 = Math.Min(3.02f, b.Height - 0.02f);
                    Box(0f, 2.5f, 1.06f, e * 2f - 0.1f, 0.12f, 0.16f, White, 0.1f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        m_Pen.Quad(new WallPoint(s * e, y0, 0f), new WallPoint(0f, y1, 0f), new WallPoint(0f, y1, deep - 0.06f), new WallPoint(s * e, y0, deep - 0.06f), new WallPoint(s * 0.5f, 1f, 0f), paint.Tile, 0.5f);
                        m_Pen.Quad(new WallPoint(s * e, y0 - 0.06f, 0f), new WallPoint(0f, y1 - 0.06f, 0f), new WallPoint(0f, y1 - 0.06f, deep - 0.06f), new WallPoint(s * e, y0 - 0.06f, deep - 0.06f), new WallPoint(-s * 0.5f, -1f, 0f), White * 0.7f, 0f);
                        m_Pen.Quad(new WallPoint(s * e, y0 - 0.08f, deep - 0.055f), new WallPoint(s * e, y0 + 0.02f, deep - 0.055f), new WallPoint(0f, y1 + 0.02f, deep - 0.055f), new WallPoint(0f, y1 - 0.1f, deep - 0.055f), s_Out, White, 0f);
                        m_Pen.Quad(new WallPoint(s * e, y0 - 0.07f, 0f), new WallPoint(s * e, y0, 0f), new WallPoint(s * e, y0, deep - 0.06f), new WallPoint(s * e, y0 - 0.07f, deep - 0.06f), new WallPoint(s, 0f, 0f), White * 0.9f, 0f);
                    }
                    m_Pen.Quad(new WallPoint(-e + 0.1f, y0 - 0.02f, 1.1f), new WallPoint(0f, y1 - 0.08f, 1.1f), new WallPoint(0f, y1 - 0.08f, 1.1f), new WallPoint(e - 0.1f, y0 - 0.02f, 1.1f), s_Out, Mix(paint.Body, White, 0.5f), 0.1f);
                    Box(0f, 2.36f, 1.06f, 0.16f, 0.16f, 0.16f, Lamp, 0f);
                    // 문패와 우편함이 벽 장식(FacadeKind.Plate)으로 이미 달리는 집은 두 번 달지 않는다
                    if (!FacadeRules.Homely(b.Look)) { Mail(half + 0.42f, paint.Accent); Number(-half - 0.36f, paint.Accent * 0.6f); }
                    break;
                }
                case HouseStyle.Works:
                {
                    Step(Stone * 0.85f, 0.5f);
                    // 쇠 들보와 쇠줄로 매단 철판 처마, 조심 줄무늬 문설주
                    Box(0f, 2.6f, 0.06f, wide + 0.7f, 0.2f, 0.14f, paint.Accent * 0.75f, 0.2f);
                    Shed(-half - 0.45f, half + 0.45f, 2.7f, 1.1f, 2.8f, 0.04f, 0.05f, paint.Frame * 1.5f, paint.Accent * 0.8f, 0.4f);
                    for (int i = 0; i < 6; i++) { float u = -half - 0.36f + (wide + 0.72f) * i / 5f; Beam(u, 2.73f, 1.08f, u, 2.83f, 0.06f, 0.03f, paint.Frame); }
                    float tie = Math.Min(3.05f, b.Height - 0.05f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Beam(s * (half + 0.3f), 2.74f, 0.95f, s * (half + 0.3f), tie, 0.04f, 0.03f, Iron);
                        for (int k = 0; k < 6; k++) Flat(s * (half + 0.15f) - 0.08f, 0.1f + k * 0.4f, s * (half + 0.15f) + 0.08f, 0.5f + k * 0.4f, 0.05f, k % 2 == 0 ? new Tint(0.78f, 0.6f, 0.16f) : Iron, 0.2f);
                        // 차가 들이받지 못하게 세운 쇠말뚝
                        Trunk(s * (half + 0.34f), 0f, 0.8f, 1f, 0.07f, new Tint(0.76f, 0.58f, 0.18f)); Box(s * (half + 0.34f), 0.55f, 1f, 0.15f, 0.1f, 0.15f, Iron, 0f);
                    }
                    Box(half + 0.42f, 2.28f, 0.14f, 0.05f, 0.05f, 0.26f, Iron, 0f); Box(half + 0.42f, 2.2f, 0.26f, 0.2f, 0.12f, 0.2f, Iron, 0f); Box(half + 0.42f, 2.13f, 0.26f, 0.13f, 0.05f, 0.13f, Lamp, 0f);
                    break;
                }
                default:
                {
                    // 가게 문: 타일 문턱, 줄무늬 천막, 이마 간판, 열림 팻말
                    Step(Stone * 1.05f, 0.3f); for (int i = 0; i < 6; i++) m_Pen.Quad(new WallPoint(-half + wide * i / 6f, 0.104f, 0.1f), new WallPoint(-half + wide * (i + 1) / 6f, 0.104f, 0.1f), new WallPoint(-half + wide * (i + 1) / 6f, 0.104f, 0.9f), new WallPoint(-half + wide * i / 6f, 0.104f, 0.9f), s_Up, i % 2 == 0 ? paint.Accent * 0.8f : White * 0.9f, 0.1f);
                    float e = half + 0.45f; int n = Math.Max(5, (int)Math.Round(e * 2f / 0.34f));
                    for (int i = 0; i < n; i++)
                    {
                        float u0 = -e + e * 2f * i / n, u1 = -e + e * 2f * (i + 1) / n; var c = i % 2 == 0 ? paint.Accent : White;
                        m_Pen.Quad(new WallPoint(u0, 2.46f, deep), new WallPoint(u0, 2.86f, 0.04f), new WallPoint(u1, 2.86f, 0.04f), new WallPoint(u1, 2.46f, deep), s_Up, c, 0.1f); m_Pen.Quad(new WallPoint(u0, 2.45f, deep), new WallPoint(u0, 2.85f, 0.04f), new WallPoint(u1, 2.85f, 0.04f), new WallPoint(u1, 2.45f, deep), s_Down, c * 0.6f, 0.1f);
                        // 물결 자락
                        float mid = (u0 + u1) * 0.5f; m_Pen.Quad(new WallPoint(u0, 2.34f, deep), new WallPoint(u0, 2.46f, deep), new WallPoint(u1, 2.46f, deep), new WallPoint(u1, 2.34f, deep), s_Out, c * 0.92f, 0f); m_Pen.Quad(new WallPoint(u0, 2.34f, deep), new WallPoint(mid, 2.29f, deep), new WallPoint(mid, 2.29f, deep), new WallPoint(u1, 2.34f, deep), s_Out, c * 0.92f, 0f);
                    }
                    foreach (int s in new[] { -1, 1 }) { m_Pen.Quad(new WallPoint(s * e, 2.46f, deep), new WallPoint(s * e, 2.86f, 0.04f), new WallPoint(s * e, 2.5f, 0.04f), new WallPoint(s * e, 2.36f, deep), new WallPoint(s, 0f, 0f), paint.Accent * 0.8f, 0f); Beam(s * (e - 0.04f), 2.4f, 1.2f, s * (e - 0.04f), 2.3f, 0.06f, 0.03f, Iron); }
                    foreach (int s in new[] { -1, 1 }) Lantern(s * (half + 0.27f), 1.95f, paint.Accent * 0.6f);
                    Box(-half - 0.28f, 1.4f, 0.05f, 0.26f, 0.2f, 0.03f, White, 0f); Flat(-half - 0.37f, 1.37f, -half - 0.19f, 1.43f, 0.07f, paint.Accent * 0.9f);
                    break;
                }
            }
        }

        /// <summary>둥근 기둥 (여섯 모).</summary>
        void Trunk(float u, float y0, float y1, float o, float r, Tint c)
        {
            for (int i = 0; i < 6; i++)
            {
                double a = Math.PI * i / 3, b = Math.PI * (i + 1) / 3, mid = (a + b) * 0.5;
                m_Pen.Quad(new WallPoint(u + (float)Math.Cos(a) * r, y0, o + (float)Math.Sin(a) * r), new WallPoint(u + (float)Math.Cos(a) * r, y1, o + (float)Math.Sin(a) * r), new WallPoint(u + (float)Math.Cos(b) * r, y1, o + (float)Math.Sin(b) * r), new WallPoint(u + (float)Math.Cos(b) * r, y0, o + (float)Math.Sin(b) * r), new WallPoint((float)Math.Cos(mid), 0f, (float)Math.Sin(mid)), c, 0.25f);
            }
        }

        /// <summary>짚을 이은 비탈과 들쭉날쭉한 끝자락.</summary>
        void Thatch(float u0, float u1, float y0, float o0, float y1, float o1)
        {
            for (int i = 0; i < 2; i++) { float k0 = i * 0.5f, k1 = Math.Min(1f, k0 + 0.56f); Shed(u0, u1, y0 + (y1 - y0) * k0 + 0.05f, o0 + (o1 - o0) * k0, y0 + (y1 - y0) * k1, o0 + (o1 - o0) * k1, 0.07f, Straw * (i == 0 ? 0.96f : 1.05f), Straw * 0.66f, 0.7f); }
            for (float u = u0; u < u1 - 0.05f;) { float w = Math.Min(u1 - u, Rnd(0.13f, 0.24f)); m_Pen.Quad(new WallPoint(u, y0 + 0.03f, o0 + 0.005f), new WallPoint(u + w, y0 + 0.03f, o0 + 0.005f), new WallPoint(u + w * 0.7f, y0 - Rnd(0.08f, 0.17f), o0 + 0.01f), new WallPoint(u + w * 0.3f, y0 - Rnd(0.08f, 0.17f), o0 + 0.01f), s_Out, Straw * Rnd(0.68f, 0.95f), 0.3f); u += w; }
        }

        static readonly int[] s_Seg = { 0x77, 0x24, 0x5D, 0x6D, 0x2E, 0x6B, 0x7B, 0x25, 0x7F, 0x6F };
        /// <summary>일곱 획 숫자.</summary>
        void Digit(float u, float y, int d, Tint c)
        {
            const float w = 0.03f, h = 0.05f, t = 0.014f, o = 0.072f;
            void S(int bit, float u0, float y0, float u1, float y1) { if ((s_Seg[d] >> bit & 1) != 0) Line(u + u0, y + y0, u + u1, y + y1, t, o, c); }
            S(0, -w, h, w, h); S(1, -w, 0f, -w, h); S(2, w, 0f, w, h); S(3, -w, 0f, w, 0f); S(4, -w, -h, -w, 0f); S(5, w, -h, w, 0f); S(6, -w, -h, w, -h);
        }

        /// <summary>
        /// 지붕 한 쪽의 처마 끝. U 는 처마를 따라, Y 는 지붕판 윗면(0)에서의 높이, O 는 지붕판 끝에서 튀어나온 거리다.
        /// len 은 처마의 길이, flat 은 난간이 있는 평지붕인지 (난간은 윗면에서 0.45 솟는다). 튀어나오는 것은 0.3 을 넘지 않는다.
        /// </summary>
        public void Eave(HouseStyle style, HousePaint paint, float len, bool flat, bool snow, int seed)
        {
            m_R = new Random(seed);
            float half = len * 0.5f;
            if (flat)
            {
                const float Rim = 0.44f;
                switch (style)
                {
                    case HouseStyle.Works:
                        // 벽돌 난간 겉면, 시멘트 갓돌, 이빨처럼 내민 벽돌
                        Flat(-half, -0.28f, half, Rim - 0.06f, 0.012f, paint.Body * 0.95f, 0.5f); Box(0f, Rim + 0.01f, -0.12f, len + 0.12f, 0.08f, 0.44f, Stone * 1.05f, 0.4f);
                        for (float u = -half + 0.2f; u < half - 0.1f; u += 0.45f) Box(u, -0.02f, 0.045f, 0.2f, 0.16f, 0.09f, paint.Body * 1.12f, 0.3f);
                        break;
                    case HouseStyle.Corner:
                        Flat(-half, -0.28f, half, Rim - 0.04f, 0.012f, paint.Body, 0.3f); Box(0f, Rim + 0.01f, -0.1f, len + 0.2f, 0.1f, 0.42f, paint.Trim, 0.2f); Box(0f, 0.02f, 0.06f, len + 0.12f, 0.14f, 0.12f, paint.Accent, 0.1f);
                        for (float u = -half + 0.25f; u < half - 0.1f; u += 0.55f) Box(u, Rim - 0.11f, 0.05f, 0.14f, 0.14f, 0.1f, paint.Trim * 0.95f, 0.1f);
                        break;
                    case HouseStyle.Stone:
                        for (float u = -half; u < half - 0.1f;) { float w = Math.Min(half - u, Rnd(0.45f, 0.9f)); Box(u + w * 0.5f, Rim + Rnd(-0.02f, 0.03f), -0.13f, w - 0.03f, Rnd(0.1f, 0.18f), 0.42f, paint.Body * Rnd(0.85f, 1.2f), 0.5f); u += w; }
                        break;
                    case HouseStyle.Bungalow: case HouseStyle.Log:
                    {
                        var c = style == HouseStyle.Log ? paint.Body : Straw;
                        Box(0f, Rim - 0.02f, -0.06f, len + 0.16f, 0.16f, 0.5f, c, 0.7f); Flat(-half, -0.28f, half, Rim - 0.08f, 0.012f, paint.Body, 0.3f);
                        if (style == HouseStyle.Bungalow) for (float u = -half; u < half;) { float w = Rnd(0.18f, 0.32f); m_Pen.Quad(new WallPoint(u, Rim + 0.05f, 0.2f), new WallPoint(u + w, Rim + 0.05f, 0.2f), new WallPoint(u + w * 0.72f, Rim - Rnd(0.2f, 0.36f), 0.24f), new WallPoint(u + w * 0.28f, Rim - Rnd(0.2f, 0.36f), 0.24f), s_Out, Straw * Rnd(0.66f, 1f), 0.5f); u += w; }
                        break;
                    }
                    case HouseStyle.Stilt:
                        for (float u = -half; u < half - 0.1f;) { float w = Math.Min(half - u, Rnd(0.5f, 0.9f)); Flat(u + 0.01f, -Rnd(0.1f, 0.3f), u + w, Rim + 0.02f, 0.012f + Rnd(0f, 0.02f), Mix(paint.Tile, Luck(0.4f) ? Steel : Rust, Rnd(0f, 0.6f)), 0.6f); u += w; }
                        Box(0f, Rim + 0.01f, -0.1f, len + 0.1f, 0.06f, 0.36f, paint.Trim, 0.4f);
                        break;
                    default:
                        // 함석 막사: 접어 내린 철판 끝과 죔쇠
                        Flat(-half, -0.28f, half, Rim - 0.02f, 0.012f, paint.Body, 0.8f); Box(0f, Rim - 0.03f, 0f, len + 0.08f, 0.1f, 0.1f, paint.Trim, 0.2f); Flat(-half, -0.02f, half, 0.07f, 0.016f, paint.Accent * 0.9f, 0.2f);
                        for (float u = -half + 0.5f; u < half - 0.2f; u += 1.2f) Box(u, 0.08f, 0.04f, 0.1f, 0.66f, 0.08f, paint.Trim, 0.2f);
                        break;
                }
                return;
            }
            switch (style)
            {
                case HouseStyle.Log:
                    // 밖으로 내민 서까래 끝과 굽은 처마 널
                    for (float u = -half + 0.25f; u < half - 0.1f; u += 0.8f) { Box(u, -0.2f, 0.06f, 0.14f, 0.14f, 0.3f, paint.Body, 0.3f); Flat(u - 0.06f, -0.26f, u + 0.06f, -0.14f, 0.213f, End, 0.1f); }
                    Box(0f, -0.04f, 0.02f, len + 0.06f, 0.13f, 0.06f, paint.Trim, 0.4f);
                    break;
                case HouseStyle.Stilt:
                    // 길이가 제각각인 함석 끝
                    for (float u = -half; u < half - 0.1f;) { float w = Math.Min(half - u, Rnd(0.55f, 0.95f)), d = Rnd(0.04f, 0.2f); Shed(u + 0.01f, u + w + 0.02f, -0.03f - d * 0.3f, d, 0.03f, -0.3f, 0.02f, Mix(paint.Tile, Luck(0.4f) ? Steel : Rust, Rnd(0f, 0.6f)), Rust * 0.7f, 0.5f); u += w; }
                    Box(0f, -0.2f, 0f, len, 0.16f, 0.05f, paint.Trim, 0.4f);
                    break;
                case HouseStyle.Bungalow:
                    // 두툼한 짚 처마
                    Box(0f, -0.05f, 0.03f, len + 0.1f, 0.22f, 0.12f, Straw * 0.8f, 0.8f);
                    for (float u = -half - 0.05f; u < half;) { float w = Rnd(0.16f, 0.3f); m_Pen.Quad(new WallPoint(u, 0.03f, 0.1f), new WallPoint(u + w, 0.03f, 0.1f), new WallPoint(u + w * 0.72f, -Rnd(0.22f, 0.36f), 0.14f), new WallPoint(u + w * 0.28f, -Rnd(0.22f, 0.36f), 0.14f), s_Out, Straw * Rnd(0.66f, 1f), 0.5f); u += w; }
                    break;
                default:
                {
                    // 벽돌집과 숙소: 흰 처마 널, 홈통과 받침, 처마 밑 이빨 장식
                    var rim = style == HouseStyle.Works || style == HouseStyle.Barrack ? paint.Frame * 1.5f : White;
                    Box(0f, -0.1f, 0.012f, len + 0.02f, 0.2f, 0.03f, rim, 0.15f);
                    Shed(-half - 0.06f, half + 0.06f, -0.16f, 0.16f, -0.15f, 0.03f, 0.01f, Iron * 1.3f, rim * 0.8f, 0f); Box(0f, -0.1f, 0.155f, len + 0.12f, 0.12f, 0.02f, rim * 0.92f, 0.1f);
                    for (float u = -half + 0.4f; u < half; u += 1.3f) Box(u, -0.2f, 0.09f, 0.04f, 0.05f, 0.15f, Iron, 0f);
                    if (snow) for (float u = -half; u < half - 0.1f;) { float w = Math.Min(half - u, Rnd(0.5f, 1.2f)); Slope(u, u + w, -Rnd(0.06f, 0.16f), 0.17f, 0.05f, -0.06f, Snow); u += w; }
                    break;
                }
            }
        }
    }
}
