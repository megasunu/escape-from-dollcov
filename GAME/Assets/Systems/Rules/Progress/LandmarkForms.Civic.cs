using System;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>놀이터와 공원, 길가의 건축물: 관람차, 회전목마, 미끄럼틀, 정류장, 석상, 분수, 등대, 풍차, 종루.</summary>
    public sealed partial class LandmarkForms
    {
        static (float x, float z) Ring(float deg, float r) => ((float)Math.Cos(deg * 0.0174533) * r, (float)Math.Sin(deg * 0.0174533) * r);

        // ── 관람차와 회전목마 ─────────────────────────────

        const float Hub = 8.2f, Rim = 6.2f;

        /// <summary>관람차의 받침: 판자 마당, 벌린 다리, 표 파는 집.</summary>
        void WheelStand()
        {
            var frame = Zone == MapLayout.Resort ? new Tint(0.78f, 0.76f, 0.7f) : new Tint(0.62f, 0.62f, 0.58f); var red = Zone == MapLayout.Resort ? new Tint(0.3f, 0.54f, 0.58f) : new Tint(0.6f, 0.25f, 0.2f);
            m.Box(0, 0.24f, 0, 12.6f, 0.48f, 3.8f, new Tint(0.5f, 0.38f, 0.28f), W, cut: 1.3f);
            if (!Far) for (int k = 0; k < 20; k++) m.Box(-5.98f + k * 0.63f, 0.495f, 0, 0.58f, 0.04f, 3.84f, new Tint(0.52f, 0.4f, 0.3f) * (0.88f + k * 5 % 7 * 0.04f), W, under: false);
            foreach (float z in Two)
            {
                foreach (float s in Two)
                {
                    m.Beam(V3(s * 3.7f, 0.45f, z * 1.6f), V3(s * 0.2f, Hub, z * 1.5f), 0.28f, 0.28f, frame, M, false, 1.3f); m.Box(s * 3.7f, 0.56f, z * 1.55f, 0.7f, 0.14f, 0.6f, Iron, M);
                    m.Beam(V3(s * 3.05f, 1.9f, z * 1.59f), V3(-s * 1.55f, 5.1f, z * 1.55f), 0.1f, 0.1f, frame * 0.85f);
                }
                m.Beam(V3(-3f, 2f, z * 1.59f), V3(3f, 2f, z * 1.59f), 0.15f, 0.15f, frame * 0.9f); m.Beam(V3(-1.55f, 5.1f, z * 1.55f), V3(1.55f, 5.1f, z * 1.55f), 0.15f, 0.15f, frame * 0.9f);
                m.Drum(0, Hub, z * 1.5f, new[] { 0.62f, -0.12f, 0.62f, 0.12f }, 12, Iron, M, red, z * 90f);
            }
            // 표 파는 집: 줄무늬 차양과 창구
            m.Box(4.9f, 1.35f, -1f, 1.4f, 1.75f, 1.4f, red, W, cut: 0.7f); m.Box(4.9f, 2.28f, -1f, 1.7f, 0.12f, 1.7f, frame, W);
            m.Box(4.9f, 1.55f, -1.71f, 0.9f, 0.7f, 0.04f, Dark, W); m.Box(4.9f, 1.16f, -1.78f, 1.1f, 0.06f, 0.22f, frame, W); m.Box(4.9f, 2.6f, -1.6f, 1.2f, 0.46f, 0.06f, White, W); m.Text("매표소", 4.9f, 2.6f, -1.635f, 0.3f, Front, red, W);
            if (!Far) for (int k = 0; k < 5; k++) m.Quad(V3(4.2f + k * 0.28f, 2.24f, -1.7f), V3(4.2f + k * 0.28f, 1.98f, -1.88f), V3(4.48f + k * 0.28f, 1.98f, -1.88f), V3(4.48f + k * 0.28f, 2.24f, -1.7f), V3(0, 1f, -1f), k % 2 == 0 ? red : White, P);
            // 조종 상자와 손잡이, 둘레 난간
            m.Box(-2.6f, 1f, -1.3f, 0.5f, 1f, 0.4f, Gold, M, cut: 0.5f); m.Rod(V3(-2.6f, 1.45f, -1.3f), V3(-2.45f, 2f, -1.35f), 0.03f, Iron); m.Ball(-2.45f, 2.02f, -1.35f, 0.12f, 0.12f, 0.12f, Red, M, 3, 5);
            m.Rail(new[] { V3(-6.2f, 0.5f, -1.8f), V3(-4.7f, 0.5f, -1.8f), V3(-3.2f, 0.5f, -1.8f) }, 0.9f, red, M, V % 2); m.Rail(new[] { V3(-6.2f, 0.5f, 1.8f), V3(-3f, 0.5f, 1.8f), V3(0, 0.5f, 1.8f), V3(3f, 0.5f, 1.8f), V3(6.2f, 0.5f, 1.8f) }, 0.9f, red, M, 1);
        }

        /// <summary>도는 바퀴: 두 겹 테와 살, 둘레의 알전구. 객실은 따로 매단다.</summary>
        void BigWheel()
        {
            var frame = Zone == MapLayout.Resort ? new Tint(0.78f, 0.76f, 0.7f) : new Tint(0.66f, 0.65f, 0.6f); var red = Zone == MapLayout.Resort ? new Tint(0.3f, 0.54f, 0.58f) : new Tint(0.6f, 0.25f, 0.2f);
            int n = 16;
            foreach (float z in Two)
            {
                for (int k = 0; k < n; k++)
                {
                    var (ax, ay) = Ring(k * 22.5f, 1f); var (bx, by) = Ring(k * 22.5f + 22.5f, 1f);
                    m.Beam(V3(ax * Rim, Hub + ay * Rim, z * 0.93f), V3(bx * Rim, Hub + by * Rim, z * 0.93f), 0.15f, 0.15f, red);
                    if (!Far) m.Beam(V3(ax * 5.3f, Hub + ay * 5.3f, z * 0.93f), V3(bx * 5.3f, Hub + by * 5.3f, z * 0.93f), 0.08f, 0.08f, frame);
                    if (!Far) m.Beam(V3(k % 2 == 0 ? ax * 5.3f : ax * Rim, Hub + (k % 2 == 0 ? ay * 5.3f : ay * Rim), z * 0.93f), V3(k % 2 == 0 ? bx * Rim : bx * 5.3f, Hub + (k % 2 == 0 ? by * Rim : by * 5.3f), z * 0.93f), 0.06f, 0.06f, frame * 0.9f);
                    if (k % 2 == 0) m.Beam(V3(ax * 0.4f, Hub + ay * 0.4f, z * 1.1f), V3(ax * Rim, Hub + ay * Rim, z * 0.93f), 0.1f, 0.1f, frame);
                    if (!Far) m.Ball(ax * 6.3f, Hub + ay * 6.3f, z * 1.02f, 0.18f, 0.18f, 0.18f, (k * 3 + V) % 7 == 2 ? Dark * 2f : Lamp, M, 3, 5);
                }
            }
            for (int k = 0; k < n; k += Far ? 2 : 1) { var (x, y) = Ring(k * 22.5f, Rim); m.Beam(V3(x, Hub + y, -0.93f), V3(x, Hub + y, 0.93f), 0.09f, 0.09f, frame); }
            for (int k = 0; k < 8; k++) { var (x, y) = Ring(k * 45f + 22.5f, Rim); m.Rod(V3(x, Hub + y, -1f), V3(x, Hub + y, 1f), 0.05f, Iron, M, 5); }   // 객실을 매다는 축
            m.Drum(0, Hub, 0, new[] { 0.42f, -1.7f, 0.42f, 1.7f }, 12, Iron, M, Iron, 90f);
            foreach (float z in Two) { m.Drum(0, Hub, z * 1.2f, new[] { 0.95f, -0.05f, 0.95f, 0.05f }, 14, red, M, Gold, z * 90f); m.Drum(0, Hub, z * 1.27f, new[] { 0.4f, 0f, 0.3f, 0.1f }, 8, Gold, M, Gold, z * 90f); }
        }

        /// <summary>관람차 객실 하나 (매단 축이 원점).</summary>
        public static void Cabin(LandMesh to, MapLayout zone, int k, bool far)
        {
            var m = new LandBrush(to, WearOf(zone), 300 + k, far) { Moving = true, Whole = M };
            var l = new[] { new Tint(0.6f, 0.25f, 0.2f), new Tint(0.25f, 0.43f, 0.45f), new Tint(0.74f, 0.57f, 0.26f), new Tint(0.37f, 0.41f, 0.57f) }; var c = l[k % 4]; var pole = new Tint(0.72f, 0.7f, 0.64f);
            m.Drum(0, -1.72f, 0, new[] { 0.5f, 0f, 0.72f, 0.2f, 0.76f, 0.78f }, 8, c, M, c * 0.5f, flat: true, turn: 22.5f); if (!far) m.Drum(0, -1.4f, 0, new[] { 0.775f, 0f, 0.785f, 0.14f }, 8, White, M, flat: true, turn: 22.5f);
            m.Drum(0, -0.24f, 0, new[] { 0.9f, 0f, 0.86f, 0.1f, 0.1f, 0.42f }, 8, c * 0.9f, M, flat: true, turn: 22.5f); m.Drum(0, -0.24f, 0, new[] { 0.01f, 0.02f, 0.9f, 0f }, 8, c * 0.6f, M, turn: 22.5f);
            for (int i = 0; i < 4; i++) { var (x, z) = Ring(i * 90f + 45f, 0.72f); m.Beam(V3(x, -0.95f, z), V3(x, -0.2f, z), 0.07f, 0.07f, pole); }
            m.Box(0, 0.06f, 0, 0.1f, 0.3f, 2f, Iron, M);
        }

        void CarouselBase()
        {
            var wood = new Tint(0.5f, 0.36f, 0.26f);
            m.Drum(0, 0, 0, new[] { 3.76f, 0f, 3.76f, 0.3f, 3.66f, 0.38f }, 20, wood, W, wood * 1.15f);
            if (!Far) for (int k = 0; k < 20; k++) { var (x, z) = Ring(k * 18f + 9f, 3.74f); m.Box(x, 0.17f, z, 0.05f, 0.24f, 0.5f, k % 2 == 0 ? Red : White, W, 0, -k * 18f - 9f); }
        }

        /// <summary>도는 회전목마: 거울 붙은 기둥, 줄무늬 지붕, 말 아홉 마리와 빈 쇠막대 하나.</summary>
        void CarouselTop()
        {
            var cream = Zone == MapLayout.Woods ? new Tint(0.7f, 0.66f, 0.54f) : new Tint(0.84f, 0.77f, 0.62f); var red = Zone == MapLayout.Resort ? new Tint(0.28f, 0.5f, 0.54f) : Zone == MapLayout.Residential ? new Tint(0.66f, 0.34f, 0.36f) : Zone == MapLayout.Woods ? new Tint(0.44f, 0.24f, 0.2f) : new Tint(0.62f, 0.24f, 0.2f);
            m.Drum(0, 0.4f, 0, new[] { 3.4f, 0f, 3.4f, 0.05f }, 20, cream * 0.8f, W, cream * 0.72f);
            m.Drum(0, 0.45f, 0, new[] { 1.1f, 0f, 1.1f, 0.3f, 0.9f, 0.34f, 0.9f, 2.9f, 1.15f, 3.2f }, 12, cream, P, flat: true);
            for (int k = 0; k < 6; k++) { var (x, z) = Ring(k * 60f + 15f, 0.885f); var n = V3(x, 0, z); m.Box(x, 2f, z, 0.05f, 1.8f, 0.42f, Gold, M, 0, -k * 60f - 15f); m.Mark(x * 1.036f, 2f, z * 1.036f, 0.32f, 1.6f, n, (k + V) % 5 == 1 ? Dark * 2f : new Tint(0.5f, 0.6f, 0.62f), M); }
            // 지붕: 부채꼴 천과 물결 처마, 처마의 알전구
            const int N = 16; var apex = V3(0, 5.3f, 0);
            for (int k = 0; k < N; k++)
            {
                float a = k * 22.5f; var (x0, z0) = Ring(a, 3.9f); var (x1, z1) = Ring(a + 22.5f, 3.9f); var c = k % 2 == 0 ? cream : red;
                Vector3 p = V3(x0, 3.95f, z0), q = V3(x1, 3.95f, z1), mid = (p + q) * 0.5f; var n = Vector3.Normalize(V3(mid.X, 2.8f * 3.9f / 1.35f, mid.Z));
                if (!Far && k == V * 3 + 1) m.Plate(new[] { Vector3.Lerp(p, apex, 0.45f), apex, q, Vector3.Lerp(p, q, 0.5f) }, n, c, P); else m.Plate(new[] { p, apex, q }, n, c, P);
                m.Plate(new[] { p, q, V3(0, 3.95f, 0) }, Down, c * 0.55f, P);
                var out2 = Vector3.Normalize(V3(mid.X, 0, mid.Z));
                if (Far) { m.Quad(V3(x0, 3.55f, z0), p, q, V3(x1, 3.55f, z1), out2, k % 2 == 0 ? Gold : cream, P); continue; }
                m.Plate(new[] { p, q, V3(x1, 3.7f, z1), Vector3.Lerp(V3(x0, 3.5f, z0), V3(x1, 3.5f, z1), 0.7f), Vector3.Lerp(V3(x0, 3.5f, z0), V3(x1, 3.5f, z1), 0.3f), V3(x0, 3.7f, z0) }, out2, k % 2 == 0 ? Gold : cream, P);
                m.Plate(new[] { p, q, V3(x1, 3.7f, z1), V3(x0, 3.7f, z0) }, -out2, cream * 0.6f, P);
                m.Ball(x0 * 1.01f, 3.95f, z0 * 1.01f, 0.13f, 0.13f, 0.13f, (k * 5 + V) % 6 == 1 ? Dark * 2f : Lamp, P, 3, 5);
            }
            m.Drum(0, 5.2f, 0, new[] { 0.5f, 0f, 0.4f, 0.2f, 0.12f, 0.5f, 0.2f, 0.62f, 0.02f, 0.9f }, 10, Gold, M);
            for (int k = 0; k < 10; k++)
            {
                float a = k * 36f + V * 11f, up = 1f + k % 3 * 0.22f; var (x, z) = Ring(a, 2.6f);
                m.Rod(V3(x, 0.45f, z), V3(x, 3.95f, z), 0.035f, Gold, M, 5);
                if (k == 4) continue;   // 말이 떨어져 나간 막대
                var coat = k % 3 == 0 ? cream : k % 3 == 1 ? new Tint(0.4f, 0.28f, 0.22f) : new Tint(0.68f, 0.66f, 0.64f); var mane = k % 3 == 1 ? Dark * 1.6f : red;
                m.Place(x, up, z, 0, -a);
                m.Ball(0, 0, 0, 0.36f, 0.42f, 1.04f, coat, P, 4, 7);
                m.Beam(V3(0, 0.08f, 0.38f), V3(0, 0.58f, 0.62f), 0.17f, 0.24f, coat, P); m.Beam(V3(0, 0.66f, 0.5f), V3(0, 0.44f, 0.96f), 0.15f, 0.19f, coat, P, true);
                m.Box(0, 0.22f, -0.04f, 0.34f, 0.1f, 0.36f, red, P, under: false);
                if (!Far) { m.Beam(V3(0, 0.2f, 0.28f), V3(0, 0.76f, 0.5f), 0.05f, 0.14f, mane, P); m.Beam(V3(0, 0.1f, -0.46f), V3(0, -0.28f, -0.72f), 0.07f, 0.09f, mane, P, true); foreach (float s in Two) { m.Box(s * 0.05f, 0.76f, 0.54f, 0.035f, 0.12f, 0.05f, coat, P); m.Mark(s * 0.078f, 0.6f, 0.68f, 0.05f, 0.05f, V3(s, 0, 0), Dark, P); } }
                foreach (float e in Two) foreach (float s in Two) { bool raise = e > 0 && s > 0; m.Beam(V3(s * 0.1f, -0.1f, e * 0.34f), V3(s * 0.11f, -0.42f, e * (raise ? 0.74f : 0.5f)), 0.09f, 0.1f, coat * 0.92f, P); if (!Far) m.Beam(V3(s * 0.11f, -0.42f, e * (raise ? 0.74f : 0.5f)), V3(s * 0.11f, -0.62f, e * (raise ? 0.56f : 0.72f)), 0.07f, 0.08f, coat * 0.8f, P, true); }
                m.Place();
            }
        }

        // ── 놀이터 ─────────────────────────────

        /// <summary>물놀이 미끄럼틀 탑.</summary>
        void SlideTower()
        {
            var tube = V % 2 == 0 ? new Tint(0.8f, 0.54f, 0.2f) : new Tint(0.25f, 0.52f, 0.62f); var frame = new Tint(0.76f, 0.77f, 0.75f); var wood = new Tint(0.55f, 0.42f, 0.3f);
            foreach (float x in new[] { -2f, 0.2f }) foreach (float z in new[] { 1.8f, 4f }) { m.Box(x, 2.9f, z, 0.17f, 5.8f, 0.17f, frame, M, cut: 1.3f); m.Box(x, 0.1f, z, 0.36f, 0.2f, 0.36f, Cement, K); }
            foreach (float z in new[] { 1.8f, 4f }) { m.Beam(V3(-2f, 0.9f, z), V3(0.2f, 4.3f, z), 0.08f, 0.08f, frame * 0.9f); if (!Far) m.Beam(V3(0.2f, 0.9f, z), V3(-2f, 4.3f, z), 0.08f, 0.08f, frame * 0.9f); }
            foreach (float x in new[] { -2f, 0.2f }) m.Beam(V3(x, 2.5f, 1.8f), V3(x, 2.5f, 4f), 0.09f, 0.09f, frame * 0.9f);
            m.Box(-0.9f, 4.55f, 2.9f, 2.6f, 0.14f, 2.6f, wood, W, cut: 0.9f);
            m.Rail(new[] { V3(0.25f, 4.62f, 4.05f), V3(-2.05f, 4.62f, 4.05f), V3(-2.05f, 4.62f, 1.75f) }, 0.95f, frame); m.Rail(new[] { V3(0.25f, 4.62f, 4.05f), V3(0.25f, 4.62f, 3.3f) }, 0.95f, frame);
            // 줄무늬 고깔 지붕
            for (int k = 0; k < 8; k++) { var (x0, z0) = Ring(k * 45f, 1.95f); var (x1, z1) = Ring(k * 45f + 45f, 1.95f); Vector3 a = V3(-0.9f + x0, 5.75f, 2.9f + z0), b = V3(-0.9f + x1, 5.75f, 2.9f + z1), t = V3(-0.9f, 6.85f, 2.9f); var n = V3(x0 + x1, 3.4f, z0 + z1); m.Plate(new[] { a, t, b }, n, k % 2 == 0 ? tube : White, P); m.Plate(new[] { a, t, b }, -n, tube * 0.5f, P); }
            m.Ball(-0.9f, 6.9f, 2.9f, 0.26f, 0.26f, 0.26f, Gold, M);
            // 계단: 디딤판과 옆판, 손잡이
            int steps = Far ? 7 : 13; for (int k = 0; k < steps; k++) { float t = (k + 0.5f) / steps; m.Box(-1.5f, 0.15f + t * 4.4f, -1.35f + t * 3.05f, 0.96f, 0.06f, 0.28f, wood * (0.9f + k % 3 * 0.08f), W); }
            foreach (float x in new[] { -2f, -1f }) { m.Beam(V3(x, 0.05f, -1.45f), V3(x, 4.55f, 1.7f), 0.07f, 0.24f, frame); m.Beam(V3(x, 0.95f, -1.45f), V3(x, 5.45f, 1.7f), 0.05f, 0.05f, frame); if (!Far) for (int k = 0; k < 5; k++) { float t = k / 4f; m.Beam(V3(x, 0.05f + t * 4.5f, -1.45f + t * 3.15f), V3(x, 0.95f + t * 4.5f, -1.45f + t * 3.15f), 0.04f, 0.04f, frame); } }
            // 휘어 내려오는 대롱: 마디마다 이음테가 있고, 아가리는 벌어졌다
            int parts = Far ? 9 : 18; var l = new Vector3[parts + 1];
            for (int k = 0; k <= parts; k++) { float t = k / (float)parts, a = (-10f + 160f * t) * 0.01745f; l[k] = V3(0.6f + (float)Math.Sin(a) * 1.25f, 4.95f - 4.35f * (float)Math.Pow(t, 0.85f), 2.5f - 6.1f * t); }
            m.Pipe(l, 0.52f, 10, tube, P, k => k / 3 % 2 == 0 ? tube : tube * 0.86f);
            if (!Far) { for (int k = 3; k < parts; k += 4) m.Hoop(l[k], l[k + 1] - l[k - 1], 0.54f, 0.04f, 12, White, P, sides: 3); m.Hoop(l[0], l[1] - l[0], 0.52f, 0.07f, 12, White, P); m.Hoop(l[parts], l[parts] - l[parts - 1], 0.52f, 0.07f, 12, White, P); }
            foreach (int k in new[] { 0, parts }) { var d = Vector3.Normalize(k == 0 ? l[0] - l[1] : l[k] - l[k - 1]); var u = Vector3.Normalize(Vector3.Cross(Up, d)); var v = Vector3.Cross(d, u); var disc = new Vector3[10]; for (int i = 0; i < 10; i++) { var (c, s) = Ring(i * 36f, 0.5f); disc[i] = l[k] - d * 0.05f + u * c + v * s; } m.Plate(disc, d, Dark, P); }
            foreach (float t in new[] { 0.34f, 0.66f }) { var p = l[(int)(t * parts)]; m.Beam(V3(p.X, 0, p.Z), V3(p.X, p.Y - 0.45f, p.Z), 0.14f, 0.14f, frame); m.Box(p.X, p.Y - 0.5f, p.Z, 0.7f, 0.1f, 0.3f, frame, M); }
            // 물 대는 대롱과 안내판
            m.Pipe(new[] { V3(0.32f, 0.1f, 4.1f), V3(0.32f, 5.2f, 4.1f), V3(0.4f, 5.5f, 3.6f), V3(0.45f, 5.5f, 2.8f) }, 0.06f, 5, new Tint(0.3f, 0.45f, 0.55f)); m.Box(-0.9f, 5.2f, 1.72f, 1.3f, 0.5f, 0.05f, White, W); m.Text("한명씩", -0.9f, 5.2f, 1.69f, 0.34f, Front, tube * 0.8f, W);
        }

        void Swing()
        {
            var (a, b) = Toy();
            m.Rod(V3(-1.68f, 2.26f, 0), V3(1.68f, 2.26f, 0), 0.055f, a, M, 7);
            foreach (float x in Two)
            {
                foreach (float s in Two) { m.Rod(V3(x * 1.6f, 2.26f, s * 0.02f), V3(x * 1.62f, 0.02f, s * 0.64f), 0.045f, a, M, 6); if (!Far) m.Drum(x * 1.62f, 0f, s * 0.64f, new[] { 0.12f, 0f, 0.1f, 0.06f }, 6, Cement, K, Cement); }
                m.Rod(V3(x * 1.61f, 0.8f, -0.42f), V3(x * 1.61f, 0.8f, 0.42f), 0.03f, b); m.Ball(x * 1.69f, 2.26f, 0, 0.16f, 0.16f, 0.16f, b, M, 3, 6);
            }
            foreach (float x in Two)
            {
                // 한 자리는 줄이 끊겨 늘어지고, 나머지는 살짝 뒤로 밀려 있다
                bool cut = x > 0 && V == 1, tire = x > 0 && V == 3; float off = x * 0.06f;
                foreach (float e in Two)
                {
                    float px = x * 0.75f + e * 0.24f; m.Hoop(V3(px, 2.2f, 0), Right, 0.06f, 0.016f, 6, Steel, M, sides: 3);
                    if (cut && e > 0) { m.Rod(V3(px, 2.14f, 0), V3(px + 0.05f, 1.5f, 0.02f), 0.014f, Steel, M, 3); continue; }
                    if (tire) { m.Rod(V3(px, 2.14f, 0), V3(x * 0.75f + e * 0.2f, 0.86f, 0), 0.016f, new Tint(0.6f, 0.5f, 0.34f), W, 3); continue; }
                    m.Rod(V3(px, 2.14f, 0), V3(px, 0.58f, off), 0.014f, Steel, M, 3);
                }
                if (tire) m.Hoop(V3(x * 0.75f, 0.58f, 0), Front, 0.25f, 0.085f, 10, Dark * 1.7f, M, sides: 6);
                else m.Box(x * 0.75f + (cut ? -0.12f : 0f), cut ? 0.36f : 0.55f, off, 0.56f, 0.05f, 0.24f, Zone == MapLayout.Downtown ? Dark * 2f : Timber, W, 0, 0, cut ? 62f : 0f, 0.28f);
            }
            if (Far) return;
            foreach (float x in Two) m.Blot(x * 0.75f, 0.012f, 0, 0.62f, 0.66f, Up, new Tint(0.36f, 0.3f, 0.22f), K, V);
        }

        void Slide()
        {
            var (a, b) = Toy();
            m.Box(0, 1.35f, 1.3f, 0.95f, 0.09f, 1f, Timber, W);
            foreach (float x in Two)
            {
                foreach (float z in new[] { 0.85f, 1.75f }) m.Rod(V3(x * 0.44f, 0, z), V3(x * 0.44f, 2.2f, z), 0.045f, a, M, 6);
                // 둥글게 굽은 손잡이
                m.Pipe(new[] { V3(x * 0.44f, 2.18f, 0.85f), V3(x * 0.44f, 2.3f, 1.05f), V3(x * 0.44f, 2.3f, 1.55f), V3(x * 0.44f, 2.18f, 1.75f) }, 0.04f, 5, b); if (!Far) m.Rod(V3(x * 0.44f, 1.78f, 0.85f), V3(x * 0.44f, 1.78f, 1.75f), 0.025f, b);
                m.Beam(V3(x * 0.43f, 0.05f, 1.98f), V3(x * 0.43f, 1.36f, 1.78f), 0.05f, 0.07f, a);
            }
            for (int k = 0; k < 4; k++) m.Rod(V3(-0.42f, 0.28f + k * 0.28f, 1.95f - k * 0.045f), V3(0.42f, 0.28f + k * 0.28f, 1.95f - k * 0.045f), 0.032f, b, M, 5);
            // 미끄럼판: 아래에서 평평하게 눕고 가장자리가 섰다
            float[] zs = { 0.84f, 0.3f, -0.6f, -1.3f, -1.62f, -1.95f }, ys = { 1.4f, 1.18f, 0.73f, 0.38f, 0.28f, 0.27f }; var tin = new Tint(0.66f, 0.67f, 0.66f);
            for (int k = 0; k < 5; k++)
            {
                Vector3 P0(float x, float up = 0f) => V3(x, ys[k] + up, zs[k]); Vector3 P1(float x, float up = 0f) => V3(x, ys[k + 1] + up, zs[k + 1]);
                m.Quad(P0(-0.36f), P1(-0.36f), P1(0.36f), P0(0.36f), Up, tin, M, 0.5f, 0.2f); m.Quad(P0(-0.36f, -0.03f), P1(-0.36f, -0.03f), P1(0.36f, -0.03f), P0(0.36f, -0.03f), Down, tin * 0.6f, M);
                foreach (float x in Two) { m.Quad(P0(x * 0.4f, -0.05f), P0(x * 0.4f, 0.16f), P1(x * 0.4f, 0.16f), P1(x * 0.4f, -0.05f), V3(x, 0, 0), a, M); m.Quad(P0(x * 0.36f), P0(x * 0.36f, 0.16f), P1(x * 0.36f, 0.16f), P1(x * 0.36f), V3(-x, 0, 0), a * 0.85f, M); m.Quad(P0(x * 0.36f, 0.16f), P0(x * 0.4f, 0.16f), P1(x * 0.4f, 0.16f), P1(x * 0.36f, 0.16f), Up, b, M); }
            }
            m.Blot(0.05f, 0.965f, -0.1f, 0.4f, 0.6f, V3(0, 0.9f, -0.45f), StainOf, M, V);
            foreach (float x in Two) m.Rod(V3(x * 0.3f, 0, -0.95f), V3(x * 0.3f, 0.55f, -0.95f), 0.035f, a);
        }

        void JungleGym()
        {
            var (a, b) = Toy();
            if (V % 2 == 0)
            {
                // 둥근 지붕꼴: 고리 셋과 살 여덟
                float[] r = { 1.24f, 1.16f, 0.86f, 0.3f }, y = { 0.03f, 0.9f, 1.65f, 2.2f }; int n = 8;
                for (int k = 1; k < 4; k++) for (int i = 0; i < n; i++) { if (k == 2 && i == V + 1) continue; var (x0, z0) = Ring(i * 45f, r[k]); var (x1, z1) = Ring(i * 45f + 45f, r[k]); m.Rod(V3(x0, y[k], z0), V3(x1, y[k], z1), 0.034f, k == 2 ? b : a, M, 5); }
                for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) { var (x0, z0) = Ring(i * 45f, r[k]); var (x1, z1) = Ring(i * 45f, r[k + 1]); m.Rod(V3(x0, y[k], z0), V3(x1, y[k + 1], z1), 0.034f, i % 2 == 0 ? a : b, M, 5); }
                if (!Far) for (int i = 0; i < n; i++) { var (x, z) = Ring(i * 45f, r[1]); m.Ball(x, y[1], z, 0.12f, 0.12f, 0.12f, Steel, M, 3, 5); (x, z) = Ring(i * 45f + 22.5f, r[0] * 0.93f); var (x1, z1) = Ring(i * 45f, r[1]); m.Rod(V3(x1, y[1], z1), V3(x, 0.03f, z), 0.024f, a * 0.85f, M, 3); }
            }
            else
            {
                // 네모 칸을 쌓은 것: 한쪽 구석에 탑, 휘어진 막대 하나
                foreach (float x in new[] { -1.2f, 0f, 1.2f }) foreach (float z in new[] { -1.2f, 0f, 1.2f }) { float h = x <= 0 && z <= 0 ? 2.24f : 1.5f; m.Rod(V3(x, 0, z), V3(x, h, z), 0.034f, a, M, 5); }
                foreach (float y in new[] { 0.75f, 1.48f }) foreach (float s in new[] { -1.2f, 0f, 1.2f })
                { if (V == 3 && y > 1f && s > 1f) m.Pipe(new[] { V3(-1.2f, y, s), V3(-0.5f, y - 0.1f, s), V3(0.1f, y - 0.28f, s), V3(1.2f, y, s) }, 0.034f, 5, b); else m.Rod(V3(-1.2f, y, s), V3(1.2f, y, s), 0.034f, y > 1 ? b : a, M, 5); m.Rod(V3(s, y, -1.2f), V3(s, y, 1.2f), 0.034f, y > 1 ? b : a, M, 5); }
                foreach (float s in new[] { -1.2f, 0f }) { m.Rod(V3(-1.2f, 2.22f, s), V3(0, 2.22f, s), 0.034f, b, M, 5); m.Rod(V3(s, 2.22f, -1.2f), V3(s, 2.22f, 0), 0.034f, b, M, 5); }
                if (!Far) for (int k = 0; k < 4; k++) m.Rod(V3(0.35f + k * 0.17f, 1.48f, -1.2f), V3(0.35f + k * 0.17f, 1.48f, 0), 0.02f, b, M, 3);
            }
        }

        // ── 길가 ─────────────────────────────

        static readonly string[] s_Stops = { "인형병원앞", "옛시장", "태엽공원", "종점" };

        void BusStop()
        {
            var frame = Zone == MapLayout.Downtown ? new Tint(0.26f, 0.3f, 0.34f) : Zone == MapLayout.Resort ? new Tint(0.5f, 0.38f, 0.28f) : Zone == MapLayout.Factory ? new Tint(0.42f, 0.4f, 0.34f) : new Tint(0.27f, 0.4f, 0.37f);
            var accent = Zone == MapLayout.Downtown ? new Tint(0.2f, 0.42f, 0.58f) : Zone == MapLayout.Resort ? new Tint(0.74f, 0.44f, 0.28f) : new Tint(0.3f, 0.52f, 0.36f); var glass = new Tint(0.5f, 0.62f, 0.62f);
            // 지붕: 살짝 둥근 판과 홈통, 정류장 이름
            for (int k = 0; k < 4; k++) { float z0 = -0.72f + k * 0.36f, z1 = z0 + 0.36f, h0 = 2.44f + (k == 0 ? 0f : k == 1 ? 0.07f : 0.1f) - (k == 3 ? 0.03f : 0f), h1 = 2.44f + (k == 0 ? 0.07f : k == 1 ? 0.1f : k == 2 ? 0.07f : 0f); if (Far && k % 2 == 1) continue; if (Far) { z1 += 0.36f; h1 = k == 0 ? 2.54f : 2.44f; } m.Quad(V3(-1.82f, h0, z0), V3(-1.82f, h1, z1), V3(1.82f, h1, z1), V3(1.82f, h0, z0), Up, frame * 1.15f, M, 1f); }
            m.Quad(V3(-1.82f, 2.4f, -0.72f), V3(-1.82f, 2.4f, 0.72f), V3(1.82f, 2.4f, 0.72f), V3(1.82f, 2.4f, -0.72f), Down, frame * 0.8f, M);
            m.Box(0, 2.43f, -0.71f, 3.66f, 0.2f, 0.06f, accent, M, cut: 0.8f); m.Box(0, 2.42f, 0.7f, 3.66f, 0.12f, 0.06f, frame, M); foreach (float x in Two) m.Box(x * 1.81f, 2.45f, 0, 0.05f, 0.14f, 1.42f, frame, M);
            string name = s_Stops[V]; m.Text(name, 0, 2.43f, -0.745f, 0.15f, Front, White, M);
            m.Box(-0.9f, 2.37f, 0, 0.9f, 0.05f, 0.14f, V == 2 ? Dark * 2f : Lamp, P);
            foreach (float x in Two) foreach (float z in new[] { -0.6f, 0.62f }) { m.Box(x * 1.72f, 1.2f, z, 0.09f, 2.4f, 0.09f, frame, M, under: false); if (!Far) m.Box(x * 1.72f, 0.03f, z, 0.2f, 0.06f, 0.2f, Iron, M); }
            // 뒤 유리 세 장: 하나는 깨져 나갔다. 옆에도 한 장
            for (int k = 0; k < 3; k++)
            {
                float x = -1.13f + k * 1.13f; if (Far) { m.Box(x, 1.25f, 0.62f, 1.06f, 1.76f, 0.03f, glass, M); continue; }
                foreach (float y in new[] { 0.36f, 2.12f }) m.Box(x, y, 0.62f, 1.13f, 0.06f, 0.06f, frame, M); if (k < 2) m.Box(x + 0.565f, 1.24f, 0.62f, 0.05f, 1.76f, 0.05f, frame, M);
                if (k == V) { foreach (float z in Two) { m.Plate(new[] { V3(x - 0.54f, 0.4f, 0.62f + z * 0.01f), V3(x - 0.54f, 1.3f, 0.62f + z * 0.01f), V3(x - 0.3f, 0.75f, 0.62f + z * 0.01f), V3(x + 0.1f, 0.4f, 0.62f + z * 0.01f) }, V3(0, 0, z), glass, M, 0f); m.Plate(new[] { V3(x + 0.53f, 2.08f, 0.62f + z * 0.01f), V3(x + 0.53f, 1.3f, 0.62f + z * 0.01f), V3(x + 0.2f, 1.7f, 0.62f + z * 0.01f), V3(x - 0.2f, 2.08f, 0.62f + z * 0.01f) }, V3(0, 0, z), glass, M, 0f); } }
                else m.Box(x, 1.24f, 0.62f, 1.08f, 1.72f, 0.025f, glass, M, tex: 0f);
            }
            m.Box(1.72f, 1.24f, 0, 0.025f, 1.5f, 1.05f, glass * 0.95f, M, tex: 0f); m.Box(1.72f, 1.3f, 0, 0.04f, 0.1f, 1.1f, accent, M);
            // 긴 의자: 널 셋과 등받이, 널 하나는 빠졌다
            if (Far) m.Box(-0.3f, 0.48f, 0.3f, 2.3f, 0.05f, 0.46f, Timber, W); else for (int k = 0; k < 3; k++) if (k != V - 1) m.Box(-0.3f, 0.48f, 0.14f + k * 0.16f, 2.3f, 0.05f, 0.14f, Timber * (0.95f + k * 0.07f), W, tex: 0.7f); m.Box(-0.3f, 0.82f, 0.53f, 2.3f, 0.2f, 0.04f, Timber, W); foreach (float x in new[] { -1.25f, -0.3f, 0.65f }) { m.Box(x, 0.24f, 0.3f, 0.06f, 0.46f, 0.38f, frame, M); if (!Far) m.Beam(V3(x, 0.46f, 0.5f), V3(x, 0.95f, 0.56f), 0.05f, 0.05f, frame); }
            // 노선도와 벽보
            m.Box(1.28f, 1.36f, 0.57f, 0.7f, 1f, 0.05f, frame, M); m.Mark(1.28f, 1.36f, 0.54f, 0.6f, 0.9f, Front, new Tint(0.84f, 0.8f, 0.66f));
            if (!Far) { m.Mark(1.28f, 1.72f, 0.536f, 0.54f, 0.1f, Front, accent); for (int k = 0; k < 2; k++) { m.Mark(1.16f + k * 0.22f, 1.28f, 0.536f, 0.025f, 0.66f, Front, k == 0 ? Red : accent); for (int q = 0; q < 4; q++) m.Mark(1.16f + k * 0.22f, 1.02f + q * 0.17f, 0.532f, 0.06f, 0.06f, Front, Dark, P, 45f); } m.Mark(-1.3f, 1.5f, 0.598f, 0.4f, 0.54f, Front, new Tint(0.8f, 0.72f, 0.56f), P, V * 4f - 6f); m.Mark(-1.3f, 1.58f, 0.594f, 0.24f, 0.24f, Front, new Tint(0.5f, 0.34f, 0.32f), P, V * 4f - 6f); }
        }

        /// <summary>자동차 극장의 막: 앞(-z)이 희고 뒤는 버팀대. 판 몇 장이 떨어져 나갔다.</summary>
        void MovieScreen()
        {
            var beam = new Tint(0.34f, 0.36f, 0.37f); var sheet = new Tint(0.8f, 0.79f, 0.74f);
            foreach (float x in new[] { -7f, -2.4f, 2.4f, 7f })
            {
                m.Box(x, 4.4f, 0.25f, 0.26f, 8.8f, 0.26f, beam, M, cut: 1.5f); m.Beam(V3(x, 0.1f, 0.62f), V3(x, 4.6f, 0.36f), 0.14f, 0.14f, beam * 0.9f); if (!Far) for (int k = 0; k < 4; k++) m.Beam(V3(x, 0.8f + k * 0.95f, 0.58f - k * 0.055f), V3(x, 1.3f + k * 0.95f, 0.3f), 0.06f, 0.06f, beam * 0.9f);
            }
            for (int k = 0; k < 3; k++) { float x0 = k == 0 ? -7f : k == 1 ? -2.4f : 2.4f, x1 = k == 0 ? -2.4f : k == 1 ? 2.4f : 7f; m.Beam(V3(x0, 2.4f, 0.3f), V3(x1, 5.6f, 0.3f), 0.1f, 0.1f, beam * 0.9f); m.Beam(V3(x1, 5.6f, 0.3f), V3(x0, 8.6f, 0.3f), 0.1f, 0.1f, beam * 0.9f); }
            foreach (float y in new[] { 2.4f, 5.6f, 8.6f }) m.Box(0, y, 0.12f, 15.8f, 0.2f, 0.16f, beam, M, cut: 2f);
            for (int ix = 0; ix < 6; ix++) for (int iy = 0; iy < 3; iy++)
            {
                int k = (ix * 5 + iy * 7 + V * 3) % 19; float x = -6.65f + ix * 2.66f, y = 3.4f + iy * 2.2f; if (k == 0) continue;
                if (k == 7) { m.Box(x + 0.2f, y - 0.3f, -0.1f, 2.62f, 2.16f, 0.06f, sheet * 0.9f, P, 4f, 0, 9f, 1.1f); continue; }   // 못 하나에 걸린 판
                m.Box(x, y, -0.02f, 2.62f, 2.16f, 0.07f, sheet * (0.9f + k * 0.006f), P, cut: 1.1f); if (k % 3 == 1) m.Streak(x - 0.9f + k * 0.11f, y + 1.06f, -0.058f, 0.22f + k % 4 * 0.05f, 0.9f + k % 5 * 0.24f, Front, sheet * 0.78f, P);
            }
            // 남은 영화의 자국처럼 바랜 글과 총알 구멍
            m.Text("다음상영", -1.4f, 7.3f, -0.062f, 1.1f, Front, sheet * 0.72f, P); if (!Far) for (int k = 0; k < 9; k++) m.Blot(2f + k * 37 % 50 * 0.09f, 3.2f + k * 23 % 40 * 0.06f, -0.06f, 0.14f, 0.14f, Front, Dark, P, k);
            m.Box(0, 9f, -0.05f, 16f, 0.16f, 0.5f, beam, M, cut: 2f); foreach (float x in Two) m.Box(x * 7.95f, 5.5f, 0, 0.14f, 7f, 0.3f, beam, M);
            m.Box(0, 1.2f, 0, 15.8f, 2.2f, 0.2f, new Tint(0.46f, 0.32f, 0.27f), Br, cut: 1.1f); m.Box(0, 0.12f, 0, 15.9f, 0.24f, 0.34f, Cement, K); m.Box(0, 2.28f, -0.14f, 15.8f, 0.08f, 0.5f, Timber, W);
            m.Text("자동차극장", 0, 1.35f, -0.105f, 0.9f, Front, White, Br); m.Ladder(V3(5.2f, 0.3f, 0.36f), V3(5.2f, 8.7f, 0.36f), V3(0.2f, 0, 0), Back, false, Steel * 0.6f);
        }

        // ── 석상과 분수 ─────────────────────────────

        /// <summary>돌로 깎은 인형: 치마와 몸, 머리칼과 리본. 발이 y 에 놓인다. 키는 1.75 × s.</summary>
        void StoneDoll(float x, float y, float z, float s, float yaw, Tint c, int pose, bool headless)
        {
            m.Place(x, y, z, 0, yaw);
            m.Drum(0, 0, 0, new[] { 0.4f * s, 0f, 0.43f * s, 0.06f * s, 0.34f * s, 0.4f * s, 0.16f * s, 0.84f * s }, Far ? 7 : 10, c, R, flat: false);
            if (!Far) for (int k = 0; k < 5; k++) { var (px, pz) = Ring(k * 72f + 20f, 1f); m.Beam(V3(px * 0.4f * s, 0.05f * s, pz * 0.4f * s), V3(px * 0.17f * s, 0.8f * s, pz * 0.17f * s), 0.05f * s, 0.05f * s, c * 0.86f, R); }
            m.Drum(0, 0.82f * s, 0, new[] { 0.15f * s, 0f, 0.2f * s, 0.24f * s, 0.17f * s, 0.36f * s, 0.06f * s, 0.42f * s, 0.055f * s, 0.5f * s }, 8, c, R, c);
            // 팔: 모은 손, 품에 안은 작은 인형, 들어 올린 손, 늘어뜨린 팔
            foreach (float k in Two)
            {
                var sh = V3(k * 0.19f * s, 1.14f * s, 0); bool up = pose == 2 && k > 0; var el = up ? V3(0.34f * s, 1.34f * s, -0.06f * s) : pose == 3 ? V3(k * 0.28f * s, 0.94f * s, 0.02f * s) : V3(k * 0.27f * s, 0.95f * s, -0.08f * s);
                var ha = up ? V3(0.3f * s, 1.66f * s, -0.1f * s) : pose == 3 ? V3(k * 0.33f * s, 0.74f * s, -0.05f * s) : V3(k * 0.03f * s, 0.99f * s, -0.24f * s);
                if (pose == 3 && k < 0 && V == 3) { m.Rod(sh, Vector3.Lerp(sh, el, 0.5f), 0.055f * s, c, R, 5); continue; }   // 떨어진 팔
                m.Rod(sh, el, 0.055f * s, c, R, 5); m.Rod(el, ha, 0.045f * s, c, R, 5); m.Ball(ha.X, ha.Y, ha.Z, 0.11f * s, 0.11f * s, 0.11f * s, c, R, 3, 5);
            }
            if (pose == 1 && !Far) { m.Ball(0.04f * s, 1.2f * s, -0.25f * s, 0.15f * s, 0.16f * s, 0.15f * s, c * 1.06f, R, 3, 6); m.Drum(-0.02f * s, 0.94f * s, -0.26f * s, new[] { 0.1f * s, 0f, 0.05f * s, 0.2f * s }, 6, c * 0.95f, R); }
            if (pose == 2) m.Drum(0.3f * s, 1.62f * s, -0.1f * s, new[] { 0.05f * s, 0f, 0.12f * s, 0.1f * s, 0.12f * s, 0.13f * s }, 7, Zone == MapLayout.Resort ? Gold : c * 0.8f, R, Dark);
            if (headless) { m.Drum(0, 1.32f * s, 0, new[] { 0.055f * s, 0f, 0.03f * s, 0.04f * s }, 6, c * 1.15f, R, c * 1.15f); m.Place(); return; }
            float hy = 1.5f * s; m.Ball(0, hy, 0, 0.38f * s, 0.4f * s, 0.38f * s, c * 1.04f, R, 5, 8);
            m.Ball(0, hy + 0.05f * s, 0.05f * s, 0.44f * s, 0.4f * s, 0.4f * s, c * 0.84f, R, Far ? 3 : 4, 8); foreach (float k in Two) m.Rod(V3(k * 0.19f * s, hy, 0.05f * s), V3(k * 0.24f * s, hy - 0.42f * s, 0.06f * s), 0.06f * s, c * 0.84f, R, 5);
            foreach (float k in Two) { m.Mark(k * 0.075f * s, hy - 0.02f * s, -0.187f * s, 0.06f * s, 0.085f * s, V3(k * 0.35f, 0, -1f), c * 0.42f, R); if (!Far) m.Plate(new[] { V3(0, hy + 0.2f * s, -0.07f * s), V3(k * 0.2f * s, hy + 0.3f * s, -0.07f * s), V3(k * 0.2f * s, hy + 0.14f * s, -0.07f * s) }, Front, c * 1.1f, R); }
            m.Streak(0.075f * s, hy - 0.06f * s, -0.19f * s, 0.035f * s, 0.16f * s, V3(0.25f, 0, -1f), c * 0.55f, R);
            m.Place();
        }

        /// <summary>인형 추모상 (지도에 수백 개라 가볍게 그린다). 높이는 방 천장(3.2m)보다 낮다.</summary>
        void Statue()
        {
            var c = Stone;
            m.Box(0, 0.14f, 0, 2f, 0.28f, 2f, c * 0.78f, R, cut: 0.9f); m.Box(0, 0.34f, 0, 1.56f, 0.14f, 1.56f, c * 0.86f, R);
            m.Box(0, 0.78f, 0, 1.06f, 0.76f, 1.06f, c * 0.92f, R, cut: 0.6f); m.Box(0, 1.18f, 0, 1.24f, 0.1f, 1.24f, c * 0.84f, R);
            // 이름판과 이끼, 모서리가 깨진 자리
            m.Mark(0, 0.8f, -0.536f, 0.72f, 0.42f, Front, Zone == MapLayout.Resort || Zone == MapLayout.Downtown ? Gold * 0.8f : c * 0.66f, M); m.Text(V == 0 ? "기억하며" : V == 1 ? "잘자요" : V == 2 ? "새벽까지" : "이름없이", 0, 0.86f, -0.542f, 0.13f, Front, V % 2 == 0 ? White : Dark * 2f, M); if (!Far) m.Mark(0, 0.7f, -0.542f, 0.44f, 0.025f, Front, White * 0.8f, M);
            m.Blot(0.4f, 1.235f, 0.36f, 0.5f, 0.4f, Up, WearOf(Zone).Stain[(int)R], R, V); m.Blot(-0.45f, 0.5f, -0.537f, 0.4f, 0.3f, Front, WearOf(Zone).Stain[(int)R], R, V + 2); m.Blot(-0.6f, 0.285f, 0.7f, 0.6f, 0.4f, Up, WearOf(Zone).Stain[(int)R], R, V + 5);
            StoneDoll(0, 1.23f, 0, 0.98f, V == 1 ? 12f : V == 3 ? -10f : 0f, c * 1.05f, V, V == 3);
            if (V != 3) return;
            // 떨어진 머리가 받침 위에 놓여 있다
            m.Ball(0.62f, 0.56f, -0.62f, 0.36f, 0.36f, 0.38f, c, R, 4, 7, 20f, 35f, 70f); m.Ball(0.66f, 0.6f, -0.58f, 0.38f, 0.34f, 0.36f, c * 0.82f, R, 3, 7, 20f, 35f, 70f);
        }

        /// <summary>분수: 여덟모 물받이, 조개 같은 윗그릇, 꼭대기 조각. 늪에서는 물이 썩고 고원에서는 얼었다.</summary>
        void Fountain()
        {
            var c = Stone; var water = Zone == MapLayout.Marsh || Zone == MapLayout.Woods ? new Tint(0.2f, 0.27f, 0.15f) : Zone == MapLayout.Snow ? new Tint(0.7f, 0.78f, 0.84f) : Zone == MapLayout.Resort ? new Tint(0.26f, 0.52f, 0.56f) : new Tint(0.19f, 0.29f, 0.3f);
            m.Drum(0, 0, 0, new[] { 1.54f, 0f, 1.5f, 0.1f, 1.42f, 0.14f, 1.42f, 0.46f }, 8, c * 0.88f, R, flat: true, turn: 22.5f);
            m.Drum(0, 0.46f, 0, new[] { 1.42f, 0f, 1.54f, 0.04f, 1.54f, 0.14f }, 8, c, R, flat: true, turn: 22.5f); m.Drum(0, 0.6f, 0, new[] { 1.54f, 0f, 1.24f, 0f, 1.24f, -0.14f }, 8, c * 1.05f, R, flat: true, turn: 22.5f);
            m.Drum(0, 0.5f, 0, new[] { 1.25f, 0f, 1.25f, 0.03f }, 8, water, P, water, turn: 22.5f, tex: 0f);
            if (!Far) for (int k = 0; k < 8; k += 2) { var (x, z) = Ring(k * 45f + 45f, 1.325f); m.Mark(x, 0.3f, z, 0.44f, 0.2f, V3(x, 0, z), c * 0.7f, R); }
            m.Drum(0, 0.5f, 0, new[] { 0.34f, 0f, 0.32f, 0.08f, 0.16f, 0.16f, 0.2f, 0.4f, 0.14f, 0.52f }, 8, c, R);
            m.Drum(0, 1f, 0, new[] { 0.16f, 0f, 0.46f, 0.1f, 0.66f, 0.22f, 0.68f, 0.28f }, 12, c * 1.04f, R, water * 1.1f);
            m.Drum(0, 1.28f, 0, new[] { 0.12f, 0f, 0.09f, 0.12f, 0.15f, 0.2f, 0.04f, 0.34f }, 7, c, R); if (V % 2 == 0) m.Ball(0, 1.62f, 0, 0.2f, 0.2f, 0.2f, c, R, 3, 6);
            bool dry = Zone == MapLayout.Factory || Zone == MapLayout.Port || V == 3;
            // 흘러내리는 물줄기나 고드름
            if (!dry) for (int k = 0; k < 6; k++) { var (x, z) = Ring(k * 60f + 15f, 0.67f); m.Beam(V3(x, 1.26f, z), V3(x * 1.06f, Zone == MapLayout.Snow ? 0.8f + k % 3 * 0.1f : 0.53f, z * 1.06f), 0.05f, 0.03f, Zone == MapLayout.Snow ? new Tint(0.82f, 0.9f, 0.95f) : water * 1.7f, P); }
            if (!Far) { for (int k = 0; k < 4; k++) { var (x, z) = Ring(k * 97f + V * 20f, 0.95f); m.Mark(x, 0.534f + k * 0.001f, z, 0.14f, 0.1f, Up, k % 2 == 0 ? new Tint(0.45f, 0.38f, 0.2f) : Gold * 0.8f, P, k * 33f); } m.Blot(0.7f, 0.606f, 1.15f, 0.5f, 0.22f, Up, WearOf(Zone).Stain[(int)R], R, V); }
        }

        /// <summary>기념탑: 네모뿔 돌기둥에 새긴 글과 금, 붙은 동판.</summary>
        void Obelisk()
        {
            var c = Stone;
            m.Box(0, 0.2f, 0, 3f, 0.4f, 3f, c * 0.82f, K, cut: 1f); m.Box(0, 0.58f, 0, 2.4f, 0.36f, 2.4f, c * 0.9f, K); m.Box(0, 1.28f, 0, 1.66f, 1.04f, 1.66f, c, K, cut: 0.6f); m.Box(0, 1.86f, 0, 1.84f, 0.14f, 1.84f, c * 0.86f, K);
            m.Drum(0, 1.93f, 0, new[] { 0.93f, 0f, 0.84f, 1.5f, 0.75f, 3.1f, 0.66f, 4.7f, 0.58f, 6.1f }, 4, c, R, flat: true, turn: 45f); m.Drum(0, 8.03f, 0, new[] { 0.58f, 0f, 0.02f, 0.85f }, 4, Zone == MapLayout.Resort || Zone == MapLayout.Downtown ? Gold : c * 1.1f, R, flat: true, turn: 45f);
            // 세로로 새긴 글 (앞과 뒤)
            string word = Zone == MapLayout.Snow ? "눈의벽" : Zone == MapLayout.Marsh ? "물의날" : Zone == MapLayout.Downtown ? "첫태엽" : "인형혼";
            for (int k = 0; k < 3; k++) foreach (float z in Two) { float y = 6.4f - k * 1.15f, half = 0.66f - (y - 1.93f) * 0.0405f; m.Text(word.Substring(k, 1), 0, y, z * (half + 0.012f), 0.56f, V3(0, 0, z), c * 0.5f, R); }
            m.Box(0, 1.3f, -0.84f, 1.1f, 0.7f, 0.05f, new Tint(0.44f, 0.36f, 0.22f), M, cut: 0.5f); m.Text("잊지않으리", 0, 1.42f, -0.87f, 0.16f, Front, Gold * 1.2f, M); m.Streak(-0.3f, 0.96f, -0.836f, 0.14f, 0.3f, Front, new Tint(0.3f, 0.44f, 0.36f), K);
            foreach (float x in Two) { m.Drum(x * 1f, 0.76f, -1f, new[] { 0.14f, 0f, 0.1f, 0.06f, 0.16f, 0.3f }, 7, c * 0.9f, K, Dark); m.Hoop(V3(x * 0.84f, 1.36f, 0), V3(x, 0, 0), 0.26f, 0.05f, 10, new Tint(0.3f, 0.36f, 0.22f), R); }
            if (!Far) { var q = V3(0.25f, 5.6f, -0.53f); for (int k = 0; k < 6; k++) { var n = q + V3(k % 2 == 0 ? 0.13f : -0.17f, -0.4f, -0.0165f); m.Rod(q, n, 0.016f, c * 0.35f, R, 3); q = n; } }
            m.Blot(0.55f, 2.3f, -0.66f, 0.3f, 0.5f, Front, c * 0.6f, R, V); m.Blot(-0.9f, 0.765f, 0.8f, 0.7f, 0.6f, Up, WearOf(Zone).Stain[(int)K], K, V);
        }

        // ── 등대, 풍차, 정자, 종루 ─────────────────────────────

        void Lighthouse()
        {
            var white = new Tint(0.82f, 0.81f, 0.76f); var red = new Tint(0.6f, 0.22f, 0.18f);
            m.Drum(0, 0, 0, new[] { 2.5f, 0f, 2.42f, 0.7f, 2.2f, 0.8f }, 14, new Tint(0.5f, 0.49f, 0.46f), R, new Tint(0.5f, 0.49f, 0.46f));
            m.Drum(0, 0.8f, 0, new[] { 2.06f, 0f, 1.98f, 1.06f, 1.9f, 2.1f, 1.82f, 3.16f, 1.74f, 4.2f, 1.67f, 5.25f, 1.6f, 6.3f, 1.53f, 7.35f, 1.47f, 8.4f, 1.42f, 9.45f, 1.38f, 10.5f }, 18, white, K, band: k => k / 2 % 2 == 0 ? white : red);
            for (int k = 0; k < 10; k++) { float a = k * 0.63f + 0.3f, y = 10.8f - k * 37 % 50 * 0.12f, r = 2.1f - (y - 0.8f) * 0.066f; m.Streak((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r, 0.3f, 1.2f + k % 3 * 0.5f, V3((float)Math.Cos(a), 0.07f, (float)Math.Sin(a)), new Tint(0.6f, 0.44f, 0.36f), K); }
            m.Box(0, 1.85f, -2f, 1.24f, 2.3f, 0.3f, white * 0.86f, K); m.Box(0, 1.8f, -2.16f, 0.96f, 2f, 0.06f, new Tint(0.3f, 0.4f, 0.44f), M); m.Box(0.3f, 1.8f, -2.21f, 0.06f, 0.2f, 0.06f, Steel, M); for (int k = 0; k < 3; k++) m.Box(0, 0.7f - k * 0.22f, -2.3f - k * 0.1f, 1.5f, 0.2f, 0.3f, Cement, K);
            foreach (var (y, a) in new[] { (4.4f, 250f), (6.6f, 300f), (8.9f, 250f), (5.5f, 70f) }) { float r = 2.06f - (y - 0.8f) * 0.0655f; var (x, z) = Ring(a, r); m.Box(x, y, z, 0.66f, 0.96f, 0.14f, white * 0.8f, K, 0, -a - 90f); m.Window(x * 1.045f, y, z * 1.045f, 0.44f, 0.72f, V3(x, 0, z), Iron, M, 2, y > 8f); }
            m.Drum(0, 11.1f, 0, new[] { 1.38f, 0f, 2.15f, 0.34f, 2.2f, 0.36f, 2.2f, 0.5f }, 16, white * 0.9f, K, Iron * 1.3f); if (!Far) for (int k = 0; k < 8; k++) { var (x, z) = Ring(k * 45f, 1f); m.Beam(V3(x * 1.4f, 10.7f, z * 1.4f), V3(x * 2.05f, 11.4f, z * 2.05f), 0.1f, 0.14f, white * 0.8f, K); }
            int n = Far ? 8 : 14; var ring = new Vector3[n + 1]; for (int k = 0; k <= n; k++) { var (x, z) = Ring(k * 360f / n, 2.1f); ring[k] = V3(x, 11.6f, z); } m.Rail(ring, 0.95f, red, M, 4);
            // 등롱: 유리 살과 렌즈, 둥근 지붕, 풍향계
            m.Drum(0, 11.6f, 0, new[] { 1.1f, 0f, 1.1f, 0.5f }, 10, white, K, Dark, flat: true); m.Drum(0, 12.1f, 0, new[] { 0.34f, 0f, 0.5f, 0.4f, 0.5f, 0.9f, 0.34f, 1.3f }, 10, new Tint(1f, 0.86f, 0.55f), P, Gold, tex: 0f);
            for (int k = 0; k < 10; k++) { var (x, z) = Ring(k * 36f, 1.06f); m.Beam(V3(x, 12.05f, z), V3(x, 13.6f, z), 0.08f, 0.08f, Iron); if (Far) continue; var (x1, z1) = Ring(k * 36f + 36f, 1.06f); m.Beam(V3(x, 12.1f, z), V3(x1, 13.5f, z1), 0.035f, 0.035f, Iron); }
            m.Drum(0, 13.55f, 0, new[] { 1.3f, 0f, 1.34f, 0.12f, 1.05f, 0.5f, 0.55f, 0.8f, 0.14f, 0.94f }, 12, red, M); m.Drum(0, 13.56f, 0, new[] { 0.02f, 0.01f, 1.3f, 0f }, 12, Dark * 2f, M); m.Ball(0, 14.6f, 0, 0.34f, 0.34f, 0.34f, Gold, M); m.Rod(V3(0, 14.7f, 0), V3(0, 15.5f, 0), 0.035f, Iron); m.Box(0.1f, 15.2f, 0, 0.8f, 0.05f, 0.05f, Gold * 0.8f, M, 0, 30f);
            m.Rod(V3(-1.5f, 1f, 1.5f), V3(-0.95f, 11.4f, 0.95f), 0.05f, Steel * 0.7f);
        }

        /// <summary>풍차의 몸: 돌 받침, 널을 두른 여덟모 몸통, 돌출 마루, 모자 지붕.</summary>
        void Windmill()
        {
            var plank = Zone == MapLayout.Marsh ? new Tint(0.44f, 0.42f, 0.34f) : Zone == MapLayout.Woods ? new Tint(0.48f, 0.37f, 0.27f) : new Tint(0.72f, 0.66f, 0.56f); var cap = Zone == MapLayout.Residential ? new Tint(0.5f, 0.26f, 0.2f) : new Tint(0.36f, 0.28f, 0.24f); var stone = Stone * 0.9f;
            m.Drum(0, 0, 0, new[] { 2.5f, 0f, 2.42f, 0.7f, 2.36f, 1.2f }, 8, stone, R, stone * 1.1f, flat: true, turn: 22.5f);
            m.Drum(0, 1.2f, 0, Far ? new[] { 2.2f, 0f, 1.5f, 6.6f } : new[] { 2.2f, 0f, 2.06f, 1.32f, 1.92f, 2.64f, 1.78f, 3.96f, 1.64f, 5.28f, 1.5f, 6.6f }, 8, plank, W, flat: true, turn: 22.5f, tex: 0.8f);
            for (int k = 0; k < 8; k++) { var (x, z) = Ring(k * 45f + 22.5f, 1f); m.Beam(V3(x * 2.22f, 1.2f, z * 2.22f), V3(x * 1.52f, 7.8f, z * 1.52f), 0.12f, 0.12f, cap, W); }
            if (!Far) foreach (float y in new[] { 2.5f, 3.9f, 5.3f, 6.6f }) { float r = 2.2f - (y - 1.2f) * 0.106f; m.Drum(0, y, 0, new[] { r, -0.05f, r + 0.05f, -0.02f, r + 0.02f, 0.06f }, 8, plank * 0.78f, W, flat: true, turn: 22.5f); }
            // 문과 창, 떨어진 널 자리
            m.Box(0, 2.1f, -2.04f, 1.16f, 2.1f, 0.2f, cap, W); m.Box(0, 2.08f, -2.15f, 0.92f, 1.9f, 0.06f, plank * 0.7f, W); if (!Far) foreach (float y in new[] { 1.5f, 2.6f }) m.Box(-0.05f, y, -2.19f, 0.8f, 0.09f, 0.03f, Iron, M); for (int k = 0; k < 4; k++) m.Box(0, 0.98f - k * 0.26f, -2.38f - k * 0.02f, 1.2f, 0.24f, 0.24f, stone, R);
            m.Window(0, 4.5f, -1.72f, 0.66f, 0.8f, V3(0, 0.1f, -1f), cap, W, 2, V % 2 == 1); m.Window(0, 6.3f, -1.53f, 0.56f, 0.62f, V3(0, 0.1f, -1f), cap, W, 2, false); m.Window(1.72f, 4.5f, 0, 0.66f, 0.8f, V3(1f, 0.1f, 0), cap, W, 2, false); m.Window(-1.72f, 4.5f, 0, 0.66f, 0.8f, V3(-1f, 0.1f, 0), cap, W, 2, V == 2);
            m.Blot(1.24f, 3.2f, -1.28f, 0.8f, 0.36f, V3(0.7f, 0.1f, -0.7f), Dark * 1.5f, W, V); m.Blot(-1.2f, 5.6f, 1.14f, 0.6f, 0.44f, V3(-0.7f, 0.1f, 0.7f), Dark * 1.5f, W, V + 3);
            // 둘레 마루와 난간
            m.Drum(0, 3.35f, 0, new[] { 2f, 0f, 2.66f, 0.08f, 2.66f, 0.16f }, 8, plank * 0.8f, W, plank * 0.9f, flat: true, turn: 22.5f);
            var ring = new Vector3[9]; for (int k = 0; k < 9; k++) { var (x, z) = Ring(k * 45f + 22.5f, 2.58f); ring[k] = V3(x, 3.5f, z); } m.Rail(ring, 0.75f, cap, W, V + 1, 0.07f);
            if (!Far) for (int k = 0; k < 8; k++) { var (x, z) = Ring(k * 45f + 22.5f, 1f); m.Beam(V3(x * 2.1f, 2.5f, z * 2.1f), V3(x * 2.55f, 3.38f, z * 2.55f), 0.08f, 0.08f, cap, W); }
            // 모자 지붕: 널이 몇 장 빠졌다. 뒤에 방향 돌리는 꼬리대
            m.Drum(0, 7.75f, 0, new[] { 1.72f, 0f, 1.78f, 0.12f, 1.4f, 0.75f, 0.8f, 1.35f, 0.24f, 1.66f }, 8, cap, T, flat: true, turn: 22.5f); m.Drum(0, 7.76f, 0, new[] { 0.02f, 0.02f, 1.72f, 0f }, 8, cap * 0.6f, W, turn: 22.5f); m.Blot(0.55f, 8.86f, -0.94f, 0.7f, 0.44f, V3(0.5f, 0.9f, -0.8f), Dark, T, V); m.Drum(0, 9.4f, 0, new[] { 0.2f, 0f, 0.04f, 0.5f }, 6, Iron, M);
            m.Beam(V3(0, 8f, 1.5f), V3(0, 3.9f, 2.9f), 0.14f, 0.14f, cap, W, true); m.Drum(0, 7.6f, -2.1f, new[] { 0.3f, -0.8f, 0.2f, -0.2f, 0.16f, 0.7f }, 8, Iron, M, Iron, -90f);
        }

        /// <summary>도는 날개 넷: 격자 살에 낡은 천이 남았다. 하나는 천이 거의 다 찢겼다.</summary>
        void Sails()
        {
            var cap = new Tint(0.4f, 0.31f, 0.25f); var cloth = Zone == MapLayout.Marsh ? new Tint(0.6f, 0.58f, 0.46f) : White;
            for (int k = 0; k < 4; k++)
            {
                m.Place(0, 7.6f, -2.7f, 0, 0, k * 90f + 20f + V * 9f);
                m.Beam(V3(0, 0, 0), V3(0, 4.85f, 0), 0.15f, 0.13f, cap, W, true); m.Beam(V3(0.9f, 1.25f, 0.02f), V3(0.9f, 4.7f, 0.02f), 0.06f, 0.06f, cap, W); m.Beam(V3(0.45f, 1.25f, 0.02f), V3(0.45f, 4.7f, 0.02f), 0.05f, 0.05f, cap, W);
                for (int j = 0; j < (Far ? 4 : 8); j++) { float y = 1.25f + j * (Far ? 1.15f : 0.49f); m.Beam(V3(-0.12f, y, 0), V3(0.94f, y, 0.02f), 0.06f, 0.06f, cap, W, true); }
                bool torn = (k + V) % 4 == 1;
                float top = torn ? 2.2f : 4.7f; m.Leaf(V3(0.05f, 1.25f, 0.06f), V3(0.05f, top, 0.06f), V3(0.9f, torn ? 1.7f : top - (k == V ? 0.9f : 0f), 0.1f), V3(0.9f, 1.25f, 0.1f), Front, cloth * (0.92f + k * 0.03f), P, 0.9f);
                if (!torn && !Far) m.Blot(0.5f, 2.3f + k * 0.5f, 0.07f, 0.4f, 0.5f, Front, cloth * 0.6f, P, k);
            }
            m.Place(); m.Drum(0, 7.6f, -2.7f, new[] { 0.32f, -0.16f, 0.32f, 0.16f, 0.14f, 0.28f }, 8, Iron, M, Iron, -90f);
        }

        /// <summary>정자: 마루와 여섯모 기와지붕. 서까래와 처마 밑 살, 이가 빠진 기와가 보인다.</summary>
        void Gazebo()
        {
            var tile = Zone == MapLayout.Resort ? new Tint(0.3f, 0.45f, 0.46f) : Zone == MapLayout.Downtown ? new Tint(0.3f, 0.33f, 0.38f) : Wild ? new Tint(0.36f, 0.4f, 0.3f) : new Tint(0.5f, 0.3f, 0.25f); var frame = Zone == MapLayout.Downtown ? new Tint(0.6f, 0.28f, 0.22f) : new Tint(0.72f, 0.68f, 0.59f); var floor = new Tint(0.5f, 0.4f, 0.29f);
            m.Drum(0, 0, 0, new[] { 3.95f, 0f, 3.95f, 0.06f }, 6, new Tint(0.54f, 0.53f, 0.49f), R, new Tint(0.54f, 0.53f, 0.49f)); m.Drum(0, 0.06f, 0, new[] { 3.6f, 0f, 3.6f, 0.05f }, 6, floor, W, floor);
            if (!Far) for (int k = 0; k < 9; k++) { float z = -2.72f + k * 0.68f, half = Math.Min(3.5f, 3.55f - Math.Abs(z) * 0.577f); m.Mark(0, 0.113f, z, half * 2f, 0.03f, Up, floor * 0.55f, W); }
            Vector3 C(int k, float r, float y) { var (x, z) = Ring(k * 60f, r); return V3(x, y, z); }
            for (int k = 0; k < 6; k++)
            {
                m.Beam(C(k, 3.66f, 3.56f), C(k + 1, 3.66f, 3.56f), 0.2f, 0.2f, frame, W, false, 1.2f);
                // 살짝 들린 처마: 세 마디로 꺾인 비탈, 마디마다 기왓골
                float[] r = { 4.05f, 3.2f, 2f, 0.62f }, y = { 3.64f, 3.86f, 4.32f, 5.02f }; var n = C(k, 1f, 0) + C(k + 1, 1f, 0);
                for (int j = 0; j < 3; j++)
                {
                    var face = Vector3.Normalize(n + Up * (2f + (2 - j) * 1.4f)); Vector3 a = C(k, r[j], y[j] + (j == 0 ? 0.12f : 0f)), b = C(k, r[j + 1], y[j + 1]), c = C(k + 1, r[j + 1], y[j + 1]), d = C(k + 1, r[j], y[j] + (j == 0 ? 0.12f : 0f)); m.Quad(a, b, c, d, face, tile, T, 0.95f, 0.9f); m.Beam(a, b, 0.17f, 0.15f, tile * 0.78f, T);
                    if (!Far) for (int q = 1; q < 6; q++) { float t = q / 6f; if (j == 0 && (q + k + V) % 9 == 4) continue; var lo = Vector3.Lerp(a, d, t); m.Rod(lo + Up * (j == 0 ? -0.03f : 0.01f), Vector3.Lerp(b, c, t) + Up * 0.01f, 0.045f, tile * 0.88f, T, 3); }
                }
                m.Quad(C(k, 4.02f, 3.66f), C(k, 0.5f, 4.6f), C(k + 1, 0.5f, 4.6f), C(k + 1, 4.02f, 3.66f), -Up, floor * 0.7f, W); if (!Far) { m.Beam(C(k, 3.6f, 3.72f), C(k, 0.5f, 4.55f), 0.14f, 0.14f, frame * 0.85f, W); for (int q = 1; q < 4; q++) m.Beam(Vector3.Lerp(C(k, 3.9f, 3.66f), C(k + 1, 3.9f, 3.66f), q / 4f), Vector3.Lerp(C(k, 0.9f, 4.44f), C(k + 1, 0.9f, 4.44f), q / 4f), 0.08f, 0.08f, frame * 0.85f, W); }
                m.Beam(C(k, 4.02f, 3.7f), C(k + 1, 4.02f, 3.7f), 0.09f, 0.14f, tile * 0.66f, T);
                // 처마 밑의 살창 띠 (한 칸은 떨어졌다)
                if (!Far && k != V) { m.Beam(C(k, 3.62f, 3.24f), C(k + 1, 3.62f, 3.24f), 0.06f, 0.06f, frame, W); for (int q = 1; q < 8; q++) m.Beam(Vector3.Lerp(C(k, 3.62f, 3.24f), C(k + 1, 3.62f, 3.24f), q / 8f), Vector3.Lerp(C(k, 3.62f, 3.47f), C(k + 1, 3.62f, 3.47f), q / 8f), 0.035f, 0.035f, frame, W); }
            }
            m.Drum(0, 5f, 0, new[] { 0.7f, 0f, 0.5f, 0.14f, 0.2f, 0.3f, 0.26f, 0.42f, 0.02f, 0.72f }, 6, Zone == MapLayout.Downtown || Zone == MapLayout.Resort ? Gold : tile * 0.8f, M);
            m.Blot(1.9f, 4.36f, 1.1f, 0.6f, 0.5f, V3(0.87f, 2.4f, 0.5f), floor * 0.5f, T, V);
        }

        /// <summary>교회 지붕 위의 종루: 네 기둥 사이에 종이 매달리고 뾰족지붕에 십자가가 섰다.</summary>
        void BellTower(float rise)
        {
            var wall = Zone == MapLayout.Marsh ? new Tint(0.62f, 0.62f, 0.52f) : new Tint(0.82f, 0.77f, 0.68f); var roof = Zone == MapLayout.Marsh ? new Tint(0.3f, 0.36f, 0.3f) : new Tint(0.27f, 0.31f, 0.4f); float b = rise - 0.9f, t = rise + 0.5f;
            m.Box(0, (b + t) * 0.5f, 0, 2f, t - b, 2f, wall, P, cut: 0.7f); m.Box(0, t, 0, 2.24f, 0.16f, 2.24f, wall * 0.8f, P);
            foreach (float x in Two) foreach (float z in Two) m.Box(x * 0.84f, t + 0.95f, z * 0.84f, 0.3f, 1.8f, 0.3f, wall, P, cut: 0.9f);
            for (int s = 0; s < 4; s++)
            {
                // 아치와 낮은 난간, 둥근 창
                m.Place(0, 0, 0, 0, s * 90f); m.Box(0, t + 1.72f, -0.84f, 1.4f, 0.26f, 0.26f, wall, P); foreach (float x in Two) m.Beam(V3(x * 0.7f, t + 1.2f, -0.84f), V3(x * 0.3f, t + 1.6f, -0.84f), 0.24f, 0.14f, wall * 0.95f, P); m.Box(0, t + 0.3f, -0.9f, 1.4f, 0.08f, 0.12f, wall * 0.8f, P); if (!Far) for (int k = 0; k < 5; k++) m.Box(-0.5f + k * 0.25f, t + 0.18f, -0.9f, 0.08f, 0.2f, 0.08f, wall * 0.9f, P);
                m.Streak(0.5f, t - 0.1f, -1.006f, 0.24f, 0.9f, Front, wall * 0.78f, P);
            }
            m.Place();
            m.Beam(V3(-0.84f, t + 1.62f, 0), V3(0.84f, t + 1.62f, 0), 0.16f, 0.16f, Timber, W); m.Drum(0, t + 0.66f, 0, new[] { 0.46f, 0f, 0.38f, 0.14f, 0.28f, 0.4f, 0.24f, 0.66f, 0.1f, 0.82f }, 12, new Tint(0.52f, 0.44f, 0.24f), M); m.Drum(0, t + 0.66f, 0, new[] { 0.2f, 0.5f, 0.44f, 0.01f }, 10, Dark * 1.5f, M); m.Rod(V3(0, t + 1.1f, 0), V3(0.05f, t + 0.56f, 0.03f), 0.03f, Iron); m.Ball(0.05f, t + 0.54f, 0.03f, 0.13f, 0.13f, 0.13f, Iron, M, 3, 5);
            m.Box(0, t + 1.92f, 0, 2.3f, 0.14f, 2.3f, wall * 0.84f, P); m.Drum(0, t + 1.98f, 0, new[] { 1.72f, 0f, 1.16f, 0.6f, 0.62f, 1.6f, 0.05f, 2.9f }, 4, roof, T, flat: true, turn: 45f); m.Blot(0.25f, t + 2.95f, -0.64f, 0.4f, 0.5f, V3(0, 0.5f, -1f), Dark * 1.5f, T, 2);
            m.Ball(0, t + 4.9f, 0, 0.2f, 0.2f, 0.2f, Gold, M); m.Beam(V3(0, t + 4.8f, 0), V3(0.04f, t + 6f, 0), 0.08f, 0.08f, Gold * 0.85f, M, true); m.Beam(V3(-0.33f, t + 5.58f, 0), V3(0.36f, t + 5.64f, 0), 0.08f, 0.08f, Gold * 0.85f, M, true);
        }

        /// <summary>돌다리 난간: 기둥 사이의 작은 돌기둥과 덮개돌. 덮개 한 토막은 떨어져 나갔다.</summary>
        void BridgeWall(float len)
        {
            var c = Stone; int bays = Math.Max(2, (int)Math.Round(len / 2.6f)); float bay = len / bays; int lost = V % bays;
            m.Box(0, 0.14f, 0, len, 0.28f, 0.44f, c * 0.84f, R, cut: 1.4f);
            for (int k = 0; k <= bays; k++)
            {
                float x = -len * 0.5f + k * bay; bool end = k == 0 || k == bays;
                m.Box(x, 0.52f, 0, end ? 0.64f : 0.48f, 1.04f, end ? 0.64f : 0.5f, c * 0.94f, R, cut: 0.6f); m.Box(x, 1.08f, 0, end ? 0.78f : 0.6f, 0.1f, end ? 0.78f : 0.6f, c * 1.06f, R);
                if (end) { if (Zone == MapLayout.Resort || Zone == MapLayout.Downtown || Zone == MapLayout.Residential) { m.Drum(x, 1.12f, 0, new[] { 0.16f, 0f, 0.1f, 0.1f }, 6, c, R); m.Ball(x, 1.38f, 0, 0.4f, 0.4f, 0.4f, c * 1.05f, R, 4, 8); } else m.Drum(x, 1.12f, 0, new[] { 0.34f, 0f, 0.04f, 0.26f }, 4, c * 0.96f, R, flat: true, turn: 45f); }
                if (k == bays) break;
                float mid = x + bay * 0.5f, span = bay - 0.5f; bool solid = Wild || Zone == MapLayout.Factory;
                if (k == lost) { m.Box(mid - span * 0.3f, 0.86f, 0, span * 0.4f, 0.14f, 0.4f, c * 1.04f, R, 0, 0, -3f); m.Box(mid + span * 0.2f, 0.38f, 0.02f, 0.4f, 0.22f, 0.34f, c, R, 12f, 24f, 9f); }
                else m.Box(mid, 0.88f, 0, span, 0.14f, 0.42f, c * 1.06f, R);
                if (solid) { m.Box(k == lost ? mid - span * 0.22f : mid, 0.54f, 0, k == lost ? span * 0.56f : span, 0.54f, 0.3f, c * 0.92f, R, cut: 0.9f); m.Blot(mid - 0.3f, 0.5f, -0.155f, 0.6f, 0.4f, Front, WearOf(Zone).Stain[(int)R], R, k); continue; }
                int n = Math.Max(2, (int)(span / 0.42f)); for (int i = 0; i < n; i++) { if (k == lost && i > n / 2) break; float bx = mid - span * 0.5f + (i + 0.5f) * span / n; m.Drum(bx, 0.28f, 0, new[] { 0.08f, 0f, 0.115f, 0.2f, 0.06f, 0.42f, 0.1f, 0.54f }, 6, c, R); }
            }
        }
    }
}
