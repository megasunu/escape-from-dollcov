using System;

namespace Dollcov.Core.Progress
{
    /// <summary>옥상 정원의 바닥: 얼룩진 잔디, 짧은 풀포기, 벽 밑의 화단. 모두 이미 있는 그물에 담아 그리기가 늘지 않는다.</summary>
    public sealed partial class HideoutDecor
    {
        /// <summary>밟고 다니는 자리의 풀은 발목 아래(4cm)로만, 키 큰 것은 벽에서 0.3m 안의 화단에만 둔다.</summary>
        void Lawn(float x0, float z0, float x1, float z1, Tint grass, Tint soil)
        {
            float mid = (x0 + x1) * 0.5f;
            var dry = C(0.43f, 0.4f, 0.25f);
            for (int i = 0; i < 16; i++)
            {
                float rx = Rnd(0.3f, 0.85f), rz = Rnd(0.22f, 0.6f), x = Rnd(x0 + rx, x1 - rx), z = Rnd(z0 + rz, z1 - rz);
                var core = i % 3 == 0 ? soil * Rnd(0.95f, 1.25f) : i % 3 == 1 ? dry * Rnd(0.85f, 1.05f) : C(0.25f, 0.33f, 0.19f) * Rnd(0.9f, 1.15f);
                Spill(HideLayer.Bare, x, z, 0.0015f + i * 0.00005f, rx, rz, core, Tint.Mix(core, grass, 0.85f), 1f, 12);
            }
            // 디딤돌 곁은 자주 밟아 흙이 드러났다
            for (float z = z0 + 0.5f; z < z1 - 0.4f; z += 0.9f) Spill(HideLayer.Bare, mid + Rnd(-0.15f, 0.15f), z, 0.0028f, Rnd(0.5f, 0.7f), Rnd(0.4f, 0.6f), Tint.Mix(soil, grass, 0.25f), grass * 0.97f, 1f);
            for (int i = 0; i < 150; i++)
            {
                float x = Rnd(x0 + 0.35f, x1 - 0.35f), z = Rnd(z0 + 0.35f, z1 - 0.35f);
                if (Math.Abs(x - mid) < 0.5f) continue;
                Tuft(x, z, 0f, 0.04f, 0.07f, 3, (i % 5 == 0 ? dry : grass) * Rnd(0.85f, 1.4f));
            }
            // 화단: 벽 밑의 흙띠와 널 테두리, 거기 심은 것
            const float Deep = 0.27f;
            float back = Plan.Rooms[0].North ? z1 : z0, inw = Plan.Rooms[0].North ? -1f : 1f;
            Bed(true, back, inw, x0 + 0.1f, x1 - 0.1f, Deep, soil); Bed(false, x0, 1f, z0 + 0.35f, z1 - 0.35f, Deep, soil); Bed(false, x1, -1f, z0 + 0.35f, z1 - 0.35f, Deep, soil);
        }

        /// <summary>벽을 따라가는 화단 하나. line 은 벽면, side 는 방 안쪽.</summary>
        void Bed(bool alongX, float line, float side, float u0, float u1, float deep, Tint soil)
        {
            HidePoint P(float u, float o) => alongX ? new HidePoint(u, 0f, line + side * o) : new HidePoint(line + side * o, 0f, u);
            void Strip(float a, float b, float o0, float o1, float y0, float y1, Tint c) { var p = P(a, o0); var q = P(b, o1); Cube(HideLayer.Trifles, -1, Math.Min(p.X, q.X), y0, Math.Min(p.Z, q.Z), Math.Max(p.X, q.X), y1, Math.Max(p.Z, q.Z), c, 0.8f); }
            Strip(u0, u1, 0.005f, deep - 0.03f, 0f, 0.07f, soil * 0.9f);
            for (float u = u0; u < u1 - 0.05f; u += 1.1f) Strip(u, Math.Min(u1, u + 1.08f), deep - 0.03f, deep, 0f, 0.1f, s_Board * Rnd(0.62f, 0.85f));
            var bloom = new[] { C(0.74f, 0.42f, 0.4f), C(0.78f, 0.66f, 0.36f), C(0.7f, 0.66f, 0.74f), C(0.72f, 0.52f, 0.34f) };
            int n = 0;
            for (float u = u0 + 0.16f; u < u1 - 0.1f; u += Rnd(0.17f, 0.3f), n++)
            {
                var p = P(u, Rnd(0.1f, 0.17f)); var leaf = C(0.27f, 0.36f, 0.2f) * Rnd(0.8f, 1.3f);
                if (n % 4 == 3)
                {
                    // 배추처럼 둥근 푸성귀
                    for (int k = 0; k < 3; k++) Lump(HideLayer.Trifles, p.X, 0.06f + k * 0.035f, p.Z, 0.17f - k * 0.04f, 0.05f, 0.15f - k * 0.03f, k * 0.9f + u, 0.12f, leaf * (1f + k * 0.16f), 0.3f);
                    continue;
                }
                float h = Rnd(0.12f, 0.28f);
                Tuft(p.X, p.Z, 0.06f, h, 0.09f, 5, leaf);
                if (n % 4 != 0) Lump(HideLayer.Trifles, p.X, 0.05f + h, p.Z, 0.06f, 0.045f, 0.06f, u * 3f, 0f, bloom[(n + (alongX ? 0 : 2)) % bloom.Length], 0f);
            }
        }

        /// <summary>풀포기: 밑동에서 벌어지는 잎 몇 장.</summary>
        void Tuft(float x, float z, float y, float h, float wide, int blades, Tint c, float thick = 0.016f, HideLayer l = HideLayer.Trifles)
        {
            float turn = Rnd(0f, 6.28f);
            for (int i = 0; i < blades; i++)
            {
                double a = turn + i * 6.283 / blades; float dx = (float)Math.Cos(a), dz = (float)Math.Sin(a), r = wide * Rnd(0.5f, 1f);
                HidePoint p = new HidePoint(x - dz * thick, y, z + dx * thick), q = new HidePoint(x + dz * thick, y, z - dx * thick), tip = new HidePoint(x + dx * r, y + h * Rnd(0.75f, 1f), z + dz * r);
                Quad(l, -1, p, tip, q, q, s_Up, c * (0.86f + i % 2 * 0.24f), 0.2f);
            }
        }
    }
}
