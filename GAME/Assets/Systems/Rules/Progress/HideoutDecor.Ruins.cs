using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>무너진 방: 뜯긴 벽지와 드러난 벽돌, 부러진 들보, 벽돌 더미, 꺼진 마루, 판자로 막은 창.</summary>
    public sealed partial class HideoutDecor
    {
        void Wreck(RoomPlot r, Jag j, int g, float x0, float z0, float x1, float z1, float zb, float cx)
        {
            var d = DressOf(r.Room, false);
            float inw = r.Inward, bz = zb + inw * T * 0.5f, seg = r.W / j.Back.Length;
            // 타일과 판자벽도 무너지면 벽지처럼 뜯긴다
            for (int i = 0; i < j.Back.Length; i++) { Line(g, d, true, bz, -inw, Math.Max(x0, r.X + seg * i), Math.Min(x1, r.X + seg * (i + 1)), j.Back[i]); Broken(g, true, bz, r.X + seg * i, r.X + seg * (i + 1), j.Back[i]); }
            Line(g, d, false, r.X + T * 0.5f, 1f, z0, z1, j.Left); Line(g, d, false, r.X + r.W - T * 0.5f, -1f, z0, z1, j.Right);
            Broken(g, false, r.X + T * 0.5f, z0, z1, j.Left); Broken(g, false, r.X + r.W - T * 0.5f, z0, z1, j.Right);
            Strips(g, new Face(false, x0, 1f), z0, z1, j.Left, d); Strips(g, new Face(false, x1, -1f), z0, z1, j.Right, d);

            // 높게 남은 벽 토막의 창을 판자로 막아 두었다
            int tall = 0;
            for (int i = 1; i < j.Back.Length; i++) if (j.Back[i] > j.Back[tall]) tall = i;
            if (!m_Base && !m_Roof && j.Back[tall] > 1.95f)
            {
                var f = new Face(true, zb, -inw); float u = Math.Min(x1 - 0.55f, Math.Max(x0 + 0.55f, r.X + seg * (tall + 0.5f))), y = 1.35f;
                Put(g, f, u - 0.42f, y - 0.36f, u + 0.42f, y + 0.36f, 0.012f, C(0.1f, 0.11f, 0.13f), 0.1f);
                foreach (float s in new[] { -1f, 1f }) { Trim(g, f, Math.Min(u + s * 0.42f, u + s * 0.49f), y - 0.43f, Math.Max(u + s * 0.42f, u + s * 0.49f), y + 0.43f, 0.03f, s_Dark * 1.3f, 0.5f); Trim(g, f, u - 0.42f, Math.Min(y + s * 0.36f, y + s * 0.43f), u + 0.42f, Math.Max(y + s * 0.36f, y + s * 0.43f), 0.03f, s_Dark * 1.3f, 0.5f); }
                for (int k = 0; k < 3; k++) { float v = y - 0.22f + k * 0.22f, lean = Rnd(-0.07f, 0.07f); Beam(HideLayer.Lining, g, f.At(u - 0.52f, v - lean, 0.045f), f.At(u + 0.52f, v + lean, 0.045f), 0.02f, 0.12f, s_Board * Rnd(0.7f, 1f)); }
            }

            // 바닥: 먼지 앉은 마루, 꺼진 자리
            var ground = m_Base || m_Roof ? C(0.27f, 0.26f, 0.25f) : C(0.27f, 0.22f, 0.18f);
            Ground(FloorLayer, x0, z0, x1, z1, ground, 0f, 0.7f, 0.5f);
            for (int i = 0; i < 5; i++) Spill(HideLayer.Bare, Rnd(x0 + 0.9f, x1 - 0.9f), Rnd(z0 + 0.8f, z1 - 0.8f), 0.004f + i * 0.0006f, Rnd(0.5f, 1f), Rnd(0.4f, 0.8f), s_Chalk * Rnd(0.38f, 0.6f), ground, 1f, 12);
            if (m_Base || m_Roof) Cracks(x0 + 0.3f, z0 + 0.3f, x1 - 0.3f, z1 - 0.3f, 8, ground * 0.35f);
            else for (int i = 0; i < 2; i++) Hole(Rnd(x0 + 1f, x1 - 1f), Rnd(z0 + 0.8f, z1 - 0.8f));

            // 무너져 내린 벽 밑의 벽돌 더미: 낮은 토막일수록 크다
            for (int i = 0; i < j.Back.Length; i++)
            {
                float k = 1f - j.Back[i] / WallH; if (k < 0.34f) continue;
                Heap(Math.Min(x1 - 0.6f, Math.Max(x0 + 0.6f, r.X + seg * (i + 0.5f))), zb - inw * 0.5f, 0.55f + k * 0.5f, 0.16f + k * 0.42f, (int)(5 + k * 9));
            }
            Heap(Odds(50) ? x0 + 0.6f : x1 - 0.6f, Rnd(z0 + 1f, z1 - 1f), 0.62f, 0.3f, 9);

            // 부러진 들보: 하나는 벽 위에서 바닥으로 걸쳐 있고 하나는 바닥에 누웠다
            float sx = Odds(50) ? 1f : -1f, wall = sx > 0f ? x0 : x1, high = (sx > 0f ? j.Left : j.Right);
            var beam = C(0.36f, 0.25f, 0.17f);
            var hi = new HidePoint(wall - sx * 0.02f, high + 0.07f, Rnd(z0 + 0.8f, z1 - 0.8f)); var lo = new HidePoint(wall + sx * Rnd(2.2f, 3f), 0.1f, Rnd(z0 + 0.9f, z1 - 0.9f));
            Snapped(hi, lo, 0.17f, beam);
            float bx = cx + Rnd(-0.5f, 0.7f), bw = Rnd(0.4f, 1.1f); float mz = (z0 + z1) * 0.5f + Rnd(-0.5f, 0.5f);
            Snapped(new HidePoint(bx - 1.1f, 0.1f, mz - bw * 0.5f), new HidePoint(bx + 1f, 0.24f, mz + bw * 0.5f), 0.16f, beam * 1.15f);
            // 천장 널과 서까래 토막
            for (int i = 0; i < 9; i++) Lump(i < 5 ? HideLayer.Things : HideLayer.Trifles, Rnd(x0 + 0.5f, x1 - 0.5f), 0.05f + i % 3 * 0.02f, Rnd(z0 + 0.5f, z1 - 0.5f), Rnd(0.5f, 1.3f), 0.03f, Rnd(0.1f, 0.17f), Rnd(0f, 3.14f), Rnd(-0.06f, 0.06f), s_Board * Rnd(0.5f, 0.95f), 0.9f);
            // 회벽 조각과 흩어진 벽돌
            for (int i = 0; i < 6; i++) Lump(HideLayer.Trifles, Rnd(x0 + 0.3f, x1 - 0.3f), 0.025f, Rnd(z0 + 0.3f, z1 - 0.3f), Rnd(0.12f, 0.36f), 0.05f, Rnd(0.1f, 0.26f), Rnd(0f, 3.14f), Rnd(-0.1f, 0.1f), Tint.Mix(s_Chalk, ground, Rnd(0f, 0.4f)), 0.9f);
            for (int i = 0; i < 6; i++) Brick(Rnd(x0 + 0.3f, x1 - 0.3f), 0.035f, Rnd(z0 + 0.3f, z1 - 0.3f));
            Relic(cx + Rnd(-1.3f, 1.3f), Rnd(z0 + 1.2f, z1 - 1.2f));
            // 벽에서 늘어진 전선
            float wx = Rnd(x0 + 1f, x1 - 1f); int at = Math.Min(j.Back.Length - 1, (int)((wx - r.X) / seg)); float wy = j.Back[at] - 0.05f;
            var p = new HidePoint(wx, wy, zb - inw * 0.03f);
            for (int i = 0; i < 4; i++) { var q = new HidePoint(p.X + Rnd(-0.14f, 0.14f), p.Y - wy * 0.17f, p.Z - inw * (0.04f + i * 0.03f)); Wire(HideLayer.Lining, g, p, q, 0.018f, C(0.1f, 0.09f, 0.09f)); p = q; }
        }

        void Brick(float x, float y, float z, float lean = 0f) => Lump(HideLayer.Trifles, x, y, z, 0.22f, 0.07f, 0.11f, Rnd(0f, 3.14f), lean, s_Brick * Rnd(0.75f, 1.3f), 1f);

        /// <summary>벽돌과 흙의 더미: 흙 언덕 위로 벽돌이 비어져 나온다.</summary>
        void Heap(float x, float z, float r, float h, int bricks)
        {
            const int N = 8; var dust = C(0.34f, 0.29f, 0.25f);
            var lo = new HidePoint[N]; var mid = new HidePoint[N];
            for (int i = 0; i < N; i++) { double a = i * Math.PI * 2.0 / N; float c = (float)Math.Cos(a), s = (float)Math.Sin(a), k = Rnd(0.8f, 1.12f); lo[i] = new HidePoint(x + c * r * k, 0.002f, z + s * r * k * 0.8f); mid[i] = new HidePoint(x + c * r * k * 0.52f, h * Rnd(0.55f, 0.8f), z + s * r * k * 0.42f); }
            for (int i = 0; i < N; i++)
            {
                int n = (i + 1) % N; var f = new HidePoint(lo[i].X + lo[n].X - 2f * x, r * 2f, lo[i].Z + lo[n].Z - 2f * z);
                m_Pen.Quad(HideLayer.Things, -1, lo[i], mid[i], mid[n], lo[n], f, dust * 0.66f, dust, dust, dust * 0.66f, 1f);
                if (i % 2 == 0) Quad(HideLayer.Things, -1, new HidePoint(x, h, z), mid[i], mid[n], mid[(i + 2) % N], s_Up, dust * 1.12f, 1f);
            }
            for (int i = 0; i < bricks; i++) { float a = Rnd(0f, 6.28f), k = (float)Math.Sqrt(Rnd(0f, 1f)), y = Math.Max(0.03f, h * (1f - k * 0.95f) + 0.01f); Brick(x + (float)Math.Cos(a) * r * k, y, z + (float)Math.Sin(a) * r * k * 0.8f, Rnd(-0.5f, 0.5f)); }
        }

        /// <summary>부러진 들보: 끝이 갈라져 삐죽삐죽하다.</summary>
        void Snapped(HidePoint a, HidePoint b, float thick, Tint c)
        {
            Beam(HideLayer.Things, -1, a, b, thick, thick, c, 1f);
            var d = (b - a).Unit();
            for (int i = 0; i < 3; i++) { var o = new HidePoint(Rnd(-0.05f, 0.05f), Rnd(-0.03f, 0.06f), Rnd(-0.05f, 0.05f)); Beam(HideLayer.Trifles, -1, b + o - d * 0.05f, b + o * 1.6f + d * Rnd(0.1f, 0.32f), 0.045f, 0.03f, c * Rnd(1.3f, 1.8f)); }
        }

        /// <summary>꺼진 마루: 밑의 어둠과 장선, 부러진 널 끝.</summary>
        void Hole(float x, float z)
        {
            float w = Rnd(0.5f, 0.85f), d = Rnd(0.3f, 0.5f);
            Flat(HideLayer.Bare, -1, x - w, z - d, x + w, z + d, 0.0075f, C(0.05f, 0.045f, 0.045f), 0.1f);
            foreach (float k in new[] { -0.45f, 0.4f }) Flat(HideLayer.Bare, -1, x + w * k - 0.05f, z - d, x + w * k + 0.05f, z + d, 0.01f, C(0.16f, 0.11f, 0.08f), 0.6f);
            int n = (int)Math.Ceiling(d * 2f / 0.2f);
            for (int i = 0; i < n; i++)
                foreach (float s in new[] { -1f, 1f }) { float l = Rnd(0.1f, w * 0.75f), v = z - d + (i + 0.5f) * 2f * d / n; Lump(HideLayer.Trifles, x + s * (w - l * 0.5f + 0.03f), 0.02f, v, l, 0.025f, 2f * d / n - 0.02f, Rnd(-0.06f, 0.06f), s * Rnd(-0.02f, 0.1f), C(0.34f, 0.26f, 0.2f) * Rnd(0.8f, 1.25f), 1f); }
        }

        /// <summary>깨진 벽 윗면: 벽돌이 들쭉날쭉 남아 있다.</summary>
        void Broken(int g, bool alongX, float line, float u0, float u1, float h)
        {
            for (float u = u0 + 0.03f; u < u1 - 0.1f; u += 0.34f)
            {
                float e = Math.Min(u1 - 0.01f, u + 0.32f), y = h + (float)Math.Floor(Rnd(0f, 2.99f)) * 0.075f; if (y < h + 0.01f || y > WallH) continue;
                var c = s_Brick * Rnd(0.8f, 1.3f); float w = T * 0.5f - 0.012f;
                if (alongX) Cube(HideLayer.Lining, g, u, h, line - w, e, y, line + w, c, 1f); else Cube(HideLayer.Lining, g, line - w, h, u, line + w, y, e, c, 1f);
            }
        }

        /// <summary>벽에서 떨어져 말려 내려온 벽지.</summary>
        void Strips(int g, Face f, float u0, float u1, float h, Dress d)
        {
            if (h < 1.2f || d.Finish != WallFinish.Paper && d.Finish != WallFinish.Paint) return;
            var c = (d.Finish == WallFinish.Paper ? d.Mood.Papers : d.Mood.Paints)[0].a * 1.15f;
            for (int i = 0; i < 3; i++)
            {
                float u = Rnd(u0 + 0.3f, u1 - 0.5f), w = Rnd(0.16f, 0.34f), t = h * Rnd(0.7f, 0.94f), l = Rnd(0.4f, 0.8f) * h * 0.7f, o = Rnd(0.1f, 0.17f);
                var face = f.Way(0f, 0.3f, 1f);
                m_Pen.Quad(HideLayer.Lining, g, f.At(u, t, 0.012f), f.At(u + w, t, 0.012f), f.At(u + w * 1.05f, t - l, o * 0.8f), f.At(u + 0.02f, t - l, o), face, c, c, c * 0.8f, c * 0.8f, 0.5f);
                m_Pen.Quad(HideLayer.Lining, g, f.At(u + 0.02f, t - l, o), f.At(u + w * 1.05f, t - l, o * 0.8f), f.At(u + w, t - l + 0.1f, o + 0.07f), f.At(u + 0.03f, t - l + 0.08f, o + 0.09f), f.Way(0f, -0.6f, 1f), s_Chalk, s_Chalk, s_Chalk * 0.9f, s_Chalk * 0.9f, 0.5f);
            }
        }

        /// <summary>잔해 사이에 남은 살림: 넘어진 의자, 찌그러진 액자, 깨진 화분.</summary>
        void Relic(float x, float z)
        {
            var c = C(0.5f, 0.33f, 0.21f);
            switch (m_R.Next(3))
            {
                case 0:
                    Lump(HideLayer.Things, x, 0.24f, z, 0.42f, 0.035f, 0.42f, 0.5f, 1.35f, c, 0.8f);
                    foreach (var (a, b) in new[] { (-0.16f, 0.04f), (0.16f, 0.04f), (-0.16f, 0.4f), (0.16f, 0.4f) }) Beam(HideLayer.Trifles, -1, new HidePoint(x + 0.02f - a * 0.48f, b + 0.03f, z + a * 0.88f), new HidePoint(x - 0.4f - a * 0.48f, b - 0.02f, z - 0.2f + a * 0.88f), 0.035f, 0.035f, c * 0.8f);
                    break;
                case 1:
                    Lump(HideLayer.Trifles, x, 0.05f, z, 0.62f, 0.03f, 0.46f, 0.7f, 0.1f, s_Gold * 0.7f, 0.4f); Lump(HideLayer.Trifles, x, 0.055f, z, 0.5f, 0.03f, 0.34f, 0.7f, 0.1f, C(0.36f, 0.42f, 0.4f), 0.2f);
                    for (int i = 0; i < 5; i++) Tilted(HideLayer.Trifles, x + Rnd(-0.5f, 0.5f), z + Rnd(-0.5f, 0.5f), 0.012f, Rnd(0.05f, 0.14f), Rnd(0.04f, 0.1f), Rnd(0f, 3f), C(0.66f, 0.76f, 0.8f), 0f);
                    break;
                default:
                    for (int i = 0; i < 6; i++) Lump(HideLayer.Trifles, x + Rnd(-0.28f, 0.28f), 0.05f, z + Rnd(-0.28f, 0.28f), Rnd(0.08f, 0.18f), 0.025f, Rnd(0.07f, 0.13f), Rnd(0f, 3f), Rnd(-0.8f, 0.8f), C(0.6f, 0.34f, 0.23f) * Rnd(0.8f, 1.15f), 0.4f);
                    Spill(HideLayer.Bare, x, z, 0.009f, 0.32f, 0.26f, C(0.16f, 0.11f, 0.08f), C(0.22f, 0.17f, 0.13f), 1f);
                    break;
            }
        }
    }
}
