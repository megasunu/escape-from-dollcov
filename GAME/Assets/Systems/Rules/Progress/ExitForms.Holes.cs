using System;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>구멍과 물길, 뒷길과 탈것으로 나가는 곳: 지하철, 터널, 갱도, 지하 통로, 배수관, 수문, 환기구, 배, 밀수꾼의 뒷길, 수송기, 이착륙장, 승강장.</summary>
    public sealed partial class ExitForms
    {
        // ── 지하철역 ─────────────────────────────

        void Subway()
        {
            // 담장의 틈이 없으면 (광장 한가운데) 고리 바로 밖에 선다
            bool plaza = S.Gap <= 0f; if (plaza) D.Tall.Add((V3(-2.2f, 0f, 4.2f), V3(2.2f, 3.4f, 11f))); float z = plaza ? 4.3f : W - 0.2f, half = plaza ? 1.7f : 3.1f, len = 6.2f; var c = new Tint(0.2f, 0.38f, 0.44f); var stone = new Tint(0.6f, 0.59f, 0.55f);
            if (!plaza) Pillars(G, 4.3f, 0.8f, stone, K, c);
            // 안쪽일수록 낮고 어두운 계단: 땅을 팔 수 없으므로 디딤판의 밝기로 깊이를 나타낸다
            int n = 12; for (int i = 0; i < n; i++) { float t = i / (float)n, d = z + 0.25f + t * (len - 0.3f), dd = (len - 0.3f) / n; var k = Tint.Mix(stone, Dark, Math.Min(1f, t * 1.5f)) * (Open ? 1f : 0.75f); m.Quad(V3(-half, 0.1f - t * 0.05f, d), V3(-half, 0.1f - t * 0.05f, d + dd * 0.72f), V3(half, 0.1f - t * 0.05f, d + dd * 0.72f), V3(half, 0.1f - t * 0.05f, d), Up, k, K, 0f, 0.3f, false); m.Quad(V3(-half, 0.1f - t * 0.05f, d + dd * 0.72f), V3(-half, 0.1f - t * 0.05f, d + dd), V3(half, 0.1f - t * 0.05f, d + dd), V3(half, 0.1f - t * 0.05f, d + dd * 0.72f), Up, k * 0.4f, K, 0f, 0.1f, false); }
            if (!Far) foreach (float s in Two) for (int i = 0; i < 5; i++) m.Mark(s * half * 0.5f, 0.106f, z + 0.36f + i * 0.51f, half * 0.8f, 0.05f, Up, Gold * (1f - i * 0.16f), P);
            foreach (float s in Two)
            {
                float x = s * (half + 0.12f);
                m.Box(x, 0.5f, z + len * 0.5f, 0.24f, 1f, len, stone, K, cut: 1f); m.Rod(V3(x, 1.15f, z), V3(x, 1.15f, z + len), 0.045f, Steel, M, 6);
                foreach (float d in new[] { 0.1f, len * 0.5f, len - 0.1f }) m.Box(x, 1.6f, z + d, 0.12f, 3.2f, 0.12f, c, M);
                m.Leaf(V3(x, 1.25f, z + 0.3f), V3(x, 2.7f, z + 0.3f), V3(x, 2.7f, z + len - 0.3f), V3(x, 1.25f, z + len - 0.3f), Right * s, new Tint(0.36f, 0.48f, 0.5f), M, 0f, 0f);
                // 벽의 안쪽 등
                m.Box(s * half * 0.96f, 2.5f, z + len * 0.55f, 0.06f, 0.14f, len * 0.7f, Open ? new Tint(1f, 1f, 0.95f) : new Tint(0.16f, 0.17f, 0.17f), P, tex: 0f); Shine(s * half * 0.9f, 2.4f, z + len * 0.35f, 1.5f, Cool); Shine(s * half * 0.9f, 2.4f, z + len * 0.8f, 1.5f, Cool);
            }
            m.Quad(V3(-half, 0f, z + len), V3(-half, 3.2f, z + len), V3(half, 3.2f, z + len), V3(half, 0f, z + len), In, Dark, K, 0f, 0f, false); m.Box(0f, 1.6f, z + len + 0.12f, half * 2f + 0.5f, 3.2f, 0.2f, stone, K, cut: 1f);
            m.Box(0f, 3.28f, z + len * 0.5f, half * 2f + 0.9f, 0.16f, len + 0.7f, c, M, 2f, cut: 1.2f);
            m.Box(0f, 2.98f, z - 0.02f, half * 2f + 0.5f, 0.52f, 0.14f, c * 0.7f, M); m.Text(plaza ? "지하철역" : "지하철", 0f, 2.98f, z - 0.1f, 0.36f, In, Open ? White : Steel);
            // 높은 표지 기둥
            float px = Side(half + 1f, z + 0.3f, 0.3f); if (px == 0f || !plaza) px = 1f; px *= plaza ? half + 0.9f : G + 0.5f; float pz = plaza ? z + 0.3f : W - 0.3f;
            m.Box(px, 2.3f, pz, 0.16f, 4.6f, 0.16f, Steel, M); m.Box(px, 4.9f, pz, 0.95f, 0.95f, 0.2f, c, M); foreach (float s in Two) { var face = Out * s; m.Mark(px, 4.9f, pz + s * 0.105f, 0.72f, 0.72f, face, White, P, 45f); m.Mark(px, 4.9f, pz + s * 0.11f, 0.5f, 0.17f, face, Red, P); }
            Shine(px, 4.9f, pz - 0.2f, 1.5f, Cool);
            if (Open) { m.Drum(-half, 2.66f, z + 0.25f, new[] { 0.16f, 0f, 0.16f, half * 2f }, 8, Steel, M, null, 0f, 0f, -90f); if (!Far) D.Plumes.Add((PlumeKind.Manhole, V3(0f, 0.3f, z + len * 0.6f))); }
            else
            {
                m.Box(0f, 1.35f, z + 0.2f, half * 2f, 2.7f, 0.06f, Steel * 0.72f, M, cut: 0.9f); for (int i = 0; i < (Far ? 4 : 13); i++) m.Box(0f, 0.15f + i * (Far ? 0.7f : 0.2f), z + 0.16f, half * 2f, 0.05f, 0.04f, Steel * 0.55f, M);
                Cross(0f, 1.5f, z + 0.1f, 1.2f); Striped(V3(-half, 0.95f, z - 0.3f), V3(half, 0.95f, z - 0.3f), 0.16f, Red, White, 7); foreach (float s in Two) m.Beam(V3(s * half * 0.9f, 0f, z - 0.3f), V3(s * half * 0.9f, 1.05f, z - 0.3f), 0.07f, 0.07f, Iron, M, true);
            }
            if (!plaza) { float hw = Math.Max(S.Half, 3.2f); m.Box(0f, 3f, z + len + 3.5f, 14f, 6f, 6f, new Tint(0.44f, 0.41f, 0.4f), K, cut: 2.5f); if (!Far) for (int i = 0; i < 5; i++) m.Mark(-5f + i * 2.5f, 4.6f, z + len + 0.48f, 1.2f, 1.3f, In, new Tint(0.13f, 0.17f, 0.2f), M); Backdrop(hw, W + 30f); }
        }

        // ── 터널과 갱도 ─────────────────────────────

        /// <summary>입구 뒤의 둔덕. roof 는 구멍의 천장, deep 은 구멍의 깊이: 위에서 내려다보아도 속이 드러나지 않게 흙으로 덮는다. deep 이 0 이면 뒷산뿐이다.</summary>
        void Hill(float from, float h, float wide, float roof, float deep)
        {
            var c = Snow ? new Tint(0.76f, 0.79f, 0.84f) : Tint.Mix(S.Ground, Stone, 0.35f);
            foreach (float s in Two) { m.Ball(s * (wide + 3.2f), -0.4f, from + 5f, 8f, h * 2f, 11f, c, R, 5, 9, 0f, s * 20f); m.Ball(s * (wide + 7.5f), -0.5f, from + 8f, 9f, h * 1.5f, 12f, c * 0.92f, R, 4, 8); }
            m.Ball(0f, -0.4f, from + deep + 4.2f, wide * 2.6f, (Math.Max(roof, 0f) + h * 0.5f) * 2.2f, 9f, c * 1.05f, R, 5, 9);
            if (deep <= 0f) return;
            float mid = from + deep * 0.5f;
            m.Box(0f, roof + 0.45f, mid, wide * 2f + 1.6f, 0.9f, deep, c, R, cut: 2f);
            foreach (float s in Two) m.Box(s * (wide + 0.5f), roof * 0.5f, mid, 0.7f, roof, deep, c * 0.95f, R, cut: 2f);
            m.Ball(0f, roof + 1.15f, mid + 0.3f, wide * 1.9f, 1.5f, deep * 1.1f, c * 1.05f, R, 5, 9);
        }

        void Tunnel()
        {
            float rx = 3.7f, spring = 1.9f, ry = 2.9f, z = W + 0.1f, deep = 13f; var c = new Tint(0.58f, 0.56f, 0.52f);
            Holed(-G - 0.5f, G + 0.5f, 6.2f, 0f, spring, rx, ry, z, c, K, 20);
            // 구멍 아래쪽은 곧은 벽: 아치의 밑을 길 너비까지 넓힌다
            m.Box(0f, 6.35f, z + 0.5f, G * 2f + 1.7f, 0.4f, 1.3f, c * 1.1f, K, cut: 1.2f); foreach (float s in Two) { m.Box(s * (G + 0.65f), 3.1f, z + 0.4f, 0.8f, 6.2f, 1.5f, c * 0.92f, K, cut: 1f); }
            int n = Far ? 7 : 13; for (int i = 0; i < n; i++) { double a = Math.PI * (i + 0.5) / n; float x = (float)Math.Cos(a), y = (float)Math.Sin(a); m.Box(x * (rx + 0.24f), spring + y * (ry + 0.24f), z - 0.06f, 0.46f, 10.2f / n, 0.24f, c * (i % 2 == 0 ? 1.15f : 1f), R, 0f, 0f, (float)(a * 180 / Math.PI)); }
            Tube(0f, spring, z, z + deep, rx, ry, 14, true, c * (Open ? 0.55f : 0.3f), Open ? c * 0.3f : Dark, K, -34f, 214f, 4);
            Floor(-rx, z, rx, z + deep, 0.06f, S.Tar, S.Tar * (Open ? 0.55f : 0.15f), K, 4);
            m.Quad(V3(-rx, 0f, z + deep), V3(-rx, 5f, z + deep), V3(rx, 5f, z + deep), V3(rx, 0f, z + deep), In, Open ? new Tint(0.7f, 0.76f, 0.78f) : Dark, K, 0f, 0f, false);
            if (Open) { Shine(0f, 2f, z + deep - 0.3f, 3f, Cool); }
            for (int i = 0; i < 4; i++) { m.Box(0f, spring + ry - 0.16f, z + 1.4f + i * 3f, 0.34f, 0.1f, 1.5f, Open ? new Tint(1f, 0.86f, 0.55f) : new Tint(0.1f, 0.1f, 0.1f), P, tex: 0f); Shine(0f, spring + ry - 0.3f, z + 1.4f + i * 3f, 1.7f, Warm); }
            Board(S.Name, 0f, 5.75f, z - 0.1f, 3f, 0.6f, c * 0.5f, White); foreach (float s in Two) { Hood(s * 2.6f, 5.5f, z - 0.35f, Iron, Warm, 1.7f); Signal(s * (G + 0.4f), 3.6f, z - 0.45f); }
            Hill(W + 1.1f, 4f, G, 4.95f, 12.3f); StopLine(Math.Max(S.Half, 3f));
            if (!Open)
            {
                foreach (float x in new[] { -2.5f, 0f, 2.5f }) Blocker(x, W + 0.3f, 2.2f, x * 3f, true);
                for (int i = 0; i < 8; i++) Boulder(-2.8f + i * 0.8f, 0.5f + i % 3 * 0.5f, z + 2f + i % 2 * 0.9f, 1.6f, 1.4f, 1.5f, i * 31f);
                Cross(0f, 2.5f, W + 0.05f, 1.9f);
            }
        }

        /// <summary>갱도의 나무 틀 하나.</summary>
        void Prop(float half, float h, float z, float lean)
        {
            foreach (float s in Two) m.Rod(V3(s * half + lean * 0.4f, 0f, z), V3(s * half * 0.88f + lean, h, z), 0.15f, Timber * m.Next(0.75f, 1f), Wd, 7);
            m.Rod(V3(-half - 0.25f + lean, h + 0.1f - lean * 0.4f, z), V3(half + 0.25f + lean, h + 0.1f + lean * 0.4f, z), 0.17f, Timber, Wd, 7);
        }

        void Cart(float x, float z, float yaw, bool ore)
        {
            m.Place(x, 0f, z, 0f, yaw);
            var c = new Tint(0.4f, 0.3f, 0.25f);
            foreach (float s in Two) { m.Quad(V3(s * 0.42f, 0.4f, -0.65f), V3(s * 0.58f, 1.05f, -0.8f), V3(s * 0.58f, 1.05f, 0.8f), V3(s * 0.42f, 0.4f, 0.65f), Right * s, c, M, 0.5f); m.Quad(V3(-0.42f, 0.4f, s * 0.65f), V3(-0.58f, 1.05f, s * 0.8f), V3(0.58f, 1.05f, s * 0.8f), V3(0.42f, 0.4f, s * 0.65f), Out * s, c, M, 0.5f); foreach (float q in Two) m.Drum(s * 0.36f - 0.04f, 0.2f, q * 0.4f, new[] { 0.19f, 0f, 0.19f, 0.08f }, 9, Iron, M, Steel, 0f, 0f, -90f); }
            m.Box(0f, 1.05f, 0f, 1.2f, 0.07f, 1.64f, c * 1.2f, M);
            if (ore && !Far) for (int i = 0; i < 6; i++) Boulder(-0.3f + i % 3 * 0.3f, 1.12f, -0.4f + i / 3 * 0.6f, 0.5f, 0.36f, 0.55f, i * 40f);
            m.Place();
        }

        void Mine()
        {
            var rock = Stone * 0.9f;
            // 담장이 기댄 바위 비탈과 무너진 갱 입구
            foreach (float s in Two) for (int i = 0; i < 5; i++) Boulder(s * (G - 0.1f + i % 3 * 0.9f), 0.7f + i / 2 * 1.3f, W + (i % 3 == 0 ? 0.9f : 2.3f) + i % 2 * 0.4f, 2f, 2f, 1.9f, i * 47f);
            for (int i = 0; i < 5; i++) Boulder(-2f + i, 3.6f + i % 2 * 0.3f, W + 1.1f, 1.9f, 1.5f, 1.9f, i * 61f);
            Hill(W + 1.3f, 4.2f, G, 2.85f, 3.6f);
            m.Quad(V3(-1.7f, 0f, W + 4.5f), V3(-1.7f, 3f, W + 4.5f), V3(1.7f, 3f, W + 4.5f), V3(1.7f, 0f, W + 4.5f), In, Dark, R, 0f, 0f, false);
            Floor(-1.7f, W + 0.2f, 1.7f, W + 4.5f, 0.05f, S.Dirt * 0.8f, Dark, R, 4);
            foreach (float s in Two) m.Quad(V3(s * 1.7f, 0f, W + 0.4f), V3(s * 1.7f, 2.8f, W + 0.4f), V3(s * 1.5f, 2.8f, W + 4.5f), V3(s * 1.5f, 0f, W + 4.5f), Right * -s, rock * 0.3f, R, 0f, 0.3f, false);
            m.Quad(V3(-1.7f, 2.75f, W + 0.4f), V3(-1.7f, 2.75f, W + 4.5f), V3(1.7f, 2.75f, W + 4.5f), V3(1.7f, 2.75f, W + 0.4f), Down, rock * 0.25f, R, 0f, 0.3f, false);
            Prop(1.4f, 2.35f, W - 0.05f, 0f); Prop(1.35f, 2.2f, W + 1.5f, 0.12f); Prop(1.3f, 1.9f, W + 3f, -0.2f);
            Board("갱도", 0f, 2.9f, W - 0.25f, 1.5f, 0.5f, Timber * 1.35f, Dark, Wd);
            foreach (float s in Two) Lantern(s * 0.95f, 1.82f, W - 0.1f, Iron);
            Bulb(0.8f, 1.6f, W + 2.3f, 0.12f, Warm, 1.4f);
            // 입구까지 이어지는 좁은 선로와 수레
            Tracks(6.2f, W + 2.2f, 0.34f, 0.02f);
            float cs = Side(1.9f, W - 1.1f, 0.7f); if (cs != 0f) { Cart(cs * 2f, W - 1.1f, 18f, true); }
            // 무너진 들보와 돌: 열린 곳은 허리를 굽히면 지날 틈이 있고, 닫힌 곳은 꽉 메웠다
            m.Rod(V3(-1.5f, 2.3f, W + 0.6f), V3(1.3f, 1.25f, W + 0.9f), 0.16f, Timber * 0.8f, Wd, 7);
            for (int i = 0; i < 6; i++) Boulder((i % 2 == 0 ? -1f : 1f) * m.Next(1f, 1.5f), 0.25f + i / 2 * 0.3f, W + 0.5f + i * 0.2f, 0.9f, 0.75f, 0.9f, i * 53f);
            if (!Open) { for (int i = 0; i < 9; i++) Boulder(-1f + i % 3 * 1f, 0.45f + i / 3 * 0.75f, W + 0.9f + i % 2 * 0.3f, 1.35f, 1.1f, 1.2f, i * 29f); Boarded(1.3f, 0.3f, 2.1f, W - 0.3f, 5); Cross(0f, 1.2f, W - 0.42f, 1f); }
        }

        // ── 예배당 지하 통로 ─────────────────────────────

        /// <summary>벽에 기댄 나지막한 지하실 문. 열리면 두 문짝이 젖혀지고 아래에서 불빛이 오른다.</summary>
        void Crypt()
        {
            float z0 = W - 2.7f, z1 = W - 0.05f, half = 1.15f, lo = 0.34f, hi = 1.05f; var c = new Tint(0.55f, 0.54f, 0.5f);
            foreach (float s in Two)
            {
                float x = s * (half + 0.16f);
                foreach (float q in Two) m.Plate(new[] { V3(x + q * 0.16f, 0f, z0), V3(x + q * 0.16f, lo, z0), V3(x + q * 0.16f, hi, z1), V3(x + q * 0.16f, 0f, z1) }, Right * q, c, R);
                m.Quad(V3(x - 0.16f, lo, z0), V3(x - 0.16f, hi, z1), V3(x + 0.16f, hi, z1), V3(x + 0.16f, lo, z0), Up, c * 1.15f, R, 0.5f); m.Quad(V3(x - 0.16f, 0f, z0), V3(x - 0.16f, lo, z0), V3(x + 0.16f, lo, z0), V3(x + 0.16f, 0f, z0), In, c, R);
            }
            m.Box(0f, lo * 0.5f, z0 + 0.1f, half * 2f, lo, 0.22f, c, R, cut: 0.5f);
            // 안: 내려가는 계단
            for (int i = 0; i < 7; i++) { float t = i / 7f, d = (z1 - z0 - 0.2f) / 7f; var k = Tint.Mix(Open ? new Tint(0.9f, 0.68f, 0.4f) : c * 0.4f, Dark, t); m.Quad(V3(-half, 0.3f - t * 0.22f, z0 + 0.2f + i * d), V3(-half, 0.3f - t * 0.22f, z0 + 0.2f + (i + 0.8f) * d), V3(half, 0.3f - t * 0.22f, z0 + 0.2f + (i + 0.8f) * d), V3(half, 0.3f - t * 0.22f, z0 + 0.2f + i * d), Up, k, R, 0f, 0.2f, false); m.Quad(V3(-half, 0.28f - t * 0.22f, z0 + 0.2f + (i + 0.8f) * d), V3(-half, 0.28f - t * 0.22f, z0 + 0.2f + (i + 1f) * d), V3(half, 0.28f - t * 0.22f, z0 + 0.2f + (i + 1f) * d), V3(half, 0.28f - t * 0.22f, z0 + 0.2f + (i + 0.8f) * d), Up, Dark, R, 0f, 0f, false); }
            float pitch = (float)(Math.Atan2(hi - lo, z1 - z0) * 180 / Math.PI), slope = (float)Math.Sqrt((hi - lo) * (hi - lo) + (z1 - z0) * (z1 - z0));
            foreach (float s in Two)
            {
                // 문짝: 경첩은 바깥 변
                m.Place(s * half, (lo + hi) * 0.5f + 0.03f, (z0 + z1) * 0.5f, -pitch, 0f, Open ? s * -128f : 0f);
                m.Box(-s * half * 0.5f, 0f, 0f, half * 0.98f, 0.07f, slope, Timber * 0.9f, Wd, cut: 0.6f);
                foreach (float q in new[] { -0.9f, 0f, 0.9f }) m.Box(-s * half * 0.5f, 0.045f, q, half * 0.9f, 0.03f, 0.12f, Iron, M);
                m.Place();
            }
            // 벽에 건 등과 돌판에 새긴 십자
            foreach (float s in Two) Lantern(s * 1.6f, 1.75f, W - 0.2f, Iron);
            m.Box(0f, 2.15f, W - 0.06f, 1.2f, 1f, 0.1f, c * 0.9f, R); m.Mark(0f, 2.2f, W - 0.12f, 0.12f, 0.66f, In, Gold, M); m.Mark(0f, 2.32f, W - 0.125f, 0.42f, 0.12f, In, Gold, M);
            for (int i = 0; i < 5; i++) { float s = Two[i % 2], x = s * (1.75f + i * 0.14f), z = z0 + 0.3f + i * 0.34f; m.Drum(x, 0f, z, new[] { 0.045f, 0f, 0.045f, 0.1f + i % 3 * 0.07f }, 6, White, P, White); if (Open) m.Ball(x, 0.17f + i % 3 * 0.07f, z, 0.04f, 0.1f, 0.04f, new Tint(1f, 0.8f, 0.4f), P, 3, 5); Shine(x, 0.2f + i % 3 * 0.07f, z, 0.45f, Warm); }
            Shine(0f, 0.7f, z0 + 1f, 1.9f, Warm);
            if (!Open) { var a = V3(-0.5f, 0.75f, z0 + 1.1f); Chain(a, a + Right, -0.05f, 9); m.Box(0f, 0.84f, z0 + 1.15f, 0.22f, 0.1f, 0.26f, Gold * 0.8f, M, -pitch); m.Box(0f, 0.9f, z0 + 1.7f, half * 2.3f, 0.09f, 0.18f, Timber * 1.3f, Wd, -pitch, 8f); }
        }

        // ── 배수관, 수문, 환기구 ─────────────────────────────

        /// <summary>둥근 쇠살. 열리면 경첩으로 젖혀진다.</summary>
        void Grate(float x, float y, float z, float r, Tint c)
        {
            m.Place(x - r, y, z, 0f, Open ? 112f : 0f);
            m.Hoop(V3(r, 0f, 0f), Out, r, 0.05f, 14, c, M);
            for (int i = -3; i < 4; i++) { float a = i * r * 0.27f, h = (float)Math.Sqrt(Math.Max(0f, r * r - a * a)); m.Rod(V3(r + a, -h, 0f), V3(r + a, h, 0f), 0.032f, c, M, 4); }
            m.Rod(V3(0f, 0f, 0.02f), V3(r * 2f, 0f, 0.02f), 0.04f, c, M, 4); m.Place();
        }

        void Drain()
        {
            bool spa = S.Name.Contains("온천"), sewer = S.Name.Contains("하수"), lake = S.Name.Contains("호수"); float r = 1f, cy = 1.12f, z = W + 0.05f;
            var c = spa ? new Tint(0.7f, 0.66f, 0.56f) : sewer ? new Tint(0.5f, 0.32f, 0.26f) : Cement; var s0 = sewer ? Br : lake || spa ? R : K;
            Holed(-G - 0.4f, G + 0.4f, 4.3f, 0f, cy, r, r, z, c, s0, 18); m.Box(0f, 4.4f, W + 0.5f, G * 2f + 1.3f, 0.3f, 1.4f, c * 1.1f, s0, cut: 1f);
            foreach (float s in Two) m.Box(s * (G + 0.35f), 2.1f, W + 0.3f, 0.6f, 4.2f, 1.2f, c * 0.95f, s0, cut: 1f);
            // 굵은 테와 어두운 속
            Tube(0f, cy, z - 0.3f, z + 0.1f, r + 0.2f, r + 0.2f, 16, false, c * 0.85f, c * 0.85f, K); Tube(0f, cy, z - 0.3f, z + 5.5f, r, r, 14, true, c * (Open ? 0.6f : 0.35f), Dark, K, 0f, 360f, 4);
            if (!Far) for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8, b = a + Math.PI / 8; Vector3 Q(double t, float q) => V3((float)Math.Cos(t) * q, cy + (float)Math.Sin(t) * q, z - 0.3f); m.Quad(Q(a, r), Q(a, r + 0.2f), Q(b, r + 0.2f), Q(b, r), In, c * 1.05f, K); } else m.Hoop(V3(0f, cy, z - 0.3f), Out, r + 0.1f, 0.12f, 10, c, K);
            m.Quad(V3(-r, 0f, z + 5.5f), V3(-r, 2.3f, z + 5.5f), V3(r, 2.3f, z + 5.5f), V3(r, 0f, z + 5.5f), In, Dark, K, 0f, 0f, false);
            Grate(0f, cy, z - 0.36f, r + 0.06f, new Tint(0.42f, 0.3f, 0.22f));
            // 흘러나오는 물길과 이끼
            var wet = spa ? new Tint(0.42f, 0.56f, 0.55f) : sewer ? new Tint(0.17f, 0.2f, 0.12f) : Water * 1.5f;
            float from = Math.Max(4.6f, W - 7f); if (Open) { Floor(-0.45f, from, 0.45f, W, 0.07f, wet, wet * 0.8f, P, 4); m.Quad(V3(-0.5f, 0.07f, z - 0.55f), V3(-0.4f, cy - r + 0.08f, z - 0.3f), V3(0.4f, cy - r + 0.08f, z - 0.3f), V3(0.5f, 0.07f, z - 0.55f), In, wet * 1.5f, P, 0f, 0.1f, false); }
            foreach (float s in Two) for (float d = from; d < W - 0.4f; d += Far ? 2.4f : 0.8f) if (Room(s * 0.72f, d, 0.1f)) { if (lake || spa) Boulder(s * 0.75f, 0.06f, d, 0.5f, 0.26f, 0.6f, d * 40f); else m.Box(s * 0.68f, 0.06f, d, 0.2f, 0.12f, Far ? 2.2f : 0.74f, c * m.Next(0.85f, 1f), K); }
            for (int i = 0; i < 3; i++) m.Streak(-1.5f + i * 1.3f, 3.6f - i * 0.4f, z - 0.02f, 0.3f, 1.3f, In, new Tint(0.24f, 0.32f, 0.16f), K); m.Streak(0f, cy - r - 0.02f, z - 0.34f, 0.5f, 0.14f, In, wet, K);
            Board(sewer ? "하수구" : lake || spa ? "배수로" : "배수관", 0f, 3.1f, z - 0.05f, 1.5f, 0.44f, Open ? Gold : Iron, Open ? Dark : Steel, M, false); foreach (float s in Two) Hood(s * 1.25f, 2.85f, z - 0.3f, Iron, Warm, 1.4f);
            Bulb(0f, cy + r - 0.16f, z + 1.6f, 0.12f, Warm, 1.2f);
            if (!Open) { foreach (float k in Two) m.Box(0f, cy, z - 0.45f, r * 2.5f, 0.24f, 0.06f, Timber * 1.15f, Wd, 0f, 0f, k * 38f); Chain(V3(r * 0.7f, cy + 0.1f, z - 0.5f), V3(r + 0.35f, cy - 0.15f, z - 0.34f), 0.12f, 6); }
            else if (!Far) D.Plumes.Add((PlumeKind.Manhole, V3(0f, spa ? 0.25f : 0.6f, W - (spa ? 1.5f : 0.3f))));
            Hill(W + 1.1f, 3.4f, G, 2.4f, 4.8f);
        }

        void Sluice()
        {
            var c = new Tint(0.5f, 0.52f, 0.46f); var iron = new Tint(0.36f, 0.42f, 0.38f);
            foreach (float s in Two) { m.Box(s * (G + 0.1f), 2.7f, W + 0.5f, 1.1f, 5.4f, 1.6f, c, K, cut: 0.9f); m.Box(s * (G - 0.52f), 2.7f, W + 0.5f, 0.14f, 5.4f, 0.4f, iron, M); m.Streak(s * (G + 0.1f), 3.8f, W - 0.31f, 0.5f, 2f, In, new Tint(0.22f, 0.3f, 0.16f), K); }
            m.Box(0f, 5.5f, W + 0.5f, G * 2f + 1.8f, 0.3f, 1.9f, c * 1.1f, K, cut: 1.1f); m.Rail(new[] { V3(-G - 0.7f, 5.65f, W - 0.35f), V3(-1f, 5.65f, W - 0.35f), V3(1f, 5.65f, W - 0.35f), V3(G + 0.7f, 5.65f, W - 0.35f) }, 0.9f, iron, M, 2);
            // 쇠 물막이판과 나사대, 돌림 바퀴
            float up = Open ? 1.55f : 0f, hw = G - 0.5f; m.Box(0f, 1.45f + up, W + 0.5f, hw * 2f, 2.9f, 0.16f, iron * 1.1f, M, cut: 0.7f, tex: 0.8f); for (int i = 0; i < 4; i++) m.Box(0f, 0.3f + up + i * 0.8f, W + 0.38f, hw * 2f, 0.14f, 0.14f, iron * 0.8f, M);
            for (int i = 0; i < 6; i++) m.Mark(-hw + 0.35f + i * hw * 0.34f, 0.16f + up, W + 0.3f, 0.34f, 0.2f, In, i % 2 == 0 ? Gold : Dark, P, 18f);
            m.Rod(V3(0f, 2.9f + up, W + 0.5f), V3(0f, 6.5f + up * 0.5f, W + 0.5f), 0.06f, Steel, M, 6); m.Hoop(V3(0f, 6.3f, W + 0.5f), Up, 0.5f, 0.045f, 14, Red, M); foreach (float a in new[] { 0f, 60f, 120f }) { var d = V3((float)Math.Cos(a * 0.01745f), 0f, (float)Math.Sin(a * 0.01745f)) * 0.5f; m.Rod(V3(0f, 6.3f, W + 0.5f) - d, V3(0f, 6.3f, W + 0.5f) + d, 0.03f, Red, M, 4); }
            Board(S.Name, 0f, 4.95f, W - 0.34f, 2.4f, 0.5f, Open ? Gold : Iron, Open ? Dark : Steel, M, false); foreach (float s in Two) Hood(s * 1.5f, 4.5f, W - 0.4f, Iron, Warm, 1.6f);
            // 물길: 열리면 판 밑으로 얕은 물이 흐른다
            Water2(-G - 9f, O + 0.3f, G + 9f, W + 30f, 0.03f);
            if (Open) { Floor(-0.9f, W - 5.5f, 0.9f, O + 0.4f, 0.07f, Water * 1.6f, Water * 1.2f, P, 4); Floor(-hw, O - 0.3f, hw, O + 0.4f, 0.075f, Water * 2.4f, Water * 1.4f, P, 1); for (int i = 0; i < 4; i++) m.Box(-0.2f + i % 2 * 0.3f, 0.13f, W - 4.4f + i * 1.3f, 1.5f, 0.07f, 0.34f, Timber * 1.2f, Wd, 0f, i * 9f - 12f); }
            else { for (int i = 0; i < 7; i++) Boulder(-hw + 0.3f + i * hw * 0.32f, 0.25f, W + 0.05f, 0.9f, 0.7f, 0.7f, i * 41f); Cross(0f, 1.9f, W + 0.28f, 1.3f); for (int i = 0; i < 5; i++) m.Rod(V3(-hw + i * 0.8f, 0.15f, W - 0.35f), V3(-hw + 1f + i * 0.7f, 0.6f, W - 0.1f), 0.07f, Timber * 0.7f, Wd, 5); }
            Backdrop(G + 3f, W + 30f);
        }

        void Vent()
        {
            var c = new Tint(0.48f, 0.5f, 0.5f); float hw = 1.05f, z = W - 0.1f, lo = 0.25f, hi = 2.35f;
            // 콘크리트 몸과 네모 구멍
            m.Box(0f, lo * 0.5f, W + 0.45f, hw * 2f, lo, 1.2f, c, K); m.Box(0f, 3.3f, W + 0.45f, G * 2f + 1f, 4.3f - hi, 1.2f, c, K, cut: 0.9f); foreach (float s in Two) m.Box(s * (hw + (G + 0.5f - hw) * 0.5f), hi * 0.5f, W + 0.45f, G + 0.5f - hw, hi, 1.2f, c, K, cut: 0.8f);
            float e = W + 5f; var near = c * (Open ? 0.55f : 0.3f);
            foreach (float s in Two) m.Quad(V3(s * hw, lo, z), V3(s * hw, hi, z), V3(s * hw, hi, e), V3(s * hw, lo, e), Right * -s, near, M, Far ? 0f : 1.6f, 0.5f, false);
            m.Quad(V3(-hw, lo, z), V3(-hw, lo, e), V3(hw, lo, e), V3(hw, lo, z), Up, near, M, 0f, 0.5f, false); m.Quad(V3(-hw, hi, z), V3(-hw, hi, e), V3(hw, hi, e), V3(hw, hi, z), Down, near * 0.8f, M, 0f, 0.5f, false); m.Quad(V3(-hw, lo, e), V3(-hw, hi, e), V3(hw, hi, e), V3(hw, lo, e), In, Dark, M, 0f, 0f, false);
            // 안쪽의 큰 날개
            m.Hoop(V3(0f, 1.3f, W + 3f), Out, 0.98f, 0.07f, 14, Iron, M); m.Ball(0f, 1.3f, W + 3f, 0.34f, 0.34f, 0.3f, Iron, M, 4, 7); for (int i = 0; i < 5; i++) { float a = i * 72f + (Open ? 20f : 0f); m.Place(0f, 1.3f, W + 3f, 0f, 0f, a); m.Box(0f, 0.52f, 0f, 0.34f, 0.8f, 0.04f, Steel * (Open ? 0.9f : 0.5f), M, 0f, 28f); m.Place(); }
            // 테두리의 빗금과 덮개 살
            for (int i = 0; i < (Far ? 4 : 10); i++) { float t = (i + 0.5f) / (Far ? 4 : 10); m.Mark(-hw + t * hw * 2f, hi + 0.14f, z - 0.065f, hw * 0.21f, 0.2f, In, i % 2 == 0 ? Gold : Dark, P, 20f); foreach (float s in Two) m.Mark(s * (hw + 0.13f), lo + t * (hi - lo), z - 0.065f, 0.2f, 0.2f, In, i % 2 == 0 ? Gold : Dark, P, 20f); }
            if (Open) m.Place(hw + 1.05f, 1.08f, W - 0.62f, 14f, 0f, 4f); else m.Place(0f, 1.3f, z - 0.1f);
            foreach (float s in Two) { m.Box(s * hw * 0.97f, 0f, 0f, 0.1f, 2.1f, 0.1f, Iron * 1.2f, M); m.Box(0f, s * 1.02f, 0f, hw * 2f, 0.1f, 0.1f, Iron * 1.2f, M); } for (int i = 0; i < (Far ? 4 : 9); i++) m.Box(0f, -0.88f + i * (Far ? 0.55f : 0.22f), 0f, hw * 1.9f, 0.13f, 0.03f, Steel * 0.8f, M, 32f); m.Place();
            Board("환기구", 0f, 3.2f, z - 0.1f, 1.5f, 0.46f, Open ? Gold : Iron, Open ? Dark : Steel, M, false); foreach (float s in Two) Hood(s * 1.5f, 3.1f, W - 0.45f, Iron, Cool, 1.5f); Bulb(0f, hi - 0.12f, W + 1.4f, 0.14f, Warm, 1.3f);
            m.Rod(V3(-G - 0.1f, 0f, W - 0.3f), V3(-G - 0.1f, 4.4f, W - 0.3f), 0.1f, new Tint(0.5f, 0.4f, 0.3f), M, 7); m.Drum(G - 0.1f, 4.3f, W + 0.5f, new[] { 0.3f, 0f, 0.3f, 1.1f, 0.5f, 1.15f, 0.06f, 1.5f }, 9, Steel * 0.8f, M);
            if (!Open) { foreach (float k in Two) m.Box(0f, 1.3f, z - 0.24f, 2.7f, 0.2f, 0.06f, Timber * 1.1f, Wd, 0f, 0f, k * 36f); } else { m.Box(0f, 0.16f, W - 0.85f, 0.9f, 0.3f, 0.4f, Timber, Wd); if (!Far) D.Plumes.Add((PlumeKind.Manhole, V3(0f, 0.7f, W - 0.4f))); }
            Hill(W + 1.1f, 3.6f, G, 2.5f, 4.3f);
        }

        // ── 배 ─────────────────────────────

        /// <summary>노 젓는 배. 뱃머리가 +z.</summary>
        void RowBoat(float x, float y, float z, float yaw, float roll, Tint c, bool gear)
        {
            m.Place(x, y, z, 0f, yaw, roll);
            float[] wide = { 0.62f, 0.78f, 0.82f, 0.7f, 0.42f, 0.03f }, at = { -1.9f, -1f, 0f, 1f, 1.75f, 2.3f }; float Lip(int i) => 0.52f + Math.Abs(i - 2) * 0.05f;
            for (int i = 0; i < 5; i++) foreach (float s in Two)
            {
                Vector3 a = V3(s * wide[i], Lip(i), at[i]), b = V3(s * wide[i + 1], Lip(i + 1), at[i + 1]), d = V3(s * wide[i + 1] * 0.62f, 0f, at[i + 1]), e = V3(s * wide[i] * 0.62f, 0f, at[i]);
                m.Quad(e, a, b, d, V3(s, -0.4f, 0f), c, Wd); m.Quad(e, a, b, d, V3(-s, 0.4f, 0f), Timber, Wd); m.Beam(a, b, 0.08f, 0.06f, c * 1.3f, Wd);
                m.Quad(V3(0f, 0.04f, at[i]), V3(0f, 0.04f, at[i + 1]), d + Up * 0.04f, e + Up * 0.04f, Up, Timber * 0.8f, Wd);
            }
            m.Plate(new[] { V3(-0.39f, 0f, -1.9f), V3(-0.62f, 0.62f, -1.9f), V3(0.62f, 0.62f, -1.9f), V3(0.39f, 0f, -1.9f) }, In, c, Wd); m.Plate(new[] { V3(-0.39f, 0f, -1.88f), V3(-0.62f, 0.62f, -1.88f), V3(0.62f, 0.62f, -1.88f), V3(0.39f, 0f, -1.88f) }, Out, Timber, Wd);
            foreach (float t in new[] { -0.9f, 0.4f }) m.Box(0f, 0.38f, t, 1.4f, 0.05f, 0.26f, Timber * 1.3f, Wd);
            if (gear)
            {
                foreach (float s in Two) { m.Rod(V3(s * 0.25f, 0.46f, -0.5f), V3(s * 1.75f, 0.28f, 0.5f), 0.028f, Timber * 1.5f, Wd, 5); m.Box(s * 1.9f, 0.26f, 0.6f, 0.5f, 0.03f, 0.16f, Timber * 1.5f, Wd, 0f, s * -34f, s * -7f); }
                m.Ball(0f, 0.2f, -1.4f, 0.7f, 0.34f, 0.5f, Canvas, P, 4, 7);
            }
            m.Place();
        }

        void Pile(float x, float z, float h, bool lamp)
        {
            m.Rod(V3(x, 0f, z), V3(x, h, z), 0.13f, Timber * 0.75f, Wd, 7); m.Drum(x, h, z, new[] { 0.14f, 0f, 0.02f, 0.1f }, 7, Timber, Wd); m.Hoop(V3(x, h * 0.72f, z), Up, 0.15f, 0.03f, 8, new Tint(0.62f, 0.52f, 0.36f), P);
            if (lamp) Lantern(x, h + 0.08f, z, Iron);
        }

        void Boat()
        {
            bool quay = S.Gap <= 0f; var hull = S.Toll ? new Tint(0.16f, 0.2f, 0.2f) : V % 2 == 0 ? new Tint(0.24f, 0.42f, 0.5f) : new Tint(0.5f, 0.24f, 0.18f);
            if (quay)
            {
                // 잔교 끝의 물가: 사다리와 말뚝, 그 밑에 매인 배
                float e = W + 0.25f; foreach (float s in Two) { Pile(s * 2.1f, e, 1.25f, true); m.Rod(V3(s * 2.1f, 0.9f, e), V3(s * 1.1f, 0.5f, e + 1.7f), 0.025f, new Tint(0.62f, 0.52f, 0.36f), P, 4); }
                m.Ladder(V3(0f, 0.02f, e + 0.16f), V3(0f, 1.05f, e - 0.05f), Right * 0.28f, Out, false, Steel);
                if (Open) { RowBoat(0f, 0.02f, e + 2f, 90f, 0f, hull, true); Lantern(1.5f, 0.5f, e + 2f, Iron); }
                else { m.Ball(0f, -0.1f, e + 2f, 3.6f, 0.8f, 1.3f, hull * 0.7f, Wd, 4, 8); Chain(V3(-2.1f, 0.95f, e), V3(2.1f, 0.95f, e), 0.3f, 18); m.Box(0f, 0.72f, e - 0.06f, 1.2f, 0.4f, 0.05f, Red, M); m.Text("배 없음", 0f, 0.72f, e - 0.1f, 0.22f, In, White); }
                return;
            }
            float half = 1.15f, z0 = W - 1.1f, z1 = W + 9f;
            Water2(-22f, O + 0.2f, 22f, W + 36f, 0.03f);
            // 널을 깐 선착장이 물 위로 뻗는다
            float step = Far ? 1.7f : 0.42f; for (float z = z0; z < z1; z += step) { if (!Open && !Far && (int)((z - z0) / step) % 7 == 4) continue; m.Box(m.Next(-0.04f, 0.04f), 0.16f, z + step * 0.5f, half * 2f, 0.07f, step * 0.86f, Timber * m.Next(0.9f, 1.35f), Wd, 0f, m.Next(-1.5f, 1.5f)); }
            foreach (float s in Two) { m.Beam(V3(s * half * 0.8f, 0.08f, z0), V3(s * half * 0.8f, 0.08f, z1), 0.14f, 0.1f, Timber * 0.7f, Wd, true); for (int i = 0; i < 4; i++) Pile(s * (half + 0.14f), W + 0.4f + i * 2.8f, i == 0 ? 2.4f : 1.15f, i % 2 == 0); }
            // 담장의 틈에 세운 말뚝 문
            foreach (float s in Two) { m.Rod(V3(s * (G - 0.1f), 0f, W + 0.5f), V3(s * (G - 0.15f), 4.1f, W + 0.5f), 0.2f, Timber * 0.85f, Wd, 8); m.Box(s * (G + 0.3f), 2f, W + 0.5f, 0.5f, 4f, 1.06f, Cement * 0.9f, K, cut: 0.9f); }
            m.Rod(V3(-G - 0.4f, 3.9f, W + 0.5f), V3(G + 0.4f, 4f, W + 0.5f), 0.17f, Timber, Wd, 8); Board(S.Name, 0f, 3.45f, W + 0.35f, 2.6f, 0.52f, Timber * 1.3f, Dark, Wd);
            // 말리는 그물과 부표
            m.Cable(V3(-G, 2.9f, W + 0.2f), V3(-0.9f, 3.6f, W + 0.2f), 0.3f, 0.02f, Canvas, 4); foreach (float s in Two) for (int i = 0; i < 2; i++) m.Ball(s * (G - 0.35f), 2.6f - i * 0.45f, W + 0.2f, 0.3f, 0.34f, 0.3f, i == 0 ? Red : White, P, 4, 7);
            if (Open)
            {
                RowBoat(half + 1.3f, 0.02f, W + 5.6f, 6f, 0f, hull, true); Lantern(half + 1.3f, 0.45f, W + 7.3f, Iron); m.Rod(V3(half + 0.14f, 0.85f, W + 6f), V3(half + 0.7f, 0.55f, W + 6.6f), 0.022f, new Tint(0.62f, 0.52f, 0.36f), P, 4);
                if (S.Toll) { m.Ball(half + 1.3f, 0.5f, W + 5f, 1.1f, 0.7f, 1.2f, Canvas, P, 4, 8); }
            }
            else
            {
                // 엎어 둔 배와 늘어뜨린 사슬
                m.Place(-half - 1.9f, 0.55f, W + 5f, 0f, 20f, 180f); m.Ball(0f, 0.22f, 0f, 1.5f, 0.9f, 4f, hull * 0.75f, Wd, 5, 8); m.Place();
                foreach (float y in new[] { 1.2f, 0.75f }) Chain(V3(-G + 0.1f, y + 0.3f, W + 0.2f), V3(G - 0.1f, y + 0.3f, W + 0.2f), 0.35f, 24); Boarded(half + 0.2f, 0.2f, 1.5f, W + 0.05f, 3); Cross(0f, 1.25f, W - 0.08f, 1f);
            }
            Backdrop(5f, W + 30f);
        }

        // ── 밀수꾼과 사냥꾼의 뒷길 ─────────────────────────────

        void Smuggler()
        {
            bool hunt = S.Name.Contains("사냥꾼"); var cloth = hunt ? new Tint(0.42f, 0.33f, 0.24f) : Canvas; float top = 3.1f;
            // 담장을 몰래 허문 구멍
            foreach (float s in Two)
            {
                for (int i = 0; i < 5; i++) m.Box(s * (G + 0.2f - i % 2 * 0.28f), 0.4f + i * 0.8f, W + 0.5f, 0.6f, 0.78f, 1.04f, Cement * m.Next(0.85f, 1.05f), i % 2 == 0 ? K : Br, 0f, 0f, m.Next(-4f, 4f), cut: 0.5f);
                for (int i = 0; i < 3; i++) m.Box(s * (G + 0.3f + i * 0.5f), 0.12f, W - 0.35f - i % 2 * 0.25f, 0.36f, 0.24f, 0.3f, Cement * m.Next(0.8f, 1f), K, 0f, i * 35f);
            }
            m.Box(0f, 3.72f, W + 0.5f, G * 2f + 0.5f, 0.6f, 1.02f, Cement * 0.95f, K, 0f, 0f, 1.5f, cut: 0.8f);
            // 얼룩무늬 천막: 처마로 내건 천과 두 장대
            float fz = W - 2.2f; bool left = Room(-G, fz, 0.2f), right = Room(G, fz, 0.2f);
            if (left) m.Beam(V3(-G, 0f, fz), V3(-G, 2.5f, fz), 0.08f, 0.08f, Timber, Wd, true); if (right) m.Beam(V3(G, 0f, fz), V3(G, 2.5f, fz), 0.08f, 0.08f, Timber, Wd, true);
            int n = Far ? 3 : 7; Vector3 C(int i, float t) { float x = -G - 0.2f + (G * 2f + 0.4f) * i / n; return V3(x, 3.42f + (2.5f - 3.42f) * t - 0.18f * (float)Math.Sin(t * 3.14f) * (0.6f + 0.4f * (float)Math.Sin(i * 2.2f)), W + 0.1f + (fz - W - 0.1f) * t); }
            for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) { var q = (i * 3 + k * 5) % 7 < 3 ? cloth * 0.75f : (i + k) % 5 == 0 ? cloth * 1.3f : cloth; m.Leaf(C(i, k / 3f), C(i, (k + 1) / 3f), C(i + 1, (k + 1) / 3f), C(i + 1, k / 3f), Up, q, P); }
            if (Open)
            {
                // 걷어 묶은 장막
                foreach (float s in Two) m.Drum(s * (G - 0.28f), 0.35f, W + 0.15f, new[] { 0.34f, 0f, 0.13f, 1.2f, 0.3f, top - 0.3f }, 8, cloth * 0.85f, P);
            }
            else
            {
                // 장막을 내리고 널로 막았다
                for (int i = 0; i < n; i++) { float a = -G + G * 2f * i / n, b = -G + G * 2f * (i + 1) / n, d = i % 2 == 0 ? 0.1f : 0f; m.Leaf(V3(a, 0.05f, W + 0.2f + d), V3(a, 3.45f, W + 0.2f + d), V3(b, 3.45f, W + 0.3f - d), V3(b, 0.05f, W + 0.3f - d), In, i % 3 == 0 ? cloth * 0.7f : cloth * 0.9f, P); }
                Boarded(G - 0.3f, 0.4f, 2.5f, W + 0.08f, 4); Cross(0f, 1.5f, W - 0.06f, 1f);
            }
            // 줄에 건 등
            for (int i = 0; i < 3; i++) { float x = -1.3f + i * 1.3f; m.Cable(V3(x, 3f, W - 0.8f), V3(x, 2.55f, W - 0.8f), 0f, 0.012f, Dark, 1); Lantern(x, 2.2f, W - 0.8f, Iron); }
            // 숨긴 짐: 담장에 붙인 궤짝과 통, 덮개
            foreach (float s in Two)
            {
                float x = s * (G + 1.9f); if (!Room(x, W - 0.7f, 0.8f)) continue;
                if (s > 0f) { Case(x, 0f, W - 0.65f, 0.85f, 8f, Timber); Case(x + 0.85f, 0f, W - 0.6f, 0.75f, -6f, new Tint(0.34f, 0.38f, 0.26f)); Case(x + 0.3f, 0.65f, W - 0.62f, 0.6f, 20f, Timber * 1.2f); m.Ball(x + 1.1f, 0.55f, W - 0.6f, 1.2f, 0.9f, 1f, cloth, P, 4, 8); }
                else if (hunt)
                {
                    // 가죽을 말리는 틀과 걸어 둔 뿔
                    foreach (float q in Two) m.Beam(V3(x + q * 0.75f, 0f, W - 0.5f), V3(x + q * 0.75f, 2f, W - 0.3f), 0.07f, 0.07f, Timber, Wd, true); m.Beam(V3(x - 0.85f, 1.95f, W - 0.32f), V3(x + 0.85f, 1.95f, W - 0.32f), 0.07f, 0.07f, Timber, Wd, true);
                    m.Plate(new[] { V3(x - 0.25f, 0.45f, W - 0.48f), V3(x - 0.55f, 0.9f, W - 0.46f), V3(x - 0.58f, 1.3f, W - 0.43f), V3(x - 0.5f, 1.75f, W - 0.4f), V3(x + 0.5f, 1.75f, W - 0.4f), V3(x + 0.58f, 1.3f, W - 0.43f), V3(x + 0.55f, 0.9f, W - 0.46f), V3(x + 0.25f, 0.45f, W - 0.48f) }, In, new Tint(0.55f, 0.4f, 0.26f), P);
                }
                else { Barrel(x, W - 0.5f, new Tint(0.3f, 0.4f, 0.36f)); Barrel(x - 0.66f, W - 0.45f, new Tint(0.5f, 0.3f, 0.2f)); Sack(x + 0.7f, 0.14f, W - 0.5f, 10f); Sack(x + 0.7f, 0.34f, W - 0.45f, -14f); }
            }
            if (hunt) foreach (float s in Two) { var a = V3(s * 0.12f, 3.6f, W - 0.08f); m.Rod(a, a + V3(s * 0.5f, 0.4f, -0.1f), 0.035f, White * 0.9f, P, 5); m.Rod(a + V3(s * 0.28f, 0.22f, -0.05f), a + V3(s * 0.25f, 0.6f, -0.2f), 0.028f, White * 0.9f, P, 5); m.Rod(a + V3(s * 0.5f, 0.4f, -0.1f), a + V3(s * 0.42f, 0.85f, -0.2f), 0.028f, White * 0.9f, P, 5); }
            if (hunt) m.Ball(0f, 3.5f, W - 0.1f, 0.22f, 0.44f, 0.24f, White * 0.95f, P, 4, 7);
            // 담장 너머의 불 피운 통과 손수레
            Barrel(-G - 1.1f, O + 3.4f, new Tint(0.34f, 0.24f, 0.18f)); if (Open && !Far) D.Plumes.Add((PlumeKind.Drum, V3(-G - 1.1f, 0f, O + 3.4f))); Shine(-G - 1.1f, 1.05f, O + 3.4f, 2f, new Tint(1f, 0.55f, 0.24f));
            if (Open) { m.Box(1.3f, 0.62f, O + 3.6f, 1.1f, 0.1f, 1.9f, Timber, Wd, 0f, 24f); foreach (float s in Two) m.Hoop(V3(1.3f + s * 0.62f, 0.45f, O + 3.6f - s * 0.28f), V3(0.91f, 0f, -0.4f), 0.44f, 0.045f, 12, Timber * 0.7f, Wd); Case(1.2f, 0.67f, O + 3.9f, 0.7f, 24f, Timber * 1.2f); Case(1.45f, 0.67f, O + 3.1f, 0.55f, 40f, new Tint(0.34f, 0.38f, 0.26f)); }
            Beyond(Math.Max(1.4f, Math.Min(S.Half, 4f)), S.Path == 0 ? 1 : S.Path);
        }

        // ── 수송기 ─────────────────────────────

        /// <summary>낮은 몸통의 수송기 (뒷모습). 짐칸이 뚫려 있어 걸어 들어가도 짐칸 안이다.</summary>
        void Plane()
        {
            D.Tall.Add((V3(-2f, 0f, 6.4f), V3(2f, 3.8f, 23f))); D.Tall.Add((V3(-13f, 3.6f, 10.9f), V3(13f, 4.3f, 13.9f))); D.Tall.Add((V3(-3.7f, 3.4f, 2f), V3(3.7f, 7.6f, 6.6f)));
            float z0 = 6.6f, z1 = 19f, r = 1.95f, cy = 1.75f; var c = new Tint(0.43f, 0.47f, 0.42f); var dim = c * (Open ? 0.95f : 0.4f);
            Tube(0f, cy, z0, z1, r, r, 16, false, c, c * 1.05f, M, 0f, 360f, 5); Tube(0f, cy, z0, z1, r - 0.1f, r - 0.1f, 14, true, dim, dim * 0.8f, M, 0f, 360f, 3);
            float[] rs = { 1f, 0.9f, 0.68f, 0.34f, 0.04f }; for (int i = 0; i < 4; i++) { float a = z1 + i * 0.85f; for (int k = 0; k < (Far ? 8 : 14); k++) { int q = Far ? 8 : 14; double t = k * 2 * Math.PI / q, u = (k + 1) * 2 * Math.PI / q; Vector3 Q(double w, int j) => V3((float)Math.Cos(w) * r * rs[j], cy - j * 0.12f + (float)Math.Sin(w) * r * rs[j], z1 + j * 0.85f); var n = V3((float)Math.Cos((t + u) / 2), (float)Math.Sin((t + u) / 2), 0.4f); m.Quad(Q(t, i), Q(u, i), Q(u, i + 1), Q(t, i + 1), n, c, M); } }
            m.Box(0f, cy + 1.2f, z1 + 0.6f, 2.3f, 0.6f, 1.1f, new Tint(0.13f, 0.18f, 0.22f), M, -24f, tex: 0f); m.Quad(V3(-1.5f, 0.3f, z1 - 0.3f), V3(-1.5f, 3.2f, z1 - 0.3f), V3(1.5f, 3.2f, z1 - 0.3f), V3(1.5f, 0.3f, z1 - 0.3f), In, dim * 0.6f, M);
            Floor(-1.55f, z0 + 0.1f, 1.55f, z1 - 0.3f, 0.5f, Steel * (Open ? 0.75f : 0.3f), Steel * 0.4f, M, 4);
            // 높은 날개와 프로펠러 엔진 넷
            float wy = cy + r + 0.1f, wz = 12.4f; m.Box(0f, wy + 0.14f, wz, 26f, 0.34f, 3f, c * 1.05f, M, cut: 2.2f, top: 0.94f); m.Box(0f, wy - 0.15f, wz, 3f, 0.5f, 3.6f, c, M);
            foreach (float s in Two)
            {
                foreach (float e in new[] { 4.2f, 8.2f }) { m.Drum(s * e, wy - 0.25f, wz + 0.1f, new[] { 0.3f, -1.2f, 0.52f, 0f, 0.52f, 1.5f, 0.34f, 2.2f }, 9, c * 0.9f, M, Dark, 90f); for (int k = 0; k < 4; k++) { m.Place(s * e, wy - 0.25f, wz + 2.4f, 0f, 0f, k * 90f + (Open ? 25f : 0f)); m.Box(0f, 0.85f, 0f, 0.2f, 1.6f, 0.05f, Dark * 2f, M, 0f, 22f); m.Box(0f, 1.6f, 0f, 0.2f, 0.16f, 0.055f, Gold, M, 0f, 22f); m.Place(); } if (!Open) m.Ball(s * e, wy - 0.2f, wz + 1.3f, 1.3f, 1.3f, 1.9f, Canvas, P, 4, 8); }
                m.Box(s * 13f, wy + 0.2f, wz, 0.1f, 0.14f, 0.5f, s < 0f ? Red : Green, P); Shine(s * 13f, wy + 0.2f, wz - 0.3f, 1.2f, s < 0f ? new Tint(1f, 0.3f, 0.2f) : Go);
                m.Box(s * 1.75f, 0.45f, wz, 0.7f, 0.9f, 3f, c * 0.85f, M); foreach (float w in new[] { -0.8f, 0.8f }) m.Drum(s * 1.85f - 0.16f, 0.42f, wz + w, new[] { 0.42f, 0f, 0.42f, 0.32f }, 10, Dark * 2f, M, Steel, 0f, 0f, -90f);
                if (!Open) m.Box(s * 2.5f, 0.1f, wz - 1.4f, 0.3f, 0.2f, 0.3f, Gold, Wd);
            }
            // 꼬리: 몸통 위로 치켜 올라 높이 선다 (밑으로 사람이 지난다)
            m.Plate(new[] { V3(-1.1f, cy + 1.6f, z0 + 0.6f), V3(1.1f, cy + 1.6f, z0 + 0.6f), V3(0.5f, cy + 2f, z0 - 3.6f), V3(-0.5f, cy + 2f, z0 - 3.6f) }, Down, c * 0.8f, M); m.Plate(new[] { V3(-1.1f, cy + 1.66f, z0 + 0.6f), V3(1.1f, cy + 1.66f, z0 + 0.6f), V3(0.5f, cy + 2.5f, z0 - 3.6f), V3(-0.5f, cy + 2.5f, z0 - 3.6f) }, Up, c, M);
            foreach (float s in Two) m.Plate(new[] { V3(s * 1.1f, cy + 1.6f, z0 + 0.6f), V3(s * 1.1f, cy + 1.66f, z0 + 0.6f), V3(s * 0.5f, cy + 2.5f, z0 - 3.6f), V3(s * 0.5f, cy + 2f, z0 - 3.6f) }, Right * s, c, M);
            foreach (float s in Two) m.Leaf(V3(s * 0.02f, cy + 2.1f, z0 - 0.4f), V3(s * 0.02f, cy + 5.6f, z0 - 3.4f), V3(s * 0.02f, cy + 5.6f, z0 - 4.6f), V3(s * 0.02f, cy + 2.3f, z0 - 3.7f), Right * s, c * 1.1f, M); m.Box(0f, cy + 5.6f, z0 - 3.9f, 7.4f, 0.16f, 1.3f, c, M, cut: 1.6f);
            m.Mark(0.05f, cy + 4.6f, z0 - 3.5f, 0.7f, 0.5f, Right, Gold, P); Bulb(0f, cy + 5.8f, z0 - 3.9f, 0.16f, new Tint(1f, 0.3f, 0.2f), 1.4f);
            if (Open)
            {
                // 내려진 뒷문
                m.Box(0f, 0.28f, z0 - 1.15f, 2.7f, 0.1f, 2.5f, c * 0.8f, M, -11f, cut: 0.8f); foreach (float s in Two) { m.Rod(V3(s * 1.3f, cy + 0.8f, z0 + 0.1f), V3(s * 1.3f, 0.2f, z0 - 1.9f), 0.03f, Steel, M, 4); m.Box(s * 1.2f, 2.6f, 12f, 0.1f, 0.1f, 8f, new Tint(1f, 0.75f, 0.5f), P, tex: 0f); foreach (float d in new[] { 8f, 11.5f, 15f }) Shine(s * 1.1f, 2.6f, d, 1.3f, Warm); }
                for (int i = 0; i < 4; i++) Case((i % 2 - 0.5f) * 1.7f, 0.5f, 13f + i * 1.1f, 0.8f, i * 7f, i % 2 == 0 ? Timber : new Tint(0.34f, 0.38f, 0.26f));
            }
            else { m.Box(0f, 1.6f, z0 - 0.05f, 2.9f, 2.9f, 0.12f, c * 0.75f, M, 8f, cut: 0.8f); foreach (float s in Two) m.Box(s * 0.9f, 1.6f, z0 - 0.16f, 0.1f, 2.7f, 0.08f, c * 0.6f, M, 8f); Cross(0f, 1.7f, z0 - 0.3f, 1.3f); }
            // 활주로의 유도등
            for (int i = 0; i < 6; i++) foreach (float s in Two) { float z = -3f + i * 4.4f; if (i == 1 && !Far) continue; m.Drum(s * 5f, 0f, z, new[] { 0.14f, 0f, 0.09f, 0.14f }, 7, Gold, M); Bulb(s * 5f, 0.18f, z, 0.13f, Cool, 0.9f); }
        }

        // ── 이착륙장 ─────────────────────────────

        void Heli()
        {
            // 고리를 둘러싼 둥근 표지: 바닥에 칠한 글자와 낮은 등
            var ink = Open ? White : White * 0.6f; foreach (float s in Two) m.Mark(s * 1.1f, 0.075f, 0f, 0.5f, 3.6f, Up, ink, P); m.Mark(0f, 0.076f, 0f, 1.8f, 0.5f, Up, ink, P);
            int n = Far ? 14 : 28; for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n, b = a + Math.PI * 2 / n; Vector3 Q(double t, float q) => V3((float)Math.Cos(t) * q, 0.075f, (float)Math.Sin(t) * q); m.Quad(Q(a, 4.6f), Q(a, 4.95f), Q(b, 4.95f), Q(b, 4.6f), Up, Open ? Gold : Gold * 0.6f, P, 0f, 0.3f, false); }
            for (int i = 0; i < 8; i++) { double a = (i + 0.5) * Math.PI / 4; float x = (float)Math.Cos(a) * 5.4f, z = (float)Math.Sin(a) * 5.4f; if (!Room(x, z, 0.15f)) continue; m.Drum(x, 0f, z, new[] { 0.15f, 0f, 0.1f, 0.12f }, 7, Iron, M); Bulb(x, 0.16f, z, 0.14f, i % 2 == 0 ? Go : Cool, 1f); }
            if (!Open) foreach (float s in Two) m.Mark(0f, 0.085f, 0f, 7.6f, 0.55f, Up, Red, P, s * 45f);
            // 바람 자루
            float px = Side(6.6f, 3.4f, 0.3f); if (px != 0f) { px *= 6.6f; m.Rod(V3(px, 0f, 3.4f), V3(px, 5f, 3.4f), 0.05f, White, M, 6); for (int i = 0; i < 4; i++) m.Drum(px + 0.1f + i * 0.42f, 4.8f - (Open ? 0.03f : 0.2f) * i * i * 0.5f, 3.4f, new[] { 0.24f - i * 0.03f, 0f, 0.21f - i * 0.03f, 0.43f }, 8, i % 2 == 0 ? Red : White, P, null, 0f, 0f, -90f - (Open ? 3f : 16f) * i); }
            // 연구소의 큰 문과 그 너머에 내려앉은 헬기
            Pillars(G, 4.8f, 1f, Cement, K, Steel); foreach (float s in Two) { Mast(s * (G + 1.2f), O + 0.4f); m.Box(s * (G + 0.5f), 2.4f, W - 0.18f, 0.5f, 1.5f, 0.06f, Gold, M); }
            float g = 11f; Floor(-9f, W + 0.1f, 9f, W + 24f, 0.035f, Cement * 0.85f, Cement * 0.75f, K, 3);
            if (Open) { Copter(0f, W + g); m.Box(-G - 7f, 2f, O + 0.3f, G * 2f - 4f, 3.8f, 0.12f, Steel * 0.8f, M, cut: 1.6f); }
            else { foreach (float s in Two) { m.Box(s * G * 0.5f, 2.1f, W + 0.7f, G - 0.05f, 4.1f, 0.14f, Steel * 0.72f, M, cut: 1.2f); for (int i = 0; i < 6 && !Far; i++) m.Box(s * (0.8f + i * G / 6.3f), 2.1f, W + 0.6f, 0.1f, 4f, 0.08f, Steel * 0.58f, M); } Cross(0f, 2.3f, W + 0.5f, 2f); foreach (float x in new[] { -3f, 3f }) Blocker(x, W - 0.05f, 2.2f, 0f, true); }
            Board(S.Name, 0f, 5.6f, W + 0.4f, 5f, 0.8f, Open ? new Tint(0.16f, 0.38f, 0.34f) : Iron, White); foreach (float y in new[] { 5.05f, 6.1f }) m.Beam(V3(-G - 0.6f, y, W + 0.5f), V3(G + 0.6f, y, W + 0.5f), 0.14f, 0.14f, Iron);
            Hill(W + 24f, 7f, 8f, 0f, 0f);
        }

        void Copter(float x, float z)
        {
            var c = new Tint(0.62f, 0.66f, 0.64f);
            // 옆으로 비껴 앉아 열린 문이 보인다
            m.Place(x, 0f, z, 0f, 62f);
            m.Ball(0f, 1.75f, 0.6f, 2.3f, 2.3f, 4.6f, c, M, 7, 12); m.Ball(0f, 1.8f, 1.7f, 2f, 1.7f, 2.7f, new Tint(0.12f, 0.18f, 0.22f), M, 6, 10); m.Box(0f, 2.9f, 0f, 1.1f, 0.5f, 2.2f, c * 0.9f, M, cut: 0.8f);
            m.Beam(V3(0f, 2.1f, -1.4f), V3(0f, 2.6f, -6.4f), 0.45f, 0.5f, c, M, true, 1.5f); m.Box(0f, 3.3f, -6.4f, 0.1f, 1.7f, 0.9f, Red, M, -18f); m.Box(0f, 2.5f, -5.6f, 2.2f, 0.08f, 0.6f, c, M); foreach (float a in new[] { 20f, 110f }) m.Box(0.16f, 3.1f, -6.5f, 0.04f, 1.7f, 0.14f, Dark * 2f, M, a);
            foreach (float s in Two) { m.Rod(V3(s * 1.15f, 0.1f, -1.2f), V3(s * 1.15f, 0.1f, 2.4f), 0.07f, Iron, M, 6); foreach (float w in new[] { -0.4f, 1.4f }) m.Rod(V3(s * 1.15f, 0.1f, w), V3(s * 0.6f, 0.95f, w), 0.05f, Iron, M, 5); m.Mark(s * 1.16f, 1.75f, 0f, 1.5f, 1.35f, Right * s, new Tint(1f, 0.88f, 0.6f), P); }
            m.Rod(V3(0f, 3f, 0f), V3(0f, 3.75f, 0f), 0.1f, Iron, M, 6); m.Ball(0f, 3.75f, 0f, 0.5f, 0.24f, 0.5f, Iron, M, 4, 7); for (int i = 0; i < 4; i++) { m.Place(x, 3.78f, z, 0f, 62f + i * 90f + 17f, 0f); m.Box(2.9f, -0.03f, 0f, 5.4f, 0.05f, 0.28f, Dark * 2f, M, 0f, 0f, -1.5f); }
            m.Place();
            Shine(x - 1f, 1.9f, z - 1f, 2f, Warm); Shine(x, 4f, z, 1.1f, new Tint(1f, 0.3f, 0.2f)); Shine(x + 1.6f, 1.2f, z + 1.6f, 2f, Cool);
        }

        // ── 삭도 승강장 ─────────────────────────────

        void Lift()
        {
            var c = new Tint(0.66f, 0.32f, 0.22f); float top = 5.4f, zc = O + 3.4f;
            // 지붕을 얹은 승강장
            foreach (float s in Two) { m.Box(s * (G + 0.3f), 2.6f, W + 0.5f, 0.8f, 5.2f, 1.3f, Cement, K, cut: 1f); m.Beam(V3(s * (G + 0.3f), 0f, O + 7f), V3(s * (G + 0.3f), top, O + 7f), 0.34f, 0.34f, Iron); m.Plate(new[] { V3(s * (G + 1.2f), top - 0.3f, W - 0.9f), V3(s * (G + 1.2f), top - 0.3f, O + 8f), V3(0f, top + 1.5f, O + 8f), V3(0f, top + 1.5f, W - 0.9f) }, V3(s * 0.4f, 1f, 0f), c, M); m.Plate(new[] { V3(s * (G + 1.2f), top - 0.38f, W - 0.9f), V3(s * (G + 1.2f), top - 0.38f, O + 8f), V3(0f, top + 1.42f, O + 8f), V3(0f, top + 1.42f, W - 0.9f) }, V3(s * -0.4f, -1f, 0f), Timber, Wd); }
            m.Plate(new[] { V3(-G - 1f, top - 0.3f, W - 0.7f), V3(0f, top + 1.4f, W - 0.7f), V3(G + 1f, top - 0.3f, W - 0.7f) }, In, White * 0.9f, Wd); Board(S.Name, 0f, top + 0.12f, W - 0.8f, 3.8f, 0.66f, c * 0.7f, White, M, false);
            Floor(-G, W + 0.05f, G, O + 7.5f, 0.1f, Timber * 1.1f, Timber * 0.9f, Wd, 5);
            // 큰 바퀴와 하늘로 오르는 줄, 밖의 기둥
            m.Drum(0f, top - 0.9f, zc + 2.4f, new[] { 1.25f, 0f, 1.35f, 0.08f, 1.25f, 0.18f }, 18, Gold, M, Gold * 0.8f); m.Drum(0f, top - 0.95f, zc + 2.4f, new[] { 0.25f, -0.2f, 0.25f, 0.4f }, 8, Iron, M, Iron); m.Beam(V3(0f, top - 0.6f, zc + 2.4f), V3(0f, top + 1.3f, zc + 2.4f), 0.24f, 0.24f, Iron);
            var far = V3(0f, 11.5f, W + 34f); foreach (float s in Two) { var a = V3(s * 1.3f, top - 0.8f, zc + 2.4f); m.Cable(a, far + Right * s * 1.3f, 0.5f, 0.04f, Dark * 2f, 5); m.Cable(a, V3(s * 1.3f, top - 0.8f, W + 1.6f), 0f, 0.04f, Dark * 2f, 1); }
            m.Place(0f, 0f, W + 34f); m.Lattice(0f, 11.4f, 0.9f, 0.9f, 0.3f, 0.3f, 5, 0.16f, 0.09f, i => i == 4 ? c : Steel * 0.8f); m.Box(0f, 11.5f, 0f, 3.2f, 0.24f, 0.4f, c, M); m.Place();
            foreach (float s in Two) { Hood(s * 2.6f, top - 0.6f, W + 1f, Iron, Warm, 1.7f); Hood(s * 2.6f, top - 0.6f, O + 5f, Iron, Warm, 1.7f); Signal(s * (G + 0.25f), 3.2f, W - 0.24f); }
            if (Open) Cabin(1.3f, 0.35f, zc + 0.4f, c, true);
            else { Cabin(-1.3f, 8f, W + 21f, c * 0.8f, false); foreach (float y in new[] { 1.15f, 0.75f }) Striped(V3(-G, y, W + 0.3f), V3(G, y, W + 0.3f), 0.14f, Red, White, 9); m.Leaf(V3(-G + 0.1f, 1.4f, W + 0.6f), V3(-G + 0.1f, 4.9f, W + 0.6f), V3(G - 0.1f, 4.9f, W + 0.6f), V3(G - 0.1f, 1.4f, W + 0.6f), In, Steel * 0.5f, M, 1.2f); Cross(0f, 3f, W + 0.45f, 1.8f); }
            m.Box(-G + 0.7f, 0.7f, O + 1.6f, 0.9f, 1.2f, 0.6f, Steel, M); m.Rod(V3(-G + 0.7f, 1.3f, O + 1.5f), V3(-G + 0.7f + (Open ? 0.2f : -0.2f), 1.75f, O + 1.4f), 0.03f, Red, M, 5);
            Beyond(G, 0);
        }

        void Cabin(float x, float y, float z, Tint c, bool open)
        {
            m.Box(x, y + 0.5f, z, 1.7f, 1f, 1.9f, c, M, cut: 0.7f); m.Box(x, y + 2.15f, z, 1.75f, 0.2f, 1.95f, c * 0.85f, M); foreach (float a in Two) foreach (float b in Two) m.Box(x + a * 0.8f, y + 1.5f, z + b * 0.9f, 0.1f, 1.1f, 0.1f, White, M);
            m.Box(x, y + 1.5f, z, 1.56f, 1f, 1.76f, open ? new Tint(1f, 0.9f, 0.65f) : new Tint(0.13f, 0.17f, 0.2f), M, tex: 0f); m.Beam(V3(x, y + 2.2f, z), V3(x, y + 4.2f, z), 0.1f, 0.14f, Iron); m.Box(x, y + 4.15f, z, 0.24f, 0.24f, 0.7f, Iron, M);
            if (!open) return;
            m.Mark(x, y + 1.05f, z - 0.96f, 0.95f, 1.9f, In, new Tint(1f, 0.9f, 0.65f), P); foreach (float s in Two) m.Box(x + s * 0.68f, y + 1.05f, z - 1f, 0.42f, 1.9f, 0.06f, c * 1.1f, M); Shine(x, y + 1.5f, z - 1.1f, 1.9f, Warm);
        }
    }
}
