using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>바닥과 벽에 얹는 빛의 그물. 꼭짓점의 빛깔은 밑에 깔린 면을 얼마나 밝히거나(+) 어둡게 하는지(-)다: 0 이면 그대로, 1 이면 두 배.</summary>
    public sealed class LightSheet
    {
        public readonly List<(float x, float y, float z, float r, float g, float b)> Points = new List<(float, float, float, float, float, float)>();
        /// <summary>점마다: 고장 난 가로등이 비춘 자국이면 그 등의 깜박임 씨앗(<see cref="LivingRules.Faulty"/>), 아니면 0.</summary>
        public readonly List<float> Faults = new List<float>();
        public readonly List<int> Faces = new List<int>();
        public void Clear() { Points.Clear(); Faults.Clear(); Faces.Clear(); }
    }

    /// <summary>빛을 가르는 건물의 사정: 지붕의 갈래, 둘레의 가로등, 밤에 켜지는 방의 등.</summary>
    public struct InnerLightSite
    {
        /// <summary>채광창이 있는 평지붕인지 (채광창의 자리는 RoofTop 이 정한다).</summary>
        public bool Skylights;
        /// <summary>둘레의 가로등 머리와 건물 안 등의 자리.</summary>
        public List<(float x, float y, float z)> Street, Rooms;
    }

    /// <summary>
    /// 지도의 건물 안에 얹는 빛의 자국: 창으로 비껴 든 볕(밤에는 달빛과 가로등), 깨진 채광창과 지붕 틈, 창가와 문간의 은은한 밝음, 켜진 등 밑의 빛웅덩이, 방 구석의 어둠.
    /// 해의 방향과 빛깔은 은신처와 같은 셈(<see cref="HideoutSky"/>)이다. 설계도를 읽기만 하며 충돌과 적의 눈은 이것을 모른다.
    /// 바깥문으로 드는 볕은 해의 그림자가 이미 그려 주므로 여기서는 하늘빛만 더한다.
    /// </summary>
    public sealed partial class InnerLight
    {
        /// <summary>바닥에 얹는 높이(바닥 꾸밈보다 위)와 벽에서 띄우는 거리(창틀과 아래 띠보다 앞).</summary>
        public const float FloorY = 0.12f, WallO = 0.056f;
        /// <summary>자국이 옅어지기 시작하는 거리와 사라지는 거리, 벽에 드는 자국의 가장 높은 자리.</summary>
        public const float FadeFrom = 5f, FadeTo = 13f, WallTop = 2.3f;
        /// <summary>창 밑을 비추는 가로등의 가장 먼 거리.</summary>
        public const float LampReach = 12f;
        const float Half = PlanBuilding.WallThickness * 0.5f;

        struct P
        {
            public float X, Y, Z, K;
            public P(float x, float y, float z, float k) { X = x; Y = y; Z = z; K = k; }
            public static P Mix(P a, P b, float t) => new P(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t, a.K + (b.K - a.K) * t);
        }

        /// <summary>창 하나: 벽의 안쪽 면 위의 자리와 빛이 지나는 칸들.</summary>
        sealed class Pane
        {
            public bool AlongX;
            public float Line, In, U0, U1, Y0, Y1, Clean;
            public readonly List<FacadeRect> Cells = new List<FacadeRect>();
            public (float x, float y, float z)? Lamp;
            public float U => (U0 + U1) * 0.5f;
            public P At(float u, float y) => AlongX ? new P(u, y, Line, 1f) : new P(Line, y, u, 1f);
        }

        /// <summary>벽 한 토막과, 다른 벽과 만나는 끝에서는 두께만큼 더 나간 네모.</summary>
        struct Slab { public bool AlongX; public float Line, From, To, X0, Z0, X1, Z1; }

        readonly PlanBuilding m_B;
        readonly List<PlanRoad> m_Parts = new List<PlanRoad>();
        readonly List<Slab> m_Walls = new List<Slab>();
        readonly List<PlanBuilding> m_Near = new List<PlanBuilding>();
        readonly List<Pane> m_Panes = new List<Pane>();
        readonly List<(bool alongX, float line, float side, float at, float wide)> m_Doors = new List<(bool, float, float, float, float)>();
        /// <summary>지붕의 틈: 네 모서리와, 하늘빛이 밑에 번지는 세기.</summary>
        readonly List<P[]> m_Gaps = new List<P[]>();
        readonly List<(float x, float z, float sx, float sz, float dark)> m_Corners = new List<(float, float, float, float, float)>();
        readonly List<(float x, float y, float z)> m_Lamps = new List<(float, float, float)>();

        LightSheet m_Out;
        Tint m_Tint;
        float m_Fault;
        readonly List<List<P>> m_Work = new List<List<P>>(), m_Next = new List<List<P>>();

        public int Windows => m_Panes.Count;
        public int Gaps => m_Gaps.Count;
        public int Lamps => m_Lamps.Count;

        public InnerLight(MapPlan plan, InnerWalls inner, InnerWallPaint paint, List<GroundPaint.Room> rooms, InnerLightSite site)
        {
            var b = m_B = inner.Of;
            if (inner.Pieces.Count == 0) return;   // 유리 온실과 낮은 헛간
            foreach (var r in rooms) m_Parts.AddRange(r.Parts);
            foreach (var w in b.Walls)
                foreach (var (from, to) in w.Solids()) if (to - from > 0.01f) m_Walls.Add(new Slab { AlongX = w.AlongX, Line = w.Line, From = from, To = to });
            for (int i = 0; i < m_Walls.Count; i++)
            {
                var w = m_Walls[i];
                float u0 = w.From - (Joined(w, w.From) ? Half : 0f), u1 = w.To + (Joined(w, w.To) ? Half : 0f);
                w.X0 = w.AlongX ? u0 : w.Line - Half; w.X1 = w.AlongX ? u1 : w.Line + Half; w.Z0 = w.AlongX ? w.Line - Half : u0; w.Z1 = w.AlongX ? w.Line + Half : u1;
                m_Walls[i] = w;
            }
            const float Away = 25f;
            foreach (var o in plan.Buildings)
                if (o != b && o.X0 < b.X1 + Away && o.X1 > b.X0 - Away && o.Z0 < b.Z1 + Away && o.Z1 > b.Z0 - Away) m_Near.Add(o);

            foreach (var p in inner.Pieces)
            {
                if (p.Lintel || !p.Wall.Outer) continue;
                foreach (var s in p.Spans)
                    foreach (var q in s.Panes)
                    {
                        float mid = (q.U0 + q.U1) * 0.5f;
                        if (mid < s.U0 || mid >= s.U1) continue;   // 창 하나를 두 번 세지 않는다
                        m_Panes.Add(Glass(p, s, q, paint, inner.Look.Windows == 2, site));
                    }
            }
            foreach (var w in b.Walls)
                if (w.Outer) foreach (var d in w.Doors) m_Doors.Add((w.AlongX, w.Line, w.Line < (w.AlongX ? b.Z0 + b.Z1 : b.X0 + b.X1) * 0.5f ? 1f : -1f, d.At, d.Width));
            if (site.Rooms != null) foreach (var l in site.Rooms) if (l.x > b.X0 && l.x < b.X1 && l.z > b.Z0 && l.z < b.Z1) m_Lamps.Add(l);
            if (site.Skylights) Skylights(); else Cracks(rooms);
            foreach (var r in rooms) Corners(r);
            Open(rooms, site.Skylights);
        }

        Pane Glass(InnerPiece p, InnerSpan s, FacadeRect q, InnerWallPaint paint, bool strip, InnerLightSite site)
        {
            var w = p.Wall;
            int seed = InnerWalls.Seed((int)Math.Round((p.Mid + q.U0) * 10f), (int)Math.Round(w.Line * 10f), 561);
            var g = new Pane { AlongX = w.AlongX, Line = w.Line + s.Side * (Half + 0.02f), In = s.Side, U0 = p.Mid + q.U0, U1 = p.Mid + q.U1, Y0 = q.Y0, Y1 = q.Y1, Clean = 0.72f + seed % 29 * 0.01f };
            // 창살이 나눈 칸. 게임에서 창살을 세우는 셈(RaidWorld.WallWindows)과 같다
            var us = new List<float> { q.U0 }; var ys = new List<float> { q.Y0 };
            float mid = (q.U0 + q.U1) * 0.5f, half = (q.U1 - q.U0) * 0.5f;
            if (strip) for (float m = -half + 0.65f; m < half - 0.1f; m += 0.65f) us.Add(mid + m);
            else { us.Add(mid); ys.Add((q.Y0 + q.Y1) * 0.5f + (q.Y1 - q.Y0) * 0.18f); }
            us.Add(q.U1); ys.Add(q.Y1);
            foreach (var (piece, pane, open) in paint.Openings)
            {
                if (piece != p || pane.U0 != q.U0) continue;
                for (int i = 0; i + 1 < us.Count; i++)
                    for (int k = 0; k + 1 < ys.Count; k++)
                    {
                        const float Bar = 0.025f;
                        float u0 = Math.Max(us[i] + Bar, open.U0), u1 = Math.Min(us[i + 1] - Bar, open.U1), y0 = Math.Max(ys[k] + Bar, open.Y0), y1 = Math.Min(ys[k + 1] - Bar, open.Y1);
                        if (u1 - u0 > 0.07f && y1 - y0 > 0.07f) g.Cells.Add(new FacadeRect(p.Mid + u0, y0, p.Mid + u1, y1));
                    }
            }
            // 이 창을 비스듬히라도 마주 비추는 가장 가까운 가로등
            float best = LampReach;
            if (site.Street != null) foreach (var l in site.Street)
            {
                float off = ((w.AlongX ? l.z : l.x) - g.Line) * -g.In, along = (w.AlongX ? l.x : l.z) - g.U, far = (float)Math.Sqrt(off * off + along * along);
                if (off < 1.5f || Math.Abs(along) > off * 1.6f || l.y < q.Y1 + 1.6f || far >= best) continue;
                best = far; g.Lamp = l;
            }
            return g;
        }

        /// <summary>평지붕의 채광창 가운데 유리가 깨져 나간 칸. 자리와 깨진 칸은 지붕을 짓는 쪽과 똑같이 <see cref="RoofTop.LightsOf"/> 에서 가져온다.</summary>
        void Skylights()
        {
            float cx = (m_B.X0 + m_B.X1) * 0.5f, cz = (m_B.Z0 + m_B.Z1) * 0.5f, y = m_B.Height + 0.5f;
            foreach (var l in RoofTop.LightsOf(m_B, out _))
                for (int k = 0; k < l.Cells; k++)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        if (!l.Glazed(side) || l.State(k, side) != 0) continue;
                        float a = cz + l.Z(k) + 0.05f, b = a + l.Step - 0.1f, x0 = cx + l.X + l.Ridge + side * 0.06f, x1 = cx + l.X + side * (RoofLight.Half - 0.02f);
                        m_Gaps.Add(new[] { new P(x0, y, a, 1f), new P(x0, y, b, 1f), new P(x1, y, b, 1f), new P(x1, y, a, 1f) });
                    }
        }

        /// <summary>기와지붕의 틈: 셋에 하나쯤의 낡은 집에서 기왓장이 빠진 가는 틈 두셋이 나란히 난다. 난수는 집의 자리로만 정한다.</summary>
        void Cracks(List<GroundPaint.Room> rooms)
        {
            var r = new Random(InnerWalls.Seed((int)Math.Round(m_B.X0 * 10f), (int)Math.Round(m_B.Z0 * 10f), 562));
            if (r.Next(100) >= 36) return;
            var room = rooms[r.Next(rooms.Count)];
            var q = room.Parts[r.Next(room.Parts.Count)];
            if (q.X1 - q.X0 < 2f || q.Z1 - q.Z0 < 2f) return;
            float x = q.X0 + 0.9f + (float)r.NextDouble() * (q.X1 - q.X0 - 1.8f), z = q.Z0 + 0.9f + (float)r.NextDouble() * (q.Z1 - q.Z0 - 1.8f);
            double turn = r.NextDouble() * Math.PI;
            float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn);
            int n = 2 + r.Next(2);
            for (int i = 0; i < n; i++)
            {
                float l = 0.22f + (float)r.NextDouble() * 0.3f, w = 0.07f + (float)r.NextDouble() * 0.09f, a = (i - (n - 1) * 0.5f) * 0.4f, o = ((float)r.NextDouble() - 0.5f) * 0.5f;
                P At(float u, float v) => new P(x + (o + u) * c - (a + v) * s, m_B.Height, z + (o + u) * s + (a + v) * c, 1f);
                m_Gaps.Add(new[] { At(-l, -w), At(-l * 0.8f, w), At(l, w * 0.7f), At(l * 0.9f, -w * 0.8f) });
            }
        }

        /// <summary>두 벽이 만나는 방 구석.</summary>
        void Corners(GroundPaint.Room r)
        {
            float dark = 0.16f + InnerWalls.SeedOf(m_B, r, 563) % 15 * 0.01f;
            foreach (var q in r.Parts)
            {
                if (q.X1 - q.X0 < 1.4f || q.Z1 - q.Z0 < 1.4f) continue;
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                    {
                        float x = sx < 0f ? q.X1 : q.X0, z = sz < 0f ? q.Z1 : q.Z0;
                        if (Solid(true, z, x + sx * 0.5f) && Solid(false, x, z + sz * 0.5f)) m_Corners.Add((x + sx * Half, z + sz * Half, sx, sz, dark));
                    }
            }
        }

        bool Solid(bool alongX, float line, float at)
        {
            foreach (var w in m_Walls) if (w.AlongX == alongX && Math.Abs(w.Line - line) < 0.06f && at > w.From && at < w.To) return true;
            return false;
        }

        // ── 그리기 ────────────────────────────

        /// <summary>그 시각과 날씨의 빛을 그물에 담는다. lamps 는 가로등과 방의 등이 켜진 정도(0~1).</summary>
        public void Draw(HideoutSky sky, float lamps, LightSheet sheet)
        {
            m_Out = sheet;
            sheet.Clear();
            bool night = DayClock.IsNight(sky.Hour), clear = sky.Weather == Weather.Clear;
            float soft = sky.SoftPower * (clear ? 1f : sky.Weather == Weather.Cloudy ? 0.9f : 0.75f), beam = clear ? sky.BeamPower : 0f;
            foreach (var (x, z, sx, sz, dark) in m_Corners)
            {
                const float R = 1.15f;
                m_Tint = new Tint(1f, 0.96f, 0.9f);
                float k = -dark * (1f - 0.4f * sky.Dark);
                P Arc(double a) => new P(x + sx * R * (float)Math.Cos(a), FloorY, z + sz * R * (float)Math.Sin(a), 0f);
                for (int i = 0; i < 3; i++) Lay(new P(x + sx * R * 0.2f, FloorY, z + sz * R * 0.2f, 0f), new P(x, FloorY, z, k), Arc(Math.PI / 6.0 * i), Arc(Math.PI / 6.0 * (i + 1)));
            }
            Halls(sky);
            m_Soft = soft;
            foreach (var g in m_Panes)
            {
                m_Tint = sky.Soft;
                if (g.Cells.Count > 0) Sill(g.AlongX, g.Line, g.In, g.U, (g.U1 - g.U0) * 0.5f, SillDeep, SillOf(g));
                float into = g.AlongX ? sky.SunZ * g.In : sky.SunX * g.In, open = beam * g.Clean * Smooth(0.1f, 0.35f, into);
                if (g.Lamp != null)
                {
                    // 가로등이 밝아지는 만큼 볕이 물러난다 (등이 켜지는 순간 볕이 한꺼번에 꺼지지 않게). 해가 지면 가로등만 남는다
                    open *= night ? 0f : 1f - Smooth(0.25f, 0.5f, sky.Dark);
                    // 먼지 앉은 유리를 지난 가로등 빛은 빛깔이 바래 차갑고 옅다
                    m_Tint = new Tint(0.78f, 0.82f, 0.9f);
                    m_Fault = LivingRules.Faulty(g.Lamp.Value.x, g.Lamp.Value.z);
                    foreach (var c in g.Cells) Shaft(Cell(g, c), null, g.Lamp, 0.3f * lamps * g.Clean);
                    m_Fault = 0f;
                }
                if (open > 0.03f)
                {
                    var mid = g.At(g.U, (g.Y0 + g.Y1) * 0.5f);
                    open *= Unshaded(mid, sky);
                    m_Tint = sky.Beam;
                    if (open > 0.03f) foreach (var c in g.Cells) Shaft(Cell(g, c), sky, null, open);
                }
            }
            m_Tint = sky.Soft;
            foreach (var d in m_Doors) Sill(d.alongX, d.line + d.side * Half, d.side, d.at, d.wide * 0.5f - 0.1f, DoorDeep, soft * 0.9f);
            foreach (var q in m_Gaps)
            {
                float x = (q[0].X + q[2].X) * 0.5f, z = (q[0].Z + q[2].Z) * 0.5f;
                m_Tint = sky.Soft;
                if (!night && HallAt(x, z) == null) Disc(x, z, 0.8f, soft * 0.4f * (1f - Smooth(0.3f, 0.5f, sky.Dark)), 8);   // 해가 지는 순간 뚝 꺼지지 않게 미리 옅어진다
                if (beam > 0.03f) { m_Tint = sky.Beam; Shaft(q, sky, null, beam * 0.9f); }
            }
            if (lamps > 0.03f) foreach (var l in m_Lamps) { m_Tint = new Tint(1f, 0.78f, 0.5f); var h = HallAt(l.x, l.z); Disc(l.x, l.z, h == null ? 1.9f : h.Pool, 0.34f * lamps, h == null ? 12 : 20); }
            m_Out = null;
        }

        static P[] Cell(Pane g, FacadeRect c) => new[] { g.At(c.U0, c.Y0), g.At(c.U0, c.Y1), g.At(c.U1, c.Y1), g.At(c.U1, c.Y0) };

        /// <summary>이웃 건물의 그늘에 들지 않은 정도 (0~1).</summary>
        float Unshaded(P p, HideoutSky sky)
        {
            float free = 1f;
            foreach (var o in m_Near)
            {
                // 해 쪽으로 거슬러 가며 이웃의 네모에 드는 거리
                float t0 = 0f, t1 = 30f;
                if (!Slip(p.X, -sky.SunX, o.X0, o.X1, ref t0, ref t1) || !Slip(p.Z, -sky.SunZ, o.Z0, o.Z1, ref t0, ref t1)) continue;
                free = Math.Min(free, Smooth(-0.4f, 0.6f, p.Y + t0 / sky.Slant - o.Height));
            }
            return free;
        }

        static bool Slip(float p, float d, float lo, float hi, ref float t0, ref float t1)
        {
            if (Math.Abs(d) < 1e-4f) return p > lo && p < hi;
            float a = (lo - p) / d, b = (hi - p) / d;
            t0 = Math.Max(t0, Math.Min(a, b)); t1 = Math.Min(t1, Math.Max(a, b));
            return t0 < t1;
        }

        /// <summary>창이나 문 밑에 번지는 하늘빛: 벽에서 방 안쪽으로 옅어진다.</summary>
        void Sill(bool alongX, float line, float side, float at, float half, float deep, float power)
        {
            if (power < 0.02f) return;
            Span<float> us = stackalloc float[] { -half - 0.4f, -half * 0.55f, half * 0.55f, half + 0.4f }, os = stackalloc float[] { 0f, 0.3f, 0.65f, 1f }, ks = stackalloc float[] { 0.8f, 0.8f, 0.32f, 0f };
            P At(float u, float o, float k) { float w = at + u * (1f + o * 0.25f), l = line + side * o * deep; return alongX ? new P(w, FloorY, l, k) : new P(l, FloorY, w, k); }
            var from = At(0f, 0.02f, 0f);
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    float a = i == 0 ? 0f : power, b = i == 2 ? 0f : power;
                    P p = At(us[i], os[k], a * ks[k]), q = At(us[i], os[k + 1], a * ks[k + 1]), r = At(us[i + 1], os[k + 1], b * ks[k + 1]), s = At(us[i + 1], os[k], b * ks[k]);
                    // 가장 밝은 모서리에서 나눠야 양옆이 똑같이 옅어진다
                    if (i == 0) { Lay(from, s, p, q); Lay(from, s, q, r); } else { Lay(from, p, q, r); Lay(from, p, r, s); }
                }
        }

        void Disc(float x, float z, float r, float power, int n)
        {
            if (power < 0.02f) return;
            P At(int i, float k, float a) { double t = Math.PI * 2.0 * i / n; return new P(x + r * k * (float)Math.Cos(t), FloorY, z + r * k * (float)Math.Sin(t), power * a); }
            var mid = new P(x, FloorY, z, power);
            for (int i = 0; i < n; i++)
            {
                Lay(mid, mid, At(i, 0.5f, 0.5f), At(i + 1, 0.5f, 0.5f));
                Lay(mid, At(i, 0.5f, 0.5f), At(i, 1f, 0f), At(i + 1, 1f, 0f), At(i + 1, 0.5f, 0.5f));
            }
        }

        /// <summary>네모난 틈 하나를 지난 빛줄기가 바닥과 벽에 남기는 자국. 테두리는 살짝 번진다.</summary>
        void Shaft(P[] q, HideoutSky sky, (float x, float y, float z)? lamp, float power)
        {
            var mid = P.Mix(P.Mix(q[0], q[2], 0.5f), P.Mix(q[1], q[3], 0.5f), 0.5f);
            var outer = new P[4]; var inner = new P[4];
            for (int i = 0; i < 4; i++)
            {
                float far = Dist(q[i], mid), blur = Math.Min(0.035f / Math.Max(far, 0.05f), 0.45f);
                outer[i] = P.Mix(mid, q[i], 1f + blur); inner[i] = P.Mix(mid, q[i], 1f - blur);
                outer[i].K = 0f; inner[i].K = 1f;
            }
            // 가는 길 (가로등은 자리마다 방향이 다르다)
            (float x, float y, float z) Way(P p) => lamp is var (lx, ly, lz) ? (p.X - lx, p.Y - ly, p.Z - lz) : (sky.SunX * sky.Slant, -1f, sky.SunZ * sky.Slant);
            P Lit(P p, P at) { at.K = p.K * power * (1f - Smooth(FadeFrom, FadeTo, (float)Math.Sqrt((at.X - p.X) * (at.X - p.X) + (at.Z - p.Z) * (at.Z - p.Z)))); return at; }
            P Down(P p) { var (x, y, z) = Way(p); float t = (FloorY - p.Y) / y; return Lit(p, new P(p.X + x * t, FloorY, p.Z + z * t, 0f)); }
            Cast(Down, null);
            var go = Way(mid);
            float run = (float)Math.Sqrt(go.x * go.x + go.z * go.z) / -go.y;
            foreach (var w in m_Walls)
            {
                float d = w.AlongX ? go.z : go.x;
                if (Math.Abs(d) < 0.05f * -go.y) continue;
                float face = w.Line - Math.Sign(d) * (Half + WallO), t = (face - (w.AlongX ? mid.Z : mid.X)) / d;
                // 바닥에 닿기 전에 만나는 벽만
                if (t < 0.01f || mid.Y + go.y * t < -0.9f || run * -go.y * t > FadeTo) continue;
                P Side(P p) { var (x, y, z) = Way(p); float k = (face - (w.AlongX ? p.Z : p.X)) / (w.AlongX ? z : x); return Lit(p, new P(w.AlongX ? p.X + x * k : face, p.Y + y * k, w.AlongX ? face : p.Z + z * k, 0f)); }
                Cast(Side, w);
            }

            void Cast(Func<P, P> to, Slab? wall)
            {
                var o = new P[4]; var n = new P[4];
                for (int i = 0; i < 4; i++) { o[i] = to(outer[i]); n[i] = to(inner[i]); }
                float near = 0f;
                foreach (var p in n) near = Math.Max(near, p.K);
                if (near < 0.015f) return;
                Put(mid, wall, n[0], n[1], n[2], n[3]);
                for (int i = 0; i < 4; i++) { int k = (i + 1) % 4; Put(mid, wall, o[i], o[k], n[k], n[i]); }
            }
        }

        static float Dist(P a, P b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));

        void Put(P from, Slab? wall, P a, P b, P c, P d)
        {
            if (wall == null) { Beam(from, a, b, c, d); return; }
            var w = wall.Value;
            var l = new List<P> { a, b, c, d };
            l = Trim(l, w.AlongX ? 0 : 2, 1f, w.From); if (l.Count > 2) l = Trim(l, w.AlongX ? 0 : 2, -1f, -w.To);
            if (l.Count > 2) l = Trim(l, 1, 1f, FloorY); if (l.Count > 2) l = Trim(l, 1, -1f, -Math.Min(WallTop, m_B.Height - 0.1f));
            if (l.Count < 3) return;
            // 이 벽에 와 닿는 옆 벽의 두께에서 끊고, 건물 안을 보며 빛이 닿는 조각만 남긴다
            float face = w.AlongX ? l[0].Z : l[0].X;
            m_Work.Clear(); m_Work.Add(l);
            foreach (var o in m_Walls)
            {
                if (o.AlongX == w.AlongX || (w.AlongX ? face <= o.Z0 || face >= o.Z1 : face <= o.X0 || face >= o.X1)) continue;
                float u0 = w.AlongX ? o.X0 : o.Z0, u1 = w.AlongX ? o.X1 : o.Z1;
                m_Next.Clear();
                foreach (var p in m_Work) { var rest = p; Peel(ref rest, w.AlongX ? 0 : 2, -1f, -u0); Peel(ref rest, w.AlongX ? 0 : 2, 1f, u1); }
                m_Work.Clear(); m_Work.AddRange(m_Next);
            }
            foreach (var p in m_Work)
            {
                var m = Mid(p);
                if (Inside(m) && !Blocked(from, m)) Emit(p, w.AlongX ? 0f : Math.Sign(from.X - m.X), 0f, w.AlongX ? Math.Sign(from.Z - m.Z) : 0f);
            }
        }

        static P Mid(List<P> l)
        {
            float x = 0f, y = 0f, z = 0f;
            foreach (var p in l) { x += p.X; y += p.Y; z += p.Z; }
            return new P(x / l.Count, y / l.Count, z / l.Count, 0f);
        }

        bool Inside(P p) { foreach (var q in m_Parts) if (p.X >= q.X0 && p.X <= q.X1 && p.Z >= q.Z0 && p.Z <= q.Z1) return true; return false; }

        /// <summary>두 자리 사이를 벽이 막는지 (문 구멍으로는 지난다).</summary>
        bool Blocked(P a, P b)
        {
            foreach (var w in m_Walls)
            {
                float p = (w.AlongX ? a.Z : a.X) - w.Line, q = (w.AlongX ? b.Z : b.X) - w.Line;
                if (p > 0f == q > 0f) continue;
                float t = p / (p - q), at = w.AlongX ? a.X + (b.X - a.X) * t : a.Z + (b.Z - a.Z) * t;
                if (at > w.From - 0.01f && at < w.To + 0.01f) return true;
            }
            return false;
        }

        void Lay(P from, P a, P b, P c) { m_Quad.Clear(); m_Quad.Add(a); m_Quad.Add(b); m_Quad.Add(c); Floor(from); }
        void Lay(P from, P a, P b, P c, P d) { m_Quad.Clear(); m_Quad.Add(a); m_Quad.Add(b); m_Quad.Add(c); m_Quad.Add(d); Floor(from); }
        readonly List<P> m_Quad = new List<P>();

        /// <summary>바닥의 네모꼴을 방의 네모로 자르고, 벽이 선 자리를 도려내고, 빛이 닿지 않는 조각을 버린다.</summary>
        void Floor(P from)
        {
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f, k = 0f;
            foreach (var p in m_Quad) { x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); z0 = Math.Min(z0, p.Z); z1 = Math.Max(z1, p.Z); k = Math.Max(k, Math.Abs(p.K)); }
            if (k < 0.012f) return;
            foreach (var q in m_Parts)
            {
                if (q.X0 >= x1 || q.X1 <= x0 || q.Z0 >= z1 || q.Z1 <= z0) continue;
                var l = m_Quad;
                if (x0 < q.X0) l = Trim(l, 0, 1f, q.X0);
                if (x1 > q.X1 && l.Count > 2) l = Trim(l, 0, -1f, -q.X1);
                if (z0 < q.Z0 && l.Count > 2) l = Trim(l, 2, 1f, q.Z0);
                if (z1 > q.Z1 && l.Count > 2) l = Trim(l, 2, -1f, -q.Z1);
                if (l.Count < 3) continue;
                m_Work.Clear(); m_Work.Add(l);
                foreach (var w in m_Walls)
                {
                    if (w.X0 >= Math.Min(x1, q.X1) || w.X1 <= Math.Max(x0, q.X0) || w.Z0 >= Math.Min(z1, q.Z1) || w.Z1 <= Math.Max(z0, q.Z0)) continue;
                    m_Next.Clear();
                    foreach (var p in m_Work)
                    {
                        // 벽의 네모 바깥 네 쪽을 차례로 떼어 낸다
                        var rest = p;
                        Peel(ref rest, 0, -1f, -w.X0); Peel(ref rest, 0, 1f, w.X1); Peel(ref rest, 2, -1f, -w.Z0); Peel(ref rest, 2, 1f, w.Z1);
                    }
                    m_Work.Clear(); m_Work.AddRange(m_Next);
                    if (m_Work.Count == 0) break;
                }
                foreach (var p in m_Work) if (!Blocked(from, Mid(p))) Emit(p, 0f, 1f, 0f);
            }
        }

        bool Joined(Slab w, float end)
        {
            foreach (var o in m_Walls) if (o.AlongX != w.AlongX && Math.Abs(o.Line - end) < 0.06f && w.Line > o.From - 0.06f && w.Line < o.To + 0.06f) return true;
            return false;
        }

        void Peel(ref List<P> rest, int axis, float sign, float limit)
        {
            if (rest.Count < 3) return;
            var off = Trim(rest, axis, sign, limit);
            if (off.Count > 2) m_Next.Add(off);
            rest = Trim(rest, axis, -sign, -limit);
        }

        /// <summary>축(0 x, 1 y, 2 z)의 값에 sign 을 곱한 것이 limit 이상인 쪽만 남긴다.</summary>
        static List<P> Trim(List<P> l, int axis, float sign, float limit)
        {
            var r = new List<P>(l.Count + 1);
            float V(P p) => (axis == 0 ? p.X : axis == 1 ? p.Y : p.Z) * sign - limit;
            for (int i = 0; i < l.Count; i++)
            {
                P a = l[i], b = l[(i + 1) % l.Count];
                float va = V(a), vb = V(b);
                if (va >= 0f) r.Add(a);
                if (va > 0f && vb < 0f || va < 0f && vb > 0f) r.Add(P.Mix(a, b, va / (va - vb)));
            }
            return r;
        }

        void Emit(List<P> l, float nx, float ny, float nz)
        {
            float ax = 0f, ay = 0f, az = 0f;
            for (int i = 1; i + 1 < l.Count; i++)
            {
                P a = l[0], b = l[i], c = l[i + 1];
                float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
                ax += uy * vz - uz * vy; ay += uz * vx - ux * vz; az += ux * vy - uy * vx;
            }
            if (ax * ax + ay * ay + az * az < 1e-6f) return;
            bool flip = ax * nx + ay * ny + az * nz < 0f;
            int n = m_Out.Points.Count;
            foreach (var p in l)
            {
                float k = Math.Max(-0.9f, Math.Min(1f, p.K));
                m_Out.Points.Add((p.X, p.Y, p.Z, k * m_Tint.R, k * m_Tint.G, k * m_Tint.B));
                m_Out.Faults.Add(m_Fault);
            }
            for (int i = 1; i + 1 < l.Count; i++) { m_Out.Faces.Add(n); m_Out.Faces.Add(n + (flip ? i + 1 : i)); m_Out.Faces.Add(n + (flip ? i : i + 1)); }
        }

        static float Smooth(float a, float b, float x) { float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a))); return t * t * (3f - 2f * t); }
    }

    public sealed partial class InnerWallPaint
    {
        /// <summary>창마다 커튼과 판자와 가구가 가리지 않고 남긴 틈. 안벽을 그리는 동안 적힌다 (빛이 드는 자국이 그 모양을 따른다).</summary>
        public readonly List<(InnerPiece piece, FacadeRect pane, FacadeRect open)> Openings = new List<(InnerPiece, FacadeRect, FacadeRect)>();

        void Open(FacadeRect q, float u0, float y0, float u1, float y1, float tall)
        {
            y0 = Math.Max(y0, Math.Max(q.Y0, tall)); y1 = Math.Min(y1, q.Y1);
            if (u1 - u0 > 0.05f && y1 - y0 > 0.05f) Openings.Add((m_P, q, new FacadeRect(u0, y0, u1, y1)));
        }
    }
}
