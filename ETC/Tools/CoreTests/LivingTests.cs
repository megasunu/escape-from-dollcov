using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dollcov.Core.Enemies;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;

/// <summary>살아 있는 지도: 불과 연기, 나부끼는 천, 깜박이는 등, 작은 짐승의 셈과 그물.</summary>
static class LivingTests
{
    public static void Run(Action<bool, string> check)
    {
        var weathers = (Weather[])Enum.GetValues(typeof(Weather));
        // 불
        check(LivingRules.Burn(0f, Weather.Clear) > 0.2f && LivingRules.Burn(0f, Weather.Clear) < 0.5f && LivingRules.Burn(1f, Weather.Clear) == 1f, "불: 낮에는 낮게, 밤에는 활활");
        check(weathers.All(w => SoundSpots.FireLevel(0.6f, w) == LivingRules.Burn(0.6f, w)), "불: 보이는 불꽃과 들리는 소리가 같은 셈");
        check(weathers.All(w => LivingRules.Burn(0f, w) > 0f && LivingRules.Smoke(w) > 0f && LivingRules.Gust(w) > 0f), "불: 어느 날씨에도 불씨가 남고 연기가 남");
        check(LivingRules.Gust(Weather.Fog) < LivingRules.Gust(Weather.Clear) && LivingRules.Gust(Weather.Cloudy) > LivingRules.Gust(Weather.Clear) && LivingRules.Gust(Weather.Blizzard) > 1f, "바람: 안개에는 잔잔하고 눈보라에 거셈");
        foreach (PlumeKind k in Enum.GetValues(typeof(PlumeKind)))
            foreach (var s in LivingRules.Puffs(k))
            {
                bool veil = s.Kind == PuffKind.Smoke || s.Kind == PuffKind.Steam;
                check(s.Count > 0 && s.Count <= 12 && s.Life > 0f && s.Size > 0f && (!veil || s.A <= LivingRules.MostSmoke), "연기: 조각이 적고 옅음 " + k + " " + s.Kind);
            }

        // 적이 쬐는 불은 모두 켜진 불이고, 그 둘레에 소리도 난다
        foreach (var m in MapDatabase.All)
        {
            if (m.Plan == null) continue;
            var sound = new SoundSpots(m.Plan);
            var warm = LifeSpots.Of(m.Plan).Where(s => s.Act == LifeAct.Warm).ToList();
            check(warm.Count > 0 && warm.All(s => s.Lit && sound.Fires.Any(f => (f.X - s.X) * (f.X - s.X) + (f.Z - s.Z) * (f.Z - s.Z) < 3f)), m.Id + " 꺼진 모닥불에는 쬐러 가지 않음");
            int bad = m.Plan.Lamps.Count(p => LivingRules.Faulty(p.X, p.Z) > 0f);
            check(m.Plan.Lamps.Count < 30 || bad > 0 && bad * 5 < m.Plan.Lamps.Count, m.Id + $" 고장 난 등은 몇 개뿐 ({bad}/{m.Plan.Lamps.Count})");
        }
        // 지도를 지으며 더한 불은 다시 출격해도 쌓이지 않는다
        var plan = new MapPlan();
        plan.Items.Add(new PlanItem(PlanProp.Campfire, 50.2f, 50f));
        var spots = new SoundSpots(plan);
        for (int i = 0; i < 3; i++) spots.OtherFires(new List<PlanPoint> { new PlanPoint(1f, 1f), new PlanPoint(9f, 9f) });
        check(spots.Fires.Count == 3 && spots.Fire(1f, 2f, out _) == 1f, "불: 드럼통 불은 출격마다 바꿔 넣음");

        // 깜박임: 대부분은 켜져 있고, 멀쩡한 등은 늘 켜져 있다
        int off = 0, all = 0;
        for (float t = 0f; t < 600f; t += 0.02f) { all++; if (LivingRules.Flicker(t, 2.2f) < 1f) off++; if (LivingRules.Flicker(t, 0f) != 1f) off += 100000; }
        check(off > all / 200 && off < all / 4, $"깜박임: 이따금만 끊김 ({off * 100f / all:0.0}%)");

        // 짐승
        var looks = new HashSet<string>();
        foreach (var l in MapDatabase.All.Select(m => m.Layout).Distinct())
        {
            var day = Enumerable.Range(0, 100).Select(i => LivingRules.Ground(l, false, Weather.Clear, i * 0.01f)).ToList();
            check(day.All(k => k != Critter.None && k != Critter.Fish), l + " 맑은 낮에는 늘 작은 짐승이 있음");
            check(Enumerable.Range(0, 100).All(i => { var k = LivingRules.Ground(l, true, Weather.Clear, i * 0.01f); return !LivingRules.Flies(k) && !LivingRules.Hovers(k); }), l + " 밤에는 새와 나비가 없음");
            looks.Add(string.Join(",", day.GroupBy(k => k).OrderBy(g => g.Key).Select(g => g.Key + ":" + g.Count())));
        }
        check(looks.Count >= 6, "지도마다 나오는 짐승이 다름 (" + looks.Count + ")");
        foreach (Critter k in Enum.GetValues(typeof(Critter)))
        {
            if (k == Critter.None) continue;
            for (int v = 0; v < 3; v++)
                foreach (bool moving in new[] { false, true }) Sound(check, CritterShapes.Make(k, moving, v), "짐승 " + k, 700, 1.2f);
            check(LivingRules.Shy(k) > 1f && LivingRules.Flee(k) > 1f && LivingRules.Group(k).least <= LivingRules.Group(k).most, "짐승의 겁과 빠르기: " + k);
        }

        // 천
        var wind = new Vector3(SkyRules.WindX, 0f, SkyRules.WindZ);
        for (int v = 0; v < 4; v++)
        {
            Sound(check, ClothShapes.Laundry(v), "빨래", 400, 3f);
            foreach (var l in new[] { MapLayout.Resort, MapLayout.Downtown, MapLayout.Port }) Sound(check, ClothShapes.Flag(v, wind, l), "깃발 " + l, 400, 9f);
            Sound(check, ClothShapes.Valance(v, MapLayout.Downtown), "노점 술", 400, 4f);
            var tent = new StirMesh(); ClothShapes.Tent(tent, default, 30f, v); Sound(check, tent, "천막 자락", 200, 3f);
        }
        Sound(check, ClothShapes.Windsock(default, wind, 1f, 0f), "풍향 자루", 400, 3f);
        Sound(check, ClothShapes.Hem(0), "처마 자락", 900, 10f);
        var fan = new StirMesh(); fan.Fan(default, Vector3.UnitY, 0.4f, 0.16f, 4, Vector3.One * 0.5f, 9f, 0f, false); fan.Turbine(default, 0.4f, 0.66f, 14, Vector3.One * 0.5f, 2f, 0f);
        Sound(check, fan, "환풍기", 200, 1f);
    }

    /// <summary>그물이 멀쩡한지: 번호가 맞고, 수가 적고, 법선의 길이가 1 이고, 벗어난 점이 없다.</summary>
    static void Sound(Action<bool, string> check, StirMesh m, string name, int most, float reach)
    {
        int n = m.V.Count;
        bool even = m.N.Count == n && m.C.Count == n && m.Move.Count == n && m.Pivot.Count == n && m.Axis.Count == n;
        bool fine = m.T.Count > 0 && m.T.Count % 3 == 0 && m.T.All(t => t >= 0 && t < n) && m.N.All(q => Math.Abs(q.Length() - 1f) < 0.02f) && m.V.All(q => q.Length() < reach)
            && m.C.All(c => c.X >= 0f && c.Y >= 0f && c.Z >= 0f && c.X <= 1.5f);
        check(even && fine && m.Faces <= most, name + $" 그물이 멀쩡함 (면 {m.Faces})");
    }
}
