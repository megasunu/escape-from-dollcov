using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

// 은신처를 돌아다니는 동료: 벽·가구·문 앞·다른 동료를 피하는지, 플레이어의 길을 남기는지, 다가가면 멈추는지.
static partial class CompanionRoamTests
{
    const float Far = 1000f, Dt = 0.05f;
    const float Body = RoamArea.Body;

    public static void Run(Action<bool, string> check)
    {
        Rooms(check);
        Hall(check);
        Watch(check);
        DeadEnd(check);
        Full(check);
        Life(check);
    }

    static GridInventory Furnish(RoomDefinition r, Random rng, int pieces)
    {
        var g = new GridInventory(r.Width, r.Height);
        var defs = ItemDatabase.All.Where(DwellingLogic.Placeable).ToList();
        for (int i = 0; i < pieces; i++)
        {
            var it = new ItemInstance(defs[rng.Next(defs.Count)]);
            for (int t = 0; t < 20; t++)
                if (g.TryPlace(it, rng.Next(r.Width), rng.Next(r.Height), rng.Next(2) == 0)) break;
        }
        return g;
    }

    /// <summary>가구가 차지한 칸 (깔개 빼고), 충돌체처럼 살짝 작게.</summary>
    static List<RoamRect> Boxes(RoomPlot r, GridInventory g, float shrink)
    {
        var l = new List<RoamRect>();
        foreach (var it in g.Items)
        {
            if (RoamArea.IsRug(it.Def)) continue;
            HideoutLayout.CellCenter(r, it.X, it.Y, it.Width, it.Height, out float x, out float z);
            float hw = it.Width * 0.5f - shrink, hd = it.Height * 0.5f - shrink;
            l.Add(new RoamRect(x - hw, z - hd, x + hw, z + hd));
        }
        return l;
    }

    static void Rooms(Action<bool, string> check)
    {
        int moved = 0, cases = 0;
        foreach (var f in HideoutLayout.Floors(DwellingDatabase.Rooms))
            foreach (var r in HideoutLayout.Plan(f, DwellingDatabase.Rooms, null).Rooms)
                for (int seed = 0; seed < 4; seed++)
                {
                    var rng = new Random(seed * 100 + r.Room.Id.Length);
                    var g = Furnish(r.Room, rng, seed * 2);
                    var boxes = Boxes(r, g, 0f);
                    var area = RoamArea.ForRoom(r, g, Boxes(r, g, 0.06f));
                    HideoutLayout.StandSpot(r, 0, out float x, out float z);
                    var c = new CompanionRoamer(area, x, z, 0f, null, rng);
                    float x0 = c.X, z0 = c.Z, travel = 0f, jump = 0f;
                    bool wall = true, thing = true, door = true, allowed = true;
                    for (float t = 0; t < 90f; t += Dt)
                    {
                        float ox = c.X, oz = c.Z;
                        c.Tick(Dt, Far, Far, null);
                        float d = Dist(ox, oz, c.X, c.Z);
                        travel += d;
                        jump = Math.Max(jump, d);
                        float in0 = RoamArea.RoomWall + Body - 0.01f;
                        wall &= c.X >= r.X + in0 && c.X <= r.X + r.W - in0 && c.Z >= r.Z + in0 && c.Z <= r.Z + r.D - in0;
                        // 앉아 있는 동안에는 그 가구 위에 있다 (다른 가구에는 여전히 닿지 않는다)
                        bool sits = c.Act == RoamAct.Sit;
                        foreach (var b in boxes) if (!sits || !SameBox(b, c.ActStop.Own)) thing &= b.Dist2(c.X, c.Z) >= (Body - 0.01f) * (Body - 0.01f);
                        door &= Math.Abs(c.X - r.DoorX) > HideoutLayout.DoorWidth * 0.5f + Body - 0.02f || Math.Abs(c.Z - r.DoorZ) > 1.05f;
                        // 칸 모서리를 스치는 만큼(몇 센티미터)은 봐준다
                        float ax = c.X, az = c.Z;
                        allowed &= sits || area.Allowed(c.X, c.Z) || area.Snap(ref ax, ref az, 0.11f);
                    }
                    string n = $"{r.Room.Id} 가구 {g.Items.Count}";
                    check(wall, "동료가 벽을 뚫지 않음 " + n);
                    check(thing, "동료가 가구를 뚫지 않음 " + n);
                    check(door, "동료가 문 앞을 비움 " + n);
                    check(allowed, "동료가 길을 막는 자리에 들지 않음 " + n);
                    check(jump <= CompanionRoamer.WalkSpeed * Dt + 0.001f, "동료가 건너뛰지 않음 " + n);
                    cases++;
                    if (travel > 3f) moved++;
                    if (g.Items.Count == 0) check(travel > 8f, "빈 방을 돌아다님 " + n);
                }
        check(moved >= cases * 9 / 10, $"꾸민 방에서도 대개 돌아다님 {moved}/{cases}");
    }

    static FloorPlan Ground() =>
        HideoutLayout.Plan(Floor.Ground, DwellingDatabase.Rooms, HideoutDatabase.Stations.Select(s => s.Type).ToList());

    static List<CompanionRoamer> Keepers(FloorPlan p, RoamArea area, Random rng)
    {
        var l = new List<CompanionRoamer>();
        foreach (var s in p.Stations)
        {
            HideoutLayout.KeeperSpot(s, out float x, out float z);
            l.Add(new CompanionRoamer(area, x, z, 0f, s.Type, rng));
        }
        return l;
    }

    static void Hall(Action<bool, string> check)
    {
        var p = Ground();
        var solids = p.Stations.Select(s => new RoamRect(s.X - 0.95f, s.Z - 0.45f, s.X + 0.95f, s.Z + 0.45f)).ToList();
        var area = RoamArea.ForHall(p, solids);
        foreach (var s in p.Stations) check(area.Stops.Count(t => t.Station == s.Type) == 2, "시설 앞 두 자리 " + s.Type);
        float hz = HideoutLayout.HallDepth * 0.5f;
        for (int seed = 1; seed <= 3; seed++)
        {
            var all = Keepers(p, area, new Random(seed));
            var travel = new float[all.Count];
            var stood = new int[all.Count];
            float near = Far;
            bool inside = true, clear = true, entry = true;
            for (float t = 0; t < 240f; t += Dt)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    float ox = c.X, oz = c.Z;
                    c.Tick(Dt, Far, Far, all);
                    travel[i] += Dist(ox, oz, c.X, c.Z);
                    if (c.Speed == 0f) stood[i]++;
                    inside &= c.X > p.HallX0 + Body - 0.01f && c.X < p.HallX1 - Body + 0.01f && Math.Abs(c.Z) < hz - Body + 0.01f;
                    foreach (var b in solids) clear &= b.Dist2(c.X, c.Z) >= (Body - 0.01f) * (Body - 0.01f);
                    entry &= c.X > p.HallX0 + 1.4f || Math.Abs(c.Z) > HideoutLayout.CorridorWidth * 0.5f + 0.25f;
                }
                for (int i = 0; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++) near = Math.Min(near, Dist(all[i].X, all[i].Z, all[j].X, all[j].Z));
            }
            check(inside && clear, "작업 마당의 벽과 시설을 뚫지 않음 " + seed);
            check(entry, "작업 마당 어귀를 막지 않음 " + seed);
            check(near >= RoamArea.Separation - 0.01f, $"동료끼리 겹치지 않고 사이로 지나갈 만큼 떨어짐 {near:0.00}");
            check(travel.Min() > 5f, $"열한 명 모두 돌아다님 (가장 적게 {travel.Min():0.0}미터)");
            check(stood.Min() > 240f / Dt * 0.3f, "걷기만 하지 않고 멈춰 서기도 함 " + seed);
        }
    }

    static void Watch(Action<bool, string> check)
    {
        var p = Ground();
        var area = RoamArea.ForHall(p, null);
        var c = Keepers(p, area, new Random(5))[4];
        for (int i = 0; i < 4000 && c.Speed < 0.8f; i++) c.Tick(Dt, Far, Far, null);
        check(c.Speed > 0.5f, "걷기 시작함");
        float x = c.X, z = c.Z, px = x + 2f, pz = z + 1f;
        for (int i = 0; i < 60; i++) c.Tick(Dt, px, pz, null);
        float want = (float)(Math.Atan2(px - c.X, pz - c.Z) * 180 / Math.PI);
        check(c.Watching && c.Speed == 0f && Dist(x, z, c.X, c.Z) < 0.001f, "다가가면 그 자리에 멈춤");
        check(Math.Abs(c.Yaw - want) < 3f, "다가온 쪽을 돌아봄");
        for (int i = 0; i < 1200; i++) c.Tick(Dt, px, pz, null);
        check(Dist(x, z, c.X, c.Z) < 0.001f, "곁에 있는 동안 계속 멈춰 있음");
        for (int i = 0; i < 600; i++) c.Tick(Dt, Far, Far, null);
        check(!c.Watching && Dist(x, z, c.X, c.Z) > 0.5f, "떠나면 다시 움직임");
    }

    /// <summary>막다른 좁은 길: 그 안에 서면 안쪽이 끊기는 자리는 고르지 않는다. 고리 길은 괜찮다.</summary>
    static void DeadEnd(Action<bool, string> check)
    {
        var bounds = new RoamRect(0, 0, 8, 6);
        var door = new RoamRect(0, 0, 1, 1);
        // 가운데 벽에 너비 1미터 틈 하나: 틈에 서면 오른쪽 절반이 끊긴다
        var one = new RoamArea(bounds, door, 0.5f, 0.5f, new[] { new RoamRect(3.8f, 0, 4.2f, 2.5f), new RoamRect(3.8f, 3.5f, 4.2f, 6) }, null);
        check(one.Clear(4f, 3f) && !one.Allowed(4f, 3f), "하나뿐인 틈은 막지 않음");
        check(one.Allowed(2f, 3f) && one.Allowed(6f, 3f), "넓은 곳에는 설 수 있음");
        // 틈이 둘이면 하나에 서 있어도 돌아갈 수 있다
        var two = new RoamArea(bounds, door, 0.5f, 0.5f, new[] { new RoamRect(3.8f, 1, 4.2f, 5) }, null);
        check(two.Allowed(4f, 0.5f) && two.Allowed(4f, 5.5f), "돌아갈 길이 있으면 지나갈 수 있음");
    }

    /// <summary>발 디딜 틈 없이 막힌 구역에서도 멈추거나 터지지 않는다.</summary>
    static void Full(Action<bool, string> check)
    {
        var area = new RoamArea(new RoamRect(0, 0, 3, 3), new RoamRect(0, 0, 1, 1), 0.5f, 0.5f, new[] { new RoamRect(0, 0, 3, 3) }, null);
        var c = new CompanionRoamer(area, 1.5f, 1.5f, 30f, null, new Random(1));
        for (int i = 0; i < 400; i++) c.Tick(Dt, Far, Far, null);
        check(c.X == 1.5f && c.Z == 1.5f && Math.Abs(c.Yaw - 30f) < 0.01f, "설 곳이 없으면 처음 자리에 그대로");
    }

    static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
}
