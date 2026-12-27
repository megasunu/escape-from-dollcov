using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 안개 숲 연구소의 설계도. 가운데 인형 연구소와 온실을 흙길이 둘러싸고,
    /// 숲 곳곳에 오두막 일곱 채와 망루, 남동쪽에 저수지, 남쪽에 야영지가 있다.
    /// </summary>
    public static class WoodsPlan
    {
        /// <summary>한 변 150m 구역 조각 (가운데가 0). 출발·탈출구는 큰 지도가 정한다.</summary>
        internal static MapPlan District()
        {
            var m = new MapPlan { LookSeed = 6113 };

            // ── 흙길 ──
            Trail(m, -75, -12, 75, -7);
            Trail(m, -34, -7, -29, 75);
            Trail(m, 32, -7, 37, 75);
            Trail(m, 4, -75, 9, -12);
            Trail(m, -29, 36, 32, 40);
            Trail(m, -56, -32, 4, -28);
            m.Paved.Add(new PlanRoad(-18, -7, 18, 0, false));           // 연구소 앞마당
            m.Waters.Add(new PlanRoad(42, -46, 62, -27));
            m.PoleLines.Add((new PlanPoint(38.4f, -4), new PlanPoint(38.4f, 74)));

            Lab(m);
            Greenhouse(m);
            PumpHouse(m);
            Cabin(m, "목수의 오두막", -58, 20, true, ContainerKind.Weapons, true);
            Cabin(m, "사냥꾼 오두막", -62, 50, true, ContainerKind.Weapons);
            Cabin(m, "북쪽 오두막", -8, 48, false, ContainerKind.Junk);
            Cabin(m, "산지기 오두막", 48, 44, false, ContainerKind.Weapons);
            Cabin(m, "동쪽 오두막", 50, 6, false, ContainerKind.Medical);
            Cabin(m, "나무꾼 오두막", -60, -46, true, ContainerKind.Junk);
            Cabin(m, "약초꾼 오두막", 22, -56, false, ContainerKind.Medical);

            // ── 망루 ──
            Put(m, PlanProp.WatchTower, 0, -44, -20, 44, 26, 17, 45, -14, -23, 66, -20);
            Put(m, PlanProp.WatchTower, 90, -44, 42);

            // ── 야영지 ──
            Put(m, PlanProp.Tent, 25, -23, -47);
            Put(m, PlanProp.Tent, -20, -9, -47);
            Put(m, PlanProp.Tent, 100, -22, -57);
            Put(m, PlanProp.Campfire, 0, -15, -52);
            Put(m, PlanProp.FallenTree, 5, -14, -55.4f);

            // ── 벌목장과 바깥 엄폐물 ──
            Put(m, PlanProp.LogPile, 0, 44, 34, 44, 36.6f, 50, 34.5f);
            Put(m, PlanProp.LogPile, 90, -44.5f, 24, -23, 30, 57, -58);
            Put(m, PlanProp.LogPile, 20, -40, -40, 14, -40);
            Put(m, PlanProp.FallenTree, 35, -42, 8, 22, 30, 52, 62, -20, 62, -36, -52, 38, -62);
            Put(m, PlanProp.FallenTree, 120, -66, 38, -22, 12, 64, 28, 18, -22, -64, -22, 10, 66);
            Put(m, PlanProp.Rock, 0, -40, 32, -50, 10, -64, 12, -68, 30, -42, 56, -46, 66, -22, 50, -16, 31, 8, 30, 12, 60, 24, 58, 24, 68,
                44, 14, 46, 60, 66, 36, 64, 54, 68, 4, 42, 2, -22, -2, -50, -4, -66, -4,
                -26, -18, -4, -20, -52, -18, -42, -58, -58, -58, -30, -66, -8, -66, -4, -38, 14, -30, 24, -34, 36, -20, 38, -54, 48, -52, 14, -64, 56, -68);
            Put(m, PlanProp.Car, 84, 14, -9);
            Put(m, PlanProp.Car, 8, -31.8f, 44);
            Put(m, PlanProp.Ambulance, 90, -11, -4);
            Put(m, PlanProp.Barrier, 0, 6, -1.6f, 6.5f, -58);
            Put(m, PlanProp.Barrier, 90, -60, -8.4f, 58, -10.6f);
            Put(m, PlanProp.Boxes, 0, 16.6f, -2, 15.4f, -2.6f, 45, -24.5f);
            Put(m, PlanProp.Boat, 90, 57, -30);

            m.Groves.Add(new PlanGrove(-74, -5, -36, 74, 46));
            m.Groves.Add(new PlanGrove(-27, 22, 30, 74, 34));
            m.Groves.Add(new PlanGrove(40, -5, 74, 74, 40));
            m.Groves.Add(new PlanGrove(-74, -74, 2, -14, 56));
            m.Groves.Add(new PlanGrove(11, -74, 74, -14, 32));
            m.Groves.Add(new PlanGrove(-27, -5, -20, 21, 5));

            // ── 바깥 전리품 ──
            Crate(m, ContainerKind.Weapons, -41.6f, -19, 20);
            Crate(m, ContainerKind.Weapons, 46.4f, 27, 10, 0.8f);
            Crate(m, ContainerKind.Junk, 19.4f, 45, 0, 0.8f);
            Crate(m, ContainerKind.Junk, -11.6f, -23, 0, 0.8f);
            Crate(m, ContainerKind.Weapons, -44, 44.6f, 0, 0.8f);
            Crate(m, ContainerKind.Weapons, 66, -17.6f, 0, 0.8f);
            Crate(m, ContainerKind.Junk, -19.5f, -51.5f, 30);
            Crate(m, ContainerKind.Medical, -11, -51, 0, 0.7f);
            Crate(m, ContainerKind.Junk, 47, 36.4f, 0);
            Crate(m, ContainerKind.Medical, -14.4f, -1.6f, 0);
            Crate(m, ContainerKind.Junk, 40, -48, 0, 0.7f);

            foreach (var (x, z) in new[] { (-66f, -30f), (64f, 20f), (-18f, 68f), (30f, -66f) }) m.CacheSpots.Add(new PlanPoint(x, z));
            foreach (var (x, z) in new[] { (-68f, 20f), (66f, 44f), (-34f, -46f), (0f, 9.5f) }) m.RescueSpots.Add(new PlanPoint(x, z));

            // ── 적 ──
            foreach (var (x, z) in new[]
            {
                (-41.4f, -21.5f), (41.4f, 24f), (14.4f, 43.6f), (-16.6f, -24.5f), (63.4f, -21.5f), (-41.4f, 41f),          // 망루 곁
                (0f, -4f), (-16f, -9.5f), (26f, -9.5f), (-31.5f, 6f), (-31.5f, 24f), (34.5f, 10f), (34.5f, 30f), (0f, 38f), (20f, 38f),
                (6.5f, -26f), (6.5f, -44f), (-24f, -30f), (-44f, -30f), (-15.5f, -48.6f), (40f, -24.5f), (39f, -36f), (52f, -9.5f), (-50f, -9.5f),
                (-44f, 16f), (-66f, 4f), (46f, 40f), (62f, 0f), (-18f, 44f), (8f, 58f), (-48f, 36f), (16f, -46f), (30f, -40f), (-24f, 4f), (24f, 24f), (-4f, 26f),
            }) m.EnemySpots.Add(new PlanPoint(x, z));


            m.Labels.Add(new PlanLabel("인형 연구소", 0, 10));
            m.Labels.Add(new PlanLabel("온실", 24, 11));
            m.Labels.Add(new PlanLabel("저수지", 52, -37));
            m.Labels.Add(new PlanLabel("펌프장", 52, -19));
            m.Labels.Add(new PlanLabel("야영지", -15, -48));
            m.Labels.Add(new PlanLabel("벌목장", 46, 32));
            m.Labels.Add(new PlanLabel("목수의 오두막", -52, 24));
            m.Labels.Add(new PlanLabel("사냥꾼 오두막", -56, 54));
            m.Labels.Add(new PlanLabel("북쪽 오두막", -2, 52));
            m.Labels.Add(new PlanLabel("산지기 오두막", 54, 48));
            m.Labels.Add(new PlanLabel("동쪽 오두막", 56, 10));
            m.Labels.Add(new PlanLabel("나무꾼 오두막", -54, -42));
            m.Labels.Add(new PlanLabel("약초꾼 오두막", 28, -52));
            return m;
        }

        /// <summary>연구소: 현관과 사무실, 뒤로 실험실(금고와 정예)·격리실·표본실.</summary>
        internal static void Lab(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("인형 연구소", PlanLook.Lab, -14, 0, 14, 20, 3.8f)
                .Outside(south: At(new PlanDoor(0, 3f)), north: At(10), west: At(3.5f), east: At(3.5f))
                .InnerX(7, -14, 14, -9, 0, 9).InnerZ(6, 0, 7, 3.5f).InnerZ(-5, 7, 20, 16).InnerZ(5, 7, 20, 11));
            Put(m, PlanProp.Counter, 0, -4, 4.4f);
            Put(m, PlanProp.Sofa, 180, -10.6f, 0.8f);
            Put(m, PlanProp.Bench, 180, 3.8f, 0.7f);
            Put(m, PlanProp.Planter, 0, -13.3f, 6.3f, -13.3f, 0.8f, 5.3f, 6.3f);
            Put(m, PlanProp.Desk, 180, 8, 0.9f, 12, 0.9f);
            Put(m, PlanProp.Bookshelf, 0, 12.4f, 6.6f);
            Put(m, PlanProp.Table, 0, 9.8f, 3.6f);
            // 실험실
            Put(m, PlanProp.OpTable, 0, -9.5f, 13.6f);
            Put(m, PlanProp.Machine, 0, -11, 18.9f);
            Put(m, PlanProp.Desk, 90, -13.4f, 10, -13.4f, 12, -13.4f, 14);
            Put(m, PlanProp.Shelf, 0, -7.4f, 19.5f);
            // 격리실
            Put(m, PlanProp.Capsule, 0, -3.8f, 18.8f, -1.3f, 18.8f, 1.2f, 18.8f, 3.7f, 18.8f);
            Put(m, PlanProp.Screen, 0, 0, 14);
            Put(m, PlanProp.Machine, 180, 3.7f, 8);
            Put(m, PlanProp.Desk, 90, -4.4f, 11.6f);
            // 표본실
            Put(m, PlanProp.Shelf, 0, 12.4f, 12.4f, 12.4f, 15, 8.2f, 15, 8.2f, 17.4f);
            Put(m, PlanProp.DollRack, 90, 13.5f, 9);
            Put(m, PlanProp.Fridge, 0, 5.8f, 19.4f, 6.8f, 19.4f);
            Crate(m, ContainerKind.Safe, -13.1f, 19.1f, 0, 1f, 1.6f);
            Crate(m, ContainerKind.Medical, -4.2f, 8.1f, 0, 1f, 1.3f);
            Crate(m, ContainerKind.Weapons, 13.1f, 19, 0, 1f, 1.2f);
            Crate(m, ContainerKind.Medical, 6, 8.2f, 0);
            Crate(m, ContainerKind.Junk, 10, 0.9f, 0);
            m.EliteSpots.Add(new PlanPoint(-7.4f, 11));
            foreach (var (x, z) in new[] { (-9f, 3.6f), (2.4f, 15.6f), (10.2f, 10.4f), (3.2f, 3.6f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        internal static void Greenhouse(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("온실", PlanLook.Glasshouse, 19, 4, 29, 18, 3.4f)
                .Outside(south: At(24), north: At(24), west: At(8)));
            Put(m, PlanProp.Planter, 0, 21, 11, 21, 12.4f, 21, 13.8f, 21, 15.2f, 22.4f, 11, 22.4f, 12.4f, 22.4f, 13.8f, 22.4f, 15.2f,
                26.2f, 7, 26.2f, 8.4f, 26.2f, 9.8f, 26.2f, 12.4f, 26.2f, 13.8f, 26.2f, 15.2f, 28, 7, 28, 8.4f, 28, 9.8f, 28, 12.4f, 28, 13.8f);
            Put(m, PlanProp.Desk, 180, 20.6f, 4.8f);
            Crate(m, ContainerKind.Medical, 28, 5, 0, 1f, 1.2f);
            Crate(m, ContainerKind.Junk, 20, 17.2f, 0);
            m.EnemySpots.Add(new PlanPoint(24.2f, 11.2f));
        }

        static void PumpHouse(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("펌프장", PlanLook.Metal, 47, -22, 57, -15, 3.2f)
                .Outside(north: At(52), east: At(-18.5f)));
            Put(m, PlanProp.Machine, 180, 48.6f, -20.8f, 51.4f, -20.8f);
            Put(m, PlanProp.Locker, 90, 47.5f, -17);
            Crate(m, ContainerKind.Weapons, 54.4f, -21.2f, 0);
            Crate(m, ContainerKind.Junk, 56.2f, -15.9f, 0);
            m.EnemySpots.Add(new PlanPoint(53, -18));
        }

        /// <summary>오두막에 살던 사람의 갈래 (0~5). 자리로 정해 늘 같다: 살림집, 사냥꾼, 약초꾼, 인형 모으던 사람, 창고, 농성하던 집.</summary>
        internal static int CabinKind(float x0, float z0) => System.Math.Abs((int)System.Math.Round(x0) * 49 + (int)System.Math.Round(z0) * 41) / 7 % 6;

        /// <summary>오두막 (11x9): 한 칸 방과 침대 놓인 구석. flip 이면 좌우를 뒤집고, shop 이면 가구 만드는 작업장으로 꾸민다.</summary>
        internal static void Cabin(MapPlan m, string name, float x0, float z0, bool flip, ContainerKind best, bool shop = false)
        {
            float X(float u) => x0 + (flip ? 11 - u : u);
            void P(PlanProp k, float yaw, params float[] uv) { for (int i = 0; i + 1 < uv.Length; i += 2) Put(m, k, flip ? -yaw : yaw, X(uv[i]), z0 + uv[i + 1]); }
            var side = At(z0 + 6.4f);
            m.Buildings.Add(new PlanBuilding(name, PlanLook.Cabin, x0, z0, x0 + 11, z0 + 9, 3f)
                .Outside(south: At(X(3.5f)), west: flip ? side : null, east: flip ? null : side)
                .InnerZ(X(7), z0, z0 + 4.4f));
            // 사는 사람에 따라 속이 다르다. 늘 같은 자리는 늘 같은 모습이고, 상자와 적 자리, 문 앞은 어느 배치에서나 비어 있다
            switch (shop ? -1 : CabinKind(x0, z0))
            {
                case -1:
                    P(PlanProp.Bed, 180, 10.2f, 1.3f); P(PlanProp.Wardrobe, 180, 8.1f, 0.5f);
                    P(PlanProp.Desk, 0, 1.4f, 8.4f); P(PlanProp.Desk, 0, 3.2f, 8.4f); P(PlanProp.Boxes, 0, 0.9f, 4.6f); P(PlanProp.Bench, 0, 4, 5.2f); P(PlanProp.Bookshelf, 0, 5.6f, 8.65f);
                    break;
                case 1:   // 사냥꾼: 이층 침대와 장비함, 손질하던 작업대
                    P(PlanProp.BunkBed, 180, 10.2f, 1.3f); P(PlanProp.Locker, 180, 8.3f, 0.5f);
                    P(PlanProp.Workbench, 0, 1.9f, 8.4f); P(PlanProp.Sofa, 90, 0.75f, 5.2f); P(PlanProp.Rug, 0, 3.2f, 4.8f); P(PlanProp.Bookshelf, 0, 5.6f, 8.65f);
                    break;
                case 2:   // 약초꾼: 말린 약초 선반과 화분
                    P(PlanProp.Bed, 180, 10.2f, 1.3f); P(PlanProp.Shelf, 180, 8.35f, 0.55f);
                    P(PlanProp.Kitchen, 0, 1.7f, 8.5f); P(PlanProp.Table, 0, 1.3f, 5.2f); P(PlanProp.Planter, 0, 4.4f, 8.5f, 5.3f, 8.5f, 6.2f, 8.5f);
                    break;
                case 3:   // 인형 모으던 사람: 인형 선반과 옷걸이 인형, 풍금
                    P(PlanProp.Bed, 180, 10.2f, 1.3f); P(PlanProp.Crib, 180, 8.1f, 0.6f);
                    P(PlanProp.DollRack, 0, 1.9f, 8.55f); P(PlanProp.Mannequin, 0, 4.2f, 8.5f, 5.2f, 8.4f, 6.2f, 8.5f); P(PlanProp.Piano, 90, 0.55f, 5f); P(PlanProp.Rug, 90, 3.6f, 5.2f);
                    break;
                case 4:   // 잠자리만 남기고 창고로 쓰던 집
                    P(PlanProp.Boxes, 0, 8f, 0.9f, 9.5f, 0.9f, 10.2f, 2.4f);
                    P(PlanProp.Workbench, 0, 1.9f, 8.4f); P(PlanProp.PalletStack, 0, 5.4f, 8.2f); P(PlanProp.BunkBed, 0, 0.8f, 5.2f); P(PlanProp.CableReel, 0, 3.9f, 8.3f);
                    break;
                case 5:   // 농성하던 집: 문을 겨눈 모래주머니와 발전기
                    P(PlanProp.BunkBed, 180, 10.2f, 1.3f); P(PlanProp.Locker, 180, 8.3f, 0.5f);
                    P(PlanProp.Sandbags, 0, 3.5f, 3.6f); P(PlanProp.Kitchen, 0, 1.7f, 8.5f); P(PlanProp.Table, 0, 1.2f, 6f); P(PlanProp.Generator, 0, 5.5f, 8.3f);
                    break;
                default:
                    P(PlanProp.Bed, 180, 10.2f, 1.3f); P(PlanProp.Wardrobe, 180, 8.1f, 0.5f);
                    P(PlanProp.Kitchen, 0, 1.7f, 8.5f); P(PlanProp.Table, 0, 2.6f, 5.4f); P(PlanProp.Bookshelf, 0, 5.6f, 8.65f);
                    break;
            }
            Crate(m, best, X(9.2f), z0 + 8.2f, 0, 0.9f);
            Crate(m, ContainerKind.Junk, X(0.9f), z0 + 0.9f, 0, 0.7f);
            m.EnemySpots.Add(new PlanPoint(X(5.8f), z0 + 6.4f));
        }
    }
}
