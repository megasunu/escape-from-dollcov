using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>건물의 바깥면과 둘레: 어두운 마당과 담, 나무와 이웃집의 윤곽. 지하는 파 내려간 흙과 암반이다.</summary>
    public sealed partial class HideoutDecor
    {
        /// <summary>바깥을 까는 거리.</summary>
        public const float YardReach = 30f;

        /// <summary>마당의 높이: 위층일수록 아래에 있다.</summary>
        public float YardY => Plan.Level > 0 ? -FH * Plan.Level - 0.3f : m_Base ? -0.03f : -0.06f;

        // ── 바깥벽 ────────────────────────────

        /// <summary>널을 댄 바깥면: 돌 밑단, 가로 널 줄, 모서리 널, 창.</summary>
        void Siding(int g, Face f, float u0, float u1, float h, List<FacadeRect> panes)
        {
            var c = Plan.Level == 0 ? C(0.4f, 0.37f, 0.33f) : Plan.Level == 1 ? C(0.35f, 0.38f, 0.39f) : C(0.4f, 0.33f, 0.28f);
            Put(g, f, u0, 0f, u1, h, 0.004f, c * 0.74f, c, 0.8f);
            for (float y = 0.3f; y < h - 0.08f; y += 0.26f) Put(g, f, u0, y, u1, y + 0.022f, 0.008f, c * 0.48f, 0.2f);
            if (Plan.Level == 0) Trim(g, f, u0, 0f, u1, 0.26f, 0.035f, C(0.27f, 0.26f, 0.25f), 1f);
            foreach (var (a, b) in new[] { (u0, u0 + 0.11f), (u1 - 0.11f, u1) }) Trim(g, f, a, 0f, b, h, 0.025f, c * 1.2f, 0.5f);
            if (panes == null) return;
            foreach (var q in panes)
            {
                Trim(g, f, q.U0 - 0.09f, q.Y0 - 0.09f, q.U1 + 0.09f, q.Y1 + 0.09f, 0.03f, c * 1.3f, 0.5f);
                // 안에 불이 켜져 있다 (낮에는 꺼진 유리에 하늘이 비친다)
                float on = Sky == null ? 1f : Sky.Lamp(RoomUse.Home, m_Base, true);
                Put(g, f, q.U0, q.Y0, q.U1, q.Y1, 0.034f, Tint.Mix(GlassLow * 0.5f, C(0.92f, 0.7f, 0.4f), on), Tint.Mix(GlassHigh * 0.62f, C(0.78f, 0.52f, 0.28f), on), 0f);
                float m = (q.U0 + q.U1) * 0.5f; Put(g, f, m - 0.025f, q.Y0, m + 0.025f, q.Y1, 0.038f, c, 0.3f);
                Trim(g, f, q.U0 - 0.14f, q.Y0 - 0.14f, q.U1 + 0.14f, q.Y0 - 0.09f, 0.09f, c * 1.2f, 0.5f);
            }
        }

        void Outer(RoomPlot r, Jag j, int g, float back)
        {
            var panes = new List<FacadeRect>();
            if (j.Whole && !m_Roof) { int wins = r.W > 6.5f ? 2 : 1; for (int i = 0; i < wins; i++) { float wx = r.X + r.W * (i + 1f) / (wins + 1f); panes.Add(new FacadeRect(wx - 0.48f, 1.145f, wx + 0.48f, 1.955f)); } }
            void Side(Face f, float u0, float u1, float h, List<FacadeRect> q)
            {
                if (j.Whole && !m_Roof) { Siding(g, f, u0, u1, h, q); return; }
                // 무너졌거나 옥상: 드러난 벽돌
                for (int n = (int)((u1 - u0) * h * 2.2f); n > 0; n--) { int row = m_R.Next(0, Math.Max(1, (int)(h / 0.1f))); float u = u0 + 0.02f + (float)Math.Floor(Rnd(0f, Math.Max(0f, (u1 - u0 - 0.4f) / 0.25f))) * 0.25f + (row & 1) * 0.12f; Put(g, f, u, row * 0.1f, u + 0.235f, Math.Min(h, row * 0.1f + 0.09f), 0.005f, s_Brick * Rnd(0.55f, 1.05f), 1f); }
            }
            if (j.Whole) Side(new Face(true, back, r.Inward), r.X, r.X + r.W, j.Back[0], panes);
            else { float seg = r.W / j.Back.Length; for (int i = 0; i < j.Back.Length; i++) Side(new Face(true, back, r.Inward), r.X + seg * i, r.X + seg * (i + 1), j.Back[i], null); }
            // 이웃이 없거나 이웃보다 깊은 옆벽만 바깥에 드러난다
            foreach (float s in new[] { -1f, 1f })
            {
                float near = Half + T; 
                foreach (var o in Plan.Rooms) if (o != r && o.North == r.North && (s < 0f ? r.X - o.X - o.W : o.X - r.X - r.W) is float gap && gap > -0.01f && gap < 0.3f) near = Math.Max(near, Math.Abs(Back(o)));
                if (s > 0f && Plan.HasHall && Plan.HallX0 - r.X - r.W < 0.5f) near = Math.Max(near, HideoutLayout.HallDepth * 0.5f);
                float far = Math.Abs(back); if (far - near < 0.15f) continue;
                Side(new Face(false, s < 0f ? r.X : r.X + r.W, s), Math.Min(near * r.Inward, far * r.Inward), Math.Max(near * r.Inward, far * r.Inward), s < 0f ? j.Left : j.Right, null);
            }
        }

        /// <summary>계단칸의 바깥면.</summary>
        void Outer(int g)
        {
            if (m_Base) return;
            float h = Plan.Up != null ? FH + 1f : WallH;
            // 위층에서 내려가는 계단칸의 아랫도리는 아래층 벽과 같은 빛깔
            if (Plan.Level > 0 && Plan.Down != null)
            {
                var c = Far(C(0.44f, 0.4f, 0.36f), 0f);
                foreach (float s in new[] { -1f, 1f }) Put(g, new Face(true, s * (Half + T), s), -T, -FH - 0.2f, SL, 0f, 0.004f, c, 0.8f);
                Put(g, new Face(false, -T, -1f), -Half - T, -FH - 0.2f, Half + T, 0f, 0.004f, c, 0.8f);
            }
            foreach (float s in new[] { -1f, 1f }) Siding(g, new Face(true, s * (Half + T), s), -T, SL, h, null);
            Siding(g, new Face(false, -T, -1f), -Half - T, Half + T, h, Plan.Up != null ? new List<FacadeRect> { new FacadeRect(-0.3f, 2.3f, 0.3f, 3.2f) } : null);
        }

        // ── 둘레 ─────────────────────────────

        List<FacadeRect> m_Foot;

        float Away(float x, float z)
        {
            float best = float.MaxValue;
            foreach (var q in m_Foot) { float dx = Math.Max(0f, Math.Max(q.U0 - x, x - q.U1)), dz = Math.Max(0f, Math.Max(q.Y0 - z, z - q.Y1)); best = Math.Min(best, dx * dx + dz * dz); }
            return (float)Math.Sqrt(best);
        }

        static float Noise(float x, float z)
        {
            int Hash(int a, int b) { unchecked { uint h = (uint)a * 374761393u + (uint)b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return (int)((h ^ (h >> 16)) & 1023); } }
            int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z); float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
            float a = Hash(ix, iz) + (Hash(ix + 1, iz) - Hash(ix, iz)) * fx, c = Hash(ix, iz + 1) + (Hash(ix + 1, iz + 1) - Hash(ix, iz + 1)) * fx;
            return (a + (c - a) * fz) / 1023f;
        }

        /// <summary>이웃집도 불을 켜지 않는 밝은 낮인지.</summary>
        bool Daylight => Sky != null && Sky.Lamp(RoomUse.Home, false, true) < 0.5f;
        Tint Snowed(Tint c, float k) => Sky == null || !Sky.Snowy ? c : Sky.Snow(c, k * (1f - 0.72f * Sky.Dark));

        /// <summary>멀수록 배경 빛깔에 잠긴다.</summary>
        Tint Far(Tint c, float away)
        {
            float k = Math.Min(1f, Math.Max(0f, (away - 3f) / (YardReach - 6f)));
            if (Sky != null && !m_Base) return Sky.Outdoors(c, k);
            var haze = m_Roof ? C(0.34f, 0.41f, 0.49f) : m_Base ? C(0.035f, 0.033f, 0.038f) : C(0.055f, 0.055f, 0.07f);
            return Tint.Mix(c * (m_Roof ? 0.8f : 0.46f), haze, m_Roof ? 0.2f + 0.75f * k : 0.15f + 0.85f * k);
        }

        void Outside()
        {
            m_Foot = Footprint();
            m_R = new Random(977 + Plan.Level * 31);
            if (m_Base) { Pit(); return; }
            float y = YardY;
            // 아래층의 벽: 위층에서는 건물이 땅까지 이어진다
            if (Plan.Level > 0)
                foreach (var q in m_Foot)
                {
                    var c = Far(C(0.44f, 0.4f, 0.36f), 0f);
                    const float In = 0.05f;
                    Cube(HideLayer.Scenery, -1, q.U0 + In, y, q.Y0 + In, q.U1 - In, -0.03f, q.Y1 - In, c, 0.8f, 60);
                    for (float h = -0.3f; h > y + 0.5f; h -= FH)
                        for (float u = q.U0 + 1.2f; u < q.U1 - 1.2f; u += 2.6f)
                            foreach (var f in new[] { new Face(true, q.Y0 + In, -1f), new Face(true, q.Y1 - In, 1f) })
                            {
                                bool lit = Odds(22) && !Daylight; var w = lit ? C(0.66f, 0.46f, 0.24f) : C(0.1f, 0.11f, 0.13f);
                                Put(-1, f, u - 0.45f, h - 1.3f, u + 0.45f, h - 0.5f, 0.02f, w, w, 0f, HideLayer.Scenery);
                            }
                }
            Ground(y);
            Fence(y);
            Trees(y);
            Neighbours(y);
            Alive(y);
            if (m_Roof) Barrier(y);
        }

        /// <summary>마당 바닥: 길과 잔디와 흙이 얼룩진 격자. 내려가는 계단 자리는 비워 둔다.</summary>
        void Ground(float y)
        {
            List<float> Lines(float lo, float hi, params float[] must)
            {
                var l = new List<float>(); int n = (int)Math.Ceiling((hi - lo) / 3.4f);
                for (int i = 0; i <= n; i++) { float v = lo + (hi - lo) * i / n; bool close = false; foreach (float m in must) close |= Math.Abs(m - v) < 1f; if (!close || i == 0 || i == n) l.Add(v); }
                l.AddRange(must); l.Sort(); return l;
            }
            bool hole = Plan.Level == 0 && Plan.Down != null;
            float a = 0f, b = SL, c0 = -Half, c1 = 0f;
            var xs = Lines(Plan.MinX - YardReach, Plan.MaxX + YardReach, a, b); var zs = Lines(Plan.MinZ - YardReach, Plan.MaxZ + YardReach, c0, c1);
            Tint At(float x, float z)
            {
                float n = Noise(x * 0.23f + 50f, z * 0.23f + 50f), d = Away(x, z);
                var c = Tint.Mix(C(0.27f, 0.31f, 0.2f), C(0.33f, 0.28f, 0.22f), Math.Min(1f, Math.Max(0f, (n - 0.35f) * 3f)));
                // 건물 가까이는 밟아 다진 자갈과 벽 그늘
                if (d < 2.6f) c = Tint.Mix(C(0.3f, 0.29f, 0.27f), c, d / 2.6f);
                return Snowed(Far(c * (0.85f + Noise(x, z) * 0.3f), d), 0.55f + n * 0.6f);
            }
            for (int i = 0; i + 1 < xs.Count; i++)
                for (int k = 0; k + 1 < zs.Count; k++)
                {
                    float x0 = xs[i], x1 = xs[i + 1], z0 = zs[k], z1 = zs[k + 1], mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
                    if (hole && mx > a && mx < b && mz > c0 && mz < c1) continue;
                    m_Pen.Quad(HideLayer.Yard, -1, new HidePoint(x0, y, z0), new HidePoint(x0, y, z1), new HidePoint(x1, y, z1), new HidePoint(x1, y, z0), s_Up, At(x0, z0), At(x0, z1), At(x1, z1), At(x1, z0), 1f);
                }
            // 디딤돌 길과 웅덩이
            float px = Plan.MaxX + 0.9f;
            for (int i = 0; i < 12; i++) { float x = px + i * 0.85f, z = (float)Math.Sin(i * 0.5f) * 0.7f; Tilted(HideLayer.Scenery, x, z, y + 0.012f, 0.6f, 0.44f, Rnd(-0.3f, 0.3f), Far(C(0.56f, 0.54f, 0.5f) * Rnd(0.8f, 1.1f), Away(x, z)), 0.9f); }
            for (int i = 0; i < 9; i++) { if (!Free(1.6f, 9f, 1f, out float x, out float z) || Sky != null && Sky.Snowy) continue; Spill(HideLayer.Scenery, x, z, y + 0.01f, Rnd(0.5f, 1.2f), Rnd(0.4f, 0.8f), Far(C(0.3f, 0.36f, 0.44f), 3f), Far(C(0.24f, 0.25f, 0.24f), 3f), 0.1f); }
        }

        readonly List<(float x, float z, float r)> m_Put = new List<(float, float, float)>();

        /// <summary>건물에서 lo~hi 떨어진 빈자리.</summary>
        bool Free(float lo, float hi, float r, out float x, out float z)
        {
            x = z = 0f;
            for (int t = 0; t < 24; t++)
            {
                x = Rnd(Plan.MinX - hi, Plan.MaxX + hi); z = Rnd(Plan.MinZ - hi, Plan.MaxZ + hi);
                float d = Away(x, z); if (d < lo || d > hi) continue;
                bool ok = true; foreach (var q in m_Put) ok &= (q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) > (q.r + r) * (q.r + r);
                if (!ok) continue;
                m_Put.Add((x, z, r)); return true;
            }
            return false;
        }

        /// <summary>마당을 두른 벽돌담: 군데군데 이가 빠졌다.</summary>
        void Fence(float y)
        {
            const float Gap = 7.5f;
            float x0 = Plan.MinX - Gap, x1 = Plan.MaxX + Gap, z0 = Plan.MinZ - Gap, z1 = Plan.MaxZ + Gap;
            void Side(bool alongX, float line, float from, float to)
            {
                for (float u = from; u < to - 0.1f; u += 2.5f)
                {
                    float e = Math.Min(to, u + 2.5f), h = Odds(16) ? Rnd(0.5f, 1f) : 1.7f, d = alongX ? Away((u + e) * 0.5f, line) : Away(line, (u + e) * 0.5f);
                    if (!alongX && line > Plan.MaxX && u < 1.6f && e > -1.6f) continue;   // 드나드는 길
                    var c = Far(C(0.44f, 0.31f, 0.26f) * Rnd(0.85f, 1.1f), d); var cap = Far(C(0.52f, 0.5f, 0.46f), d);
                    void Bar(float a, float b, float w, float y0, float y1, Tint q) { if (alongX) Cube(HideLayer.Scenery, -1, a, y0, line - w, b, y1, line + w, q, 1f); else Cube(HideLayer.Scenery, -1, line - w, y0, a, line + w, y1, b, q, 1f); }
                    Bar(u, e, 0.13f, y, y + h, c); if (h > 1.5f) Bar(u - 0.02f, e + 0.02f, 0.18f, y + h, y + h + 0.08f, Snowed(cap, 0.9f)); if (h > 1.5f && d > 4f) m_Perches.Add(alongX ? new HidePoint((u + e) * 0.5f, y + h + 0.08f, line) : new HidePoint(line, y + h + 0.08f, (u + e) * 0.5f));
                    Bar(u - 0.2f, u + 0.2f, 0.2f, y, y + 1.95f, c * 1.1f);
                }
            }
            Side(true, z0, x0, x1); Side(true, z1, x0, x1); Side(false, x0, z0, z1); Side(false, x1, z0, z1);
            foreach (float z in new[] { z0, z1 }) for (float x = x0; x < x1; x += 4f) m_Put.Add((x, z, 1f));
            foreach (float x in new[] { x0, x1 }) for (float z = z0; z < z1; z += 4f) m_Put.Add((x, z, 1f));
        }

        /// <summary>그 자리에 세워도 시야를 가리지 않는 높이.</summary>
        float Limit(float x, float z, float r, float want, float y) => Math.Min(want, Math.Max(0f, Away(x, z) - r) * SightSlope - y);

        void Trees(float y)
        {
            for (int i = 0; i < 30; i++)
            {
                bool bush = i >= 20;
                float r = bush ? Rnd(0.5f, 0.9f) : Rnd(1.3f, 2.1f);
                if (!Free(bush ? 2.4f : 5f, bush ? 9f : 22f, r, out float x, out float z)) continue;
                float h = Limit(x, z, r, bush ? Rnd(0.7f, 1.3f) : Rnd(4.5f, 7.5f), y), d = Away(x, z);
                if (h < (bush ? 0.5f : 2.2f)) continue;
                var leaf = Far(Any(C(0.24f, 0.34f, 0.2f), C(0.28f, 0.33f, 0.18f), C(0.2f, 0.3f, 0.24f)), d); var bark = Far(C(0.34f, 0.26f, 0.2f), d);
                if (bush) { Crown(x, y + h * 0.5f, z, r, h * 0.5f, leaf); continue; }
                Drum(HideLayer.Scenery, -1, x, y, y + h * 0.5f, z, 0.2f, 0.13f, 5, bark, bark, 0.8f, false);
                if (i % 5 == 4)
                {
                    // 잎이 진 나무
                    for (int k = 0; k < 6; k++) { float a = k * 1.05f + Rnd(-0.2f, 0.2f), l = r * Rnd(0.5f, 0.85f); Beam(HideLayer.Scenery, -1, new HidePoint(x, y + h * (0.34f + k * 0.03f), z), new HidePoint(x + (float)Math.Cos(a) * l, y + h * Rnd(0.68f, 0.95f), z + (float)Math.Sin(a) * l), 0.08f, 0.08f, bark); }
                    continue;
                }
                Crown(x, y + h * 0.62f, z, r, h * 0.38f, leaf); Crown(x + r * 0.35f, y + h * 0.5f, z - r * 0.3f, r * 0.62f, h * 0.24f, leaf * 1.2f);
            }
        }

        /// <summary>각진 잎 덩어리 (면 40).</summary>
        void Crown(float x, float y, float z, float r, float h, Tint c)
        {
            const int N = 7, M = 3; var q = new HidePoint[(M + 1) * N];
            for (int k = 0; k <= M; k++) for (int i = 0; i < N; i++) { double t = Math.PI * (k + 0.35) / (M + 0.7), a = (i + k * 0.5) * Math.PI * 2.0 / N; float s = (float)Math.Sin(t) * r * Rnd(0.8f, 1f); q[k * N + i] = new HidePoint(x + (float)Math.Cos(a) * s, y + (float)Math.Cos(t) * h, z + (float)Math.Sin(a) * s); }
            for (int k = 0; k < M; k++)
                for (int i = 0; i < N; i++)
                {
                    HidePoint a = q[k * N + i], b = q[k * N + (i + 1) % N], e = q[(k + 1) * N + (i + 1) % N], d = q[(k + 1) * N + i]; var m = (a + b + e + d) * 0.25f - new HidePoint(x, y, z);
                    Tint hi = Snowed(c * (1.25f - k * 0.24f), 0.8f - k * 0.5f), lo = Snowed(c * (1.01f - k * 0.24f), 0.5f - k * 0.5f);
                    m_Pen.Quad(HideLayer.Scenery, -1, a, b, e, d, m, hi, hi, lo, lo, 0.9f);
                }
            for (int i = 1; i + 1 < N; i += 2) Quad(HideLayer.Scenery, -1, q[0], q[i], q[i + 1], i + 2 < N ? q[i + 2] : q[i + 1], s_Up, Snowed(c * 1.35f, 0.9f), 0.9f);
        }

        /// <summary>담 너머 이웃집의 벽과 박공지붕. 드물게 창에 불이 켜져 있다.</summary>
        void Neighbours(float y)
        {
            for (int i = 0; i < 13; i++)
            {
                float w = Rnd(6f, 9.5f), d = Rnd(5f, 7f), r = Math.Max(w, d) * 0.62f;
                if (!Free(13f, 27f, r, out float x, out float z)) continue;
                float away = Away(x, z), h = Limit(x, z, r, Plan.Level == 0 ? Rnd(3.2f, 4.2f) : Rnd(5.4f, 7f), y + 2f), ridge = h + Rnd(1.3f, 1.9f);
                if (h < 2.2f) continue;
                bool turn = Odds(50); if (turn) (w, d) = (d, w);
                var wall = Far(Any(C(0.5f, 0.45f, 0.38f), C(0.42f, 0.44f, 0.45f), C(0.5f, 0.36f, 0.3f)), away); var roof = Far(Any(C(0.4f, 0.24f, 0.2f), C(0.26f, 0.29f, 0.33f), C(0.3f, 0.27f, 0.24f)), away); roof = Snowed(roof, 0.85f);
                float x0 = x - w * 0.5f, x1 = x + w * 0.5f, z0 = z - d * 0.5f, z1 = z + d * 0.5f, o = 0.35f; var l = HideLayer.Scenery;
                Cube(l, -1, x0, y, z0, x1, y + h, z1, wall, 0.7f, 60);
                HidePoint P(float a, float b, float c) => new HidePoint(a, y + b, c);
                if (!turn)
                {
                    foreach (float s in new[] { -1f, 1f }) { float e = s < 0f ? z0 : z1; Quad(l, -1, P(x0 - o, h - 0.15f, e + s * o), P(x0 - o, ridge, z), P(x1 + o, ridge, z), P(x1 + o, h - 0.15f, e + s * o), new HidePoint(0f, 1f, s), roof * (s < 0f ? 1f : 0.86f), 1f); float g = s < 0f ? x0 : x1; Quad(l, -1, P(g, h, z0), P(g, ridge - 0.1f, z), P(g, h, z1), P(g, h, z1), new HidePoint(s, 0f, 0f), wall, 0.7f); }
                }
                else foreach (float s in new[] { -1f, 1f }) { float e = s < 0f ? x0 : x1; Quad(l, -1, P(e + s * o, h - 0.15f, z0 - o), P(x, ridge, z0 - o), P(x, ridge, z1 + o), P(e + s * o, h - 0.15f, z1 + o), new HidePoint(s, 1f, 0f), roof * (s < 0f ? 1f : 0.86f), 1f); float g = s < 0f ? z0 : z1; Quad(l, -1, P(x0, h, g), P(x, ridge - 0.1f, g), P(x1, h, g), P(x1, h, g), new HidePoint(0f, 0f, s), wall, 0.7f); }
                float cx = x + w * 0.2f, cz = z + d * 0.16f; Cube(l, -1, cx - 0.3f, y + h, cz - 0.3f, cx + 0.3f, y + ridge + 0.1f, cz + 0.3f, wall * 0.8f, 0.9f); m_Chimneys.Add(new HidePoint(cx, y + ridge + 0.15f, cz));
                foreach (var f in new[] { new Face(true, z0, -1f), new Face(true, z1, 1f), new Face(false, x0, -1f), new Face(false, x1, 1f) })
                    for (int k = 0; k < 2; k++) { float u = (f.AlongX ? x : z) + (k == 0 ? -1.1f : 1.1f); bool lit = Odds(Sky != null ? 46 : 20) && !Daylight; var c = lit ? Tint.Mix(C(0.8f, 0.56f, 0.28f), wall, 0.35f) : wall * 0.35f; Put(-1, f, u - 0.45f, y + h - 1.6f, u + 0.45f, y + h - 0.65f, 0.02f, c, c, 0f, HideLayer.Scenery); }
            }
        }

        /// <summary>옥상에서는 마을 너머로 장벽이 보인다.</summary>
        void Barrier(float y)
        {
            float z = Plan.MaxZ + YardReach - 1f, x0 = Plan.MinX - YardReach, x1 = Plan.MaxX + YardReach; var c = C(0.4f, 0.46f, 0.53f);
            for (float x = x0; x < x1; x += 6f) { Cube(HideLayer.Scenery, -1, x, y, z, x + 5.9f, y + 11f, z + 0.6f, c * Rnd(0.94f, 1.04f), 0.7f); Cube(HideLayer.Scenery, -1, x - 0.5f, y, z - 0.5f, x + 0.5f, y + 12.2f, z, c * 0.9f, 0.7f); }
        }

        // ── 지하 ─────────────────────────────

        /// <summary>땅속: 벽에서 멀어질수록 층층이 높아지는 흙과 암반. 박힌 돌과 뿌리, 젖은 틈.</summary>
        void Pit()
        {
            const float Reach = 15f; 
            // 건물에 걸친 칸이 바닥을 뚫고 솟지 않게 칸의 대각선만큼은 평평하다
            float High(float x, float z)
            {
                float d = Math.Max(0f, Away(x, z) - 2.25f), h = d * 0.5f + (Noise(x * 0.5f + 90f, z * 0.5f + 90f) - 0.55f) * Math.Min(1f, d * 0.5f) * 0.5f;
                // 지층마다 턱이 진다
                float s = (float)Math.Floor(h / 0.7f), f = h / 0.7f - s; h = (s + Math.Min(1f, f * 1.7f)) * 0.7f;
                return Math.Max(0f, Math.Min(Math.Min(h, 3.4f), d * SightSlope));
            }
            Tint At(float x, float z, float h)
            {
                int s = (int)(h / 0.7f + 0.3f);
                var c = s <= 0 ? C(0.4f, 0.33f, 0.26f) : s % 3 == 1 ? C(0.46f, 0.37f, 0.27f) : s % 3 == 2 ? C(0.36f, 0.35f, 0.35f) : C(0.42f, 0.3f, 0.23f);
                float d = Away(x, z), k = Math.Min(1f, d / (Reach - 2f));
                return Tint.Mix(c * (0.62f + Noise(x * 1.3f, z * 1.3f) * 0.36f), C(0.035f, 0.033f, 0.038f), k * k * 0.5f + k * 0.5f);
            }
            float x0 = Plan.MinX - Reach, x1 = Plan.MaxX + Reach, z0 = Plan.MinZ - Reach, z1 = Plan.MaxZ + Reach;
            int nx = (int)((x1 - x0) / 1.55f), nz = (int)((z1 - z0) / 1.55f); float sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            bool Inside(float x, float z) { foreach (var q in m_Foot) if (x > q.U0 && x < q.U1 && z > q.Y0 && z < q.Y1) return true; return false; }
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    float a = x0 + i * sx, b = a + sx, c = z0 + k * sz, d = c + sz;
                    // 건물 밑에 통째로 든 칸은 그리지 않는다
                    if (Inside(a, c) && Inside(b, c) && Inside(a, d) && Inside(b, d)) continue;
                    float h0 = High(a, c), h1 = High(a, d), h2 = High(b, d), h3 = High(b, c), y = YardY;
                    HidePoint p0 = new HidePoint(a, y + h0, c), p1 = new HidePoint(a, y + h1, d), p2 = new HidePoint(b, y + h2, d), p3 = new HidePoint(b, y + h3, c);
                    Tint c0 = At(a, c, h0), c1 = At(a, d, h1), c2 = At(b, d, h2), c3 = At(b, c, h3);
                    m_Pen.Quad(HideLayer.Yard, -1, p0, p1, p2, p2, s_Up, c0, c1, c2, c2, 1f); m_Pen.Quad(HideLayer.Yard, -1, p0, p2, p3, p3, s_Up, c0, c2, c3, c3, 1f);
                }
            for (int i = 0; i < 46; i++)
            {
                if (!Free(0.8f, 9f, 0.5f, out float x, out float z)) continue;
                float h = High(x, z), s = Math.Min(Rnd(0.3f, 0.9f), Away(x, z) * 0.34f); var c = At(x, z, h);
                if (i % 4 == 3) { var e = new HidePoint(x + Rnd(-0.8f, 0.8f), YardY + h + 0.06f, z + Rnd(-0.8f, 0.8f)); Beam(HideLayer.Scenery, -1, new HidePoint(x, YardY + h, z), e, 0.05f, 0.05f, c * 0.55f); continue; }
                Lump(HideLayer.Scenery, x, YardY + h, z, s, s * 0.5f, s * 0.75f, Rnd(0f, 3f), Rnd(-0.25f, 0.25f), Tint.Mix(c, C(0.3f, 0.3f, 0.31f) * (1f - Away(x, z) / 11f), 0.5f), 1f);
            }
        }
    }
}
