using System;

namespace Dollcov.Core.Icons
{
    /// <summary>칠하는 법: 빛깔, 볼록한 모양(명암), 광택, 비침. 값을 바꾼 새 것을 돌려주므로 이어서 적는다.</summary>
    public readonly struct Ink
    {
        /// <summary>겉면이 볼록한 모양.</summary>
        public enum Form { Flat, Bevel, Column, Bar, Ball }

        public readonly float R, G, B, A, Edge, Gloss;
        public readonly Form Shape;
        /// <summary>이미 그린 것 위에만 칠한다 (무늬와 이름표).</summary>
        public readonly bool Inside;
        /// <summary>그린 것을 지운다 (구멍).</summary>
        public readonly bool Erase;

        Ink(float r, float g, float b, float a, Form shape, float edge, float gloss, bool inside, bool erase)
        {
            R = r; G = g; B = b; A = a; Shape = shape; Edge = edge; Gloss = gloss; Inside = inside; Erase = erase;
        }

        public static Ink Of(int hex) => new Ink(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f, Form.Flat, 0f, 0f, false, false);
        public static implicit operator Ink(int hex) => Of(hex);
        public static Ink Hole => new Ink(0, 0, 0, 1f, Form.Flat, 0f, 0f, false, true);

        /// <summary>모서리를 w 만큼 깎아 빛이 갈리게 한다.</summary>
        public Ink Bevel(float w, float gloss = 0f) => new Ink(R, G, B, A, Form.Bevel, w, gloss, Inside, Erase);
        /// <summary>선 기둥 (좌우로 둥글다).</summary>
        public Ink Column(float gloss = 0.3f) => new Ink(R, G, B, A, Form.Column, 0f, gloss, Inside, Erase);
        /// <summary>누운 기둥 (위아래로 둥글다).</summary>
        public Ink Bar(float gloss = 0.3f) => new Ink(R, G, B, A, Form.Bar, 0f, gloss, Inside, Erase);
        public Ink Ball(float gloss = 0.3f) => new Ink(R, G, B, A, Form.Ball, 0f, gloss, Inside, Erase);
        public Ink On => new Ink(R, G, B, A, Shape, Edge, Gloss, true, Erase);
        public Ink Alpha(float a) => new Ink(R, G, B, a, Shape, Edge, Gloss, Inside, Erase);
        /// <summary>밝기를 곱한다.</summary>
        public Ink Dim(float k) => new Ink(MathF.Min(1f, R * k), MathF.Min(1f, G * k), MathF.Min(1f, B * k), A, Shape, Edge, Gloss, Inside, Erase);
        /// <summary>다른 빛깔을 t 만큼 섞는다.</summary>
        public Ink Mix(Ink o, float t) => new Ink(R + (o.R - R) * t, G + (o.G - G) * t, B + (o.B - B) * t, A, Shape, Edge, Gloss, Inside, Erase);
    }

    /// <summary>다 그린 그림. 점은 아랫줄부터 왼쪽에서 오른쪽으로 (빨강, 초록, 파랑, 비침) 네 바이트씩이다.</summary>
    public sealed class IconImage
    {
        public int Width, Height;
        public byte[] Pixels;
    }

    /// <summary>
    /// 물건 그림을 엔진 없이 찍는 판. 왼쪽 위가 (0,0) 이고 오른쪽과 아래가 양수다.
    /// 모양마다 테두리까지의 거리를 재어 가장자리를 매끄럽게 하고, 빛은 늘 왼쪽 위에서 온다.
    /// </summary>
    public sealed class IconCanvas
    {
        public readonly int W, H;
        /// <summary>그림 단위 하나가 몇 점인가.</summary>
        public readonly float K;
        readonly float[] m_R, m_G, m_B, m_A; // 비침을 곱해 둔 빛깔
        float m_Cos = 1f, m_Sin, m_Ox, m_Oy;

        const float Lx = -0.45f, Ly = -0.6f, Lz = 0.661f;   // 빛
        const float Hx = -0.247f, Hy = -0.329f, Hz = 0.911f; // 빛과 눈의 가운데 (번쩍이는 자리)
        /// <summary>테두리 빛깔과 굵기(그림 단위).</summary>
        const float LineR = 0.045f, LineG = 0.045f, LineB = 0.06f, LineW = 1.7f;

        public IconCanvas(float w, float h, float k = 1f)
        {
            K = k;
            W = (int)MathF.Ceiling(w * k); H = (int)MathF.Ceiling(h * k);
            m_R = new float[W * H]; m_G = new float[W * H]; m_B = new float[W * H]; m_A = new float[W * H];
        }

        /// <summary>다음에 그리는 것을 (x, y) 둘레로 시계 방향으로 돌린다. 0도면 그만 돌린다.</summary>
        public void Turn(float degrees = 0f, float x = 0f, float y = 0f)
        {
            float a = degrees * MathF.PI / 180f;
            m_Cos = MathF.Cos(a); m_Sin = MathF.Sin(a); m_Ox = x; m_Oy = y;
        }

        // ── 모양 ─────────────────────────────

        enum Kind { Box, Oval, Poly, Line, Path, Arc }

        struct Shape
        {
            public Kind Kind;
            public float X, Y, Rx, Ry, R, R2; // 가운데, 반 크기, 둥근 정도(굵기)
            public float[] P;

            public float Distance(float x, float y)
            {
                switch (Kind)
                {
                    case Kind.Box:
                    {
                        float qx = MathF.Abs(x - X) - Rx + R, qy = MathF.Abs(y - Y) - Ry + R;
                        float ox = qx > 0f ? qx : 0f, oy = qy > 0f ? qy : 0f;
                        return MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(qx, qy), 0f) - R;
                    }
                    case Kind.Oval:
                    {
                        float u = (x - X) / Rx, v = (y - Y) / Ry, k = MathF.Sqrt(u * u + v * v);
                        float g = MathF.Sqrt(u * u / (Rx * Rx) + v * v / (Ry * Ry));
                        return g < 1e-5f ? -MathF.Min(Rx, Ry) : k * (k - 1f) / g;
                    }
                    case Kind.Poly:
                    {
                        int n = P.Length;
                        float d = float.MaxValue; bool inside = false;
                        for (int i = 0, j = n - 2; i < n; j = i, i += 2)
                        {
                            d = MathF.Min(d, Segment2(x, y, P[j], P[j + 1], P[i], P[i + 1], out _));
                            if ((P[i + 1] > y) != (P[j + 1] > y) && x < (P[j] - P[i]) * (y - P[i + 1]) / (P[j + 1] - P[i + 1]) + P[i]) inside = !inside;
                        }
                        d = MathF.Sqrt(d);
                        return (inside ? -d : d) - R;
                    }
                    case Kind.Line:
                    {
                        float d = MathF.Sqrt(Segment2(x, y, P[0], P[1], P[2], P[3], out float t));
                        return d - (R + (R2 - R) * t);
                    }
                    case Kind.Path:
                    {
                        float d = float.MaxValue;
                        for (int i = 2; i < P.Length; i += 2) d = MathF.Min(d, Segment2(x, y, P[i - 2], P[i - 1], P[i], P[i + 1], out _));
                        return MathF.Sqrt(d) - R;
                    }
                    default: // 고리의 한 도막: P = 가운데 각, 반각 (라디안)
                    {
                        float dx = x - X, dy = y - Y, a = MathF.Atan2(dy, dx) - P[0];
                        a = MathF.Abs(a - MathF.Round(a / (2f * MathF.PI)) * 2f * MathF.PI);
                        if (a <= P[1]) return MathF.Abs(MathF.Sqrt(dx * dx + dy * dy) - Rx) - R;
                        float e0 = P[0] - P[1], e1 = P[0] + P[1];
                        float ax = dx - MathF.Cos(e0) * Rx, ay = dy - MathF.Sin(e0) * Rx, bx = dx - MathF.Cos(e1) * Rx, by = dy - MathF.Sin(e1) * Rx;
                        return MathF.Sqrt(MathF.Min(ax * ax + ay * ay, bx * bx + by * by)) - R;
                    }
                }
            }

            static float Segment2(float x, float y, float ax, float ay, float bx, float by, out float t)
            {
                float ex = bx - ax, ey = by - ay, l = ex * ex + ey * ey;
                t = l < 1e-9f ? 0f : Math.Clamp(((x - ax) * ex + (y - ay) * ey) / l, 0f, 1f);
                float dx = x - ax - ex * t, dy = y - ay - ey * t;
                return dx * dx + dy * dy;
            }
        }

        /// <summary>모서리가 둥근 네모.</summary>
        public void Box(float x0, float y0, float x1, float y1, float round, Ink k)
            => Paint(new Shape { Kind = Kind.Box, X = (x0 + x1) * 0.5f, Y = (y0 + y1) * 0.5f, Rx = (x1 - x0) * 0.5f, Ry = (y1 - y0) * 0.5f, R = round }, 0f, k);

        public void Oval(float cx, float cy, float rx, float ry, Ink k)
            => Paint(new Shape { Kind = Kind.Oval, X = cx, Y = cy, Rx = rx, Ry = ry }, 0f, k);

        /// <summary>다각형. round 만큼 바깥으로 부풀려 모서리를 둥글린다.</summary>
        public void Poly(float round, Ink k, params float[] p) => Points(Kind.Poly, round, round, k, p);

        /// <summary>굵기가 w0 에서 w1 로 바뀌는 곧은 줄.</summary>
        public void Line(float x0, float y0, float x1, float y1, float w0, float w1, Ink k) => Points(Kind.Line, w0 * 0.5f, w1 * 0.5f, k, new[] { x0, y0, x1, y1 });

        /// <summary>꺾인 줄.</summary>
        public void Path(float width, Ink k, params float[] p) => Points(Kind.Path, width * 0.5f, width * 0.5f, k, p);

        /// <summary>고리의 도막. 각은 도, 오른쪽이 0 이고 시계 방향. 한 바퀴는 0~360.</summary>
        public void Arc(float cx, float cy, float r, float width, float from, float to, Ink k)
        {
            const float D = MathF.PI / 180f;
            Paint(new Shape { Kind = Kind.Arc, X = cx, Y = cy, Rx = r, Ry = r, R = width * 0.5f, P = new[] { (from + to) * 0.5f * D, (to - from) * 0.5f * D } }, width * 0.5f, k);
        }

        void Points(Kind kind, float r, float r2, Ink k, float[] p)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < p.Length; i += 2)
            {
                x0 = MathF.Min(x0, p[i]); x1 = MathF.Max(x1, p[i]); y0 = MathF.Min(y0, p[i + 1]); y1 = MathF.Max(y1, p[i + 1]);
            }
            Paint(new Shape { Kind = kind, X = (x0 + x1) * 0.5f, Y = (y0 + y1) * 0.5f, Rx = (x1 - x0) * 0.5f, Ry = (y1 - y0) * 0.5f, R = r, R2 = r2, P = p }, MathF.Max(r, r2), k);
        }

        // ── 칠하기 ─────────────────────────────

        void Paint(in Shape s, float grow, in Ink k)
        {
            // 돌린 네모가 닿는 점의 범위
            float hx = s.Rx + grow, hy = s.Ry + grow;
            float cx = m_Ox + (s.X - m_Ox) * m_Cos - (s.Y - m_Oy) * m_Sin, cy = m_Oy + (s.X - m_Ox) * m_Sin + (s.Y - m_Oy) * m_Cos;
            float ex = hx * MathF.Abs(m_Cos) + hy * MathF.Abs(m_Sin), ey = hx * MathF.Abs(m_Sin) + hy * MathF.Abs(m_Cos);
            int px0 = Math.Max(0, (int)((cx - ex) * K) - 1), px1 = Math.Min(W - 1, (int)((cx + ex) * K) + 1);
            int py0 = Math.Max(0, (int)((cy - ey) * K) - 1), py1 = Math.Min(H - 1, (int)((cy + ey) * K) + 1);
            float ik = 1f / K, half = 0.5f * ik;
            for (int py = py0; py <= py1; py++)
            for (int px = px0; px <= px1; px++)
            {
                float wx = (px + 0.5f) * ik - m_Ox, wy = (py + 0.5f) * ik - m_Oy;
                float x = wx * m_Cos + wy * m_Sin + m_Ox, y = -wx * m_Sin + wy * m_Cos + m_Oy;
                float d = s.Distance(x, y);
                if (d >= half) continue;
                float a = MathF.Min(1f, 0.5f - d * K) * k.A;
                int i = py * W + px;
                if (k.Erase) { float z = 1f - a; m_R[i] *= z; m_G[i] *= z; m_B[i] *= z; m_A[i] *= z; continue; }
                if (k.Inside) { a *= m_A[i]; if (a <= 0f) continue; }
                float r = k.R, g = k.G, b = k.B;
                if (k.Shape != Ink.Form.Flat)
                {
                    float nx = 0f, ny = 0f;
                    switch (k.Shape)
                    {
                        case Ink.Form.Column: nx = Math.Clamp((x - s.X) / hx, -1f, 1f) * 0.96f; break;
                        case Ink.Form.Bar: ny = Math.Clamp((y - s.Y) / hy, -1f, 1f) * 0.96f; break;
                        case Ink.Form.Ball: nx = Math.Clamp((x - s.X) / hx, -1f, 1f) * 0.96f; ny = Math.Clamp((y - s.Y) / hy, -1f, 1f) * 0.96f; break;
                        default:
                            if (-d < k.Edge)
                            {
                                float t = 1f + MathF.Min(d, 0f) / k.Edge;
                                nx = s.Distance(x + 0.25f, y) - s.Distance(x - 0.25f, y); ny = s.Distance(x, y + 0.25f) - s.Distance(x, y - 0.25f);
                                nx *= 2f * t * 0.85f; ny *= 2f * t * 0.85f;
                            }
                            break;
                    }
                    Light(nx * m_Cos - ny * m_Sin, nx * m_Sin + ny * m_Cos, k.Gloss, ref r, ref g, ref b);
                }
                float keep = 1f - a;
                m_R[i] = m_R[i] * keep + r * a; m_G[i] = m_G[i] * keep + g * a; m_B[i] = m_B[i] * keep + b * a;
                m_A[i] += a * (1f - m_A[i]);
            }
        }

        /// <summary>겉면이 (nx, ny) 로 기울었을 때의 명암과 번쩍임.</summary>
        public static void Light(float nx, float ny, float gloss, ref float r, ref float g, ref float b)
        {
            float l = nx * nx + ny * ny, nz;
            if (l > 1f) { l = 1f / MathF.Sqrt(l); nx *= l; ny *= l; nz = 0f; }
            else nz = MathF.Sqrt(1f - l);
            float shade = MathF.Max(0.4f, 1f + (nx * Lx + ny * Ly + nz * Lz - Lz) * 0.8f);
            float white = MathF.Max(0f, shade - 1f) * 0.45f;
            if (gloss > 0f)
            {
                float h = MathF.Max(0f, nx * Hx + ny * Hy + nz * Hz);
                h *= h; h *= h; h *= h; h *= h; // 열여섯 제곱
                white += h * gloss * 0.55f;
            }
            // 넘치는 밝기는 흰빛으로 번진다
            r = MathF.Min(1f, r * shade); g = MathF.Min(1f, g * shade); b = MathF.Min(1f, b * shade);
            white = MathF.Min(1f, white);
            r += (1f - r) * white; g += (1f - g) * white; b += (1f - b) * white;
        }

        /// <summary>점 하나를 그대로 얹는다 (그물을 구울 때). 빛깔에는 비침이 곱해져 있다.</summary>
        internal void Put(int px, int py, float r, float g, float b, float a)
        {
            int i = py * W + px;
            float keep = 1f - a;
            m_R[i] = m_R[i] * keep + r; m_G[i] = m_G[i] * keep + g; m_B[i] = m_B[i] * keep + b;
            m_A[i] = m_A[i] * keep + a;
        }

        // ── 마무리 ─────────────────────────────

        /// <summary>가는 테두리를 두르고, 빈 둘레를 잘라 낸 그림을 만든다. 아무것도 없으면 null.</summary>
        public IconImage Finish()
        {
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (m_A[y * W + x] > 0.05f) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return null;
            float line = LineW * K;
            int pad = (int)MathF.Ceiling(line) + 1, reach = pad - 1;
            var near = new float[(reach * 2 + 1) * (reach * 2 + 1)];
            for (int dy = -reach, n = 0; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++, n++) near[n] = Math.Clamp(line + 0.5f - MathF.Sqrt(dx * dx + dy * dy), 0f, 1f);
            var im = new IconImage { Width = x1 - x0 + 1 + pad * 2, Height = y1 - y0 + 1 + pad * 2 };
            var px = im.Pixels = new byte[im.Width * im.Height * 4];
            for (int oy = 0; oy < im.Height; oy++)
            for (int ox = 0; ox < im.Width; ox++)
            {
                int x = ox + x0 - pad, y = oy + y0 - pad, o = ((im.Height - 1 - oy) * im.Width + ox) * 4;
                bool on = x >= 0 && y >= 0 && x < W && y < H;
                int i = y * W + x;
                float a = on ? m_A[i] : 0f, edge = 0f;
                if (a < 0.995f)
                {
                    for (int dy = -reach, n = 0; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++, n++)
                    {
                        int qx = x + dx, qy = y + dy;
                        if (near[n] <= edge || qx < 0 || qy < 0 || qx >= W || qy >= H) continue;
                        float e = m_A[qy * W + qx] * near[n];
                        if (e > edge) edge = e;
                    }
                    edge *= 0.92f;
                }
                float under = edge * (1f - a), sum = a + under;
                // 비치는 점에도 테두리 빛깔을 적어, 줄여 그릴 때 밝은 물이 들지 않게 한다
                float r = LineR, g = LineG, b = LineB;
                if (sum > 0.002f && on) { r = (m_R[i] + LineR * under) / sum; g = (m_G[i] + LineG * under) / sum; b = (m_B[i] + LineB * under) / sum; }
                px[o] = Byte(r); px[o + 1] = Byte(g); px[o + 2] = Byte(b); px[o + 3] = Byte(sum);
            }
            return im;
        }

        static byte Byte(float v) => (byte)(Math.Clamp(v, 0f, 1f) * 255f + 0.5f);
    }
}
