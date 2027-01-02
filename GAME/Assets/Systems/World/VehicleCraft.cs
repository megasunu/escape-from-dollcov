using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>하늘과 물의 탈것: 여객기와 그 잔해, 작은 비행기, 헬리콥터, 나룻배, 바람개비 배, 화물선.</summary>
    public partial class RaidWorld
    {
        static readonly Color s_Skin0 = new Color(0.8f, 0.81f, 0.79f), s_Burnt = new Color(0.13f, 0.12f, 0.12f), s_WingGrey = new Color(0.6f, 0.62f, 0.63f);

        /// <summary>비행기 바퀴 다리: 버팀대와 바퀴 한 쌍.</summary>
        static void Gear(Veh v, float x, float z, float top, float r)
        {
            v.B(x, (top + r) * 0.5f, z, 0.13f, top - r, 0.13f, Veh.Chrome); v.Bar(new Vector3(x, top * 0.9f, z - 0.5f), new Vector3(x, r + 0.1f, z), 0.07f, s_Iron); v.B(x, top * 0.8f, z + 0.14f, 0.5f, top * 0.5f, 0.03f, s_Skin0 * 0.9f);
            v.Wheel(x - 0.3f, r, z, r, 0.22f, true, false, null, 12); v.Wheel(x + 0.3f, r, z, r, 0.22f, true, false, null, 12); v.C(x, r, z, 0.5f, 0.06f, 0.06f, s_Iron, Surf.Metal, 0, 90, 6);
        }

        static void ShapeAirliner(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color white = s_Skin0, line = Of4(n, Rgb(0.2f, 0.36f, 0.52f), Rgb(0.62f, 0.24f, 0.2f), Rgb(0.26f, 0.44f, 0.36f), Rgb(0.66f, 0.5f, 0.24f)), wing = s_WingGrey, seam = white * 0.72f;
            Coat coat = new Coat(white, 0.12f, n + 200, 0.05f, 0f), lc = new Coat(line, 0.15f, n + 201, 0.05f, 0f), wc = new Coat(wing, 0.1f, n + 202, 0.05f, 0f);
            var tube = new[] { new Hoop(12.08f, 1.86f, 0.14f), new Hoop(11.9f, 1.88f, 0.42f), new Hoop(11.4f, 1.95f, 0.82f), new Hoop(10.6f, 2.06f, 1.2f), new Hoop(9.7f, 2.15f, 1.44f), new Hoop(8.6f, 2.2f, 1.55f), new Hoop(4f, 2.2f, 1.55f), new Hoop(0f, 2.2f, 1.55f), new Hoop(-4f, 2.2f, 1.55f), new Hoop(-8f, 2.2f, 1.55f), new Hoop(-9.8f, 2.34f, 1.38f), new Hoop(-11.6f, 2.66f, 0.95f), new Hoop(-13f, 2.96f, 0.46f), new Hoop(-13.4f, 3.04f, 0.2f) };
            v.Tube(coat, 20, true, true, 0f, tube);
            // 배 쪽 불룩한 곳과 마디 이음매
            v.Tube(wc, 14, true, true, 0f, new Hoop(2.2f, 1.3f, 0.5f, 0.3f), new Hoop(1.2f, 1.2f, 1.2f, 0.62f), new Hoop(-3.2f, 1.2f, 1.2f, 0.62f), new Hoop(-4.4f, 1.3f, 0.5f, 0.3f));
            var sc = new Coat(seam, 0f, 1, 0f, 0f); foreach (float z in new[] { 6.9f, 2.2f, -3.6f, -7.4f }) v.Tube(sc, 20, false, false, 0f, new Hoop(z + 0.015f, 2.2f, 1.556f), new Hoop(z - 0.015f, 2.2f, 1.556f));
            // 조종석 창: 앞 둘, 옆 둘
            foreach (float x in s_Sides)
            {
                Cockpit(v, tube, x, 11.3f, n == 2 && x > 0f, n);
                // 창 줄과 색 띠: 둥근 몸통을 따라 기울어 있다
                const float A0 = 0.12f, A1 = 0.34f;
                float wx0 = Mathf.Cos(A0) * 1.562f, wy0 = 2.2f + Mathf.Sin(A0) * 1.562f, wx1 = Mathf.Cos(A1) * 1.562f, wy1 = 2.2f + Mathf.Sin(A1) * 1.562f;
                for (int k = 0; k < 24; k++) { float z = 7f - k * 0.62f; if (k == 9 || k == 10) continue; v.Q(new Vector3(x * wx0, wy0, z - 0.13f), new Vector3(x * wx0, wy0, z + 0.13f), new Vector3(x * wx1, wy1, z + 0.13f), new Vector3(x * wx1, wy1, z - 0.13f), Vector3.right * x, Veh.GlassLow, Veh.GlassHigh); }
                v.Q(new Vector3(x * 1.556f, 1.86f, -8f), new Vector3(x * 1.556f, 1.86f, 8.6f), new Vector3(x * 1.56f, 2.16f, 8.6f), new Vector3(x * 1.56f, 2.16f, -8f), Vector3.right * x, line, line, 0.05f);
                v.Q(new Vector3(x * 1.45f, 1.9f, 9.7f), new Vector3(x * 1.556f, 1.86f, 8.6f), new Vector3(x * 1.56f, 2.16f, 8.6f), new Vector3(x * 1.45f, 2.06f, 9.7f), Vector3.right * x, line, line, 0.05f);
                // 문: 테와 손잡이. 왼쪽 앞문은 갈래에 따라 열려 있다
                bool open = x < 0f && n % 2 == 1;
                v.Fx(x * 1.566f, 2.14f, 7.9f, 1.5f, 0.86f, seam); v.Fx(x * 1.57f, 2.14f, 7.9f, 1.42f, 0.78f, open ? Veh.Gloom : white * 0.94f, open ? Veh.Gloom : white); if (open) v.B(x * 1.66f, 2.2f, 7.05f, 0.08f, 1.5f, 0.8f, white * 0.95f); else v.Fx(x * 1.574f, 2.1f, 7.7f, 0.06f, 0.2f, Veh.Chrome);
                // 젖혀진 날개와 끝의 작은 날개, 뒷전 이음매
                v.Foil(new Vector3(x * 1.1f, 1.56f, -0.9f), new Vector3(x * 6.6f, 1.85f, -2.2f), 4.2f, 2.5f, 0.42f, 0.26f, Vector3.up, wc); v.Foil(new Vector3(x * 6.6f, 1.85f, -2.2f), new Vector3(x * 11.8f, 2.12f, -3.6f), 2.5f, 1.3f, 0.26f, 0.12f, Vector3.up, wc);
                v.Foil(new Vector3(x * 11.8f, 2.12f, -3.6f), new Vector3(x * 12f, 2.86f, -4f), 1.3f, 0.6f, 0.1f, 0.05f, Vector3.right * x, lc);
                v.Q(new Vector3(x * 1.8f, 1.79f, -2.2f), new Vector3(x * 1.8f, 1.79f, -2.25f), new Vector3(x * 8.6f, 2.08f, -3.28f), new Vector3(x * 8.6f, 2.08f, -3.23f), Vector3.up, wing * 0.6f); for (int k = 0; k < 3; k++) v.B(x * (3f + k * 2.2f), 1.56f + k * 0.11f, -2.4f - k * 0.45f, 0.14f, 0.16f, 1.3f, wing * 0.9f);
                v.S(x * 11.85f, 2.14f, -3f, 0.14f, 0.12f, 0.24f, x < 0f ? Rgb(0.7f, 0.16f, 0.14f) : Rgb(0.2f, 0.5f, 0.3f), Surf.Metal);
                // 꼬리 쪽 엔진: 입술, 바람개비, 배기구
                v.Tube(coat, 16, false, false, x * 2.12f, new Hoop(-5.94f, 2.65f, 0.44f), new Hoop(-5.84f, 2.65f, 0.5f), new Hoop(-6f, 2.65f, 0.56f), new Hoop(-7.2f, 2.65f, 0.6f), new Hoop(-8.6f, 2.65f, 0.52f), new Hoop(-9.3f, 2.65f, 0.38f));
                v.Eye(x * 2.12f, 2.65f, -6.1f, 0.47f, 1f, Veh.Dark * 1.5f, Veh.Gloom, 16); for (int k = 0; k < 8; k++) v.B(x * 2.12f, 2.65f, -6.06f, 0.05f, 0.86f, 0.02f, Veh.Chrome * 0.6f, Surf.Metal, 0, 0, k * 22.5f); v.C(x * 2.12f, 2.65f, -5.98f, 0.24f, 0.13f, 0.02f, Veh.Chrome, Surf.Metal, 90, 0, 10);
                v.Eye(x * 2.12f, 2.65f, -9.29f, 0.37f, -1f, Veh.Gloom, Veh.Dark, 14); v.Foil(new Vector3(x * 1.2f, 2.66f, -7.6f), new Vector3(x * 1.75f, 2.65f, -7.6f), 2f, 1.8f, 0.22f, 0.2f, Vector3.up, coat);
                // 꼬리 위 가로날개
                v.Foil(new Vector3(0, 6.14f, -12.3f), new Vector3(x * 3.7f, 6.24f, -13.1f), 1.8f, 0.9f, 0.2f, 0.1f, Vector3.up, wc);
            }
            v.Foil(new Vector3(0, 3.2f, -10.9f), new Vector3(0, 6.2f, -12.3f), 3.6f, 1.9f, 0.34f, 0.2f, Vector3.right, lc); v.Q(new Vector3(0.175f, 3.9f, -12.4f), new Vector3(0.175f, 3.9f, -12.45f), new Vector3(0.11f, 6f, -12.95f), new Vector3(0.11f, 6f, -12.9f), Vector3.right, line * 0.6f);
            Gear(v, 0f, 7.4f, 0.95f, 0.34f); Gear(v, -1.5f, -2.4f, 1.35f, 0.4f); Gear(v, 1.5f, -2.4f, 1.35f, 0.4f);
            v.B(0, 3.86f, 3f, 0.05f, 0.3f, 0.4f, white * 0.9f); v.B(0, 3.8f, -1f, 0.16f, 0.14f, 0.2f, Rgb(0.7f, 0.16f, 0.14f), Surf.Metal);
        }

        /// <summary>조종석 창 한쪽: 가운데에서 옆으로 셋. 코의 둥근 겉면을 따라 붙는다. z 는 창 아래 앞끝.</summary>
        static void Cockpit(Veh v, Hoop[] tube, float x, float z, bool broken, int seed, float off = 0.05f)
        {
            float[] deg = { 87f, 60f, 36f, 16f }, back = { 0f, 0.1f, 0.42f, 0.85f };
            for (int k = 0; k < 3; k++)
            {
                // 둥근 면에 평평한 유리를 대므로 조금 띄워 묻히지 않게 한다
                Vector3 a = Veh.On(tube, z - back[k], deg[k] - 2f, off), b = Veh.On(tube, z - back[k + 1], deg[k + 1] + 2f, off), c = Veh.On(tube, z - back[k + 1] - 0.62f + k * 0.1f, deg[k + 1] + 5f, off), d = Veh.On(tube, z - back[k] - 0.66f + k * 0.08f, deg[k] + (k == 0 ? -2f : 1f), off);
                a.x *= x; b.x *= x; c.x *= x; d.x *= x;
                v.Pane(a, b, c, d, new Vector3(x * k * 0.6f, 0.5f, 0.8f), broken && k != 1, seed + k);
            }
        }

        /// <summary>찢어진 단면: 속이 어둡고 둘레에 들쭉날쭉한 껍데기와 갈빗대가 남는다.</summary>
        static void Torn(Veh v, float y, float z, float r, float dir, Color c, int seed)
        {
            v.Eye(0, y, z - dir * 0.55f, r * 0.97f, dir, Veh.Gloom, Veh.Gloom, 16);
            const int N = 16;
            for (int k = 0; k < N; k++)
            {
                float a0 = k * 360f / N * Mathf.Deg2Rad, a1 = (k + 1) * 360f / N * Mathf.Deg2Rad, am = (a0 + a1) * 0.5f, l = 0.15f + (k * 7 + seed * 5) % 9 * 0.1f, bend = ((k * 5 + seed) % 5 - 2) * 0.07f;
                Vector3 a = At(a0, r, z), b = At(a1, r, z), t = At(am, r + bend, z + dir * l), o = At(am, 1f, 0f) - new Vector3(0, y, 0);
                var col = k % 3 == 0 ? c * 0.55f : c * 0.8f;
                v.Q(a, b, t, t, o, s_Burnt * 1.5f, col); v.Q(a, b, t, t, -o, s_Burnt, s_Burnt * 1.6f);
            }
            for (int k = 0; k < 6; k++) { float a = (k * 60f + seed * 20f) * Mathf.Deg2Rad; v.Bar(At(a, r * 0.93f, z - dir * 0.5f), At(a, r * 0.92f, z + dir * (0.2f + (k * 3 + seed) % 4 * 0.14f)), 0.06f, s_Burnt * 2.2f); }

            Vector3 At(float a, float q, float zz) => new Vector3(Mathf.Cos(a) * q, y + Mathf.Sin(a) * q, zz);
        }

        static void ShapePlaneWreck(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color white = Rgb(0.72f, 0.73f, 0.71f), line = Rgb(0.6f, 0.26f, 0.2f);
            var coat = new Coat(white, 0.36f, n + 210, 0.06f, 0f);
            bool nose = n % 2 == 0;
            var tube = new[] { new Hoop(5.46f, 1.2f, 0.2f), new Hoop(5.2f, 1.24f, 0.66f), new Hoop(4.6f, 1.34f, 1.14f), new Hoop(3.7f, 1.42f, 1.48f), new Hoop(2.6f, 1.45f, 1.6f), new Hoop(0.8f, 1.45f, 1.6f), new Hoop(-0.8f, 1.47f, 1.57f, 1.6f), new Hoop(-2.4f, 1.43f, 1.62f, 1.55f), new Hoop(-4.7f, 1.45f, 1.6f) };
            if (nose) v.Tube(coat, 18, true, false, 0f, tube);
            else { v.Tube(coat, 18, false, false, 0f, new Hoop(3.5f, 1.45f, 1.6f), new Hoop(2f, 1.45f, 1.6f), new Hoop(0.8f, 1.42f, 1.62f, 1.54f), new Hoop(-0.8f, 1.45f, 1.6f), new Hoop(-2.4f, 1.47f, 1.56f, 1.6f), new Hoop(-4.7f, 1.45f, 1.6f)); Torn(v, 1.45f, 3.5f, 1.6f, 1f, white, n + 2); }
            Torn(v, 1.45f, -4.7f, 1.6f, -1f, white, n);
            if (nose)
            {
                foreach (float x in s_Sides) Cockpit(v, tube, x, 4.8f, x > 0f || n == 2, n, 0.1f);
            }
            foreach (float x in s_Sides)
            {
                for (int k = 0; k < 9; k++) v.Pane(new Vector3(x * 1.612f, 1.7f, 2.2f - k * 0.74f), new Vector3(x * 1.612f, 1.7f, 2.5f - k * 0.74f), new Vector3(x * 1.55f, 2.06f, 2.5f - k * 0.74f), new Vector3(x * 1.55f, 2.06f, 2.2f - k * 0.74f), Vector3.right * x, (k + n) % 3 == 0, k);
                v.Fx(x * 1.628f, 1.36f, -0.9f, 0.28f, 7.2f, line, line, 0.06f);
                // 그을린 자리와 벗겨진 껍데기 밑의 갈빗대
                float z = x * 1.1f - 1.2f;
                v.Q(new Vector3(x * 1.55f, 2.02f, z - 0.7f), new Vector3(x * 1.55f, 2.02f, z + 0.6f), new Vector3(x * 1.02f, 2.74f, z + 0.5f), new Vector3(x * 1.06f, 2.7f, z - 0.5f), new Vector3(x, 0.8f, 0), Veh.Gloom, s_Burnt);
                for (int k = 0; k < 3; k++) v.Bar(new Vector3(x * 1.56f, 2.02f, z - 0.45f + k * 0.42f), new Vector3(x * 1.06f, 2.73f, z - 0.42f + k * 0.4f), 0.06f, white * 0.7f);
            }
            var wc = new Coat(s_WingGrey, 0.3f, n + 212, 0.06f, 0f);
            v.Foil(new Vector3(1.2f, 0.72f, -0.9f), new Vector3(3.7f, 0.18f, -1.7f), 3f, 2.1f, 0.3f, 0.2f, Vector3.up, wc); for (int k = 0; k < 4; k++) v.B(3.72f + k % 2 * 0.16f, 0.2f, -2.4f + k * 0.5f, 0.4f, 0.06f, 0.12f, s_Burnt * 1.8f, Surf.Metal, 0, k * 17f - 20f, k * 9f);
            v.B(-1.9f, 0.3f, 1.5f, 1.2f, 0.08f, 1.8f, s_Burnt * 1.3f, Surf.Metal, 12, -30, 20); v.B(-2f, 0.1f, -2.6f, 0.9f, 0.05f, 0.7f, white * 0.8f, Surf.Metal, 6, 24, -8); v.B(0.3f, 0.06f, -5.9f, 0.7f, 0.05f, 0.5f, white * 0.75f, Surf.Metal, 9, 50, 4);
            // 쏟아져 나온 좌석 둘
            foreach (float x in new[] { -0.55f, 0.45f }) { v.B(x, 0.3f, -5.3f - x * 0.2f, 0.5f, 0.14f, 0.5f, Rgb(0.26f, 0.34f, 0.46f), Surf.Metal, 0, x * 30f, 12f); v.B(x, 0.62f, -5.06f - x * 0.2f, 0.5f, 0.6f, 0.12f, Rgb(0.26f, 0.34f, 0.46f), Surf.Metal, 14f, x * 30f, 12f); }
        }

        static void ShapePlaneTail(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color white = Rgb(0.72f, 0.73f, 0.71f), line = Rgb(0.6f, 0.26f, 0.2f);
            Coat coat = new Coat(white, 0.34f, n + 220, 0.06f, 0f), lc = new Coat(line, 0.34f, n + 221, 0.06f, 0f), wc = new Coat(s_WingGrey, 0.3f, n + 222, 0.06f, 0f);
            v.Tube(coat, 18, false, true, 0f, new Hoop(2.6f, 1.26f, 1.48f), new Hoop(1f, 1.36f, 1.34f), new Hoop(-0.6f, 1.52f, 1.06f), new Hoop(-2f, 1.68f, 0.68f), new Hoop(-2.9f, 1.78f, 0.34f), new Hoop(-3.1f, 1.8f, 0.16f));
            Torn(v, 1.26f, 2.6f, 1.48f, 1f, white, n + 1);
            v.Foil(new Vector3(0, 2.3f, -1f), new Vector3(0.28f, 5.2f, -2.5f), 3f, 1.5f, 0.3f, 0.18f, Vector3.right, lc); v.Foil(new Vector3(0.17f, 3.9f, -1.85f), new Vector3(0.23f, 4.5f, -2.15f), 2.24f, 1.92f, 0.262f, 0.24f, Vector3.right, coat);
            v.Foil(new Vector3(0.3f, 1.95f, -1.9f), new Vector3(3f, 2.2f, -2.7f), 1.7f, 0.9f, 0.18f, 0.1f, Vector3.up, wc);
            v.Foil(new Vector3(-0.3f, 1.8f, -1.9f), new Vector3(-1.4f, 1.15f, -2.2f), 1.7f, 1.2f, 0.18f, 0.12f, Vector3.up, wc); v.Foil(new Vector3(-1.45f, 1.1f, -2.25f), new Vector3(-2.2f, 0.25f, -2.6f), 1.2f, 0.9f, 0.12f, 0.1f, Vector3.up, wc);
            foreach (float x in s_Sides) v.Q(new Vector3(x * 1.3f, 1.12f, -0.1f), new Vector3(x * 1.49f, 1.08f, 2.5f), new Vector3(x * 1.49f, 1.36f, 2.5f), new Vector3(x * 1.3f, 1.4f, -0.1f), Vector3.right * x, line, line, 0.06f);
        }

        static void ShapeSmallPlane(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color body = Of4(n, Rgb(0.76f, 0.75f, 0.7f), Rgb(0.68f, 0.3f, 0.24f), Rgb(0.72f, 0.58f, 0.28f), Rgb(0.42f, 0.52f, 0.56f)), line = Of4(n, Rgb(0.6f, 0.22f, 0.18f), s_China, Rgb(0.2f, 0.24f, 0.3f), s_China), iron = s_Iron;
            Coat coat = new Coat(body, 0.1f + n * 0.06f, n + 230, 0.05f, 0f), lc = new Coat(line, 0.1f, n + 231, 0.05f, 0f);
            v.Tube(coat, 12, false, true, 0f, new Hoop(2.78f, 1.1f, 0.3f, 0.3f), new Hoop(2.5f, 1.12f, 0.47f, 0.42f), new Hoop(1.7f, 1.14f, 0.56f, 0.5f), new Hoop(0.6f, 1.16f, 0.57f, 0.54f), new Hoop(-0.5f, 1.22f, 0.48f, 0.46f), new Hoop(-1.8f, 1.32f, 0.29f, 0.28f), new Hoop(-3.2f, 1.42f, 0.11f, 0.14f));
            v.Tube(lc, 12, false, false, 0f, new Hoop(2.79f, 1.1f, 0.305f), new Hoop(2.46f, 1.12f, 0.482f, 0.432f)); v.Eye(0, 1.1f, 2.77f, 0.3f, 1f, Veh.Dark, Veh.Gloom, 12);
            // 코끝과 바람개비 두 장
            v.C(0, 1.12f, 2.96f, 0.36f, 0.15f, 0.03f, line, Surf.Metal, 90, 0, 10);
            float turn = n * 37f + 12f;
            foreach (float s in s_Sides) { var d = Quaternion.Euler(0, 0, turn) * new Vector3(0, s * 0.56f, 0); v.B(d.x, 1.12f + d.y, 2.92f, 0.14f, 0.86f, 0.035f, Rgb(0.16f, 0.14f, 0.13f), Surf.Metal, 0, s * 16f, turn); var e = d * 1.66f; v.B(e.x, 1.12f + e.y, 2.92f, 0.13f, 0.1f, 0.037f, Rgb(0.78f, 0.6f, 0.2f), Surf.Metal, 0, s * 16f, turn); }
            // 객실: 앞 유리와 옆 창
            var k = new Cabin(1.52f, 0.52f, -0.42f, 1.72f, 2.06f, 0.47f, 0f, 1.16f);
            v.Stack(coat, true, new Tier(1.52f, 0.52f, -0.42f, 1.72f, 0.08f), new Tier(2.06f, 0.47f, 0f, 1.16f, 0.08f));
            v.Pane(k, 0, 0.05f, 0.95f, 0.3f, 0.96f, n == 3, 2); v.Pane(k, 1, 0.1f, 0.9f, 0.35f, 0.9f); foreach (int s in new[] { 2, 3 }) { v.Pane(k, s, 0.06f, 0.44f, 0.08f, 0.9f); v.Pane(k, s, 0.5f, 0.94f, 0.08f, 0.9f); }
            foreach (float x in s_Sides)
            {
                // 높은 날개: 끝이 좁고 뒷전에 이음매가 있다. 버팀대 둘
                v.Foil(new Vector3(0, 2.12f, 0.75f), new Vector3(x * 3f, 2.16f, 0.75f), 1.4f, 1.36f, 0.2f, 0.18f, Vector3.up, coat); v.Foil(new Vector3(x * 3f, 2.16f, 0.75f), new Vector3(x * 4.9f, 2.2f, 0.68f), 1.36f, 1f, 0.18f, 0.09f, Vector3.up, coat);
                v.Foil(new Vector3(x * 4.3f, 2.188f, 0.7f), new Vector3(x * 4.7f, 2.198f, 0.69f), 1.14f, 1.07f, 0.135f, 0.12f, Vector3.up, lc); v.Fy(x * 3f, 2.262f, 0.32f, 2.4f, 0.03f, body * 0.5f); v.Fy(x * 1.8f, 2.258f, 0.16f, 0.03f, 0.36f, body * 0.5f);
                v.Bar(new Vector3(x * 0.54f, 0.95f, 0.95f), new Vector3(x * 2.3f, 2.06f, 0.95f), 0.05f, iron, Surf.Metal, 0.1f); v.Bar(new Vector3(x * 0.54f, 0.95f, 0.8f), new Vector3(x * 2.2f, 2.06f, 0.45f), 0.04f, iron);
                v.Q(new Vector3(x * 0.3f, 1.3f, -1.8f), new Vector3(x * 0.586f, 1.1f, 1.4f), new Vector3(x * 0.58f, 1.28f, 1.4f), new Vector3(x * 0.29f, 1.4f, -1.8f), Vector3.right * x, line, line, 0.05f);
                // 다리와 물방울 꼴 바퀴 덮개
                v.Bar(new Vector3(x * 0.42f, 0.78f, 1.1f), new Vector3(x * 0.74f, 0.28f, 1.1f), 0.06f, iron, Surf.Metal, 0.1f); v.Wheel(x * 0.8f, 0.26f, 1.1f, 0.26f, 0.16f, true, n == 2 && x > 0f, null, 12);
                if (n % 2 == 0) v.Tube(lc, 8, true, true, x * 0.73f, new Hoop(1.48f, 0.32f, 0.04f), new Hoop(1.3f, 0.36f, 0.11f, 0.14f), new Hoop(1f, 0.38f, 0.11f, 0.15f), new Hoop(0.6f, 0.38f, 0.03f, 0.04f));
                v.Foil(new Vector3(0, 1.45f, -2.95f), new Vector3(x * 1.35f, 1.47f, -3.05f), 0.86f, 0.56f, 0.1f, 0.05f, Vector3.up, coat);
            }
            v.Foil(new Vector3(0, 1.45f, -2.85f), new Vector3(0, 2.5f, -3.15f), 0.95f, 0.5f, 0.1f, 0.06f, Vector3.right, lc);
            v.Wheel(0.07f, 0.13f, -2.95f, 0.13f, 0.1f, false, false, null, 8); v.Dial(-0.05f, 0.13f, -2.95f, 0.12f, Veh.Rim, Rubber, 8); v.Bar(new Vector3(0, 1.3f, -2.8f), new Vector3(0, 0.2f, -2.95f), 0.05f, iron);
            v.Bar(new Vector3(0, 2.24f, 0.3f), new Vector3(0, 2.55f, 0.1f), 0.015f, Veh.Dark);
        }

        static void ShapeHelicopter(Mold m)
        {
            var v = new Veh(m);
            int n = m.V;
            Color body = Of4(n, Rgb(0.34f, 0.4f, 0.32f), Rgb(0.68f, 0.34f, 0.22f), Rgb(0.34f, 0.4f, 0.32f), Rgb(0.4f, 0.44f, 0.48f)), iron = s_Iron, blade = Rgb(0.16f, 0.16f, 0.17f), pale = n == 1 ? s_China : body * 1.5f;
            var coat = new Coat(body, 0.12f + n * 0.06f, n + 240, 0.06f, 0.2f);
            v.Tube(coat, 16, true, true, 0f, new Hoop(3.42f, 1.06f, 0.2f, 0.14f), new Hoop(3.26f, 1.1f, 0.48f, 0.34f), new Hoop(2.86f, 1.18f, 0.78f, 0.56f), new Hoop(2.3f, 1.32f, 0.95f, 0.78f), new Hoop(1.6f, 1.42f, 1f, 0.9f), new Hoop(0.4f, 1.45f, 1f, 0.92f), new Hoop(-0.5f, 1.5f, 0.86f, 0.82f), new Hoop(-1.2f, 1.62f, 0.55f, 0.56f), new Hoop(-1.9f, 1.74f, 0.32f, 0.33f), new Hoop(-3.3f, 1.84f, 0.2f, 0.21f), new Hoop(-4.6f, 1.94f, 0.12f, 0.13f));
            // 앞 유리: 가운데 기둥으로 나뉜 넓은 창과 발밑 창
            foreach (float x in s_Sides)
            {
                v.Pane(new Vector3(x * 0.06f, 1.72f, 3.04f), new Vector3(x * 0.7f, 1.58f, 2.82f), new Vector3(x * 0.72f, 2.12f, 2.1f), new Vector3(x * 0.06f, 2.26f, 2.24f), new Vector3(0, 0.6f, 1f), n == 2 && x < 0f, 1);
                v.Pane(new Vector3(x * 0.78f, 1.54f, 2.72f), new Vector3(x * 1f, 1.5f, 1.9f), new Vector3(x * 0.86f, 2.06f, 1.72f), new Vector3(x * 0.78f, 2.08f, 2.06f), new Vector3(x, 0.4f, 0.5f));
                v.Pane(new Vector3(x * 0.18f, 0.86f, 3.3f), new Vector3(x * 0.52f, 0.9f, 3.12f), new Vector3(x * 0.56f, 1.24f, 3.22f), new Vector3(x * 0.16f, 1.26f, 3.42f), new Vector3(x * 0.3f, -0.2f, 1f));
                // 옆문: 한 갈래는 밀려 있어 안이 보인다
                bool open = n % 2 == 0 && x > 0f;
                v.Q(new Vector3(x * 0.985f, 0.92f, -0.15f), new Vector3(x * 0.985f, 0.92f, 1.2f), new Vector3(x * 0.9f, 2.08f, 1.2f), new Vector3(x * 0.9f, 2.08f, -0.15f), Vector3.right * x, open ? Veh.Gloom : body * 0.72f, open ? Veh.Gloom : body * 0.85f, 0.05f);
                if (open) { v.B(x * 1f, 1.5f, -0.75f, 0.05f, 1.1f, 1.1f, body * 0.92f, Surf.Metal, 0, 0, x * 5f); v.B(x * 0.9f, 1.08f, 0.5f, 0.12f, 0.1f, 1.1f, Rgb(0.42f, 0.36f, 0.26f), Surf.Metal); }
                float dz = open ? -0.75f : 0.55f; v.Q(new Vector3(x * 1.035f, 1.5f, dz - 0.42f), new Vector3(x * 1.035f, 1.5f, dz + 0.42f), new Vector3(x * 0.99f, 1.95f, dz + 0.38f), new Vector3(x * 0.99f, 1.95f, dz - 0.38f), Vector3.right * x, Veh.GlassLow, Veh.GlassHigh);
                v.B(x * 1.03f, 0.86f, 0.2f, 0.04f, 0.04f, 2.6f, iron);
                // 썰매 다리
                v.C(x * 0.96f, 0.1f, 0.85f, 3.5f, 0.05f, 0.05f, iron, Surf.Metal, 90, 0, 8, null, true); v.Bar(new Vector3(x * 0.96f, 0.1f, 2.58f), new Vector3(x * 0.96f, 0.32f, 2.86f), 0.07f, iron); foreach (float z in new[] { 0f, 1.7f }) v.Bar(new Vector3(x * 0.96f, 0.1f, z), new Vector3(x * 0.5f, 0.78f, z), 0.07f, iron); v.B(x * 1f, 0.42f, 1.2f, 0.16f, 0.03f, 0.9f, iron);
                v.Fx(x * 0.33f, 1.76f, -2.1f, 0.12f, 0.5f, pale); v.Eye(x * 0.3f, 0.78f, 2.96f, 0.01f, 1f, Veh.Lamp, Veh.Lamp, 6);
                v.Foil(new Vector3(x * 0.1f, 1.88f, -3.7f), new Vector3(x * 0.82f, 1.88f, -3.8f), 0.6f, 0.4f, 0.07f, 0.04f, Vector3.up, coat);
            }
            // 기관 덮개, 배기구, 돌개 기둥과 처진 날개 넷
            v.Stack(coat, true, new Tier(2.1f, 0.56f, -1.2f, 1.2f, 0.2f), new Tier(2.52f, 0.46f, -0.9f, 1f, 0.2f), new Tier(2.6f, 0.34f, -0.7f, 0.8f, 0.2f));
            foreach (float x in s_Sides) { v.C(x * 0.5f, 2.36f, -0.95f, 0.5f, 0.13f, 0.15f, iron, Surf.Metal, -70f, 0, 10, Veh.Gloom); v.Fx(x * 0.53f, 2.34f, 0.55f, 0.22f, 0.4f, Veh.Dark); }
            v.C(0, 2.78f, 0.4f, 0.42f, 0.1f, 0.08f, iron); v.C(0, 2.96f, 0.4f, 0.12f, 0.24f, 0.2f, iron * 1.2f, Surf.Metal, 0, 0, 10);
            float turn = n * 23f + 15f;
            for (int k = 0; k < 4; k++)
            {
                var r = Quaternion.Euler(0, turn + k * 90f, 0); var o = new Vector3(0, 2.96f, 0.4f);
                v.Bar(o + r * new Vector3(0, 0, 0.1f), o + r * new Vector3(0, 0.02f, 0.8f), 0.07f, iron); v.Bar(o + r * new Vector3(0, 0.02f, 0.75f), o + r * new Vector3(0, -0.02f, 2.8f), 0.04f, blade, Surf.Metal, 0.28f); v.Bar(o + r * new Vector3(0, -0.02f, 2.78f), o + r * new Vector3(0, -0.22f, 4.5f), 0.035f, blade, Surf.Metal, 0.27f); v.Bar(o + r * new Vector3(0, -0.22f, 4.48f), o + r * new Vector3(0, -0.27f, 4.8f), 0.035f, Rgb(0.76f, 0.6f, 0.2f), Surf.Metal, 0.27f);
            }
            v.Foil(new Vector3(0, 1.95f, -4.3f), new Vector3(0, 3f, -4.85f), 0.9f, 0.5f, 0.12f, 0.07f, Vector3.right, coat); v.Foil(new Vector3(0, 1.9f, -4.4f), new Vector3(0, 1.3f, -4.65f), 0.6f, 0.35f, 0.1f, 0.05f, Vector3.right, coat);
            v.C(0.16f, 2.3f, -4.55f, 0.16f, 0.07f, 0.07f, iron, Surf.Metal, 0, 90, 8, null, true); for (int k = 0; k < 2; k++) v.B(0.22f, 2.3f, -4.55f, 0.025f, 1.24f, 0.11f, blade, Surf.Metal, k * 90f + 20f);
        }

        // ── 배 ──

        /// <summary>속이 빈 배 몸통. 앞(+z)에서 뒤로: 앞뒤 자리, 반 너비, 뱃전 높이, 밑의 높이. floor 는 안바닥 높이.</summary>
        static void BoatHull(Veh v, Vector4[] l, float floor, float wall, in Coat skin, Color inside, Color stripe)
        {
            const int Cols = 15;
            int rows = l.Length;
            var p = new Vector3[rows * Cols]; var q = new Color[rows * Cols];
            Color ic = SurfMesh.Tone(inside, 0.3f), ib = SurfMesh.Tone(inside * 0.72f, 0.3f), sc = SurfMesh.Tone(stripe, 0.15f);
            for (int r = 0; r < rows; r++)
            {
                float z = l[r].x, w = l[r].y, top = l[r].z, keel = l[r].w, turn = Mathf.Lerp(keel, top, 0.34f), fy = Mathf.Min(top - 0.05f, Mathf.Max(floor, keel + 0.06f)), iw = Mathf.Max(0.01f, w - wall);
                Set(r, 0, 0.02f * w, keel, skin.At(0, keel, z)); Set(r, 1, w * 0.78f, turn, skin.At(w, turn, z)); Set(r, 2, w * 0.97f, top - 0.14f, skin.At(w, top, z)); Set(r, 3, w, top - 0.06f, sc); Set(r, 4, w + 0.03f, top, sc);
                Set(r, 5, iw, top, ic); Set(r, 6, iw * 0.9f, fy, ib); Set(r, 7, 0f, fy, ib);
            }
            v.Sheet(p, q, rows, Cols, false, true, 0.8f);
            // 뒤판 (뱃고물)
            int b = (rows - 1) * Cols;
            for (int k = 0; k < 4; k++) v.Q(p[b + k], p[b + 14 - k], p[b + 13 - k], p[b + k + 1], Vector3.back, skin.Base.a > 0f ? stripe * 0.8f : stripe, stripe * 0.9f, 0.1f);
            float bz = l[rows - 1].x, bw = l[rows - 1].y, bt = l[rows - 1].z;
            v.Fz(0, (bt + floor) * 0.5f, bz + 0.05f, bw * 1.84f, bt - floor + 0.04f, 1f, inside * 0.9f, inside, 0.2f); v.B(0, bt, bz + 0.03f, bw * 2f, 0.05f, 0.1f, stripe);

            void Set(int r, int k, float x, float y, Color c) { int i = r * Cols; p[i + k] = new Vector3(x, y, l[r].x); q[i + k] = c; if (k < 7) { p[i + 14 - k] = new Vector3(-x, y, l[r].x); q[i + 14 - k] = c; } }
        }

        static void Motor(Veh v, float y, float z, Color c)
        {
            v.Stack(new Coat(c, 0.15f, 4), true, new Tier(y, 0.13f, z - 0.34f, z + 0.1f, 0.06f), new Tier(y + 0.24f, 0.15f, z - 0.36f, z + 0.08f, 0.07f), new Tier(y + 0.32f, 0.1f, z - 0.3f, z, 0.06f));
            v.B(0, y - 0.3f, z - 0.16f, 0.1f, 0.66f, 0.16f, Veh.Dark * 2f); v.C(0, y - 0.58f, z - 0.34f, 0.05f, 0.16f, 0.16f, Veh.Chrome, Surf.Metal, 90, 0, 8, null, true); v.Bar(new Vector3(0, y + 0.14f, z + 0.06f), new Vector3(0.1f, y + 0.2f, z + 0.5f), 0.04f, Veh.Dark);
        }

        /// <summary>나룻배: 노 젓는 나무배, 발동기 단 배, 그물 실은 고깃배, 덮개 씌운 배. 막는 상자는 부르는 쪽이 둔다.</summary>
        void BuildBoat(Fr f)
        {
            var hull = PickD(s_BoatPaints);
            if (!Surfaces.Available) { m_Kit.Box(f.W(0, 0.4f, -0.2f), new Vector3(2.1f, 0.75f, 5.2f), f.R, hull, Surf.Wood); return; }
            var v = new Veh(m_Kit, f.P, f.R);
            var d = new Dice(f.P);
            int type = d.I(4);
            Color wood = s_Timber, plank = s_Timber * 1.25f, trim = Color.Lerp(hull, s_China, 0.55f);
            var coat = new Coat(hull, type == 0 ? 0.3f : d.R(0.1f, 0.35f), d.I(999), 0.1f);
            var inside = type == 0 || type == 2 ? wood * 1.05f : Rgb(0.56f, 0.57f, 0.53f);
            BoatHull(v, s_BoatLines, 0.2f, 0.09f, coat, inside, type == 0 ? wood * 0.8f : trim);
            // 갈빗대와 걸상
            if (type != 1) for (int k = 0; k < 4; k++) v.B(0, 0.23f, -2f + k * 1.1f, 1.5f, 0.05f, 0.07f, wood * 0.75f, Surf.Wood);
            foreach (float z in type == 2 ? new[] { 1.3f } : new[] { -1.7f, 0.2f, 1.6f }) v.B(0, 0.52f, z, z > 1f ? 1.5f : 1.84f, 0.06f, 0.36f, type == 1 ? trim : plank, Surf.Wood, 0, 0, 0, 0.5f);
            v.C(0, 0.92f, 2.5f, 0.14f, 0.045f, 0.045f, Veh.Chrome, Surf.Metal, 0, 0, 6);
            switch (type)
            {
                case 0:   // 노 둘과 노걸이, 밧줄 타래
                    foreach (float x in s_Sides) { v.C(x * 1.04f, 0.86f, -0.5f, 0.14f, 0.03f, 0.03f, Veh.Dark, Surf.Metal, 0, 0, 6); var a = new Vector3(x * 0.45f, 0.62f, -1.9f); var b = new Vector3(x * 0.62f, 0.68f, 1.2f); v.Bar(a, b, 0.05f, plank, Surf.Wood); v.Bar(b, b + (b - a) * 0.2f, 0.03f, plank * 1.1f, Surf.Wood, 0.17f); }
                    v.C(0, 0.27f, -2.3f, 0.1f, 0.26f, 0.24f, Rgb(0.66f, 0.58f, 0.42f), Surf.Plaster, 0, 0, 10, Rgb(0.4f, 0.34f, 0.25f));
                    break;
                case 1:   // 바람막이와 조종대, 발동기
                    v.B(0, 0.56f, 0.75f, 1f, 0.72f, 0.4f, trim); v.Q(new Vector3(-0.62f, 0.92f, 1f), new Vector3(0.62f, 0.92f, 1f), new Vector3(0.52f, 1.2f, 0.74f), new Vector3(-0.52f, 1.2f, 0.74f), Vector3.forward, Veh.GlassLow * 1.6f, Veh.GlassHigh * 1.2f); v.Q(new Vector3(-0.62f, 0.92f, 0.99f), new Vector3(0.62f, 0.92f, 0.99f), new Vector3(0.52f, 1.2f, 0.73f), new Vector3(-0.52f, 1.2f, 0.73f), Vector3.back, Veh.GlassLow * 1.6f, Veh.GlassHigh * 1.2f);
                    v.C(0, 0.9f, 0.48f, 0.03f, 0.17f, 0.17f, Veh.Dark, Surf.Metal, -55f, 0, 10, Veh.Dark * 2f, true); v.Stack(coat, true, new Tier(0.76f, 0.5f, 1.3f, 2.3f, 0.2f), new Tier(0.84f, 0.4f, 1.4f, 2.1f, 0.2f));
                    Motor(v, 0.78f, -2.78f, Rgb(0.28f, 0.34f, 0.4f));
                    break;
                case 2:   // 그물 더미, 고기 상자, 뜰 것
                    v.S(-0.2f, 0.36f, -1.5f, 1.3f, 0.56f, 1.2f, Rgb(0.3f, 0.42f, 0.38f), Surf.Leaf, 0.16f, false, 5 + d.I(9)); for (int k = 0; k < 6; k++) v.S(-0.7f + k * 0.2f, 0.58f + k % 2 * 0.06f, -1.8f + k % 3 * 0.3f, 0.13f, 0.13f, 0.13f, Rgb(0.78f, 0.42f, 0.18f), Surf.Plaster);
                    for (int k = 0; k < 3; k++) { float y = 0.38f + k / 2 * 0.28f, z = -0.1f + k % 2 * 0.62f; v.B(0.35f - k * 0.1f, y, z, 0.74f, 0.26f, 0.5f, k == 1 ? Rgb(0.3f, 0.46f, 0.52f) : plank, Surf.Wood, 0, k * 7f - 5f); v.Fy(0.35f - k * 0.1f, y + 0.132f, z, 0.62f, 0.38f, Veh.Gloom * 2f); }
                    Motor(v, 0.78f, -2.78f, Rgb(0.2f, 0.21f, 0.22f));
                    break;
                default:   // 천 덮개
                {
                    Color cloth = Of4(d.I(3), Rgb(0.38f, 0.44f, 0.36f), Rgb(0.4f, 0.46f, 0.5f), Rgb(0.54f, 0.47f, 0.35f));
                    var p = new Vector3[35]; var q = new Color[35]; float[] tz = { 2.3f, 1.5f, 0.6f, -0.3f, -1.2f, -2f, -2.72f }, tw = { 0.45f, 0.86f, 1.04f, 1.09f, 1.09f, 1.07f, 1.04f };
                    for (int r = 0; r < 7; r++) for (int k = 0; k < 5; k++) { float e = (k - 2) * 0.5f, sag = r % 2 == 0 ? 0f : 0.09f; p[r * 5 + k] = new Vector3(-e * 1.02f * tw[r], (k == 0 || k == 4 ? 0.7f : k == 2 ? 1.1f - sag : 0.98f - sag) + (r == 0 ? 0.02f : 0f), tz[r]); q[r * 5 + k] = SurfMesh.Tone(cloth * (r % 2 == 0 ? 1f : 0.84f), 0.5f); }
                    v.Sheet(p, q, 7, 5, false, true, 0.6f, Surf.Plaster); foreach (float z in new[] { 1.5f, -0.3f, -2f }) v.B2(1.09f, 0.62f, z, 0.02f, 0.2f, 0.03f, Rgb(0.66f, 0.58f, 0.42f), Surf.Plaster);
                    break;
                }
            }
        }

        static readonly Color[] s_BoatPaints = { new Color(0.35f, 0.48f, 0.52f), new Color(0.6f, 0.36f, 0.26f), new Color(0.7f, 0.68f, 0.6f) };
        static readonly Vector4[] s_BoatLines = { new Vector4(2.95f, 0.03f, 0.96f, 0.5f), new Vector4(2.75f, 0.24f, 0.92f, 0.28f), new Vector4(2.3f, 0.56f, 0.87f, 0.14f), new Vector4(1.6f, 0.86f, 0.82f, 0.07f), new Vector4(0.6f, 1.03f, 0.79f, 0.04f), new Vector4(-0.6f, 1.07f, 0.78f, 0.04f), new Vector4(-1.9f, 1.06f, 0.78f, 0.05f), new Vector4(-2.82f, 1.02f, 0.79f, 0.08f) };

        static void ShapeAirboat(Mold m)
        {
            // 뒤에 큰 바람개비를 단 납작배
            var v = new Veh(m);
            int n = m.V;
            Color c = Of4(n, Rgb(0.62f, 0.24f, 0.2f), Rgb(0.24f, 0.42f, 0.52f), Rgb(0.7f, 0.58f, 0.26f), Rgb(0.32f, 0.46f, 0.34f)), pipe = Rgb(0.6f, 0.58f, 0.5f), seat = Rgb(0.3f, 0.22f, 0.17f), dark = Rgb(0.2f, 0.2f, 0.21f);
            BoatHull(v, new[] { new Vector4(2.3f, 0.86f, 0.62f, 0.5f), new Vector4(2.1f, 0.98f, 0.58f, 0.3f), new Vector4(1.7f, 1.06f, 0.54f, 0.13f), new Vector4(1f, 1.1f, 0.51f, 0.06f), new Vector4(-1f, 1.1f, 0.5f, 0.06f), new Vector4(-2.05f, 1.08f, 0.5f, 0.07f) }, 0.3f, 0.1f, new Coat(c, 0.15f + n * 0.08f, n + 250), Rgb(0.44f, 0.45f, 0.43f), c * 0.75f);
            v.Q(new Vector3(-0.85f, 0.5f, 2.31f), new Vector3(0.85f, 0.5f, 2.31f), new Vector3(0.88f, 0.62f, 2.32f), new Vector3(-0.88f, 0.62f, 2.32f), Vector3.forward, c, c);
            // 높은 걸상과 발판, 조종 막대
            foreach (float x in s_Sides) { v.Bar(new Vector3(x * 0.5f, 0.3f, 0.4f), new Vector3(x * 0.36f, 1.16f, 0.24f), 0.05f, dark); v.Bar(new Vector3(x * 0.5f, 0.3f, -0.5f), new Vector3(x * 0.36f, 1.16f, -0.24f), 0.05f, dark); }
            v.B(0, 1.22f, 0, 0.92f, 0.12f, 0.58f, seat, Surf.Metal); v.B(0, 1.53f, -0.3f, 0.92f, 0.52f, 0.1f, seat, Surf.Metal, -8f); v.B(0, 0.7f, 0.46f, 0.9f, 0.04f, 0.22f, dark); v.Bar(new Vector3(0.52f, 1f, 0.1f), new Vector3(0.52f, 1.6f, 0.34f), 0.035f, dark); v.C(0.52f, 1.62f, 0.35f, 0.1f, 0.04f, 0.04f, Veh.Tail, Surf.Metal);
            // 발동기: 원통 넷이 누운 덩어리
            v.B(0, 1.06f, -1.1f, 0.34f, 0.36f, 0.66f, dark * 1.6f); foreach (float x in s_Sides) foreach (float z in new[] { -1.28f, -0.96f }) { v.C(x * 0.3f, 1.08f, z, 0.28f, 0.12f, 0.12f, Veh.Chrome * 0.8f, Surf.Metal, 0, 90, 8, null, true); v.C(x * 0.4f, 1.08f, z, 0.08f, 0.15f, 0.15f, dark, Surf.Metal, 0, 90, 8, null, true); }
            v.C(0, 1.34f, -1.1f, 0.2f, 0.16f, 0.16f, c * 0.8f, Surf.Metal, 0, 0, 10); foreach (float x in s_Sides) foreach (float z in new[] { -1.4f, -0.8f }) v.Bar(new Vector3(x * 0.45f, 0.3f, z), new Vector3(x * 0.16f, 0.95f, z), 0.05f, pipe);
            // 그물 우리: 앞뒤 테와 가로세로 살
            for (int r = 0; r < 2; r++)
            {
                float z = r == 0 ? -1.5f : -1.92f;
                for (int k = 0; k < 14; k++) { float a0 = k * 360f / 14f * Mathf.Deg2Rad, a1 = (k + 1) * 360f / 14f * Mathf.Deg2Rad; v.Bar(new Vector3(Mathf.Cos(a0) * 0.86f, 1.12f + Mathf.Sin(a0) * 0.84f, z), new Vector3(Mathf.Cos(a1) * 0.86f, 1.12f + Mathf.Sin(a1) * 0.84f, z), 0.045f, pipe); if (r == 0 && k % 2 == 0) v.Bar(new Vector3(Mathf.Cos(a0) * 0.86f, 1.12f + Mathf.Sin(a0) * 0.84f, -1.5f), new Vector3(Mathf.Cos(a0) * 0.86f, 1.12f + Mathf.Sin(a0) * 0.84f, -1.92f), 0.035f, pipe); }
            }
            for (int k = -2; k < 3; k++) { float e = k * 0.3f, h = Mathf.Sqrt(0.72f - e * e) * 2f; v.B(e, 1.12f, -1.49f, 0.018f, h, 0.018f, pipe * 0.9f); v.B(0, 1.12f + e, -1.49f, h, 0.018f, 0.018f, pipe * 0.9f); }
            float turn = 25f + n * 20f; foreach (float s in s_Sides) { var d = Quaternion.Euler(0, 0, turn) * new Vector3(s * 0.4f, 0, 0); v.B(d.x, 1.12f + d.y, -1.72f, 0.74f, 0.14f, 0.035f, Rgb(0.45f, 0.34f, 0.22f), Surf.Metal, s * 18f, 0, turn); } v.C(0, 1.12f, -1.74f, 0.14f, 0.1f, 0.06f, Veh.Chrome, Surf.Metal, -90, 0, 8);
            foreach (float x in s_Sides) { v.B(x * 0.4f, 1.1f, -2.16f, 0.035f, 1.16f, 0.36f, c * 0.95f, Surf.Metal, 0, n == 3 ? 12f : 0f); v.Bar(new Vector3(x * 0.4f, 0.5f, -2.02f), new Vector3(x * 0.4f, 1.75f, -2.02f), 0.035f, pipe); v.Bar(new Vector3(x * 0.84f, 0.4f, -1.8f), new Vector3(x * 0.84f, 1f, -1.8f), 0.045f, pipe); }
            v.B(0.6f, 0.44f, 1.1f, 0.3f, 0.28f, 0.42f, Rgb(0.6f, 0.2f, 0.15f)); if (n % 2 == 0) v.C(-0.55f, 0.35f, 1.2f, 0.1f, 0.24f, 0.22f, Rgb(0.66f, 0.58f, 0.42f), Surf.Metal, 0, 0, 10, Rgb(0.4f, 0.34f, 0.25f));
        }

        /// <summary>멈춰 선 화물선. 뱃머리는 동쪽(+x), 선교는 서쪽. 막는 상자와 갑판의 짐은 예전과 같은 자리와 차례다.</summary>
        void BuildShip(Transform root, Fr f)
        {
            var g = Group(root, f, "화물선");
            var hull = new Color(0.24f, 0.28f, 0.33f);
            var rust = new Color(0.5f, 0.26f, 0.18f);
            var white = new Color(0.78f, 0.77f, 0.71f);
            Block(g, new Vector3(-2.5f, 0.5f, 0), new Vector3(39f, 1f, 9.8f), rust, Surf.Metal);
            Block(g, new Vector3(-2.5f, 2.2f, 0), new Vector3(39f, 2.5f, 10f), hull, Surf.Metal);
            // 뱃머리: 모로 돌린 상자의 앞 모서리
            Block(g, new Vector3(17f, 0.5f, 0), new Vector3(6.7f, 1f, 6.7f), rust, Surf.Metal, Quaternion.Euler(0, 45, 0));
            Block(g, new Vector3(17f, 2.35f, 0), new Vector3(7f, 2.8f, 7f), hull, Surf.Metal, Quaternion.Euler(0, 45, 0));
            // 선교
            Block(g, new Vector3(-17f, 5f, 0), new Vector3(7f, 3f, 8f), white, Surf.Metal);
            Block(g, new Vector3(-16.6f, 7.4f, 0), new Vector3(5f, 1.9f, 9.4f), white, Surf.Metal);
            // 갑판의 짐
            for (int k = 0; k < 6; k++)
            {
                if (k == 3) continue;
                Cargo(new Vector3(-10.5f + k * 3.6f, 4.8f, -2.4f), PickD(s_PortCargo));
                if (DC(0.6f)) Cargo(new Vector3(-10.5f + k * 3.6f, 4.8f, 2.4f), PickD(s_PortCargo));
            }
            HangVehicle(g, VehKind.Ship, 0);

            void Cargo(Vector3 at, Color c)
            {
                Part(g, at, new Vector3(2.45f, 2.6f, 4.6f), c, Surf.Metal, true);
                if (!Surfaces.Available) return;
                // 모서리 쇠와 문 빗장
                foreach (float x in s_Sides)
                {
                    foreach (float z in s_Sides) Part(g, at + new Vector3(x * 1.19f, 0, z * 2.26f), new Vector3(0.14f, 2.64f, 0.14f), c * 0.78f, Surf.Metal, false);
                    Part(g, at + new Vector3(x * 1.19f, 1.27f, 0), new Vector3(0.12f, 0.12f, 4.6f), c * 0.78f, Surf.Metal, false); Part(g, at + new Vector3(x * 0.35f, 0, 2.32f), new Vector3(0.05f, 2.3f, 0.05f), c * 1.3f, Surf.Metal, false);
                }
            }
        }

        static void ShapeShip(Mold m)
        {
            // 배는 +x 로 길므로 앞(+z)을 +x 로 돌려 그린다. 그리는 좌표의 x 는 배의 -z 다
            var v = new Veh(m, Quaternion.Euler(0, 90, 0));
            Color hull = Rgb(0.24f, 0.28f, 0.33f), rust = Rgb(0.5f, 0.26f, 0.18f), white = Rgb(0.78f, 0.77f, 0.71f), deck = Rgb(0.42f, 0.33f, 0.28f), rail = white * 0.85f, dark = Veh.Dark;
            Coat hc = new Coat(hull, 0.42f, 260, 0.1f, 0f), rc = new Coat(rust, 0.35f, 261, 0.15f, 0f), wc = new Coat(white, 0.3f, 262, 0.08f, 0f), dc = new Coat(deck, 0.4f, 263, 0.3f, 0f);
            // 몸통: 뱃머리로 갈수록 좁고 높아진다
            float[] zs = { 21.95f, 21.5f, 20.6f, 19.4f, 18.2f, 17f, 13f, 9f, 5f, 1f, -3f, -7f, -11f, -15f, -19f, -21f, -22f }, half = { 0.04f, 0.5f, 1.4f, 2.6f, 3.8f, 4.95f, 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f, 4.9f, 4.6f };
            const int Cols = 17;
            var p = new Vector3[zs.Length * Cols]; var q = new Color[p.Length];
            for (int r = 0; r < zs.Length; r++)
            {
                float z = zs[r], w = half[r], lift = Mathf.Clamp01((z - 14f) / 8f) * 0.5f, low = Mathf.Max(0.02f, w * (z > 17f ? 0.86f : 0.97f)), d = 3.48f + lift * 0.6f;
                Set(r, 0, low * 0.96f, 0f, rc, 0); Set(r, 1, low, 1f, rc, 0); Set(r, 2, low, 1.02f, hc, 0); Set(r, 3, w, 2.3f, hc, 0); Set(r, 4, w, 3.5f + lift, hc, 0); Set(r, 5, w, 4f + lift, wc, 0); Set(r, 6, Mathf.Max(0f, w - 0.14f), 4f + lift, wc, 0); Set(r, 7, Mathf.Max(0f, w - 0.14f), d, dc, 0); Set(r, 8, 0f, d, dc, 0);
            }
            v.Sheet(p, q, zs.Length, Cols, false, true);
            int b = (zs.Length - 1) * Cols; for (int k = 0; k < 8; k++) { if (k == 5) continue; v.Q(p[b + k], p[b + 16 - k], p[b + 15 - k], p[b + k + 1], Vector3.back, k < 2 ? rust : hull, k < 2 ? rust : hull * 1.1f, 0.1f); }
            void Set(int r, int k, float x, float y, in Coat c, int _) { int i = r * Cols; p[i + k] = new Vector3(x, y, zs[r]); q[i + k] = c.At(x, y, zs[r]); if (k < 8) { p[i + 16 - k] = new Vector3(-x, y, zs[r]); q[i + 16 - k] = c.At(-x, y, zs[r]); } }

            foreach (float x in s_Sides)
            {
                // 물에 잠기는 금, 둥근 창, 닻과 닻줄 구멍, 이름 자리, 고무 바퀴 막이
                v.Fx(x * 5.02f, 1.12f, -2.5f, 0.1f, 38f, white * 0.9f);
                for (int k = 0; k < 9; k++) { v.Dial(x * 5.02f, 2.7f, -20f + k * 1.4f, 0.2f, Veh.GlassHigh, Veh.Chrome * 0.7f); v.Dial(x * 5.025f, 2.7f, -20f + k * 1.4f, 0.14f, Veh.GlassLow, Veh.GlassHigh); }
                for (int k = 0; k < 6; k++) { float z = -8f + k * 4.4f; v.C(x * 5.1f, 2.1f, z, 0.24f, 0.46f, 0.46f, Rubber * 1.5f, Surf.Metal, 0, 90, 14, null, true); v.Dial(x * 5.225f, 2.1f, z, 0.24f, Veh.Gloom, Veh.Gloom); v.B(x * 5.04f, 3.1f, z, 0.03f, 1.2f, 0.03f, Rgb(0.6f, 0.52f, 0.38f), Surf.Plaster); }
                for (int k = 0; k < 7; k++) v.Fx(x * 5.022f, 2.95f, 9.6f + k * 0.62f, 0.42f, 0.36f - k % 3 * 0.08f, white * 0.95f);
                var side = new Vector3(x * 0.72f, 0, 0.7f);
                v.S(x * 3.34f, 2.5f, 18.9f, 0.5f, 0.5f, 0.5f, dark); v.Bar(new Vector3(x * 3.5f, 2.5f, 19.05f), new Vector3(x * 3.5f, 1.5f, 19.05f), 0.16f, rust * 0.8f); v.Bar(new Vector3(x * 3.9f, 1.75f, 18.6f), new Vector3(x * 3.05f, 1.75f, 19.5f), 0.16f, rust * 0.8f);
                // 난간
                for (int k = 0; k < 19; k++) v.B(x * 4.93f, 4.28f, -11.5f + k * 1.5f, 0.05f, 0.6f, 0.05f, rail); v.B(x * 4.93f, 4.58f, 2f, 0.06f, 0.05f, 27.2f, rail); v.B(x * 4.93f, 4.3f, 2f, 0.04f, 0.035f, 27.2f, rail);
                // 구명배와 매단 팔
                v.Tube(new Coat(Rgb(0.78f, 0.42f, 0.18f), 0.14f, 7, 0.06f, 0f), 10, true, true, x * 4.5f, new Hoop(-17f, 6.95f, 0.1f), new Hoop(-17.3f, 6.95f, 0.4f, 0.34f), new Hoop(-18.4f, 6.92f, 0.52f, 0.42f), new Hoop(-19.5f, 6.95f, 0.4f, 0.34f), new Hoop(-19.8f, 6.95f, 0.1f));
                foreach (float z in new[] { -17.4f, -19.4f }) { v.Bar(new Vector3(x * 3.8f, 6.5f, z), new Vector3(x * 4.1f, 7.7f, z), 0.1f, white); v.Bar(new Vector3(x * 4.1f, 7.7f, z), new Vector3(x * 4.55f, 7.65f, z), 0.09f, white); v.B(x * 4.5f, 7.45f, z, 0.03f, 0.4f, 0.03f, dark); }
            }
            // 짐칸 둘레 턱과 뱃머리의 감개, 말뚝
            v.Stack(dc, true, new Tier(3.45f, 4.5f, 2.1f - 14f, 2.1f + 9.4f, 0.1f), new Tier(3.5f, 4.5f, 2.1f - 14f, 2.1f + 9.4f, 0.1f));
            foreach (float x in s_Sides) { v.C(x * 1.1f, 3.98f, 16.2f, 0.9f, 0.32f, 0.32f, dark * 2f, Surf.Metal, 0, 90, 12, null, true); foreach (float e in s_Sides) v.C(x * 1.1f + e * 0.45f, 3.98f, 16.2f, 0.06f, 0.46f, 0.46f, rust, Surf.Metal, 0, 90, 12, null, true); foreach (float z in new[] { 18.2f, 14.4f }) foreach (float e in new[] { -0.2f, 0.2f }) v.C(x * 2.6f, 3.95f, z + e, 0.6f, 0.13f, 0.15f, dark * 1.6f, Surf.Metal, 0, 0, 8); }
            v.B(0, 3.86f, 16.2f, 3.4f, 0.16f, 0.9f, dark * 2f); v.C(0, 3.9f, 18.9f, 0.24f, 0.5f, 0.5f, Rgb(0.6f, 0.52f, 0.38f), Surf.Plaster, 0, 0, 12, Rgb(0.4f, 0.34f, 0.25f));
            // 선교: 아래층, 위층, 앞으로 기운 창 줄, 날개 난간, 바깥 계단
            v.Stack(wc, true, new Tier(3.5f, 4f, -20.5f, -13.5f, 0.12f), new Tier(5f, 4f, -20.5f, -13.5f, 0.12f), new Tier(6.5f, 4f, -20.5f, -13.5f, 0.12f)); v.B(0, 6.52f, -16.9f, 8.6f, 0.1f, 7.5f, white * 0.8f); v.B(0, 5f, -13.44f, 7.9f, 0.08f, 0.1f, white * 0.7f);
            v.Stack(wc, true, new Tier(6.5f, 4.68f, -19.1f, -14.1f, 0.14f), new Tier(7.15f, 4.7f, -19.1f, -14.1f, 0.14f), new Tier(8.35f, 4.7f, -19.1f, -14.1f, 0.14f)); v.B(0, 8.4f, -16.6f, 9.7f, 0.12f, 5.3f, white * 0.85f);
            for (int k = 0; k < 9; k++) { float x = -4.1f + k * 1.02f; bool hit = k == 2 || k == 7; v.Pane(new Vector3(x - 0.43f, 7.25f, -14.085f), new Vector3(x + 0.43f, 7.25f, -14.085f), new Vector3(x + 0.43f, 8.05f, -14.085f), new Vector3(x - 0.43f, 8.05f, -14.085f), Vector3.forward, hit, k); }
            foreach (float x in s_Sides)
            {
                for (int k = 0; k < 4; k++) v.Pane(new Vector3(x * 4.712f, 7.25f, -18.6f + k * 1.1f), new Vector3(x * 4.712f, 7.25f, -17.75f + k * 1.1f), new Vector3(x * 4.712f, 8.05f, -17.75f + k * 1.1f), new Vector3(x * 4.712f, 8.05f, -18.6f + k * 1.1f), Vector3.right * x, k == 1 && x > 0f, k);
                for (int k = 0; k < 4; k++) { v.Fx(x * 4.012f, 5.5f, -19.5f + k * 1.6f, 0.84f, 0.84f, white * 0.6f); v.Pane(new Vector3(x * 4.016f, 5.14f, -19.86f + k * 1.6f), new Vector3(x * 4.016f, 5.14f, -19.14f + k * 1.6f), new Vector3(x * 4.016f, 5.86f, -19.14f + k * 1.6f), new Vector3(x * 4.016f, 5.86f, -19.86f + k * 1.6f), Vector3.right * x, k == 2, k + 3); }
                v.Fz(x * 2.6f, 4.45f, -13.49f, 0.86f, 1.8f, 1f, white * 0.55f, white * 0.62f); v.Dial(x * 2.6f, 5f, -13.49f, 0.01f, dark, dark, 4); v.B(x * 2.3f, 4.4f, -13.46f, 0.05f, 0.16f, 0.05f, Veh.Chrome);
                for (int k = 0; k < 3; k++) v.Pane(new Vector3(x * (0.5f + k * 1.15f), 5.3f, -13.488f), new Vector3(x * (1.2f + k * 1.15f), 5.3f, -13.488f), new Vector3(x * (1.2f + k * 1.15f), 6f, -13.488f), new Vector3(x * (0.5f + k * 1.15f), 6f, -13.488f), Vector3.forward);
                v.B(x * 4.3f, 7.06f, -16.9f, 0.05f, 0.05f, 7.4f, rail);
            }
            // 굴뚝, 돛대, 전파 막대
            v.Stack(rc, true, new Tier(6.5f, 1f, -20.5f, -18.7f, 0.3f), new Tier(8.7f, 0.96f, -20.45f, -18.8f, 0.3f)); v.Stack(wc, false, new Tier(8.7f, 0.97f, -20.46f, -18.79f, 0.3f), new Tier(9.2f, 0.95f, -20.44f, -18.81f, 0.3f)); v.Stack(new Coat(dark, 0.3f, 5), true, new Tier(9.2f, 0.95f, -20.44f, -18.81f, 0.3f), new Tier(9.6f, 0.93f, -20.42f, -18.83f, 0.3f)); foreach (float x in s_Sides) v.C(x * 0.4f, 9.8f, -19.6f, 0.5f, 0.14f, 0.14f, dark * 1.5f, Surf.Metal, 0, 0, 8, Veh.Gloom);
            v.C(0, 9.7f, -16f, 2.5f, 0.1f, 0.06f, white, Surf.Metal, 0, 0, 8); v.B(0, 10.2f, -16f, 2.6f, 0.06f, 0.06f, white); v.B(0, 9.6f, -15.6f, 1.9f, 0.14f, 0.2f, white * 0.9f, Surf.Metal, 0, 20f); v.S(1.3f, 8.9f, -17.4f, 0.9f, 0.9f, 0.9f, s_China, Surf.Plaster);
            v.C(0, 6f, 12.6f, 5f, 0.17f, 0.12f, rust, Surf.Metal, 0, 0, 10); v.B(0, 7.4f, 12.6f, 5f, 0.16f, 0.16f, rust); v.Bar(new Vector3(0, 8.4f, 12.6f), new Vector3(0, 4.3f, 21f), 0.03f, dark); foreach (float x in s_Sides) { v.Bar(new Vector3(x * 2.3f, 7.4f, 12.6f), new Vector3(x * 4.6f, 4f, 11f), 0.03f, dark); v.Bar(new Vector3(x * 0.3f, 4.4f, 12.6f), new Vector3(x * 1.4f, 6.9f, 7.2f), 0.14f, rust * 1.1f); }
        }
    }
}
