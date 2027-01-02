using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 넓은 포장 바닥을 가르는 무늬: 건물 앞의 벽돌 띠와 배수 홈, 문 앞의 타일, 광장의 둥근 무늬, 구역마다 다른 돌, 항만의 쇠판과 기중기 길, 주차 칸.
    /// 판(LayAt 의 눈금) 하나마다 갈래를 하나만 정하고 그 안을 나눠 깔므로 무늬끼리 겹쳐 칠하지 않는다. 칠한 선만 한 겹 위에 얹는다.
    /// </summary>
    public sealed partial class GroundPaint
    {
        /// <summary>판 하나에 깔린 것.</summary>
        public enum Pave { Slab, Band, Apron, Brick, Sett, Checker, Ashlar, Wave, Plate, Fresh, Round }

        /// <summary>칠한 선의 높이: 화물 칸의 선과 바퀴 자국(RaidYards, 0.0475 까지)보다 위, 미끄러진 자국보다 아래.</summary>
        const float YardY = 0.0479f;
        /// <summary>멀어지면 바탕빛으로 옅어지는 가는 선의 표시 (DollcovSurface 의 _GroundThin 이 이 무늬 세기를 알아본다).</summary>
        public const float Thin = 0.012f;
        /// <summary>벽에서 배수 홈이 끝나는 곳, 건물 앞 띠가 적어도 닿는 곳, 탈출 지점에서 칠을 비우는 거리 (m).</summary>
        const float Gutter = 0.45f, Reach = 1.3f;
        public const float ExitClear = 9f;
        const int RingHalf = 3;
        static readonly Tint s_Rust = new Tint(0.45f, 0.28f, 0.17f);

        struct Ring { public float X, Z, Half; public bool Hollow; }
        struct Stall { public float X, Z; public bool AlongX; public int Id; }
        struct Porch { public PlanBuilding Of; public PlanWall Wall; public PlanDoor Door; public PlanRoad At; public bool AlongX; public float Out; }

        readonly List<Ring> m_Rings = new List<Ring>();
        bool m_Surveyed;
        readonly List<Stall> m_Stalls = new List<Stall>();
        readonly Dictionary<long, PlanRoad> m_Tracks = new Dictionary<long, PlanRoad>();
        readonly List<PlanBuilding> m_By = new List<PlanBuilding>();
        readonly List<Ring> m_RingsBy = new List<Ring>();
        readonly List<Porch> m_Porches = new List<Porch>();
        /// <summary>배수 홈과 문 앞. By 는 지금 까는 판에 걸린 것만.</summary>
        readonly List<PlanRoad> m_Holes = new List<PlanRoad>(), m_HolesBy = new List<PlanRoad>();

        static int Div(int a, int b) => a >= 0 ? a / b : -((b - 1 - a) / b);
        static bool Works(MapLayout z) => z == MapLayout.Port || z == MapLayout.Factory;
        static bool Wild(MapLayout z) => z == MapLayout.Woods || z == MapLayout.Marsh;

        bool NearExit(float x, float z, float r)
        {
            foreach (var e in m_Plan.Exits) if ((e.At.X - x) * (e.At.X - x) + (e.At.Z - z) * (e.At.Z - z) < (ExitClear + r) * (ExitClear + r)) return true;
            return false;
        }
        bool Marked(float x0, float z0, float x1, float z1)
        {
            foreach (var q in m_Plan.Marks) if (q.X0 < x1 && q.X1 > x0 && q.Z0 < z1 && q.Z1 > z0) return true;
            return false;
        }
        /// <summary>네모 안이 온통 넓은 포장이고 건물에서 떨어져 있는지.</summary>
        bool Clear(float x, float z, float hx, float hz, float pad)
        {
            if (TopAt(x, z) != Top.Paved) return false;
            for (int i = -2; i <= 2; i++)
                for (int k = -2; k <= 2; k++)
                {
                    float px = x + hx * i * 0.495f, pz = z + hz * k * 0.495f;
                    if (TopAt(px, pz) != Top.Paved || m_Plan.Indoors(px, pz, pad)) return false;
                }
            return true;
        }

        /// <summary>둥근 무늬와 주차 칸과 기중기 길의 자리를 지도 전체에서 한 번 정한다.</summary>
        IEnumerable<int> Survey()
        {
            if (m_Surveyed) yield break;
            // 도중에 그만둔 것이 있으면 처음부터 다시 한다
            m_Rings.Clear(); m_Stalls.Clear(); m_Tracks.Clear();
            void Add(int ix, int iz, float s, bool hollow)
            {
                float h = (RingHalf + 0.5f) * s, x = (ix + 0.5f) * s, z = (iz + 0.5f) * s;
                foreach (var o in m_Rings) if (Math.Abs(o.X - x) < o.Half + h && Math.Abs(o.Z - z) < o.Half + h) return;
                if (NearExit(x, z, h) || Marked(x - h, z - h, x + h, z + h) || !Clear(x, z, h, h, 1.4f)) return;
                m_Rings.Add(new Ring { X = x, Z = z, Half = h, Hollow = hollow });
            }
            foreach (var i in m_Plan.Items)
            {
                if (i.Kind == PlanProp.Fountain || i.Kind == PlanProp.Statue || i.Kind == PlanProp.Obelisk || i.Kind == PlanProp.Carousel) { if (m_Plan.OnPaved(i.X, i.Z, 0f) && SizeAt(i.X, i.Z) == 1.5f) Add(Floor(i.X / 1.5f), Floor(i.Z / 1.5f), 1.5f, true); }
                else if (i.Kind == PlanProp.CraneLeg && m_Plan.OnPaved(i.X, i.Z, 0f) && !m_Plan.Indoors(i.X, i.Z, 0f)) Rail(i.X, i.Z);
            }
            yield return 4;
            int n = Floor(m_Plan.Half / 18f) + 1;
            for (int a = -n; a <= n; a++)
            {
                if ((a & 3) == 0) yield return 4;
                for (int b = -n; b <= n; b++)
                {
                    float x = a * 18f + 0.75f, z = b * 18f + 0.75f;
                    if (Math.Abs(x) > m_Plan.Half || Math.Abs(z) > m_Plan.Half || !m_Plan.OnPaved(x, z, 0f) || SizeAt(x, z) != 1.5f) continue;
                    var zone = Zone(x, z);
                    if (Hash01(a, b, 311) < (zone == MapLayout.Downtown ? 0.42f : zone == MapLayout.Resort ? 0.3f : zone == MapLayout.Hospital ? 0.3f : 0.1f)) Add(a * 12, b * 12, 1.5f, false);
                }
            }
            n = Floor(m_Plan.Half / 27f) + 1;
            for (int a = -n; a <= n; a++)
            {
                if ((a & 3) == 0) yield return 4;
                for (int b = -n; b <= n; b++)
                {
                    float x = a * 27f + 6f, z = b * 27f + 6f;
                    if (Math.Abs(x) > m_Plan.Half || Math.Abs(z) > m_Plan.Half) continue;
                    var zone = Zone(x, z);
                    float p = zone == MapLayout.Port ? 0.6f : zone == MapLayout.Factory || zone == MapLayout.Hospital ? 0.7f : Wild(zone) || m_Snow ? 0.25f : 0.5f;
                    if (Hash01(a, b, 321) >= p) continue;
                    for (int t = 0; t < 4; t++)
                    {
                        float px = x + (Floor(Hash01(a, b, 322 + t) * 5f) - 2) * 3f, pz = z + (Floor(Hash01(a, b, 332 + t) * 5f) - 2) * 3f;
                        bool along = (t & 1) == 0;
                        float hx = along ? 7.2f : 3.4f, hz = along ? 3.4f : 7.2f;
                        if (TopAt(px, pz) != Top.Paved || NearExit(px, pz, 7f) || Marked(px - hx, pz - hz, px + hx, pz + hz) || !Clear(px, pz, hx, hz, 1.2f)) continue;
                        bool shut = false; int full = 0;
                        foreach (var o in m_Rings) if (Math.Abs(o.X - px) < o.Half + hx && Math.Abs(o.Z - pz) < o.Half + hz) { shut = true; break; }
                        for (int k = -2; k <= 2 && !shut; k++) for (int j = -1; j <= 1; j++) if (m_Plan.HitsItem(px + (along ? k * 2.7f : j * 1.6f), pz + (along ? j * 1.6f : k * 2.7f), 0.3f)) full++;
                        if (shut || full > 3) continue;
                        m_Stalls.Add(new Stall { X = px, Z = pz, AlongX = along, Id = (a + 50) * 100 + b + 50 });
                        break;
                    }
                }
            }
            m_Surveyed = true;
        }

        /// <summary>그 자리 판의 크기 (칸의 가운데로 구역을 정하므로 Draw 와 같은 칸으로 본다).</summary>
        float SizeAt(float x, float z) => LayAt(Top.Paved, CellZone(x, z)).SX;
        MapLayout CellZone(float x, float z) => Zone((float)Math.Round(x / 50f) * 50f, (float)Math.Round(z / 50f) * 50f);

        /// <summary>기중기 다리 밑의 길: 다리에서 양옆으로 포장이 끊길 때까지. 나란한 기중기의 길은 하나로 잇는다.</summary>
        void Rail(float x, float z)
        {
            float a = x, b = x;
            while (a > x - 34f && TopAt(a - 1f, z) == Top.Paved && !m_Plan.Indoors(a - 1f, z, 0.6f)) a -= 1f;
            while (b < x + 34f && TopAt(b + 1f, z) == Top.Paved && !m_Plan.Indoors(b + 1f, z, 0.6f)) b += 1f;
            // 한 줄에 여러 도막이 있을 수 있으므로 겹치는 것만 합친다
            int line = (int)Math.Round(z * 4f);
            for (int k = 0; ; k++)
            {
                long key = Key(line, k);
                if (!m_Tracks.TryGetValue(key, out var o)) { m_Tracks[key] = new PlanRoad(a, z, b, z); return; }
                if (o.X0 <= b + 0.5f && o.X1 >= a - 0.5f) { m_Tracks[key] = new PlanRoad(Math.Min(a, o.X0), z, Math.Max(b, o.X1), z); return; }
            }
        }

        /// <summary>이 칸 둘레의 건물, 문 앞, 둥근 무늬를 모은다.</summary>
        void Gather(float x0, float z0, float x1, float z1)
        {
            foreach (int _ in Survey()) { }
            m_By.Clear(); m_RingsBy.Clear(); m_Porches.Clear(); m_Holes.Clear();
            const float pad = 9f;
            foreach (var r in m_Rings) if (r.X + r.Half > x0 - pad && r.X - r.Half < x1 + pad && r.Z + r.Half > z0 - pad && r.Z - r.Half < z1 + pad) m_RingsBy.Add(r);
            foreach (var b in m_Plan.Buildings)
            {
                if (b.X0 > x1 + pad || b.X1 < x0 - pad || b.Z0 > z1 + pad || b.Z1 < z0 - pad) continue;
                m_By.Add(b);
                m_Holes.Add(new PlanRoad(b.X0 - Gutter, b.Z0 - Gutter, b.X1 + Gutter, b.Z1 + Gutter));
            }
            foreach (var b in m_By)
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    float o = w.AlongX ? (w.Line < (b.Z0 + b.Z1) * 0.5f ? -1f : 1f) : (w.Line < (b.X0 + b.X1) * 0.5f ? -1f : 1f), u0 = w.Line + o * 0.17f, u1 = w.Line + o * Reach;
                    foreach (var d in w.Doors)
                    {
                        float h = d.Width * 0.5f + 0.35f, lo = Math.Min(u0, u1), hi = Math.Max(u0, u1);
                        var q = w.AlongX ? new PlanRoad(d.At - h, lo, d.At + h, hi) : new PlanRoad(lo, d.At - h, hi, d.At + h);
                        if (!Lies(Top.Paved, (q.X0 + q.X1) * 0.5f, (q.Z0 + q.Z1) * 0.5f, (q.X1 - q.X0) * 0.5f, (q.Z1 - q.Z0) * 0.5f) || !Free(b, q.X0, q.Z0, q.X1, q.Z1)) continue;
                        m_Porches.Add(new Porch { Of = b, Wall = w, Door = d, At = q, AlongX = w.AlongX, Out = o });
                        m_Holes.Add(q);
                    }
                }
        }

        /// <summary>네모가 다른 건물의 배수 홈이나 문 앞에 걸리지 않는지.</summary>
        bool Free(PlanBuilding self, float x0, float z0, float x1, float z1)
        {
            foreach (var b in m_By) if (b != self && x0 < b.X1 + Gutter && x1 > b.X0 - Gutter && z0 < b.Z1 + Gutter && z1 > b.Z0 - Gutter) return false;
            foreach (var d in m_Porches) if (x0 < d.At.X1 && x1 > d.At.X0 && z0 < d.At.Z1 && z1 > d.At.Z0) return false;
            return true;
        }

        /// <summary>판 하나의 갈래.</summary>
        Pave Class(int ix, int iz, Lay l, MapLayout zone)
        {
            float x0 = ix * l.SX, z0 = iz * l.SZ, x1 = x0 + l.SX, z1 = z0 + l.SZ, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            foreach (var r in m_RingsBy) if (Math.Abs(cx - r.X) < r.Half && Math.Abs(cz - r.Z) < r.Half) return Pave.Round;
            foreach (var b in m_By) if (x0 < b.X1 + Reach && x1 > b.X0 - Reach && z0 < b.Z1 + Reach && z1 > b.Z0 - Reach) return Pave.Apron;
            bool grid = l.Kind == Laid.Grid;
            if (grid && (ix % 6 == 0 || iz % 6 == 0)) return Pave.Band;
            int m = l.SX > 2f ? 4 : 6, bx = Div(ix, m), bz = Div(iz, m);
            // 네 덩이마다(36~48m) 어울리는 두 가지를 정하고, 그 안에서 한 칸 걸러 깐다
            int dx = Div(bx, 4), dz = Div(bz, 4);
            float theme = Hash01(dx, dz, 301), h = Hash01(bx, bz, 302);
            if (grid ? ((bx + bz) & 1) != 0 : h > (l.SX > 2f ? 0.34f : 0.4f)) return Pave.Slab;
            bool second = Hash01(bx, bz, 303) < 0.3f;
            switch (zone)
            {
                case MapLayout.Downtown: return theme < 0.28f ? (second ? Pave.Sett : Pave.Brick) : theme < 0.5f ? (second ? Pave.Brick : Pave.Checker) : theme < 0.76f ? (second ? Pave.Checker : Pave.Ashlar) : second ? Pave.Ashlar : Pave.Sett;
                case MapLayout.Resort: return theme < 0.55f ? (second ? Pave.Ashlar : Pave.Wave) : second ? Pave.Wave : Pave.Ashlar;
                case MapLayout.Port: return second ? Pave.Sett : theme < 0.6f ? Pave.Plate : Pave.Fresh;
                case MapLayout.Factory: return second ? Pave.Plate : theme < 0.5f ? Pave.Brick : Pave.Fresh;
                case MapLayout.Hospital: return theme < 0.6f ? Pave.Checker : Pave.Brick;
                case MapLayout.Residential: return theme < 0.6f ? Pave.Brick : Pave.Sett;
                case MapLayout.Snow: return second ? Pave.Plate : Pave.Fresh;
                default: return Pave.Ashlar;
            }
        }

        /// <summary>그 자리의 포장 갈래 (넓은 포장이 아니면 거짓). 검사에서 한 화면의 갈래를 센다.</summary>
        public bool PaveAt(float x, float z, out Pave p)
        {
            p = Pave.Slab;
            if (TopAt(x, z) != Top.Paved) return false;
            Gather(x, z, x, z);
            var zone = CellZone(x, z); var l = LayAt(Top.Paved, zone);
            p = Class(Floor(x / l.SX), Floor(z / l.SZ), l, zone);
            return true;
        }

        // ── 빛깔 ───────────────────────────────

        /// <summary>갈래와 구역마다의 두 빛깔. 모두 바탕(Pier)에 가깝게 눌러 적과 상자보다 눈에 띄지 않는다.</summary>
        void Hues(Pave k, MapLayout zone, out Tint a, out Tint b, out float vary)
        {
            var p = m_C.Pier; vary = 0.07f;
            Tint M(float r, float g, float bl, float t) => Tint.Mix(p, new Tint(r, g, bl), m_Snow ? t * 0.4f : t);
            switch (k)
            {
                case Pave.Brick: case Pave.Apron when zone == MapLayout.Downtown || zone == MapLayout.Residential || zone == MapLayout.Factory || zone == MapLayout.Hospital:
                    if (zone == MapLayout.Residential) { a = M(0.6f, 0.44f, 0.34f, 0.5f); b = M(0.56f, 0.48f, 0.38f, 0.5f) * 0.92f; }
                    else if (zone == MapLayout.Factory) { a = M(0.42f, 0.32f, 0.27f, 0.45f); b = M(0.36f, 0.33f, 0.31f, 0.45f); }
                    else if (zone == MapLayout.Hospital) { a = M(0.46f, 0.52f, 0.45f, 0.4f); b = p * 0.86f; }
                    else { a = M(0.54f, 0.4f, 0.34f, 0.42f); b = M(0.44f, 0.37f, 0.34f, 0.42f); }
                    vary = 0.08f; break;
                case Pave.Apron: case Pave.Sett:
                    if (zone == MapLayout.Resort) { a = new Tint(0.6f, 0.54f, 0.44f); b = new Tint(0.52f, 0.49f, 0.43f); }
                    else if (Wild(zone)) { a = Tint.Mix(p, s_Moss, 0.25f); b = p * 0.84f; }
                    else { a = p * 0.95f; b = p * 0.8f; }
                    vary = 0.09f; break;
                case Pave.Checker: a = p * 1.05f; b = zone == MapLayout.Hospital ? M(0.38f, 0.47f, 0.42f, 0.5f) : p * 0.89f; vary = 0.04f; break;
                case Pave.Ashlar:
                    if (Wild(zone)) { a = p * 1.02f; b = Tint.Mix(p, s_Moss, 0.32f); }
                    else if (zone == MapLayout.Resort) { a = new Tint(0.65f, 0.59f, 0.49f); b = new Tint(0.55f, 0.53f, 0.48f); }
                    else { a = M(0.6f, 0.55f, 0.46f, 0.4f); b = p * 0.9f; }
                    vary = 0.08f; break;
                case Pave.Wave: a = new Tint(0.66f, 0.61f, 0.52f); b = Tint.Mix(p, new Tint(0.44f, 0.5f, 0.52f), 0.5f); vary = 0.03f; break;
                case Pave.Plate: a = Tint.Mix(p, s_Iron, 0.4f); b = Tint.Mix(a, s_Rust, 0.2f); vary = 0.05f; break;
                case Pave.Fresh: a = p * 1.13f; b = p * 1.08f; vary = 0.02f; break;
                default: a = p * 1.04f; b = p * 0.86f; break;
            }
        }

        // ── 돌 ───────────────────────────────

        /// <summary>돌 하나: 배수 홈과 문 앞에서 자르고, 걸리는 것이 있을지 모르는 자리(sure 가 거짓)면 바닥을 다시 본다.</summary>
        void Stone(float x0, float z0, float x1, float z1, Tint c, bool sure, bool holes = true)
        {
            if (!sure && holes)
                foreach (var h in m_HolesBy)
                {
                    if (x0 >= h.X1 || x1 <= h.X0 || z0 >= h.Z1 || z1 <= h.Z0) continue;
                    float w = x1 - h.X0, e = h.X1 - x0, s = z1 - h.Z0, n = h.Z1 - z0, least = Math.Min(Math.Min(w, e), Math.Min(s, n));
                    if (least == w) x1 = h.X0; else if (least == e) x0 = h.X1; else if (least == s) z1 = h.Z0; else z0 = h.Z1;
                    if (x1 - x0 < 0.03f || z1 - z0 < 0.03f) return;
                }
            if (!sure && !Lies(Top.Paved, (x0 + x1) * 0.5f, (z0 + z1) * 0.5f, (x1 - x0) * 0.49f, (z1 - z0) * 0.49f)) return;
            Rect(x0, z0, x1, z1, ToneY, c, 1f);
        }

        enum Bond { Running, Checker, Ashlar }

        /// <summary>
        /// 네모 안에 줄지어 까는 돌. 번호가 지도 전체에서 이어지므로 이웃한 판과 무늬가 맞는다.
        /// 줄눈은 긋지 않고 돌의 빛깔 차이로만 보인다 (먼 데서 가는 선이 번쩍이지 않게).
        /// </summary>
        void Courses(float x0, float z0, float x1, float z1, float row, float len, Bond bond, Tint a, Tint b, float vary, int salt, bool sure, bool holes = true, bool west = false, bool east = false)
        {
            const float g = 0.006f;
            for (int r = Floor(z0 / row + 0.001f); r * row < z1 - 0.02f; r++)
            {
                float za = Math.Max(z0, r * row + g), zb = Math.Min(z1, (r + 1) * row - g);
                if (zb - za < 0.03f) continue;
                float off = bond == Bond.Ashlar ? Hash01(r, 3, salt) * len : bond == Bond.Running && (r & 1) != 0 ? len * 0.5f : 0f;
                for (int k = Floor((x0 - off) / len); k * len + off < x1 - (east ? 0f : 0.02f); k++)
                {
                    float s0 = k * len + off, s1 = s0 + len, cut = bond == Bond.Ashlar ? s0 + len * (0.36f + 0.28f * Hash01(k, r, salt + 1)) : s1;
                    for (int part = 0; part < (bond == Bond.Ashlar ? 2 : 1); part++)
                    {
                        float q0 = part == 0 ? s0 : cut, q1 = part == 0 ? cut : s1;
                        // 이웃한 판에 걸친 돌은 서쪽 판이 통째로 그린다 (반쪽 둘과 똑같아 보인다)
                        if (west && q0 + g < x0 - 0.001f) continue;
                        float xa = Math.Max(x0, q0 + g), xb = east && q0 + g < x1 - 0.001f ? q1 - g : Math.Min(x1, q1 - g);
                        if (xb - xa < 0.03f) continue;
                        float h = Hash01(k * 2 + part, r, salt + 2);
                        var c = (bond == Bond.Checker ? (((k + r) & 1) == 0 ? a : b) : h < 0.55f ? a : b) * (1f + (Hash01(k * 2 + part, r, salt + 3) - 0.5f) * 2f * vary);
                        // 빠진 돌은 흙이나 이끼로 메워졌다
                        if (h > 0.985f && row < 1f) c = Tint.Mix(c, m_Snow ? s_Snow : m_C.Dirt * 0.8f, 0.55f);
                        Stone(xa, za, xb, zb, c, sure, holes);
                    }
                }
            }
        }

        /// <summary>갈래가 정해진 판 하나를 채운다. 이웃이 다른 갈래인 쪽에는 테두리 돌을 둔다.</summary>
        void PaveTile(Pave k, int ix, int iz, Lay l, MapLayout zone, bool sure, Func<int, int, Pave> at, Mood mood, Func<int, int, bool> sound)
        {
            if (k == Pave.Round) return;   // 둥근 무늬는 통째로 그린다
            float x0 = ix * l.SX, z0 = iz * l.SZ, x1 = x0 + l.SX, z1 = z0 + l.SZ, mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
            // 배수 홈이나 문 앞에 걸친 판은 돌마다 다시 자른다
            m_HolesBy.Clear();
            foreach (var h in m_Holes) if (x0 < h.X1 && x1 > h.X0 && z0 < h.Z1 && z1 > h.Z0) { sure = false; m_HolesBy.Add(h); }
            Hues(k, zone, out var a, out var b, out float vary);
            if (k == Pave.Apron || l.Kind != Laid.Grid)
            {
                const float w = 0.2f;
                var stone = m_C.Pier * (m_Snow ? 1.04f : 1.1f);
                bool Edge(int nx, int nz, float dx, float dz) => at(nx, nz) != k && (sure || TopAt(mx + dx * (l.SX * 0.5f - 0.1f), mz + dz * (l.SZ * 0.5f - 0.1f)) == Top.Paved) && TopAt(mx + dx * (l.SX * 0.5f + 0.15f), mz + dz * (l.SZ * 0.5f + 0.15f)) == Top.Paved;
                Tint Tone(int s) => stone * (0.96f + 0.08f * Hash01(ix * 4 + s, iz, 341));
                float s0 = z0, s1 = z1;
                if (Edge(ix, iz - 1, 0f, -1f)) { Stone(x0 + 0.006f, z0 + 0.01f, x1 - 0.006f, z0 + w, Tone(0), sure); s0 = z0 + w + 0.006f; }
                if (Edge(ix, iz + 1, 0f, 1f)) { Stone(x0 + 0.006f, z1 - w, x1 - 0.006f, z1 - 0.01f, Tone(1), sure); s1 = z1 - w - 0.006f; }
                if (Edge(ix - 1, iz, -1f, 0f)) { Stone(x0 + 0.01f, s0, x0 + w, s1, Tone(2), sure); x0 += w + 0.006f; }
                if (Edge(ix + 1, iz, 1f, 0f)) { Stone(x1 - w, s0, x1 - 0.01f, s1, Tone(3), sure); x1 -= w + 0.006f; }
                z0 = s0; z1 = s1;
            }
            bool Free(float px0) { foreach (var h in m_Holes) if (px0 < h.X1 && px0 + l.SX > h.X0 && z0 < h.Z1 && z1 > h.Z0) return false; return true; }
            bool Runs(int nx) => sure && l.Kind == Laid.Grid && at(nx, iz) == k && sound(ix, iz) && sound(nx, iz) && Free(nx * l.SX);
            bool west = k != Pave.Apron && Runs(ix - 1), east = k != Pave.Apron && Runs(ix + 1);
            switch (k)
            {
                case Pave.Brick: Courses(x0, z0, x1, z1, 0.3f, 0.75f, Bond.Running, a, b, vary, 351, sure, true, west, east); break;
                case Pave.Apron:
                    if (zone == MapLayout.Resort || Wild(zone)) Courses(x0, z0, x1, z1, 0.5f, 1.2f, Bond.Ashlar, a, b, vary, 352, sure);
                    else if (l.SX > 2f) Courses(x0, z0, x1, z1, 0.5f, 0.75f, Bond.Running, a, b, vary, 352, sure);
                    else Courses(x0, z0, x1, z1, 0.3f, 0.75f, Bond.Running, a, b, vary, 352, sure);
                    break;
                case Pave.Sett: Courses(x0, z0, x1, z1, 0.5f, 0.5f, Bond.Running, a, b, vary, 353, sure, true, west, east); break;
                case Pave.Checker: Courses(x0, z0, x1, z1, 0.75f, 0.75f, Bond.Checker, a, b, vary, 354, sure); break;
                case Pave.Ashlar: Courses(x0, z0, x1, z1, 0.5f, 1.5f, Bond.Ashlar, a, b, vary, 355, sure, true, west, east); break;
                case Pave.Fresh: Courses(x0, z0, x1, z1, l.SZ, l.SX, Bond.Checker, a, b, vary, 356, sure); break;
                case Pave.Wave: if (sure) Ripples(x0, z0, x1, z1, a, b); else Courses(x0, z0, x1, z1, 0.5f, 1.5f, Bond.Ashlar, a, a * 0.94f, vary, 357, false); break;
                case Pave.Plate: if (sure) Plates(ix, iz, x0, z0, x1, z1, a, b, vary); else Courses(x0, z0, x1, z1, 0.5f, 0.5f, Bond.Running, m_C.Pier * 0.95f, m_C.Pier * 0.84f, 0.07f, 353, false); break;
            }
            if (k != Pave.Plate && C(mood.Weed * 0.2f) && TopAt(mx, mz) == Top.Paved && !m_Plan.Indoors(mx, mz, 0.5f)) Sprout(mx, mz, 0.035f, N(3, 7), F(0.07f, 0.2f));
        }

        /// <summary>물결: 두 빛깔의 띠가 나란히 굽이친다 (3m 마다 한 굽이).</summary>
        void Ripples(float x0, float z0, float x1, float z1, Tint a, Tint b)
        {
            const float band = 0.5f, step = 0.375f;
            float Sway(float x) => 0.2f * Sin(x * 2.0944f);
            for (float x = x0; x < x1 - 0.01f; )
            {
                float e = Math.Min(x1, (Floor(x / step + 0.01f) + 1) * step), ya = Sway(x), yb = Sway(e);
                for (int r = Floor((z0 - 0.2f) / band); r * band < z1 + 0.2f; r++)
                {
                    float lo = r * band, hi = lo + band;
                    float p0 = Math.Min(z1, Math.Max(z0, lo + ya)), p1 = Math.Min(z1, Math.Max(z0, hi + ya)), q0 = Math.Min(z1, Math.Max(z0, lo + yb)), q1 = Math.Min(z1, Math.Max(z0, hi + yb));
                    if (p1 - p0 < 0.002f && q1 - q0 < 0.002f) continue;
                    var c = ((r & 1) == 0 ? a : b) * (0.97f + 0.06f * Hash01(r, Floor(x / 1.5f + 0.01f), 361));
                    Quad(x, p0, x, p1, e, q1, e, q0, ToneY, c, c, c, c, 1f);
                }
                x = e;
            }
        }

        /// <summary>바닥에 묻은 쇠판 두 장과 나사 머리. 가장자리부터 녹이 슨다.</summary>
        void Plates(int ix, int iz, float x0, float z0, float x1, float z1, Tint a, Tint b, float vary)
        {
            bool wide = ((ix + iz) & 1) == 0;
            for (int n = 0; n < 2; n++)
            {
                float u0 = wide ? x0 : n == 0 ? x0 : (x0 + x1) * 0.5f, u1 = wide ? x1 : n == 0 ? (x0 + x1) * 0.5f : x1, v0 = !wide ? z0 : n == 0 ? z0 : (z0 + z1) * 0.5f, v1 = !wide ? z1 : n == 0 ? (z0 + z1) * 0.5f : z1;
                u0 += 0.015f; v0 += 0.015f; u1 -= 0.015f; v1 -= 0.015f;
                Tint Corner(int k) => Tint.Mix(a, b, Hash01(ix * 2 + n, iz * 4 + k, 371)) * (1f + F(-vary, vary));
                Quad(u0, v0, u0, v1, u1, v1, u1, v0, ToneY, Corner(0), Corner(1), Corner(2), Corner(3), 0.75f);
                foreach (float u in new[] { u0 + 0.12f, u1 - 0.12f }) foreach (float v in new[] { v0 + 0.12f, v1 - 0.12f }) Rect(u - 0.04f, v - 0.04f, u + 0.04f, v + 0.04f, PatchY, a * 0.72f, Thin);
            }
        }

        /// <summary>광장의 둥근 무늬: 고리마다 빛깔이 엇갈리고 바깥은 네모에 맞춘다.</summary>
        void Rounds(Ring r)
        {
            var zone = Zone(r.X, r.Z);
            Hues(zone == MapLayout.Resort ? Pave.Ashlar : zone == MapLayout.Residential ? Pave.Brick : Pave.Checker, zone, out var a, out var b, out _);
            if (zone == MapLayout.Downtown) b = Tint.Mix(m_C.Pier * 0.86f, new Tint(0.54f, 0.4f, 0.34f), 0.3f);
            const int sides = 32; const float wide = 0.75f;
            int rings = (int)(r.Half / wide + 0.01f);
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < sides; i++)
                {
                    float t0 = i * 6.2832f / sides, t1 = (i + 1) * 6.2832f / sides, r0 = j * wide, r1 = j + 1 == rings ? r.Half : r0 + wide;
                    // 안쪽은 살을 이룬 두 빛깔, 바깥은 고른 고리
                    bool odd = j == rings - 1 || j == 1 || (j > 1 && j < rings - 2 && (i / 2 + (r.Hollow ? j : 0)) % 2 == 0);
                    var c = (odd ? b : a) * (0.96f + 0.08f * Hash01(Floor(r.X) + j * 64 + i, Floor(r.Z), 381));
                    float ca = Cos(t0), sa = Sin(t0), cb = Cos(t1), sb = Sin(t1);
                    Quad(r.X + ca * r0, r.Z + sa * r0, r.X + ca * r1, r.Z + sa * r1, r.X + cb * r1, r.Z + sb * r1, r.X + cb * r0, r.Z + sb * r0, ToneY, c, c, c, c, 1f);
                }
            var rest = m_C.Pier * 0.95f;
            for (int i = 0; i < sides; i++)
            {
                float t0 = i * 6.2832f / sides, t1 = (i + 1) * 6.2832f / sides, ca = Cos(t0), sa = Sin(t0), cb = Cos(t1), sb = Sin(t1);
                float la = r.Half / Math.Max(Math.Abs(ca), Math.Abs(sa)), lb = r.Half / Math.Max(Math.Abs(cb), Math.Abs(sb));
                Quad(r.X + ca * r.Half, r.Z + sa * r.Half, r.X + ca * la, r.Z + sa * la, r.X + cb * lb, r.Z + sb * lb, r.X + cb * r.Half, r.Z + sb * r.Half, ToneY, rest, rest, rest, rest, 1f);
            }
        }

        // ── 건물 둘레 ───────────────────────────────

        /// <summary>벽을 따라 도는 배수 홈. 돌보는 집과 숲의 건물은 홈 대신 자갈을 채웠다.</summary>
        void Gutters(PlanBuilding b)
        {
            var zone = Zone((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f);
            bool gravel = Hash01(Floor(b.X0), Floor(b.Z0), 391) < (zone == MapLayout.Resort || zone == MapLayout.Residential || Wild(zone) ? 0.6f : Works(zone) || m_Snow ? 0f : 0.2f);
            var p = m_C.Pier; var bed = Tint.Mix(p, s_Grit, 0.5f) * 0.84f;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2; float o = (side & 1) == 0 ? -1f : 1f;
                float line = alongX ? (o < 0f ? b.Z0 : b.Z1) : (o < 0f ? b.X0 : b.X1), s0 = alongX ? b.X0 : b.Z0, s1 = alongX ? b.X1 : b.Z1;
                float X(float s, float u) => alongX ? s : line + o * u;
                float Z(float s, float u) => alongX ? line + o * u : s;
                void Strip(float a, float e, float u0, float u1, Tint c, float tex) => Rect(Math.Min(X(a, u0), X(e, u1)), Math.Min(Z(a, u0), Z(e, u1)), Math.Max(X(a, u0), X(e, u1)), Math.Max(Z(a, u0), Z(e, u1)), ToneY, c, tex);
                for (float c0 = s0; c0 < s1 - 0.2f; c0 += 6f)
                {
                    float c1 = Math.Min(s1, c0 + 6f), run = float.NaN;
                    if (!Mine(X((c0 + c1) * 0.5f, 0.3f), Z((c0 + c1) * 0.5f, 0.3f))) continue;
                    int parts = Math.Max(1, (int)Math.Round((c1 - c0) / 0.75f));
                    for (int n = 0; n <= parts; n++)
                    {
                        float a = c0 + (c1 - c0) * n / parts, e = c0 + (c1 - c0) * (n + 1) / parts;
                        bool open = n < parts && TopAt(X(a + 0.05f, 0.4f), Z(a + 0.05f, 0.4f)) == Top.Paved && TopAt(X(e - 0.05f, 0.4f), Z(e - 0.05f, 0.4f)) == Top.Paved;
                        if (open) foreach (var d in m_Porches) if (d.Of == b && d.AlongX == alongX && d.Out == o && (alongX ? a < d.At.X1 && e > d.At.X0 : a < d.At.Z1 && e > d.At.Z0)) { open = false; break; }
                        // 바짝 붙은 두 건물 사이와 이웃 건물의 문 앞에는 홈을 내지 않는다
                        if (open) open = Free(b, Math.Min(X(a, 0.1f), X(e, Gutter)), Math.Min(Z(a, 0.1f), Z(e, Gutter)), Math.Max(X(a, 0.1f), X(e, Gutter)), Math.Max(Z(a, 0.1f), Z(e, Gutter)));
                        if (open && float.IsNaN(run)) run = a;
                        if (open || float.IsNaN(run)) continue;
                        if (gravel)
                        {
                            Strip(run, a, 0.17f, Gutter - 0.01f, bed, 1f);
                            for (float s = run + 0.1f; s < a; s += F(0.35f, 0.7f)) { float u = F(0.24f, 0.4f); Pebble(X(s, u), Z(s, u), ToneY, F(0.05f, 0.09f), s_Grit * F(0.8f, 1.1f)); }
                        }
                        else
                        {
                            Strip(run, a, 0.17f, 0.235f, p * 1.05f, 0.8f);
                            Strip(run, a, 0.235f, 0.35f, p * 0.6f, 0.4f);
                            Strip(run, a, 0.35f, Gutter - 0.01f, p * 1.05f, 0.8f);
                        }
                        run = float.NaN;
                    }
                }
            }
        }

        static bool Shop(PlanLook k) => k == PlanLook.Shop || k == PlanLook.Hotel || k == PlanLook.Office || k == PlanLook.Glass;

        /// <summary>문 앞: 가게는 색 타일과 깔개 자국, 공장과 창고는 빗금과 짐 내리는 칸, 나머지는 디딤돌.</summary>
        void Doorway(Porch d)
        {
            var q = d.At; var p = m_C.Pier;
            float cx = (q.X0 + q.X1) * 0.5f, cz = (q.Z0 + q.Z1) * 0.5f;
            if (!Mine(cx, cz)) return;
            var zone = Zone(cx, cz);
            int id = Floor(d.Of.X0) * 31 + Floor(d.Of.Z0);
            Seed(id, Floor(d.Door.At), 401);
            bool works = d.Of.Look == PlanLook.Metal || d.Of.Look == PlanLook.Factory || Works(zone) && !Shop(d.Of.Look);
            bool shop = !works && (Shop(d.Of.Look) || zone == MapLayout.Downtown || d.Of.Look == PlanLook.Brick && zone != MapLayout.Residential);
            if (shop)
            {
                // 가게마다 다른 바랜 타일. 가운데는 오래 깔렸던 깔개 밑이라 때가 덜 탔다
                float h = Hash01(id, 7, 402);
                var hue = h < 0.3f ? new Tint(0.34f, 0.44f, 0.5f) : h < 0.55f ? new Tint(0.55f, 0.38f, 0.33f) : h < 0.8f ? new Tint(0.58f, 0.5f, 0.35f) : new Tint(0.4f, 0.36f, 0.44f);
                Tint a = p * 1.06f, b = Tint.Mix(p, hue, 0.5f);
                float hx = d.AlongX ? Math.Min(0.75f, d.Door.Width * 0.36f) : 0.32f, hz = d.AlongX ? 0.32f : Math.Min(0.75f, d.Door.Width * 0.36f);
                Courses(q.X0, q.Z0, q.X1, cz - hz, 0.3f, 0.3f, Bond.Checker, a, b, 0.05f, 403, true, false);
                Courses(q.X0, cz + hz, q.X1, q.Z1, 0.3f, 0.3f, Bond.Checker, a, b, 0.05f, 403, true, false);
                Courses(q.X0, cz - hz, cx - hx, cz + hz, 0.3f, 0.3f, Bond.Checker, a, b, 0.05f, 403, true, false);
                Courses(cx + hx, cz - hz, q.X1, cz + hz, 0.3f, 0.3f, Bond.Checker, a, b, 0.05f, 403, true, false);
                Rect(cx - hx, cz - hz, cx + hx, cz + hz, ToneY, Tint.Mix(p, hue, 0.3f) * 1.08f, 0.5f);
                return;
            }
            if (!works)
            {
                Hues(Pave.Ashlar, zone, out var a, out var b, out float vary);
                Courses(q.X0, q.Z0, q.X1, q.Z1, 0.5f, 1.2f, Bond.Ashlar, a * 1.03f, b, vary, 404, true, false);
                return;
            }
            Rect(q.X0, q.Z0, q.X1, q.Z1, ToneY, p * 0.9f, 1f);
            if (NearExit(cx, cz, 4f) || Marked(q.X0 - 1f, q.Z0 - 1f, q.X1 + 1f, q.Z1 + 1f)) return;
            // 문을 따라 s, 벽에서 바깥으로 u
            float w = (d.AlongX ? q.X1 - q.X0 : q.Z1 - q.Z0) * 0.5f, line = d.Wall.Line;
            float X(float s, float u) => d.AlongX ? d.Door.At + s : line + d.Out * u;
            float Z(float s, float u) => d.AlongX ? line + d.Out * u : d.Door.At + s;
            const float u0 = 0.35f, u1 = 1.15f;
            for (float s = -w + 0.1f; s + 0.22f + (u1 - u0) < w; s += 0.55f)
            {
                if (C(0.14f)) continue;
                var c = Worn(s_Yellow, 0.5f);
                Quad(X(s, u0), Z(s, u0), X(s + u1 - u0, u1), Z(s + u1 - u0, u1), X(s + u1 - u0 + 0.22f, u1), Z(s + u1 - u0 + 0.22f, u1), X(s + 0.22f, u0), Z(s + 0.22f, u0), YardY, c, c, c, c, 0.9f);
            }
            // 짐 내리는 칸: 문에서 이어진 네모와 문을 가리키는 화살표
            if (d.Door.Width < 2.6f) return;
            const float far = 6f;
            float mid = (Reach + far) * 0.5f, hs = w + 0.3f, hu = (far - Reach) * 0.5f;
            if (!Lies(Top.Paved, X(0f, mid), Z(0f, mid), d.AlongX ? hs : hu, d.AlongX ? hu : hs) || m_Plan.HitsItem(X(0f, 3f), Z(0f, 3f), 1f) || NearExit(X(0f, far), Z(0f, far), 2f) || Marked(Math.Min(X(-hs, Reach), X(hs, far)), Math.Min(Z(-hs, Reach), Z(hs, far)), Math.Max(X(-hs, Reach), X(hs, far)), Math.Max(Z(-hs, Reach), Z(hs, far)))) return;
            foreach (float s in new[] { -hs, hs }) Stripe(X(s, Reach + 0.1f), Z(s, Reach + 0.1f), X(s, far), Z(s, far), 0.13f, s_Yellow, 0.55f);
            Stripe(X(-hs, far), Z(-hs, far), X(hs, far), Z(hs, far), 0.13f, s_Yellow, 0.55f);
            Arrow(X(0f, 5f), Z(0f, 5f), d.AlongX ? 0f : -d.Out, d.AlongX ? -d.Out : 0f);
        }

        /// <summary>바랜 칠의 빛깔.</summary>
        Tint Worn(Tint paint, float fade) => Tint.Mix(paint, m_C.Pier, Math.Min(0.9f, fade + F(-0.1f, 0.2f)));

        /// <summary>군데군데 닳아 끊긴 선.</summary>
        void Stripe(float ax, float az, float bx, float bz, float w, Tint paint, float fade)
        {
            float l = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)), s = 0f;
            while (s < l - 0.05f)
            {
                float e = Math.Min(l, s + F(0.5f, 1.3f));
                if (!C(0.16f)) { float t0 = s / l, t1 = e / l; Bar(Mix(ax, bx, t0), Mix(az, bz, t0), Mix(ax, bx, t1), Mix(az, bz, t1), w, YardY, Worn(paint, fade), 0.9f); }
                s = e + F(0f, 0.12f);
            }
        }

        /// <summary>바닥의 화살표 (길이 2m 남짓). (dx, dz) 쪽을 가리킨다.</summary>
        void Arrow(float x, float z, float dx, float dz)
        {
            var c = Worn(s_White, 0.5f);
            Bar(x, z, x + dx * 1.25f, z + dz * 1.25f, 0.16f, YardY, c, 0.9f);
            float hx = x + dx * 1.3f, hz = z + dz * 1.3f;
            Bar(hx, hz, hx + dx * 0.8f, hz + dz * 0.8f, 0.62f, 0.02f, YardY, c, c, 0.9f);
        }

        /// <summary>차 다섯 대의 칸과 한쪽 끝의 빗금, 드나드는 쪽의 화살표.</summary>
        void Lot(Stall k)
        {
            if (!Mine(k.X, k.Z)) return;
            Seed(k.Id, 5, 411);
            var zone = Zone(k.X, k.Z);
            var paint = Works(zone) ? s_Yellow : s_White;
            float fade = Works(zone) ? 0.6f : m_Snow ? 0.65f : 0.55f, flip = C(0.5f) ? 1f : -1f;
            float X(float s, float u) => k.AlongX ? k.X + s : k.X + u * flip;
            float Z(float s, float u) => k.AlongX ? k.Z + u * flip : k.Z + s;
            for (int i = 0; i <= 5; i++) { float s = (i - 2.5f) * 2.7f; Stripe(X(s, -2.6f), Z(s, -2.6f), X(s, 2.2f), Z(s, 2.2f), 0.12f, paint, fade); }
            if (C(0.6f)) Stripe(X(-6.75f, 2.2f), Z(-6.75f, 2.2f), X(6.75f, 2.2f), Z(6.75f, 2.2f), 0.12f, paint, fade);
            for (float u = -2.2f; u < 0.4f; u += 0.85f) Stripe(X(4.15f, u), Z(4.15f, u), X(6.65f, u + 1.6f), Z(6.65f, u + 1.6f), 0.14f, paint, fade + 0.05f);
            float side = (N(0, 4) - 2) * 2.7f;
            Arrow(X(side, -2.3f), Z(side, -2.3f), k.AlongX ? 0f : flip, k.AlongX ? flip : 0f);
        }

        /// <summary>기중기 길: 바닥에 묻은 쇠 테 사이의 깊은 홈.</summary>
        void CraneRails()
        {
            var steel = Tint.Mix(m_C.Pier, s_Iron, 0.55f);
            foreach (var t in m_Tracks.Values)
                for (float s = (float)Math.Floor(Math.Max(t.X0, m_X0 - 6f) / 6f) * 6f; s < Math.Min(t.X1, m_X1 + 6f); s += 6f)
                {
                    float a = Math.Max(s, t.X0), e = Math.Min(s + 6f, t.X1), z = t.Z0;
                    if (e - a < 0.3f || !Mine((a + e) * 0.5f, z)) continue;
                    Rect(a, z - 0.2f, e, z - 0.06f, YardY + 0.0006f, Tint.Mix(steel, s_Rust, 0.25f * Hash01(Floor(s), Floor(z), 421)), 0.6f);
                    Rect(a, z - 0.06f, e, z + 0.06f, YardY + 0.0006f, m_C.Pier * 0.42f, 0.3f);
                    Rect(a, z + 0.06f, e, z + 0.2f, YardY + 0.0006f, Tint.Mix(steel, s_Rust, 0.25f * Hash01(Floor(s), Floor(z), 422)), 0.6f);
                }
        }

        /// <summary>판 위가 아니라 자리를 따라 놓이는 것들.</summary>
        IEnumerable<int> Yards()
        {
            foreach (var b in m_By) { Seed(Floor(b.X0), Floor(b.Z0), 431 + Floor(m_X0) * 7 + Floor(m_Z0)); Gutters(b); yield return 4; }
            foreach (var d in m_Porches) Doorway(d);
            yield return 4;
            foreach (var r in m_RingsBy) if (Mine(r.X, r.Z)) Rounds(r);
            foreach (var k in m_Stalls) Lot(k);
            CraneRails();
            yield return 4;
        }

        // ── 구역마다 다른 낡음 ───────────────────────────

        /// <summary>꺼진 판, 새로 메운 판, 틈의 이끼. 판을 나눠 칠하므로 겹치지 않는다. 그렸으면 참.</summary>
        bool Aged(int ix, int iz, float x0, float z0, float x1, float z1, Tint c, MapLayout zone)
        {
            float sink, fresh, moss;
            switch (zone)
            {
                case MapLayout.Port: sink = 0.07f; fresh = 0.05f; moss = 0.03f; break;
                case MapLayout.Factory: sink = 0.09f; fresh = 0.09f; moss = 0.04f; break;
                case MapLayout.Downtown: sink = 0.03f; fresh = 0.07f; moss = 0.04f; break;
                case MapLayout.Resort: sink = 0.02f; fresh = 0.02f; moss = 0.09f; break;
                case MapLayout.Hospital: sink = 0.05f; fresh = 0.03f; moss = 0.16f; break;
                case MapLayout.Snow: sink = 0.12f; fresh = 0.06f; moss = 0f; break;
                case MapLayout.Residential: sink = 0.04f; fresh = 0.05f; moss = 0.09f; break;
                default: sink = 0.07f; fresh = 0.01f; moss = 0.24f; break;
            }
            float h = Hash01(ix, iz, 441), t = Hash01(ix, iz, 442), w = x1 - x0;
            if (h < sink)
            {
                // 꺼진 판: 물때로 어둡고, 남쪽과 서쪽 턱이 그늘진다
                float e = Math.Min(0.09f, w * 0.05f); var low = c * (0.84f + 0.06f * t);
                Rect(x0, z0, x1, z0 + e, ToneY, c * 0.56f, 0.6f); Rect(x0, z0 + e, x0 + e, z1, ToneY, c * 0.62f, 0.6f);
                Rect(x0 + e, z0 + e, x1, z1, ToneY, low, 1f);
                return true;
            }
            if (h < sink + fresh)
            {
                // 새로 부은 판, 더러는 가운데만 잘라 메웠다
                var c1 = m_C.Pier * (t < 0.6f ? 1.14f : 0.8f);
                float e = t < 0.3f ? w * 0.16f : 0f;
                if (e > 0f) { Rect(x0, z0, x1, z0 + e, ToneY, c, 1f); Rect(x0, z1 - e, x1, z1, ToneY, c, 1f); Rect(x0, z0 + e, x0 + e, z1 - e, ToneY, c, 1f); Rect(x1 - e, z0 + e, x1, z1 - e, ToneY, c, 1f); }
                Rect(x0 + e, z0 + e, x1 - e, z1 - e, ToneY, c1, 0.7f);
                return true;
            }
            if (h < sink + fresh + moss)
            {
                float e = 0.07f + 0.08f * t; var green = Tint.Mix(c, s_Moss, 0.38f);
                Rect(x0, z0, x1, z0 + e, ToneY, green, 1f); Rect(x0, z0 + e, x0 + e * 0.8f, z1, ToneY, green * 0.96f, 1f); Rect(x0 + e * 0.8f, z0 + e, x1, z1, ToneY, c, 1f);
                return true;
            }
            return false;
        }
    }
}
