using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 바닥재를 그대로 둔 넓은 방에 긋는 줄: 병원의 빛깔 안내선, 기계 둘레의 빗금, 창고의 통로와 칸, 체육관의 코트, 강당의 깔개와 무대, 승강장의 안전선.
    /// 모두 바닥재의 그물에 담고, 먼지와 문턱(<see cref="SillY"/>) 바로 위에 <see cref="Gap"/> 보다 넓은 사이를 두고 켜켜이 깐다.
    /// </summary>
    public sealed partial class GroundPaint
    {
        /// <summary>줄의 가장 낮은 켜와 켜 사이.</summary>
        public const float LineY = 0.1053f, Ply = 0.0003f;

        /// <summary>그을 것을 모은다. 네모는 방의 조각에서 잘리고, 빗줄과 둥근 것은 가운데가 든 조각이 그린다.</summary>
        sealed class HallMarks
        {
            public readonly List<(PlanRoad at, Tint c, int lv)> Flat = new List<(PlanRoad, Tint, int)>();
            public readonly List<(float ax, float az, float bx, float bz, float w, Tint c, int lv)> Slant = new List<(float, float, float, float, float, Tint, int)>();
            public readonly List<(float x, float z, float r, Tint c)> Discs = new List<(float, float, float, Tint)>();
            public readonly List<(float ax, float az, float bx, float bz)> Drags = new List<(float, float, float, float)>();
        }

        HallMarks m_Marks;

        /// <summary>칠한 줄: 긴 쪽으로 도막을 내어 저마다 바래고, worn 만큼은 벗겨져 없다.</summary>
        void Stripe(HallFloor h, float x0, float z0, float x1, float z1, Tint c, int lv, float worn = 0.06f, float step = 1.1f)
        {
            bool along = x1 - x0 > z1 - z0;
            float l = along ? x1 - x0 : z1 - z0;
            if (l < 0.02f) return;
            int n = Math.Max(1, (int)Math.Round(l / step));
            for (int i = 0; i < n; i++)
            {
                float a = l * i / n, b = l * (i + 1) / n;
                var q = along ? new PlanRoad(x0 + a, z0, x0 + b, z1) : new PlanRoad(x0, z0 + a, x1, z0 + b);
                int kx = Floor((q.X0 + q.X1) * 20f), kz = Floor((q.Z0 + q.Z1) * 20f);
                if (Hash01(kx, kz, 631) < worn) continue;
                m_Marks.Flat.Add((q, Tint.Mix(c, h.Main.A, 0.06f + 0.34f * Hash01(kx, kz, 632)), lv));
            }
        }

        /// <summary>네모의 둘레 줄. 가로와 세로의 켜를 달리해 귀퉁이가 겹쳐도 어른거리지 않는다.</summary>
        void Frame(HallFloor h, float x0, float z0, float x1, float z1, float w, Tint c, int lv = 1)
        {
            Stripe(h, x0, z0, x1, z0 + w, c, lv); Stripe(h, x0, z1 - w, x1, z1, c, lv);
            Stripe(h, x0, z0, x0 + w, z1, c, lv + 1); Stripe(h, x1 - w, z0, x1, z1, c, lv + 1);
        }

        void Slash(HallFloor h, float ax, float az, float bx, float bz, float w, Tint c)
        {
            float k = Hash01(Floor((ax + bx) * 30f), Floor((az + bz) * 30f), 633);
            if (k > 0.08f) m_Marks.Slant.Add((ax, az, bx, bz, w, Tint.Mix(c, h.Main.A, 0.4f * k), 0));
        }

        /// <summary>네모를 두르는 빗금 띠.</summary>
        void Hazard(HallFloor h, PlanRoad q, Tint c)
        {
            const float W = 0.3f, Step = 0.5f;
            Frame(h, q.X0, q.Z0, q.X1, q.Z1, 0.05f, c);
            for (float t = q.X0 + W; t + W * 2f < q.X1; t += Step) { Slash(h, t, q.Z0 + 0.04f, t + W, q.Z0 + W, 0.13f, c); Slash(h, t, q.Z1 - W, t + W, q.Z1 - 0.04f, 0.13f, c); }
            for (float t = q.Z0 + W; t + W * 2f < q.Z1; t += Step) { Slash(h, q.X0 + 0.04f, t, q.X0 + W, t + W, 0.13f, c); Slash(h, q.X1 - W, t, q.X1 - 0.04f, t + W, 0.13f, c); }
        }

        /// <summary>문 앞에 물건을 두지 말라는 빗금 칸.</summary>
        void KeepClear(HallFloor h, PlanWall w, float at, float side, float half, float deep, Tint c)
        {
            float l0 = w.Line + side * 0.3f, l1 = l0 + side * deep, lo = Math.Min(l0, l1), hi = Math.Max(l0, l1);
            if (w.AlongX) Frame(h, at - half, lo, at + half, hi, 0.07f, c); else Frame(h, lo, at - half, hi, at + half, 0.07f, c);
            for (float t = at - half + 0.1f; t + deep < at + half; t += 0.5f) if (w.AlongX) Slash(h, t, lo + 0.07f, t + deep, hi - 0.07f, 0.14f, c); else Slash(h, lo + 0.07f, t, hi - 0.07f, t + deep, 0.14f, c);
        }

        /// <summary>물건의 둘레를 by 만큼 넓힌 네모들. 겹치는 것은 하나로 합친다.</summary>
        List<PlanRoad> Zones(HallFloor h, float by, params PlanProp[] kinds)
        {
            var l = new List<PlanRoad>();
            foreach (var i in ItemsIn(h.Of))
            {
                if (Array.IndexOf(kinds, i.Kind) < 0 || !h.Main.Holds(i.X, i.Z, 0.6f) || Math.Abs(i.Yaw / 90f - (float)Math.Round(i.Yaw / 90f)) > 0.06f) continue;
                var (w, _, d) = PlanItem.SizeOf(i.Kind);
                if ((int)Math.Round(i.Yaw / 90f) % 2 != 0) (w, d) = (d, w);
                var q = new PlanRoad(i.X - w * 0.5f - by, i.Z - d * 0.5f - by, i.X + w * 0.5f + by, i.Z + d * 0.5f + by);
                for (int k = 0; k < l.Count; k++)
                {
                    var o = l[k];
                    if (o.X0 > q.X1 || o.X1 < q.X0 || o.Z0 > q.Z1 || o.Z1 < q.Z0) continue;
                    q = new PlanRoad(Math.Min(o.X0, q.X0), Math.Min(o.Z0, q.Z0), Math.Max(o.X1, q.X1), Math.Max(o.Z1, q.Z1));
                    l.RemoveAt(k); k = -1;
                }
                l.Add(q);
            }
            return l;
        }

        /// <summary>문에서 문으로 난 십자 통로: 옅게 칠한 바닥과 양쪽의 줄. 만나는 자리는 한 번만 칠한다.</summary>
        void Aisles(HallFloor h, float half, float edge, Tint fill, Tint line, float step)
        {
            var b = h.Of;
            foreach (float s in new[] { -1f, 1f })
            {
                float x0 = s < 0f ? b.X0 + 0.3f : h.X + half, x1 = s < 0f ? h.X - half : b.X1 - 0.3f, z0 = s < 0f ? b.Z0 + 0.3f : h.Z + half, z1 = s < 0f ? h.Z - half : b.Z1 - 0.3f;
                Stripe(h, x0, h.Z - half, x1, h.Z + half, fill, 0, 0f, 2.3f); Stripe(h, h.X - half, z0, h.X + half, z1, fill, 0, 0f, 2.3f);
                foreach (float q in new[] { -1f, 1f })
                {
                    float e = q < 0f ? -half : half - edge;
                    Stripe(h, x0, h.Z + e, x1, h.Z + e + edge, line, 1, 0.06f, step); Stripe(h, h.X + e, z0, h.X + e + edge, z1, line, 1, 0.06f, step);
                }
            }
            Stripe(h, h.X - half, h.Z - half, h.X + half, h.Z + half, fill, 0, 0f, 9f);
        }

        void Arc(HallFloor h, float x, float z, float r, float from, float to, int n, float w, Tint c)
        {
            for (int i = 0; i < n; i++)
            {
                float a = from + (to - from) * i / n, b = from + (to - from) * (i + 1) / n;
                m_Marks.Slant.Add((x + Cos(a) * r, z + Sin(a) * r, x + Cos(b) * r, z + Sin(b) * r, w, Tint.Mix(c, h.Main.A, 0.35f * Hash01(i, Floor(x + r * 9f), 634)), 3));
            }
        }

        void PlanLines(HallFloor h)
        {
            m_Marks = h.Marks = new HallMarks();
            var b = h.Of; var base0 = h.Main.A;
            Tint yellow = Tint.Mix(s_Yellow, base0, 0.28f), white = Tint.Mix(s_White, base0, 0.25f), flag = Tint.Mix(HallShow.Colors(h.Theme).Flag, base0, 0.5f);
            switch (h.Theme)
            {
                case HallTheme.Clinic: case HallTheme.Lab: Guides(h, yellow); break;
                case HallTheme.Works:
                    Aisles(h, 1.25f, 0.1f, flag, yellow, 1.1f);
                    foreach (var q in Zones(h, 0.5f, PlanProp.Press, PlanProp.Machine, PlanProp.Conveyor, PlanProp.Tank)) Hazard(h, q, yellow);
                    break;
                case HallTheme.Depot:
                    Aisles(h, 1.4f, 0.1f, flag, white, 1.1f);
                    foreach (var q in Zones(h, 0.3f, PlanProp.Shelf, PlanProp.PalletStack)) Frame(h, q.X0, q.Z0, q.X1, q.Z1, 0.08f, white);
                    foreach (var q in Zones(h, 0.45f, PlanProp.Machine, PlanProp.Generator)) Hazard(h, q, yellow);
                    break;
                case HallTheme.Station:
                    // 승강장: 점자 블록처럼 도막 난 노란 안전선, 버스마다의 칸과 멈춤 줄
                    Aisles(h, 1.6f, 0.34f, Tint.Mix(flag, base0, 0.35f), yellow, 0.42f);
                    foreach (var q in Zones(h, 0.35f, PlanProp.Bus))
                    {
                        Frame(h, q.X0, q.Z0, q.X1, q.Z1, 0.1f, white);
                        float z = q.Z0 > h.Z ? q.Z0 + 0.22f : q.Z1 - 0.46f;
                        Stripe(h, q.X0 + 0.3f, z, q.X1 - 0.3f, z + 0.24f, white, 0);
                    }
                    break;
                case HallTheme.Gym: Court(h, white, flag); break;
                case HallTheme.School: Assembly(h, flag, yellow); break;
            }
            if (h.Theme == HallTheme.Works || h.Theme == HallTheme.Depot || h.Theme == HallTheme.Station)
                foreach (var w in b.Walls) if (w.Outer) foreach (var d in w.Doors)
                    {
                        // 통로의 칠과 겹치지 않게 통로 양옆에 둔다
                        float side = w.Line < (w.AlongX ? h.Z : h.X) ? 1f : -1f, off = h.Theme == HallTheme.Station ? 2.9f : 2.6f;
                        foreach (float q in new[] { -1f, 1f }) KeepClear(h, w, d.At + q * off, side, 1f, 0.8f, yellow);
                    }
            // 무거운 것을 끌고 간 자국 두 줄
            int seen = 0;
            foreach (var i in ItemsIn(b))
            {
                if (i.Kind != PlanProp.Boxes && i.Kind != PlanProp.PalletStack && i.Kind != PlanProp.Bench && i.Kind != PlanProp.Bed || seen++ % 4 != 1) continue;
                float yaw = Hash01(Floor(i.X * 9f), Floor(i.Z * 9f), 635) * 6.28f, l = 1.6f + 1.7f * Hash01(Floor(i.X * 9f), Floor(i.Z * 9f), 636), dx = Cos(yaw), dz = Sin(yaw);
                foreach (float q in new[] { -0.28f, 0.28f }) m_Marks.Drags.Add((i.X + dz * q, i.Z - dx * q, i.X + dx * l + dz * q, i.Z + dz * l - dx * q));
            }
        }

        /// <summary>복도를 따라가다 문마다 갈라지는 빛깔 줄 셋. 연구소는 문 앞에 빗금 칸을 더한다.</summary>
        void Guides(HallFloor h, Tint yellow)
        {
            var b = h.Of;
            var hue = new[] { new Tint(0.56f, 0.3f, 0.27f), new Tint(0.26f, 0.42f, 0.56f), new Tint(0.3f, 0.48f, 0.34f) };
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var w in b.Walls) if (!w.Outer && w.AlongX) { lo = Math.Min(lo, w.Line); hi = Math.Max(hi, w.Line); }
            if (hi < lo) return;
            if (hi - lo < 0.5f) lo = b.Z0;
            float mid = (lo + hi) * 0.5f;
            float Lane(int k) => mid + (k - 1) * 0.3f;
            for (int k = 0; k < 3; k++) Stripe(h, b.X0 + 0.4f, Lane(k) - 0.055f, b.X1 - 0.4f, Lane(k) + 0.055f, hue[k], 0);
            int turn = 0;
            foreach (var w in b.Walls)
            {
                if (!w.AlongX) continue;
                foreach (var d in w.Doors)
                {
                    float side = w.Line < mid ? 1f : -1f;
                    if (w.Outer)
                    {
                        // 바깥문에서는 세 줄이 나란히 들어온다
                        if (!h.Main.Holds(d.At + 0.02f, w.Line + side * 0.5f, 0f)   /* 방의 조각이 문 가운데에서 나뉘기도 한다 */) continue;
                        // 대기실과 복도가 벽으로 나뉘었으면, 벽 앞에서 옆으로 꺾어 두 방을 잇는 문으로 간다
                        PlanWall wall = null; float x0 = d.At, x1 = d.At;
                        foreach (var o in b.Walls) if (!o.Outer && o.AlongX && (o.Line - w.Line) * side > 0f && (mid - o.Line) * side > 0f) foreach (var g in o.Doors) if (h.Main.Holds(g.At, o.Line - side * 0.5f, 0f)) { wall = o; x0 = Math.Min(x0, g.At); x1 = Math.Max(x1, g.At); }
                        float Turn(int k) => wall == null ? Lane(k) : wall.Line - side * 2.2f + (k - 1) * 0.3f;
                        for (int k = 0; k < 3; k++) { float x = d.At + (k - 1) * 0.3f; Stripe(h, x - 0.055f, Math.Min(w.Line + side * 0.25f, Turn(k)), x + 0.055f, Math.Max(w.Line + side * 0.25f, Turn(k)), hue[k], 1); }
                        if (wall == null) continue;
                        for (int k = 0; k < 3; k++) Stripe(h, x0, Turn(k) - 0.055f, x1, Turn(k) + 0.055f, hue[k], 0);
                        foreach (var g in wall.Doors) if (h.Main.Holds(g.At, wall.Line - side * 0.5f, 0f)) for (int k = 0; k < 3; k++) { float x = g.At + (k - 1) * 0.3f; Stripe(h, x - 0.055f, Math.Min(wall.Line - side * 0.25f, Turn(k)), x + 0.055f, Math.Max(wall.Line - side * 0.25f, Turn(k)), hue[k], 1); }
                        continue;
                    }
                    int q = turn++ % 3;
                    Stripe(h, d.At - 0.055f, Math.Min(w.Line + side * 0.25f, Lane(q)), d.At + 0.055f, Math.Max(w.Line + side * 0.25f, Lane(q)), hue[q], 1);
                    if (h.Theme == HallTheme.Lab) { foreach (float e in new[] { -0.85f, 0.85f }) KeepClear(h, w, d.At + e, side, 0.7f, 0.6f, yellow); continue; }
                    // 문 앞의 화살촉
                    foreach (float e in new[] { -1f, 1f }) m_Marks.Slant.Add((d.At + e * 0.28f, w.Line + side * 0.8f, d.At, w.Line + side * 0.5f, 0.1f, hue[q], 2));
                }
            }
        }

        /// <summary>농구 코트와 그 위에 겹쳐 그은 배구 코트.</summary>
        void Court(HallFloor h, Tint white, Tint blue)
        {
            bool along = h.Of.X1 - h.Of.X0 >= h.Of.Z1 - h.Of.Z0;
            float a = (along ? h.Of.X1 - h.Of.X0 : h.Of.Z1 - h.Of.Z0) * 0.5f - 3f, c = (along ? h.Of.Z1 - h.Of.Z0 : h.Of.X1 - h.Of.X0) * 0.5f - 3f;
            a = Math.Min(a, 14f); c = Math.Min(c, 7.5f);
            const float W = 0.08f;
            var clay = Tint.Mix(new Tint(0.5f, 0.27f, 0.22f), h.Main.A, 0.35f);
            // p 는 긴 쪽, q 는 짧은 쪽
            void Box(float p0, float q0, float p1, float q1, Tint t, int lv, float worn) { if (along) Stripe(h, h.X + p0, h.Z + q0, h.X + p1, h.Z + q1, t, lv, worn); else Stripe(h, h.X + q0, h.Z + p0, h.X + q1, h.Z + p1, t, lv, worn); }
            void Ring(float p, float q, float r, float from, float to, int n, Tint t) { if (along) Arc(h, h.X + p, h.Z + q, r, from, to, n, W, t); else Arc(h, h.X + q, h.Z + p, r, 1.5708f - from, 1.5708f - to, n, W, t); }
            void Lines(float hp, float hq, Tint t) { foreach (float s in new[] { -1f, 1f }) { Box(-hp, s * hq - W * 0.5f, hp, s * hq + W * 0.5f, t, 1, 0.06f); Box(s * hp - W * 0.5f, -hq, s * hp + W * 0.5f, hq, t, 2, 0.06f); } }
            Lines(a, c, white); Lines(9f, 4.5f, blue);
            Box(-W * 0.5f, -c, W * 0.5f, c, white, 2, 0.06f);
            m_Marks.Discs.Add((h.X, h.Z, 1.8f, clay)); Ring(0f, 0f, 1.8f, 0f, 6.2832f, 28, white);
            foreach (float s in new[] { -1f, 1f })
            {
                float end = s * a, top = s * (a - 5.8f);
                Box(Math.Min(end, top), -2.45f, Math.Max(end, top), 2.45f, clay, 0, 0f);
                foreach (float q in new[] { -2.45f, 2.45f }) Box(Math.Min(end, top), q - W * 0.5f, Math.Max(end, top), q + W * 0.5f, white, 1, 0.06f);
                Box(top - W * 0.5f, -2.45f, top + W * 0.5f, 2.45f, white, 2, 0.06f);
                float face = s < 0f ? 0f : 3.1416f;
                Ring(top, 0f, 1.8f, face - 1.5708f, face + 1.5708f, 14, white);
                Ring(s * (a - 1.6f), 0f, 6.75f, face - 1.5f, face + 1.5f, 26, white);
            }
        }

        /// <summary>강당: 문에서 이어지는 붉은 깔개와, 석상이 선 쪽의 무대.</summary>
        void Assembly(HallFloor h, Tint red, Tint gold)
        {
            var b = h.Of;
            Aisles(h, 0.9f, 0.08f, red, gold, 1.1f);
            float sum = 0f; int n = 0;
            foreach (var i in ItemsIn(b)) if (i.Kind == PlanProp.Statue) { sum += i.Z - h.Z; n++; }
            float side = n > 0 && sum < 0f ? -1f : 1f, far = (side > 0f ? b.Z1 : b.Z0) - side * 0.3f, near = far - side * 5.6f, z0 = Math.Min(far, near), z1 = Math.Max(far, near);
            var dark = h.Main.A * 0.66f;
            // 무대의 널은 객석의 널과 어긋나게 세로로 놓인다. 깔개는 무대 앞에서 끝난 것처럼 무대가 그 위를 덮는다
            for (float x = b.X0 + 0.3f; x < b.X1 - 0.31f; x += 0.42f) Stripe(h, x, z0, Math.Min(x + 0.405f, b.X1 - 0.3f), z1, dark * (0.9f + 0.2f * Hash01(Floor(x * 9f), 3, 637)), 2, 0f, 2.8f);
            Stripe(h, b.X0 + 0.3f, near - side * 0.1f - 0.1f, b.X1 - 0.3f, near - side * 0.1f + 0.1f, gold, 2, 0.04f, 0.8f);
        }

        /// <summary>줄이 넓은 방 밖의 복도와 병동까지 이어지는 곳이면 그 줄을 돌려준다.</summary>
        HallFloor LinesIn(PlanBuilding b)
        {
            var t = HallShow.Of(b);
            if (t != HallTheme.Clinic && t != HallTheme.Lab) return null;
            HallOf(b, HallShow.Main(RoomsOf(b)));
            return m_HallNow;
        }

        IEnumerable<int> HallLines(HallFloor h, Room r, float x0, float z0, float x1, float z1)
        {
            const float Tex = 0.4f;
            var marks = h.Marks;
            bool Here(float x, float z) => x >= x0 && x < x1 && z >= z0 && z < z1;
            int done = 0;
            foreach (var (q, c, lv) in marks.Flat)
            {
                if (++done % 64 == 0) yield return 5;
                Cut(q.X0, q.Z0, q.X1, q.Z1, x0, z0, x1, z1, LineY + lv * Ply, c, Tex);
            }
            foreach (var d in marks.Discs) if (Here(d.x, d.z) && r.Holds(d.x, d.z, d.r)) Spot(d.x, d.z, d.r, d.r, 0f, 28, 0f, LineY, d.c, Tex);
            foreach (var s in marks.Slant)
            {
                if (!Here((s.ax + s.bx) * 0.5f, (s.az + s.bz) * 0.5f) || !r.Holds(s.ax, s.az, 0.12f) || !r.Holds(s.bx, s.bz, 0.12f)) continue;
                if (++done % 64 == 0) yield return 5;
                Bar(s.ax, s.az, s.bx, s.bz, s.w, LineY + s.lv * Ply, s.c, Tex);
            }
            foreach (var d in marks.Drags)
                if (Here((d.ax + d.bx) * 0.5f, (d.az + d.bz) * 0.5f) && r.Holds(d.ax, d.az, 0.2f) && r.Holds(d.bx, d.bz, 0.2f)) Bar(d.ax, d.az, d.bx, d.bz, 0.06f, 0.025f, LineY + 4 * Ply, r.A * 0.55f, r.A * 0.85f, 0.3f);
            yield return 5;
        }
    }
}
