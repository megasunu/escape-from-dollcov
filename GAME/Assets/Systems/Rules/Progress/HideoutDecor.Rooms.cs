using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>되찾은 방과 복도와 작업 마당과 계단: 쓰임과 거처 등급에 맞는 벽·바닥·창·등.</summary>
    public sealed partial class HideoutDecor
    {
        static (Tint, Tint) Two(float r, float g, float b, float r2, float g2, float b2) => (C(r, g, b), C(r2, g2, b2));
        static readonly Tint s_Board = C(0.55f, 0.4f, 0.26f), s_Dark = C(0.25f, 0.17f, 0.11f), s_Metal = C(0.34f, 0.35f, 0.36f), s_Gold = C(0.74f, 0.6f, 0.3f), s_Bulb = C(1f, 0.94f, 0.72f), s_Brick = C(0.52f, 0.3f, 0.23f), s_Chalk = C(0.7f, 0.66f, 0.59f);
        static readonly Tint s_Warm = C(1f, 0.76f, 0.44f), s_Day = C(0.86f, 0.93f, 1f);

        /// <summary>방의 쓰임과 마감. 방 이름표와 이름으로 알고, 모르는 방(모드)은 갈래와 층으로 정한다.</summary>
        public static (RoomUse use, WallFinish finish) UseOf(RoomDefinition r)
        {
            bool Is(params string[] words) { foreach (var w in words) if ((r.Id ?? "").Contains(w) || (r.Name ?? "").Contains(w)) return true; return false; }
            if (Is("kitchen", "부엌", "주방")) return (RoomUse.Kitchen, WallFinish.Tile);
            if (Is("bath", "욕실", "세면")) return (RoomUse.Bath, WallFinish.Tile);
            if (Is("lab", "실험")) return (RoomUse.Lab, WallFinish.Tile);
            if (Is("boiler", "보일러")) return (RoomUse.Works, WallFinish.Block);
            if (Is("power", "발전")) return (RoomUse.Works, WallFinish.Sheet);
            if (Is("cellar", "저장")) return (RoomUse.Store, WallFinish.Stone);
            if (Is("store", "창고")) return (RoomUse.Store, WallFinish.Planks);
            if (Is("attic", "다락")) return (RoomUse.Cabin, WallFinish.Planks);
            if (Is("research", "연구")) return (RoomUse.School, WallFinish.Paint);
            if (Is("study", "서재")) return (RoomUse.Home, WallFinish.Paper);
            if (r.Kind == RoomKind.Display) return (RoomUse.Hall, WallFinish.Paint);
            if (Is("bed", "침실", "끝 방")) return (RoomUse.Bed, StableHash(r.Id) % 3 == 0 ? WallFinish.Planks : WallFinish.Paper);
            if (r.Floor == Floor.Basement) return (r.Kind == RoomKind.Living ? RoomUse.Guard : RoomUse.Works, WallFinish.Block);
            return r.Kind == RoomKind.Work ? (RoomUse.Works, WallFinish.Paint) : (RoomUse.Home, WallFinish.Paper);
        }

        /// <summary>층과 등급의 빛깔. 등급이 오르면 낡은 자리가 사라지고 커튼이 늘며, 무너진 방은 벽지가 뜯기고 그을렸다.</summary>
        WallMood MoodOf(bool whole)
        {
            var m = new WallMood
            {
                Papers = m_Base ? new[] { Two(0.56f, 0.55f, 0.5f, 0.36f, 0.34f, 0.3f) }
                    : Plan.Level <= 0 ? new[] { Two(0.8f, 0.69f, 0.55f, 0.58f, 0.37f, 0.29f), Two(0.72f, 0.72f, 0.57f, 0.42f, 0.46f, 0.3f), Two(0.79f, 0.66f, 0.61f, 0.55f, 0.32f, 0.32f) }
                    : Plan.Level == 1 ? new[] { Two(0.83f, 0.7f, 0.7f, 0.6f, 0.37f, 0.42f), Two(0.66f, 0.74f, 0.78f, 0.36f, 0.47f, 0.58f), Two(0.72f, 0.77f, 0.66f, 0.41f, 0.52f, 0.38f), Two(0.8f, 0.75f, 0.61f, 0.6f, 0.46f, 0.26f), Two(0.74f, 0.69f, 0.78f, 0.47f, 0.38f, 0.55f) }
                    : new[] { Two(0.44f, 0.54f, 0.47f, 0.68f, 0.58f, 0.34f), Two(0.5f, 0.42f, 0.49f, 0.7f, 0.58f, 0.38f), Two(0.43f, 0.49f, 0.58f, 0.68f, 0.6f, 0.4f) },
                Paints = m_Base ? new[] { Two(0.58f, 0.6f, 0.58f, 0.34f, 0.4f, 0.42f), Two(0.6f, 0.57f, 0.5f, 0.4f, 0.33f, 0.28f) }
                    : Plan.Level >= 2 ? new[] { Two(0.8f, 0.78f, 0.72f, 0.5f, 0.29f, 0.27f), Two(0.77f, 0.79f, 0.75f, 0.28f, 0.42f, 0.38f) }
                    : new[] { Two(0.79f, 0.73f, 0.6f, 0.5f, 0.42f, 0.3f), Two(0.76f, 0.76f, 0.68f, 0.4f, 0.48f, 0.4f) },
                Tiles = m_Base ? new[] { Two(0.7f, 0.76f, 0.74f, 0.3f, 0.46f, 0.46f) } : new[] { Two(0.82f, 0.82f, 0.76f, 0.38f, 0.55f, 0.52f), Two(0.8f, 0.79f, 0.78f, 0.5f, 0.34f, 0.3f), Two(0.76f, 0.82f, 0.85f, 0.32f, 0.47f, 0.6f) },
                Woods = Plan.Level >= 2 ? new[] { C(0.5f, 0.33f, 0.21f), C(0.44f, 0.29f, 0.2f) } : new[] { C(0.58f, 0.42f, 0.27f), C(0.52f, 0.37f, 0.24f) },
                Doors = new[] { C(0.5f, 0.34f, 0.22f) },
                Wear = whole ? new[] { 0f, 0.55f, 0.34f, 0.2f, 0.08f, 0f }[Grade] * (m_Base ? 1.3f : 1f) : 1.5f,
                Scars = whole ? (m_Base ? new[] { (WallWear.Mold, 30), (WallWear.Crack, 30), (WallWear.Stain, 30) } : new[] { (WallWear.Ghost, 34), (WallWear.Crack, 30), (WallWear.Stain, 20) })
                    : m_Base ? new[] { (WallWear.Mold, 26), (WallWear.Crack, 24), (WallWear.Brick, 26), (WallWear.Rust, 14), (WallWear.Moss, 12) }
                    : new[] { (WallWear.Peel, 42), (WallWear.Brick, 26), (WallWear.Crack, 16), (WallWear.Soot, 12), (WallWear.Ghost, 6), (WallWear.Scrawl, 4) },
                Curtains = 30 + Grade * 16, Blinds = 26, Boards = Grade == 1 ? 14 : 0, Sheets = Grade == 1 ? 12 : 0,
            };
            // 무너진 방의 벽지는 빛이 바랬다
            if (!whole)
                foreach (var l in new[] { m.Papers, m.Paints, m.Tiles })
                    for (int i = 0; i < l.Length; i++) l[i] = (Tint.Mix(l[i].a, C(0.42f, 0.39f, 0.35f), 0.45f) * 0.8f, Tint.Mix(l[i].b, C(0.3f, 0.27f, 0.24f), 0.45f) * 0.8f);
            return m;
        }

        Dress DressOf(RoomDefinition r, bool whole)
        {
            var (use, finish) = UseOf(r);
            return new Dress
            {
                Use = use, Finish = finish, Mood = MoodOf(whole), Bare = !whole,
                // 넓은 방의 무늬를 골라 면을 아낀다
                Room = new GroundPaint.Room { Id = (StableHash(r.Id) & 0x3ff), Area = 90f },
                Band = whole && Grade >= 4 && finish == WallFinish.Paper ? 0.86f : 0f,
            };
        }

        // ── 바닥 ─────────────────────────────

        /// <summary>바닥 한 장: 벽에 가까울수록 어둡다.</summary>
        void Ground(HideLayer l, float x0, float z0, float x1, float z1, Tint c, float y = 0f, float rim = 0.5f, float dark = 0.62f)
        {
            rim = Math.Min(rim, Math.Min(x1 - x0, z1 - z0) * 0.4f);
            Flat(l, -1, x0 + rim, z0 + rim, x1 - rim, z1 - rim, y, c, 1f);
            HidePoint a = new HidePoint(x0, y, z0), b = new HidePoint(x0, y, z1), e = new HidePoint(x1, y, z1), d = new HidePoint(x1, y, z0);
            HidePoint ia = new HidePoint(x0 + rim, y, z0 + rim), ib = new HidePoint(x0 + rim, y, z1 - rim), ie = new HidePoint(x1 - rim, y, z1 - rim), id = new HidePoint(x1 - rim, y, z0 + rim);
            var o = c * dark;
            void Side(HidePoint p, HidePoint q, HidePoint iq, HidePoint ip) => m_Pen.Quad(l, -1, p, q, iq, ip, s_Up, o, o, c, c, 1f);
            Side(a, b, ib, ia); Side(b, e, ie, ib); Side(e, d, id, ie); Side(d, a, ia, id);
        }

        /// <summary>두 빛깔 타일: 바탕 한 장에 어두운 칸만 얹는다.</summary>
        void Checks(float x0, float z0, float x1, float z1, float step, Tint a, Tint b)
        {
            Ground(HideLayer.Bare, x0, z0, x1, z1, a, 0f, 0.35f, 0.72f);
            int nx = Math.Max(1, (int)Math.Round((x1 - x0) / step)), nz = Math.Max(1, (int)Math.Round((z1 - z0) / step));
            float sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++) for (int k = (i & 1); k < nz; k += 2) Flat(HideLayer.Bare, -1, x0 + i * sx + 0.01f, z0 + k * sz + 0.01f, x0 + (i + 1) * sx - 0.01f, z0 + (k + 1) * sz - 0.01f, 0.004f, b * Rnd(0.92f, 1.06f), 0.6f);
        }

        Tint FloorTint => m_Base ? C(0.36f, 0.36f, 0.37f) : m_Roof ? C(0.45f, 0.47f, 0.42f) : Plan.Floor == Floor.Third ? C(0.42f, 0.3f, 0.22f) : C(0.5f, 0.38f, 0.27f);
        HideLayer FloorLayer => m_Base || m_Roof ? HideLayer.Bare : HideLayer.Boards;

        /// <summary>시멘트 바닥의 금.</summary>
        void Cracks(float x0, float z0, float x1, float z1, int n, Tint c)
        {
            for (; n > 0; n--)
            {
                float x = Rnd(x0, x1), z = Rnd(z0, z1), a = Rnd(0f, 6.28f);
                for (int k = 0; k < 5; k++)
                {
                    a += Rnd(-0.6f, 0.6f);
                    float l = Rnd(0.18f, 0.4f), nx = x + (float)Math.Cos(a) * l, nz = z + (float)Math.Sin(a) * l;
                    if (nx < x0 || nx > x1 || nz < z0 || nz > z1) break;
                    Tilted(HideLayer.Bare, (x + nx) * 0.5f, (z + nz) * 0.5f, 0.005f, l, 0.018f - k * 0.002f, a, c, 0.3f);
                    x = nx; z = nz;
                }
            }
        }

        /// <summary>벽 밑동: 벽이 숨어도 방의 윤곽이 바닥에 남는다.</summary>
        void Sill(float x0, float z0, float x1, float z1) => Flat(HideLayer.Bare, -1, x0, z0, x1, z1, -0.004f, C(0.2f, 0.17f, 0.15f), 0.6f);

        // ── 방 ──────────────────────────────

        void Room(int index)
        {
            var r = Plan.Rooms[index];
            var j = m_Jags[r.Room.Id];
            m_R = new Random(StableHash(r.Room.Id) ^ 0x5a17);
            int g = j.Group;
            float inw = r.Inward, back = Back(r), x0 = r.X + T, x1 = r.X + r.W - T, zd = r.DoorZ + inw * T, zb = back - inw * T, z0 = Math.Min(zd, zb), z1 = Math.Max(zd, zb), cx = r.X + r.W * 0.5f;
            var body = j.Whole ? (m_Base ? C(0.46f, 0.46f, 0.47f) : C(0.74f, 0.69f, 0.62f)) : C(0.38f, 0.27f, 0.22f);
            var top = j.Whole ? TopTint : s_Brick * 1.05f;
            // 벽의 몸: 모서리에서 겹치지 않게 옆벽은 안쪽만
            float seg = r.W / j.Back.Length;
            for (int i = 0; i < j.Back.Length; i++)
            {
                float a = r.X + seg * i, l = i == 0 ? 0f : j.Back[i - 1], n = i == j.Back.Length - 1 ? 0f : j.Back[i + 1];
                Cube(HideLayer.Shell, g, a, 0f, Math.Min(back, zb), a + seg, j.Back[i], Math.Max(back, zb), body, 0.9f, 49 | (l < j.Back[i] ? 4 : 0) | (n < j.Back[i] ? 8 : 0), top);
            }
            Cube(HideLayer.Shell, g, r.X, 0f, z0, x0, j.Left, z1, body, 0.9f, 61, top);
            Cube(HideLayer.Shell, g, x1, 0f, z0, r.X + r.W, j.Right, z1, body, 0.9f, 61, top);
            Gap(r, j, g, zd);
            Sill(r.X, Math.Min(back, zb), r.X + r.W, Math.Max(back, zb)); Sill(r.X, z0, x0, z1); Sill(x1, z0, r.X + r.W, z1);
            if (!m_Base) Outer(r, j, g, back);

            if (j.Whole) Furnish(r, j, g, x0, z0, x1, z1, zb, cx); else Wreck(r, j, g, x0, z0, x1, z1, zb, cx);
        }

        Tint TopTint => m_Base ? C(0.4f, 0.4f, 0.41f) : m_Roof ? C(0.56f, 0.55f, 0.52f) : Grade >= 4 ? C(0.46f, 0.31f, 0.2f) : C(0.6f, 0.53f, 0.44f);

        /// <summary>이웃한 벽 사이의 틈을 벽돌로 메운다.</summary>
        void Gap(RoomPlot r, Jag j, int g, float zd)
        {
            float a = r.X + r.W, b = 0f, high = 0f, far = 0f;
            foreach (var o in Plan.Rooms)
                if (o.North == r.North && o.X > r.X && o.X - a < 0.3f) { b = o.X; high = m_Jags[o.Room.Id].Left; far = r.Inward > 0f ? Math.Min(Back(r), Back(o)) : Math.Max(Back(r), Back(o)); }
            if (b == 0f && Plan.HasHall && Plan.HallX0 - T - a < 0.3f) { b = Plan.HallX0 - T; high = WallH; far = r.Inward * Math.Min(Math.Abs(Back(r)), HideoutLayout.HallDepth * 0.5f); }
            if (b - a < 0.02f) return;
            float h = Math.Min(high, j.Right) - 0.03f, lo = Math.Min(zd, far), hi = Math.Max(zd, far);
            Cube(HideLayer.Shell, g, a, 0f, lo, b, h, hi, s_Brick * 0.8f, 0.8f, 1 | 16 | 32, s_Brick * 0.72f);
            Sill(a, lo, b, hi);
        }

        void Furnish(RoomPlot r, Jag j, int g, float x0, float z0, float x1, float z1, float zb, float cx)
        {
            var d = DressOf(r.Room, true);
            float inw = r.Inward;
            // 바닥
            if (m_Roof) Turf(x0, z0, x1, z1);
            else if (d.Use == RoomUse.Kitchen) Checks(x0, z0, x1, z1, 0.5f, C(0.72f, 0.68f, 0.58f), C(0.34f, 0.36f, 0.34f));
            else if (d.Use == RoomUse.Bath) Checks(x0, z0, x1, z1, 0.36f, C(0.68f, 0.74f, 0.74f), C(0.36f, 0.5f, 0.54f));
            else if (d.Use == RoomUse.Lab) Checks(x0, z0, x1, z1, 0.6f, C(0.6f, 0.64f, 0.62f), C(0.5f, 0.56f, 0.55f));
            else if (r.Room.Kind == RoomKind.Display) Checks(x0, z0, x1, z1, 0.8f, C(0.74f, 0.71f, 0.65f), C(0.5f, 0.46f, 0.42f));
            else if (m_Base)
            {
                Ground(HideLayer.Bare, x0, z0, x1, z1, FloorTint * 1.15f);
                Cracks(x0 + 0.3f, z0 + 0.3f, x1 - 0.3f, z1 - 0.3f, 4, FloorTint * 0.5f);
                // 배수구와 젖은 자리
                float gx = x0 + (x1 - x0) * 0.24f, gz = (z0 + z1) * 0.5f;
                Spill(HideLayer.Bare, gx, gz, 0.003f, 0.9f, 0.6f, FloorTint * 0.7f, FloorTint * 1.08f, 0.6f);
                Flat(HideLayer.Bare, -1, gx - 0.17f, gz - 0.17f, gx + 0.17f, gz + 0.17f, 0.007f, s_Metal * 0.8f, 0.2f);
                for (int i = 0; i < 4; i++) Flat(HideLayer.Bare, -1, gx - 0.13f, gz - 0.125f + i * 0.07f, gx + 0.13f, gz - 0.09f + i * 0.07f, 0.01f, C(0.06f, 0.06f, 0.07f), 0f);
            }
            else Ground(HideLayer.Boards, x0, z0, x1, z1, r.Room.Kind == RoomKind.Work ? C(0.46f, 0.42f, 0.36f) : FloorTint * 1.12f);
            if (m_Roof) { Parapet(r, j, g, x0, z0, x1, z1); return; }

            // 창 (지하는 창 대신 벽등)
            var panes = new List<FacadeRect>();
            float bz = zb + inw * T * 0.5f;
            if (!m_Base)
            {
                int wins = r.W > 6.5f ? 2 : 1;
                for (int i = 0; i < wins; i++)
                {
                    float wx = r.X + r.W * (i + 1f) / (wins + 1f);
                    panes.Add(new FacadeRect(wx - 0.48f, 1.145f, wx + 0.48f, 1.955f));
                    // 창에서 바닥으로 비껴 드는 빛
                    float reach = Plan.Level >= 1 ? 1.35f : 1.1f;
                    if (Sky != null) WindowLight(wx, zb, 0f, -inw, 0.48f, 1.145f, 1.955f, new FacadeRect(x0, z0, x1, z1));
                    else m_Pen.Glow(new HidePoint(wx + 0.35f, 0.03f, zb - inw * (0.5f + reach)), new HidePoint(0.85f, 0f, 0f), new HidePoint(0.45f, 0f, -inw * reach * 1.15f), Plan.Level >= 2 ? C(1f, 0.86f, 0.62f) : s_Day, 0.5f, 0f);
                }
            }
            Line(g, d, true, bz, -inw, x0, x1, WallH, 0f, panes, null, panes.Count == 0 ? 0 : 1, true);
            // 모은 것을 거는 자리를 먼저 정하고, 나머지 벽을 액자와 살림으로 채운다
            var left = new List<FacadeRect>(); var right = new List<FacadeRect>();
            Exhibits(r, g, d.Use, x0, z0, x1, z1, left, right);
            Line(g, d, false, r.X + T * 0.5f, 1f, z0, z1, WallH, 0f, null, left, d.Use == RoomUse.Home || d.Use == RoomUse.Hall ? 2 : d.Use == RoomUse.Bed ? 1 : 0, true);
            Line(g, d, false, r.X + r.W - T * 0.5f, -1f, z0, z1, WallH, 0f, null, right, d.Use == RoomUse.Home || d.Use == RoomUse.Hall ? 2 : 0, true);
            Crown(g, true, zb + inw * T * 0.5f, r.X, r.X + r.W); Crown(g, false, r.X + T * 0.5f, z0, z1); Crown(g, false, r.X + r.W - T * 0.5f, z0, z1);
            // 지하의 벽등
            if (m_Base)
                foreach (float k in new[] { 0.25f, 0.75f })
                {
                    var f = new Face(true, zb, -inw); float u = r.X + r.W * k;
                    Trim(g, f, u - 0.1f, 1.9f, u + 0.1f, 2.18f, 0.05f, s_Metal, 0.2f); Trim(g, f, u - 0.07f, 1.94f, u + 0.07f, 2.13f, 0.12f, s_Bulb, 0f);
                    foreach (float s in new[] { -0.045f, 0f, 0.045f }) Put(g, f, u + s - 0.006f, 1.93f, u + s + 0.006f, 2.14f, 0.124f, s_Metal * 0.6f, 0f);
                    m_Pen.Glow(new HidePoint(u, 0.03f, zb - inw * 0.95f), new HidePoint(1.3f, 0f, 0f), new HidePoint(0f, 0f, 1.1f), s_Warm, 0.55f * LampOn(d.Use, false), FaultOf(u, zb));
                }
            Lamp(g, x0, x1, cx, (z0 + z1) * 0.5f, d.Use);
        }

        /// <summary>벽 윗면: 가운데의 덮개 널과 양쪽의 가는 그늘.</summary>
        void Crown(int g, bool alongX, float line, float u0, float u1)
        {
            float y = WallH + 0.004f + (alongX ? 0f : 0.002f), w = T * 0.5f - 0.028f;
            var c = TopTint * (Grade >= 4 ? 1.35f : 1.14f);
            if (alongX) Flat(HideLayer.Lining, g, u0 + 0.02f, line - w, u1 - 0.02f, line + w, y, c, 0.7f); else Flat(HideLayer.Lining, g, line - w, u0, line + w, u1, y, c, 0.7f);
            if (Grade < 5 || m_Base) return;
            // 거점 등급: 금빛 선
            if (alongX) Flat(HideLayer.Lining, g, u0 + 0.02f, line - 0.008f, u1 - 0.02f, line + 0.008f, y + 0.004f, s_Gold, 0.2f); else Flat(HideLayer.Lining, g, line - 0.008f, u0, line + 0.008f, u1, y + 0.004f, s_Gold, 0.2f);
        }

        /// <summary>벽에서 벽으로 건넨 전선과 거기 매단 등. 등급이 오르면 갓이 고와진다.</summary>
        void Lamp(int g, float x0, float x1, float x, float z, RoomUse use)
        {
            float y = WallH - 0.06f;
            var l = HideLayer.Lining; var wire = C(0.1f, 0.09f, 0.09f);
            Wire(l, g, new HidePoint(x0, y, z), new HidePoint(x, y - 0.1f, z), 0.016f, wire); Wire(l, g, new HidePoint(x, y - 0.1f, z), new HidePoint(x1, y, z), 0.016f, wire);
            Hang(g, x, y - 0.1f, z, use);
        }

        void Hang(int g, float x, float y, float z, RoomUse use)
        {
            var l = HideLayer.Lining; var wire = C(0.1f, 0.09f, 0.09f);
            bool corridor = use == RoomUse.Hotel || use == RoomUse.Guard; float on = LampOn(use, corridor); var bulb = Sky == null ? s_Bulb : Bulb(on);
            bool plain = m_Base || use == RoomUse.Works || use == RoomUse.Store || use == RoomUse.Lab || use == RoomUse.Kitchen;
            Cube(l, g, x - 0.008f, y - 0.3f, z - 0.008f, x + 0.008f, y, z + 0.008f, wire, 0f, 60);
            if (Grade == 1) { Drum(l, g, x, y - 0.35f, y - 0.29f, z, 0.03f, 0.022f, 6, s_Metal, s_Metal, 0.1f); Drum(l, g, x, y - 0.46f, y - 0.35f, z, 0.05f, 0.05f, 6, bulb, bulb, 0f); }
            else if (plain || Grade == 2) { var c = plain ? C(0.28f, 0.38f, 0.36f) : C(0.62f, 0.58f, 0.5f); Drum(l, g, x, y - 0.42f, y - 0.28f, z, 0.19f, 0.045f, 10, c, c * 1.1f, 0.2f); Drum(l, g, x, y - 0.46f, y - 0.42f, z, 0.07f, 0.1f, 6, bulb, bulb, 0f); }
            else
            {
                var c = Plan.Level >= 2 ? C(0.72f, 0.5f, 0.32f) : C(0.86f, 0.76f, 0.58f);
                Drum(l, g, x, y - 0.5f, y - 0.28f, z, 0.21f, 0.12f, 12, c, bulb, 0.3f); Drum(l, g, x, y - 0.515f, y - 0.49f, z, 0.215f, 0.215f, 12, c * 0.6f, c * 0.6f, 0.2f, false);
                if (Grade >= 5) Drum(l, g, x, y - 0.29f, y - 0.265f, z, 0.125f, 0.125f, 12, s_Gold, s_Gold, 0.1f, false);
            }
            Shine(x, y, z, on);
        }

        /// <summary>가는 줄: 위에서 보이는 면과 옆에서 보이는 면 하나씩.</summary>
        void Wire(HideLayer l, int g, HidePoint a, HidePoint b, float w, Tint c)
        {
            var d = (b - a).Unit(); var s = HidePoint.Cross(d, s_Up); s = (s.Length < 0.01f ? new HidePoint(1f, 0f, 0f) : s.Unit()) * (w * 0.5f);
            var u = new HidePoint(0f, w * 0.5f, 0f);
            Quad(l, g, a - s, a + s, b + s, b - s, s_Up, c, 0f);
            foreach (float k in new[] { -1f, 1f }) Quad(l, g, a - u, a + u, b + u, b - u, s * k, c, 0f);
        }

        // ── 옥상 ─────────────────────────────

        /// <summary>옥상 정원의 잔디와 디딤돌.</summary>
        void Turf(float x0, float z0, float x1, float z1)
        {
            // 빛 바랜 풀빛 바탕에 흙과 마른 풀이 얼룩진다
            var c = C(0.33f, 0.37f, 0.23f); var soil = C(0.31f, 0.24f, 0.17f);
            Ground(HideLayer.Bare, x0, z0, x1, z1, c, 0f, 0.6f, 0.7f);
            Lawn(x0, z0, x1, z1, c, soil);
            for (int i = 0; i < 9; i++) { float x = Rnd(x0 + 0.6f, x1 - 0.6f), z = Rnd(z0 + 0.5f, z1 - 0.5f); Spill(HideLayer.Bare, x, z, 0.003f, Rnd(0.4f, 0.9f), Rnd(0.3f, 0.6f), c * Rnd(0.84f, 1.22f), c, 1f); }
            float cx = (x0 + x1) * 0.5f;
            for (float z = z0 + 0.35f; z < z1 - 0.3f; z += 0.62f) Tilted(HideLayer.Bare, cx + Rnd(-0.1f, 0.1f), z, 0.008f, 0.6f, 0.42f, Rnd(-0.15f, 0.15f), C(0.6f, 0.59f, 0.55f) * Rnd(0.85f, 1.1f), 1f);
            // 벽 밑의 풀과 꽃
            for (int i = 0; i < 46; i++)
            {
                bool side = i % 3 == 0; float x = side ? (Odds(50) ? x0 + 0.07f : x1 - 0.07f) : Rnd(x0, x1), z = side ? Rnd(z0, z1) : (Plan.Rooms[0].North ? z1 - 0.07f : z0 + 0.07f), h = Rnd(0.12f, 0.3f), w = Rnd(-0.06f, 0.06f);
                var q = c * Rnd(0.8f, 1.35f);
                Quad(HideLayer.Trifles, -1, new HidePoint(x - 0.035f, 0f, z), new HidePoint(x + w, h, z + w * 0.5f), new HidePoint(x + 0.035f, 0f, z + 0.02f), new HidePoint(x + 0.035f, 0f, z + 0.02f), s_Up, q, 0.2f);
                if (i % 3 == 1) Lump(HideLayer.Trifles, x + w, h, z + w * 0.5f, 0.06f, 0.05f, 0.06f, Rnd(0f, 1.5f), 0f, Any(C(0.84f, 0.5f, 0.5f), C(0.86f, 0.78f, 0.42f), C(0.82f, 0.8f, 0.84f)), 0f);
            }
        }

        void Parapet(RoomPlot r, Jag j, int g, float x0, float z0, float x1, float z1)
        {
            Course(g, new Face(true, r.North ? z1 : z0, -r.Inward), x0, x1, j.Back[0], true); Course(g, new Face(false, x0, 1f), z0, z1, j.Left, true); Course(g, new Face(false, x1, -1f), z0, z1, j.Right, true);
            Pinwheels(g, r.X, r.X + r.W, Back(r) - r.Inward * T * 0.5f, r.Inward);
            Crown(g, true, Back(r) - r.Inward * T * 0.5f, r.X, r.X + r.W); Crown(g, false, r.X + T * 0.5f, z0, z1); Crown(g, false, r.X + r.W - T * 0.5f, z0, z1);
        }

        /// <summary>벽돌 몇 줄이 비치는 회벽 난간. vine 이면 덩굴이 오른다.</summary>
        void Course(int g, Face f, float u0, float u1, float h, bool vine)
        {
            var c = C(0.66f, 0.63f, 0.57f);
            Put(g, f, u0, 0f, u1, h, 0.003f, c * 0.8f, c, 1f); Trim(g, f, u0, 0f, u1, 0.12f, 0.025f, c * 0.6f, 0.6f);
            for (int n = (int)((u1 - u0) * 2.4f); n > 0; n--) { int row = m_R.Next(1, Math.Max(2, (int)(h / 0.1f) - 1)); float u = u0 + (float)Math.Floor(Rnd(0f, (u1 - u0 - 0.3f) / 0.24f)) * 0.24f + (row & 1) * 0.12f; Put(g, f, u, row * 0.1f + 0.006f, u + 0.225f, row * 0.1f + 0.094f, 0.006f, s_Brick * Rnd(0.9f, 1.35f), 1f); }
            if (!vine) return;
            for (float u = u0 + Rnd(0.3f, 0.9f); u < u1 - 0.3f; u += Rnd(0.8f, 1.5f))
                for (int k = 0; k < 7; k++) { float y = 0.1f + k * (h - 0.15f) / 7f, v = u + Rnd(-0.16f, 0.16f); Put(g, f, v - 0.07f, y, v + 0.07f, y + 0.12f, 0.02f + k % 3 * 0.014f, C(0.26f, 0.42f, 0.2f) * Rnd(0.8f, 1.4f), 0.3f); }
        }

        // ── 복도 ─────────────────────────────

        void Corridor()
        {
            var p = Plan;
            m_R = new Random(101 + p.Level * 7);
            float x0 = p.CorridorX0, x1 = p.CorridorX1, mid = (x0 + x1) * 0.5f;
            Ground(FloorLayer, x0, -Half, x1, Half, FloorTint * 0.92f, 0f, 0.4f, 0.7f);
            if (m_Base) Cracks(x0, -1.1f, x1, 1.1f, 7, FloorTint * 0.45f);
            else if (!m_Roof)
            {
                // 가운데 깔개: 테두리와 마름모, 양 끝의 술
                var rug = p.Level == 0 ? C(0.46f, 0.21f, 0.19f) : p.Level == 1 ? C(0.24f, 0.33f, 0.42f) : C(0.25f, 0.36f, 0.27f); var gold = C(0.72f, 0.59f, 0.36f);
                float a = x0 + 0.5f, b = x1 - 0.5f;
                Flat(HideLayer.Bare, -1, a, -0.55f, b, 0.55f, 0.006f, rug, 0.5f);
                foreach (float s in new[] { -1f, 1f }) Flat(HideLayer.Bare, -1, a, s * 0.47f - 0.022f, b, s * 0.47f + 0.022f, 0.009f, gold, 0.3f);
                int n = Math.Max(2, (int)((b - a) / 1.25f));
                for (int i = 0; i < n; i++) { float x = a + (b - a) * (i + 0.5f) / n; Tilted(HideLayer.Bare, x, 0f, 0.009f, 0.42f, 0.42f, 0.785f, gold * 0.9f, 0.3f); Tilted(HideLayer.Bare, x, 0f, 0.012f, 0.3f, 0.3f, 0.785f, rug * 0.72f, 0.3f); }
                for (int i = 0; i < 12; i++) foreach (float e in new[] { a - 0.05f, b + 0.05f }) Flat(HideLayer.Bare, -1, e - 0.05f, -0.53f + i * 0.092f, e + 0.05f, -0.49f + i * 0.092f, 0.006f, gold * 0.85f, 0.2f);
            }
            else for (float x = x0; x < x1 - 0.5f; x += 1.15f) foreach (float z in new[] { -0.6f, 0.55f }) Flat(HideLayer.Bare, -1, x + 0.02f, z - 0.55f, x + 1.1f, z + 0.52f, 0.005f, C(0.56f, 0.55f, 0.52f) * Rnd(0.86f, 1.08f), 1f);

            var hall = new Dress
            {
                Use = m_Base ? RoomUse.Guard : RoomUse.Hotel, Finish = m_Base ? WallFinish.Block : Grade >= 3 ? WallFinish.Paper : WallFinish.Paint, Mood = MoodOf(true),
                Room = new GroundPaint.Room { Id = 400 + p.Level, Area = 90f }, Band = Grade >= 4 && !m_Base ? 0.86f : 0f,
            };
            foreach (bool north in new[] { true, false })
            {
                int g = north ? 1 : 2; float side = north ? 1f : -1f, z = side * (Half + T * 0.5f), inner = side * Half, outer = side * (Half + T);
                var l = Stretches(north);
                for (int i = 0; i < l.Count; i++)
                {
                    var (a, b, door) = l[i];
                    float y = door ? DoorHeight : 0f;
                    if (y >= WallH) continue;
                    Cube(HideLayer.Shell, g, a, y, Math.Min(inner, outer), b, WallH, Math.Max(inner, outer), m_Base ? C(0.46f, 0.46f, 0.47f) : C(0.74f, 0.69f, 0.62f), 0.9f, 61 | (door ? 2 : 0), TopTint);
                    if (!door) Sill(a, Math.Min(inner, outer), b, Math.Max(inner, outer));
                    if (m_Roof) { Course(g, new Face(true, inner, -side), a, b, WallH, false); Backs(g, null, north, a, b, y); continue; }
                    var taken = new List<FacadeRect>();
                    if (!door) { if (i > 0) taken.Add(new FacadeRect(a, 0f, a + 0.14f, 2.3f)); if (i < l.Count - 1) taken.Add(new FacadeRect(b - 0.14f, 0f, b, 2.3f)); }
                    Line(g, hall, true, z, -side, a, b, WallH, y, null, taken, b - a > 2.5f && !m_Base ? 2 : m_Base ? 0 : 1, b - a > 1.2f);
                    Backs(g, taken, north, a, b, y);
                }
                Crown(g, true, z, x0, x1);
                foreach (var r in p.Rooms) if (r.North == north) Doorway(r, g, inner, outer, side);
            }
            // 천장을 따라가는 전선과 등
            if (!m_Roof)
            {
                int n = Math.Max(1, (int)Math.Round((x1 - x0) / 4.6f)); float y = WallH - 0.06f;
                for (int i = 0; i < n; i++)
                {
                    float x = x0 + (x1 - x0) * (i + 0.5f) / n;
                    Wire(HideLayer.Lining, 1, new HidePoint(x, y, Half), new HidePoint(x, y - 0.06f, 0f), 0.016f, C(0.1f, 0.09f, 0.09f));
                    Hang(1, x, y - 0.06f, 0f, hall.Use);
                }
                if (!m_Base) Stand(x0 + 0.2f, Half - 0.16f);
            }
        }

        /// <summary>복도 벽의 뒷면: 방 안에서 보이는 쪽.</summary>
        void Backs(int g, List<FacadeRect> door, bool north, float a, float b, float y)
        {
            float side = north ? 1f : -1f, line = side * (Half + T * 0.5f);
            foreach (var r in Plan.Rooms)
            {
                if (r.North != north) continue;
                float u0 = Math.Max(a, r.X + T), u1 = Math.Min(b, r.X + r.W - T);
                if (u1 - u0 < 0.06f) continue;
                bool whole = m_Jags[r.Room.Id].Whole;
                if (m_Roof) { Course(g, new Face(true, side * (Half + T), side), u0, u1, WallH, whole); continue; }
                // 문 옆은 동료가 서는 자리라 벽에 아무것도 달지 않는다
                var taken = new List<FacadeRect>(door) { new FacadeRect(r.DoorX - 2.4f, 0f, r.DoorX + 2.4f, 1.78f) };
                Line(g, DressOf(r.Room, whole), true, line, side, u0, u1, WallH, y, null, taken, whole ? 1 : 0, whole);
            }
        }

        /// <summary>문틀과 문턱, 벽에 붙게 열어 둔 문짝. 무너진 방이면 널빤지로 막혀 있다.</summary>
        void Doorway(RoomPlot r, int g, float inner, float outer, float side)
        {
            float dw = HideoutLayout.DoorWidth * 0.5f, lo = Math.Min(inner, outer), hi = Math.Max(inner, outer), x = r.DoorX;
            bool whole = m_Jags[r.Room.Id].Whole;
            var wood = (Plan.Level >= 2 ? C(0.44f, 0.28f, 0.18f) : C(0.5f, 0.35f, 0.23f)) * (whole ? 1f : 0.72f);
            if (m_Base) wood = C(0.36f, 0.39f, 0.4f) * (whole ? 1f : 0.8f);
            float top = Math.Min(DoorHeight, WallH);
            Flat(HideLayer.Bare, -1, x - dw, lo - 0.02f, x + dw, hi + 0.02f, 0.014f, wood * 0.8f, 0.8f);
            foreach (float s in new[] { -1f, 1f }) Cube(HideLayer.Lining, g, Math.Min(x + s * dw, x + s * (dw + 0.1f)), 0f, lo - 0.03f, Math.Max(x + s * dw, x + s * (dw + 0.1f)), top + (WallH > top ? 0.1f : 0.03f), hi + 0.03f, wood, 0.7f);
            if (WallH > top)
            {
                Cube(HideLayer.Lining, g, x - dw, top - 0.01f, lo - 0.03f, x + dw, top + 0.1f, hi + 0.03f, wood * 1.06f, 0.7f, 63);
                if (Grade >= 3 && whole) Cube(HideLayer.Lining, g, x - dw - 0.15f, top + 0.1f, lo - 0.055f, x + dw + 0.15f, top + 0.135f, hi + 0.055f, wood * 1.25f, 0.6f);
            }
            if (!whole)
            {
                // 엇갈려 못 박은 널빤지 (복도 쪽)
                float z = inner - side * 0.05f;
                foreach (var (y, lean, k) in new[] { (0.6f, 0.24f, 1f), (1.1f, -0.21f, 0.9f), (1.6f, 0.14f, 1f), (0.25f, -0.08f, 0.8f) })
                {
                    float w = dw + 0.12f, dy = (float)Math.Tan(lean) * w; if (y + Math.Abs(dy) > WallH) continue;
                    var a = new HidePoint(x - w, y - dy, z - side * 0.02f * (k - 0.8f) * 5f); var b = new HidePoint(x + w, y + dy, a.Z);
                    Beam(HideLayer.Things, -1, a, b, 0.035f, 0.15f, s_Board * k);
                    foreach (var e in new[] { a + (b - a) * 0.05f, a + (b - a) * 0.95f }) Lump(HideLayer.Trifles, e.X, e.Y, e.Z - side * 0.02f, 0.03f, 0.03f, 0.02f, 0f, 0f, C(0.16f, 0.15f, 0.15f), 0f);
                }
                return;
            }
            if (m_Roof) return;
            // 문짝은 방 안쪽 벽에 납작하게
            float h = StableHash(r.Room.Id) % 2 == 0 ? 1f : -1f, u = x + h * (dw + 0.1f), v = x + h * (dw + 1.32f);
            if (v < r.X + T + 0.05f || v > r.X + r.W - T - 0.05f) v = x + h * (r.W * 0.5f - T - 0.05f);
            var f = new Face(true, outer, side); float l = Math.Min(u, v), e1 = Math.Max(u, v), mid = (l + e1) * 0.5f;
            Trim(g, f, l, 0.02f, e1, top - 0.03f, 0.085f, wood * 1.1f, 0.7f);
            if (m_Base) { foreach (float y in new[] { 0.3f, 1.05f, 1.8f }) Put(g, f, l + 0.05f, y, e1 - 0.05f, y + 0.07f, 0.088f, wood * 0.75f, 0.3f); }
            else foreach (var (a, b) in new[] { (0.2f, 0.9f), (1.06f, 1.9f) })
                foreach (var (q0, q1) in new[] { (l + 0.1f, mid - 0.05f), (mid + 0.05f, e1 - 0.1f) }) { Put(g, f, q0, a, q1, b, 0.087f, wood * 0.68f, 0.4f); Put(g, f, q0 + 0.035f, a + 0.035f, q1 - 0.035f, b - 0.035f, 0.09f, wood * 1.25f, 0.5f); }
            float knob = h > 0f ? e1 - 0.09f : l + 0.09f;
            Trim(g, f, knob - 0.03f, 0.96f, knob + 0.03f, 1.02f, 0.13f, s_Gold, 0f);
        }

        /// <summary>복도 들머리의 우산꽂이.</summary>
        void Stand(float x, float z)
        {
            var c = C(0.3f, 0.36f, 0.4f);
            Drum(HideLayer.Trifles, -1, x, 0f, 0.48f, z, 0.1f, 0.12f, 8, c, C(0.08f, 0.08f, 0.09f), 0.3f); Drum(HideLayer.Trifles, -1, x, 0.42f, 0.46f, z, 0.125f, 0.125f, 8, s_Gold, s_Gold, 0.1f, false);
            int i = 0;
            foreach (var q in new[] { C(0.58f, 0.24f, 0.24f), C(0.22f, 0.3f, 0.42f), C(0.66f, 0.54f, 0.28f) })
            {
                float a = i++ * 2.1f + 0.4f, dx = (float)Math.Cos(a), dz = (float)Math.Sin(a) * 0.6f;
                var lo = new HidePoint(x + dx * 0.03f, 0.3f, z + dz * 0.03f); var hi = new HidePoint(x + dx * 0.09f, 0.74f + i * 0.03f, z + dz * 0.07f - 0.02f);
                Beam(HideLayer.Trifles, -1, lo, hi, 0.05f, 0.05f, q, 0.3f); Beam(HideLayer.Trifles, -1, hi, hi + (hi - lo) * 0.22f, 0.018f, 0.018f, s_Dark, 0.3f);
            }
            // 벽에 세워 둔 장화 한 켤레
            foreach (float k in new[] { 0.27f, 0.4f }) { Cube(HideLayer.Trifles, -1, x + k - 0.045f, 0f, z - 0.12f, x + k + 0.045f, 0.07f, z + 0.1f, C(0.2f, 0.26f, 0.2f), 0.1f); Cube(HideLayer.Trifles, -1, x + k - 0.042f, 0.07f, z + 0.01f, x + k + 0.042f, 0.3f, z + 0.1f, C(0.24f, 0.31f, 0.24f), 0.1f); }
        }

        void EndWall()
        {
            var p = Plan; float x = p.CorridorX1, z = Half + T;
            Cube(HideLayer.Shell, 3, x, 0f, -z, x + T, WallH, z, m_Base ? C(0.46f, 0.46f, 0.47f) : C(0.74f, 0.69f, 0.62f), 0.9f, 61, TopTint);
            Sill(x, -z, x + T, z); Crown(3, false, x + T * 0.5f, -z, z);
            if (m_Roof) { Course(3, new Face(false, x, -1f), -Half, Half, WallH, false); return; }
            var d = new Dress { Use = m_Base ? RoomUse.Guard : RoomUse.Hotel, Finish = m_Base ? WallFinish.Block : Grade >= 3 ? WallFinish.Paper : WallFinish.Paint, Mood = MoodOf(true), Room = new GroundPaint.Room { Id = 400 + p.Level, Area = 90f }, Band = Grade >= 4 && !m_Base ? 0.86f : 0f };
            var panes = m_Base ? null : new List<FacadeRect> { new FacadeRect(-0.48f, 1.145f, 0.48f, 1.955f) };
            Line(3, d, false, x + T * 0.5f, -1f, -Half, Half, WallH, 0f, panes, null, m_Base ? 0 : 1, true);
            if (m_Base) return;
            if (Sky != null) WindowLight(x, 0f, -1f, 0f, 0.48f, 1.145f, 1.955f, new FacadeRect(p.CorridorX0, -Half, x, Half));
            else m_Pen.Glow(new HidePoint(x - 1.5f, 0.03f, 0.2f), new HidePoint(-1.4f, 0f, 0.3f), new HidePoint(0f, 0f, 0.8f), s_Day, 0.5f, 0f);
            Siding(3, new Face(false, x + T, 1f), -z, z, WallH, new List<FacadeRect> { panes[0] });
        }

        // ── 작업 마당 ───────────────────────────

        void Hall()
        {
            var p = Plan;
            m_R = new Random(211);
            float hz = HideoutLayout.HallDepth * 0.5f, x0 = p.HallX0, x1 = p.HallX1;
            var body = C(0.7f, 0.66f, 0.59f); const int G = 3;
            // 시멘트 바닥과 줄눈, 기름 얼룩, 가운데 통로의 노란 선
            var c = C(0.42f, 0.4f, 0.37f);
            Ground(HideLayer.Bare, x0, -hz, x1, hz, c);
            for (float x = x0 + 2.8f; x < x1 - 1f; x += 2.8f) Flat(HideLayer.Bare, -1, x - 0.012f, -hz, x + 0.012f, hz, 0.003f, c * 0.55f, 0.3f);
            Flat(HideLayer.Bare, -1, x0, -0.012f, x1, 0.012f, 0.003f, c * 0.55f, 0.3f);
            Cracks(x0 + 0.5f, -3f, x1 - 0.5f, 3f, 6, c * 0.5f);
            for (int i = 0; i < 6; i++) Spill(HideLayer.Bare, Rnd(x0 + 1f, x1 - 1f), Rnd(-2f, 2f), 0.005f, Rnd(0.25f, 0.7f), Rnd(0.2f, 0.5f), c * Rnd(0.5f, 0.7f), c * 0.94f, 0.8f);
            foreach (float z in new[] { -1.15f, 1.15f })
                for (float x = x0 + 0.5f; x < x1 - 0.8f; x += 1.5f) Flat(HideLayer.Bare, -1, x, z - 0.035f, x + Rnd(0.95f, 1.3f), z + 0.035f, 0.007f, C(0.7f, 0.55f, 0.2f) * Rnd(0.75f, 1f), 0.9f);

            Cube(HideLayer.Shell, G, x0, 0f, hz, x1, WallH, hz + T, body, 0.9f, 61, TopTint); Cube(HideLayer.Shell, G, x0, 0f, -hz - T, x1, WallH, -hz, body, 0.9f, 61, TopTint);
            Cube(HideLayer.Shell, G, x1, 0f, -hz - T, x1 + T, WallH, hz + T, body, 0.9f, 61, TopTint);
            foreach (float s in new[] { -1f, 1f })
            {
                float a = s * (Half + T), b = s * (hz + T);
                Cube(HideLayer.Shell, G, x0 - T, 0f, Math.Min(a, b), x0, WallH, Math.Max(a, b), body, 0.9f, 61, TopTint);
                Sill(x0 - T, Math.Min(a, b), x0, Math.Max(a, b)); Sill(x0, Math.Min(s * hz, b), x1, Math.Max(s * hz, b));
                Crown(G, true, s * (hz + T * 0.5f), x0, x1); Crown(G, false, x0 - T * 0.5f, Math.Min(a, b), Math.Max(a, b));
                // 들머리 기둥
                Cube(HideLayer.Lining, G, x0 - T - 0.02f, 0f, Math.Min(s * Half, s * (Half + T)) - 0.001f, x0 + 0.03f, WallH + 0.02f, Math.Max(s * Half, s * (Half + T)) + 0.03f, C(0.42f, 0.3f, 0.2f), 0.7f);
            }
            Sill(x1, -hz - T, x1 + T, hz + T); Crown(G, false, x1 + T * 0.5f, -hz - T, hz + T);
            var d = new Dress { Use = RoomUse.Works, Finish = Grade >= 4 ? WallFinish.Planks : WallFinish.Block, Mood = MoodOf(true), Room = new GroundPaint.Room { Id = 77, Area = 120f } };
            // 시설 뒤의 벽에는 높은 것만 단다: 시설이 가리는 높이까지 비운다
            foreach (bool north in new[] { true, false })
            {
                float s = north ? 1f : -1f; var taken = new List<FacadeRect>(); var panes = new List<FacadeRect>();
                StationPlot last = null;
                foreach (var st in p.Stations)
                {
                    if (st.North != north) continue;
                    taken.Add(new FacadeRect(st.X - 1.1f, 0f, st.X + 1.1f, 2.2f));
                    if (last != null) { float m = (last.X + st.X) * 0.5f; panes.Add(new FacadeRect(m - 0.25f, 1.5f, m + 0.25f, 1.98f)); }
                    last = st;
                }
                Line(G, d, true, s * (hz + T * 0.5f), -s, x0, x1, WallH, 0f, panes, taken, 0, true);
                Siding(G, new Face(true, s * (hz + T), s), x0 - T, x1 + T, WallH, panes);
                foreach (var q in panes)
                    if (Sky != null) WindowLight((q.U0 + q.U1) * 0.5f, s * hz, 0f, -s, 0.25f, q.Y0, q.Y1, new FacadeRect(x0, -hz, x1, hz));
                    else m_Pen.Glow(new HidePoint((q.U0 + q.U1) * 0.5f + 0.2f, 0.03f, s * (hz - 1.3f)), new HidePoint(0.5f, 0f, 0f), new HidePoint(0.3f, 0f, -s * 1.1f), s_Day, 0.34f, 0f);
                Line(G, d, false, x0 - T * 0.5f, 1f, Math.Min(s * (Half + T + 0.03f), s * hz), Math.Max(s * (Half + T + 0.03f), s * hz), WallH, 0f, null, null, 0, true);
            }
            Line(G, d, false, x1 + T * 0.5f, -1f, -hz, hz, WallH, 0f, new List<FacadeRect> { new FacadeRect(-0.6f, 1.145f, 0.6f, 1.955f) }, Stir == null ? null : new List<FacadeRect> { new FacadeRect(1.36f, 1.5f, 2.04f, 2.2f) }, 0, true);
            Siding(G, new Face(false, x1 + T, 1f), -hz - T, hz + T, WallH, new List<FacadeRect> { new FacadeRect(-0.6f, 1.145f, 0.6f, 1.955f) });
            if (Sky != null) WindowLight(x1, 0f, -1f, 0f, 0.6f, 1.145f, 1.955f, new FacadeRect(x0, -hz, x1, hz));
            else m_Pen.Glow(new HidePoint(x1 - 1.8f, 0.03f, 0.3f), new HidePoint(-1.6f, 0f, 0.3f), new HidePoint(0f, 0f, 0.95f), s_Day, 0.5f, 0f);
            WallClock(G, new Face(false, x1, -1f), 1.7f, 1.86f, 0.25f);
            if (LevelOf != null) foreach (var st in p.Stations) Around(st, LevelOf(st.Type), hz);
            // 마당을 가로지르는 전선과 등 셋
            float y = WallH - 0.05f; int n = Math.Max(2, (int)Math.Round((x1 - x0) / 5f));
            for (int i = 0; i < n; i++)
            {
                float x = x0 + (x1 - x0) * (i + 0.5f) / n;
                foreach (float s in new[] { -1f, 1f }) Wire(HideLayer.Lining, G, new HidePoint(x, y, s * hz), new HidePoint(x, y - 0.16f, 0f), 0.018f, C(0.1f, 0.09f, 0.09f));
                Hang(G, x, y - 0.16f, 0f, RoomUse.Works);
            }
        }

        // ── 계단 ─────────────────────────────

        void Stairs()
        {
            var p = Plan; const int G = 0;
            m_R = new Random(307 + p.Level);
            float H = FH, run = (SL - 0.5f) / StairSteps, rise = H / StairSteps, bottom = p.Down != null ? -H - 0.2f : 0f, top = p.Up != null ? H + 1f : WallH;
            bool concrete = m_Base;
            Tint step = concrete ? C(0.44f, 0.43f, 0.42f) : C(0.55f, 0.42f, 0.3f), nose = concrete ? C(0.66f, 0.55f, 0.24f) : C(0.7f, 0.56f, 0.38f), wood = C(0.42f, 0.28f, 0.18f);
            var carpet = p.Level <= 0 ? C(0.44f, 0.2f, 0.18f) : p.Level == 1 ? C(0.24f, 0.33f, 0.42f) : C(0.25f, 0.36f, 0.27f);
            bool soft = Grade >= 3 && !m_Base;
            void Flight(float z0, float z1, bool up)
            {
                for (int i = 0; i < StairSteps; i++)
                {
                    float b = SL - i * run, a = b - run, h = up ? (i + 1) * rise : -(i + 1) * rise, lo = up ? 0f : Math.Max(bottom, h - rise * 1.02f);
                    float deep = up ? 1f : 1f - 0.5f * i / StairSteps;   // 내려갈수록 어둡다
                    var c = step * ((i % 2 == 0 ? 1f : 0.93f) * deep);
                    // 디딤판과 챌판만 보인다 (옆은 벽과 칸막이)
                    Flat(HideLayer.Things, -1, a, z0, b, z1, h, c, 1f);
                    if (up) Quad(HideLayer.Things, -1, new HidePoint(b, h - rise, z0), new HidePoint(b, h, z0), new HidePoint(b, h, z1), new HidePoint(b, h - rise, z1), new HidePoint(1f, 0f, 0f), c * 0.8f, 1f);
                    else Quad(HideLayer.Things, -1, new HidePoint(b, h, z0), new HidePoint(b, h + rise, z0), new HidePoint(b, h + rise, z1), new HidePoint(b, h, z1), new HidePoint(-1f, 0f, 0f), c * 0.62f, 1f);
                    Flat(HideLayer.Trifles, -1, b - 0.06f, z0, b, z1, h + 0.005f, nose * deep, 0.5f);
                    if (soft) { float m = (z0 + z1) * 0.5f; Flat(HideLayer.Trifles, -1, a, m - 0.36f, b - 0.06f, m + 0.36f, h + 0.006f, carpet * deep, 0.4f); if (up) Quad(HideLayer.Trifles, -1, new HidePoint(b + 0.006f, h - rise, m - 0.36f), new HidePoint(b + 0.006f, h, m - 0.36f), new HidePoint(b + 0.006f, h, m + 0.36f), new HidePoint(b + 0.006f, h - rise, m + 0.36f), new HidePoint(1f, 0f, 0f), carpet * 0.8f, 0.4f); }
                }
                Flat(HideLayer.Things, -1, 0f, z0, 0.5f, z1, up ? H : -H, step * (up ? 1f : 0.5f), 1f);
            }
            if (p.Up != null) Flight(0.05f, Half, true);
            else
            {
                Ground(FloorLayer, 0f, 0f, SL, Half, FloorTint * 0.9f, 0f, 0.3f);
                {
                    // 오를 곳이 없는 계단참에 쌓아 둔 짐
                    Cube(HideLayer.Things, -1, 0.1f, 0f, 0.15f, 0.9f, 1f, Half - 0.1f, s_Board * 0.78f, 0.9f);
                    foreach (float y in new[] { 0.08f, 0.5f, 0.9f }) Cube(HideLayer.Trifles, -1, 0.9f, y, 0.15f, 0.915f, y + 0.07f, Half - 0.1f, s_Board * 0.55f, 0.6f);
                    Cube(HideLayer.Things, -1, 0.25f, 1f, 0.53f, 0.75f, 1.4f, 1.03f, C(0.42f, 0.44f, 0.3f), 0.5f); Flat(HideLayer.Trifles, -1, 0.25f, 0.74f, 0.75f, 0.82f, 1.405f, C(0.7f, 0.62f, 0.4f), 0.2f);
                }
            }
            if (p.Down != null) Flight(-Half, -0.05f, false);
            else Ground(FloorLayer, 0f, -Half, SL, 0f, FloorTint * 0.9f, 0f, 0.3f);

            // 둘레 벽
            var body = m_Base ? C(0.46f, 0.46f, 0.47f) : C(0.72f, 0.67f, 0.6f);
            Cube(HideLayer.Shell, G, 0f, bottom, Half, SL, top, Half + T, body, 0.9f, 61, TopTint); Cube(HideLayer.Shell, G, 0f, bottom, -Half - T, SL, top, -Half, body, 0.9f, 61, TopTint);
            Cube(HideLayer.Shell, G, -T, bottom, -Half - T, 0f, top, Half + T, body, 0.9f, 61, TopTint);
            var trim = TopTint * 1.14f;
            foreach (float s in new[] { -1f, 1f }) Flat(HideLayer.Lining, G, 0f, s * (Half + T * 0.5f) - 0.045f, SL - 0.02f, s * (Half + T * 0.5f) + 0.045f, top + 0.004f, trim, 0.7f);
            Flat(HideLayer.Lining, G, -T * 0.5f - 0.045f, -Half - 0.1f, -T * 0.5f + 0.045f, Half + 0.1f, top + 0.006f, trim, 0.7f);
            // 안쪽: 계단을 따라 오르내리는 허리 띠와 난간
            var mood = MoodOf(true); var paint = mood.Paints[0];
            void Side(float z, float facing, bool up, bool any)
            {
                var f = new Face(true, z, facing);
                Put(G, f, 0f, bottom, SL, 0f, 0.003f, paint.a * 0.4f, paint.a * 0.75f, 0.8f); Put(G, f, 0f, 0f, SL, top, 0.003f, paint.a * 0.9f, paint.a, 0.8f);
                float Y(float x) => !any ? 0f : (up ? 1f : -1f) * Math.Min(H, Math.Max(0f, (SL - x) / run * rise));
                for (int i = 0; i < 6; i++)
                {
                    float a = SL * i / 6f, b = SL * (i + 1) / 6f, ya = Y(a), yb = Y(b), deep = any && !up ? 0.5f + 0.08f * i : 1f;
                    void Strip(float y0, float y1, float o, Tint c, float tex) { c = c * deep; m_Pen.Quad(HideLayer.Lining, G, f.At(a, ya + y0, o), f.At(a, Math.Min(top - 0.02f, ya + y1), o), f.At(b, Math.Min(top - 0.02f, yb + y1), o), f.At(b, yb + y0, o), f.Way(0f, 0f, 1f), c, c, c, c, tex); }
                    Strip(any ? -0.2f : 0f, 0.85f, 0.007f, paint.b, 0.6f); Strip(0.85f, 0.92f, 0.011f, wood, 0.6f);
                }
                if (!any) return;
                // 벽에 붙은 손잡이
                var h0 = f.At(SL - 0.05f, 0.95f, 0.07f); var h1 = f.At(0.45f, (up ? 1f : -1f) * H + 0.95f, 0.07f);
                Beam(HideLayer.Lining, G, h0, h1, 0.05f, 0.06f, wood * 1.3f);
                for (int i = 0; i < 5; i++) { float u = SL - 0.35f - i * 0.9f; Beam(HideLayer.Lining, G, f.At(u, Y(u) + 0.86f, 0f), f.At(u, Y(u) + 0.92f, 0.07f), 0.03f, 0.03f, s_Metal, 0.1f); }
            }
            Side(Half, -1f, true, p.Up != null); Side(-Half, 1f, false, p.Down != null);
            {
                var f = new Face(false, 0f, 1f);
                Put(G, f, -Half, bottom, Half, 0f, 0.003f, paint.a * 0.4f, paint.a * 0.7f, 0.8f); Put(G, f, -Half, 0f, Half, top, 0.003f, paint.a * 0.85f, paint.a * 0.95f, 0.8f);
            }
            Outer(G);

            // 가운데 칸막이 대신 난간: 계단 높이까지는 널벽, 그 위는 살과 손잡이
            float end = SL - 0.6f, cap = p.Up != null ? 0f : 0.16f;
            var panel = paint.b * 0.9f;
            if (p.Up != null)
                for (int i = 0; i < StairSteps; i++)
                {
                    float b = Math.Min(end, SL - i * run), a = SL - (i + 1) * run, h = (i + 1) * rise;
                    if (b - a < 0.02f) continue;
                    Cube(HideLayer.Shell, G, a, bottom, -0.05f, b, h + 0.03f, 0.05f, panel, 0.7f, 57 | (b >= end - 0.001f ? 8 : 0), wood);
                    Cube(HideLayer.Lining, G, (a + b) * 0.5f - 0.02f, h + 0.03f, -0.02f, (a + b) * 0.5f + 0.02f, h + 0.86f - rise * 0.5f, 0.02f, wood * 1.25f, 0.4f, 60);
                }
            else Cube(HideLayer.Shell, G, 0f, bottom, -0.05f, end, cap, 0.05f, panel, 0.7f, 57, wood);
            if (bottom < 0f) Cube(HideLayer.Shell, G, end, bottom, -0.05f, SL, 0f, 0.05f, panel, 0.7f, 57, wood);
            if (p.Up != null)
            {
                Cube(HideLayer.Shell, G, 0f, bottom, -0.05f, 0.5f, H + 0.03f, 0.05f, panel, 0.7f, 57, wood);
                float y0 = (SL - end) / run * rise + 0.82f;
                Beam(HideLayer.Lining, G, new HidePoint(end, y0, 0f), new HidePoint(0.5f, H + 0.82f, 0f), 0.08f, 0.07f, wood * 1.5f); Beam(HideLayer.Lining, G, new HidePoint(0.5f, H + 0.82f, 0f), new HidePoint(0f, H + 0.82f, 0f), 0.08f, 0.07f, wood * 1.5f);
            }
            else
            {
                for (float x = 0.2f; x < end - 0.1f; x += 0.28f) Cube(HideLayer.Lining, G, x - 0.02f, cap, -0.02f, x + 0.02f, 0.93f, 0.02f, wood * 1.25f, 0.4f, 60);
                Cube(HideLayer.Lining, G, 0f, 0.93f, -0.045f, end, 1f, 0.045f, wood * 1.5f, 0.6f, 63);
            }
            // 난간 머리 기둥
            float post = p.Up != null ? 1.34f : 1.1f;
            Cube(HideLayer.Lining, G, end - 0.06f, 0f, -0.065f, end + 0.07f, post, 0.065f, wood * 1.15f, 0.6f); Cube(HideLayer.Lining, G, end - 0.08f, post, -0.085f, end + 0.09f, post + 0.05f, 0.085f, wood * 1.5f, 0.5f);
            Drum(HideLayer.Lining, G, end + 0.005f, post + 0.05f, post + 0.15f, 0f, 0.055f, 0.03f, 8, Grade >= 4 ? s_Gold : wood * 1.6f, wood * 1.7f, 0.2f);

            // 아직 열리지 않은 층은 널빤지로 막혀 있다
            void Shut(Floor to, float z)
            {
                if (m_Open(to)) return;
                foreach (var (y, lean, k) in new[] { (0.55f, 0.31f, 1f), (0.95f, -0.28f, 1f), (1.35f, 0.18f, 0.9f) })
                {
                    float w = Half * 0.5f + 0.02f, dy = (float)Math.Tan(lean) * w, x = SL + 0.05f + (k - 0.9f) * 0.3f;
                    Beam(HideLayer.Things, -1, new HidePoint(x, y - dy, z - w), new HidePoint(x, y + dy, z + w), 0.05f, 0.14f, s_Board * k);
                }
            }
            if (p.Up != null) Shut(p.Up.Value, Half * 0.5f);
            if (p.Down != null) Shut(p.Down.Value, -Half * 0.5f);
        }
    }
}
