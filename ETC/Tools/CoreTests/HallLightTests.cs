using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>큰 방의 밝음: 맑은 한낮의 바닥이 목표만큼 밝은지, 흐림과 밤, 벽 밑의 어둠, 볕 자국, 밤의 빛웅덩이, 면 수, 작은 집은 그대로인지.</summary>
static class HallLightTests
{
    sealed class NoPen : ILiningPen
    {
        public void Turn(float side) { }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex) { }
    }

    /// <summary>꼭 밝아져야 하는 곳.</summary>
    static readonly string[] s_Must = { "자연사 박물관", "시립 미술관", "전시장", "남쪽 백화점", "여객 청사", "1호 격납고", "대연회장" };

    /// <summary>그 자리의 바닥이 얹은 빛을 모두 곱해 몇 배가 되는지.</summary>
    static float At(LightSheet s, float x, float z)
    {
        float k = 1f;
        for (int i = 0; i < s.Faces.Count; i += 3)
        {
            var (a, b, c) = (s.Points[s.Faces[i]], s.Points[s.Faces[i + 1]], s.Points[s.Faces[i + 2]]);
            if (a.y > InnerLight.FloorY + 0.001f || b.y > InnerLight.FloorY + 0.001f || c.y > InnerLight.FloorY + 0.001f) continue;
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Math.Abs(d) < 1e-7f) continue;
            float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, w = 1f - u - v;
            if (u < 1e-3f || v < 1e-3f || w < 1e-3f) continue;   // 두 면이 나눠 쓰는 변을 두 번 세지 않는다
            float L((float x, float y, float z, float r, float g, float b) p) => p.r * 0.3f + p.g * 0.59f + p.b * 0.11f;
            k *= 1f + u * L(a) + v * L(b) + w * L(c);
        }
        return k;
    }

    public static void Run(Action<bool, string> check)
    {
        var found = new HashSet<string>();
        foreach (var map in MapDatabase.All.Where(m => m.Plan != null))
        {
            var plan = map.Plan;
            string seal = MapPlan.Seal(plan.Save());
            var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
            int small = 0;
            foreach (var b in plan.Buildings)
            {
                var rooms = ground.RoomsOf(b);
                bool big = rooms.Any(r => r.Area >= InnerLight.HallLeast);
                if (!big && (b.X1 - b.X0) * (b.Z1 - b.Z0) < InnerLight.HallLeast) { small++; continue; }   // 방이 집보다 넓을 수 없다
                var inner = new InnerWalls(plan, b, ground, InnerWallTests.Look(b.Look), plan.LayoutAt((b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout));
                if (inner.Pieces.Count == 0) continue;
                var paint = new InnerWallPaint(inner);
                foreach (var p in inner.Pieces) paint.Draw(p, new NoPen());
                var mid = new List<(float, float, float)>();
                foreach (var r in rooms.Where(r => r.Area >= InnerLight.HallLeast)) { var q = r.Parts.OrderByDescending(a => (a.X1 - a.X0) * (a.Z1 - a.Z0)).First(); mid.Add(((q.X0 + q.X1) * 0.5f, 3f, (q.Z0 + q.Z1) * 0.5f)); }
                InnerLight Made(List<(float, float, float)> lamps) => new InnerLight(plan, inner, paint, rooms, new InnerLightSite { Skylights = FacadeTests.StripWindows(b.Look) || b.Look == PlanLook.Hospital, Rooms = lamps });
                var light = Made(mid);
                string id = map.Id + " " + b.Name;
                if (!big) { check(light.Wide.Count == 0, id + " 은 큰 방이 없는데 밝아짐"); small++; continue; }
                check(light.Wide.Count > 0, id + " 의 큰 방이 밝아지지 않음");
                LightSheet Now(float hour, Weather w, float lamps) { var s = new LightSheet(); light.Draw(new HideoutSky(hour, w), lamps, s); return s; }
                LightSheet noon = Now(12f, Weather.Clear, 0f), grey = Now(12f, Weather.Cloudy, 0f), rain = Now(12f, Weather.Rain, 0f), night = Now(0f, Weather.Clear, 0f), lit = Now(0f, Weather.Clear, 1f);
                found.Add(b.Name);
                foreach (var h in light.Wide)
                {
                    float sum = 0f, dull = 0f, wet = 0f, dark = 0f, most = 0f, edge = 0f, core = 0f; int n = 0, edges = 0, cores = 0, pool = 0;
                    float step = Math.Max(0.5f, (float)Math.Sqrt(h.Room.Area / 250f));
                    foreach (var q in h.Room.Parts)
                        for (float x = q.X0 + step * 0.5f; x < q.X1; x += step) for (float z = q.Z0 + step * 0.5f; z < q.Z1; z += step)
                        {
                            if (b.Walls.Any(w => Math.Abs((w.AlongX ? z : x) - w.Line) < 0.2f)) continue;
                            float k = At(noon, x, z), night0 = At(night, x, z);
                            n++; sum += k; dull += At(grey, x, z); wet += At(rain, x, z); dark += night0; most = Math.Max(most, k);
                            if (At(lit, x, z) > night0 + 0.02f) pool++;
                            float wall = b.Walls.Min(w => (w.AlongX ? x > w.From && x < w.To : z > w.From && z < w.To) ? Math.Abs((w.AlongX ? z : x) - w.Line) : 99f);
                            if (wall < 0.8f) { edge += k; edges++; } else if (wall > 3.5f) { core += k; cores++; }
                        }
                    sum = sum / n - 1f; dull = dull / n - 1f; wet = wet / n - 1f; dark = dark / n - 1f;
                    // 그 방의 넓은 밝음만의 몫 (창과 깨진 칸의 빛은 전부터 있었다)
                    var t = InnerLight.HallTint(new HideoutSky(12f, Weather.Clear));
                    float more = h.Mean * (t.R * 0.3f + t.G * 0.59f + t.B * 0.11f);
                    check(more >= 0.3f && more <= 0.45f && sum > 0.28f && sum < 0.6f, $"{id} 한낮의 바닥이 더 밝아진 정도 {more:0.00}, 모두 {sum:0.00}");
                    // 넓은 밝음과 창가의 밝음과 볕 자국이 겹쳐도 눌러 둔다
                    check(most <= 2.3f, $"{id} 의 가장 밝은 바닥 {most:0.00}");
                    check(dull < sum * 0.75f && wet < dull && dull > 0.1f, $"{id} 흐린 날은 약하게 {dull:0.00}, 비 {wet:0.00}");
                    check(dark < 0.05f, $"{id} 밤에는 없음 {dark:0.00}");
                    check(edges == 0 || cores == 0 || edge / edges < core / cores - 0.08f, $"{id} 벽 밑이 가운데보다 어두움 {edge / Math.Max(1, edges):0.00} {core / Math.Max(1, cores):0.00}");
                    check(pool * step * step > 14f, $"{id} 밤의 빛웅덩이 넓이 {pool * step * step:0}");
                    Console.WriteLine($"큰 방 {id} {h.Room.Area:0}m²: 넓은 밝음 {more:0.00}, 모두 {sum:0.00} (가장 {most:0.00}), 흐림 {dull:0.00}, 비 {wet:0.00}, 밤 {dark:0.00}, 빛웅덩이 {pool * step * step:0}m²");
                }
                int faces = light.HallFaces(new HideoutSky(12f, Weather.Clear));
                check(faces <= 600, $"{id} 큰 방에 더한 면 {faces}");
                Console.WriteLine($"큰 방 {id}: 더한 면 {faces}");
            }
            check(MapPlan.Seal(plan.Save()) == seal, map.Id + " 큰 방의 빛이 설계도를 바꾸지 않음 (지문)");
            Console.WriteLine($"큰 방이 없는 집 {map.Id}: {small}");
        }
        foreach (var n in s_Must) check(found.Contains(n), n + " 이 밝아지는 큰 방에 들지 않음");
    }
}
