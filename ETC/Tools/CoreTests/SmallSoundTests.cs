using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dollcov.Core.Progress;

/// <summary>가까이 가면 들리는 작은 소리(79번): 거리, 바람과 밤과 비의 조건, 한꺼번에 셋, 지도마다의 자리, 지문. 크기는 효과음 검사가 잰다.</summary>
static class SmallSoundTests
{
    static OverheadLine Line(OverheadKind k, float x0, float z0, float x1, float z1) => new OverheadLine { Kind = k, A = new Vector3(x0, 5f, z0), B = new Vector3(x1, 5f, z1) };

    public static void Run(Action<bool, string> check)
    {
        int kinds = Enum.GetValues(typeof(SmallSound)).Length;
        check(SmallSounds.Loud.Length == kinds && SmallSounds.Names.Length == kinds && SmallSounds.Variants.Length == kinds, "작은 소리: 갈래마다 크기와 이름이 있음");
        check(SmallSounds.Fall(0f) == 1f && SmallSounds.Fall(4f) > SmallSounds.Fall(8f) && SmallSounds.Fall(8f) > 0f && SmallSounds.Fall(SmallSounds.Reach) == 0f && SmallSounds.Reach <= 12f, "작은 소리: 다가갈수록 크고 12m 밖에서는 들리지 않음");

        // 바람, 밤, 비
        float Wind(Weather w, SmallSound k) => SmallSounds.Level(k, LivingRules.Gust(w), 1f);
        foreach (var k in new[] { SmallSound.Wire, SmallSound.Cloth, SmallSound.Lantern })
            check(Wind(Weather.Fog, k) < Wind(Weather.Clear, k) && Wind(Weather.Clear, k) < Wind(Weather.Cloudy, k) && Wind(Weather.Cloudy, k) < Wind(Weather.Blizzard, k) && SmallSounds.Level(k, 0f, 1f) == 0f && SmallSounds.Level(k, 9f, 1f) <= 1f, $"작은 소리: {k} 는 바람이 셀수록 크고 바람이 없으면 그침");
        check(SmallSounds.Level(SmallSound.Buzz, 1f, 0f) == 0f && SmallSounds.Level(SmallSound.Buzz, 0f, 1f) == 1f, "작은 소리: 등과 간판은 밤에만 지직거림");
        check(SmallSounds.Gap(SmallSound.Drip, 0.5f, Weather.Rain).max < SmallSounds.Gap(SmallSound.Drip, 0.5f, Weather.Clear).min, "작은 소리: 비 오는 날 물방울이 잦음");
        check(SmallSounds.Gap(SmallSound.Cloth, 1.3f, Weather.Blizzard).max < SmallSounds.Gap(SmallSound.Cloth, 0.2f, Weather.Fog).max, "작은 소리: 바람이 셀수록 천이 자주 펄럭임");
        int off = 0, loud = 0, calm = 0; bool match = true;
        for (float t = 0f; t < 60f; t += 0.01f)
        {
            float c = SmallSounds.Crackle(t, 2.2f);
            if (c == 0f) off++; else if (c == 1f) loud++; else calm++;
            match &= c == 0f == LivingRules.Flicker(t, 2.2f) < 1f;
        }
        check(match && off > 0 && loud > 0 && calm > loud, "작은 소리: 불이 꺼진 순간에는 그치고 툭툭 끊기는 동안 커짐");

        // 고르기
        var plan = new MapPlan();
        var house = new PlanBuilding("집", default, 20f, 0f, 30f, 10f, 3f);
        plan.Buildings.Add(house);
        var s = new SmallSounds(plan);
        var into = new SmallSounds.Heard[SmallSounds.Most];
        for (int i = 0; i < 6; i++) s.Line(Line(OverheadKind.Laundry, -5f, i * 1.5f, 5f, i * 1.5f));
        s.Line(Line(OverheadKind.Pipe, -5f, 0f, 5f, 0f)); s.Line(Line(OverheadKind.Moss, -5f, 0f, 5f, 0f));
        check(s.All.Count == 6, "작은 소리: 관과 이끼는 소리가 없음");
        int n = s.Hear(0f, 0f, 1f, 0f, into);
        check(n == 3 && into.Select(h => h.Index).SequenceEqual(new[] { 0, 1, 2 }) && into[0].Volume >= into[1].Volume, "작은 소리: 한꺼번에 나는 것은 가까운 셋까지");
        check(s.Hear(4f, 7.5f, 1f, 0f, into) == 3 && into[0].Index == 5 && into[0].Far < 0.01f, "작은 소리: 줄에서는 가장 가까운 자리에서 남");
        check(s.Hear(0f, -12f, 1f, 0f, into) == 0 && s.Hear(17f, 0f, 1f, 0f, into) == 0 && s.Hear(0f, 0f, 0f, 0f, into) == 0, "작은 소리: 12m 밖과 바람 없는 때에는 아무것도 안 남");
        var t2 = new SmallSounds(plan);
        t2.Line(Line(OverheadKind.Wire, 18f, 5f, 18f, 5f));
        t2.Hear(16f, 5f, 1f, 0f, into); float outside = into[0].Volume;
        t2.Hear(20.5f, 5f, 1f, 0f, into);
        check(into[0].Volume < outside * 0.4f, "작은 소리: 벽 너머에서는 작아짐");
        t2.Sign(new Vector4(18f, 3f, 5f, 1.2f));
        check(t2.Hear(18f, 5f, 0f, 0f, into) == 0 && t2.Hear(18f, 5f, 0f, 1f, into) == 1 && t2.All[into[0].Index].Kind == SmallSound.Buzz, "작은 소리: 간판은 낮에 조용하고 밤에 남");

        // 지도
        var maps = MapDatabase.All.Where(m => m.Plan != null).ToList();
        var said = new string[maps.Count]; var bad = new List<string>[maps.Count]; var all = new int[maps.Count, 5];
        Parallel.For(0, maps.Count, i => said[i] = Walk(maps[i], bad[i] = new List<string>(), all, i));
        for (int i = 0; i < maps.Count; i++)
        {
            Console.WriteLine(said[i]);
            check(bad[i].Count == 0, $"{maps[i].Id} 작은 소리 잘못 {bad[i].Count}: {string.Join(" / ", bad[i].Take(5))}");
            check(all[i, 0] + all[i, 1] + all[i, 2] + all[i, 3] + all[i, 4] > 0, maps[i].Id + " 에 작은 소리가 있음");
        }
        for (int k = 0; k < kinds; k++) check(Enumerable.Range(0, maps.Count).Sum(i => all[i, k]) > 0, $"작은 소리: {(SmallSound)k} 가 나는 지도가 있음");
    }

    static string Walk(MapDefinition map, List<string> bad, int[,] all, int row)
    {
        var plan = map.Plan;
        string seal = MapPlan.Seal(plan.Save());
        var s = new SmallSounds(plan);
        var lines = OverheadTests.Lay(map, out var walls).Lines;
        foreach (var l in lines) s.Line(l);
        var glow = new NightGlow(plan, Weather.Clear, false);
        int lit = 0;
        foreach (var (wall, mid, side, f, marks) in walls)
            if (f.Place == MapLayout.Downtown)
                foreach (var k in marks) { int had = glow.Letters; glow.Sign(wall, mid, side, k, 0f); if (glow.Letters > had) lit++; }
        if (glow.Neon.Count != lit) bad.Add($"불이 남은 간판 {lit}, 소리 {glow.Neon.Count}");
        foreach (var n in glow.Neon) { s.Sign(n); if (LivingRules.Failing(0f, n.W) != (Math.Sin(n.W * 5.1) >= 0.35)) bad.Add("간판의 씨앗"); }
        if (map.Layout != MapLayout.Snow)
        {
            var ground = new GroundPaint(plan, map.Layout, GroundTests.Look(map.Layout));
            foreach (var b in plan.Buildings)
            {
                if (!FacadeTests.StripWindows(b.Look) && b.Look != PlanLook.Hospital || (b.X1 - b.X0) * (b.Z1 - b.Z0) < InnerLight.HallLeast) continue;
                int had = s.All.Count;
                var rooms = ground.RoomsOf(b);
                s.Hall(b, rooms);
                int got = s.All.Count;
                s.Hall(b, rooms);
                if (s.All.Count != got) bad.Add(b.Name + " 의 물방울이 두 번 들어감");
                for (int i = had; i < got; i++)
                {
                    var p = s.All[i].A;
                    if (s.All[i].House != b || !rooms.Any(r => r.Area >= InnerLight.HallLeast && r.Holds(p.X, p.Z, 0f))) bad.Add($"{b.Name} 의 물방울이 큰 방 밖 ({p.X:0},{p.Z:0})");
                }
            }
        }
        var into = new SmallSounds.Heard[SmallSounds.Most];
        int most = 0;
        foreach (var q in s.All)
        {
            all[row, (int)q.Kind]++;
            var mid = (q.A + q.B) * 0.5f;
            int n = s.Hear(mid.X, mid.Z, 1.3f, 1f, into);
            most = Math.Max(most, n);
            if (n == 0) bad.Add($"{q.Kind} 곁인데 아무 소리도 안 남 ({mid.X:0},{mid.Z:0})");
            for (int i = 0; i < n; i++) if (into[i].Far >= SmallSounds.Reach || into[i].Volume > SmallSounds.Loud.Max() || i > 0 && into[i].Far < into[i - 1].Far) bad.Add("거리나 크기나 차례");
        }
        if (MapPlan.Seal(plan.Save()) != seal) bad.Add("지문이 바뀜");
        return $"작은 소리 {map.Id}: 전선 {all[row, 0]}, 천 {all[row, 1]}, 간판 {all[row, 2]}, 등잔 {all[row, 3]}, 물방울 {all[row, 4]}, 한꺼번에 {most}";
    }
}
