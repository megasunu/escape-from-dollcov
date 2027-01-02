using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>싸움 자리의 갈래. 자리마다 한 벌의 이야기로 꾸민다.</summary>
    public enum ScarKind
    {
        /// <summary>엄폐물 뒤에서 버틴 자리</summary>
        Stand,
        /// <summary>문가의 공방</summary>
        Breach,
        /// <summary>건물 모서리의 총싸움</summary>
        Corner,
        /// <summary>폭발한 자리</summary>
        Blast,
        /// <summary>불탄 자리</summary>
        Burn,
    }

    /// <summary>싸움이 지나간 자리 하나. Yaw(라디안)는 적이 온 쪽(x = sin, z = cos)이다.</summary>
    public sealed class ScarSite
    {
        public ScarKind Kind;
        public float X, Z, Yaw;
        public MapLayout Place;
        /// <summary>0 은 갓 생긴 것, 1 은 오래된 것.</summary>
        public float Age;
        public int Seed;
        /// <summary>문가와 모서리: 그 건물. 엄폐물: 그 물건의 앞뒤 반 깊이.</summary>
        public PlanBuilding House;
        public float Cover;
    }

    public enum ScarMarkKind { Hole, Chip, Soot }

    /// <summary>벽에 남은 흔적 하나 (벽 기준의 네모).</summary>
    public readonly struct ScarMark
    {
        public readonly ScarMarkKind Kind;
        public readonly float U, Y, W, H, Age;
        public readonly int Seed;
        public ScarMark(ScarMarkKind kind, float u, float y, float w, float h, float age, int seed) { Kind = kind; U = u; Y = y; W = w; H = h; Age = age; Seed = seed; }
        public FacadeRect Rect => FacadeRect.At(U, Y, W, H);
    }

    /// <summary>
    /// 인형들이 싸우고 지나간 자리를 설계도에서 고르는 규칙. 겉모습뿐이라 설계도도 충돌도 바뀌지 않고, 자리에서 셈한 씨앗만 써서
    /// 지도의 난수에도 닿지 않는다. 그리는 것은 <see cref="ScarPaint"/> 가 한다.
    /// </summary>
    public sealed class ScarRules
    {
        /// <summary>한 지도의 자리 수와 자리 사이의 거리 (m).</summary>
        public const int Most = 150;
        public const float Apart = 15f;
        /// <summary>자리의 꾸밈이 가운데에서 뻗는 가장 먼 거리 (m).</summary>
        public const float Reach = 7f;

        static ScarRules s_Last;
        static MapPlan s_For;

        public readonly List<ScarSite> Sites = new List<ScarSite>();
        public readonly GroundPaint Ground;
        readonly MapPlan m_Plan;
        readonly List<(float x, float z, float r)> m_Clear = new List<(float, float, float)>();

        /// <summary>같은 설계도면 앞서 만든 것을 돌려준다.</summary>
        public static ScarRules Of(MapPlan plan, MapLayout layout, string map)
        {
            if (s_For != plan) { s_Last = new ScarRules(plan, layout, map); s_For = plan; }
            return s_Last;
        }

        public static uint Mix(float x, float z, int salt)
        {
            unchecked
            {
                uint h = (uint)((int)Math.Round(x * 10f) * 73856093 ^ (int)Math.Round(z * 10f) * 19349663 ^ (salt + 5501) * 83492791);
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return h == 0 ? 1u : h;
            }
        }
        static float Mix01(float x, float z, int salt) => (Mix(x, z, salt) & 0xffffff) / 16777216f;

        public ScarRules(MapPlan plan, MapLayout layout, string map)
        {
            m_Plan = plan;
            Ground = new GroundPaint(plan, layout, default);
            foreach (var c in plan.Crates) m_Clear.Add((c.X, c.Z, 1.3f));
            foreach (var p in plan.CacheSpots) m_Clear.Add((p.X, p.Z, 1.6f));
            foreach (var p in plan.RescueSpots) m_Clear.Add((p.X, p.Z, 2f));
            foreach (var e in plan.Exits) m_Clear.Add((e.At.X, e.At.Z, 10f));
            foreach (var s in plan.Spawns) m_Clear.Add((s.At.X, s.At.Z, 5f));
            foreach (var n in NoteDatabase.OfMap(map)) { var s = NoteLogic.SpotOf(plan, n); if (s.OnFloor) m_Clear.Add((s.X, s.Z, 1.2f)); }

            // 후보를 모아 씨앗의 차례로 세우고, 서로 떨어진 것만 갈래마다 정한 몫까지 고른다
            var all = new List<(float order, ScarSite s)>();
            void Add(ScarKind k, float x, float z, float yaw, float first, PlanBuilding house = null, float cover = 0f)
                => all.Add((Mix01(x, z, 1) - first, new ScarSite { Kind = k, X = x, Z = z, Yaw = yaw, House = house, Cover = cover, Seed = (int)(Mix(x, z, 2) >> 1), Age = Mix01(x, z, 3) < 0.45f ? Mix01(x, z, 4) * 0.25f : 0.5f + Mix01(x, z, 4) * 0.5f }));
            foreach (var i in plan.Items)
            {
                float first = CoverOf(i.Kind, out bool burns);
                if (first < 0f || plan.Indoors(i.X, i.Z, 0.5f)) continue;
                var (w, _, d) = PlanItem.SizeOf(i.Kind);
                // 얇은 쪽의 뒤에 숨는다. 차는 옆구리
                bool side = d > w;
                float half = (side ? w : d) * 0.5f, yaw = (i.Yaw + (side ? 90f : 0f)) * 0.0174533f + (Mix01(i.X, i.Z, 5) < 0.5f ? 3.14159f : 0f);
                Add(ScarKind.Stand, i.X - Sin(yaw) * (half + 0.75f), i.Z - Cos(yaw) * (half + 0.75f), yaw, first, null, half);
                if (burns) Add(ScarKind.Burn, i.X - Sin(yaw) * (half + 1.1f), i.Z - Cos(yaw) * (half + 1.1f), yaw, 0f, null, half);
                float away = half + 2.6f + Mix01(i.X, i.Z, 6) * 1.4f;
                Add(ScarKind.Blast, i.X + Sin(yaw) * away, i.Z + Cos(yaw) * away, yaw, 0f);
            }
            foreach (var b in plan.Buildings)
            {
                if (b.Look == PlanLook.Glasshouse) continue;
                float cx = (b.X0 + b.X1) * 0.5f, cz = (b.Z0 + b.Z1) * 0.5f;
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    float yaw = w.AlongX ? (w.Line > cz ? 0f : 3.14159f) : w.Line > cx ? 1.5708f : -1.5708f;
                    foreach (var d in w.Doors) { float x = w.AlongX ? d.At : w.Line, z = w.AlongX ? w.Line : d.At; Add(ScarKind.Breach, x + Sin(yaw) * 1.7f, z + Cos(yaw) * 1.7f, yaw, 0f, b); }
                }
                // 벽 밑에서 터지거나 탄 것
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    float yaw = w.AlongX ? (w.Line > cz ? 0f : 3.14159f) : w.Line > cx ? 1.5708f : -1.5708f;
                    foreach (var (from, to) in w.Solids())
                    {
                        if (to - from < 4f) continue;
                        float at = from + (to - from) * (0.3f + 0.4f * Mix01(from, w.Line, 10)), x = w.AlongX ? at : w.Line, z = w.AlongX ? w.Line : at;
                        Add(Mix01(x, z, 11) < 0.6f ? ScarKind.Blast : ScarKind.Burn, x + Sin(yaw) * 2f, z + Cos(yaw) * 2f, yaw, 0.1f);
                    }
                }
                for (int k = 0; k < 4; k++)
                {
                    float sx = k % 2 == 0 ? -1f : 1f, sz = k < 2 ? -1f : 1f;
                    Add(ScarKind.Corner, (sx < 0f ? b.X0 : b.X1) + sx * 0.8f, (sz < 0f ? b.Z0 : b.Z1) + sz * 0.8f, (float)Math.Atan2(sx, sz), b.Height >= 3f ? 0.1f : 0f, b);
                }
            }
            for (int i = 0; i < plan.Roads.Count; i++)
                for (int k = i + 1; k < plan.Roads.Count; k++)
                {
                    PlanRoad p = plan.Roads[i], q = plan.Roads[k];
                    if (p.X1 - p.X0 > p.Z1 - p.Z0 == q.X1 - q.X0 > q.Z1 - q.Z0) continue;
                    float x0 = Math.Max(p.X0, q.X0), x1 = Math.Min(p.X1, q.X1), z0 = Math.Max(p.Z0, q.Z0), z1 = Math.Min(p.Z1, q.Z1);
                    if (x1 - x0 < 1f || z1 - z0 < 1f) continue;
                    float x = x0 + (x1 - x0) * (0.25f + 0.5f * Mix01(x0, z0, 7)), z = z0 + (z1 - z0) * (0.25f + 0.5f * Mix01(x0, z0, 8));
                    Add(ScarKind.Blast, x, z, Mix01(x, z, 9) * 6.2832f, 0.6f);
                }
            all.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.s.X != b.s.X ? a.s.X.CompareTo(b.s.X) : a.s.Z.CompareTo(b.s.Z));
            var room = new Dictionary<ScarKind, int> { [ScarKind.Stand] = 48, [ScarKind.Breach] = 32, [ScarKind.Corner] = 24, [ScarKind.Blast] = 30, [ScarKind.Burn] = 16 };
            var near = new Dictionary<long, List<ScarSite>>();
            foreach (var (_, s) in all)
            {
                if (room[s.Kind] == 0 || !Fits(s)) continue;
                int gx = (int)Math.Floor(s.X / Apart), gz = (int)Math.Floor(s.Z / Apart);
                bool close = false;
                for (int a = gx - 1; a <= gx + 1 && !close; a++)
                    for (int c = gz - 1; c <= gz + 1; c++)
                        if (near.TryGetValue(((long)a << 32) ^ (uint)c, out var l) && l.Exists(o => (o.X - s.X) * (o.X - s.X) + (o.Z - s.Z) * (o.Z - s.Z) < Apart * Apart)) { close = true; break; }
                if (close) continue;
                long key = ((long)gx << 32) ^ (uint)gz;
                if (!near.TryGetValue(key, out var at)) near[key] = at = new List<ScarSite>();
                at.Add(s);
                s.Place = plan.LayoutAt(s.X, s.Z, layout);
                room[s.Kind]--;
                Sites.Add(s);
            }
        }

        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);

        /// <summary>숨어서 쏠 만한 물건이면 먼저 고를 만큼(0~1), 아니면 -1. 검문소의 모래주머니와 방호벽이 가장 먼저다.</summary>
        static float CoverOf(PlanProp k, out bool burns)
        {
            burns = false;
            switch (k)
            {
                case PlanProp.Sandbags: return 0.6f;
                case PlanProp.Barrier: case PlanProp.BarbedWire: case PlanProp.BrokenWall: return 0.35f;
                case PlanProp.Car: case PlanProp.Truck: case PlanProp.Bus: case PlanProp.Ambulance: case PlanProp.FireTruck: case PlanProp.Dumpster: case PlanProp.Tractor: case PlanProp.PlaneWreck: case PlanProp.Helicopter: case PlanProp.Snowmobile: case PlanProp.SnowPlow: burns = true; return 0.1f;
                case PlanProp.Tent: case PlanProp.PalletStack: case PlanProp.Shed: case PlanProp.Stall: burns = true; return 0f;
                case PlanProp.Container: case PlanProp.GardenWall: case PlanProp.StoneBlocks: case PlanProp.LogPile: case PlanProp.FallenTree: case PlanProp.HayBale: case PlanProp.Rock: case PlanProp.PipeStack: case PlanProp.Generator: case PlanProp.CableReel: case PlanProp.Boat: case PlanProp.SnowPile: return 0f;
                default: return -1f;
            }
        }

        /// <summary>상자·쪽지·탈출 지점·출발 자리에서 떨어졌는지.</summary>
        public bool Clear(float x, float z, float r)
        {
            var near = m_Clear;
            if (r <= ClearPad)
            {
                if (m_ClearAt == null) SplitClear();
                if (!m_ClearAt.TryGetValue(ClearKey((int)Math.Floor(x / ClearCell), (int)Math.Floor(z / ClearCell)), out near)) return true;
            }
            foreach (var c in near) { float dx = c.x - x, dz = c.z - z, s = c.r + r; if (dx * dx + dz * dz < s * s) return false; }
            return true;
        }

        // 꾸밈 하나마다 묻는 것이라 비워 둘 자리를 칸에 나눠 둔다. 칸마다 그 칸에 닿을 수 있는 것을 모두 담으므로 답은 같다.
        const float ClearCell = 16f, ClearPad = 2f;
        Dictionary<long, List<(float x, float z, float r)>> m_ClearAt;
        static long ClearKey(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
        void SplitClear()
        {
            m_ClearAt = new Dictionary<long, List<(float x, float z, float r)>>();
            foreach (var c in m_Clear)
            {
                float far = c.r + ClearPad + 0.1f;
                for (int cx = (int)Math.Floor((c.x - far) / ClearCell); cx <= (int)Math.Floor((c.x + far) / ClearCell); cx++)
                    for (int cz = (int)Math.Floor((c.z - far) / ClearCell); cz <= (int)Math.Floor((c.z + far) / ClearCell); cz++)
                    {
                        if (!m_ClearAt.TryGetValue(ClearKey(cx, cz), out var l)) m_ClearAt[ClearKey(cx, cz)] = l = new List<(float x, float z, float r)>();
                        l.Add(c);
                    }
            }
        }

        bool Fits(ScarSite s)
        {
            float r = s.Kind == ScarKind.Blast || s.Kind == ScarKind.Burn ? 1f : 0.3f;
            if (Ground.TopAt(s.X, s.Z) == GroundPaint.Top.Other || m_Plan.HitsItem(s.X, s.Z, r) || m_Plan.HitsWall(s.X, s.Z, r) || !Clear(s.X, s.Z, r)) return false;
            if (r < 1f) return true;
            for (int k = 0; k < 6; k++) if (Ground.TopAt(s.X + Cos(k * 1.0472f) * 1.3f, s.Z + Sin(k * 1.0472f) * 1.3f) == GroundPaint.Top.Other) return false;
            return true;
        }

        // ── 벽 ───────────────────────────────

        /// <summary>
        /// 바깥벽 한 토막에 남은 흔적. 곁의 자리에서 날아온 것이라 자리의 이야기와 이어진다. 창과 이미 단 장식, 벽 앞의 물건은 비킨다.
        /// side 는 <see cref="FacadeIndex.Wall"/> 과 같다.
        /// </summary>
        public List<ScarMark> OnWall(FacadeWall w, PlanWall line, float from, float to, float side, List<FacadeMark> marks)
        {
            var l = new List<ScarMark>();
            var b = w.Of;
            if (w.Len < 0.8f || w.Height < 2f || b.Look == PlanLook.Glasshouse) return l;
            List<FacadeRect> busy = null;
            float mid = (from + to) * 0.5f, half = w.Len * 0.5f;
            float outward = line.AlongX ? (line.Line < (b.Z0 + b.Z1) * 0.5f ? -1f : 1f) : line.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f;
            foreach (var s in Sites)
            {
                float off = ((line.AlongX ? s.Z : s.X) - line.Line) * outward, along = line.AlongX ? s.X : s.Z;
                if (off < -1f || off > 6f || along < from - 4.5f || along > to + 4.5f) continue;
                bool own = s.House == b;
                // 모서리에서 조금 물러난 자리는 꺾인 두 벽 모두의 앞이다
                if (off < 0.1f && !(own && s.Kind == ScarKind.Corner)) continue;
                var r = new Random(unchecked(s.Seed * 31 + (int)Math.Round(from * 10f) * 7 + (line.AlongX ? 1 : 0)) & 0x7fffffff);
                float Rnd(float p, float q) => p + (float)r.NextDouble() * (q - p);
                if (busy == null)
                {
                    busy = new List<FacadeRect>(w.Taken);
                    foreach (var p in w.Panes()) busy.Add(FacadeRules.Around(p, w));
                    foreach (var m in marks) busy.Add(m.Rect);
                }
                bool Put(ScarMarkKind k, float u, float y, float wide, float high)
                {
                    var q = FacadeRect.At(u, y, wide, high);
                    if (q.U0 < -half + (w.DoorLeft ? 0.2f : 0f) - 0.001f || q.U1 > half - (w.DoorRight ? 0.2f : 0f) + 0.001f || q.Y0 < 0.02f || q.Y1 > w.Height - 0.2f) return false;
                    foreach (var t in busy) if (t.Hits(q)) return false;
                    l.Add(new ScarMark(k, u, y, wide, high, s.Age, r.Next(100000)));
                    return true;
                }
                float at = side * (along - mid);
                if (own && s.Kind == ScarKind.Corner)
                {
                    bool right = at > 0f;
                    if (!(right ? w.DoorRight : w.DoorLeft) && !w.Planked)
                    {
                        float wide = Math.Min(Rnd(0.35f, 0.6f), w.Len * 0.5f), high = Rnd(0.7f, 1.15f);
                        Put(ScarMarkKind.Chip, (right ? 1f : -1f) * (half - wide * 0.5f), Rnd(0.75f, 1.35f), wide, high);
                    }
                }
                else if (!own && off > 4f && r.Next(3) == 0) continue;
                // 폭발에 그을린 벽
                if ((s.Kind == ScarKind.Blast || s.Kind == ScarKind.Burn) && off < 3.6f)
                    for (int k = 0; k < 3; k++) { float wide = Rnd(0.5f, 0.9f), high = Rnd(0.9f, 1.6f), u = at + (k - 1) * 0.95f; if (!Put(ScarMarkKind.Soot, u, high * 0.5f + 0.04f, wide, high)) Put(ScarMarkKind.Soot, u, 0.37f, wide, 0.66f); }
                // 줄지어 박힌 탄흔: 쏜 이가 몸을 틀며 그은 줄
                int lines = own ? 3 : s.Kind == ScarKind.Burn ? 0 : s.Kind == ScarKind.Blast ? 1 : 2;
                for (int k = 0; k < lines; k++)
                {
                    int n = r.Next(5, 12);
                    float step = Rnd(0.17f, 0.32f), rise = Rnd(-0.07f, 0.07f), y = Rnd(0.7f, 1.9f), u = at + Rnd(-1.8f, 1.8f) + (own && s.Kind == ScarKind.Corner ? (at > 0f ? -1f : 1f) * 1.2f : 0f) - n * step * 0.5f;
                    for (int i = 0; i < n; i++) { float size = Rnd(0.13f, 0.25f); Put(ScarMarkKind.Hole, u + i * step + Rnd(-0.05f, 0.05f), y + i * rise + Rnd(-0.07f, 0.07f), size, size); }
                }
            }
            return l;
        }
    }
}
