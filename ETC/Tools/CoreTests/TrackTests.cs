using System;
using Dollcov.Core.Progress;

/// <summary>지나간 자리: 걸음 사이 거리, 땅 가르기, 땅마다의 자국, 젖은 신발, 옅어지는 때, 풀이 일어나는 때, 먼지, 화질별 개수.</summary>
static class TrackTests
{
    public static void Run(Action<bool, string> check)
    {
        // 걸음 사이 거리
        float last = 0f;
        for (float v = 0.5f; v <= 7f; v += 0.25f)
        {
            float s = TrackRules.Stride(v, 0f);
            check(s >= last && s > 0.3f && s < 1.4f, $"발자국: 빠를수록 보폭이 넓고 알맞다 ({v}m/s 에 {s:0.00}m)");
            check(TrackRules.Stride(v, 1f) < s, "발자국: 웅크리면 보폭이 좁다 " + v);
            last = s;
        }
        check(TrackRules.Stride(-1f, 2f) > 0f, "발자국: 값이 벗어나도 보폭은 0 보다 크다");

        // 땅 가르기
        var plan = new MapPlan();
        plan.Roads.Add(new PlanRoad(0f, 0f, 10f, 10f));
        plan.Roads.Add(new PlanRoad(20f, 0f, 30f, 10f, false, true));
        plan.Roads.Add(new PlanRoad(28f, 0f, 40f, 10f));
        plan.Paved.Add(new PlanRoad(0f, 20f, 10f, 30f));
        plan.Waters.Add(new PlanRoad(20f, 20f, 30f, 30f));
        plan.Marks.Add(new PlanMark(MarkLook.Sand, 40f, 20f, 50f, 30f));
        plan.Bridges.Add(new PlanBridge(22f, 18f, 26f, 32f, false, false));
        void Is(float x, float z, MapLayout l, Weather w, TrackGround want, string what)
        {
            var got = TrackRules.GroundAt(plan, x, z, l, w);
            check(got == want, $"발자국 땅: {what} 은(는) {want} (나온 값 {got})");
        }
        const MapLayout wood = MapLayout.Woods;
        Is(5f, 5f, wood, Weather.Clear, TrackGround.Hard, "찻길");
        Is(5f, 25f, wood, Weather.Clear, TrackGround.Hard, "포장");
        Is(23f, 5f, wood, Weather.Clear, TrackGround.Soil, "마른 흙길");
        Is(29f, 5f, wood, Weather.Clear, TrackGround.Hard, "흙길과 찻길이 겹친 곳");
        Is(45f, 25f, wood, Weather.Clear, TrackGround.Sand, "모래판");
        Is(40.2f, 20.2f, wood, Weather.Clear, TrackGround.Grass, "둥근 모래판의 모서리");
        Is(-20f, -20f, wood, Weather.Clear, TrackGround.Grass, "풀밭");
        Is(-20f, -20f, MapLayout.Snow, Weather.Clear, TrackGround.Snow, "눈밭");
        Is(5f, 5f, MapLayout.Snow, Weather.Blizzard, TrackGround.Hard, "눈을 치운 찻길");
        Is(30.4f, 25f, wood, Weather.Clear, TrackGround.Water, "기슭");
        Is(24f, 25f, wood, Weather.Clear, TrackGround.Hard, "물 위의 다리");
        check(TrackRules.Pooled(plan, 30.4f, 25f) && TrackRules.Pooled(plan, 5f, 5f) && !TrackRules.Pooled(plan, -20f, -20f) && !TrackRules.Pooled(null, 0f, 0f), "물결은 기슭과 포장된 곳에서만");
        int mud = 0, splash = 0;
        for (int i = 0; i < 400; i++)
        {
            var g = TrackRules.GroundAt(plan, -100f + i * 1.7f % 40f, -60f - i * 0.13f, MapLayout.Marsh, Weather.Clear);
            if (g == TrackGround.Mud) mud++; else if (g == TrackGround.Water) splash++;
        }
        check(mud + splash == 400 && mud > splash && splash > 0, $"발자국 땅: 늪의 풀밭은 진흙이고 이따금 찰박인다 ({mud}, {splash})");
        check(TrackRules.GroundAt(null, 0f, 0f, MapLayout.Port, Weather.Clear) == TrackGround.Hard && TrackRules.GroundAt(null, 0f, 0f, MapLayout.Snow, Weather.Clear) == TrackGround.Snow, "설계도가 없는 지도");

        // 땅마다의 자국
        float Depth(TrackGround g, float wet = 0f) => TrackRules.MarkOn(g, wet).Depth;
        foreach (TrackGround g in Enum.GetValues(typeof(TrackGround)))
            foreach (float wet in new[] { 0f, 0.5f, 1f })
            {
                var m = TrackRules.MarkOn(g, wet);
                check(m.Depth >= 0f && m.Depth <= 1f && m.Depth > 0f == m.Life > 0f, "자국: 짙기와 시간이 알맞다 " + g + " " + wet);
            }
        check(Depth(TrackGround.Snow) > Depth(TrackGround.Mud) && Depth(TrackGround.Mud) > Depth(TrackGround.Soil) && Depth(TrackGround.Sand) > Depth(TrackGround.Soil), "자국: 눈, 진흙과 모래, 마른 흙 차례로 짙다");
        check(Depth(TrackGround.Grass, 1f) == 0f && Depth(TrackGround.Water, 1f) == 0f && Depth(TrackGround.Hard) == 0f, "자국: 풀과 물과 마른 바닥에는 남지 않는다");

        // 젖은 신발
        float w0 = TrackRules.WetAfterStep(0f, TrackGround.Water, false), before = 2f;
        int steps = 0;
        check(w0 == 1f, "물을 디디면 신발이 흠뻑 젖는다");
        while (Depth(TrackGround.Hard, w0) > 0f && steps < 100)
        {
            check(Depth(TrackGround.Hard, w0) < before, "젖은 발자국은 걸을수록 옅다");
            before = Depth(TrackGround.Hard, w0);
            w0 = TrackRules.WetAfterStep(w0, TrackGround.Hard, false);
            steps++;
        }
        check(steps >= 10 && steps <= TrackRules.WetSteps, "젖은 발자국이 이어지는 걸음 " + steps);
        check(TrackRules.WetAfterStep(0f, TrackGround.Hard, true) > 0.5f, "비를 맞고 걸으면 신발이 젖는다");

        // 옅어지는 때
        before = 1f;
        for (float t = 0f; t <= 1.2f; t += 0.05f)
        {
            float f = TrackRules.Fade(t * 40f, 40f);
            check(f <= before + 1e-6f && f >= 0f && (t > 0.5f || f == 1f) && (t < 1f || f == 0f), $"자국은 그대로 있다가 서서히 옅어진다 ({t:0.00}: {f:0.00})");
            before = f;
        }
        check(TrackRules.Fade(1f, 0f) == 0f && TrackRules.Fade(-1f, 5f) == 0f, "찍히지 않은 자국은 보이지 않는다");
        check(TrackRules.Pressed(0f) == 1f && TrackRules.Pressed(TrackRules.GrassHold) == 1f && TrackRules.Pressed(2f) < 1f && TrackRules.Pressed(2f) > 0f
              && TrackRules.Pressed(TrackRules.GrassRise) == 0f && TrackRules.Pressed(-1f) == 0f, "누운 풀은 잠깐 뒤 일어난다");

        // 먼지와 개수
        check(TrackRules.DustOf(TrackGround.Soil, Weather.Clear, 5f) > TrackRules.DustOf(TrackGround.Soil, Weather.Clear, 2.5f) && TrackRules.DustOf(TrackGround.Soil, Weather.Clear, 5f) <= 1f
              && TrackRules.DustOf(TrackGround.Soil, Weather.Clear, 1f) == 0f, "먼지는 달릴 때 많고 살금살금 걸으면 없다");
        check(TrackRules.DustOf(TrackGround.Soil, Weather.Rain, 5f) == 0f && TrackRules.DustOf(TrackGround.Mud, Weather.Clear, 5f) == 0f && TrackRules.DustOf(TrackGround.Hard, Weather.Clear, 5f) == 0f, "젖은 땅과 포장에서는 먼지가 없다");
        check(TrackRules.Capacity(0) < TrackRules.Capacity(1) && TrackRules.Capacity(1) < TrackRules.Capacity(2) && TrackRules.Capacity(2) <= 360, "화질이 낮으면 발자국이 적다");
    }
}
