using System;
using System.Collections.Generic;
using System.Numerics;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Nature
{
    /// <summary>나무의 갈래.</summary>
    public enum TreeKind
    {
        /// <summary>숲의 가문비나무 · 눈 쌓인 가문비나무 · 소나무 · 말라 죽은 바늘잎나무</summary>
        Spruce, SnowSpruce, Pine, DeadSpruce,
        /// <summary>참나무 · 자작나무 · 단풍나무</summary>
        Oak, Birch, Maple,
        /// <summary>버드나무 · 뿌리가 드러난 물가 나무</summary>
        Willow, Stilt,
        /// <summary>둥글게 · 달걀꼴로 · 네모나게 다듬은 가로수 · 미루나무</summary>
        TrimRound, TrimEgg, TrimBox, Poplar,
        /// <summary>앙상한 나무 · 마른 잡목</summary>
        Bare, Scrub,
    }

    /// <summary>줄기나 뿌리 토막 (밑에서 위로). 사람을 가려 잎이 숨어도 남는 부분이다.</summary>
    public readonly struct Limb
    {
        public readonly Vector3 A, B;
        public readonly float R0, R1;
        public Limb(Vector3 a, Vector3 b, float r0, float r1) { A = a; B = b; R0 = r0; R1 = r1; }
        /// <summary>둘레의 모 수 (뿌리처럼 가는 것은 넷).</summary>
        public int Sides => R0 > 0.03f ? 6 : 4;
        /// <summary>소품 그물에 담기는 면 수 (윗면 마개까지).</summary>
        public int Faces => Sides * 3;
    }

    /// <summary>나무 모양 하나. 길이는 나무 크기(2.6~3.6m)를 1로 본 값이다.</summary>
    public sealed class TreeShape
    {
        public TreeKind Kind;
        /// <summary>줄기: 지도 소품 그물에 합쳐 늘 그린다.</summary>
        public readonly List<Limb> Trunk = new List<Limb>();
        public Vector3 Bark;
        /// <summary>잎과 가지: 가까운 모양과 먼 모양.</summary>
        public readonly PlantMesh Near = new PlantMesh(), Far = new PlantMesh();
    }

    /// <summary>
    /// 지도마다 어울리는 나무의 모양과 고르기. 겉모습뿐이며 자리와 충돌체와는 상관없다.
    /// 잎의 넓이는 예전 나무(공 뭉치와 뿔)를 넘지 않게 맞춘다 (ETC/Tools/CoreTests/NatureTests.cs 가 잰다).
    /// </summary>
    public static class TreeShapes
    {
        /// <summary>갈래마다 구워 두는 모양의 수.</summary>
        public const int Variants = 5;
        /// <summary>이보다 먼 나무(m)는 간단한 모양으로 그린다. 내려다보는 화면은 모두 이 안에 든다.</summary>
        public const float NearRange = 48f;

        static Vector3 Rgb(float r, float g, float b) => new Vector3(r, g, b);

        // ── 고르기 ──

        static readonly (TreeKind, float)[] s_Woods = { (TreeKind.Spruce, 0.44f), (TreeKind.Pine, 0.12f), (TreeKind.DeadSpruce, 0.1f), (TreeKind.Oak, 0.18f), (TreeKind.Birch, 0.16f) };
        static readonly (TreeKind, float)[] s_Marsh = { (TreeKind.Willow, 0.36f), (TreeKind.Stilt, 0.34f), (TreeKind.Bare, 0.12f), (TreeKind.Oak, 0.1f), (TreeKind.Birch, 0.08f) };
        static readonly (TreeKind, float)[] s_Resort = { (TreeKind.Maple, 0.42f), (TreeKind.Pine, 0.26f), (TreeKind.Birch, 0.12f), (TreeKind.Oak, 0.1f), (TreeKind.Spruce, 0.1f) };
        static readonly (TreeKind, float)[] s_Street = { (TreeKind.TrimRound, 0.44f), (TreeKind.TrimEgg, 0.28f), (TreeKind.TrimBox, 0.28f) };
        static readonly (TreeKind, float)[] s_Town = { (TreeKind.Oak, 0.28f), (TreeKind.Maple, 0.24f), (TreeKind.TrimRound, 0.18f), (TreeKind.Birch, 0.14f), (TreeKind.Poplar, 0.1f), (TreeKind.Pine, 0.06f) };
        static readonly (TreeKind, float)[] s_Snow = { (TreeKind.SnowSpruce, 0.68f), (TreeKind.Bare, 0.24f), (TreeKind.DeadSpruce, 0.08f) };
        static readonly (TreeKind, float)[] s_Works = { (TreeKind.Scrub, 0.48f), (TreeKind.Bare, 0.14f), (TreeKind.Poplar, 0.14f), (TreeKind.Oak, 0.14f), (TreeKind.DeadSpruce, 0.1f) };

        /// <summary>그 구역의 나무 섞임. paved 는 포장된 땅(가로수) 위인가.</summary>
        public static (TreeKind kind, float share)[] Mix(MapLayout zone, bool paved)
        {
            switch (zone)
            {
                case MapLayout.Woods: return s_Woods;
                case MapLayout.Marsh: return s_Marsh;
                case MapLayout.Resort: return s_Resort;
                case MapLayout.Snow: return s_Snow;
                case MapLayout.Residential: case MapLayout.Downtown: return paved ? s_Street : s_Town;
                default: return s_Works;
            }
        }

        public static TreeKind Pick(MapLayout zone, bool paved, double roll)
        {
            var mix = Mix(zone, paved);
            foreach (var (kind, share) in mix)
            {
                if (roll < share) return kind;
                roll -= share;
            }
            return mix[0].kind;
        }

        /// <summary>심을 나무 하나의 모습: 자리로 정하므로 같은 자리는 늘 같은 나무다 (지도의 난수를 쓰지 않는다).</summary>
        public readonly struct Sown
        {
            public readonly TreeKind Kind;
            public readonly int Variant;
            /// <summary>방향, 기운 쪽, 기운 정도(도), 너비와 높이 배율, 빛깔 갈래(0~1).</summary>
            public readonly float Yaw, LeanTo, Lean, Wide, Tall, Tint;

            public Sown(float x, float z, MapLayout zone, bool paved)
            {
                int seed = (int)MathF.Round(x * 10f) * 92821 + (int)MathF.Round(z * 10f) * 68917;
                float H(int i) => PlantMesh.Hash(i * 97 + 13, seed);
                Kind = Pick(zone, paved, H(1));
                Variant = Math.Min(Variants - 1, (int)(H(2) * Variants));
                Yaw = H(3) * 360f; LeanTo = H(4) * 360f;
                bool neat = Kind == TreeKind.TrimRound || Kind == TreeKind.TrimEgg || Kind == TreeKind.TrimBox;
                // 충돌체는 곧게 서 있으므로 조금만 기운다
                Lean = H(5) * H(5) * (neat ? 1.5f : 6f);
                Wide = neat ? 0.96f + 0.08f * H(6) : 0.89f + 0.19f * H(6);
                Tall = neat ? 0.95f + 0.1f * H(7) : 0.88f + 0.26f * H(7);
                Tint = H(8);
            }
        }

        // ── 짓기 ──

        sealed class Maker
        {
            public TreeShape S;
            public Random Rng;
            public int Seed;
            public float D(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
            public Vector3 Vary(Vector3 c, float k) => c * (1f + D(-k, k));
            public Vector3 Pick(params Vector3[] l) => l[Rng.Next(l.Length)];

            public void Trunk(Vector3 a, Vector3 b, float r0, float r1) => S.Trunk.Add(new Limb(a, b, r0, r1));

            /// <summary>가지: 가까운 모양은 대롱, 먼 모양은 굵은 것만 세모 대롱.</summary>
            public void Branch(Vector3 a, Vector3 b, float r0, float r1, Vector3 col, float sway = 0.25f, int sides = 4, bool far = false)
            {
                S.Near.Limb(a, b, r0, r1, sides, col, sway * 0.4f, sway);
                if (far) S.Far.Limb(a, b, r0, MathF.Max(r1, 0.004f) * 0.9f, 3, col, sway * 0.4f, sway);
            }

            public void Clump(Vector3 c, Vector3 r, Vector3 col, int leaves, float leaf, float sway = 0.7f, float shade = 0.5f)
            {
                int seed = ++Seed;
                S.Near.Clump(c, r, col, seed, leaves, leaf, sway, shade);
                S.Far.Clump(c, r, col, seed, 0, 0f, sway, shade);
            }

            /// <summary>밑동에 퍼진 뿌리 몇 갈래.</summary>
            public void Roots(float r, int n)
            {
                float yaw = D(0, 360);
                for (int i = 0; i < n; i++)
                {
                    var d = PlantMesh.Turn(yaw + i * 360f / n + D(-20, 20));
                    Trunk(d * (r * 2f) - Vector3.UnitY * 0.012f, d * r * 0.35f + Vector3.UnitY * D(0.07f, 0.11f), r * 0.24f, r * 0.55f);
                }
            }
        }

        public static TreeShape Make(TreeKind kind, int variant)
        {
            var m = new Maker { S = new TreeShape { Kind = kind }, Rng = new Random(((int)kind + 1) * 7919 + variant * 104729 + 17), Seed = (int)kind * 1000 + variant * 100 };
            m.S.Bark = m.Vary(Rgb(0.36f, 0.28f, 0.21f), 0.12f);
            switch (kind)
            {
                case TreeKind.Spruce: case TreeKind.SnowSpruce: Spruce(m, kind == TreeKind.SnowSpruce); break;
                case TreeKind.Pine: Pine(m); break;
                case TreeKind.DeadSpruce: DeadSpruce(m); break;
                case TreeKind.Oak: case TreeKind.Maple: Broad(m, kind == TreeKind.Maple); break;
                case TreeKind.Birch: Birch(m); break;
                case TreeKind.Willow: Willow(m); break;
                case TreeKind.Stilt: Stilt(m); break;
                case TreeKind.TrimRound: case TreeKind.TrimEgg: case TreeKind.TrimBox: Trimmed(m, kind); break;
                case TreeKind.Poplar: Poplar(m); break;
                case TreeKind.Bare: Bare(m); break;
                default: Scrub(m); break;
            }
            return m.S;
        }

        /// <summary>바늘잎나무: 층층이 처진 가지. 층 수와 성김이 나무마다 다르다.</summary>
        static void Spruce(Maker m, bool snow)
        {
            float h = m.D(1.95f, 2.3f), r = m.D(0.5f, 0.61f), from = m.D(0.52f, 0.66f);
            int tiers = m.Rng.Next(6, 9);
            var green = m.Pick(Rgb(0.14f, 0.27f, 0.18f), Rgb(0.17f, 0.3f, 0.18f), Rgb(0.2f, 0.3f, 0.16f), Rgb(0.15f, 0.28f, 0.23f));
            m.S.Bark = m.Vary(Rgb(0.33f, 0.25f, 0.2f), 0.1f);
            m.Trunk(Vector3.Zero, Vector3.UnitY * h * 0.55f, 0.066f, 0.036f);
            m.Roots(0.07f, 3);
            m.Branch(Vector3.UnitY * h * 0.55f, Vector3.UnitY * h * 0.96f, 0.036f, 0.008f, m.S.Bark);
            float yaw = m.D(0, 360);
            for (int i = 0; i < tiers; i++)
            {
                float t = i / (tiers - 1f), w = r * MathF.Pow(1f - t * 0.86f, 0.9f) * m.D(0.88f, 1.08f);
                float y = from + (h - from) * (0.16f + 0.84f * t), drop = (h - from) / tiers * m.D(1.35f, 1.7f);
                // 층마다 중심이 조금씩 어긋나 반듯한 뿔로 보이지 않는다
                var at = new Vector3(m.D(-0.025f, 0.025f), y, m.D(-0.025f, 0.025f));
                var col = m.Vary(green, 0.1f) * (0.85f + 0.3f * t);
                var tip = snow ? Vector3.Lerp(col, Rgb(0.84f, 0.88f, 0.93f), 0.8f) : col * 1.35f + Rgb(0.02f, 0.03f, 0f);
                int seed = ++m.Seed;
                m.S.Near.Skirt(at, w, drop, t < 0.5f ? 9 : t < 0.9f ? 7 : 5, yaw += 41f, snow ? Vector3.Lerp(col, Rgb(0.8f, 0.84f, 0.9f), 0.32f) : col, tip, seed, 0.2f + 0.5f * t, t < 0.8f);
                if (i % 2 == 0) m.S.Far.Skirt(at + Vector3.UnitY * 0.02f, w * 1.06f, drop * 1.6f, t < 0.5f ? 6 : 4, yaw, Vector3.Lerp(col, tip, 0.25f), tip, seed, 0.2f + 0.5f * t, i == 0);
            }
        }

        /// <summary>소나무: 굽은 붉은 줄기 위에 납작한 바늘잎 구름이 층진다.</summary>
        static void Pine(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.47f, 0.3f, 0.21f), 0.1f);
            float yaw = m.D(0, 360);
            Vector3 d = PlantMesh.Turn(yaw), a = d * m.D(0.03f, 0.07f) + Vector3.UnitY * 0.5f, b = d * m.D(-0.1f, 0.02f) + Vector3.UnitY * 0.98f, top = d * m.D(0f, 0.12f) + Vector3.UnitY * m.D(1.42f, 1.6f);
            m.Trunk(Vector3.Zero, a, 0.072f, 0.056f); m.Trunk(a, b, 0.056f, 0.046f);
            m.Roots(0.075f, 3);
            m.Branch(b, top, 0.046f, 0.022f, m.S.Bark, 0.2f, 5, true);
            var green = m.Pick(Rgb(0.21f, 0.33f, 0.18f), Rgb(0.18f, 0.31f, 0.2f), Rgb(0.25f, 0.34f, 0.17f));
            int n = m.Rng.Next(4, 6);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, l = m.D(0.3f, 0.44f) * (1f - t * 0.35f), w = m.D(0.25f, 0.33f);
                var q = PlantMesh.Turn(yaw + 60f + i * 137f);
                var from = Vector3.Lerp(b, top, t * 0.9f);
                var to = from + q * l + Vector3.UnitY * m.D(0.08f, 0.2f);
                m.Branch(from, to, 0.028f, 0.012f, m.S.Bark, 0.35f);
                m.Clump(to + Vector3.UnitY * 0.05f, new Vector3(w, m.D(0.1f, 0.14f), w * m.D(0.8f, 1f)), m.Vary(green, 0.12f), 24, 0.1f, 0.7f, 0.42f);
            }
            m.Clump(top + Vector3.UnitY * 0.06f, new Vector3(0.3f, 0.15f, 0.27f), m.Vary(green, 0.08f) * 1.08f, 26, 0.1f, 0.8f, 0.42f);
        }

        /// <summary>말라 죽은 바늘잎나무: 곧은 잿빛 줄기에 부러진 가지와 드문드문 남은 누런 잎.</summary>
        static void DeadSpruce(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.45f, 0.42f, 0.38f), 0.1f);
            float h = m.D(1.7f, 2.2f);
            var lean = PlantMesh.Turn(m.D(0, 360)) * m.D(0f, 0.08f);
            Vector3 mid = lean * 0.4f + Vector3.UnitY * h * 0.5f, top = lean + Vector3.UnitY * h;
            m.Trunk(Vector3.Zero, mid, 0.066f, 0.044f);
            m.Roots(0.07f, 3);
            m.Branch(mid, top, 0.044f, 0.012f, m.S.Bark, 0.08f, 5, true);
            float yaw = m.D(0, 360);
            int n = m.Rng.Next(15, 21);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                var at = t < 0.3f ? Vector3.Lerp(mid * 0.72f, mid, t / 0.3f) : Vector3.Lerp(mid, top, (t - 0.3f) / 0.72f);
                var q = PlantMesh.Turn(yaw + i * 139f);
                float l = m.D(0.16f, 0.44f) * (1.08f - t * 0.75f);
                var elbow = at + q * l * 0.6f + Vector3.UnitY * m.D(-0.05f, 0.03f);
                var end = at + q * l + Vector3.UnitY * m.D(-0.16f, -0.02f);
                m.Branch(at, elbow, 0.016f, 0.01f, m.S.Bark * 0.95f, 0.12f, 3, l > 0.28f);
                m.Branch(elbow, end, 0.01f, 0f, m.S.Bark * 0.9f, 0.25f, 3);
                if (m.Rng.NextDouble() > 0.45) continue;
                var brown = m.Vary(Rgb(0.42f, 0.31f, 0.18f), 0.15f);
                var side = new Vector3(-q.Z, 0f, q.X) * 0.035f;
                for (int k = 0; k < 3; k++)
                    m.S.Near.Strand(elbow + q * (k * 0.05f - 0.05f), elbow + q * (k * 0.05f - 0.04f) - Vector3.UnitY * 0.06f, elbow + q * k * 0.06f - Vector3.UnitY * m.D(0.11f, 0.17f), side * (k % 2 == 0 ? 1f : 0.7f), Vector3.Normalize(q + Vector3.UnitY), brown, brown * 1.2f, 0.5f);
            }
        }

        /// <summary>참나무와 단풍나무: 갈라진 줄기와 잎 뭉치 여럿.</summary>
        static void Broad(Maker m, bool maple)
        {
            if (maple) m.S.Bark = m.Vary(Rgb(0.38f, 0.31f, 0.27f), 0.1f);
            float yaw = m.D(0, 360), fork = m.D(0.55f, 0.72f);
            var bend = PlantMesh.Turn(yaw) * m.D(0.02f, 0.06f);
            var knee = bend + Vector3.UnitY * fork;
            m.Trunk(Vector3.Zero, knee, 0.073f, 0.055f);
            m.Roots(0.082f, 4);
            var leaf = maple
                ? m.Pick(Rgb(0.62f, 0.24f, 0.13f), Rgb(0.7f, 0.38f, 0.14f), Rgb(0.72f, 0.52f, 0.18f), Rgb(0.52f, 0.17f, 0.13f), Rgb(0.42f, 0.44f, 0.18f))
                : m.Pick(Rgb(0.27f, 0.4f, 0.18f), Rgb(0.32f, 0.43f, 0.19f), Rgb(0.24f, 0.37f, 0.2f), Rgb(0.4f, 0.42f, 0.19f));
            var other = maple ? Vector3.Lerp(leaf, Rgb(0.72f, 0.46f, 0.16f), 0.5f) : Vector3.Lerp(leaf, Rgb(0.44f, 0.44f, 0.2f), 0.3f);
            int arms = m.Rng.Next(3, 5);
            for (int i = 0; i < arms; i++)
            {
                var q = PlantMesh.Turn(yaw + 40f + i * 360f / arms + m.D(-22, 22));
                var tip = knee + q * m.D(0.24f, 0.33f) + Vector3.UnitY * m.D(0.3f, 0.52f);
                m.Branch(knee - Vector3.UnitY * 0.03f, tip, 0.042f, 0.018f, m.S.Bark, 0.2f, 5);
                float w = m.D(0.28f, 0.36f);
                m.Clump(tip + q * 0.07f + Vector3.UnitY * 0.04f, new Vector3(w, w * m.D(0.62f, 0.8f), w * m.D(0.85f, 1.05f)), m.Vary(Vector3.Lerp(leaf, other, m.D(0, 1)), 0.1f), 32, maple ? 0.135f : 0.12f);
            }
            var crown = knee + new Vector3(m.D(-0.07f, 0.07f), m.D(0.66f, 0.82f), m.D(-0.07f, 0.07f));
            m.Branch(knee, crown, 0.046f, 0.02f, m.S.Bark, 0.2f, 5);
            m.Clump(crown, new Vector3(0.38f, 0.28f, 0.36f), m.Vary(leaf, 0.06f) * 1.1f, 40, maple ? 0.135f : 0.12f, 0.8f);
            if (m.Rng.NextDouble() < 0.6)
            {
                // 한쪽으로 삐져나온 작은 뭉치
                var q = PlantMesh.Turn(m.D(0, 360));
                m.Clump(crown + q * 0.34f + Vector3.UnitY * m.D(-0.12f, 0.1f), new Vector3(0.2f, 0.15f, 0.19f), m.Vary(other, 0.1f), 16, 0.11f, 0.9f);
            }
        }

        /// <summary>자작나무: 흰 줄기 둘셋이 한 밑동에서 나오고 잎은 작고 성기다.</summary>
        static void Birch(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.78f, 0.77f, 0.72f), 0.05f);
            var leaf = m.Pick(Rgb(0.45f, 0.5f, 0.2f), Rgb(0.36f, 0.47f, 0.2f), Rgb(0.62f, 0.55f, 0.2f));
            float yaw = m.D(0, 360);
            int stems = m.Rng.Next(2, 4);
            for (int i = 0; i < stems; i++)
            {
                var q = PlantMesh.Turn(yaw + i * 360f / stems + m.D(-25, 25));
                float h = m.D(1.25f, 1.65f) * (i == 0 ? 1.08f : 0.9f), r = i == 0 ? 0.048f : 0.036f;
                Vector3 a = q * 0.035f, b = q * m.D(0.09f, 0.15f) + Vector3.UnitY * h * 0.5f, c = q * m.D(0.16f, 0.26f) + Vector3.UnitY * h;
                m.Trunk(a, b, r, r * 0.75f);
                m.Branch(b, c, r * 0.75f, 0.01f, m.S.Bark, 0.25f, 5, true);
                // 검은 옹이 자국
                for (int k = 0; k < 2; k++)
                {
                    var at = Vector3.Lerp(b, c, 0.1f + k * 0.28f);
                    m.S.Near.Limb(at, at + Vector3.UnitY * 0.018f, r * (0.8f - k * 0.2f), r * (0.79f - k * 0.2f), 5, Rgb(0.2f, 0.19f, 0.18f), 0.1f, 0.1f, 0.2f);
                }
                for (int k = 0; k < 3; k++)
                {
                    var at = Vector3.Lerp(b, c, 0.34f + k * 0.33f);
                    var d = PlantMesh.Turn(yaw + i * 77f + k * 131f);
                    float w = m.D(0.17f, 0.24f) * (1.08f - k * 0.12f);
                    var tip = at + d * (0.21f - k * 0.09f) + Vector3.UnitY * 0.06f;
                    m.Branch(at, tip, 0.012f, 0.005f, m.S.Bark * 0.7f, 0.3f, 3);
                    m.Clump(tip, new Vector3(w, w * 0.8f, w), m.Vary(leaf, 0.14f), 15, 0.1f, 0.9f, 0.58f);
                }
            }
        }

        /// <summary>버드나무: 낮은 지붕 둘레로 긴 가지가 늘어진다.</summary>
        static void Willow(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.35f, 0.31f, 0.25f), 0.1f);
            var leaf = m.Pick(Rgb(0.39f, 0.44f, 0.2f), Rgb(0.33f, 0.41f, 0.21f), Rgb(0.45f, 0.45f, 0.21f));
            float yaw = m.D(0, 360);
            var knee = PlantMesh.Turn(yaw) * m.D(0.04f, 0.1f) + Vector3.UnitY * m.D(0.6f, 0.75f);
            m.Trunk(Vector3.Zero, knee, 0.078f, 0.062f);
            m.Roots(0.082f, 4);
            int arms = m.Rng.Next(3, 5);
            for (int i = 0; i < arms; i++)
            {
                var q = PlantMesh.Turn(yaw + i * 360f / arms + m.D(-18, 18));
                var tip = knee + q * m.D(0.2f, 0.3f) + Vector3.UnitY * m.D(0.45f, 0.62f);
                m.Branch(knee, tip, 0.045f, 0.018f, m.S.Bark, 0.15f, 5);
                float w = m.D(0.27f, 0.33f);
                var c = tip + q * 0.04f;
                var col = m.Vary(leaf, 0.1f);
                m.Clump(c, new Vector3(w, w * 0.55f, w), col, 20, 0.115f, 0.5f);
                // 늘어진 가지: 바깥쪽 가장자리에만 매단다
                int n = 11;
                for (int k = 0; k < n; k++)
                {
                    float a = yaw + i * 360f / arms - 88f + k * 176f / (n - 1) + m.D(-6, 6);
                    var o = PlantMesh.Turn(a);
                    var from = c + o * w * m.D(0.72f, 0.95f) - Vector3.UnitY * 0.02f;
                    float l = MathF.Min(m.D(0.34f, 0.66f), from.Y - 0.62f);
                    var side = new Vector3(-o.Z, 0f, o.X) * m.D(0.02f, 0.032f);
                    var t = m.Vary(col, 0.14f);
                    var n0 = Vector3.Normalize(o + Vector3.UnitY * 0.6f);
                    m.S.Near.Strand(from, from + o * 0.05f - Vector3.UnitY * l * 0.5f, from + o * 0.035f - Vector3.UnitY * l, side, n0, t * 0.85f, t * 1.15f, 1f);
                    if (k % 3 == 1) m.S.Far.Strand(from, from + o * 0.05f - Vector3.UnitY * l * 0.5f, from + o * 0.035f - Vector3.UnitY * l, side * 2f, n0, t * 0.85f, t * 1.1f, 1f);
                }
            }
            m.Clump(knee + Vector3.UnitY * 0.68f, new Vector3(0.33f, 0.2f, 0.33f), m.Vary(leaf, 0.06f) * 1.08f, 28, 0.115f, 0.5f);
        }

        /// <summary>뿌리 드러난 물가 나무: 줄기가 버팀 뿌리 위에 떠 있고 이끼가 늘어진다.</summary>
        static void Stilt(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.38f, 0.34f, 0.28f), 0.12f);
            var leaf = m.Pick(Rgb(0.25f, 0.34f, 0.18f), Rgb(0.3f, 0.36f, 0.18f), Rgb(0.35f, 0.37f, 0.2f));
            float yaw = m.D(0, 360), h = m.D(0.17f, 0.25f);
            int roots = m.Rng.Next(5, 7);
            for (int i = 0; i < roots; i++)
            {
                var q = PlantMesh.Turn(yaw + i * 360f / roots + m.D(-14, 14));
                float l = m.D(0.12f, 0.19f);
                var bow = q * l * 0.7f + Vector3.UnitY * h * 0.62f;
                m.Trunk(q * l - Vector3.UnitY * 0.02f, bow, 0.013f, 0.018f);
                m.Trunk(bow, q * 0.025f + Vector3.UnitY * (h + 0.04f), 0.018f, 0.026f);
            }
            Vector3 a = PlantMesh.Turn(yaw + 50f) * m.D(0.04f, 0.09f) + Vector3.UnitY * 0.62f, b = PlantMesh.Turn(yaw + 200f) * m.D(0f, 0.08f) + Vector3.UnitY * m.D(1.05f, 1.2f);
            m.Trunk(Vector3.UnitY * h * 0.7f, a, 0.054f, 0.046f);
            m.Branch(a, b, 0.05f, 0.032f, m.S.Bark, 0.1f, 5, true);
            int arms = m.Rng.Next(4, 6);
            for (int i = 0; i < arms; i++)
            {
                var q = PlantMesh.Turn(yaw + i * 360f / arms + m.D(-20, 20));
                var tip = b + q * m.D(0.24f, 0.4f) + Vector3.UnitY * m.D(0.08f, 0.3f);
                m.Branch(Vector3.Lerp(a, b, m.D(0.5f, 1f)), tip, 0.03f, 0.012f, m.S.Bark, 0.2f);
                float w = m.D(0.22f, 0.31f);
                m.Clump(tip + Vector3.UnitY * 0.03f, new Vector3(w, w * m.D(0.4f, 0.52f), w * m.D(0.85f, 1.05f)), m.Vary(leaf, 0.12f), 24, 0.11f, 0.7f, 0.45f);
                // 늘어진 이끼
                var moss = m.Vary(Rgb(0.45f, 0.49f, 0.34f), 0.1f);
                for (int k = 0; k < 2; k++)
                {
                    var at = Vector3.Lerp(b, tip, 0.45f + k * 0.4f) + new Vector3(m.D(-0.04f, 0.04f), 0f, m.D(-0.04f, 0.04f));
                    float l = m.D(0.18f, 0.34f);
                    m.S.Near.Strand(at, at - Vector3.UnitY * l * 0.5f, at - Vector3.UnitY * l, new Vector3(-q.Z, 0f, q.X) * 0.022f, Vector3.Normalize(q + Vector3.UnitY), moss * 0.85f, moss, 0.9f);
                }
            }
        }

        /// <summary>다듬은 가로수: 곧은 줄기 위에 반듯한 잎 덩이. 새로 난 잔가지 몇이 삐져나온다.</summary>
        static void Trimmed(Maker m, TreeKind kind)
        {
            m.S.Bark = m.Vary(Rgb(0.4f, 0.34f, 0.28f), 0.1f);
            var leaf = m.Pick(Rgb(0.26f, 0.41f, 0.18f), Rgb(0.31f, 0.44f, 0.2f), Rgb(0.23f, 0.38f, 0.2f), Rgb(0.46f, 0.47f, 0.2f));
            float fork = m.D(0.68f, 0.78f);
            m.Trunk(Vector3.Zero, Vector3.UnitY * fork, 0.056f, 0.046f);
            m.Roots(0.055f, 3);
            float yaw = m.D(0, 90);
            for (int i = 0; i < 3; i++)
                m.Branch(Vector3.UnitY * (fork - 0.03f), Vector3.UnitY * (fork + 0.3f) + PlantMesh.Turn(yaw + i * 120f) * 0.2f, 0.032f, 0.016f, m.S.Bark, 0.1f);
            var col = m.Vary(leaf, 0.06f);
            if (kind == TreeKind.TrimBox)
            {
                float w = m.D(0.38f, 0.44f), h = m.D(0.33f, 0.4f);
                Block(m, Vector3.UnitY * (fork + 0.12f + h), new Vector3(w, h, w), yaw, col * 0.92f);
            }
            else
            {
                var r = kind == TreeKind.TrimEgg ? new Vector3(0.4f, m.D(0.55f, 0.64f), 0.4f) : new Vector3(0.53f, 0.48f, 0.53f) * m.D(0.94f, 1.06f);
                var c = Vector3.UnitY * (fork + 0.1f + r.Y);
                int seed = ++m.Seed;
                m.S.Near.Puff(c, r * 0.95f, col * 0.84f, col * 0.36f, seed, 6, 10, 0.06f, 0.3f);
                m.S.Far.Puff(c, r, col, col * 0.46f, seed, 5, 7, 0.04f, 0.3f);
                Shoots(m, c, r, col, 120, 0.085f);
            }
        }

        /// <summary>다듬은 겉면의 잔잎. 드물게 길게 자란 것이 섞인다.</summary>
        static void Shoots(Maker m, Vector3 c, Vector3 r, Vector3 col, int n, float size)
        {
            for (int i = 0; i < n; i++)
            {
                float y = 1f - (i + 0.5f) / n * 1.8f, q = MathF.Sqrt(MathF.Max(0f, 1f - y * y)), ph = i * 2.39996f;
                var d = new Vector3(MathF.Cos(ph) * q, y, MathF.Sin(ph) * q);
                float h = (float)m.Rng.NextDouble();
                var round = Vector3.Normalize(new Vector3(-d.Z, 0.01f, d.X));
                var along = Vector3.Normalize(d * 0.28f + round * (h - 0.5f) * 2.4f + Vector3.UnitY * m.D(-0.9f, 0.5f));
                var side = Vector3.Normalize(Vector3.Cross(along, d)) * size * 0.46f;
                float len = size * (i % 17 == 0 ? 2.2f : 1.5f);
                var tone = col * (0.5f + 0.52f * Math.Clamp(y * 0.6f + 0.6f, 0f, 1f)) * (0.84f + 0.36f * h);
                m.S.Near.Spray(c + d * r * 0.965f - along * len * 0.4f, along, side, len, Vector3.Normalize(d / r), tone, tone * 1.16f, 0.5f);
            }
        }

        static void Block(Maker m, Vector3 c, Vector3 r, float yaw, Vector3 col)
        {
            // 모서리를 죽인 네모: 공을 네모 쪽으로 부풀린다
            foreach (bool far in new[] { false, true })
            {
                var mesh = far ? m.S.Far : m.S.Near;
                int at = mesh.V.Count, lat = far ? 4 : 6, lon = far ? 8 : 16, seed = ++m.Seed;
                mesh.Puff(Vector3.Zero, Vector3.One, col, col * 0.46f, seed, lat, lon, 0f, 0.3f);
                for (int i = at; i < mesh.V.Count; i++)
                {
                    var d = mesh.V[i];
                    float big = MathF.Max(MathF.Abs(d.X), MathF.Max(MathF.Abs(d.Y), MathF.Abs(d.Z)));
                    var box = d / MathF.Max(big, 0.01f);
                    var p = Vector3.Lerp(d, box, 0.72f) * ((far ? 1f : 0.96f) + (PlantMesh.Hash(i - at, seed) - 0.5f) * 0.07f) * r;
                    mesh.V[i] = c + Spin(p, yaw);
                    mesh.N[i] = Spin(Vector3.Normalize(new Vector3(MathF.Pow(MathF.Abs(box.X), 4f) * MathF.Sign(box.X), MathF.Pow(MathF.Abs(box.Y), 4f) * MathF.Sign(box.Y), MathF.Pow(MathF.Abs(box.Z), 4f) * MathF.Sign(box.Z)) + d * 0.35f), yaw);
                }
            }
            for (int i = 0; i < 120; i++)
            {
                var d = Vector3.Normalize(new Vector3(m.D(-1, 1), m.D(-0.8f, 1), m.D(-1, 1)));
                float big = MathF.Max(MathF.Abs(d.X), MathF.Max(MathF.Abs(d.Y), MathF.Abs(d.Z)));
                var p = Spin(Vector3.Lerp(d, d / big, 0.72f) * r * 0.965f, yaw);
                var o = Spin(d, yaw);
                float h = (float)m.Rng.NextDouble();
                var along = Vector3.Normalize(o * 0.25f + new Vector3(m.D(-1, 1), m.D(-0.9f, 0.6f), m.D(-1, 1)));
                along = Vector3.Normalize(along - o * MathF.Max(0f, Vector3.Dot(along, o) - 0.25f));
                var side = Vector3.Normalize(Vector3.Cross(along, o)) * 0.036f;
                var tone = col * (0.52f + 0.5f * Math.Clamp(d.Y * 0.6f + 0.6f, 0f, 1f)) * (0.84f + 0.36f * h);
                m.S.Near.Spray(c + p - along * 0.05f, along, side, i % 19 == 0 ? 0.17f : 0.12f, o, tone, tone * 1.16f, 0.5f);
            }
        }

        static Vector3 Spin(Vector3 p, float deg)
        {
            float c = MathF.Cos(deg * PlantMesh.Rad), s = MathF.Sin(deg * PlantMesh.Rad);
            return new Vector3(p.X * c + p.Z * s, p.Y, p.Z * c - p.X * s);
        }

        /// <summary>미루나무: 가늘고 길게 위로 솟은 잎 기둥.</summary>
        static void Poplar(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.44f, 0.41f, 0.34f), 0.1f);
            var leaf = m.Pick(Rgb(0.32f, 0.43f, 0.2f), Rgb(0.4f, 0.45f, 0.2f), Rgb(0.56f, 0.5f, 0.2f));
            float h = m.D(1.95f, 2.25f);
            m.Trunk(Vector3.Zero, Vector3.UnitY * 0.72f, 0.06f, 0.046f);
            m.Roots(0.065f, 3);
            m.Branch(Vector3.UnitY * 0.72f, Vector3.UnitY * h * 0.9f, 0.046f, 0.01f, m.S.Bark, 0.2f);
            int n = 5;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), w = 0.27f * MathF.Sin(MathF.PI * (0.26f + t * 0.6f)) + 0.05f;
                var q = PlantMesh.Turn(i * 137f + m.Seed) * 0.05f;
                m.Clump(q + Vector3.UnitY * (0.72f + (h - 0.86f) * t), new Vector3(w, 0.29f, w), m.Vary(leaf, 0.1f) * (0.9f + 0.2f * t), 30, 0.105f, 0.3f + 0.6f * t);
            }
        }

        /// <summary>앙상한 나무: 잎 없이 갈라지고 또 갈라진 가지.</summary>
        static void Bare(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.35f, 0.3f, 0.26f), 0.14f);
            float yaw = m.D(0, 360);
            var knee = PlantMesh.Turn(yaw) * m.D(0.02f, 0.07f) + Vector3.UnitY * m.D(0.6f, 0.78f);
            m.Trunk(Vector3.Zero, knee, 0.074f, 0.052f);
            m.Roots(0.078f, 4);
            int arms = m.Rng.Next(4, 6);
            for (int i = 0; i < arms; i++)
            {
                var q = PlantMesh.Turn(yaw + i * 360f / arms + m.D(-22, 22));
                Fork(m, knee - Vector3.UnitY * m.D(0f, 0.1f), Vector3.Normalize(q * m.D(0.6f, 0.95f) + Vector3.UnitY), m.D(0.42f, 0.56f), 0.04f, 0);
            }
            Fork(m, knee - Vector3.UnitY * 0.02f, Vector3.Normalize(new Vector3(m.D(-0.2f, 0.2f), 1f, m.D(-0.2f, 0.2f))), 0.58f, 0.05f, 0);
        }

        static void Fork(Maker m, Vector3 a, Vector3 dir, float len, float r, int depth)
        {
            var b = a + dir * len;
            m.Branch(a, b, r, depth == 2 ? 0f : r * 0.55f, m.S.Bark * (1f + depth * 0.06f), 0.15f + depth * 0.25f, depth == 0 ? 5 : 3, depth < 2);
            if (depth == 2) return;
            int n = depth == 0 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                var side = PlantMesh.Turn(m.D(0, 360));
                var d = Vector3.Normalize(dir + side * m.D(0.45f, 0.8f) + Vector3.UnitY * 0.15f);
                Fork(m, Vector3.Lerp(a, b, i == 0 ? 0.97f : m.D(0.45f, 0.85f)), d, len * m.D(0.55f, 0.75f), r * 0.52f, depth + 1);
            }
        }

        /// <summary>마른 잡목: 가는 줄기 여럿이 벌어지고, 바랜 잎이 군데군데 남았다.</summary>
        static void Scrub(Maker m)
        {
            m.S.Bark = m.Vary(Rgb(0.41f, 0.35f, 0.27f), 0.12f);
            var leaf = m.Pick(Rgb(0.42f, 0.41f, 0.22f), Rgb(0.36f, 0.38f, 0.2f), Rgb(0.48f, 0.41f, 0.23f), Rgb(0.33f, 0.37f, 0.22f));
            float yaw = m.D(0, 360);
            int stems = m.Rng.Next(3, 5);
            for (int i = 0; i < stems; i++)
            {
                var q = PlantMesh.Turn(yaw + i * 360f / stems + m.D(-24, 24));
                float h = m.D(1.1f, 1.55f);
                Vector3 a = q * 0.03f, b = q * m.D(0.1f, 0.18f) + Vector3.UnitY * h * 0.48f, c = q * m.D(0.28f, 0.42f) + Vector3.UnitY * h;
                m.Trunk(a, b, 0.045f, 0.032f);
                m.Branch(b, c, 0.032f, 0.01f, m.S.Bark, 0.2f, 4, true);
                for (int k = 0; k < 4; k++)
                {
                    var at = Vector3.Lerp(b, c, 0.3f + k * 0.23f);
                    var d = Vector3.Normalize(PlantMesh.Turn(m.D(0, 360)) + Vector3.UnitY * m.D(0.3f, 0.9f));
                    float l = m.D(0.17f, 0.32f);
                    m.Branch(at, at + d * l, 0.012f, 0f, m.S.Bark * 1.05f, 0.4f, 3);
                    if (k == 1 || k == 3)
                    {
                        float w = m.D(0.2f, 0.28f);
                        m.Clump(at + d * l * 0.8f, new Vector3(w, w * m.D(0.55f, 0.75f), w * 0.9f), m.Vary(leaf, 0.14f), 15, 0.105f, 0.8f, 0.52f);
                    }
                }
            }
        }
    }
}
