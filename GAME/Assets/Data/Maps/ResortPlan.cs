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
    /// 산속 휴양지 (700m). 남쪽에 고급 리조트(본관·객실동·연회장·수영장·별장·온천), 가운데에 깊은 숲,
    /// 숲 너머 북쪽 끝에 담장을 두른 연구소가 숨어 있다.
    /// </summary>
    public static class ResortPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 5150, Half = MapPlan.LargeHalf };
            var rng = new Random(5150);
            m.Zones.Add(new PlanZone(MapLayout.Resort, -156, 205, 215, 340));   // 연구소 마당은 숲이 아니다: 통나무 대신 짐과 드럼통
            m.Zones.Add(new PlanZone(MapLayout.Woods, -350, 15, 350, 350));

            m.Roads.Add(new PlanRoad(-4, -350, 4, -262));               // 진입로
            m.Roads.Add(new PlanRoad(-350, -262, 350, -254));           // 리조트 앞길
            m.Roads.Add(new PlanRoad(298, -254, 306, 272));             // 연구소 보급로
            m.Roads.Add(new PlanRoad(150, 264, 298, 272));
            m.Roads.Add(new PlanRoad(-306, -254, -298, -4));            // 별장길
            // 별장 단지와 놀이 시설의 산책로
            foreach (var r in new[]
            {
                (-298f, -197f, -75f, -193.5f), (-298f, -142f, -75f, -138.5f), (-298f, -87f, -75f, -83.5f), (-96f, -254f, -92.5f, -9f),
                (84f, -254f, 87.5f, -9f), (87.5f, -183f, 298f, -179.5f), (87.5f, -73f, 298f, -69.5f),
            }) m.Roads.Add(new PlanRoad(r.Item1, r.Item2, r.Item3, r.Item4, false));
            Trail(m, -350, 95, 298, 100);
            Trail(m, -62, -92, -57, 204);                               // 숲길 둘
            Trail(m, 60, -92, 65, 204);
            Trail(m, -350, -9, 298, -4);

            Exit(m, "gate", "리조트 정문", 0, -338);
            Exit(m, "west", "서쪽 산길", -338, -258);
            Exit(m, "east", "동쪽 검문소", 338, -258);
            Exit(m, "ridge", "산등성이 길", -338, 97.5f);
            Exit(m, "heli", "연구소 이착륙장", 200, 320);
            Exit(m, "valley", "북서쪽 골짜기", -300, 330);
            Exit(m, "smuggler", "밀수꾼의 뒷길", 338, 130).Toll = true;
            Exit(m, "drain", "온천 배수로", 338, -90).NoBackpack = true;
            Spawn(m, -335, -335, "heli", "valley", "east", "smuggler");
            Spawn(m, 335, -335, "heli", "valley", "ridge", "smuggler");
            Spawn(m, 335, 335, "gate", "west", "ridge", "drain");
            Spawn(m, -338, 220, "gate", "east", "heli", "drain");
            Spawn(m, -338, -90, "east", "heli", "valley", "smuggler");

            Hotel(m, rng);
            Leisure(m, rng);
            TownKit.SpiritRocks(m, -229, 250); TownKit.HedgeMaze(m, 122, 22, 4242);
            WeddingLawn(m, -298, 14);   // 숲에 통나무를 뿌리기 전에
            TownKit.RoundTheater(m, -188, 300); TownKit.ArcheryRange(m, 252, 232); TownKit.BalloonCrash(m, -290, 226);
            SiteKit.FilmSet(m, -182, 232); SiteKit.CableStation(m, 244, 306);
            Forest(m, rng);
            Laboratory(m, rng);

            GasStation(m, 260, -276, true);
            RidingArena(m, -229, -305); OpenSpring(m, -298, -281);
            m.Labels.Add(new PlanLabel("리조트 본관", 0, -200, true));
            m.Labels.Add(new PlanLabel("별장 단지", -200, -140, true));
            m.Labels.Add(new PlanLabel("온천·놀이 시설", 190, -190, true));
            m.Labels.Add(new PlanLabel("깊은 숲", 0, 120, true));
            m.Labels.Add(new PlanLabel("숲 너머 연구소", 0, 285, true));

            foreach (float x in new[] { -5.5f, 5.5f }) LampsAlong(m, false, x, -330, -275, 18);
            LampsAlong(m, true, -252.5f, -330, 330, 26);
            LampsAlong(m, false, 296.5f, -230, 250);
            LampsAlong(m, false, -296.5f, -230, -20);
            Walkways(m);
            YardKit.CabinYards(m);
            StreetFurniture(m, rng, true, 40f, false);
            Promenade(m);
            Fill(m, rng, GardenPool, -345, -345, 345, -12, 27, 75);
            Scatter(m, rng, PlanProp.Cliff, 26, -340, 0, 340, 205); Scatter(m, rng, PlanProp.Cliff, 5, -340, -340, -90, -262);
            Fill(m, rng, WildPool, -345, 0, 345, 200, 44, 60);
            Fill(m, rng, QuayPool, -150, 208, 210, 336, 30, 70);
            PathKit.Footpaths(m, 51, 150f, signs: true);
            Scatter(m, rng, PlanProp.Car, 26, -340, -340, 340, -250, -1, true);
            Scatter(m, rng, PlanProp.Hedge, 60, -290, -250, 290, -20, 0);
            Scatter(m, rng, PlanProp.Hedge, 40, -290, -250, 290, -20, 90);
            Scatter(m, rng, PlanProp.Bench, 34, -290, -250, 290, -20, 0);
            Scatter(m, rng, PlanProp.Planter, 40, -290, -250, 290, -20, 0);
            Scatter(m, rng, PlanProp.Boxes, 40, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.Statue, 10, -290, -250, 290, -20, 0);
            ScatterCrates(m, rng, 24, -340, -340, 340, 340);
            ScatterEnemies(m, rng, 130, -335, -335, 335, 335);
            ScatterSpots(m, rng, 6, 6);
            DenseKit.Thicken(m, 7404, DenseKit.Garden, 30, 6, 40, 90, -340, -340, 340, -5);
            DenseKit.Thicken(m, 7405, DenseKit.Wild, 16, 10, 34, 60, -340, -5, 340, 206); DenseKit.Thicken(m, 7406, DenseKit.Secret, 12, 5, 24, 40, -155, 206, 215, 340);
            DenseKit.Thicken(m, 7407, DenseKit.Wild, 8, 4, 10, 20, -340, 206, -158, 340); DenseKit.Thicken(m, 7408, DenseKit.Wild, 5, 3, 8, 14, 218, 206, 340, 340);
            DenseKit.FurnishGaps(m, 8606);
            HallKit.DressHalls(m, 8706);
            QuietPlaces.Dress(m, "resort");
            Landmarks(m, "야외 예식장", "승마장", "노천탕", "바위 제단", "생울타리 미로", "연회장 뒤 정원", "원형 극장", "활터", "떨어진 열기구", "영화 촬영장", "산악 승강장");
            return m;
        }

        /// <summary>본관과 양 날개 객실동이 안뜰 수영장을 ㄷ자로 감싸고, 뒤쪽을 연회장이 막는다.</summary>
        static void Hotel(MapPlan m, Random rng)
        {
            m.Roads.Add(new PlanRoad(-46, -254, 46, -232, false));      // 현관 앞 광장
            m.Roads.Add(new PlanRoad(-42, -211, 42, -133, false));      // 안뜰
            Rooms(m, "리조트 본관", PlanLook.Hotel, 0, -222, 0, "OTTRrLlRrTOS", "KBBCBLlBBWVS", 6.6f, 8f, 6f, 1.4f);
            Rooms(m, "서쪽 객실동", PlanLook.Hotel, -54, -165, 3, "GBBLBBBBRr", "BSBBBKBBBW", height: 5.4f, rich: 1.2f);
            Rooms(m, "동쪽 객실동", PlanLook.Hotel, 54, -165, 1, "RrGBBLBBBB", "BBKBBBBSBW", height: 5.4f, rich: 1.2f);
            Big(m, "대연회장", PlanLook.Hotel, Use.Banquet, 0, -118, 0, 48, 28, 6f, true, 1.4f);
            m.Waters.Add(new PlanRoad(-20, -198, 20, -180)); m.Waters.Add(new PlanRoad(-10, -180, 10, -164));
            for (int i = 0; i < 6; i++) { Put(m, PlanProp.Bench, 90, -27, -199 + i * 7); Put(m, PlanProp.Bench, 90, 27, -199 + i * 7); }
            Put(m, PlanProp.Table, 0, -18, -156, -8, -150, 8, -150, 18, -156, -18, -142, 18, -142);
            Put(m, PlanProp.Planter, 0, -38, -208, 38, -208, -38, -136, 38, -136, -14, -160, 14, -160);
            GrandCourt(m);
            Put(m, PlanProp.Fountain, 0, -22, -243, 22, -243);
            Put(m, PlanProp.Statue, 0, -36, -248, 36, -248);
            Put(m, PlanProp.Hedge, 0, -42, -234.5f, -30, -234.5f, 30, -234.5f, 42, -234.5f);
            Parking(m, rng, -70, -295, 90, 40);
            Parking(m, rng, 70, -295, 90, 40);
            Rooms(m, "정문 안내소", PlanLook.Villa, 25, -335, 2, "OLS", "BKO");
            Rooms(m, "기념품점", PlanLook.Shop, -160, -300, 2, "TTLT", "SKOB");
            Big(m, "차량 정비고", PlanLook.Metal, Use.Garage, 170, -300, 2, 32, 24, 4.8f);
        }

        /// <summary>본관 안뜰: 수영장 양옆의 그늘 술집, 꽃밭 섬 넷, 북쪽의 연주 무대, 잔치를 지키려 쌓은 모래주머니. 가운데 남북 길은 비운다.</summary>
        static void GrandCourt(MapPlan m)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                // 그늘 술집: 정자 밑의 긴 탁자와 둘레의 식탁
                float bx = s * 35f;
                Mark(m, MarkLook.Tile, bx - 5, -181, bx + 5, -169); Put(m, PlanProp.Gazebo, 0, bx, -175);
                foreach (float q in new[] { -3f, 3f }) Put(m, PlanProp.CanopyPost, 0, bx + q, -178, bx + q, -172);
                Put(m, PlanProp.CashDesk, 0, bx - 1, -174.4f, bx + 0.9f, -174.4f); Put(m, PlanProp.Fridge, 0, bx + s * 1.6f, -172.6f); Put(m, PlanProp.Mannequin, 180, bx - 0.4f, -173);
                Put(m, PlanProp.PicnicTable, 0, bx - s * 1.4f, -184.6f, bx + s * 2.8f, -186.4f, bx - s * 0.6f, -165); Put(m, PlanProp.Vending, 0, bx + s * 4.6f, -168);
                Loot(m, ContainerKind.Medical, bx + s * 1.4f, -176.6f, 0.8f); Foe(m, bx - s * 4.4f, -175);
                // 꽃밭 섬: 바짝 깎은 잔디에 생울타리와 석상
                foreach (float z in new[] { -201f, -148f })
                {
                    Mark(m, MarkLook.Turf, bx - 6.4f, z - 5, bx + 6.4f, z + 5); Put(m, PlanProp.Statue, z < -170f ? 0 : 180, bx, z);
                    Put(m, PlanProp.Hedge, 0, bx - 2.4f, z + 3.4f, bx + 2.4f, z + 3.4f, bx - 2.4f, z - 3.4f, bx + 2.4f, z - 3.4f);
                    Put(m, PlanProp.Planter, 0, bx - 4.2f, z, bx + 4.2f, z); Put(m, PlanProp.StoneLantern, 0, bx - s * 6.4f, z + 3.6f);
                }
                // 물가에 누워 있던 인형들과 급히 쌓은 엄폐물
                Put(m, PlanProp.Mannequin, s < 0f ? 90 : 270, s * 24.6f, -196, s * 24.4f, -182.6f, s * 24.8f, -171); Put(m, PlanProp.Boxes, 15, s * 23.6f, -189);
                Put(m, PlanProp.Sandbags, 0, s * 12.4f, -161.4f, s * 9.6f, -161.4f); Put(m, PlanProp.Sandbags, 90, s * 22.8f, -160);
                Put(m, PlanProp.Bench, 0, s * 15, -207.6f); Put(m, PlanProp.Planter, 0, s * 12.6f, -207.6f, s * 17.4f, -207.6f);
            }
            // 북서쪽 연주 무대와 그 앞의 춤추던 자리
            Mark(m, MarkLook.Carpet, -17, -140, -6, -134.6f); Outline(m, MarkLook.Yellow, -17, -140, -6, -134.6f, 0.14f);
            Put(m, PlanProp.Piano, 180, -14.6f, -136); Put(m, PlanProp.Mannequin, 180, -12, -136.4f, -10.4f, -135.8f, -8.8f, -136.6f); Put(m, PlanProp.Mannequin, 40, -12, -146, -13.2f, -145.6f); Put(m, PlanProp.Generator, 0, -4.6f, -135.8f);
            // 북동쪽 음식 차림대
            Put(m, PlanProp.Stall, 180, 8, -136, 12, -136, 16, -136); Put(m, PlanProp.Boxes, 0, 18.6f, -135.6f); Put(m, PlanProp.Table, 0, 13, -146);
            Loot(m, ContainerKind.Weapons, -16, -137.8f, 0.8f); Loot(m, ContainerKind.Junk, 10, -134.4f, 0.8f); Foe(m, -10, -143, 11, -141, 0, -153);
            m.Lamps.Add(new PlanPoint(-28, -157)); m.Lamps.Add(new PlanPoint(28, -157)); m.Lamps.Add(new PlanPoint(-28, -207)); m.Lamps.Add(new PlanPoint(28, -207));
        }

        static void Leisure(MapPlan m, Random rng)
        {
            // 서쪽 별장: 저마다 작은 수영장
            int n = 1;
            foreach (float z in new[] { -215f, -160f, -105f })
                foreach (float x in new[] { -260f, -195f, -130f })
                {
                    Rooms(m, $"별장 {n}호", PlanLook.Villa, x, z, 0, n % 2 == 0 ? "RLBK" : "KRLB", n == 5 ? "BVBS" : "BBSO", rich: 1.25f);
                    YardKit.PoolDeck(m, n - 1, x, z - 10);
                    n++;
                }
            Rooms(m, "숲가 찻집", PlanLook.Cabin, -120, -45, 2, "LRr", "KSB");
            Big(m, "마구간", PlanLook.Cabin, Use.Store, -230, -50, 2, 30, 20, 4.4f);

            // 동쪽 온천과 놀이 시설
            Rooms(m, "온천탕", PlanLook.Villa, 120, -220, 0, "RLCCKS", "BBCOMR", rich: 1.2f);
            m.Roads.Add(new PlanRoad(98, -208, 142, -186, false));
            m.Waters.Add(new PlanRoad(102, -204, 116, -192)); m.Waters.Add(new PlanRoad(122, -202, 138, -190));
            Put(m, PlanProp.Rock, 0, 119, -188);
            // 온천 마당: 두 탕 사이의 돌등과 가림막, 물가의 의자와 바위, 옷장과 수건 수레
            Put(m, PlanProp.StoneLantern, 0, 119, -204.6f, 119, -196, 100, -190, 140.4f, -187.6f); Put(m, PlanProp.Screen, 90, 119, -200.4f, 119, -192.4f); Put(m, PlanProp.Rock, 40, 100, -206, 140, -205.4f);
            Put(m, PlanProp.Bench, 0, 105, -189.4f, 109, -189.4f, 128, -187.6f, 132, -187.6f); Put(m, PlanProp.Bench, 90, 100, -199); Put(m, PlanProp.Locker, 0, 106, -186.6f); Put(m, PlanProp.LuggageCart, 90, 113.4f, -187.4f);
            Put(m, PlanProp.Mannequin, 0, 107, -205.4f, 110, -205.2f, 126, -204, 131, -203.6f); Put(m, PlanProp.Planter, 0, 124, -187.4f, 136.4f, -187.4f); m.Lamps.Add(new PlanPoint(99.4f, -195)); m.Lamps.Add(new PlanPoint(141, -190));
            Loot(m, ContainerKind.Medical, 102, -187.4f, 0.8f); Loot(m, ContainerKind.Junk, 139.6f, -202, 0.7f); Foe(m, 112, -190.6f, 121, -206);
            Big(m, "전망 식당", PlanLook.Villa, Use.Banquet, 190, -220, 0, 34, 24, 5f);
            Big(m, "유희장", PlanLook.Hotel, Use.Banquet, 255, -220, 0, 40, 28, 5.4f, true, 1.4f);
            foreach (float x in new[] { 105f, 140f })
            {
                m.Roads.Add(new PlanRoad(x - 12, -170, x + 12, -138, false));   // 테니스장
                Court(m, x, -154);
            }
            m.NoTrees.Add(new PlanRoad(165, -178, 290, -76));               // 잔디 골프장: 깃발 꽂은 잔디 넷과 모래 웅덩이
            m.Keep.Add(new PlanRoad(166, -177, 289, -77));
            foreach (var (x, z) in new[] { (180f, -165f), (184f, -92f), (276f, -90f), (268f, -138f) })
            {
                Mark(m, MarkLook.Turf, x - 6, z - 5, x + 6, z + 5); Put(m, PlanProp.Flagpole, 0, x + 1.5f, z + 1);
                m.EnemySpots.Add(new PlanPoint(x - 2, z - 2));
            }
            foreach (var (x, z) in new[] { (193f, -157f), (197f, -100f), (262f, -98f), (280f, -127f), (205f, -122f) }) Mark(m, MarkLook.Sand, x - 4.2f, z - 2.8f, x + 4.2f, z + 2.8f);
            foreach (float x in new[] { 174f, 285f }) Put(m, PlanProp.Bench, 90, x, -130, x, -112);
            Put(m, PlanProp.LuggageCart, 25, 196, -140, 258, -110); Put(m, PlanProp.Rock, 0, 212, -92, 252, -84); Put(m, PlanProp.Hedge, 0, 190, -130, 232, -100, 255, -120); Put(m, PlanProp.LogPile, 0, 225, -88);
            PlanKit.Lake(m, 230, -137, 40, 28, 230, isles: new[] { (234f, -136f, 5f, 4f) }); Put(m, PlanProp.StoneLantern, 0, 234, -136); Put(m, PlanProp.Boat, 60, 222, -141);
            Big(m, "결혼식 예배당", PlanLook.Chapel, Use.Chapel, 115, -98, 0, 20, 28, 5.5f);
            Rooms(m, "직원 숙소", PlanLook.Brick, 245, -45, 0, "GBLBBK", "BSBRrW");
            Big(m, "보일러동", PlanLook.Metal, Use.Works, 160, -45, 0, 28, 20, 4.8f);
            Put(m, PlanProp.FerrisWheel, 30, 250, -164); m.Labels.Add(new PlanLabel("관람차", 250, -164)); Put(m, PlanProp.Carousel, 0, 274, -164);
            Put(m, PlanProp.SlideTower, 90, 0, -203.5f); m.Labels.Add(new PlanLabel("물미끄럼틀", 0, -203.5f));
            m.Labels.Add(new PlanLabel("테니스장", 122, -162));
            m.Labels.Add(new PlanLabel("잔디 골프장", 200, -110));

            FormalGarden(m, 0, -51);
            m.Groves.Add(new PlanGrove(-346, -346, -100, -264, 70));
            m.Groves.Add(new PlanGrove(100, -346, 346, -264, 70));
            m.Groves.Add(new PlanGrove(-294, -250, -72, -12, 90));
            m.Groves.Add(new PlanGrove(72, -250, 294, -12, 70));
            m.Groves.Add(new PlanGrove(-54, -96, 56, -12, 20));
            m.Groves.Add(new PlanGrove(-346, -250, -310, -12, 30));
            m.Groves.Add(new PlanGrove(310, -250, 346, -12, 30));
        }

        static void Forest(MapPlan m, Random rng)
        {
            Lake(m, -181, 56, 88, 58, 515, new[] { (-183f, 22f, -180f, 44f), (-187f, 44f, -176f, 52f) });
            Put(m, PlanProp.Bench, 0, -181.5f, 50.6f); Put(m, PlanProp.Boxes, 0, -186, 45.4f); Put(m, PlanProp.Boat, 100, -192, 47); Loot(m, ContainerKind.Medical, -177, 45.2f, 0.8f); Foe(m, -181.5f, 47.5f);
            // 호수로 흘러들고 나가는 개울
            River(m, true, 5.5f, new[] { (-350f, 72f), (-300f, 74f), (-262f, 68f), (-218f, 57f) }, (-290f, 3f, false));
            River(m, true, 5.5f, new[] { (-158f, 78f), (-120f, 74f), (-60f, 82f), (0f, 76f), (62f, 83f), (130f, 78f), (200f, 86f), (255f, 79f), (302f, 83f), (350f, 80f) },
                (-105f, 3f, false), (-59.5f, 8.5f, true), (0f, 3f, false), (62.5f, 8.5f, true), (125f, 3f, false), (195f, 3f, false), (250f, 3f, false), (302f, 12f, true));
            Put(m, PlanProp.Boat, 30, -170, 50);
            m.Labels.Add(new PlanLabel("숲속 호수", -175, 52));
            Rooms(m, "산장", PlanLook.Cabin, 150, 50, 0, "BLRrK", "BBSOW");
            foreach (var (x, z, f) in new[] { (-20f, 40f, false), (10f, 140f, true), (-120f, 140f, false), (-270f, 130f, true), (110f, 150f, false), (240f, 60f, true), (240f, 160f, false), (-270f, 40f, true) })
                WoodsPlan.Cabin(m, "숲속 오두막", x, z, f, f ? ContainerKind.Weapons : ContainerKind.Medical);
            // 북쪽 두 귀퉁이: 산 위 천문대와 능선 산장
            Rooms(m, "산 위 천문대", PlanLook.Lab, -270, 300, 0, "OLCP", "VSOB", rich: 1.4f);
            Put(m, PlanProp.RadarDish, 0, -300, 265); Put(m, PlanProp.RadioTower, 0, -240, 325); Put(m, PlanProp.WatchTower, 0, -215, 280);
            m.Labels.Add(new PlanLabel("천문대", -270, 270, true));
            Rooms(m, "능선 산장", PlanLook.Cabin, 285, 310, 0, "RLKr", "BBSW", rich: 1.2f);
            Put(m, PlanProp.Campfire, 0, 285, 285); Put(m, PlanProp.PicnicTable, 0, 275, 288, 296, 288);
            m.Labels.Add(new PlanLabel("능선 산장", 285, 296, true));
            Put(m, PlanProp.WatchTower, 0, -80, 80, 85, 120, 200, 110, -220, 170, 30, 185);
            for (int i = 0; i < 6; i++) Put(m, PlanProp.Tent, i * 50, 180 + i % 3 * 12, i < 3 ? 130 : 145);
            Put(m, PlanProp.Campfire, 0, 186, 137.5f, 198, 137.5f);
            Scatter(m, rng, PlanProp.Rock, 70, -340, 10, 340, 200);
            Scatter(m, rng, PlanProp.FallenTree, 60, -340, 10, 340, 200);
            Scatter(m, rng, PlanProp.LogPile, 20, -340, 10, 340, 200);
            for (int i = 0; i < 7; i++)
                for (int k = 0; k < 2; k++) m.Groves.Add(new PlanGrove(-348 + i * 99.4f, 4 + k * 98, -249 + i * 99.4f, 102 + k * 98, 105));
            m.Groves.Add(new PlanGrove(-346, 202, -166, 346, 120));
            m.Groves.Add(new PlanGrove(222, 202, 346, 346, 70));
        }

        /// <summary>담장을 두른 연구소 단지. 남쪽 숲길 둘과 동쪽 보급로로 드나든다.</summary>
        static void Laboratory(MapPlan m, Random rng)
        {
            m.Paved.Add(new PlanRoad(-155, 204, 215, 340, false));
            var old = new MapPlan();
            WoodsPlan.Lab(old); WoodsPlan.Greenhouse(old);
            old.Labels.Add(new PlanLabel("인형 연구소", 0, 10)); old.Labels.Add(new PlanLabel("온실", 24, 11));
            Stamp(m, old, -8, 240, 0, true, 1.5f);
            Rooms(m, "실험동", PlanLook.Lab, -95, 245, 0, "CCLOPpV", "PPpSOCM", height: 4.4f, rich: 1.5f);
            Rooms(m, "배양동", PlanLook.Lab, 95, 240, 0, "OLCcPp", "SCCPpM", height: 4.4f, rich: 1.4f);
            Rooms(m, "경비대 막사", PlanLook.Metal, -95, 305, 0, "BBLRrB", "SBOKBW");
            Big(m, "배양 온실", PlanLook.Glasshouse, Use.Garden, -5, 305, 0, 26, 30, 3.6f);
            Big(m, "발전실", PlanLook.Metal, Use.Works, 60, 308, 0, 30, 22, 5f);
            Big(m, "시료 창고", PlanLook.Metal, Use.Store, 120, 308, 0, 28, 20, 4.8f, false, 1.3f);
            Put(m, PlanProp.Tank, 0, 160, 230, 166, 230, 160, 236, 166, 236);
            Put(m, PlanProp.WatchTower, 0, -148, 212, 148, 212, -148, 334, 175, 300);
            Put(m, PlanProp.Container, 0, 185, 235, 188, 235, 200, 240);
            Put(m, PlanProp.Ambulance, 90, 60, 215);
            SiteKit.DeconPost(m, -135, 306); SiteKit.SpecimenYard(m, 155, 292);
            // 이착륙장과 마당에 칠한 줄: 두 문에서 들어와 가운데 길로 모인다
            m.Keep.Add(new PlanRoad(190, 310, 210, 330));
            Outline(m, MarkLook.Yellow, 189, 309, 211, 331, 0.3f); Mark(m, MarkLook.White, 195.5f, 315, 196.5f, 325); Mark(m, MarkLook.White, 203.5f, 315, 204.5f, 325); Mark(m, MarkLook.White, 196.5f, 319.5f, 203.5f, 320.5f);
            foreach (var (x, z) in new[] { (188f, 308f), (212f, 308f), (188f, 332f), (212f, 332f) }) m.Lamps.Add(new PlanPoint(x, z));
            Put(m, PlanProp.Helicopter, 30, 176, 322); Put(m, PlanProp.PalletStack, 0, 184, 334); Loot(m, ContainerKind.Weapons, 181, 315, 0.9f); Foe(m, 184, 326);
            foreach (float x in new[] { -62.4f, -56.8f, 59.6f, 65.2f }) Mark(m, MarkLook.Yellow, x - 0.1f, 212, x + 0.1f, 274);
            Mark(m, MarkLook.Yellow, -150, 273.9f, 148, 274.1f); Mark(m, MarkLook.Yellow, -150, 280.4f, 148, 280.6f);
            for (int i = 0; i < 30; i++) Mark(m, MarkLook.White, -146 + i * 10, 277.1f, -142 + i * 10, 277.3f);
            foreach (float x in new[] { -64f, 67f }) foreach (float z in new[] { 222f, 250f }) m.Lamps.Add(new PlanPoint(x, z));
            foreach (float x in new[] { -130f, -95f, -40f, 35f, 90f, 135f }) m.Lamps.Add(new PlanPoint(x, 282.5f));
            // 담장: 네 칸마다 무너진 틈
            for (int i = 0; i < 74; i++)
            {
                float x = -153 + i * 4.1f;
                if (i % 9 == 6 || (x > -66 && x < -53) || (x > 56 && x < 69)) continue;
                Put(m, PlanProp.GardenWall, 0, x, 205);
            }
            for (int i = 0; i < 32; i++) if (i % 8 != 5) Put(m, PlanProp.GardenWall, 90, -156, 208.5f + i * 4.1f);
            Put(m, PlanProp.Barrier, 0, -62, 209, 60, 209);
            Put(m, PlanProp.Barrier, 90, 214, 262.5f, 220, 273.5f);
        }
    }
}
