using System;
using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Progress
{
    /// <summary>동료가 멈춰서 하는 몸짓.</summary>
    public enum RoamAct
    {
        None,
        /// <summary>의자·소파·침대에 걸터앉아 쉰다.</summary>
        Sit,
        /// <summary>맡은 시설에 다가서서 손으로 만진다.</summary>
        Work,
        /// <summary>둘러서서 이야기한다.</summary>
        Talk,
        /// <summary>벽에 기대어 선다.</summary>
        Lean,
    }

    public sealed partial class RoamArea
    {
        /// <summary>앉는 몸의 가운데(엉덩이)가 가구 앞 가장자리에서 들어간 깊이.</summary>
        public const float SeatInset = 0.24f;
        /// <summary>가구 모양이 차지한 칸보다 사방으로 작은 만큼.</summary>
        const float ShapeInset = 0.06f;
        /// <summary>HideoutProps.Furniture 가 그리는 방석과 이불의 윗면 높이.</summary>
        const float ChairTop = 0.52f, BedTop = 0.5f;
        /// <summary>손을 얹을 면이 이보다 멀면 팔이 닿지 않는다.</summary>
        const float WorkReach = 0.7f;

        /// <summary>앉을 자리 (자리 하나에 하나, 소파와 침대는 여럿).</summary>
        public readonly List<RoamStop> Seats = new List<RoamStop>();
        /// <summary>시설을 만지는 자리.</summary>
        public readonly List<RoamStop> Works = new List<RoamStop>();
        /// <summary>정해 둔 자리에만 멈추는 구역 (복도: 문 앞과 길 가운데에는 서지 않는다).</summary>
        public bool StopsOnly { get; private set; }

        static bool Named(ItemDefinition d, params string[] words)
        {
            string id = d.Id ?? "", name = (d.Name ?? "") + (d.ShortName ?? "");
            foreach (var w in words) if (id.Contains(w) || name.Contains(w)) return true;
            return false;
        }

        // 모양을 고르는 차례와 낱말은 HideoutProps.Furniture 와 같다
        static bool IsTable(ItemDefinition d) => IsRug(d) || Named(d, "table", "crate", "bench", "식탁", "탁자", "작업대");
        public static bool IsChair(ItemDefinition d) => d.Decor != null && !IsTable(d) && Named(d, "sofa", "chair", "소파", "의자");
        public static bool IsBed(ItemDefinition d) => d.Decor != null && !IsTable(d) && !IsChair(d) && Named(d, "cot", "bed", "침대");

        void AddSeats(RoomPlot r, GridInventory grid)
        {
            foreach (var it in grid.Items)
            {
                bool chair = IsChair(it.Def), bed = IsBed(it.Def);
                if (!chair && !bed) continue;
                var own = FurnitureMove.Footprint(r, it);
                FurnitureMove.Facing(r, (own.X0 + own.X1) * 0.5f, it.Rotated, out float fx, out float fz);
                float sx = own.X1 - own.X0, sz = own.Z1 - own.Z0;
                float depth = fx != 0f ? sx : sz, width = (fx != 0f ? sz : sx) - 2 * ShapeInset;
                if (chair)
                {
                    // 팔걸이 사이에 몸이 들어가야 한다
                    if (width < 0.8f) continue;
                    bool two = Named(it.Def, "sofa", "소파") && width > 1.6f;
                    float off = two ? (width - 0.36f) * 0.25f : 0f;
                    AddSeat(own, fx, fz, depth * 0.5f, off, ChairTop);
                    if (two) AddSeat(own, fx, fz, depth * 0.5f, -off, ChairTop);
                    continue;
                }
                // 침대는 긴 쪽 옆에 걸터앉는다 (머리·발 쪽에는 난간이 있다)
                bool alongX = sx >= sz;
                float half = (alongX ? sz : sx) * 0.5f, length = alongX ? sx : sz;
                foreach (float side in new[] { 1f, -1f })
                    foreach (float off in new[] { 0f, length * 0.2f })
                    {
                        int n = Seats.Count;
                        AddSeat(own, alongX ? 0f : side, alongX ? side : 0f, half, off, BedTop);
                        if (Seats.Count == n) continue;
                        // 베개의 자리는 HideoutProps.Furniture 와 같다: 가구 기준 왼쪽 끝이거나, 앞뒤로 길면 앞쪽 끝
                        var s = Seats[n];
                        bool across = fx != 0f ? alongX : !alongX;
                        s.HeadX = across ? fx : fz; s.HeadZ = across ? fz : -fx;
                        float far = length * 0.5f - ShapeInset - 0.26f;
                        s.Bed = true; s.PillowX = (own.X0 + own.X1) * 0.5f + s.HeadX * far; s.PillowZ = (own.Z0 + own.Z1) * 0.5f + s.HeadZ * far;
                        Seats[n] = s;
                    }
            }
        }

        /// <summary>own 의 가운데에서 (dx, dz) 쪽 가장자리, 옆으로 off 비킨 자리에 앉는다. 앞에서 걸어 들어올 수 없으면 그만둔다.</summary>
        void AddSeat(RoamRect own, float dx, float dz, float half, float off, float height)
        {
            float cx = (own.X0 + own.X1) * 0.5f - dz * off, cz = (own.Z0 + own.Z1) * 0.5f + dx * off;
            float at = half - ShapeInset - SeatInset, front = half + Body + 0.07f;
            var s = new RoamStop
            {
                X = cx + dx * front, Z = cz + dz * front, AtX = cx + dx * at, AtZ = cz + dz * at,
                Act = RoamAct.Sit, AtYaw = YawTo(dx, dz), Height = height, Reach = SeatInset, Own = own, Weight = 1f,
            };
            s.Yaw = s.AtYaw;
            float wantX = s.X, wantZ = s.Z;
            if (!Snap(ref s.X, ref s.Z, 0.2f) || Sq(s.X - wantX, s.Z - wantZ) > 0.2f * 0.2f) return;
            if (SlideFree(s.X, s.Z, s.AtX, s.AtZ, own)) Seats.Add(s);
        }

        /// <summary>시설 앞 양옆에서 한 걸음 다가서서 앞면에 손이 닿는 자리. 가운데는 플레이어가 쓰게 비운다.</summary>
        void AddWorks(StationPlot p)
        {
            float fwd = p.North ? -1f : 1f;
            foreach (float side in new[] { 1f, -1f })
                foreach (float dx in new[] { 0.7f, 0.64f, 0.58f })
                {
                    float x = p.X + side * dx, edge = float.MinValue, top = 0f;
                    foreach (var s in m_Solids)
                    {
                        if (s.X1 < x - 0.1f || s.X0 > x + 0.1f || Math.Abs((s.Z0 + s.Z1) * 0.5f - p.Z) > 0.9f) continue;
                        float e = ((p.North ? s.Z0 : s.Z1) - p.Z) * fwd;
                        if (e > edge) { edge = e; top = s.Top; }
                    }
                    float at = Math.Max(edge + Body + 0.04f, 0.62f);
                    if (edge == float.MinValue || at - edge > WorkReach || at > 1.2f) continue;
                    var w = new RoamStop
                    {
                        X = p.X + side, Z = p.Z + fwd * 1.1f, AtX = x, AtZ = p.Z + fwd * at, AtYaw = YawTo(0f, -fwd),
                        Act = RoamAct.Work, Height = top > 0f ? top : 0.9f, Reach = at - edge, Weight = 1f, Station = p.Type,
                    };
                    w.Yaw = w.AtYaw;
                    if (!Snap(ref w.X, ref w.Z, 0.3f) || !SlideFree(w.X, w.Z, w.AtX, w.AtZ, null)) continue;
                    Works.Add(w);
                    break;
                }
        }

        /// <summary>몸이 (x, z) 에 있을 때 벽과, own 말고 다른 가구에 닿지 않는지.</summary>
        bool FreeBut(float x, float z, RoamRect? own)
        {
            if (!Inside(x, z, Body)) return false;
            float r2 = (Body - Eps) * (Body - Eps);
            foreach (var s in m_Solids) if (s.Dist2(x, z) < r2 && !(own != null && Within(s, own.Value))) return false;
            // 시설 둘레에 넉넉히 잡은 네모(own 없음)는 만지러 다가설 때 들어가도 된다
            if (own != null) foreach (var s in m_Things) if (s.Dist2(x, z) < r2 && !Within(s, own.Value)) return false;
            return true;
        }

        static bool Within(RoamRect a, RoamRect b) => a.X0 > b.X0 - 0.03f && a.X1 < b.X1 + 0.03f && a.Z0 > b.Z0 - 0.03f && a.Z1 < b.Z1 + 0.03f;

        internal bool SlideFree(float ax, float az, float bx, float bz, RoamRect? own)
        {
            int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(Sq(bx - ax, bz - az)) / 0.05f));
            for (int i = 0; i <= n; i++)
                if (!FreeBut(ax + (bx - ax) * i / n, az + (bz - az) * i / n, own)) return false;
            return true;
        }

        /// <summary>own 에 앉았던 동료가 비켜 설, 사람(px, pz)에게서 떨어진 가장 가까운 자리.</summary>
        internal bool ExitFrom(RoamRect own, float x, float z, float px, float pz, out float ex, out float ez)
        {
            ex = ez = 0f;
            float best = float.MaxValue, room2 = Math.Min(0.6f * 0.6f, Sq(x - px, z - pz) * 0.96f);
            for (int c = 0; c < m_Allowed.Length; c++)
            {
                if (!m_Allowed[c]) continue;
                float cx = CX(c), cz = CZ(c), d = Sq(cx - x, cz - z);
                if (d >= best || d > 16f || Sq(cx - px, cz - pz) < 0.7f * 0.7f || RoamDoor.Segment2(px, pz, x, z, cx, cz) < room2 || !SlideFree(x, z, cx, cz, own)) continue;
                best = d;
                ex = cx;
                ez = cz;
            }
            return best < float.MaxValue;
        }

        /// <summary>집어 든 가구에는 앉지 않는다 (놓으면 구역을 새로 만든다).</summary>
        public void Lift(RoamRect own) => Seats.RemoveAll(s => Same(s.Own, own));

        internal static bool Same(RoamRect a, RoamRect b) =>
            Math.Abs(a.X0 - b.X0) < 0.01f && Math.Abs(a.X1 - b.X1) < 0.01f && Math.Abs(a.Z0 - b.Z0) < 0.01f && Math.Abs(a.Z1 - b.Z1) < 0.01f;

        /// <summary>
        /// 계단 앞과 작업 마당 어귀 사이의 복도. 문 앞 벽 쪽은 비우고, 문과 문 사이의 벽 앞에서만 멈춰 선다.
        /// </summary>
        public static RoamArea ForCorridor(FloorPlan p, IEnumerable<RoamRect> solids)
        {
            float half = HideoutLayout.CorridorWidth * 0.5f;
            var things = new List<RoamRect> { new RoamRect(p.CorridorX1 - 0.3f, -half, p.CorridorX1, half) };
            foreach (var r in p.Rooms)
                things.Add(new RoamRect(r.DoorX - 0.5f, Math.Min(r.DoorZ, r.DoorZ - r.Inward * 0.3f), r.DoorX + 0.5f, Math.Max(r.DoorZ, r.DoorZ - r.Inward * 0.3f)));
            var a = new RoamArea(new RoamRect(p.CorridorX0, -half, p.CorridorX1, half),
                new RoamRect(p.CorridorX0 - 1f, -half - 1f, p.CorridorX0 + 1.6f, half + 1f), p.CorridorX0 + 0.8f, 0f, solids, things) { StopsOnly = true };
            for (float x = p.CorridorX0 + 2f; x < p.CorridorX1 - 0.8f; x += 0.9f)
                foreach (float side in new[] { 1f, -1f })
                {
                    bool door = false;
                    foreach (var r in p.Rooms) door |= r.North == side > 0f && Math.Abs(r.DoorX - x) < 1.1f;
                    if (!door) a.AddStop(x, side * 0.9f, x, -side * half, 1f);
                }
            a.AddCorridorDay(p);
            return a;
        }
    }

    /// <summary>
    /// 두 구역을 잇는 문. 방 안쪽 자리에서 문을 지나 복도 자리까지의 꺾인 길이며, 지나는 동안에는 문에 멈춰 서지 않는다.
    /// </summary>
    public sealed class RoamDoor
    {
        public readonly RoamArea Inside, Outside;
        readonly float[] m_X, m_Z, m_S;

        /// <summary>길의 길이.</summary>
        public float Length => m_S[m_S.Length - 1];

        RoamDoor(RoamArea inside, RoamArea outside, float[] x, float[] z)
        {
            Inside = inside;
            Outside = outside;
            m_X = x;
            m_Z = z;
            m_S = new float[x.Length];
            for (int i = 1; i < x.Length; i++) m_S[i] = m_S[i - 1] + (float)Math.Sqrt((x[i] - x[i - 1]) * (x[i] - x[i - 1]) + (z[i] - z[i - 1]) * (z[i] - z[i - 1]));
        }

        static RoamDoor Make(RoamArea inside, RoamArea outside, float ax, float az, float x1, float z1, float x2, float z2, float bx, float bz)
        {
            if (inside == null || outside == null || !inside.Snap(ref ax, ref az, 0.5f) || !outside.Snap(ref bx, ref bz, 0.5f)) return null;
            var d = new RoamDoor(inside, outside, new[] { ax, x1, x2, bx }, new[] { az, z1, z2, bz });
            // 문을 지나는 길에 가구가 걸치면 나가지 않는다
            for (float s = 0f; s <= d.Length; s += 0.05f)
            {
                d.At(s, out float x, out float z);
                if (!inside.Solidless(x, z) || !outside.Solidless(x, z)) return null;
            }
            return d;
        }

        /// <summary>방 문. 길이 막혀 있으면 null.</summary>
        public static RoamDoor ForRoom(RoomPlot r, RoamArea room, RoamArea corridor) =>
            Make(room, corridor, r.DoorX, r.DoorZ + r.Inward * (RoamArea.DoorDeep + 0.1f), r.DoorX, r.DoorZ + r.Inward * 0.45f,
                r.DoorX, r.DoorZ - r.Inward * 0.35f, r.DoorX, r.DoorZ - r.Inward * 0.95f);

        /// <summary>작업 마당 어귀.</summary>
        public static RoamDoor ForHall(FloorPlan p, RoamArea hall, RoamArea corridor) =>
            Make(hall, corridor, p.HallX0 + 1.6f, 0f, p.HallX0 + 0.5f, 0f, p.HallX0 - 0.3f, 0f, p.HallX0 - 0.9f, 0f);

        /// <summary>안쪽 끝에서 s 미터 나온 자리.</summary>
        public void At(float s, out float x, out float z)
        {
            int i = 1;
            while (i < m_S.Length - 1 && s > m_S[i]) i++;
            float len = m_S[i] - m_S[i - 1], t = len > 0.0001f ? Math.Max(0f, Math.Min(1f, (s - m_S[i - 1]) / len)) : 1f;
            x = m_X[i - 1] + (m_X[i] - m_X[i - 1]) * t;
            z = m_Z[i - 1] + (m_Z[i] - m_Z[i - 1]) * t;
        }

        /// <summary>점에서 이 길까지의 거리 제곱.</summary>
        public float Dist2(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 1; i < m_X.Length; i++) best = Math.Min(best, Segment2(x, z, m_X[i - 1], m_Z[i - 1], m_X[i], m_Z[i]));
            return best;
        }

        internal static float Segment2(float x, float z, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz;
            float t = l2 > 1e-8f ? Math.Max(0f, Math.Min(1f, ((x - ax) * dx + (z - az) * dz) / l2)) : 0f;
            float ex = ax + dx * t - x, ez = az + dz * t - z;
            return ex * ex + ez * ez;
        }
    }

    public sealed partial class RoamArea
    {
        /// <summary>몸이 실제 충돌체와 가구에 닿지 않는지 (문 앞인지는 따지지 않는다).</summary>
        internal bool Solidless(float x, float z) => Free(m_Solids, x, z, Body) && Free(DoorThings(), x, z, Body);

        /// <summary>문을 지나는 길에서 피할 가구. 복도의 네모는 서지 않을 곳을 표시한 것이라 뺀다.</summary>
        List<RoamRect> DoorThings() => StopsOnly ? s_None : m_Things;
        static readonly List<RoamRect> s_None = new List<RoamRect>();
    }

    /// <summary>앉기, 시설 만지기, 복도로 나가 거닐기.</summary>
    public sealed partial class CompanionRoamer
    {
        enum Phase { None, Turn, In, Hold, Out }
        enum Goal { None, Act, Door }

        /// <summary>한 복도에 함께 나와 있을 수 있는 동료 수.</summary>
        public const int MaxStrollers = 2;
        /// <summary>문에서 이보다 먼 복도까지는 가지 않는다.</summary>
        const float StrollRange = 9f;
        /// <summary>문을 지날 때 플레이어가 이 안에 들면 서두르고, 플레이어 반대쪽으로 비킨다.</summary>
        const float MakeWay = 3.5f, HurrySpeed = 1.5f;
        const float SitTime = 1.6f, WorkTime = 0.9f;

        RoamArea m_Home;
        RoamDoor m_Door;
        Phase m_Phase;
        Goal m_Goal;
        RoamStop m_Act;
        /// <summary>몸짓으로 옮겨 가는 움직임: 처음 자리, 끝 자리, 나아간 정도, 처음과 끝의 자세 세기.</summary>
        float m_M0X, m_M0Z, m_M1X, m_M1Z, m_T, m_W0, m_W1, m_W;
        bool m_MustLeave;
        float m_ActWait = 3f, m_OutWait, m_Patience, m_Hands, m_S;
        int m_Along, m_StrollLeft;

        /// <summary>지금 하는 몸짓 (걷거나 그냥 서 있으면 None).</summary>
        public RoamAct Act => m_Phase == Phase.None || m_Phase == Phase.Turn ? RoamAct.None : m_Act.Act;
        /// <summary>앉은 정도 (0 = 서 있음, 1 = 다 앉음).</summary>
        public float SitWeight => Act == RoamAct.Sit ? m_W : 0f;
        /// <summary>두 손을 시설에 얹은 정도.</summary>
        public float WorkWeight => m_Hands;
        /// <summary>앉는 면 또는 만지는 면의 높이, 몸 가운데에서 그 면까지의 거리.</summary>
        public float ActHeight => m_Act.Height;
        public float ActReach => m_Act.Reach;
        /// <summary>앉거나 만지는 가구·시설의 네모와 자리.</summary>
        public RoamStop ActStop => m_Act;
        /// <summary>앉은 채 플레이어 쪽으로 돌린 고개 (몸 기준 도).</summary>
        public float LookYaw { get; private set; }
        /// <summary>문을 지나는 중인지.</summary>
        public bool Crossing { get; private set; }
        /// <summary>제 구역 밖(복도)에 나와 있는지.</summary>
        public bool Away => Area != m_Home;
        public RoamArea Home => m_Home;

        /// <summary>복도로 나가는 문을 알려 준다 (없으면 null: 제 구역에만 머문다).</summary>
        public void SetDoor(RoamDoor door) => m_Door = door;

        // ── 다른 동료와의 사이 ──

        bool In(RoamArea a) => Area == a || Crossing && (m_Door.Inside == a || m_Door.Outside == a);

        internal bool Shares(CompanionRoamer o) => o != this && (o.In(Area) || Crossing && (o.In(m_Door.Inside) || o.In(m_Door.Outside)));

        /// <summary>점에서 이 동료가 쓰고 있는 자리(문을 지나는 길, 앉으러 가는 길까지)까지의 거리 제곱.</summary>
        internal float ClaimDist2(float x, float z)
        {
            float d = Sq(x - X, z - Z);
            if (Crossing) d = Math.Min(d, m_Door.Dist2(x, z));
            else if (m_Phase == Phase.In || m_Phase == Phase.Hold || m_Phase == Phase.Out)
            {
                d = Math.Min(d, RoamDoor.Segment2(x, z, m_M0X, m_M0Z, m_M1X, m_M1Z));
                d = Math.Min(d, Sq(x - m_Act.X, z - m_Act.Z));
            }
            return d;
        }

        bool NearOthers(float x, float z, IReadOnlyList<CompanionRoamer> others)
        {
            if (others == null) return false;
            const float S2 = RoamArea.Separation * RoamArea.Separation;
            foreach (var o in others) if (Shares(o) && o.ClaimDist2(x, z) < S2) return true;
            return false;
        }

        // ── 고르기 ──

        void DropPath()
        {
            m_Blocked = 0f;
            m_Path.Clear();
            m_Next = 0;
            m_Goal = Goal.None;
        }

        bool FarFromDoor(RoamStop s)
        {
            if (m_Door == null) return false;
            m_Door.At(m_Door.Length, out float x, out float z);
            return Sq(s.X - x, s.Z - z) > StrollRange * StrollRange;
        }

        bool ChooseLife(IReadOnlyList<CompanionRoamer> others)
        {
            m_Goal = Goal.None;
            if (Away && --m_StrollLeft < 0 && GoDoor(others)) return true;
            if (ChooseDay(others)) return true;
            if (Away || Part == DayPart.Night) return false;
            if (m_Door != null && m_OutWait <= 0f && m_Rng.NextDouble() < 0.4 && GoDoor(others)) return true;
            var acts = m_Station != null ? Area.Works : Area.Seats;
            return acts.Count > 0 && m_ActWait <= 0f && m_Rng.NextDouble() < 0.5 && GoAct(acts, others);
        }

        bool GoAct(List<RoamStop> acts, IReadOnlyList<CompanionRoamer> others)
        {
            int first = m_Rng.Next(acts.Count);
            for (int i = 0; i < acts.Count; i++)
            {
                var s = acts[(first + i) % acts.Count];
                if (s.Act == RoamAct.Work && s.Station != m_Station) continue;
                if (Taken(s, others) || NearOthers(s.AtX, s.AtZ, others) || !Area.Path(this, s.X, s.Z, others, m_Path)) continue;
                m_Next = 0;
                m_Act = s;
                m_Goal = Goal.Act;
                m_RestYaw = s.AtYaw;
                if (!Walking) Arrive();
                return true;
            }
            return false;
        }

        bool GoDoor(IReadOnlyList<CompanionRoamer> others)
        {
            if (m_Door == null || !Away && Strollers(others) >= MaxStrollers) return false;
            m_Door.At(Away ? m_Door.Length : 0f, out float x, out float z);
            if (Taken(new RoamStop { X = x, Z = z }, others) || !Area.Path(this, x, z, others, m_Path)) return false;
            m_Next = 0;
            m_Goal = Goal.Door;
            if (!Walking) Arrive();
            return true;
        }

        int Strollers(IReadOnlyList<CompanionRoamer> others)
        {
            int n = 0;
            if (others != null) foreach (var o in others) if (o != this && o.m_Door != null && o.m_Door.Outside == m_Door.Outside && (o.Away || o.Crossing)) n++;
            return n;
        }

        // ── 문 지나기 ──

        /// <summary>문 앞에 이르렀다: 길이 비면 지나가고, 오래 막히면 그만둔다.</summary>
        void KnockDoor(float dt, float px, float pz, IReadOnlyList<CompanionRoamer> others)
        {
            Speed = 0f;
            m_Patience -= dt;
            if (m_Door != null && m_Door.Dist2(px, pz) > 1.5f * 1.5f && (Away || Strollers(others) < MaxStrollers))
            {
                Crossing = true;
                bool clear = true;
                for (float s = 0f; clear && s < m_Door.Length + 0.1f; s += 0.1f)
                {
                    m_Door.At(Math.Min(s, m_Door.Length), out float x, out float z);
                    clear = !NearOthers(x, z, others);
                }
                if (clear)
                {
                    m_Goal = Goal.None;
                    m_Along = Away ? -1 : 1;
                    m_S = Away ? m_Door.Length : 0f;
                    return;
                }
                Crossing = false;
            }
            if (m_Patience > 0f) return;
            m_Goal = Goal.None;
            m_Wait = 1f;
            if (!Away) m_OutWait = 10f;
        }

        void Cross(float dt, float px, float pz)
        {
            float d2 = Sq(px - X, pz - Z);
            bool near = d2 < MakeWay * MakeWay;
            if (near)
            {
                // 문을 막고 서지 않는다: 플레이어에게서 먼 쪽 끝으로 비킨다
                m_Door.At(0f, out float ix, out float iz);
                m_Door.At(m_Door.Length, out float ox, out float oz);
                double di = Math.Sqrt(Sq(px - ix, pz - iz)), dout = Math.Sqrt(Sq(px - ox, pz - oz));
                if (Math.Abs(di - dout) > 0.6) m_Along = di > dout ? -1 : 1;
            }
            float end = m_Along > 0 ? m_Door.Length : 0f;
            m_Door.At(Clamp(m_S + m_Along * 0.1f, 0f, m_Door.Length), out float tx, out float tz);
            if (Sq(tx - X, tz - Z) > 1e-6f)
            {
                float want = RoamArea.YawTo(tx - X, tz - Z);
                Turn(want, dt, near ? 12f : 6f);
                if (Math.Abs(Wrap(want - Yaw)) > 60f) { Speed = 0f; return; }
            }
            Speed = Math.Min(near ? HurrySpeed : WalkSpeed, Speed + 4f * dt);
            float s = m_S + m_Along * Speed * dt;
            bool done = m_Along > 0 ? s >= end : s <= end;
            if (done) s = end;
            m_Door.At(s, out float x, out float z);
            // 플레이어의 몸을 밀고 지나가지 않는다
            if (Sq(px - x, pz - z) < 0.62f * 0.62f && Sq(px - x, pz - z) < d2) { Speed = 0f; return; }
            m_S = s;
            X = x;
            Z = z;
            if (!done) return;
            Crossing = false;
            Speed = 0f;
            m_RestYaw = Yaw;
            m_Wait = 0.1f;
            bool was = Away;
            Area = m_Along > 0 ? m_Door.Outside : m_Door.Inside;
            if (Away && !was) m_StrollLeft = 2 + m_Rng.Next(3);
            if (!Away) m_OutWait = 40f + 60f * (float)m_Rng.NextDouble();
        }

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        // ── 앉기와 만지기 ──

        /// <summary>몸짓을 한 틀 잇는다. 거짓이면 몸짓이 없으니 여느 걸음을 한다.</summary>
        bool Perform(float dt, float px, float pz, IReadOnlyList<CompanionRoamer> others)
        {
            float dx = px - X, dz = pz - Z, pd = (float)Math.Sqrt(dx * dx + dz * dz);
            bool near = !Asleep && pd < (Watching ? WatchRelease : WatchRange);
            float hands = 0f, look = 0f;
            switch (m_Phase)
            {
                case Phase.Turn:
                    if (near) { m_Phase = Phase.None; return false; }
                    Speed = 0f;
                    Turn(m_Act.AtYaw, dt, 5f);
                    m_Patience -= dt;
                    if (m_Patience < 0f) { m_Phase = Phase.None; m_Wait = 0.5f; return false; }
                    if (Math.Abs(Wrap(m_Act.AtYaw - Yaw)) > 6f || !SlideClear(others)) return true;
                    Yaw = m_Act.AtYaw;
                    Move(Phase.In, m_Act.AtX, m_Act.AtZ, 1f);
                    return true;
                case Phase.In:
                    Watching = false;
                    Turn(m_Act.AtYaw, dt, 5f);
                    if (!Slide(dt)) break;
                    m_Phase = Phase.Hold;
                    m_Wait = HoldTime();
                    break;
                case Phase.Hold:
                    Speed = 0f;
                    if (near)
                    {
                        // 앉은 채 고개를 돌리고, 시설을 만지던 손은 놓고 돌아본다
                        Watching = true;
                        float to = RoamArea.YawTo(dx, dz);
                        if (m_Act.Act == RoamAct.Sit) look = Clamp(Wrap(to - Yaw), -80f, 80f);
                        else Turn(to, dt, 4f);
                        m_Wait = Math.Max(m_Wait, 1f);
                        break;
                    }
                    Watching = false;
                    if (m_Act.Act == RoamAct.Work)
                    {
                        Turn(m_Act.AtYaw, dt, 4f);
                        if (Math.Abs(Wrap(m_Act.AtYaw - Yaw)) < 10f) hands = 1f;
                    }
                    else if (m_Act.Act != RoamAct.Sit) Turn(m_Act.AtYaw, dt, 4f);
                    m_Wait -= dt;
                    if (m_Wait > 0f) break;
                    hands = 0f;
                    if (m_Hands <= 0f && m_Sleep <= 0f) Move(Phase.Out, m_Act.X, m_Act.Z, 0f);
                    break;
                case Phase.Out:
                    Watching = false;
                    // 일어서려는 앞에 플레이어가 와 서면 다시 앉는다
                    if (!m_MustLeave && m_Act.Act == RoamAct.Sit && m_W > 0.4f && Sq(px - m_M1X, pz - m_M1Z) < 0.9f * 0.9f) { Move(Phase.In, m_Act.AtX, m_Act.AtZ, 1f); break; }
                    if (!Slide(dt)) break;
                    m_Phase = Phase.None;
                    m_MustLeave = false;
                    m_RestYaw = Yaw;
                    m_Wait = 0.4f + (float)m_Rng.NextDouble();
                    m_ActWait = m_Act.Act == RoamAct.Sit ? 15f + 20f * (float)m_Rng.NextDouble() : 8f + 10f * (float)m_Rng.NextDouble();
                    break;
            }
            m_Hands = Clamp(m_Hands + Clamp(hands - m_Hands, -3f * dt, 2.5f * dt), 0f, 1f);
            LookYaw += (look - LookYaw) * (1f - (float)Math.Exp(-dt * 4f));
            return true;
        }

        bool SlideClear(IReadOnlyList<CompanionRoamer> others)
        {
            for (int i = 0; i <= 4; i++)
                if (NearOthers(X + (m_Act.AtX - X) * i / 4f, Z + (m_Act.AtZ - Z) * i / 4f, others)) return false;
            return true;
        }

        void Move(Phase phase, float x, float z, float weight)
        {
            m_Phase = phase;
            m_M0X = X;
            m_M0Z = Z;
            m_M1X = x;
            m_M1Z = z;
            m_W0 = m_W;
            m_W1 = weight;
            m_T = 0f;
        }

        /// <summary>몸을 옮기고 자세를 바꾼다. 앉을 때는 먼저 다가가서 낮추고, 일어설 때는 먼저 일어서서 나온다. 다 되면 참.</summary>
        bool Slide(float dt)
        {
            bool sit = m_Act.Act == RoamAct.Sit;
            // 멀리 비켜야 하면 걸음 빠르기를 넘지 않게 그만큼 더 걸린다
            float len = (float)Math.Sqrt(Sq(m_M1X - m_M0X, m_M1Z - m_M0Z));
            float time = Math.Max(sit ? SitTime : WorkTime, len * 1.5f / (0.8f * WalkSpeed));
            m_T = Math.Min(1f, m_T + dt / time);
            bool enter = m_W1 > m_W0;
            float q = Smooth(enter ? m_T / 0.8f : (m_T - 0.2f) / 0.8f);
            m_W = m_W0 + (m_W1 - m_W0) * Smooth(enter ? (m_T - 0.35f) / 0.65f : m_T / 0.6f);
            float x = m_M0X + (m_M1X - m_M0X) * q, z = m_M0Z + (m_M1Z - m_M0Z) * q;
            Speed = Math.Min(WalkSpeed, (float)Math.Sqrt(Sq(x - X, z - Z)) / dt) * (1f - m_W);
            X = x;
            Z = z;
            if (m_T < 1f) return false;
            Speed = 0f;
            return true;
        }

        static float Smooth(float t) { t = Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }

        // ── 가구가 바뀔 때 ──

        /// <summary>플레이어가 own 자리의 가구를 집었다: 거기 앉아 있거나 앉으러 가던 동료는 일어나 비켜 선다.</summary>
        public void LiftSeat(RoamRect own, float px, float pz)
        {
            if (m_Goal == Goal.Act && RoamArea.Same(m_Act.Own, own)) { DropPath(); m_Wait = 1f; }
            if (m_Phase != Phase.None && m_Act.Act == RoamAct.Sit && RoamArea.Same(m_Act.Own, own)) StandUp(px, pz);
        }

        void StandUp(float px, float pz)
        {
            if (m_Phase == Phase.Turn) { m_Phase = Phase.None; m_Wait = 1f; return; }
            if (!Area.ExitFrom(m_Act.Own, X, Z, px, pz, out float x, out float z)) { x = m_Act.X; z = m_Act.Z; }
            Move(Phase.Out, x, z, 0f);
            m_MustLeave = true;
        }

        /// <summary>
        /// 제 구역의 가구가 바뀌어 새로 만든 구역으로 갈아탄다. 앉은 가구가 그대로면 계속 앉아 있고, 아니면 일어난다.
        /// 서 있던 자리가 막혔으면 가장 가까운 자리로 옮겨지므로, 부르는 쪽이 걸어서 메운다.
        /// </summary>
        public void Refit(RoamArea area, RoamDoor door, float px, float pz)
        {
            bool away = Away;
            if (Crossing && door != null)
            {
                // 복도 쪽 끝은 그대로이므로 거기서부터 잰 거리를 지킨다
                m_S = Clamp(door.Length - (m_Door.Length - m_S), 0f, door.Length);
                door.At(m_S, out float cx, out float cz);
                X = cx;
                Z = cz;
                if (!away) Area = area;
                m_Home = area;
                m_Door = door;
                return;
            }
            m_Home = area;
            m_Door = door;
            if (away && !Crossing) { DropPath(); return; }
            Crossing = false;
            Area = area;
            DropPath();
            m_CanWalk = true;
            if (m_Phase != Phase.None && m_Act.Act != RoamAct.Sit)
            {
                // 기대거나 이야기하던 중이면 그 자리에서 그만둔다
                m_Phase = Phase.None;
                m_W = m_Hands = 0f;
            }
            if (m_Phase == Phase.In || m_Phase == Phase.Hold)
            {
                foreach (var s in area.Seats)
                    if (RoamArea.Same(s.Own, m_Act.Own) && Sq(s.AtX - m_Act.AtX, s.AtZ - m_Act.AtZ) < 0.0004f) { m_Act = s; return; }
                StandUp(px, pz);
                return;
            }
            if (m_Phase == Phase.Out)
            {
                if (!area.Allowed(m_M1X, m_M1Z)) StandUp(px, pz);
                return;
            }
            m_Phase = Phase.None;
            m_W = 0f;
            float x = X, z = Z;
            if (area.Allowed(x, z)) return;
            m_CanWalk = area.Snap(ref x, ref z, 0.6f) || area.Snap(ref x, ref z, 100f);
            X = x;
            Z = z;
        }

        /// <summary>개발용: 곧바로 그 몸짓을 하는 모습으로 둔다 (화면 확인). 자리가 없으면 거짓.</summary>
        public bool TestAct(RoamAct act, int index)
        {
            var l = new List<RoamStop>();
            foreach (var s in act == RoamAct.Sit ? Area.Seats : Area.Works) if (act == RoamAct.Sit || s.Station == m_Station) l.Add(s);
            if (Crossing || l.Count == 0) return false;
            DropPath();
            m_Act = l[index % l.Count];
            X = m_M0X = m_Act.X;
            Z = m_M0Z = m_Act.Z;
            Yaw = m_Act.AtYaw;
            m_W = 0f;
            Move(Phase.In, m_Act.AtX, m_Act.AtZ, 1f);
            return true;
        }

        /// <summary>개발용: 곧 복도로 나서게 한다.</summary>
        public void TestOut()
        {
            if (m_Door == null || Away || Crossing || m_Phase != Phase.None) return;
            DropPath();
            m_Door.At(0f, out float x, out float z);
            X = x;
            Z = z;
            m_Wait = 0f;
            m_Goal = Goal.Door;
            m_Patience = 8f;
        }
    }
}
