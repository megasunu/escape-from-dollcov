using Dollcov.Core.Loot;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>
    /// 폐쇄 인형 병원의 설계도 (고정 지도). 큰 본관이 북서쪽에 있고, 십자 도로가 동쪽·남쪽을 지난다.
    /// 자리를 고친 뒤에는 규칙 검사(PlanTests)가 막힌 길·겹친 물건을 찾아 준다.
    /// </summary>
    public static class HospitalPlan
    {
        static PlanDoor[] At(params PlanDoor[] doors) => doors;

        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 4207 };

            // ── 길 ──
            m.Roads.Add(new PlanRoad(18, -75, 26, 75));            // 남북 큰길
            m.Roads.Add(new PlanRoad(-75, -26, 75, -18));          // 동서 큰길
            m.Roads.Add(new PlanRoad(-36, -14, 8, 8));             // 본관 앞 주차장
            m.Roads.Add(new PlanRoad(-18, -18, -10, -14));         // 주차장 ↔ 동서 큰길
            m.Roads.Add(new PlanRoad(8, -6, 18, 0));               // 주차장 ↔ 남북 큰길
            m.Roads.Add(new PlanRoad(-19, 8, -9, 14, false));      // 현관 앞
            m.Roads.Add(new PlanRoad(-50, 27, -42, 33, false));    // 차고 ↔ 본관
            m.Roads.Add(new PlanRoad(33, -15, 67, 3, false));      // 격리 구역

            // ── 건물 ──
            // 본관: 가운데 복도(z 27.5~32.5)를 따라 남쪽에 대기실·로비·약제실, 북쪽에 병동 둘·수술실·부품 보관실
            m.Buildings.Add(new PlanBuilding("병원 본관", PlanLook.Hospital, -42, 14, 14, 46, 3.6f)
                .Outside(south: At(-36, new PlanDoor(-14, 3.5f)), north: At(-21), west: At(30), east: At(30, 40))
                .InnerX(27.5f, -42, 14, -35, -20, -8, 7)
                .InnerX(32.5f, -42, 14, -35, -21, -7, 7)
                .InnerZ(-28, 14, 27.5f, 22).InnerZ(0, 14, 27.5f, 18)
                .InnerZ(-28, 32.5f, 46, 42).InnerZ(-14, 32.5f, 46).InnerZ(0, 32.5f, 46, 42));
            m.Buildings.Add(new PlanBuilding("간호사 기숙사", PlanLook.Brick, 38, 8, 60, 26, 3.2f)
                .Outside(south: At(55), north: At(43), west: At(12))
                .InnerX(17, 38, 60, 44, 55).InnerZ(49, 8, 17, 11).InnerZ(49, 17, 26, 21));
            m.Buildings.Add(new PlanBuilding("보일러실", PlanLook.Metal, 36, 48, 52, 62, 4.5f)
                .Outside(south: At(new PlanDoor(44, 3.5f)), west: At(57)));
            m.Buildings.Add(new PlanBuilding("구급차 차고", PlanLook.Metal, -66, 22, -50, 38, 4.5f)
                .Outside(south: At(new PlanDoor(-58, 3.5f)), east: At(new PlanDoor(30, 3.5f))));
            m.Buildings.Add(new PlanBuilding("세탁동", PlanLook.Brick, -62, -50, -44, -36, 3.2f)
                .Outside(south: At(-49), north: At(-57), east: At(-46)).InnerZ(-53, -50, -36, -40));
            m.Buildings.Add(new PlanBuilding("추모 예배당", PlanLook.Chapel, 42, -56, 56, -36, 5f)
                .Outside(north: At(new PlanDoor(49, 3.5f)), west: At(-52), east: At(-42)));
            m.Buildings.Add(new PlanBuilding("경비실", PlanLook.Brick, 8, -66, 15, -59, 3f)
                .Outside(north: At(10), east: At(-62.5f)));

            // ── 본관 안 ──
            Put(m, PlanProp.Bench, 0, -38, 18, -38, 21, -33, 18, -33, 21);                       // 대기실
            Put(m, PlanProp.Counter, 0, -14, 23);                                               // 로비 접수대
            Put(m, PlanProp.Pillar, 0, -21, 20, -7, 20);
            Put(m, PlanProp.Bench, 90, -24, 17, -4, 17);
            Put(m, PlanProp.Shelf, 90, 5, 18, 9, 18, 5, 23.5f, 9, 23.5f);                         // 약제실
            Put(m, PlanProp.Bed, 0, -39.5f, 44.4f, -36.5f, 44.4f, -33.5f, 44.4f, -30.5f, 44.4f, -39.5f, 34.1f, -31, 34.1f); // 서쪽 병동
            Put(m, PlanProp.Bed, 90, -15.4f, 35, -15.4f, 38, -15.4f, 41, -15.4f, 44, -26.6f, 35, -26.6f, 38);               // 동쪽 병동
            Put(m, PlanProp.OpTable, 0, -7, 40);                                                // 수술실
            Put(m, PlanProp.Shelf, 0, -10.5f, 45.4f, -4.5f, 45.4f);
            Put(m, PlanProp.Shelf, 0, 5, 37, 5, 39.6f, 5, 45.4f, 9.5f, 45.4f);                     // 부품 보관실
            Put(m, PlanProp.Machine, 0, 11.5f, 35);
            Put(m, PlanProp.Bed, 90, -30, 31.7f, -12, 28.4f);                                     // 복도에 버려진 침대
            Put(m, PlanProp.Bench, 0, 2, 28.1f);

            // 대기실
            Put(m, PlanProp.Planter, 0, -41.3f, 14.8f, -28.7f, 14.8f);
            Put(m, PlanProp.Table, 0, -30, 25.6f);
            Put(m, PlanProp.Sofa, 0, -38.6f, 25.9f);
            Put(m, PlanProp.Locker, 90, -41.4f, 22);
            // 로비
            Put(m, PlanProp.Rug, 0, -14, 18);
            Put(m, PlanProp.Shelf, 0, -14, 26.9f);
            Put(m, PlanProp.Sofa, 0, -24.5f, 25.9f);
            Put(m, PlanProp.Boxes, 0, -26.8f, 26.5f);
            Put(m, PlanProp.Planter, 0, -17, 14.9f, -11, 14.9f, -27.2f, 14.8f, -0.8f, 14.8f);
            Put(m, PlanProp.Table, 0, -4, 23);
            Put(m, PlanProp.Wheelchair, 30, -18.5f, 21.3f);
            Put(m, PlanProp.Wheelchair, 200, -9.8f, 17);
            // 약제실
            Put(m, PlanProp.Counter, 90, 2.8f, 23.6f);
            Put(m, PlanProp.Desk, 90, 12.9f, 18);
            Put(m, PlanProp.Boxes, 0, 12.9f, 21);
            Put(m, PlanProp.Locker, 0, 10.3f, 27);
            // 병동 둘
            Put(m, PlanProp.Screen, 90, -38, 44.6f, -35, 44.6f, -32, 44.6f);
            Put(m, PlanProp.Locker, 90, -41.4f, 42);
            Put(m, PlanProp.Table, 0, -38, 38.5f);
            Put(m, PlanProp.Wheelchair, 60, -32.5f, 38);
            Put(m, PlanProp.Screen, 0, -15.4f, 36.5f, -15.4f, 39.5f, -15.4f, 42.5f, -26.6f, 36.5f);
            Put(m, PlanProp.Locker, 0, -24.5f, 45.5f);
            Put(m, PlanProp.Table, 0, -22, 36.8f);
            Put(m, PlanProp.Wheelchair, 340, -18.3f, 44.2f);
            // 수술실과 부품 보관실: 인형 머리와 팔다리가 놓인 선반
            Put(m, PlanProp.DollRack, 90, -13.4f, 40);
            Put(m, PlanProp.OpTable, 0, -10.3f, 41.5f);
            Put(m, PlanProp.Screen, 90, -4.2f, 40);
            Put(m, PlanProp.Desk, 0, -2.5f, 33.4f);
            Put(m, PlanProp.Locker, 90, -0.5f, 39);
            Put(m, PlanProp.DollRack, 0, 5, 42.4f);
            Put(m, PlanProp.DollRack, 90, 2.6f, 34.3f);
            Put(m, PlanProp.Boxes, 0, 13.1f, 37.2f, 13.1f, 42.6f);
            // 복도
            Put(m, PlanProp.Planter, 0, -41.2f, 28.1f, 13.2f, 28.1f);
            Put(m, PlanProp.Wheelchair, 100, -25, 28.5f);
            Put(m, PlanProp.Locker, 0, 1, 32.1f);
            Put(m, PlanProp.Boxes, 0, -38.9f, 31.6f);
            Put(m, PlanProp.Sofa, 0, -14, 31.9f);

            // ── 별채 안 ──
            Put(m, PlanProp.Bed, 0, 39, 19, 47.5f, 24.6f, 51, 24.6f, 54, 24.6f, 57, 24.6f, 39, 9.3f);
            Put(m, PlanProp.Desk, 0, 42, 9, 58.5f, 9, 53, 12.5f);
            Put(m, PlanProp.Shelf, 90, 59.4f, 20);
            Put(m, PlanProp.Tank, 0, 49, 58.5f, 49, 53);
            Put(m, PlanProp.Machine, 0, 41.5f, 60, 41, 53);
            Put(m, PlanProp.Ambulance, 0, -62.5f, 31);
            Put(m, PlanProp.Shelf, 0, -58, 37.4f, -54, 37.4f);
            Put(m, PlanProp.Machine, 90, -61, -47.5f, -61, -44.5f, -61, -41.5f);
            Put(m, PlanProp.Desk, 0, -56, -44.5f);
            Put(m, PlanProp.Shelf, 0, -50, -36.7f);
            Put(m, PlanProp.Machine, 0, -48, -42);
            Put(m, PlanProp.Bench, 0, 45.6f, -41, 45.6f, -44, 45.6f, -47, 52.4f, -41, 52.4f, -44, 52.4f, -47);
            Put(m, PlanProp.Desk, 0, 49, -53.5f, 10, -65.2f);

            // 기숙사: 북서 침실, 북동 공동 침실, 남서 부엌, 남동 거실
            Put(m, PlanProp.Rug, 0, 44, 21);
            Put(m, PlanProp.Bed, 0, 39, 22.2f);
            Put(m, PlanProp.Locker, 0, 39.4f, 25.5f);
            Put(m, PlanProp.Table, 0, 46.7f, 19.2f);
            Put(m, PlanProp.Rug, 0, 55, 21);
            Put(m, PlanProp.Table, 0, 52, 19.4f);
            Put(m, PlanProp.Sofa, 180, 58, 17.9f);
            Put(m, PlanProp.Planter, 0, 59.2f, 24.9f);
            Put(m, PlanProp.Machine, 0, 44.5f, 9, 47.2f, 9);
            Put(m, PlanProp.Table, 0, 41.5f, 14.4f);
            Put(m, PlanProp.Sofa, 0, 52, 16.2f);
            Put(m, PlanProp.Shelf, 0, 52, 8.6f);
            Put(m, PlanProp.Planter, 0, 59.3f, 12);
            // 보일러실
            Put(m, PlanProp.Locker, 90, 36.6f, 53);
            Put(m, PlanProp.Shelf, 0, 44.5f, 61.4f);
            Put(m, PlanProp.Boxes, 0, 46.6f, 60.9f);
            // 차고
            Put(m, PlanProp.Ambulance, 0, -58.4f, 32);
            Put(m, PlanProp.Boxes, 0, -65, 36.8f, -51, 36.8f);
            Put(m, PlanProp.Locker, 90, -65.5f, 27);
            Put(m, PlanProp.Bed, 90, -53.5f, 33.8f);
            // 세탁동
            Put(m, PlanProp.Boxes, 0, -61, -38, -54.1f, -37.1f);
            Put(m, PlanProp.Table, 0, -51, -44.3f);
            Put(m, PlanProp.Locker, 0, -51.6f, -49.5f);
            Put(m, PlanProp.Bench, 180, -59, -49.4f);
            // 예배당과 경비실
            Put(m, PlanProp.Rug, 90, 49, -41.3f, 49, -46.5f);
            Put(m, PlanProp.Pillar, 0, 43.3f, -49, 54.7f, -49, 43.3f, -38.5f, 54.7f, -38.5f);
            Put(m, PlanProp.Planter, 0, 46.8f, -54.8f, 51.2f, -54.8f);
            Put(m, PlanProp.Locker, 90, 8.6f, -62);

            // ── 바깥 엄폐물 ──
            Put(m, PlanProp.Car, 0, -33, 4.5f, -29, 4.5f, 0, 4.5f, 4, 4.5f, -31, -10.5f, -23, -10.5f, -3, -10.5f, 5, -10.5f);
            Put(m, PlanProp.Ambulance, 78, -8, 10.5f);
            Put(m, PlanProp.Sign, 0, -22, 10.5f);
            Put(m, PlanProp.Car, 12, 23.8f, 38, 20.2f, -38, 24, 12);
            Put(m, PlanProp.Car, 84, -30, -23.8f, 44, -20.2f, 3, -20);
            Put(m, PlanProp.Barrier, 0, 19.6f, 59, 24.4f, 57, 19.6f, -52, 24.4f, -56, -14, -3, -27, -2.5f, -4, -3.5f);
            Put(m, PlanProp.Barrier, 90, -58, -20, -56, -24, 60, -20, 58, -24, 31, -6);
            Put(m, PlanProp.Container, 0, 38, -9, 56, -8.5f, 63.5f, -6);
            Put(m, PlanProp.Container, 90, 47, -2, 47, -11.5f);
            // 인형 추모 정원: 가운데 조각상과 둘레의 묘비
            Put(m, PlanProp.Statue, 0, -57, 1);
            Put(m, PlanProp.Grave, 0, -67, -8, -63, -8, -59, -8, -55, -8, -51, -8, -47, -8, -67, 10, -63, 10, -59, 10, -55, 10, -51, 10, -47, 10);
            Put(m, PlanProp.Bench, 90, -64, 1, -50, 1);

            // 격리 구역과 정원
            Put(m, PlanProp.Boxes, 0, 52, -4.8f, 60, -7.5f);
            Put(m, PlanProp.Screen, 0, 60.2f, 1.2f, 41, -13.9f);
            Put(m, PlanProp.Planter, 0, -59, 3, -55, 3, -59, -1, -55, -1);
            Put(m, PlanProp.Wheelchair, 250, -20, 12.3f);

            m.Groves.Add(new PlanGrove(-74, -73, -44, -53, 16));
            m.Groves.Add(new PlanGrove(-41, -73, 4, -29, 34));
            m.Groves.Add(new PlanGrove(29, -73, 73, -59, 12));
            m.Groves.Add(new PlanGrove(29, -56, 40, -29, 7));
            m.Groves.Add(new PlanGrove(59, -46, 73, -29, 6));
            m.Groves.Add(new PlanGrove(-73, 49, 15, 73, 30));
            m.Groves.Add(new PlanGrove(29, 29, 73, 45, 14));
            m.Groves.Add(new PlanGrove(55, 47, 73, 73, 8));
            m.Groves.Add(new PlanGrove(62, 3, 73, 28, 5));
            m.Groves.Add(new PlanGrove(-73, -16, -40, 19, 12));

            foreach (float t in new[] { -66f, -46f, -33f, -8f, 10f, 30f, 48f, 66f }) m.Lamps.Add(new PlanPoint(27f, t));
            foreach (float t in new[] { -66f, -46f, -28f, 0f, 38f, 54f, 70f }) m.Lamps.Add(new PlanPoint(t, -17f));

            // ── 전리품 ── (자리는 고정, 물건은 판마다 다름)
            Crate(m, ContainerKind.Safe, -12.8f, 34.2f, 0, 1f, 1.5f);      // 수술실 금고
            Crate(m, ContainerKind.Weapons, -1.2f, 36, 90, 1f, 1.4f);
            Crate(m, ContainerKind.Medical, 12.8f, 15.2f, 0, 1f, 1.3f);    // 약제실
            Crate(m, ContainerKind.Medical, 12.8f, 26.2f, 180, 0.7f, 1.2f);
            Crate(m, ContainerKind.Medical, -40.8f, 39, 90);
            Crate(m, ContainerKind.Medical, -26.8f, 44.8f, 180);
            Crate(m, ContainerKind.Weapons, 12.5f, 45, 0);
            Crate(m, ContainerKind.Junk, 1.2f, 45, 0);
            Crate(m, ContainerKind.Junk, -40.8f, 26.3f, 0, 0.7f);
            Crate(m, ContainerKind.Junk, -1.2f, 25.8f, 0, 0.6f);
            Crate(m, ContainerKind.Weapons, 58.7f, 15.8f, 0);
            Crate(m, ContainerKind.Medical, 39.2f, 15.8f, 0, 0.7f);
            Crate(m, ContainerKind.Junk, 50.3f, 15.7f, 0);
            Crate(m, ContainerKind.Weapons, 38, 49.2f, 0);
            Crate(m, ContainerKind.Junk, 50.7f, 61, 0);
            Crate(m, ContainerKind.Medical, -51.2f, 23.3f, 0);
            Crate(m, ContainerKind.Junk, -64.8f, 23.3f, 0);
            Crate(m, ContainerKind.Junk, -54.2f, -48.8f, 0);
            Crate(m, ContainerKind.Weapons, -45.2f, -37.2f, 0, 0.7f);
            Crate(m, ContainerKind.Safe, 54.8f, -54.8f, 180, 0.35f);       // 예배당 헌금함 (가끔)
            Crate(m, ContainerKind.Weapons, 43.4f, -55.2f, 0, 0.7f);
            Crate(m, ContainerKind.Weapons, 13.7f, -65.2f, 0, 0.6f);
            Crate(m, ContainerKind.Weapons, 42, -5.5f, 90);                // 격리 구역
            Crate(m, ContainerKind.Medical, 60, -12, 0);
            Crate(m, ContainerKind.Junk, 52.5f, 0.5f, 20, 0.7f);
            Crate(m, ContainerKind.Junk, -35, -4, 0, 0.6f);
            Crate(m, ContainerKind.Junk, 16, 50, 30, 0.6f);
            Crate(m, ContainerKind.Junk, -57, 5, 0, 0.6f);

            foreach (var (x, z) in new[] { (-32f, -64f), (69f, 36f), (-28f, 62f), (-71f, 14f) }) m.CacheSpots.Add(new PlanPoint(x, z));
            foreach (var (x, z) in new[] { (-6f, -58f), (32f, 34f), (-46f, 20f), (70f, -34f) }) m.RescueSpots.Add(new PlanPoint(x, z));

            // ── 적 ──
            m.EliteSpot = new PlanPoint(-7, 36.5f);
            foreach (var (x, z) in new[]
            {
                (-14f, 18f), (-35f, 24f), (7f, 21f), (-22f, 30f), (4f, 30.5f), (-35f, 39f), (-21f, 40f), (9f, 42f),   // 본관
                (-20f, -5f), (0f, -1f), (-10f, 52f), (-40f, 55f), (45f, 13f), (55f, 21f), (43.5f, 21f), (44f, 55f),    // 앞뒤 마당, 기숙사, 보일러실
                (-55f, 27f), (-56f, -40f), (-48f, -46f), (49f, -50f), (49f, -39f), (12f, -62f), (-52f, 5f), (-61f, -3f), // 차고, 세탁동, 예배당, 정원
                (42f, -13f), (59.5f, -2f), (22f, 52f), (22f, -46f), (52f, -22f), (-42f, -22f), (62f, 39f), (-20f, -48f), (33f, -40f), (32f, 24f),
            }) m.EnemySpots.Add(new PlanPoint(x, z));

            // ── 탈출구 ── (자리는 고정, 출발 자리에 따라 열리는 곳이 정해져 있다)
            Exit(m, "north", "북쪽 구급차 진입로", 22, 68);
            Exit(m, "south", "남쪽 정문", 22, -68);
            Exit(m, "east", "동쪽 검문소", 68, -22);
            Exit(m, "west", "서쪽 산책로", -68, -22);
            Exit(m, "chapel", "예배당 지하 통로", 64, -51).Toll = true;
            Exit(m, "drain", "좁은 배수관", -67, 47).NoBackpack = true;
            Spawn(m, -62, -65, "north", "east", "chapel");
            Spawn(m, 62, -67, "north", "west", "drain");
            Spawn(m, -62, 66, "south", "east", "chapel");
            Spawn(m, 66, 60, "south", "west", "drain");

            m.Labels.Add(new PlanLabel("병원 본관", -14, 30));
            m.Labels.Add(new PlanLabel("기숙사", 49, 17));
            m.Labels.Add(new PlanLabel("보일러실", 44, 55));
            m.Labels.Add(new PlanLabel("차고", -58, 30));
            m.Labels.Add(new PlanLabel("세탁동", -53, -43));
            m.Labels.Add(new PlanLabel("예배당", 49, -46));
            m.Labels.Add(new PlanLabel("경비실", 11.5f, -62.5f));
            m.Labels.Add(new PlanLabel("추모 정원", -57, 1));
            m.Labels.Add(new PlanLabel("격리 구역", 50, -7));
            m.Labels.Add(new PlanLabel("주차장", -14, -4));
            return m;
        }

        /// <summary>같은 물건을 여러 자리에 놓는다 (x, z 를 번갈아 적는다).</summary>
        static void Put(MapPlan m, PlanProp kind, float yaw, params float[] xz)
        {
            for (int i = 0; i + 1 < xz.Length; i += 2) m.Items.Add(new PlanItem(kind, xz[i], xz[i + 1], yaw));
        }

        static void Crate(MapPlan m, ContainerKind kind, float x, float z, float yaw, float chance = 0.85f, float richness = 1f)
            => m.Crates.Add(new PlanCrate(kind, x, z, yaw, chance, richness));

        static PlanExit Exit(MapPlan m, string id, string name, float x, float z)
        {
            var e = new PlanExit { Id = id, Name = name, At = new PlanPoint(x, z) };
            m.Exits.Add(e);
            return e;
        }

        static void Spawn(MapPlan m, float x, float z, params string[] exits)
            => m.Spawns.Add(new PlanSpawn { At = new PlanPoint(x, z), OpenExits = exits });
    }
}
