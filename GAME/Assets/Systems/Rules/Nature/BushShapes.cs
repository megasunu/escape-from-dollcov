using System;
using System.Numerics;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Nature
{
    /// <summary>덤불의 갈래.</summary>
    public enum BushKind
    {
        /// <summary>잎이 무성한 덤불 · 꽃 핀 덤불 · 가시덤불</summary>
        Leafy, Flower, Bramble,
        /// <summary>고사리 · 갈대 · 잎 진 마른 덤불 · 눈을 인 덤불</summary>
        Fern, Reed, Twig, Snowy,
    }

    /// <summary>덤불의 모양과 고르기. 길이는 덤불 크기(0.8~1.8m)를 1로 본 값이고, 높이는 예전 덤불(0.6 안팎)을 크게 넘지 않는다.</summary>
    public static class BushShapes
    {
        public const int Variants = 4;

        static Vector3 Rgb(float r, float g, float b) => new Vector3(r, g, b);

        public static BushKind Pick(MapLayout zone, double roll)
        {
            BushKind At(BushKind a, float pa, BushKind b, float pb, BushKind c) => roll < pa ? a : roll < pa + pb ? b : c;
            switch (zone)
            {
                case MapLayout.Woods: return At(BushKind.Fern, 0.45f, BushKind.Leafy, 0.35f, BushKind.Bramble);
                case MapLayout.Marsh: return At(BushKind.Reed, 0.5f, BushKind.Fern, 0.2f, BushKind.Leafy);
                case MapLayout.Resort: return At(BushKind.Flower, 0.45f, BushKind.Leafy, 0.4f, BushKind.Fern);
                case MapLayout.Residential: case MapLayout.Downtown: return At(BushKind.Leafy, 0.6f, BushKind.Flower, 0.2f, BushKind.Bramble);
                case MapLayout.Snow: return At(BushKind.Snowy, 0.6f, BushKind.Twig, 0.4f, BushKind.Twig);
                default: return At(BushKind.Bramble, 0.45f, BushKind.Twig, 0.3f, BushKind.Leafy);
            }
        }

        /// <summary>생울타리 한 토막의 길이·높이·두께 (m). 충돌 상자와 같다.</summary>
        public const float HedgeLong = 3.8f, HedgeTall = 1.2f, HedgeThick = 0.9f;

        /// <summary>생울타리 한 토막: 키와 두께가 들쑥날쑥한 잎 무리가 나란히 붙어 있다. 길이는 m 이고 x 를 따라 눕는다.</summary>
        public static PlantMesh Hedge(int variant)
        {
            var g = new PlantMesh();
            var rng = new Random(variant * 7717 + 41);
            float D(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var mass = new Foliage(g, 9700 + variant * 13) { Core = 0.78f };
            var leaf = Rgb(0.27f, 0.4f, 0.2f);
            const int N = 6;
            for (int i = 0; i < N; i++)
            {
                float tall = D(0.5f, 0.57f), step = HedgeLong / N;
                mass.Add(new Vector3((i + 0.5f - N * 0.5f) * step + D(-0.04f, 0.04f), tall * 0.96f, D(-0.05f, 0.05f)), new Vector3(D(0.42f, 0.5f), tall, D(0.38f, 0.46f)), leaf * D(0.88f, 1.12f), 0, 40, 0.18f, 0f, 0.5f);
            }
            mass.Grow();
            return g;
        }

        public static PlantMesh Make(BushKind kind, int variant)
        {
            var g = new PlantMesh();
            int seed = (int)kind * 500 + variant * 37 + 9000;
            var rng = new Random(seed * 31 + 5);
            float D(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Vector3 Vary(Vector3 c, float k) => c * (1f + D(-k, k));
            Vector3 Pick(params Vector3[] l) => l[(variant + (int)kind) % l.Length];
            float yaw = D(0, 360);
            switch (kind)
            {
                case BushKind.Leafy:
                case BushKind.Flower:
                case BushKind.Snowy:
                {
                    var leaf = kind == BushKind.Snowy ? Rgb(0.2f, 0.29f, 0.19f) : Pick(Rgb(0.27f, 0.4f, 0.18f), Rgb(0.32f, 0.42f, 0.18f), Rgb(0.23f, 0.36f, 0.2f), Rgb(0.4f, 0.42f, 0.19f));
                    bool snow = kind == BushKind.Snowy;
                    var mass = new Foliage(g, seed) { Core = 0.74f };
                    if (snow) mass.Snow = Rgb(0.84f, 0.88f, 0.93f);
                    for (int i = 0; i < 3; i++)
                    {
                        var q = PlantMesh.Turn(yaw + i * 120f + D(-25, 25)) * (i == 0 ? 0.08f : D(0.24f, 0.34f));
                        float w = i == 0 ? D(0.3f, 0.36f) : D(0.2f, 0.27f);
                        mass.Add(q + Vector3.UnitY * w * 0.6f, new Vector3(w, w * 0.8f, w), Vary(leaf, 0.12f), i == 0 ? 2 : 0, kind == BushKind.Flower ? (i == 0 ? 54 : 24) : i == 0 ? 72 : 32, 0.085f, 0.35f, 0.44f);
                    }
                    mass.Grow();
                    if (kind != BushKind.Flower) break;
                    var petal = Pick(Rgb(0.8f, 0.35f, 0.45f), Rgb(0.86f, 0.8f, 0.74f), Rgb(0.72f, 0.42f, 0.68f), Rgb(0.85f, 0.55f, 0.3f));
                    for (int i = 0; i < 16; i++)
                    {
                        float a = D(0, 360), r = D(0f, 0.34f);
                        var at = PlantMesh.Turn(a) * r + Vector3.UnitY * (0.5f - r * r * 1.7f);
                        var along = PlantMesh.Turn(a + D(-60, 60), 0.15f);
                        float size = D(0.045f, 0.065f);
                        g.Spray(at - along * size * 0.5f, along, new Vector3(-along.Z, 0f, along.X) * size * 0.5f, size, Vector3.UnitY, Vary(petal, 0.08f) * 1.1f, petal, 0.4f, 0.1f);
                    }
                    break;
                }
                case BushKind.Bramble:
                {
                    var leaf = Pick(Rgb(0.36f, 0.37f, 0.19f), Rgb(0.42f, 0.37f, 0.2f), Rgb(0.3f, 0.36f, 0.19f), Rgb(0.45f, 0.3f, 0.18f));
                    var cane = Rgb(0.38f, 0.27f, 0.2f);
                    for (int i = 0; i < 9; i++)
                    {
                        // 활처럼 휘어 다시 땅으로 늘어지는 가시 줄기
                        var q = PlantMesh.Turn(yaw + i * 40f + D(-14, 14));
                        float l = D(0.34f, 0.55f), h = D(0.26f, 0.48f);
                        Vector3 a = q * 0.04f, b = q * l * 0.55f + Vector3.UnitY * h, c = q * l + Vector3.UnitY * h * 0.45f;
                        g.Limb(a, b, 0.012f, 0.009f, 3, cane, 0f, 0.3f); g.Limb(b, c, 0.009f, 0f, 3, cane, 0.3f, 0.6f);
                        for (int k = 0; k < 4; k++)
                        {
                            var at = k < 2 ? Vector3.Lerp(a, b, 0.5f + k * 0.35f) : Vector3.Lerp(b, c, (k - 2) * 0.55f + 0.1f);
                            var along = PlantMesh.Turn(D(0, 360), D(-0.1f, 0.35f));
                            float len = D(0.12f, 0.19f);
                            g.Spray(at, along, new Vector3(-along.Z, 0f, along.X) * len * 0.36f, len, Vector3.Normalize(q * 0.4f + Vector3.UnitY), Vary(leaf, 0.18f), leaf * 1.2f, 0.5f);
                        }
                    }
                    break;
                }
                case BushKind.Fern:
                {
                    var leaf = Pick(Rgb(0.26f, 0.41f, 0.17f), Rgb(0.31f, 0.43f, 0.18f), Rgb(0.22f, 0.37f, 0.19f), Rgb(0.42f, 0.4f, 0.19f));
                    int n = 11;
                    for (int i = 0; i < n; i++)
                    {
                        // 잎자루를 따라 좌우로 깃 모양 잎이 난다
                        var q = PlantMesh.Turn(yaw + i * 360f / n + D(-12, 12));
                        var side = new Vector3(-q.Z, 0f, q.X);
                        float l = D(0.42f, 0.58f), h = D(0.3f, 0.48f);
                        var col = Vary(leaf, 0.14f);
                        Vector3 Rib(float t) => q * l * t + Vector3.UnitY * (h * (1f - (t - 0.62f) * (t - 0.62f) / 0.3844f) + 0.01f);
                        for (int k = 0; k < 5; k++)
                        {
                            float t = 0.22f + k * 0.165f, w = 0.13f * MathF.Sin(MathF.PI * (0.25f + k * 0.15f));
                            Vector3 a = Rib(t - 0.05f), b = Rib(t + 0.12f);
                            foreach (float s in new[] { -1f, 1f })
                            {
                                int p = g.Vert(a, Vector3.UnitY, col * 0.7f, t * 0.5f, 0.3f), r = g.Vert(b, Vector3.UnitY, col, t * 0.5f, 0.3f);
                                int o = g.Vert(Rib(t + 0.07f) + side * s * w - Vector3.UnitY * w * 0.25f, Vector3.Normalize(side * s * 0.3f + Vector3.UnitY), col * 1.18f, t * 0.7f, 0.3f);
                                g.Face(p, r, o, Vector3.UnitY);
                            }
                        }
                    }
                    break;
                }
                case BushKind.Reed:
                {
                    var leaf = Pick(Rgb(0.4f, 0.43f, 0.2f), Rgb(0.47f, 0.44f, 0.23f), Rgb(0.33f, 0.4f, 0.2f), Rgb(0.53f, 0.46f, 0.27f));
                    for (int i = 0; i < 24; i++)
                    {
                        var q = PlantMesh.Turn(i * 137.5f + yaw);
                        float r = 0.3f * MathF.Sqrt((i + 0.5f) / 24f), h = D(0.42f, 0.8f);
                        var at = q * r;
                        var turn = PlantMesh.Turn(D(0, 360));
                        g.Strand(at, at + Vector3.UnitY * h * 0.6f + q * 0.03f, at + q * D(0.08f, 0.22f) + Vector3.UnitY * h, turn * 0.014f, Vector3.Normalize(Vector3.UnitY + q * 0.3f), leaf * 0.7f, Vary(leaf, 0.15f) * 1.2f, 0.9f);
                        // 몇 대에는 갈색 이삭
                        if (i % 6 == 2) g.Limb(at + Vector3.UnitY * h * 0.82f, at + Vector3.UnitY * (h * 0.82f + 0.13f), 0.017f, 0.014f, 4, Rgb(0.36f, 0.24f, 0.15f), 0.8f, 0.9f);
                    }
                    break;
                }
                default:
                {
                    var bark = Vary(Rgb(0.4f, 0.33f, 0.25f), 0.12f);
                    for (int i = 0; i < 9; i++)
                    {
                        var q = PlantMesh.Turn(yaw + i * 40f + D(-16, 16));
                        Vector3 a = q * 0.03f, b = q * D(0.13f, 0.28f) + Vector3.UnitY * D(0.24f, 0.4f);
                        g.Limb(a, b, 0.014f, 0.009f, 3, bark, 0f, 0.3f);
                        for (int k = 0; k < 2; k++)
                        {
                            var d = Vector3.Normalize(q * D(0.2f, 0.9f) + PlantMesh.Turn(D(0, 360)) * 0.6f + Vector3.UnitY * D(0.5f, 1f));
                            var c = Vector3.Lerp(a, b, k == 0 ? 1f : 0.65f) + d * D(0.16f, 0.27f);
                            g.Limb(Vector3.Lerp(a, b, k == 0 ? 0.97f : 0.65f), c, 0.008f, 0f, 3, bark * 1.06f, 0.3f, 0.6f);
                        }
                        if (i % 3 == 0) g.Spray(b, PlantMesh.Turn(D(0, 360), 0.2f), PlantMesh.Turn(D(0, 360)) * 0.03f, 0.1f, Vector3.UnitY, Rgb(0.45f, 0.33f, 0.19f), Rgb(0.52f, 0.38f, 0.2f), 0.5f);
                    }
                    break;
                }
            }
            return g;
        }
    }
}
