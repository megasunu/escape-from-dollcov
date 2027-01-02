using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>중간 크기 방의 쓰임.</summary>
    public enum RoomTrade { Ward, Exam, Office, Class, Work, Store, Shop, Diner, Home }

    /// <summary>방바닥에 놓는 것. 모양은 <see cref="CampPaint"/> 의 Rooms 가 정한다.</summary>
    public enum RoomThing
    {
        // 납작한 것
        Ghost, Rug, Papers, Drift,
        // 쓰러지거나 흩어진 낮은 것
        Stool, FoldChair, Drawer, Drip, Tray, Carton, Pail, Lamp, Books, Tools, Tins, Plates, Blocks, Satchel, Cushion, Bottles, Pallet, Rope,
        // 벽에 등을 붙인 것
        Planks, Frames, Rolls, Chairs, Sacks, Mattress, Broom, Stand, Crutches, Blankets, News, Pipes,
    }

    /// <summary>방에 놓은 것 하나. 벽에 붙은 것은 뒤(-z)가 벽이다.</summary>
    public readonly struct RoomPiece
    {
        public readonly RoomThing Kind;
        public readonly float X, Z, Yaw, Hx, Hz, S, C;
        /// <summary>벽에 붙어 있어 0.25m 넘게 솟아도 되는 것.</summary>
        public readonly bool Hug;
        public readonly uint Seed;
        public RoomPiece(RoomThing kind, float x, float z, float yaw, float hx, float hz, bool hug, uint seed) { Kind = kind; X = x; Z = z; Yaw = yaw; Hx = hx; Hz = hz; Hug = hug; Seed = seed; S = (float)Math.Sin(yaw); C = (float)Math.Cos(yaw); }
        public bool Flat => Kind <= RoomThing.Papers;
        public float Radius => (float)Math.Sqrt(Hx * Hx + Hz * Hz);
        public bool Covers(float x, float z, float more)
        {
            float dx = x - X, dz = z - Z;
            return Math.Abs(dx * C - dz * S) < Hx + more && Math.Abs(dx * S + dz * C) < Hz + more;
        }
    }

    /// <summary>방 하나의 꾸밈.</summary>
    public sealed class RoomSet
    {
        public PlanBuilding House;
        public GroundPaint.Room Room;
        public RoomTrade Trade;
        /// <summary>같은 쓰임의 방 가운데 몇째 차림인지. 맞닿은 방끼리는 다르다.</summary>
        public int Turn;
        public readonly List<RoomPiece> Pieces = new List<RoomPiece>();
        /// <summary>발길에 닳은 길의 마디 (x, z, 겹침을 피하는 켜, 앞 마디와 이어지는지). 켜가 같은 것은 한 길이다.</summary>
        public readonly List<(float x, float z, int level, bool joined)> Steps = new List<(float, float, int, bool)>();
        /// <summary>걸을 수 있는 바닥 가운데 아무것도 놓지 않은 몫.</summary>
        public float Bare = 1f;
    }

    /// <summary>
    /// 50~200제곱미터인 방의 빈 바닥과 벽 앞을 쓰임에 맞게 채우는 규칙. 겉모습뿐이라 설계도도 충돌도 바뀌지 않고, 자리에서 셈한 씨앗만 써서
    /// 지도의 난수에 닿지 않는다. 건물마다 처음 물을 때 셈하며, 방 하나씩 나눠 할 수 있다.
    /// </summary>
    public sealed class RoomDress
    {
        public const float Least = 50f, Most = 200f;
        /// <summary>같은 쓰임의 차림 수, 꼭 비워 두는 바닥의 몫, 닳은 길에서 비켜나는 거리 (m).</summary>
        public const int Turns = 5;
        public const float Spare = 0.4f, WayClear = 0.5f;

        readonly MapPlan m_Plan;
        readonly MapLayout m_Layout;
        readonly GroundPaint m_Ground;
        readonly List<(float x, float z, float r)> m_Keep = new List<(float, float, float)>(), m_Near = new List<(float, float, float)>();
        readonly Dictionary<PlanBuilding, List<RoomSet>> m_Done = new Dictionary<PlanBuilding, List<RoomSet>>();
        MapPlan.Nearby m_Hard;
        RoomSet m;
        uint m_R;
        readonly List<(float x, float z)> m_Open = new List<(float, float)>();
        int m_Covered;

        public RoomDress(MapPlan plan, MapLayout layout, string map, GroundPaint ground, CampRules camps, ScarRules scars)
        {
            m_Plan = plan; m_Layout = layout; m_Ground = ground;
            foreach (var c in plan.Crates) m_Keep.Add((c.X, c.Z, 1.3f));
            foreach (var p in plan.CacheSpots) m_Keep.Add((p.X, p.Z, 1.6f));
            foreach (var p in plan.RescueSpots) m_Keep.Add((p.X, p.Z, 2f));
            foreach (var e in plan.Exits) m_Keep.Add((e.At.X, e.At.Z, 10f));
            foreach (var s in plan.Spawns) m_Keep.Add((s.At.X, s.At.Z, 5f));
            foreach (var n in NoteDatabase.OfMap(map)) { var s = NoteLogic.SpotOf(plan, n); if (s.OnFloor) m_Keep.Add((s.X, s.Z, 1.2f)); }
            foreach (var s in scars.Sites) m_Keep.Add((s.X, s.Z, s.Kind == ScarKind.Blast || s.Kind == ScarKind.Burn ? 1.8f : 0.9f));
            foreach (var s in camps.Sites) foreach (var p in s.Pieces) m_Keep.Add((p.X, p.Z, p.Radius + 0.15f));
        }

        public bool Has(PlanBuilding b) => m_Done.ContainsKey(b);

        /// <summary>건물의 방마다의 꾸밈. 아직 셈하지 않았으면 지금 한꺼번에 한다.</summary>
        public List<RoomSet> Of(PlanBuilding b)
        {
            foreach (int _ in Lay(b)) { }
            return m_Done[b];
        }

        /// <summary>손보는 방인지: 65·67번이 꾸민 넓은 방과 온실은 뺀다.</summary>
        public bool Mine(PlanBuilding b, GroundPaint.Room r)
            => r.Area >= Least && r.Area <= Most && b.Look != PlanLook.Glasshouse && !(HallShow.Of(b) != HallTheme.None && HallShow.Main(m_Ground.RoomsOf(b)) == r);

        public static RoomTrade TradeOf(PlanBuilding b, GroundPaint.Room r, MapLayout place)
        {
            bool clinic = b.Look == PlanLook.Hospital || b.Look == PlanLook.Lab;
            switch (InnerWalls.UseOf(b, r, place))
            {
                case RoomUse.Ward: return r.Has(PlanProp.Bed) ? RoomTrade.Ward : r.Has(PlanProp.Shelf) && !r.Has(PlanProp.Desk, PlanProp.Bench) ? RoomTrade.Store : RoomTrade.Exam;
                case RoomUse.Lab: return RoomTrade.Exam;
                case RoomUse.Bath: return clinic ? (r.Has(PlanProp.Bed) ? RoomTrade.Ward : RoomTrade.Exam) : RoomTrade.Home;
                case RoomUse.Office: case RoomUse.Guard: case RoomUse.Hall: case RoomUse.Chapel: return RoomTrade.Office;
                case RoomUse.School: return RoomTrade.Class;
                case RoomUse.Works: return RoomTrade.Work;
                case RoomUse.Store: return RoomTrade.Store;
                case RoomUse.Shop: return RoomTrade.Shop;
                case RoomUse.Kitchen: return b.Look == PlanLook.CreamHouse || b.Look == PlanLook.BlueHouse || b.Look == PlanLook.GreenHouse || b.Look == PlanLook.Villa || b.Look == PlanLook.Manor ? RoomTrade.Home : RoomTrade.Diner;
                default: return RoomTrade.Home;
            }
        }

        // 쓰임마다 낮은 것과 벽에 붙은 것. 낮은 것은 일곱에서 (차림, +1, +3)의 셋, 벽의 것은 다섯에서 (차림, +2)의 둘을 쓰므로 어느 두 차림도 하나밖에 겹치지 않는다
        static readonly int[] s_Three = { 0, 1, 3 };
        static readonly RoomThing[][] s_Low =
        {
            new[] { RoomThing.Drip, RoomThing.Cushion, RoomThing.Tray, RoomThing.Drawer, RoomThing.Stool, RoomThing.Pail, RoomThing.Bottles },
            new[] { RoomThing.Stool, RoomThing.Tray, RoomThing.Drawer, RoomThing.Lamp, RoomThing.Drip, RoomThing.Carton, RoomThing.Books },
            new[] { RoomThing.Drawer, RoomThing.Books, RoomThing.Lamp, RoomThing.Carton, RoomThing.FoldChair, RoomThing.Satchel, RoomThing.Stool },
            new[] { RoomThing.Books, RoomThing.Satchel, RoomThing.Stool, RoomThing.Blocks, RoomThing.Drawer, RoomThing.FoldChair, RoomThing.Pail },
            new[] { RoomThing.Tools, RoomThing.Pail, RoomThing.Rope, RoomThing.Pallet, RoomThing.Stool, RoomThing.Tins, RoomThing.Carton },
            new[] { RoomThing.Pallet, RoomThing.Carton, RoomThing.Rope, RoomThing.Tins, RoomThing.Tools, RoomThing.Bottles, RoomThing.Pail },
            new[] { RoomThing.Carton, RoomThing.Tins, RoomThing.Bottles, RoomThing.Drawer, RoomThing.FoldChair, RoomThing.Lamp, RoomThing.Books },
            new[] { RoomThing.Plates, RoomThing.Stool, RoomThing.Tins, RoomThing.FoldChair, RoomThing.Bottles, RoomThing.Pail, RoomThing.Tray },
            new[] { RoomThing.Cushion, RoomThing.Blocks, RoomThing.Books, RoomThing.Drawer, RoomThing.Lamp, RoomThing.Stool, RoomThing.Plates },
        };
        static readonly RoomThing[][] s_Wall =
        {
            new[] { RoomThing.Mattress, RoomThing.Stand, RoomThing.Crutches, RoomThing.Blankets, RoomThing.Frames },
            new[] { RoomThing.Stand, RoomThing.News, RoomThing.Crutches, RoomThing.Chairs, RoomThing.Blankets },
            new[] { RoomThing.News, RoomThing.Chairs, RoomThing.Frames, RoomThing.Broom, RoomThing.Rolls },
            new[] { RoomThing.Chairs, RoomThing.Frames, RoomThing.News, RoomThing.Rolls, RoomThing.Broom },
            new[] { RoomThing.Pipes, RoomThing.Planks, RoomThing.Sacks, RoomThing.Broom, RoomThing.Rolls },
            new[] { RoomThing.Sacks, RoomThing.Planks, RoomThing.Rolls, RoomThing.Pipes, RoomThing.News },
            new[] { RoomThing.News, RoomThing.Frames, RoomThing.Broom, RoomThing.Rolls, RoomThing.Chairs },
            new[] { RoomThing.Sacks, RoomThing.Chairs, RoomThing.Broom, RoomThing.Planks, RoomThing.News },
            new[] { RoomThing.Rolls, RoomThing.Blankets, RoomThing.Frames, RoomThing.Mattress, RoomThing.Broom },
        };

        /// <summary>반쪽 크기.</summary>
        static (float x, float z) SizeOf(RoomThing k)
        {
            switch (k)
            {
                case RoomThing.Papers: return (0.7f, 0.55f);
                case RoomThing.Drift: return (0.62f, 0.26f);
                case RoomThing.Stool: return (0.17f, 0.3f);
                case RoomThing.FoldChair: return (0.24f, 0.44f);
                case RoomThing.Drawer: return (0.36f, 0.34f);
                case RoomThing.Drip: return (0.22f, 0.86f);
                case RoomThing.Tray: return (0.34f, 0.24f);
                case RoomThing.Carton: return (0.4f, 0.34f);
                case RoomThing.Pail: return (0.32f, 0.24f);
                case RoomThing.Lamp: return (0.2f, 0.34f);
                case RoomThing.Books: return (0.4f, 0.32f);
                case RoomThing.Tools: return (0.36f, 0.26f);
                case RoomThing.Tins: return (0.34f, 0.26f);
                case RoomThing.Plates: return (0.32f, 0.26f);
                case RoomThing.Blocks: return (0.34f, 0.28f);
                case RoomThing.Satchel: return (0.34f, 0.26f);
                case RoomThing.Cushion: return (0.3f, 0.26f);
                case RoomThing.Bottles: return (0.3f, 0.24f);
                case RoomThing.Pallet: return (0.56f, 0.46f);
                case RoomThing.Rope: return (0.28f, 0.28f);
                case RoomThing.Planks: return (0.5f, 0.17f);
                case RoomThing.Frames: return (0.5f, 0.15f);
                case RoomThing.Rolls: return (0.62f, 0.2f);
                case RoomThing.Chairs: return (0.42f, 0.17f);
                case RoomThing.Sacks: return (0.56f, 0.22f);
                case RoomThing.Mattress: return (0.9f, 0.17f);
                case RoomThing.Broom: return (0.34f, 0.2f);
                case RoomThing.Stand: return (0.2f, 0.2f);
                case RoomThing.Crutches: return (0.26f, 0.15f);
                case RoomThing.Blankets: return (0.44f, 0.22f);
                case RoomThing.News: return (0.46f, 0.19f);
                default: return (0.4f, 0.16f);
            }
        }

        /// <summary>한 건물의 방을 하나씩 꾸민다.</summary>
        public IEnumerable<int> Lay(PlanBuilding b)
        {
            if (m_Done.ContainsKey(b)) yield break;
            var sets = new List<RoomSet>();
            foreach (var r in m_Ground.RoomsOf(b))
            {
                if (!Mine(b, r)) continue;
                var s = new RoomSet { House = b, Room = r, Trade = TradeOf(b, r, m_Layout) };
                // 맞닿은 방이 아직 쓰지 않은 차림을 고른다
                int first = (int)(ScarRules.Mix(b.X0 + r.Id * 1.7f, b.Z0, 81) % Turns);
                for (int k = 0; k < Turns; k++)
                {
                    s.Turn = (first + k) % Turns;
                    if (!sets.Exists(o => o.Turn == s.Turn && Touch(o.Room, r))) break;
                }
                sets.Add(s);
                foreach (int k in Fill(s)) yield return k;
            }
            m_Done[b] = sets;
            yield return 1;
        }

        /// <summary>벽 하나를 사이에 둔 방인지.</summary>
        public static bool Touch(GroundPaint.Room a, GroundPaint.Room b)
        {
            foreach (var p in a.Parts) foreach (var q in b.Parts)
            {
                float x = Math.Min(p.X1, q.X1) - Math.Max(p.X0, q.X0), z = Math.Min(p.Z1, q.Z1) - Math.Max(p.Z0, q.Z0);
                if (x > -0.1f && z > -0.1f && Math.Max(x, z) > 0.4f) return true;
            }
            return false;
        }

        IEnumerable<int> Fill(RoomSet s)
        {
            m = s;
            var b = s.House; var r = s.Room;
            m_R = ScarRules.Mix(b.X0 + r.Id * 3.1f, b.Z0 + r.Id, 82);
            float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f;
            foreach (var q in r.Parts) { x0 = Math.Min(x0, q.X0); z0 = Math.Min(z0, q.Z0); x1 = Math.Max(x1, q.X1); z1 = Math.Max(z1, q.Z1); }
            m_Hard = new MapPlan.Nearby(m_Plan, (x0 + x1) * 0.5f, (z0 + z1) * 0.5f, Math.Max(x1 - x0, z1 - z0) * 0.5f + 0.5f);
            m_Near.Clear();
            foreach (var k in m_Keep) if (k.x > x0 - k.r - 1f && k.x < x1 + k.r + 1f && k.z > z0 - k.r - 1f && k.z < z1 + k.r + 1f) m_Near.Add(k);
            var doors = new List<(float x, float z)>();
            foreach (var w in b.Walls) foreach (var d in w.Doors)
            {
                float x = w.AlongX ? d.At : w.Line, z = w.AlongX ? w.Line : d.At;
                if (x < x0 - 2.5f || x > x1 + 2.5f || z < z0 - 2.5f || z > z1 + 2.5f) continue;
                // 벽에 붙여 연 문짝까지 비킨다
                m_Near.Add((x, z, Math.Max(w.Outer ? 2.1f : 1.5f, d.Width > 3f ? d.Width * 0.5f + 0.6f : d.Width + 0.35f)));
                foreach (float side in new[] { -0.7f, 0.7f }) { float px = w.AlongX ? x : x + side, pz = w.AlongX ? z + side : z; if (r.Holds(px, pz, 0f)) doors.Add((px, pz)); }
            }
            Ways(doors, x0, z0, x1, z1);
            yield return 2;
            m_Open.Clear(); m_Covered = 0;
            for (float x = x0 + 0.2f; x < x1; x += 0.4f) for (float z = z0 + 0.2f; z < z1; z += 0.4f) if (r.Holds(x, z, 0f) && !m_Hard.Hits(x, z, 0.08f)) m_Open.Add((x, z));
            yield return 3;

            int trade = (int)s.Trade;
            var low = s_Low[trade]; var wall = s_Wall[trade];
            float a = r.Area;
            // 깔개는 차림 다섯 가운데 셋에. 넓은 방에는 둘
            if (s.Turn != 1 && s.Turn != 3)
                for (int i = a > 110f ? 2 : 1; i > 0; i--) if (!Put(RoomThing.Rug, 2f, 1.4f, false, true) && !Put(RoomThing.Rug, 1.5f, 1.05f, false, true) && !Put(RoomThing.Rug, 1.05f, 0.75f, false, true)) Put(RoomThing.Rug, 0.75f, 0.55f, false, true);
            // 가구가 서 있던 자국: 벽을 따라, 그리고 방 가운데에도
            for (int i = 0, n = N(a / 16f, 3, 10); i < n; i++) { var (gx, gz) = GhostOf(s.Trade); Put(RoomThing.Ghost, gx, gz, i % 3 != 2, true); }
            yield return 4;
            for (int i = 0, n = N(a / 24f, 2, 6); i < n; i++) { var k = wall[(s.Turn + i % 2 * 2) % wall.Length]; var (x, z) = SizeOf(k); Put(k, x, z, true, true); }
            yield return 5;
            for (int i = 0, n = N(a / 16f, 4, 10); i < n; i++) { var k = low[(s.Turn + s_Three[i % 3]) % low.Length]; var (x, z) = SizeOf(k); Put(k, x, z, false, false); if (i % 3 == 2) yield return 6; }
            for (int i = N(a / 24f, 2, 7); i > 0; i--) { var (x, z) = SizeOf(RoomThing.Drift); Put(RoomThing.Drift, x, z, true, true); }
            for (int i = N(a / 20f, 3, 8); i > 0; i--) { var (x, z) = SizeOf(RoomThing.Papers); Put(RoomThing.Papers, x, z, false, false); }
            s.Bare = m_Open.Count == 0 ? 1f : 1f - m_Covered / (float)m_Open.Count;
            yield return 7;
        }

        (float, float) GhostOf(RoomTrade t)
        {
            switch (t)
            {
                case RoomTrade.Ward: return (0.5f, 1.02f);
                case RoomTrade.Work: return (0.9f, 0.65f);
                case RoomTrade.Store: case RoomTrade.Shop: return (1.15f, 0.3f);
                case RoomTrade.Class: return (0.75f, 0.25f);
                case RoomTrade.Diner: return (0.6f, 0.35f);
                default: return Next() < 0.5f ? (0.8f, 0.4f) : (0.85f, 0.25f);
            }
        }

        // ── 닳은 길 ───────────────────────────

        /// <summary>첫 문에서 다른 문마다 (문이 하나면 방의 먼 쪽으로) 가구를 비켜 난 길.</summary>
        void Ways(List<(float x, float z)> doors, float x0, float z0, float x1, float z1)
        {
            const float G = 0.4f;
            int nx = (int)((x1 - x0) / G), nz = (int)((z1 - z0) / G);
            if (doors.Count == 0 || nx < 2 || nz < 2) return;
            var from = new int[nx * nz];
            (float x, float z) At(int c) => (x0 + (c / nz + 0.5f) * G, z0 + (c % nz + 0.5f) * G);
            for (int i = 0; i < from.Length; i++) { var (x, z) = At(i); from[i] = m.Room.Holds(x, z, 0f) && !m_Hard.Hits(x, z, 0.28f) ? -1 : -2; }
            int Cell((float x, float z) p)
            {
                int best = -1; float far = 1.2f;
                for (int i = 0; i < from.Length; i++) { if (from[i] == -2) continue; var (x, z) = At(i); float d = Dist(x, z, p.x, p.z); if (d < far) { far = d; best = i; } }
                return best;
            }
            int start = -1;
            for (int i = 0; i < doors.Count && start < 0; i++) start = Cell(doors[i]);
            if (start < 0) return;
            var queue = new List<int> { start };
            from[start] = start;
            for (int q = 0; q < queue.Count; q++)
            {
                int c = queue[q], cx = c / nz, cz = c % nz;
                for (int k = 0; k < 8; k++)
                {
                    int ax = cx + s_Dx[k], az = cz + s_Dz[k];
                    if (ax < 0 || az < 0 || ax >= nx || az >= nz || from[ax * nz + az] != -1) continue;
                    if (k > 3 && (from[cx * nz + az] == -2 || from[ax * nz + cz] == -2)) continue;
                    from[ax * nz + az] = c; queue.Add(ax * nz + az);
                }
            }
            var ends = new List<int>();
            foreach (var d in doors) { int c = Cell(d); if (c >= 0 && c != start && from[c] >= 0 && !ends.Contains(c)) ends.Add(c); }
            if (ends.Count == 0 && queue.Count > 8) ends.Add(queue[queue.Count * 4 / 5]);
            int level = -1;
            foreach (int end in ends)
            {
                if (++level > 5) break;
                bool joined = false;
                var line = new List<(float x, float z)>();
                for (int c = end; ; c = from[c]) { line.Add(At(c)); if (c == start) break; }
                // 곧장 걸을 수 있는 데까지 편다
                var path = new List<(float x, float z)> { line[0] };
                for (int i = 0; i < line.Count - 1;)
                {
                    int k = line.Count - 1;
                    while (k > i + 1 && !Straight(line[i], line[k])) k--;
                    path.Add(line[k]); i = k;
                }
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    float dx = path[i + 1].x - path[i].x, dz = path[i + 1].z - path[i].z, l = (float)Math.Sqrt(dx * dx + dz * dz);
                    int n = Math.Max(1, (int)Math.Round(l / 0.62f));
                    for (int k = 0; k < n; k++)
                    {
                        float t = (k + 0.5f) / n, x = path[i].x + dx * t, z = path[i].z + dz * t;
                        // 앞서 난 길에 닿으면 그 길에 얹힌다
                        if (m.Steps.Exists(o => o.level != level && Dist(o.x, o.z, x, z) < 0.55f)) { joined = false; continue; }
                        m.Steps.Add((x, z, level, joined)); joined = true;
                    }
                }
            }
        }
        static readonly int[] s_Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, s_Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };

        bool Straight((float x, float z) a, (float x, float z) b)
        {
            int n = (int)(Dist(a.x, a.z, b.x, b.z) / 0.2f) + 1;
            for (int i = 1; i < n; i++) { float t = i / (float)n, x = a.x + (b.x - a.x) * t, z = a.z + (b.z - a.z) * t; if (!m.Room.Holds(x, z, 0f) || m_Hard.Hits(x, z, 0.27f)) return false; }
            return true;
        }

        // ── 자리 고르기 ─────────────────────────

        /// <summary>비어 있는 곳 가운데 다른 것에서 먼 자리를 골라 놓는다. wall 이면 벽에 등을 붙인다.</summary>
        bool Put(RoomThing k, float hx, float hz, bool wall, bool square)
        {
            const float Half = PlanBuilding.WallThickness * 0.5f;
            if (m_Open.Count == 0) return false;
            RoomPiece best = default; float top = -1f;
            for (int i = 0, found = 0; i < (wall ? 60 : 36) && found < 7; i++)
            {
                float x, z, yaw;
                if (wall)
                {
                    var walls = m.House.Walls;
                    var w = walls[(int)(Next() * walls.Count)];
                    float at = F(Math.Min(w.From, w.To) + hx, Math.Max(w.From, w.To) - hx), side = Next() < 0.5f ? 1f : -1f, off = w.Line + side * (Half + hz + 0.03f);
                    x = w.AlongX ? at : off; z = w.AlongX ? off : at;
                    yaw = w.AlongX ? (side > 0f ? 0f : (float)Math.PI) : side * (float)Math.PI * 0.5f;
                    // 등 뒤가 문이면 안 된다
                    bool held = m.Room.Holds(x, z, 0f);
                    foreach (float e in new[] { -0.9f, 0f, 0.9f }) { float u = at + e * hx; held &= m_Hard.HitsWall(w.AlongX ? u : w.Line, w.AlongX ? w.Line : u, 0f); }
                    if (!held) continue;
                }
                else
                {
                    var o = m_Open[(int)(Next() * m_Open.Count)];
                    x = o.x + F(-0.2f, 0.2f); z = o.z + F(-0.2f, 0.2f);
                    yaw = square ? (float)Math.PI * 0.5f * (int)(Next() * 4f) + (k == RoomThing.Rug ? F(-0.07f, 0.07f) : 0f) : F(0f, 6.283f);
                }
                var p = new RoomPiece(k, x, z, yaw, hx, hz, wall, m_R | 1u);
                if (!Fits(p)) continue;
                found++;
                float score = m_Hard.Hits(x, z, 0.5f) || wall ? 0f : 0.8f;
                float near = 4f;
                foreach (var q in m.Pieces) near = Math.Min(near, Dist(q.X, q.Z, x, z) - (q.Kind == k ? 1f : 0f));
                score += Math.Max(0f, near);
                if (score > top) { top = score; best = p; }
            }
            if (top < 0f) return false;
            int more = 0;
            foreach (var (x, z) in m_Open) if (best.Covers(x, z, 0f)) more++;
            if (m_Covered + more > m_Open.Count * (1f - Spare)) return false;
            m_Covered += more;
            m.Pieces.Add(best);
            return true;
        }

        bool Fits(RoomPiece p)
        {
            foreach (var k in m_Near)
            {
                // 둥근 자리와 네모의 가장 가까운 거리
                float dx = k.x - p.X, dz = k.z - p.Z, u = Math.Max(0f, Math.Abs(dx * p.C - dz * p.S) - p.Hx), v = Math.Max(0f, Math.Abs(dx * p.S + dz * p.C) - p.Hz);
                if (u * u + v * v < k.r * k.r) return false;
            }
            foreach (var s in m.Steps) if (p.Covers(s.x, s.z, WayClear)) return false;
            foreach (var q in m.Pieces)
            {
                float d = Dist(q.X, q.Z, p.X, p.Z);
                if (d > q.Radius + p.Radius + 0.1f) continue;
                if (Apart(p, q) || Apart(q, p)) continue;
                return false;
            }
            int nx = (int)Math.Ceiling(p.Hx * 2f / 0.15f), nz = (int)Math.Ceiling(p.Hz * 2f / 0.15f);
            for (int i = 0; i <= nx; i++) for (int k = 0; k <= nz; k++)
            {
                float u = -p.Hx + p.Hx * 2f * i / nx, v = -p.Hz + p.Hz * 2f * k / nz, x = p.X + u * p.C + v * p.S, z = p.Z - u * p.S + v * p.C;
                if (!m.Room.Holds(x, z, 0f) || m_Hard.Hits(x, z, p.Hug ? 0.02f : 0.05f)) return false;
            }
            return true;
        }

        /// <summary>a 의 두 축 가운데 하나로 갈라지는지.</summary>
        static bool Apart(RoomPiece a, RoomPiece b)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z, c = Math.Abs(a.C * b.C + a.S * b.S), s = Math.Abs(a.S * b.C - a.C * b.S);
            return Math.Abs(dx * a.C - dz * a.S) > a.Hx + b.Hx * c + b.Hz * s + 0.06f || Math.Abs(dx * a.S + dz * a.C) > a.Hz + b.Hx * s + b.Hz * c + 0.06f;
        }

        static int N(float v, int lo, int hi) => Math.Max(lo, Math.Min(hi, (int)Math.Round(v)));
        static float Dist(float x, float z, float a, float b) => (float)Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));
        float Next() { m_R ^= m_R << 13; m_R ^= m_R >> 17; m_R ^= m_R << 5; return (m_R & 0xffffff) / 16777216f; }
        float F(float a, float b) => a + (b - a) * Next();
    }
}
