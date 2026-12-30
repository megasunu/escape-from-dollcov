using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using Move = Dollcov.Core.Progress.FurnitureMove;
using Result = Dollcov.Core.Progress.FurnitureMove.Result;

// 걸어 다니며 가구 옮기기: 벽·문·다른 가구·길을 막지 않는지, 고르기와 놓일 칸, 저장과 옛 배치.
static class FurnitureMoveTests
{
    public static void Run(Action<bool, string> check)
    {
        Rules(check);
        Aim(check);
        Shuffle(check);
        Save(check);
    }

    static RoomPlot Plot(string id)
    {
        var room = DwellingDatabase.GetRoom(id);
        return HideoutLayout.Plan(room.Floor, DwellingDatabase.Rooms, null).PlotOf(id);
    }

    static ItemInstance Put(GridInventory g, string id, int x, int y, bool rot = false)
    {
        var it = ItemDatabase.Create(id);
        return g.TryPlace(it, x, y, rot) ? it : null;
    }

    static void Rules(Action<bool, string> check)
    {
        var r = Plot("g_hall"); // 6×4 칸, 문 앞은 맨 아랫줄의 가운데 두 칸
        var g = new GridInventory(6, 4);
        var table = Put(g, "deco_home_table", 0, 0);
        var clock = Put(g, "deco_home_clock", 5, 0);
        check(Move.Check(r, g, clock, 4, 0, false) == Result.Ok, "빈 자리에 놓기");
        check(Move.Check(r, g, clock, 1, 1, false) == Result.Overlap, "다른 가구와 겹침");
        check(Move.Check(r, g, clock, 6, 0, false) == Result.OutOfRoom && Move.Check(r, g, clock, 0, -1, false) == Result.OutOfRoom, "벽 밖");
        check(Move.Check(r, g, clock, 2, 3, false) == Result.BlocksDoor && Move.Check(r, g, clock, 3, 3, false) == Result.BlocksDoor, "문 앞");
        check(Move.Check(r, g, clock, 1, 3, false) == Result.Ok && Move.Check(r, g, clock, 4, 3, false) == Result.Ok, "문 옆은 됨");
        check(Move.Check(r, g, table, 0, 1, false) == Result.Ok, "제자리와 겹치게 한 칸 밀기");
        check(Move.Check(r, null, clock, 0, 0, false) == Result.Ok, "격자가 아직 없는 방");
        var rug = Put(g, "deco_cabin_rug", 3, 0);
        check(Move.Check(r, g, rug, 2, 2, false) == Result.Ok, "깔개는 문 앞에도 됨");
        check(!Move.Touches(r, rug.Def, 3, 0, false, r.X + 4.8f, r.Z + 3f), "깔개는 밟고 서도 됨");

        // 돌리기: 칸이 바뀌고, 방에 안 들어가면 놓지 못한다
        var g2 = new GridInventory(6, 4);
        var cot = Put(g2, "deco_bar_cot", 0, 0);
        check(Move.Check(r, g2, cot, 0, 1, true) == Result.Ok && Move.Check(r, g2, cot, 0, 2, true) == Result.OutOfRoom, "돌리면 세로로 셋");
        check(Move.Place(r, g2, cot, 5, 0, true) == Result.Ok && cot.X == 5 && cot.Width == 1 && cot.Height == 3 && g2.Items.Count == 1, "돌려 놓기");
        check(Move.Place(r, g2, cot, 5, 2, true) == Result.OutOfRoom && cot.X == 5 && cot.Y == 0, "못 놓으면 그대로");

        // 가운데 빈 칸을 에워싸면 길이 끊긴다
        var g3 = new GridInventory(6, 4);
        Put(g3, "deco_home_clock", 1, 0); Put(g3, "deco_home_clock", 0, 1); Put(g3, "deco_home_clock", 2, 1);
        var last = Put(g3, "deco_home_clock", 5, 0);
        check(Move.Check(r, g3, last, 1, 2, false) == Result.BlocksPath, "에워싸인 빈 칸을 만들지 않음");
        check(Move.Check(r, g3, last, 0, 2, false) == Result.Ok, "트여 있으면 됨");
        check(g3.TryPlace(last, 1, 2, false) && Move.Check(r, g3, last, 1, 2, false) == Result.Ok, "옛 배치의 제자리에는 되돌릴 수 있음");
        float sx = r.X + 0.8f + 1.5f, sz = r.Z + r.D - 0.8f - 1.5f;
        check(Move.StepOut(r, g3, ref sx, ref sz) && Move.Check(r, g3, last, 4, 0, false) == Result.Ok, "갇힌 자리에서 비켜 섬");
        check(g3.Items.All(i => !Move.Touches(r, i.Def, i.X, i.Y, i.Rotated, sx, sz)), "비켜 선 곳은 비어 있음");
        float ox = r.DoorX, oz = r.DoorZ + r.Inward * 0.5f;
        check(!Move.StepOut(r, g3, ref ox, ref oz) && ox == r.DoorX, "비어 있는 곳에서는 비키지 않음");

        // 옛 배치에서 문 앞에 있던 것도 들어 옮길 수 있다
        var g4 = new GridInventory(6, 4);
        var old = Put(g4, "deco_home_table", 2, 2);
        check(Move.Check(r, g4, old, 2, 2, false) == Result.Ok && Move.Place(r, g4, old, 0, 2, false) == Result.Ok, "문 앞의 옛 가구 치우기");
    }

    static void Aim(Action<bool, string> check)
    {
        foreach (var id in new[] { "g_hall", "g_work", "g_kitchen" })
        {
            var r = Plot(id);
            var g = new GridInventory(r.Room.Width, r.Room.Height);
            var clock = Put(g, "deco_home_clock", 1, 1);
            HideoutLayout.CellCenter(r, 1, 1, 1, 1, out float cx, out float cz);
            check(Move.Pick(r, g, cx - 1f, cz, 1, 0) == clock && Move.Pick(r, g, cx - 1f, cz, -1, 0) == null, "앞의 가구만 고름 " + id);
            check(Move.Pick(r, g, cx - 2f, cz, 1, 0) == null, "멀면 고르지 않음");
            var rug = Put(g, "deco_cabin_rug", 2, 1);
            HideoutLayout.CellCenter(r, 2, 1, 1, 1, out float ux, out float uz);
            check(Move.Pick(r, g, ux, uz, -1, 0) == clock && Move.Pick(r, g, ux, uz, 1, 0) == rug, "깔개 위에서는 앞의 가구 먼저");

            Move.Facing(r, cx, false, out float fx, out float fz);
            check(fx == 0 && fz == -r.Inward, "그대로면 문 쪽을 봄");
            Move.Facing(r, r.X + 1f, true, out fx, out fz);
            Move.Facing(r, r.X + r.W - 1f, true, out float gx2, out float gz2);
            check(fx == 1 && gx2 == -1 && fz == 0 && gz2 == 0, "돌리면 방 가운데를 봄");

            // 방 안 어디서 어디를 보아도 놓일 칸은 방 안이고, 모든 칸을 겨눌 수 있다
            var hit = new HashSet<(int, int)>();
            bool inside = true;
            for (float x = r.X + 0.45f; x < r.X + r.W - 0.4f; x += 0.2f)
                for (float z = r.Z + 0.45f; z < r.Z + r.D - 0.4f; z += 0.2f)
                    for (int a = 0; a < 8; a++)
                    {
                        float dx = (float)Math.Sin(a * Math.PI / 4), dz = (float)Math.Cos(a * Math.PI / 4);
                        Move.Target(r, clock.Def, false, x, z, dx, dz, out int gx, out int gy);
                        inside &= gx >= 0 && gy >= 0 && gx < r.Room.Width && gy < r.Room.Height;
                        if (!Move.Touches(r, clock.Def, gx, gy, false, x, z)) hit.Add((gx, gy));
                    }
            check(inside && hit.Count == r.Room.Width * r.Room.Height, $"모든 칸을 겨눌 수 있음 {id} {hit.Count}");
        }
    }

    /// <summary>아무렇게나 옮겨도: 놓은 뒤 문에서 모든 가구에 닿을 수 있고, 동료의 구역이 새 가구를 피한다.</summary>
    static void Shuffle(Action<bool, string> check)
    {
        int placed = 0, refused = 0;
        bool apart = true, door = true, roam = true, kept = true;
        foreach (var f in HideoutLayout.Floors(DwellingDatabase.Rooms))
            foreach (var r in HideoutLayout.Plan(f, DwellingDatabase.Rooms, null).Rooms)
            {
                var rng = new Random(r.Room.Id.Length * 31 + r.Room.Width);
                var g = new GridInventory(r.Room.Width, r.Room.Height);
                var defs = ItemDatabase.All.Where(DwellingLogic.Placeable).ToList();
                for (int i = 0; i < 40 && g.Items.Count < 5; i++)
                    Move.Place(r, g, new ItemInstance(defs[rng.Next(defs.Count)]), rng.Next(r.Room.Width), rng.Next(r.Room.Height), rng.Next(2) == 0);
                for (int i = 0; i < 40 && g.Items.Count > 0; i++)
                {
                    var it = g.Items[rng.Next(g.Items.Count)];
                    int n = g.Items.Count, ox = it.X, oy = it.Y;
                    if (Move.Place(r, g, it, rng.Next(r.Room.Width), rng.Next(r.Room.Height), rng.Next(2) == 0) == Result.Ok) placed++;
                    else { refused++; kept &= it.X == ox && it.Y == oy; }
                    kept &= g.Items.Count == n && it.Owner == g;
                }
                foreach (var a in g.Items)
                    foreach (var b in g.Items)
                        if (a != b) apart &= a.X >= b.X + b.Width || b.X >= a.X + a.Width || a.Y >= b.Y + b.Height || b.Y >= a.Y + a.Height;
                var area = RoamArea.ForRoom(r, g, null);
                foreach (var it in g.Items)
                {
                    if (RoamArea.IsRug(it.Def)) continue;
                    door &= !Move.Touches(r, it.Def, it.X, it.Y, it.Rotated, r.DoorX, r.DoorZ + r.Inward * 1.1f);
                    HideoutLayout.CellCenter(r, it.X, it.Y, it.Width, it.Height, out float cx, out float cz);
                    roam &= !area.Allowed(cx, cz);
                }
            }
        check(placed > 100 && refused > 100, $"옮김 {placed}, 거절 {refused}");
        check(apart && kept, "겹치거나 잃어버리지 않음");
        check(door, "문 앞은 늘 비어 있음");
        check(roam, "동료의 구역이 새 자리를 피함");
    }

    static void Save(Action<bool, string> check)
    {
        var p = PlayerProfile.CreateNew();
        var room = DwellingDatabase.GetRoom("g_hall");
        var other = DwellingDatabase.GetRoom("g_side");
        p.RestoredRooms.Add(other.Id);
        var g = DwellingLogic.GridOf(p, room);
        var cot = Put(g, "deco_bar_cot", 0, 0);
        Put(g, "deco_home_table", 2, 2); // 거처 화면에서 문 앞에 둔 옛 배치
        check(Move.Place(Plot(room.Id), g, cot, 5, 0, true) == Result.Ok, "방 안에서 옮김");
        var q = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        var back = q.RoomItems[room.Id].Items;
        check(back.Count == 2 && back.Any(i => i.Def.Id == "deco_bar_cot" && i.X == 5 && i.Y == 0 && i.Rotated), "옮긴 자리와 돌림이 저장됨");
        check(back.Any(i => i.Def.Id == "deco_home_table" && i.X == 2 && i.Y == 2), "문 앞의 옛 배치도 그대로 열림");
        check(Move.Place(Plot(other.Id), DwellingLogic.GridOf(p, other), cot, 0, 0, false) == Result.Ok, "다른 방으로 옮김");
        q = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        check(q.RoomItems[room.Id].Items.Count == 1 && q.RoomItems[other.Id].Items.Count == 1, "다른 방으로 옮긴 것이 저장됨");
    }
}
