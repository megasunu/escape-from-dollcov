using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>천과 가죽처럼 휘고 부푼 것: 휘어진 판, 속이 찬 주머니, 끈. 법선이 이어져 외곽선이 벌어지지 않는다 (배낭, 방어구, 신발).</summary>
    public sealed partial class GearMesh
    {
        /// <summary>자리마다 밝기를 조금 바꾸는 셈 (때, 바랜 자리). 휘어진 판과 거기서 나온 모양에만 걸린다.</summary>
        public Func<Vector3, float> Tone;

        /// <summary>
        /// 점들의 바둑판 p[줄, 칸] 을 잇는 매끄러운 판. wrap 이면 칸이 한 바퀴 돌아 이어진다.
        /// 겉은 from 에서 먼 쪽이다 (없으면 점들의 가운데에서 먼 쪽, 한 바퀴 도는 것은 줄마다의 가운데에서 먼 쪽). look 이 있으면 점마다 다른 겉면을 준다.
        /// </summary>
        public void Sheet(Vector3[,] p, bool wrap, in Finish f, float line = 1f, Vector3? from = null, Func<int, int, Finish> look = null)
        {
            int R = p.GetLength(0), K = p.GetLength(1), KF = wrap ? K : K - 1;
            var n = new Vector3[R, K];
            var mid = Vector3.Zero;
            foreach (var q in p) mid += q;
            mid = from ?? mid / p.Length;
            for (int r = 0; r < R - 1; r++)
                for (int k = 0; k < KF; k++)
                {
                    int e = (k + 1) % K;
                    var c = Vector3.Cross(p[r + 1, e] - p[r, k], p[r + 1, k] - p[r, e]);
                    n[r, k] += c; n[r, e] += c; n[r + 1, k] += c; n[r + 1, e] += c;
                }
            // 한 점으로 모인 줄(끝막이)은 법선도 하나
            for (int r = 0; r < R; r++)
            {
                var sum = Vector3.Zero;
                bool one = true;
                for (int k = 0; k < K; k++) { sum += n[r, k]; one &= (p[r, k] - p[r, 0]).LengthSquared() < 1e-12f; }
                if (one) for (int k = 0; k < K; k++) n[r, k] = sum;
            }
            float way = 0f;
            for (int r = 0; r < R; r++)
            {
                // 한 바퀴 도는 것(끈, 주머니)은 줄마다의 가운데를 기준으로 본다. 길게 휜 끈도 겉을 바로 가린다
                var c = mid;
                if (wrap && from == null) { c = Vector3.Zero; for (int k = 0; k < K; k++) c += p[r, k] / K; }
                for (int k = 0; k < K; k++) way += Vector3.Dot(n[r, k], p[r, k] - c);
            }
            float turn = way < 0f ? -1f : 1f;
            int at = m_At.V.Count;
            for (int r = 0; r < R; r++)
                for (int k = 0; k < K; k++)
                {
                    var m = n[r, k] * turn;
                    if (m.LengthSquared() < 1e-18f) m = p[r, k] - mid + new Vector3(0, 1e-5f, 0);
                    var g = look != null ? look(r, k) : f;
                    if (Tone != null) g = g.Shade(Tone(Vector3.Transform(p[r, k], At)));
                    Vert(p[r, k], Vector3.Normalize(m), g, line);
                }
            for (int r = 0; r < R - 1; r++)
                for (int k = 0; k < KF; k++)
                {
                    int e = (k + 1) % K, a = at + r * K + k, b = at + r * K + e, c = at + (r + 1) * K + e, d = at + (r + 1) * K + k;
                    Face(a, b, c); Face(a, c, d);
                }
        }

        /// <summary>둥근 네모 둘레의 한 점. power 2 는 타원, 클수록 네모에 가깝다.</summary>
        public static Vector2 Squircle(int k, int cols, float rx, float rz, float power)
        {
            float a = (k + (cols % 8 == 0 ? 0f : 0.5f)) / cols * MathF.PI * 2f, c = MathF.Cos(a), s = MathF.Sin(a);
            float d = MathF.Pow(MathF.Pow(MathF.Abs(c), power) + MathF.Pow(MathF.Abs(s), power), -1f / power);
            return new Vector2(c * d * rx, s * d * rz);
        }

        /// <summary>모서리가 둥글고 가운데가 부푼 주머니. bend 는 만든 점을 휘는 셈.</summary>
        public void Puff(Vector3 c, Vector3 size, float round, in Finish f, float line = 1f, float bulge = 0f, float power = 4.5f, int cols = 12, Func<Vector3, Vector3> bend = null)
        {
            float hx = size.X * 0.5f, hy = size.Y * 0.5f, hz = size.Z * 0.5f, b = MathF.Min(round, MathF.Min(hx, MathF.Min(hy, hz)) * 0.95f), i = b * 0.72f;
            float[] y = { -hy, -hy, -hy + b, 0f, hy - b, hy, hy };
            float[] o = { -99f, -i, 0f, bulge, 0f, -i, -99f };
            var p = new Vector3[y.Length, cols];
            for (int r = 0; r < y.Length; r++)
                for (int k = 0; k < cols; k++)
                {
                    var q = o[r] < -9f ? Vector2.Zero : Squircle(k, cols, hx + o[r], hz + o[r], power);
                    var v = c + new Vector3(q.X, y[r], q.Y);
                    p[r, k] = bend != null ? bend(v) : v;
                }
            Sheet(p, true, f, line);
        }

        /// <summary>줄을 따라 놓인 끈. n 은 줄마다 겉을 향한 쪽.</summary>
        public void Ribbon(IReadOnlyList<Vector3> c, IReadOnlyList<Vector3> n, float wide, float thick, in Finish f, float line = 0.7f)
        {
            int m = c.Count;
            bool thin = thick < 0.0062f;
            int K = thin ? 4 : 6; // 가는 끈은 밑면을 한 장으로
            var p = new Vector3[m + 2, K];
            float w = wide * 0.5f;
            for (int i = 0; i < m; i++)
            {
                var t = Vector3.Normalize(c[Math.Min(i + 1, m - 1)] - c[Math.Max(i - 1, 0)]);
                var side = Vector3.Normalize(Vector3.Cross(t, n[i]));
                var up = Vector3.Cross(side, t);
                p[i + 1, 0] = c[i] - side * w; p[i + 1, 1] = c[i] - side * w * 0.84f + up * thick; p[i + 1, 2] = c[i] + side * w * 0.84f + up * thick;
                p[i + 1, 3] = c[i] + side * w;
                if (!thin) { p[i + 1, 4] = c[i] + side * w * 0.7f - up * thick * 0.4f; p[i + 1, 5] = c[i] - side * w * 0.7f - up * thick * 0.4f; }
            }
            for (int k = 0; k < K; k++) { p[0, k] = c[0] + n[0] * thick * 0.2f; p[m + 1, k] = c[m - 1] + n[m - 1] * thick * 0.2f; }
            Sheet(p, true, f, line);
        }

        /// <summary>점 몇 개를 지나는 매끄러운 줄을 per 마디씩 나눈다.</summary>
        public static List<Vector3> Smooth(IReadOnlyList<Vector3> p, int per)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < p.Count - 1; i++)
                for (int k = 0; k < per; k++)
                    o.Add(Vector3.Lerp(Catmull(p[Math.Max(i - 1, 0)], p[i], p[i + 1], p[Math.Min(i + 2, p.Count - 1)], k / (float)per), Vector3.Lerp(p[i], p[i + 1], k / (float)per), 0.15f));
            o.Add(p[p.Count - 1]);
            return o;
        }

        static Vector3 Catmull(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
            => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        /// <summary>천의 얼룩: 0~1 의 부드러운 잡음 (난수를 쓰지 않아 늘 같다).</summary>
        public static float Mottle(Vector3 p, float scale)
        {
            p *= scale;
            int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), z = (int)MathF.Floor(p.Z);
            float fx = p.X - x, fy = p.Y - y, fz = p.Z - z;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float H(int a, int b, int c)
            {
                unchecked
                {
                    uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177);
                    h = (h ^ (h >> 13)) * 1274126177u;
                    return ((h ^ (h >> 16)) & 1023) / 1023f;
                }
            }
            float L(float a, float b, float t) => a + (b - a) * t;
            return L(L(L(H(x, y, z), H(x + 1, y, z), fx), L(H(x, y + 1, z), H(x + 1, y + 1, z), fx), fy), L(L(H(x, y, z + 1), H(x + 1, y, z + 1), fx), L(H(x, y + 1, z + 1), H(x + 1, y + 1, z + 1), fx), fy), fz);
        }
    }
}
