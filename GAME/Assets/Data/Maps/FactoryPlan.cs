using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 외곽 공장지대의 설계도 (낮과 밤이 함께 쓴다). 가운데 인형 공장, 서쪽 화물 철로, 동쪽 큰길을 따라 별채가 늘어선다.
    /// </summary>
    public static class FactoryPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 1138 };

            // ── 길과 철로 ──
            m.Roads.Add(new PlanRoad(28, -75, 36, 75));            // 남북 큰길
            m.Roads.Add(new PlanRoad(-75, -30, 75, -22));          // 동서 큰길
            m.Roads.Add(new PlanRoad(-50, 22, 28, 28));            // 창고 앞길
            m.Roads.Add(new PlanRoad(-2, -22, 10, -14, false));    // 공장 남쪽 앞마당
            m.Roads.Add(new PlanRoad(22, -10, 28, 2, false));      // 공장 짐 싣는 곳
            m.Roads.Add(new PlanRoad(0, 14, 6, 22, false));
            m.Roads.Add(new PlanRoad(44, -58, 70, -36, false));    // 컨테이너 적치장
            m.Rails.Add(new PlanRoad(-64, -75, -60, 75));

            // ── 건물 ──
            // 공장: 남쪽 큰 조립장, 북서쪽 작업실, 북동쪽 칠 작업장, 남서쪽 사무실
            m.Buildings.Add(new PlanBuilding("인형 공장", PlanLook.Factory, -18, -14, 22, 14, 5f)
                .Outside(south: At(-14, new PlanDoor(4, 3.5f)), north: At(new PlanDoor(3, 3.5f)), west: At(-1), east: At(new PlanDoor(-5, 3.5f)))
                .InnerX(3, -18, -4, -9).InnerZ(-4, 3, 14, 9)
                .InnerX(4, 10, 22, 15).InnerZ(10, 4, 14, 10)
                .InnerX(-5, -18, -8, -11).InnerZ(-8, -14, -5, -8));
            m.Buildings.Add(new PlanBuilding("제1창고", PlanLook.Metal, -46, 34, -28, 50, 4.5f)
                .Outside(south: At(new PlanDoor(-37, 3.5f)), east: At(44)));
            m.Buildings.Add(new PlanBuilding("제2창고", PlanLook.Metal, -16, 34, 2, 48, 4.5f)
                .Outside(south: At(new PlanDoor(-7, 3.5f)), west: At(44)));
            m.Buildings.Add(new PlanBuilding("가마실", PlanLook.Brick, 44, 6, 60, 22, 4f)
                .Outside(south: At(50), north: At(55), west: At(new PlanDoor(14, 3.5f))));
            m.Buildings.Add(new PlanBuilding("관리동", PlanLook.Office, 44, -16, 62, -2, 3.2f)
                .Outside(south: At(57), north: At(49), west: At(-9)).InnerZ(53, -16, -2, -13, -5).InnerX(-9, 53, 62, 59));
            m.Buildings.Add(new PlanBuilding("직원 식당", PlanLook.Brick, -50, -14, -34, 0, 3.2f)
                .Outside(south: At(-38), north: At(-42), east: At(-7)).InnerZ(-44, -14, 0, -4));
            m.Buildings.Add(new PlanBuilding("변전소", PlanLook.Office, 46, 36, 56, 46, 3.4f)
                .Outside(south: At(51), west: At(43)));
            m.Buildings.Add(new PlanBuilding("정비소", PlanLook.Metal, -20, -52, -4, -38, 4.2f)
                .Outside(south: At(-16), north: At(new PlanDoor(-12, 3.5f)), east: At(-46)));
            m.Buildings.Add(new PlanBuilding("경비실", PlanLook.Brick, 20, -66, 26, -60, 3f)
                .Outside(north: At(23), east: At(-63)));

            // ── 공장 안 ──
            // 조립장: 이동 벨트 두 줄과 찍는 기계
            Put(m, PlanProp.Conveyor, 0, -1, -0.5f, 5.2f, -0.5f, 11.4f, -0.5f, -3.5f, -9, 10.2f, -9, 16.4f, -9);
            Put(m, PlanProp.Press, 0, -0.5f, 1.5f, 6, 1.5f, 12, 1.5f);
            Put(m, PlanProp.Machine, 0, 12.5f, -12.4f, 17, -12.4f);
            Put(m, PlanProp.Pillar, 0, 2, -4.7f, 12, -4.7f);
            Put(m, PlanProp.DollRack, 0, -3.5f, -13.4f, 9, -13.4f);
            Put(m, PlanProp.Forklift, 0, 19, 1.4f);
            Put(m, PlanProp.Boxes, 0, 20.8f, -1.4f, 20.8f, -12.8f, -6, 1.8f);
            // 포장하는 곳
            Put(m, PlanProp.Conveyor, 0, 3, 7.4f);
            Put(m, PlanProp.Boxes, 0, -2.8f, 12.8f, 8.8f, 12.8f, 8.8f, 5.4f);
            // 작업실
            Put(m, PlanProp.OpTable, 0, -14, 6.6f);
            Put(m, PlanProp.DollRack, 0, -16.2f, 13.4f, -12.8f, 13.4f);
            Put(m, PlanProp.DollRack, 90, -17.4f, 8.5f);
            Put(m, PlanProp.Desk, 0, -6, 13);
            Put(m, PlanProp.Locker, 90, -4.6f, 5.5f);
            // 칠 작업장
            Put(m, PlanProp.Tank, 0, 20.3f, 12.3f, 20.3f, 7.4f);
            Put(m, PlanProp.Machine, 0, 15, 13);
            Put(m, PlanProp.DollRack, 90, 10.6f, 12.6f);
            Put(m, PlanProp.Screen, 90, 17.5f, 9);
            // 사무실
            Put(m, PlanProp.Desk, 0, -15.5f, -9, -10.2f, -12.8f, -16.8f, -12.8f);
            Put(m, PlanProp.Shelf, 0, -15.6f, -5.6f);
            Put(m, PlanProp.Locker, 90, -17.4f, -7.4f);

            // ── 별채 안 ──
            Put(m, PlanProp.Shelf, 0, -43, 38, -43, 41, -43, 44, -31.5f, 38, -31.5f, 41, -31.5f, 47.5f);   // 제1창고
            Put(m, PlanProp.Forklift, 20, -37, 45.5f);
            Put(m, PlanProp.Boxes, 0, -44.9f, 48.8f, -43, 48.6f, -29.2f, 35.3f);
            Put(m, PlanProp.DollRack, 0, -13, 37.5f, -13, 40.5f, -1.5f, 37.5f, -1.5f, 40.5f, -1.5f, 43.5f);    // 제2창고
            Put(m, PlanProp.Boxes, 0, 0.9f, 46.8f, -1, 46.8f, -14.9f, 46.9f, -10, 47);
            Put(m, PlanProp.Kiln, 0, 57.8f, 18.8f, 57.8f, 14, 57.8f, 9.2f);                                     // 가마실
            Put(m, PlanProp.Conveyor, 90, 53, 13);
            Put(m, PlanProp.DollRack, 0, 47, 21.3f);
            Put(m, PlanProp.Table, 0, 49, 11.5f);
            Put(m, PlanProp.Desk, 0, 46.2f, 7);
            Put(m, PlanProp.Desk, 0, 47, -14, 50.4f, -14, 47, -11.2f, 58, -5.6f);                               // 관리동
            Put(m, PlanProp.Sofa, 0, 51.4f, -2.9f);
            Put(m, PlanProp.Table, 0, 46.4f, -5.4f, 55.3f, -11);
            Put(m, PlanProp.Planter, 0, 44.9f, -2.9f, 61.3f, -2.8f);
            Put(m, PlanProp.Locker, 90, 61.5f, -13);
            Put(m, PlanProp.Shelf, 0, 58.8f, -2.6f);
            Put(m, PlanProp.Counter, 90, -49.3f, -8);                                                          // 직원 식당
            Put(m, PlanProp.Shelf, 0, -47.2f, -13.4f);
            Put(m, PlanProp.Locker, 0, -47, -0.6f);
            Put(m, PlanProp.Table, 0, -41.5f, -11.2f, -41, -7.4f, -41.5f, -3.8f, -37, -3.6f, -35.7f, -12);
            Put(m, PlanProp.Sofa, 0, -36, -0.8f);
            Put(m, PlanProp.Machine, 0, 53.6f, 43.4f, 53.6f, 40);                                               // 변전소
            Put(m, PlanProp.Locker, 0, 49.5f, 45.5f);
            Put(m, PlanProp.Car, 0, -16, -44.5f);                                                              // 정비소
            Put(m, PlanProp.Car, 90, -8, -49.5f);
            Put(m, PlanProp.Shelf, 90, -19.4f, -40.5f);
            Put(m, PlanProp.Machine, 0, -5.8f, -41);
            Put(m, PlanProp.Locker, 0, -8, -38.6f);
            Put(m, PlanProp.Boxes, 0, -18.9f, -50.9f);
            Put(m, PlanProp.Desk, 0, 21.6f, -65.1f);                                                           // 경비실
            Put(m, PlanProp.Locker, 90, 20.6f, -61.6f);

            // ── 바깥 ──
            Put(m, PlanProp.Boxcar, 0, -62, 25, -62, 14, -62, -59);
            Put(m, PlanProp.Chimney, 0, 64, 14);
            Put(m, PlanProp.Tank, 0, -22, 10, -22, 6);
            Put(m, PlanProp.Boxes, 0, 24, 4, 25.6f, 5, 23.6f, -11.5f);
            Put(m, PlanProp.Forklift, 70, 25.4f, -7.5f);
            Put(m, PlanProp.Container, 0, 48, -41, 60, -47, 66.5f, -41, 66.5f, -53);
            Put(m, PlanProp.Container, 90, 55, -38.5f, 52.5f, -48, 54, -55);
            Put(m, PlanProp.Car, 8, 33.8f, 12, 30.2f, -42, 30, 38);
            Put(m, PlanProp.Car, 87, -30, -28, 14, -24.2f, 47, -27.8f);
            Put(m, PlanProp.Car, 20, -45, -51, -36, -40);                                                      // 폐차장
            Put(m, PlanProp.Car, 75, -38, -47.5f, -45, -41);
            Put(m, PlanProp.Barrier, 0, 29.6f, -58, 34.4f, -55, 29.6f, 54, 34.4f, 51, -1, -19.5f, 9, -18.5f, -20, 25);
            Put(m, PlanProp.Barrier, 90, 61, -24, 59, -28, -54, -28, 39, -8, 40, 12);

            m.Groves.Add(new PlanGrove(-57, 52, -18, 73, 13));
            m.Groves.Add(new PlanGrove(8, 32, 26, 58, 8));
            m.Groves.Add(new PlanGrove(39, 49, 73, 73, 10));
            m.Groves.Add(new PlanGrove(39, 25, 73, 34, 5));
            m.Groves.Add(new PlanGrove(-57, 3, -28, 20, 9));
            m.Groves.Add(new PlanGrove(-57, -73, 16, -56, 20));
            m.Groves.Add(new PlanGrove(39, -73, 73, -60, 5));
            m.Groves.Add(new PlanGrove(-74, 10, -67, 58, 6));
            m.Groves.Add(new PlanGrove(4, -52, 26, -33, 8));
            m.Groves.Add(new PlanGrove(65, -18, 73, 34, 5));

            foreach (float z in new[] { -66f, -48f, -34f, -12f, 18f, 34f, 50f, 68f }) m.Lamps.Add(new PlanPoint(37, z));
            foreach (float x in new[] { -50f, -28f, -10f, 14f, 52f, 68f }) m.Lamps.Add(new PlanPoint(x, -21));
            foreach (float x in new[] { -46f, -24f, 8f, 22f }) m.Lamps.Add(new PlanPoint(x, 29));
            m.PoleLines.Add((new PlanPoint(-56.5f, -70), new PlanPoint(-56.5f, 70)));
            foreach (var (x, z) in new[] { (-11f, 9f), (7f, -5f), (16f, 9f), (-37f, 41f), (51f, 14f), (49f, -9f), (-39f, -7f), (-12f, -45f) }) m.NightLamps.Add(new PlanPoint(x, z));

            // ── 전리품 ──
            Crate(m, ContainerKind.Safe, -17, 4.2f, 0, 1f, 1.4f);          // 작업실 금고
            Crate(m, ContainerKind.Weapons, -9, 13.2f, 0, 1f, 1.3f);
            Crate(m, ContainerKind.Medical, 11.1f, 5.1f, 90, 1f, 1.2f);
            Crate(m, ContainerKind.Junk, 20.9f, 5.1f, 0);
            Crate(m, ContainerKind.Junk, -3, 4.4f, 0);
            Crate(m, ContainerKind.Junk, -8.9f, -5.9f, 0);
            Crate(m, ContainerKind.Weapons, 6.2f, -13.3f, 0, 0.6f);
            Crate(m, ContainerKind.Weapons, -45, 35.2f, 0);
            Crate(m, ContainerKind.Junk, -40, 49, 0);
            Crate(m, ContainerKind.Medical, -5.5f, 47.3f, 180);
            Crate(m, ContainerKind.Junk, 1, 35, 0);
            Crate(m, ContainerKind.Weapons, 45.1f, 10.4f, 90);
            Crate(m, ContainerKind.Junk, 59.2f, 6.8f, 0);
            Crate(m, ContainerKind.Safe, 61.2f, -8.1f, 0, 0.5f);           // 관리동 금고 (가끔)
            Crate(m, ContainerKind.Weapons, 54.2f, -2.8f, 0, 0.7f);
            Crate(m, ContainerKind.Medical, 54, -15.3f, 0);
            Crate(m, ContainerKind.Junk, -45.1f, -13, 0);
            Crate(m, ContainerKind.Medical, -34.8f, -9.6f, 90, 0.8f);
            Crate(m, ContainerKind.Weapons, 54.9f, 37, 0);
            Crate(m, ContainerKind.Junk, 47, 37, 0, 0.7f);
            Crate(m, ContainerKind.Weapons, -12, -51.3f, 0);
            Crate(m, ContainerKind.Junk, -5, -44, 0, 0.7f);
            Crate(m, ContainerKind.Junk, 25.1f, -65.1f, 0, 0.7f);
            Crate(m, ContainerKind.Weapons, 57, -43.5f, 0);                // 적치장
            Crate(m, ContainerKind.Junk, 47.5f, -53, 0);
            Crate(m, ContainerKind.Medical, 63, -38.5f, 0, 0.7f);
            Crate(m, ContainerKind.Junk, -41, -53, 30, 0.7f);              // 폐차장
            Crate(m, ContainerKind.Weapons, -58, 19.5f, 90, 0.7f);         // 화물 열차 옆
            Crate(m, ContainerKind.Junk, 25.5f, 11, 20, 0.7f);
            Crate(m, ContainerKind.Junk, 12, -37, 0, 0.6f);
            Crate(m, ContainerKind.Junk, -28, 14, 45, 0.6f);

            foreach (var (x, z) in new[] { (-50f, 58f), (69f, 26f), (18f, -46f), (-70f, 34f) }) m.CacheSpots.Add(new PlanPoint(x, z));
            foreach (var (x, z) in new[] { (-32f, 9f), (46f, -66f), (66f, 0f), (20f, 40f) }) m.RescueSpots.Add(new PlanPoint(x, z));

            // ── 적 ──
            m.EliteSpot = new PlanPoint(-11, 8);
            foreach (var (x, z) in new[]
            {
                (7f, -4.5f), (17f, -5f), (4f, 10.5f), (14f, 8f), (-12f, -9.5f), (-37f, 41f), (-7f, 41f), (50f, 17f), (49.5f, -8f), (58.5f, -12f),
                (-38f, -9f), (50f, 40f), (-11f, -45f), (23.5f, -62.6f), (51f, -44.5f), (63f, -50f), (-42f, -46f), (-26f, -10f), (25f, -3f), (12f, 18f),
                (-30f, 25f), (14f, 25f), (32f, 30f), (32f, -10f), (-45f, -26f), (55f, -26f), (-54f, 30f), (-54f, -10f), (40f, 4f), (20f, 52f),
                (-30f, 57f), (14f, -42f), (-28f, -62f), (43f, 60f), (67f, -8f), (-5f, -34f),
            }) m.EnemySpots.Add(new PlanPoint(x, z));

            // ── 탈출구 ──
            Exit(m, "rail", "서쪽 철로", -62, 64);
            Exit(m, "east", "동쪽 검문소", 68, -26);
            Exit(m, "sewer", "북쪽 하수구", 8, 67);
            Exit(m, "gate", "남쪽 정문", 32, -68);
            Exit(m, "smuggler", "밀수꾼의 뒷길", 67, 46).Toll = true;
            Exit(m, "drain", "좁은 배수관", -69, -47).NoBackpack = true;
            Spawn(m, -36, -67, "sewer", "east", "smuggler");
            Spawn(m, 62, -66, "sewer", "rail", "drain");
            Spawn(m, 64, 67, "rail", "gate", "drain");
            Spawn(m, -69, -4, "gate", "east", "smuggler");

            m.Labels.Add(new PlanLabel("인형 공장", 2, 0));
            m.Labels.Add(new PlanLabel("작업실", -11, 8.5f));
            m.Labels.Add(new PlanLabel("제1창고", -37, 42));
            m.Labels.Add(new PlanLabel("제2창고", -7, 41));
            m.Labels.Add(new PlanLabel("가마실", 52, 14));
            m.Labels.Add(new PlanLabel("관리동", 53, -9));
            m.Labels.Add(new PlanLabel("직원 식당", -42, -7));
            m.Labels.Add(new PlanLabel("변전소", 51, 41));
            m.Labels.Add(new PlanLabel("정비소", -12, -45));
            m.Labels.Add(new PlanLabel("경비실", 23, -63));
            m.Labels.Add(new PlanLabel("적치장", 57, -46));
            m.Labels.Add(new PlanLabel("폐차장", -41, -46));
            m.Labels.Add(new PlanLabel("화물 철로", -62, -20));
            return m;
        }
    }
}
