using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>62번에서 고친 것: 해 질 녘과 새벽에 건물 안의 빛이 뚝 끊기지 않는지, 모래 자루 담이 모래로 튀는지.</summary>
static class ScarLightBugTests
{
    sealed class NoPen : ILiningPen
    {
        public void Turn(float side) { }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex) { }
    }

    public static void Run(Action<bool, string> check)
    {
        check(Enum.GetValues(typeof(YardLook)).Cast<YardLook>().All(k => YardWallForms.Soft(k) == (k == YardLook.Bags)), "모래 자루 담만 무르다");
        check(ImpactRules.OfProp(PlanProp.GardenWall, 0f, 0.7f, 0f, false, ImpactStuff.Dirt) == ImpactStuff.Sand, "모래 자루 담은 모래가 튄다");
        foreach (var k in new[] { ImpactStuff.Stone, ImpactStuff.Metal, ImpactStuff.Wood })
            check(ImpactRules.OfProp(PlanProp.GardenWall, 0f, 0.7f, 0f, false, k) == k, "다른 담은 제 겉면이 튄다 " + k);

        // 게임이 그물을 고쳐 짜는 간격(0.02시간)마다, 가로등이 있는 집과 없는 집의 빛을 모두 더해 견준다.
        // 둘의 차이가 한 번에 크게 바뀌면 등이 켜지는 순간 볕이 꺼진 것이다. (볕이 벽에 걸려 생기는 변화는 둘이 같아 지워진다)
        var map = MapDatabase.All.First(m => m.Plan != null && m.Layout == MapLayout.Residential);
        var plan = map.Plan;
        var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
        float worst = 0f, dusk = 0f; string where = ""; int lit = 0, gaps = 0;
        var sheet = new LightSheet();
        float Sum(InnerLight light, float hour)
        {
            var sky = new HideoutSky(hour, Weather.Clear);
            light.Draw(sky, Math.Max(0f, Math.Min(1f, (sky.Dark - 0.25f) / 0.6f)), sheet);
            float sum = 0f;
            for (int i = 0; i < sheet.Faces.Count; i += 3)
            {
                var (p, q, r) = (sheet.Points[sheet.Faces[i]], sheet.Points[sheet.Faces[i + 1]], sheet.Points[sheet.Faces[i + 2]]);
                float ux = q.x - p.x, uy = q.y - p.y, uz = q.z - p.z, vx = r.x - p.x, vy = r.y - p.y, vz = r.z - p.z;
                float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                sum += MathF.Sqrt(nx * nx + ny * ny + nz * nz) * Math.Max(0f, p.r + q.r + r.r) / 6f;
            }
            lit++;
            return sum;
        }
        foreach (var b in plan.Buildings.Take(40))
        {
            var inner = new InnerWalls(plan, b, ground, InnerWallTests.Look(b.Look), map.Layout, null);
            if (inner.Pieces.Count == 0) continue;
            var paint = new InnerWallPaint(inner);
            foreach (var p in inner.Pieces) paint.Draw(p, new NoPen());
            float cx = (b.X0 + b.X1) * 0.5f, cz = (b.Z0 + b.Z1) * 0.5f;
            // 네 쪽 창마다 가로등이 비추게 한다
            var street = new List<(float, float, float)> { (b.X0 - 5f, 6.25f, cz), (b.X1 + 5f, 6.25f, cz), (cx, 6.25f, b.Z0 - 5f), (cx, 6.25f, b.Z1 + 5f) };
            InnerLight Made(List<(float, float, float)> l) => new InnerLight(plan, inner, paint, ground.RoomsOf(b), new InnerLightSite { Street = l, Rooms = new List<(float, float, float)>() });
            InnerLight near = Made(street), far = Made(new List<(float, float, float)>());
            float most = Math.Max(0.5f, Sum(far, 17.5f));
            foreach (var (from, to) in new[] { (5.3f, 6.1f), (18.9f, 19.7f) })
            {
                float last = 0f;
                for (float h = from; h < to; h += 0.02f)
                {
                    float gap = Sum(near, h) - Sum(far, h);
                    if (h > from && Math.Abs(gap - last) / most > worst) { worst = Math.Abs(gap - last) / most; where = $"{b.Name} {h:0.00}시"; }
                    last = gap;
                }
            }
            // 지붕 틈 밑의 하늘빛도 해가 지는 순간(19.5시) 뚝 꺼지지 않는다
            if (far.Gaps > 0) { gaps++; dusk = Math.Max(dusk, Math.Abs(Sum(far, DayClock.SunSet - 0.005f) - Sum(far, DayClock.SunSet + 0.005f))); }
        }
        Console.WriteLine($"안의 빛이 한 번에 바뀌는 정도: 등이 켜질 때 {worst:0.000} ({where}), 해가 질 때 {dusk:0.000} (틈 있는 집 {gaps}), {lit}번");
        // 아주 옅은 빛은 아예 그리지 않으므로 조금은 바뀐다. 고치기 전에는 0.58 과 0.13 이었다
        check(lit > 1000 && worst < 0.15f, $"가로등이 켜질 때 창으로 든 볕이 뚝 끊기지 않는다 {worst:0.000} {where}");
        check(gaps > 0 && dusk < 0.06f, $"해가 질 때 지붕 틈 밑의 빛이 뚝 꺼지지 않는다 {dusk:0.000}");
    }
}
