using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>머리 위의 줄에 무엇이 걸렸는지.</summary>
    public enum OverheadKind
    {
        /// <summary>처진 전깃줄</summary>
        Wire,
        Laundry,
        /// <summary>벽 가까이에 세로로 늘어진 찢어진 현수막</summary>
        Banner,
        /// <summary>만국기</summary>
        Bunting,
        /// <summary>등 줄</summary>
        Lamps,
        /// <summary>굵은 전선 다발</summary>
        Cables,
        /// <summary>벽에서 벽으로 건넌 관</summary>
        Pipe,
        /// <summary>삭은 경고판</summary>
        Sign,
        /// <summary>말린 나물</summary>
        Herbs,
        /// <summary>걸어 둔 연장</summary>
        Tools,
        /// <summary>빛바랜 천</summary>
        Drape,
        /// <summary>얼음과 고드름이 달린 전선</summary>
        IceWire,
        /// <summary>안내 깃발 줄</summary>
        FlagRow,
        /// <summary>그물과 부표</summary>
        Net,
        /// <summary>등잔</summary>
        Lantern,
        /// <summary>이끼가 늘어진 줄</summary>
        Moss,
    }

    /// <summary>줄의 끝을 어디에 맸는지.</summary>
    public enum OverheadEnd { Wall, Post, Tree }

    /// <summary>머리 위의 줄 하나.</summary>
    public sealed class OverheadLine
    {
        /// <summary>천을 걸 수 있는지 적는 칸의 수.</summary>
        public const int Slots = 24;

        public Vector3 A, B;
        public OverheadEnd EndA, EndB;
        public float Sag;
        public OverheadKind Kind;
        public MapLayout Zone;
        public int Seed;
        /// <summary>참인 칸에는 줄만 둔다: 길 한가운데, 상자의 위.</summary>
        public readonly bool[] Bare = new bool[Slots];

        public float Length => Vector3.Distance(A, B);
        /// <summary>두 끝을 곧게 이은 줄 위의 점과, 거기서 처진 깊이.</summary>
        public Vector3 Chord(float t) => Vector3.Lerp(A, B, t);
        public float Drop(float t) => Sag * 4f * t * (1f - t);
        public Vector3 At(float t) => Chord(t) - Vector3.UnitY * Drop(t);
        public Vector2 Mid => new Vector2((A.X + B.X) * 0.5f, (A.Z + B.Z) * 0.5f);

        /// <summary>t0~t1 에 무엇을 걸어도 되는지.</summary>
        public bool Free(float t0, float t1)
        {
            if (t0 < 0f || t1 > 1f) return false;
            for (int i = (int)(t0 * Slots); i <= Math.Min(Slots - 1, (int)(t1 * Slots)); i++) if (Bare[i]) return false;
            return true;
        }

        public float Lowest()
        {
            float low = Math.Min(A.Y, B.Y);
            for (int i = 1; i < 32; i++) low = Math.Min(low, At(i / 32f).Y);
            return low;
        }
    }

    /// <summary>
    /// 건물과 건물, 벽과 기둥, 나무와 나무 사이의 머리 위를 잇는 줄의 자리. 겉모습뿐이고 설계도와 지도의 난수를 바꾸지 않는다.
    /// 벽에서 이미 무엇이 차지한 네모와 실제로 선 기둥은 지도를 지은 쪽이 알려 준다. 모양은 <see cref="Nature.OverheadShapes"/>.
    /// </summary>
    public sealed class OverheadRules
    {
        /// <summary>거는 높이와 처진 가운데, 걸린 것의 밑단이 지켜야 하는 높이 (m).</summary>
        public const float HookLow = 2.9f, RopeLow = 2.6f, HemLow = 2.05f;
        /// <summary>줄의 수평 길이.</summary>
        public const float Shortest = 4f, Longest = 16f;
        /// <summary>탈출 지점과 출발 자리에서 비우는 거리.</summary>
        public const float ExitClear = 7f, SpawnClear = 5f;
        /// <summary>그물을 나누는 칸의 크기.</summary>
        public const float Cell = 64f;
        /// <summary>길의 가장자리에서 이만큼 안쪽은 길 한가운데로 본다.</summary>
        public const float RoadEdge = 1f;
        const float Bin = 16f, Skin = 0.19f;

        /// <summary>줄 밑에 선 것. Low 면 줄은 지나도 되고 걸린 것만 비킨다.</summary>
        readonly struct Thing
        {
            readonly float m_X, m_Z, m_W, m_D, m_Cos, m_Sin;
            public readonly bool Low;
            public Thing(float x, float z, float yaw, float w, float d, bool low)
            {
                m_X = x; m_Z = z; m_W = w * 0.5f + 0.3f; m_D = d * 0.5f + 0.3f; Low = low;
                m_Cos = MathF.Cos(yaw * MathF.PI / 180f); m_Sin = MathF.Sin(yaw * MathF.PI / 180f);
            }
            public bool Hits(float x, float z)
            {
                float dx = x - m_X, dz = z - m_Z;
                return MathF.Abs(dx * m_Cos - dz * m_Sin) < m_W && MathF.Abs(dx * m_Sin + dz * m_Cos) < m_D;
            }
        }

        readonly MapPlan m_Plan;
        readonly MapLayout m_Map;
        readonly Dictionary<PlanWall, List<FacadeRect>> m_Busy = new Dictionary<PlanWall, List<FacadeRect>>();
        readonly Dictionary<long, List<Thing>> m_Things = new Dictionary<long, List<Thing>>();
        readonly Dictionary<long, List<PlanPoint>> m_Trunks = new Dictionary<long, List<PlanPoint>>();
        readonly Dictionary<long, List<PlanRoad>> m_Porches = new Dictionary<long, List<PlanRoad>>();
        readonly List<PlanPoint> m_Stalls = new List<PlanPoint>();

        public readonly List<OverheadLine> Lines = new List<OverheadLine>();

        public static int TargetOf(MapLayout map) => map == MapLayout.Downtown ? 90 : map == MapLayout.Residential || map == MapLayout.Factory ? 56 : 46;

        public OverheadRules(MapPlan plan, MapLayout map) { m_Plan = plan; m_Map = map; }

        /// <summary>벽 한 토막에서 이미 쓴 네모를 적는다. u 는 밖에서 볼 때의 자리, mid 는 토막의 가운데, side 는 <see cref="FacadeIndex.Wall"/> 과 같다.</summary>
        public void Note(PlanWall wall, float mid, float side, FacadeWall w, List<FacadeMark> marks)
        {
            if (!m_Busy.TryGetValue(wall, out var l)) m_Busy[wall] = l = new List<FacadeRect>();
            void Add(FacadeRect q, float pad)
            {
                if (q.Y1 < HookLow - 0.3f) return;
                float a = mid + side * (q.U0 - pad), b = mid + side * (q.U1 + pad);
                l.Add(new FacadeRect(Math.Min(a, b), q.Y0, Math.Max(a, b), q.Y1));
            }
            foreach (var q in w.Taken) Add(q, 0.05f);
            foreach (var q in w.Panes()) Add(FacadeRules.Around(q, w), 0f);
            // 내민 간판과 밖의 계단은 줄이 스치지 않게 더 비운다
            foreach (var k in marks) Add(k.Rect, k.Deep > FacadeRules.Shallow ? 0.5f : 0.05f);
        }

        // ── 고르기 ─────────────────────────────

        static long KeyOf(float x, float z) => ((long)(int)MathF.Floor(x / Bin) << 32) ^ (uint)(int)MathF.Floor(z / Bin);

        static void Put<T>(Dictionary<long, List<T>> into, float x0, float z0, float x1, float z1, T what)
        {
            for (float x = MathF.Floor(x0 / Bin) * Bin; x <= x1; x += Bin)
                for (float z = MathF.Floor(z0 / Bin) * Bin; z <= z1; z += Bin)
                {
                    long k = KeyOf(x + 1f, z + 1f);
                    if (!into.TryGetValue(k, out var l)) into[k] = l = new List<T>();
                    l.Add(what);
                }
        }

        static int Hash(float x, float z, int k)
        {
            unchecked
            {
                int h = (int)MathF.Round(x * 8f) * 73856093 ^ (int)MathF.Round(z * 8f) * 19349663 ^ k * 83492791;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }

        sealed class Pick { public OverheadLine Line; public float Order; }

        /// <summary>posts 는 실제로 선 가로등과 전봇대, trees 는 설계도의 나무.</summary>
        public void Lay(IReadOnlyList<PlanPoint> posts, IReadOnlyList<PlanPoint> trees)
        {
            Lines.Clear();
            Survey(trees);
            var all = new List<Pick>();
            Walls(all);
            Posts(all, posts, OverheadEnd.Post, 0.25f);
            // 건물이 띄엄띄엄 선 도심지에서는 벽 앞의 가로수에도 맨다
            if (m_Map == MapLayout.Downtown) Posts(all, trees, OverheadEnd.Tree, 0.35f);
            Trees(all, trees);
            all.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : a.Line.Seed.CompareTo(b.Line.Seed));

            int want = TargetOf(m_Map), cap = Math.Max(3, want / 12);
            var cells = new Dictionary<(int, int), int>();
            // 벽과 기둥의 줄부터 넓게 벌려 고르고, 모자라면 조금씩 좁힌다. 나무에 맨 줄은 그다음이다
            foreach (var (gap, grove) in new[] { (26f, false), (18f, false), (12f, false), (26f, true), (18f, true), (12f, true), (8f, true), (5f, true) })
            {
                foreach (var p in all)
                {
                    if (Lines.Count >= want) break;
                    if (p.Line == null || !grove && p.Line.EndB == OverheadEnd.Tree) continue;
                    var c = CellOf(p.Line);
                    cells.TryGetValue(c, out int n);
                    if (n >= cap || Crowded(p.Line, gap)) continue;
                    if (!Fits(p.Line)) { p.Line = null; continue; }
                    cells[c] = n + 1;
                    Lines.Add(p.Line);
                    p.Line = null;
                }
            }
            Dress();
        }

        public static (int, int) CellOf(OverheadLine l) { var m = l.Mid; return ((int)MathF.Floor(m.X / Cell), (int)MathF.Floor(m.Y / Cell)); }

        void Survey(IReadOnlyList<PlanPoint> trees)
        {
            m_Things.Clear(); m_Trunks.Clear(); m_Porches.Clear(); m_Stalls.Clear();
            foreach (var i in m_Plan.Items)
            {
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                // 키가 0 인 것 가운데 지붕은 줄이 지나지 못한다
                bool roof = i.Kind == PlanProp.BigTop || i.Kind == PlanProp.FuelCanopy || i.Kind == PlanProp.Gazebo;
                if (i.Kind == PlanProp.Stall) m_Stalls.Add(new PlanPoint(i.X, i.Z));
                if (h < 1f && !roof) continue;
                float r = MathF.Sqrt(w * w + d * d) * 0.5f + 0.3f;
                // 낮은 것 위로는 줄이 지나도 되고, 걸린 것만 비킨다
                Put(m_Things, i.X - r, i.Z - r, i.X + r, i.Z + r, new Thing(i.X, i.Z, i.Yaw, w, d, h < 1.9f && !roof));
            }
            void Chest(float x, float z) => Put(m_Things, x - 2.2f, z - 2.2f, x + 2.2f, z + 2.2f, new Thing(x, z, 0f, 3.6f, 3.6f, true));
            foreach (var c in m_Plan.Crates) Chest(c.X, c.Z);
            foreach (var c in m_Plan.CacheSpots) Chest(c.X, c.Z);
            foreach (var c in m_Plan.RescueSpots) Chest(c.X, c.Z);
            foreach (var t in trees) Put(m_Trunks, t.X - 1.3f, t.Z - 1.3f, t.X + 1.3f, t.Z + 1.3f, t);
            foreach (var b in m_Plan.Buildings)
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    // 문 앞의 현관과 차양
                    foreach (var k in w.Doors)
                    {
                        float h = k.Width * 0.5f + 0.7f;
                        var q = w.AlongX ? new PlanRoad(k.At - h, w.Line - 1.7f, k.At + h, w.Line + 1.7f) : new PlanRoad(w.Line - 1.7f, k.At - h, w.Line + 1.7f, k.At + h);
                        Put(m_Porches, q.X0, q.Z0, q.X1, q.Z1, q);
                    }
                }
        }

        bool Crowded(OverheadLine l, float gap)
        {
            var m = l.Mid;
            foreach (var o in Lines)
            {
                float far = Vector2.Distance(m, o.Mid);
                if (far < gap) return true;
                if (far < Longest && Cross(l, o)) return true;
            }
            return false;
        }

        static bool Cross(OverheadLine p, OverheadLine q)
        {
            static float Turn(Vector3 a, Vector3 b, Vector3 c) => (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);
            return Turn(p.A, p.B, q.A) * Turn(p.A, p.B, q.B) < 0f && Turn(q.A, q.B, p.A) * Turn(q.A, q.B, p.B) < 0f;
        }

        /// <summary>줄이 지나는 곳이 트였는지 보고, 아무것도 걸지 않을 칸을 적는다.</summary>
        bool Fits(OverheadLine l)
        {
            var flat = new Vector2(l.B.X - l.A.X, l.B.Z - l.A.Z);
            float len = flat.Length();
            // 짧은 줄은 칸이 0.3m 보다 좁다: 칸마다 가운데까지 두 번은 보아야 건너뛰는 칸이 없다
            int n = Math.Max(OverheadLine.Slots * 2, (int)MathF.Ceiling(len / 0.3f));
            Array.Clear(l.Bare, 0, l.Bare.Length);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, near = MathF.Min(t, 1f - t) * len;
                var p = l.Chord(t);
                bool tail = t < 0.5f ? l.EndA == OverheadEnd.Wall : l.EndB == OverheadEnd.Wall;
                if ((!tail || near > 0.75f) && m_Plan.Indoors(p.X, p.Z, 0.5f)) return false;
                foreach (var e in m_Plan.Exits) if (Near(p, e.At, ExitClear)) return false;
                foreach (var s in m_Plan.Spawns) if (Near(p, s.At, SpawnClear)) return false;
                long k = KeyOf(p.X, p.Z);
                if (m_Porches.TryGetValue(k, out var doors)) foreach (var q in doors) if (q.Contains(p.X, p.Z, 0f)) return false;
                if (m_Trunks.TryGetValue(k, out var trunks))
                    foreach (var q in trunks)
                    {
                        if (l.EndA == OverheadEnd.Tree && Near(l.A, q, 0.1f) || l.EndB == OverheadEnd.Tree && Near(l.B, q, 0.1f)) continue;
                        if (Near(p, q, 1.3f)) return false;
                    }
                bool bare = m_Plan.OnRoad(p.X, p.Z, -RoadEdge);
                if (m_Things.TryGetValue(k, out var things))
                    foreach (var q in things)
                    {
                        if (!q.Hits(p.X, p.Z)) continue;
                        if (!q.Low && near > 0.4f) return false;
                        bare = true;
                    }
                if (bare) l.Bare[Math.Min(OverheadLine.Slots - 1, (int)(t * OverheadLine.Slots))] = true;
            }
            return true;
        }

        static bool Near(Vector3 p, PlanPoint q, float r) { float dx = p.X - q.X, dz = p.Z - q.Z; return dx * dx + dz * dz < r * r; }

        void Offer(List<Pick> all, Vector3 a, Vector3 b, OverheadEnd ea, OverheadEnd eb, float order)
        {
            float len = Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
            if (len < Shortest || len > Longest) return;
            var l = new OverheadLine { A = a, B = b, EndA = ea, EndB = eb, Seed = Hash(a.X + b.Z, a.Z - b.X, 7) };
            l.Zone = m_Plan.LayoutAt(l.Mid.X, l.Mid.Y, m_Map);
            // 처진 가운데가 머리 위에 남을 만큼만 처진다
            l.Sag = len * (0.035f + l.Seed % 100 * 0.0003f);
            while (l.Sag > 0.05f && l.Lowest() < RopeLow + 0.03f) l.Sag -= 0.02f;
            foreach (var s in m_Stalls) if (Near(new Vector3(l.Mid.X, 0f, l.Mid.Y), s, 16f)) { order -= 0.35f; break; }
            if (l.Zone != m_Map) order += 0.3f;   // 그 지도다운 구역부터
            all.Add(new Pick { Line = l, Order = order + Hash(a.X, a.Z + b.Z, 11) % 10000 * 0.0001f });
        }

        /// <summary>그 벽의 s 자리에 거는 높이. 걸 데가 없으면 0.</summary>
        float HookAt(PlanBuilding b, PlanWall w, float s, int seed)
        {
            float top = MathF.Min(b.Height - 0.12f, MathF.Max(HookLow + 0.06f, b.Height - 0.24f));
            if (top < HookLow + 0.02f) return 0f;
            bool solid = false;
            foreach (var (from, to) in w.Solids())
            {
                float lo = from > w.From + 0.01f ? 0.8f : 0.55f, hi = to < w.To - 0.01f ? 0.8f : 0.55f;
                if (s > from + lo && s < to - hi) solid = true;
            }
            if (!solid) return 0f;
            m_Busy.TryGetValue(w, out var busy);
            // 높은 벽은 3~5m 사이에서 창과 간판을 비켜 고른다. 지붕이 낮은 집은 처마 밑이다
            for (float y = MathF.Min(top, 3.7f + seed % 5 * 0.3f); y >= HookLow + 0.02f; y -= 0.25f)
            {
                var q = FacadeRect.At(s, y, 0.3f, 0.26f);
                bool free = true;
                if (busy != null) foreach (var o in busy) if (o.Hits(q)) { free = false; break; }
                if (free) return y;
            }
            return 0f;
        }

        static float OutOf(PlanBuilding b, PlanWall w) => w.AlongX ? (w.Line < (b.Z0 + b.Z1) * 0.5f ? -1f : 1f) : w.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f;

        static Vector3 Hook(PlanWall w, float outward, float s, float y) => w.AlongX ? new Vector3(s, y, w.Line + outward * Skin) : new Vector3(w.Line + outward * Skin, y, s);

        void Walls(List<Pick> all)
        {
            foreach (var b in m_Plan.Buildings)
                foreach (var o in m_Plan.Buildings)
                {
                    if (o == b || o.X0 - b.X1 > Longest || o.Z0 - b.Z1 > Longest || b.X0 > o.X1 || b.Z0 > o.Z1) continue;
                    foreach (var w in b.Walls)
                    {
                        // 북쪽과 동쪽을 보는 벽에서만 건너편을 찾는다 (같은 짝을 두 번 세지 않는다)
                        if (!w.Outer || OutOf(b, w) < 0f) continue;
                        foreach (var q in o.Walls)
                        {
                            if (!q.Outer || q.AlongX != w.AlongX || OutOf(o, q) > 0f) continue;
                            float gap = q.Line - w.Line;
                            if (gap < Shortest + 0.4f || gap > Longest) continue;
                            float lo = MathF.Max(w.From, q.From - 3f), hi = MathF.Min(w.To, q.To + 3f);
                            for (float s = lo + 0.7f; s < hi; s += 1.7f)
                            {
                                int seed = Hash(w.AlongX ? s : w.Line, w.AlongX ? w.Line : s, 3);
                                float e = s + (seed % 5 - 2) * 0.13f * MathF.Min(gap, 8f);
                                float y0 = HookAt(b, w, s, seed), y1 = y0 > 0f ? HookAt(o, q, e, seed / 5) : 0f;
                                if (y1 > 0f) Offer(all, Hook(w, 1f, s, y0), Hook(q, -1f, e, y1), OverheadEnd.Wall, OverheadEnd.Wall, 0f);
                            }
                        }
                    }
                }
        }

        void Posts(List<Pick> all, IReadOnlyList<PlanPoint> posts, OverheadEnd end, float order)
        {
            foreach (var p in posts)
                foreach (var b in m_Plan.Buildings)
                {
                    if (p.X < b.X0 - Longest || p.X > b.X1 + Longest || p.Z < b.Z0 - Longest || p.Z > b.Z1 + Longest) continue;
                    foreach (var w in b.Walls)
                    {
                        if (!w.Outer) continue;
                        float outward = OutOf(b, w), off = ((w.AlongX ? p.Z : p.X) - w.Line) * outward, along = w.AlongX ? p.X : p.Z;
                        if (off < 3f || off > 13f) continue;
                        for (float s = w.From + 0.7f; s < w.To; s += 1.7f)
                        {
                            if (MathF.Abs(s - along) > off) continue;
                            int seed = Hash(p.X + s, p.Z + w.Line, 5);
                            float y = HookAt(b, w, s, seed);
                            if (y > 0f) Offer(all, Hook(w, outward, s, y), new Vector3(p.X, end == OverheadEnd.Tree ? 3.2f : MathF.Max(3.3f, MathF.Min(4.6f, y + 0.3f)), p.Z), OverheadEnd.Wall, end, order);
                        }
                    }
                }
        }

        void Trees(List<Pick> all, IReadOnlyList<PlanPoint> trees)
        {
            var near = new Dictionary<long, List<int>>();
            for (int i = 0; i < trees.Count; i++)
            {
                var t = trees[i];
                var zone = m_Plan.LayoutAt(t.X, t.Z, m_Map);
                if (zone != MapLayout.Woods && zone != MapLayout.Marsh && zone != MapLayout.Resort || !Lived(t)) continue;
                long k = KeyOf(t.X, t.Z);
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                        if (near.TryGetValue(KeyOf(t.X + dx * Bin, t.Z + dz * Bin), out var l))
                            foreach (int j in l)
                            {
                                float d = trees[j].To(t);
                                if (d < 4.6f || d > 9f) continue;
                                float y = 3f + Hash(t.X, trees[j].Z, 13) % 40 * 0.01f;
                                Offer(all, new Vector3(trees[j].X, y, trees[j].Z), new Vector3(t.X, y + 0.05f, t.Z), OverheadEnd.Tree, OverheadEnd.Tree, zone == MapLayout.Woods ? 0.3f : 0.6f);
                            }
                if (!near.TryGetValue(k, out var own)) near[k] = own = new List<int>();
                own.Add(i);
            }
        }

        /// <summary>사람이 살던 곳이나 다니는 길 곁의 나무인지.</summary>
        bool Lived(PlanPoint t)
        {
            foreach (var b in m_Plan.Buildings) if (t.X > b.X0 - 14f && t.X < b.X1 + 14f && t.Z > b.Z0 - 14f && t.Z < b.Z1 + 14f) return true;
            foreach (var i in m_Plan.Items) if ((i.Kind == PlanProp.Tent || i.Kind == PlanProp.Campfire) && t.To(new PlanPoint(i.X, i.Z)) < 14f) return true;
            return false;
        }

        // ── 무엇을 걸지 ───────────────────────────

        static readonly (OverheadKind kind, int weight)[] s_City = { (OverheadKind.Wire, 32), (OverheadKind.Laundry, 26), (OverheadKind.Banner, 16), (OverheadKind.Bunting, 13), (OverheadKind.Lamps, 13) };
        static readonly (OverheadKind, int)[] s_Homes = { (OverheadKind.Laundry, 55), (OverheadKind.Wire, 45) };
        static readonly (OverheadKind, int)[] s_Works = { (OverheadKind.Cables, 42), (OverheadKind.Pipe, 30), (OverheadKind.Sign, 28) };
        static readonly (OverheadKind, int)[] s_Ward = { (OverheadKind.Wire, 50), (OverheadKind.Laundry, 30), (OverheadKind.Sign, 20) };
        static readonly (OverheadKind, int)[] s_Woods = { (OverheadKind.Herbs, 42), (OverheadKind.Tools, 30), (OverheadKind.Wire, 28) };
        static readonly (OverheadKind, int)[] s_Resort = { (OverheadKind.Lamps, 55), (OverheadKind.Drape, 45) };
        static readonly (OverheadKind, int)[] s_Snow = { (OverheadKind.IceWire, 62), (OverheadKind.FlagRow, 38) };
        static readonly (OverheadKind, int)[] s_Marsh = { (OverheadKind.Net, 34), (OverheadKind.Lantern, 34), (OverheadKind.Moss, 32) };

        public static (OverheadKind kind, int weight)[] MixOf(MapLayout zone)
        {
            switch (zone)
            {
                case MapLayout.Downtown: return s_City;
                case MapLayout.Residential: return s_Homes;
                case MapLayout.Hospital: return s_Ward;
                case MapLayout.Woods: return s_Woods;
                case MapLayout.Resort: return s_Resort;
                case MapLayout.Snow: return s_Snow;
                case MapLayout.Marsh: return s_Marsh;
                default: return s_Works;
            }
        }

        /// <summary>걸린 것이 없이 줄뿐인 갈래: 길을 건너는 줄에도 어울린다.</summary>
        public static bool Plain(OverheadKind k) => k == OverheadKind.Wire || k == OverheadKind.Cables || k == OverheadKind.Pipe || k == OverheadKind.IceWire;

        void Dress()
        {
            var used = new Dictionary<(MapLayout, OverheadKind), int>();
            foreach (var l in Lines)
            {
                int open = 0;
                foreach (bool b in l.Bare) if (!b) open++;
                bool market = false, walls = l.EndA == OverheadEnd.Wall && l.EndB == OverheadEnd.Wall, tree = l.EndB == OverheadEnd.Tree;
                foreach (var s in m_Stalls) market |= Near(new Vector3(l.Mid.X, 0f, l.Mid.Y), s, 16f);
                var mix = MixOf(l.Zone);
                // 정한 몫에 가장 모자란 것부터 고른다: 어느 지도에나 그 지도의 것이 고루 걸린다
                float best = float.MinValue;
                l.Kind = mix[0].kind;
                foreach (var (kind, weight) in mix)
                {
                    bool plain = Plain(kind);
                    if (!plain && open < OverheadLine.Slots / 2 || kind == OverheadKind.Pipe && !walls) continue;
                    used.TryGetValue((l.Zone, kind), out int n);
                    float k = weight * 0.01f / (n + 0.5f);
                    if (market && (kind == OverheadKind.Bunting || kind == OverheadKind.Lamps)) k *= 6f;
                    // 집으로 들어가는 전선은 기둥에서 온다
                    if (l.EndB == OverheadEnd.Post && kind == OverheadKind.Laundry) k *= 0.15f;
                    if (tree && plain) k *= 0.3f;
                    if (!plain && open < OverheadLine.Slots) k *= 0.8f;
                    if (k > best) { best = k; l.Kind = kind; }
                }
                used.TryGetValue((l.Zone, l.Kind), out int c);
                used[(l.Zone, l.Kind)] = c + 1;
                if (l.Kind == OverheadKind.Pipe) l.Sag = 0f;
            }
        }
    }
}
