using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.BuildingKit;
using static Dollcov.Data.SceneKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 안개 숲 연구소 (700m). 연구소가 있는 옛 숲(<see cref="WoodsPlan"/>)을 한가운데 두고,
    /// 둘레로 제재소, 폐마을, 호수, 채석장, 통신 기지가 흙길로 이어진다.
    /// </summary>
    public static class ForestPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 6113, Half = MapPlan.LargeHalf };
            var rng = new Random(6113);
            Trail(m, -350, -12, 350, -7);
            Trail(m, -34, -7, -29, 350);
            Trail(m, 32, -7, 37, 350);
            Trail(m, 4, -350, 9, -12);
            Trail(m, -205, -350, -200, 350);
            Trail(m, 200, -350, 205, 350);
            Trail(m, -350, 195, 350, 200);
            Trail(m, -350, -205, 350, -200);
            Stamp(m, WoodsPlan.District(), 0, 0, 0, false);

            Exit(m, "west", "서쪽 산길", -338, -9.5f);
            Exit(m, "east", "동쪽 산길", 338, -9.5f);
            Exit(m, "north", "북쪽 벌목로", 34.5f, 338);
            Exit(m, "south", "남쪽 등산로", 6.5f, -338);
            Exit(m, "quarry", "채석장 길", -202.5f, -338);
            Exit(m, "village", "폐마을 뒷길", 202.5f, 338);
            Exit(m, "hunter", "사냥꾼의 샛길", -202.5f, 338).Toll = true;
            Exit(m, "drain", "호수 배수로", 338, -202.5f).NoBackpack = true;
            Spawn(m, -335, 335, "east", "south", "quarry", "drain");
            Spawn(m, 335, 335, "west", "south", "quarry", "drain");
            Spawn(m, 335, -335, "west", "north", "village", "hunter");
            Spawn(m, -335, -335, "east", "north", "village", "hunter");
            Spawn(m, -338, 120, "east", "south", "village", "drain");

            // ── 제재소 (북서) ──
            Big(m, "제재소", PlanLook.Metal, Use.Works, -120, 145, 0, 36, 26, 5f);
            Big(m, "목재 창고", PlanLook.Metal, Use.Store, -165, 145, 0, 26, 20, 4.8f);
            Rooms(m, "벌목꾼 숙소", PlanLook.Cabin, -125, 235, 2, "BBLRr", "BSBKW");
            for (int i = 0; i < 6; i++) Put(m, PlanProp.LogPile, 0, -150 + i * 7, 172, -150 + i * 7, 176);
            // ── 폐마을 (북동) ──
            foreach (var (x, z, f) in new[] { (110f, 170f, false), (140f, 170f, true), (170f, 170f, false), (110f, 212f, true), (140f, 212f, false), (170f, 212f, true), (220f, 212f, false), (220f, 170f, true) })
                WoodsPlan.Cabin(m, "마을 오두막", x, z, f, f ? ContainerKind.Weapons : ContainerKind.Medical);
            Big(m, "마을 예배당", PlanLook.Chapel, Use.Chapel, 270, 235, 0, 20, 28, 5f, true, 1.2f);
            Put(m, PlanProp.Fountain, 0, 155, 190);
            // ── 통신 기지 (서쪽) ──
            Rooms(m, "통신 기지", PlanLook.Lab, -270, 40, 0, "OLMmO", "VSOBK", rich: 1.3f);
            Rooms(m, "경비 막사", PlanLook.Metal, -270, 80, 0, "BLRB", "KBSW");
            Put(m, PlanProp.WatchTower, 0, -300, 55, -240, 60, -300, 15);
            // ── 산림 관리소 (동쪽) ──
            Rooms(m, "산림 관리소", PlanLook.Cabin, 150, 40, 0, "OLRr", "KSBO");
            Rooms(m, "별관 연구동", PlanLook.Lab, 270, 50, 0, "CCLPpS", "OVCRKM", rich: 1.4f);
            Big(m, "약초 온실", PlanLook.Glasshouse, Use.Garden, 270, 85, 0, 26, 16, 3.4f);
            // ── 호수 (남동) ──
            // 한가운데 섬으로 널길 셋이 이어진다: 물 위에서는 숨을 곳이 없다
            Lake(m, 124, -139, 134, 88, 612,
                new[] { (117.5f, -129f, 120.5f, -90f), (52f, -139.5f, 110f, -136.5f), (134f, -151.5f, 196f, -148.5f), (113f, -106f, 125f, -98f), (74f, -143f, 83f, -133f) },
                new[] { (122f, -140f, 19f, 15f) });
            WoodsPlan.Cabin(m, "섬 오두막", 119.5f, -145, false, ContainerKind.Weapons);
            Put(m, PlanProp.Campfire, 0, 113, -139); Put(m, PlanProp.Bench, 90, 109.6f, -141.5f); Put(m, PlanProp.LogPile, 20, 124, -132); Put(m, PlanProp.StoneLantern, 0, 116.4f, -130, 121.6f, -130);
            Put(m, PlanProp.FishRack, 0, 123, -100); Put(m, PlanProp.Boxes, 0, 114.4f, -104.6f, 75.4f, -134.6f); Put(m, PlanProp.StiltHut, 90, 88, -143.4f); Put(m, PlanProp.StiltHut, 0, 160, -145); Put(m, PlanProp.Boat, 80, 128.4f, -108, 145, -154.4f);
            Loot(m, ContainerKind.Medical, 81.6f, -141.6f, 0.8f); Loot(m, ContainerKind.Weapons, 111, -145, 0.9f); Loot(m, ContainerKind.Junk, 114.4f, -99.6f, 0.8f);
            Foe(m, 119, -103, 78, -138, 116, -136, 165, -150); m.Labels.Add(new PlanLabel("호수 섬", 122, -140));
            // 호수를 지나 지도를 가로지르는 강: 남북을 오가려면 다리를 건너야 한다
            River(m, true, 7.5f, new[] { (-350f, -191f), (-240f, -190.5f), (-202f, -190f), (-180f, -187f), (-145f, -179f), (-105f, -185f), (-62f, -179f), (-25f, -185f), (6.5f, -183f), (45f, -178f), (95f, -178f) },
                (-290f, 3f, false), (-202.5f, 8.5f, true), (-150f, 3f, false), (-84f, 3f, false), (-30f, 3f, false), (6.5f, 8.5f, true), (50f, 3f, false));
            River(m, true, 8f, new[] { (180f, -136f), (202f, -138f), (240f, -146f), (285f, -136f), (350f, -142f) }, (202.5f, 8.5f, true), (250f, 3f, false), (308f, 3f, false));
            Put(m, PlanProp.Boat, 20, 90, -120, 172, -125);
            Rooms(m, "낚시꾼 산장", PlanLook.Cabin, 120, -70, 2, "BLRr", "BKSB");
            // ── 야영장 (남서) ──
            for (int i = 0; i < 8; i++) Put(m, PlanProp.Tent, i * 40, -130 + i % 4 * 14, i < 4 ? -120 : -160);
            Put(m, PlanProp.Campfire, 0, -122, -140, -102, -140);
            foreach (float x in new[] { -122f, -102f }) { Put(m, PlanProp.Bench, 0, x, -137.4f, x, -142.6f); Put(m, PlanProp.StoneLantern, 0, x - 3.6f, -140); }
            // 천막마다 두고 간 살림, 가운데에는 함께 먹던 식탁과 설거지 자리
            for (int i = 0; i < 8; i++)
            {
                float tx = -130 + i % 4 * 14, tz = i < 4 ? -120 : -160, front = i < 4 ? -4.4f : 4.4f;
                Put(m, i % 3 == 0 ? PlanProp.PicnicTable : i % 3 == 1 ? PlanProp.LogPile : PlanProp.Boxes, 0, tx + 5, tz + front);
                if (i % 2 == 0) Put(m, PlanProp.ClothesLine, 90, tx + 7, tz - front * 0.6f);
            }
            Put(m, PlanProp.PicnicTable, 0, -112, -138, -112, -142); Put(m, PlanProp.Sink, 0, -92, -139.6f, -92, -141.4f); Put(m, PlanProp.WaterTower, 0, -84, -140); Put(m, PlanProp.Flagpole, 0, -112, -146.6f);
            Loot(m, ContainerKind.Junk, -112, -134, 0.7f); Loot(m, ContainerKind.Medical, -94.6f, -146, 0.6f); Foe(m, -115, -131, -98, -149);
            Rooms(m, "야영장 식당", PlanLook.Cabin, -110, -95, 0, "RrL", "KSB");
            // ── 채석장 (남서 끝) ──
            m.NoTrees.Add(new PlanRoad(-320, -320, -225, -230));
            // 파헤친 흙바닥: 가장자리가 들쭉날쭉한 구덩이
            m.Roads.Add(new PlanRoad(-314, -314, -231, -236, false, true)); m.Roads.Add(new PlanRoad(-320, -300, -314, -250, false, true)); m.Roads.Add(new PlanRoad(-231, -290, -225, -245, false, true)); m.Roads.Add(new PlanRoad(-300, -320, -250, -314, false, true));
            Put(m, PlanProp.Excavator, 30, -252, -262); Put(m, PlanProp.Truck, 80, -285, -248); Put(m, PlanProp.PipeStack, 0, -240, -300); Put(m, PlanProp.Generator, 0, -300, -240);
            for (int k = 0; k < 9; k++) Put(m, PlanProp.Cliff, k * 180, -315 + k * 10, -323); // 남쪽 바위벽
            for (int k = 0; k < 7; k++) Put(m, PlanProp.Cliff, 90 + k % 2 * 180, -326, -306 + k * 10); // 서쪽 바위벽
            Put(m, PlanProp.GravelHeap, 0, -300, -300, -288, -304, -262, -304); Put(m, PlanProp.GravelHeap, 90, -302, -284, -244, -282);
            Put(m, PlanProp.StoneBlocks, 0, -272, -240, -266, -240); Put(m, PlanProp.StoneBlocks, 90, -236, -262, -236, -256, -280, -290);
            Put(m, PlanProp.Conveyor, 90, -272, -278, -272, -285); m.Lamps.Add(new PlanPoint(-258, -244)); m.Lamps.Add(new PlanPoint(-306, -262));
            Scatter(m, rng, PlanProp.GravelHeap, 7, -314, -314, -231, -236, -1, true); Scatter(m, rng, PlanProp.StoneBlocks, 9, -314, -314, -231, -236, -1, true); Scatter(m, rng, PlanProp.PalletStack, 5, -314, -314, -231, -236, -1, true);
            Scatter(m, rng, PlanProp.Rock, 70, -320, -320, -225, -230, -1, true);
            Scatter(m, rng, PlanProp.Container, 4, -318, -318, -227, -232, 0f, true);
            Big(m, "쇄석장", PlanLook.Metal, Use.Works, -270, -170, 2, 32, 24, 5f);
            Rooms(m, "채석장 숙소", PlanLook.Cabin, -120, -240, 2, "BLKR", "SBBW");
            // ── 남동 끝: 폐쇄 벙커 ──
            Rooms(m, "폐쇄 연구 벙커", PlanLook.Factory, 270, -260, 0, "SOLPpC", "VMCPpB", rich: 1.4f);
            Put(m, PlanProp.WatchTower, 0, 240, -235, 300, -235);
            foreach (var (x, z, f) in new[] { (90f, 280f, false), (-90f, 300f, true), (-290f, 270f, true), (-290f, -80f, false), (270f, -100f, true), (90f, -270f, false), (-60f, -300f, true), (270f, 140f, false), (110f, -30f, true), (-120f, 30f, false) })
                WoodsPlan.Cabin(m, "외딴 오두막", x, z, f, ContainerKind.Weapons);

            Monastery(m);
            Retreat(m);
            Lodge(m);
            TownKit.ForestHalt(m, 272, -41); TownKit.MineHead(m, -289, -50); TownKit.FallenGiant(m, -127, -312); TownKit.Circus(m, -64, 133); TownKit.Ranch(m, 281, -314); TownKit.GuardianTree(m, 140, 104); TownKit.BalloonCrash(m, -172, -262); TownKit.RangerHuts(m, -162, 320); TownKit.PondPavilion(m, 2, 146, 6607);
            SiteKit.CargoCrash(m, -278, 166); SiteKit.CharcoalVillage(m, 64, 254); SiteKit.StandingStones(m, 32, -148);
            Put(m, PlanProp.Windmill, 200, 150, 240); Put(m, PlanProp.Obelisk, 0, -60, -168);
            m.Labels.Add(new PlanLabel("연구소", 0, 30, true));
            m.Labels.Add(new PlanLabel("제재소", -140, 190, true));
            m.Labels.Add(new PlanLabel("폐마을", 150, 235, true));
            m.Labels.Add(new PlanLabel("통신 기지", -270, 100, true));
            m.Labels.Add(new PlanLabel("큰 호수", 120, -135, true));
            m.Labels.Add(new PlanLabel("야영장", -110, -140, true));
            m.Labels.Add(new PlanLabel("채석장", -270, -275, true));
            m.Labels.Add(new PlanLabel("벙커", 270, -235, true));
            m.Labels.Add(new PlanLabel("버려진 수도원", 0, 285, true));
            m.Labels.Add(new PlanLabel("수련원", 105, -300, true));
            m.Labels.Add(new PlanLabel("사냥꾼 산장", -275, 300, true));

            // 옛 숲(±75) 바깥을 나무로 채운다
            for (int i = 0; i < 7; i++)
                for (int k = 0; k < 7; k++)
                {
                    if (i == 3 && k == 3) continue;
                    m.Groves.Add(new PlanGrove(-348 + i * 99.4f, -348 + k * 99.4f, -248.6f + i * 99.4f, -248.6f + k * 99.4f, 52));
                }
            Walkways(m, true, 70f);
            YardKit.CabinYards(m);
            Scatter(m, rng, PlanProp.Cliff, 44, -340, -340, 340, 340); Scatter(m, rng, PlanProp.BrokenWall, 16, 90, 170, 230, 320); Scatter(m, rng, PlanProp.BrokenWall, 14, -340, -340, 340, 340);
            Fill(m, rng, WildPool, -345, -345, 345, 345, 38, 70);
            PathKit.Footpaths(m, 61, signs: true);
            Scatter(m, rng, PlanProp.Rock, 110, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.FallenTree, 90, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.LogPile, 40, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.WatchTower, 14, -320, -320, 320, 320);
            Scatter(m, rng, PlanProp.Tent, 14, -320, -320, 320, 320);
            Scatter(m, rng, PlanProp.Car, 14, -330, -330, 330, 330, -1, true);
            ScatterCrates(m, rng, 24, -340, -340, 340, 340);
            ScatterEnemies(m, rng, 130, -335, -335, 335, 335);
            ScatterSpots(m, rng, 6, 6);
            DenseKit.Thicken(m, 7303, DenseKit.Wild, 54, 24, 80, 150);
            DenseKit.FurnishGaps(m, 8603);
            HallKit.DressHalls(m, 8703);
            QuietPlaces.Dress(m, "woods");
            Landmarks(m, "목장", "떠돌이 곡마단", "버려진 갱도", "쓰러진 거인 인형", "숲의 신목", "떨어진 열기구", "숲지기 마을", "연못 정자", "추락한 수송기", "숯 굽는 마을", "선돌 마당");
            return m;
        }

        /// <summary>북쪽 가운데: 안뜰을 셋이 둘러싼 수도원. 북문과 남쪽 흙길 두 줄 사이라 지나는 이가 많다.</summary>
        static void Monastery(MapPlan m)
        {
            Big(m, "수도원 성당", PlanLook.Stone, Use.Chapel, 2, 318, 2, 24, 34, 6f, true, 1.4f);
            Rooms(m, "수도사 숙사", PlanLook.Stone, 2, 232, 0, "BBLBB", "BSBKW", rich: 1.2f);
            Put(m, PlanProp.Fountain, 0, 2, 272); Put(m, PlanProp.Well, 0, -18, 262);
            foreach (float x in new[] { -10f, 14f }) Put(m, PlanProp.StoneLantern, 0, x, 262, x, 284);
            // 안뜰: 십자 돌길과 양옆 회랑의 기둥, 약초밭과 생울타리
            m.Roads.Add(new PlanRoad(0.4f, 240.6f, 3.6f, 300.4f, false)); m.Roads.Add(new PlanRoad(-15, 270.4f, 19, 273.6f, false));
            Put(m, PlanProp.Bench, 90, -2, 264, 6, 264, -2, 280, 6, 280);
            foreach (float x in new[] { -13.4f, 17.4f }) for (int i = 0; i < 6; i++) if (i != 3 || x > 0f) Put(m, PlanProp.Pillar, 0, x, 255 + i * 6.4f);
            Put(m, PlanProp.GardenBed, 0, -6, 257, -6, 260, 10, 257, 10, 260, -6, 285, 10, 285, 10, 288); Put(m, PlanProp.Hedge, 0, -6, 266.6f, 10, 266.6f, -6, 277.4f, 10, 277.4f); Put(m, PlanProp.Statue, 0, -8.4f, 291); Put(m, PlanProp.StoneBlocks, 20, -9.4f, 287.6f);
            for (int i = 0; i < 3; i++) for (int k = 0; k < 4; k++) Put(m, PlanProp.Grave, 0, 17 + i * 4.5f, 304 + k * 7);
            foreach (float z in new[] { 250f, 292f }) Put(m, PlanProp.BrokenWall, 0, -20, z, 24, z);
        }

        /// <summary>남쪽 가운데: 학생 수련원. 큰 강당과 숙소 사이에 모닥불 터가 있다.</summary>
        static void Retreat(MapPlan m)
        {
            Big(m, "수련원 강당", PlanLook.Brick, Use.Banquet, 60, -318, 0, 32, 22, 5f, true, 1.2f);
            Rooms(m, "수련원 숙소", PlanLook.Brick, 150, -318, 0, "BBLRBB", "BBSKBW", rich: 1.1f);
            Rooms(m, "수련원 본부", PlanLook.Office, 150, -240, 0, "OLRO", "SVKC", rich: 1.3f);
            Put(m, PlanProp.Campfire, 0, 105, -278); Put(m, PlanProp.Bench, 0, 105, -274, 105, -282); Put(m, PlanProp.Bench, 90, 101, -278, 109, -278);
            Put(m, PlanProp.JungleGym, 0, 60, -240); Put(m, PlanProp.Seesaw, 0, 70, -240); Put(m, PlanProp.PicnicTable, 0, 120, -300, 126, -290);
        }

        /// <summary>북서쪽 끝: 사냥꾼 산장.</summary>
        static void Lodge(MapPlan m)
        {
            Rooms(m, "사냥꾼 산장", PlanLook.Cabin, -275, 318, 0, "RLKr", "BVBS", rich: 1.3f);
            Big(m, "가죽 창고", PlanLook.Cabin, Use.Store, -240, 268, 0, 22, 18, 4.4f);
            Put(m, PlanProp.LogPile, 0, -300, 290, -292, 290); Put(m, PlanProp.Campfire, 0, -268, 290); Put(m, PlanProp.Tractor, 30, -238, 290);
        }
    }
}
