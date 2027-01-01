using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.BuildingKit;
using static Dollcov.Data.SceneKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 눈 덮인 고원 비행장 (700m). 가운데를 동서로 가르는 활주로의 남쪽에 여객 청사와 공항 마을, 얼어붙은 호수, 광산이,
    /// 북쪽에 격납고 줄과 군 기지, 빙하 연구소가 있다. 서쪽 눈밭에는 착륙하다 부서진 여객기가 누워 있다.
    /// </summary>
    public static class AirfieldPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 1972, Half = MapPlan.LargeHalf };
            var rng = new Random(1972);

            // ── 활주로와 유도로 ──
            m.Roads.Add(new PlanRoad(-310, 62, 310, 90));
            m.Roads.Add(new PlanRoad(-310, 24, 310, 34));
            foreach (float x in new[] { -310f, -6f, 298f }) m.Roads.Add(new PlanRoad(x, 34, x + 12, 62));
            m.Roads.Add(new PlanRoad(-160, 90, -150, 158));
            m.Roads.Add(new PlanRoad(150, 90, 160, 158));
            m.NoTrees.Add(new PlanRoad(-150, 172, -60, 200));
            m.NoTrees.Add(new PlanRoad(-150, -58, 150, 24));
            // ── 길 ──
            m.Roads.Add(new PlanRoad(-350, -120, 350, -112));           // 공항 앞길
            m.Roads.Add(new PlanRoad(-204, -350, -196, -120));
            m.Roads.Add(new PlanRoad(120, -350, 128, -120));
            m.Roads.Add(new PlanRoad(-350, -238, 350, -230));
            m.Roads.Add(new PlanRoad(-350, 158, 350, 166));             // 기지 앞길
            m.Roads.Add(new PlanRoad(-336, -112, -328, 158));           // 서쪽 둘레길
            m.Roads.Add(new PlanRoad(328, -112, 336, 158));             // 동쪽 둘레길
            m.Roads.Add(new PlanRoad(36, 166, 44, 350));
            // 마을과 기지의 안길
            foreach (var r in new[] { (-350f, -178f, -204f, -174.5f), (-196f, -181f, 120f, -177.5f), (128f, -180.5f, 350f, -177f), (-248f, 166f, -244.5f, 262f), (-56f, 166f, -52.5f, 262f), (138f, 166f, 141.5f, 262f) })
                m.Roads.Add(new PlanRoad(r.Item1, r.Item2, r.Item3, r.Item4, false));
            Trail(m, -350, 262, 36, 267);
            Trail(m, 44, 262, 350, 267);
            m.Paved.Add(new PlanRoad(-150, -58, 150, 24, false));       // 주기장
            m.Paved.Add(new PlanRoad(165, -108, 322, 18, false));       // 화물 구역
            m.Paved.Add(new PlanRoad(-150, 172, -60, 200, false));      // 연병장

            Exit(m, "gate", "공항 정문", 124, -338);
            Exit(m, "village", "광산 마을 길", -200, -338);
            Exit(m, "west", "서쪽 고갯길", -338, -234);
            Exit(m, "east", "동쪽 검문소", 338, -234);
            Exit(m, "north", "북쪽 산길", 40, 338);
            Exit(m, "base", "기지 서문", -340, 162);
            Exit(m, "observ", "관측소 승강장", 340, 162);
            Exit(m, "smuggler", "밀수꾼의 뒷길", 338, -20).Toll = true;
            Exit(m, "plane", "몰래 뜨는 수송기", -270, 76).Toll = true;
            Exit(m, "drain", "무너진 갱도", -338, -335).NoBackpack = true;
            Exit(m, "vent", "기지 환기구", -338, 325).NoBackpack = true;
            Spawn(m, -340, -60, "north", "east", "gate", "vent");
            Spawn(m, 340, 60, "west", "village", "base", "drain");
            Spawn(m, 338, -335, "base", "north", "west", "plane");
            Spawn(m, 200, 340, "village", "gate", "west", "drain");
            Spawn(m, -190, 340, "gate", "east", "observ", "smuggler");
            Spawn(m, 20, -341, "observ", "north", "base", "plane");

            Airport(m, rng);
            Hangars(m);
            Crash(m);
            Base(m);
            Glacier(m);
            Town(m, rng);
            Mine(m);
            Lake(m);
            Lodge(m, rng);
            TownKit.Boneyard(m, -241, 2); TownKit.WeatherPost(m, -199, 304); TownKit.SnowFair(m, 191, -290); TownKit.AntennaField(m, 191, 319); TownKit.PlaneMemorial(m, -182, 2);
            Runway(m);

            Name(m, "활주로", 0, 76, true);
            Name(m, "여객 청사", 0, -84, true);
            Name(m, "화물 구역", 245, -40, true);
            Name(m, "군 기지", -170, 230, true);
            Name(m, "빙하 연구소", 170, 240, true);
            Name(m, "공항 마을", -40, -175, true);
            Name(m, "광산 마을", -275, -175, true);
            Name(m, "얼어붙은 호수", -50, -295, true);
            Name(m, "추락 지점", -240, -30, true);

            foreach (float z in new[] { -110.5f, -228.5f, 156.5f }) LampsAlong(m, true, z, -330, 330, 26);
            LampsAlong(m, false, -194.5f, -335, -130); LampsAlong(m, false, 129.5f, -335, -130); LampsAlong(m, false, 45.5f, 180, 330);
            Walkways(m);
            StreetFurniture(m, rng, false, 32f, false);
            Scatter(m, rng, PlanProp.Cliff, 16, -340, 270, 340, 340); Scatter(m, rng, PlanProp.Cliff, 6, 130, -340, 340, -245); Scatter(m, rng, PlanProp.Cliff, 5, -340, -340, -206, -245); Scatter(m, rng, PlanProp.Cliff, 5, -320, -60, -160, 15);
            Fill(m, rng, ColdPool, -345, -228, 345, -122, 24);
            // 주기장은 여객기 날개 밑이 지저분해지지 않게 비워 둔다
            Fill(m, rng, ColdPool, -326, -108, -138, 22, 26, 75);
            Fill(m, rng, ColdPool, -138, -112, 326, -52, 26, 75);
            Fill(m, rng, ColdPool, 104, -52, 326, 22, 26, 70);
            Fill(m, rng, ColdPool, -326, 92, 326, 156, 24, 70);
            Fill(m, rng, ArmyPool, -345, 172, 34, 290, 38, 100);
            Fill(m, rng, ColdPool, -345, 168, 345, 260, 25);
            Fill(m, rng, ColdWildPool, -345, 268, 345, 345, 26);
            Fill(m, rng, ColdWildPool, -345, -345, 345, -240, 27, 75);
            PathKit.Footpaths(m, 71, 80f, 40, true);

            foreach (var (x0, z0, x1, z1, n) in new[]
            {
                (-348f, 268f, 34f, 348f, 170), (46f, 268f, 348f, 348f, 150), (-348f, 168f, 34f, 260f, 60), (46f, 168f, 348f, 260f, 70), (-348f, -348f, -206f, -240f, 80),
                (-194f, -348f, 118f, -240f, 90), (130f, -348f, 348f, -240f, 130), (-348f, -228f, -206f, -122f, 40), (-194f, -228f, 118f, -122f, 45), (130f, -228f, 348f, -122f, 60), (-326f, -108f, -155f, 20f, 60),
            }) m.Groves.Add(new PlanGrove(x0, z0, x1, z1, n));
            Scatter(m, rng, PlanProp.SnowPile, 170, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.Car, 40, -340, -340, 340, 340, -1, true);
            Scatter(m, rng, PlanProp.Barrier, 46, -340, -340, 340, 340, -1, true);
            Scatter(m, rng, PlanProp.Boxes, 60, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.Rock, 60, -340, 168, 340, 340);
            Scatter(m, rng, PlanProp.Rock, 40, -340, -340, 340, -240);
            Scatter(m, rng, PlanProp.FallenTree, 30, -340, 168, 340, 340);
            Scatter(m, rng, PlanProp.LuggageCart, 14, -145, -55, 145, 22);
            Scatter(m, rng, PlanProp.Container, 14, 168, -105, 320, 15, 0);
            ScatterCrates(m, rng, 30, -340, -340, 340, 340);
            ScatterEnemies(m, rng, 130, -335, -335, 335, 335);
            ScatterSpots(m, rng, 6, 6);
            DenseKit.Thicken(m, 7613, DenseKit.Cold, 34, 9, 46, 100, -340, -340, 340, 22); DenseKit.Thicken(m, 7614, DenseKit.Cold, 20, 6, 28, 60, -340, 92, 340, 340);   // 활주로와 유도로 사이는 트여 있어야 한다
            DenseKit.FurnishGaps(m, 8601);
            HallKit.DressHalls(m, 8701);
            QuietPlaces.Dress(m, "airfield");
            Landmarks(m, "비행기 무덤", "기상대", "눈 축제 마당", "안테나 밭", "항공 기념 마당");
            return m;
        }

        static void Name(MapPlan m, string t, float x, float z, bool major = false) => m.Labels.Add(new PlanLabel(t, x, z, major));

        /// <summary>여객 청사와 주기장, 화물 구역.</summary>
        static void Airport(MapPlan m, Random rng)
        {
            Big(m, "여객 청사", PlanLook.Glass, Use.Terminal, 0, -84, 0, 76, 40, 6f, true, 1.4f);
            Rooms(m, "공항 관리동", PlanLook.Office, -105, -84, 0, "OOLOSO", "SOKOVB", height: 5f, rich: 1.2f);
            Rooms(m, "승무원 대기동", PlanLook.Brick, 90, -84, 0, "BBLRrK", "KBSBBW");
            Put(m, PlanProp.ControlTower, 0, -128, -38); Name(m, "관제탑", -128, -38);
            Put(m, PlanProp.PowerBox, 0, -122, -40); Put(m, PlanProp.Barrier, 0, -128, -46, -120, -46);
            // 주기장의 유도선: 여객기마다 노란 줄, 가운데를 가로지르는 줄
            Mark(m, MarkLook.Yellow, -146, 15.8f, 146, 16.1f); Mark(m, MarkLook.Yellow, -146, -46.1f, 146, -45.8f);
            foreach (float x in new[] { -84f, -44f, -2f }) { Mark(m, MarkLook.Yellow, x - 0.15f, -30, x + 0.15f, 15.8f); Mark(m, MarkLook.White, x - 3, -29.2f, x + 3, -28.9f); }
            foreach (float x in new[] { 40f, 56f, 72f, 88f }) { Mark(m, MarkLook.Yellow, x - 0.1f, -13, x + 0.1f, 15.8f); Mark(m, MarkLook.White, x - 7.9f, -13, x - 7.75f, -2); }
            SiteKit.DeicingBay(m, -122, -10);
            // 여객기 셋 (날개가 양옆 12m 로 뻗는다)
            foreach (float x in new[] { -84f, -44f, -2f }) { Put(m, PlanProp.Airliner, 0, x, -14); Put(m, PlanProp.BoardingStairs, 270, x + 4.9f, -6.3f); }
            Put(m, PlanProp.LuggageCart, 0, -72, -20, -72, -23.6f, -30, -18, 12, -20); Put(m, PlanProp.LuggageCart, 70, -58, 6, 20, 2);
            foreach (float x in new[] { 40f, 56f, 72f, 88f }) Put(m, PlanProp.SmallPlane, x == 56f ? 170 : 0, x, -8);
            Put(m, PlanProp.SmallPlane, 25, 60, -36); Put(m, PlanProp.SmallPlane, 340, 84, -38);
            Put(m, PlanProp.SnowPlow, 90, 112, -44); Put(m, PlanProp.SnowPlow, 90, 112, -38); Put(m, PlanProp.Truck, 0, 126, -8, 131, -8);
            Put(m, PlanProp.Barrier, 0, -60, -50, -20, -50, 20, -50, 60, -50);
            m.EnemySpots.Add(new PlanPoint(-64, -14)); m.EnemySpots.Add(new PlanPoint(-22, -16)); m.EnemySpots.Add(new PlanPoint(30, -10)); m.EnemySpots.Add(new PlanPoint(64, -20));

            Big(m, "제1 화물 창고", PlanLook.Metal, Use.Store, 196, -84, 0, 42, 30, 5.4f, true, 1.3f);
            Big(m, "제2 화물 창고", PlanLook.Metal, Use.Store, 250, -84, 0, 42, 30, 5.4f);
            Rooms(m, "세관 검사소", PlanLook.Office, 302, -84, 0, "OLO", "SKO");
            Stacks(m, rng, 172, -52, 250, -4);
            Put(m, PlanProp.Airliner, 90, 288, -34); Put(m, PlanProp.BoardingStairs, 180, 296, -29); Put(m, PlanProp.Forklift, 40, 270, -22, 262, -42);
        }

        /// <summary>활주로 위의 엄폐물: 트인 600m 를 건널 때 디딤돌이 된다.</summary>
        static void Runway(MapPlan m)
        {
            // 이륙하다 미끄러져 멈춘 여객기: 활주로 동쪽을 비스듬히 막는다
            Put(m, PlanProp.Airliner, 62, 196, 70); Name(m, "미끄러진 여객기", 196, 70);
            Put(m, PlanProp.LuggageCart, 30, 180, 82); Put(m, PlanProp.Boxes, 20, 186, 60, 207, 84, 211.5f, 82); Put(m, PlanProp.Sandbags, 60, 178, 66); Put(m, PlanProp.FireTruck, 100, 216, 63); Put(m, PlanProp.Barrier, 70, 172, 78, 224, 86);
            Loot(m, ContainerKind.Medical, 190, 77.6f, 0.9f); Loot(m, ContainerKind.Weapons, 205, 60, 0.8f); Foe(m, 184, 74, 210, 76, 200, 57);
            // 줄지어 눈을 밀다 버려진 제설차 셋과 밀어 놓은 눈
            for (int i = 0; i < 3; i++) { float x = -140 - i * 12, z = 82 - i * 6.4f; Put(m, PlanProp.SnowPlow, 90, x, z); Put(m, PlanProp.SnowPile, 20 + i * 30, x + 7.6f, z - 2.2f, x + 10.4f, z + 1); }
            Name(m, "제설차 행렬", -152, 76); Loot(m, ContainerKind.Junk, -146, 71, 0.8f); Foe(m, -146, 76, -172, 74);
            // 한가운데의 검문 자리
            Put(m, PlanProp.Sandbags, 0, -3, 71, 3, 71, -3, 81, 3, 81); Put(m, PlanProp.Sandbags, 90, -7, 76); Put(m, PlanProp.BarbedWire, 90, -13, 70, -13, 82, 13, 70, 13, 82); Put(m, PlanProp.Truck, 95, 24, 80); Put(m, PlanProp.Generator, 0, 5.6f, 78);
            Loot(m, ContainerKind.Weapons, 0, 72.8f, 0.8f); Foe(m, 0, 76, 9, 74); Name(m, "활주로 검문소", 0, 84);
        }

        /// <summary>활주로 북쪽: 격납고 셋, 기상 관측소, 연료 탱크.</summary>
        static void Hangars(MapPlan m)
        {
            Big(m, "1호 격납고", PlanLook.Metal, Use.Hangar, -112, 124, 0, 54, 40, 6f);
            Big(m, "2호 격납고", PlanLook.Metal, Use.Hangar, -46, 124, 0, 54, 40, 6f, true, 1.4f);
            Big(m, "정비 격납고", PlanLook.Factory, Use.Works, 26, 124, 0, 54, 40, 6f, false, 1.2f);
            Rooms(m, "정비사 숙소", PlanLook.Brick, 96, 124, 0, "BBLRrK", "WBSBKB");
            Rooms(m, "기상 관측소", PlanLook.Lab, 205, 124, 0, "OLSCO", "KOPBS", rich: 1.2f);
            Put(m, PlanProp.RadioTower, 0, 236, 122); Put(m, PlanProp.RadarDish, 0, 250, 130);
            Big(m, "제설 장비고", PlanLook.Metal, Use.Plows, 290, 124, 0, 32, 28, 5f);
            Tanks(m, -300, 110, 5, 5);
            Rooms(m, "연료 관리소", PlanLook.Metal, -220, 124, 0, "OLSM", "KMBO");
        }

        /// <summary>착륙하다 부서진 여객기: 동강 난 몸통이 눈밭에 긴 자국을 남겼다.</summary>
        static void Crash(MapPlan m)
        {
            m.Roads.Add(new PlanRoad(-300, -48, -190, -38, false, true));
            m.Roads.Add(new PlanRoad(-282, -38, -262, -28, false, true)); m.Roads.Add(new PlanRoad(-236, -56, -212, -48, false, true));
            Put(m, PlanProp.PlaneWreck, 82, -216, -44); Put(m, PlanProp.PlaneWreck, 105, -242, -42.6f); Put(m, PlanProp.PlaneTail, 70, -270, -38);
            Put(m, PlanProp.Boxes, 30, -229, -36, -256, -50, -206, -52); Put(m, PlanProp.LuggageCart, 50, -224, -54); Put(m, PlanProp.Barrier, 60, -250, -30);
            Put(m, PlanProp.Tent, 0, -232, -20, -227, -20); Put(m, PlanProp.Campfire, 0, -229.5f, -25); Put(m, PlanProp.Snowmobile, 30, -222, -26, -240, -24);
            Put(m, PlanProp.Bed, 90, -214, -24, -214, -22); Put(m, PlanProp.OpTable, 0, -210, -26);
            Crate(m, ContainerKind.Medical, -217, -28, 0, 0.8f, 1.2f); Crate(m, ContainerKind.Weapons, -230, -47, 0, 0.8f, 1.3f); Crate(m, ContainerKind.Safe, -205, -38, 0, 0.7f, 1.3f); Crate(m, ContainerKind.Junk, -262, -34, 0, 0.8f); Crate(m, ContainerKind.Medical, -244, -34, 0, 0.6f);
            m.EliteSpots.Add(new PlanPoint(-229, -40)); foreach (var (x, z) in new[] { (-255f, -42f), (-222f, -34f), (-236f, -28f) }) m.EnemySpots.Add(new PlanPoint(x, z));
            Rooms(m, "구조대 대기소", PlanLook.Cabin, -285, -84, 0, "OLRr", "KBSC");
            Big(m, "소방 차고", PlanLook.Brick, Use.Fire, -232, -84, 0, 30, 24, 5f);
        }

        static void Base(MapPlan m)
        {
            Rooms(m, "병영 1동", PlanLook.Metal, -290, 192, 0, "BBLBBR", "WBSBBB");
            Rooms(m, "병영 2동", PlanLook.Metal, -290, 222, 0, "BBLBBS", "RBKBBW");
            Rooms(m, "식당과 취사장", PlanLook.Metal, -290, 249, 0, "RrLRrK", "KSBORr");
            Big(m, "무기고", PlanLook.Stone, Use.Store, -222, 200, 0, 36, 28, 4.8f, true, 1.6f);
            Big(m, "전차 정비고", PlanLook.Metal, Use.Army, -222, 240, 0, 38, 28, 5.4f);
            Rooms(m, "기지 사령부", PlanLook.Stone, -105, 226, 0, "OOLVOO", "SOKOSB", height: 5f, rich: 1.4f);
            Put(m, PlanProp.Flagpole, 0, -105, 197, -101, 197, -109, 197); Put(m, PlanProp.Truck, 0, -140, 180, -135, 180, -130, 180); Put(m, PlanProp.Barrier, 0, -90, 176, -80, 176, -70, 176);
            Big(m, "보급 창고", PlanLook.Metal, Use.Store, -22, 200, 0, 40, 30, 5f);
            Rooms(m, "통신소", PlanLook.Office, -30, 240, 0, "OLSO", "SOKB");
            Rooms(m, "감시 관제실", PlanLook.Stone, -250, 305, 0, "OLSV", "SOKB", rich: 1.3f);
            Put(m, PlanProp.RadarDish, 0, -290, 300, -290, 320); Put(m, PlanProp.RadarDish, 90, -212, 315); Put(m, PlanProp.RadioTower, 0, -270, 330);
            m.Roads.Add(new PlanRoad(-130, 290, -104, 316, false)); Put(m, PlanProp.Helicopter, 40, -117, 303);
            m.Keep.Add(new PlanRoad(-129, 291, -105, 315));
            Outline(m, MarkLook.Yellow, -128.5f, 291.5f, -105.5f, 314.5f, 0.3f); Mark(m, MarkLook.White, -121.5f, 298, -120.5f, 308); Mark(m, MarkLook.White, -113.5f, 298, -112.5f, 308); Mark(m, MarkLook.White, -120.5f, 302.5f, -113.5f, 303.5f); Name(m, "헬기장", -117, 303);
            Crate(m, ContainerKind.Weapons, -108, 312, 0, 0.8f, 1.2f); Put(m, PlanProp.Generator, 0, -126, 313); m.EnemySpots.Add(new PlanPoint(-110, 296));
            Rooms(m, "지하 방공호 입구", PlanLook.Stone, -30, 305, 0, "SOLBS", "KVSBC", rich: 1.3f);
            Put(m, PlanProp.WatchTower, 0, -320, 180, -160, 178, 20, 180, -320, 280, 20, 280);
            for (int i = 0; i < 22; i++) if (i % 7 != 3) Put(m, PlanProp.WireFence, 0, -318 + i * 5f, 170);
        }

        static void Glacier(MapPlan m)
        {
            Rooms(m, "빙하 연구소", PlanLook.Lab, 105, 200, 0, "CCLOPpV", "PPpSOCM", height: 4.6f, rich: 1.5f);
            Big(m, "얼음 시료 저장고", PlanLook.Metal, Use.Store, 170, 200, 0, 34, 26, 5f, false, 1.3f);
            Rooms(m, "연구원 숙소", PlanLook.Brick, 105, 240, 0, "BBLRrK", "KBSBGW");
            Big(m, "실험 온실", PlanLook.Glasshouse, Use.Garden, 165, 240, 0, 28, 24, 3.6f);
            Big(m, "고원 천문대", PlanLook.Stone, Use.Museum, 262, 215, 0, 36, 32, 6f, true, 1.5f);
            Put(m, PlanProp.RadarDish, 0, 300, 200, 300, 225); Put(m, PlanProp.RadioTower, 0, 215, 240);
            Rooms(m, "산악 대피소", PlanLook.Cabin, 280, 305, 0, "LRr", "KSB");
            Rooms(m, "시추 현장 사무소", PlanLook.Metal, 100, 300, 0, "OLS", "KBM");
            Put(m, PlanProp.PipeStack, 90, 130, 298); Put(m, PlanProp.Excavator, 60, 140, 310); Put(m, PlanProp.Machine, 0, 134, 305);
        }

        /// <summary>공항 앞길 남쪽의 마을: 호텔, 시장, 학교, 진료소와 조종사 사택.</summary>
        static void Town(MapPlan m, Random rng)
        {
            Rooms(m, "공항 호텔", PlanLook.Hotel, -158, -140, 2, "TRrLlBBW", "KBBBBBVS", height: 6f, rich: 1.3f);
            Big(m, "공항 시장", PlanLook.Shop, Use.Bazaar, -90, -142, 2, 42, 28, 4.6f);
            Parking(m, rng, -10, -150, 90, 42);
            Rooms(m, "우체국", PlanLook.Brick, 85, -140, 2, "OLOS", "SSKO");
            Rooms(m, "마을 진료소", PlanLook.Hospital, -165, -205, 0, "CRLCC", "BCKSB");
            Rooms(m, "마을 학교", PlanLook.Brick, -105, -205, 0, "AALGAO", "OKAASB");
            Big(m, "주민 회관", PlanLook.Brick, Use.Banquet, -40, -204, 0, 36, 26, 4.8f);
            Rooms(m, "마을 아파트", PlanLook.Office, 22, -205, 0, "BBLBBK", "KBRBSW");
            Rooms(m, "제설반 사무소", PlanLook.Metal, 90, -205, 0, "OLSM", "KBMO");
            Rooms(m, "조종사 사택 1동", PlanLook.CreamHouse, 160, -140, 2, "BBLRr", "KBWSB");
            Rooms(m, "조종사 사택 2동", PlanLook.BlueHouse, 225, -140, 2, "RrLBB", "WBKBG");
            Rooms(m, "조종사 사택 3동", PlanLook.GreenHouse, 290, -140, 2, "KBLBR", "BSBWD");
            for (int i = 0; i < 3; i++) YardKit.HomeYard(m, i * 2 + 1, 160 + i * 65, -148.4f, -1f);
            Big(m, "연료 창고", PlanLook.Metal, Use.Store, 162, -205, 0, 34, 24, 5f);
            Tanks(m, 205, -217, 6, 4);
            Big(m, "항공 부품 공장", PlanLook.Factory, Use.Works, 290, -200, 0, 44, 32, 5.6f, true, 1.3f);
        }

        static void Mine(MapPlan m)
        {
            int n = 1;
            foreach (float x in new[] { -322f, -283f, -244f })
            {
                Rooms(m, $"광부의 집 {n++}호", PlanLook.Cabin, x, -142, 2, n % 2 == 0 ? "LRr" : "BLK", n % 2 == 0 ? "KBW" : "SBR");
                Rooms(m, $"광부의 집 {n++}호", PlanLook.Cabin, x, -208, 0, n % 2 == 0 ? "RLK" : "LRr", n % 2 == 0 ? "BSB" : "KWB");
                YardKit.HomeYard(m, n, x, -150.4f, -1f); YardKit.HomeYard(m, n + 3, x, -199.6f, 1f);
            }
            Big(m, "선광장", PlanLook.Factory, Use.Works, -285, -268, 2, 46, 32, 6f, true, 1.3f);
            Rooms(m, "광산 사무소", PlanLook.Brick, -230, -262, 2, "OLSM", "KBOS");
            Big(m, "광석 창고", PlanLook.Metal, Use.Store, -270, -316, 0, 34, 24, 5f);
            Put(m, PlanProp.Boxcar, 0, -236, -300, -236, -311); Put(m, PlanProp.CoalBunker, 0, -316, -290); Put(m, PlanProp.Rock, 20, -300, -330, -306, -322, -310, -332); Put(m, PlanProp.PipeStack, 0, -222, -300);
        }

        /// <summary>꽁꽁 언 호수: 가로지르면 빠르지만 숨을 곳이 얼음낚시 막사뿐이다.</summary>
        static void Lake(MapPlan m)
        {
            PlanKit.Lake(m, -48, -292, 236, 80, 712, isles: new[] { (44f, -300f, 9f, 7f) }, ice: true);
            Put(m, PlanProp.StoneLantern, 0, 44, -297); Put(m, PlanProp.Statue, 0, 44, -300); Put(m, PlanProp.Rock, 30, 39, -302, 49, -301);
            foreach (var (x, z, yaw) in new[] { (-120f, -300f, 0f), (-84f, -278f, 90f), (-52f, -312f, 180f), (-20f, -286f, 0f), (18f, -300f, 270f) })
            {
                Put(m, PlanProp.Shed, yaw, x, z);
                m.Waters.Add(new PlanRoad(x + 3, z - 0.6f, x + 4.2f, z + 0.6f));
                Put(m, PlanProp.Boxes, yaw, x + 3.6f, z + 2.4f);
                Crate(m, ContainerKind.Junk, x - 2.6f, z, 0, 0.6f, 1.2f);
                m.EnemySpots.Add(new PlanPoint(x + 1f, z - 3f));
            }
            Put(m, PlanProp.Snowmobile, 60, -100, -290); Put(m, PlanProp.Snowmobile, 130, 0, -276); Put(m, PlanProp.SmallPlane, 35, -34, -298);
            Put(m, PlanProp.SnowPile, 0, -70, -296, 36, -282, -136, -286, -8, -314, -60, -266);
            Rooms(m, "호숫가 산장", PlanLook.Cabin, 95, -262, 2, "LRr", "KSB");
        }

        static void Lodge(MapPlan m, Random rng)
        {
            Rooms(m, "눈썰매 휴양관", PlanLook.Villa, 180, -262, 2, "RrLTBBR", "KBBSBOW", height: 5f, rich: 1.3f);
            Big(m, "장비 대여점", PlanLook.Shop, Use.Market, 245, -264, 2, 30, 24, 4.4f);
            Parking(m, rng, 300, -262, 50, 32);
            Rooms(m, "승강기 관리소", PlanLook.Metal, 230, -316, 0, "OLM", "SBK");
            for (int i = 0; i < 4; i++) Put(m, PlanProp.Snowmobile, 0, 262 + i * 2.6f, -290);
            for (int i = 0; i < 4; i++) Put(m, PlanProp.LiftPylon, 90, 246 + i * 14, -330);
            Put(m, PlanProp.Obelisk, 0, 150, -300); Put(m, PlanProp.Snowman, 0, 200, -284, 160, -286); Put(m, PlanProp.PicnicTable, 0, 160, -291, 160, -296);
        }
    }
}
