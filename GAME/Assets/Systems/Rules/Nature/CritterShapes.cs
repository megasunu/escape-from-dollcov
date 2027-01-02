using System;
using System.Numerics;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Nature
{
    /// <summary>작은 짐승의 그물. 앞은 +z, 발밑이 0 이다. 위에서 멀리 내려다보는 화면에서도 무엇인지 알아보게 실제보다 조금 크게 만든다.</summary>
    public static class CritterShapes
    {
        static Vector3 C(float r, float g, float b) => new Vector3(r, g, b);
        static readonly Vector3 s_Eye = C(0.06f, 0.06f, 0.07f);

        /// <summary>그 짐승의 모습. moving 이면 달아나거나 나는 모습, v 는 빛깔과 때의 갈래(0~2).</summary>
        public static StirMesh Make(Critter k, bool moving, int v)
        {
            var m = new StirMesh();
            switch (k)
            {
                case Critter.Sparrow: Bird(m, 0.27f, moving, v, v == 2 ? C(0.42f, 0.46f, 0.52f) : C(0.47f, 0.34f, 0.23f), C(0.78f, 0.72f, 0.62f), C(0.33f, 0.24f, 0.17f), C(0.24f, 0.2f, 0.16f), 27f, 0.9f); break;
                case Critter.Bunting: Bird(m, 0.28f, moving, v, C(0.84f, 0.83f, 0.8f), C(0.93f, 0.93f, 0.92f), C(0.3f, 0.27f, 0.25f), C(0.5f, 0.4f, 0.24f), 25f, 0.9f); break;
                case Critter.Pigeon: Bird(m, 0.42f, moving, v, v == 1 ? C(0.62f, 0.6f, 0.58f) : C(0.44f, 0.47f, 0.53f), C(0.56f, 0.57f, 0.6f), C(0.27f, 0.29f, 0.34f), C(0.3f, 0.28f, 0.28f), 19f, 1f); break;
                case Critter.Gull: Bird(m, 0.56f, moving, v, C(0.66f, 0.69f, 0.72f), C(0.93f, 0.93f, 0.92f), C(0.2f, 0.21f, 0.23f), C(0.86f, 0.62f, 0.16f), 10f, 1.45f); break;
                case Critter.Rat: Runner(m, 0.36f, moving, v, v == 1 ? C(0.27f, 0.24f, 0.22f) : C(0.37f, 0.33f, 0.3f), C(0.5f, 0.45f, 0.42f), 0); break;
                case Critter.Squirrel: Runner(m, 0.38f, moving, v, v == 1 ? C(0.34f, 0.31f, 0.3f) : C(0.55f, 0.31f, 0.16f), C(0.85f, 0.78f, 0.68f), 1); break;
                case Critter.Hare: Runner(m, 0.52f, moving, v, v == 2 ? C(0.9f, 0.9f, 0.9f) : C(0.56f, 0.47f, 0.37f), v == 2 ? C(0.97f, 0.97f, 0.97f) : C(0.84f, 0.8f, 0.74f), 2); break;
                case Critter.Frog: Frog(m, v, moving); break;
                case Critter.Butterfly: Butterfly(m, v); break;
                case Critter.Dragonfly: Dragonfly(m, v); break;
                case Critter.Fish: Fish(m, v, moving); break;
            }
            return m;
        }

        static void Eyes(StirMesh m, float x, float y, float z, float r) { foreach (float s in new[] { -1f, 1f }) m.Ball(new Vector3(s * x, y, z), new Vector3(r), s_Eye, 5, 3); }

        static void Bird(StirMesh m, float l, bool fly, int v, Vector3 back, Vector3 belly, Vector3 dark, Vector3 beak, float beat, float span)
        {
            // 부리에서 꼬리까지. 앉으면 가슴을 세우고, 날면 몸을 눕힌다
            float y = fly ? 0f : l * 0.3f;
            float Y(float a, float b) => y + l * (fly ? b : a);
            var rings = new[]
            {
                new Vector4(l * 0.5f, Y(0.27f, 0.03f), 0.002f, 0.002f), new Vector4(l * 0.42f, Y(0.28f, 0.035f), l * 0.045f, l * 0.045f), new Vector4(l * 0.33f, Y(0.29f, 0.04f), l * 0.11f, l * 0.115f),
                new Vector4(l * 0.22f, Y(0.22f, 0.03f), l * 0.11f, l * 0.115f), new Vector4(l * 0.06f, Y(0.06f, 0f), l * 0.17f, l * 0.17f), new Vector4(-l * 0.14f, Y(0f, 0f), l * 0.14f, l * 0.13f),
                new Vector4(-l * 0.3f, Y(-0.02f, 0.01f), l * 0.06f, l * 0.05f), new Vector4(-l * 0.56f, Y(-0.04f, 0.02f), l * 0.1f, l * 0.012f),
            };
            m.Body(rings, 7, (u, up) => u < 0.2f ? beak : u > 0.9f ? dark : Vector3.Lerp(belly, back, MathF.Min(1f, MathF.Max(0f, up * 0.9f + 0.55f))));
            Eyes(m, l * 0.095f, Y(0.31f, 0.06f), l * 0.35f, l * 0.022f);
            foreach (float s in new[] { -1f, 1f })
            {
                if (fly)
                {
                    float w = l * span, h = l * 0.06f;
                    var hinge = new Vector3(s * l * 0.1f, h, 0f);
                    m.Leaf(new[] { hinge + new Vector3(0, 0, l * 0.2f), new Vector3(s * w * 0.55f, h, l * 0.24f), new Vector3(s * w, h, l * 0.02f), new Vector3(s * w * 0.5f, h, -l * 0.16f), hinge - new Vector3(0, 0, l * 0.14f) },
                        Vector3.UnitY, back, dark, s * 0.85f, v * 1.9f, beat, hinge);
                }
                else
                {
                    // 접은 날개와 다리
                    m.Leaf(new[] { new Vector3(s * l * 0.15f, y + l * 0.17f, l * 0.14f), new Vector3(s * l * 0.195f, y + l * 0.05f, l * 0.06f), new Vector3(s * l * 0.16f, y - l * 0.02f, -l * 0.16f), new Vector3(s * l * 0.05f, y + l * 0.05f, -l * 0.42f), new Vector3(s * l * 0.07f, y + l * 0.14f, -l * 0.1f) },
                        StirMesh.Unit(new Vector3(s, 0.6f, 0f)), back * 0.86f, dark);
                    m.Rod(new Vector3(s * l * 0.06f, 0f, l * 0.02f), new Vector3(s * l * 0.07f, y - l * 0.1f, l * 0.02f), l * 0.014f, beak * 0.8f, 3);
                }
            }
        }

        /// <summary>네발짐승. kind: 0 쥐, 1 다람쥐, 2 토끼.</summary>
        static void Runner(StirMesh m, float l, bool run, int v, Vector3 back, Vector3 belly, int kind)
        {
            float y = l * (kind == 2 ? 0.27f : 0.2f), fat = kind == 2 ? 0.19f : 0.155f, sit = run ? 0f : kind == 0 ? 0.03f : 0.13f;
            var rings = new[]
            {
                new Vector4(l * 0.52f, y + l * (sit + 0.0f), 0.003f, 0.003f), new Vector4(l * 0.45f, y + l * (sit + 0.03f), l * 0.05f, l * 0.05f), new Vector4(l * 0.33f, y + l * (sit + 0.06f), l * 0.1f, l * 0.1f),
                new Vector4(l * 0.2f, y + l * (sit * 0.6f + 0.02f), l * 0.095f, l * 0.1f), new Vector4(l * 0.04f, y, l * fat * 0.9f, l * fat), new Vector4(-l * 0.2f, y, l * fat * 1.1f, l * fat * 1.12f),
                new Vector4(-l * 0.38f, y - l * 0.03f, l * fat * 0.7f, l * fat * 0.75f), new Vector4(-l * 0.46f, y - l * 0.04f, 0.003f, 0.003f),
            };
            m.Body(rings, 7, (u, up) => u < 0.08f ? C(0.5f, 0.3f, 0.3f) : Vector3.Lerp(belly, back, MathF.Min(1f, MathF.Max(0f, up * 1.2f + 0.75f))));
            float hy = y + l * (sit + 0.09f);
            Eyes(m, l * 0.088f, hy + l * 0.01f, l * 0.37f, l * 0.022f);
            foreach (float s in new[] { -1f, 1f })
            {
                // 귀
                float ear = kind == 2 ? 0.34f : kind == 1 ? 0.11f : 0.085f, wide = kind == 2 ? 0.045f : 0.05f, slant = kind == 2 && run ? -0.24f : -0.04f;
                var root = new Vector3(s * l * 0.055f, hy + l * 0.05f, l * 0.27f);
                m.Leaf(new[] { root + new Vector3(-s * l * wide * 0.6f, 0, 0), root + new Vector3(0, l * ear * 0.6f, l * slant * 0.6f) - new Vector3(s * l * wide, 0, 0), root + new Vector3(s * l * 0.03f, l * ear, l * slant), root + new Vector3(s * l * wide, l * ear * 0.55f, l * slant * 0.6f), root + new Vector3(s * l * wide * 0.7f, 0, 0) },
                    Vector3.UnitZ, back * 0.9f, kind == 0 ? C(0.66f, 0.48f, 0.45f) : back * 1.08f);
                // 다리: 달릴 때는 앞뒤로 젓는다
                foreach (float z in new[] { 0.2f, -0.24f })
                {
                    var hip = new Vector3(s * l * 0.1f, y - l * 0.06f, l * z);
                    float big = z < 0f && kind != 0 ? 0.055f : 0.035f;
                    m.Ball(hip + new Vector3(s * l * 0.02f, -l * 0.02f, 0f), new Vector3(l * big, l * big * 1.5f, l * big * 1.7f), back * 0.9f, 5, 3);
                    m.Leaf(new[] { hip + new Vector3(0, 0, l * 0.03f), new Vector3(hip.X, 0.004f, hip.Z + l * 0.09f), new Vector3(hip.X, 0.004f, hip.Z), hip - new Vector3(0, 0, l * 0.03f) }, new Vector3(s, 0, 0), back * 0.8f, belly * 0.8f);
                }
            }
            if (kind == 2) m.Ball(new Vector3(0, y + l * 0.05f, -l * 0.46f), new Vector3(l * 0.065f), belly, 6, 4);
            else if (kind == 0)
            {
                // 가늘고 긴 꼬리
                var t = new Vector4[6];
                for (int i = 0; i < 6; i++) t[i] = new Vector4(-l * (0.42f + i * 0.13f), y * (0.75f - i * 0.1f), l * (0.024f - i * 0.0036f), l * (0.024f - i * 0.0036f));
                m.Body(t, 4, (u, up) => C(0.62f, 0.46f, 0.43f), z => (MathF.Max(0f, -z / l - 0.42f) * l * 0.16f, z * 9f / l + v, run ? 16f : 2.2f));
            }
            else
            {
                // 북슬북슬한 꼬리: 쉴 때는 등 위로 말아 올린다
                for (int i = 0; i < 5; i++)
                {
                    float u = i / 4f, r = l * (0.055f + 0.055f * MathF.Sin(u * 2.6f + 0.3f));
                    var p = run ? new Vector3(0, y + l * (0.02f + 0.05f * u), -l * (0.5f + 0.42f * u)) : new Vector3(0, y + l * (0.05f + 0.5f * u), -l * (0.47f + 0.1f * MathF.Sin(u * 3f)));
                    m.Ball(p, new Vector3(r * 0.8f, r, r), Vector3.Lerp(back, belly, u * 0.35f), 6, 4);
                }
            }
        }

        static void Frog(StirMesh m, int v, bool leap)
        {
            var back = v == 0 ? C(0.34f, 0.5f, 0.18f) : v == 1 ? C(0.42f, 0.4f, 0.2f) : C(0.25f, 0.42f, 0.24f);
            var belly = C(0.76f, 0.76f, 0.55f);
            const float L = 0.24f;
            float lift = leap ? 0.1f : 0f;
            m.Body(new[]
            {
                new Vector4(L * 0.46f, L * (0.27f + lift), 0.004f, 0.004f), new Vector4(L * 0.38f, L * (0.28f + lift), L * 0.17f, L * 0.07f), new Vector4(L * 0.2f, L * (0.3f + lift), L * 0.24f, L * 0.15f),
                new Vector4(-L * 0.08f, L * 0.25f, L * 0.26f, L * 0.18f), new Vector4(-L * 0.32f, L * 0.15f, L * 0.16f, L * 0.12f), new Vector4(-L * 0.42f, L * 0.1f, 0.004f, 0.004f),
            }, 8, (u, up) => Vector3.Lerp(belly, back * (up > 0.5f && u > 0.3f && u < 0.9f ? 0.86f : 1f), MathF.Min(1f, MathF.Max(0f, up * 2f + 0.8f))));
            foreach (float s in new[] { -1f, 1f })
            {
                m.Ball(new Vector3(s * L * 0.15f, L * (0.43f + lift), L * 0.24f), new Vector3(L * 0.07f), back * 1.15f, 6, 4);
                m.Ball(new Vector3(s * L * 0.18f, L * (0.45f + lift), L * 0.28f), new Vector3(L * 0.042f), s_Eye, 5, 3);
                // 접은 뒷다리, 뛸 때는 뒤로 쭉 뻗는다
                if (leap) m.Rod(new Vector3(s * L * 0.14f, L * 0.16f, -L * 0.3f), new Vector3(s * L * 0.24f, L * 0.06f, -L * 1.02f), L * 0.05f, back * 0.9f, 5);
                else { m.Ball(new Vector3(s * L * 0.27f, L * 0.13f, -L * 0.2f), new Vector3(L * 0.08f, L * 0.1f, L * 0.2f), back * 0.88f, 6, 4); m.Ball(new Vector3(s * L * 0.34f, L * 0.03f, -L * 0.1f), new Vector3(L * 0.05f, L * 0.025f, L * 0.15f), back * 0.8f, 5, 3); }
                m.Rod(new Vector3(s * L * 0.2f, L * 0.2f, L * 0.18f), new Vector3(s * L * 0.28f, leap ? L * 0.1f : 0.004f, L * (leap ? 0.02f : 0.28f)), L * 0.035f, back * 0.9f, 4);
            }
        }

        static void Butterfly(StirMesh m, int v)
        {
            Vector3 wing = v == 0 ? C(0.93f, 0.9f, 0.78f) : v == 1 ? C(0.92f, 0.62f, 0.16f) : C(0.38f, 0.56f, 0.86f), rim = wing * (v == 0 ? 0.82f : 0.45f), body = C(0.16f, 0.13f, 0.12f);
            m.Rod(new Vector3(0, 0, 0.055f), new Vector3(0, 0, -0.065f), 0.009f, body, 5);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Rod(new Vector3(0, 0, 0.05f), new Vector3(s * 0.028f, 0.018f, 0.1f), 0.002f, body, 3);
                var hinge = new Vector3(s * 0.006f, 0.004f, 0f);
                m.Leaf(new[] { hinge, new Vector3(s * 0.05f, 0.004f, 0.085f), new Vector3(s * 0.135f, 0.004f, 0.105f), new Vector3(s * 0.13f, 0.004f, 0.02f), hinge }, Vector3.UnitY, wing, rim, s * 1.15f, v * 2.1f, 13f, hinge);
                m.Leaf(new[] { hinge, new Vector3(s * 0.1f, 0.003f, 0.006f), new Vector3(s * 0.105f, 0.003f, -0.06f), new Vector3(s * 0.045f, 0.003f, -0.095f), hinge }, Vector3.UnitY, wing * 0.95f, rim * 1.15f, s * 1.1f, v * 2.1f - 0.35f, 13f, hinge);
            }
        }

        static void Dragonfly(StirMesh m, int v)
        {
            Vector3 body = v == 0 ? C(0.72f, 0.2f, 0.13f) : v == 1 ? C(0.2f, 0.5f, 0.6f) : C(0.4f, 0.55f, 0.24f), wing = C(0.78f, 0.84f, 0.86f);
            m.Rod(new Vector3(0, 0, 0.05f), new Vector3(0, 0.004f, -0.21f), 0.009f, body, 5);
            m.Ball(new Vector3(0, 0.002f, 0.045f), new Vector3(0.019f, 0.02f, 0.034f), body * 0.85f, 6, 4);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Ball(new Vector3(s * 0.013f, 0.004f, 0.088f), new Vector3(0.013f), body * 0.5f, 5, 3);
                foreach (float z in new[] { 0.055f, 0.015f })
                {
                    var hinge = new Vector3(s * 0.008f, 0.014f, z);
                    m.Leaf(new[] { hinge + new Vector3(0, 0, 0.008f), new Vector3(s * 0.15f, 0.014f, z + (z > 0.04f ? 0.045f : -0.005f)), new Vector3(s * 0.165f, 0.014f, z + (z > 0.04f ? 0.02f : -0.03f)), new Vector3(s * 0.08f, 0.014f, z - 0.016f), hinge - new Vector3(0, 0, 0.008f) },
                        Vector3.UnitY, wing, wing * 0.9f, s * 0.4f, v + z * 60f, 38f, hinge);
                }
            }
        }

        /// <summary>물속의 물고기: 수면 바로 아래에서 등만 비치는 납작한 그림자. 몸을 좌우로 꿈틀거린다.</summary>
        static void Fish(StirMesh m, int v, bool dart)
        {
            var c = v == 0 ? C(0.07f, 0.1f, 0.11f) : v == 1 ? C(0.62f, 0.3f, 0.14f) : C(0.16f, 0.17f, 0.13f);
            const float L = 0.62f;
            float rate = dart ? 17f : 4.5f;
            (float, float, float) Move(float z) => (0.012f + 0.1f * MathF.Max(0f, 0.3f - z / L) * L, z * 7f / L + v, rate);
            int at = m.V.Count;
            float[] z = { 0.5f, 0.42f, 0.3f, 0.12f, -0.08f, -0.26f, -0.36f, -0.5f }, w = { 0.01f, 0.055f, 0.088f, 0.1f, 0.082f, 0.04f, 0.02f, 0.105f };
            for (int i = 0; i < z.Length; i++)
            {
                var (much, phase, r) = Move(z[i] * L);
                foreach (float s in new[] { -1f, 0f, 1f })
                    m.Vert(new Vector3(s * w[i] * L, s == 0f ? 0.004f : 0f, z[i] * L - (i == z.Length - 1 && s == 0f ? -0.06f * L : 0f)), Vector3.UnitY, c * (s == 0f ? 0.8f : 1.25f), Stir.Wriggle, much, phase, r, default, Vector3.UnitX);
            }
            for (int i = 0; i + 1 < z.Length; i++)
                for (int s = 0; s < 2; s++)
                {
                    int p = at + i * 3 + s;
                    m.Face(p, p + 1, p + 4, Vector3.UnitY); m.Face(p, p + 4, p + 3, Vector3.UnitY);
                }
            // 가슴지느러미
            foreach (float s in new[] { -1f, 1f })
            {
                int p = m.Vert(new Vector3(s * 0.08f * L, 0f, 0.22f * L), Vector3.UnitY, c * 1.1f);
                m.Vert(new Vector3(s * 0.19f * L, 0f, 0.08f * L), Vector3.UnitY, c * 1.4f); m.Vert(new Vector3(s * 0.085f * L, 0f, 0.1f * L), Vector3.UnitY, c * 1.1f);
                m.Face(p, p + 1, p + 2, Vector3.UnitY);
            }
        }
    }
}
