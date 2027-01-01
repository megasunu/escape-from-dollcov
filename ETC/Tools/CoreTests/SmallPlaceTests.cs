using System;
using System.Linq;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>손으로 자리를 정한 작은 장소: 지도마다 셋에서 다섯이고, 상자와 적을 눈에 띄게 늘리지 않으며, 출발·탈출·길·정해진 자리를 막지 않는다.</summary>
static class SmallPlaceTests
{
    public static void Run(Action<bool, string> check)
    {
        foreach (var map in MapDatabase.All)
        {
            var m = map.Plan;
            var spots = QuietPlaces.All.Where(s => s.Map == map.Id).ToList();
            check(spots.Count >= 3 && spots.Count <= 5, map.Id + " 작은 장소 수 " + spots.Count);
            check(spots.Select(s => s.Name).Distinct().Count() == spots.Count, map.Id + " 작은 장소는 저마다 다름");
            float added = 0f;
            foreach (var s in spots)
            {
                string n = $"{map.Id} {s.Name} ({s.X}, {s.Z})";
                float x0 = s.X - s.W * 0.5f, z0 = s.Z - s.D * 0.5f, x1 = s.X + s.W * 0.5f, z1 = s.Z + s.D * 0.5f;
                bool In(PlanPoint p, float r) => p.X > x0 - r && p.X < x1 + r && p.Z > z0 - r && p.Z < z1 + r;
                bool Over(PlanRoad r) => r.X0 < x1 && r.X1 > x0 && r.Z0 < z1 && r.Z1 > z0;
                check(m.Labels.Count(l => l.Text == s.Name) == 1, n + " 이름은 지도에 한 번");
                check(!m.Exits.Exists(e => In(e.At, 8f)) && !m.Spawns.Exists(e => In(e.At, 12f)), n + " 출발과 탈출 자리에서 떨어짐");
                check(!m.CacheSpots.Exists(p => In(p, 2f)) && !m.RescueSpots.Exists(p => In(p, 2f)) && !m.EliteSpots.Exists(p => In(p, 2f)), n + " 임무와 정예 자리를 막지 않음");
                check(!m.Roads.Exists(r => r.Asphalt && Over(r)) && !m.Rails.Exists(Over) && !m.Paths.Exists(l => l.Exists(p => In(p, 0.5f))), n + " 길을 막지 않음");
                check(!m.Waters.Exists(Over) && !m.Keep.Exists(Over), n + " 물과 비워 둘 자리를 피함");
                var crates = m.Crates.Where(c => In(new PlanPoint(c.X, c.Z), 0f)).ToList();
                int foes = m.EnemySpots.Count(p => In(p, 0f)), cover = m.Items.Count(i => In(new PlanPoint(i.X, i.Z), 0f) && PlanItem.SizeOf(i.Kind).h >= 0.8f);
                check(crates.Count >= 1 && crates.Count <= 2 && foes >= 1 && foes <= 2, $"{n} 상자 {crates.Count}, 적 자리 {foes}");
                check(cover >= 8, $"{n} 엄폐물 {cover}");
                added += crates.Sum(c => c.Chance);
            }
            float all = m.Crates.Sum(c => c.Chance);
            check(added < all * 0.02f, $"{map.Id} 작은 장소의 상자는 전체의 2% 아래 ({added:0.0}/{all:0})");
        }
    }
}
