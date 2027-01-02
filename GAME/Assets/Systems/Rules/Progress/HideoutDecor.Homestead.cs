using System;
using System.Collections.Generic;
using System.Numerics;
using Dollcov.Core.Nature;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 담 안의 살림과 나무: 집을 도는 오솔길과 디딤돌, 풀 포기, 장작더미, 물통이나 우물, 텃밭. 거처 등급이 오를수록 가지런해진다.
    /// 나무와 덤불은 출격 지도의 잎 모양(<see cref="TreeShapes"/>, <see cref="BushShapes"/>)을 나눠 쓴다.
    /// 모두 마당과 풍경의 그물에 담아 그리기가 늘지 않는다.
    /// </summary>
    public sealed partial class HideoutDecor
    {
        /// <summary>마당에 놓인 살림의 이름과 자리 (검사용).</summary>
        public readonly List<(string name, float x, float z)> YardThings = new List<(string, float, float)>();

        /// <summary>마당이 정돈된 정도 (1등급 0 … 5등급 1).</summary>
        float Tidy => (Grade - 1) / 4f;

        /// <summary>담 안의 잔디: 등급이 낮으면 맨흙이 더 드러나고, 높으면 잔디가 덮는다.</summary>
        float Lush(float d) => d > 7.5f ? 0f : -0.12f + 0.5f * Tidy;

        (List<float> xs, List<float> zs, Func<float, float, Tint> at) m_Earth;

        /// <summary>그 자리 땅의 빛깔 (땅 그물과 같은 격자에서 섞어 이음매가 드러나지 않는다).</summary>
        Tint Earth(float x, float z)
        {
            int Cell(List<float> l, float v) { int i = l.BinarySearch(v); if (i < 0) i = ~i - 1; return Math.Max(0, Math.Min(l.Count - 2, i)); }
            var (xs, zs, at) = m_Earth;
            int a = Cell(xs, x), b = Cell(zs, z);
            float u = (x - xs[a]) / (xs[a + 1] - xs[a]), v = (z - zs[b]) / (zs[b + 1] - zs[b]);
            return Tint.Mix(Tint.Mix(at(xs[a], zs[b]), at(xs[a + 1], zs[b]), u), Tint.Mix(at(xs[a], zs[b + 1]), at(xs[a + 1], zs[b + 1]), u), v);
        }

        // ── 오솔길 ────────────────────────────

        readonly List<(float x, float z)> m_Path = new List<(float, float)>();

        /// <summary>집의 남쪽과 동쪽과 북쪽을 도는 길. 다른 것이 길 위에 놓이지 않게 자리를 먼저 잡아 둔다.</summary>
        void LayPath()
        {
            m_Path.Clear();
            const float Off = 1.75f, Step = 1.1f;
            float x0 = Plan.MinX + 1f, x1 = Plan.MaxX + Off, z0 = Plan.MinZ - Off, z1 = Plan.MaxZ + Off, loose = 0.28f * (1f - 0.7f * Tidy);
            void Go(float ax, float az, float bx, float bz)
            {
                float len = Math.Abs(bx - ax) + Math.Abs(bz - az); int n = Math.Max(1, (int)(len / Step));
                for (int i = 0; i < n; i++) { float k = i / (float)n, w = (float)Math.Sin((m_Path.Count + 3) * 0.9f) * loose; m_Path.Add(bx != ax ? (ax + (bx - ax) * k, az + w) : (ax + w, az + (bz - az) * k)); }
            }
            Go(x0, z0, x1, z0); Go(x1, z0, x1, z1); Go(x1, z1, x0, z1);
            foreach (var (x, z) in m_Path) m_Put.Add((x, z, 0.55f));
            // 대문에서 들어오는 길
            for (float x = x1 + 1f; x < Plan.MaxX + 7.5f; x += 1f) m_Put.Add((x, 0f, 0.9f));
        }

        /// <summary>길섶의 낮은 벽돌 한 토막: 윗면과, 내려다볼 때 보이는 남쪽(또는 서쪽) 옆면만.</summary>
        void Curb(HidePoint a, HidePoint b)
        {
            var d = (b - a).Unit(); var s = new HidePoint(-d.Z * 0.05f, 0f, d.X * 0.05f); var up = new HidePoint(0f, 0.06f, 0f); var c = Snowed(Far(s_Brick * Rnd(0.8f, 1.1f), 2f), 0.5f);
            Quad(HideLayer.Scenery, -1, a - s + up, a + s + up, b + s + up, b - s + up, s_Up, c, 0.8f);
            foreach (float e in new[] { -1f, 1f }) Quad(HideLayer.Scenery, -1, a + s * e, a + s * e + up, b + s * e + up, b + s * e, s * e, c * 0.8f, 0.8f);
        }

        float FromPath(float x, float z) { float best = 1e9f; foreach (var q in m_Path) best = Math.Min(best, (q.x - x) * (q.x - x) + (q.z - z) * (q.z - z)); return (float)Math.Sqrt(best); }

        void Path(float y)
        {
            void Ribbon(List<(float x, float z)> l)
            {
                HidePoint lo = default, mid = default, hi = default, side = default; Tint cl = default, cm = default, ch = default;
                for (int i = 0; i < l.Count; i++)
                {
                    var (ax, az) = l[Math.Max(0, i - 1)]; var (bx, bz) = l[Math.Min(l.Count - 1, i + 1)]; var (x, z) = l[i];
                    var d = new HidePoint(bx - ax, 0f, bz - az).Unit();
                    float w = (i == 0 || i == l.Count - 1 ? 0.15f : 0.58f) + (1f - Tidy) * Rnd(-0.14f, 0.16f);
                    HidePoint p = new HidePoint(x, y + 0.006f, z), s = new HidePoint(-d.Z * w, 0f, d.X * w), nl = p - s, nh = p + s;
                    Tint c0 = Earth(nl.X, nl.Z), c1 = Snowed(Far(C(0.43f, 0.36f, 0.28f) * Rnd(0.92f, 1.06f), Away(x, z)), 0.3f), c2 = Earth(nh.X, nh.Z);
                    if (i > 0)
                    {
                        m_Pen.Quad(HideLayer.Yard, -1, lo, mid, p, nl, s_Up, cl, cm, c1, c0, 1f);
                        m_Pen.Quad(HideLayer.Yard, -1, mid, hi, nh, p, s_Up, cm, ch, c2, c1, 1f);
                        // 4등급부터 길섶에 벽돌을 한 줄 박는다
                        if (Grade >= 4 && Plan.Level == 0) foreach (float e in new[] { -0.72f, 0.72f }) Curb(mid + side * e, p + new HidePoint(-d.Z * e, 0f, d.X * e));
                    }
                    (lo, mid, hi, cl, cm, ch) = (nl, p, nh, c0, c1, c2); side = new HidePoint(-d.Z, 0f, d.X);
                }
            }
            Ribbon(m_Path);
            var gate = new List<(float, float)>();
            for (float x = Plan.MaxX + 1.75f; x < Plan.MaxX + 8.6f; x += 1.1f) gate.Add((x, (float)Math.Sin((x - Plan.MaxX - 0.9f) / 0.85f * 0.5f) * 0.7f));
            Ribbon(gate);
            // 디딤돌: 낮은 등급은 드문드문 삐뚤게, 높은 등급은 빠짐없이 반듯하게
            for (int i = 1; i < m_Path.Count; i++)
                for (int k = 0; k < 2; k++)
                {
                    if (!Odds(22 + 19 * (Grade - 1))) continue;
                    var (ax, az) = m_Path[i - 1]; var (bx, bz) = m_Path[i]; float t = 0.25f + 0.5f * k, loose = 1f - Tidy, x = ax + (bx - ax) * t + Rnd(-0.14f, 0.14f) * loose, z = az + (bz - az) * t + Rnd(-0.14f, 0.14f) * loose;
                    Tilted(HideLayer.Scenery, x, z, y + 0.014f, Rnd(0.42f, 0.5f), Rnd(0.36f, 0.44f), (float)Math.Atan2(bz - az, bx - ax) + Rnd(-0.5f, 0.5f) * loose, Snowed(Far(C(0.55f, 0.53f, 0.49f) * Rnd(0.82f, 1.08f), Away(x, z)), 0.45f), 0.9f);
                }
        }

        // ── 살림 ─────────────────────────────

        /// <summary>집 길이의 along(0~1) 둘레에서, 카메라에 잘 보이는 북쪽부터 빈자리를 찾는다. 없으면 차츰 아무 데나.</summary>
        bool Find(string name, float along, float lo, float hi, float r, out float x, out float z)
        {
            float want = Plan.MinX + (Plan.MaxX - Plan.MinX) * along; x = z = 0f;
            for (int i = 0; i < 160; i++)
            {
                if (!Free(lo, hi, r, out x, out z)) continue;
                if (i < 120 && (z < 0f || Math.Abs(x - want) > 2.5f + i * 0.08f)) { m_Put.RemoveAt(m_Put.Count - 1); continue; }
                YardThings.Add((name, x, z)); return true;
            }
            return false;
        }

        void Homestead(float y)
        {
            Path(y);
            if (Plan.Level <= 1)
            {
                if (Find("텃밭", 0.3f, 3.2f, 6.2f, 1.75f, out float x, out float z)) Patch(x, z, y);
                if (Find("물", 0.5f, 3.4f, 6.2f, 1.1f, out x, out z)) { if (Grade >= 3) Well(x, z, y); else Barrel(x, z, y); }
                if (Find("장작", 0.74f, 3.2f, 6.2f, 1.5f, out x, out z)) Firewood(x, z, y);
                if (Grade >= 4 && Find("긴 의자", 0.6f, 3f, 6f, 0.9f, out x, out z)) Bench(x, z, y);
            }
            Weeds(y);
        }

        /// <summary>마당에 둔 것의 빛깔.</summary>
        Tint Yd(float r, float g, float b, float snow = 0f) => Snowed(Far(C(r, g, b), 2.5f), snow);

        /// <summary>풀 포기: 낡은 마당에는 길게 자라 길까지 덮고, 가꾼 마당에는 짧고 고르다.</summary>
        void Weeds(float y)
        {
            int n = Plan.Level == 0 ? 270 - 25 * Grade : 50;
            for (int i = 0; i < n; i++)
            {
                float x = Rnd(Plan.MinX - 7f, Plan.MaxX + 7f), z = Rnd(Plan.MinZ - 7f, Plan.MaxZ + 7f), d = Away(x, z);
                if (d < 0.25f || d > 7f || Grade > 1 && FromPath(x, z) < 0.75f) continue;
                bool on = false; foreach (var q in YardThings) on |= Math.Abs(q.x - x) < 1.6f && Math.Abs(q.z - z) < 1.2f;
                if (on) continue;
                float h = (0.4f - 0.2f * Tidy) * Rnd(0.6f, 1.15f);
                var c = Snowed(Far(Tint.Mix(C(0.45f, 0.42f, 0.24f), C(0.3f, 0.42f, 0.2f), Math.Min(1f, Rnd(0.1f, 0.8f) + 0.5f * Tidy)), d), 0.5f);
                Tuft(x, z, y, h, 0.1f + h * 0.45f, 7, c, 0.028f, HideLayer.Scenery);
            }
        }

        /// <summary>텃밭 한 뙈기: 이랑마다 다른 푸성귀. 낮은 등급은 이가 빠졌고, 높은 등급은 널 테두리와 받침대가 있다.</summary>
        void Patch(float x, float z, float y)
        {
            const float W = 1.45f, D = 0.95f;
            bool neat = Grade >= 3; int rows = Grade >= 2 ? 3 : 2;
            Flat(HideLayer.Yard, -1, x - W, z - D, x + W, z + D, y + 0.01f, Yd(0.27f, 0.2f, 0.15f, 0.6f), 1f);
            if (neat) foreach (float s in new[] { -1f, 1f })
            {
                Cube(HideLayer.Scenery, -1, x - W - 0.05f, y, z + s * D - 0.03f, x + W + 0.05f, y + 0.16f, z + s * D + 0.03f, Yd(0.46f, 0.34f, 0.23f, 0.5f), 0.8f);
                Cube(HideLayer.Scenery, -1, x + s * W - 0.03f, y, z - D, x + s * W + 0.03f, y + 0.16f, z + D, Yd(0.43f, 0.32f, 0.22f, 0.5f), 0.8f);
            }
            for (int i = 0; i < rows; i++)
            {
                float rz = z + (i + 0.5f - rows * 0.5f) * (2f * D / rows), skew = neat ? 0f : Rnd(-0.12f, 0.12f);
                Beam(HideLayer.Scenery, -1, new HidePoint(x - W + 0.12f, y + 0.03f, rz - skew), new HidePoint(x + W - 0.12f, y + 0.03f, rz + skew), 0.34f, 0.1f, Yd(0.33f, 0.25f, 0.18f, 0.7f), 1f);
                for (float u = -W + 0.3f; u < W - 0.2f; u += 0.36f)
                {
                    if (!neat && Odds(38 - 10 * Grade)) continue;
                    float px = x + u, pz = rz + skew * u / W; var leaf = Yd(0.28f, 0.42f, 0.2f, 0.6f) * Rnd(0.9f, 1.2f);
                    if (i == 0) { for (int k = 0; k < 3; k++) Lump(HideLayer.Scenery, px, y + 0.11f + k * 0.045f, pz, 0.27f - k * 0.06f, 0.06f, 0.25f - k * 0.05f, k * 0.9f + u, 0.14f, leaf * (1f + k * 0.16f), 0.3f); continue; }
                    if (i == 1) { Tuft(px, pz, y + 0.07f, 0.24f, 0.16f, 6, leaf * 1.1f, 0.03f, HideLayer.Scenery); continue; }
                    // 받침대를 타고 오른 토마토
                    Beam(HideLayer.Scenery, -1, new HidePoint(px, y, pz), new HidePoint(px + (neat ? 0f : Rnd(-0.1f, 0.1f)), y + 0.72f, pz), 0.025f, 0.025f, Yd(0.55f, 0.43f, 0.28f));
                    for (int k = 0; k < 3; k++) Tuft(px, pz, y + 0.1f + k * 0.17f, 0.2f, 0.15f, 5, leaf * (0.9f + 0.1f * k), 0.03f, HideLayer.Scenery);
                    if (Sky == null || !Sky.Snowy) for (int k = 0; k < 2; k++) Lump(HideLayer.Scenery, px + (k == 0 ? 0.08f : -0.06f), y + 0.28f + k * 0.17f, pz - 0.07f, 0.065f, 0.06f, 0.065f, u, 0f, Yd(0.78f, 0.26f, 0.17f), 0f);
                }
            }
        }

        /// <summary>빗물을 받는 통과 두레박.</summary>
        void Barrel(float x, float z, float y)
        {
            var wood = Yd(0.44f, 0.32f, 0.22f); var hoop = Yd(0.24f, 0.24f, 0.25f);
            Drum(HideLayer.Scenery, -1, x, y, y + 0.4f, z, 0.28f, 0.34f, 10, wood, wood, 0.8f, false); Drum(HideLayer.Scenery, -1, x, y + 0.4f, y + 0.82f, z, 0.34f, 0.29f, 10, wood * 1.08f, wood, 0.8f, false);
            foreach (float h in new[] { 0.14f, 0.62f }) Drum(HideLayer.Scenery, -1, x, y + h, y + h + 0.05f, z, h < 0.4f ? 0.315f : 0.33f, h < 0.4f ? 0.32f : 0.322f, 10, hoop, hoop, 0.1f, false);
            Spill(HideLayer.Scenery, x, z, y + 0.79f, 0.33f, 0.33f, Yd(0.2f, 0.27f, 0.33f, 0.9f), Yd(0.13f, 0.17f, 0.2f, 0.8f), 0f);
            Bucket(x + 0.56f, y, z - 0.22f);
        }

        void Bucket(float x, float y, float z)
        {
            Drum(HideLayer.Scenery, -1, x, y, y + 0.24f, z, 0.1f, 0.14f, 8, Yd(0.5f, 0.52f, 0.53f), Yd(0.17f, 0.2f, 0.22f), 0.2f);
        }

        /// <summary>지붕을 얹은 돌우물 (4등급부터는 기와).</summary>
        void Well(float x, float z, float y)
        {
            const int N = 12; const float R = 0.66f, In = 0.47f, H = 0.6f;
            HidePoint P(int i, float r, float h) { double a = i * Math.PI * 2.0 / N; return new HidePoint(x + (float)Math.Cos(a) * r, y + h, z + (float)Math.Sin(a) * r); }
            for (int i = 0; i < N; i++)
            {
                for (int k = 0; k < 3; k++) Quad(HideLayer.Scenery, -1, P(i, R, k * H / 3f), P(i, R, (k + 1) * H / 3f), P(i + 1, R, (k + 1) * H / 3f), P(i + 1, R, k * H / 3f), P(i, R, 0f) + P(i + 1, R, 0f) - new HidePoint(x, y, z) * 2f, Yd(0.52f, 0.51f, 0.48f) * (Rnd(0.74f, 1.08f)), 1f);
                Quad(HideLayer.Scenery, -1, P(i, In, H), P(i, R + 0.03f, H), P(i + 1, R + 0.03f, H), P(i + 1, In, H), s_Up, Yd(0.62f, 0.6f, 0.56f, 0.9f) * Rnd(0.9f, 1.05f), 1f);
                Quad(HideLayer.Scenery, -1, P(i, In, 0.1f), P(i, In, H), P(i + 1, In, H), P(i + 1, In, 0.1f), new HidePoint(x, y, z) * 2f - P(i, In, 0f) - P(i + 1, In, 0f), Yd(0.25f, 0.25f, 0.25f), 1f);
            }
            Spill(HideLayer.Scenery, x, z, y + 0.12f, 0.6f, 0.6f, Yd(0.14f, 0.2f, 0.26f), Yd(0.1f, 0.13f, 0.16f), 0f);
            var wood = Yd(0.44f, 0.33f, 0.23f);
            foreach (float s in new[] { -1f, 1f }) Cube(HideLayer.Scenery, -1, x + s * 0.62f - 0.05f, y, z - 0.05f, x + s * 0.62f + 0.05f, y + 1.5f, z + 0.05f, wood, 0.8f);
            Beam(HideLayer.Scenery, -1, new HidePoint(x - 0.7f, y + 1.22f, z), new HidePoint(x + 0.78f, y + 1.22f, z), 0.09f, 0.09f, wood * 1.15f);
            var roof = Grade >= 4 ? Yd(0.56f, 0.3f, 0.22f, 0.9f) : Yd(0.38f, 0.3f, 0.23f, 0.9f);
            foreach (float s in new[] { -1f, 1f })
                for (int k = 0; k < 3; k++)
                {
                    // 세 줄로 겹친 지붕: 윗줄이 아랫줄을 덮는다
                    float a = k / 3f, b = (k + 1) / 3f + 0.03f, lift = 0.012f * (2 - k);
                    HidePoint Q(float u, float t) => new HidePoint(x + u, y + 1.72f - 0.34f * t + (t == a ? lift : lift + 0.01f), z + s * 0.56f * t);
                    var c = roof * (1f - 0.07f * k) * (s < 0f ? 1f : 0.88f);
                    Quad(HideLayer.Scenery, -1, Q(-0.82f, b), Q(-0.82f, a), Q(0.82f, a), Q(0.82f, b), new HidePoint(0f, 1f, s), c, 1f);
                    if (k == 2) Quad(HideLayer.Scenery, -1, Q(-0.82f, b), Q(-0.82f, 0f), Q(0.82f, 0f), Q(0.82f, b), new HidePoint(0f, -1f, -s), wood * 0.6f, 1f);
                }
            Beam(HideLayer.Scenery, -1, new HidePoint(x + 0.1f, y + 1.2f, z), new HidePoint(x + 0.1f, y + 0.8f, z), 0.018f, 0.018f, Yd(0.66f, 0.58f, 0.42f));
            Bucket(x + 0.1f, y + 0.58f, z); Bucket(x + 0.9f, y, z - 0.3f);
        }

        /// <summary>장작더미와 모탕. 낮은 등급은 흩어져 있고, 높은 등급은 지붕 밑에 차곡차곡 쌓인다.</summary>
        void Firewood(float x, float z, float y)
        {
            const float R = 0.095f;
            void Log(float lx, float ly, float lz, float yaw)
            {
                float cs = (float)Math.Cos(yaw), sn = (float)Math.Sin(yaw), r = R * Rnd(0.82f, 1.02f), half = Rnd(0.3f, 0.35f); var bark = Yd(0.4f, 0.3f, 0.22f) * Rnd(0.8f, 1.15f); var cut = Yd(0.74f, 0.6f, 0.42f) * Rnd(0.88f, 1.06f);
                HidePoint P(int i, float e) { double a = i * Math.PI / 3.0 + 0.3; float u = (float)Math.Cos(a) * r, v = (float)Math.Sin(a) * r; return new HidePoint(lx + u * cs - e * sn, ly + v, lz + u * sn + e * cs); }
                for (int i = 0; i < 6; i++) { double a = (i + 0.5) * Math.PI / 3.0 + 0.3; if (Math.Sin(a) < -0.9) continue; Quad(HideLayer.Scenery, -1, P(i, -half), P(i, half), P(i + 1, half), P(i + 1, -half), new HidePoint((float)Math.Cos(a) * cs, (float)Math.Sin(a), (float)Math.Cos(a) * sn), i == 1 ? Snowed(bark, 0.8f) : bark, 0.8f); }
                foreach (float s in new[] { -1f, 1f }) for (int i = 1; i < 5; i += 2) Quad(HideLayer.Scenery, -1, P(0, s * half), P(i, s * half), P(i + 1, s * half), P(i + 2, s * half), new HidePoint(-sn * s, 0f, cs * s), cut, 0.3f);
            }
            int cols = 4 + Grade, rows = Math.Min(4, 1 + Grade); float messy = 1f - Tidy, x0 = x - 0.35f - (cols - 1) * R;
            for (int k = 0; k < rows; k++)
                for (int i = 0; i < cols - k; i++)
                {
                    if (k > 0 && Odds((int)(30f * messy))) continue;
                    Log(x0 + (i * 2f + k) * R, y + R + k * R * 1.74f, z + Rnd(-0.07f, 0.07f) * messy, Rnd(-0.12f, 0.12f) * messy);
                }
            for (int i = 0; i < 5 - Grade; i++) Log(x + Rnd(-1f, 0.9f), y + R, z + (i % 2 == 0 ? -1f : 1f) * Rnd(0.62f, 0.95f), Rnd(0f, 3f));
            if (Grade >= 4)
            {
                // 비를 막는 지붕
                float w = cols * R + 0.1f, mx = x0 + (cols - 1) * R; var wood = Yd(0.44f, 0.33f, 0.23f);
                foreach (float sx in new[] { -w, w }) foreach (float sz in new[] { -0.36f, 0.36f }) Cube(HideLayer.Scenery, -1, mx + sx - 0.035f, y, z + sz - 0.035f, mx + sx + 0.035f, y + (sz < 0f ? 1.05f : 1.25f), z + sz + 0.035f, wood, 0.8f);
                for (int i = 0; i < 6; i++) { float a = mx - w - 0.12f + i * (2f * w + 0.24f) / 6f, b = a + (2f * w + 0.24f) / 6f - 0.015f; Block(HideLayer.Scenery, -1, new HidePoint((a + b) * 0.5f, y + 1.18f, z), new HidePoint((b - a) * 0.5f, 0f, 0f), new HidePoint(0f, 0.018f, -0.005f), new HidePoint(0f, 0.13f, 0.48f), Yd(0.42f, 0.32f, 0.23f, 0.85f) * Rnd(0.85f, 1.12f), 1f, true); }
            }
            // 모탕과 도끼
            float bx = x + 0.95f, bz = z - 0.35f;
            Drum(HideLayer.Scenery, -1, bx, y, y + 0.34f, bz, 0.23f, 0.2f, 9, Yd(0.37f, 0.28f, 0.21f), Yd(0.7f, 0.57f, 0.4f, 0.8f), 0.8f);
            Beam(HideLayer.Scenery, -1, new HidePoint(bx, y + 0.39f, bz), new HidePoint(bx + 0.42f, y + 0.72f, bz + 0.1f), 0.032f, 0.032f, Yd(0.62f, 0.47f, 0.3f)); Lump(HideLayer.Scenery, bx, y + 0.4f, bz, 0.06f, 0.17f, 0.045f, 0.2f, 0.65f, Yd(0.48f, 0.5f, 0.53f), 0.1f);
        }

        /// <summary>등받이 없는 긴 의자와 꽃 화분 둘.</summary>
        void Bench(float x, float z, float y)
        {
            var wood = Yd(0.5f, 0.37f, 0.25f, 0.8f);
            for (int i = 0; i < 3; i++) Cube(HideLayer.Scenery, -1, x - 0.6f, y + 0.4f, z - 0.2f + i * 0.14f, x + 0.6f, y + 0.445f, z - 0.08f + i * 0.14f, wood * (0.94f + 0.06f * i), 0.9f);
            foreach (float s in new[] { -0.45f, 0.45f }) Cube(HideLayer.Scenery, -1, x + s - 0.04f, y, z - 0.17f, x + s + 0.04f, y + 0.4f, z + 0.17f, wood * 0.8f, 0.8f);
            foreach (float s in new[] { -0.82f, 0.82f })
            {
                Drum(HideLayer.Scenery, -1, x + s, y, y + 0.22f, z, 0.1f, 0.14f, 8, Yd(0.62f, 0.36f, 0.25f), Yd(0.25f, 0.18f, 0.13f), 0.4f);
                Tuft(x + s, z, y + 0.2f, 0.24f, 0.16f, 7, Yd(0.3f, 0.43f, 0.22f, 0.5f), 0.03f, HideLayer.Scenery);
                for (int k = 0; k < 3; k++) Lump(HideLayer.Scenery, x + s + Rnd(-0.09f, 0.09f), y + Rnd(0.36f, 0.44f), z + Rnd(-0.09f, 0.09f), 0.07f, 0.05f, 0.07f, k, 0f, s < 0f ? Yd(0.84f, 0.44f, 0.42f) : Yd(0.88f, 0.74f, 0.38f), 0f);
            }
        }

        // ── 나무와 덤불 ──────────────────────────

        /// <summary>한 번 만든 잎 모양은 층을 옮겨도 다시 쓴다.</summary>
        sealed class Grown { public PlantMesh Mesh; public float Wide, High; }
        static readonly Dictionary<int, Grown> s_Grown = new Dictionary<int, Grown>();

        static Grown Keepsake(int key, Func<PlantMesh> make)
        {
            lock (s_Grown)
            {
                if (s_Grown.TryGetValue(key, out var g)) return g;
                g = new Grown { Mesh = make() };
                foreach (var v in g.Mesh.V) { g.Wide = Math.Max(g.Wide, v.X * v.X + v.Z * v.Z); g.High = Math.Max(g.High, v.Y); }
                g.Wide = (float)Math.Sqrt(g.Wide);
                return s_Grown[key] = g;
            }
        }

        static Grown TreeOf(TreeKind kind, int variant, bool near) => Keepsake((int)kind * 64 + variant * 2 + (near ? 1 : 0), () =>
        {
            var s = TreeShapes.Make(kind, variant); var m = near ? s.Near : s.Far;
            foreach (var l in s.Trunk) m.Limb(l.A, l.B, l.R0, l.R1, near ? l.Sides : 4, s.Bark, 0f, 0f, 0.8f);
            return m;
        });

        static Grown BushOf(BushKind kind, int variant) => Keepsake(4096 + (int)kind * 16 + variant, () => BushShapes.Make(kind, variant));

        /// <summary>잎 모양 하나를 마당에 심는다. wide 와 tall 은 배율.</summary>
        void Grow(Grown g, float x, float y, float z, float yaw, float wide, float tall, float tone)
        {
            var m = g.Mesh; float cs = (float)Math.Cos(yaw), sn = (float)Math.Sin(yaw), d = Away(x, z); bool snow = Sky != null && Sky.Snowy;
            var p = new HidePoint[m.V.Count]; var n = new HidePoint[p.Length]; var c = new Tint[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 v = m.V[i], q = m.N[i], k = m.C[i] * tone;
                p[i] = new HidePoint(x + (v.X * cs - v.Z * sn) * wide, y + v.Y * tall, z + (v.X * sn + v.Z * cs) * wide);
                n[i] = new HidePoint((q.X * cs - q.Z * sn) / wide, q.Y / tall, (q.X * sn + q.Z * cs) / wide).Unit();
                c[i] = Far(C(Math.Max(0f, Math.Min(1f, k.X)), Math.Max(0f, Math.Min(1f, k.Y)), Math.Max(0f, Math.Min(1f, k.Z))), d);
                if (snow) c[i] = Snowed(c[i], Math.Max(0f, q.Y) * 0.75f);
            }
            for (int i = 0; i < m.T.Count; i += 3)
            {
                int a = m.T[i], b = m.T[i + 1], e = m.T[i + 2];
                m_Pen.Leaf(HideLayer.Scenery, p[a], p[b], p[e], n[a], n[b], n[e], c[a], c[b], c[e], (m.Tex[a] + m.Tex[b] + m.Tex[e]) / 3f);
            }
        }

        /// <summary>가지 밑의 그늘: 땅 빛깔로 스며든다.</summary>
        void Shade(float x, float z, float y, float r)
        {
            var c = Earth(x, z);
            Spill(HideLayer.Yard, x, z, y + 0.004f, r, r, c * 0.66f, c, 1f);
        }

        void Trees(float y)
        {
            bool snow = Sky != null && Sky.Snowy; int close = 0;
            for (int i = 0; i < (Plan.Level == 0 ? 30 : 26); i++)
            {
                bool bush = i >= 20;
                float r = bush ? Rnd(0.65f, 1.05f) : Rnd(1.3f, 2.1f);
                if (!Free(bush ? 2.4f : 5f, bush ? 7f : 22f, r, out float x, out float z)) continue;
                float h = Limit(x, z, r, bush ? Rnd(0.7f, 1.3f) : Rnd(4.5f, 7.5f), y), d = Away(x, z), yaw = Rnd(0f, 6.28f), tone = Rnd(0.9f, 1.12f);
                if (h < (bush ? 0.5f : 2.2f)) continue;
                double roll = m_R.NextDouble(); int look = m_R.Next(3);
                if (bush)
                {
                    var b = BushOf(snow ? BushKind.Snowy : Grade >= 4 && roll < 0.5 ? BushKind.Flower : BushShapes.Pick(MapLayout.Residential, roll), look);
                    Shade(x, z, y, r * 1.1f);
                    Grow(b, x, y, z, yaw, r / b.Wide, Math.Min(h / b.High, r / b.Wide * 1.2f), tone);
                    continue;
                }
                // 가까운 모양은 담 안팎의 몇 그루만, 나머지는 먼 모양으로 (면이 무겁지 않게). 가꾼 마당에는 다듬은 나무가 선다
                bool near = Plan.Level == 0 && d < 12f && close < 5; if (near) close++;
                var g = TreeOf(TreeShapes.Pick(snow ? MapLayout.Snow : MapLayout.Residential, !snow && Grade >= 4 && d < 8f, roll), look, near);
                float tall = h / g.High, wide = Math.Min(r / g.Wide, tall * 1.3f);
                Shade(x, z, y, g.Wide * wide * 1.15f);
                Grow(g, x, y, z, yaw, wide, tall, tone);
            }
        }
    }
}
