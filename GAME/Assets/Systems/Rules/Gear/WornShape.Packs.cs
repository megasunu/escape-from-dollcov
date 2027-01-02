using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>
    /// 배낭: 부푼 몸통과 주름, 덮개, 끈과 버클, 옆 주머니, 말아 올린 깔개, 기운 자리, 어깨를 넘어 겨드랑이 밑으로 도는 어깨끈.
    /// 몸통은 등을 바라보고 선 자리에서 만든다: +z 가 등에서 멀어지는 쪽, 원점은 등판의 한가운데.
    /// </summary>
    public sealed partial class WornShape
    {
        float m_BagW, m_BagH, m_BagD, m_BagY;
        Matrix4x4 m_PackAt;

        void BuildPack()
        {
            var g = New(WornJoint.Spine);
            var s = Set;
            float k = 1f + (Fit.Height - 1f) * 0.6f;
            bool day = s.Pack == PackKind.Day, big = s.Pack == PackKind.Expedition;
            int gw = Math.Clamp(s.PackW, 2, 8), gh = Math.Clamp(s.PackH, 2, 9);
            m_BagW = MathF.Min(0.158f, day ? 0.108f + gw * 0.0055f : 0.112f + gw * 0.0055f) * k;
            m_BagH = MathF.Min(0.44f, day ? 0.215f + gh * 0.0215f : 0.235f + gh * 0.0205f) * k;
            m_BagD = (day ? 0.118f : big ? 0.155f : 0.135f) * k;
            float top = day ? 1.245f : big ? 1.3f : 1.285f;
            m_BagY = Fit.T(top) - m_BagH * 0.5f;
            // 등판은 등에서 가장 나온 자리에 맞춘다
            float back = 0f;
            for (float y = 1f; y <= 1.25f; y += 0.05f) back = MathF.Max(back, Fit.BackAt(y));
            float z0 = -(back + m_VestLift + 0.008f);
            m_PackAt = Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(new Vector3(0f, m_BagY - Fit.SpineY, z0));
            PackBackZ = z0 - m_BagD - 0.035f;
            PackTopY = Fit.T(top) + (day ? 0.01f : 0.03f);
            PackHalf = m_BagW;

            float low = m_BagY - m_BagH * 0.5f - Fit.SpineY;
            g.Tone = Aged(0.34f, low - 0.02f, low + 0.14f);
            g.At = m_PackAt;
            if (day) DayPack(g); else TacticalPack(g, big);
            g.Pop();
            Straps(g, z0, day);
        }

        /// <summary>등 뒤로 늘어진 머리카락의 한 점(모델 기준)이 배낭에 걸리면 배낭을 타고 넘게 뒤로 옮긴다. 옮겼으면 true.</summary>
        public bool Drape(float x, float y, ref float z)
        {
            if (!Set.HasPack || z > -0.03f || y > PackTopY + 0.1f) return false;
            float down = Ease((PackTopY + 0.1f - y) / 0.13f), side = 1f - Ease((MathF.Abs(x) - PackHalf) / 0.06f), k = down * side;
            float back = PackBackZ * (0.72f + 0.28f * Math.Clamp((PackTopY - y) / 0.07f, 0f, 1f)) - 0.006f + 0.12f * z;
            if (k <= 0f || z <= back) return false;
            z += (back - z) * k;
            return true;
        }

        /// <summary>부푼 몸통. 끈이 조인 높이(cinch)에서는 들어가고, 위로 갈수록 얇아진다.</summary>
        void Sack(GearMesh g, in Finish f, float power, float taper, float narrow, float[] cinch)
        {
            const int R = 13, K = 16;
            float W = m_BagW, H = m_BagH, D = m_BagD;
            var p = new Vector3[R, K];
            for (int r = 0; r < R; r++)
            {
                float v = Math.Clamp((r - 1) / (float)(R - 3), 0f, 1f);
                float y = (v - 0.5f) * H;
                // 위아래 끝은 둥글게 모은다
                float end = MathF.Min(v, 1f - v) * H / (0.032f * (v > 0.5f ? 1.5f : 1f));
                float inset = end >= 1f ? 0f : 1f - MathF.Sqrt(1f - (1f - end) * (1f - end));
                if (r == 0 || r == R - 1) { for (int i = 0; i < K; i++) p[r, i] = new Vector3(0, y, D * 0.42f); continue; }
                float w = W * (1f - narrow * v * v), d = D * (1f - taper * v * v) * (1f + 0.06f * MathF.Sin(v * MathF.PI));
                float pinch = 0f;
                foreach (float c in cinch) pinch += MathF.Exp(-(v - c) * (v - c) / 0.0026f);
                d *= 1f - 0.085f * pinch;
                w *= 1f - 0.022f * pinch;
                w -= inset * 0.026f; d -= inset * 0.034f;
                for (int i = 0; i < K; i++)
                {
                    var q = GearMesh.Squircle(i, K, w, d * 0.5f, power);
                    float z = d * 0.5f + q.Y, x = q.X, yy = y;
                    float outer = Math.Clamp(z / d, 0f, 1f);
                    // 천의 주름: 아래로 처지며 비스듬히 진다
                    if (inset < 0.3f)
                    {
                        float fold = MathF.Sin(v * 21f + x * 26f + MathF.Sin(x * 40f) * 1.3f) * 0.0034f * outer * (1f - 0.5f * v);
                        x += MathF.Sign(x) * fold * 0.7f; z += fold;
                    }
                    p[r, i] = new Vector3(x, yy, MathF.Max(z, 0f));
                }
            }
            g.Sheet(p, true, f);
        }

        /// <summary>몸통을 타고 넘는 판 (덮개). path 는 (높이, 등에서의 거리), half 는 줄마다의 반너비.</summary>
        static void Flap(GearMesh g, Vector2[] path, float[] half, float droop, in Finish f, in Finish hem)
        {
            const int K = 9;
            int R = path.Length;
            var p = new Vector3[R, K];
            for (int r = 0; r < R; r++)
                for (int i = 0; i < K; i++)
                {
                    float u = i / (K - 1f) * 2f - 1f, e = u * u * u * u;
                    p[r, i] = new Vector3(u * half[r], path[r].X - droop * e, path[r].Y - droop * 0.35f * e * (r > 2 ? 1f : 0f));
                }
            var a = f; var b = hem;
            g.Sheet(p, false, f, 1f, new Vector3(0, path[0].X - 0.12f, 0.03f), (r, i) => r == R - 1 || i == 0 || i == K - 1 ? b : a);
        }

        void DayPack(GearMesh g)
        {
            float W = m_BagW, H = m_BagH, D = m_BagD, h = H * 0.5f;
            var body = Cloth(Set.PackColor).Mix(Finish.Hex(0xB08A52), 0.25f);
            var flap = body.Mix(Finish.Hex(0x5A3A22), 0.38f);
            var leather = new Finish(0x6B3F22, 0.35f);
            var thread = new Finish(0xD9C79A);
            Sack(g, body, 3.4f, 0.3f, 0.12f, new float[0]);

            // 앞주머니: 위를 접어 덮는다
            float pz = D * 1.0f;
            g.Puff(new Vector3(0, -h * 0.5f, pz + 0.008f), new Vector3(W * 1.36f, H * 0.34f, 0.046f), 0.018f, body.Shade(1.08f), 0.8f, 0.004f, 3.6f);
            Stitch(g, new Vector3(-W * 0.52f, -h * 0.74f, pz + 0.032f), new Vector3(W * 0.52f, -h * 0.74f, pz + 0.032f), Vector3.UnitZ, 11, thread);

            // 덮개: 뒤에서 넘어와 앞을 반쯤 덮는다
            float dt = D * 0.72f;
            Flap(g, new[] { new Vector2(h - 0.03f, -0.002f), new Vector2(h + 0.005f, 0.012f), new Vector2(h + 0.012f, dt * 0.5f), new Vector2(h - 0.008f, dt * 0.95f), new Vector2(h * 0.66f, dt + 0.026f), new Vector2(h * 0.38f, D * 0.93f + 0.018f), new Vector2(h * 0.08f, D + 0.016f), new Vector2(h * 0.02f, D + 0.014f) },
                new[] { W * 0.9f, W * 0.95f, W * 0.97f, W * 0.99f, W * 1.0f, W * 0.98f, W * 0.9f, W * 0.78f }, 0.02f, flap, flap.Shade(0.72f));
            Stitch(g, new Vector3(-W * 0.72f, h * 0.15f, D + 0.0185f), new Vector3(W * 0.72f, h * 0.15f, D + 0.0185f), new Vector3(0, 0.1f, 1f), 15, thread);

            // 가운데 끈 하나와 버클
            var strap = GearMesh.Smooth(new[] { new Vector3(0, h * 0.78f, dt + 0.016f), new Vector3(0, h * 0.38f, D * 0.93f + 0.022f), new Vector3(0, h * 0.02f, D + 0.022f), new Vector3(0, -h * 0.2f, pz + 0.034f), new Vector3(0, -h * 0.5f, pz + 0.037f) }, 2);
            g.Ribbon(strap, Same(strap.Count, new Vector3(0, 0.1f, 1f)), 0.026f, 0.0045f, leather);
            Buckle(g, new Vector3(0, -h * 0.13f, pz + 0.039f), 0.034f, 0.026f, new Finish(0xC9A24A, 0.7f, 0.6f));

            // 기운 자리: 다른 천을 덧대고 듬성듬성 꿰맸다
            var patch = new Finish(0x7C8A6A);
            float px = -W * 0.55f, py = h * 0.47f, pd = D * 0.95f + 0.0175f;
            PackAt(g, new Vector3(px, py, pd), -9f, 10f);
            g.Puff(Vector3.Zero, new Vector3(0.05f, 0.044f, 0.006f), 0.003f, patch, 0.35f, 0f, 6f, 8);
            for (int i = 0; i < 4; i++)
            {
                float a = -0.021f + i * 0.014f;
                Stitch(g, new Vector3(a, 0.017f, 0.0035f), new Vector3(a, 0.028f, 0.002f), Vector3.UnitZ, 1, thread);
                Stitch(g, new Vector3(a, -0.028f, 0.002f), new Vector3(a, -0.017f, 0.0035f), Vector3.UnitZ, 1, thread);
            }
            g.At = m_PackAt;

            // 왼쪽: 물병을 꽂은 그물 주머니. 오른쪽: 작은 주머니
            float side = W + 0.012f, sz = D * 0.46f;
            g.Puff(new Vector3(side, -h * 0.56f, sz), new Vector3(0.05f, H * 0.3f, 0.062f), 0.014f, flap.Shade(0.9f), 0.8f, 0.003f, 2.6f);
            g.Tube(new Vector3(side + 0.002f, -h * 0.5f, sz), new Vector3(side + 0.002f, h * 0.12f, sz), 0.046f, 0.046f, new Finish(0x6FA0B4, 0.7f), 0.7f, 10);
            g.Tube(new Vector3(side + 0.002f, h * 0.11f, sz), new Vector3(side + 0.002f, h * 0.24f, sz), 0.03f, 0.028f, new Finish(0xE2E0D4, 0.4f), 0.6f, 8);
            g.Puff(new Vector3(-side, -h * 0.5f, sz), new Vector3(0.042f, H * 0.3f, 0.07f), 0.014f, body.Shade(0.94f), 0.8f, 0.003f, 3.4f);
            g.Puff(new Vector3(-side - 0.002f, -h * 0.27f, sz), new Vector3(0.046f, 0.03f, 0.074f), 0.01f, flap, 0.6f, 0f, 3.4f);
            Handle(g, h, leather);
        }

        /// <summary>배낭 기준의 자리에 비스듬히 붙인다.</summary>
        void PackAt(GearMesh g, Vector3 at, float roll, float pitch)
        {
            const float Rad = MathF.PI / 180f;
            g.At = Matrix4x4.CreateRotationZ(roll * Rad) * Matrix4x4.CreateRotationX(-pitch * Rad) * Matrix4x4.CreateTranslation(at) * m_PackAt;
        }

        static void Handle(GearMesh g, float h, in Finish f)
        {
            var c = new List<Vector3>();
            var n = new List<Vector3>();
            for (int i = 0; i <= 6; i++)
            {
                float a = i / 6f * MathF.PI;
                c.Add(new Vector3(MathF.Cos(a) * 0.03f, h - 0.004f + MathF.Sin(a) * 0.03f, 0.016f));
                n.Add(new Vector3(MathF.Cos(a), MathF.Sin(a), 0f));
            }
            g.Ribbon(c, n, 0.016f, 0.005f, f, 0.6f);
        }

        static Vector3[] Same(int n, Vector3 v)
        {
            var a = new Vector3[n];
            for (int i = 0; i < n; i++) a[i] = v;
            return a;
        }

        void TacticalPack(GearMesh g, bool big)
        {
            float W = m_BagW, H = m_BagH, D = m_BagD, h = H * 0.5f;
            var body = Cloth(Set.PackColor);
            var panel = body.Shade(1.2f);
            var lid = body.Mix(Finish.Hex(0x8A8558), 0.3f);
            var web = new Finish(0xA89A6E);
            var strap = new Finish(0x35342C);
            Sack(g, body, 4.6f, 0.16f, 0.05f, new[] { 0.34f, 0.7f });

            // 윗덮개: 따로 부푼 주머니가 앞으로 넘어온다
            g.Puff(new Vector3(0, h + 0.006f, D * 0.5f + 0.004f), new Vector3(W * 2.04f, 0.074f, D * 1.16f), 0.03f, lid, 1f, 0.004f, 3.6f, 16,
                v => new Vector3(v.X, v.Y - 0.9f * v.X * v.X - MathF.Max(0f, v.Z - D * 0.6f) * 0.32f, v.Z));
            Stitch(g, new Vector3(-W * 0.8f, h - 0.022f, D * 1.08f + 0.0125f), new Vector3(W * 0.8f, h - 0.022f, D * 1.08f + 0.0125f), Vector3.UnitZ, 16, web);

            // 큰 앞주머니와 끼움 띠 세 줄
            float pz = D * 0.98f, ph = H * 0.52f, py = -h + ph * 0.5f + 0.02f;
            g.Puff(new Vector3(0, py, pz + 0.01f), new Vector3(W * 1.5f, ph, 0.05f), 0.016f, panel, 0.9f, 0.003f, 5f);
            for (int i = 0; i < 3; i++)
            {
                float y = py + ph * (0.24f - i * 0.25f);
                g.Box(0, y, pz + 0.037f, W * 1.3f, 0.0125f, 0.005f, web, 0.25f, 0.001f);
                for (int j = -2; j <= 2; j++) g.Box(j * W * 0.27f, y, pz + 0.0395f, 0.004f, 0.0125f, 0.003f, web.Shade(0.55f));
            }
            // 덮개에서 내려와 몸통을 조이는 끈 두 줄과 버클
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * W * 0.56f;
                var c = GearMesh.Smooth(new[] { new Vector3(x, h + 0.034f, D * 0.55f), new Vector3(x, h + 0.016f, D * 1.05f), new Vector3(x, h - 0.035f, D * 1.08f + 0.014f), new Vector3(x, h * 0.3f, D * 1.0f + 0.008f), new Vector3(x, py + ph * 0.42f, pz + 0.038f), new Vector3(x, py - ph * 0.44f, pz + 0.041f) }, 2);
                var n = new Vector3[c.Count];
                for (int i = 0; i < n.Length; i++) n[i] = i < 2 ? new Vector3(0, 1f, 0.3f) : i < 4 ? new Vector3(0, 0.5f, 1f) : Vector3.UnitZ;
                g.Ribbon(c, n, 0.021f, 0.0045f, strap);
                Buckle(g, new Vector3(x, h * 0.3f, D + 0.017f), 0.03f, 0.03f, s_Buckle);
            }
            // 옆구리를 조이는 끈과 긴 옆 주머니
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s * (W + 0.008f), sz = D * 0.48f;
                g.Puff(new Vector3(side, -h * 0.42f, sz), new Vector3(0.042f, H * 0.42f, D * 0.62f), 0.013f, panel.Shade(0.94f), 0.8f, 0.003f, 4f);
                g.Puff(new Vector3(side * 1.01f, -h * 0.02f, sz), new Vector3(0.046f, 0.034f, D * 0.66f), 0.01f, lid.Shade(0.9f), 0.6f, 0f, 4f);
                g.Box(side * 1.15f, -h * 0.25f, sz, 0.006f, H * 0.2f, 0.016f, strap, 0.25f);
                g.Box(s * W * 0.985f, h * 0.42f, D * 0.46f, 0.008f, 0.016f, D * 0.8f, strap, 0.3f);
            }
            // 헝겊 이름표와 쇠고리
            g.Box(-W * 0.05f, h - 0.002f, D * 1.08f + 0.012f, 0.052f, 0.026f, 0.005f, new Finish(0xB7422F), 0.35f, 0.001f);
            g.Box(-W * 0.05f, h - 0.002f, D * 1.08f + 0.015f, 0.034f, 0.008f, 0.002f, new Finish(0xE8DFC8));
            PackAt(g, new Vector3(W * 0.84f, h * 0.2f, D + 0.004f), 24f, 0f);
            g.Ring(Vector3.Zero, 0.011f, 0.0155f, 0.005f, s_Steel, 0.4f, 10);
            g.At = m_PackAt;
            Handle(g, h + 0.03f, strap);

            Roll(g, new Vector3(0, -h - 0.03f, D * 0.5f + 0.012f), W * 0.98f, 0.036f, new Finish(0x8E7F5C), strap);
            if (!big) return;
            // 큰 배낭: 위에 얹은 담요와 바깥 뼈대
            Roll(g, new Vector3(0, h + 0.07f, D * 0.55f), W * 0.9f, 0.034f, new Finish(0x6E5A78), strap);
            for (int s = -1; s <= 1; s += 2)
                g.Tube(new Vector3(s * W * 0.8f, -h - 0.05f, 0.004f), new Vector3(s * W * 0.8f, h + 0.07f, 0.004f), 0.013f, 0.013f, s_Steel, 0.6f, 8);
        }

        /// <summary>둘둘 말아 끈 두 줄로 묶은 깔개. 양 끝에 말린 결이 보인다.</summary>
        static void Roll(GearMesh g, Vector3 c, float half, float r, in Finish f, in Finish strap)
        {
            const int K = 12;
            float[] x = { -1f, -1f, -0.9f, -0.56f, -0.3f, 0.3f, 0.56f, 0.9f, 1f, 1f };
            float[] k = { 0f, 0.86f, 1f, 0.9f, 1.02f, 1.02f, 0.9f, 1f, 0.86f, 0f };
            var p = new Vector3[x.Length, K];
            for (int i = 0; i < x.Length; i++)
                for (int j = 0; j < K; j++)
                {
                    float a = j * MathF.PI * 2f / K;
                    p[i, j] = c + new Vector3(x[i] * half, MathF.Cos(a) * r * k[i], MathF.Sin(a) * r * k[i]);
                }
            g.Sheet(p, true, f);
            for (int s = -1; s <= 1; s += 2)
            {
                // 말린 결: 안으로 갈수록 작은 고리 둘
                for (int q = 0; q < 2 && g.Fine; q++)
                {
                    float rr = r * (0.66f - q * 0.34f);
                    for (int j = 0; j < 8; j++)
                    {
                        float a = j * MathF.PI / 4f, b = a + MathF.PI / 4f;
                        Vector3 P(float t, float m) => c + new Vector3(s * (half + 0.0008f), MathF.Cos(t) * m, MathF.Sin(t) * m);
                        g.Quad(P(a, rr), P(b, rr), P(b, rr - 0.004f), P(a, rr - 0.004f), Vector3.UnitX * s, f.Shade(0.55f));
                    }
                }
                var band = new List<Vector3>();
                var n = new List<Vector3>();
                for (int j = 0; j <= 12; j++)
                {
                    float a = j * MathF.PI / 6f;
                    var d = new Vector3(0, MathF.Cos(a), MathF.Sin(a));
                    band.Add(c + new Vector3(s * half * 0.56f, 0, 0) + d * r * 0.91f);
                    n.Add(d);
                }
                g.Ribbon(band, n, 0.017f, 0.0045f, strap, 0.5f);
            }
        }

        /// <summary>어깨끈: 배낭 위에서 어깨를 넘어 가슴 옆을 따라 내려와 겨드랑이 밑으로 돌아 배낭 아래에 닿는다.</summary>
        void Straps(GearMesh g, float z0, bool day)
        {
            var down = new Vector3(0, -Fit.SpineY, 0);
            var f = day ? new Finish(0x6B3F22, 0.3f) : Cloth(Set.PackColor).Shade(0.82f);
            var pad = day ? Cloth(Set.PackColor).Mix(Finish.Hex(0x5A3A22), 0.2f) : Cloth(Set.PackColor).Mix(Finish.Hex(0x8A8558), 0.3f);
            float lift = m_VestLift + 0.005f, x = Fit.StrapX, topY = Fit.TopAt(x) + m_VestLift * 0.75f + 0.007f;
            g.Tone = Aged(0.25f);
            for (int s = -1; s <= 1; s += 2)
            {
                var c = new List<Vector3>();
                var n = new List<Vector3>();
                void Add(Vector3 p, Vector3 o) { c.Add(p + down); n.Add(Vector3.Normalize(o)); }
                Add(new Vector3(s * x * 0.86f, Fit.T(1.19f), z0 - 0.004f), new Vector3(0, 0.3f, -1f));
                Add(new Vector3(s * x * 0.9f, Fit.T(1.25f), -Fit.BackAt(1.25f) - lift - 0.004f), new Vector3(0, 0.7f, -1f));
                Add(new Vector3(s * x * 0.97f, topY, -0.026f), new Vector3(0, 1f, -0.25f));
                Add(new Vector3(s * x, topY - 0.001f, 0.022f), new Vector3(0, 1f, 0.3f));
                int bend = c.Count;
                float[] hy = { 1.25f, 1.2f, 1.14f, 1.08f }, hx = { 1.01f, 1.05f, 1.09f, 1.13f };
                for (int i = 0; i < hy.Length; i++)
                {
                    var p = Fit.Face(hy[i], s * x * hx[i], lift, true);
                    Add(p, Fit.Out(hy[i], p) + new Vector3(0, i == 0 ? 0.7f : 0.15f, 0));
                }
                // 여기까지는 넓은 어깨받이, 아래는 가는 끈
                var top = GearMesh.Smooth(c, 2);
                g.Ribbon(top, GearMesh.Smooth(n, 2), day ? 0.034f : 0.042f, day ? 0.009f : 0.012f, pad, 0.8f);
                var c2 = new List<Vector3> { c[c.Count - 1] };
                var n2 = new List<Vector3> { n[n.Count - 1] };
                foreach (var (y, turn) in new[] { (1.03f, 62f), (0.995f, 90f), (0.975f, 122f) })
                {
                    var p = Fit.On(y, turn * s, lift);
                    c2.Add(p + down); n2.Add(Fit.Out(y, p));
                }
                c2.Add(new Vector3(s * m_BagW * 0.9f, Fit.T(0.965f), z0 - 0.012f) + down); n2.Add(new Vector3(s, 0, -0.3f));
                g.Ribbon(GearMesh.Smooth(c2, 3), GearMesh.Smooth(n2, 3), 0.02f, 0.005f, f, 0.6f);
                // 길이 조절쇠
                var at = c2[0]; var o2 = n2[0];
                g.Push(at + o2 * 0.011f, 0f, MathF.Atan2(o2.X, o2.Z) * 180f / MathF.PI);
                Buckle(g, Vector3.Zero, 0.028f, 0.022f, day ? new Finish(0xC9A24A, 0.7f, 0.6f) : s_Buckle);
                g.Pop();
            }
            if (day) return;
            // 전술 배낭: 가슴을 가로지르는 끈
            var b = new List<Vector3>(); var m = new List<Vector3>();
            for (int i = 0; i <= 6; i++)
            {
                var p = Fit.Face(1.165f, (i / 3f - 1f) * x * 1.06f, lift + 0.011f, true);
                b.Add(p + down); m.Add(Fit.Out(1.165f, p));
            }
            g.Ribbon(b, m, 0.016f, 0.004f, s_Web, 0.5f);
            g.Box(0, b[3].Y, b[3].Z + 0.004f, 0.026f, 0.022f, 0.009f, s_Buckle, 0.5f, 0.002f);
        }
    }
}
