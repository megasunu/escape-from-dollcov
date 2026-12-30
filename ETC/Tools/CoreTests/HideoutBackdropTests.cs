using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;

// 은신처 화면 배경: 거처 등급과 놓은 가구를 무엇으로 어디에 보일지 고르는 규칙.
static class HideoutBackdropTests
{
    static RoomDefinition Room(string id) => DwellingDatabase.GetRoom(id);

    static bool Put(PlayerProfile p, string room, string item) => DwellingLogic.GridOf(p, Room(room)).TryAdd(ItemDatabase.Create(item));

    static PlayerProfile AtGrade(int g)
    {
        var p = new PlayerProfile();
        foreach (var r in DwellingDatabase.Rooms)
        {
            if (DwellingLogic.RestoredCount(p) >= DwellingLogic.GradeRooms[g]) break;
            p.RestoredRooms.Add(r.Id);
        }
        for (int i = 0; DwellingLogic.StationSum(p) < DwellingLogic.GradeStations[g]; i++) p.StationLevels[i % p.StationLevels.Length]++;
        foreach (var c in CompanionDatabase.All)
        {
            if (CompanionLogic.JoinedCount(p) >= DwellingLogic.GradeCompanions[g]) break;
            CompanionLogic.StateOf(p, c.Id).Joined = true;
        }
        return p;
    }

    /// <summary>자리 바닥의 네 모서리.</summary>
    static (double x, double z)[] Corners(BackdropPlace p, double w, double d)
    {
        double fx = p.FaceX, fz = p.FaceZ, rx = fz, rz = -fx;
        return new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }.Select(s =>
            (p.X + rx * s.Item1 * w / 2 + fx * s.Item2 * d / 2, p.Z + rz * s.Item1 * w / 2 + fz * s.Item2 * d / 2)).ToArray();
    }

    /// <summary>두 네모가 겹치는지 (변마다 갈라 보는 방법).</summary>
    static bool Overlap((double x, double z)[] a, (double x, double z)[] b)
    {
        foreach (var q in new[] { a, b })
            for (int i = 0; i < 2; i++)
            {
                double nx = q[i + 1].z - q[i].z, nz = q[i].x - q[i + 1].x;
                var pa = a.Select(v => v.x * nx + v.z * nz).ToArray();
                var pb = b.Select(v => v.x * nx + v.z * nz).ToArray();
                if (pa.Max() <= pb.Min() + 1e-4 || pb.Max() <= pa.Min() + 1e-4) return false;
            }
        return true;
    }

    static double Luma(int c) => (0.2126 * ((c >> 16) & 255) + 0.7152 * ((c >> 8) & 255) + 0.0722 * (c & 255)) / 255;

    public static void Run(Action<bool, string> check)
    {
        // ── 등급 ──
        var keys = new HashSet<string>();
        var looks = new HashSet<string>();
        for (int g = 1; g <= DwellingLogic.MaxGrade; g++)
        {
            var plan = HideoutBackdrop.Plan(AtGrade(g));
            var s = plan.Style;
            check(plan.Grade == g && s == HideoutBackdrop.StyleOf(g), $"배경: {g}등급 모습 (나온 등급 {plan.Grade})");
            check(keys.Add(plan.Key), $"배경: {g}등급이 되면 새로 그림");
            check(looks.Add("벽" + s.Wall) & looks.Add("바닥" + s.Floor) & looks.Add("빛" + s.LampPower) & looks.Add("창" + s.Boards + "/" + s.CityLights + "/" + s.Cloth), $"배경: {g}등급의 벽·바닥·창·빛이 다른 등급과 다름");
            if (g > 1)
            {
                var b = HideoutBackdrop.StyleOf(g - 1);
                check(s.Boards <= b.Boards && s.LampPower > b.LampPower && s.CityLights > b.CityLights && s.Pendants >= b.Pendants, $"배경: {g}등급은 아래 등급보다 밝고 트임");
            }
            // 벽이 밝으면 비치는 판의 흰 글이 흐려진다: 예전 벽지(0.55)보다 밝지 않게
            check(new[] { s.Wall, s.WallStripe, s.LowerWall, s.Floor, s.SideWall }.All(c => Luma(c) < 0.55), $"배경: {g}등급 벽과 바닥이 글을 가릴 만큼 밝지 않음");
        }
        check(HideoutBackdrop.StyleOf(0) == HideoutBackdrop.StyleOf(1) && HideoutBackdrop.StyleOf(99) == HideoutBackdrop.StyleOf(5), "배경: 등급 범위 밖");
        check(HideoutBackdrop.Plan(null).Grade == 1, "배경: 저장이 없을 때");

        // ── 자리 ──
        var places = HideoutBackdrop.Places;
        check(places.Select(x => x.Slot).Distinct().Count() == places.Count && places.Count == Enum.GetValues(typeof(BackdropSlot)).Length, "배경: 자리마다 하나씩");
        var solid = places.Where(x => x.Slot != BackdropSlot.Rug && x.Slot != BackdropSlot.Curtain).ToList();
        foreach (var a in solid)
        {
            var ca = Corners(a, a.MaxW, a.MaxD);
            check(ca.All(v => v.x > HideoutBackdrop.Right - 0.02 && v.x < HideoutBackdrop.Left && v.z > HideoutBackdrop.Back - 0.01 && v.z < HideoutBackdrop.Front) && a.MaxH < HideoutBackdrop.Ceiling, $"배경 자리 {a.Slot}: 방 안");
            foreach (var b in solid) if (b.Slot > a.Slot) check(!Overlap(ca, Corners(b, b.MaxW, b.MaxD)), $"배경 자리 {a.Slot}·{b.Slot}: 겹치지 않음");
            // 인형보다 앞으로 나온 자리는 카메라에서 볼 때 인형 옆으로 비켜 있어야 한다
            double R = HideoutBackdrop.DollRadius, C = HideoutBackdrop.CameraX, Z = HideoutBackdrop.CameraZ;
            double lo = (-R - C) / Z, hi = (R - C) / Z;
            bool behind = ca.All(v => v.z < -R);
            var view = ca.Select(v => (v.x - C) / (Z - v.z)).ToArray();
            check(behind || view.Max() < lo || view.Min() > hi, $"배경 자리 {a.Slot}: 인형을 가리지 않음");
        }

        // ── 가구 고르기 ──
        var decor = ItemDatabase.All.Where(d => d.Decor != null).ToList();
        foreach (var d in decor)
        {
            var one = new PlayerProfile();
            string empty = HideoutBackdrop.Plan(one).Key;
            check(Put(one, "g_hall", d.Id), "배경: 거실에 놓기 " + d.Name);
            var plan = HideoutBackdrop.Plan(one);
            check(plan.Pieces.Count == 1 && plan.Pieces[0].Item == d && plan.Key != empty, "배경: 하나만 놓아도 보임 " + d.Name);
            check(HideoutBackdrop.KindOf(d) != BackdropKind.Other, "배경: 갈래를 앎 " + d.Name);
        }

        var p = new PlayerProfile();
        check(HideoutBackdrop.Plan(p).Pieces.Count == 0, "배경: 가구가 없으면 비어 있음");
        Put(p, "g_hall", "deco_home_clock");
        var kClock = HideoutBackdrop.Plan(p);
        check(kClock.At(BackdropSlot.BesideDoll)?.Item.Id == "deco_home_clock", "배경: 첫 자유 가구는 가장 잘 보이는 자리");
        check(HideoutBackdrop.Plan(p).Key == kClock.Key, "배경: 그대로면 다시 그리지 않음");
        Put(p, "g_hall", "deco_home_clock");
        check(HideoutBackdrop.Plan(p).Key == kClock.Key, "배경: 같은 가구는 한 번만");
        Put(p, "g_hall", "deco_cabin_rug");
        Put(p, "g_hall", "deco_shop_lamp");
        var three = HideoutBackdrop.Plan(p);
        check(three.At(BackdropSlot.Rug)?.Kind == BackdropKind.Rug && three.At(BackdropSlot.Lamp)?.Kind == BackdropKind.Lamp && three.Key != kClock.Key, "배경: 깔개와 등은 제자리");
        DwellingLogic.GridOf(p, Room("g_hall")).Clear();
        check(HideoutBackdrop.Plan(p).Pieces.Count == 0, "배경: 치우면 사라짐");

        // 되찾지 않은 방의 가구는 보이지 않는다
        Put(p, "g_side", "deco_cabin_stove");
        check(HideoutBackdrop.Plan(p).Pieces.Count == 0, "배경: 되찾지 않은 방은 빼고");
        p.RestoredRooms.Add("g_side");
        check(HideoutBackdrop.Plan(p).Pieces.Count == 1, "배경: 되찾은 방의 가구");
        // 거실 가구가 다른 방 가구보다 먼저
        Put(p, "g_hall", "deco_cabin_wood");
        check(HideoutBackdrop.Plan(p).At(BackdropSlot.BesideDoll)?.Item.Id == "deco_cabin_wood", "배경: 거실 가구가 먼저");
        check(HideoutBackdrop.Plan(p).At(BackdropSlot.Corner)?.Item.Id == "deco_cabin_stove", "배경: 높은 난로는 창 밑에 두지 않음");

        // 놓은 차례가 달라도 같은 그림
        var x1 = new PlayerProfile(); var x2 = new PlayerProfile();
        var ids = new[] { "deco_home_clock", "deco_garden_pot", "deco_lib_globe", "deco_doll_mannequin", "deco_garden_cage" };
        foreach (var id in ids) Put(x1, "g_hall", id);
        foreach (var id in ids.Reverse()) Put(x2, "g_hall", id);
        check(HideoutBackdrop.Plan(x1).Key == HideoutBackdrop.Plan(x2).Key, "배경: 놓은 차례와 상관없음");

        // 모든 가구를 방마다 가득: 자리마다 하나, 크기를 넘지 않고, 자리가 다 찬다
        var full = new PlayerProfile();
        foreach (var r in DwellingDatabase.Rooms) full.RestoredRooms.Add(r.Id);
        int at = 0;
        var rooms = DwellingDatabase.Rooms.ToList();
        foreach (var d in decor)
            for (int k = 0; k < rooms.Count; k++)
                if (Put(full, rooms[at++ % rooms.Count].Id, d.Id)) break;
        var all = HideoutBackdrop.Plan(full);
        check(all.Pieces.Count == places.Count, $"배경: 모두 놓으면 자리가 다 참 ({all.Pieces.Count}/{places.Count})");
        check(all.Pieces.Select(x => x.Place.Slot).Distinct().Count() == all.Pieces.Count && all.Pieces.Select(x => x.Item.Id).Distinct().Count() == all.Pieces.Count, "배경: 자리도 가구도 겹치지 않음");
        check(all.Pieces.All(x => x.W <= x.Place.MaxW + 1e-4 && x.D <= x.Place.MaxD + 1e-4), "배경: 자리보다 크지 않음");
    }
}
