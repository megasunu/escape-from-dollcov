using System;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>일터의 큰 건축물: 기중기, 물탱크, 전파 탑, 굴뚝과 가마, 망루와 관제탑, 저장 탱크.</summary>
    public sealed partial class LandmarkForms
    {
        /// <summary>부두의 문형 기중기. 팔은 바다(-z) 쪽으로 뻗고, 받침 다리 넷만 사람을 막는다.</summary>
        void Crane()
        {
            var c = V % 3 == 0 ? new Tint(0.78f, 0.56f, 0.16f) : V % 3 == 1 ? new Tint(0.66f, 0.3f, 0.2f) : new Tint(0.34f, 0.5f, 0.56f);
            foreach (float x in Two)
            {
                foreach (float z in Two)
                {
                    float px = x * 3.5f, pz = z * 2.5f;
                    // 위로 갈수록 가늘어지는 다리와 덧댄 판, 바퀴 달린 받침
                    m.Box(px, 0.34f, pz, 0.8f, 0.52f, 0.8f, Iron * 0.8f, M);
                    if (!Far) foreach (float k in Two) foreach (float s in Two) m.Drum(px + s * 0.33f, 0.2f, pz + k * 0.22f, new[] { 0.19f, -0.07f, 0.19f, 0.07f }, 10, Steel * 0.7f, M, Steel, 0f, 0f, s * -90f);
                    m.Box(px, 6.3f, pz, 0.56f, 11.4f, 0.56f, c, M, cut: 1.1f);
                    if (!Far) for (int k = 0; k < 5; k++) m.Box(px, 1.5f + k * 2.3f, pz, 0.62f, 0.16f, 0.62f, c * 0.8f, M);
                    // 발치의 검은 줄무늬
                    for (int k = 0; k < 3; k++) { float y = 0.8f + k * 0.36f; m.Mark(px, y, pz - 0.285f, 0.54f, 0.16f, Front, Dark, M, 0f); m.Mark(px, y, pz + 0.285f, 0.54f, 0.16f, Back, Dark, M); m.Mark(px - 0.285f, y, pz, 0.54f, 0.16f, Left, Dark, M); m.Mark(px + 0.285f, y, pz, 0.54f, 0.16f, Right, Dark, M); }
                    m.Streak(px + 0.1f, 4.8f, pz - 0.29f, 0.2f, 1.6f, Front, Drip(c), M);
                    m.Beam(V3(px, 10.4f, pz), V3(px - x * 1.5f, 11.95f, pz), 0.3f, 0.3f, c * 0.92f);
                }
                // 옆 뼈대: 가로대와 어긋난 가새
                m.Beam(V3(x * 3.5f, 5f, -2.5f), V3(x * 3.5f, 5f, 2.5f), 0.36f, 0.4f, c * 0.92f);
                m.Beam(V3(x * 3.5f, 5.2f, -2.4f), V3(x * 3.5f, 11.8f, 2.4f), 0.18f, 0.18f, c * 0.85f); m.Beam(V3(x * 3.5f, 5.2f, 2.4f), V3(x * 3.5f, 11.8f, -2.4f), 0.18f, 0.18f, c * 0.85f);
                // 위 틀의 세로 들보
                m.Box(x * 3.5f, 12.4f, 0, 0.7f, 0.9f, 6.2f, c, M, cut: 1.5f); m.Box(x * 1.1f, 12.4f, 0, 0.4f, 0.7f, 6f, c * 0.92f, M);
            }
            foreach (float z in Two) m.Box(0, 12.4f, z * 2.6f, 8.6f, 0.86f, 0.6f, c * 0.96f, M, cut: 1.5f);
            m.Text((V + 1) + "호기", 0, 12.42f, -2.915f, 0.62f, Front, White, M); m.Text((V + 1) + "호기", 0, 12.42f, 2.915f, 0.62f, Back, White, M);
            // 둘레 발판과 난간, 다리를 타는 사다리
            m.Box(0, 12.9f, 0, 8.8f, 0.07f, 6.6f, Steel * 0.6f, M, under: false);
            m.Rail(new[] { V3(-4.35f, 12.94f, -3.2f), V3(-1.4f, 12.94f, -3.2f) }, 1f, c * 0.9f); m.Rail(new[] { V3(1.4f, 12.94f, -3.2f), V3(4.35f, 12.94f, -3.2f), V3(4.35f, 12.94f, 0f), V3(4.35f, 12.94f, 3.2f), V3(1.4f, 12.94f, 3.2f) }, 1f, c * 0.9f, M, V % 2 == 0 ? 2 : -1);
            m.Ladder(V3(-3.9f, 2.7f, 2.5f), V3(-3.9f, 13.6f, 2.5f), V3(0, 0, 0.22f), Left, true, Steel * 0.7f);
            // 팔: 네모 격자. 바다 쪽 끝은 하늘에 걸린다
            const float Top = 14.5f, Bot = 13.2f, Hw = 0.65f, Z0 = 7f, Z1 = -20f;
            int bays = Far ? 7 : 14; float step = (Z1 - Z0) / bays;
            foreach (float x in Two) { m.Beam(V3(x * Hw, Bot, Z0), V3(x * Hw, Bot, Z1), 0.2f, 0.26f, c, M, true, 1.9f); m.Beam(V3(x * Hw, Top, Z0), V3(x * Hw, Top, Z1 + 1.6f), 0.16f, 0.16f, c, M, true, 1.9f); m.Beam(V3(x * Hw, Top, Z1 + 1.6f), V3(x * Hw, Bot, Z1), 0.14f, 0.14f, c); }
            for (int k = 0; k <= bays; k++)
            {
                float z = Z0 + step * k; bool last = k == bays;
                foreach (float x in Two)
                {
                    if (!last) m.Beam(V3(x * Hw, k % 2 == 0 ? Bot : Top, z), V3(x * Hw, k % 2 == 0 ? Top : Bot, z + step), 0.1f, 0.1f, c * 0.88f);
                    if (!Far && !last) m.Beam(V3(x * Hw, Bot, z), V3(x * Hw, Top, z), 0.08f, 0.08f, c * 0.88f);
                }
                if (!Far || k % 2 == 0) m.Beam(V3(-Hw, Bot, z), V3(Hw, Bot, z), 0.12f, 0.12f, c * 0.9f);
                if (!last && !Far) { m.Beam(V3(-Hw, Top, z), V3(Hw, Top, z), 0.08f, 0.08f, c * 0.88f); m.Beam(V3(k % 2 == 0 ? -Hw : Hw, Bot, z), V3(k % 2 == 0 ? Hw : -Hw, Bot, z + step), 0.07f, 0.07f, c * 0.84f); }
            }
            // 팔을 잡아 주는 마룻대와 당김줄
            foreach (float x in Two)
            {
                m.Beam(V3(x * 1.1f, 12.8f, 2.2f), V3(x * 0.25f, 18.6f, 0.6f), 0.24f, 0.24f, c); m.Beam(V3(x * 1.1f, 12.8f, -1.2f), V3(x * 0.25f, 18.6f, 0.6f), 0.2f, 0.2f, c);
                m.Rod(V3(x * 0.3f, 18.5f, 0.6f), V3(x * Hw, Top, -9.5f), 0.045f, Iron); m.Rod(V3(x * 0.3f, 18.6f, 0.6f), V3(x * Hw, Top, -18f), 0.045f, Iron); m.Rod(V3(x * 0.3f, 18.5f, 0.6f), V3(x * Hw, Top, 6.6f), 0.045f, Iron);
            }
            m.Beam(V3(-0.5f, 18.6f, 0.6f), V3(0.5f, 18.6f, 0.6f), 0.3f, 0.3f, c, M, true); m.Beam(V3(-0.72f, 15.8f, 1.45f), V3(0.72f, 15.8f, 1.45f), 0.14f, 0.14f, c * 0.9f);
            m.Drum(0, 18.6f, 0.6f, new[] { 0.42f, -0.08f, 0.42f, 0.08f }, 12, Iron, M, Iron * 1.2f, 0f, 0f, 90f);
            m.Ball(0, 19f, 0.6f, 0.24f, 0.26f, 0.24f, Red, M);
            // 평형추, 감개 집, 조종실
            m.Box(0, 12.9f, 6.3f, 1.9f, 1.5f, 1.3f, Cement, K, cut: 0.8f); m.Streak(0.4f, 13.5f, 6.96f, 0.3f, 1f, Back, Drip(Cement), K);
            m.Box(2.75f, 13.85f, 0.9f, 2.3f, 1.8f, 2.9f, new Tint(0.58f, 0.6f, 0.57f), M, cut: 0.9f); m.Box(2.75f, 14.82f, 0.9f, 2.5f, 0.1f, 3.1f, Iron, M);
            for (int k = 0; k < 3; k++) m.Box(3.92f, 13.6f + k * 0.22f, 0.5f, 0.05f, 0.12f, 1f, Iron, M, 0, 0, 20f);
            m.Window(2.75f, 14f, -0.55f, 1.1f, 0.7f, Front, Iron, M, 2, V % 2 == 1);
            m.Box(-1.75f, 12.55f, -4.1f, 1.5f, 1.9f, 1.7f, White * 0.92f, M, cut: 0.9f); m.Box(-1.75f, 13.56f, -4.1f, 1.7f, 0.12f, 1.9f, c * 0.8f, M); m.Box(-0.85f, 13.4f, -4.1f, 0.5f, 0.2f, 0.3f, c, M);
            m.Window(-1.75f, 12.6f, -4.96f, 1.25f, 1.2f, Front, Iron, M, 2, V % 3 == 2); m.Window(-2.51f, 12.7f, -4.1f, 1.2f, 0.9f, Left, Iron, M, 2, false); m.Beam(V3(-1.75f, 13.5f, -3.4f), V3(-1.75f, 12.7f, -2.8f), 0.16f, 0.16f, c);
            // 대차와 도르래, 쇠줄 넷, 갈고리
            m.Box(0, 13f, -13f, 1.5f, 0.24f, 1.5f, Iron, M);
            foreach (float z in Two) { m.Drum(0, 12.95f, -13f + z * 0.42f, new[] { 0.26f, -0.06f, 0.26f, 0.06f }, 10, Steel * 0.8f, M, Steel * 0.8f, 0f, 0f, 90f); foreach (float x in Two) m.Rod(V3(x * 0.16f, 12.9f, -13f + z * 0.42f), V3(x * 0.16f, 8.35f, -13f + z * 0.2f), 0.032f, Steel * 0.5f, M, 3); }
            m.Box(0, 8.1f, -13f, 0.62f, 0.7f, 0.8f, Gold, M); foreach (float x in Two) m.Drum(x * 0.34f, 8.15f, -13f, new[] { 0.26f, -0.03f, 0.26f, 0.03f }, 10, Iron, M, Iron * 1.3f, 0f, 0f, x * -90f);
            m.Rod(V3(0, 7.8f, -13f), V3(0, 7.45f, -13f), 0.08f, Iron); m.Hoop(V3(0, 7.18f, -13f), Right, 0.26f, 0.07f, 8, Rust, M, -40f, 200f, 5);
            for (int k = 0; k < 2; k++) m.Box(k * 1.6f - 0.8f, 12.95f, -3.3f, 0.36f, 0.3f, 0.24f, Lamp, P, 25f);
        }

        /// <summary>네 다리로 선 물탱크.</summary>
        void WaterTower()
        {
            var frame = Zone == MapLayout.Snow ? new Tint(0.44f, 0.46f, 0.48f) : Tint.Mix(Paint, Rust, 0.3f);
            var body = Zone == MapLayout.Woods ? new Tint(0.38f, 0.46f, 0.38f) : Zone == MapLayout.Marsh ? new Tint(0.5f, 0.52f, 0.45f) : Zone == MapLayout.Snow ? new Tint(0.7f, 0.38f, 0.26f) : Zone == MapLayout.Downtown ? new Tint(0.52f, 0.37f, 0.27f) : V % 2 == 0 ? new Tint(0.56f, 0.6f, 0.6f) : new Tint(0.6f, 0.44f, 0.32f);
            foreach (float x in Two) foreach (float z in Two) { m.Box(x * 1.72f, 0.14f, z * 1.72f, 0.56f, 0.28f, 0.56f, Cement, K); if (!Far) m.Box(x * 1.7f, 0.31f, z * 1.7f, 0.34f, 0.06f, 0.34f, Iron, M); }
            m.Lattice(0.28f, 5.95f, 1.7f, 1.7f, 1.34f, 1.34f, 3, 0.22f, 0.1f, _ => frame, M, V % 2 == 0 ? 1 : -1);
            // 발판과 난간
            m.Drum(0, 5.95f, 0, new[] { 1.5f, 0f, 2.36f, 0.12f, 2.36f, 0.2f }, 18, frame * 0.9f, M, Steel * 0.62f);
            int posts = Far ? 6 : 14; var ring = new Vector3[posts + 1];
            for (int k = 0; k <= posts; k++) { float a = k * 6.2832f / posts + 0.2f; ring[k] = V3((float)Math.Cos(a) * 2.26f, 6.14f, (float)Math.Sin(a) * 2.26f); }
            m.Rail(ring, 0.85f, frame * 1.1f, M, 3 + V * 2);
            bool wooden = Zone == MapLayout.Downtown || Zone == MapLayout.Residential;
            var bs = wooden ? W : M;
            // 통: 이어 붙인 판마다 빛깔이 조금 다르다. 밑은 둥글게 오므라든다
            if (!wooden) m.Drum(0, 5.95f, 0, new[] { 0.3f, -0.5f, 1f, -0.34f, 1.5f, 0f }, 18, body * 0.7f, M);
            m.Drum(0, 6.1f, 0, Far ? new[] { 1.86f, 0f, 1.86f, 2.5f } : new[] { 1.86f, 0f, 1.86f, 0.85f, 1.86f, 1.7f, 1.86f, 2.5f }, 20, body, bs, null, band: k => body * (k == 1 ? 1.07f : 0.97f));
            foreach (float y in Far ? new[] { 6.95f, 7.8f } : new[] { 6.16f, 6.95f, 7.8f, 8.55f }) m.Drum(0, y, 0, Far ? new[] { 1.92f, -0.06f, 1.92f, 0.06f } : new[] { 1.86f, -0.06f, 1.92f, -0.04f, 1.92f, 0.04f, 1.86f, 0.06f }, 20, wooden ? Iron : body * 0.76f, M);
            m.Drum(0, 8.6f, 0, new[] { 2.04f, -0.04f, 2.04f, 0.04f, 1.1f, 0.46f, 0.28f, 0.7f }, 20, wooden ? new Tint(0.36f, 0.3f, 0.27f) : body * 0.82f, bs, Iron);
            m.Drum(0, 9.28f, 0, new[] { 0.3f, 0f, 0.3f, 0.14f, 0.08f, 0.3f }, 10, Iron);
            if (!Far) for (int k = 0; k < 10; k++) { float a = k * 0.628f; m.Streak((float)Math.Cos(a) * 1.935f, 8.5f - k % 3 * 0.8f, (float)Math.Sin(a) * 1.935f, 0.18f + k % 2 * 0.1f, 0.5f + k % 4 * 0.2f, V3((float)Math.Cos(a), 0, (float)Math.Sin(a)), Drip(body), bs); }
            // 글씨는 앞뒤에 평평한 판으로 건다
            string word = Zone == MapLayout.Snow ? "급수" : Zone == MapLayout.Marsh ? "맑은물" : Zone == MapLayout.Port ? "부두용수" : Zone == MapLayout.Woods ? "산불용" : Zone == MapLayout.Factory ? "공업용수" : "물탱크";
            foreach (float z in Two) { m.Box(0, 7.4f, z * 1.9f, word.Length * 0.62f + 0.2f, 0.72f, 0.06f, White * 0.9f, M, cut: 0.6f); m.Text(word, 0, 7.4f, z * 1.94f, 0.46f, V3(0, 0, z), new Tint(0.2f, 0.28f, 0.34f), M); }
            // 물 내리는 대롱, 밸브, 사다리
            m.Rod(V3(0, 0, 0), V3(0, 5.5f, 0), 0.14f, Iron, M, 8); m.Drum(0, 0, 0, new[] { 0.34f, 0f, 0.34f, 0.5f, 0.16f, 0.6f }, 10, Iron * 0.9f);
            if (!Far) { foreach (float y in new[] { 1.9f, 3.8f }) m.Drum(0, y, 0, new[] { 0.2f, -0.05f, 0.2f, 0.05f }, 8, Iron * 1.2f, M, Iron); m.Hoop(V3(0, 1.1f, -0.34f), Front, 0.17f, 0.022f, 8, Red); m.Rod(V3(0, 1.1f, -0.1f), V3(0, 1.1f, -0.34f), 0.03f, Iron); }
            m.Ladder(V3(1.78f, 0.5f, 0.6f), V3(1.94f, 7f, 0.6f), V3(0, 0, 0.2f), Right, false, Steel * 0.7f);
            m.Ladder(V3(-1.93f, 6.1f, 0.4f), V3(-1.93f, 8.75f, 0.4f), V3(0, 0, 0.18f), Left, false, Steel * 0.7f);
        }

        /// <summary>격자로 짠 전파 탑.</summary>
        void RadioTower()
        {
            bool striped = Zone != MapLayout.Woods && Zone != MapLayout.Marsh;
            var a = Zone == MapLayout.Snow ? new Tint(0.72f, 0.3f, 0.16f) : Red; var b = striped ? White : new Tint(0.45f, 0.46f, 0.44f);
            if (!striped) a = b;
            foreach (float x in Two) foreach (float z in Two) m.Box(x * 1.26f, 0.15f, z * 1.26f, 0.46f, 0.3f, 0.46f, Cement, K);
            m.Lattice(0.3f, 14.4f, 1.24f, 1.24f, 0.24f, 0.24f, 7, 0.13f, 0.065f, k => k % 2 == 0 ? a : b, M, V == 1 ? 2 : V == 3 ? 4 : -1, !Far);
            // 중간 발판과 난간
            m.Box(0, 9.1f, 0, 1.9f, 0.08f, 1.9f, Steel * 0.55f, M);
            m.Rail(new[] { V3(-0.9f, 9.14f, -0.9f), V3(0.9f, 9.14f, -0.9f), V3(0.9f, 9.14f, 0.9f), V3(-0.9f, 9.14f, 0.9f), V3(-0.9f, 9.14f, -0.9f) }, 0.9f, a, M, V);
            m.Ladder(V3(0, 0.5f, 1.16f), V3(0, 9.1f, 0.58f), V3(0.18f, 0, 0), Back, false, Steel * 0.65f);
            // 꼭대기: 피뢰침과 가로살, 붉은 등
            m.Rod(V3(0, 14.3f, 0), V3(0, 17.4f, 0), 0.05f, Iron); m.Box(0, 14.45f, 0, 0.6f, 0.1f, 0.6f, a, M);
            for (int k = 0; k < 4; k++) { float y = 14.95f + k * 0.5f, w = 0.9f - k * 0.16f; if (k == 2 && V == 2) { m.Rod(V3(0, y, 0), V3(w, y - 0.3f, 0), 0.032f, Steel, M, 3); continue; } m.Rod(k % 2 == 0 ? V3(-w, y, 0) : V3(0, y, -w), k % 2 == 0 ? V3(w, y, 0) : V3(0, y, w), 0.032f, Steel, M, 3); }
            m.Ball(0, 17.45f, 0, 0.26f, 0.3f, 0.26f, new Tint(0.8f, 0.16f, 0.12f), M); m.Ball(0.3f, 9.7f, -0.95f, 0.22f, 0.26f, 0.22f, new Tint(0.8f, 0.16f, 0.12f), M);
            // 접시들: 하나는 고개가 꺾였다
            Saucer(0.85f, 11.3f, -0.35f, 0.72f, V % 2 == 0 ? 10f : 70f, 0f); Saucer(-0.75f, 8f, 0.55f, 0.56f, 0f, 160f); Saucer(0.2f, 12.7f, -0.6f, 0.42f, 4f, 40f);
            foreach (float s in Two) m.Box(s * 0.62f, 13.2f, 0.1f, 0.18f, 1.3f, 0.12f, White, M, 0, 0, s * 3f);
            // 발치의 기계함과 경고판, 늘어진 줄
            m.Box(-0.6f, 0.62f, -0.9f, 0.7f, 1f, 0.45f, Paint, M, cut: 0.5f); m.Mark(-0.6f, 0.75f, -1.135f, 0.34f, 0.34f, Front, new Tint(0.8f, 0.64f, 0.2f), M, 45f); m.Mark(-0.6f, 0.75f, -1.14f, 0.05f, 0.18f, Front, Dark, M);
            m.Box(0.35f, 1.75f, -1.2f, 0.9f, 0.46f, 0.04f, White, M); m.Text("고압", 0.35f, 1.75f, -1.225f, 0.3f, Front, Red, M);
            m.Cable(V3(-0.6f, 1.1f, -0.8f), V3(-0.5f, 7.9f, 0.3f), 0.1f, 0.025f, Dark);
        }

        /// <summary>벽에 매단 접시. yaw 0 이면 -z 를 본다.</summary>
        void Saucer(float x, float y, float z, float r, float droop, float yaw)
        {
            m.Place(x, y, z, droop, yaw, 0f);
            m.Drum(0, 0, 0.1f, new[] { r * 0.25f, 0f, r * 0.75f, r * 0.14f, r, r * 0.36f }, 12, White, M, null, -90f);
            m.Drum(0, 0, 0.1f - r * 0.36f, new[] { r, 0f, r * 0.72f, r * 0.2f, 0.02f, r * 0.33f }, 12, White * 0.8f, M, null, 90f, tex: 0.3f);
            if (!Far) { m.Rod(V3(0, 0, 0), V3(0, 0, -r * 0.8f), 0.025f, Iron); m.Ball(0, 0, -r * 0.8f, 0.13f, 0.13f, 0.13f, Red, M, 3, 5); }
            m.Rod(V3(0, 0, 0.1f), V3(0, -0.1f, 0.5f), 0.05f, Iron);
            m.Place();
        }

        /// <summary>벽돌 공장 굴뚝: 팔각 몸에 쇠테를 두르고, 꼭대기 한쪽이 허물어졌다. 높이 14m.</summary>
        void Chimney()
        {
            var brick = V % 2 == 0 ? new Tint(0.58f, 0.34f, 0.27f) : new Tint(0.52f, 0.36f, 0.29f); var soot = new Tint(0.17f, 0.14f, 0.13f);
            m.Box(0, 0.75f, 0, 2.6f, 1.5f, 2.6f, brick * 0.85f, Br, cut: 0.9f); m.Box(0, 1.56f, 0, 2.7f, 0.14f, 2.7f, Cement, K); m.Box(0, 0.1f, 0, 2.72f, 0.2f, 2.72f, Cement * 0.9f, K);
            var line = new[] { 1.06f, 1.6f, 1f, 4f, 0.94f, 6.6f, 0.88f, 9.2f, 0.82f, 11.8f, 0.8f, 12.6f, 0.95f, 12.9f, 0.95f, 13.35f, 0.84f, 13.5f, 0.84f, 13.8f };
            m.Drum(0, 0, 0, line, 8, brick, Br, flat: true, band: k => k >= 4 ? Tint.Mix(brick, soot, 0.3f + k * 0.06f) : brick * (1f - k * 0.02f), turn: 22.5f);
            m.Drum(0, 13.8f, 0, new[] { 0.84f, 0f, 0.6f, 0f, 0.6f, -0.6f }, 8, soot * 0.6f, Br, turn: 22.5f);
            if (!Far) for (int k = 0; k < 8; k++) { float q = (k * 45f) * 0.01745f; if (k == V || k == V + 1) continue; m.Box((float)Math.Cos(q) * 0.72f, 13.95f - (k == V + 2 ? 0.08f : 0f), (float)Math.Sin(q) * 0.72f, 0.24f, 0.34f, 0.5f, Tint.Mix(brick, soot, 0.5f), Br, 0f, -k * 45f); }
            // 쇠테와 흰 띠
            foreach (float y in new[] { 2.9f, 5.2f, 7.5f, 9.8f, 11.5f }) { float r = 1.1f - (y - 1.6f) * 0.0255f; m.Drum(0, y, 0, new[] { r, -0.07f, r, 0.07f }, 8, Iron, M, flat: true, turn: 22.5f); if (!Far) m.Box(0.2f, y, -r * 0.94f, 0.22f, 0.2f, 0.1f, Iron * 1.2f, M); }
            m.Drum(0, 8.3f, 0, new[] { 0.945f, 0f, 0.92f, 1f }, 8, White, Br, flat: true, turn: 22.5f);
            string name = V % 2 == 0 ? "인형" : "태엽";
            for (int k = 0; k < 2; k++) m.Text(name.Substring(k, 1), 0, 7f - k * 0.95f, -0.935f - k * 0.02f, 0.72f, Front, White, Br);
            // 갈라진 금과 벽돌이 빠진 구멍, 재 꺼내는 문
            if (!Far) { var q = V3(0.3f, 4.9f, -1.0f); for (int k = 0; k < 6; k++) { var n = q + V3(k % 2 == 0 ? -0.16f : 0.1f, -0.42f, -0.012f); m.Rod(q, n, 0.022f, soot, Br, 3); q = n; } }
            m.Blot(-0.25f, 3.6f, -1.03f, 0.5f, 0.34f, Front, soot, Br, 2); m.Blot(0.1f, 10.6f, -0.875f, 0.36f, 0.3f, Front, soot, Br, 4);
            m.Box(0, 0.62f, -1.32f, 0.9f, 1f, 0.08f, Iron, M); m.Box(0, 0.62f, -1.38f, 0.62f, 0.72f, 0.06f, Rust, M); m.Box(0.22f, 0.64f, -1.42f, 0.05f, 0.22f, 0.05f, Steel, M);
            m.Ladder(V3(1.14f, 2.5f, 0), V3(0.99f, 13.3f, 0), V3(0, 0, 0.2f), Right, true, Iron * 1.2f);
            m.Rod(V3(-0.5f, 13.6f, 0.5f), V3(-0.5f, 15.1f, 0.5f), 0.035f, Iron);
        }

        /// <summary>그릇 굽는 가마: 둥근 벽돌 지붕에 쇠띠, 아궁이는 서쪽(-x)을 본다.</summary>
        void Kiln()
        {
            var brick = Zone == MapLayout.Woods ? new Tint(0.52f, 0.37f, 0.28f) : new Tint(0.62f, 0.36f, 0.27f); var soot = new Tint(0.14f, 0.11f, 0.1f);
            m.Box(0, 0.14f, 0, 3.2f, 0.28f, 3.2f, Cement * 0.9f, K);
            m.Box(0, 1.1f, 0, 3.1f, 1.68f, 3.1f, brick, Br, cut: 0.8f);
            foreach (float x in Two) foreach (float z in Two) m.Box(x * 1.47f, 1f, z * 1.47f, 0.28f, 2f, 0.28f, brick * 0.86f, Br);
            m.Drum(0, 1.94f, 0, new[] { 1.5f, 0f, 1.32f, 0.3f, 0.86f, 0.56f, 0.36f, 0.64f }, 12, brick * 0.9f, Br, soot);
            m.Drum(0, 2.5f, 0, new[] { 0.34f, 0f, 0.3f, 0.5f, 0.38f, 0.52f, 0.38f, 0.62f }, 8, Tint.Mix(brick, soot, 0.5f), Br, soot * 0.6f);
            foreach (float y in new[] { 0.72f, 1.5f }) { m.Box(0, y, 0, 3.16f, 0.1f, 3.16f, Iron, M, under: false); }
            // 아궁이: 벽돌 아치와 그을음, 불씨, 반쯤 열린 쇠문
            m.Box(-1.57f, 0.78f, 0, 0.06f, 1f, 1f, Dark, Br); m.Quad(V3(-1.605f, 0.3f, -0.4f), V3(-1.605f, 0.5f, -0.36f), V3(-1.605f, 0.46f, 0.36f), V3(-1.605f, 0.3f, 0.4f), Left, new Tint(0.78f, 0.34f, 0.12f), Br, worn: false);
            for (int k = 0; k < 7; k++) { float a = k * 30f * 0.01745f; m.Box(-1.58f, 1.2f + (float)Math.Sin(a) * 0.5f, (float)Math.Cos(a) * 0.56f, 0.12f, 0.2f, 0.16f, brick * (k % 2 == 0 ? 1.15f : 0.95f), Br, -k * 30f); }
            m.Blot(-1.558f, 1.6f, 0.15f, 1f, 0.6f, Left, Tint.Mix(brick, soot, 0.6f), Br, 1);
            m.Box(-1.64f, 0.78f, 0.78f, 0.06f, 0.9f, 0.5f, Rust, M); if (!Far) { foreach (float y in new[] { 0.5f, 1.06f }) m.Box(-1.67f, y, 0.72f, 0.03f, 0.07f, 0.6f, Iron, M); m.Rod(V3(-1.66f, 0.3f, -0.85f), V3(-1.6f, 1.7f, -0.95f), 0.022f, Steel * 0.7f); }
            // 앞쪽 들여다보는 구멍과 온도계, 얹어 둔 그릇
            m.Drum(0.5f, 1.15f, -1.55f, new[] { 0.16f, 0f, 0.16f, 0.06f }, 10, Iron, M, soot, -90f); m.Drum(-0.5f, 1.3f, -1.55f, new[] { 0.13f, 0f, 0.13f, 0.05f }, 10, Gold, M, White, -90f);
            if (!Far) for (int k = 0; k < 4; k++) { float x = -1.1f + k * 0.34f + (k > 1 ? 1.1f : 0f); m.Drum(x, 1.94f, -1.36f, new[] { 0.07f, 0f, 0.12f, 0.12f, 0.06f, 0.2f }, 7, k % 2 == 0 ? new Tint(0.66f, 0.46f, 0.32f) : White, P, Dark); }
        }

        /// <summary>망루: 판자나 모래주머니로 막은 밑동은 엄폐물이 되고, 위에 지붕 얹은 발판이 있다.</summary>
        void WatchTower()
        {
            bool metal = Zone == MapLayout.Snow || Zone == MapLayout.Factory || Zone == MapLayout.Port || Zone == MapLayout.Downtown;
            var wood = Zone == MapLayout.Marsh ? new Tint(0.4f, 0.38f, 0.31f) : Zone == MapLayout.Snow ? new Tint(0.48f, 0.43f, 0.38f) : Zone == MapLayout.Resort ? new Tint(0.55f, 0.41f, 0.28f) : V % 2 == 0 ? new Tint(0.44f, 0.33f, 0.23f) : new Tint(0.4f, 0.34f, 0.27f);
            var post = metal ? Tint.Mix(Paint, Iron, 0.4f) : wood * 0.82f; var ps = metal ? M : W;
            foreach (float x in Two) foreach (float z in Two) m.Box(x * 1.15f, 2.65f, z * 1.15f, 0.19f, 5.3f, 0.19f, post, ps, cut: 1.4f, under: false);
            // 밑동: 널마다 길이와 빛깔이 다르고, 한 장은 떨어져 기대섰다
            m.Box(0, 0.58f, 0, 2.36f, 1.1f, 2.36f, wood * 0.5f, W);
            for (int side = 0; side < 4; side++)
            {
                m.Place(0, 0, 0, 0, side * 90f);
                if (Far) { m.Quad(V3(-1.22f, 0.02f, -1.22f), V3(-1.22f, 1.18f, -1.22f), V3(1.22f, 1.18f, -1.22f), V3(1.22f, 0.02f, -1.22f), Front, wood * 0.95f, W); continue; }
                for (int k = 0; k < 6; k++)
                {
                    if ((k + side * 2 + V) % 11 == 3) continue;
                    float t = ((k * 5 + side * 3 + V) % 7) * 0.02f;
                    m.Box(-1.02f + k * 0.408f, 0.6f - t * 0.5f, -1.215f, 0.39f, 1.16f - t, 0.05f, wood * (0.86f + (k * 3 + side) % 5 * 0.06f), W, 0, 0, (k + side) % 5 == 0 ? 2f : 0f, under: false);
                }
                m.Box(0, 0.94f, -1.255f, 2.4f, 0.12f, 0.04f, wood * 0.72f, W);
                // 다리 사이의 가새
                m.Beam(V3(-1.15f, 1.3f, -1.15f), V3(1.15f, 3f, -1.15f), 0.09f, 0.09f, post, ps); if (!Far) m.Beam(V3(1.15f, 1.3f, -1.18f), V3(-1.15f, 3f, -1.18f), 0.07f, 0.07f, post * 0.9f, ps);
            }
            m.Place();
            // 발판과 받침, 가슴 높이의 널벽 (앞에는 총안)
            m.Box(0, 3.2f, 0, 2.8f, 0.12f, 2.8f, wood * 1.08f, W, cut: 1f); if (!Far) foreach (float x in new[] { -0.9f, 0f, 0.9f }) m.Beam(V3(x, 3.08f, -1.45f), V3(x, 3.08f, 1.45f), 0.1f, 0.12f, wood * 0.75f, W, true);
            for (int side = 0; side < 4; side++)
            {
                m.Place(0, 0, 0, 0, side * 90f);
                int rows = Far ? 1 : 3;
                for (int k = 0; k < rows; k++)
                {
                    if (!Far && k == 2 && side == (V + 1) % 4) { m.Box(-0.7f, 3.96f, -1.34f, 1.25f, 0.2f, 0.045f, wood, W, 0, 0, -7f); continue; }
                    float h = Far ? 0.82f : 0.25f;
                    m.Box(0, 3.3f + h * 0.5f + k * 0.28f, -1.34f, 2.72f, h, 0.05f, wood * (0.84f + (k + side) % 3 * 0.09f), W);
                }
                m.Box(0, 4.16f, -1.34f, 2.8f, 0.07f, 0.12f, wood * 1.14f, W);
            }
            m.Place();
            // 지붕: 늪과 숲은 널지붕, 나머지는 골함석
            var roof = Zone == MapLayout.Woods ? new Tint(0.28f, 0.33f, 0.25f) : Zone == MapLayout.Snow ? new Tint(0.36f, 0.4f, 0.46f) : Zone == MapLayout.Marsh ? new Tint(0.4f, 0.37f, 0.27f) : Zone == MapLayout.Resort ? new Tint(0.55f, 0.28f, 0.2f) : new Tint(0.44f, 0.42f, 0.4f);
            var rs = Wild ? W : M;
            foreach (float s in Two)
            {
                float rx = s * 17f;
                if (Far) { m.Box(0, 5.5f, s * 0.8f, 3.1f, 0.08f, 1.72f, roof, rs, rx); continue; }
                for (int k = 0; k < 4; k++)
                {
                    bool torn = s > 0 && k == V;
                    m.Box(-1.17f + k * 0.78f, 5.5f - (torn ? 0.06f : 0f), s * (torn ? 0.66f : 0.8f), 0.8f, 0.05f, torn ? 1.3f : 1.72f, roof * (0.9f + (k * 3 + V) % 4 * 0.07f), rs, rx, torn ? 5f : 0f, k % 2 * 2f - 1f);
                }
                m.Quad(V3(s * 1.15f, 5.26f, -1.4f), V3(s * 1.15f, 5.72f, 0), V3(s * 1.15f, 5.72f, 0), V3(s * 1.15f, 5.26f, 1.4f), V3(s, 0, 0), wood * 0.8f, W);
            }
            m.Beam(V3(-1.6f, 5.77f, 0), V3(1.6f, 5.77f, 0), 0.16f, 0.1f, roof * 0.7f, rs, true);
            // 사다리, 탐조등, 종이나 빈 깡통
            m.Ladder(V3(0, 0.1f, -1.42f), V3(0, 4.1f, -1.42f), V3(0.28f, 0, 0), Front, false, metal ? Steel * 0.7f : wood * 1.2f, metal ? M : W);
            if (V != 2) { m.Rod(V3(1.1f, 4.1f, -1.3f), V3(1.1f, 4.5f, -1.3f), 0.035f, Iron); m.Drum(1.1f, 4.6f, -1.2f, new[] { 0.13f, 0f, 0.2f, 0.1f, 0.2f, 0.32f }, 10, Iron, M, Lamp, -75f, V * 35f - 30f); }
            if (!Far && V % 2 == 0) { m.Rod(V3(-0.9f, 5.3f, -1.2f), V3(-0.9f, 4.98f, -1.2f), 0.012f, Dark, M, 3); m.Drum(-0.9f, 4.72f, -1.2f, new[] { 0.15f, 0f, 0.11f, 0.08f, 0.09f, 0.22f, 0.03f, 0.28f }, 9, Gold, M, Gold); }
            else if (!Far) { m.Box(-0.5f, 3.4f, 0.6f, 0.5f, 0.26f, 0.34f, new Tint(0.34f, 0.38f, 0.26f), W, 0, 14f); }
        }

        /// <summary>비행장 관제탑 하나. 몸은 콘크리트, 위는 기울어진 유리 방.</summary>
        void ControlTower()
        {
            var wall = new Tint(0.7f, 0.7f, 0.67f); var band = new Tint(0.66f, 0.28f, 0.18f);
            m.Box(0, 0.4f, 0, 4.6f, 0.8f, 4.6f, wall * 0.72f, K, cut: 1.2f); m.Box(0, 4.8f, 0, 4.3f, 8f, 4.3f, wall, K, cut: 0.9f);
            foreach (float x in Two) foreach (float z in Two) m.Box(x * 2.1f, 4.75f, z * 2.1f, 0.34f, 7.9f, 0.34f, wall * 0.9f, K);
            foreach (float y in new[] { 3.5f, 6.1f }) m.Box(0, y, 0, 4.42f, 0.3f, 4.42f, band, K, cut: 1.1f, under: false);
            for (int side = 0; side < 4; side++)
            {
                m.Place(0, 0, 0, 0, side * 90f);
                for (int k = 0; k < 3; k++) foreach (float s in Two)
                {
                    if (side == 0 && k == 0 || side == 2 && s < 0) continue;
                    int q = (k * 3 + side * 2 + (s > 0 ? 1 : 0)) % 7;
                    if (q == 2) { m.Box(s * 1.05f, 2.4f + k * 2.35f, -2.19f, 0.9f, 1.1f, 0.06f, Timber, W); if (!Far) m.Box(s * 1.05f, 2.4f + k * 2.35f, -2.24f, 1.3f, 0.16f, 0.04f, Timber * 1.2f, W, 0, 0, 24f); }
                    else m.Window(s * 1.05f, 2.4f + k * 2.35f, -2.16f, 0.9f, 1.1f, Front, Iron, M, 2, q == 5);
                    m.Streak(s * 1.05f + 0.3f, 1.78f + k * 2.35f, -2.17f, 0.18f, 0.9f, Front, wall * 0.72f, K);
                }
            }
            m.Place();
            m.Box(0, 1.25f, -2.2f, 1.3f, 2.2f, 0.1f, Iron, M); m.Box(0, 1.2f, -2.26f, 1.06f, 1.96f, 0.06f, new Tint(0.36f, 0.42f, 0.44f), M); m.Box(0, 2.5f, -2.3f, 1.8f, 0.12f, 0.24f, wall * 0.8f, K); m.Text("관제탑", 0, 2.95f, -2.17f, 0.46f, Front, band, K);
            // 밖으로 벌어진 목, 둘레 발판, 유리 방, 지붕
            m.Drum(0, 8.6f, 0, new[] { 2.9f, 0f, 3.7f, 0.8f, 3.7f, 0.96f }, 8, wall * 0.9f, K, Steel * 0.6f, flat: true, turn: 22.5f);
            var rail = new Vector3[17]; for (int k = 0; k <= 16; k++) { float a = (k * 22.5f + 22.5f) * 0.01745f, r = k % 2 == 0 ? 3.58f : 3.31f; rail[k] = V3((float)Math.Cos(a) * r, 9.56f, (float)Math.Sin(a) * r); }
            if (Far) { var half = new Vector3[9]; for (int k = 0; k < 9; k++) half[k] = rail[k * 2]; rail = half; }
            m.Rail(rail, 0.95f, band, M, Far ? 2 : 5);
            m.Drum(0, 9.56f, 0, new[] { 2.5f, 0f, 2.5f, 0.6f }, 8, wall, K, flat: true, turn: 22.5f);
            m.Drum(0, 10.16f, 0, new[] { 2.5f, 0f, 2.95f, 1.3f }, 8, new Tint(0.13f, 0.19f, 0.22f), M, flat: true, tex: 0f, turn: 22.5f);
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f + 22.5f) * 0.01745f, b = (k * 45f + 45f) * 0.01745f, x = (float)Math.Cos(a), z = (float)Math.Sin(a);
                m.Beam(V3(x * 2.53f, 10.16f, z * 2.53f), V3(x * 2.98f, 11.46f, z * 2.98f), 0.13f, 0.13f, White);
                if (Far) continue;
                x = (float)Math.Cos(b) * 0.935f; z = (float)Math.Sin(b) * 0.935f; m.Beam(V3(x * 2.52f, 10.16f, z * 2.52f), V3(x * 2.97f, 11.46f, z * 2.97f), 0.07f, 0.07f, White);
                var n = V3(x, -0.3f, z); if (k % 3 == 1) { m.Blot(x * 2.77f, 10.8f, z * 2.77f, 0.7f, 0.6f, n, Dark, M, k); }
            }
            m.Drum(0, 11.46f, 0, new[] { 3.3f, 0f, 3.36f, 0.1f, 3.36f, 0.34f, 2.4f, 0.6f }, 8, wall, K, wall * 0.72f, flat: true, turn: 22.5f);
            // 지붕의 기계: 도는 레이더 막대, 안테나, 깃대, 냉각기
            m.Box(0.9f, 12.3f, 0.6f, 1.1f, 0.6f, 0.8f, Steel, M, cut: 0.6f); m.Rod(V3(-0.7f, 12f, -0.4f), V3(-0.7f, 12.9f, -0.4f), 0.09f, Iron, M, 8);
            m.Box(-0.7f, 13f, -0.4f, 2.5f, 0.4f, 0.14f, band, M, 8f, 28f); if (!Far) for (int k = 0; k < 6; k++) { m.Place(-0.7f, 13f, -0.4f, 0, 28f); m.Box(-1f + k * 0.4f, 0, -0.1f, 0.05f, 0.44f, 0.06f, White, M); m.Place(); }
            m.Rod(V3(1.4f, 12f, -0.9f), V3(1.5f, 15.2f, -0.9f), 0.045f, Iron); m.Rod(V3(0.2f, 12f, 1.3f), V3(0.2f, 14f, 1.3f), 0.035f, Iron); foreach (float y in new[] { 13.4f, 14.2f }) m.Rod(V3(1f, y, -0.9f), V3(1.95f, y, -0.9f), 0.03f, Steel, M, 3);
            m.Ball(1.5f, 15.25f, -0.9f, 0.24f, 0.28f, 0.24f, new Tint(0.8f, 0.16f, 0.12f), M); Saucer(-1.5f, 12.5f, 0.9f, 0.55f, 20f, 200f);
            m.Ladder(V3(-1.05f, 2.7f, 2.22f), V3(-1.05f, 9.4f, 2.22f), V3(0.2f, 0, 0), Back, false, Steel * 0.6f);
            foreach (float y in new[] { 2.4f, 5f, 7.6f }) m.Box(1.72f, y, 2.18f, 0.3f, 0.08f, 0.14f, Iron, M); m.Rod(V3(1.72f, 0.8f, 2.24f), V3(1.72f, 8.7f, 2.24f), 0.07f, Steel * 0.8f, M, 6);
        }

        /// <summary>레이더: 콘크리트 기계실 위에 큰 접시. 살과 등판이 드러난다.</summary>
        void RadarDish()
        {
            var wall = Zone == MapLayout.Snow ? new Tint(0.6f, 0.62f, 0.62f) : new Tint(0.72f, 0.7f, 0.64f);
            m.Box(0, 1.2f, 0, 3.1f, 2.4f, 3.1f, wall, K, cut: 0.9f); m.Box(0, 2.46f, 0, 3.24f, 0.14f, 3.24f, wall * 0.7f, K); m.Box(0, 0.1f, 0, 3.2f, 0.2f, 3.2f, wall * 0.75f, K);
            m.Box(-0.7f, 1f, -1.56f, 0.94f, 1.9f, 0.06f, Iron, M); m.Box(-0.7f, 1f, -1.6f, 0.78f, 1.74f, 0.04f, Paint, M); m.Box(-0.42f, 1f, -1.64f, 0.05f, 0.18f, 0.05f, Steel, M);
            m.Window(0.8f, 1.5f, -1.555f, 0.8f, 0.55f, Front, Iron, M, 2, V % 2 == 1); if (!Far) for (int k = 0; k < 4; k++) m.Box(1.57f, 1.3f + k * 0.16f, 0.5f, 0.05f, 0.08f, 0.8f, Iron, M, 0, 0, 25f);
            m.Text((V + 1) + "번", 0.8f, 2.08f, -1.56f, 0.34f, Front, Red, K); m.Streak(0.3f, 2.38f, -1.56f, 0.24f, 1.1f, Front, wall * 0.72f, K); m.Streak(-1.1f, 2.38f, 1.56f, 0.3f, 1.4f, Back, wall * 0.72f, K);
            m.Rail(new[] { V3(-1.5f, 2.53f, -1.5f), V3(1.5f, 2.53f, -1.5f), V3(1.5f, 2.53f, 1.5f), V3(-1.5f, 2.53f, 1.5f), V3(-1.5f, 2.53f, -1.5f) }, 0.75f, Paint, M, V);
            m.Ladder(V3(-1.66f, 0.3f, 0.8f), V3(-1.66f, 3.2f, 0.8f), V3(0, 0, 0.2f), Left, false, Steel * 0.7f);
            // 목과 큰 톱니, 접시
            m.Drum(0, 2.52f, 0, new[] { 0.72f, 0f, 0.72f, 0.16f, 0.5f, 0.2f, 0.42f, 1.5f, 0.56f, 1.56f, 0.56f, 1.76f }, 12, Steel * 0.85f, M, Iron);
            foreach (float s in Two) m.Box(s * 0.52f, 4.6f, 0, 0.16f, 1.1f, 0.8f, Steel * 0.75f, M);
            float tilt = V == 3 ? 18f : 48f;   // 하나는 고개를 떨궜다
            m.Place(0, 4.95f, 0, tilt - 90f);
            var dish = Zone == MapLayout.Snow ? new Tint(0.78f, 0.79f, 0.78f) : White;
            m.Drum(0, 0.3f, 0, new[] { 0.45f, 0f, 1.3f, 0.22f, 2f, 0.58f, 2.5f, 1.05f }, 20, dish * 0.82f, M);
            m.Drum(0, 0.3f, 0, new[] { 2.5f, 1.05f, 2f, 0.66f, 1.3f, 0.3f, 0.02f, 0.1f }, 20, dish, M, tex: 0.35f);
            m.Hoop(V3(0, 1.35f, 0), Up, 2.5f, 0.05f, 20, Steel, M, sides: 4);
            if (!Far) for (int k = 0; k < 8; k++) { float a = k * 0.7854f, x = (float)Math.Cos(a), z = (float)Math.Sin(a); m.Pipe(new[] { V3(x * 0.45f, 0.26f, z * 0.45f), V3(x * 1.3f, 0.47f, z * 1.3f), V3(x * 2f, 0.84f, z * 2f), V3(x * 2.48f, 1.3f, z * 2.48f) }, 0.035f, 3, Steel * 0.8f); }
            for (int k = 0; k < 3; k++) { float a = k * 2.094f + 0.5f; m.Rod(V3((float)Math.Cos(a) * 1.9f, 0.85f, (float)Math.Sin(a) * 1.9f), V3(0, 2.4f, 0), 0.04f, Iron, M, 4); }
            m.Drum(0, 2.15f, 0, new[] { 0.1f, 0f, 0.24f, 0.1f, 0.24f, 0.44f }, 8, Red, M, Red); m.Box(0, 0.16f, 0, 0.9f, 0.5f, 0.8f, Steel * 0.7f, M);
            m.Blot(0.9f, 0.5f, 0.6f, 0.5f, 0.4f, V3(-0.4f, 0.9f, -0.2f), Rust, M, 3);
            m.Place();
            m.Cable(V3(0.5f, 4.4f, 0.4f), V3(1.3f, 2.55f, 1.2f), 0.25f, 0.03f, Dark);
        }

        /// <summary>석탄 저장고: 다리 위의 쇠 통, 아래 깔때기 둘과 쏟아진 석탄.</summary>
        void CoalBunker()
        {
            var body = Zone == MapLayout.Snow ? new Tint(0.48f, 0.42f, 0.38f) : Zone == MapLayout.Port ? new Tint(0.4f, 0.46f, 0.46f) : Rust * 1.06f; var coal = new Tint(0.11f, 0.11f, 0.12f);
            foreach (float x in Two)
            {
                foreach (float z in new[] { -3.1f, 0f, 3.1f }) { m.Box(x * 2.2f, 2f, z, 0.28f, 4f, 0.28f, Iron, M, cut: 1.2f); m.Box(x * 2.2f, 0.12f, z, 0.6f, 0.24f, 0.6f, Cement, K); if (!Far) m.Beam(V3(x * 2.2f, 3.3f, z), V3(x * 1.5f, 3.9f, z), 0.14f, 0.14f, Iron); }
                foreach (float z in Two) { m.Beam(V3(x * 2.2f, 0.5f, z * 3.1f), V3(x * 2.2f, 3.8f, 0), 0.1f, 0.1f, Iron * 0.9f); if (!Far) m.Beam(V3(x * 2.2f, 3.8f, z * 3.1f), V3(x * 2.2f, 0.5f, 0), 0.1f, 0.1f, Iron * 0.9f); }
                // 옆판과 세로 살, 흘러내린 녹
                m.Quad(V3(x * 2.48f, 3.95f, -3.48f), V3(x * 2.48f, 6.3f, -3.48f), V3(x * 2.48f, 6.3f, 3.48f), V3(x * 2.48f, 3.95f, 3.48f), V3(x, 0, 0), body, M, 0.9f);
                m.Quad(V3(x * 2.38f, 4.9f, -3.4f), V3(x * 2.38f, 6.3f, -3.4f), V3(x * 2.38f, 6.3f, 3.4f), V3(x * 2.38f, 4.9f, 3.4f), V3(-x, 0, 0), body * 0.6f, M);
                for (int k = 0; k < 6; k++) { m.Box(x * 2.52f, 5.1f, -3.3f + k * 1.32f, 0.1f, 2.4f, 0.12f, Iron, M); m.Streak(x * 2.49f, 6.1f, -2.7f + k * 1.1f, 0.3f, 0.9f + k % 3 * 0.4f, V3(x, 0, 0), Drip(body) * 0.9f, M); }
                m.Box(x * 2.46f, 6.34f, 0, 0.2f, 0.1f, 7.1f, Iron, M); m.Box(x * 2.46f, 3.98f, 0, 0.2f, 0.16f, 7.1f, Iron, M);
            }
            foreach (float z in Two)
            {
                m.Quad(V3(-2.48f, 3.95f, z * 3.48f), V3(-2.48f, 6.3f, z * 3.48f), V3(2.48f, 6.3f, z * 3.48f), V3(2.48f, 3.95f, z * 3.48f), V3(0, 0, z), body * 0.95f, M, 0.9f);
                m.Quad(V3(-2.4f, 4.9f, z * 3.38f), V3(-2.4f, 6.3f, z * 3.38f), V3(2.4f, 6.3f, z * 3.38f), V3(2.4f, 4.9f, z * 3.38f), V3(0, 0, -z), body * 0.6f, M);
                m.Box(0, 6.34f, z * 3.46f, 5f, 0.1f, 0.2f, Iron, M); m.Text("석탄", 0, 5.3f, z * 3.5f, 0.9f, V3(0, 0, z), White, M);
                // 깔때기와 미닫이 문, 여닫는 바퀴
                m.Place(0, 3.95f, z * 1.7f);
                float[] hop = { 2.3f, 0f, 0.52f, -1.3f }; for (int s = 0; s < 4; s++) { m.Place(0, 3.95f, z * 1.7f, 0, s * 90f); float wide = s % 2 == 0 ? 2.3f : 1.65f, deep = s % 2 == 0 ? 1.65f : 2.3f; m.Quad(V3(-hop[2], hop[3], -hop[2]), V3(-wide, 0, -deep), V3(wide, 0, -deep), V3(hop[2], hop[3], -hop[2]), V3(0, -1, -1), body * 0.84f, M, 0.9f); }
                m.Place();
                m.Box(0, 2.56f, z * 1.7f, 1.1f, 0.24f, 1.1f, Iron, M); m.Hoop(V3(0.8f, 2.55f, z * 1.7f), Right, 0.24f, 0.03f, 8, Red);
            }
            m.Quad(V3(-2.4f, 5.75f, -3.4f), V3(-2.4f, 5.75f, 3.4f), V3(2.4f, 5.75f, 3.4f), V3(2.4f, 5.75f, -3.4f), Up, coal * 1.2f, R, 1.2f, 1f);
            m.Ball(0, 6.05f, 0.3f, 4.7f, 1.5f, 6.5f, coal, R, 4, 9); m.Ball(0, 0.05f, -1.5f, 2.6f, 1.5f, 2.4f, coal, R, 4, 8); m.Ball(0.3f, 0, 1.6f, 2f, 0.9f, 2f, coal * 1.3f, R, 4, 8);
            if (!Far) for (int k = 0; k < 8; k++) { float a = k * 0.8f + V; m.Ball((float)Math.Cos(a) * 1.6f, 0.06f, -0.4f + (float)Math.Sin(a) * 2.6f, 0.26f, 0.2f, 0.24f, coal * 1.5f, R, 3, 5); }
            m.Ladder(V3(-2.68f, 2.5f, 2f), V3(-2.68f, 7.2f, 2f), V3(0, 0, 0.2f), Left, false, Steel * 0.6f);
            m.Rail(new[] { V3(-2.45f, 6.38f, 1f), V3(-2.45f, 6.38f, 3.45f), V3(2.45f, 6.38f, 3.45f) }, 0.8f, Gold * 0.9f, M, 1);
        }

        /// <summary>저장 탱크 (지도에 수백 개라 가볍게 그린다).</summary>
        void Tank()
        {
            Tint body;
            switch (Zone)
            {
                case MapLayout.Snow: body = V % 2 == 0 ? new Tint(0.66f, 0.66f, 0.62f) : new Tint(0.56f, 0.34f, 0.24f); break;
                case MapLayout.Port: body = V % 2 == 0 ? new Tint(0.34f, 0.46f, 0.52f) : new Tint(0.72f, 0.7f, 0.63f); break;
                case MapLayout.Hospital: body = new Tint(0.72f, 0.76f, 0.73f); break;
                case MapLayout.Woods: case MapLayout.Marsh: body = V % 2 == 0 ? new Tint(0.36f, 0.43f, 0.33f) : new Tint(0.5f, 0.42f, 0.3f); break;
                default: body = V == 0 ? new Tint(0.52f, 0.35f, 0.27f) : V == 1 ? new Tint(0.62f, 0.62f, 0.57f) : V == 2 ? new Tint(0.37f, 0.45f, 0.43f) : new Tint(0.6f, 0.5f, 0.32f); break;
            }
            m.Drum(0, 0, 0, new[] { 1.28f, 0f, 1.28f, 0.2f }, 12, Cement, K, Cement * 0.9f);
            m.Drum(0, 0.2f, 0, Far ? new[] { 1.18f, 0f, 1.18f, 2.2f } : new[] { 1.18f, 0f, 1.18f, 0.74f, 1.18f, 1.48f, 1.18f, 2.2f }, 16, body, M, band: k => k == 1 ? body * 1.06f : body);
            m.Drum(0, 2.4f, 0, new[] { 1.18f, 0f, 0.95f, 0.2f, 0.4f, 0.34f }, 16, body * 1.05f, M, body * 0.9f);
            foreach (float y in Far ? new[] { 2.34f } : new[] { 0.3f, 0.95f, 1.66f, 2.34f }) m.Drum(0, y, 0, new[] { 1.18f, -0.05f, 1.22f, -0.03f, 1.22f, 0.03f }, 16, body * 0.72f, M);
            m.Drum(0.3f, 2.66f, 0.3f, new[] { 0.28f, 0f, 0.28f, 0.14f }, 8, Iron, M, Iron * 1.15f);
            if (Far) { m.Ladder(V3(0, 0.1f, -1.26f), V3(0, 2.6f, -1.26f), V3(0.2f, 0, 0), Front, false, Iron); return; }
            m.Ladder(V3(0, 0.1f, -1.26f), V3(0, 2.75f, -1.26f), V3(0.2f, 0, 0), Front, false, Iron);
            // 빼내는 대롱과 밸브 바퀴, 눈금 유리, 딱지
            m.Pipe(new[] { V3(0.8f, 0.55f, 0.8f), V3(1.02f, 0.55f, 1.02f), V3(1.1f, 0.48f, 1.1f), V3(1.1f, 0.1f, 1.1f) }, 0.08f, 6, Iron); m.Hoop(V3(1f, 0.78f, 1f), Up, 0.13f, 0.02f, 7, Red, M, sides: 3); m.Rod(V3(1f, 0.55f, 1f), V3(1f, 0.78f, 1f), 0.02f, Iron, M, 3);
            m.Rod(V3(-0.86f, 0.6f, -0.86f), V3(-0.86f, 2.1f, -0.86f), 0.03f, new Tint(0.6f, 0.72f, 0.7f), M, 4);
            var n = Vector3.Normalize(V3(0.7f, 0, -0.9f)); var at = n * 1.2f; m.Mark(at.X, 1.4f, at.Z, 0.32f, 0.32f, n, V % 2 == 0 ? new Tint(0.8f, 0.64f, 0.2f) : White, M, 45f); m.Mark(at.X * 1.004f, 1.42f, at.Z * 1.004f, 0.045f, 0.14f, n, V % 2 == 0 ? Dark : Red, M);
            for (int k = 0; k < 5; k++) { float a = 2.4f + k * 0.95f + V; m.Streak((float)Math.Cos(a) * 1.226f, 2.3f - k % 2 * 0.66f, (float)Math.Sin(a) * 1.226f, 0.2f, 0.5f + k % 3 * 0.3f, V3((float)Math.Cos(a), 0, (float)Math.Sin(a)), Drip(body), M); }
        }

        /// <summary>삭도의 쇠기둥과 매달린 의자.</summary>
        void LiftPylon()
        {
            var c = Zone == MapLayout.Snow ? new Tint(0.36f, 0.46f, 0.52f) : new Tint(0.44f, 0.5f, 0.44f); var seat = Zone == MapLayout.Snow ? new Tint(0.66f, 0.28f, 0.18f) : new Tint(0.6f, 0.42f, 0.24f);
            m.Box(0, 0.25f, 0, 1.4f, 0.5f, 1.4f, Cement, K, cut: 0.7f, top: 0.86f); if (!Far) for (int k = 0; k < 6; k++) { float a = k * 1.047f; m.Drum((float)Math.Cos(a) * 0.4f, 0.5f, (float)Math.Sin(a) * 0.4f, new[] { 0.04f, 0f, 0.04f, 0.14f }, 5, Steel, M, Steel); }
            m.Drum(0, 0.5f, 0, new[] { 0.5f, 0f, 0.5f, 0.06f, 0.27f, 0.08f, 0.24f, 2.6f, 0.2f, 5f, 0.17f, 7.3f }, 10, c, M);
            foreach (float y in new[] { 3.1f, 5.5f }) m.Drum(0, y, 0, new[] { 0.28f, -0.06f, 0.28f, 0.06f }, 10, c * 0.8f, M, c * 0.8f);
            m.Text((V + 3).ToString(), 0, 4.2f, -0.25f, 0.5f, Front, White, M);
            m.Box(0, 7.6f, 0, 5.2f, 0.24f, 0.3f, c, M, cut: 1f); foreach (float s in Two) { m.Beam(V3(0, 6.4f, 0), V3(s * 1.9f, 7.5f, 0), 0.14f, 0.14f, c * 0.9f); m.Beam(V3(s * 2.5f, 7.72f, 0), V3(s * 1.6f, 8.5f, 0), 0.08f, 0.08f, c * 0.9f); }
            m.Beam(V3(-1.6f, 8.5f, 0), V3(1.6f, 8.5f, 0), 0.09f, 0.09f, c * 0.9f);
            m.Ladder(V3(0, 2.4f, 0.3f), V3(0, 7.9f, 0.24f), V3(0.18f, 0, 0), Back, true, Steel * 0.7f);
            foreach (float x in Two)
            {
                // 줄을 받치는 바퀴 줄
                m.Box(x * 2.4f + 0.12f, 7.76f, 0, 0.06f, 0.16f, 2.3f, Iron, M);
                if (Far) m.Box(x * 2.4f, 7.84f, 0, 0.1f, 0.3f, 2.1f, Dark * 1.8f, M); else for (int k = -2; k < 3; k++) m.Drum(x * 2.4f, 7.82f, k * 0.45f, new[] { 0.19f, -0.05f, 0.19f, 0.05f }, 10, Dark * 1.8f, M, Steel, 0f, 0f, 90f);
                m.Cable(V3(x * 2.4f, 8.02f, -1f), V3(x * 2.4f, 7.9f, -7f), 0.04f, 0.035f, Iron, 2); m.Cable(V3(x * 2.4f, 8.02f, 1f), V3(x * 2.4f, 7.9f, 7f), 0.04f, 0.035f, Iron, 2); m.Rod(V3(x * 2.4f, 8.02f, -1f), V3(x * 2.4f, 8.02f, 1f), 0.035f, Iron);
                // 의자: 하나는 한쪽 걸이가 풀려 기울었다
                bool loose = x < 0 && V % 2 == 1;
                m.Place(x * 2.4f, 7.98f, x > 0 ? 3f : -4f, 0, x > 0 ? 0f : 180f, loose ? 14f : 0f);
                m.Box(0, -0.05f, 0, 0.16f, 0.2f, 0.36f, Iron, M); m.Pipe(new[] { V3(0, 0, 0), V3(0, -1.5f, 0), V3(0, -1.9f, 0.35f), V3(0, -2.5f, 0.35f) }, 0.045f, 5, Steel * 0.8f); m.Rod(V3(-0.75f, -2.5f, 0.35f), V3(0.75f, -2.5f, 0.35f), 0.04f, Steel * 0.8f);
                foreach (float s in Two) { m.Rod(V3(s * 0.72f, -2.5f, 0.35f), V3(s * 0.72f, -3.4f, 0.3f), 0.035f, Steel * 0.8f); if (!Far) m.Rod(V3(s * 0.72f, -3.02f, 0.3f), V3(s * 0.72f, -3.02f, -0.35f), 0.028f, Steel * 0.8f); }
                for (int k = 0; k < 3; k++) { m.Box(0, -3.34f, 0.18f - k * 0.17f, 1.44f, 0.05f, 0.14f, seat, W); m.Box(0, -3.1f + k * 0.18f, 0.34f, 1.44f, 0.14f, 0.05f, seat * (1f - k * 0.05f), W); }
                m.Place();
            }
        }

        static readonly string[] s_Ads = { "새눈으로", "따뜻한솜", "웃어요", "태엽은행" };

        /// <summary>큰 광고판: 웃는 인형 그림. 종이가 찢겨 뒤판이 드러난다.</summary>
        void Billboard()
        {
            var bg = V == 0 ? new Tint(0.78f, 0.52f, 0.5f) : V == 1 ? new Tint(0.36f, 0.52f, 0.62f) : V == 2 ? new Tint(0.76f, 0.68f, 0.44f) : new Tint(0.45f, 0.58f, 0.42f); if (Zone == MapLayout.Snow || Wild) bg = Tint.Mix(bg, new Tint(0.62f, 0.62f, 0.58f), 0.4f);
            foreach (float x in new[] { -1.8f, 1.8f })
            {
                m.Box(x, 2.45f, 0.14f, 0.2f, 4.9f, 0.2f, Iron, M, cut: 1.2f); m.Beam(V3(x, 0.1f, 0.25f), V3(x, 4.2f, 0.2f), 0.1f, 0.1f, Iron * 0.9f);
                if (!Far) { m.Box(x, 0.1f, 0.14f, 0.44f, 0.2f, 0.3f, Cement, K); }
            }
            m.Beam(V3(-1.8f, 1.2f, 0.16f), V3(1.8f, 2.3f, 0.16f), 0.08f, 0.08f, Iron); m.Beam(V3(1.8f, 1.2f, 0.18f), V3(-1.8f, 2.3f, 0.18f), 0.08f, 0.08f, Iron);
            m.Box(0, 3.7f, 0, 5f, 2.6f, 0.1f, Timber * 0.9f, W); foreach (float y in new[] { 2.42f, 4.98f }) m.Box(0, y, -0.02f, 5.1f, 0.12f, 0.2f, Iron, M); foreach (float x in Two) m.Box(x * 2.5f, 3.7f, -0.02f, 0.12f, 2.6f, 0.2f, Iron, M);
            m.Quad(V3(-2.42f, 2.5f, -0.062f), V3(-2.42f, 4.9f, -0.062f), V3(2.42f, 4.9f, -0.062f), V3(2.42f, 2.5f, -0.062f), Front, bg, P, 0.8f);
            // 인형 얼굴: 머리칼, 볼, 큰 눈 (한쪽은 해졌다)
            void Spot(float x, float y, float w, float h, float o, Tint c) { int n = Far ? 6 : 12; var l = new Vector3[n]; for (int k = 0; k < n; k++) { float a = k * 6.2832f / n; l[k] = V3(x + (float)Math.Sin(a) * w, y + (float)Math.Cos(a) * h, -0.066f - o); } m.Plate(l, Front, c, P, 0.3f); }
            var hair = V % 2 == 0 ? new Tint(0.34f, 0.23f, 0.2f) : new Tint(0.72f, 0.58f, 0.34f);
            Spot(-1.35f, 3.8f, 0.86f, 0.9f, 0f, hair); foreach (float s in Two) Spot(-1.35f + s * 0.78f, 3.3f, 0.26f, 0.5f, 0.002f, hair * 0.9f);
            Spot(-1.35f, 3.64f, 0.62f, 0.6f, 0.006f, Skin);
            foreach (float s in Two) { Spot(-1.35f + s * 0.25f, 3.68f, 0.11f, 0.16f, 0.01f, Dark * 1.6f); if (!Far) { Spot(-1.38f + s * 0.25f, 3.75f, 0.035f, 0.05f, 0.014f, White); Spot(-1.35f + s * 0.4f, 3.42f, 0.11f, 0.06f, 0.01f, new Tint(0.88f, 0.56f, 0.52f)); } }
            m.Mark(-1.35f, 3.3f, -0.08f, 0.22f, 0.05f, Front, Red, P); m.Mark(-1.35f, 4.02f, -0.075f, 0.9f, 0.16f, Front, hair, P);
            var ink = bg.R > 0.7f ? new Tint(0.3f, 0.18f, 0.2f) : White;
            m.Text(s_Ads[V], 1.05f, 4.2f, -0.068f, 0.52f, Front, ink); m.Mark(1.05f, 3.62f, -0.068f, 2f, 0.07f, Front, ink); m.Text("인형병원", 1.05f, 3.3f, -0.068f, 0.3f, Front, ink);
            // 찢긴 자리와 늘어진 종이, 비추는 등
            m.Blot(1.6f, 2.95f, -0.07f, 1.3f, 0.8f, Front, Timber * 0.8f, W, V); m.Blot(-2.1f, 4.6f, -0.07f, 0.6f, 0.5f, Front, Timber * 0.8f, W, V + 3);
            if (!Far) { m.Leaf(V3(1f, 2.95f, -0.08f), V3(1.9f, 3.1f, -0.08f), V3(1.95f, 2.4f, -0.3f), V3(1.2f, 2.3f, -0.34f), Front, bg * 0.8f, P); foreach (float x in new[] { -1.6f, 0f, 1.6f }) { m.Pipe(new[] { V3(x, 5f, 0), V3(x, 5.25f, -0.2f), V3(x, 5.2f, -0.5f) }, 0.025f, 4, Iron); m.Drum(x, 5.16f, -0.55f, new[] { 0.14f, -0.08f, 0.05f, 0.06f }, 7, Iron, M); } }
            m.Box(0, 2.24f, -0.12f, 4.6f, 0.05f, 0.34f, Steel * 0.6f, M);
        }

        /// <summary>주유소 지붕: 흰 판에 색 띠와 상호, 밑면에 등과 드러난 살. 받침 기둥은 따로 있다.</summary>
        void FuelCanopy()
        {
            var band = Zone == MapLayout.Resort ? new Tint(0.2f, 0.5f, 0.52f) : Wild ? new Tint(0.3f, 0.44f, 0.3f) : Zone == MapLayout.Residential ? new Tint(0.72f, 0.26f, 0.2f) : V % 2 == 0 ? new Tint(0.24f, 0.4f, 0.58f) : new Tint(0.78f, 0.52f, 0.18f); var white = new Tint(0.76f, 0.75f, 0.7f);
            m.Box(0, 3.7f, 0, 10.9f, 0.34f, 6.9f, white, M, cut: 1.4f);
            foreach (float z in Two) { m.Quad(V3(-5.56f, 3.5f, z * 3.56f), V3(-5.56f, 4.06f, z * 3.56f), V3(5.56f, 4.06f, z * 3.56f), V3(5.56f, 3.5f, z * 3.56f), V3(0, 0, z), band, M, 1.4f); m.Quad(V3(-5.56f, 3.9f, z * 3.48f), V3(-5.56f, 4.06f, z * 3.48f), V3(5.56f, 4.06f, z * 3.48f), V3(5.56f, 3.9f, z * 3.48f), V3(0, 0, -z), band * 0.7f, M); m.Mark(0, 3.58f, z * 3.565f, 11.1f, 0.09f, V3(0, 0, z), White, M); m.Text("기름", -3.6f, 3.8f, z * 3.57f, 0.36f, V3(0, 0, z), White, M); m.Box(0, 4.07f, z * 3.52f, 11.2f, 0.05f, 0.14f, band * 0.8f, M); }
            foreach (float x in Two) { m.Quad(V3(x * 5.56f, 3.5f, -3.56f), V3(x * 5.56f, 4.06f, -3.56f), V3(x * 5.56f, 4.06f, 3.56f), V3(x * 5.56f, 3.5f, 3.56f), V3(x, 0, 0), band, M, 1.4f); m.Mark(x * 5.565f, 3.58f, 0, 7.1f, 0.09f, V3(x, 0, 0), White, M); m.Box(x * 5.52f, 4.07f, 0, 0.14f, 0.05f, 7f, band * 0.8f, M); }
            // 지붕 위: 골, 환기통, 녹 웅덩이, 찢겨 일어난 판
            for (int k = 0; k < 8; k += Far ? 2 : 1) m.Box(-4.6f + k * 1.31f, 3.9f, 0, 0.07f, 0.07f, 6.7f, white * 0.66f, M);
            m.Box(2.6f, 4.1f, 1.2f, 1.1f, 0.42f, 0.9f, Steel, M); m.Drum(2.6f, 4.3f, 1.2f, new[] { 0.3f, 0f, 0.3f, 0.06f }, 10, Iron, M, Dark); m.Drum(-3f, 3.87f, 1.6f, new[] { 0.14f, 0f, 0.14f, 0.4f, 0.24f, 0.42f, 0.04f, 0.56f }, 8, Steel * 0.8f, M);
            m.Blot(-2.2f, 3.885f, -1.5f, 2.2f, 1.5f, Up, StainOf, M, V); m.Blot(3.6f, 3.885f, -1.9f, 1.2f, 1.1f, Up, StainOf * 0.8f, M, V + 2); m.Box(0.7f + V * 0.6f, 4.02f, -2.4f, 1.2f, 0.04f, 1.4f, white * 0.85f, M, 10f);
            foreach (float x in new[] { -3f, 3f }) foreach (float z in new[] { -1.8f, 1.8f }) { bool dead = (x > 0 ? 1 : 0) + (z > 0 ? 2 : 0) == V; m.Box(x, 3.5f, z, 1.5f, 0.07f, 0.4f, Steel, M); m.Mark(x, 3.46f, z, 1.34f, 0.28f, Down, dead ? Dark * 2f : Lamp, P); }
            // 밑면에서 처진 판 하나
            m.Box(4f, 3.44f, 2.6f, 1.6f, 0.03f, 1.1f, white * 0.8f, M, 0, 0, -5f);
        }

        /// <summary>비행기에 대는 계단차.</summary>
        void BoardingStairs()
        {
            var c = new Tint(0.74f, 0.58f, 0.22f);
            foreach (float x in Two) foreach (float z in new[] { -1.4f, 1.4f }) m.Drum(x * 0.66f, 0.27f, z, new[] { 0.27f, -0.08f, 0.27f, 0.08f }, 10, Dark * 1.6f, M, Steel, 0f, 0f, x * -90f);
            m.Box(0, 0.44f, 0, 1.34f, 0.18f, 3.9f, c, M, cut: 1f);
            for (int k = 0; k < (Far ? 5 : 10); k++) { float t = (k + 0.5f) / (Far ? 5f : 10f); m.Box(0, 0.5f + t * 1.84f, -1.72f + t * 2.55f, 1.24f, 0.06f, Far ? 0.5f : 0.3f, Steel, M); }
            foreach (float x in Two)
            {
                m.Beam(V3(x * 0.66f, 0.5f, -1.85f), V3(x * 0.66f, 2.34f, 0.85f), 0.07f, 0.26f, White); m.Beam(V3(x * 0.68f, 1.4f, -1.85f), V3(x * 0.68f, 3.3f, 0.85f), 0.05f, 0.05f, c); m.Beam(V3(x * 0.68f, 3.3f, 0.85f), V3(x * 0.68f, 3.3f, 1.9f), 0.05f, 0.05f, c);
                for (int k = 0; k < (Far ? 2 : 5); k++) { float t = k / (Far ? 1f : 4f); m.Beam(V3(x * 0.68f, 0.5f + t * 1.84f, -1.85f + t * 2.7f), V3(x * 0.68f, 1.4f + t * 1.9f, -1.85f + t * 2.7f), 0.04f, 0.04f, c); }
                foreach (float z in new[] { 0.9f, 1.86f }) m.Beam(V3(x * 0.6f, 0.5f, z), V3(x * 0.6f, 3.3f, z), 0.08f, 0.08f, Iron); m.Beam(V3(x * 0.6f, 0.55f, 0.9f), V3(x * 0.6f, 2.3f, 1.86f), 0.06f, 0.06f, Iron); m.Quad(V3(x * 0.7f, 2.5f, 0.95f), V3(x * 0.7f, 3.2f, 0.95f), V3(x * 0.7f, 3.2f, 1.85f), V3(x * 0.7f, 2.5f, 1.85f), V3(x, 0, 0), White, M, 0.5f); m.Quad(V3(x * 0.69f, 2.5f, 0.95f), V3(x * 0.69f, 3.2f, 0.95f), V3(x * 0.69f, 3.2f, 1.85f), V3(x * 0.69f, 2.5f, 1.85f), V3(-x, 0, 0), White * 0.8f, M);
            }
            m.Box(0, 2.38f, 1.4f, 1.36f, 0.1f, 1.1f, Steel, M); m.Box(0, 2.36f, 1.97f, 1.36f, 0.24f, 0.1f, Dark * 1.5f, M); m.Beam(V3(0, 0.45f, -1.9f), V3(0, 0.3f, -2.1f), 0.1f, 0.08f, Iron, M, true);
            m.Beam(V3(0, 0.5f, 0.2f), V3(0, 1.9f, 0.9f), 0.14f, 0.14f, Steel * 0.8f);
        }
    }
}
