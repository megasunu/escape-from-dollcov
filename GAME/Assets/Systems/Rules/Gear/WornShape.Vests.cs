using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>
    /// 몸통 방어구. 1등급은 옆을 끈으로 묶는 누빈 조끼, 2등급은 앞뒤 방탄판과 탄창 주머니를 단 조끼, 3등급은 목 보호대와 어깨 덮개까지 갖춘 무거운 방탄복.
    /// 팔이 드나드는 겨드랑이는 비워 두고, 몸 둘레를 따라 두께를 더해 만든다 (몸의 굴곡은 판 밑에 묻힌다).
    /// </summary>
    public sealed partial class WornShape
    {
        static float VestThick(int tier) => tier >= 3 ? 0.027f : tier == 2 ? 0.02f : 0.015f;

        void BuildVest()
        {
            var g = New(WornJoint.Spine);
            int tier = Set.Vest;
            float t = m_VestLift;
            var main = Cloth(Set.VestColor).Shade(tier == 3 ? 1.35f : 1.15f);
            var dark = main.Shade(0.62f);
            var web = tier == 1 ? new Finish(0xC2A878) : tier == 2 ? new Finish(0x8F8A62) : new Finish(0x6A6C62);
            g.At = Matrix4x4.CreateTranslation(0f, -Fit.SpineY, 0f);
            g.Tone = Aged(0.24f);
            float low = tier == 3 ? 0.9f : 0.925f;

            // 허리를 두르는 띠
            Girdle(g, low, tier == 1 ? 1.035f : 1.05f, t * 0.72f, tier == 1 ? main.Shade(0.86f) : dark.Shade(1.25f));
            // 앞판과 뒤판: 목과 겨드랑이를 비운다
            for (int f = 0; f < 2; f++)
            {
                bool front = f == 0;
                float X = Fit.XAt(1.15f);
                Panel(g, low - 0.004f, front ? 1.2f : 1.256f, y => X * (y < 1.05f ? 0.9f : 0.9f - 0.2f * Ease((y - 1.05f) / 0.15f)), t, front, main);
            }
            ChestDepth = t + 0.004f;
            // 어깨끈
            float sx = Fit.StrapX * 0.98f;
            for (int s = -1; s <= 1; s += 2) Yoke(g, s * sx, tier == 1 ? 0.04f : 0.052f, tier == 1 ? 0.01f : 0.014f, t * 0.72f, tier == 1 ? main.Shade(0.9f) : main);

            if (tier == 1) LightVest(g, t, main, web);
            else PlateVest(g, t, main, dark, web, tier);
            g.Pop();
            if (tier == 3) { Shoulder(WornJoint.ArmL, -1, main, web); Shoulder(WornJoint.ArmR, 1, main, web); }
        }

        static float Ease(float k) { k = Math.Clamp(k, 0f, 1f); return k * k * (3f - 2f * k); }

        void Girdle(GearMesh g, float y0, float y1, float t, in Finish f)
        {
            const int K = 20;
            float[] v = { 0f, 0.02f, 0.5f, 0.98f, 1f }, l = { -0.016f, t, t + 0.001f, t, -0.016f };
            var p = new Vector3[v.Length, K];
            for (int r = 0; r < v.Length; r++)
                for (int k = 0; k < K; k++) p[r, k] = Fit.On(y0 + (y1 - y0) * v[r], k * 360f / K, l[r]);
            g.Sheet(p, true, f);
        }

        /// <summary>몸통 앞(뒤)을 따라 덮는 두꺼운 판. half 는 높이마다의 반너비, 가장자리는 둥글게 몸에 붙는다.</summary>
        void Panel(GearMesh g, float y0, float y1, Func<float, float> half, float t, bool front, in Finish f, float line = 1f, float round = 0.012f, int rows = 7, int cols = 10, float baseLift = 0f)
        {
            int R = rows + 2, K = cols + 3;
            float e = round / (y1 - y0) * 0.8f;
            var p = new Vector3[R, K];
            for (int r = 0; r < R; r++)
            {
                float v = r == 0 ? 0f : r == R - 1 ? 1f : e + (1f - 2f * e) * (r - 1) / (R - 3f);
                float y = y0 + (y1 - y0) * v, w = half(y);
                bool er = r == 0 || r == R - 1;
                for (int k = 0; k < K; k++)
                {
                    bool ek = k == 0 || k == K - 1;
                    float u = k == 0 ? -1f : k == K - 1 ? 1f : ((k - 1) / (K - 3f) * 2f - 1f) * (1f - round * 0.6f / w);
                    // 윗귀퉁이를 깎는다
                    float cut = er ? 1f - 0.05f * u * u : 1f;
                    p[r, k] = Fit.Face(y, u * w * cut, baseLift + (er || ek ? (baseLift > 0f ? -0.006f : -0.018f) : t), front);
                }
            }
            g.Sheet(p, false, f, line, new Vector3(0, Fit.T((y0 + y1) * 0.5f), 0));
        }

        /// <summary>앞에서 어깨를 넘어 뒤로 가는 어깨끈.</summary>
        void Yoke(GearMesh g, float x, float wide, float thick, float lift, in Finish f)
        {
            float top = Fit.TopAt(MathF.Abs(x)) + 0.004f;
            var c = new List<Vector3>();
            var n = new List<Vector3>();
            void At(float y, bool front) { var p = Fit.Face(y, x, lift, front); c.Add(p); n.Add(Fit.Out(y, p) + new Vector3(0, y > 1.24f ? 0.6f : 0.05f, 0)); }
            At(1.13f, true); At(1.19f, true); At(1.245f, true);
            c.Add(new Vector3(x, top, 0.026f)); n.Add(new Vector3(0, 1f, 0.3f));
            c.Add(new Vector3(x, top + 0.001f, -0.02f)); n.Add(new Vector3(0, 1f, -0.2f));
            At(1.25f, false); At(1.2f, false); At(1.14f, false);
            g.Ribbon(GearMesh.Smooth(c, 2), GearMesh.Smooth(n, 2), wide, thick, f, 0.9f);
        }

        /// <summary>판 겉면의 한 자리에 물건을 붙일 자리를 잡는다 (+z 가 겉).</summary>
        void Mount(GearMesh g, float y, float x, float lift, bool front, float roll = 0f)
        {
            var p = Fit.Face(y, x, lift, front);
            var o = Fit.Out(y, p);
            const float Rad = MathF.PI / 180f;
            g.At = Matrix4x4.CreateRotationZ(roll * Rad) * Matrix4x4.CreateRotationY(MathF.Atan2(o.X, o.Z)) * Matrix4x4.CreateTranslation(p - new Vector3(0, Fit.SpineY, 0));
        }

        /// <summary>겉면을 따라 가로로 놓인 띠.</summary>
        void Webbing(GearMesh g, float y, float half, float lift, bool front, in Finish f, float high = 0.011f)
        {
            const int K = 9;
            var c = new Vector3[K];
            var n = new Vector3[K];
            for (int i = 0; i < K; i++) { c[i] = Fit.Face(y, (i / (K - 1f) * 2f - 1f) * half, lift, front); n[i] = Fit.Out(y, c[i]); }
            g.Ribbon(c, n, high, 0.003f, f, 0.25f);
        }

        void Level(GearMesh g) => g.At = Matrix4x4.CreateTranslation(0f, -Fit.SpineY, 0f);

        void LightVest(GearMesh g, float t, in Finish main, in Finish web)
        {
            var thread = new Finish(0xD9C79A);
            var pocket = main.Mix(Finish.Hex(0x8A7A4E), 0.35f);
            // 누빈 골: 세로로 지나는 가는 띠
            for (int f = 0; f < 2; f++)
                for (int i = -2; i <= 2; i++)
                {
                    if (f == 0 && i == 0) continue;
                    var c = new List<Vector3>(); var n = new List<Vector3>();
                    for (int k = 0; k <= 5; k++)
                    {
                        float y = 0.94f + k * (i == 2 || i == -2 ? 0.036f : 0.049f);
                        var p = Fit.Face(y, i * Fit.XAt(1.15f) * 0.27f, t + 0.0005f, f == 0);
                        c.Add(p); n.Add(Fit.Out(y, p));
                    }
                    g.Ribbon(c, n, 0.0045f, 0.0012f, main.Shade(0.62f), 0f);
                }
            // 앞 여밈과 나무 단추
            var z = new List<Vector3>(); var zn = new List<Vector3>();
            for (int k = 0; k <= 5; k++) { var p = Fit.Face(0.93f + k * 0.052f, 0f, t + 0.001f, true); z.Add(p); zn.Add(Vector3.UnitZ); }
            g.Ribbon(z, zn, 0.024f, 0.003f, web, 0.4f);
            for (int k = 0; k < 4; k++)
            {
                var p = Fit.Face(0.955f + k * 0.066f, 0f, t + 0.0035f, true);
                g.Tube(p, p + new Vector3(0, 0, 0.005f), 0.014f, 0.012f, new Finish(0x6B4528, 0.3f), 0.3f, 8);
            }
            // 아래 주머니 둘, 가슴 주머니 하나
            for (int s = -1; s <= 1; s += 2)
            {
                Mount(g, 0.985f, s * Fit.XAt(1.15f) * 0.52f, t, true);
                g.Puff(new Vector3(0, 0, 0.008f), new Vector3(0.066f, 0.07f, 0.03f), 0.011f, pocket, 0.7f, 0.003f);
                g.Puff(new Vector3(0, 0.026f, 0.012f), new Vector3(0.071f, 0.028f, 0.031f), 0.009f, pocket.Shade(0.78f), 0.5f);
                g.Tube(new Vector3(0, 0.02f, 0.026f), new Vector3(0, 0.02f, 0.031f), 0.01f, 0.009f, new Finish(0x6B4528, 0.3f), 0.2f, 8);
            }
            Mount(g, 1.13f, -Fit.XAt(1.15f) * 0.45f, t, true, 3f);
            g.Puff(new Vector3(0, 0, 0.003f), new Vector3(0.048f, 0.044f, 0.014f), 0.006f, main.Mix(new Vector3(0.62f, 0.42f, 0.34f), 0.5f), 0.5f);
            Stitch(g, new Vector3(-0.019f, 0.016f, 0.0105f), new Vector3(0.019f, 0.016f, 0.0105f), Vector3.UnitZ, 6, thread);
            Level(g);
            // 옆구리를 묶은 끈
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    float y = 0.945f + k * 0.032f;
                    var c = new List<Vector3>(); var n = new List<Vector3>();
                    for (int i = 0; i <= 4; i++) { var p = Fit.On(y + (i % 2) * 0.006f, s * (72f + i * 9f), t * 0.72f + 0.001f); c.Add(p); n.Add(Fit.Out(y, p)); }
                    g.Ribbon(c, n, 0.007f, 0.003f, web, 0.2f);
                }
        }

        void PlateVest(GearMesh g, float t, in Finish main, in Finish dark, in Finish web, int tier)
        {
            float X = Fit.XAt(1.15f);
            bool heavy = tier == 3;
            // 방탄판이 든 불룩한 자리
            for (int f = 0; f < 2; f++)
            {
                bool front = f == 0;
                float w = X * (heavy ? 0.66f : 0.6f), hi = front ? 1.185f : 1.215f;
                Panel(g, heavy ? 1.02f : 1.04f, hi, y => w * (y > hi - 0.05f ? 1f - 0.28f * (y - hi + 0.05f) / 0.05f : 1f), heavy ? 0.015f : 0.011f, front, main.Shade(1.12f), 0.8f, 0.01f, 5, 8, t);
                float skin = t + (heavy ? 0.0155f : 0.0115f);
                for (int k = 0; k < (front ? 2 : 3); k++) Webbing(g, hi - 0.035f - k * 0.03f, w * (k == 0 ? 0.8f : 0.92f), skin, front, web);
            }
            // 앞자락의 탄창 주머니 셋
            float pw = X * 0.5f;
            for (int i = -1; i <= 1; i++)
            {
                Mount(g, 0.985f, i * pw * 1.06f, t, true);
                g.Puff(new Vector3(0, 0, 0.011f), new Vector3(pw * 0.94f, 0.098f, 0.032f), 0.009f, main.Mix(web.Color, 0.35f), 0.8f, 0.002f, 5f);
                g.Puff(new Vector3(0, 0.032f, 0.014f), new Vector3(pw, 0.044f, 0.034f), 0.008f, main.Mix(web.Color, 0.35f).Shade(0.8f), 0.6f, 0f, 5f);
                g.Box(0, -0.002f, 0.0295f, 0.013f, 0.04f, 0.004f, s_Web, 0.25f);
                if (heavy) g.Box(0, 0.016f, 0.0325f, 0.02f, 0.01f, 0.004f, s_Buckle, 0.25f);
            }
            // 왼 가슴의 무전기와 줄, 오른 가슴의 이름표
            Mount(g, 1.125f, -X * 0.66f, t + 0.004f, true, 4f);
            g.Puff(new Vector3(0, 0, 0.01f), new Vector3(0.036f, 0.062f, 0.026f), 0.007f, s_Dark, 0.7f);
            g.Tube(new Vector3(-0.01f, 0.03f, 0.008f), new Vector3(-0.01f, 0.064f, 0.008f), 0.007f, 0.005f, s_Dark, 0.4f, 6);
            g.Box(0.004f, 0.008f, 0.024f, 0.018f, 0.012f, 0.002f, new Finish(0x8FB0A0, 0.6f), 0f);
            Mount(g, 1.155f, X * 0.26f, t + (heavy ? 0.0165f : 0.0125f), true);
            g.Box(0, 0, 0.002f, 0.05f, 0.02f, 0.004f, heavy ? new Finish(0xC8A030) : new Finish(0xD8D2BE), 0.3f);
            g.Box(0, 0, 0.0042f, 0.034f, 0.005f, 0.001f, s_Dark);
            // 등: 끌어내는 손잡이
            Level(g);
            var c = new List<Vector3>(); var n = new List<Vector3>();
            for (int i = 0; i <= 6; i++) { float u = i / 3f - 1f; var p = Fit.Face(1.236f - 0.012f * u * u, u * 0.04f, t + 0.006f + 0.008f * (1f - u * u), false); c.Add(p); n.Add(-Vector3.UnitZ); }
            g.Ribbon(c, n, 0.015f, 0.005f, web, 0.4f);
            // 옆구리: 띠를 조이는 끈, 무거운 것은 옆판까지
            for (int s = -1; s <= 1; s += 2)
            {
                if (heavy)
                {
                    var o = Fit.On(0.985f, s * 90f, t * 0.72f);
                    g.Puff(new Vector3(o.X + s * 0.003f, o.Y, 0f), new Vector3(0.016f, 0.12f * Fit.Height, 0.1f), 0.007f, main, 0.8f);
                    g.Box(o.X + s * 0.0125f, o.Y + 0.02f, 0f, 0.003f, 0.011f, 0.085f, web, 0.2f);
                    g.Box(o.X + s * 0.0125f, o.Y - 0.02f, 0f, 0.003f, 0.011f, 0.085f, web, 0.2f);
                    continue;
                }
                for (int k = 0; k < 2; k++)
                {
                    var b = new List<Vector3>(); var m = new List<Vector3>();
                    for (int i = 0; i <= 4; i++) { var p = Fit.On(0.965f + k * 0.045f, s * (62f + i * 14f), t * 0.72f + 0.001f); b.Add(p); m.Add(Fit.Out(0.965f, p)); }
                    g.Ribbon(b, m, 0.013f, 0.003f, web, 0.25f);
                }
            }
            if (!heavy) return;
            // 목 보호대: 앞이 트인 깃
            const int N = 11;
            float[] h = { 0f, 0.006f, 0.022f, 0.036f, 0.038f, 0.02f, 0f }, rr = { 0.012f, 0.02f, 0.021f, 0.016f, 0.008f, 0.004f, 0.002f };
            var q = new Vector3[N, h.Length];
            float rx = Fit.XAt(1.285f) * 0.86f, rz = MathF.Max(Fit.BackAt(1.285f), 0.066f);
            for (int i = 0; i < N; i++)
            {
                float a = (35f + 290f * i / (N - 1f)) * MathF.PI / 180f, lower = 0.5f + 0.5f * Ease(MathF.Min(i, N - 1 - i) / 3f);
                for (int k = 0; k < h.Length; k++)
                    q[i, k] = new Vector3(MathF.Sin(a) * (rx + rr[k]), Fit.T(1.262f) + h[k] * lower, MathF.Cos(a) * (rz + rr[k]));
            }
            g.Sheet(q, true, main.Shade(0.85f));
        }

        /// <summary>어깨 덮개: 위팔을 따라 움직이는 둥근 판 두 겹.</summary>
        void Shoulder(WornJoint j, int s, in Finish main, in Finish web)
        {
            var g = New(j);
            g.Tone = Aged(0.24f);
            float r = Fit.ArmR + 0.013f;
            for (int q = 0; q < 2; q++)
            {
                float y0 = q == 0 ? -0.052f : -0.1f, y1 = q == 0 ? 0.03f : -0.045f, rr = r + (q == 0 ? 0.006f : 0f);
                const int K = 9;
                float[] v = { 0f, 0.05f, 0.35f, 0.7f, 0.95f, 1f };
                var p = new Vector3[v.Length, K];
                for (int i = 0; i < v.Length; i++)
                    for (int k = 0; k < K; k++)
                    {
                        // 바깥쪽 반 바퀴만 덮는다 (겨드랑이와 몸 쪽은 비운다)
                        float a = (k / (K - 1f) * 2f - 1f) * 96f * MathF.PI / 180f;
                        float dome = q == 0 && v[i] > 0.4f ? MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow((v[i] - 0.4f) / 0.72f, 2f))) : 1f;
                        bool edge = i == 0 || i == v.Length - 1 || k == 0 || k == K - 1;
                        float R = (edge ? rr - 0.012f : rr) * dome;
                        p[i, k] = new Vector3(s * MathF.Cos(a) * R, y0 + (y1 - y0) * v[i], MathF.Sin(a) * R * 1.02f);
                    }
                g.Sheet(p, false, q == 0 ? main : main.Shade(0.8f), 0.9f, new Vector3(-s * 0.03f, (y0 + y1) * 0.5f, 0f));
            }
            var c = new List<Vector3>(); var n = new List<Vector3>();
            for (int k = 0; k <= 6; k++)
            {
                float a = (k / 3f - 1f) * 82f * MathF.PI / 180f;
                var o = new Vector3(s * MathF.Cos(a), 0f, MathF.Sin(a));
                c.Add(o * (r + 0.0062f) + new Vector3(0, -0.03f, 0)); n.Add(o);
            }
            g.Ribbon(c, n, 0.01f, 0.003f, web, 0.2f);
        }
    }
}
