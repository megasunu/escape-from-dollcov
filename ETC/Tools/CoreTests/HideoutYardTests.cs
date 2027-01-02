using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Progress;

/// <summary>
/// 은신처 마당과 이름표 (61번): 등급마다 마당의 살림이 놓이고 길과 집을 막지 않는지, 나무가 각진 공이 아닌 잎 모양인지,
/// 이름표와 말풍선이 겹치지 않고 꼭 보일 것이 보이는지, 작업 마당의 동료가 한곳에 몰리지 않는지.
/// </summary>
static class HideoutYardTests
{
    public static void Run(Action<bool, string> check) { Yard(check); Tags(check); Spread(check); }

    sealed class Count : IHidePen
    {
        public int Leaves, Quads; public bool Bad; public float Low = 9f, High = -99f;
        public void Quad(HideLayer l, int g, HidePoint a, HidePoint b, HidePoint c, HidePoint d, HidePoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex) => Quads++;
        public void Leaf(HideLayer l, HidePoint a, HidePoint b, HidePoint c, HidePoint na, HidePoint nb, HidePoint nc, Tint ca, Tint cb, Tint cc, float tex)
        {
            Leaves++; Bad |= l != HideLayer.Scenery || !(Math.Abs(na.Length - 1f) < 0.01f) || !(tex >= 0f && tex <= 1f);
            Low = Math.Min(Low, a.Y); High = Math.Max(High, a.Y);
        }
        public void Glow(HidePoint at, HidePoint a, HidePoint b, Tint c, float power, float fault) { }
    }

    static void Yard(Action<bool, string> check)
    {
        var stations = Enum.GetValues(typeof(StationType)).Cast<StationType>().ToList();
        foreach (var floor in new[] { Floor.Ground, Floor.Second, Floor.Third, Floor.Roof })
            for (int grade = 1; grade <= 5; grade++)
                foreach (var w in new[] { Weather.Clear, Weather.Blizzard })
                {
                    var plan = HideoutLayout.Plan(floor, DwellingDatabase.Rooms, stations);
                    var decor = new HideoutDecor(plan, grade, r => true, f => true) { Sky = new HideoutSky(13f, w) };
                    var pen = new Count(); decor.Draw(pen);
                    string n = $"마당 {floor} {grade}등급 {w}";
                    check(!pen.Bad && pen.Leaves > 400 && pen.Leaves < 9000 && pen.Low > decor.YardY - 0.3f && pen.High < decor.YardY + 9f, $"{n} 잎 모양의 나무 (세모 {pen.Leaves})");
                    var things = decor.YardThings;
                    if (floor != Floor.Ground && floor != Floor.Second) { check(things.Count == 0, n + " 높은 층에서는 먼 살림을 그리지 않음"); continue; }
                    check(new[] { "텃밭", "물", "장작" }.All(k => things.Any(t => t.name == k)) && things.Any(t => t.name == "긴 의자") == grade >= 4, $"{n} 살림이 놓임 ({string.Join(" ", things.Select(t => t.name))})");
                    var foot = decor.Footprint();
                    bool clear = things.All(t => foot.All(q => Math.Max(Math.Max(q.U0 - t.x, t.x - q.U1), Math.Max(q.Y0 - t.z, t.z - q.Y1)) > 1.5f)), apart = true;
                    for (int i = 0; i < things.Count; i++) for (int j = i + 1; j < things.Count; j++) apart &= Math.Abs(things[i].x - things[j].x) > 1.4f || Math.Abs(things[i].z - things[j].z) > 1.4f;
                    bool inside = things.All(t => t.x > plan.MinX - 7f && t.x < plan.MaxX + 7f && t.z > plan.MinZ - 7f && t.z < plan.MaxZ + 7f);
                    check(clear && apart && inside, n + " 살림이 집과 서로에게서 떨어져 담 안에 있음");
                }
    }

    static TagItem Name(float x, float y, float far, bool must = false) => new TagItem { Kind = TagKind.Name, X = x, Y = y, W = 130f, H = 24f, Distance = far, Range = 7f, Must = must };
    static TagItem Say(float x, float y, float far) => new TagItem { Kind = TagKind.Bubble, X = x, Y = y, W = 260f, H = 40f, Distance = far };

    static void Tags(Action<bool, string> check)
    {
        var one = new List<TagItem> { Name(300f, 200f, 2f), Name(600f, 200f, 3f) }; TagLayout.Place(one);
        check(one.All(t => t.Alpha == 1f && t.Lift == 0f), "겹치지 않는 이름표는 제자리에 또렷함");
        var two = new List<TagItem> { Name(310f, 205f, 5f), Name(300f, 200f, 2f) }; TagLayout.Place(two);
        check(two[1].Lift == 0f && two[1].Alpha == 1f && two[0].Lift > 0f && two[0].Lift <= TagLayout.MostLift && TagLayout.Cover(two[0], two[1]) == 0f, "가까운 이름이 제자리를 잡고 먼 이름은 비켜섬");
        var pile = new List<TagItem>(); for (int i = 0; i < 6; i++) pile.Add(Name(300f + i, 200f, 6f - i * 0.5f)); TagLayout.Place(pile);
        check(pile[5].Alpha == 1f && pile.Count(t => t.Alpha > 0f) <= 3 && pile[0].Alpha == 0f, "한곳에 쌓인 먼 이름은 숨김");
        var graze = new List<TagItem> { Name(300f, 200f, 1.9f), Name(300f, 174f, 2f), Name(425f, 187f, 2.5f) }; TagLayout.Place(graze);
        check(graze[2].Alpha > 0f, "모서리만 스치는 이름은 남음");
        var keep = new List<TagItem> { Name(300f, 200f, 3f), Name(302f, 200f, 2.8f) }; var held = keep[0]; held.Shown = true; keep[0] = held; TagLayout.Place(keep);
        check(keep[0].Lift == 0f && keep[1].Lift > 0f, "거리가 엇비슷하면 보이던 이름이 자리를 지킴");

        // 아홉이 몰린 작업 마당: 이름 아홉, 시설 이름 열, 말풍선 아홉을 아무렇게나 흩어 본다
        int wrong = 0, hidden = 0, many = 0, moved = 0, total = 0; var rng = new Random(61);
        for (int t = 0; t < 4000; t++)
        {
            var l = new List<TagItem>();
            for (int i = 0; i < 9; i++)
            {
                float x = 640f + (float)(rng.NextDouble() - 0.5) * 700f, y = 60f + (float)rng.NextDouble() * 420f, far = 0.6f + (float)rng.NextDouble() * 6f;
                var q = Name(x, y, far, far < 1.6f); q.Shown = rng.Next(2) == 0; l.Add(q); if (far < 4.5f) l.Add(Say(x, y - 50f, far));
            }
            for (int i = 0; i < 10; i++) l.Add(new TagItem { Kind = TagKind.Place, X = 200f + i * 90f, Y = 90f + i % 2 * 240f, W = 150f, H = 24f, Distance = 1f + (float)rng.NextDouble() * 6f, Range = 7f });
            TagLayout.Place(l);
            if (l.Any(q => q.Must && q.Alpha < 1f)) hidden++;
            var say = l.Where(q => q.Kind == TagKind.Bubble).OrderBy(q => q.Distance).ToList();
            if (say.Count(q => q.Alpha > 0f) != Math.Min(3, say.Count) || say.Skip(3).Any(q => q.Alpha > 0f)) many++;
            for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
            {
                float c = l[i].Alpha > 0f && l[j].Alpha > 0f ? TagLayout.Cover(l[i], l[j]) : 0f;
                if (c > TagLayout.Graze + 0.001f || c > 0.001f && Math.Min(l[i].Alpha, l[j].Alpha) > TagLayout.Faint) wrong++;
            }
            if (l.Any(q => q.Alpha > 0f && q.Top < 0f && q.Kind != TagKind.Place && (q.Must || q.Kind == TagKind.Bubble))) moved++;
            total += l.Count(q => q.Alpha > 0f);
        }
        check(hidden == 0, $"말을 걸 수 있는 동료의 이름은 언제나 또렷함 ({hidden})");
        check(many == 0, $"말풍선은 가까운 셋까지만 ({many})");
        check(wrong == 0, $"또렷한 글끼리는 겹치지 않고, 스치는 것은 옅음 ({wrong})");
        check(moved == 0, $"꼭 보일 글이 화면 위로 나가지 않음 ({moved})");
        check(total / 4000f > 9f, $"몰려도 이름이 넉넉히 남음 (평균 {total / 4000f:0.0})");
    }

    const float Dt = 0.1f;

    /// <summary>방 없는 여섯과 시설에 나온 셋이 하루를 보낼 때: 반지름 2.2m 안에 몰린 수와 가장 가까운 이웃까지의 거리.</summary>
    static void Spread(Action<bool, string> check)
    {
        var plan = HideoutLayout.Plan(Floor.Ground, DwellingDatabase.Rooms, HideoutDatabase.Stations.Select(s => s.Type).ToList());
        var solids = plan.Stations.Select(s => new RoamRect(s.X - 0.9f, s.Z - 0.45f, s.X + 0.9f, s.Z + 0.45f, 0.9f)).ToList();
        foreach (var part in new[] { DayPart.Morning, DayPart.Day, DayPart.Evening })
        {
            double crowd = 0, near = 0; int n = 0, most = 0;
            for (int seed = 1; seed <= 4; seed++)
            {
                var area = RoamArea.ForHall(plan, solids); var rng = new Random(seed); var all = new List<CompanionRoamer>();
                foreach (var s in plan.Stations.Take(9)) { HideoutLayout.KeeperSpot(s, out float x, out float z); all.Add(new CompanionRoamer(area, x, z, 0f, s.Type, rng)); }
                foreach (var c in all) { c.SetPart(part); c.Settle(all); }
                for (int t = 0; t < 1800; t++)
                {
                    foreach (var c in all) c.Tick(Dt, 1000f, 1000f, all);
                    if (t % 20 != 0) continue;
                    foreach (var c in all)
                    {
                        var d = all.Where(o => o != c).Select(o => Math.Sqrt((o.X - c.X) * (o.X - c.X) + (o.Z - c.Z) * (o.Z - c.Z))).ToList();
                        int k = d.Count(v => v < 2.2); crowd += k; near += d.Min(); most = Math.Max(most, k); n++;
                    }
                }
            }
            Console.WriteLine($"작업 마당 {part}: 2.2m 안의 이웃 {crowd / n:0.00} (가장 많을 때 {most}), 가장 가까운 이웃 {near / n:0.00}m");
            check(crowd / n < 1.75 && most <= 4 && near / n > 1.8, $"작업 마당 {part}: 동료가 한곳에 몰리지 않음 ({crowd / n:0.00}, {most}, {near / n:0.00}m)");
        }
    }
}
