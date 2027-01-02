using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>
    /// 신발. 1등급은 발목이 낮고 밑창이 두꺼운 달리기 신발, 2등급은 끈을 정강이 절반까지 맨 가죽 군화, 3등급은 정강이 덮개와 띠 두 줄이 달린 부드러운 밑창의 긴 신발.
    /// 발은 발목 관절에, 목은 정강이 관절에 붙어 걸을 때 발목이 꺾인다.
    /// </summary>
    public sealed partial class WornShape
    {
        /// <summary>발의 길이를 따라 잘라 본 단면: 앞뒤 자리(0 뒤꿈치, 1 코), 반너비, 높이 비율.</summary>
        static readonly (float Z, float W, float H)[] s_Foot = { (0f, 0f, 0.5f), (0.005f, 0.62f, 0.9f), (0.08f, 0.9f, 1.02f), (0.26f, 0.95f, 1.06f), (0.42f, 0.96f, 0.92f), (0.58f, 1f, 0.72f), (0.76f, 1.02f, 0.6f), (0.9f, 0.88f, 0.54f), (0.98f, 0.54f, 0.42f), (1f, 0f, 0.3f) };

        void BuildBoot(int side)
        {
            int tier = Set.Boots;
            var main = new Finish(Finish.Hex(Set.BootsColor), tier == 2 ? 0.4f : 0.05f).Shade(tier == 3 ? 1.35f : 1.15f);
            var sole = tier == 1 ? new Finish(0xD8CDB4) : tier == 2 ? new Finish(0x241F1B) : new Finish(0x55504A);
            var trim = tier == 1 ? new Finish(0xB4623C) : main.Shade(0.62f);
            var lace = tier == 2 ? new Finish(0xC9B98F) : new Finish(0xE6DFCC);

            var g = New(side < 0 ? WornJoint.AnkleL : WornJoint.AnkleR);
            g.Tone = Aged(0.22f, -Fit.AnkleH, -Fit.AnkleH + 0.05f);
            float x0 = Fit.FootX * -side, floor = -Fit.AnkleH + 0.0015f, W = Fit.FootW + 0.009f, zb = -Fit.FootBack - 0.006f, zf = Fit.FootFront + 0.008f, L = zf - zb;
            float st = tier == 1 ? 0.021f : 0.018f, top = Fit.FootTop + 0.006f - (floor + st * 0.6f);

            // 발등
            const int K = 12;
            var p = new Vector3[s_Foot.Length, K];
            for (int i = 0; i < s_Foot.Length; i++)
                for (int k = 0; k < K; k++)
                {
                    var (fz, fw, fh) = s_Foot[i];
                    var q = GearMesh.Squircle(k, K, fw * W, 0.5f * fh * top * (fw > 0f ? 1f : 0f), 2.6f);
                    float y = floor + st * 0.6f + 0.5f * fh * top + q.Y;
                    p[i, k] = new Vector3(x0 + q.X, y, zb + fz * L);
                }
            bool low = tier == 1;
            var toe = low ? trim : main.Shade(0.78f); var mid = main;
            g.Sheet(p, true, main, 1f, null, (i, k) => i >= 7 || (low && i <= 2) ? toe : mid);

            // 밑창: 발 모양을 따라 두껍게, 코는 살짝 들린다
            const int S = 18;
            var b = new Vector3[6, S];
            float[] sy = { 0f, 0f, 0.25f, 0.9f, 1.08f, 1.08f }, so = { -9f, -0.005f, 0.0025f, 0.004f, 0.001f, -9f };
            for (int r = 0; r < 6; r++)
                for (int k = 0; k < S; k++)
                {
                    float a = k * MathF.PI * 2f / S, cz = MathF.Cos(a), sx = MathF.Sin(a);
                    float fz = 0.5f + 0.5f * MathF.Sign(cz) * MathF.Pow(MathF.Abs(cz), 0.85f);
                    float w = MathF.Sign(sx) * MathF.Pow(MathF.Abs(sx), 0.62f) * (0.99f + 0.1f * Ease((fz - 0.35f) / 0.35f));
                    float lift = 0.006f * Ease((fz - 0.72f) / 0.28f);
                    b[r, k] = so[r] < -1f ? new Vector3(x0, floor + st * sy[r], zb + L * 0.5f) : new Vector3(x0 + w * (W + so[r]), floor + st * sy[r] + lift, zb + L * 0.5f + (fz - 0.5f) * (L + so[r] * 2f));
                }
            g.Sheet(b, true, sole);
            if (tier == 2) g.Box(x0, floor + st * 0.45f - 0.0005f, zb + L * 0.2f, W * 1.9f, st * 0.9f, L * 0.16f, sole.Shade(0.8f), 0.3f, 0.002f);

            // 발등의 혀와 끈
            float Inst(float fz) { for (int i = 2; i < s_Foot.Length; i++) if (s_Foot[i].Z >= fz) { float t = (fz - s_Foot[i - 1].Z) / (s_Foot[i].Z - s_Foot[i - 1].Z); return floor + st * 0.6f + top * (s_Foot[i - 1].H + (s_Foot[i].H - s_Foot[i - 1].H) * t); } return 0f; }
            int rows = tier == 3 ? 2 : 3;
            for (int i = 0; i < rows; i++)
            {
                float fz = 0.46f + i * 0.095f, y = Inst(fz), z = zb + fz * L;
                var c = new List<Vector3>(); var n = new List<Vector3>();
                for (int k = -2; k <= 2; k++) { float u = k / 2f; c.Add(new Vector3(x0 + u * W * 0.52f, y + 0.0015f - 0.011f * u * u * u * u - 0.002f * u * u, z + (tier == 3 ? 0f : 0.006f * u * (i % 2 == 0 ? 1f : -1f)))); n.Add(new Vector3(u * 0.3f, 1f, 0.5f)); }
                g.Ribbon(c, n, tier == 3 ? 0.014f : 0.0065f, 0.0035f, tier == 3 ? trim : lace, 0.35f);
            }

            // 목
            var s = New(side < 0 ? WornJoint.KneeL : WornJoint.KneeR);
            s.Tone = Aged(0.22f);
            float C = Fit.Calf, hi = tier == 1 ? 0.8f : tier == 2 ? 0.5f : 0.36f, pad = tier == 1 ? 0.007f : tier == 2 ? 0.008f : 0.011f;
            float AnkR = MathF.Max(Fit.CalfAt(1f) + pad, W * 0.74f);
            float Rad(float v) => v > 0.86f ? MathF.Max(Fit.CalfAt(v) + pad, AnkR * Ease((v - 0.7f) / 0.3f)) : Fit.CalfAt(v) + pad;
            float end = C + MathF.Min(0.02f, Fit.AnkleH * 0.4f);
            float[] e = { 0f, 0f, 0.05f, 0.35f, 0.65f, 0.85f, 1f, 1f };
            const int N = 14;
            var h = new Vector3[e.Length, N];
            for (int i = 0; i < e.Length; i++)
                for (int k = 0; k < N; k++)
                {
                    float y = C * hi + (end - C * hi) * e[i], v = y / C, a = k * MathF.PI * 2f / N;
                    float r = i == 0 ? Rad(v) - 0.02f : i == e.Length - 1 ? 0f : Rad(v) + (i == 1 ? 0.0005f : 0f);
                    if (tier == 3 && i > 1 && i < 5) r += 0.0012f * (i % 2);
                    h[i, k] = new Vector3(x0 + MathF.Sin(a) * r, -y + (i == 0 ? -0.012f : 0f), MathF.Cos(a) * r * 1.06f - 0.003f);
                }
            s.Sheet(h, true, main);
            void Hoop(float v, float wide, float thick, in Finish f, float from = 0f, float to = 360f, float line = 0.6f)
            {
                var c = new List<Vector3>(); var n = new List<Vector3>();
                float r = Rad(v) + 0.0005f;
                int q = Math.Max(4, (int)((to - from) / 30f));
                for (int i = 0; i <= q; i++) { float a = (from + (to - from) * i / q) * MathF.PI / 180f; var o = new Vector3(MathF.Sin(a), 0, MathF.Cos(a) * 1.06f); c.Add(new Vector3(x0, -C * v, -0.003f) + o * r); n.Add(o); }
                s.Ribbon(c, n, wide, thick, f, line);
            }
            // 목의 푹신한 테
            Hoop(hi + 0.022f / C, tier == 1 ? 0.024f : 0.026f, tier == 1 ? 0.006f : 0.005f, trim);
            if (tier == 2)
            {
                // 정강이 앞으로 올라온 끈
                for (int i = 0; i < 5; i++) Hoop(hi + 0.13f + i * 0.072f, 0.006f, 0.0035f, lace, -36f, 36f, 0.3f);
                for (int q = -1; q <= 1; q += 2) { var c = new List<Vector3>(); var n = new List<Vector3>(); for (int i = 0; i <= 4; i++) { float v = hi + 0.1f + i * 0.085f, a = q * 38f * MathF.PI / 180f; var o = new Vector3(MathF.Sin(a), 0, MathF.Cos(a) * 1.06f); c.Add(new Vector3(x0, -C * v, -0.003f) + o * (Rad(v) + 0.0005f)); n.Add(o); } s.Ribbon(c, n, 0.011f, 0.0025f, trim, 0.25f); }
            }
            if (tier == 3)
            {
                // 정강이 덮개와 조임 띠
                var c = new Vector3[7, 9];
                for (int i = 0; i < 7; i++)
                    for (int k = 0; k < 9; k++)
                    {
                        float u = k / 4f - 1f, v = hi + 0.03f + (i == 0 ? 0f : i == 6 ? 1f : 0.06f + (i - 1) * 0.22f) * 0.47f, a = u * (62f - 14f * i / 6f) * MathF.PI / 180f;
                        bool edge = i == 0 || i == 6 || k == 0 || k == 8;
                        float r = Rad(v) + (edge ? -0.002f : 0.009f + 0.004f * (1f - u * u));
                        c[i, k] = new Vector3(x0 + MathF.Sin(a) * r, -C * v, MathF.Cos(a) * r * 1.06f - 0.003f);
                    }
                s.Sheet(c, false, main.Shade(1.28f), 0.8f, new Vector3(x0, -C * (hi + 0.25f), -0.02f));
                for (int i = 0; i < 2; i++)
                {
                    float v = hi + 0.16f + i * 0.2f;
                    Hoop(v, 0.016f, 0.004f, trim, 50f, 310f);
                    float a = -side * -52f * MathF.PI / 180f;
                    var o = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
                    s.Push(new Vector3(x0, -C * v, 0f) + o * (Rad(v) + 0.007f), 0f, a * 180f / MathF.PI);
                    s.Box(0, 0, 0, 0.018f, 0.02f, 0.006f, s_Buckle, 0.4f, 0.001f);
                    s.Pop();
                }
            }
            if (tier != 1) return;
            // 낮은 신발: 옆의 빗금과 뒤꿈치 고리
            for (int i = 0; i < 2; i++)
            {
                float z = zb + L * (0.34f + i * 0.09f);
                for (int q = -1; q <= 1; q += 2)
                    g.Quad(new Vector3(x0 + q * (W * 0.985f + 0.001f), floor + st + 0.006f, z), new Vector3(x0 + q * (W * 0.985f + 0.001f), floor + st + 0.006f, z + 0.009f), new Vector3(x0 + q * W * 0.93f, floor + st + 0.03f, z + 0.002f), new Vector3(x0 + q * W * 0.93f, floor + st + 0.03f, z - 0.007f), new Vector3(q, 0.15f, 0f), trim);
            }
        }
    }
}
