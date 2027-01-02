using System;
using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Progress
{
    /// <summary>위에서 본 축에 나란한 네모 (미터, x·z 평면).</summary>
    public struct RoamRect
    {
        public float X0, Z0, X1, Z1;
        /// <summary>윗면의 높이 (모르면 0). 손을 얹을 높이를 정할 때만 쓴다.</summary>
        public float Top;

        public RoamRect(float x0, float z0, float x1, float z1, float top = 0f) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Top = top; }

        /// <summary>점에서 네모까지의 거리 제곱 (안이면 0).</summary>
        public float Dist2(float x, float z)
        {
            float dx = x < X0 ? X0 - x : x > X1 ? x - X1 : 0f;
            float dz = z < Z0 ? Z0 - z : z > Z1 ? z - Z1 : 0f;
            return dx * dx + dz * dz;
        }
    }

    /// <summary>동료가 멈춰 설 자리와 그때 바라볼 방향.</summary>
    public struct RoamStop
    {
        public float X, Z, Yaw;
        /// <summary>자리 고르기의 무게.</summary>
        public float Weight;
        /// <summary>작업 마당의 시설 앞이면 그 시설.</summary>
        public StationType? Station;
        /// <summary>여기 이르러 앉거나 만지면 그 몸짓 (CompanionRoam.Life.cs). 아래 값은 몸짓이 있을 때만 쓴다.</summary>
        public RoamAct Act;
        /// <summary>몸짓을 하는 동안의 자리와 바라보는 방향. 몸은 (X, Z) 에서 이 자리로 옮겨 간다.</summary>
        public float AtX, AtZ, AtYaw;
        /// <summary>앉는 면 또는 손을 얹을 면의 높이, 몸 가운데에서 만질 면까지의 거리.</summary>
        public float Height, Reach;
        /// <summary>앉는 가구가 차지한 네모.</summary>
        public RoamRect Own;
        /// <summary>누울 수 있는 침대인지, 베개의 가운데와 머리가 향하는 쪽 (길이 1). 몸은 걸터앉은 자리에 그대로 있고 그리는 모습만 눕는다.</summary>
        public bool Bed;
        public float PillowX, PillowZ, HeadX, HeadZ;
    }

    /// <summary>
    /// 동료가 돌아다닐 수 있는 한 구역(개인 방 하나 또는 작업 마당). 0.1미터 칸으로 나눠
    /// 벽·가구에 닿지 않고, 문 앞을 비우며, 그 자리에 서 있어도 플레이어의 길이 끊기지 않는 칸만 남긴다.
    /// </summary>
    public sealed partial class RoamArea
    {
        public const float Cell = 0.1f;
        /// <summary>동료와 플레이어의 몸 반지름 (충돌체와 같다).</summary>
        public const float Body = 0.28f;
        /// <summary>동료끼리의 가운데 거리 아래 끝. 둘 사이로 플레이어가 지나갈 수 있는 너비다.</summary>
        public const float Separation = 1.3f;
        /// <summary>되찾은 방의 벽이 방 안쪽으로 들어온 두께.</summary>
        public const float RoomWall = 0.15f;
        /// <summary>문 가운데에서 이만큼 옆, 이만큼 안쪽까지는 동료가 들어가지 않는다.</summary>
        public const float DoorSide = 1.0f, DoorDeep = 1.1f;
        /// <summary>
        /// 동료 뒤에 남는 이보다 얕은 틈(시설 사이 따위)은 끊긴 길로 보지 않는다. 그 안의 플레이어는 동료가
        /// 멈춰 서는 거리보다 훨씬 가까워서, 플레이어가 있는 동안에는 동료가 그 앞까지 오지 않는다.
        /// </summary>
        const float Pocket = 1.6f;
        const float Eps = 0.0005f;

        readonly RoamRect m_Bounds, m_Door;
        readonly float m_SeedX, m_SeedZ;
        readonly List<RoamRect> m_Solids = new List<RoamRect>();
        readonly List<RoamRect> m_Things = new List<RoamRect>();
        readonly int m_W, m_H;
        readonly bool[] m_Allowed;
        readonly int[] m_From, m_Queue;

        public readonly List<RoamStop> Stops = new List<RoamStop>();

        /// <summary>bounds 는 벽 안쪽 면, door 는 비워 둘 문 앞, solids 는 실제 충돌체, things 는 동료만 피하는 가구 자리.</summary>
        public RoamArea(RoamRect bounds, RoamRect door, float seedX, float seedZ, IEnumerable<RoamRect> solids, IEnumerable<RoamRect> things)
        {
            m_Bounds = bounds;
            m_Door = door;
            m_SeedX = seedX;
            m_SeedZ = seedZ;
            if (solids != null) foreach (var s in solids) if (Touches(s, bounds)) m_Solids.Add(s);
            if (things != null) m_Things.AddRange(things);
            m_W = Math.Max(1, (int)Math.Ceiling((bounds.X1 - bounds.X0) / Cell - 0.01f));
            m_H = Math.Max(1, (int)Math.Ceiling((bounds.Z1 - bounds.Z0) / Cell - 0.01f));
            m_Allowed = new bool[m_W * m_H];
            m_From = new int[m_W * m_H];
            m_Queue = new int[m_W * m_H];
            for (int c = 0; c < m_Allowed.Length; c++) m_Allowed[c] = Clear(CX(c), CZ(c));
            // 플레이어 몸을 빠듯하게 볼 때와 넉넉하게 볼 때 (충돌 여유 포함) 모두 길이 이어져야 한다
            KeepPassage(Body + 0.01f);
            KeepPassage(Body + 0.08f);
        }

        static bool Touches(RoamRect a, RoamRect b) => a.X0 < b.X1 && b.X0 < a.X1 && a.Z0 < b.Z1 && b.Z0 < a.Z1;

        float CX(int c) => m_Bounds.X0 + (c % m_W + 0.5f) * Cell;
        float CZ(int c) => m_Bounds.Z0 + (c / m_W + 0.5f) * Cell;

        int CellOf(float x, float z)
        {
            int i = (int)Math.Floor((x - m_Bounds.X0) / Cell), j = (int)Math.Floor((z - m_Bounds.Z0) / Cell);
            return i < 0 || j < 0 || i >= m_W || j >= m_H ? -1 : j * m_W + i;
        }

        bool Inside(float x, float z, float r) =>
            x >= m_Bounds.X0 + r - Eps && x <= m_Bounds.X1 - r + Eps && z >= m_Bounds.Z0 + r - Eps && z <= m_Bounds.Z1 - r + Eps;

        static bool Free(List<RoamRect> l, float x, float z, float r)
        {
            float r2 = (r - Eps) * (r - Eps);
            foreach (var s in l) if (s.Dist2(x, z) < r2) return false;
            return true;
        }

        /// <summary>벽·가구에 몸이 닿지 않고 문 앞이 아닌 점인지.</summary>
        public bool Clear(float x, float z) =>
            Inside(x, z, Body) && !(x > m_Door.X0 && x < m_Door.X1 && z > m_Door.Z0 && z < m_Door.Z1)
            && Free(m_Solids, x, z, Body) && Free(m_Things, x, z, Body);

        /// <summary>동료가 있어도 되는 점인지 (길 막음까지 따짐).</summary>
        public bool Allowed(float x, float z)
        {
            int c = CellOf(x, z);
            return c >= 0 && m_Allowed[c];
        }

        // ── 길 막지 않기 ──

        /// <summary>그 칸에 동료가 서 있을 때 문에서 갈 수 있던 자리가 끊기면, 그 칸을 뺀다.</summary>
        void KeepPassage(float r)
        {
            int n = m_W * m_H;
            var open = new bool[n];
            for (int c = 0; c < n; c++) open[c] = Inside(CX(c), CZ(c), r) && Free(m_Solids, CX(c), CZ(c), r);
            int seed = Nearest(open, m_SeedX, m_SeedZ, 0.8f);
            if (seed < 0) return;
            var seen = new int[n];
            int mark = 1;
            Flood(open, seen, mark, seed, -1, 0f);
            var reach = new bool[n];
            for (int c = 0; c < n; c++) reach[c] = seen[c] == mark;

            float block = r + Body;
            for (int c = 0; c < n; c++)
            {
                if (!m_Allowed[c]) continue;
                // 둘레가 훤히 트인 칸은 따질 것도 없다
                float wide = block + 0.2f + r;
                if (Inside(CX(c), CZ(c), wide) && Free(m_Solids, CX(c), CZ(c), wide)) continue;
                mark++;
                // 둘레의 빈 칸 가운데 멀리 이어지는 덩이가 하나뿐이면 돌아갈 길이 있다. 여럿일 때만 전체를 따져 본다.
                float x = CX(c), z = CZ(c), keep = block + Pocket;
                if (OneWayOut(reach, seen, mark, c, seed, block, block + 0.2f, false)) continue;
                mark++;
                if (OneWayOut(reach, seen, mark, c, seed, block, keep, true)) continue;
                mark++;
                Flood(reach, seen, mark, seed, c, block);
                for (int k = 0; k < n; k++)
                {
                    if (!reach[k] || seen[k] == mark) continue;
                    float dx = CX(k) - x, dz = CZ(k) - z;
                    if (dx * dx + dz * dz > keep * keep) { m_Allowed[c] = false; break; }
                }
            }
        }

        bool Blocked(int k, int center, float r)
        {
            if (center < 0) return false;
            float dx = (k % m_W - center % m_W) * Cell, dz = (k / m_W - center / m_W) * Cell;
            return dx * dx + dz * dz < r * r;
        }

        void Flood(bool[] open, int[] seen, int mark, int seed, int center, float block)
        {
            if (Blocked(seed, center, block)) return;
            int head = 0, tail = 0;
            m_Queue[tail++] = seed;
            seen[seed] = mark;
            while (head < tail)
            {
                int c = m_Queue[head++], i = c % m_W;
                for (int d = 0; d < 4; d++)
                {
                    int k = d == 0 ? (i > 0 ? c - 1 : -1) : d == 1 ? (i < m_W - 1 ? c + 1 : -1) : d == 2 ? c - m_W : c + m_W;
                    if (k < 0 || k >= open.Length || !open[k] || seen[k] == mark || Blocked(k, center, block)) continue;
                    seen[k] = mark;
                    m_Queue[tail++] = k;
                }
            }
        }

        /// <summary>block 과 outer 사이 고리 안의 빈 칸이 한 덩이 이하인지. onlyFar 면 바깥 끝에 닿는 덩이만 세고, 문(seed)이 얕은 틈에 갇혀도 거짓.</summary>
        bool OneWayOut(bool[] open, int[] seen, int mark, int center, int seed, float block, float outer, bool onlyFar)
        {
            if (Blocked(seed, center, block)) return false;
            float edge = outer - 1.5f * Cell;
            int ci = center % m_W, cj = center / m_W, span = (int)Math.Ceiling(outer / Cell), arcs = 0;
            for (int j = Math.Max(0, cj - span); j <= Math.Min(m_H - 1, cj + span); j++)
                for (int i = Math.Max(0, ci - span); i <= Math.Min(m_W - 1, ci + span); i++)
                {
                    int s = j * m_W + i;
                    if (!open[s] || seen[s] == mark || Blocked(s, center, block) || !Blocked(s, center, outer)) continue;
                    bool far = !onlyFar, door = false;
                    int head = 0, tail = 0;
                    m_Queue[tail++] = s;
                    seen[s] = mark;
                    while (head < tail)
                    {
                        int c = m_Queue[head++], x = c % m_W;
                        if (!far && !Blocked(c, center, edge)) far = true;
                        if (c == seed) door = true;
                        for (int d = 0; d < 4; d++)
                        {
                            int k = d == 0 ? (x > 0 ? c - 1 : -1) : d == 1 ? (x < m_W - 1 ? c + 1 : -1) : d == 2 ? c - m_W : c + m_W;
                            if (k < 0 || k >= open.Length || !open[k] || seen[k] == mark || Blocked(k, center, block) || !Blocked(k, center, outer)) continue;
                            seen[k] = mark;
                            m_Queue[tail++] = k;
                        }
                    }
                    if (far ? ++arcs > 1 : door) return false;
                }
            return true;
        }

        int Nearest(bool[] ok, float x, float z, float within)
        {
            int best = -1;
            float bd = within * within;
            for (int c = 0; c < ok.Length; c++)
            {
                if (!ok[c]) continue;
                float dx = CX(c) - x, dz = CZ(c) - z, d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        // ── 자리와 길 ──

        /// <summary>(x, z) 에서 가장 가까운, 동료가 있어도 되는 점. within 안에 없으면 거짓.</summary>
        public bool Snap(ref float x, ref float z, float within)
        {
            int c = Nearest(m_Allowed, x, z, within);
            if (c < 0) return false;
            x = CX(c);
            z = CZ(c);
            return true;
        }

        /// <summary>아무 데나 한 자리.</summary>
        public bool RandomPoint(Random rng, out float x, out float z)
        {
            x = z = 0f;
            for (int t = 0; t < 40; t++)
            {
                int c = rng.Next(m_Allowed.Length);
                if (!m_Allowed[c]) continue;
                x = CX(c);
                z = CZ(c);
                return true;
            }
            return false;
        }

        static bool Crowded(float x, float z, float fromX, float fromZ, IReadOnlyList<CompanionRoamer> others, CompanionRoamer self)
        {
            if (others == null) return false;
            foreach (var o in others)
            {
                if (!self.Shares(o)) continue;
                float d2 = o.ClaimDist2(x, z);
                // 걸을 때보다 조금 넉넉히 비켜 가고, 이미 가까이 있던 상대에게서는 멀어지는 쪽만 허락한다
                const float room = Separation + 0.05f;
                if (d2 < room * room && d2 < o.ClaimDist2(fromX, fromZ)) return true;
            }
            return false;
        }

        static float Sq(float dx, float dz) => dx * dx + dz * dz;

        bool Straight(float ax, float az, float bx, float bz, IReadOnlyList<CompanionRoamer> others, CompanionRoamer self)
        {
            float len = (float)Math.Sqrt(Sq(bx - ax, bz - az));
            int n = Math.Max(1, (int)Math.Ceiling(len / 0.04f));
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, x = ax + (bx - ax) * t, z = az + (bz - az) * t;
                if (!Allowed(x, z) || !Clear(x, z) || Crowded(x, z, self.X, self.Z, others, self)) return false;
            }
            return true;
        }

        /// <summary>self 의 자리에서 (x, z) 까지 벽·가구·다른 동료를 피해 가는 꺾인 길. 길이 없으면 거짓.</summary>
        internal bool Path(CompanionRoamer self, float x, float z, IReadOnlyList<CompanionRoamer> others, List<RoamStop> path)
        {
            path.Clear();
            int start = CellOf(self.X, self.Z), goal = CellOf(x, z);
            // 비스듬히 걷다 칸 모서리를 스친 채 멈췄으면 바로 옆 칸에서 시작한다
            if (start < 0 || !m_Allowed[start]) start = Nearest(m_Allowed, self.X, self.Z, 0.15f);
            if (start < 0 || goal < 0 || !m_Allowed[goal]) return false;
            for (int i = 0; i < m_From.Length; i++) m_From[i] = -1;
            int head = 0, tail = 0;
            m_Queue[tail++] = goal;
            m_From[goal] = goal;
            while (head < tail && m_From[start] < 0)
            {
                int c = m_Queue[head++], ci = c % m_W, cj = c / m_W;
                for (int d = 0; d < 8; d++)
                {
                    // 곧은 이웃 넷 먼저, 다음에 비스듬한 이웃 (모서리를 자르지 않게 양옆도 비어야 한다)
                    int dx = d < 4 ? (d == 0 ? 1 : d == 1 ? -1 : 0) : (d & 1) * 2 - 1;
                    int dz = d < 4 ? (d == 2 ? 1 : d == 3 ? -1 : 0) : (d & 2) - 1;
                    int i = ci + dx, j = cj + dz;
                    if (i < 0 || j < 0 || i >= m_W || j >= m_H) continue;
                    int k = j * m_W + i;
                    if (m_From[k] >= 0 || !m_Allowed[k]) continue;
                    if (d >= 4 && (!m_Allowed[cj * m_W + i] || !m_Allowed[j * m_W + ci])) continue;
                    if (k != start && Crowded(CX(k), CZ(k), self.X, self.Z, others, self)) continue;
                    m_From[k] = c;
                    m_Queue[tail++] = k;
                }
            }
            if (m_From[start] < 0) return false;

            // 곧게 갈 수 있는 데까지 이어 꺾임을 줄인다
            float px = self.X, pz = self.Z;
            int at = start;
            while (at != goal)
            {
                int next = m_From[at];
                for (int far = next; far != goal;)
                {
                    far = m_From[far];
                    if (!Straight(px, pz, CX(far), CZ(far), others, self)) break;
                    next = far;
                }
                at = next;
                px = CX(at);
                pz = CZ(at);
                path.Add(new RoamStop { X = px, Z = pz });
            }
            return true;
        }

        // ── 구역 만들기 ──

        void AddStop(float x, float z, float lookX, float lookZ, float weight, StationType? station = null)
        {
            if (!Snap(ref x, ref z, 0.3f)) return;
            Stops.Add(new RoamStop { X = x, Z = z, Yaw = YawTo(lookX - x, lookZ - z), Weight = weight, Station = station });
        }

        internal static float YawTo(float dx, float dz) => (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);

        /// <summary>밟고 지나가는 깔개인지 (그리는 쪽도 충돌체를 두지 않는다).</summary>
        public static bool IsRug(ItemDefinition d) =>
            (d.Id ?? "").Contains("rug") || (d.Name ?? "").Contains("깔개") || (d.ShortName ?? "").Contains("깔개");

        /// <summary>되찾은 방 하나. grid 는 놓인 가구 (없으면 null), solids 는 실제 충돌체.</summary>
        public static RoamArea ForRoom(RoomPlot r, GridInventory grid, IEnumerable<RoamRect> solids)
        {
            var things = new List<RoamRect>();
            if (grid != null)
                foreach (var it in grid.Items)
                {
                    if (!DwellingLogic.Placeable(it.Def) || IsRug(it.Def)) continue;
                    HideoutLayout.CellCenter(r, it.X, it.Y, it.Width, it.Height, out float cx, out float cz);
                    float hw = it.Width * HideoutLayout.Cell * 0.5f, hd = it.Height * HideoutLayout.Cell * 0.5f;
                    things.Add(new RoamRect(cx - hw, cz - hd, cx + hw, cz + hd));
                }
            float deep = r.DoorZ + r.Inward * DoorDeep;
            var door = new RoamRect(r.DoorX - DoorSide, Math.Min(r.DoorZ, deep), r.DoorX + DoorSide, Math.Max(r.DoorZ, deep));
            var a = new RoamArea(new RoamRect(r.X + RoomWall, r.Z + RoomWall, r.X + r.W - RoomWall, r.Z + r.D - RoomWall),
                door, r.DoorX, r.DoorZ + r.Inward * 0.45f, solids, things);
            foreach (var t in things)
            {
                float cx = (t.X0 + t.X1) * 0.5f, cz = (t.Z0 + t.Z1) * 0.5f, off = Body + 0.15f;
                a.AddStop(t.X0 - off, cz, cx, cz, 1f);
                a.AddStop(t.X1 + off, cz, cx, cz, 1f);
                a.AddStop(cx, t.Z0 - off, cx, cz, 1f);
                a.AddStop(cx, t.Z1 + off, cx, cz, 1f);
            }
            // 안쪽 벽(창문) 앞
            float back = r.North ? r.Z + r.D : r.Z;
            for (int i = 1; i <= 2; i++)
            {
                float x = r.X + r.W * i / 3f;
                a.AddStop(x, back - r.Inward * 0.6f, x, back, 1f);
            }
            if (grid != null) a.AddSeats(r, grid);
            a.AddRoomDay(r);
            return a;
        }

        /// <summary>1층 작업 마당. 시설 앞 양옆이 멈출 자리다 (가운데는 플레이어가 시설을 쓰게 비운다).</summary>
        /// <remarks>built 가 거짓인 시설(아직 없음)은 만지지 않는다. null 이면 모두 지은 것으로 본다.</remarks>
        public static RoamArea ForHall(FloorPlan p, IEnumerable<RoamRect> solids, Func<StationType, bool> built = null)
        {
            float hz = HideoutLayout.HallDepth * 0.5f, half = HideoutLayout.CorridorWidth * 0.5f;
            var things = new List<RoamRect>();
            // 시설 사이의 좁은 틈에도 끼어들지 않게 이웃 시설과 맞닿는 너비로 잡는다
            const float side = HideoutLayout.StationSpacing * 0.5f;
            foreach (var s in p.Stations) things.Add(new RoamRect(s.X - side, s.Z - 0.6f, s.X + side, s.Z + 0.6f));
            var a = new RoamArea(new RoamRect(p.HallX0, -hz, p.HallX1, hz),
                new RoamRect(p.HallX0 - 1f, -half - 0.3f, p.HallX0 + 1.5f, half + 0.3f), p.HallX0 + 0.45f, 0f, solids, things);
            foreach (var s in p.Stations)
            {
                float z = s.Z + (s.North ? -1.1f : 1.1f);
                a.AddStop(s.X + 1f, z, s.X, s.Z, 1f, s.Type);
                a.AddStop(s.X - 1f, z, s.X, s.Z, 1f, s.Type);
                if (built == null || built(s.Type)) a.AddWorks(s);
            }
            a.AddHallDay(p);
            return a;
        }
    }

    /// <summary>
    /// 돌아다니는 동료 하나. 자리를 골라 천천히 걸어가 멈춰 서 있다가 다시 움직인다.
    /// 플레이어가 다가오면 그 자리에 멈춰 돌아본다. 다른 동료와는 늘 <see cref="RoamArea.Separation"/> 넘게 떨어진다.
    /// </summary>
    public sealed partial class CompanionRoamer
    {
        public const float WalkSpeed = 0.9f;
        /// <summary>플레이어가 이 안에 들면 멈춰 돌아보고, 놓아주는 거리를 넘으면 다시 움직인다.</summary>
        public const float WatchRange = 3.5f, WatchRelease = 4f;
        /// <summary>맡은 시설에서 이보다 먼 시설까지는 가지 않는다.</summary>
        const float KeeperRange = 7f;

        /// <summary>지금 있는 구역 (제 구역이거나, 나가 있으면 복도).</summary>
        public RoamArea Area { get; private set; }
        public float X { get; private set; }
        public float Z { get; private set; }
        /// <summary>바라보는 방향 (도, 0 = +z, 90 = +x).</summary>
        public float Yaw { get; private set; }
        /// <summary>지금 걷는 빠르기 (미터/초, 서 있으면 0).</summary>
        public float Speed { get; private set; }
        /// <summary>플레이어를 보고 멈춰 있는지.</summary>
        public bool Watching { get; private set; }

        readonly Random m_Rng;
        readonly StationType? m_Station;
        readonly float m_HomeX, m_HomeZ;
        bool m_CanWalk;
        readonly List<RoamStop> m_Path = new List<RoamStop>();
        int m_Next;
        float m_RestYaw, m_Wait, m_StopWait, m_Blocked;

        /// <summary>station 은 맡은 시설 (개인 방이면 null). 구역에 설 곳이 없으면 처음 자리에 그대로 서 있는다.</summary>
        public CompanionRoamer(RoamArea area, float x, float z, float yaw, StationType? station, Random rng)
        {
            Area = m_Home = area;
            m_Rng = rng;
            m_Station = station;
            m_CanWalk = area.Snap(ref x, ref z, 0.6f) || area.Snap(ref x, ref z, 100f);
            X = m_HomeX = x;
            Z = m_HomeZ = z;
            Yaw = m_RestYaw = yaw;
            // 다 함께 움직이기 시작하지 않게
            m_Wait = 1f + 6f * (float)rng.NextDouble();
            m_OutWait = 10f + 50f * (float)rng.NextDouble();
        }

        bool Walking => m_Next < m_Path.Count;

        /// <summary>한 틀 움직인다. others 는 같은 층의 모든 동료 (자신이 들어 있어도 된다).</summary>
        public void Tick(float dt, float playerX, float playerZ, IReadOnlyList<CompanionRoamer> others)
        {
            if (dt <= 0f) return;
            if (dt > 0.1f) dt = 0.1f;
            m_OutWait -= dt;
            m_ActWait -= dt;
            TickDay(dt, others);
            if (Crossing) { Cross(dt, playerX, playerZ); return; }
            if (m_Phase != Phase.None && Perform(dt, playerX, playerZ, others)) return;
            LookYaw = 0f;
            float px = playerX - X, pz = playerZ - Z, pd = (float)Math.Sqrt(px * px + pz * pz);
            if (pd < (Watching ? WatchRelease : WatchRange))
            {
                Watching = true;
                Speed = 0f;
                Turn(RoamArea.YawTo(px, pz), dt, 4f);
                return;
            }
            if (Watching)
            {
                Watching = false;
                m_Wait = Math.Max(m_Wait, 0.8f + (float)m_Rng.NextDouble());
            }
            if (m_Wait > 0f)
            {
                m_Wait -= dt;
                Speed = 0f;
                if (!Walking) Turn(m_RestYaw, dt, 4f);
                return;
            }
            if (!Walking && m_Goal == Goal.Door) { KnockDoor(dt, playerX, playerZ, others); return; }
            if (!Walking && !Choose(others)) { Speed = 0f; m_Wait = 2f + 2f * (float)m_Rng.NextDouble(); return; }
            if (!Walking) { Speed = 0f; return; } // 이미 그 자리에 있다
            Step(dt, others);
        }

        void Step(float dt, IReadOnlyList<CompanionRoamer> others)
        {
            var to = m_Path[m_Next];
            float dx = to.X - X, dz = to.Z - Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > 0.001f)
            {
                float want = RoamArea.YawTo(dx, dz);
                Turn(want, dt, 6f);
                // 크게 돌아야 하면 먼저 제자리에서 돈다
                if (Math.Abs(Wrap(want - Yaw)) > 50f) { Speed = 0f; return; }
                Speed = Math.Min(WalkSpeed, Speed + 2.5f * dt);
                float go = Math.Min(d, Speed * dt), nx = X + dx / d * go, nz = Z + dz / d * go;
                if (TooClose(nx, nz, others))
                {
                    // 앞이 막혔으면 잠깐 기다렸다가 다른 데로 간다
                    Speed = 0f;
                    m_Blocked += dt;
                    if (m_Blocked > 0.8f) { DropPath(); m_RestYaw = Yaw; m_Wait = 0.3f + (float)m_Rng.NextDouble(); }
                    return;
                }
                m_Blocked = 0f;
                X = nx;
                Z = nz;
                if (go < d - 0.001f) return;
            }
            if (++m_Next < m_Path.Count) return;
            Arrive();
        }

        /// <summary>길 끝에 이르렀다: 잠깐 서 있거나, 앉거나 만지기 시작하거나, 문을 지난다.</summary>
        void Arrive()
        {
            m_Path.Clear();
            m_Next = 0;
            Speed = 0f;
            if (m_Goal == Goal.Act) { m_Goal = Goal.None; m_Phase = Phase.Turn; m_Patience = 4f; }
            else if (m_Goal == Goal.Door) m_Patience = 4f;
            else m_Wait = m_StopWait;
        }

        bool TooClose(float x, float z, IReadOnlyList<CompanionRoamer> others)
        {
            if (others == null) return false;
            const float S2 = RoamArea.Separation * RoamArea.Separation;
            foreach (var o in others)
            {
                if (!Shares(o)) continue;
                float d2 = o.ClaimDist2(x, z);
                if (d2 < S2 && d2 < o.ClaimDist2(X, Z)) return true;
            }
            return false;
        }

        /// <summary>다음 자리 고르기: 대개 시설·가구 앞, 가끔 아무 데나. 다른 동료가 있거나 가려는 곳은 피한다.</summary>
        bool Choose(IReadOnlyList<CompanionRoamer> others)
        {
            if (!m_CanWalk) return false;
            if (ChooseLife(others)) return true;
            for (int t = 0; t < 12; t++)
            {
                RoamStop s;
                bool look = PickStop(out s) && (Area.StopsOnly || m_Rng.NextDouble() < 0.75);
                if (!look)
                {
                    if (Area.StopsOnly) return false;
                    s = new RoamStop { Yaw = (float)m_Rng.NextDouble() * 360f - 180f };
                    if (!Area.RandomPoint(m_Rng, out s.X, out s.Z) || TooFar(s)) continue;
                }
                if (Sq(s.X - X, s.Z - Z) < 0.8f * 0.8f || Taken(s, others) || t < 7 && !Roomy(s, others) || !Area.Path(this, s.X, s.Z, others, m_Path)) continue;
                m_Next = 0;
                m_RestYaw = s.Yaw;
                m_StopWait = look ? 4f + 6f * (float)m_Rng.NextDouble() : 2f + 3f * (float)m_Rng.NextDouble();
                return Walking;
            }
            m_Path.Clear();
            m_Next = 0;
            return false;
        }

        bool TooFar(RoamStop s) => Area != m_Home ? FarFromDoor(s) : m_Station != null && Sq(s.X - m_HomeX, s.Z - m_HomeZ) > KeeperRange * KeeperRange;

        float WeightOf(RoamStop s) => TooFar(s) ? 0f : m_Station != null && s.Station == m_Station ? s.Weight * 3f : s.Weight;

        bool PickStop(out RoamStop stop)
        {
            stop = default;
            float sum = 0f;
            foreach (var s in Area.Stops) sum += WeightOf(s);
            if (sum <= 0f) return false;
            float r = (float)m_Rng.NextDouble() * sum;
            foreach (var s in Area.Stops)
            {
                float w = WeightOf(s);
                if (w <= 0f) continue;
                stop = s;
                if ((r -= w) < 0f) break;
            }
            return true;
        }

        /// <summary>그냥 서 있을 자리는 되도록 남에게서 이만큼 떨어진 데로 고른다 (몇 번 찾아 없으면 가까워도 된다).</summary>
        public const float Roominess = 2.4f;

        bool Roomy(RoamStop s, IReadOnlyList<CompanionRoamer> others)
        {
            if (others == null) return true;
            foreach (var o in others)
            {
                if (!Shares(o)) continue;
                float x = o.X, z = o.Z;
                if (o.Walking) { var g = o.m_Path[o.m_Path.Count - 1]; x = g.X; z = g.Z; }
                if (Sq(s.X - x, s.Z - z) < Roominess * Roominess) return false;
            }
            return true;
        }

        bool Taken(RoamStop s, IReadOnlyList<CompanionRoamer> others)
        {
            if (others == null) return false;
            const float S2 = RoamArea.Separation * RoamArea.Separation;
            foreach (var o in others)
            {
                if (!Shares(o)) continue;
                if (o.ClaimDist2(s.X, s.Z) < S2) return true;
                if (!o.Walking) continue;
                if (o.m_Goal == Goal.Act && Sq(s.X - o.m_Act.AtX, s.Z - o.m_Act.AtZ) < S2) return true;
                var g = o.m_Path[o.m_Path.Count - 1];
                if (Sq(s.X - g.X, s.Z - g.Z) < S2) return true;
            }
            return false;
        }

        static float Sq(float dx, float dz) => dx * dx + dz * dz;

        static float Wrap(float a)
        {
            a %= 360f;
            return a > 180f ? a - 360f : a < -180f ? a + 360f : a;
        }

        void Turn(float want, float dt, float rate) => Yaw = Wrap(Yaw + Wrap(want - Yaw) * (1f - (float)Math.Exp(-dt * rate)));
    }
}
