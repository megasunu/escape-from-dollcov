using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>
    /// 머리 방어구. 1등급은 귀덮개를 접어 올린 누빈 챙 모자, 2등급은 천을 씌운 철모와 이마에 올린 보안경, 3등급은 귀마개와 레일과 올려 쓴 가리개가 달린 전술 철모.
    /// 머리카락을 안에 담을 만큼 크게 만든다: 앞머리는 테 아래로 나오고, 위로 솟은 것은 쓰는 동안 감춘다 (DollVisual.Worn.cs).
    /// </summary>
    public sealed partial class WornShape
    {
        /// <summary>자작 캐릭터의 머리카락까지 담는 안쪽 반지름과 머리 덮개 가운데의 z.</summary>
        const float Shell = 0.201f, ShellZ = -0.014f;

        Matrix4x4 m_HeadBase;

        void BuildHelmet()
        {
            var g = New(WornJoint.Head);
            g.At = m_HeadBase = Matrix4x4.CreateScale(Fit.HeadK) * Matrix4x4.CreateTranslation(Fit.HeadAt);
            g.Tone = Aged(0.2f);
            ShellR = Shell * Fit.HeadK;
            ShellRim = (Set.Helmet == 1 ? 0.088f : 0.096f) * Fit.HeadK + Fit.HeadAt.Y;
            var main = Cloth(Set.HelmetColor);
            if (Set.Helmet == 1) Cap(g, main.Shade(1.35f));
            else if (Set.Helmet == 2) SteelHelmet(g, main.Shade(1.3f));
            else TacticalHelmet(g, main.Shade(1.45f));
        }

        /// <summary>
        /// 머리 관절 기준의 점(머리카락, 장식)이 덮개 밖으로 나오면 안쪽으로 누른다. 옮겼으면 true. 테 아래의 것은 그대로 둔다.
        /// </summary>
        public bool Press(ref Vector3 p)
        {
            if (Set.Helmet == 0) return false;
            var q = (p - Fit.HeadAt) / Fit.HeadK;
            float turn = MathF.Atan2(q.X, q.Z - ShellZ) * 180f / MathF.PI;
            float rim = (Set.Helmet == 1 ? 0.085f : Set.Helmet == 2 ? SteelRim(turn) : TacticalRim(turn)) + 0.004f;
            if (q.Y < rim) return false;
            const float Top = 0.236f, Full = 0.13f, In = 0.192f;
            float y = MathF.Min(q.Y, Top), k = Math.Clamp((y - Full) / (Top + 0.012f - Full), 0f, 1f);
            float most = In * MathF.Sqrt(1f - k * k), r = MathF.Sqrt(q.X * q.X + (q.Z - ShellZ) * (q.Z - ShellZ));
            if (r <= most && y == q.Y) return false;
            float s = r > most ? most / r : 1f;
            p = new Vector3(q.X * s, y, (q.Z - ShellZ) * s + ShellZ) * Fit.HeadK + Fit.HeadAt;
            return true;
        }

        static Vector3 Around(float turn, float r, float y, float deep = 1.03f)
        {
            float a = turn * MathF.PI / 180f;
            return new Vector3(MathF.Sin(a) * r, y, MathF.Cos(a) * r * deep + ShellZ);
        }

        /// <summary>
        /// 둥근 덮개. rim 은 도는 각도마다의 테 높이, prof 는 (테에서 꼭대기까지의 비율, 반지름) 짝.
        /// 테 안쪽으로 한 번 접어 넣어 밑에서 봐도 속이 비어 보이지 않는다.
        /// </summary>
        static void Dome(GearMesh g, Func<float, float> rim, float top, (float V, float R)[] prof, in Finish f, int K = 20, Func<float, float, Vector3, Vector3> bend = null)
        {
            var p = new Vector3[prof.Length + 2, K];
            for (int k = 0; k < K; k++)
            {
                float turn = k * 360f / K, y0 = rim(turn);
                p[0, k] = Around(turn, prof[0].R - 0.024f, y0 + 0.022f);
                p[1, k] = Around(turn, prof[0].R - 0.01f, y0);
                for (int i = 0; i < prof.Length; i++)
                {
                    var q = Around(turn, prof[i].R, y0 + (top - y0) * prof[i].V);
                    p[i + 2, k] = bend != null ? bend(turn, prof[i].V, q) : q;
                }
            }
            var a = f; var inside = f.Shade(0.45f);
            g.Sheet(p, true, f, 1f, null, (r, k) => r < 1 ? inside : a);
        }

        /// <summary>앞으로 내민 챙. 가운데가 길고 양 끝이 처진다.</summary>
        static void Visor(GearMesh g, float y, float r, float reach, float span, float drop, in Finish f, in Finish under)
        {
            const int K = 11;
            var p = new Vector3[K, 6];
            for (int i = 0; i < K; i++)
            {
                float u = i / (K - 1f) * 2f - 1f, turn = u * span, len = reach * MathF.Pow(MathF.Max(0f, 1f - u * u), 0.55f), sag = drop * u * u;
                var a = Around(turn, r - 0.012f, y - sag * 0.4f);
                var b = Around(turn * 0.92f, r, y - sag); b.Z += len; b.Y -= len * 0.2f;
                p[i, 0] = a + new Vector3(0, 0.004f, 0); p[i, 1] = Vector3.Lerp(a, b, 0.55f) + new Vector3(0, 0.008f, 0); p[i, 2] = b + new Vector3(0, 0.003f, 0);
                p[i, 3] = b - new Vector3(0, 0.004f, 0); p[i, 4] = Vector3.Lerp(a, b, 0.55f) - new Vector3(0, 0.002f, 0); p[i, 5] = a - new Vector3(0, 0.006f, 0);
            }
            var t = f; var w = under;
            g.Sheet(p, true, f, 1f, null, (q, k) => k >= 3 ? w : t);
        }

        /// <summary>덮개 둘레의 띠. y 는 각도마다의 높이.</summary>
        static void Band(GearMesh g, Func<float, float> y, Func<float, float> r, float from, float to, float high, float thick, in Finish f, float line = 0.5f, int n = 18)
        {
            var c = new List<Vector3>(); var o = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float a = from + (to - from) * i / n;
                c.Add(Around(a, r(a), y(a)));
                o.Add(new Vector3(MathF.Sin(a * MathF.PI / 180f), 0.12f, MathF.Cos(a * MathF.PI / 180f)));
            }
            g.Ribbon(c, o, high, thick, f, line);
        }

        void Cap(GearMesh g, in Finish main)
        {
            var thread = new Finish(0xD9C79A);
            var fleece = new Finish(0xD8C8A4);
            // 여섯 쪽으로 누빈 모자통: 쪽마다 조금 부풀고 꼭대기가 살짝 눌린다
            Dome(g, t => 0.085f, 0.25f, new[] { (0f, Shell - 0.006f), (0.1f, Shell + 0.001f), (0.42f, Shell + 0.001f), (0.68f, 0.181f), (0.86f, 0.14f), (0.97f, 0.078f), (1f, 0.03f), (1f, 0f) }, main, 24,
                (t, v, p) => { float q = 1f + 0.018f * MathF.Abs(MathF.Sin(t * 3f * MathF.PI / 180f)) * (v > 0.95f ? 0f : 1f); return new Vector3(p.X * q, p.Y - (p.Z > 0f ? 0.006f * v : 0f), (p.Z - ShellZ) * q + ShellZ); });
            for (int i = 0; i < 6; i++)
            {
                // 쪽 사이의 꿰맨 골
                var c = new List<Vector3>(); var n = new List<Vector3>();
                float turn = i * 60f;
                foreach (var (y, r) in new[] { (0.13f, Shell + 0.0035f), (0.165f, Shell - 0.0005f), (0.198f, 0.18f), (0.227f, 0.139f), (0.243f, 0.078f), (0.2485f, 0.03f) })
                {
                    var p = Around(turn, r, y - (MathF.Cos(turn * MathF.PI / 180f) > 0f ? 0.004f : 0f));
                    c.Add(p); n.Add(p - new Vector3(0, 0.06f, ShellZ));
                }
                g.Ribbon(c, n, 0.006f, 0.0018f, main.Shade(0.6f), 0f);
            }
            g.Puff(new Vector3(0, 0.251f, ShellZ), new Vector3(0.03f, 0.012f, 0.03f), 0.005f, main.Shade(0.75f), 0.5f, 0f, 2f, 8);
            Visor(g, 0.098f, Shell, 0.078f, 60f, 0.02f, main.Shade(0.86f), main.Shade(0.5f));
            // 접어 올린 귀덮개: 안쪽 털이 보이고 이마에서 끈으로 묶는다
            Band(g, t => 0.112f + 0.012f * MathF.Cos((t - 180f) * MathF.PI / 180f), t => Shell + 0.004f, 52f, 308f, 0.062f, 0.014f, fleece, 0.9f, 22);
            Band(g, t => 0.137f + 0.012f * MathF.Cos((t - 180f) * MathF.PI / 180f), t => Shell + 0.0075f, 54f, 306f, 0.014f, 0.014f, main.Shade(0.8f), 0.5f, 22);
            // 앞이마의 헝겊 표식
            Spot(g, 24f, 0.158f, Shell + 0.004f, -6f, 14f);
            g.Puff(Vector3.Zero, new Vector3(0.04f, 0.032f, 0.006f), 0.003f, new Finish(0xA8503A), 0.35f, 0f, 6f, 8);
            Stitch(g, new Vector3(-0.015f, 0.011f, 0.0035f), new Vector3(0.015f, 0.011f, 0.0035f), Vector3.UnitZ, 5, thread);
            g.At = m_HeadBase;
        }

        static float SteelRim(float turn)
        {
            float c = MathF.Cos(turn * MathF.PI / 180f);
            return c > 0f ? 0.046f + 0.05f * Ease((c - 0.1f) / 0.6f) : 0.046f - 0.03f * Ease(-c * 1.3f);
        }

        static readonly (float, float)[] s_Steel2 = { (0f, 0.217f), (0.06f, 0.2145f), (0.22f, 0.2105f), (0.48f, 0.2f), (0.7f, 0.173f), (0.86f, 0.132f), (0.96f, 0.075f), (1f, 0.027f), (1f, 0f) };

        void SteelHelmet(GearMesh g, in Finish main)
        {
            Dome(g, SteelRim, 0.258f, s_Steel2, main);
            // 테두리에 덧댄 고무, 둘레의 끈과 거기 꽂은 것들
            Band(g, t => SteelRim(t) + 0.003f, t => 0.2155f, 0f, 360f, 0.011f, 0.0045f, main.Shade(0.55f), 0.6f, 24);
            Band(g, t => 0.113f, t => 0.2085f, 0f, 360f, 0.02f, 0.004f, new Finish(0x3A3A30), 0.5f, 24);
            Spot(g, 118f, 0.117f, 0.2125f, 12f);
            g.Puff(Vector3.Zero, new Vector3(0.034f, 0.046f, 0.016f), 0.004f, new Finish(0xB8A070), 0.5f, 0f, 6f, 8);
            g.Box(0, 0.006f, 0.0085f, 0.022f, 0.006f, 0.001f, new Finish(0x7A3A2A));
            // 기운 자리 하나와 긁힌 자국
            Spot(g, -128f, 0.168f, 0.2025f, -14f, 26f);
            g.Puff(Vector3.Zero, new Vector3(0.05f, 0.042f, 0.007f), 0.003f, main.Mix(Finish.Hex(0xA89060), 0.55f), 0.3f, 0f, 6f, 8);
            // 이마에 올려 쓴 보안경
            g.At = m_HeadBase;
            Goggles(g, 0.138f, 0.2085f, new Finish(0x5A4632), new Finish(0xE0A23C, 0.9f, 0.25f));
            g.At = m_HeadBase;
        }

        /// <summary>덮개 겉면의 한 자리에 물건을 붙일 자리를 잡는다 (+z 가 겉). back 은 위로 젖히는 각도.</summary>
        void Spot(GearMesh g, float turn, float y, float r, float roll, float back = 8f)
        {
            const float Rad = MathF.PI / 180f;
            g.At = Matrix4x4.CreateRotationZ(roll * Rad) * Matrix4x4.CreateRotationX(-back * Rad) * Matrix4x4.CreateRotationY(turn * Rad) * Matrix4x4.CreateTranslation(Around(turn, r, y)) * m_HeadBase;
        }

        /// <summary>덮개를 따라 휜 판 (보안경의 알, 가리개). 높이 y0~y1, 각도 -span~span.</summary>
        static void Shield(GearMesh g, float span, float y0, float y1, float r0, float r1, float thick, float round, in Finish f, float line = 0.7f, int K = 11)
        {
            float[] v = { 0f, 0f, 0.14f, 0.5f, 0.86f, 1f, 1f }, l = { -0.016f, thick * 0.6f, thick, thick * 1.15f, thick, thick * 0.6f, -0.016f };
            var p = new Vector3[v.Length, K + 2];
            for (int i = 0; i < v.Length; i++)
                for (int k = 0; k < K + 2; k++)
                {
                    float u = k == 0 ? -1f : k == K + 1 ? 1f : ((k - 1) / (K - 1f) * 2f - 1f) * 0.985f;
                    // 양 끝으로 갈수록 좁아진다
                    float e = MathF.Abs(u), squeeze = 1f - round * e * e * e * e, h = (y0 + y1) * 0.5f + (v[i] - 0.5f) * (y1 - y0) * squeeze;
                    p[i, k] = Around(u * span, r0 + (r1 - r0) * v[i] + (k == 0 || k == K + 1 ? -0.016f : l[i]), h);
                }
            g.Sheet(p, false, f, line, new Vector3(0, (y0 + y1) * 0.5f, ShellZ - 0.1f));
        }

        void Goggles(GearMesh g, float y, float r, in Finish frame, in Finish lens)
        {
            Shield(g, 42f, y - 0.03f, y + 0.032f, r + 0.002f, r - 0.006f, 0.017f, 0.3f, frame);
            Shield(g, 36f, y - 0.019f, y + 0.021f, r + 0.019f, r + 0.012f, 0.005f, 0.34f, lens, 0.3f);
            Spot(g, 0f, y - 0.014f, r + 0.02f, 0f);
            g.Box(0, 0, 0, 0.016f, 0.03f, 0.01f, frame, 0.4f, 0.002f);
            for (int s = -1; s <= 1; s += 2)
            {
                Spot(g, s * 45f, y, r + 0.006f, 0f);
                g.Box(0, 0, 0, 0.012f, 0.034f, 0.012f, s_Steel, 0.4f, 0.002f);
            }
            g.At = m_HeadBase;
        }

        static float TacticalRim(float turn)
        {
            float c = MathF.Cos(turn * MathF.PI / 180f);
            return c > 0f ? 0.03f + 0.066f * Ease((c - 0.18f) / 0.5f) : 0.03f - 0.045f * Ease(-c * 1.2f);
        }

        void TacticalHelmet(GearMesh g, in Finish main)
        {
            var dark = main.Shade(0.55f);
            var web = new Finish(0x7C7E6E);
            Dome(g, TacticalRim, 0.262f, new[] { (0f, 0.2135f), (0.06f, 0.2145f), (0.25f, 0.2125f), (0.5f, 0.2025f), (0.72f, 0.1735f), (0.87f, 0.131f), (0.965f, 0.073f), (1f, 0.028f), (1f, 0f) }, main);
            Band(g, t => TacticalRim(t) + 0.003f, t => 0.2135f, 0f, 360f, 0.01f, 0.0045f, dark, 0.6f, 24);
            // 덧판: 정수리를 앞뒤로 가르는 두꺼운 골과 옆의 얇은 판
            var c = new List<Vector3>(); var n = new List<Vector3>();
            foreach (var (z, y) in new[] { (0.198f, 0.15f), (0.184f, 0.2f), (0.134f, 0.24f), (0.07f, 0.259f), (-0.02f, 0.265f), (-0.1f, 0.258f), (-0.156f, 0.233f), (-0.197f, 0.19f), (-0.213f, 0.14f) })
            { c.Add(new Vector3(0, y, z)); n.Add(new Vector3(0, y - 0.05f, z - ShellZ)); }
            g.Ribbon(c, n, 0.075f, 0.007f, main.Shade(1.16f), 0.7f);
            for (int s = -1; s <= 1; s += 2)
            {
                // 옆 레일과 귀마개
                Band(g, t => 0.118f - 0.0002f * MathF.Abs(t - s * 95f), t => 0.2125f, s * 56f, s * 134f, 0.022f, 0.008f, dark, 0.5f, 8);
                for (int k = 0; k < 4; k++) { Spot(g, s * (68f + k * 18f), 0.116f, 0.2215f, 0f, 4f); g.Box(0, 0, 0, 0.006f, 0.014f, 0.004f, s_Steel.Shade(0.6f)); }
                Spot(g, s * 88f, 0.016f, 0.209f, 0f, 0f);
                g.Puff(new Vector3(0, 0, 0.004f), new Vector3(0.088f, 0.104f, 0.042f), 0.016f, dark, 0.9f, 0.003f, 3f);
                g.Puff(new Vector3(0, 0, 0.022f), new Vector3(0.058f, 0.07f, 0.018f), 0.008f, main.Shade(0.85f), 0.5f, 0f, 3f);
                g.Box(0, 0, 0.032f, 0.006f, 0.04f, 0.003f, new Finish(0xC8A030), 0.2f);
                g.At = m_HeadBase;
                // 가리개를 잡은 경첩
                Spot(g, s * 62f, 0.155f, 0.2035f, 0f, 14f);
                g.Tube(new Vector3(0, 0, -0.004f), new Vector3(0, 0, 0.02f), 0.034f, 0.03f, s_Steel.Shade(0.7f), 0.6f, 10);
                g.At = m_HeadBase;
            }
            // 이마 위로 올려 쓴 가리개: 어두운 유리와 두꺼운 테
            Shield(g, 61f, 0.142f, 0.225f, 0.2135f, 0.2f, 0.014f, 0.3f, dark, 0.9f, 13);
            Shield(g, 54f, 0.153f, 0.213f, 0.226f, 0.2135f, 0.006f, 0.36f, new Finish(0x46606E, 0.95f, 0.3f), 0.3f, 13);
            // 뒤통수의 무게추 주머니와 색 표식
            Spot(g, 180f, 0.1f, 0.2125f, 0f, 2f);
            g.Puff(new Vector3(0, 0, 0.006f), new Vector3(0.09f, 0.05f, 0.03f), 0.01f, web, 0.7f, 0.002f);
            g.Box(0, 0, 0.0225f, 0.05f, 0.02f, 0.003f, new Finish(0xC8A030), 0.3f);
            g.At = m_HeadBase;
        }
    }
}
