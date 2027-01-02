using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Dollcov.Core.Progress;
using Dollcov.Data;

// 작은 집의 그물을 엔진 없이 뽑는다 (그리는 것은 LandmarkView/view.js). 벽과 창의 바탕은 RaidWorld.Wall·WallWindows·MakeRoof 를 본뜬 간단한 모습이다.
// 적는 법: 지도:x_z (그 자리에서 가장 가까운 작은 집)  또는  지도:갈래[:몇째]   예: woods:-53_25  marsh:Stilt:3   끝에 @far 를 붙이면 먼 모습
static class Program
{
    sealed class Mesh : IFacadePen
    {
        public readonly StringBuilder V = new StringBuilder(), N = new StringBuilder(), C = new StringBuilder(), T = new StringBuilder();
        public int Count, Faces;
        /// <summary>벽 기준의 점을 집 좌표로 옮기는 셈.</summary>
        public Func<WallPoint, (float x, float y, float z)> At;
        static string F(float f) => f.ToString("0.####", CultureInfo.InvariantCulture);
        public void Poly((float x, float y, float z)[] p, (float x, float y, float z) face, Tint c)
        {
            float ax = p[1].x - p[0].x, ay = p[1].y - p[0].y, az = p[1].z - p[0].z, bx = p[2].x - p[0].x, by = p[2].y - p[0].y, bz = p[2].z - p[0].z;
            float nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx, l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (l < 1e-9f) { bx = p[3].x - p[0].x; by = p[3].y - p[0].y; bz = p[3].z - p[0].z; nx = ay * bz - az * by; ny = az * bx - ax * bz; nz = ax * by - ay * bx; l = Math.Max(1e-9f, (float)Math.Sqrt(nx * nx + ny * ny + nz * nz)); }
            nx /= l; ny /= l; nz /= l;
            if (nx * face.x + ny * face.y + nz * face.z < 0f) { p = new[] { p[0], p[3], p[2], p[1] }; nx = -nx; ny = -ny; nz = -nz; }
            foreach (var q in p) { V.Append(F(q.x)).Append(',').Append(F(q.y)).Append(',').Append(F(q.z)).Append(','); N.Append(F(nx)).Append(',').Append(F(ny)).Append(',').Append(F(nz)).Append(','); C.Append(F(c.R)).Append(',').Append(F(c.G)).Append(',').Append(F(c.B)).Append(','); }
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) T.Append(Count + i).Append(',');
            Count += 4; Faces += 2;
        }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint t, float tex)
        {
            var o = At(new WallPoint(0, 0, 0)); var e = At(f);
            Poly(new[] { At(a), At(b), At(c), At(d) }, (e.x - o.x, e.y - o.y, e.z - o.z), t);
        }
        void Solid(WallPoint at, (float u, float y, float o) a, (float u, float y, float o) b, (float u, float y, float o) c, Tint t)
        {
            var ax = new[] { a, b, c };
            for (int k = 0; k < 3; k++) foreach (float s in new[] { -1f, 1f })
            {
                var n = ax[k]; var p = ax[(k + 1) % 3]; var q = ax[(k + 2) % 3];
                WallPoint P(float i, float j) => new WallPoint(at.U + n.u * s + p.u * i + q.u * j, at.Y + n.y * s + p.y * i + q.y * j, at.O + n.o * s + p.o * i + q.o * j);
                Quad(P(-1, -1), P(-1, 1), P(1, 1), P(1, -1), new WallPoint(n.u * s, n.y * s, n.o * s), t, 0);
            }
        }
        public void Box(WallPoint at, float w, float h, float d, Tint c, float tex) => Solid(at, (w * 0.5f, 0, 0), (0, h * 0.5f, 0), (0, 0, d * 0.5f), c);
        public void Beam(WallPoint a, WallPoint b, float k, Tint c)
        {
            float u = b.U - a.U, y = b.Y - a.Y, o = b.O - a.O, l = (float)Math.Sqrt(u * u + y * y + o * o); u /= l; y /= l; o /= l;
            (float u, float y, float o) s = Math.Abs(y) < 0.9f ? (-o, 0f, u) : (1f, 0f, 0f); float m = (float)Math.Sqrt(s.u * s.u + s.y * s.y + s.o * s.o); s = (s.u / m, 0f, s.o / m);
            var t = (y * s.o - o * s.y, o * s.u - u * s.o, u * s.y - y * s.u);
            float h = k * 0.5f;
            Solid(new WallPoint((a.U + b.U) * 0.5f, (a.Y + b.Y) * 0.5f, (a.O + b.O) * 0.5f), (u * l * 0.5f, y * l * 0.5f, o * l * 0.5f), (s.u * h, s.y * h, s.o * h), (t.Item1 * h, t.Item2 * h, t.Item3 * h), c);
        }
        public void Spike(WallPoint r, float l, float rad, Tint c) => Box(new WallPoint(r.U, r.Y - l * 0.5f, r.O), rad, l, rad, c, 0);
    }

    static bool Strip(PlanLook k) => k == PlanLook.Factory || k == PlanLook.Metal || k == PlanLook.Lab || k == PlanLook.Stone || k == PlanLook.Chapel;
    static bool Tiled(PlanLook k) => k == PlanLook.Brick || FacadeRules.Homely(k);
    static float BandOf(PlanLook k) => k == PlanLook.Metal ? 0.8f : k == PlanLook.Stone || k == PlanLook.Factory ? 1.1f : k == PlanLook.Shop || k == PlanLook.Hotel ? 1f : k == PlanLook.Cabin ? 0.5f : k == PlanLook.Villa || k == PlanLook.Hospital ? 0.9f : k == PlanLook.Glass ? 0.8f : k == PlanLook.Lab ? 0.6f : FacadeRules.Homely(k) ? 0.4f : 0.45f;

    static void Main(string[] args)
    {
        BaseContent.Register();
        var sb = new StringBuilder("[");
        foreach (var arg in args.Skip(1))
        {
            bool far = arg.EndsWith("@far");
            var q = arg.Replace("@far", "").Split(':');
            var map = MapDatabase.All.First(m => m.Id == q[0]);
            MapLayout Zone(PlanBuilding h) => map.Plan.LayoutAt((h.X0 + h.X1) * 0.5f, (h.Z0 + h.Z1) * 0.5f, map.Layout);
            var small = map.Plan.Buildings.Where(HouseRules.Small).ToList();
            PlanBuilding b;
            if (Enum.TryParse<HouseStyle>(q[1], out var want)) b = small.Where(h => HouseRules.StyleOf(h, Zone(h), map.Layout) == want).ElementAt(q.Length > 2 ? int.Parse(q[2]) : 0);
            else { var at = q[1].Split('_').Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray(); b = small.OrderBy(h => Math.Abs((h.X0 + h.X1) * 0.5f - at[0]) + Math.Abs((h.Z0 + h.Z1) * 0.5f - at[1])).First(); }
            var g = Build(map, b, Zone(b), far);
            if (sb.Length > 1) sb.Append(",\n");
            string E(StringBuilder t) => t.ToString().TrimEnd(',');
            sb.Append($"{{\"name\":\"{arg}\",\"v\":[{E(g.V)}],\"n\":[{E(g.N)}],\"c\":[{E(g.C)}],\"t\":[{E(g.T)}]}}");
        }
        File.WriteAllText(Path.Combine(args[0], "landmarks.json"), sb.Append(']').ToString());
    }

    static Mesh Build(MapDefinition map, PlanBuilding b, MapLayout place, bool far)
    {
        var g = new Mesh(); bool snow = map.Layout == MapLayout.Snow;
        var style = HouseRules.StyleOf(b, place, map.Layout); var paint = HouseRules.PaintOf(b, style, place);
        float cx = (b.X0 + b.X1) * 0.5f, cz = (b.Z0 + b.Z1) * 0.5f, h = b.Height, band = BandOf(b.Look); int order = 0, basis;
        var index = new FacadeIndex(map.Plan); var state = new FacadeState();
        void Pour(Action<HouseShapes> draw, bool along, Action<HouseShapes> fine) { draw(new HouseShapes(new HouseSieve(g, false)).Along(along)); if (far) return; draw(new HouseShapes(new HouseSieve(g, true)).Along(along)); fine?.Invoke(new HouseShapes(g).Along(along)); }
        int own = 0;
        foreach (var line in b.Walls)
        {
            if (!line.Outer) continue;
            float outward = line.AlongX ? (line.Line < cz ? -1f : 1f) : line.Line > cx ? 1f : -1f, side = line.AlongX ? -outward : outward;
            Func<WallPoint, (float, float, float)> Frame(float mid) => p => line.AlongX ? (mid - cx + side * p.U, p.Y, line.Line - cz + outward * (0.15f + p.O)) : (line.Line - cx + outward * (0.15f + p.O), p.Y, mid - cz + side * p.U);
            foreach (var (from, to) in line.Solids())
            {
                g.At = Frame((from + to) * 0.5f);
                var w = index.Wall(b, line, from, to, side, Strip(b.Look) ? 2 : 1, place, snow);
                g.Box(new WallPoint(0, h * 0.5f, -0.15f), w.Len + 0.15f, h, 0.3f, paint.Body, 1); g.Box(new WallPoint(0, band * 0.5f, -0.15f), w.Len + 0.17f, band, 0.36f, paint.Band, 1); g.Box(new WallPoint(0, h - 0.05f, -0.15f), w.Len + 0.19f, 0.12f, 0.38f, paint.Trim, 1);
                foreach (var p in w.Panes())
                {
                    float u = (p.U0 + p.U1) * 0.5f, y = (p.Y0 + p.Y1) * 0.5f, ww = p.U1 - p.U0, wh = p.Y1 - p.Y0;
                    g.Box(new WallPoint(u, y, -0.1f), ww, wh, 0.22f, new Tint(0.22f, 0.28f, 0.34f), 0); g.Box(new WallPoint(u, p.Y1 + 0.045f, -0.1f), ww + 0.18f, 0.09f, 0.27f, paint.Frame, 0); g.Box(new WallPoint(u, p.Y0 - 0.04f, -0.1f), ww + 0.28f, 0.08f, 0.38f, paint.Trim, 0);
                    foreach (float s in new[] { -1f, 1f }) g.Box(new WallPoint(u + s * (ww * 0.5f + 0.045f), y, -0.1f), 0.09f, wh, 0.27f, paint.Frame, 0);
                    g.Box(new WallPoint(u, y, -0.1f), 0.05f, wh, 0.25f, paint.Frame, 0); g.Box(new WallPoint(u, y + wh * 0.18f, -0.1f), ww, 0.05f, 0.25f, paint.Frame, 0);
                }
                var face = HouseRules.Lay(w, style, paint, band, order++);
                basis = g.Faces; Pour(s => s.Coarse(face), line.AlongX, s => s.Fine(face)); own += g.Faces - basis;
                var keep = g.At; float lift = HouseRules.Relief(style); g.At = p => keep(new WallPoint(p.U, p.Y, p.O + lift));
                var shapes = new FacadeShapes(g, w, paint.Body); foreach (var k in FacadeRules.Lay(w, state)) shapes.Draw(k);
            }
            foreach (var d in line.Doors)
            {
                g.At = Frame(d.At);
                g.Box(new WallPoint(0, 2.5f + (h - 2.5f) * 0.5f, -0.15f), d.Width, h - 2.5f, 0.3f, paint.Body, 1); g.Box(new WallPoint(0, 1.25f, -0.35f), d.Width, 2.5f, 0.02f, new Tint(0.1f, 0.09f, 0.08f), 0);
                foreach (float s in new[] { -1f, 1f }) g.Box(new WallPoint(s * (d.Width * 0.5f - 0.05f), 1.25f, -0.15f), 0.1f, 2.5f, 0.38f, paint.Frame, 0);
                int seed = FacadeRules.SeedOf(b, 4100 + order++); basis = g.Faces; Pour(s => s.Porch(b, style, paint, d.Width, place, seed), false, null); own += g.Faces - basis;
            }
        }
        float W = b.X1 - b.X0 + 0.6f, D = b.Z1 - b.Z0 + 0.6f, top = h + 0.3f; bool flat = !Tiled(b.Look);
        var tile = flat ? new Tint(0.45f, 0.48f, 0.49f) : paint.Tile;
        g.At = p => (p.U, p.Y, p.O); g.Box(new WallPoint(0, h + 0.15f, 0), W, 0.3f, D, flat ? paint.Body * 0.7f : paint.Tile * 0.55f, 0);
        if (flat) { foreach (float s in new[] { -1f, 1f }) { var e = style == HouseStyle.Works || style == HouseStyle.Corner || style == HouseStyle.Stone ? paint.Body : paint.Trim; g.Box(new WallPoint(0, top + 0.2f, s * (D * 0.5f - 0.15f)), W, 0.45f, 0.3f, e, 0); g.Box(new WallPoint(s * (W * 0.5f - 0.15f), top + 0.2f, 0), 0.3f, 0.45f, D - 0.6f, e, 0); } g.Box(new WallPoint(0, top, 0), W - 0.1f, 0.04f, D - 0.1f, tile, 0); }
        else
        {
            float rise = Math.Min(W, D) * 0.16f, rr = Math.Abs(W - D) * 0.5f; bool x = W >= D; var r0 = x ? (-rr, top + rise, 0f) : (0f, top + rise, -rr); var r1 = x ? (rr, top + rise, 0f) : (0f, top + rise, rr);
            (float, float, float) P(float i, float k) => (i * W * 0.5f, top, k * D * 0.5f);
            if (x) { g.Poly(new[] { P(-1, -1), P(1, -1), r1, r0 }, (0, 1, -1), tile); g.Poly(new[] { P(1, 1), P(-1, 1), r0, r1 }, (0, 1, 1), tile); g.Poly(new[] { P(1, -1), P(1, 1), r1, r1 }, (1, 1, 0), tile); g.Poly(new[] { P(-1, 1), P(-1, -1), r0, r0 }, (-1, 1, 0), tile); }
            else { g.Poly(new[] { P(1, -1), P(1, 1), r1, r0 }, (1, 1, 0), tile); g.Poly(new[] { P(-1, 1), P(-1, -1), r0, r1 }, (-1, 1, 0), tile); g.Poly(new[] { P(-1, -1), P(1, -1), r0, r0 }, (0, 1, -1), tile); g.Poly(new[] { P(1, 1), P(-1, 1), r1, r1 }, (0, 1, 1), tile); }
        }
        for (int k = 0; k < 4; k++)
        {
            double a = k * Math.PI / 2; float c = (float)Math.Cos(a), s = (float)Math.Sin(a), edge = (k % 2 == 0 ? D : W) * 0.5f; int seed = FacadeRules.SeedOf(b, 4200 + k);
            g.At = p => (c * p.U + s * (edge + p.O), top + p.Y, -s * p.U + c * (edge + p.O));
            basis = g.Faces; float len = k % 2 == 0 ? W : D; Pour(q => q.Eave(style, paint, len, flat, snow, seed), false, null); own += g.Faces - basis;
        }
        Console.WriteLine($"{map.Id} {b.Name}({cx:0},{cz:0}) {b.Look} {style}: 새로 그린 면 {own}{(far ? " (먼 모습)" : "")}, 모두 {g.Faces}");
        return g;
    }
}
