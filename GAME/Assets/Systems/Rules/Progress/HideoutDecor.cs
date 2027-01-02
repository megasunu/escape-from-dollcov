using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>은신처 꾸밈의 점 (세계 좌표, m).</summary>
    public readonly struct HidePoint
    {
        public readonly float X, Y, Z;
        public HidePoint(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static HidePoint operator +(HidePoint a, HidePoint b) => new HidePoint(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static HidePoint operator -(HidePoint a, HidePoint b) => new HidePoint(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static HidePoint operator *(HidePoint a, float k) => new HidePoint(a.X * k, a.Y * k, a.Z * k);
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public HidePoint Unit() { float l = Length; return l < 1e-6f ? new HidePoint(0f, 1f, 0f) : this * (1f / l); }
        public static HidePoint Cross(HidePoint a, HidePoint b) => new HidePoint(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static float Dot(HidePoint a, HidePoint b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    /// <summary>면이 담기는 그물의 갈래. 갈래마다(벽은 벽 묶음마다) 그물 하나, 그리기 한 번이다.</summary>
    public enum HideLayer
    {
        /// <summary>마루 (나무 무늬)</summary>
        Boards,
        /// <summary>시멘트·타일 바닥과 벽 밑동, 바닥에 깔린 것</summary>
        Bare,
        /// <summary>벽의 몸 (그림자를 드리운다). 벽 묶음마다 하나</summary>
        Shell,
        /// <summary>벽의 꾸밈 (그림자 없음). 벽 묶음마다 하나, 벽이 숨으면 함께 숨는다</summary>
        Lining,
        /// <summary>계단과 잔해처럼 그림자를 드리우는 물건</summary>
        Things,
        /// <summary>그림자 없는 잔 것</summary>
        Trifles,
        /// <summary>마당의 땅</summary>
        Yard,
        /// <summary>담과 나무와 이웃집</summary>
        Scenery,
    }

    /// <summary>꾸밈을 받아 그리는 쪽: 게임에서는 그물에 담고, 검사에서는 면을 세고 자리를 잰다.</summary>
    public interface IHidePen
    {
        /// <summary>네모 하나 (면 2, c 와 d 가 같으면 1). facing 쪽을 본다. group 은 벽 묶음의 번호 (벽이 아니면 -1).</summary>
        void Quad(HideLayer layer, int group, HidePoint a, HidePoint b, HidePoint c, HidePoint d, HidePoint facing, Tint ca, Tint cb, Tint cc, Tint cd, float tex);
        /// <summary>잎과 가지의 세모 하나. 꼭짓점마다 법선이 달라 둥글게 비친다. 벽이 아닌 갈래에만 쓴다. 따로 받지 않으면 평평한 세모로 그린다.</summary>
        void Leaf(HideLayer layer, HidePoint a, HidePoint b, HidePoint c, HidePoint na, HidePoint nb, HidePoint nc, Tint ca, Tint cb, Tint cc, float tex)
            => Quad(layer, -1, a, b, c, c, HidePoint.Cross(b - a, c - a), ca, cb, cc, cc, tex);
        /// <summary>바닥에 깔린 빛: 가운데와 반너비 벡터 둘, 세기. fault 가 0 보다 크면 이따금 끊기는 고장 난 등이다.</summary>
        void Glow(HidePoint at, HidePoint a, HidePoint b, Tint c, float power, float fault);
    }

    /// <summary>벽의 충돌 상자 하나.</summary>
    public readonly struct HideSolid
    {
        public readonly HidePoint At, Size;
        public HideSolid(float x, float y, float z, float sx, float sy, float sz) { At = new HidePoint(x, y, z); Size = new HidePoint(sx, sy, sz); }
    }

    /// <summary>카메라를 가리면 한꺼번에 숨는 벽 묶음.</summary>
    public sealed class HideWalls
    {
        public string Name;
        public readonly List<HideSolid> Solids = new List<HideSolid>();
    }

    /// <summary>
    /// 걸어 다니는 은신처 한 층의 벽과 바닥과 바깥 풍경. 층 배치와 되찾은 방, 거처 등급만 보고 정하며 늘 같은 모습이 나온다.
    /// 벽 묶음과 충돌 상자도 여기서 정한다 (걸을 수 있는 자리는 <see cref="HideoutLayout"/> 그대로). 꾸밈에는 충돌체가 없다.
    /// 안벽의 마감과 벽에 단 것은 출격 지도와 같은 <see cref="InnerWallPaint"/> 로 그린다.
    /// </summary>
    public sealed partial class HideoutDecor
    {
        public const float WallHeight = 2.4f, WallThick = 0.15f, DoorHeight = 2.1f;
        public const int StairSteps = 12;
        /// <summary>바깥 풍경은 건물에서 떨어진 거리의 이 배를 넘게 솟지 않는다: 내려다보는 카메라와 주인공 사이를 가리지 않는다.</summary>
        public const float SightSlope = 0.5f;
        const float Half = HideoutLayout.CorridorWidth * 0.5f, SL = HideoutLayout.StairLength, FH = HideoutLayout.FloorHeight, T = WallThick;

        public readonly FloorPlan Plan;
        public readonly int Grade;
        public readonly List<HideWalls> Walls = new List<HideWalls>();
        readonly Func<RoomDefinition, bool> m_Restored;
        readonly Func<Floor, bool> m_Open;
        readonly Dictionary<string, Jag> m_Jags = new Dictionary<string, Jag>();
        readonly bool m_Base, m_Roof;
        IHidePen m_Pen;
        Random m_R = new Random(1);

        /// <summary>방 벽의 높이: 안쪽 벽 토막마다, 왼쪽, 오른쪽. 되찾은 방은 고르다.</summary>
        sealed class Jag { public float[] Back; public float Left, Right; public bool Whole; public int Group; }

        public float WallH => m_Roof ? 1.1f : WallHeight;

        public HideoutDecor(FloorPlan plan, int grade, Func<RoomDefinition, bool> restored, Func<Floor, bool> open)
        {
            Plan = plan; Grade = Math.Max(1, Math.Min(5, grade)); m_Restored = restored; m_Open = open;
            m_Base = plan.Floor == Floor.Basement; m_Roof = plan.Floor == Floor.Roof;
            Raise();
        }

        /// <summary>실행할 때마다 같은 값.</summary>
        public static int StableHash(string s)
        {
            unchecked { int h = 23; foreach (char ch in s ?? "") h = h * 31 + ch; return h; }
        }

        // ── 벽 묶음과 충돌 상자 ─────────────────────

        void Raise()
        {
            var p = Plan;
            float H = FH, h = WallH, bottom = p.Down != null ? -H - 0.2f : 0f, top = p.Up != null ? H + 1f : h;
            HideWalls Group(string name) { var g = new HideWalls { Name = name }; Walls.Add(g); return g; }
            var st = Group("계단 벽");
            float hh = top - bottom, cy = bottom + hh * 0.5f, dh = (p.Up != null ? H + 1f : 1f) - bottom;
            st.Solids.Add(new HideSolid(SL * 0.5f, cy, Half + T * 0.5f, SL, hh, T));
            st.Solids.Add(new HideSolid(SL * 0.5f, cy, -Half - T * 0.5f, SL, hh, T));
            st.Solids.Add(new HideSolid(-T * 0.5f, cy, 0f, T, hh, HideoutLayout.CorridorWidth + 2f * T));
            // 가운데 칸막이: 계단 옆으로 떨어지거나 바닥 밑으로 들어가지 않게
            st.Solids.Add(new HideSolid((SL - 0.6f) * 0.5f, bottom + dh * 0.5f, 0f, SL - 0.6f, dh, 0.1f));
            if (bottom < 0f) st.Solids.Add(new HideSolid(SL - 0.3f, bottom * 0.5f, 0f, 0.6f, -bottom, 0.1f));
            foreach (bool north in new[] { true, false })
            {
                var g = Group(north ? "북쪽 복도 벽" : "남쪽 복도 벽");
                float z = north ? Half + T * 0.5f : -Half - T * 0.5f;
                foreach (var (a, b, door) in Stretches(north))
                    if (!door) g.Solids.Add(new HideSolid((a + b) * 0.5f, h * 0.5f, z, b - a, h, T));
                    else if (h > DoorHeight) g.Solids.Add(new HideSolid((a + b) * 0.5f, (DoorHeight + h) * 0.5f, z, b - a, h - DoorHeight, T));
            }
            if (p.HasHall)
            {
                var g = Group("작업 마당 벽");
                float hz = HideoutLayout.HallDepth * 0.5f, x0 = p.HallX0, x1 = p.HallX1, mid = (x0 + x1) * 0.5f, seg = hz - Half;
                g.Solids.Add(new HideSolid(mid, h * 0.5f, hz + T * 0.5f, x1 - x0, h, T));
                g.Solids.Add(new HideSolid(mid, h * 0.5f, -hz - T * 0.5f, x1 - x0, h, T));
                g.Solids.Add(new HideSolid(x1 + T * 0.5f, h * 0.5f, 0f, T, h, HideoutLayout.HallDepth + 2f * T));
                g.Solids.Add(new HideSolid(x0 - T * 0.5f, h * 0.5f, Half + seg * 0.5f, T, h, seg));
                g.Solids.Add(new HideSolid(x0 - T * 0.5f, h * 0.5f, -Half - seg * 0.5f, T, h, seg));
            }
            else Group("복도 끝 벽").Solids.Add(new HideSolid(p.CorridorX1 + T * 0.5f, h * 0.5f, 0f, T, h, HideoutLayout.CorridorWidth + 2f * T));
            foreach (var r in p.Rooms)
            {
                var rng = new Random(StableHash(r.Room.Id));
                var j = new Jag { Whole = m_Restored(r.Room), Group = Walls.Count };
                var g = Group(r.Room.Name + " 벽");
                float bz = Back(r) - r.Inward * T * 0.5f;
                if (j.Whole) { j.Back = new[] { h }; j.Left = j.Right = h; }
                else
                {
                    // 무너진 안쪽 벽: 높이가 들쭉날쭉한 조각
                    j.Back = new float[Math.Max(2, (int)Math.Round(r.W / 1.2f, MidpointRounding.ToEven))];
                    for (int i = 0; i < j.Back.Length; i++) j.Back[i] = h * (0.35f + 0.65f * (float)rng.NextDouble());
                    j.Left = h * (0.55f + 0.45f * (float)rng.NextDouble()); j.Right = h * (0.55f + 0.45f * (float)rng.NextDouble());
                }
                m_Jags[r.Room.Id] = j;
                float w = r.W / j.Back.Length;
                for (int i = 0; i < j.Back.Length; i++) g.Solids.Add(new HideSolid(r.X + w * (i + 0.5f), j.Back[i] * 0.5f, bz, j.Whole ? w : w + 0.01f, j.Back[i], T));
                g.Solids.Add(new HideSolid(r.X + T * 0.5f, j.Left * 0.5f, r.Z + r.D * 0.5f, T, j.Left, r.D));
                g.Solids.Add(new HideSolid(r.X + r.W - T * 0.5f, j.Right * 0.5f, r.Z + r.D * 0.5f, T, j.Right, r.D));
            }
        }

        static float Back(RoomPlot r) => r.North ? r.Z + r.D : r.Z;

        /// <summary>복도 벽의 토막들: 서쪽부터, 문이면 참.</summary>
        List<(float a, float b, bool door)> Stretches(bool north)
        {
            var doors = new List<float>();
            foreach (var r in Plan.Rooms) if (r.North == north) doors.Add(r.DoorX);
            doors.Sort();
            var l = new List<(float, float, bool)>();
            float x = Plan.CorridorX0, dw = HideoutLayout.DoorWidth * 0.5f;
            foreach (float d in doors)
            {
                if (d - dw > x) l.Add((x, d - dw, false));
                l.Add((d - dw, d + dw, true));
                x = d + dw;
            }
            if (Plan.CorridorX1 > x) l.Add((x, Plan.CorridorX1, false));
            return l;
        }

        /// <summary>건물이 차지하는 네모들 (벽까지).</summary>
        public List<FacadeRect> Footprint()
        {
            var l = new List<FacadeRect> { new FacadeRect(-T, -Half - T, Plan.CorridorX1 + T, Half + T) };
            foreach (var r in Plan.Rooms) l.Add(new FacadeRect(r.X, r.Z, r.X + r.W, r.Z + r.D));
            if (Plan.HasHall) l.Add(new FacadeRect(Plan.HallX0 - T, -HideoutLayout.HallDepth * 0.5f - T, Plan.HallX1 + T, HideoutLayout.HallDepth * 0.5f + T));
            return l;
        }

        public void Draw(IHidePen pen)
        {
            m_Pen = pen;
            Stairs();
            Corridor();
            if (Plan.HasHall) Hall(); else EndWall();
            for (int i = 0; i < Plan.Rooms.Count; i++) Room(i);
            Outside();
        }

        // ── 그리는 바탕 ─────────────────────────

        static readonly HidePoint s_Up = new HidePoint(0f, 1f, 0f);
        static Tint C(float r, float g, float b) => new Tint(r, g, b);
        float Rnd(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
        bool Odds(int percent) => m_R.Next(100) < percent;
        T1 Any<T1>(params T1[] l) => l[m_R.Next(l.Length)];

        void Quad(HideLayer l, int g, HidePoint a, HidePoint b, HidePoint c, HidePoint d, HidePoint f, Tint col, float tex) => m_Pen.Quad(l, g, a, b, c, d, f, col, col, col, col, tex);

        /// <summary>바닥에 나란한 네모.</summary>
        void Flat(HideLayer l, int g, float x0, float z0, float x1, float z1, float y, Tint c, float tex)
        {
            if (x1 - x0 < 0.003f || z1 - z0 < 0.003f) return;
            Quad(l, g, new HidePoint(x0, y, z0), new HidePoint(x0, y, z1), new HidePoint(x1, y, z1), new HidePoint(x1, y, z0), s_Up, c, tex);
        }

        /// <summary>돌려 놓은 바닥 네모.</summary>
        void Tilted(HideLayer l, float x, float z, float y, float wide, float deep, float yaw, Tint c, float tex)
        {
            float cs = (float)Math.Cos(yaw) * 0.5f, sn = (float)Math.Sin(yaw) * 0.5f;
            HidePoint P(float u, float v) => new HidePoint(x + u * wide * cs - v * deep * sn, y, z + u * wide * sn + v * deep * cs);
            Quad(l, -1, P(-1, -1), P(-1, 1), P(1, 1), P(1, -1), s_Up, c, tex);
        }

        /// <summary>가운데와 가장자리의 빛깔이 다른 얼룩.</summary>
        void Spill(HideLayer l, float x, float z, float y, float rx, float rz, Tint core, Tint rim, float tex, int sides = 10)
        {
            sides &= ~1;
            var q = new HidePoint[sides];
            for (int i = 0; i < sides; i++) { double a = i * Math.PI * 2.0 / sides; float k = Rnd(0.7f, 1f); q[i] = new HidePoint(x + (float)Math.Cos(a) * rx * k, y, z + (float)Math.Sin(a) * rz * k); }
            for (int i = 0; i < sides; i += 2) m_Pen.Quad(l, -1, new HidePoint(x, y, z), q[i], q[i + 1], q[(i + 2) % sides], s_Up, core, rim, rim, rim, tex);
        }

        /// <summary>축에 나란한 상자. faces: 1 윗면, 2 아랫면, 4 x-, 8 x+, 16 z-, 32 z+.</summary>
        void Cube(HideLayer l, int g, float x0, float y0, float z0, float x1, float y1, float z1, Tint c, float tex, int faces = 61, Tint? top = null)
        {
            if (x1 - x0 < 1e-4f || y1 - y0 < 1e-4f || z1 - z0 < 1e-4f) return;
            HidePoint P(int i) => new HidePoint((i & 1) == 0 ? x0 : x1, (i & 2) == 0 ? y0 : y1, (i & 4) == 0 ? z0 : z1);
            if ((faces & 1) != 0) Quad(l, g, P(2), P(6), P(7), P(3), s_Up, top ?? c, tex);
            if ((faces & 2) != 0) Quad(l, g, P(0), P(4), P(5), P(1), new HidePoint(0f, -1f, 0f), c, tex);
            if ((faces & 4) != 0) Quad(l, g, P(0), P(2), P(6), P(4), new HidePoint(-1f, 0f, 0f), c, tex);
            if ((faces & 8) != 0) Quad(l, g, P(1), P(3), P(7), P(5), new HidePoint(1f, 0f, 0f), c, tex);
            if ((faces & 16) != 0) Quad(l, g, P(0), P(2), P(3), P(1), new HidePoint(0f, 0f, -1f), c, tex);
            if ((faces & 32) != 0) Quad(l, g, P(4), P(6), P(7), P(5), new HidePoint(0f, 0f, 1f), c, tex);
        }

        /// <summary>가운데와 세 축의 반너비로 놓은 상자 (아랫면은 under 일 때만).</summary>
        void Block(HideLayer l, int g, HidePoint at, HidePoint x, HidePoint y, HidePoint z, Tint c, float tex, bool under = false)
        {
            HidePoint P(float a, float b, float d) => at + x * a + y * b + z * d;
            Quad(l, g, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), y, c, tex);
            if (under) Quad(l, g, P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), y * -1f, c, tex);
            Quad(l, g, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), z * -1f, c, tex); Quad(l, g, P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), z, c, tex);
            Quad(l, g, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), x * -1f, c, tex); Quad(l, g, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), x, c, tex);
        }

        /// <summary>두 점을 잇는 각재.</summary>
        void Beam(HideLayer l, int g, HidePoint a, HidePoint b, float wide, float high, Tint c, float tex = 0.7f)
        {
            var d = (b - a).Unit();
            var s = HidePoint.Cross(d, s_Up);
            s = s.Length < 0.01f ? new HidePoint(1f, 0f, 0f) : s.Unit();
            var u = HidePoint.Cross(s, d).Unit();
            if (u.Y < 0f) u = u * -1f;
            Block(l, g, (a + b) * 0.5f, d * ((b - a).Length * 0.5f), u * (high * 0.5f), s * (wide * 0.5f), c, tex, true);
        }

        /// <summary>바닥에 놓인 상자: yaw 로 돌리고 lean 만큼 기울인다 (라디안).</summary>
        void Lump(HideLayer l, float x, float y, float z, float w, float h, float d, float yaw, float lean, Tint c, float tex)
        {
            float cs = (float)Math.Cos(yaw), sn = (float)Math.Sin(yaw), cl = (float)Math.Cos(lean), sl = (float)Math.Sin(lean);
            var ax = new HidePoint(cs * cl, sl, sn * cl); var az = new HidePoint(-sn, 0f, cs); var ay = HidePoint.Cross(az, ax);
            Block(l, -1, new HidePoint(x, y, z), ax * (w * 0.5f), ay * (h * 0.5f), az * (d * 0.5f), c, tex);
        }

        /// <summary>세운 통이나 갓: 아래와 위의 반지름이 다르다.</summary>
        void Drum(HideLayer l, int g, float x, float y0, float y1, float z, float r0, float r1, int sides, Tint c, Tint top, float tex, bool lid = true)
        {
            for (int i = 0; i < sides; i++)
            {
                double a = i * Math.PI * 2.0 / sides, b = (i + 1) * Math.PI * 2.0 / sides;
                float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a), cb = (float)Math.Cos(b), sb = (float)Math.Sin(b);
                Quad(l, g, new HidePoint(x + ca * r0, y0, z + sa * r0), new HidePoint(x + ca * r1, y1, z + sa * r1), new HidePoint(x + cb * r1, y1, z + sb * r1), new HidePoint(x + cb * r0, y0, z + sb * r0), new HidePoint(ca + cb, (r0 - r1) / Math.Max(0.01f, y1 - y0), sa + sb), c, tex);
                if (lid && i % 2 == 0 && r1 > 0.005f) { double e = (i + 2) * Math.PI * 2.0 / sides; Quad(l, g, new HidePoint(x, y1, z), new HidePoint(x + ca * r1, y1, z + sa * r1), new HidePoint(x + cb * r1, y1, z + sb * r1), new HidePoint(x + (float)Math.Cos(e) * r1, y1, z + (float)Math.Sin(e) * r1), s_Up, top, tex); }
            }
        }

        // ── 벽면 ─────────────────────────────

        /// <summary>벽 한쪽 면: 벽을 따라간 자리(U)는 세계 좌표 그대로, O 는 벽 겉면에서 튀어나온 거리.</summary>
        readonly struct Face
        {
            public readonly bool AlongX; public readonly float Plane, Side;
            public Face(bool alongX, float plane, float side) { AlongX = alongX; Plane = plane; Side = side; }
            public HidePoint At(float u, float y, float o) => AlongX ? new HidePoint(u, y, Plane + Side * o) : new HidePoint(Plane + Side * o, y, u);
            public HidePoint Way(float u, float y, float o) => AlongX ? new HidePoint(u, y, Side * o) : new HidePoint(Side * o, y, u);
        }

        void Put(int g, Face f, float u0, float y0, float u1, float y1, float o, Tint lo, Tint hi, float tex, HideLayer l = HideLayer.Lining)
        {
            if (u1 - u0 < 0.003f || y1 - y0 < 0.003f) return;
            m_Pen.Quad(l, g, f.At(u0, y0, o), f.At(u0, y1, o), f.At(u1, y1, o), f.At(u1, y0, o), f.Way(0f, 0f, 1f), lo, hi, hi, lo, tex);
        }

        void Put(int g, Face f, float u0, float y0, float u1, float y1, float o, Tint c, float tex) => Put(g, f, u0, y0, u1, y1, o, c, c, tex);

        void Trim(int g, Face f, float u0, float y0, float u1, float y1, float o, Tint c, float tex, HideLayer l = HideLayer.Lining)
        {
            var a = f.At(u0, y0, -0.002f); var b = f.At(u1, y1, o);
            int back = f.AlongX ? (f.Side > 0f ? 16 : 32) : (f.Side > 0f ? 4 : 8);
            Cube(l, g, Math.Min(a.X, b.X), y0, Math.Min(a.Z, b.Z), Math.Max(a.X, b.X), y1, Math.Max(a.Z, b.Z), c, tex, 63 & ~back);
        }

        /// <summary>출격 지도의 안벽 그리기를 은신처의 벽면으로 옮긴다. 그쪽은 바닥이 0.1m 에 있다.</summary>
        sealed class Pen : ILiningPen
        {
            readonly HideoutDecor m_Of; readonly int m_Group; readonly bool m_AlongX; readonly float m_Mid, m_Line;
            float m_Side = 1f;
            public Pen(HideoutDecor of, int group, bool alongX, float mid, float line) { m_Of = of; m_Group = group; m_AlongX = alongX; m_Mid = mid; m_Line = line; }
            public void Turn(float side) => m_Side = side;
            HidePoint At(WallPoint p) { float o = m_Line + m_Side * (T * 0.5f + p.O); return m_AlongX ? new HidePoint(m_Mid + p.U, p.Y - 0.1f, o) : new HidePoint(o, p.Y - 0.1f, m_Mid + p.U); }
            public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex)
                => m_Of.m_Pen.Quad(HideLayer.Lining, m_Group, At(a), At(b), At(c), At(d), m_AlongX ? new HidePoint(f.U, f.Y, m_Side * f.O) : new HidePoint(m_Side * f.O, f.Y, f.U), ca, cb, cc, cd, tex);
        }

        /// <summary>한 방(이나 복도)의 안벽이 어떤 모습인지.</summary>
        sealed class Dress
        {
            public RoomUse Use; public WallFinish Finish; public GroundPaint.Room Room; public WallMood Mood; public float Band; public bool Bare;
        }

        /// <summary>벽면 한 토막의 마감. u0~u1 은 세계 좌표, high 는 벽 높이, from 은 문 위의 벽일 때 시작하는 높이.</summary>
        void Line(int g, Dress d, bool alongX, float line, float side, float u0, float u1, float high, float from = 0f, List<FacadeRect> panes = null, List<FacadeRect> taken = null, int pictures = 0, bool fit = false)
        {
            if (u1 - u0 < 0.05f) return;
            float mid = (u0 + u1) * 0.5f;
            // 무너진 벽은 몰딩 없이 꼭대기까지 칠한다
            var house = new PlanBuilding("은신처", PlanLook.Brick, 0f, 0f, 1f, 1f, high + (d.Bare ? 0.21f : 0.1f));
            var inner = new InnerWalls(null, house, null, new InnerLook { BandH = from > 0f ? 0f : d.Band, Windows = 1 }, MapLayout.Residential);
            var wall = new PlanWall { AlongX = alongX, Line = line, From = u0, To = u1, Doors = Array.Empty<PlanDoor>() };
            var p = new InnerPiece { Wall = wall, From = u0, To = u1, Lintel = from > 0f };
            var s = new InnerSpan { Side = side, U0 = u0 - mid, U1 = u1 - mid, Room = d.Room, Use = d.Use, Finish = d.Finish };
            if (panes != null) foreach (var q in panes) s.Panes.Add(new FacadeRect(q.U0 - mid, q.Y0 + 0.1f, q.U1 - mid, q.Y1 + 0.1f));
            if (taken != null) foreach (var q in taken) s.Taken.Add(new FacadeRect(q.U0 - mid, q.Y0 + 0.1f, q.U1 - mid, q.Y1 + 0.1f));
            p.Spans.Add(s);
            var paint = new InnerWallPaint(inner, d.Mood) { Loose = Stir != null ? new List<LooseCurtain>() : null };
            paint.DrawHideout(p, new Pen(this, g, alongX, mid, line), from + 0.1f, d.Bare, pictures, fit, GlassLow, GlassHigh);
            if (paint.Loose == null) return;
            var f = new Face(alongX, line + side * T * 0.5f, side);
            Drapes(g, paint.Loose, (u, y, o) => f.At(mid + u, y - 0.1f, o), f.Way(0f, 0f, 1f));
        }
    }
}
