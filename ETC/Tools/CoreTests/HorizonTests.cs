using System;
using System.Collections.Generic;
using Dollcov.Core.Progress;

/// <summary>먼 풍경: 그물의 크기와 차례, 한 바퀴 빈틈없이 도는지, 지도마다 다른지, 바다가 트였는지, 날씨와 시각과 시점에 따라 숨는지.</summary>
static class HorizonTests
{
    public static void Run(Action<bool, string> check)
    {
        var maps = new[] { MapLayout.Factory, MapLayout.Residential, MapLayout.Woods, MapLayout.Resort, MapLayout.Downtown, MapLayout.Snow, MapLayout.Marsh };
        var seen = new HashSet<string>();
        foreach (var m in maps)
        {
            string id = " (" + m + ")";
            bool sea = m == MapLayout.Factory;
            var s = HorizonShapes.Build(m, sea);
            var again = HorizonShapes.Build(m, sea);
            check(s.Points.Count <= HorizonShapes.MaxVertices, "먼 풍경: 점이 " + HorizonShapes.MaxVertices + "개를 넘지 않는다" + id + " " + s.Points.Count);
            bool same = s.Points.Count == again.Points.Count, fine = true, range = true;
            for (int i = 0; i < s.Points.Count; i++)
            {
                var p = s.Points[i];
                if (same) same = p.Equals(again.Points[i]);
                float len = p.X * p.X + p.Y * p.Y + p.Z * p.Z;
                fine &= p.Ink >= 0f && p.Ink <= 1f && !float.IsNaN(len) && p.Layer >= 0 && p.Layer <= HorizonShapes.LFront;
                if (p.Kind != HorizonShapes.Orb) fine &= Math.Abs(len - 1f) < 1e-3f && p.Y >= -1e-6f;
            }
            check(same, "먼 풍경: 같은 지도는 늘 같다" + id);
            check(fine, "먼 풍경: 점이 모두 지평선 위의 길이 1 인 쪽이다" + id);
            // 가까운 겹부터 하늘까지 차례로: 거꾸로면 가려질 하늘을 먼저 칠한다
            int last = int.MaxValue; bool order = true; var layers = new HashSet<int>();
            foreach (int t in s.Tris)
            {
                if (t < 0 || t >= s.Points.Count) { range = false; break; }
                int l = s.Points[t].Rank;
                if (l == HorizonShapes.LOrb) l = HorizonShapes.LStar;   // 달과 별은 저희끼리 차례를 가리지 않는다
                order &= l <= last && l < 20; last = l; layers.Add(s.Points[t].Layer);
            }
            check(range && s.Tris.Count % 3 == 0, "먼 풍경: 조각이 모두 있는 점을 잇는다" + id);
            check(order && layers.Contains(0), "먼 풍경: 가까운 겹부터 그리고 하늘이 맨 끝이다" + id);
            check(layers.Contains(HorizonShapes.LFar) && layers.Contains(HorizonShapes.LMid), "먼 풍경: 두 겹이 넘는다" + id);

            // 방위마다 실루엣의 높이: 뭍은 빈 데가 없고, 바다 쪽은 낮게 트인다
            var top = new float[72];
            foreach (var p in s.Points)
                if (p.Kind == HorizonShapes.Land)
                {
                    int k = (int)((Math.Atan2(p.X, p.Z) / Math.PI * 180 + 360) % 360 / 5) % 72;
                    top[k] = Math.Max(top[k], (float)(Math.Asin(p.Y) / Math.PI * 180));
                }
            bool full = true, open = true;
            for (int k = 0; k < 72; k++)
            {
                float az = k * 5f + 2.5f, south = Math.Abs(az - 180f);
                if (!sea || south > 95f) full &= top[k] > 2f && top[k] < 25f;
                if (sea && south < 65f) open &= top[k] < 2.5f;
            }
            check(full, "먼 풍경: 뭍이 있는 쪽은 한 바퀴 빈 데가 없다" + id);
            check(open, "먼 풍경: 바다 쪽은 수평선이 트여 있다" + id);
            seen.Add(string.Join(",", Array.ConvertAll(top, x => ((int)(x * 2)).ToString())));
        }
        check(seen.Count == maps.Length, "먼 풍경: 지도마다 실루엣이 다르다");

        check(HorizonRules.Show(Weather.Fog) == 0f && HorizonRules.Show(Weather.Blizzard) == 0f, "먼 풍경: 안개와 눈보라에는 묻힌다");
        check(HorizonRules.Show(Weather.Clear) > HorizonRules.Show(Weather.Cloudy) && HorizonRules.Show(Weather.Cloudy) > HorizonRules.Show(Weather.Rain) && HorizonRules.Show(Weather.Rain) > 0f, "먼 풍경: 흐리고 비 올수록 옅다");
        check(HorizonRules.Stars(Weather.Clear, DayClock.Darkness(1f)) > 0.99f && HorizonRules.Stars(Weather.Clear, DayClock.Darkness(12f)) == 0f && HorizonRules.Stars(Weather.Rain, 1f) == 0f, "먼 풍경: 별은 맑은 밤에만 뜬다");
        check(HorizonRules.Orb(Weather.Clear, DayClock.Darkness(DayClock.SunSet)) < 0.05f && HorizonRules.Orb(Weather.Clear, 0f) == 1f && HorizonRules.Orb(Weather.Clear, 1f) == 1f, "먼 풍경: 해와 달이 바뀌는 순간에는 보이지 않는다");
        check(HorizonRules.ZenithGain(1f) < 0.3f && HorizonRules.ZenithGain(0f) > 0.8f, "먼 풍경: 밤의 천정은 어둡다");
        // 위에서 보는 기본 시점(58도, 시야각 50)에는 그리지 않고, 어깨 너머(8도)와 정조준에서는 그린다
        check(!HorizonRules.InView(58f, 50f) && !HorizonRules.InView(37f, 50f) && HorizonRules.InView(8f, 50f) && HorizonRules.InView(0f, 3.5f), "먼 풍경: 내려다보는 시점에는 그리지 않는다");
    }
}
