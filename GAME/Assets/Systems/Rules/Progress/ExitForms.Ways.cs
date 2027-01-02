using System;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>길로 나가는 곳: 검문소, 정문, 큰길, 다리, 산길, 벌목로, 철로, 정류장, 하역장.</summary>
    public sealed partial class ExitForms
    {
        // ── 검문소 ─────────────────────────────

        void Checkpoint()
        {
            float half = Math.Max(S.Half, 4f);
            Boom(5.2f, half);
            StopLine(half);
            Pillars(G, 4.5f, 0.9f, Cement, K, Cement * 1.15f);
            foreach (float s in Two) for (int i = 0; i < 4 && !Far; i++) m.Mark(s * (G + 0.4f), 0.6f + i * 0.5f, W - 0.16f, 0.9f, 0.22f, In, i % 2 == 0 ? Gold : Dark, P);
            // 길을 덮은 지붕과 등
            float top = 4.75f;
            m.Box(0f, top, O + 2.2f, G * 2f + 2.4f, 0.34f, 4.4f, Steel * 0.9f, M, cut: 1.2f);
            m.Box(0f, top + 0.1f, O - 0.05f, G * 2f + 2.5f, 0.62f, 0.14f, Open ? new Tint(0.16f, 0.38f, 0.3f) : Iron, M);
            m.Text(S.Name, 0f, top + 0.1f, O - 0.14f, 0.4f, In, White);
            foreach (float s in Two) { m.Beam(V3(s * (G + 0.6f), 0f, O + 4f), V3(s * (G + 0.6f), top, O + 4f), 0.2f, 0.2f, Iron, M); Hood(s * 2.3f, top - 0.4f, O + 2f, Iron, Cool, 1.9f); Signal(s * (G - 0.5f), top - 0.5f, O - 0.1f); }
            Booth(-(G + 2.3f), O + 2.4f);
            // 담장에 붙여 쌓은 모래주머니
            foreach (float s in Two) if (Room(s * (G + 2.6f), W - 0.5f, 0.4f)) Sacks(s * (G + 2.6f), W - 0.5f, 0f, 5, 4);
            Mast(G + 1.5f, O + 0.6f);
            if (!Open)
            {
                foreach (float x in new[] { -3.3f, -1.1f, 1.1f, 3.3f }) Blocker(x * G / 4.7f, W + 0.5f, 1.9f, x * 2f, true);
                Razor(-G + 0.3f, G - 0.3f, 1.15f, W + 0.5f);
            }
            else foreach (float s in Two) Blocker(s * (G + 2.2f), O + 5.6f, 2f, s * 16f, true);
            Beyond(half, 2);
        }

        void StopLine(float half)
        {
            m.Mark(0f, 0.075f, 4.35f, half * 1.9f, 0.32f, Up, White, P);
            if (!Far) for (int i = 0; i < 6; i++) m.Mark(-half * 0.8f + i * half * 0.32f, 0.075f, W - 1.4f, 0.24f, 1.7f, Up, Gold, P, 32f);
        }

        /// <summary>초록과 빨강 신호등.</summary>
        void Signal(float x, float y, float z)
        {
            m.Box(x, y, z, 0.3f, 0.66f, 0.2f, Dark * 2f, M);
            m.Ball(x, y + 0.16f, z - 0.1f, 0.2f, 0.2f, 0.1f, Open ? new Tint(0.2f, 0.07f, 0.06f) : new Tint(0.55f, 0.12f, 0.09f), P, 3, 6);
            m.Ball(x, y - 0.16f, z - 0.1f, 0.2f, 0.2f, 0.1f, Open ? new Tint(0.5f, 1f, 0.6f) : new Tint(0.06f, 0.14f, 0.08f), P, 3, 6);
            Shine(x, y - 0.16f, z - 0.16f, 0.8f, Go);
        }

        /// <summary>초소: 유리를 두른 작은 방. 열린 곳은 안에 불이 켜지고, 닫힌 곳은 판자로 막았다.</summary>
        void Booth(float x, float z)
        {
            var c = Tint.Mix(White, S.Zone == MapLayout.Snow ? Steel : new Tint(0.45f, 0.55f, 0.5f), 0.45f);
            m.Box(x, 0.55f, z, 2.1f, 1.1f, 2.1f, c, P, cut: 0.6f); m.Box(x, 2.32f, z, 2.1f, 0.34f, 2.1f, c, P); m.Box(x, 2.6f, z, 2.6f, 0.2f, 2.6f, Iron * 1.1f, M, cut: 0.9f);
            foreach (float a in Two) foreach (float b in Two) m.Box(x + a * 0.98f, 1.6f, z + b * 0.98f, 0.14f, 1.1f, 0.14f, c * 0.8f, M);
            m.Box(x, 1.62f, z, 1.84f, 1.08f, 1.84f, Open ? new Tint(1f, 0.86f, 0.55f) : new Tint(0.1f, 0.12f, 0.14f), M, tex: 0f);
            Shine(x, 1.7f, z - 1.05f, 1.6f, Warm); Shine(x + 1.05f, 1.7f, z, 1.6f, Warm);
            if (!Open) { m.Box(x, 1.6f, z - 1.02f, 2.2f, 0.2f, 0.05f, Timber, Wd, 0f, 0f, 21f); m.Box(x, 1.6f, z - 1.05f, 2.2f, 0.2f, 0.05f, Timber * 1.2f, Wd, 0f, 0f, -17f); }
        }

        /// <summary>투광등 기둥.</summary>
        void Mast(float x, float z)
        {
            m.Rod(V3(x, 0f, z), V3(x, 6.6f, z), 0.09f, Iron * 1.1f, M, 7); m.Box(x, 6.5f, z, 1.5f, 0.1f, 0.1f, Iron, M);
            foreach (float s in Two) { m.Box(x + s * 0.5f, 6.72f, z - 0.1f, 0.5f, 0.36f, 0.2f, Iron, M, 30f); m.Box(x + s * 0.5f, 6.66f, z - 0.22f, 0.42f, 0.28f, 0.03f, Open ? new Tint(1f, 1f, 0.92f) : new Tint(0.15f, 0.16f, 0.17f), P, 30f, tex: 0f); Shine(x + s * 0.5f, 6.62f, z - 0.3f, 1.5f, Cool); }
        }

        /// <summary>가시 철조망 두루마리.</summary>
        void Razor(float x0, float x1, float y, float z)
        {
            int n = Far ? 8 : Math.Max(8, (int)((x1 - x0) / 0.13f)); var prev = V3(x0, y, z);
            for (int i = 1; i <= n; i++) { float a = i * (Far ? 2.4f : 0.9f); var q = V3(x0 + (x1 - x0) * i / n, y + 0.3f + (float)Math.Sin(a) * 0.3f, z + (float)Math.Cos(a) * 0.3f); m.Rod(prev, q, Far ? 0.035f : 0.014f, Steel * 0.9f, M, 3); prev = q; }
        }

        // ── 정문 ─────────────────────────────

        void Gate()
        {
            float half = Math.Max(S.Half, 2.2f);
            bool school = S.Name.Contains("뒷문"), cargo = S.Name.Contains("화물"), fort = S.Name.Contains("기지"), fine = S.Zone == MapLayout.Resort, air = S.Name.Contains("공항");
            if (fine)
            {
                // 리조트: 돌기둥과 나무 들보, 둥근 등
                var stone = new Tint(0.72f, 0.66f, 0.56f);
                Pillars(G, 4.3f, 1.3f, stone, R, stone * 1.15f);
                m.Box(0f, 4.75f, W + 0.5f, G * 2f + 3.6f, 0.42f, 0.7f, Timber * 1.1f, Wd, cut: 1f); m.Box(0f, 5.3f, W + 0.5f, G * 2f + 4.6f, 0.3f, 1f, Timber * 0.9f, Wd, cut: 1f);
                Board(S.Name, 0f, 4.05f, W + 0.3f, 3.6f, 0.7f, Timber * 0.7f, new Tint(0.95f, 0.85f, 0.6f), Wd);
                foreach (float s in Two) { Bulb(s * (G + 0.6f), 5.72f, W + 0.5f, 0.42f, Warm, 2f); Lantern(s * 2.3f, 3.5f, W + 0.2f, Gold, Warm); if (Room(s * (G + 2.4f), W - 0.6f, 0.4f)) Flowers(s * (G + 2.4f), W - 0.6f); }
                Leaves(G, s => Bars(G, 2.6f, new Tint(0.22f, 0.26f, 0.24f), true), W + 0.6f);
            }
            else if (school)
            {
                var brick = new Tint(0.6f, 0.34f, 0.27f);
                Pillars(G, 3.4f, 0.8f, brick, Br, White * 0.9f);
                foreach (float s in Two) Bulb(s * (G + 0.35f), 3.75f, W + 0.5f, 0.34f, Warm, 1.7f);
                Board("학교", -(G + 0.35f), 2f, W - 0.2f, 0.66f, 0.36f, White, Dark, M, false);
                Leaves(G, s => Bars(G, 2.2f, new Tint(0.3f, 0.5f, 0.4f), false), W + 0.5f);
                m.Box(G + 1.9f, 1.1f, O + 0.3f, 1.6f, 0.9f, 0.08f, Timber, Wd); // 안내판
                if (Room(-(G + 2.2f), W - 0.4f, 0.4f)) Bicycle(-(G + 2.2f), W - 0.45f);
            }
            else
            {
                var wall = fort ? new Tint(0.4f, 0.43f, 0.33f) : air ? White * 0.95f : Cement;
                Pillars(G, 5f, 1.1f, wall, K, wall * 0.8f);
                m.Box(0f, 5.1f, W + 0.5f, G * 2f + 2.6f, 0.9f, 0.5f, air ? new Tint(0.16f, 0.3f, 0.5f) : fort ? new Tint(0.3f, 0.33f, 0.24f) : Iron * 1.1f, M, cut: 1.2f);
                m.Text(S.Name, 0f, 5.1f, W + 0.24f, 0.56f, In, White);
                if (!Far) for (int i = 0; i < 9; i++) m.Mark(-G + 0.3f + i * G * 0.235f, 4.52f, W + 0.24f, 0.3f, 0.2f, In, i % 2 == 0 ? Gold : Dark, P, 20f);
                foreach (float s in Two) { Hood(s * (G * 0.45f), 4.4f, W - 0.1f, Iron, Cool, 1.8f); Signal(s * (G + 0.5f), 3.2f, W - 0.24f); }
                if (cargo || fort) Slide(cargo ? new Tint(0.3f, 0.42f, 0.48f) : new Tint(0.36f, 0.4f, 0.28f));
                else Leaves(G, s => Mesh(G, 3.2f, air ? new Tint(0.55f, 0.62f, 0.66f) : new Tint(0.34f, 0.46f, 0.4f)), W + 0.6f);
                Booth(G + 2.6f, O + 2.6f);
                if (cargo) { m.Box(0f, 3.95f, W - 0.5f, G * 2f, 0.14f, 0.14f, Gold, M); foreach (float s in Two) Chain(V3(s * G * 0.6f, 3.95f, W - 0.5f), V3(s * G * 0.6f, 4.5f, W - 0.1f), 0f, 4); }
                if (fort) { Mast(-(G + 1.6f), O + 0.8f); Razor(-G - 1f, G + 1f, 5.55f, W + 0.5f); }
            }
            if (!Open)
            {
                Chain(V3(-0.7f, 1.3f, W + 0.38f), V3(0.7f, 1.2f, W + 0.38f), 0.22f); m.Box(0f, 0.98f, W + 0.34f, 0.2f, 0.24f, 0.09f, Gold * 0.8f, M);
                Cross(0f, 2f, W + 0.34f, 0.9f);
            }
            if (!school) StopLine(half);
            Beyond(half, 2);
        }

        /// <summary>살을 세운 문짝.</summary>
        void Bars(float w, float h, Tint c, bool fancy)
        {
            foreach (float y in new[] { 0.16f, h * 0.55f, h }) m.Beam(V3(0f, y, 0f), V3(w, y, 0f), 0.05f, 0.08f, c, M, true);
            int n = Far ? 5 : (int)(w / 0.2f);
            for (int i = 0; i <= n; i++) { float x = w * i / n, t = fancy ? h + 0.25f + 0.35f * (float)Math.Sin(x / w * 1.57f) : h + 0.12f; m.Beam(V3(x, 0.1f, 0f), V3(x, t, 0f), 0.035f, 0.035f, c, M); if (fancy && !Far) m.Ball(x, t, 0f, 0.07f, 0.12f, 0.07f, Gold, M, 3, 4); }
        }

        /// <summary>철망을 친 틀 문짝. 아래는 철판.</summary>
        void Mesh(float w, float h, Tint c)
        {
            foreach (float y in new[] { 0.14f, 1.1f, h }) m.Beam(V3(0f, y, 0f), V3(w - 0.04f, y, 0f), 0.08f, 0.1f, c, M, true);
            foreach (float x in new[] { 0f, w * 0.5f, w - 0.06f }) m.Beam(V3(x, 0.1f, 0f), V3(x, h, 0f), 0.08f, 0.08f, c, M);
            m.Leaf(V3(0f, 0.14f, 0f), V3(0f, 1.1f, 0f), V3(w, 1.1f, 0f), V3(w, 0.14f, 0f), In, c * 0.9f, M, 0.6f);
            int n = Far ? 3 : 9;
            for (int i = 0; i < n; i++) foreach (float s in Two) { float a = w * (i + 0.1f) / n, b = Math.Max(0f, Math.Min(w, a + s * (h - 1.1f) * 0.45f)); m.Beam(V3(a, 1.1f, 0f), V3(b, h, 0f), 0.022f, 0.022f, Steel, M); }
        }

        /// <summary>옆으로 미는 큰 문: 열리면 담장 밖으로 밀려나 있다.</summary>
        void Slide(Tint c)
        {
            float w = G * 2f + 0.3f, x = Open ? -(w - 0.9f) : 0f, z = O + 0.25f;
            m.Box(x, 1.95f, z, w, 3.7f, 0.14f, c, M, cut: 1f, tex: 0.7f);
            int n = (int)(w / 0.7f);
            for (int i = 0; i <= n && !Far; i++) m.Box(x - w * 0.5f + w * i / n, 1.95f, z - 0.09f, 0.09f, 3.6f, 0.07f, c * 0.82f, M);
            for (int i = 0; i < 8; i++) m.Mark(x - w * 0.5f + (i + 0.5f) * w / 8f, 0.42f, z - 0.135f, 0.5f, 0.34f, In, i % 2 == 0 ? Gold : Dark, P, 14f);
            m.Box(-G, 3.95f, z, w * 2f, 0.16f, 0.2f, Iron, M);
        }

        void Flowers(float x, float z)
        {
            m.Box(x, 0.25f, z, 1.7f, 0.5f, 0.6f, new Tint(0.66f, 0.6f, 0.5f), R, cut: 0.6f);
            for (int i = 0; i < 8; i++) m.Ball(x - 0.7f + i * 0.2f, 0.58f, z + (i % 3 - 1) * 0.13f, 0.26f, 0.26f, 0.26f, i % 2 == 0 ? new Tint(0.26f, 0.4f, 0.2f) : i % 4 == 1 ? new Tint(0.8f, 0.4f, 0.5f) : new Tint(0.86f, 0.72f, 0.36f), P, 3, 5);
        }

        void Bicycle(float x, float z)
        {
            var c = new Tint(0.3f, 0.46f, 0.6f);
            foreach (float s in Two) m.Hoop(V3(x + s * 0.5f, 0.33f, z), Out, 0.31f, 0.025f, 12, Dark * 2f, M);
            m.Beam(V3(x - 0.5f, 0.33f, z), V3(x - 0.14f, 0.72f, z), 0.04f, 0.04f, c); m.Beam(V3(x - 0.14f, 0.72f, z), V3(x + 0.4f, 0.74f, z), 0.04f, 0.04f, c); m.Beam(V3(x - 0.02f, 0.3f, z), V3(x + 0.4f, 0.74f, z), 0.04f, 0.04f, c); m.Beam(V3(x + 0.5f, 0.33f, z), V3(x + 0.38f, 0.95f, z), 0.04f, 0.04f, c); m.Beam(V3(x - 0.02f, 0.3f, z), V3(x - 0.16f, 0.85f, z), 0.04f, 0.04f, c);
            m.Box(x - 0.17f, 0.87f, z, 0.24f, 0.06f, 0.14f, Dark * 2f, P);
        }

        // ── 큰길과 다리 ─────────────────────────────

        void BigRoad()
        {
            float half = Math.Max(S.Half, 4f); bool aid = S.Name.Contains("구급차");
            Pillars(G, 4.2f, 0.7f, aid ? White : Cement, aid ? P : K, aid ? Red : Cement * 1.1f);
            // 길 위의 안내판
            float y = 5.5f, w = G * 2f + 0.6f;
            foreach (float s in Two) m.Rod(V3(s * (G + 0.8f), 0f, O + 0.5f), V3(s * (G + 0.8f), y + 0.9f, O + 0.5f), 0.12f, Steel, M, 8);
            foreach (float h in new[] { -0.45f, 0.75f }) m.Beam(V3(-G - 0.8f, y + h, O + 0.5f), V3(G + 0.8f, y + h, O + 0.5f), 0.1f, 0.1f, Steel, M);
            var back = aid ? White : S.Zone == MapLayout.Port ? new Tint(0.15f, 0.32f, 0.5f) : new Tint(0.14f, 0.4f, 0.28f);
            m.Box(0f, y + 0.15f, O + 0.36f, w * 0.72f, 1.3f, 0.08f, Open ? back : back * 0.6f, M, cut: 1f, tex: 0.3f);
            m.Text(S.Name, 0f, y + 0.38f, O + 0.3f, 0.5f, In, aid ? Red : White);
            if (aid) { m.Mark(0f, y - 0.2f, O + 0.3f, 0.5f, 0.16f, In, Red, P); m.Mark(0f, y - 0.2f, O + 0.295f, 0.16f, 0.5f, In, Red, P); }
            else { m.Mark(0f, y - 0.24f, O + 0.3f, 0.09f, 0.42f, In, White, P); foreach (float s in Two) m.Mark(s * 0.11f, y - 0.14f, O + 0.3f, 0.08f, 0.32f, In, White, P, s * -45f); }
            foreach (float s in Two)
            {
                Hood(s * w * 0.25f, y - 0.6f, O + 0.1f, Iron, Cool, 1.6f);
                // 밖으로 이어지는 가드레일과 가로등
                for (float z = O + 1.5f; z < W + 26f; z += 3f) m.Beam(V3(s * (half + 0.9f), 0f, z), V3(s * (half + 0.9f), 0.75f, z), 0.12f, 0.12f, Steel * 0.8f, M);
                m.Beam(V3(s * (half + 0.8f), 0.6f, O + 1f), V3(s * (half + 0.8f), 0.6f, W + 27f), 0.07f, 0.3f, Steel, M, true);
                float lz = O + (s > 0f ? 7f : 15f); m.Rod(V3(s * (half + 1.3f), 0f, lz), V3(s * (half + 1.3f), 6.2f, lz), 0.08f, Iron, M, 6); m.Beam(V3(s * (half + 1.3f), 6.2f, lz), V3(s * (half - 0.2f), 6.5f, lz), 0.08f, 0.08f, Iron); Hood(s * (half - 0.2f), 6.3f, lz, Iron, Warm, 2.2f);
                if (!Far) for (float z = 4.6f; z < W - 1f; z += 2.2f) if (Room(s * (half - 0.25f), z, 0.1f)) { m.Box(s * (half - 0.25f), 0.07f, z, 0.16f, 0.06f, 0.24f, Iron, M); m.Mark(s * (half - 0.25f), 0.08f, z - 0.125f, 0.12f, 0.04f, In, Open ? Lit : Red * 0.5f, P); }
            }
            StopLine(half);
            if (!Open) RoadShut(half);
            else if (aid) Ambulance(half * 0.45f, O + 7f);
            Beyond(half, 2);
        }

        /// <summary>길을 막은 콘크리트와 통행금지 판, 밀어 놓은 흙.</summary>
        void RoadShut(float half)
        {
            foreach (float x in new[] { -3.4f, -1.15f, 1.15f, 3.4f }) Blocker(x * half / 4f, W + 0.45f, 2.1f, x * 1.5f, true);
            m.Ball(-1.6f, 0f, O + 2.8f, 7f, 2.6f, 4f, S.Dirt, R, 4, 8); m.Ball(2.4f, 0f, O + 3.2f, 5.6f, 2f, 3.6f, S.Dirt * 0.9f, R, 4, 8);
            foreach (float s in Two) m.Beam(V3(s * 1f, 0f, W + 0.02f), V3(s * 1f, 2f, W + 0.02f), 0.09f, 0.09f, Iron, M, true);
            m.Box(0f, 1.62f, W - 0.06f, 2.7f, 0.8f, 0.06f, Red, M, tex: 0.3f); m.Text("통행 금지", 0f, 1.62f, W - 0.1f, 0.42f, In, White);
            Striped(V3(-1.35f, 1.02f, W - 0.06f), V3(1.35f, 1.02f, W - 0.06f), 0.18f, Red, White, 7);
        }

        /// <summary>떠날 채비를 한 구급차 (뒷문을 열고 등을 켰다).</summary>
        void Ambulance(float x, float z)
        {
            m.Box(x, 1.35f, z, 2f, 1.9f, 3.6f, White, M, cut: 1f); m.Box(x, 1f, z + 2.5f, 1.9f, 1.2f, 1.6f, White, M); m.Box(x, 1.7f, z + 2.2f, 1.7f, 0.6f, 1f, new Tint(0.14f, 0.2f, 0.24f), M, tex: 0f);
            m.Box(x, 1f, z, 2.03f, 0.2f, 3.5f, Red, M); m.Mark(x, 1.45f, z - 1.81f, 1.6f, 1.5f, In, new Tint(0.95f, 0.88f, 0.7f), P);
            foreach (float s in Two)
            {
                foreach (float w in new[] { -1f, 2.4f }) m.Drum(x + s * 1f - 0.11f, 0.38f, z + w, new[] { 0.38f, 0f, 0.38f, 0.22f }, 10, Dark * 2f, M, Steel, 0f, 0f, -90f);
                m.Box(x + s * 1.36f, 1.45f, z - 2f, 0.07f, 1.6f, 0.85f, White, M, 0f, s * -35f); m.Box(x + s * 0.55f, 2.42f, z + 1.5f, 0.5f, 0.2f, 0.26f, new Tint(1f, 0.35f, 0.25f), P, tex: 0f); Shine(x + s * 0.55f, 2.45f, z + 1.4f, 1.1f, new Tint(1f, 0.35f, 0.25f));
                m.Mark(x + s * 0.85f, 0.8f, z - 1.82f, 0.2f, 0.3f, In, Red * 1.2f, P);
            }
            Shine(x, 1.5f, z - 1.9f, 1.7f, Warm);
        }

        void Bridge()
        {
            float half = Math.Max(S.Half, 4f); var c = new Tint(0.3f, 0.46f, 0.42f); const int Bays = 5; const float Bay = 5.6f;
            // 강물 위로 뻗은 철교
            Water2(-26f, O + 1f, 26f, W + 34f, 0.03f);
            float end = W + 33f, cut = Open ? end : O + 9f;
            Floor(-half, W + 0.1f, half, cut, 0.09f, S.Tar, S.Tar * 0.85f, K, 5);
            if (!Far) for (float z = O + 1f; z < cut - 2f; z += 4f) m.Mark(0f, 0.1f, z, 0.14f, 2f, Up, White * 0.8f, P);
            foreach (float s in Two)
            {
                float x = s * (half + 0.55f);
                for (int i = 0; i <= Bays; i++)
                {
                    float z = O + i * Bay; if (z > cut + 6f && !Open && i < 4) continue;
                    m.Beam(V3(x, 0f, z), V3(x, 5.4f, z), 0.3f, 0.3f, c, M, false, 2f);
                    if (i == Bays || !Open && i == 1) continue;
                    m.Beam(V3(x, i % 2 == 0 ? 0.2f : 5.3f, z), V3(x, i % 2 == 0 ? 5.3f : 0.2f, z + Bay), 0.2f, 0.24f, c * 0.92f); m.Beam(V3(x, 5.4f, z), V3(x, 5.4f, z + Bay), 0.3f, 0.34f, c); m.Beam(V3(x, 1f, z), V3(x, 1f, z + Bay), 0.1f, 0.14f, c * 1.15f);
                }
                Hood(s * (half - 0.2f), 4.7f, O + 0.3f, Iron, Warm, 1.8f); Hood(s * (half - 0.2f), 4.7f, O + Bay * 2f, Iron, Warm, 1.8f);
            }
            for (int i = 0; i <= Bays; i++) if (Open || i < 2 || i > 3) m.Beam(V3(-half - 0.5f, 5.4f, O + i * Bay), V3(half + 0.5f, 5.4f, O + i * Bay), 0.26f, 0.3f, c);
            Pillars(G, 4.4f, 0.9f, new Tint(0.58f, 0.56f, 0.5f), R, Cement);
            Board(S.Name, 0f, 6f, O, 4.4f, 0.8f, Open ? c * 0.7f : Iron, White);
            StopLine(half);
            if (!Open)
            {
                // 가운데가 끊어져 상판이 물로 기울었다
                m.Box(0.4f, -0.2f, cut + 2.1f, half * 1.8f, 0.3f, 5f, S.Tar, K, 16f, 0f, 5f); m.Box(-1.4f, 0.1f, cut + 7f, 3f, 0.3f, 2.6f, Cement, K, -18f, 20f, 9f);
                foreach (float x in new[] { -3.2f, 0f, 3.2f }) { m.Beam(V3(x, 0.05f, cut - 0.1f), V3(x * 1.05f, -0.1f, cut + 1.2f), 0.05f, 0.05f, new Tint(0.45f, 0.25f, 0.15f)); }
                RoadShutLow(half);
            }
        }

        void RoadShutLow(float half)
        {
            foreach (float x in new[] { -3.4f, -1.15f, 1.15f, 3.4f }) Blocker(x * half / 4f, W + 0.45f, 2.1f, x * 1.5f, true);
            m.Box(0f, 1.5f, W - 0.06f, 2.7f, 0.8f, 0.06f, Red, M, tex: 0.3f); m.Text("다리 끊김", 0f, 1.5f, W - 0.1f, 0.42f, In, White);
            foreach (float s in Two) m.Beam(V3(s * 1f, 0f, W), V3(s * 1f, 1.9f, W), 0.09f, 0.09f, Iron, M, true);
        }

        // ── 산길과 벌목로 ─────────────────────────────

        void Trail()
        {
            float half = Math.Max(S.Half, 1.6f);
            bool dike = S.Name.Contains("둑"), walk = S.Name.Contains("산책"), pit = S.Name.Contains("채석"), mine = S.Name.Contains("광산");
            int path = S.Path == 0 ? 1 : S.Path;
            if (walk)
            {
                // 공원 산책로: 벽돌 기둥과 덩굴 시렁
                Pillars(G, 2.7f, 0.7f, new Tint(0.6f, 0.38f, 0.3f), Br, White * 0.9f);
                for (int i = 0; i < 5; i++) { float z = O + 0.6f + i * 1.5f; foreach (float s in Two) m.Beam(V3(s * (G - 0.1f), 0f, z), V3(s * (G - 0.1f), 3f, z), 0.15f, 0.15f, White, Wd); m.Box(0f, 3.1f, z, G * 2f + 0.8f, 0.16f, 0.14f, White, Wd); }
                if (!Far) for (int i = 0; i < 18; i++) m.Ball(m.Next(-G, G), 3.2f + m.Next(0f, 0.2f), O + m.Next(0.3f, 7f), 1f, 0.34f, 0.9f, new Tint(0.26f, 0.4f, 0.2f) * m.Next(0.8f, 1.2f), P, 3, 6);
                foreach (float s in Two) { Bulb(s * (G + 0.3f), 3.05f, W + 0.5f, 0.32f, Warm, 1.7f); Hood(s * 1.5f, 2.8f, O + 3.6f, Iron); }
            }
            else
            {
                // 담장이 무너져 생긴 길목: 돌무더기와 통나무 문
                foreach (float s in Two)
                {
                    m.Box(s * (G + 0.25f), 1.3f, W + 0.5f, 0.7f, 2.6f, 1f, Cement * 0.95f, K, 0f, 0f, s * -7f, cut: 0.7f); m.Box(s * (G + 0.5f), 3f, W + 0.5f, 0.6f, 1.6f, 1.05f, Cement, K, 0f, 0f, s * -18f, cut: 0.7f);
                    for (int i = 0; i < 5; i++) Boulder(s * (G - 0.35f + m.Next(0f, 1.5f)), 0.18f, W - 0.35f + m.Next(0f, 1.7f), m.Next(0.5f, 1.1f), m.Next(0.4f, 0.8f), m.Next(0.5f, 0.9f), i * 50f);
                    m.Rod(V3(s * (G - 0.25f), 0f, O + 1f), V3(s * (G - 0.35f), 3.5f, O + 1f), 0.15f, Timber, Wd, 7);
                }
                m.Rod(V3(-G - 0.5f, 3.4f, O + 1f), V3(G + 0.5f, 3.55f, O + 1f), 0.15f, Timber * 1.1f, Wd, 7);
                Board(S.Name, 0f, 2.98f, O + 0.9f, Math.Min(G * 1.5f, 3.4f), 0.56f, Timber * 1.3f, Dark, Wd);
                foreach (float s in Two) { m.Cable(V3(s * (G - 0.9f), 3.4f, O + 1f), V3(s * (G - 0.9f), 2.75f, O + 1f), 0f, 0.012f, Dark, 1); Lantern(s * (G - 0.9f), 2.4f, O + 1f, Iron); }
            }
            Arrows(dike ? "둑길" : pit ? "채석장" : mine ? "마을" : walk ? "공원" : "산길");
            Ribbons(half, dike);
            foreach (float s in Two) if (!walk && Room(s * (half + 1.5f), 6.6f, 0.5f)) Cairn(s * (half + 1.5f), 6.6f);
            if (dike)
            {
                // 널을 깐 둑 위의 길, 양옆은 물
                foreach (float s in Two) Water2(s < 0f ? -18f : half + 0.9f, O + 0.6f, s < 0f ? -half - 0.9f : 18f, W + 30f, 0.03f);
                int n = Far ? 6 : 22; for (int i = 0; i < n; i++) { if (!Open && i % 5 > 2) continue; m.Box(m.Next(-0.08f, 0.08f), 0.14f, W + 0.3f + i * (Far ? 1.5f : 0.42f), half * 1.7f, 0.07f, Far ? 1.3f : 0.34f, Timber * m.Next(0.9f, 1.35f), Wd, 0f, m.Next(-3f, 3f)); }
            }
            if (pit) foreach (float s in Two) for (int i = 0; i < 4; i++) m.Box(s * (half + 2.2f + i % 2 * 1.3f), 0.55f + i / 2 * 1.1f, O + 2.5f + i % 2 * 0.3f, 1.3f, 1.05f, 1.1f, Stone * m.Next(0.95f, 1.2f), R, 0f, i * 5f, cut: 0.6f);
            if (mine) Cart(half + 1.9f, O + 1.9f, 12f, true);
            if (Snow) foreach (float s in Two) for (int i = 0; i < 4; i++) { float z = 5.5f + i * 3.4f, x = s * (half + 0.55f); if (!Room(x, z, 0.15f) && z < W) continue; m.Rod(V3(x, 0f, z), V3(x, 1.7f, z), 0.035f, Gold, M, 5); m.Rod(V3(x, 1.7f, z), V3(x, 2.2f, z), 0.04f, Red, M, 5); }
            if (!Open)
            {
                // 굴러떨어진 바위와 쓰러진 통나무가 길목을 메웠다
                for (int i = 0; i < 9; i++) { float t = i / 8f; Boulder(-G + 0.5f + t * (G * 2f - 1f), 0.5f + i % 3 * 0.35f, W + 0.7f + i % 2 * 0.8f, m.Next(1.3f, 2f), m.Next(1.1f, 1.8f), m.Next(1.1f, 1.7f), i * 40f); }
                m.Rod(V3(-G - 0.4f, 0.5f, W - 0.1f), V3(G + 0.2f, 1.9f, W + 0.2f), 0.2f, Timber * 0.8f, Wd, 7); m.Rod(V3(-G + 0.2f, 1.7f, W), V3(G + 0.5f, 0.4f, W - 0.15f), 0.17f, Timber, Wd, 7);
                Cross(0f, 1.25f, W - 0.34f, 1f);
            }
            else if (!Far && !dike) for (int i = 0; i < 4; i++) m.Box(0f, 0.1f, W + 1f + i * 2f, half * 1.5f, 0.14f, 0.26f, Timber * m.Next(0.9f, 1.2f), Wd, 0f, m.Next(-5f, 5f));
            Beyond(half, path);
        }

        /// <summary>갈림길의 화살 푯말.</summary>
        void Arrows(string to)
        {
            float half = Math.Max(S.Half, 1.6f), z = 5.2f, s = -Side(half + 1.1f, z, 0.3f); s = s != 0f && Room(s * (half + 1.1f), z, 0.3f) ? s : -s;
            if (s == 0f) return;
            float x = s * (half + 1.1f);
            m.Beam(V3(x, 0f, z), V3(x, 2.3f, z), 0.12f, 0.12f, Timber * 0.85f, Wd, true);
            for (int i = 0; i < 2; i++)
            {
                float y = 2.05f - i * 0.42f, w = i == 0 ? 1.15f : 0.85f, k = i == 0 ? -s : s; var c = Timber * (i == 0 ? 1.45f : 1.2f);
                m.Box(x + k * 0.2f, y, z - 0.09f, w, 0.3f, 0.05f, c, Wd, 0f, 0f, i == 0 ? 3f : -5f);
                m.Plate(new[] { V3(x + k * (0.2f + w * 0.5f), y - 0.2f, z - 0.1f), V3(x + k * (0.2f + w * 0.5f), y + 0.2f, z - 0.1f), V3(x + k * (0.45f + w * 0.5f), y, z - 0.1f) }, In, i == 0 ? Open ? Green : Red : c, Wd);
                if (i == 0) m.Text(to, x + k * 0.2f, y, z - 0.125f, 0.22f, In, Dark);
            }
        }

        /// <summary>길을 따라 걸어 둔 표시 리본. 닫힌 곳은 끊어져 땅에 늘어졌다.</summary>
        void Ribbons(float half, bool rope)
        {
            foreach (float s in Two)
            {
                var last = Vector3.Zero; bool has = false;
                for (int i = 0; i < 4; i++)
                {
                    float x = s * (half + 0.75f), z = 4.4f + i * 2.4f;
                    if (z > W - 0.4f) break;
                    if (!Room(x, z, 0.15f)) { has = false; continue; }
                    var top = V3(x, 1.05f, z);
                    m.Beam(V3(x, 0f, z), top + Up * 0.08f, 0.07f, 0.07f, Timber, Wd, true); m.Box(x, 0.98f, z, 0.1f, 0.12f, 0.1f, Open ? White : Red, P);
                    if (has)
                    {
                        if (Open) m.Cable(last, top, rope ? 0.14f : 0.1f, rope ? 0.03f : 0.016f, rope ? new Tint(0.6f, 0.5f, 0.34f) : Gold, 4);
                        else m.Cable(last, V3(x, 0.06f, z - 0.6f), 0.3f, 0.02f, Red, 4);
                        if (Open && !Far) for (int k = 1; k < 4; k++) { var q = Vector3.Lerp(last, top, k / 4f) - Up * 0.1f; m.Leaf(q, q + Out * 0.07f, q + V3(s * 0.05f, -0.34f, 0.1f), q + V3(s * 0.05f, -0.36f, 0.02f), Right * s, k % 2 == 0 ? Red : Gold, P); }
                    }
                    last = top; has = true;
                }
            }
        }

        void Cairn(float x, float z)
        {
            float y = 0f;
            for (int i = 0; i < 5; i++) { float w = 0.72f - i * 0.12f, h = 0.2f - i * 0.015f; Boulder(x + m.Next(-0.03f, 0.03f), y + h * 0.5f, z, w, h * 1.25f, w * 0.9f, i * 37f); y += h * 0.9f; }
        }

        void Logs(float x, float z, float len, int wide, float yaw)
        {
            m.Place(x, 0f, z, 0f, yaw);
            for (int r = 0; r < wide; r++) for (int i = 0; i < wide - r; i++)
            {
                float y = 0.24f + r * 0.4f, d = (i - (wide - r - 1) * 0.5f) * 0.47f, l = len * m.Next(0.9f, 1.05f); var c = new Tint(0.36f, 0.27f, 0.2f) * m.Next(0.85f, 1.15f);
                m.Rod(V3(-l * 0.5f, y, d), V3(l * 0.5f, y, d), 0.23f, c, Wd, Far ? 4 : 7);
                if (!Far) foreach (float s in Two) m.Drum(s * l * 0.5f, y, d, new[] { 0.23f, 0f, 0.23f, 0.01f }, 7, c, Wd, new Tint(0.72f, 0.56f, 0.36f), 0f, 0f, -s * 90f);
            }
            m.Place();
        }

        void Logging()
        {
            float half = Math.Max(S.Half, 2.5f);
            foreach (float s in Two)
            {
                // 통나무를 세워 만든 문기둥
                for (int i = 0; i < 3; i++) m.Rod(V3(s * (G + 0.15f + i * 0.42f), 0f, W + 0.5f), V3(s * (G + 0.15f + i * 0.42f), 4.4f - i * 0.35f, W + 0.5f), 0.24f, Timber * m.Next(0.8f, 1.1f), Wd, 8);
                if (Room(s * (G + 3.2f), W - 0.75f, 0.6f)) Logs(s * (G + 3.2f), W - 0.75f, 3.2f, 3, 0f);
                Logs(s * (half + 2.9f), O + 5f, 4.4f, 5, 90f + s * 4f);
                if (Room(s * (half + 1.3f), 7f, 0.5f)) { float x = s * (half + 1.3f); m.Drum(x, 0f, 7f, new[] { 0.36f, 0f, 0.27f, 0.38f }, 9, new Tint(0.36f, 0.27f, 0.2f), Wd, new Tint(0.72f, 0.56f, 0.36f)); if (s > 0f && !Far) { m.Beam(V3(x, 0.4f, 7f), V3(x + 0.34f, 0.95f, 7f), 0.04f, 0.05f, Timber * 1.3f, Wd, true); m.Box(x + 0.02f, 0.42f, 7f, 0.22f, 0.14f, 0.05f, Steel, M, 0f, 0f, 30f); } }
                Lantern(s * (G - 0.45f), 3.2f, W + 0.5f, Iron);
            }
            m.Rod(V3(-G - 1f, 3.85f, W + 0.5f), V3(G + 1f, 3.85f, W + 0.5f), 0.22f, Timber, Wd, 8);
            Board(S.Name, 0f, 4.35f, W + 0.4f, 3.2f, 0.6f, Timber * 1.35f, Dark, Wd);
            // 톱 두 자루를 엇걸었다
            if (!Far) foreach (float s in Two) { m.Box(s * 2.1f, 4.3f, W + 0.35f, 1.1f, 0.2f, 0.02f, Steel, M, 0f, 0f, s * 28f); m.Box(s * 2.6f, 4.3f + 0.27f, W + 0.35f, 0.14f, 0.26f, 0.05f, Red, Wd, 0f, 0f, s * 28f); }
            Ribbons(half, false); Arrows("벌목장");
            if (Open) { m.Rod(V3(-G + 0.1f, 1f, W + 0.2f), V3(-G - 0.3f, 4.9f, W + 0.9f), 0.14f, White, Wd, 7); Sled(half * 0.35f, O + 9f); }
            else
            {
                for (int i = 0; i < 3; i++) m.Rod(V3(-G - 0.4f, 0.5f + i * 0.75f, W + 0.1f), V3(G + 0.4f, 0.42f + i * 0.8f, W + 0.1f), 0.2f, Timber * m.Next(0.85f, 1.2f), Wd, 8);
                Logs(0f, O + 1.9f, G * 2.2f, 4, 3f); Cross(0f, 1.3f, W - 0.16f, 1f);
            }
            Beyond(half, 1);
        }

        /// <summary>통나무를 실은 끌개.</summary>
        void Sled(float x, float z)
        {
            foreach (float s in Two) { m.Beam(V3(x + s * 0.6f, 0.12f, z - 1.6f), V3(x + s * 0.6f, 0.12f, z + 1.8f), 0.14f, 0.16f, Timber, Wd, true); m.Beam(V3(x + s * 0.6f, 0.12f, z - 1.6f), V3(x + s * 0.6f, 0.5f, z - 2.1f), 0.14f, 0.16f, Timber, Wd, true); }
            for (int i = 0; i < 5; i++) m.Rod(V3(x - 0.5f + i % 3 * 0.48f + i / 3 * 0.24f, 0.44f + i / 3 * 0.42f, z - 1.5f), V3(x - 0.5f + i % 3 * 0.48f + i / 3 * 0.24f, 0.44f + i / 3 * 0.42f, z + 1.7f), 0.22f, new Tint(0.4f, 0.3f, 0.22f) * (0.9f + i * 0.05f), Wd, 7);
        }

        // ── 철로 ─────────────────────────────

        void Tracks(float z0, float z1, float gauge, float y)
        {
            foreach (float s in Two) { m.Box(s * gauge, y + 0.07f, (z0 + z1) * 0.5f, 0.09f, 0.14f, z1 - z0, new Tint(0.38f, 0.3f, 0.25f), M, tex: 0.5f); m.Mark(s * gauge, y + 0.143f, (z0 + z1) * 0.5f, 0.05f, z1 - z0, Up, Steel * 1.1f, M); }
            if (Far) return;
            for (float z = z0 + 0.3f; z < z1; z += 0.75f) m.Box(0f, y + 0.02f, z, gauge * 3.1f, 0.08f, 0.24f, Timber * m.Next(0.6f, 0.85f), Wd);
        }

        void Rail()
        {
            Floor(-2f, W + 0.1f, 2f, W + 36f, 0.035f, Stone * 0.75f, Stone * 0.65f, R, 4);
            Tracks(W + 0.1f, W + 35f, 0.75f, 0.03f);
            Pillars(G, 4.9f, 0.8f, new Tint(0.52f, 0.34f, 0.28f), Br, Cement);
            foreach (float y in new[] { 4.9f, 5.7f }) m.Beam(V3(-G - 0.8f, y, W + 0.5f), V3(G + 0.8f, y, W + 0.5f), 0.14f, 0.14f, Iron);
            for (int i = 0; i < 6; i++) { float a = -G - 0.8f + i * (G * 2f + 1.6f) / 6f, b = a + (G * 2f + 1.6f) / 6f; m.Beam(V3(a, i % 2 == 0 ? 4.9f : 5.7f, W + 0.5f), V3(b, i % 2 == 0 ? 5.7f : 4.9f, W + 0.5f), 0.08f, 0.08f, Iron); }
            Board(S.Name, 0f, 5.3f, W + 0.36f, 3.3f, 0.62f, new Tint(0.16f, 0.24f, 0.34f), White);
            foreach (float s in Two) Hood(s * 1.8f, 4.5f, W + 0.5f, Iron, Warm, 1.6f);
            // 팔을 드는 신호기
            float sx = Side(3f, 8.4f, 0.3f); if (sx == 0f) sx = 1f; sx *= 3f;
            m.Rod(V3(sx, 0f, 8.4f), V3(sx, 4.6f, 8.4f), 0.09f, White, M, 7); m.Drum(sx, 4.6f, 8.4f, new[] { 0.14f, 0f, 0.01f, 0.24f }, 7, Red, M);
            float k = -Math.Sign(sx), lift = Open ? 0.8f : 0f; var hub = V3(sx, 4.1f, 8.3f); var d = V3(k * (float)Math.Cos(lift), (float)Math.Sin(lift), 0f);
            Striped(hub, hub + d * 1.5f, 0.26f, Open ? Green : Red, White, 4);
            Bulb(sx - k * 0.22f, 4.1f, 8.26f, 0.22f, Go, 1.3f); if (!Open) m.Ball(sx - k * 0.22f, 3.8f, 8.26f, 0.22f, 0.22f, 0.22f, Red * 0.9f, P, 3, 6);
            if (Open) HandCar(O + 3.5f);
            else
            {
                // 차막이: 선로를 휘어 올린 삼각 틀과 붉은 들보
                foreach (float s in Two) { m.Beam(V3(s * 0.75f, 0.05f, W - 0.6f), V3(s * 0.75f, 1.35f, W + 0.35f), 0.12f, 0.14f, Iron * 1.2f, M, true); m.Beam(V3(s * 0.75f, 1.3f, W + 0.3f), V3(s * 0.75f, 0.05f, W + 1.5f), 0.12f, 0.14f, Iron * 1.2f, M, true); m.Drum(s * 0.85f, 1.15f, W + 0.16f, new[] { 0.2f, 0f, 0.2f, 0.24f }, 9, Dark * 2f, M, Steel, -90f); }
                Striped(V3(-G + 0.1f, 1.15f, W + 0.25f), V3(G - 0.1f, 1.15f, W + 0.25f), 0.42f, Red, White, 7);
                Boxcar(O + 4.6f);
            }
            Beyond(2f, 0, 36f);
        }

        /// <summary>손으로 저어 가는 수레.</summary>
        void HandCar(float z)
        {
            m.Box(0f, 0.62f, z, 1.7f, 0.14f, 2.2f, Timber * 1.15f, Wd, cut: 0.6f);
            foreach (float s in Two) foreach (float q in Two) m.Drum(s * 0.75f - 0.05f, 0.42f, z + q * 0.7f, new[] { 0.26f, 0f, 0.26f, 0.1f }, 10, Iron, M, Steel, 0f, 0f, -90f);
            foreach (float s in Two) m.Beam(V3(s * 0.28f, 0.7f, z), V3(0f, 1.5f, z), 0.08f, 0.08f, Red, M);
            m.Beam(V3(0f, 1.25f, z - 1f), V3(0f, 1.72f, z + 1f), 0.07f, 0.09f, Iron * 1.3f, M, true); foreach (float s in Two) m.Rod(V3(-0.5f, 1.49f + s * 0.235f, z + s), V3(0.5f, 1.49f + s * 0.235f, z + s), 0.03f, Timber * 1.4f, Wd, 5);
            Lantern(0.6f, 0.69f, z - 0.85f, Red); Case(-0.5f, 0.69f, z + 0.6f, 0.5f, 10f, Timber);
        }

        /// <summary>선로를 가로막고 선 화차.</summary>
        void Boxcar(float z)
        {
            var c = new Tint(0.44f, 0.24f, 0.18f);
            m.Box(0f, 2.1f, z + 1.5f, 2.6f, 2.5f, 5.4f, c, M, cut: 1f, tex: 0.7f); m.Box(0f, 3.42f, z + 1.5f, 2.8f, 0.16f, 5.6f, Iron, M); m.Box(0f, 0.72f, z + 1.5f, 2.2f, 0.26f, 5.4f, Iron, M);
            for (int i = 0; i < 6 && !Far; i++) m.Box(-1.2f + i * 0.48f, 2.1f, z - 1.23f, 0.07f, 2.4f, 0.06f, c * 0.8f, M);
            foreach (float s in Two) foreach (float q in new[] { 0f, 3f }) m.Drum(s * 0.75f - 0.06f, 0.45f, z + q, new[] { 0.38f, 0f, 0.38f, 0.12f }, 10, Iron, M, Steel, 0f, 0f, -90f);
            Cross(0f, 2.1f, z - 1.3f, 1.5f);
        }

        // ── 정류장 ─────────────────────────────

        void BusStop()
        {
            float half = Math.Max(S.Half, 3f); var c = new Tint(0.24f, 0.44f, 0.5f);
            Pillars(G, 3.9f, 0.6f, Cement, K, c);
            // 담장에 붙인 얕은 대합 지붕과 긴 의자
            float s = Side(G + 2.5f, W - 0.7f, 0.7f); if (s == 0f) s = 1f; float x = s * (G + 2.5f);
            m.Box(x, 2.55f, W - 0.75f, 3.8f, 0.12f, 1.5f, c, M, 4f, cut: 0.8f); foreach (float q in Two) m.Rod(V3(x + q * 1.75f, 0f, W - 1.35f), V3(x + q * 1.75f, 2.5f, W - 1.35f), 0.05f, Iron, M, 6);
            m.Box(x, 0.46f, W - 0.35f, 2.8f, 0.08f, 0.42f, Timber * 1.3f, Wd); foreach (float q in Two) m.Box(x + q * 1.1f, 0.22f, W - 0.35f, 0.08f, 0.44f, 0.36f, Iron, M);
            m.Box(x - 1.1f, 1.55f, W - 0.05f, 0.9f, 1.1f, 0.06f, White, M); if (!Far) for (int i = 0; i < 5; i++) m.Mark(x - 1.1f, 1.95f - i * 0.18f, W - 0.09f, 0.7f, 0.05f, In, i == 0 ? c : Iron, P);
            m.Box(x + 0.6f, 1.55f, W - 0.05f, 1.5f, 1.1f, 0.06f, new Tint(0.72f, 0.5f, 0.42f), P); Hood(x, 2.3f, W - 0.8f, Iron, Cool, 1.6f);
            // 둥근 정류장 표지
            float px = Side(half + 0.6f, 6.2f, 0.25f); if (px != 0f)
            {
                px *= half + 0.6f; m.Rod(V3(px, 0f, 6.2f), V3(px, 2.9f, 6.2f), 0.045f, White, M, 6); m.Drum(px, 2.75f, 6.16f, new[] { 0.42f, 0f, 0.42f, 0.05f }, 14, c, M, c, -90f); m.Text("버스", px, 2.75f, 6.09f, 0.34f, In, White); m.Box(px, 2.05f, 6.15f, 0.6f, 0.5f, 0.04f, Open ? White : Red, M); if (!Open) m.Text("운휴", px, 2.05f, 6.11f, 0.24f, In, White);
            }
            Board(S.Name, 0f, 4.5f, W + 0.4f, 4f, 0.66f, c, White); m.Beam(V3(-G - 0.4f, 4.1f, W + 0.5f), V3(G + 0.4f, 4.1f, W + 0.5f), 0.14f, 0.14f, Iron);
            m.Mark(0f, 0.07f, 6.2f, half * 1.6f, 1.5f, Up, Gold * 0.9f, P); if (!Far) { m.Place(0f, 0f, 6.2f, 0f, 180f); m.Text("정류장", 0f, 0.078f, 0f, 1f, Up, S.Tar); m.Place(); }
            if (Open) Coach(0.6f, O + 4.6f, c); else { RoadShut(half); }
            Beyond(half, 2);
        }

        /// <summary>문을 연 채 기다리는 버스 (옆모습).</summary>
        void Coach(float x, float z, Tint c)
        {
            const float L = 9.4f;
            m.Box(x, 1.95f, z, L, 2.2f, 2.4f, White, M, cut: 1.2f); m.Box(x, 1.15f, z, L + 0.03f, 0.75f, 2.43f, c, M, cut: 1.2f); m.Box(x, 3.12f, z, L * 0.97f, 0.16f, 2.2f, White * 0.9f, M);
            var glow = new Tint(1f, 0.9f, 0.62f);
            for (int i = 0; i < 5; i++) m.Mark(x - 2.9f + i * 1.45f, 2.3f, z - 1.225f, 1.25f, 0.95f, In, glow, P);
            foreach (float s in Two) m.Mark(x + s * L * 0.503f, 2.3f, z, 2.1f, 1.1f, Right * s, new Tint(0.16f, 0.22f, 0.26f), M);
            // 앞문: 접혀 열리고 안이 환하다
            m.Mark(x - 3.95f, 1.6f, z - 1.23f, 0.95f, 2.1f, In, glow, P); foreach (float s in Two) m.Box(x - 3.95f + s * 0.52f, 1.6f, z - 1.42f, 0.05f, 2.1f, 0.42f, c * 0.8f, M); m.Box(x - 3.95f, 0.5f, z - 1.4f, 0.95f, 0.1f, 0.36f, Iron, M);
            foreach (float w in new[] { -2.9f, 2.8f }) foreach (float s in Two) m.Drum(x + w, 0.5f, z + s * 1.12f - 0.13f, new[] { 0.5f, 0f, 0.5f, 0.26f }, 12, Dark * 2f, M, Steel, 90f);
            foreach (float w in new[] { -2.9f, 2.8f }) m.Drum(x + w, 0.5f, z - 1.1f, new[] { 0.5f, 0f, 0.5f, 0.15f }, 12, Dark * 2f, M, Steel, -90f);
            m.Box(x - 1f, 3.05f, z - 1.24f, 3f, 0.36f, 0.05f, Dark, M); m.Text("탈출", x - 1f, 3.05f, z - 1.28f, 0.3f, In, new Tint(1f, 0.75f, 0.3f));
            Shine(x - 3.95f, 1.8f, z - 1.5f, 1.8f, Warm); Shine(x + 1f, 2.3f, z - 1.3f, 2f, Warm); Bulb(x - L * 0.51f, 0.95f, z - 0.8f, 0.26f, Cool, 1.6f);
        }

        // ── 하역장 ─────────────────────────────

        void Dock()
        {
            bool market = S.Name.Contains("시장"); float half = Math.Max(S.Half, 3f); var c = market ? new Tint(0.66f, 0.32f, 0.24f) : new Tint(0.34f, 0.42f, 0.44f);
            // 하역장의 앞면: 큰 문 하나와 옆의 작은 창구
            float door = half + 0.2f, side = (G - door) * 0.5f + 0.6f;
            foreach (float s in Two) { m.Box(s * (door + side), 2.5f, W + 0.5f, side * 2f, 5f, 1.1f, market ? new Tint(0.62f, 0.42f, 0.34f) : Cement, market ? Br : K, cut: 1f); for (int i = 0; i < 6 && !Far; i++) m.Mark(s * (door + 0.16f), 0.3f + i * 0.5f, W - 0.06f, 0.3f, 0.26f, In, i % 2 == 0 ? Gold : Dark, P, 20f); }
            m.Box(0f, 4.55f, W + 0.5f, door * 2f, 0.9f, 1.1f, c, M, cut: 1f);
            Board(S.Name, 0f, 4.55f, W - 0.08f, 3.8f, 0.62f, c * 0.6f, White);
            if (market)
            {
                // 줄무늬 차양
                int n = Far ? 5 : 11; for (int i = 0; i < n; i++) { float a = -G - 0.4f + i * (G * 2f + 0.8f) / n, b = a + (G * 2f + 0.8f) / n; var t = i % 2 == 0 ? c : White; m.Leaf(V3(a, 4f, W - 0.05f), V3(b, 4f, W - 0.05f), V3(b, 3.35f, W - 1.6f), V3(a, 3.35f, W - 1.6f), Up, t, P); m.Leaf(V3(a, 3.35f, W - 1.6f), V3(b, 3.35f, W - 1.6f), V3(b, 3.05f, W - 1.62f), V3(a, 3.05f, W - 1.62f), In, t, P); }
            }
            foreach (float s in Two) { Hood(s * (door - 0.6f), 3.9f, W - 0.3f, Iron, market ? Warm : Cool, 1.6f); m.Box(s * (door - 0.25f), 0.5f, W - 0.1f, 0.24f, 0.7f, 0.2f, Dark * 2f, P); }
            // 담장 곁에 쌓은 짐
            foreach (float s in Two)
            {
                float x = s * (G + 1.6f); if (!Room(x, W - 0.7f, 0.7f)) continue;
                m.Box(x, 0.08f, W - 0.7f, 1.3f, 0.14f, 1.1f, Timber * 1.1f, Wd); for (int i = 0; i < 4; i++) Case(x - 0.3f + i % 2 * 0.6f, 0.15f + i / 2 * 0.5f, W - 0.7f, 0.56f, i * 7f, Timber * (0.95f + i * 0.08f));
                if (market && !Far) for (int i = 0; i < 9; i++) m.Ball(x - 0.35f + i % 3 * 0.13f + (i > 4 ? 0.45f : 0f), 1.1f, W - 0.85f + i / 3 * 0.13f, 0.15f, 0.15f, 0.15f, i > 4 ? new Tint(0.84f, 0.5f, 0.16f) : new Tint(0.7f, 0.2f, 0.16f), P, 3, 5);
            }
            if (Open)
            {
                // 감아올린 문과 뒤를 대고 선 트럭
                m.Drum(-door, 3.95f, W + 0.6f, new[] { 0.3f, 0f, 0.3f, door * 2f }, 10, Steel * 0.8f, M, null, 0f, 0f, -90f);
                Hauler(0f, O + 1.7f, market ? new Tint(0.3f, 0.44f, 0.56f) : new Tint(0.5f, 0.46f, 0.34f));
            }
            else
            {
                m.Box(0f, 2.05f, W + 0.4f, door * 2f, 4.1f, 0.12f, Steel * 0.75f, M, cut: 1f); for (int i = 0; i < (Far ? 5 : 13); i++) m.Box(0f, 0.2f + i * (Far ? 0.8f : 0.3f), W + 0.33f, door * 2f, 0.06f, 0.05f, Steel * 0.6f, M);
                Cross(0f, 2f, W + 0.26f, 1.7f); m.Box(0f, 0.16f, W + 0.25f, 0.34f, 0.2f, 0.12f, Gold, M);
                Board("폐쇄", -door - side, 2.2f, W - 0.1f, 1f, 0.5f, Red, White, M, false);
            }
            Beyond(half, S.Path == 2 ? 2 : 1);
        }

        /// <summary>짐칸을 열고 발판을 내린 트럭 (뒷모습). z 는 짐칸의 뒤끝.</summary>
        void Hauler(float x, float z, Tint c)
        {
            const float L = 6.4f, H = 1.25f;
            m.Box(x, H - 0.14f, z + L * 0.5f, 2.5f, 0.28f, L, Iron, M);
            foreach (float s in Two) { m.Box(x + s * 1.22f, H + 1.15f, z + L * 0.5f, 0.08f, 2.3f, L, c, M, cut: 1.2f); m.Box(x + s * 1.75f, H + 1.15f, z + 0.35f, 0.07f, 2.25f, 1.1f, c * 0.9f, M, 0f, s * 58f); foreach (float w in new[] { 1.5f, 2.7f, 7.6f }) m.Drum(x + s * 1.02f - 0.16f, 0.52f, z + w, new[] { 0.52f, 0f, 0.52f, 0.32f }, 12, Dark * 2f, M, Steel, 0f, 0f, -90f); m.Mark(x + s * 1.05f, H - 0.16f, z - 0.02f, 0.3f, 0.2f, In, new Tint(0.95f, 0.25f, 0.16f), P); Shine(x + s * 1.05f, H - 0.16f, z - 0.06f, 0.7f, new Tint(1f, 0.25f, 0.15f)); }
            m.Box(x, H + 2.32f, z + L * 0.5f, 2.52f, 0.08f, L, c * 1.05f, M); m.Quad(V3(x - 1.2f, H, z + L), V3(x - 1.2f, H + 2.3f, z + L), V3(x + 1.2f, H + 2.3f, z + L), V3(x + 1.2f, H, z + L), In, c * 0.5f, M); m.Box(x, 1.7f, z + L + 1.1f, 2.3f, 2.1f, 1.8f, c, M);
            // 짐칸 바닥과 안의 짐, 비스듬한 발판
            m.Quad(V3(x - 1.2f, H + 0.01f, z), V3(x - 1.2f, H + 0.01f, z + L), V3(x + 1.2f, H + 0.01f, z + L), V3(x + 1.2f, H + 0.01f, z), Up, Timber * 1.1f, Wd);
            for (int i = 0; i < 4; i++) Case(x - 0.7f + i % 2 * 1.3f, H + i / 2 * 0.62f, z + 3.6f + i % 2 * 0.5f, 0.85f, i * 11f, Timber * (0.9f + i * 0.1f));
            m.Box(x, H * 0.5f, z - 1.05f, 1.7f, 0.07f, 2.5f, Steel * 0.9f, M, -29f, cut: 0.8f);
            Shine(x, H + 1.9f, z + 1.2f, 1.9f, Warm); m.Ball(x, H + 2.2f, z + 1.2f, 0.2f, 0.12f, 0.2f, new Tint(1f, 0.95f, 0.75f), P, 3, 6);
        }
    }
}
