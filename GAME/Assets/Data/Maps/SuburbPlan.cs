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
    /// 폐쇄 주거 구역 (700m). 저택과 놀이터가 있는 옛 동네(<see cref="ResidentialPlan"/>)를 한가운데 두고,
    /// 둘레로 주택가, 아파트 단지, 상점가, 학교, 묘지, 텃밭이 이어진다.
    /// </summary>
    public static class SuburbPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 2719, Half = MapPlan.LargeHalf };
            var rng = new Random(2719);
            m.Roads.Add(new PlanRoad(-350, -4, 350, 4));
            m.Roads.Add(new PlanRoad(-42, -350, -36, 350));
            m.Roads.Add(new PlanRoad(34, -350, 40, 350));
            foreach (float x in new[] { -204f, 198f }) m.Roads.Add(new PlanRoad(x, -350, x + 6, 350));
            foreach (float z in new[] { 118f, -124f, 220f, -226f }) m.Roads.Add(new PlanRoad(-350, z, 350, z + 6));
            // 블록 안쪽의 좁은 길: 건물과 건물을 잇는다
            foreach (var r in new[]
            {
                (-127f, 226f, -123.5f, 350f), (-198f, 284f, -42f, 287.5f), (255f, 226f, 258.5f, 350f), (204f, 282f, 350f, 285.5f), (118f, 226f, 121.5f, 264f), (-272f, 226f, -268.5f, 267f),
                (-300f, 4f, -296.5f, 118f), (-296.5f, 62f, -204f, 65.5f), (-198f, 53f, -42f, 56.5f), (-100f, 4f, -96.5f, 53f), (86f, 4f, 89.5f, 118f), (204f, 55f, 350f, 58.5f),
                (-350f, -72f, -204f, -68.5f), (-198f, -62f, -42f, -58.5f), (40f, -78f, 198f, -74.5f), (204f, -74f, 350f, -70.5f),
                (-178f, -350f, -174.5f, -226f), (-198f, -250f, -42f, -246.5f), (40f, -256f, 198f, -252.5f), (204f, -262f, 350f, -258.5f),
                // 개천 북쪽 둑의 산책로
                (-350f, 179.5f, -204f, 183f), (-198f, 179.5f, -42f, 183f), (-36f, 179.5f, 34f, 183f), (40f, 179.5f, 198f, 183f), (204f, 179.5f, 350f, 183f),
            }) m.Roads.Add(new PlanRoad(r.Item1, r.Item2, r.Item3, r.Item4, false));
            Stamp(m, ResidentialPlan.District(), 0, 0, 0, false);

            Exit(m, "west", "서쪽 산책로", -338, 0);
            Exit(m, "east", "동쪽 검문소", 338, 0);
            Exit(m, "north", "북쪽 터널", 37, 338);
            Exit(m, "south", "남쪽 정류장", -39, -338);
            Exit(m, "school", "학교 뒷문", 201, 338);
            Exit(m, "market", "시장 화물로", -201, -338);
            Exit(m, "smuggler", "밀수꾼의 뒷길", 338, -223).Toll = true;
            Exit(m, "drain", "좁은 배수관", -338, 223).NoBackpack = true;
            Spawn(m, -335, 335, "east", "south", "market", "smuggler");
            Spawn(m, 335, 335, "west", "south", "market", "drain");
            Spawn(m, 335, -335, "west", "north", "school", "drain");
            Spawn(m, -335, -335, "north", "east", "school", "smuggler");
            Spawn(m, 338, 90, "west", "south", "market", "drain");
            Spawn(m, -338, -90, "north", "east", "school", "smuggler");

            Houses(m);

            // ── 북쪽: 학교와 아파트 단지 ──
            Rooms(m, "초등학교 본관", PlanLook.Brick, 120, 275, 0, "AALRrAGCO", "SOAAKAAHW", 6.6f, 7f);
            Big(m, "학교 강당", PlanLook.Metal, Use.Chapel, 170, 315, 0, 26, 28, 5.5f);
            m.NoTrees.Add(new PlanRoad(72, 292, 150, 340));
            Put(m, PlanProp.Swing, 0, 80, 300, 80, 308); Put(m, PlanProp.Slide, 0, 90, 304);
            for (int i = 0; i < 4; i++) Rooms(m, $"푸른 아파트 {i + 1}동", PlanLook.Office, i % 2 == 0 ? -160 : -90, i < 2 ? 260 : 310, 0, "GBLBBK", "KBBSWR");
            Rooms(m, "새마을 아파트 1동", PlanLook.Hospital, 290, 262, 0, "GBLBBK", "SBBKBW");
            Rooms(m, "새마을 아파트 2동", PlanLook.Hospital, 290, 305, 0, "KGLBBB", "BBRBWS");
            Big(m, "언덕 교회", PlanLook.Chapel, Use.Chapel, -270, 285, 0, 22, 32, 5.5f, true, 1.2f);
            for (int i = 0; i < 6; i++) for (int k = 0; k < 3; k++) Put(m, PlanProp.Grave, 0, -320 + i * 5, 290 + k * 6);

            YardKit.BackYard(m, 3, -160, 239); YardKit.BackYard(m, 4, -90, 239); YardKit.BackYard(m, 1, 290, 239);

            // ── 서쪽: 상점가 ──
            Big(m, "대형 상점", PlanLook.Shop, Use.Market, -270, -45, 2, 48, 32, 4.8f, true, 1.2f);
            Parking(m, rng, -270, -95, 50, 32);
            Rooms(m, "서쪽 상가", PlanLook.Shop, -130, -35, 2, "TTLTTRr", "SSKSOMB");
            Rooms(m, "동네 의원", PlanLook.Hospital, -125, -85, 0, "RLCCO", "CBBKS", rich: 1.2f);
            Rooms(m, "우체국", PlanLook.Brick, -270, 35, 0, "OLOS", "SKBO");
            Rooms(m, "파출소", PlanLook.Office, -130, 35, 0, "OLV", "SBK", rich: 1.2f);
            // ── 동쪽: 공동 시설 ──
            Big(m, "동네 도서관", PlanLook.Manor, Use.Library, 130, -45, 2, 36, 26, 4.6f);
            Rooms(m, "노인정", PlanLook.CreamHouse, 125, -90, 0, "RLBB", "KBSW");
            Big(m, "버스 차고", PlanLook.Metal, Use.Buses, 275, -45, 2, 44, 30, 5f);
            Rooms(m, "빈 호텔", PlanLook.Manor, 270, 40, 0, "GBRLlRBBS", "BBKBBBBVW", rich: 1.2f);
            Rooms(m, "동쪽 상가", PlanLook.Shop, 130, 35, 0, "TTLTT", "SKROS");
            // ── 남쪽: 시장과 텃밭 ──
            Big(m, "재래시장", PlanLook.Metal, Use.Bazaar, -130, -285, 0, 60, 34, 5f);
            Big(m, "농기구 창고", PlanLook.Metal, Use.Store, 110, -275, 0, 28, 20, 4.6f);
            Big(m, "비닐 온실", PlanLook.Glasshouse, Use.Garden, 165, -285, 0, 18, 30, 3.4f);
            Big(m, "작은 온실", PlanLook.Glasshouse, Use.Garden, 75, -300, 0, 16, 24, 3.4f);
            Rooms(m, "농가", PlanLook.Cabin, 270, -285, 0, "BLRK", "SBBS");
            Big(m, "마을 체육관", PlanLook.Metal, Use.Banquet, -1, 285, 0, 40, 30, 5f);
            Big(m, "목공소", PlanLook.Metal, Use.Works, -1, -280, 0, 36, 26, 4.8f);
            // 북쪽 집들 뒤로 흐르는 개천: 찻길에는 돌다리, 뒷마당 사이에는 널빤지 다리
            River(m, true, 5f, new[] { (-350f, 170f), (-280f, 174f), (-201f, 171f), (-120f, 175f), (-39f, 171f), (37f, 172f), (110f, 168f), (201f, 172f), (280f, 175f), (350f, 171f) },
                (-275f, 3f, false), (-201f, 12.5f, true), (-120f, 3f, false), (-39f, 12.5f, true), (0f, 3f, false), (37f, 12.5f, true), (118f, 3f, false), (201f, 12.5f, true), (275f, 3f, false));
            foreach (float x in new[] { 118f, 275f })   // 서쪽 끝은 동네 수영장, 그 옆은 인형들의 잔치
                foreach (float z in new[] { -172f })
                {
                    // 집 뒤 공터: 작은 쉼터와 텃밭
                    Put(m, PlanProp.Fountain, 0, x, z); Put(m, PlanProp.Bench, 0, x - 5, z + 6, x + 5, z + 6, x - 5, z - 6, x + 5, z - 6);
                    Put(m, PlanProp.Swing, 0, x + 15, z); Put(m, PlanProp.Slide, 0, x - 15, z);
                }
            // ── 동네 시설 ──
            GasStation(m, -236, 98, true);
            FireStation(m, -130, 84);
            DriveIn(m, rng, 128, 88);
            Stadium(m, 275, 88);
            Bandstand(m, 0, 326);
            SwimmingPool(m, -270, -175); Ballpark(m, -232, 250); BusTerminal(m, -1, -96); CreekSide(m); PuppetShow(m, -1, -185); DollFeast(m, -121, -178); ScarecrowField(m, -226, -178);
            Rooms(m, "동부 경찰서", PlanLook.Office, 275, -92, 0, "OLVO", "SOKB", rich: 1.5f);
            m.Paved.Add(new PlanRoad(258, -118, 292, -101, false)); m.NoTrees.Add(new PlanRoad(257, -118, 293, -100));
            Put(m, PlanProp.Car, 0, 264, -112, 268, -112, 286, -112); Put(m, PlanProp.Barrier, 0, 278, -116);
            Put(m, PlanProp.Sandbags, 0, 262, -106, 288, -106); Put(m, PlanProp.Flagpole, 0, 275, -106);
            Big(m, "곡물 창고", PlanLook.Metal, Use.Store, 305, -318, 0, 30, 20, 5f, false, 1.1f);
            Put(m, PlanProp.GardenBed, 0, 226, -330, 232, -330, 238, -330, 226, -325, 232, -325, 238, -325, 226, -320, 232, -320, 238, -320); Put(m, PlanProp.Scarecrow, 0, 235, -315); Put(m, PlanProp.Tractor, 20, 250, -326);
            // 연못과 낚시 마루
            Lake(m, -272, -283, 64, 56, 272, new[] { (-273.5f, -276f, -270.5f, -248f), (-279f, -287f, -265f, -276f) }); m.Labels.Add(new PlanLabel("연못", -272, -296));
            Put(m, PlanProp.Bench, 0, -275.5f, -285.4f, -268.5f, -285.4f); Put(m, PlanProp.Boxes, 0, -278, -277); Put(m, PlanProp.Boat, 75, -285, -272, -259, -290); Loot(m, ContainerKind.Medical, -266, -277, 0.8f); Foe(m, -272, -281);

            Put(m, PlanProp.Windmill, 0, 130, -268); m.Labels.Add(new PlanLabel("풍차", 130, -268)); Put(m, PlanProp.Carousel, 0, 150, -66); m.Labels.Add(new PlanLabel("회전목마", 150, -66));
            m.Labels.Add(new PlanLabel("개천", 80, 171)); m.Labels.Add(new PlanLabel("옛 동네", 0, 50, true));
            m.Labels.Add(new PlanLabel("아파트 단지", -125, 285, true));
            m.Labels.Add(new PlanLabel("초등학교", 120, 300, true));
            m.Labels.Add(new PlanLabel("상점가", -200, -60, true));
            m.Labels.Add(new PlanLabel("시장", -130, -262, true));
            m.Labels.Add(new PlanLabel("텃밭", 130, -262, true));
            m.Labels.Add(new PlanLabel("묘지", -308, 296));

            m.Groves.Add(new PlanGrove(-348, 230, -212, 348, 90));
            m.Groves.Add(new PlanGrove(-190, 230, -46, 348, 40));
            m.Groves.Add(new PlanGrove(44, 230, 194, 348, 40));
            m.Groves.Add(new PlanGrove(210, 230, 348, 348, 50));
            m.Groves.Add(new PlanGrove(-348, -348, -212, -230, 80));
            m.Groves.Add(new PlanGrove(-194, -348, 194, -230, 70));
            m.Groves.Add(new PlanGrove(208, -348, 348, -230, 80));
            m.Groves.Add(new PlanGrove(-348, 8, -78, 116, 70));
            m.Groves.Add(new PlanGrove(78, 8, 348, 116, 70));
            m.Groves.Add(new PlanGrove(-348, -118, -78, -8, 50));
            m.Groves.Add(new PlanGrove(78, -118, 348, -8, 50));
            m.Groves.Add(new PlanGrove(-348, 126, 348, 218, 90));
            m.Groves.Add(new PlanGrove(-348, -218, 348, -126, 90));
            foreach (float z in new[] { 5.5f, 125.5f, -117f, 227f, -219f }) LampsAlong(m, true, z, -330, 330);
            foreach (float x in new[] { -205.5f, 205.5f }) LampsAlong(m, false, x, -320, 320);
            foreach (float x in new[] { -43.5f, 41.5f }) { LampsAlong(m, false, x, 90, 330); LampsAlong(m, false, x, -330, -90); }
            Walkways(m);
            Promenade(m, 44f);
            StreetFurniture(m, rng, true);
            Curbside(m, 2720, 22);
            Scatter(m, rng, PlanProp.BrokenWall, 18, -340, -340, 340, 340);
            Fill(m, rng, TownPool, -345, -345, 345, 345, 25);
            PathKit.Footpaths(m, 21, 70f, 35);
            Scatter(m, rng, PlanProp.Car, 90, -340, -340, 340, 340, -1, true);
            Scatter(m, rng, PlanProp.Hedge, 110, -340, -340, 340, 340, 0);
            Scatter(m, rng, PlanProp.Hedge, 60, -340, -340, 340, 340, 90);
            Scatter(m, rng, PlanProp.GardenWall, 80, -340, -340, 340, 340, 0);
            Scatter(m, rng, PlanProp.Boxes, 50, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.Bench, 40, -340, -340, 340, 340, 0);
            Scatter(m, rng, PlanProp.Barrier, 40, -340, -340, 340, 340, -1, true);
            ScatterCrates(m, rng, 24, -340, -340, 340, 340);
            ScatterEnemies(m, rng, 130, -335, -335, 335, 335);
            ScatterSpots(m, rng, 6, 6);
            DenseKit.Thicken(m, 7202, DenseKit.Town, 50, 14, 60, 150);
            DenseKit.FurnishGaps(m, 8607);
            HallKit.DressHalls(m, 8707);
            QuietPlaces.Dress(m, "residential");
            Landmarks(m, "버스 종점", "운동장", "자동차 극장", "인형극 마당", "인형들의 잔치", "허수아비 밭");
            return m;
        }

        /// <summary>개천가: 남쪽 둑의 빨래터와 텃밭, 뒤집어 둔 나룻배, 물을 바라보는 의자.</summary>
        static void CreekSide(MapPlan m)
        {
            int n = 0;
            foreach (float x in new[] { -318f, -240f, -160f, -78f, 72f, 158f, 238f, 312f })
            {
                switch (n++ % 4)
                {
                    case 0:   // 빨래터: 납작돌과 빨랫줄
                        m.Paved.Add(new PlanRoad(x - 5, 160, x + 5, 165.6f, false)); Put(m, PlanProp.ClothesLine, 0, x - 2.4f, 161, x + 2.4f, 162.8f); Put(m, PlanProp.Bench, 0, x + 6.8f, 163); Put(m, PlanProp.Boxes, 0, x - 6.4f, 162);
                        Loot(m, ContainerKind.Medical, x - 6.4f, 164.4f, 0.6f); Foe(m, x, 164.6f); m.Labels.Add(new PlanLabel("개천 빨래터", x, 163)); break;
                    case 1:   // 낚시꾼 자리
                        Put(m, PlanProp.Boat, 70, x - 4, 162.4f); Put(m, PlanProp.FishRack, 0, x + 3, 161); Put(m, PlanProp.Campfire, 0, x + 3, 164); Put(m, PlanProp.Boxes, 0, x + 6, 163);
                        Loot(m, ContainerKind.Junk, x + 6, 161, 0.7f); Foe(m, x + 0.4f, 163.4f); break;
                    case 2:   // 둑의 텃밭
                        Put(m, PlanProp.GardenBed, 0, x - 5, 160.6f, x - 1.4f, 160.6f, x + 2.2f, 160.6f, x - 5, 163.2f, x - 1.4f, 163.2f); Put(m, PlanProp.Scarecrow, 0, x + 2, 163.4f); Put(m, PlanProp.Shed, 0, x + 6.4f, 161.4f);
                        Loot(m, ContainerKind.Junk, x + 6.4f, 164, 0.6f); break;
                    default:  // 물가 쉼터
                        Put(m, PlanProp.PicnicTable, 0, x - 3, 162); Put(m, PlanProp.Bench, 0, x + 2, 164); Put(m, PlanProp.StoneLantern, 0, x - 6, 163.6f, x + 5, 163.6f); Put(m, PlanProp.Planter, 0, x + 3, 161);
                        Loot(m, ContainerKind.Weapons, x + 5, 161.4f, 0.4f); Foe(m, x, 160.6f); break;
                }
            }
        }

        /// <summary>동서 길 두 줄을 따라 마주 보는 작은 집들.</summary>
        static void Houses(MapPlan m)
        {
            var looks = new[] { PlanLook.CreamHouse, PlanLook.BlueHouse, PlanLook.Brick, PlanLook.GreenHouse };
            var kinds = new[] { ContainerKind.Junk, ContainerKind.Medical, ContainerKind.Weapons };
            int n = 0;
            foreach (var (z, back) in new[] { (130f, false), (204f, true), (-218f, false), (-140f, true) })
                foreach (float x in new[] { -330f, -296f, -262f, -228f, -186f, -152f, -118f, -84f, -30f, 8f, 54f, 88f, 122f, 156f, 214f, 248f, 282f, 316f })
                {
                    if ((n * 7 + 3) % 5 == 0) { n++; continue; }   // 빈터
                    var look = looks[(n * 3 + (back ? 1 : 0)) % looks.Length];
                    var a = kinds[n % 3]; var b = kinds[(n + 1) % 3];
                    switch (n % 7)
                    {
                        case 0: case 5: ResidentialPlan.HouseA(m, "주택", look, x, z, n % 4 == 0, back, a, b); break;
                        case 2: ResidentialPlan.HouseC(m, "주택", look, x, z, n % 4 == 0, back, a, b); break;
                        case 4: ResidentialPlan.HouseD(m, "주택", look, x, z, n % 4 == 0, back, a, b); break;
                        case 6: ResidentialPlan.HouseE(m, "옷 짓는 집", look, x, z, n % 4 == 0, back, a, b); break;
                        default: ResidentialPlan.HouseB(m, "주택", look, x, z, n % 4 == 1, back, a, b); break;
                    }
                    Yard(m, x + 6f, z + 5f, back, z == -218f ? 2f : 6f, n);
                    n++;
                }
        }

        /// <summary>집 한 채의 마당: 앞 울타리와 차 대는 길, 뒷마당 울타리 안의 텃밭·빨랫줄·헛간·놀이 기구.</summary>
        static void Yard(MapPlan m, float cx, float cz, bool back, float front, int n)
        {
            var t = new MapPlan();
            // 차 대는 길 (집 오른쪽)
            t.Roads.Add(new PlanRoad(6.6f, -5 - front, 9.8f, 3, false));
            if (n % 3 != 1) Put(t, PlanProp.Car, n % 2 * 180 + n % 5 - 2, 8.2f, 0.4f);
            if (front > 4f)
            {
                Put(t, n % 2 == 0 ? PlanProp.PicketFence : PlanProp.Hedge, 0, -7.4f, -8.4f);
                Put(t, PlanProp.Mailbox, 0, 5.4f, -9.6f);
                if (n % 4 != 2) Put(t, PlanProp.Planter, 0, 3.4f, -6.2f);
            }
            // 뒷마당 울타리: 집 옆으로 돌아 들어간다
            Put(t, PlanProp.PicketFence, 0, -7.4f, 17.6f, -3.3f, 17.6f, 0.8f, 17.6f, 4.9f, 17.6f);
            Put(t, PlanProp.PicketFence, 90, -9.6f, 15.4f, -9.6f, 11.3f, 9.4f, 11.3f, 9.4f, 15.4f);
            switch (n % 6)
            {
                case 0: Put(t, PlanProp.GardenBed, 0, -5.6f, 14.8f, -5.6f, 12.4f, -1.8f, 14.8f); Put(t, PlanProp.Shed, 0, 6, 14.6f); Put(t, PlanProp.ClothesLine, 0, 2.2f, 11.4f); break;
                case 1: Put(t, PlanProp.Swing, 0, -5.6f, 13.8f); Put(t, PlanProp.Sandbox, 0, -0.6f, 14.4f); Put(t, PlanProp.PicnicTable, 0, 5.4f, 13.4f); break;
                case 2: Put(t, PlanProp.ClothesLine, 0, -4.6f, 14.6f, -4.6f, 12.6f); Put(t, PlanProp.Workbench, 0, 1.6f, 15.8f); Put(t, PlanProp.PalletStack, 0, 4.6f, 15); Put(t, PlanProp.Dumpster, 90, 7.4f, 12.6f); break;
                case 3: Put(t, PlanProp.Well, 0, -5.6f, 13.6f); Put(t, PlanProp.GardenBed, 90, -1.4f, 13.4f, 1.4f, 13.4f, 4.2f, 13.4f); Put(t, PlanProp.Scarecrow, 0, 6.6f, 14); break;
                case 4: Put(t, PlanProp.Shed, 90, -7, 14); Put(t, PlanProp.LogPile, 0, -1.8f, 15.6f); Put(t, PlanProp.PicnicTable, 20, 3, 13); Put(t, PlanProp.BikeRack, 0, 6.8f, 15.2f); break;
                default: Put(t, PlanProp.JungleGym, 0, -5.4f, 13.6f); Put(t, PlanProp.Seesaw, 0, -0.4f, 14.4f); Put(t, PlanProp.Bench, 0, 4.4f, 15.8f); Put(t, PlanProp.StoneLantern, 0, 6.8f, 12.4f); break;
            }
            if (n % 2 == 1) Crate(t, ContainerKind.Junk, -7.8f, 11.2f, 0, 0.35f);
            Stamp(m, t, cx, cz, back ? 2 : 0);
        }
    }
}
