using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>인도의 보도블록과 연석, 콘크리트 길과 넓은 포장의 줄눈·얼룩·깨진 판.</summary>
    public sealed partial class GroundPaint
    {
        // ── 인도 ───────────────────────────────

        /// <summary>인도 폭 (RaidWorld.WalkWidth 와 같다). 길 쪽 0.2m 는 연석이다.</summary>
        const float WalkWidth = 2f;
        readonly Dictionary<int, List<(float a, float b)>> m_Spans = new Dictionary<int, List<(float a, float b)>>();

        /// <summary>인도가 끊기지 않는 구간들 (RaidWorld.OpenSpans 와 같은 셈에 모퉁이만 따로 본다).</summary>
        List<(float a, float b)> Spans(int self, Way w, float side)
        {
            int key = self * 2 + (side > 0f ? 1 : 0);
            if (m_Spans.TryGetValue(key, out var open)) return open;
            float edge = side < 0f ? w.U0 : w.U1, u0 = Math.Min(edge, edge + side * WalkWidth), u1 = Math.Max(edge, edge + side * WalkWidth);
            var cut = new List<(float a, float b)>();
            void Cut(float x0, float z0, float x1, float z1)
            {
                float c0 = w.X ? z0 : x0, c1 = w.X ? z1 : x1;
                if (c0 < u1 - 0.01f && c1 > u0 + 0.01f) cut.Add(w.X ? (x0, x1) : (z0, z1));
            }
            for (int i = 0; i < m_Plan.Roads.Count; i++) if (i != self)
                {
                    // 모퉁이에서는 동서로 난 길의 인도가 이어지고 남북 길의 인도가 비켜난다 (두 무늬가 같은 높이로 겹치지 않게)
                    var q = m_Plan.Roads[i]; float corner = !w.X && Main(q) && q.X1 - q.X0 > q.Z1 - q.Z0 ? WalkWidth : 0f;
                    Cut(q.X0, q.Z0 - corner, q.X1, q.Z1 + corner);
                }
            foreach (var q in m_Plan.Rails) Cut(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var q in m_Plan.Waters) Cut(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var q in m_Plan.Buildings) Cut(q.X0, q.Z0, q.X1, q.Z1);
            cut.Sort((p, q) => p.a.CompareTo(q.a));
            m_Spans[key] = open = new List<(float a, float b)>();
            float at = w.S0;
            foreach (var c in cut)
            {
                if (c.a > at + 0.4f) open.Add((at, Math.Min(c.a, w.S1)));
                at = Math.Max(at, c.b);
                if (at >= w.S1) break;
            }
            if (w.S1 > at + 0.4f) open.Add((at, w.S1));
            return open;
        }

        void Sidewalks(int i, Way w)
        {
            m_S = GroundSurf.Concrete;
            float lo = w.X ? m_X0 : m_Z0, hi = w.X ? m_X1 : m_Z1;
            foreach (float side in new[] { -1f, 1f })
            {
                float edge = side < 0f ? w.U0 : w.U1;
                if (edge < (w.X ? m_Z0 : m_X0) - 3f || edge > (w.X ? m_Z1 : m_X1) + 3f) continue;
                foreach (var (a, b) in Spans(i, w, side))
                    for (float s = a; s < b - 0.05f; s += 6f)
                    {
                        if (s > hi || s + 6f < lo) continue;
                        float len = Math.Min(6f, b - s);
                        w.At(s + len * 0.5f, edge + side * WalkWidth * 0.5f, out float x, out float z);
                        if (!Mine(x, z) || Math.Abs(x) > m_Plan.Half || Math.Abs(z) > m_Plan.Half || !Town(Zone(x, z))) continue;
                        Seed(i * 2 + (side > 0f ? 1 : 0), (int)Math.Round(s), 111);
                        Blocks(w, s, len, edge, side, Zone(x, z), MoodAt(x, z), i % 2 == 1);
                    }
            }
        }

        /// <summary>인도 한 토막의 블록들. 동네마다 까는 모양이 다르다.</summary>
        void Blocks(Way w, float s, float len, float edge, float side, MapLayout zone, Mood mood, bool over)
        {
            // 나란하거나 만나는 두 길의 인도가 겹친 자리에서는 번호가 홀수인 길의 것이 위로 온다
            float stoneY = StoneY + (over ? 0.0003f : 0f), markY = WalkMarkY + (over ? 0.0003f : 0f);
            var stone = m_C.Concrete;
            // 길을 따라 ds, 연석에서 바깥으로 du
            void Put(float s0, float s1, float u0, float u1, float y, Tint c, float tex)
            {
                w.At(s0, edge + side * u0, out float ax, out float az); w.At(s1, edge + side * u1, out float bx, out float bz);
                Rect(Math.Min(ax, bx), Math.Min(az, bz), Math.Max(ax, bx), Math.Max(az, bz), y, c, tex);
            }
            Put(s, s + len, 0.2f, WalkWidth, WalkY, stone * 0.5f, 0.8f);
            // 연석: 토막 이음매, 이가 빠진 자리, 더러는 노란 칠
            bool painted = zone != MapLayout.Residential ? C(0.16f) : C(0.05f);
            if (painted) for (float q = 0.02f; q < len - 0.05f; q += 1f) { float e = Math.Min(len - 0.02f, q + F(0.7f, 0.96f)); if (!C(0.12f)) Put(s + q, s + e, 0.015f, 0.185f, CurbY - 0.0005f, Tint.Mix(s_Yellow, stone, F(0.1f, 0.5f)), 0.9f); }
            for (float q = 0f; q < len - 0.1f; q += 1f) Put(s + q - 0.012f, s + q + 0.012f, 0f, 0.2f, CurbY + 0.0004f, stone * 0.46f, 0.2f);
            if (C(0.3f)) { float q = F(0.3f, Math.Max(0.35f, len - 0.4f)); w.At(s + q, edge + side * 0.03f, out float cx, out float cz); Spot(cx, cz, F(0.06f, 0.15f), F(0.05f, 0.1f), 0f, 6, 0.3f, CurbY + 0.0009f, stone * 0.66f, 0.8f); }

            float sx, su, bond = 0f, gap; Tint a, b; float vary;
            switch (zone)
            {
                // 주택가: 붉고 누런 작은 벽돌을 엇갈려 깐 길
                case MapLayout.Residential: sx = 0.6f; su = 0.3f; bond = 0.5f; gap = 0.014f; a = new Tint(0.62f, 0.46f, 0.37f); b = new Tint(0.66f, 0.57f, 0.45f); vary = 0.11f; break;
                // 도심: 잿빛 판석과 시각 장애인을 위한 노란 줄
                case MapLayout.Downtown: sx = 0.6f; su = 0.6f; gap = 0.014f; a = stone * 1.02f; b = stone * 0.91f; vary = 0.06f; break;
                // 공장 거리: 크고 거친 시멘트 판
                default: sx = 1.2f; su = 0.9f; gap = 0.022f; a = stone * 0.94f; b = stone * 0.82f; vary = 0.08f; break;
            }
            int rows = (int)Math.Round((WalkWidth - 0.2f) / su), first = Floor(s / sx) - 1, last = Floor((s + len) / sx) + 1;
            bool guide = zone == MapLayout.Downtown;
            if (guide) for (int n = 0; n < 4; n++) Put(s, s + len, 0.2f + su + 0.08f + n * 0.13f, 0.2f + su + 0.12f + n * 0.13f, markY, Tint.Mix(s_Yellow, stone, 0.3f) * 1.14f, 0.5f);
            for (int r = 0; r < rows; r++)
            {
                float u0 = 0.2f + r * su, u1 = u0 + su;
                for (int k = first; k <= last; k++)
                {
                    float q0 = k * sx + (r % 2) * bond * sx, q1 = q0 + sx;
                    q0 = Math.Max(q0, s); q1 = Math.Min(q1, s + len);
                    if (q1 - q0 < gap * 3f) continue;
                    int id = Floor(edge * 10f) + (side > 0f ? 7 : 0);
                    float h = Hash01(id + r * 131, k, 121), tone = 1f + (Hash01(id + r * 131, k, 122) - 0.5f) * 2f * vary;
                    if (guide && r == 1)
                    {
                        // 노란 판 (위의 도드라진 줄은 토막마다 한꺼번에 그었다)
                        var y = Tint.Mix(s_Yellow, stone, 0.18f + 0.4f * Hash01(id, k, 123)) * tone;
                        Put(q0 + gap, q1 - gap, u0 + gap, u1 - gap, stoneY, y, 0.9f);
                        continue;
                    }
                    var c = (zone == MapLayout.Residential ? (h < 0.5f ? a : b) : zone == MapLayout.Downtown ? ((k + r) % 2 == 0 ? a : b) : h < 0.7f ? a : b) * tone;
                    float mx = (q0 + q1) * 0.5f, mu = (u0 + u1) * 0.5f;
                    w.At(mx, edge + side * mu, out float x, out float z);
                    float broken = Hash01(id + r * 131, k, 124);
                    bool whole = q1 - q0 > sx * 0.9f;
                    if (whole && broken < (sx > 1f ? 0.03f : 0.012f))
                    {
                        // 빠진 자리: 흙과 풀, 곁에 놓인 조각
                        Put(q0 + gap, q1 - gap, u0 + gap, u1 - gap, stoneY - 0.0004f, m_C.Dirt * 0.72f, 0.8f);
                        Sprout(x, z, WalkY, N(3, 8), F(0.1f, 0.24f));
                        Grit(x, z, WalkY, N(2, 5), su * 0.3f, 0.05f, stone * 0.8f);
                        continue;
                    }
                    if (whole && broken > 0.965f) { Lifted(w, q0 + gap, q1 - gap, edge + side * (u0 + gap), edge + side * (u1 - gap), c, F(0.014f, 0.03f), C(0.5f)); continue; }
                    Put(q0 + gap, q1 - gap, u0 + gap, u1 - gap, stoneY, c, 1f);
                    if (whole && broken > 0.93f) Crack(x - (w.X ? sx * 0.4f : 0f), z - (w.X ? 0f : sx * 0.4f), (w.X ? 0f : 1.5708f) + F(-0.4f, 0.4f), 3, sx * 0.25f, 0.016f, markY, c * 0.5f, Top.Other, 0f, 1);
                    if (broken > 0.4f && broken < 0.4f + mood.Weed * 0.12f) Sprout(x + (w.X ? sx * 0.5f : 0f), z + (w.X ? 0f : sx * 0.5f), WalkY, N(3, 6), F(0.07f, 0.18f));
                }
            }
            // 벽돌길의 얼룩과 쌓인 것
            w.At(s + F(0.2f, 0.8f) * len, edge + side * F(0.6f, 1.6f), out float px, out float pz);
            if (C(mood.Leaf * 1.2f)) Leafy(px, pz, N(4, 12), 0.6f, mood, markY + 0.001f);
            if (C(0.22f)) Spot(px, pz, F(0.05f, 0.16f), F(0.05f, 0.12f), F(0f, 3f), 7, 0.25f, markY + 0.0004f, stone * 0.45f, 0.6f);
        }

        /// <summary>한쪽이 들뜬 판: 기운 윗면과 드러난 어두운 옆면.</summary>
        void Lifted(Way w, float s0, float s1, float u0, float u1, Tint c, float h, bool near)
        {
            w.At(s0, u0, out float ax, out float az); w.At(s1, u1, out float bx, out float bz);
            float x0 = Math.Min(ax, bx), x1 = Math.Max(ax, bx), z0 = Math.Min(az, bz), z1 = Math.Max(az, bz);
            Tilted(x0, z0, x1, z1, StoneY, h, near, c, 1f);
        }

        /// <summary>네모 판의 남쪽(near)이나 동쪽을 h 만큼 들어 올린다.</summary>
        void Tilted(float x0, float z0, float x1, float z1, float y, float h, bool near, Tint c, float tex)
        {
            float run = near ? z1 - z0 : x1 - x0, l = (float)Math.Sqrt(run * run + h * h), nx = near ? 0f : -h / l, nz = near ? h / l : 0f, ny = run / l;
            float a = near ? h : 0f, b = 0f, d = h, e = near ? 0f : h;   // 남서, 북서, 남동, 북동
            int i = m_Pen.Vert(m_S, x0, y + a, z0, nx, ny, nz, c * 1.06f, tex);
            m_Pen.Vert(m_S, x0, y + b, z1, nx, ny, nz, c * 1.06f, tex); m_Pen.Vert(m_S, x1, y + e, z1, nx, ny, nz, c * 1.06f, tex); m_Pen.Vert(m_S, x1, y + d, z0, nx, ny, nz, c * 1.06f, tex);
            Close4(i, true);
            // 들린 옆면. 남쪽과 동쪽은 어느 쪽에서 보아도 보이도록 양면으로 둔다
            var dark = c * 0.34f;
            float px = near ? x0 : x1, pz = near ? z0 : z0, qx = x1, qz = near ? z0 : z1, ox = near ? 0f : 1f, oz = near ? -1f : 0f;
            i = m_Pen.Vert(m_S, px, y, pz, ox, 0f, oz, dark, 0.3f);
            m_Pen.Vert(m_S, px, y + h, pz, ox, 0f, oz, dark, 0.3f); m_Pen.Vert(m_S, qx, y + h, qz, ox, 0f, oz, dark, 0.3f); m_Pen.Vert(m_S, qx, y, qz, ox, 0f, oz, dark, 0.3f);
            Close4(i, true); Close4(i, false);
        }

        /// <summary>바닥에 칠한 표시(0.065 까지)에 걸리는 자리인지: 들뜬 판이 칠을 뚫고 나오지 않게 한다.</summary>
        bool Painted(float x, float z, float r)
        {
            foreach (var q in m_Plan.Marks) if (x > q.X0 - r && x < q.X1 + r && z > q.Z0 - r && z < q.Z1 + r) return true;
            return false;
        }

        void Leafy(float x, float z, int n, float spread, Mood m, float y)
        {
            for (; n > 0; n--)
            {
                float px = x + F(-spread, spread), pz = z + F(-spread, spread), a = F(0f, 3.14f), l = F(0.05f, 0.09f), ca = Cos(a), sa = Sin(a), b = l * F(0.35f, 0.6f);
                var c = Tint.Mix(m.LeafA, m.LeafB, Next()) * F(0.75f, 1.1f);
                Quad(px - ca * l, pz - sa * l, px - sa * b, pz + ca * b, px + ca * l, pz + sa * l, px + sa * b, pz - ca * b, y + n % 4 * 0.0008f, c, c * 1.1f, c, c * 0.85f, 0.1f);
            }
        }

        // ── 콘크리트 길과 넓은 포장 ──────────────────

        enum Laid { Slabs, Bricks, Flags, Grid }

        /// <summary>까는 모양: 판 크기(시멘트 무늬의 줄눈이 3m 마다 있으므로 그것을 고르게 나누는 값), 줄눈 너비, 판마다 다른 정도, 칠해진 판의 비율, 상한 정도.</summary>
        struct Lay { public Laid Kind; public float SX, SZ, Gap, Vary, Part, Worn, Stain; public Tint A, B; }

        Lay LayAt(Top k, MapLayout zone)
        {
            var p = m_C.Pier;
            bool path = k == Top.Slab;
            switch (zone)
            {
                case MapLayout.Residential: return path ? new Lay { Kind = Laid.Slabs, SX = 1f, SZ = 1f, Gap = 0.03f, Vary = 0.08f, Part = 0.5f, Worn = 0.06f, Stain = 0.1f, A = p * 1.05f, B = p * 0.88f }
                    : new Lay { Kind = Laid.Slabs, SX = 1.5f, SZ = 1.5f, Gap = 0.035f, Vary = 0.07f, Part = 0.35f, Worn = 0.05f, Stain = 0.07f, A = p * 1.05f, B = p * 0.9f };
                // 도심 광장과 골목: 두 빛깔의 넓은 판석
                case MapLayout.Downtown: return path ? new Lay { Kind = Laid.Bricks, SX = 1f, SZ = 0.5f, Gap = 0.018f, Vary = 0.07f, Part = 0.55f, Worn = 0.02f, Stain = 0.05f, A = Tint.Mix(p, new Tint(0.6f, 0.45f, 0.38f), 0.35f), B = p * 0.86f }
                    : new Lay { Kind = Laid.Grid, SX = 1.5f, SZ = 1.5f, Gap = 0.028f, Vary = 0.07f, Part = 0.3f, Worn = 0.045f, Stain = 0.05f, A = p * 1.06f, B = p * 0.84f };
                // 휴양지: 다듬지 않은 밝은 돌을 맞춰 깐 산책로
                case MapLayout.Resort: return path ? new Lay { Kind = Laid.Flags, SX = 0.95f, SZ = 0.8f, Gap = 0.05f, Vary = 0.11f, Part = 1f, Worn = 0.015f, Stain = 0.03f, A = new Tint(0.66f, 0.6f, 0.5f), B = new Tint(0.57f, 0.55f, 0.5f) }
                    : new Lay { Kind = Laid.Grid, SX = 1.5f, SZ = 1.5f, Gap = 0.025f, Vary = 0.06f, Part = 0.4f, Worn = 0.015f, Stain = 0.04f, A = new Tint(0.68f, 0.63f, 0.53f), B = p * 0.9f };
                // 숲과 늪: 이끼 낀 막돌. 늪은 더 어둡고 많이 빠졌다
                case MapLayout.Woods: return new Lay { Kind = path ? Laid.Flags : Laid.Slabs, SX = path ? 1.1f : 1.5f, SZ = path ? 0.95f : 1.5f, Gap = 0.08f, Vary = 0.13f, Part = path ? 0.94f : 0.4f, Worn = 0.05f, Stain = 0.1f, A = p * 0.98f, B = Tint.Mix(p, s_Moss, 0.3f) };
                case MapLayout.Marsh: return path ? new Lay { Kind = Laid.Flags, SX = 1.2f, SZ = 1f, Gap = 0.08f, Vary = 0.13f, Part = 0.9f, Worn = 0.07f, Stain = 0.14f, A = p * 0.9f, B = Tint.Mix(p, s_Moss, 0.42f) }
                    : new Lay { Kind = Laid.Slabs, SX = 1.5f, SZ = 1.5f, Gap = 0.05f, Vary = 0.1f, Part = 0.45f, Worn = 0.1f, Stain = 0.08f, A = p * 1.02f, B = Tint.Mix(p, s_Moss, 0.35f) };
                case MapLayout.Hospital: return path ? new Lay { Kind = Laid.Bricks, SX = 0.75f, SZ = 0.375f, Gap = 0.02f, Vary = 0.08f, Part = 0.6f, Worn = 0.03f, Stain = 0.06f, A = p * 1.05f, B = Tint.Mix(p, new Tint(0.5f, 0.58f, 0.52f), 0.4f) }
                    : new Lay { Kind = Laid.Slabs, SX = 1.5f, SZ = 1.5f, Gap = 0.035f, Vary = 0.06f, Part = 0.35f, Worn = 0.05f, Stain = 0.12f, A = p * 1.05f, B = Tint.Mix(p, s_Moss, 0.2f) };
                // 고원: 얼어 터진 큰 판
                case MapLayout.Snow: return new Lay { Kind = Laid.Slabs, SX = path ? 1.5f : 3f, SZ = path ? 1.5f : 3f, Gap = 0.05f, Vary = 0.07f, Part = 0.35f, Worn = path ? 0.08f : 0.16f, Stain = path ? 0.05f : 0.2f, A = p * 1.07f, B = p * 0.88f };
                // 공장과 부두: 넓은 시멘트 판과 기름
                default: return new Lay { Kind = Laid.Slabs, SX = path ? 1.5f : 3f, SZ = path ? 1.5f : 3f, Gap = path ? 0.035f : 0.055f, Vary = 0.08f, Part = 0.35f, Worn = path ? 0.05f : 0.13f, Stain = path ? 0.08f : 0.34f, A = p * 1.07f, B = Tint.Mix(p, new Tint(0.42f, 0.36f, 0.3f), 0.3f) };
            }
        }

        IEnumerable<int> Paving()
        {
            m_S = GroundSurf.Concrete;
            bool slab = false, paved = false;
            foreach (var r in m_Plan.Roads) if (!r.Dirt && !r.Asphalt && r.X0 < m_X1 && r.X1 > m_X0 && r.Z0 < m_Z1 && r.Z1 > m_Z0) { slab = true; break; }
            foreach (var r in m_Plan.Paved) if (r.X0 < m_X1 && r.X1 > m_X0 && r.Z0 < m_Z1 && r.Z1 > m_Z0) { paved = true; break; }
            var zone = Zone((m_X0 + m_X1) * 0.5f, (m_Z0 + m_Z1) * 0.5f);
            if (slab) foreach (int k in Tiled(Top.Slab, zone)) yield return k;
            if (paved) foreach (int k in Tiled(Top.Paved, zone)) yield return k;
        }

        // 칸마다 다시 쓰는 판 눈금. 한 붓은 한 번에 한 칸만 그린다
        PlanRoad[] m_Fits = new PlanRoad[0];
        Pave[] m_Paves;
        bool[] m_Sure;

        /// <summary>한 칸의 포장. 판의 번호는 지도 전체에서 이어지므로 칸이 만나는 곳에서도 줄이 맞는다.</summary>
        IEnumerable<int> Tiled(Top kind, MapLayout zone)
        {
            var l = LayAt(kind, zone);
            var mood = MoodAt((m_X0 + m_X1) * 0.5f, (m_Z0 + m_Z1) * 0.5f);
            bool bricks = l.Kind == Laid.Bricks, flags = l.Kind == Laid.Flags;
            int ax = Floor(m_X0 / l.SX) - 2, bx = Floor(m_X1 / l.SX) + 2, az = Floor(m_Z0 / l.SZ) - 2, bz = Floor(m_Z1 / l.SZ) + 2, w = bx - ax + 1;
            int size = w * (bz - az + 1);
            if (m_Fits.Length < size) { m_Fits = new PlanRoad[size]; m_Paves = new Pave[size]; m_Sure = new bool[size]; }
            var fits = m_Fits;
            float Shift(int iz) => bricks && (iz & 1) != 0 ? l.SX * 0.5f : 0f;
            for (int iz = az; iz <= bz; iz++)
            {
                for (int ix = ax; ix <= bx; ix++) fits[(iz - az) * w + ix - ax] = Fit(kind, ix * l.SX + Shift(iz), iz * l.SZ, l.SX, l.SZ);
                if (iz % 4 == 0) yield return 4;
            }
            // 넓은 포장은 판마다 갈래를 정해, 여느 판이 아닌 것은 따로 채운다 (GroundPaint.Yards.cs)
            var paves = kind == Top.Paved ? m_Paves : null;
            bool[] sure = null;
            if (paves != null)
            {
                sure = m_Sure;
                foreach (int k in Survey()) yield return k;
                Gather(m_X0, m_Z0, m_X1, m_Z1);
                for (int iz = az; iz <= bz; iz++)
                    for (int ix = ax; ix <= bx; ix++)
                    {
                        int n = (iz - az) * w + ix - ax; var q = fits[n];
                        paves[n] = Class(ix, iz, l, zone);
                        sure[n] = q.X1 - q.X0 > l.SX * 0.99f && q.Z1 - q.Z0 > l.SZ * 0.99f;
                        if (paves[n] > Pave.Band) fits[n] = default;
                    }
                yield return 4;
                Pave Kind(int ix, int iz) => ix >= ax && ix <= bx && iz >= az && iz <= bz ? paves[(iz - az) * w + ix - ax] : Pave.Slab;
                // 이 칸이 맡은 온전한 판인지: 이웃끼리 걸친 돌을 하나로 그려도 되는 자리
                bool Sound(int ix, int iz) => ix >= ax && ix <= bx && sure[(iz - az) * w + ix - ax] && Mine((ix + 0.5f) * l.SX, (iz + 0.5f) * l.SZ);
                int laid = 0;
                for (int iz = az; iz <= bz; iz++)
                    for (int ix = ax; ix <= bx; ix++)
                    {
                        int n = (iz - az) * w + ix - ax;
                        if (paves[n] <= Pave.Band || !Mine((ix + 0.5f) * l.SX, (iz + 0.5f) * l.SZ)) continue;
                        Seed(ix, iz, 161);
                        PaveTile(paves[n], ix, iz, l, zone, sure[n], Kind, mood, Sound);
                        if (++laid % 12 == 0) yield return 4;
                    }
                foreach (int k in Yards()) yield return k;
            }
            PlanRoad At(int ix, int iz) => ix >= ax && ix <= bx && iz >= az && iz <= bz ? fits[(iz - az) * w + ix - ax] : default;
            bool Fits(int ix, int iz) => At(ix, iz).X1 > At(ix, iz).X0;
            bool Whole(int ix, int iz) { var q = At(ix, iz); return q.X1 - q.X0 > l.SX * 0.99f && q.Z1 - q.Z0 > l.SZ * 0.99f; }
            bool Own(int ix, int iz) => Mine((ix + 0.5f) * l.SX + Shift(iz), (iz + 0.5f) * l.SZ);
            int salt = kind == Top.Slab ? 131 : 151;
            var joint = m_C.Pier * (m_Snow ? 0.62f : 0.5f);
            const float thin = Thin;
            // 줄눈: 잇닿은 것은 한 줄로 합친다
            if (!flags)
            {
                float g = l.Gap * 0.5f;
                for (int iz = az; iz <= bz; iz++)
                {
                    int run = int.MinValue;
                    for (int ix = ax; ix <= bx + 1; ix++)
                    {
                        bool here = ix <= bx && Own(ix, iz) && Fits(ix, iz) && Fits(ix, iz - 1), on = here && Whole(ix, iz) && Whole(ix, iz - 1);
                        if (here && !on)
                        {
                            PlanRoad p = At(ix, iz), q = At(ix, iz - 1);
                            if (p.Z0 - q.Z1 < 0.01f) Rect(Math.Max(p.X0, q.X0), p.Z0 - g, Math.Min(p.X1, q.X1), p.Z0 + g, JointY, joint, thin);
                        }
                        if (on && run == int.MinValue) run = ix;
                        if (run == int.MinValue || on && ix - run < 6) continue;   // 거리에 따라 옅어지는 정도를 꼭짓점에서 셈하므로 길게 잇지 않는다
                        Rect(run * l.SX + Shift(iz), iz * l.SZ - g, ix * l.SX + Shift(iz), iz * l.SZ + g, JointY, joint, thin);
                        run = on ? ix : int.MinValue;
                    }
                }
                yield return 4;
                for (int ix = ax; ix <= bx; ix++)
                {
                    int run = int.MinValue;
                    for (int iz = az; iz <= bz + 1; iz++)
                    {
                        bool here = iz <= bz && Own(ix, iz) && Fits(ix, iz) && Fits(ix - 1, iz), on = here && Whole(ix, iz) && Whole(ix - 1, iz);
                        if (here && !on)
                        {
                            PlanRoad p = At(ix, iz), q = At(ix - 1, iz);
                            if (p.X0 - q.X1 < 0.01f) Rect(p.X0 - g, Math.Max(p.Z0, q.Z0), p.X0 + g, Math.Min(p.Z1, q.Z1), JointY + 0.0004f, joint, thin);
                        }
                        if (bricks) { if (on) Rect(ix * l.SX + Shift(iz) - g, iz * l.SZ + g, ix * l.SX + Shift(iz) + g, (iz + 1) * l.SZ - g, JointY, joint, thin); continue; }
                        if (on && run == int.MinValue) run = iz;
                        if (run == int.MinValue || on && iz - run < 6) continue;   // 거리에 따라 옅어지는 정도를 꼭짓점에서 셈하므로 길게 잇지 않는다
                        Rect(ix * l.SX - g, run * l.SZ, ix * l.SX + g, iz * l.SZ, JointY + 0.0004f, joint, thin);
                        run = on ? iz : int.MinValue;
                    }
                }
                yield return 4;
            }
            int count = 0;
            for (int iz = az; iz <= bz; iz++)
                for (int ix = ax; ix <= bx; ix++)
                {
                    if (!Fits(ix, iz) || !Own(ix, iz)) continue;
                    if (++count % 24 == 0) yield return 4;
                    Seed(ix, iz, salt);
                    var tile = At(ix, iz);
                    float x0 = tile.X0, z0 = tile.Z0, x1 = tile.X1, z1 = tile.Z1, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, g = l.Gap * 0.5f;
                    float broken = Next(), pick = Next();
                    bool edgeBand = l.Kind == Laid.Grid && (ix % 6 == 0 || iz % 6 == 0);
                    var c = (l.Kind == Laid.Grid ? (edgeBand ? l.B : l.A) : pick < 0.55f ? l.A : l.B) * (1f + F(-l.Vary, l.Vary));
                    if (flags)
                    {
                        if (broken > l.Part) { if (C(0.5f)) Sprout(cx, cz, 0.03f, N(3, 7), F(0.08f, 0.2f)); continue; }
                        Flag(ix, iz, l, salt, c, mood, tile, Fits(ix - 1, iz), Fits(ix + 1, iz), Fits(ix, iz - 1), Fits(ix, iz + 1));
                        continue;
                    }
                    if (!Whole(ix, iz))
                    {
                        // 길과 건물에 잘린 판은 빛깔만 준다
                        if (edgeBand || C(l.Part)) Rect(x0 + g, z0 + g, x1 - g, z1 - g, ToneY, c, 1f);
                        if (C(mood.Weed * 0.25f)) Sprout(x0, z0, 0.035f, N(3, 8), F(0.08f, 0.24f));
                        continue;
                    }
                    bool small = l.SX < 1.2f;
                    if (broken < l.Worn * 0.25f && small) { Rect(x0 + g, z0 + g, x1 - g, z1 - g, ToneY, m_Snow ? Tint.Mix(m_C.Dirt, s_Snow, 0.6f) : m_C.Dirt * 0.76f, 0.8f); Sprout(cx, cz, ToneY, N(4, 9), F(0.1f, 0.25f)); Grit(cx, cz, ToneY, N(2, 5), l.SX * 0.3f, 0.06f, m_C.Pier); }
                    else if (broken < l.Worn * 0.5f && l.SX <= 2f && !Painted(cx, cz, l.SX * 0.5f)) Tilted(x0 + g, z0 + g, x1 - g, z1 - g, PatchY, F(0.012f, 0.028f), C(0.5f), c, 1f);
                    else
                    {
                        bool toned = edgeBand || C(l.Part);
                        if (paves != null && broken >= l.Worn && broken <= 1f - l.Stain && Aged(ix, iz, x0 + g, z0 + g, x1 - g, z1 - g, toned ? c : m_C.Pier, zone)) { }
                        else if (toned) Rect(x0 + g, z0 + g, x1 - g, z1 - g, ToneY, c, 1f);
                        if (broken < l.Worn) Shattered(cx, cz, l.SX * 0.5f, c, kind);
                        else if (broken > 1f - l.Stain) Blemish(cx, cz, l.SX, c, kind, zone, mood);
                    }
                    if (C(mood.Weed * (small ? 0.08f : 0.3f))) Sprout(C(0.5f) ? x0 : cx, C(0.5f) ? z0 : cz, 0.035f, N(3, 8), F(0.08f, 0.24f));
                    if (m_Snow && C(0.05f)) Blot(cx, cz, F(0.5f, 1.2f), F(0.3f, 0.6f), F(0f, 3.14f), 9, StainY + 0.0004f, s_Snow * 0.95f, m_C.Pier, 0.5f);
                    float area = l.SX * l.SZ;
                    if (C(mood.Leaf * 0.06f * area)) Leaves(cx, cz, N(3, 10), 0.9f, mood, kind);
                    if (C(mood.Paper * 0.035f * area)) Papers(cx, cz, N(1, 4), 0.9f, kind);
                }
        }

        /// <summary>판 하나가 그 바닥 위에 놓이는 만큼. 가운데가 벗어나면 빈 네모, 가장자리에 걸리면 반듯하게 자른 네모다.</summary>
        PlanRoad Fit(Top k, float x, float z, float sx, float sz)
        {
            float cx = x + sx * 0.5f, cz = z + sz * 0.5f, e = 0.01f;
            if (TopAt(cx, cz) != k) return default;
            if (Lies(k, cx, cz, sx * 0.5f - e, sz * 0.5f - e)) return new PlanRoad(x, z, x + sx, z + sz);
            // 가운데에서 네 쪽으로 어디까지 이어지는지 좁혀 찾는다
            float Reach(float dx, float dz)
            {
                if (TopAt(cx + dx, cz + dz) == k) return 1f;
                float a = 0f, b = 1f;
                for (int i = 0; i < 7; i++) { float m = (a + b) * 0.5f; if (TopAt(cx + dx * m, cz + dz * m) == k) a = m; else b = m; }
                return a;
            }
            float hx = sx * 0.5f - e, hz = sz * 0.5f - e, x0 = Reach(-hx, 0f), x1 = Reach(hx, 0f), z0 = Reach(0f, -hz), z1 = Reach(0f, hz);
            var q = new PlanRoad(x0 >= 1f ? x : cx - hx * x0, z0 >= 1f ? z : cz - hz * z0, x1 >= 1f ? x + sx : cx + hx * x1, z1 >= 1f ? z + sz : cz + hz * z1);
            return q.X1 - q.X0 > 0.12f && q.Z1 - q.Z0 > 0.12f && Lies(k, (q.X0 + q.X1) * 0.5f, (q.Z0 + q.Z1) * 0.5f, (q.X1 - q.X0) * 0.5f - e, (q.Z1 - q.Z0) * 0.5f - e) ? q : default;
        }

        /// <summary>귀퉁이가 들쭉날쭉한 막돌 하나.</summary>
        void Flag(int ix, int iz, Lay l, int salt, Tint c, Mood mood, PlanRoad tile, bool west, bool east, bool south, bool north)
        {
            float cx = 0f, cz = 0f;
            var px = new float[4]; var pz = new float[4];
            for (int k = 0; k < 4; k++)
            {
                int nx = ix + (k == 2 || k == 3 ? 1 : 0), nz = iz + (k == 1 || k == 2 ? 1 : 0);
                px[k] = (nx + (Hash01(nx, nz, salt + 1) - 0.5f) * 0.5f) * l.SX; pz[k] = (nz + (Hash01(nx, nz, salt + 2) - 0.5f) * 0.5f) * l.SZ;
                // 길의 가장자리에 놓인 돌은 바깥쪽을 반듯하게 맞춘다
                if (nx == ix ? !west : !east) px[k] = nx == ix ? tile.X0 : tile.X1;
                if (nz == iz ? !south : !north) pz[k] = nz == iz ? tile.Z0 : tile.Z1;
                cx += px[k] * 0.25f; cz += pz[k] * 0.25f;
            }
            float inset = l.Gap * 0.9f / l.SX;
            // 밑에 깔린 어두운 틈
            Quad(px[0], pz[0], px[1], pz[1], px[2], pz[2], px[3], pz[3], ToneY, m_C.Pier * 0.5f, m_C.Pier * 0.5f, m_C.Pier * 0.5f, m_C.Pier * 0.5f, 0.8f);
            for (int k = 0; k < 4; k++) { px[k] = Mix(px[k], cx, inset); pz[k] = Mix(pz[k], cz, inset); }
            Quad(px[0], pz[0], px[1], pz[1], px[2], pz[2], px[3], pz[3], PatchY, c, c * 1.04f, c, c * 0.95f, 1f);
            if (C(0.05f)) Crack(px[0], pz[0], (float)Math.Atan2(pz[2] - pz[0], px[2] - px[0]), 3, 0.3f, 0.02f, ChipY, c * 0.5f, Top.Other, 0f, 1);
            if (C(mood.Weed * 0.35f)) Sprout(px[1], pz[1], 0.03f, N(3, 7), F(0.07f, 0.2f));
            if (C(mood.Leaf * 0.06f)) Leafy(cx, cz, N(3, 9), 0.7f, mood, PitY);
        }

        /// <summary>가운데에서 사방으로 깨진 판.</summary>
        void Shattered(float x, float z, float half, Tint c, Top on)
        {
            float a = F(0f, 6.28f), ox = F(-0.3f, 0.3f) * half, oz = F(-0.3f, 0.3f) * half;
            int n = N(3, 6);
            for (int k = 0; k < n; k++) Crack(x + ox, z + oz, a + k * 6.28f / n + F(-0.4f, 0.4f), Math.Max(2, (int)(half / 0.3f)), 0.3f, 0.035f, CrackY, c * 0.5f, on, 0.1f, 1);
            if (C(0.5f)) { Spot(x + ox, z + oz, F(0.12f, 0.3f), F(0.1f, 0.24f), a, 7, 0.3f, PitY, c * 0.58f, 1f); Grit(x + ox, z + oz, PitY, N(2, 6), 0.3f, 0.07f, c); }
        }

        /// <summary>넓은 포장의 얼룩: 기름, 녹물, 메운 자리, 바퀴 자국.</summary>
        void Blemish(float x, float z, float size, Tint c, Top on, MapLayout zone, Mood mood)
        {
            // 판마다 색이 달라 가장자리를 스며들게 할 수 없으므로 또렷한 얼룩만 쓴다
            float r = Math.Min(size * 0.4f, F(0.3f, 0.9f)), roll = Next();
            bool works = zone == MapLayout.Factory || zone == MapLayout.Port || zone == MapLayout.Snow;
            if (roll < (works ? 0.45f : 0.2f))
            {
                Spot(x, z, r, r * 0.75f, F(0f, 3.14f), 11, 0.18f, StainY, c * 0.82f, 1f);
                Spot(x, z, r * 0.6f, r * 0.45f, F(0f, 3.14f), 9, 0.2f, PaintY, c * 0.62f, 0.8f);
                for (int n = N(2, 6); n > 0; n--) Spot(x + F(-r, r) * 1.2f, z + F(-r, r) * 1.2f, F(0.03f, 0.08f), F(0.03f, 0.07f), 0f, 6, 0.2f, StainY + 0.0004f, c * 0.55f, 0.6f);
            }
            else if (roll < 0.6f) Spot(x, z, r, r * 0.7f, F(0f, 3.14f), 10, 0.2f, StainY, Tint.Mix(c, works ? new Tint(0.45f, 0.26f, 0.15f) : m_C.Dirt, 0.28f), 1f);
            else if (roll < 0.8f) { float h = Math.Min(size * 0.38f, F(0.4f, 1.1f)); Plate(x, z, h, h * F(0.5f, 0.9f), 0f, StainY, c * (C(0.5f) ? 0.8f : 1.16f), 0.9f); }
            else Crack(x, z, F(0f, 6.28f), N(4, 9), 0.4f, 0.035f, CrackY, c * 0.5f, on, mood.Weed * 0.5f);
        }
    }
}
