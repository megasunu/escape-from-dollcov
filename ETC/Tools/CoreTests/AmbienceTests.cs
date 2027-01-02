using System;
using System.Collections.Generic;
using Dollcov.Core.Progress;

/// <summary>환경음 고르기, 물가와 모닥불의 소리, 발밑 소리 규칙 검사.</summary>
static class AmbienceTests
{
    public static void Run(Action<bool, string> check)
    {
        // 지도마다 다른 바탕
        var seen = new HashSet<string>();
        foreach (MapLayout l in Enum.GetValues(typeof(MapLayout)))
        {
            check(seen.Add(Key(AmbienceRules.Raid(l, false, Weather.Clear))), $"환경음: {l} 의 소리가 다른 지도와 다름");
            bool snow = l == MapLayout.Snow;
            check(snow || Key(AmbienceRules.Raid(l, false, Weather.Clear)) != Key(AmbienceRules.Raid(l, true, Weather.Clear)), $"환경음: {l} 의 낮과 밤이 다름");
            foreach (bool night in new[] { false, true })
                foreach (Weather w in Enum.GetValues(typeof(Weather)))
                {
                    var m = AmbienceRules.Raid(l, night, w);
                    bool quieter = true;
                    foreach (var b in m.Beds) quieter &= b.Name == "roofrain" ? b.Open == 0f && b.Covered > 0f : b.Covered < b.Open * 0.5f && b.Covered > 0f;
                    check(quieter, $"환경음: {l} {w} 의 바깥 소리는 실내에서 절반보다 작음");
                    if (w == Weather.Rain) check(Has(m, "rain") && Has(m, "roofrain") && !Has(m, "crickets") && !Calls(m, "bird") && !Calls(m, "owl"), $"환경음: {l} 비 오는 날에는 빗소리가 나고 새와 풀벌레는 쉼");
                    if (w == Weather.Blizzard) check(Has(m, "blizzard") && !Calls(m, "crow"), $"환경음: {l} 눈보라가 휘몰아침");
                    if (night && !snow && w == Weather.Clear) check(Has(m, "crickets") && !Calls(m, "bird"), $"환경음: {l} 밤에는 풀벌레가 울고 낮의 새는 쉼");
                }
        }
        check(Has(AmbienceRules.Raid(MapLayout.Port, false, Weather.Clear), "waves") && Has(AmbienceRules.Raid(MapLayout.Woods, false, Weather.Clear), "forest")
            && Has(AmbienceRules.Raid(MapLayout.Marsh, false, Weather.Clear), "marsh") && Has(AmbienceRules.Raid(MapLayout.Downtown, false, Weather.Clear), "hollow")
            && Has(AmbienceRules.Raid(MapLayout.Factory, false, Weather.Clear), "machine") && Calls(AmbienceRules.Raid(MapLayout.Factory, false, Weather.Clear), "creak"), "환경음: 부두의 파도, 숲, 습지, 도심의 울림, 공장의 기계와 삐걱임");
        check(Key(AmbienceRules.Hideout(Floor.Ground, false)) != Key(AmbienceRules.Hideout(Floor.Basement, false))
            && Key(AmbienceRules.Hideout(Floor.Roof, false)) != Key(AmbienceRules.Hideout(Floor.Roof, true)), "환경음: 은신처는 층마다, 옥상은 낮밤마다 다름");

        // 물가와 모닥불
        var plan = new MapPlan();
        plan.Waters.Add(new PlanRoad(0f, 0f, 20f, 20f));
        plan.Waters.Add(new PlanRoad(100f, 0f, 101.2f, 1.2f));
        plan.Items.Add(new PlanItem(PlanProp.Campfire, 50.2f, 50f));
        plan.Items.Add(new PlanItem(PlanProp.Campfire, 80f, 80f));
        var s = new SoundSpots(plan);
        check(s.Fires.Count == 1 && SoundSpots.FireLit(50.2f, 50f) && !SoundSpots.FireLit(80f, 80f), "환경음: 꺼진 모닥불은 소리가 없음");
        float edge = s.Water(21f, 10f, out var at), away = s.Water(30f, 10f, out _);
        check(edge > away && away > 0f && s.Water(45f, 10f, out _) == 0f && at.X == 20f && at.Z == 10f, "환경음: 물소리는 기슭에서 나고 멀수록 작음");
        check(s.Water(103f, 0.6f, out _) < edge && s.Water(107f, 0.6f, out _) == 0f, "환경음: 작은 분수는 작고 가까이에서만 들림");
        check(s.Fire(51f, 50f, out var fire) == 1f && fire.X == 50.2f && s.Fire(58f, 50f, out _) < 0.5f && s.Fire(66f, 50f, out _) == 0f, "환경음: 모닥불은 곁에서 크고 멀면 안 들림");
        check(SoundSpots.FireLevel(0f, Weather.Clear) == LivingRules.Embers && SoundSpots.FireLevel(1f, Weather.Clear) == 1f && SoundSpots.FireLevel(1f, Weather.Rain) < 1f, "환경음: 모닥불은 낮에 불씨만 남고 어두워지면 타며 비가 오면 작아짐");
        check(new SoundSpots(null).Water(0f, 0f, out _) == 0f && new SoundSpots(null).Fire(0f, 0f, out _) == 0f, "환경음: 설계도가 없어도 됨");

        // 발밑
        var p = new MapPlan();
        p.Bridges.Add(new PlanBridge(0f, 0f, 10f, 3f, true, false));
        p.Bridges.Add(new PlanBridge(0f, 10f, 10f, 13f, true, true));
        p.Rails.Add(new PlanRoad(0f, 20f, 100f, 24f));
        p.Waters.Add(new PlanRoad(0f, 30f, 20f, 40f));
        p.Ice.Add(new PlanRoad(0f, 50f, 20f, 60f));
        p.Roads.Add(new PlanRoad(0f, 70f, 100f, 80f));
        p.Buildings.Add(new PlanBuilding("집", default, 200f, 0f, 230f, 30f, 3f));
        StepOn On(float x, float z, MapLayout l = MapLayout.Factory, Weather w = Weather.Clear) => StepRules.At(p, x, z, l, w);
        check(On(5f, 1f) == StepOn.Wood && On(5f, 11f) == StepOn.Stone, "발소리: 나무다리와 돌다리");
        check(On(5f, 22.75f) == StepOn.Metal && On(5f, 21.25f) == StepOn.Metal && On(5f, 22f) == StepOn.Floor, "발소리: 철로에서는 레일을 밟을 때만 쇳소리");
        check(On(5f, 29.5f) == StepOn.Water && On(5f, 28f) == StepOn.Floor && On(5f, 55f) == StepOn.Stone, "발소리: 기슭은 찰박이고 얼음은 단단함");
        int Wet(float x0, float z0, float x1, float z1, MapLayout l, Weather w) { int n = 0; for (float x = x0 + 0.4f; x < x1; x += 1.6f) for (float z = z0 + 0.4f; z < z1; z += 1.6f) if (On(x, z, l, w) == StepOn.Water) n++; return n; }
        check(Wet(0, 70, 100, 80, MapLayout.Factory, Weather.Clear) == 0 && Wet(0, 70, 100, 80, MapLayout.Factory, Weather.Rain) is int r && r > 60 && r < 200, "발소리: 비 오는 길은 군데군데 찰박임");
        check(Wet(200, 0, 230, 30, MapLayout.Marsh, Weather.Rain) == 0, "발소리: 건물 안은 젖지 않음");
        int dry = Wet(0, 100, 100, 200, MapLayout.Marsh, Weather.Clear), wet = Wet(0, 100, 100, 200, MapLayout.Marsh, Weather.Rain);
        check(dry > 0 && wet > dry && Wet(0, 100, 100, 200, MapLayout.Woods, Weather.Clear) == 0, "발소리: 습지는 맑아도 질척이고 비가 오면 더함");
        check(StepRules.At(null, 0f, 0f, MapLayout.Factory, Weather.Rain) == StepOn.Floor, "발소리: 설계도가 없으면 깔린 바닥을 따름");

        // 실제 지도: 소리 나는 자리가 있고, 묻는 데 오래 걸리지 않는다
        foreach (var map in MapDatabase.All)
        {
            if (map.Plan == null) continue;
            var spots = new SoundSpots(map.Plan);
            check(spots.Fires.Count > 0 && spots.HasWater, $"환경음: {map.Name} 에 모닥불과 물가가 있음");
            var kinds = new HashSet<StepOn>();
            foreach (var b in map.Plan.Bridges) kinds.Add(StepRules.At(map.Plan, (b.X0 + b.X1) * 0.5f, (b.Z0 + b.Z1) * 0.5f, map.Layout, Weather.Clear));
            check(!kinds.Contains(StepOn.Water) && !kinds.Contains(StepOn.Floor), $"발소리: {map.Name} 의 다리 위는 나무나 돌");
        }
    }

    static string Key(AmbienceMix m)
    {
        var s = new System.Text.StringBuilder();
        foreach (var b in m.Beds) s.Append(b.Name).Append(b.Open.ToString("0.00")).Append(' ');
        foreach (var e in m.Events) s.Append(e.Name).Append(' ');
        return s.ToString();
    }

    static bool Has(AmbienceMix m, string bed) => m.Beds.Exists(b => b.Name == bed);
    static bool Calls(AmbienceMix m, string ev) => m.Events.Exists(e => e.Name == ev);
}
