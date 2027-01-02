using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>작은 흠들: 고장 난 가로등의 창빛, 허물어진 벽의 널, 겹친 볕, 깃발의 뒤, 이름표의 걸침, 추려 둔 막는 것의 답.</summary>
static class SmallFixTests
{
    sealed class NoPen : ILiningPen
    {
        public void Turn(float side) { }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex) { }
    }

    sealed class Dots : IGroundPen
    {
        public readonly List<(float x, float y, float z, float nx, float nz)> V = new List<(float, float, float, float, float)>();
        public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex) { V.Add((x, y, z, nx, nz)); return V.Count - 1; }
        public void Face(GroundSurf s, int a, int b, int c) { }
    }

    public static void Run(Action<bool, string> check)
    {
        Ruins(check); Tags(check);
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var said = new List<(bool, string)>[maps.Count];
        Parallel.For(0, maps.Count, i => { var l = said[i] = new List<(bool, string)>(); Near(maps[i], (ok, s) => l.Add((ok, s))); Lights(maps[i], (ok, s) => l.Add((ok, s))); });
        check(s_Blink > 0, $"고장 난 가로등이 비추는 창이 있음 (깜박이는 점 {s_Blink})");
        foreach (var l in said) foreach (var (ok, s) in l) check(ok, s);
        foreach (var m in maps) Flags(m, check);
    }

    static void Ruins(Action<bool, string> check)
    {
        foreach (MapLayout zone in Enum.GetValues(typeof(MapLayout)))
            for (int form = 0; form < 8; form++)
            {
                var wall = YardWallForms.RuinSurf(zone);
                int fill = 0, low = 0;
                for (float x = -2.45f; x < 2.5f; x += 0.1f) { if (YardWallForms.RuinAt(zone, form, x, 0.2f) != wall) low++; var s = YardWallForms.RuinAt(zone, form, x, 2.25f); if (s != wall) { fill++; if (s != LandSurf.Metal && s != LandSurf.Wood) low++; } }
                check(low == 0 && fill > 10 && fill < 48, $"허물어진 벽 {zone} {form}: 밑은 벽, 무너진 자리는 널이나 골판 ({fill})");
            }
    }

    static void Tags(Action<bool, string> check)
    {
        var rng = new Random(74); int bad = 0;
        for (int t = 0; t < 3000; t++)
        {
            var l = new List<TagItem>();
            for (int i = 0; i < 14; i++) l.Add(new TagItem { Kind = i % 2 == 0 ? TagKind.Name : TagKind.Place, X = 300f + (float)rng.NextDouble() * 500f, Y = 100f + (float)rng.NextDouble() * 120f, W = 60f + (float)rng.NextDouble() * 120f, H = 24f, Distance = (float)rng.NextDouble() * 6f, Range = 7f, Must = i == 0 });
            TagLayout.Place(l);
            for (int i = 0; i < l.Count; i++) for (int k = 0; k < i; k++) if (l[i].Alpha > 0f && l[k].Alpha > 0f && TagLayout.Depth(l[i], l[k]) > 0.2f) bad++;
        }
        check(bad == 0, $"글 높이의 5분의 1 넘게 걸친 이름표 {bad}");
    }

    static void Near(MapDefinition map, Action<bool, string> check)
    {
        var plan = map.Plan; var rng = new Random(741); int wrong = 0, hit = 0;
        for (int n = 0; n < 40; n++)
        {
            var c = plan.EnemySpots[rng.Next(plan.EnemySpots.Count)];
            var near = new MapPlan.Nearby(plan, c.X, c.Z, 8.5f);
            for (int i = 0; i < 1500; i++)
            {
                float x = c.X + (float)(rng.NextDouble() - 0.5) * 18f, z = c.Z + (float)(rng.NextDouble() - 0.5) * 18f, r = i % 3 == 0 ? 0.04f : i % 3 == 1 ? 0.02f : 0.14f;
                bool a = plan.Hits(x, z, r);
                if (a) hit++;
                if (near.Hits(x, z, r) != a || near.HitsWall(x, z, r) != plan.HitsWall(x, z, r)) wrong++;
            }
        }
        check(wrong == 0 && hit > 500, $"{map.Id} 추려 둔 막는 것의 답이 설계도와 같음 (다름 {wrong}, 막힘 {hit})");
    }

    static int s_Blink;

    /// <summary>앞서 가장 밝던 곳들.</summary>
    static readonly string[] s_Bright = { "가라앉은 성당", "성채 전망대", "학교 강당", "구급차 차고", "동쪽 식료품점" };

    static void Lights(MapDefinition map, Action<bool, string> check)
    {
        var plan = map.Plan;
        var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
        var street = plan.Lamps.Select(l => (l.X, 6.25f, l.Z)).ToList();
        var seeds = new HashSet<float>(street.Select(l => LivingRules.Faulty(l.Item1, l.Item3)));
        int odd = 0, day = 0, blink = 0;
        foreach (var b in plan.Buildings)
        {
            bool bright = s_Bright.Contains(b.Name), bad = street.Any(l => LivingRules.Faulty(l.Item1, l.Item3) > 0f && l.Item1 > b.X0 - 12f && l.Item1 < b.X1 + 12f && l.Item3 > b.Z0 - 12f && l.Item3 < b.Z1 + 12f);
            if (!bright && !bad) continue;
            var inner = new InnerWalls(plan, b, ground, InnerWallTests.Look(b.Look), plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout));
            if (inner.Pieces.Count == 0) continue;
            var paint = new InnerWallPaint(inner);
            foreach (var p in inner.Pieces) paint.Draw(p, new NoPen());
            var light = new InnerLight(plan, inner, paint, ground.RoomsOf(b), new InnerLightSite { Skylights = FacadeTests.StripWindows(b.Look) || b.Look == PlanLook.Hospital, Street = street });
            var s = new LightSheet();
            if (bad)
            {
                light.Draw(new HideoutSky(0f, Weather.Clear), 1f, s);
                if (s.Faults.Count != s.Points.Count || s.Faults.Any(f => f != 0f && !seeds.Contains(f))) odd++;
                blink += s.Faults.Count(f => f > 0f);
                light.Draw(new HideoutSky(12f, Weather.Clear), 0f, s);
                day += s.Faults.Count(f => f != 0f);
            }
            if (bright) foreach (float hour in new[] { 9f, 12f, 15f })
            {
                light.Draw(new HideoutSky(hour, Weather.Clear), 0f, s);
                float most = Most(s);
                check(most <= 2.3f, $"{map.Id} {b.Name} {hour}시 겹친 볕의 가장 밝은 바닥 {most:0.00}");
            }
        }
        System.Threading.Interlocked.Add(ref s_Blink, blink);
        check(odd == 0 && day == 0, $"{map.Id} 고장 난 가로등이 창으로 든 몫만 깜박임 (잘못 {odd}, 낮 {day}, 깜박이는 점 {blink})");
    }

    /// <summary>바닥을 0.2m 마다 보아 얹은 빛을 모두 곱한 가장 큰 값.</summary>
    static float Most(LightSheet s)
    {
        var at = new Dictionary<(int, int), float>();
        for (int i = 0; i < s.Faces.Count; i += 3)
        {
            var (a, b, c) = (s.Points[s.Faces[i]], s.Points[s.Faces[i + 1]], s.Points[s.Faces[i + 2]]);
            if (Math.Max(a.y, Math.Max(b.y, c.y)) > InnerLight.FloorY + 0.001f) continue;
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Math.Abs(d) < 1e-7f) continue;
            float L((float x, float y, float z, float r, float g, float b) p) => p.r * 0.3f + p.g * 0.59f + p.b * 0.11f;
            for (int n = (int)Math.Ceiling(Math.Min(a.x, Math.Min(b.x, c.x)) / 0.2f - 0.37f); n * 0.2f + 0.074f < Math.Max(a.x, Math.Max(b.x, c.x)); n++)
                for (int m = (int)Math.Ceiling(Math.Min(a.z, Math.Min(b.z, c.z)) / 0.2f - 0.37f); m * 0.2f + 0.074f < Math.Max(a.z, Math.Max(b.z, c.z)); m++)
                {
                    float x = n * 0.2f + 0.074f, z = m * 0.2f + 0.074f, u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, w = 1f - u - v;
                    if (u < 1e-3f || v < 1e-3f || w < 1e-3f) continue;   // 두 면이 나눠 쓰는 변을 두 번 세지 않는다
                    at.TryGetValue((n, m), out float k);
                    at[(n, m)] = (1f + k) * (1f + u * L(a) + v * L(b) + w * L(c)) - 1f;
                }
        }
        return at.Count == 0 ? 1f : 1f + at.Values.Max();
    }

    static void Flags(MapDefinition map, Action<bool, string> check)
    {
        var plan = map.Plan;
        var scars = ScarRules.Of(plan, map.Layout, map.Id);
        var rules = CampRules.Of(plan, map.Layout, map.Id);
        var paint = new CampPaint(plan, rules, scars.Ground, map.Layout == MapLayout.Snow);
        int seen = 0, bad = 0;
        foreach (var s in rules.Sites)
            foreach (var p in s.Pieces)
            {
                if (p.Kind != CampThing.Flag || !p.Hug) continue;
                var pen = new Dots();
                foreach (int _ in paint.Draw(pen, GroundSurf.Dirt, s.X - 0.1f, s.Z - 0.1f, s.X + 0.1f, s.Z + 0.1f)) { }
                int front = 0, back = 0;
                foreach (var v in pen.V)
                {
                    float dx = v.x - p.X, dz = v.z - p.Z, x = dx * p.C - dz * p.S, z = dx * p.S + dz * p.C, n = v.nx * p.S + v.nz * p.C;
                    if (Math.Abs(x) > p.Hx + 0.5f || v.y < 0.7f || v.y > 1.7f || Math.Abs(n) < 0.999f) continue;
                    float off = z + 0.06f;
                    if (n > 0f && off > 0.0295f && off < 0.045f) front++; else if (n < 0f && off < -0.0295f && off > -0.045f) back++;
                }
                seen++;
                if (front < 4 || back < 4) bad++;
            }
        check(seen > 0 && bad == 0, $"{map.Id} 깃발의 표식이 앞뒤에 모두 있음 ({seen - bad}/{seen})");
    }
}
