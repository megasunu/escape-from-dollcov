using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 녹슨 항구의 설계도. 남쪽은 바다와 잔교 둘, 그 뒤로 크레인이 선 부두와 컨테이너 야적장,
    /// 가운데 큰길을 끼고 관제동과 창고, 북쪽에 상가와 선원 숙소가 있다.
    /// </summary>
    public static class PortPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 3407, OpenSea = true };

            // ── 바다와 부두 바닥 ──
            m.Paved.Add(new PlanRoad(-75, -75, 75, 46, false));
            m.Waters.Add(new PlanRoad(-75, -73.5f, -52, -50));
            m.Waters.Add(new PlanRoad(-40, -73.5f, 30, -50));
            m.Waters.Add(new PlanRoad(42, -73.5f, 75, -50));
            m.Waters.Add(new PlanRoad(-75, -75, 75, -73.5f));

            m.Roads.Add(new PlanRoad(-75, -14, 75, -6));
            m.Roads.Add(new PlanRoad(0, -6, 8, 75));
            m.Roads.Add(new PlanRoad(8, 46, 40, 51, false));     // 상가 앞마당
            m.Roads.Add(new PlanRoad(-38, 43, 0, 47, false));    // 숙소 앞

            // ── 정박한 배와 크레인 ──
            Put(m, PlanProp.Ship, 0, -5, -57);
            Put(m, PlanProp.Boat, 0, 44.5f, -65, -38, -66);
            Put(m, PlanProp.Boat, 20, -56, -58);
            Crane(m, -19, -44);
            Crane(m, 10, -44);
            foreach (float x in new[] { -34f, -26f, -11f, 2f, 18f, 26f, 50f, 60f, -58f, -66f }) Put(m, PlanProp.Bollard, 0, x, -49.2f);
            foreach (float z in new[] { -56f, -64f }) Put(m, PlanProp.Bollard, 0, -51.3f, z, -40.7f, z, 30.7f, z, 41.3f, z);

            // ── 남쪽 야적장: 두 줄 사이로 골목 ──
            Row(m, -42, -32.5f, "1221"); Row(m, -27, -32.5f, "121"); Row(m, -14, -32.5f, "2112"); Row(m, 1, -32.5f, "112");
            Row(m, 15, -32.5f, "1212"); Row(m, 29, -32.5f, "211"); Row(m, 43, -32.5f, "1122"); Row(m, 56, -32.5f, "121");
            Row(m, -48, -20.5f, "112"); Row(m, -34, -20.5f, "2121"); Row(m, -20, -20.5f, "121"); Row(m, -7, -20.5f, "1221");
            Row(m, 8, -20.5f, "211"); Row(m, 22, -20.5f, "1121"); Row(m, 36, -20.5f, "212"); Row(m, 50, -20.5f, "1211");
            Put(m, PlanProp.Container, 90, -23, -26.5f, 8, -26.5f, 34, -26.5f);
            // ── 북서·북동 야적장 ──
            Row(m, -44, 27, "1212"); Row(m, -30, 27, "121"); Row(m, -15, 27, "2112");
            Row(m, -46, 39, "211"); Row(m, -32, 39, "1121"); Row(m, -17, 39, "112");
            Row(m, 18, 27, "1211"); Row(m, 33, 27, "212"); Row(m, 48, 27, "1121");
            Row(m, 16, 39, "121"); Row(m, 30, 39, "2112"); Row(m, 44, 39, "112"); Row(m, 56, 39, "121");
            Put(m, PlanProp.Container, 90, -38, 33, -22, 33, 26, 33, 41, 33);

            Control(m);
            Warehouse(m, "제1창고", 14, 0, false);
            Warehouse(m, "제2창고", -60, 0, true);
            ColdStore(m);
            Substation(m);
            Arcade(m);
            Dorm(m);
            GuardHouse(m);

            // ── 바깥 엄폐물 ──
            Put(m, PlanProp.Car, 88, -30, -12.3f, 24, -7.8f, 46, -12.2f);
            Put(m, PlanProp.Car, 4, 1.6f, 34, 6.4f, 52, 12, 48.4f);
            Put(m, PlanProp.Forklift, 40, -30, -40, 22, -40.5f, -66, 6);
            Put(m, PlanProp.Forklift, 200, 11, 32.6f, 40, 9);
            Put(m, PlanProp.Boxes, 0, -46, -40, -44.6f, -40.4f, 38, -39, 60, -44, -36, -46, 34, -54, -43, -58, 10.5f, 20, -30, 3, -29.8f, 12, 66, 21);
            Put(m, PlanProp.Container, 90, 34, -46, -58, -42);
            Put(m, PlanProp.Barrier, 90, 60, -8, 58, -12, -60, -8, -58, -12);
            Put(m, PlanProp.Barrier, 0, 2, 60, 6, 57, -46, -52, 36, -52.5f, 2, 2.5f);

            m.Groves.Add(new PlanGrove(-74, 48, -40, 74, 11));
            m.Groves.Add(new PlanGrove(42, 48, 74, 74, 10));
            m.Groves.Add(new PlanGrove(-36, 64, -2, 74, 5));
            m.Groves.Add(new PlanGrove(10, 68, 40, 74, 4));

            foreach (var (x, z) in new[]
            {
                (-52f, -15.2f), (-13.5f, -15.4f), (15f, -15.4f), (43f, -15.4f), (62f, -15.4f), (-28f, -4.8f), (10f, -4.8f), (40f, -4.8f),
                (-38f, -48f), (-4f, -48f), (28f, -48f), (-50.5f, -70f), (31.5f, -60f), (-1.2f, 20f), (9.2f, 44f), (-52f, 20.5f), (62f, 33f), (-8f, 33f),
            }) m.Lamps.Add(new PlanPoint(x, z));
            m.PoleLines.Add((new PlanPoint(-0.8f, 50), new PlanPoint(-0.8f, 74)));

            // ── 바깥 전리품 ──
            Crate(m, ContainerKind.Weapons, -34.5f, -30, 0);
            Crate(m, ContainerKind.Junk, -21, -31, 0);
            Crate(m, ContainerKind.Junk, 7.3f, -31, 0);
            Crate(m, ContainerKind.Weapons, 22.7f, -33, 0, 0.7f);
            Crate(m, ContainerKind.Junk, 50.2f, -31, 0);
            Crate(m, ContainerKind.Medical, 14.5f, -20, 0, 0.7f);
            Crate(m, ContainerKind.Junk, -26.3f, -20, 0, 0.7f);
            Crate(m, ContainerKind.Weapons, 42, -19, 0, 0.7f);
            Crate(m, ContainerKind.Weapons, -23, 27, 0);
            Crate(m, ContainerKind.Junk, -40, 40, 0);
            Crate(m, ContainerKind.Medical, -24.5f, 40, 0, 0.7f);
            Crate(m, ContainerKind.Junk, 26, 28, 0);
            Crate(m, ContainerKind.Weapons, 37.7f, 40, 0);
            Crate(m, ContainerKind.Junk, 50, 38, 0, 0.7f);
            Crate(m, ContainerKind.Weapons, 40, -70, 0);                 // 동쪽 잔교 끝
            Crate(m, ContainerKind.Junk, -41.5f, -70.5f, 0);
            Crate(m, ContainerKind.Medical, 3, -46.5f, 0, 0.7f);

            foreach (var (x, z) in new[] { (-70f, -30f), (66f, -26f), (-48f, 52f), (52f, 54f) }) m.CacheSpots.Add(new PlanPoint(x, z));
            foreach (var (x, z) in new[] { (-70f, 26f), (42f, 60f), (62f, -40f), (-6f, 44.5f) }) m.RescueSpots.Add(new PlanPoint(x, z));

            // ── 적 ──
            foreach (var (x, z) in new[]
            {
                (-35f, -26.5f), (-10f, -26.5f), (20f, -26.5f), (46f, -26.5f), (-48f, -26.5f), (-28f, -38f), (-3f, -38.5f), (30f, -38f), (54f, -39f),
                (-16f, -47.5f), (22f, -47f), (-46f, -45f), (36f, -58f), (-46f, -56f), (-40f, -10f), (-8f, -10f), (30f, -10f), (52f, -9.5f),
                (-46f, 33f), (-30f, 33f), (-12f, 33f), (18f, 33f), (34f, 33f), (50f, 33f), (4f, 28f), (4f, 46f), (4f, 12f), (-27f, 7f), (40f, 14f),
                (64f, 42f), (-54f, 44f), (40f, 54f), (-44f, 60f), (-8f, 56f), (-68f, 14f), (68f, 10f), (26f, 49f), (54f, 48f),
            }) m.EnemySpots.Add(new PlanPoint(x, z));

            // ── 탈출구 ──
            Exit(m, "north", "북쪽 화물 출입문", 4, 68);
            Exit(m, "west", "서쪽 해안 도로", -68, -10);
            Exit(m, "east", "동쪽 검문소", 68, -10);
            Exit(m, "boat", "잔교의 작은 배", 36, -67);
            Exit(m, "smuggler", "밀수꾼의 뒷길", -68, -44).Toll = true;
            Exit(m, "drain", "좁은 배수관", 68, 34).NoBackpack = true;
            Spawn(m, -66, 64, "east", "boat", "drain");
            Spawn(m, 66, 64, "west", "boat", "smuggler");
            Spawn(m, 68, -45, "north", "west", "smuggler");
            Spawn(m, -46, -69, "north", "east", "drain");

            m.Labels.Add(new PlanLabel("관제동", -13, 8));
            m.Labels.Add(new PlanLabel("제1창고", 25, 9));
            m.Labels.Add(new PlanLabel("제2창고", -49, 9));
            m.Labels.Add(new PlanLabel("냉동 창고", 53, 8));
            m.Labels.Add(new PlanLabel("변전소", -61, 35));
            m.Labels.Add(new PlanLabel("폐허 상가", 26, 59));
            m.Labels.Add(new PlanLabel("선원 숙소", -25, 55));
            m.Labels.Add(new PlanLabel("경비실", -62, -19));
            m.Labels.Add(new PlanLabel("화물선", -5, -57));
            m.Labels.Add(new PlanLabel("하역 부두", -4, -44));
            return m;
        }

        /// <summary>나란히 붙은 컨테이너 한 줄. levels 의 글자마다 한 채이고, 2 는 두 층으로 쌓은 것.</summary>
        static void Row(MapPlan m, float x, float z, string levels)
        {
            for (int i = 0; i < levels.Length; i++)
                Put(m, levels[i] == '2' ? PlanProp.ContainerStack : PlanProp.Container, 0, x + (i - (levels.Length - 1) * 0.5f) * 2.6f, z);
        }

        /// <summary>부두 크레인: 다리 넷은 막고 그 사이로는 지나다닌다.</summary>
        static void Crane(MapPlan m, float x, float z)
        {
            Put(m, PlanProp.Crane, 0, x, z);
            Put(m, PlanProp.CraneLeg, 0, x - 3.5f, z - 2.5f, x + 3.5f, z - 2.5f, x - 3.5f, z + 2.5f, x + 3.5f, z + 2.5f);
        }

        /// <summary>관제동: 북서쪽 관제실에 금고와 정예 인형.</summary>
        static void Control(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("관제동", PlanLook.Office, -22, 0, -4, 16, 3.6f)
                .Outside(south: At(new PlanDoor(-13, 3f)), north: At(-18.5f), west: At(4), east: At(4))
                .InnerX(8, -22, -4, -17, -7).InnerZ(-12, 8, 16, 13));
            Put(m, PlanProp.Counter, 0, -13, 5);
            Put(m, PlanProp.Desk, 180, -19.8f, 0.9f, -16.8f, 0.9f, -6.2f, 0.9f);
            Put(m, PlanProp.Locker, 0, -20.6f, 7.5f);
            Put(m, PlanProp.Sofa, 0, -13.8f, 7.3f);
            Put(m, PlanProp.Bookshelf, 0, -10.6f, 7.6f);
            Put(m, PlanProp.Planter, 0, -4.7f, 7.3f, -9.6f, 0.7f);
            // 관제실
            Put(m, PlanProp.Machine, 180, -14.6f, 15);
            Put(m, PlanProp.Desk, 90, -21.3f, 13.8f, -21.3f, 11.8f, -21.3f, 9.8f);
            Put(m, PlanProp.Table, 0, -14.4f, 9.6f);
            // 무전실
            Put(m, PlanProp.Desk, 0, -8, 15.3f, -6, 15.3f);
            Put(m, PlanProp.Shelf, 0, -10.4f, 15.5f);
            Put(m, PlanProp.Table, 0, -8.6f, 11.6f);
            Crate(m, ContainerKind.Safe, -12.8f, 14.9f, 0, 1f, 1.5f);
            Crate(m, ContainerKind.Weapons, -4.8f, 12, 90, 1f, 1.2f);
            Crate(m, ContainerKind.Medical, -11.3f, 8.8f, 0);
            Crate(m, ContainerKind.Junk, -4.8f, 1, 0);
            m.EliteSpot = new PlanPoint(-17.5f, 11.8f);
            foreach (var (x, z) in new[] { (-9f, 2.8f), (-18f, 3.6f), (-6f, 10.5f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        /// <summary>큰 창고 (22x18). flip 이면 좌우를 뒤집는다.</summary>
        static void Warehouse(MapPlan m, string name, float x0, float z0, bool flip)
        {
            float X(float u) => x0 + (flip ? 22 - u : u);
            float Z(float v) => z0 + v;
            void P(PlanProp k, float yaw, float u, float v) => Put(m, k, flip ? -yaw : yaw, X(u), Z(v));
            PlanDoor[] a = At(new PlanDoor(Z(9), 3.5f)), b = At(Z(13));
            m.Buildings.Add(new PlanBuilding(name, PlanLook.Metal, x0, z0, x0 + 22, z0 + 18, 4.8f)
                .Outside(south: At(new PlanDoor(X(6), 4f)), north: At(new PlanDoor(X(16), 3.5f)), west: flip ? b : a, east: flip ? a : b));
            P(PlanProp.Shelf, 0, 10, 12.2f); P(PlanProp.Shelf, 0, 12.4f, 12.2f);
            P(PlanProp.Shelf, 0, 10, 15); P(PlanProp.Shelf, 0, 12.4f, 15);
            P(PlanProp.Shelf, 0, 4, 13); P(PlanProp.Shelf, 0, 4, 15.4f);
            P(PlanProp.Container, 0, 18.6f, 5);
            P(PlanProp.Container, 90, 12.6f, 2.2f);
            P(PlanProp.Forklift, 70, 13, 7.6f);
            P(PlanProp.Boxes, 0, 1, 1.2f); P(PlanProp.Boxes, 0, 1, 16.8f); P(PlanProp.Boxes, 0, 2.4f, 1);
            P(PlanProp.Boxes, 0, 20.9f, 16.8f); P(PlanProp.Boxes, 0, 7.6f, 8.6f); P(PlanProp.Boxes, 0, 20.9f, 10);
            Crate(m, ContainerKind.Weapons, X(7), Z(17.2f), 0);
            Crate(m, ContainerKind.Junk, X(21.2f), Z(1), 0);
            Crate(m, ContainerKind.Medical, X(8.6f), Z(1), 0, 0.8f);
            Crate(m, ContainerKind.Junk, X(11.2f), Z(13.6f), 0, 0.7f);
            foreach (var (u, v) in new[] { (6f, 6f), (16f, 10f) }) m.EnemySpots.Add(new PlanPoint(X(u), Z(v)));
        }

        static void ColdStore(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("냉동 창고", PlanLook.Factory, 44, 0, 62, 16, 4.4f)
                .Outside(south: At(57.5f), north: At(50), west: At(new PlanDoor(8, 3.5f))).InnerZ(53, 0, 16, 5, 12));
            Put(m, PlanProp.Shelf, 0, 47, 2.4f, 50, 2.4f, 47, 4.8f, 47, 12, 47, 14.4f);
            Put(m, PlanProp.DollRack, 90, 50.6f, 8.6f);
            Put(m, PlanProp.Tank, 0, 60.2f, 14.2f);
            Put(m, PlanProp.Machine, 0, 56.6f, 14.9f);
            Put(m, PlanProp.Fridge, 90, 61.5f, 4, 61.5f, 5, 61.5f, 6);
            Put(m, PlanProp.OpTable, 0, 57.5f, 8);
            Put(m, PlanProp.Boxes, 0, 60.9f, 1.1f, 54.2f, 1.2f);
            Crate(m, ContainerKind.Weapons, 54, 8.4f, 0);
            Crate(m, ContainerKind.Medical, 61.2f, 10.4f, 0, 1f, 1.2f);
            Crate(m, ContainerKind.Junk, 45, 15.2f, 0);
            Crate(m, ContainerKind.Junk, 45, 0.9f, 0, 0.7f);
            foreach (var (x, z) in new[] { (48.5f, 7.6f), (57f, 4.5f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void Substation(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("변전소", PlanLook.Office, -66, 30, -56, 40, 3.4f)
                .Outside(south: At(-61), east: At(33)));
            Put(m, PlanProp.Machine, 0, -64.6f, 38.6f, -61.2f, 38.6f);
            Put(m, PlanProp.Machine, 90, -64.9f, 34.8f);
            Put(m, PlanProp.Locker, 90, -56.5f, 37);
            Crate(m, ContainerKind.Weapons, -57.4f, 39.2f, 0);
            Crate(m, ContainerKind.Junk, -65.2f, 31, 0);
            m.EnemySpots.Add(new PlanPoint(-60, 35));
        }

        /// <summary>폐허 상가: 옷가게, 식당, 잡화점.</summary>
        static void Arcade(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("폐허 상가", PlanLook.Shop, 14, 52, 38, 66, 3.6f)
                .Outside(south: At(18, 26, 34), north: At(26), east: At(55)).InnerZ(22, 52, 66, 62).InnerZ(30, 52, 66, 62));
            Put(m, PlanProp.Wardrobe, 0, 15.2f, 65.5f, 17.2f, 65.5f);
            Put(m, PlanProp.DollRack, 90, 14.5f, 57.5f);
            Put(m, PlanProp.Rug, 90, 18.2f, 57);
            Put(m, PlanProp.Desk, 0, 20, 65.2f);
            Put(m, PlanProp.Screen, 0, 16.5f, 61.6f);
            Put(m, PlanProp.Kitchen, 270, 22.6f, 57.6f);
            Put(m, PlanProp.Fridge, 0, 29.3f, 65.4f);
            Put(m, PlanProp.Table, 0, 25.7f, 57, 28.2f, 59, 28.2f, 54.8f);
            Put(m, PlanProp.Shelf, 0, 33.4f, 57.6f, 33.4f, 60, 32.4f, 65.4f);
            Put(m, PlanProp.Counter, 90, 36.7f, 61);
            Crate(m, ContainerKind.Medical, 14.8f, 53, 0);
            Crate(m, ContainerKind.Junk, 23, 65.1f, 0);
            Crate(m, ContainerKind.Weapons, 37.2f, 65.1f, 0);
            Crate(m, ContainerKind.Junk, 31, 53, 0);
            foreach (var (x, z) in new[] { (19f, 60.5f), (26f, 60f), (34.5f, 62.2f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void Dorm(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("선원 숙소", PlanLook.Brick, -36, 48, -14, 62, 3.2f)
                .Outside(south: At(-25), north: At(-17.5f), west: At(51.5f), east: At(51.5f))
                .InnerX(55, -36, -14, -32, -25, -17).InnerZ(-28, 55, 62).InnerZ(-21, 55, 62));
            Put(m, PlanProp.Kitchen, 180, -33.4f, 48.6f);
            Put(m, PlanProp.Fridge, 180, -31.6f, 48.6f);
            Put(m, PlanProp.Table, 0, -29.6f, 51.6f, -21, 50.8f);
            Put(m, PlanProp.Rug, 0, -20, 51.4f);
            Put(m, PlanProp.Bookshelf, 0, -21.4f, 54.6f);
            Put(m, PlanProp.Sofa, 180, -17.6f, 48.8f);
            Put(m, PlanProp.Bed, 0, -35.3f, 60.7f, -32.6f, 60.7f, -29, 60.7f, -27.2f, 60.7f, -21.8f, 60.7f, -20.2f, 60.7f, -14.7f, 60.7f);
            Put(m, PlanProp.Locker, 0, -29.3f, 55.5f);
            Put(m, PlanProp.Desk, 0, -24.5f, 61.3f);
            Put(m, PlanProp.Locker, 90, -14.5f, 57.8f);
            Crate(m, ContainerKind.Junk, -35.2f, 56, 0);
            Crate(m, ContainerKind.Medical, -21.9f, 56.2f, 0);
            Crate(m, ContainerKind.Weapons, -27.2f, 56, 0, 0.7f);
            foreach (var (x, z) in new[] { (-25.5f, 51.5f), (-31.5f, 58f), (-17.5f, 58.5f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void GuardHouse(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("경비실", PlanLook.Brick, -66, -22, -58, -16, 3f)
                .Outside(north: At(-62), east: At(-18.5f)));
            Put(m, PlanProp.Desk, 180, -64, -21.3f);
            Put(m, PlanProp.Locker, 0, -60.6f, -21.6f);
            Crate(m, ContainerKind.Junk, -65.2f, -17, 0);
        }
    }
}
