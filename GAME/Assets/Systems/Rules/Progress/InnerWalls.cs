using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>방의 쓰임. 벽의 마감과 벽에 걸린 것을 가른다.</summary>
    public enum RoomUse { Home, Bed, Kitchen, Bath, School, Ward, Lab, Office, Shop, Works, Store, Hotel, Hall, Chapel, Cabin, Guard }

    /// <summary>안벽의 마감.</summary>
    public enum WallFinish
    {
        /// <summary>벽지</summary>
        Paper,
        /// <summary>위아래 두 빛깔 칠</summary>
        Paint,
        /// <summary>타일 (위쪽은 칠)</summary>
        Tile,
        /// <summary>판자</summary>
        Planks,
        /// <summary>칠한 시멘트 벽돌</summary>
        Block,
        /// <summary>골 진 철판</summary>
        Sheet,
        /// <summary>다듬은 돌</summary>
        Stone,
    }

    /// <summary>건물 갈래의 벽 모양 가운데 안쪽 마감에 드는 것 (RaidWorld.PlanLookOf 와 같은 값).</summary>
    public struct InnerLook
    {
        /// <summary>벽 아래 띠의 높이 (벽보다 3cm 튀어나와 있다).</summary>
        public float BandH;
        /// <summary>바깥벽의 창: 1 보통 창, 2 높이 달린 띠 창, 0 없음.</summary>
        public int Windows;
    }

    /// <summary>열어젖혀 벽에 붙은 문짝 하나.</summary>
    public struct InnerLeaf
    {
        /// <summary>너비 (0 이면 없음)와 모양을 가르는 수.</summary>
        public float Wide;
        public int Seed;
    }

    /// <summary>한 방에서 보이는 벽 한 면. 좌표는 벽 토막의 가운데에서 잰 길이(U), 땅에서의 높이(Y), 벽 겉면에서 튀어나온 거리(O).</summary>
    public sealed class InnerSpan
    {
        /// <summary>벽의 어느 쪽인지 (+1 은 x 나 z 가 커지는 쪽).</summary>
        public float Side;
        public float U0, U1;
        /// <summary>끝이 문인지, 칸막이가 방 가운데에서 끝나는 자리인지.</summary>
        public bool Door0, Door1, Free0, Free1;
        public InnerLeaf Leaf0, Leaf1;
        public GroundPaint.Room Room;
        public RoomUse Use;
        public WallFinish Finish;
        /// <summary>창유리 자리.</summary>
        public readonly List<FacadeRect> Panes = new List<FacadeRect>();
        /// <summary>벽 앞의 가구와 상자, 먼저 걸린 것, 문짝: 이 네모에는 아무것도 달지 않는다.</summary>
        public readonly List<FacadeRect> Taken = new List<FacadeRect>();
    }

    /// <summary>벽 한 토막 (문 사이의 막힌 구간이나 문 위의 벽). 게임에서 한꺼번에 숨는 단위다.</summary>
    public sealed class InnerPiece
    {
        public PlanWall Wall;
        public float From, To;
        /// <summary>문 위의 벽 (2.5m 위부터).</summary>
        public bool Lintel;
        public float Mid => (From + To) * 0.5f;
        public readonly List<InnerSpan> Spans = new List<InnerSpan>();
        /// <summary>윗면을 그릴 구간들 (다른 벽과 만나는 곳은 뺀다).</summary>
        public float Cap0, Cap1;
        /// <summary>끝이 다른 칸막이와 모서리를 이루는지 (동서로 뻗은 벽에만 적는다: 모서리 기둥은 한 번만 세운다), 방 가운데에서 그냥 끝나는지.</summary>
        public bool Corner0, Corner1, Loose0, Loose1;
    }

    /// <summary>
    /// 건물 하나의 안벽: 벽마다 어느 방을 보는지, 그 방에 어울리는 마감이 무엇인지, 열린 문짝을 어디에 붙일 수 있는지 정한다.
    /// 설계도를 읽기만 하고 충돌도 길찾기도 건드리지 않는다. 그리기는 <see cref="InnerWallPaint"/>.
    /// </summary>
    public sealed class InnerWalls
    {
        /// <summary>문 높이와 문틀의 너비.</summary>
        public const float DoorTop = 2.5f, Casing = 0.13f;
        const float Half = PlanBuilding.WallThickness * 0.5f;

        public readonly PlanBuilding Of;
        public readonly InnerLook Look;
        public readonly MapLayout Place;
        public readonly List<InnerPiece> Pieces = new List<InnerPiece>();

        public InnerWalls(MapPlan plan, PlanBuilding b, GroundPaint paint, InnerLook look, MapLayout place, IEnumerable<(PlanWall wall, float side, float at)> hung = null)
        {
            Of = b; Look = look; Place = place;
            if (b.Look == PlanLook.Glasshouse || b.Height < 2.7f) return;
            if (b.Height <= look.BandH + 0.3f) Look.BandH = 0f;
            var rooms = paint.RoomsOf(b);
            var things = Things(plan, b);
            foreach (var w in b.Walls)
            {
                foreach (var (from, to) in w.Solids()) if (to - from >= 0.05f) Pieces.Add(Piece(w, from, to, false, rooms));
                foreach (var d in w.Doors) Pieces.Add(Piece(w, d.At - d.Width * 0.5f, d.At + d.Width * 0.5f, true, rooms));
            }
            foreach (var p in Pieces)
            {
                if (p.Lintel) continue;
                foreach (var s in p.Spans)
                {
                    foreach (var t in things)
                    {
                        float u = (p.Wall.AlongX ? t.x : t.z) - p.Mid, off = ((p.Wall.AlongX ? t.z : t.x) - p.Wall.Line) * s.Side - Half;
                        float wide = p.Wall.AlongX ? t.hx : t.hz, deep = p.Wall.AlongX ? t.hz : t.hx;
                        if (off < -0.1f || off > deep + 0.3f || u + wide < s.U0 || u - wide > s.U1) continue;
                        s.Taken.Add(new FacadeRect(u - wide - 0.06f, 0f, u + wide + 0.06f, t.high + 0.06f));
                    }
                    // 앞서 걸린 액자와 게시판과 소화기
                    if (hung != null) foreach (var h in hung)
                        if (h.wall == p.Wall && h.side == s.Side && h.at > p.From && h.at < p.To) s.Taken.Add(new FacadeRect(h.at - p.Mid - 0.84f, 0.62f, h.at - p.Mid + 0.84f, 2.42f));
                }
            }
            foreach (var w in b.Walls) foreach (var d in w.Doors) Leaves(w, d);
        }

        static List<(float x, float z, float hx, float hz, float high)> Things(MapPlan plan, PlanBuilding b)
        {
            var l = new List<(float, float, float, float, float)>();
            bool In(float x, float z) => x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1;
            foreach (var i in plan.Items)
            {
                if (!In(i.X, i.Z)) continue;
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                if (h < 0.4f) continue;
                double a = i.Yaw * Math.PI / 180.0;
                float c = (float)Math.Abs(Math.Cos(a)) * 0.5f, s = (float)Math.Abs(Math.Sin(a)) * 0.5f;
                l.Add((i.X, i.Z, w * c + d * s, w * s + d * c, h));
            }
            void Spot(float x, float z) { if (In(x, z)) l.Add((x, z, 0.7f, 0.7f, 1.5f)); }
            foreach (var c in plan.Crates) Spot(c.X, c.Z);
            foreach (var p in plan.CacheSpots) Spot(p.X, p.Z);
            foreach (var p in plan.RescueSpots) Spot(p.X, p.Z);
            return l;
        }

        InnerPiece Piece(PlanWall w, float from, float to, bool lintel, List<GroundPaint.Room> rooms)
        {
            var b = Of;
            var p = new InnerPiece { Wall = w, From = from, To = to, Lintel = lintel };
            float lo = Math.Min(w.From, w.To), hi = Math.Max(w.From, w.To), mid = p.Mid, half = (to - from) * 0.5f;
            p.Cap0 = -half; p.Cap1 = half;
            var panes = new List<FacadeRect>();
            if (w.Outer && !lintel)
            {
                // 창 자리는 게임에서 창을 내는 셈(FacadeWall.Panes)을 그대로 쓴다
                var f = new FacadeWall { Of = b, Len = to - from, Height = b.Height, Windows = Look.Windows };
                foreach (var i in b.Walls)
                {
                    if (i.Outer) continue;
                    void Blind(float x, float z) => f.Blind.Add(w.AlongX ? (x - mid, z - w.Line) : (z - mid, x - w.Line));
                    if (i.AlongX) { Blind(i.From, i.Line); Blind(i.To, i.Line); } else { Blind(i.Line, i.From); Blind(i.Line, i.To); }
                }
                panes = f.Panes();
            }
            if (!w.Outer && !lintel)
            {
                // 벽의 끝: 0 그냥 끝남, 1 모서리, 2 지나가는 벽에 닿음
                int Ends(float end)
                {
                    int k = 0;
                    foreach (var o in b.Walls)
                    {
                        if (o.AlongX == w.AlongX) { if (o != w && Math.Abs(o.Line - w.Line) < 0.1f && end > Math.Min(o.From, o.To) - 0.2f && end < Math.Max(o.From, o.To) + 0.2f) return 2; continue; }
                        if (Math.Abs(o.Line - end) > 0.2f) continue;
                        float a = Math.Min(o.From, o.To), c = Math.Max(o.From, o.To);
                        if (a < w.Line - 0.3f && c > w.Line + 0.3f) return 2;
                        if (a < w.Line + 0.2f && c > w.Line - 0.2f) k = k == 1 ? 2 : 1;
                    }
                    return k;
                }
                int e0 = from < lo + 0.01f ? Ends(lo) : 2, e1 = to > hi - 0.01f ? Ends(hi) : 2;
                p.Corner0 = e0 == 1 && w.AlongX; p.Corner1 = e1 == 1 && w.AlongX; p.Loose0 = e0 == 0; p.Loose1 = e1 == 0;
            }
            foreach (float side in new[] { -1f, 1f })
            {
                if (w.Outer && side > 0f != w.Line < (w.AlongX ? b.Z0 + b.Z1 : b.X0 + b.X1) * 0.5f) continue;
                // 이쪽에서 와 닿는 벽마다 끊는다
                var cuts = new List<float>();
                foreach (var o in b.Walls)
                {
                    if (o == w || o.AlongX == w.AlongX || o.Line < from - 0.2f || o.Line > to + 0.2f) continue;
                    float a = (Math.Min(o.From, o.To) - w.Line) * side, c = (Math.Max(o.From, o.To) - w.Line) * side;
                    if (Math.Min(a, c) < 0.25f && Math.Max(a, c) > 0.3f) cuts.Add(o.Line);
                    if (!w.Outer && Math.Min(a, c) < 0.25f && Math.Max(a, c) > -0.25f)
                    {
                        // 벽 끝이 다른 벽에 닿으면 윗면은 그 앞에서 멈춘다
                        if (o.Line - from < 0.2f) p.Cap0 = Math.Max(p.Cap0, o.Line + Half - mid);
                        if (to - o.Line < 0.2f) p.Cap1 = Math.Min(p.Cap1, o.Line - Half - mid);
                    }
                }
                cuts.Sort();
                float at = from;
                bool met = false;
                for (int i = 0; i <= cuts.Count; i++)
                {
                    bool last = i == cuts.Count;
                    float end = last ? to : cuts[i] - Half;
                    if (end - at > 0.04f)
                    {
                        float m = (at + end) * 0.5f, n = w.Line + side * 0.32f;
                        GroundPaint.Room room = null;
                        // 가운데가 방을 나눈 네모들의 이음매에 꼭 걸릴 수 있어 조금씩 비켜 가며 찾는다
                        for (int k = 0; k < 3 && room == null; k++)
                        {
                            float q = m + (k == 0 ? 0f : k == 1 ? 0.23f : -0.31f) * Math.Min(1f, end - at);
                            foreach (var r in rooms) if (w.AlongX ? r.Holds(q, n, 0f) : r.Holds(n, q, 0f)) { room = r; break; }
                        }
                        if (room != null)
                        {
                            var s = new InnerSpan { Side = side, U0 = at - mid, U1 = end - mid, Room = room };
                            if (!lintel)
                            {
                                s.Door0 = !met && from > lo + 0.01f; s.Door1 = last && to < hi - 0.01f;
                                s.Free0 = !met && !s.Door0 && !w.Outer; s.Free1 = last && !s.Door1 && !w.Outer;
                            }
                            s.Use = UseOf(b, room, Place);
                            s.Finish = FinishOf(b, room, s.Use, Place);
                            foreach (var q in panes) if (q.U1 > s.U0 && q.U0 < s.U1) s.Panes.Add(q);
                            p.Spans.Add(s);
                        }
                    }
                    if (last) break;
                    at = Math.Max(at, cuts[i] + Half); met = true;
                }
            }
            return p;
        }

        // ── 문짝 ─────────────────────────────

        /// <summary>열린 문짝은 문 옆 벽에 납작하게 붙는다. 붙을 자리가 없으면 떨어져 나간 문이다.</summary>
        void Leaves(PlanWall w, PlanDoor d)
        {
            float from = d.At - d.Width * 0.5f, to = d.At + d.Width * 0.5f;
            // 차가 드나드는 넓은 문은 말아 올린 덧문이라 문짝이 없다
            if (d.Width > 3f) return;
            int seed = Seed((int)Math.Round(d.At * 10f), (int)Math.Round(w.Line * 10f), w.AlongX ? 3 : 4);
            if (seed % 100 < 8) return;
            bool two = d.Width > 1.6f;
            float wide = (two ? d.Width * 0.5f : d.Width) - 0.06f;
            float first = seed / 100 % 2 == 0 ? 1f : -1f;
            InnerSpan best0 = null, best1 = null;
            int most = 0;
            foreach (float side in new[] { first, -first })
            {
                InnerSpan a = null, c = null;
                foreach (var p in Pieces)
                {
                    if (p.Lintel || p.Wall != w) continue;
                    foreach (var s in p.Spans)
                    {
                        if (s.Side != side) continue;
                        if (s.Door1 && Math.Abs(p.To - from) < 0.02f && Fits(s, s.U1 - wide - 0.06f, s.U1)) a = s;
                        if (s.Door0 && Math.Abs(p.From - to) < 0.02f && Fits(s, s.U0, s.U0 + wide + 0.06f)) c = s;
                    }
                }
                if (!two && a != null) c = null;
                int n = (a != null ? 1 : 0) + (c != null ? 1 : 0);
                if (n > most) { most = n; best0 = a; best1 = c; }
            }
            if (best0 != null) { best0.Leaf1 = new InnerLeaf { Wide = wide, Seed = seed }; best0.Taken.Add(new FacadeRect(best0.U1 - wide - 0.08f, 0f, best0.U1, DoorTop)); }
            if (best1 != null) { best1.Leaf0 = new InnerLeaf { Wide = wide, Seed = seed + 50 }; best1.Taken.Add(new FacadeRect(best1.U0, 0f, best1.U0 + wide + 0.08f, DoorTop)); }
        }

        static bool Fits(InnerSpan s, float u0, float u1)
        {
            if (u0 < s.U0 || u1 > s.U1) return false;
            var q = new FacadeRect(u0, 0f, u1, DoorTop);
            foreach (var t in s.Taken) if (t.Hits(q)) return false;
            foreach (var t in s.Panes) if (new FacadeRect(t.U0 - 0.2f, t.Y0 - 0.2f, t.U1 + 0.2f, t.Y1 + 0.2f).Hits(q)) return false;
            return true;
        }

        // ── 쓰임과 마감 ─────────────────────────

        internal static int Seed(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 73856093u ^ (uint)b * 19349663u ^ (uint)c * 83492791u;
                h = (h ^ (h >> 15)) * 2246822519u;
                return (int)((h ^ (h >> 13)) & 0x7fffffff);
            }
        }

        internal static int SeedOf(PlanBuilding b, GroundPaint.Room r, int salt) => Seed((int)Math.Round(b.X0 * 10f), (int)Math.Round(b.Z0 * 10f) + r.Id * 977, salt);

        static bool Named(PlanBuilding b, params string[] words) { foreach (var w in words) if (b.Name.Contains(w)) return true; return false; }

        /// <summary>방에 놓인 것과 건물의 이름, 겉모습으로 쓰임을 안다.</summary>
        public static RoomUse UseOf(PlanBuilding b, GroundPaint.Room r, MapLayout place)
        {
            var k = b.Look;
            bool sleep = Named(b, "숙직실", "숙소", "막사", "병영", "기숙사", "객실");
            if (r.Has(PlanProp.Toilet, PlanProp.Bathtub, PlanProp.Washer) && r.Area < 160f || Named(b, "목욕탕", "찜질방", "세면장", "온천탕", "세탁")) return RoomUse.Bath;
            if (r.Has(PlanProp.OpTable, PlanProp.Capsule) || k == PlanLook.Lab) return RoomUse.Lab;
            if (r.Has(PlanProp.Kitchen, PlanProp.Fridge) && r.Area < 90f || Named(b, "분식", "식당")) return RoomUse.Kitchen;
            if (k == PlanLook.Hospital || Named(b, "약국", "의원", "진료소", "병원", "요양")) return RoomUse.Ward;
            if (r.Has(PlanProp.SchoolDesk) || Named(b, "학교", "유치원")) return RoomUse.School;
            if (k == PlanLook.Chapel || Named(b, "예배당", "납골당")) return RoomUse.Chapel;
            if (Named(b, "경비", "경찰", "파출", "무기고", "방공호", "요새", "초소", "사령부")) return RoomUse.Guard;
            if (k == PlanLook.Hotel) return RoomUse.Hotel;
            if (!sleep && (r.Has(PlanProp.Machine, PlanProp.Press, PlanProp.Conveyor, PlanProp.Kiln, PlanProp.Forklift, PlanProp.Generator, PlanProp.Truck, PlanProp.Workbench) || Named(b, "정비", "발전", "배전", "보일러", "난방", "차고", "소방"))) return RoomUse.Works;
            if (!sleep && Named(b, "창고", "헛간", "마구간", "격납", "저장")) return RoomUse.Store;
            if (r.Has(PlanProp.Bed, PlanProp.BunkBed, PlanProp.Crib) || sleep) return k == PlanLook.Cabin ? RoomUse.Cabin : RoomUse.Bed;
            if (k == PlanLook.Factory || k == PlanLook.Metal) return r.Area < 40f && r.Has(PlanProp.Desk, PlanProp.Bookshelf) ? RoomUse.Office : r.Area > 60f ? RoomUse.Works : RoomUse.Store;
            if (k == PlanLook.Stone || Named(b, "도서관", "극장", "박물", "미술", "회관", "은행", "강당", "체육관") && r.Area > 50f) return RoomUse.Hall;
            if (k == PlanLook.Cabin) return RoomUse.Cabin;
            if (k == PlanLook.Shop) return RoomUse.Shop;
            if (k == PlanLook.Office || k == PlanLook.Glass) return Named(b, "아파트", "주택") ? RoomUse.Home : RoomUse.Office;
            return RoomUse.Home;
        }

        static WallFinish FinishOf(PlanBuilding b, GroundPaint.Room r, RoomUse use, MapLayout place)
        {
            int pick = SeedOf(b, r, 21) % 10;
            bool wild = place == MapLayout.Woods || place == MapLayout.Marsh, yard = place == MapLayout.Factory || place == MapLayout.Port;
            switch (use)
            {
                case RoomUse.Bath: case RoomUse.Kitchen: return b.Look == PlanLook.Cabin && pick < 5 ? WallFinish.Planks : WallFinish.Tile;
                case RoomUse.Lab: return pick < 5 ? WallFinish.Tile : pick < 8 ? WallFinish.Paint : WallFinish.Sheet;
                case RoomUse.Ward: return pick < 4 ? WallFinish.Tile : WallFinish.Paint;
                case RoomUse.School: return pick < 7 ? WallFinish.Paint : WallFinish.Paper;
                case RoomUse.Guard: return pick < 5 ? WallFinish.Block : WallFinish.Paint;
                case RoomUse.Works: return b.Look == PlanLook.Metal || b.Look == PlanLook.Factory ? (pick < 5 ? WallFinish.Sheet : pick < 8 ? WallFinish.Block : WallFinish.Paint) : pick < 7 ? WallFinish.Block : WallFinish.Paint;
                case RoomUse.Store: return wild && pick < 6 ? WallFinish.Planks : pick < 6 ? WallFinish.Block : pick < 8 ? WallFinish.Sheet : WallFinish.Paint;
                case RoomUse.Cabin: return pick < 9 ? WallFinish.Planks : WallFinish.Paper;
                case RoomUse.Hall when b.Look != PlanLook.Stone: return pick < 5 ? WallFinish.Paper : pick < 8 ? WallFinish.Planks : WallFinish.Paint;
                case RoomUse.Hall: case RoomUse.Chapel: return pick < 7 ? WallFinish.Stone : WallFinish.Paint;
                case RoomUse.Hotel: return pick < 8 ? WallFinish.Paper : WallFinish.Paint;
                case RoomUse.Office: return pick < (yard ? 8 : 5) ? WallFinish.Paint : pick < 8 ? WallFinish.Paper : WallFinish.Planks;
                case RoomUse.Shop: return pick < 5 ? WallFinish.Paper : pick < 8 ? WallFinish.Paint : WallFinish.Planks;
                default: return wild && pick < 4 || place == MapLayout.Snow && pick < 3 ? WallFinish.Planks : pick < 8 ? WallFinish.Paper : WallFinish.Paint;
            }
        }
    }
}
