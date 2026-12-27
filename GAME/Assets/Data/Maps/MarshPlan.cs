using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.BuildingKit;
using static Dollcov.Data.SceneKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 가라앉은 습지 (700m). 물길 넷이 땅을 아홉 조각으로 나누고, 둑길과 널다리가 그 사이를 잇는다.
    /// 가운데에 물에 잠겨 가는 마을과 성당, 북쪽에 농장 저택, 남쪽에 요양원, 서쪽에 벌목장, 동쪽에 새우 가공 공장이 있다.
    /// </summary>
    public static class MarshPlan
    {
        public static MapPlan Create()
        {
            var m = new MapPlan { LookSeed = 8080, Half = MapPlan.LargeHalf };
            var rng = new Random(8080);
            // ── 둑길 ──
            foreach (float z in new[] { -240f, -80f, 90f, 250f }) Trail(m, -350, z, 350, z + 5);
            foreach (float x in new[] { -230f, -70f, 100f, 250f }) Trail(m, x, -350, x + 5, 350);

            Exit(m, "west", "서쪽 둑길", -338, 92.5f);
            Exit(m, "east", "동쪽 둑길", 338, -77.5f);
            Exit(m, "north", "북쪽 뱃길", 102.5f, 338);
            Exit(m, "south", "남쪽 선착장", -67.5f, -338);
            Exit(m, "logging", "벌목꾼 길", -338, -237.5f);
            Exit(m, "plant", "공장 하역장", 338, 252.5f);
            Exit(m, "smuggler", "밀수꾼의 뱃길", 252.5f, -338).Toll = true;
            Exit(m, "drain", "막힌 수문", -227.5f, 338).NoBackpack = true;
            Spawn(m, -338, 205, "east", "south", "smuggler", "plant");
            Spawn(m, 338, 205, "west", "south", "logging", "drain");
            Spawn(m, 338, -205, "west", "north", "logging", "drain");
            Spawn(m, -335, -335, "east", "north", "plant", "smuggler");
            Spawn(m, -338, 10, "east", "north", "plant", "smuggler");
            Spawn(m, 212, 338, "west", "south", "logging", "smuggler");

            // ── 물길 넷: 둑길마다 다리가 있고 그 사이에 널다리가 드문드문 놓였다 ──
            River(m, true, 11f, new[] { (-350f, -166f), (-290f, -156f), (-227.5f, -160f), (-150f, -164f), (-67.5f, -158f), (15f, -166f), (102.5f, -160f), (175f, -156f), (252.5f, -162f), (300f, -168f), (350f, -160f) },
                (-290f, 3f, false), (-227.5f, 8.5f, true), (-67.5f, 8.5f, true), (15f, 3f, false), (102.5f, 8.5f, true), (252.5f, 8.5f, true), (305f, 3f, false));
            River(m, true, 11f, new[] { (-350f, 172f), (-280f, 166f), (-227.5f, 170f), (-150f, 174f), (-67.5f, 168f), (20f, 175f), (102.5f, 170f), (175f, 166f), (252.5f, 170f), (305f, 176f), (350f, 170f) },
                (-280f, 3f, false), (-227.5f, 8.5f, true), (-67.5f, 8.5f, true), (20f, 3f, false), (102.5f, 8.5f, true), (252.5f, 8.5f, true), (300f, 3f, false));
            // 서쪽 물길은 가운데에서 넓은 못이 되고, 그 위에 수상 마을이 떠 있다
            River(m, false, 9f, new[] { (-350f, -154f), (-290f, -146f), (-237.5f, -150f), (-160f, -152f), (-77.5f, -148f), (-44f, -150f) },
                (-290f, 3f, false), (-237.5f, 8.5f, true), (-77.5f, 8.5f, true));
            River(m, false, 9f, new[] { (61f, -151f), (92.5f, -150f), (170f, -147f), (252.5f, -150f), (300f, -156f), (350f, -150f) },
                (92.5f, 8.5f, true), (252.5f, 8.5f, true), (300f, 3f, false));
            River(m, false, 9f, new[] { (-350f, 178f), (-295f, 172f), (-237.5f, 175f), (-160f, 177f), (-77.5f, 175f), (0f, 181f), (92.5f, 176f), (170f, 173f), (252.5f, 175f), (300f, 180f), (350f, 175f) },
                (-295f, 3f, false), (-237.5f, 8.5f, true), (-77.5f, 8.5f, true), (0f, 3f, false), (92.5f, 8.5f, true), (252.5f, 8.5f, true), (300f, 3f, false));

            Village(m);
            FloatingVillage(m);
            Manor(m);
            Sanatorium(m);
            Logging(m);
            Plant(m, rng);
            Edges(m);
            TownKit.Paddies(m, 62, 211); TownKit.Stranded(m, -31, 199); TownKit.DrownedGraves(m, 71, -269); TownKit.BoatYard(m, 302, -257); TownKit.SunkenTrain(m, 139, -256); TownKit.ScarecrowField(m, -257, -110); TownKit.PondPavilion(m, 283, -133, 8804); TownKit.BalloonCrash(m, 32, 326); SiteKit.DriftedHomes(m, -254, 66);

            // ── 늪 웅덩이: 못마다 다른 이야기 ──
            int pond = 0;
            foreach (var (x, z, w, d) in new[]
            {
                (140f, 30f, 34f, 40f), (215f, 50f, 34f, 30f), (215f, -35f, 36f, 28f), (-190f, -120f, 34f, 24f),
                (-105f, -120f, 36f, 26f), (140f, -118f, 40f, 24f), (215f, -118f, 32f, 24f), (30f, -118f, 46f, 20f), (-190f, 215f, 34f, 28f), (-110f, 212f, 38f, 26f), (140f, 212f, 36f, 26f), (212f, 212f, 34f, 24f),
                (30f, 130f, 50f, 20f), (-110f, 130f, 34f, 22f), (140f, 130f, 32f, 24f), (-190f, -290f, 30f, 40f), (-110f, -295f, 34f, 36f), (140f, -295f, 36f, 40f), (-190f, 300f, 32f, 36f), (215f, 300f, 34f, 36f), (-290f, -120f, 40f, 22f), (300f, 130f, 42f, 22f),
            })
            {
                if (!Empty(m, x - w * 0.5f, z - d * 0.5f, x + w * 0.5f, z + d * 0.5f)) continue;
                YardKit.StoryPond(m, pond++, x, z, w * 0.94f, d, rng.Next(10000));
            }

            foreach (var (t, x, z) in new[] { ("물에 잠긴 마을", 15f, 5f), ("수상 마을", -150f, 24f), ("농장 저택", 15f, 300f), ("요양원", 15f, -290f), ("벌목장", -290f, 40f), ("새우 가공 공장", 300f, 0f), ("수질 연구소", -290f, 300f), ("양수장", 300f, -300f) })
                m.Labels.Add(new PlanLabel(t, x, z, true));

            foreach (float x in new[] { -72.5f, 107.5f }) LampsAlong(m, false, x, -70, 80, 30);
            LampsAlong(m, true, 97.5f, -60, 90, 30); LampsAlong(m, true, -83f, -60, 90, 30);
            Walkways(m, true, 60f);
            YardKit.CabinYards(m);
            Scatter(m, rng, PlanProp.DeadTree, 170, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.StiltHut, 26, -335, -335, 335, 335);
            Scatter(m, rng, PlanProp.Airboat, 16, -335, -335, 335, 335);
            Scatter(m, rng, PlanProp.BrokenWall, 18, -335, -335, 335, 335);
            Fill(m, rng, MarshPool, -345, -345, 345, 345, 27, 78);
            PathKit.Footpaths(m, 81, signs: true);
            foreach (float x in new[] { -290f, -190f, -110f, 15f, 140f, 215f, 300f })
                foreach (float z in new[] { -295f, -200f, -120f, 5f, 130f, 212f, 300f })
                    m.Groves.Add(new PlanGrove(x - 48, z - 42, x + 48, z + 42, x == 15f && z == 5f ? 16 : 36));
            Scatter(m, rng, PlanProp.FallenTree, 90, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.Rock, 50, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.Boxes, 40, -340, -340, 340, 340);
            Scatter(m, rng, PlanProp.PicketFence, 60, -340, -340, 340, 340);
            ScatterCrates(m, rng, 40, -340, -340, 340, 340);
            ScatterEnemies(m, rng, 130, -335, -335, 335, 335);
            ScatterSpots(m, rng, 6, 6);
            Landmarks(m, "좌초한 화물선", "물논", "잠긴 묘지", "배 수리터", "늪에 빠진 열차", "허수아비 밭", "연못 정자", "떨어진 열기구", "떠내려온 마을");
            return m;
        }

        /// <summary>가장자리가 들쭉날쭉한 웅덩이. 이미 있는 것과 겹치면 놓지 않는다.</summary>
        static void Pond(MapPlan m, Random rng, float x, float z, float w, float d)
        {
            if (!Empty(m, x - w * 0.5f, z - d * 0.5f, x + w * 0.5f, z + d * 0.5f)) return;
            Lake(m, x, z, w * 0.94f, d, rng.Next(10000));
        }

        /// <summary>가운데 섬: 성당과 회관, 물가의 오두막들.</summary>
        static void Village(MapPlan m)
        {
            Big(m, "가라앉은 성당", PlanLook.Chapel, Use.Chapel, 15, 48, 2, 24, 36, 6f, true, 1.4f);
            Rooms(m, "마을 회관", PlanLook.Manor, 62, 8, 1, "RLKOR", "BSCBW", rich: 1.2f);
            Rooms(m, "잡화점", PlanLook.Shop, -36, 5, 3, "TTLR", "SKBO");
            Rooms(m, "여관", PlanLook.Cabin, 15, -48, 0, "BBLLRBB", "KBBBBSW", rich: 1.2f);
            // 돌 깐 광장과 마을을 가로지르는 흙길, 물이 차오른 뒤뜰
            m.Paved.Add(new PlanRoad(-8, -24, 40, 29, false)); m.NoTrees.Add(new PlanRoad(-9, -25, 41, 30));
            Trail(m, -65, -28.5f, 100, -24.5f);
            foreach (var (x, z, a) in new[] { (2f, -8f, 0), (28f, -8f, 0), (2f, 20f, 180), (28f, 20f, 180) }) Put(m, PlanProp.Stall, a, x, z);
            Put(m, PlanProp.Bench, 0, 15, -4, 15, 12); Put(m, PlanProp.Bench, 90, 7, 4, 23, 4); Put(m, PlanProp.Flagpole, 0, 36, 24);
            m.Lamps.Add(new PlanPoint(-6, 27)); m.Lamps.Add(new PlanPoint(38, 27)); m.Lamps.Add(new PlanPoint(-6, -22)); m.Lamps.Add(new PlanPoint(38, -22));
            Put(m, PlanProp.StiltHut, 90, -44, 48); Put(m, PlanProp.StiltHut, 270, 62, 47); Put(m, PlanProp.Boat, 20, 48, 57);
            var flood = new Random(77);
            Pond(m, flood, 46, 41, 16, 20); Pond(m, flood, -48, 33, 26, 16); Pond(m, flood, 48, -44, 22, 20); Pond(m, flood, -26, -46, 20, 18);
            Put(m, PlanProp.Fountain, 0, 15, 4); Put(m, PlanProp.Well, 0, -4, -18); Put(m, PlanProp.Obelisk, 0, 34, -14);
            foreach (var (x, z) in new[] { (-6f, 14f), (38f, 14f) }) Put(m, PlanProp.StoneLantern, 0, x, z);
            for (int i = 0; i < 5; i++) for (int k = 0; k < 3; k++) Put(m, PlanProp.Grave, 0, -30 + i * 5, 46 + k * 7);
            foreach (var (x, z, f) in new[] { (-50f, -50f, false), (76f, -48f, true), (76f, 64f, false), (-52f, 70f, true) })
                WoodsPlan.Cabin(m, "물가 오두막", x, z, f, f ? ContainerKind.Weapons : ContainerKind.Medical);
        }

        /// <summary>서쪽 못 위의 수상 마을: 널마루 고리에 집 다섯 채와 물 위 장터가 붙어 있다. 바깥과는 동서 널길 두 줄로만 이어진다.</summary>
        static void FloatingVillage(MapPlan m)
        {
            Lake(m, -150, 8, 136, 118, 818, new[]
            {
                (-224f, 6f, -76f, 9f), (-198f, -20f, -102f, -17f), (-198f, 33f, -102f, 36f),       // 동서 널길 셋
                (-198f, -17f, -195f, 33f), (-105f, -17f, -102f, 33f), (-151.5f, -17f, -148.5f, 33f), // 남북 널길 셋
                (-161f, 1f, -139f, 14f),                                                              // 장터 마루
                (-166f, 36f, -134f, 57f), (-191f, 36f, -176f, 49.5f), (-124f, 36f, -109f, 49.5f), (-186f, -33.5f, -171f, -20f), (-129f, -33.5f, -114f, -20f), // 집이 앉은 마루
            });
            Rooms(m, "물 위 회관", PlanLook.Cabin, -150, 47, 0, "RLKr", "BVSB", rich: 1.3f);
            foreach (var (x, z, f) in new[] { (-189f, 38.5f, false), (-122f, 38.5f, true), (-184f, -31f, true), (-127f, -31f, false) })
                WoodsPlan.Cabin(m, "수상 가옥", x, z, f, f ? ContainerKind.Weapons : ContainerKind.Medical);
            foreach (var (x, z, a) in new[] { (-157f, 12.2f, 180), (-143f, 12.2f, 180), (-157f, 2.8f, 0), (-143f, 2.8f, 0) }) Put(m, PlanProp.Stall, a, x, z);
            Put(m, PlanProp.Boxes, 0, -160, 5, -140, 10.4f); Put(m, PlanProp.Bench, 90, -196.5f, 20, -103.5f, -8);
            // 물에 띄운 배와 기둥 집: 널길에서 몸을 가려 준다
            Put(m, PlanProp.StiltHut, 90, -190.6f, 22); Put(m, PlanProp.StiltHut, 270, -109.6f, 20); Put(m, PlanProp.StiltHut, 0, -165, -10.6f); Put(m, PlanProp.StiltHut, 180, -133, -10.4f);
            Put(m, PlanProp.Airboat, 95, -176, 12, -128, 3); Put(m, PlanProp.Boat, 90, -170, 29.6f, -136, 29.8f); Put(m, PlanProp.Boat, 5, -154.6f, -8);
            Put(m, PlanProp.FishRack, 90, -193.6f, 40); Put(m, PlanProp.DeadTree, 0, -181, -5, -118, -2, -205, 20, -96, 24, -164, 24, -138, 22);
            foreach (var (x, z) in new[] { (-160.2f, 1.9f), (-139.8f, 13.1f), (-165.2f, 36.9f), (-134.8f, 36.9f) }) m.Lamps.Add(new PlanPoint(x, z));
            foreach (var (x, z) in new[] { (-223f, 5f), (-223f, 10f), (-77f, 5f), (-77f, 10f), (-197.3f, -19.3f), (-102.7f, -19.3f), (-197.3f, 35.3f), (-102.7f, 35.3f) }) Put(m, PlanProp.StoneLantern, 0, x, z);
            Loot(m, ContainerKind.Weapons, -150, 12.6f, 0.9f); Loot(m, ContainerKind.Junk, -190, -18.5f, 0.8f); Loot(m, ContainerKind.Medical, -104, 27, 0.8f);
            Foe(m, -150, 5, -196.5f, 10, -103.5f, 12, -170, -18.5f, -128, 34.5f, -215, 7.5f, -86, 7.5f);
        }

        /// <summary>북쪽: 기둥 늘어선 농장 저택과 곳간.</summary>
        static void Manor(MapPlan m)
        {
            Rooms(m, "농장 저택", PlanLook.Villa, 15, 300, 0, "GRLRlLRMG", "KBVOBBSBW", height: 5f, rich: 1.4f);
            Big(m, "곳간", PlanLook.Cabin, Use.Store, -40, 325, 0, 24, 20, 4.6f);
            Big(m, "사탕수수 압착장", PlanLook.Brick, Use.Works, 70, 328, 0, 30, 22, 4.8f, true, 1.2f);
            Rooms(m, "일꾼 숙소", PlanLook.Cabin, 15, 215, 0, "BBLRB", "KBSBW");
            Put(m, PlanProp.Statue, 0, 5, 280, 25, 280); Put(m, PlanProp.Fountain, 0, 15, 275); Put(m, PlanProp.Windmill, 200, -48, 285);
            foreach (float x in new[] { -4f, 34f }) Put(m, PlanProp.Hedge, 90, x, 272, x, 278, x, 284);
        }

        /// <summary>남쪽: 폐쇄된 요양원.</summary>
        static void Sanatorium(MapPlan m)
        {
            Rooms(m, "요양원 본관", PlanLook.Hospital, 15, -285, 0, "CCHLLRCP", "CPVCSCKW", height: 4.6f, rich: 1.4f);
            Rooms(m, "요양원 별관", PlanLook.Hospital, 15, -322, 0, "BBLRB", "BSKBW");
            Rooms(m, "약제실", PlanLook.Lab, 74, -300, 1, "PLC", "SPO", rich: 1.3f);
            Big(m, "요양원 온실", PlanLook.Glasshouse, Use.Garden, -42, -300, 0, 18, 28, 3.4f);
            Rooms(m, "직원 숙소", PlanLook.Brick, 15, -205, 0, "BLRB", "KBSW");
            Put(m, PlanProp.Fountain, 0, 15, -258); Put(m, PlanProp.Bench, 0, 4, -256, 26, -256); Put(m, PlanProp.Ambulance, 80, 52, -262);
        }

        /// <summary>서쪽: 벌목장.</summary>
        static void Logging(MapPlan m)
        {
            Big(m, "늪 제재소", PlanLook.Metal, Use.Works, -290, 10, 0, 38, 26, 5f, true, 1.2f);
            Big(m, "목재 창고", PlanLook.Metal, Use.Store, -290, 62, 0, 30, 20, 4.8f);
            Rooms(m, "벌목꾼 숙소", PlanLook.Cabin, -290, -45, 0, "BBLRr", "KBSBW");
            for (int i = 0; i < 5; i++) Put(m, PlanProp.LogPile, 0, -306 + i * 7, 38, -306 + i * 7, 42.5f);
            Put(m, PlanProp.Truck, 90, -250, 30); Put(m, PlanProp.Tractor, 20, -252, -10); Put(m, PlanProp.WaterTower, 0, -326, -20);
        }

        /// <summary>동쪽: 새우 가공 공장과 냉동 창고.</summary>
        static void Plant(MapPlan m, Random rng)
        {
            m.Paved.Add(new PlanRoad(262, -68, 338, 48, false)); m.NoTrees.Add(new PlanRoad(261, -69, 339, 49));
            Big(m, "새우 가공 공장", PlanLook.Factory, Use.Works, 300, 0, 0, 44, 30, 5.4f, true, 1.3f);
            Big(m, "냉동 창고", PlanLook.Metal, Use.Store, 300, -46, 0, 36, 24, 5f, true, 1.3f);
            Rooms(m, "공장 사무동", PlanLook.Office, 298, 68, 0, "OOLO", "SVKO", rich: 1.3f);
            SiteKit.DryingYard(m, 300, 32);
            Put(m, PlanProp.Truck, 0, 268, -10, 268, 10); Put(m, PlanProp.Tank, 0, 332, -20, 332, -26); Put(m, PlanProp.Forklift, 40, 270, -24);
            Put(m, PlanProp.PalletStack, 0, 330, 30, 326, 34); Put(m, PlanProp.Container, 0, 268, 34);
        }

        /// <summary>네 귀퉁이: 수질 연구소, 양수장, 밀렵꾼 마을, 감시 초소.</summary>
        static void Edges(MapPlan m)
        {
            Rooms(m, "수질 연구소", PlanLook.Lab, -290, 300, 0, "CLPpOCM", "PVCSKOB", rich: 1.5f);
            Rooms(m, "연구원 숙소", PlanLook.Metal, -290, 330, 0, "BBLR", "KBSW");
            Put(m, PlanProp.RadioTower, 0, -325, 275); Put(m, PlanProp.Tank, 0, -256, 285, -256, 291, -256, 297);
            Big(m, "양수장", PlanLook.Brick, Use.Works, 300, -290, 0, 38, 26, 5.2f, true, 1.3f);
            Rooms(m, "수문 관리소", PlanLook.Office, 300, -325, 0, "OLO", "SKV", rich: 1.2f);
            Rooms(m, "감시 초소", PlanLook.Metal, 300, 300, 0, "BLOB", "KVSB", rich: 1.3f);
            Put(m, PlanProp.WatchTower, 0, 272, 285, 330, 285); Put(m, PlanProp.Sandbags, 0, 285, 283, 300, 283, 315, 283);
            foreach (var (x, z, f) in new[]
            {
                (-300f, -290f, true), (-275f, -265f, false), (-275f, -310f, true), (-300f, -205f, false), (-190f, -200f, true), (140f, -30f, true), (215f, 5f, false),
                (-290f, 130f, true), (-190f, 125f, false), (215f, 125f, true), (300f, 212f, false), (-290f, 212f, true), (-110f, 295f, false), (140f, 295f, true), (300f, -120f, true), (300f, -205f, false), (215f, -200f, true), (-110f, -200f, false), (140f, -205f, true), (215f, -290f, false),
            }) WoodsPlan.Cabin(m, "늪지 오두막", x, z, f, f ? ContainerKind.Weapons : ContainerKind.Medical);
        }
    }
}
