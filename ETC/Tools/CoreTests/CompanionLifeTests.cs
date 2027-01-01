using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

// 동료의 쉬는 몸짓: 의자·소파·침대에 앉기, 맡은 시설 만지기, 복도로 나가 거닐다 돌아오기.
static partial class CompanionRoamTests
{
    static bool SameBox(RoamRect a, RoamRect b) => Math.Abs(a.X0 - b.X0) < 0.02f && Math.Abs(a.Z0 - b.Z0) < 0.02f && Math.Abs(a.X1 - b.X1) < 0.02f && Math.Abs(a.Z1 - b.Z1) < 0.02f;

    static void Life(Action<bool, string> check)
    {
        Seats(check);
        SitDown(check);
        LiftChair(check);
        Hands(check);
        Strolls(check);
        DoorWay(check);
    }

    static ItemInstance Put(GridInventory g, string id, int x, int y, bool rot, Action<bool, string> check)
    {
        var it = new ItemInstance(ItemDatabase.Get(id));
        check(g.TryPlace(it, x, y, rot), "검사용 가구 놓기 " + id);
        return it;
    }

    static RoomPlot Plot(string id, out FloorPlan plan)
    {
        foreach (var f in HideoutLayout.Floors(DwellingDatabase.Rooms))
        {
            plan = HideoutLayout.Plan(f, DwellingDatabase.Rooms, HideoutDatabase.Stations.Select(s => s.Type).ToList());
            var r = plan.PlotOf(id);
            if (r != null) return r;
        }
        plan = null;
        return null;
    }

    /// <summary>앉을 자리는 가구 위이고, 앞은 걸어 들어올 수 있으며, 문 쪽(등받이 반대)을 본다.</summary>
    static void Seats(Action<bool, string> check)
    {
        int chairs = 0, beds = 0;
        foreach (var d in ItemDatabase.All)
        {
            if (RoamArea.IsChair(d)) chairs++;
            if (RoamArea.IsBed(d)) beds++;
            check(!(RoamArea.IsChair(d) && RoamArea.IsBed(d)), "의자이면서 침대인 가구는 없음 " + d.Id);
        }
        check(chairs >= 2 && beds >= 1, $"앉을 수 있는 가구가 있음 (의자·소파 {chairs}, 침대 {beds})");
        foreach (var id in new[] { "g_hall", "g_side", "s_bed1", "s_living" })
            foreach (var (piece, rot) in new[] { ("deco_lib_chair", false), ("deco_lib_chair", true), ("deco_home_sofa", false), ("deco_home_sofa", true), ("deco_bar_cot", false), ("deco_bar_cot", true) })
            {
                var r = Plot(id, out _);
                var g = new GridInventory(r.Room.Width, r.Room.Height);
                var it = Put(g, piece, 0, 0, rot, check);
                var a = RoamArea.ForRoom(r, g, Boxes(r, g, 0.06f));
                string n = $"{id} {piece}" + (rot ? " 돌림" : "");
                check(a.Seats.Count > 0, "앉을 자리가 있음 " + n);
                var own = FurnitureMove.Footprint(r, it);
                FurnitureMove.Facing(r, (own.X0 + own.X1) * 0.5f, rot, out float fx, out float fz);
                foreach (var s in a.Seats)
                {
                    check(own.Dist2(s.AtX, s.AtZ) == 0f && own.Dist2(s.X, s.Z) >= Body * Body, "가구 위에 앉고 앞에서 걸어 들어옴 " + n);
                    check(a.Allowed(s.X, s.Z), "앉기 전 서는 자리가 길을 막지 않음 " + n);
                    if (piece != "deco_bar_cot") check(Math.Abs(Math.Sin(s.AtYaw * Math.PI / 180) - fx) < 0.01 && Math.Abs(Math.Cos(s.AtYaw * Math.PI / 180) - fz) < 0.01, "등받이를 등지고 앉음 " + n);
                }
            }
        // 앞이 다른 가구로 막힌 의자에는 앉지 않는다
        {
            var r = Plot("g_hall", out _);
            var g = new GridInventory(r.Room.Width, r.Room.Height);
            Put(g, "deco_lib_chair", 0, 0, false, check);
            Put(g, "deco_home_table", 0, 1, false, check);
            check(RoamArea.ForRoom(r, g, Boxes(r, g, 0.06f)).Seats.Count == 0, "앞이 막힌 의자에는 앉지 않음");
        }
    }

    static CompanionRoamer InRoom(GridInventory g, RoomPlot r, int seed)
    {
        HideoutLayout.StandSpot(r, 0, out float x, out float z);
        return new CompanionRoamer(RoamArea.ForRoom(r, g, Boxes(r, g, 0.06f)), x, z, 0f, null, new Random(seed));
    }

    static void SitDown(Action<bool, string> check)
    {
        var r = Plot("g_side", out _);
        for (int seed = 1; seed <= 4; seed++)
        {
            var g = new GridInventory(r.Room.Width, r.Room.Height);
            Put(g, seed % 2 == 0 ? "deco_lib_chair" : "deco_bar_cot", 0, 0, false, check);
            var c = InRoom(g, r, seed);
            int sat = 0, up = 0;
            bool was = false, smooth = true, still = true;
            float jump = 0f, lastW = 0f;
            for (float t = 0; t < 400f; t += Dt)
            {
                float ox = c.X, oz = c.Z;
                c.Tick(Dt, Far, Far, null);
                jump = Math.Max(jump, Dist(ox, oz, c.X, c.Z));
                smooth &= Math.Abs(c.SitWeight - lastW) < 0.15f;
                lastW = c.SitWeight;
                bool sits = c.SitWeight >= 1f;
                if (sits) still &= c.Speed == 0f && Dist(c.X, c.Z, c.ActStop.AtX, c.ActStop.AtZ) < 0.01f;
                if (sits && !was) sat++;
                if (!sits && was) up++;
                was = sits;
            }
            check(sat >= 2 && up >= 1, $"쉬러 앉았다가 다시 일어남 ({sat}번)");
            check(smooth && still && jump <= CompanionRoamer.WalkSpeed * Dt + 0.002f, $"앉고 일어설 때 건너뛰지 않음 {jump:0.000}");
        }

        // 앉은 채로 돌아보고, 떠나면 언젠가 일어난다
        {
            var g = new GridInventory(r.Room.Width, r.Room.Height);
            Put(g, "deco_lib_chair", 0, 0, false, check);
            var c = InRoom(g, r, 9);
            check(c.TestAct(RoamAct.Sit, 0), "앉히기");
            for (int i = 0; i < 60; i++) c.Tick(Dt, Far, Far, null);
            double yaw = c.Yaw * Math.PI / 180;
            float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw), px = c.X + fx * 1.2f + fz * 1.2f, pz = c.Z + fz * 1.2f - fx * 1.2f;
            for (int i = 0; i < 1200; i++) c.Tick(Dt, px, pz, null);
            check(c.Watching && c.SitWeight == 1f, "곁에 있는 동안 계속 앉아 있음");
            check(Math.Abs(c.LookYaw - 45f) < 3f, $"앉은 채 다가온 쪽으로 고개를 돌림 {c.LookYaw:0}");
            bool stood = false;
            for (int i = 0; i < 1200; i++) { c.Tick(Dt, Far, Far, null); stood |= c.Act == RoamAct.None; }
            check(stood, "떠나면 일어나 다시 움직임");
        }
    }

    /// <summary>앉은 가구를 집으면 일어나 비켜 서고, 다른 가구를 옮기면 그대로 앉아 있다.</summary>
    static void LiftChair(Action<bool, string> check)
    {
        var r = Plot("g_hall", out _);
        var g = new GridInventory(r.Room.Width, r.Room.Height);
        var chair = Put(g, "deco_lib_chair", 0, 0, false, check);
        var lamp = Put(g, "deco_shop_lamp", 5, 0, false, check);
        foreach (bool front in new[] { true, false })
        {
            var c = InRoom(g, r, 3);
            check(c.TestAct(RoamAct.Sit, 0), "앉히기");
            for (int i = 0; i < 60; i++) c.Tick(Dt, Far, Far, null);
            var s = c.ActStop;
            float px = front ? s.X : s.X + 1.6f, pz = s.Z;

            // 먼저 등을 옮긴다: 계속 앉아 있다
            g.TryPlace(lamp, lamp.X == 5 ? 4 : 5, 0, false);
            c.Refit(RoamArea.ForRoom(r, g, Boxes(r, g, 0.06f)), null, px, pz);
            for (int i = 0; i < 20; i++) c.Tick(Dt, px, pz, null);
            check(c.SitWeight == 1f, "다른 가구를 옮겨도 그대로 앉아 있음");

            var own = FurnitureMove.Footprint(r, chair);
            c.Home.Lift(own);
            check(c.Home.Seats.All(q => !SameBox(q.Own, own)), "집어 든 의자는 앉을 자리에서 빠짐");
            c.LiftSeat(own, px, pz);
            float near = Far, jump = 0f;
            for (int i = 0; i < 100; i++)
            {
                float ox = c.X, oz = c.Z;
                c.Tick(Dt, px, pz, null);
                jump = Math.Max(jump, Dist(ox, oz, c.X, c.Z));
                near = Math.Min(near, Dist(c.X, c.Z, px, pz));
            }
            check(c.SitWeight == 0f && c.Act == RoamAct.None, "앉은 의자를 집으면 일어남");
            check(own.Dist2(c.X, c.Z) >= (Body - 0.01f) * (Body - 0.01f) && c.Home.Allowed(c.X, c.Z), "일어나 의자 자리를 비켜 섬");
            check(near >= 2 * Body, $"집은 사람과 겹치지 않음 {near:0.00}");
            check(jump <= CompanionRoamer.WalkSpeed * Dt + 0.002f, "비켜 설 때 건너뛰지 않음");

            // 제자리에 되돌리면 그대로 걷는다
            float bx = c.X, bz = c.Z;
            c.Refit(RoamArea.ForRoom(r, g, Boxes(r, g, 0.06f)), null, px, pz);
            check(Dist(bx, bz, c.X, c.Z) < 0.01f, "되돌려도 선 자리가 바뀌지 않음");
        }
        // 의자를 다른 데로 옮겨 놓고 바로 구역을 바꾼 때
        {
            var c = InRoom(g, r, 4);
            c.TestAct(RoamAct.Sit, 0);
            for (int i = 0; i < 60; i++) c.Tick(Dt, Far, Far, null);
            g.TryPlace(chair, 2, 2, false);
            c.Refit(RoamArea.ForRoom(r, g, Boxes(r, g, 0.06f)), null, Far, Far);
            for (int i = 0; i < 40; i++) c.Tick(Dt, Far, Far, null);
            check(c.Act == RoamAct.None && c.Home.Allowed(c.X, c.Z), "앉은 가구가 없어지면 일어남");
        }
    }

    /// <summary>실제 시설과 같은 너비의 상자 (앞면은 시설 가운데에서 0.45미터).</summary>
    static List<RoamRect> Benches(FloorPlan p) => p.Stations.Select(s => new RoamRect(s.X - 0.9f, s.Z - 0.45f, s.X + 0.9f, s.Z + 0.45f, 0.9f)).ToList();

    static void Hands(Action<bool, string> check)
    {
        var p = Ground();
        var solids = Benches(p);
        var area = RoamArea.ForHall(p, solids);
        foreach (var s in p.Stations)
        {
            var w = area.Works.Where(q => q.Station == s.Type).ToList();
            check(w.Count == 2, "시설마다 만질 자리 둘 " + s.Type);
            foreach (var q in w)
            {
                check(solids.All(b => b.Dist2(q.AtX, q.AtZ) >= Body * Body), "만질 때 시설에 몸이 닿지 않음 " + s.Type);
                check(q.Reach > Body && q.Reach < 0.45f && Math.Abs(q.Height - 0.9f) < 0.01f, $"손이 닿는 거리 {q.Reach:0.00}");
                check(Math.Abs(q.AtX - s.X) >= 2 * Body, "시설 앞 가운데는 비워 둠 " + s.Type);
            }
        }
        check(RoamArea.ForHall(p, solids, t => false).Works.Count == 0, "짓지 않은 시설은 만지지 않음");

        // 훈련 인형처럼 좁고 뒤로 물러난 시설, 재배 상자처럼 낮고 깊은 시설에도 손이 닿는 자리가 있다
        var odd = RoamArea.ForHall(p, p.Stations.Select((s, i) =>
        {
            float b = s.North ? 1f : -1f;
            return i % 2 == 0 ? new RoamRect(s.X + 0.25f, s.Z + b * 0.2f - 0.15f, s.X + 0.55f, s.Z + b * 0.2f + 0.15f, 1.8f) : new RoamRect(s.X - 0.9f, s.Z - 0.5f, s.X + 0.9f, s.Z + 0.5f, 0.42f);
        }).ToList());
        foreach (var s in p.Stations) check(odd.Works.Any(w => w.Station == s.Type), "모양이 다른 시설에도 만질 자리가 있음 " + s.Type);

        for (int seed = 1; seed <= 2; seed++)
        {
            var all = Keepers(p, area, new Random(seed));
            var worked = new int[all.Count];
            bool own = true, clear = true;
            float near = Far;
            for (float t = 0; t < 300f; t += Dt)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    c.Tick(Dt, Far, Far, all);
                    if (c.WorkWeight >= 1f)
                    {
                        worked[i]++;
                        own &= c.ActStop.Station == p.Stations[i].Type && c.Speed == 0f;
                    }
                    foreach (var b in solids) clear &= b.Dist2(c.X, c.Z) >= (Body - 0.01f) * (Body - 0.01f);
                }
                for (int i = 0; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++) near = Math.Min(near, Dist(all[i].X, all[i].Z, all[j].X, all[j].Z));
            }
            check(own, "맡은 시설만, 멈춰 서서 만짐");
            check(clear && near >= RoamArea.Separation - 0.01f, $"다가서도 시설을 뚫지 않고 서로 떨어져 있음 {near:0.00}");
            check(worked.Count(w => w > 5f / Dt) >= all.Count - 1, $"거의 모두 시설을 만짐 ({worked.Count(w => w > 0)}/{all.Count})");
        }

        // 다가가면 손을 놓고 돌아본다
        {
            var c = Keepers(p, area, new Random(3))[2];
            check(c.TestAct(RoamAct.Work, 0), "만지게 하기");
            for (int i = 0; i < 80; i++) c.Tick(Dt, Far, Far, null);
            check(c.WorkWeight == 1f, "두 손을 얹음");
            float px = c.X + 1.5f, pz = c.Z - 1.5f;
            for (int i = 0; i < 80; i++) c.Tick(Dt, px, pz, null);
            float want = (float)(Math.Atan2(px - c.X, pz - c.Z) * 180 / Math.PI);
            check(c.WorkWeight == 0f && c.Watching && Math.Abs(c.Yaw - want) < 3f, "다가가면 손을 놓고 돌아봄");
        }
    }

    /// <summary>복도 벽(문 구멍 빼고)의 충돌체.</summary>
    static List<RoamRect> CorridorWalls(FloorPlan p)
    {
        var l = new List<RoamRect>();
        float half = HideoutLayout.CorridorWidth * 0.5f, dw = HideoutLayout.DoorWidth * 0.5f;
        foreach (bool north in new[] { true, false })
        {
            float z0 = north ? half : -half - 0.15f, x = p.CorridorX0;
            foreach (var d in p.Rooms.Where(r => r.North == north).Select(r => r.DoorX).OrderBy(v => v)) { l.Add(new RoamRect(x, z0, d - dw, z0 + 0.15f)); x = d + dw; }
            l.Add(new RoamRect(x, z0, p.CorridorX1, z0 + 0.15f));
        }
        return l;
    }

    static void Strolls(Action<bool, string> check)
    {
        foreach (var f in HideoutLayout.Floors(DwellingDatabase.Rooms))
        {
            var p = HideoutLayout.Plan(f, DwellingDatabase.Rooms, HideoutDatabase.Stations.Select(s => s.Type).ToList());
            var rng = new Random(11 + p.Level);
            var solids = CorridorWalls(p);
            if (p.HasHall) solids.AddRange(Benches(p));
            var corridor = RoamArea.ForCorridor(p, solids);
            string n = HideoutNames(f);
            check(corridor.Stops.Count >= 3, $"복도에 멈춰 설 자리가 있음 {n} ({corridor.Stops.Count})");
            foreach (var s in corridor.Stops)
                foreach (var r in p.Rooms)
                    check(Math.Abs(s.X - r.DoorX) > HideoutLayout.DoorWidth * 0.5f || r.North != s.Z > 0f, "문 앞에는 멈춰 서지 않음 " + n);

            var all = new List<CompanionRoamer>();
            foreach (var r in p.Rooms.Take(6))
            {
                HideoutLayout.StandSpot(r, 0, out float x, out float z);
                var g = Furnish(r.Room, rng, 2);
                var boxes = Boxes(r, g, 0.06f);
                var area = RoamArea.ForRoom(r, g, boxes.Concat(solids));
                var c = new CompanionRoamer(area, x, z, 0f, null, rng);
                var door = RoamDoor.ForRoom(r, area, corridor);
                if (g.Items.Count == 0) check(door != null, "빈 방에서는 나갈 수 있음 " + n);
                c.SetDoor(door);
                all.Add(c);
            }
            if (p.HasHall)
            {
                var hall = RoamArea.ForHall(p, solids);
                var door = RoamDoor.ForHall(p, hall, corridor);
                check(door != null, "작업 마당에서 복도로 나갈 수 있음");
                foreach (var k in Keepers(p, hall, rng)) { k.SetDoor(door); all.Add(k); }
            }

            int outs = 0, backs = 0, most = 0;
            float near = Far, jump = 0f, stall = 0f, worst = 0f;
            bool clear = true, half = true;
            var was = new bool[all.Count];
            for (float t = 0; t < 600f; t += Dt)
            {
                int away = 0;
                bool inDoor = false;
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    float ox = c.X, oz = c.Z;
                    c.Tick(Dt, Far, Far, all);
                    jump = Math.Max(jump, Dist(ox, oz, c.X, c.Z));
                    if (c.Away && !was[i]) outs++;
                    if (!c.Away && was[i]) backs++;
                    was[i] = c.Away;
                    if (c.Away || c.Crossing) away++;
                    if (c.Crossing && c.Speed == 0f) inDoor = true;
                    foreach (var b in solids) clear &= b.Dist2(c.X, c.Z) >= (Body - 0.01f) * (Body - 0.01f);
                    if (c.Away && !c.Crossing) half &= c.X > p.CorridorX0 + 1.5f && Math.Abs(c.Z) <= HideoutLayout.CorridorWidth * 0.5f - Body + 0.01f;
                }
                stall = inDoor ? stall + Dt : 0f;
                worst = Math.Max(worst, stall);
                most = Math.Max(most, away);
                for (int i = 0; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++)
                        if (all[i].Area == all[j].Area) near = Math.Min(near, Dist(all[i].X, all[i].Z, all[j].X, all[j].Z));
            }
            check(outs >= 3 && backs >= 2, $"복도로 나갔다가 돌아옴 {n} (나감 {outs}, 돌아옴 {backs})");
            check(most <= CompanionRoamer.MaxStrollers, $"복도에 몰리지 않음 {n} {most}");
            check(clear && half, "복도에서도 벽을 뚫지 않고 계단 앞을 비움 " + n);
            check(near >= RoamArea.Separation - 0.01f, $"복도에서도 서로 떨어져 있음 {n} {near:0.00}");
            check(jump <= CompanionRoamer.WalkSpeed * Dt + 0.002f, $"문을 지날 때 건너뛰지 않음 {n} {jump:0.000}");
            check(worst < 1.5f, $"문에 멈춰 서 있지 않음 {n} {worst:0.0}초");
        }
    }

    static string HideoutNames(Floor f) => (int)f < DwellingLogic.FloorNames.Length ? DwellingLogic.FloorNames[(int)f] : f.ToString();

    /// <summary>문을 지나는 동료에게 어느 쪽에서 다가가도 문을 비킨다.</summary>
    static void DoorWay(Action<bool, string> check)
    {
        var r = Plot("g_side", out var p);
        var corridor = RoamArea.ForCorridor(p, CorridorWalls(p));
        var area = RoamArea.ForRoom(r, null, CorridorWalls(p));
        var door = RoamDoor.ForRoom(r, area, corridor);
        foreach (bool inside in new[] { true, false })
            foreach (float after in new[] { 0.4f, 0.9f, 1.4f, 2f })
            {
                var c = new CompanionRoamer(area, r.DoorX, r.DoorZ + r.Inward * 2f, 0f, null, new Random(2));
                c.SetDoor(door);
                c.TestOut();
                for (float t = 0; t < after; t += Dt) c.Tick(Dt, Far, Far, null);
                // 걸어와 문 가까이에서 멈춘다
                float side = inside ? r.Inward : -r.Inward, pz = r.DoorZ + side * 3.2f, near = Far;
                for (float t = 0; t < 4f; t += Dt)
                {
                    if (Math.Abs(pz - r.DoorZ) > 1.6f) pz -= side * 2.6f * Dt;
                    c.Tick(Dt, r.DoorX, pz, null);
                    near = Math.Min(near, Dist(c.X, c.Z, r.DoorX, pz));
                }
                string n = (inside ? "방 안에서 " : "복도에서 ") + after;
                check(!c.Crossing && (Math.Abs(c.Z - r.DoorZ) > 0.5f), "다가가면 문을 비킴 " + n);
                check(c.Watching, "비킨 뒤에는 돌아봄 " + n);
                check(near >= 2 * Body, $"비키다 부딪히지 않음 {n} {near:0.00}");
            }
    }
}
