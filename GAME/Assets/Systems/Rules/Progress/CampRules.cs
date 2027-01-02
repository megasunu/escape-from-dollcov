using System;
using System.Collections.Generic;
using Dollcov.Core.Enemies;

namespace Dollcov.Core.Progress
{
    /// <summary>진지의 살림 하나의 갈래. 모양은 <see cref="CampPaint"/> 가 정한다.</summary>
    public enum CampThing
    {
        /// <summary>정예의 은거지 한가운데의 큰 깔개 (다른 것이 위에 놓인다)</summary>
        Carpet,
        Bed, Table, Radio, Flag, Board,
        /// <summary>벽에 붙여 걸어 둔 천</summary>
        Line,
        Cans, Guns, Lookout,
        /// <summary>그 지도에서만 보이는 것 두 가지</summary>
        LocalA, LocalB,
        Lantern,
        // 정예가 모은 물건
        Dolls, Springs, Buttons, Oddities,
    }

    /// <summary>살림 하나가 놓인 자리. Yaw(라디안)는 앞(x = sin, z = cos)이고, Hx·Hz 는 반쪽 크기다.</summary>
    public readonly struct CampPiece
    {
        public readonly CampThing Kind;
        public readonly float X, Z, Yaw, Hx, Hz;
        /// <summary>뒤가 벽이나 키 큰 물건에 붙어 있어 높이 솟아도 되는 것.</summary>
        public readonly bool Hug;
        public readonly uint Seed;
        /// <summary>Yaw 의 사인과 코사인.</summary>
        public readonly float S, C;
        public CampPiece(CampThing kind, float x, float z, float yaw, float hx, float hz, bool hug, uint seed) { Kind = kind; X = x; Z = z; Yaw = yaw; Hx = hx; Hz = hz; Hug = hug; Seed = seed; S = (float)Math.Sin(yaw); C = (float)Math.Cos(yaw); }
        public float Radius => (float)Math.Sqrt(Hx * Hx + Hz * Hz);
        /// <summary>지도의 점이 이 살림의 네모(가장자리에 more 를 더한 것) 안인지.</summary>
        public bool Covers(float x, float z, float more)
        {
            float dx = x - X, dz = z - Z;
            return Math.Abs(dx * C - dz * S) < Hx + more && Math.Abs(dx * S + dz * C) < Hz + more;
        }
    }

    /// <summary>무리의 진지나 정예의 은거지 하나.</summary>
    public sealed class CampSite
    {
        public bool Elite, Indoors;
        /// <summary>살림의 가운데와, 이것을 쓰는 적의 자리.</summary>
        public float X, Z, SpotX, SpotZ;
        public MapLayout Place;
        public OutfitBand Band;
        /// <summary>무리의 번호 (표식의 모양).</summary>
        public int Mark;
        public uint Seed;
        public readonly List<CampPiece> Pieces = new List<CampPiece>();
    }

    /// <summary>바깥벽에 남긴 무리의 표식이나 늘어뜨린 천 (벽 기준의 네모).</summary>
    public readonly struct CampMark
    {
        public readonly CampSite Of;
        public readonly bool Banner;
        public readonly FacadeRect Rect;
        public CampMark(CampSite of, bool banner, FacadeRect rect) { Of = of; Banner = banner; Rect = rect; }
    }

    /// <summary>
    /// 적이 머무는 자리의 살림을 어디에 놓을지 정하는 규칙. 겉모습뿐이라 설계도도 충돌도 적의 판단도 바뀌지 않는다.
    /// 설계도의 적 자리는 판마다 일부만 쓰이지만 꾸밈은 늘 같은 자리에 있다. 자리에서 셈한 씨앗만 써서 지도의 난수에 닿지 않는다.
    /// </summary>
    public sealed class CampRules
    {
        public const int Camps = 12;
        /// <summary>진지끼리의 거리, 살림이 가운데에서 뻗는 가장 먼 거리 (m).</summary>
        public const float Apart = 55f, Reach = 5.5f;
        /// <summary>솟은 것이 벽이나 물건에서 떨어져도 되는 거리와, 기댈 만한 물건의 키.</summary>
        public const float Hug = 0.45f, TallItem = 0.9f;
        /// <summary>문간과 상자에서 비켜나는 거리.</summary>
        public const float DoorClear = 1.5f, DoorFront = 2.1f, CrateClear = 1.3f;

        static CampRules s_Last;
        static MapPlan s_For;

        public readonly List<CampSite> Sites = new List<CampSite>();
        readonly MapPlan m_Plan;
        readonly ScarRules m_Scars;
        readonly List<(float x, float z, float r)> m_Keep = new List<(float, float, float)>(), m_Near = new List<(float, float, float)>();
        /// <summary>기댈 만큼 키 큰 물건: 자리와 반쪽 크기, 방향.</summary>
        readonly List<(float x, float z, float w, float d, float s, float c)> m_Tall = new List<(float, float, float, float, float, float)>();
        MapPlan.Nearby m_Hard;
        CampSite m;
        uint m_R;
        GroundPaint.Top m_Top;

        /// <summary>같은 설계도면 앞서 만든 것을 돌려준다.</summary>
        public static CampRules Of(MapPlan plan, MapLayout layout, string map)
        {
            if (s_For != plan) { s_Last = new CampRules(plan, layout, map, ScarRules.Of(plan, layout, map)); s_For = plan; }
            return s_Last;
        }

        public CampRules(MapPlan plan, MapLayout layout, string map, ScarRules scars)
        {
            m_Plan = plan; m_Scars = scars;
            foreach (var c in plan.Crates) m_Keep.Add((c.X, c.Z, CrateClear));
            foreach (var p in plan.CacheSpots) m_Keep.Add((p.X, p.Z, 1.6f));
            foreach (var p in plan.RescueSpots) m_Keep.Add((p.X, p.Z, 2f));
            foreach (var e in plan.Exits) m_Keep.Add((e.At.X, e.At.Z, 10f));
            foreach (var s in plan.Spawns) m_Keep.Add((s.At.X, s.At.Z, 5f));
            foreach (var n in NoteDatabase.OfMap(map)) { var s = NoteLogic.SpotOf(plan, n); if (s.OnFloor) m_Keep.Add((s.X, s.Z, 1.2f)); }
            foreach (var t in plan.Trees()) m_Keep.Add((t.X, t.Z, 0.7f));
            foreach (var s in scars.Sites) m_Keep.Add((s.X, s.Z, s.Kind == ScarKind.Blast || s.Kind == ScarKind.Burn ? 1.3f : 0.6f));
            foreach (var b in plan.Buildings) foreach (var w in b.Walls) foreach (var d in w.Doors)
            {
                float x = w.AlongX ? d.At : w.Line, z = w.AlongX ? w.Line : d.At;
                m_Keep.Add((x, z, w.Outer ? DoorFront : DoorClear));
            }
            // 쉬는 적이 서거나 앉는 자리
            var rest = LifeSpots.Of(plan);
            foreach (var s in rest) m_Keep.Add((s.X, s.Z, 0.3f));

            var bands = EnemyWardrobe.Bands(map);
            CampSite New(PlanPoint at, bool elite)
            {
                var band = EnemyWardrobe.BandAt(map, at.X, at.Z);
                int mark = 0;
                for (int i = 0; i < bands.Count; i++) if (bands[i] == band) mark = i;
                return new CampSite { Elite = elite, SpotX = at.X, SpotZ = at.Z, Band = band, Mark = mark, Seed = ScarRules.Mix(at.X, at.Z, elite ? 71 : 70) };
            }
            void Keep(CampSite s) { s.Place = plan.LayoutAt(s.X, s.Z, layout); Sites.Add(s); }

            foreach (var p in plan.EliteSpots) { var s = New(p, true); if (Settle(s, 9)) Keep(s); }

            // 쉴 자리(불, 의자, 지붕)가 가까운 적 자리를 먼저 본다. 세 무리가 돌아가며 하나씩 차지한다
            var all = new List<(float order, PlanPoint p, OutfitBand band)>();
            foreach (var p in plan.EnemySpots)
            {
                // 지도의 가장자리는 보는 이가 드물고 얹을 바닥 그물도 없다
                if (Math.Max(Math.Abs(p.X), Math.Abs(p.Z)) > plan.Half - 45f || !Settled(p)) continue;
                float order = (ScarRules.Mix(p.X, p.Z, 72) & 0xffffff) / 16777216f;
                foreach (var s in rest)
                {
                    if (s.Act == LifeAct.Work || Away(s.X, s.Z, p.X, p.Z) > 7f) continue;
                    order -= s.Act == LifeAct.Warm ? 0.45f : 0.25f;
                    break;
                }
                all.Add((order, p, EnemyWardrobe.BandAt(map, p.X, p.Z)));
            }
            all.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.p.X != b.p.X ? a.p.X.CompareTo(b.p.X) : a.p.Z.CompareTo(b.p.Z));
            int camps = 0, inside = 0;
            for (int turn = 0, idle = 0; camps < Camps && idle < bands.Count; turn++)
            {
                var want = bands[turn % bands.Count];
                bool found = false, roofed = inside * 3 <= camps;
                // 셋에 하나는 지붕 밑에 (마땅한 방이 없으면 밖에)
                for (int pass = 0; pass < 2 && !found; pass++)
                for (int i = 0, tries = 0; i < all.Count && !found && tries < (pass == 0 ? 6 : 12); i++)
                {
                    var (_, p, band) = all[i];
                    if (band != want) continue;
                    if (Sites.Exists(o => Away(o.X, o.Z, p.X, p.Z) < (o.Elite ? 30f : Apart))) continue;
                    if (plan.Indoors(p.X, p.Z, 0f) != (roofed == (pass == 0))) continue;
                    all.RemoveAt(i--); tries++;
                    var s = New(p, false);
                    if (!Settle(s, 8)) continue;
                    Keep(s);
                    camps++; if (s.Indoors) inside++;
                    found = true;
                }
                idle = found ? 0 : idle + 1;
            }
        }

        // ── 터 고르기 ───────────────────────────

        /// <summary>적 자리 둘레에서 넓게 비고 기댈 데가 있는 터를 찾아 살림을 놓는다. 꼭 있어야 할 것이 들지 않으면 거짓.</summary>
        bool Settle(CampSite s, int range)
        {
            m = s;
            m_Near.Clear(); m_Tall.Clear();
            float far = range + Reach + 2f;
            foreach (var k in m_Keep) if (Away(k.x, k.z, s.SpotX, s.SpotZ) < far + k.r) m_Near.Add(k);
            foreach (var i in m_Plan.Items) { var (w, h, d) = PlanItem.SizeOf(i.Kind); if (h > 0f && h >= TallItem && Away(i.X, i.Z, s.SpotX, s.SpotZ) < far + Math.Max(w, d)) { float a = i.Yaw * 0.0174533f; m_Tall.Add((i.X, i.Z, w * 0.5f, d * 0.5f, Sin(a), Cos(a))); } }
            m_Hard = new MapPlan.Nearby(m_Plan, s.SpotX, s.SpotZ, range + 3.5f);
            var at = new List<(float score, float x, float z)>();
            for (int a = -range; a <= range; a += 2)
                for (int b = -range; b <= range; b += 2)
                {
                    float x = s.SpotX + a, z = s.SpotZ + b, away = (float)Math.Sqrt(a * a + b * b);
                    if (away > range || !Ground(x, z)) continue;
                    if (!Free(x, z)) continue;
                    float score = -away * 0.35f;
                    for (int k = 0; k < 10; k++) { float r = k % 2 == 0 ? 1.3f : 2.5f; if (Same(x, z, x + Cos(k * 0.6283f) * r, z + Sin(k * 0.6283f) * r)) score += 1.6f; }
                    for (int k = 0; k < 4; k++) if (March(x, z, k * 1.5708f, 3.2f, 0.2f, out _)) score += 1.2f;
                    at.Add((score, x, z));
                }
            at.Sort((p, q) => p.score != q.score ? q.score.CompareTo(p.score) : p.x != q.x ? p.x.CompareTo(q.x) : p.z.CompareTo(q.z));
            CampSite best = null;
            var wide = new List<(float x, float z, float r)>(m_Near);
            var tried = new List<(float x, float z)>();
            foreach (var (_, x, z) in at)
            {
                if (tried.Count >= (s.Elite ? 8 : 3)) break;
                if (tried.Exists(t => Away(t.x, t.z, x, z) < 1.9f)) continue;
                tried.Add((x, z));
                Ground(x, z);
                var n = m = new CampSite { Elite = s.Elite, SpotX = s.SpotX, SpotZ = s.SpotZ, Band = s.Band, Mark = s.Mark, Seed = s.Seed, X = x, Z = z, Indoors = m_Plan.Indoors(x, z, -0.2f) };
                // 이 터에서 닿는 것만 남겨 빨리 견준다
                m_Near.Clear();
                foreach (var k in wide) if (Away(k.x, k.z, x, z) < Reach + k.r) m_Near.Add(k);
                m_Hard = new MapPlan.Nearby(m_Plan, x, z, 8.5f);
                Furnish();
                if (best == null || n.Pieces.Count > best.Pieces.Count) best = n;
                if (best.Pieces.Count >= (s.Elite ? 16 : 12)) break;
            }
            if (best == null) return false;
            bool Has(CampThing k) => best.Pieces.Exists(p => p.Kind == k);
            if (!Has(CampThing.Bed) || !Has(CampThing.Table)) return false;
            if (!s.Elite && (best.Pieces.Count < 10 || !Has(CampThing.Flag) || !Has(CampThing.Radio))) return false;
            s.X = best.X; s.Z = best.Z; s.Indoors = best.Indoors;
            s.Pieces.AddRange(best.Pieces);
            return true;
        }

        /// <summary>그 자리가 든 바닥 그물의 칸(50m)에 길이나 포장이나 건물이 있는지. 얹을 그물이 있어야 그리는 횟수가 늘지 않는다.</summary>
        bool Settled(PlanPoint p)
        {
            const float Cell = 50f, Half = 25f;
            float x0 = (float)Math.Floor((p.X + Half) / Cell) * Cell - Half, z0 = (float)Math.Floor((p.Z + Half) / Cell) * Cell - Half;
            bool Over(float ax, float az, float bx, float bz) => ax < x0 + Cell - 4f && bx > x0 + 4f && az < z0 + Cell - 4f && bz > z0 + 4f;
            return m_Plan.Roads.Exists(r => Over(r.X0, r.Z0, r.X1, r.Z1)) || m_Plan.Paved.Exists(r => Over(r.X0, r.Z0, r.X1, r.Z1)) || m_Plan.Buildings.Exists(b => Over(b.X0, b.Z0, b.X1, b.Z1));
        }

        bool Ground(float x, float z)
        {
            m_Top = m_Scars.Ground.TopAt(x, z);
            return m_Top != GroundPaint.Top.Asphalt && (m_Top != GroundPaint.Top.Other || m_Plan.Indoors(x, z, -0.3f));
        }

        /// <summary>무엇에도 걸리지 않고, 가운데와 같은 바닥인지.</summary>
        bool Free(float x, float z)
        {
            foreach (var k in m_Near) { float dx = k.x - x, dz = k.z - z; if (dx * dx + dz * dz < k.r * k.r) return false; }
            if (m_Hard.Hits(x, z, 0.04f)) return false;
            if (m_Top == GroundPaint.Top.Other) return m_Plan.Indoors(x, z, -0.16f);
            return m_Scars.Ground.TopAt(x, z) == m_Top;
        }

        /// <summary>가운데와 벽 없이 이어진 빈자리인지.</summary>
        bool Same(float x0, float z0, float x, float z)
        {
            if (!Free(x, z)) return false;
            int n = 1 + (int)(Away(x0, z0, x, z) / 0.25f);
            for (int i = 1; i < n; i++) if (m_Hard.HitsWall(x0 + (x - x0) * i / n, z0 + (z - z0) * i / n, 0.02f)) return false;
            return true;
        }

        /// <summary>벽이거나, 기댈 만큼 키 큰 물건에 닿는지.</summary>
        bool Solid(float x, float z, float r)
        {
            if (m_Hard.HitsWall(x, z, r)) return true;
            foreach (var i in m_Tall)
            {
                float dx = x - i.x, dz = z - i.z;
                if (Math.Abs(dx * i.c - dz * i.s) < i.w + r && Math.Abs(dx * i.s + dz * i.c) < i.d + r) return true;
            }
            return false;
        }

        /// <summary>yaw 쪽으로 나아가 처음 닿는 것이 벽이나 키 큰 물건이면 그 거리.</summary>
        bool March(float x, float z, float yaw, float most, float step, out float d)
        {
            for (d = 0f; d < most; d += step)
            {
                float px = x + Sin(yaw) * d, pz = z + Cos(yaw) * d;
                if (!m_Hard.Hits(px, pz, 0.04f)) continue;
                // 성큼 나아간 만큼 되짚어 겉면을 찾는다
                for (float back = d - step; d - 0.02f > back && d > 0.02f; d -= 0.02f) if (!m_Hard.Hits(x + Sin(yaw) * (d - 0.02f), z + Cos(yaw) * (d - 0.02f), 0.04f)) break;
                return Solid(x + Sin(yaw) * d, z + Cos(yaw) * d, 0.06f);
            }
            return false;
        }

        // ── 살림 놓기 ───────────────────────────

        enum Way { Any, Back, BackFirst }

        void Furnish()
        {
            m_R = m.Seed | 1u;
            for (int i = 0; i < 5; i++) Next();
            bool e = m.Elite;
            if (e) for (float k = 1f; k > 0.5f; k -= 0.12f) if (Put(CampThing.Carpet, 1.5f * k, 1.1f * k, Way.Any, 0f, 0.5f)) break;
            // 벽이 있어야 하는 것이 먼저 벽을 차지한다
            Put(CampThing.Flag, e ? 0.44f : 0.36f, 0.14f, Way.Back, 0.5f, 4.5f);
            Put(CampThing.Table, e ? 0.56f : 0.44f, e ? 0.42f : 0.34f, Way.Any, 0f, e ? 1f : 1.2f);
            Put(CampThing.Bed, e ? 0.56f : 0.42f, 1.02f, Way.BackFirst, 0.9f, 4f);
            if (!e) { Put(CampThing.Bed, 0.42f, 1.02f, Way.BackFirst, 0.9f, 4.2f); }
            Put(CampThing.Radio, 0.34f, 0.2f, Way.BackFirst, 0.6f, 3f);
            Put(CampThing.Line, 0.95f, 0.13f, Way.Back, 0.8f, 4.5f);
            if (!m.Pieces.Exists(p => p.Kind == CampThing.Line)) Put(CampThing.Line, 0.6f, 0.13f, Way.Back, 0.8f, 4.5f);
            if (e)
            {
                Put(CampThing.Dolls, 0.5f, 0.24f, Way.BackFirst, 0.7f, 3.8f);
                Put(CampThing.Buttons, 0.36f, 0.24f, Way.Any, 0.7f, 3.4f);
                Put(CampThing.Springs, 0.34f, 0.26f, Way.Any, 0.7f, 3.4f);
                Put(CampThing.Oddities, 0.46f, 0.26f, Way.BackFirst, 0.7f, 3.8f);
            }
            Put(CampThing.LocalA, 0.5f, 0.38f, Way.BackFirst, 0.9f, 4.2f);
            Put(CampThing.Cans, 0.38f, 0.28f, Way.BackFirst, 0.8f, 3.6f);
            Put(CampThing.Guns, 0.46f, 0.32f, Way.Any, 0.8f, 3.4f);
            Put(CampThing.Lookout, 0.44f, 0.3f, Way.Any, 2.4f, 4.6f);
            Put(CampThing.LocalB, 0.4f, 0.3f, Way.Any, 0.9f, 4f);
            Put(CampThing.Board, 0.34f, 0.12f, Way.Back, 0.8f, 4.5f);
            Put(CampThing.Lantern, 0.12f, 0.12f, Way.Any, 0.5f, 2.4f);
            if (!e) Put(CampThing.Bed, 0.42f, 1.02f, Way.BackFirst, 1.2f, 4.2f);
            // 벽이 마땅치 않으면 깃발은 바닥에 펴 둔다
            if (!m.Pieces.Exists(p => p.Kind == CampThing.Flag)) Put(CampThing.Flag, 0.34f, 0.24f, Way.Any, 0.7f, 3.6f);
        }

        bool Put(CampThing kind, float hx, float hz, Way way, float near, float far)
        {
            uint seed = m_R;
            for (int pass = way == Way.BackFirst ? 0 : 1; pass < 2; pass++)
            {
                bool back = way == Way.Back || pass == 0;
                for (int i = 0; i < (back ? 60 : 70); i++)
                {
                    float a = F(0f, 6.2832f), r = near + (far - near) * Next(), x = m.X + Cos(a) * r, z = m.Z + Sin(a) * r, yaw;
                    if (back)
                    {
                        // 네 쪽 가운데 하나로 나아가 벽에 등을 붙인다
                        float toward = N(0, 4) * 1.5708f;
                        if (!Free(x, z) || !March(x, z, toward, 3.5f, 0.16f, out float d)) continue;
                        d -= hz + 0.02f;
                        x += Sin(toward) * d; z += Cos(toward) * d;
                        yaw = toward + 3.14159f;
                    }
                    // 망보는 자리는 바깥을, 나머지는 가운데를 비스듬히 본다
                    else if (kind == CampThing.Lookout) yaw = (float)Math.Atan2(x - m.X, z - m.Z);
                    else yaw = kind == CampThing.Carpet ? N(0, 2) * 1.5708f : kind == CampThing.Bed ? N(0, 4) * 1.5708f + F(-0.12f, 0.12f) : (float)Math.Atan2(m.X - x, m.Z - z) + F(-0.5f, 0.5f);
                    var p = new CampPiece(kind, x, z, yaw, hx, hz, back, seed);
                    if (Away(x, z, m.X, m.Z) + p.Radius > Reach || !Fits(p)) continue;
                    m.Pieces.Add(p);
                    return true;
                }
            }
            return false;
        }

        bool Fits(CampPiece p)
        {
            float s = p.S, c = p.C;
            // 먼저 놓은 것의 한가운데에 겹치면 둘레를 볼 것도 없다
            foreach (var o in m.Pieces) if (o.Kind != CampThing.Carpet && o.Covers(p.X, p.Z, 0.07f)) return false;
            void At(float a, float b, out float x, out float z) { x = p.X + a * c + b * s; z = p.Z - a * s + b * c; }
            // 네 귀퉁이부터 보면 안 되는 자리가 빨리 걸러진다
            for (int i = 0; i < 4; i++) { At(i < 2 ? -p.Hx : p.Hx, i % 2 == 0 ? -p.Hz : p.Hz, out float x, out float z); if (!Free(x, z)) return false; }
            int na = 1 + (int)Math.Ceiling(p.Hx * 2f / 0.3f), nb = 1 + (int)Math.Ceiling(p.Hz * 2f / 0.3f);
            for (int i = 0; i <= na; i++)
                for (int k = 0; k <= nb; k++)
                {
                    At(p.Hx * (2f * i / na - 1f), p.Hz * (2f * k / nb - 1f), out float x, out float z);
                    if (!Free(x, z)) return false;
                }
            if (!Same(m.X, m.Z, p.X, p.Z)) return false;
            if (p.Hug)
                for (int i = 0; i <= 4; i++) { At(p.Hx * (i * 0.5f - 1f), -p.Hz, out float x, out float z); if (!Solid(x, z, 0.14f)) return false; }
            foreach (var o in m.Pieces)
            {
                if (o.Kind == CampThing.Carpet || Away(o.X, o.Z, p.X, p.Z) > o.Radius + p.Radius + 0.1f) continue;
                for (int i = 0; i <= 6; i++)
                    for (int k = 0; k <= 6; k++)
                    {
                        At(p.Hx * (i / 3f - 1f), p.Hz * (k / 3f - 1f), out float x, out float z);
                        if (o.Covers(x, z, 0.07f)) return false;
                        float os = o.S, oc = o.C, a = o.Hx * (i / 3f - 1f), b = o.Hz * (k / 3f - 1f);
                        if (p.Covers(o.X + a * oc + b * os, o.Z - a * os + b * oc, 0.07f)) return false;
                    }
            }
            return true;
        }

        // ── 바깥벽 ───────────────────────────────

        /// <summary>진지 곁의 바깥벽에 남기는 표식과 늘어뜨린 천. 창, 장식, 흔적과 벽 앞의 물건은 비킨다. side 는 <see cref="FacadeIndex.Wall"/> 과 같다.</summary>
        public List<CampMark> OnWall(FacadeWall w, PlanWall line, float from, float to, float side, List<FacadeMark> marks)
        {
            var l = new List<CampMark>();
            var b = w.Of;
            if (w.Len < 1.2f || w.Height < 2.4f || b.Look == PlanLook.Glasshouse) return l;
            List<FacadeRect> busy = null;
            float mid = (from + to) * 0.5f, half = w.Len * 0.5f;
            float outward = line.AlongX ? (line.Line < (b.Z0 + b.Z1) * 0.5f ? -1f : 1f) : line.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f;
            foreach (var s in Sites)
            {
                float off = ((line.AlongX ? s.Z : s.X) - line.Line) * outward, along = line.AlongX ? s.X : s.Z;
                if (s.Indoors || off < 0f || off > Reach || along < from - 2f || along > to + 2f) continue;
                if (busy == null)
                {
                    busy = new List<FacadeRect>(w.Taken);
                    foreach (var p in w.Panes()) busy.Add(FacadeRules.Around(p, w));
                    foreach (var k in marks) busy.Add(k.Rect);
                    foreach (var k in m_Scars.OnWall(w, line, from, to, side, marks)) busy.Add(k.Rect);
                }
                float at = side * (along - mid);
                void Put(bool banner, float wide, float high, float y)
                {
                    for (int i = 0; i < 17; i++)
                    {
                        float u = at + (i + 1) / 2 * (i % 2 == 0 ? 0.3f : -0.3f) + (banner ? 0.7f : -0.5f);
                        var q = FacadeRect.At(u, y, wide, high);
                        if (q.U0 < -half + (w.DoorLeft ? 0.25f : 0.05f) || q.U1 > half - (w.DoorRight ? 0.25f : 0.05f) || q.Y1 > w.Height - 0.2f || busy.Exists(t => t.Hits(q))) continue;
                        busy.Add(FacadeRect.At(u, y, wide + 0.16f, high + 0.1f));
                        l.Add(new CampMark(s, banner, q));
                        return;
                    }
                }
                Put(false, s.Elite ? 1f : 0.8f, s.Elite ? 1f : 0.8f, 1.6f);
                Put(true, s.Elite ? 0.6f : 0.46f, s.Elite ? 1.3f : 1f, 1.5f);
            }
            return l;
        }

        static float Away(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));
        float Next() { m_R ^= m_R << 13; m_R ^= m_R >> 17; m_R ^= m_R << 5; return (m_R & 0xffffff) / 16777216f; }
        float F(float a, float b) => a + (b - a) * Next();
        int N(int a, int b) => a + (int)(Next() * (b - a));
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
    }
}
