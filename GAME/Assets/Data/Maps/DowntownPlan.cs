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
    /// 도심지 (700m). 뉴욕 센트럴 파크의 배치를 줄여 옮겼다. 북쪽이 위이고, 공원 안 시설의 앞뒤·좌우 순서는 실제와 같다.
    /// 남쪽부터 남동 연못·스케이트장·동물원·회전목마, 넓은 풀밭과 가로수 산책로, 분수 광장, 다리가 놓인 호수와 숲길, 성채와 대잔디밭,
    /// 동쪽의 미술관, 저수지, 북쪽 운동장, 정원, 북동 호수, 북서 숲. 가로지르는 길 넷이 공원을 끊고 지난다.
    /// </summary>
    public static class DowntownPlan
    {
        const float West = -138, East = 138, South = -250, North = 300;
        static readonly float[] s_Streets = { -175, -103, -34, 41, 101, 160, 236 };

        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 1857, Half = MapPlan.LargeHalf };
            var rng = new Random(1857);

            // ── 공원 바깥은 모두 포장된 땅 ──
            m.Paved.Add(new PlanRoad(-350, -350, West, 350, false));
            m.Paved.Add(new PlanRoad(East, -350, 350, 350, false));
            m.Paved.Add(new PlanRoad(West, -350, East, South, false));
            m.Paved.Add(new PlanRoad(West, North, East, 350, false));

            // ── 공원을 두른 큰길과 바깥 격자 ──
            m.Roads.Add(new PlanRoad(West - 12, -350, West, 350));
            m.Roads.Add(new PlanRoad(East, -350, East + 12, 350));
            m.Roads.Add(new PlanRoad(-350, South - 12, 350, South));
            m.Roads.Add(new PlanRoad(-350, North, 350, North + 12));
            m.Roads.Add(new PlanRoad(-250, -350, -242, 350));
            m.Roads.Add(new PlanRoad(242, -350, 250, 350));
            m.Roads.Add(new PlanRoad(-4, -350, 4, South - 12));
            foreach (float z in s_Streets)
            {
                bool through = z == -175 || z == -34 || z == 41 || z == 160;   // 공원을 가로지르는 길 넷
                if (through) m.Roads.Add(new PlanRoad(-350, z - 4, 350, z + 4));
                else
                {
                    m.Roads.Add(new PlanRoad(-350, z - 4, West - 12, z + 4));
                    m.Roads.Add(new PlanRoad(East + 12, z - 4, 350, z + 4));
                }
            }

            Exit(m, "subway_sw", "서남 광장 지하철역", -120, -242);
            Exit(m, "west", "서쪽 검문소", -338, 41);
            Exit(m, "east", "동쪽 다리", 338, -103);
            Exit(m, "south", "남쪽 큰길", 0, -338);
            Exit(m, "north", "북쪽 큰길", 144, 338);
            Exit(m, "subway_nw", "북서쪽 지하철역", -246, 338);
            Exit(m, "smuggler", "밀수꾼의 뒷길", 338, 236).Toll = true;
            Exit(m, "drain", "좁은 배수관", -338, -175).NoBackpack = true;
            Spawn(m, -338, -338, "north", "east", "subway_nw", "smuggler");
            Spawn(m, 338, -338, "west", "north", "subway_nw", "drain");
            Spawn(m, 338, 338, "west", "south", "subway_sw", "drain");
            Spawn(m, -338, 306, "south", "east", "subway_sw", "smuggler");
            Spawn(m, 338, 41, "west", "south", "subway_nw", "drain");

            Park(m, rng);
            Blocks(m, rng);
            // 지하철 입구: 앞 건물과 뒤 건물 사이의 너른 틈에
            foreach (var (x, z, a) in new[] { (-180f, -139f, 0), (-180f, 3f, 180), (-180f, 130f, 0), (180f, -139f, 180), (180f, 71f, 0), (180f, 198f, 180), (-30f, -300f, 0) })
            {
                float f = a == 0 ? -1f : 1f;
                Put(m, PlanProp.SubwayStairs, a, x, z); Put(m, PlanProp.StoneLantern, 0, x - 3.4f, z + f * 4, x + 3.4f, z + f * 4); Put(m, PlanProp.Mailbox, a, x + 3.4f, z); Put(m, PlanProp.Bench, 90, x - 3.6f, z);
                Mark(m, MarkLook.Tile, x - 4.4f, z - 5.6f, x + 4.4f, z + 5.6f); Loot(m, ContainerKind.Junk, x + 3.4f, z - f * 2.6f, 0.6f); Foe(m, x, z + f * 6.4f); Name(m, "지하철 입구", x, z);
            }

            foreach (float x in new[] { West - 13.5f, East + 13.5f, -251.5f, 251.5f }) LampsAlong(m, false, x, -330, 330, 30);
            foreach (float x in new[] { West + 1.5f, East - 1.5f }) LampsAlong(m, false, x, -240, 290, 30);
            LampsAlong(m, true, South + 1.5f, -130, 130, 26);
            LampsAlong(m, true, North - 1.5f, -130, 130, 26);
            Walkways(m);
            StreetFurniture(m, rng, true);
            Jam(m, rng, 60, South - 6, 96, 12); Jam(m, rng, -190, 41, 70, 8);
            Curbside(m, 1901, 46);
            foreach (var (x0, z0, x1, z1) in new[] { (-346f, -346f, -150f, 346f), (150f, -346f, 346f, 346f), (-138f, -346f, 138f, -262f), (-138f, 312f, 138f, 346f) })
            {
                Fill(m, rng, CityPool, x0, z0, x1, z1, 22);
                Fill(m, rng, CityGapPool, x0, z0, x1, z1, 15, 55);   // 남은 틈에는 작은 것
            }
            // 빌딩가의 가로수
            foreach (float x in new[] { -346f, -240f, 152f, 252f })
                for (float z = -346f; z < 330f; z += 84.5f) m.Groves.Add(new PlanGrove(x, z, x + 92f, z + 84.5f, 9));
            m.Groves.Add(new PlanGrove(-136, -346, 136, -264, 26)); m.Groves.Add(new PlanGrove(-136, 314, 136, 346, 12));
            Scatter(m, rng, PlanProp.Cliff, 12, -112, -228, 112, 288);
            Fill(m, rng, GardenPool, -114, -228, 114, 288, 30, 50);
            PathKit.Footpaths(m, 19, 110f, 80, true, -115, -229, 115, 290);
            Scatter(m, rng, PlanProp.Car, 90, -340, -340, 340, 340, -1, true);
            Scatter(m, rng, PlanProp.Barrier, 60, -340, -340, 340, 340, -1, true);
            Scatter(m, rng, PlanProp.Bench, 70, -112, -228, 112, 288);
            Scatter(m, rng, PlanProp.Rock, 60, -112, -228, 112, 288);
            Scatter(m, rng, PlanProp.FallenTree, 26, -112, -228, 112, 288);
            Scatter(m, rng, PlanProp.Boxes, 60, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.Planter, 50, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.BusStop, 16, -340, -340, 340, 340, 0);
            ScatterCrates(m, rng, 24, -340, -340, 340, 340);
            ScatterEnemies(m, rng, 140, -335, -335, 335, 335);
            ScatterSpots(m, rng, 6, 6);
            Landmarks(m, "시립 미술관", "관람차", "북쪽 운동장", "야전 병원");
            return m;
        }

        static void Path(MapPlan m, float x0, float z0, float x1, float z1) => m.Roads.Add(new PlanRoad(x0, z0, x1, z1, false));
        static void Water(MapPlan m, float x0, float z0, float x1, float z1) => m.Waters.Add(new PlanRoad(x0, z0, x1, z1));
        static void Name(MapPlan m, string t, float x, float z, bool major = false) => m.Labels.Add(new PlanLabel(t, x, z, major));

        static void Park(MapPlan m, Random rng)
        {
            Name(m, "중앙 공원", 0, 0, true);
            // 공원 안 순환로
            m.Roads.Add(new PlanRoad(-122, -236, -116, 298));
            m.Roads.Add(new PlanRoad(116, -236, 122, 298));
            m.Roads.Add(new PlanRoad(-122, -236, 122, -230));
            m.Roads.Add(new PlanRoad(-122, 291, 122, 297));

            // ── 남쪽 끝 ──
            Lake(m, 85, -216, 48, 20, 191); Name(m, "남동 연못", 85, -217);
            m.Paved.Add(new PlanRoad(8, -225, 48, -197, false)); m.Ice.Add(new PlanRoad(11, -222, 45, -200)); Name(m, "스케이트장", 28, -211);
            Outline(m, MarkLook.Carpet, 13, -220, 43, -202, 0.16f); Mark(m, MarkLook.Carpet, 27.85f, -219.8f, 28.15f, -202.2f); foreach (float x in new[] { 19f, 37f }) Mark(m, MarkLook.Dark, x - 0.1f, -219.8f, x + 0.1f, -202.2f); Outline(m, MarkLook.Dark, 25.5f, -213.5f, 30.5f, -208.5f, 0.12f);
            Put(m, PlanProp.GardenWall, 0, 12, -224, 16, -224, 24, -224, 32, -224, 40, -224, 44, -224, 12, -198, 20, -198, 28, -198, 36, -198, 44, -198);
            Big(m, "작은 동물원", PlanLook.Brick, Use.Museum, 98, -191, 0, 26, 18, 4f);
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                Put(m, i % 2 == 0 ? PlanProp.Pillar : PlanProp.Statue, 0, -14 + (float)Math.Cos(a) * 7, -205 + (float)Math.Sin(a) * 7);
            }
            Put(m, PlanProp.Carousel, 0, -14, -205); Name(m, "회전목마", -14, -205);
            Put(m, PlanProp.Statue, 0, -105, -222); Name(m, "서남 원형 광장", -105, -240);

            // ── 넓은 풀밭과 가로수 산책로 ──
            Put(m, PlanProp.FerrisWheel, 20, -80, -205); Name(m, "관람차", -80, -205); TownKit.FunFair(m, -52, -213);
            m.NoTrees.Add(new PlanRoad(-110, -168, -30, -112)); Name(m, "넓은 풀밭", -70, -140);
            Path(m, 12, -171, 22, -112); Name(m, "가로수 산책로", 17, -145);
            for (int i = 0; i < 6; i++) { Put(m, PlanProp.Bench, 90, 10.8f, -166 + i * 9, 23.2f, -166 + i * 9); }
            Put(m, PlanProp.Statue, 0, 17, -166, 17, -142);
            Rooms(m, "풀밭 식당", PlanLook.Manor, -92, -100, 0, "KLRr", "SBRr");
            Rooms(m, "야외 음악당", PlanLook.Chapel, 60, -140, 1, "RrL", "OSO");

            // ── 분수 광장과 호수 ──
            Path(m, -2, -112, 36, -99); Put(m, PlanProp.Fountain, 0, 17, -105.5f); Name(m, "분수 광장", 17, -105.5f);
            Put(m, PlanProp.Pillar, 0, 0, -110, 34, -110, 0, -101.5f, 34, -101.5f);
            Lake(m, -31, -74, 128, 40, 193, isles: new[] { (-68f, -73f, 7f, 5f) }, gaps: new[] { (-42f, -98f, -36f, -50f) }); Put(m, PlanProp.Rock, 0, -70, -73); Put(m, PlanProp.StoneLantern, 0, -66, -73);
            Path(m, -42, -96, -36, -54);                                                             // 활 모양 다리
            for (int i = 0; i < 7; i++) Put(m, PlanProp.GardenWall, 90, -41.7f, -88 + i * 4.1f, -36.3f, -88 + i * 4.1f);
            Name(m, "호수", -65, -72); Name(m, "다리", -39, -75);
            Put(m, PlanProp.Boat, 80, 8, -78, -20, -80); Put(m, PlanProp.Boat, 10, -54, -68);
            Rooms(m, "보트 선착장", PlanLook.Villa, 62, -82, 0, "KLRr", "SORr");
            Water(m, 92, -98, 110, -82); Name(m, "모형 배 연못", 101, -90);
            Name(m, "굽이 숲길", 45, -55);
            m.Groves.Add(new PlanGrove(2, -80, 112, -40, 100));

            // ── 성채·대잔디밭·미술관 ──
            Big(m, "성채 전망대", PlanLook.Stone, Use.Museum, -14, -18, 2, 22, 16, 5.6f);
            Lake(m, 25, -18.5f, 36, 12, 194); Name(m, "거북 연못", 25, -18);
            m.NoTrees.Add(new PlanRoad(-62, -9, 52, 35)); Name(m, "대잔디밭", -10, 14); Put(m, PlanProp.Obelisk, 0, 62, 10); Name(m, "돌기둥 기념비", 62, 10);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) Put(m, PlanProp.Bench, 0, -104 + i * 4.4f, -24 + k * 3f);
            Name(m, "야외 극장", -97, -14);
            Big(m, "시립 미술관", PlanLook.Stone, Use.Museum, 88, 3, 3, 50, 42, 6f, true, 1.5f);

            // ── 저수지 ──
            // 가운데를 남북으로 가르는 널길과 관측소: 둘레를 도는 것보다 훨씬 짧지만 숨을 곳이 없다
            Lake(m, 0, 100, 202, 87, 195, new[] { (-1.5f, 48f, 1.5f, 92f), (-1.5f, 107f, 1.5f, 152f), (-9f, 92f, 9f, 107f) });
            WoodsPlan.Cabin(m, "물 위 관측소", -5.5f, 95.5f, false, ContainerKind.Weapons); Put(m, PlanProp.StoneLantern, 0, -8, 93, 8, 93); Put(m, PlanProp.Boat, 85, 14, 99, -40, 80); Put(m, PlanProp.Boat, 10, 60, 118);
            Foe(m, 4, 93.5f, 0, 70, 0, 130); Name(m, "물 위 관측소", 0, 100);
            Trail(m, -110, 49, 110, 53); Trail(m, -110, 147, 110, 151); Trail(m, -110, 53, -105, 147); Trail(m, 105, 53, 110, 147);
            Name(m, "저수지", 0, 100, true);
            Rooms(m, "저수지 관리소", PlanLook.Stone, 128.5f - 60, 0 + 178, 0, "OLM", "SBK");

            // ── 북쪽 ──
            Path(m, -112, 168, -92, 206); Court(m, -102, 187); Name(m, "테니스장", -102, 180);
            m.NoTrees.Add(new PlanRoad(-84, 170, 50, 222)); Name(m, "북쪽 운동장", -46, 196);
            m.Keep.Add(new PlanRoad(-61, 175, 25, 217)); FieldHospital(m, 4, 196);
            Outline(m, MarkLook.White, -60, 176, 24, 216, 0.14f); Mark(m, MarkLook.White, -18.07f, 176, -17.93f, 216); Outline(m, MarkLook.White, -60, 186, -48, 206, 0.14f); Outline(m, MarkLook.White, 12, 186, 24, 206, 0.14f); Put(m, PlanProp.Goalpost, 90, -60.6f, 196); Put(m, PlanProp.Goalpost, 270, 24.6f, 196);
            Path(m, 66, 222, 112, 250); Put(m, PlanProp.Fountain, 0, 89, 236); Name(m, "정원", 89, 243);
            Put(m, PlanProp.Hedge, 0, 72, 226, 78, 226, 100, 226, 106, 226, 72, 246, 78, 246, 100, 246, 106, 246);
            Put(m, PlanProp.Hedge, 90, 69, 231, 69, 241, 109, 231, 109, 241);
            Lake(m, 84, 269, 56, 31, 196); Name(m, "북동 호수", 84, 270);
            Big(m, "호숫가 회관", PlanLook.Brick, Use.Banquet, 36, 270, 1, 24, 18, 4.4f);
            Lake(m, -24, 250, 28, 19, 197);
            m.Groves.Add(new PlanGrove(-114, 226, 24, 289, 170)); Name(m, "북쪽 숲", -65, 250);
            Big(m, "돌 요새", PlanLook.Stone, Use.Store, -85, 272, 0, 16, 14, 4.2f, false, 1.3f);

            m.Groves.Add(new PlanGrove(-114, -228, 114, -180, 60));
            m.Groves.Add(new PlanGrove(-114, -170, 114, -100, 80));
            m.Groves.Add(new PlanGrove(-114, -98, -40, -40, 30));
            m.Groves.Add(new PlanGrove(-114, -28, 114, 36, 50));
            m.Groves.Add(new PlanGrove(-114, 46, 114, 156, 60));
            m.Groves.Add(new PlanGrove(-114, 166, 114, 226, 50));
            foreach (var (x0, x1) in new[] { (-137f, -123f), (123f, 137f) }) m.Groves.Add(new PlanGrove(x0, -248, x1, 298, 80));
        }

        /// <summary>공원 바깥: 큰길 앞에는 공원을 바라보는 건물, 그 뒤로 상점·공공시설·사무 건물.</summary>
        static void Blocks(MapPlan m, Random rng)
        {
            var rows = new[] { -215f, -139f, -68f, 3f, 71f, 130f, 198f, 270f };
            var front = new (string name, PlanLook look, string s, string n)[]
            {
                // 서쪽 (남→북)
                ("방송국", PlanLook.Glass, "OOLOOR", "SOKOVO"), ("서쪽 아파트 1동", PlanLook.Brick, "GBLBBK", "KBBSBW"),
                ("옛 고급 아파트", PlanLook.Manor, "GRLBBB", "KBBVWS"), ("역사 협회", PlanLook.Stone, "OOLOSO", "KOOROB"),
                ("서쪽 아파트 2동", PlanLook.Brick, "BBLBR", "KBBSW"), ("서쪽 아파트 3동", PlanLook.Office, "KGLBB", "BBSBW"),
                ("동네 병원", PlanLook.Hospital, "CRLCCO", "BBCKSB"), ("음악 학교", PlanLook.Brick, "AALRrA", "WOAKOG"),
                // 동쪽 (남→북)
                ("특급 호텔", PlanLook.Hotel, "RrLTBB", "KBBBVW"), ("투자 은행", PlanLook.Glass, "OOLOOV", "SOKOOR"),
                ("대사관", PlanLook.Stone, "OOLROO", "SKOBBO"), ("동쪽 아파트 1동", PlanLook.Manor, "GBLBBK", "RBBSBW"),
                ("나선 미술관", PlanLook.Hospital, "RLlOO", "SOOKO"), ("동쪽 아파트 2동", PlanLook.Brick, "GBLBB", "KBSBW"),
                ("종합 병원", PlanLook.Hospital, "CCLRCC", "BBKBSC"), ("동쪽 아파트 3동", PlanLook.Office, "GKLBBB", "BBBSWR"),
            };
            var second = new (string name, PlanLook look, Use use)[]
            {
                ("서쪽 백화점", PlanLook.Glass, Use.Market), ("오페라 극장", PlanLook.Stone, Use.Chapel), ("지하 주차장", PlanLook.Metal, Use.Garage), ("자연사 박물관", PlanLook.Stone, Use.Museum),
                ("서쪽 식료품점", PlanLook.Shop, Use.Market), ("인쇄소", PlanLook.Metal, Use.Works), ("서쪽 도서관", PlanLook.Manor, Use.Library), ("대성당", PlanLook.Chapel, Use.Chapel),
                ("장난감 백화점", PlanLook.Shop, Use.Market), ("시립 도서관", PlanLook.Stone, Use.Library), ("고급 의류점", PlanLook.Glass, Use.Market), ("연회 회관", PlanLook.Hotel, Use.Banquet),
                ("동쪽 식료품점", PlanLook.Shop, Use.Market), ("택시 차고", PlanLook.Metal, Use.Garage), ("의약품 창고", PlanLook.Metal, Use.Store), ("동쪽 시장", PlanLook.Metal, Use.Market),
            };
            var outer = new[] { "OOLOOR", "BBLBWK", "TTLTTR", "OKLOOS" };
            var outerN = new[] { "SOKOOB", "KBBSWR", "SKOSMB", "OOROBO" };
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                for (int r = 0; r < rows.Length; r++)
                {
                    var f = front[side * 8 + r];
                    Rooms(m, f.name, f.look, s * 162, rows[r], side == 0 ? 3 : 1, f.s, f.n, height: 6f, rich: 1.2f);
                    var g = second[side * 8 + r];
                    bool wide = r == 3 && side == 0;
                    Big(m, g.name, g.look, g.use, s * 209, rows[r], r % 2 == 0 ? 0 : 2, 38, wide ? 44 : 30, 6f, wide || r == 1, 1.2f);
                    // 정문 앞 타일 광장: 화분과 의자, 깃대
                    float way = r % 2 == 0 ? -1f : 1f, face = rows[r] + way * (wide ? 22f : 15f), gx = s * 209;
                    Mark(m, MarkLook.Tile, gx - 17, Math.Min(face + way * 0.6f, face + way * 9.6f), gx + 17, Math.Max(face + way * 0.6f, face + way * 9.6f));
                    foreach (float dx in new[] { -15.6f, -5f, 5f, 15.6f }) Put(m, PlanProp.Planter, 0, gx + dx, face + way * 8.4f);
                    foreach (float dx in new[] { -10.3f, 10.3f }) Put(m, PlanProp.Bench, way < 0 ? 180 : 0, gx + dx, face + way * 8.4f);
                    Put(m, PlanProp.Flagpole, 0, gx - 15.6f, face + way * 3); Put(m, r % 3 == 0 ? PlanProp.Statue : PlanProp.BikeRack, 0, gx + 14.6f, face + way * 3.4f);
                    int k = (r + side * 2) % 4;
                    Rooms(m, (side == 0 ? "서쪽 " : "동쪽 ") + new[] { "사무 건물", "주상 아파트", "상가 건물", "관청" }[k], new[] { PlanLook.Glass, PlanLook.Brick, PlanLook.Shop, PlanLook.Office }[k],
                        s * 300, rows[r] - 12, 0, outer[k], outerN[k], height: 5.6f);
                    if (r % 2 == 0) Parking(m, rng, s * 300, rows[r] + 13, 44, 20);
                    else
                    {
                        Path(m, s * 300 - 20, rows[r] + 4, s * 300 + 20, rows[r] + 20);
                        Put(m, PlanProp.Fountain, 0, s * 300, rows[r] + 12);
                        Put(m, PlanProp.Bench, 90, s * 300 - 8, rows[r] + 12, s * 300 + 8, rows[r] + 12);
                    }
                }
            }
            // 남쪽 고층가
            Rooms(m, "남쪽 특급 호텔", PlanLook.Hotel, 75, -285, 2, "TRrLlRrTG", "KBBBBBWVS", height: 6f, rich: 1.3f);
            Rooms(m, "언론사", PlanLook.Glass, -75, -285, 2, "OOOLlOORr", "SOOMOOKOB", height: 6f, rich: 1.2f);
            Big(m, "증권 거래소", PlanLook.Stone, Use.Library, -70, -325, 0, 46, 28, 6f, true, 1.4f);
            Big(m, "남쪽 백화점", PlanLook.Glass, Use.Market, 75, -325, 0, 52, 30, 6f);
            Rooms(m, "남서 사무 건물", PlanLook.Glass, -200, -305, 2, "OOLOORS", "KOOOSOB", height: 6f);
            Rooms(m, "남동 사무 건물", PlanLook.Glass, 200, -305, 2, "SOLOORr", "KOOBSOO", height: 6f);
            Big(m, "버스 터미널", PlanLook.Metal, Use.Garage, -300, -305, 2, 44, 34, 5.4f);
            Big(m, "전시장", PlanLook.Glass, Use.Museum, 300, -305, 2, 44, 34, 5.6f);
            // 북쪽 주택가
            foreach (var (x, i) in new[] { (-190f, 0), (-90f, 1), (-20f, 2), (60f, 3), (200f, 4) })
                Rooms(m, $"북쪽 연립주택 {i + 1}동", PlanLook.Brick, x, 331, 0, "GBLBBK", "KBRBSW");

            Name(m, "서쪽 거리", -209, 30, true); Name(m, "동쪽 거리", 209, 30, true);
            Name(m, "남쪽 고층가", 0, -300, true); Name(m, "북쪽 주택가", 0, 320, true);
        }
    }
}
