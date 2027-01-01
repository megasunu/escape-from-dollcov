using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.BuildingKit;
using static Dollcov.Data.SceneKit;
using static Dollcov.Data.TownKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 공업 항만 지구 (700m). 옛 외곽 공장지대(북서)·인형 병원(북동)·녹슨 항구(남쪽 바다)를 한 지도에 담고,
    /// 그 사이를 철도 조차장, 창고 줄, 노동자 주택가, 컨테이너 터미널로 잇는다.
    /// </summary>
    public static class IndustrialPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 1138, Half = MapPlan.LargeHalf, OpenSea = true };
            var rng = new Random(90210);
            m.Zones.Add(new PlanZone(MapLayout.Port, -350, -350, 350, -190));
            m.Zones.Add(new PlanZone(MapLayout.Hospital, 110, 110, 350, 350));

            // ── 큰길: 남북 셋, 동서 넷 ──
            m.Roads.Add(new PlanRoad(-162, -289, -154, 350));
            m.Roads.Add(new PlanRoad(0, -281, 8, 350));
            m.Roads.Add(new PlanRoad(218, -289, 226, 350));
            m.Roads.Add(new PlanRoad(-350, -289, 350, -281));
            m.Roads.Add(new PlanRoad(-350, -70, 350, -62));
            m.Roads.Add(new PlanRoad(-350, 120, 0, 128));
            m.Roads.Add(new PlanRoad(8, 164, 350, 172));
            m.Rails.Add(new PlanRoad(-254, -278, -250, 350));

            // 노동자 주택가와 아파트 단지의 골목길
            foreach (var r in new[] { (-90f, -62f, -86f, 82f), (-154f, -27f, 0f, -23.5f), (-86f, 61f, 0f, 64.5f), (85f, -62f, 88.5f, 164f), (8f, 50f, 218f, 53.5f), (8f, -10f, 218f, -6.5f) })
                m.Roads.Add(new PlanRoad(r.Item1, r.Item2, r.Item3, r.Item4, false));

            m.Paved.Add(new PlanRoad(12, -204, 216, -76, false));      // 컨테이너 터미널 마당
            m.Paved.Add(new PlanRoad(-150, -204, -4, -76, false));     // 창고 거리
            m.Paved.Add(new PlanRoad(-345, -25, -270, 45, false));     // 제련소 마당
            m.Paved.Add(new PlanRoad(262, 38, 318, 82, false));        // 제약 공장 마당
            m.Paved.Add(new PlanRoad(-90, 138, -30, 226, false));      // 조립 공장 마당

            // ── 옛 세 지도 ──
            Stamp(m, FactoryPlan.District(), -190, 150, 0, false);
            Stamp(m, HospitalPlan.District(), 200, 190, 0, false, 1.15f);
            Stamp(m, PortPlan.District(), 0, -275, 0, false, 1.35f);

            Exits(m);
            Coast(m, rng);
            RailYard(m, rng);
            Warehouses(m, rng);
            Workers(m, rng);
            North(m, rng);

            GasStation(m, 251, 270);
            TruckLot(m, new Random(77), -109, 292); DollDump(m, 119, 249); WaterPlant(m, 293, 241); GravelYard(m, -300, 244); CarGraveyard(m, 178, 113); SiteKit.TestGround(m, -60, 187.5f); SiteKit.SlagYard(m, -313, 32);
            m.Labels.Add(new PlanLabel("공장지대", -190, 185, true));
            m.Labels.Add(new PlanLabel("인형 병원", 200, 250, true));
            m.Labels.Add(new PlanLabel("항구", 0, -260, true));
            m.Labels.Add(new PlanLabel("조차장", -290, -180, true));
            m.Labels.Add(new PlanLabel("노동자 주택가", -80, -15, true));
            m.Labels.Add(new PlanLabel("컨테이너 터미널", 165, -150, true));
            m.Labels.Add(new PlanLabel("조선소", 300, -262, true));

            // ── 나무와 바깥 엄폐물 ──
            m.Groves.Add(new PlanGrove(-348, 130, -262, 348, 120));
            m.Groves.Add(new PlanGrove(-150, 230, -4, 348, 70));
            m.Groves.Add(new PlanGrove(12, 176, 122, 348, 60));
            m.Groves.Add(new PlanGrove(230, 268, 348, 348, 60));
            m.Groves.Add(new PlanGrove(282, 40, 348, 262, 60));
            m.Groves.Add(new PlanGrove(12, -58, 214, 160, 90));
            m.Groves.Add(new PlanGrove(-150, -58, -4, 118, 50));
            m.Groves.Add(new PlanGrove(-348, -60, -166, 116, 45));
            m.Groves.Add(new PlanGrove(-348, -278, -262, -74, 30));
            foreach (float z in new[] { -279f, -72f, -60f }) LampsAlong(m, true, z, -330, 330);
            LampsAlong(m, true, 130, -330, -20); LampsAlong(m, true, 174, 30, 330);
            foreach (float x in new[] { -152f, 10f, 228f }) LampsAlong(m, false, x, -260, 330);
            Walkways(m);
            StreetFurniture(m, rng, false);
            Curbside(m, 9021, 14);
            Scatter(m, rng, PlanProp.BrokenWall, 34, -340, -60, 340, 340); Scatter(m, rng, PlanProp.Cliff, 5, -340, 135, -260, 340);
            Fill(m, rng, IndustryPool, -345, -60, 345, 120);
            Fill(m, rng, IndustryPool, -245, 128, 345, 345);
            Fill(m, rng, WildPool, -345, 128, -258, 345);
            PathKit.Footpaths(m, 91, 75f, 35, false, -350, -68, 350, 350);
            Fill(m, rng, QuayPool, -345, -278, 345, -72, 24, 70);
            Scatter(m, rng, PlanProp.Car, 60, -340, -285, 340, 340, -1, true);
            Scatter(m, rng, PlanProp.Boxes, 90, -340, -280, 340, 340);
            Scatter(m, rng, PlanProp.Container, 34, -340, -275, 340, 110);
            Scatter(m, rng, PlanProp.Barrier, 50, -340, -285, 340, 340, -1, true);
            Scatter(m, rng, PlanProp.Forklift, 20, -340, -280, 340, 100);
            Scatter(m, rng, PlanProp.Rock, 40, -340, 130, -264, 340);
            Scatter(m, rng, PlanProp.FallenTree, 24, -340, 130, 340, 340);
            Scatter(m, rng, PlanProp.LogPile, 16, -340, -60, 340, 340);
            ScatterCrates(m, rng, 24, -340, -280, 340, 340);
            ScatterEnemies(m, rng, 110, -335, -315, 335, 335);
            ScatterSpots(m, rng, 6, 6);
            DenseKit.Thicken(m, 7101, DenseKit.Works, 46, 14, 60, 150, -340, -280, 340, 340);
            DenseKit.FurnishGaps(m, 8604);
            HallKit.DressHalls(m, 8704);
            QuietPlaces.Dress(m, "factory");
            Landmarks(m, "인형 폐기장", "배 고치는 마당", "정수장", "골재장", "폐차장");
            return m;
        }

        static void Exits(MapPlan m)
        {
            Exit(m, "rail", "북쪽 철로", -252, 338);
            Exit(m, "gate", "서쪽 정문", -338, 124);
            Exit(m, "coast", "서쪽 해안 도로", -338, -285);
            Exit(m, "east", "동쪽 해안 검문소", 338, -285);
            Exit(m, "north", "북쪽 화물 출입문", 4, 338);
            Exit(m, "ambulance", "동쪽 구급차 진입로", 338, 168);
            Exit(m, "boat", "잔교의 작은 배", 36, -342);
            Exit(m, "smuggler", "밀수꾼의 뒷길", -338, -110).Toll = true;
            Exit(m, "chapel", "예배당 지하 통로", 264, 139).Toll = true;
            Exit(m, "drain", "좁은 배수관", 338, 20).NoBackpack = true;
            Exit(m, "sewer", "북서쪽 하수구", -338, 250).NoBackpack = true;
            Spawn(m, -338, -215, "north", "ambulance", "east", "chapel");
            Spawn(m, 338, -130, "rail", "gate", "coast", "sewer");
            Spawn(m, 335, 335, "coast", "boat", "gate", "smuggler");
            Spawn(m, -335, 335, "boat", "east", "ambulance", "drain");
            Spawn(m, 110, 338, "coast", "east", "boat", "smuggler");
            Spawn(m, -338, 30, "north", "east", "ambulance", "chapel");
        }

        /// <summary>남쪽 해안: 부두를 지도 끝까지 잇고 배·크레인·컨테이너 줄, 동쪽에 조선소.</summary>
        static void Coast(MapPlan m, Random rng)
        {
            m.Waters.Add(new PlanRoad(-350, -348.5f, -75, -325));
            m.Waters.Add(new PlanRoad(75, -348.5f, 350, -325));
            m.Waters.Add(new PlanRoad(-350, -350, -75, -348.5f));
            m.Waters.Add(new PlanRoad(75, -350, 350, -348.5f));
            m.Paved.Add(new PlanRoad(-350, -325, -75, -229));
            m.Paved.Add(new PlanRoad(75, -325, 350, -229));
            Put(m, PlanProp.Ship, 0, -200, -334, 205, -334);
            Put(m, PlanProp.Boat, 90, -120, -335, 130, -334, 300, -336, -290, -336);
            foreach (float x in new[] { -270f, -215f, -160f, -110f, 110f, 165f, 220f, 275f }) PortPlan.Crane(m, x, -319.5f);
            Stacks(m, rng, -325, -314.5f, -90, -293);
            Stacks(m, rng, 90, -314.5f, 325, -293);

            Big(m, "조선소", PlanLook.Factory, Use.Works, 285, -240, 0, 44, 32, 6f, true, 1.3f);
            Big(m, "선박 수리소", PlanLook.Metal, Use.Store, 285, -165, 0, 30, 22, 5f);
            Rooms(m, "조선소 사무동", PlanLook.Office, 285, -100, 2, "SOLOR", "KBCOS");
            Put(m, PlanProp.Boat, 0, 325, -245, 325, -232, 250, -150); DryDock(m, 285, -199);
            Put(m, PlanProp.Boat, 90, 250, -182);
        }

        /// <summary>배 고치는 마당: 받침돌 위에 올린 배를 크레인 둘이 굽어본다. 56 × 34m. 배 양옆으로 긴 골목이 난다.</summary>
        static void DryDock(MapPlan m, float x, float z)
        {
            m.Paved.Add(new PlanRoad(x - 28, z - 16, x + 28, z + 15, false)); m.NoTrees.Add(new PlanRoad(x - 29, z - 17, x + 29, z + 16)); m.Keep.Add(new PlanRoad(x - 28, z - 16, x + 28, z + 15));
            Put(m, PlanProp.Ship, 0, x, z); Outline(m, MarkLook.Yellow, x - 24, z - 6.6f, x + 24, z + 6.6f, 0.2f);
            PortPlan.Crane(m, x - 14, z - 11.4f); PortPlan.Crane(m, x + 13, z + 11);
            Put(m, PlanProp.PipeStack, 90, x - 2, z - 13); Put(m, PlanProp.Workbench, 0, x - 4, z + 8, x + 5, z - 8.4f); Put(m, PlanProp.Generator, 0, x - 8, z + 8.6f); Put(m, PlanProp.CableReel, 0, x - 11, z + 9, x + 20, z - 9); Put(m, PlanProp.PalletStack, 0, x - 20, z + 9, x - 18.4f, z + 9.4f, x + 10, z - 13);
            Put(m, PlanProp.Container, 90, x - 21, z + 13); Put(m, PlanProp.Container, 0, x + 25.6f, z + 9); Put(m, PlanProp.Tank, 0, x + 24.6f, z - 13); Put(m, PlanProp.Machine, 0, x + 17, z - 13.4f); Put(m, PlanProp.Forklift, 60, x - 25, z - 10); Put(m, PlanProp.Boxes, 0, x + 1.4f, z + 8.4f, x - 25.6f, z + 3); Put(m, PlanProp.Barrier, 90, x + 26, z - 2, x + 26, z + 2);
            foreach (float dx in new[] { -26f, 26f }) { m.Lamps.Add(new PlanPoint(x + dx, z - 15)); m.Lamps.Add(new PlanPoint(x + dx, z + 14)); }
            Loot(m, ContainerKind.Weapons, x - 25.4f, z - 2, 0.9f); Loot(m, ContainerKind.Weapons, x + 2, z - 9, 0.7f); Loot(m, ContainerKind.Junk, x + 20, z + 9, 0.8f); Loot(m, ContainerKind.Medical, x - 15, z + 9, 0.7f);
            Foe(m, x - 6, z - 9, x + 7, z + 8, x + 24, z - 6, x - 24.6f, z + 6); m.Labels.Add(new PlanLabel("배 고치는 마당", x, z));
        }

        /// <summary>인형 폐기장: 불량 인형을 띠에 실어 소각로로 보내던 곳. 더미 사이가 골목이 된다. 42 × 30m, 소각로는 북쪽.</summary>
        static void DollDump(MapPlan m, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 19, z - 13, x + 19, z + 5, false, true)); m.NoTrees.Add(new PlanRoad(x - 20, z - 14, x + 20, z + 13)); m.Paved.Add(new PlanRoad(x - 8, z + 5, x + 8, z + 12, false));
            Put(m, PlanProp.Kiln, 0, x - 3, z + 9, x + 2.4f, z + 9); Put(m, PlanProp.Chimney, 0, x + 6.6f, z + 9.6f); Put(m, PlanProp.Conveyor, 90, x - 3, z + 3.6f, x - 3, z - 2.6f); Put(m, PlanProp.Tank, 0, x - 7, z + 9.4f);
            Put(m, PlanProp.DollPile, 0, x - 9, z + 1, x + 4, z - 3, x + 13, z + 1.4f); Put(m, PlanProp.DollPile, 90, x - 14.6f, z - 3, x + 9, z - 8); Put(m, PlanProp.DollPile, 40, x - 7.6f, z - 7.6f, x + 1, z - 9.6f, x + 16, z - 6); Put(m, PlanProp.DollPile, 140, x + 5.4f, z + 3.4f, x - 16.4f, z + 2.6f);
            Put(m, PlanProp.Excavator, 130, x + 13.6f, z - 11); Put(m, PlanProp.Truck, 80, x - 12, z - 11.4f); Put(m, PlanProp.Capsule, 0, x - 12, z + 9.6f, x - 13.6f, z + 9.6f); Put(m, PlanProp.DollRack, 0, x + 12, z + 8.6f, x + 15, z + 8.6f); Put(m, PlanProp.Generator, 0, x + 10.6f, z + 6.6f); Put(m, PlanProp.Dumpster, 0, x - 17, z + 7);
            foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 4; i++) Put(m, PlanProp.WireFence, 90, x + s * 20.6f, z - 11 + i * 4.1f); m.Lamps.Add(new PlanPoint(x + s * 18, z + 11)); }
            Loot(m, ContainerKind.Medical, x + 1, z + 3, 0.9f); Loot(m, ContainerKind.Weapons, x + 18, z + 6, 0.9f); Loot(m, ContainerKind.Junk, x - 4, z - 11, 0.8f); Foe(m, x, z, x - 11.6f, z - 0.6f, x + 9, z - 1.6f, x + 12, z - 4, x, z + 6.4f);
            m.Labels.Add(new PlanLabel("인형 폐기장", x, z - 12.6f));
        }

        /// <summary>화물차 주차장: 나란히 선 화물차 사이가 좁은 골목이 된다. 46 × 28m.</summary>
        static void TruckLot(MapPlan m, Random rng, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 21, z - 12, x + 21, z + 12)); m.NoTrees.Add(new PlanRoad(x - 22, z - 13, x + 22, z + 13));
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 9; i++)
                {
                    float cx = x - 17.6f + i * 4.4f, cz = z + (row == 0 ? 6.6f : -6.6f);
                    int roll = rng.Next(10);
                    if (roll < 6) Put(m, PlanProp.Truck, (row == 0 ? 180 : 0) + rng.Next(-2, 3), cx, cz);
                    else if (roll < 8) Put(m, PlanProp.Container, 0, cx, cz);
                    else if (roll == 8) Put(m, PlanProp.PalletStack, 0, cx, cz); else Loot(m, ContainerKind.Junk, cx, cz, 0.8f);
                }
            Put(m, PlanProp.FuelPump, 0, x + 19.6f, z); Put(m, PlanProp.Barrier, 90, x - 20, z - 1.4f); Loot(m, ContainerKind.Weapons, x - 20, z + 10.6f, 0.8f); Foe(m, x, z, x - 12, z + 0.6f, x + 13, z - 0.6f);
            foreach (float dx in new[] { -20.4f, 20.4f }) m.Lamps.Add(new PlanPoint(x + dx, z - 11)); m.Labels.Add(new PlanLabel("화물차 주차장", x, z));
        }

        static void RailYard(MapPlan m, Random rng)
        {
            Put(m, PlanProp.Boxcar, 0, -252, -245, -252, -234, -252, -150, -252, -139, -252, -20, -252, -9, -252, 40, -252, 250, -252, 300);
            Put(m, PlanProp.Locomotive, 0, -252, -161, -252, 51, -252, 186); Put(m, PlanProp.CoalBunker, 0, -262, 200); Put(m, PlanProp.Lighthouse, 0, 331, -293); m.Labels.Add(new PlanLabel("등대", 331, -293));
            m.Roads.Add(new PlanRoad(-248, -220, -232, -140, false));   // 승강장
            // 승강장 위: 노란 줄, 지붕 셋과 의자, 부리다 만 짐
            m.Keep.Add(new PlanRoad(-248, -220, -232, -140)); Mark(m, MarkLook.Yellow, -247.2f, -219.6f, -246.9f, -140.4f); Mark(m, MarkLook.White, -246.7f, -219.6f, -246.6f, -140.4f);
            foreach (float z in new[] { -208f, -180f, -152f })
            {
                Put(m, PlanProp.FuelCanopy, 90, -241, z); foreach (float dx in new[] { -2.4f, 2.4f }) Put(m, PlanProp.CanopyPost, 0, -241 + dx, z - 4.6f, -241 + dx, z + 4.6f);
                Put(m, PlanProp.Bench, 90, -241.6f, z - 2, -241.6f, z + 2); m.Lamps.Add(new PlanPoint(-234, z + 7)); Foe(m, -237, z);
            }
            Put(m, PlanProp.LuggageCart, 12, -243.6f, -194); Put(m, PlanProp.LuggageCart, 170, -238, -166); Put(m, PlanProp.PalletStack, 0, -234.4f, -196, -234.4f, -194.4f, -236.2f, -195); Put(m, PlanProp.Boxes, 0, -243.4f, -166, -242, -165.4f, -235, -213); Put(m, PlanProp.Forklift, 40, -236.4f, -190);
            Put(m, PlanProp.Container, 0, -240, -171); Put(m, PlanProp.Vending, 270, -233.4f, -186, -233.4f, -184.6f); Put(m, PlanProp.PhoneBooth, 0, -233.6f, -161); Put(m, PlanProp.Sandbags, 0, -240, -142.4f, -244, -217.6f); Put(m, PlanProp.RoadSign, 0, -245.6f, -187, -245.6f, -159);
            Loot(m, ContainerKind.Weapons, -236, -169, 0.9f); Loot(m, ContainerKind.Junk, -238, -197, 0.8f); m.Labels.Add(new PlanLabel("화물역 승강장", -240, -186));
            Rooms(m, "화물역", PlanLook.Brick, -222, -180, 1, "OLOSR", "KOBSO");
            Big(m, "철도 정비창", PlanLook.Metal, Use.Works, -300, -120, 0, 34, 26, 5.5f);
            Big(m, "철도 창고", PlanLook.Metal, Use.Store, -300, -235, 0, 30, 22, 5f);
            Rooms(m, "역무원 숙소", PlanLook.Brick, -300, -180, 0, "BLBB", "KRSW");
            Stacks(m, rng, -210, -272, -170, -212);
            // 조차장의 곁철길 둘: 멈춰 선 화차 줄 사이가 긴 골목이 된다. 사이사이 건널 틈이 있다
            m.Rails.Add(new PlanRoad(-264, -222, -260, -78)); m.Rails.Add(new PlanRoad(-274, -222, -270, -78)); m.NoTrees.Add(new PlanRoad(-276, -224, -258, -76));
            Put(m, PlanProp.Boxcar, 0, -262, -212, -262, -201, -262, -176, -262, -165, -262, -126, -262, -115, -262, -92, -272, -194, -272, -183, -272, -145, -272, -134, -272, -103, -272, -92);
            Put(m, PlanProp.Locomotive, 0, -272, -211, -262, -146);
            Put(m, PlanProp.Barrier, 0, -262, -79, -272, -79, -262, -221, -272, -221);
            Put(m, PlanProp.Boxes, 0, -267, -198, -267.4f, -120, -266.6f, -121.6f); Put(m, PlanProp.PalletStack, 0, -267, -170, -266.8f, -98); Put(m, PlanProp.CableReel, 0, -267, -150); Put(m, PlanProp.LogPile, 90, -267, -184); Put(m, PlanProp.PipeStack, 0, -279.6f, -196); Put(m, PlanProp.WaterTower, 0, -280.5f, -150);
            foreach (float z in new[] { -206f, -155f, -110f, -84f }) m.Lamps.Add(new PlanPoint(-267, z));
            Loot(m, ContainerKind.Weapons, -267, -176, 0.9f); Loot(m, ContainerKind.Junk, -267, -128, 0.8f); Loot(m, ContainerKind.Medical, -272, -164, 0.7f); Loot(m, ContainerKind.Junk, -267, -215, 0.7f);
            Foe(m, -267, -190, -262, -155.6f, -272, -119, -267, -90, -272, -172);
            m.Labels.Add(new PlanLabel("곁철길", -267, -140));
            Parking(m, rng, -190, -105, 40, 30);

            Big(m, "제련소", PlanLook.Factory, Use.Works, -300, 0, 0, 46, 34, 6f, true, 1.2f);
            Rooms(m, "발전소", PlanLook.Metal, -205, -35, 0, "MLMm", "SOMO", 6.6f, 6.4f, 5f);
            Put(m, PlanProp.Chimney, 0, -290, 36, -282, 36, -186, -14);
            Tanks(m, -225, 20, 5, 5);
        }

        static void Warehouses(MapPlan m, Random rng)
        {
            Big(m, "어시장", PlanLook.Shop, Use.Bazaar, -115, -140, 0, 36, 26, 4.6f);
            Rooms(m, "어민 회관", PlanLook.Brick, -120, -95, 2, "OLRr", "KBBS");
            Big(m, "제3창고", PlanLook.Metal, Use.Store, -55, -170, 0, 30, 20, 5f);
            Big(m, "제4창고", PlanLook.Metal, Use.Store, -55, -135, 2, 30, 20, 5f);
            Big(m, "선박 부품 공장", PlanLook.Factory, Use.Works, -45, -96, 2, 34, 24, 5f);
            Stacks(m, rng, -148, -200, -85, -166);

            Rooms(m, "세관", PlanLook.Office, 50, -95, 2, "OLOVS", "COOKS", rich: 1.2f);
            Rooms(m, "터미널 사무소", PlanLook.Office, 55, -145, 0, "OLR", "SBK");
            Tanks(m, 92, -186, 5, 4);
            Rooms(m, "연료 관리소", PlanLook.Metal, 105, -120, 0, "OLS", "MKB");
            Stacks(m, rng, 135, -200, 212, -85);
            Big(m, "검수 창고", PlanLook.Metal, Use.Store, 100, -92, 2, 28, 20, 5f);
        }

        /// <summary>가운데 띠: 노동자 주택가, 학교, 상가, 제약 공장.</summary>
        static void Workers(MapPlan m, Random rng)
        {
            Rooms(m, "노동자 숙소 1동", PlanLook.Brick, -125, -42, 0, "GBLBBR", "BKBBSW");
            Rooms(m, "노동자 숙소 2동", PlanLook.Brick, -55, -42, 0, "GBLBBS", "RBKBBW");
            Rooms(m, "노동자 숙소 3동", PlanLook.Brick, -125, -8, 0, "GBLBBK", "BBRBWS");
            Big(m, "구내 매점", PlanLook.Shop, Use.Market, -55, -6, 0, 28, 20, 4f);
            Big(m, "인형 부품 공장", PlanLook.Factory, Use.Works, -110, 45, 0, 40, 28, 5.5f);
            Rooms(m, "노조 회관", PlanLook.Brick, -40, 40, 0, "ORLrS", "KOOBC");
            Rooms(m, "공중 목욕탕", PlanLook.Shop, -45, 85, 0, "RLMm", "SBKO");
            Parking(m, rng, -85, 95, 36, 24);

            Rooms(m, "공업 학교", PlanLook.Brick, 55, -35, 2, "AALRrAAW", "HHAOKASM", 6.6f, 7f);
            Big(m, "시장 상가", PlanLook.Shop, Use.Bazaar, 160, -35, 2, 44, 26, 4.4f);
            Rooms(m, "주민 아파트 1동", PlanLook.Office, 48, 25, 0, "GBLBBK", "KBBSBW");
            Rooms(m, "주민 아파트 2동", PlanLook.Office, 48, 65, 0, "GBLBBS", "BKBBRW");
            Rooms(m, "주민 아파트 3동", PlanLook.Office, 48, 105, 0, "KGLBBB", "BBSBKW");
            YardKit.BackYard(m, 1, 48, 41.6f); YardKit.BackYard(m, 4, 48, 85);
            Big(m, "작은 교회", PlanLook.Chapel, Use.Chapel, 115, 85, 0, 20, 26, 5f);
            Rooms(m, "은행", PlanLook.Shop, 165, 30, 0, "OLV", "SOO", rich: 1.3f);
            Big(m, "소방서", PlanLook.Brick, Use.Fire, 170, 80, 0, 28, 22, 5f);
            Put(m, PlanProp.Fountain, 0, 110, 25);
            Put(m, PlanProp.Bench, 0, 110, 33, 110, 17); Put(m, PlanProp.Bench, 90, 102, 25, 118, 25);
            Put(m, PlanProp.Swing, 0, 95, 45); Put(m, PlanProp.Slide, 0, 125, 45);
            Put(m, PlanProp.BusStop, 180, 90, -58, -90, -59);

            Big(m, "약품 창고", PlanLook.Metal, Use.Store, 285, -30, 0, 30, 22, 5f);
            Big(m, "제약 공장", PlanLook.Factory, Use.Works, 290, 60, 0, 42, 30, 5.5f, true, 1.3f);
            Parking(m, rng, 250, 10, 34, 30);
        }

        static void North(MapPlan m, Random rng)
        {
            Big(m, "조립 공장", PlanLook.Factory, Use.Works, -60, 160, 0, 44, 32, 5.5f);
            Big(m, "자재 창고", PlanLook.Metal, Use.Store, -60, 210, 0, 32, 22, 5f);
            Rooms(m, "직원 기숙사", PlanLook.Brick, -60, 260, 0, "GBLBBR", "BKBSBW");
            Big(m, "고철 처리장", PlanLook.Metal, Use.Works, -205, 280, 0, 34, 24, 5f);
            Rooms(m, "채석장 사무소", PlanLook.Metal, -305, 170, 3, "OLS", "KBM");
            Rooms(m, "의료 연구소", PlanLook.Lab, 65, 215, 0, "CCLOPpV", "OCCRKSM", rich: 1.3f);
            Rooms(m, "간호 학교", PlanLook.Hospital, 65, 275, 0, "AALRrA", "BWBKCB");
            Rooms(m, "요양원", PlanLook.Hospital, 170, 305, 0, "GBLRrBB", "BCKBBSW");
            for (int i = 0; i < 6; i++)
                for (int k = 0; k < 4; k++) Put(m, PlanProp.Grave, 0, 262 + i * 5, 290 + k * 6);
            Put(m, PlanProp.Statue, 0, 274, 318);
            m.Labels.Add(new PlanLabel("묘지", 275, 300));
        }
    }
}
