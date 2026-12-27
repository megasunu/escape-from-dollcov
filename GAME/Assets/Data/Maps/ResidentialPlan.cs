using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 폐쇄 주거 구역의 설계도. 가운데 큰길 북쪽에 담장 두른 저택, 남쪽에 놀이터가 있고 둘레를 작은 집들이 채운다.
    /// </summary>
    public static class ResidentialPlan
    {
        /// <summary>한 변 150m 구역 조각 (가운데가 0). 출발·탈출구는 큰 지도가 정한다.</summary>
        internal static MapPlan District()
        {
            var m = new MapPlan { LookSeed = 2719 };

            // ── 길: 동서 셋, 남북 둘 ──
            m.Roads.Add(new PlanRoad(-75, -4, 75, 4));
            m.Roads.Add(new PlanRoad(-42, -75, -36, 75));
            m.Roads.Add(new PlanRoad(34, -75, 40, 75));
            m.Roads.Add(new PlanRoad(-36, 40, 34, 46));
            m.Roads.Add(new PlanRoad(-36, -44, 34, -38));
            m.Roads.Add(new PlanRoad(-4, 4, 0, 14, false));         // 저택 진입로
            m.Roads.Add(new PlanRoad(16, -8, 30, -4, false));       // 잡화점 앞
            m.Roads.Add(new PlanRoad(-4, -50, 6, -44, false));      // 차고 앞
            m.Roads.Add(new PlanRoad(-1.5f, -38, 1.5f, -4, false)); // 놀이터 산책로

            // ── 작은 집 열네 채 ──
            var cream = PlanLook.CreamHouse; var blue = PlanLook.BlueHouse; var green = PlanLook.GreenHouse; var brick = PlanLook.Brick;
            HouseA(m, "노란 집", cream, -33, 10, false, false, ContainerKind.Junk, ContainerKind.Medical);
            HouseB(m, "파란 집", blue, -33, 26, false, true, ContainerKind.Weapons, ContainerKind.Junk);
            HouseB(m, "벽돌집", brick, 18, 10, true, false, ContainerKind.Junk, ContainerKind.Weapons);
            HouseA(m, "초록 집", green, 18, 26, true, true, ContainerKind.Medical, ContainerKind.Junk);
            HouseA(m, "골목집", brick, 17, -35, false, true, ContainerKind.Junk, ContainerKind.Weapons);
            HouseB(m, "서쪽 앞집", green, -62, 11, false, false, ContainerKind.Medical, ContainerKind.Junk);
            HouseA(m, "서쪽 뒷집", cream, -62, 28, true, true, ContainerKind.Junk, ContainerKind.Weapons);
            HouseA(m, "동쪽 앞집", blue, 47, 11, true, false, ContainerKind.Weapons, ContainerKind.Junk);
            HouseB(m, "동쪽 뒷집", cream, 47, 28, true, true, ContainerKind.Junk, ContainerKind.Medical);
            HouseC(m, "북쪽 첫째 집", brick, -31, 52, true, false, ContainerKind.Junk, ContainerKind.Medical);
            HouseD(m, "북쪽 둘째 집", green, -7, 52, false, false, ContainerKind.Weapons, ContainerKind.Junk);
            HouseB(m, "북쪽 셋째 집", blue, 17, 52, false, false, ContainerKind.Junk, ContainerKind.Weapons);
            HouseA(m, "남쪽 첫째 집", blue, -31, -61, false, true, ContainerKind.Medical, ContainerKind.Junk);
            HouseE(m, "남쪽 둘째 집", cream, 17, -61, true, true, ContainerKind.Weapons, ContainerKind.Junk);

            Manor(m);
            Apartment(m);
            Shop(m);
            Kindergarten(m);
            Hall(m);
            Garage(m);
            Playground(m);
            Streets(m);

            foreach (var (x, z) in new[] { (-68f, 48f), (68f, -20f), (-10f, -68f), (55f, 46f) }) m.CacheSpots.Add(new PlanPoint(x, z));
            foreach (var (x, z) in new[] { (-9f, -27f), (68f, 24f), (-54f, 46f), (52f, -48f) }) m.RescueSpots.Add(new PlanPoint(x, z));


            m.Labels.Add(new PlanLabel("저택", -2, 25));
            m.Labels.Add(new PlanLabel("연립주택", -25, -21));
            m.Labels.Add(new PlanLabel("놀이터", 0, -24));
            m.Labels.Add(new PlanLabel("잡화점", 23, -14));
            m.Labels.Add(new PlanLabel("인형 유치원", -56, -23));
            m.Labels.Add(new PlanLabel("마을 회관", 54, -20));
            m.Labels.Add(new PlanLabel("공동 차고", 1, -56));
            return m;
        }

        // ── 작은 집 틀 (12x10, 앞문이 남쪽). 좌우·앞뒤로 뒤집어 쓴다 ──

        /// <summary>집 안 좌표(0~12, 0~10)를 뒤집어 세계 좌표로 옮긴다.</summary>
        sealed class Lot
        {
            public MapPlan M;
            public float X, Z;
            public bool FlipX, FlipZ;
            public float Px(float x) => X + (FlipX ? 12f - x : x);
            public float Pz(float z) => Z + (FlipZ ? 10f - z : z);
            public void Put(PlanProp k, float yaw, float x, float z)
            {
                k = Lived(k);
                if (FlipX) yaw = -yaw;
                if (FlipZ) yaw = 180f - yaw;
                M.Items.Add(new PlanItem(k, Px(x), Pz(z), (yaw % 360f + 360f) % 360f));
            }
            /// <summary>
            /// 집마다 살던 사람이 다르다: 자리가 같거나 더 작은 가구로만 바꿔, 틀이 같은 집도 속이 다르고 길은 그대로 남는다. 집의 자리로 정해 늘 같은 모습이다.
            /// 0 그대로, 1 아이 많은 집, 2 풍금을 치고 책을 읽던 집, 3 떠날 짐을 싸다 만 집.
            /// </summary>
            PlanProp Lived(PlanProp k)
            {
                switch (Math.Abs((int)Math.Round(X) * 29 + (int)Math.Round(Z) * 13) / 5 % 4)
                {
                    case 1: return k == PlanProp.Bed ? PlanProp.BunkBed : k == PlanProp.Desk ? PlanProp.Crib : k == PlanProp.Boxes ? PlanProp.Planter : k;
                    case 2: return k == PlanProp.Sofa ? PlanProp.Piano : k == PlanProp.Television ? PlanProp.GrandClock : k == PlanProp.Wardrobe ? PlanProp.Television : k == PlanProp.Boxes ? PlanProp.Mannequin : k;
                    case 3: return k == PlanProp.Table ? PlanProp.Boxes : k == PlanProp.Planter ? PlanProp.Mannequin : k == PlanProp.Fridge ? PlanProp.Washer : k == PlanProp.Desk ? PlanProp.SewingTable : k;
                    default: return k;
                }
            }
            public void Crate(ContainerKind k, float x, float z, float chance) => PlanKit.Crate(M, k, Px(x), Pz(z), 0, chance);
            public void Enemy(float x, float z) => M.EnemySpots.Add(new PlanPoint(Px(x), Pz(z)));
            public PlanBuilding Build(string name, PlanLook look, float front, float back)
            {
                PlanDoor[] f = At(Px(front)), b = At(Px(back));
                var h = new PlanBuilding(name, look, X, Z, X + 12, Z + 10, 3.2f).Outside(south: FlipZ ? b : f, north: FlipZ ? f : b);
                M.Buildings.Add(h);
                return h;
            }
            public (float a, float b) SpanX(float a, float b) => (Math.Min(Px(a), Px(b)), Math.Max(Px(a), Px(b)));
            public (float a, float b) SpanZ(float a, float b) => (Math.Min(Pz(a), Pz(b)), Math.Max(Pz(a), Pz(b)));
        }

        /// <summary>거실 하나에 침실과 서재가 붙은 집.</summary>
        internal static void HouseA(MapPlan m, string name, PlanLook look, float x, float z, bool flipX, bool flipZ, ContainerKind c0, ContainerKind c1)
        {
            var l = new Lot { M = m, X = x, Z = z, FlipX = flipX, FlipZ = flipZ };
            var side = l.SpanX(7, 12);
            l.Build(name, look, 4, 9.2f).InnerZ(l.Px(7), z, z + 10, l.Pz(2.2f), l.Pz(7.8f)).InnerX(l.Pz(5), side.a, side.b);
            l.Put(PlanProp.Sofa, 270, 0.7f, 3.2f);
            l.Put(PlanProp.Rug, 0, 3.7f, 3.6f);
            l.Put(PlanProp.Television, 90, 6.55f, 5f); l.Put(PlanProp.GrandClock, 180, 1.6f, 0.4f); l.Put(PlanProp.Planter, 0, 7.55f, 9.45f);
            l.Put(PlanProp.Kitchen, 0, 1.6f, 9.45f);
            l.Put(PlanProp.Fridge, 0, 3.4f, 9.4f);
            l.Put(PlanProp.Table, 0, 4.2f, 6.9f);
            l.Put(PlanProp.Planter, 0, 6.4f, 0.6f);
            l.Put(PlanProp.Bed, 0, 11.2f, 8.6f);
            l.Put(PlanProp.Wardrobe, 90, 11.5f, 6.1f);
            l.Put(PlanProp.Desk, 180, 9.4f, 0.7f);
            l.Put(PlanProp.Bookshelf, 90, 11.6f, 2f);
            l.Put(PlanProp.Boxes, 0, 11.1f, 4.1f);
            l.Crate(c0, 0.7f, 6.4f, 0.8f);
            l.Crate(c1, 7.7f, 5.7f, 0.7f);
            l.Enemy(4.2f, 4.6f);
        }

        /// <summary>앞쪽 거실에 뒤쪽 침실과 부엌이 붙은 집.</summary>
        internal static void HouseB(MapPlan m, string name, PlanLook look, float x, float z, bool flipX, bool flipZ, ContainerKind c0, ContainerKind c1)
        {
            var l = new Lot { M = m, X = x, Z = z, FlipX = flipX, FlipZ = flipZ };
            var back = l.SpanZ(5.5f, 10);
            l.Build(name, look, 8, 2).InnerX(l.Pz(5.5f), x, x + 12, l.Px(3), l.Px(9)).InnerZ(l.Px(6), back.a, back.b);
            l.Put(PlanProp.Sofa, 180, 3, 0.8f);
            l.Put(PlanProp.Rug, 0, 3.3f, 2.8f);
            l.Put(PlanProp.Television, 0, 6f, 5.08f); l.Put(PlanProp.GrandClock, 90, 11.65f, 4.9f);
            l.Put(PlanProp.Bookshelf, 90, 0.5f, 3.4f);
            l.Put(PlanProp.Table, 0, 10.7f, 3.4f);
            l.Put(PlanProp.Planter, 0, 11.4f, 0.6f);
            l.Put(PlanProp.Bed, 0, 5.2f, 8.7f);
            l.Put(PlanProp.Wardrobe, 90, 0.5f, 7);
            l.Put(PlanProp.Kitchen, 0, 7.6f, 9.45f);
            l.Put(PlanProp.Fridge, 0, 9.4f, 9.4f);
            l.Put(PlanProp.Table, 0, 10.9f, 7.2f);
            l.Crate(c0, 11.3f, 9.3f, 0.8f);
            l.Crate(c1, 5.3f, 0.7f, 0.7f);
            l.Enemy(6.2f, 3.4f);
        }

        /// <summary>가운데 복도 양쪽으로 거실, 침실, 작업방, 부엌이 있는 집.</summary>
        internal static void HouseC(MapPlan m, string name, PlanLook look, float x, float z, bool flipX, bool flipZ, ContainerKind c0, ContainerKind c1)
        {
            var l = new Lot { M = m, X = x, Z = z, FlipX = flipX, FlipZ = flipZ };
            var left = l.SpanX(0, 4.8f); var right = l.SpanX(7.4f, 12);
            l.Build(name, look, 6.1f, 6.1f).InnerZ(l.Px(4.8f), z, z + 10, l.Pz(2.6f), l.Pz(7.4f)).InnerZ(l.Px(7.4f), z, z + 10, l.Pz(2.6f), l.Pz(7.4f))
                .InnerX(l.Pz(5), left.a, left.b).InnerX(l.Pz(5), right.a, right.b);
            l.Put(PlanProp.Sofa, 180, 2, 0.8f); l.Put(PlanProp.Television, 0, 2, 4.5f); l.Put(PlanProp.Rug, 0, 2.2f, 2.6f);
            l.Put(PlanProp.Bed, 0, 1.1f, 8.7f); l.Put(PlanProp.Wardrobe, 90, 0.5f, 6.1f); l.Put(PlanProp.GrandClock, 0, 2.7f, 9.5f);
            l.Put(PlanProp.Kitchen, 0, 9.4f, 9.45f); l.Put(PlanProp.Fridge, 0, 11.3f, 9.4f); l.Put(PlanProp.Table, 0, 10.6f, 6.8f);
            l.Put(PlanProp.Workbench, 180, 10.4f, 0.7f); l.Put(PlanProp.Bookshelf, 90, 11.6f, 2.8f); l.Put(PlanProp.Boxes, 0, 10.6f, 4.15f);
            l.Crate(c0, 0.8f, 3.4f, 0.7f); l.Crate(c1, 8.2f, 4.2f, 0.7f);
            l.Enemy(6.1f, 5); l.Enemy(2.6f, 7);
        }

        /// <summary>넓은 방 하나에 놀이방과 욕실이 딸린 집.</summary>
        internal static void HouseD(MapPlan m, string name, PlanLook look, float x, float z, bool flipX, bool flipZ, ContainerKind c0, ContainerKind c1)
        {
            var l = new Lot { M = m, X = x, Z = z, FlipX = flipX, FlipZ = flipZ };
            var back = l.SpanX(0, 7.6f); var side = l.SpanX(7.6f, 12);
            l.Build(name, look, 3.4f, 9.2f).InnerZ(l.Px(7.6f), z, z + 10, l.Pz(2.4f), l.Pz(7.8f)).InnerX(l.Pz(5.6f), side.a, side.b);
            l.Put(PlanProp.Kitchen, 0, 1.7f, 9.45f); l.Put(PlanProp.Fridge, 0, 3.5f, 9.4f); l.Put(PlanProp.Table, 0, 2, 6.8f);
            l.Put(PlanProp.Sofa, 270, 0.7f, 3.4f); l.Put(PlanProp.Rug, 0, 3.4f, 3.4f); l.Put(PlanProp.Television, 90, 7f, 4.4f); l.Put(PlanProp.Planter, 0, 6.8f, 0.7f);
            l.Put(PlanProp.Piano, 180, 10, 0.7f); l.Put(PlanProp.Crib, 90, 11.4f, 2.1f); l.Put(PlanProp.DollRack, 90, 11.5f, 4.1f);
            l.Put(PlanProp.Toilet, 90, 11.4f, 6.5f); l.Put(PlanProp.Bathtub, 0, 11.3f, 8.6f);
            l.Crate(c0, 6.6f, 9.2f, 0.7f); l.Crate(c1, 8.4f, 4.7f, 0.7f);
            l.Enemy(4.6f, 6.2f);
        }

        /// <summary>인형 옷을 짓는 앞방과 잠자리가 있는 뒷방: 가게 겸 살림집.</summary>
        internal static void HouseE(MapPlan m, string name, PlanLook look, float x, float z, bool flipX, bool flipZ, ContainerKind c0, ContainerKind c1)
        {
            var l = new Lot { M = m, X = x, Z = z, FlipX = flipX, FlipZ = flipZ };
            var back = l.SpanZ(6, 10);
            l.Build(name, look, 6, 4).InnerX(l.Pz(6), x, x + 12, l.Px(4), l.Px(9.6f)).InnerZ(l.Px(7.2f), back.a, back.b);
            l.Put(PlanProp.SewingTable, 180, 1.5f, 0.7f); l.Put(PlanProp.SewingTable, 180, 3.3f, 0.7f); l.Put(PlanProp.Mannequin, 0, 1, 4.8f); l.Put(PlanProp.Mannequin, 0, 2, 4.8f);
            l.Put(PlanProp.DollRack, 90, 11.5f, 1.45f); l.Put(PlanProp.DollRack, 90, 11.5f, 3.95f); l.Put(PlanProp.CashDesk, 180, 9, 0.9f); l.Put(PlanProp.Rug, 0, 6, 3.2f);
            l.Put(PlanProp.Bed, 0, 1.1f, 8.7f); l.Put(PlanProp.Wardrobe, 0, 6.2f, 9.5f);
            l.Put(PlanProp.Kitchen, 0, 9, 9.45f); l.Put(PlanProp.Fridge, 0, 11.2f, 9.4f); l.Put(PlanProp.Table, 0, 11, 7.6f);
            l.Crate(c0, 0.7f, 6.8f, 0.7f); l.Crate(c1, 6.6f, 5.2f, 0.5f);
            l.Enemy(5, 3); l.Enemy(9, 7.6f);
        }

        // ── 큰 건물 ──

        /// <summary>담장 두른 저택: 정예 인형이 북동쪽 작업방의 금고를 지킨다.</summary>
        static void Manor(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("저택", PlanLook.Manor, -14, 14, 10, 34, 3.8f)
                .Outside(south: At(new PlanDoor(-2, 3f)), north: At(4), west: At(18), east: At(28))
                .InnerX(24, -14, 10, -9, 0).InnerZ(-7, 14, 24, 19).InnerZ(3, 14, 24, 19).InnerZ(-4, 24, 34, 29));
            // 현관 홀
            Put(m, PlanProp.Rug, 90, -2, 18.5f);
            Put(m, PlanProp.Pillar, 0, -5, 16, 1, 16);
            Put(m, PlanProp.Planter, 0, -6.3f, 23.3f, 2.3f, 23.3f);
            Put(m, PlanProp.Bench, 0, -4, 23.5f);
            // 식당과 부엌
            Put(m, PlanProp.Kitchen, 0, -12.5f, 23.4f);
            Put(m, PlanProp.Fridge, 0, -7.7f, 14.7f);
            Put(m, PlanProp.Table, 0, -10.5f, 21, -10.8f, 16);
            // 서재
            Put(m, PlanProp.Bookshelf, 0, 5, 23.6f, 7, 23.6f);
            Put(m, PlanProp.Bookshelf, 90, 9.6f, 17);
            Put(m, PlanProp.Desk, 0, 6.6f, 19);
            Put(m, PlanProp.Sofa, 180, 6, 14.8f);
            // 안방
            Put(m, PlanProp.Bed, 0, -10.2f, 32.7f, -9.1f, 32.7f);
            Put(m, PlanProp.Rug, 0, -9.4f, 29);
            Put(m, PlanProp.Wardrobe, 0, -12.8f, 24.6f);
            Put(m, PlanProp.Desk, 0, -5.4f, 33.3f);
            Put(m, PlanProp.Sofa, 270, -13.3f, 28.6f);
            // 작업방
            Put(m, PlanProp.OpTable, 0, 6.3f, 30.5f);
            Put(m, PlanProp.DollRack, 0, 7.8f, 33.4f);
            Put(m, PlanProp.DollRack, 90, 9.4f, 25.6f);
            Put(m, PlanProp.Table, 0, -1.6f, 31);
            Put(m, PlanProp.Bookshelf, 0, 3, 24.5f);
            Crate(m, ContainerKind.Safe, -3.2f, 33.2f, 0, 1f, 1.5f);
            Crate(m, ContainerKind.Weapons, -13.2f, 33.2f, 0, 1f, 1.2f);
            Crate(m, ContainerKind.Medical, 9.2f, 22.8f, 0);
            Crate(m, ContainerKind.Junk, -13.2f, 14.8f, 0);
            m.EliteSpots.Add(new PlanPoint(2.5f, 28));
            foreach (var (x, z) in new[] { (-2f, 20f), (-6f, 27f), (-12f, 11f), (6f, 36f) }) m.EnemySpots.Add(new PlanPoint(x, z));

            // 담장: 앞문·뒷문과 양옆 틈으로 드나든다
            Put(m, PlanProp.GardenWall, 0, -16, 9, -12, 9, -8, 9, 4, 9, 8, 9, 12, 9);
            Put(m, PlanProp.GardenWall, 0, -16, 38, -12, 38, -8, 38, -4, 38, 0, 38, 8.5f, 38, 12.5f, 38);
            Put(m, PlanProp.GardenWall, 90, -18.4f, 11.2f, -18.4f, 15.2f, -18.4f, 23.8f, -18.4f, 27.8f, -18.4f, 31.8f, -18.4f, 35.8f);
            Put(m, PlanProp.GardenWall, 90, 14.7f, 11.2f, 14.7f, 15.2f, 14.7f, 19.2f, 14.7f, 23.2f, 14.7f, 31.8f, 14.7f, 35.82f);
            Put(m, PlanProp.Fountain, 0, 5.5f, 11.4f);
            Put(m, PlanProp.Hedge, 0, -9, 12.6f, 9.6f, 36);
            Put(m, PlanProp.Planter, 0, -4.4f, 13.1f, 0.4f, 13.1f);
        }

        /// <summary>연립주택: 가운데 복도 양쪽으로 네 세대.</summary>
        static void Apartment(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("연립주택", PlanLook.Office, -33, -32, -17, -10, 3.2f)
                .Outside(south: At(-25), north: At(-25), west: At(-27), east: At(-15))
                .InnerZ(-26.5f, -32, -10, -26, -15.5f).InnerZ(-23.5f, -32, -10, -27.5f, -14)
                .InnerX(-21, -33, -26.5f).InnerX(-21, -23.5f, -17));
            Put(m, PlanProp.Bed, 0, -32.3f, -11.4f, -17.8f, -11.4f, -32.3f, -22.4f, -17.8f, -22.4f, -19.2f, -22.4f);
            Put(m, PlanProp.Wardrobe, 0, -30.2f, -10.6f, -29.8f, -21.6f);
            Put(m, PlanProp.Table, 0, -29.8f, -17, -29.8f, -26, -20, -27);
            Put(m, PlanProp.Kitchen, 180, -31.6f, -20.4f, -31.2f, -31.4f);
            Put(m, PlanProp.Fridge, 180, -29.6f, -20.4f, -29.4f, -31.4f);
            Put(m, PlanProp.Rug, 90, -20.3f, -16.6f);
            Put(m, PlanProp.Sofa, 180, -20.4f, -20.3f);
            Put(m, PlanProp.Bookshelf, 0, -21.5f, -10.5f);
            Put(m, PlanProp.Desk, 180, -20.6f, -31.3f);
            Put(m, PlanProp.Boxes, 0, -17.9f, -31, -25.2f, -21);
            Crate(m, ContainerKind.Junk, -27.2f, -20.2f, 0);
            Crate(m, ContainerKind.Medical, -17.8f, -20.2f, 0);
            Crate(m, ContainerKind.Weapons, -27.2f, -31.2f, 0);
            Crate(m, ContainerKind.Junk, -22.8f, -21.8f, 0);
            foreach (var (x, z) in new[] { (-28f, -14f), (-20.5f, -14f), (-28.5f, -23.8f), (-25f, -29f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void Shop(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("잡화점", PlanLook.Shop, 16, -21, 30, -8, 3.6f)
                .Outside(south: At(27), north: At(new PlanDoor(25, 3f)), west: At(-12)).InnerX(-17, 16, 30, 21));
            Put(m, PlanProp.Shelf, 0, 24, -12.6f, 24, -14.8f, 27.2f, -12.6f, 27.2f, -14.8f);
            Put(m, PlanProp.Counter, 0, 19.8f, -9.6f);
            Put(m, PlanProp.Shelf, 90, 16.6f, -15.2f);
            Put(m, PlanProp.Fridge, 90, 29.4f, -9, 29.4f, -10);
            Put(m, PlanProp.Boxes, 0, 17, -20, 18.5f, -20.1f, 29, -18);
            Put(m, PlanProp.Shelf, 0, 23, -20.5f);
            Crate(m, ContainerKind.Junk, 16.8f, -17.9f, 0);
            Crate(m, ContainerKind.Weapons, 24.9f, -20.2f, 0);
            Crate(m, ContainerKind.Medical, 29.2f, -16.2f, 0);
            foreach (var (x, z) in new[] { (20f, -13f), (25.5f, -18.4f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void Kindergarten(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("인형 유치원", PlanLook.CreamHouse, -66, -32, -46, -14, 3.4f)
                .Outside(south: At(-62), north: At(-56), east: At(-18), west: At(-27))
                .InnerX(-23, -66, -46, -61, -50).InnerZ(-56, -32, -23, -27));
            Put(m, PlanProp.Rug, 0, -61, -18.5f, -51.5f, -18.5f);
            Put(m, PlanProp.Table, 0, -63.5f, -16.5f, -58, -20.6f, -53.5f, -16);
            Put(m, PlanProp.DollRack, 0, -64, -22.4f, -48.6f, -14.6f);
            Put(m, PlanProp.Bookshelf, 0, -57, -22.6f, -54.6f, -22.6f);
            Put(m, PlanProp.Bed, 0, -65.2f, -24.5f, -57, -24.5f, -58.4f, -24.5f);
            Put(m, PlanProp.Bed, 180, -57, -30.6f, -58.4f, -30.6f);
            Put(m, PlanProp.Kitchen, 180, -54.4f, -31.4f);
            Put(m, PlanProp.Fridge, 180, -52.5f, -31.4f);
            Put(m, PlanProp.Table, 0, -49, -28.5f);
            Put(m, PlanProp.Desk, 90, -46.8f, -25.6f);
            Put(m, PlanProp.Locker, 90, -46.6f, -30);
            Crate(m, ContainerKind.Junk, -58.9f, -22.3f, 0);
            Crate(m, ContainerKind.Medical, -55.2f, -24, 0, 1f, 1.2f);
            Crate(m, ContainerKind.Weapons, -65.2f, -31.2f, 0);
            Crate(m, ContainerKind.Junk, -46.9f, -22, 0);
            foreach (var (x, z) in new[] { (-56f, -18f), (-61.5f, -28f), (-51.5f, -28f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void Hall(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("마을 회관", PlanLook.Brick, 45, -28, 63, -12, 3.8f)
                .Outside(south: At(60), north: At(50), west: At(new PlanDoor(-20, 3f))).InnerZ(57, -28, -12, -24, -14.5f).InnerX(-19, 57, 63));
            Put(m, PlanProp.Bench, 90, 49.5f, -16.5f, 49.5f, -23.5f, 51.7f, -16.5f, 51.7f, -23.5f);
            Put(m, PlanProp.Counter, 90, 55, -19.4f);
            Put(m, PlanProp.Pillar, 0, 47.6f, -26, 47.6f, -14);
            Put(m, PlanProp.Planter, 0, 56.3f, -27.3f, 45.8f, -27.3f);
            Put(m, PlanProp.Desk, 0, 60, -15.6f);
            Put(m, PlanProp.Bookshelf, 90, 62.6f, -16.5f);
            Put(m, PlanProp.Locker, 0, 60.4f, -19.5f);
            Put(m, PlanProp.Boxes, 0, 62.1f, -21.6f, 57.9f, -27.1f);
            Crate(m, ContainerKind.Safe, 62.3f, -12.8f, 0, 0.5f);          // 회관 금고 (가끔)
            Crate(m, ContainerKind.Weapons, 57.9f, -20, 0);
            Crate(m, ContainerKind.Junk, 45.9f, -12.9f, 0);
            foreach (var (x, z) in new[] { (53.3f, -14f), (59f, -17.5f), (60f, -24.5f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void Garage(MapPlan m)
        {
            m.Buildings.Add(new PlanBuilding("공동 차고", PlanLook.Metal, -7, -62, 9, -50, 4f)
                .Outside(north: At(new PlanDoor(1, 5f)), south: At(-4), east: At(-58)));
            Put(m, PlanProp.Car, 0, -4.4f, -54);
            Put(m, PlanProp.Car, 90, 4, -60.4f);
            Put(m, PlanProp.Shelf, 90, 8.4f, -53);
            Put(m, PlanProp.Boxes, 0, -6, -60.9f);
            Put(m, PlanProp.Locker, 0, 5.5f, -50.5f);
            Crate(m, ContainerKind.Weapons, 0.4f, -61.2f, 0);
            Crate(m, ContainerKind.Junk, -6.2f, -58.4f, 0);
            m.EnemySpots.Add(new PlanPoint(1, -56));
        }

        static void Playground(MapPlan m)
        {
            Put(m, PlanProp.Fountain, 0, 0, -20);
            Put(m, PlanProp.Swing, 0, -7.5f, -13);
            Put(m, PlanProp.Swing, 90, -9.5f, -20);
            Put(m, PlanProp.Slide, 0, 7.5f, -14);
            Put(m, PlanProp.Bench, 0, -4.5f, -31.5f, 5.5f, -31.5f);
            Put(m, PlanProp.Bench, 90, 4.5f, -20);
            Put(m, PlanProp.Hedge, 0, -10, -8, -6, -8, 6, -8, 10, -8, -10, -35, -6, -35, 6, -35, 10, -35);
            Put(m, PlanProp.Hedge, 90, 12.6f, -11, 12.6f, -19, 12.6f, -23, 12.6f, -31);
            Crate(m, ContainerKind.Junk, 9.5f, -25, 20, 0.7f);
            foreach (var (x, z) in new[] { (-5f, -24f), (6.5f, -28f), (4f, -11f) }) m.EnemySpots.Add(new PlanPoint(x, z));
        }

        static void Streets(MapPlan m)
        {
            Put(m, PlanProp.BusStop, 0, -22, 5.6f);
            Put(m, PlanProp.BusStop, 180, 8, -5.6f);
            Put(m, PlanProp.Car, 88, -29, 2.6f, 26, 2.4f, -58, -2.5f, 12, 44.4f);
            Put(m, PlanProp.Car, 92, 7, -2.6f, 52, -2.6f, -14, 41.5f, -12, -42.5f, 25, -39.4f);
            Put(m, PlanProp.Car, 3, -37.4f, 18, -40.6f, -14, 38.6f, 30, 35.4f, -52, -40.6f, 57);
            Put(m, PlanProp.Barrier, 90, 60, 2, 58, -2, -60, 2, -56.5f, 1);
            Put(m, PlanProp.Barrier, 0, 35.6f, 56, 38.4f, 53, -40.5f, -57, -37.6f, -54, -37.5f, 45, 35.5f, -40.5f);
            // 집 앞뒤 생울타리와 텃밭 담장
            Put(m, PlanProp.Hedge, 90, -45, 13, -45, 19, -45, 31, -45, 36, 43.4f, 13, 43.4f, 19, 43.4f, 31, 43.4f, 36);
            Put(m, PlanProp.Hedge, 0, -28, 23, -22, 23, 22, 23, 28, 23, -64, 25, -56, 25, 50, 25, 58, 25);
            Put(m, PlanProp.GardenWall, 0, -29, 66, -23, 66, -3, 66, 3, 66, 19, 66, 25, 66, -29, -66, -23, -66, 19, -66, 25, -66);
            Put(m, PlanProp.GardenWall, 90, -13, 55, -13, 61, 12, 55, 12, 61, -13, -53, -13, -59, 13, -53, 13, -59);
            Put(m, PlanProp.Bench, 0, -56, 41.5f);
            Put(m, PlanProp.Boxes, 0, 44.5f, -34, 31.8f, -23);
            Put(m, PlanProp.Table, 0, -68, 17, 64, 33);

            foreach (float x in new[] { -66f, -50f, -30f, -10f, 12f, 28f, 48f, 64f }) m.Lamps.Add(new PlanPoint(x, 4.9f));
            foreach (float x in new[] { -24f, -8f, 10f, 26f }) { m.Lamps.Add(new PlanPoint(x, 47)); m.Lamps.Add(new PlanPoint(x, -45)); }
            foreach (float z in new[] { -60f, -36f, -12f, 24f, 42f, 60f }) { m.Lamps.Add(new PlanPoint(-43, z)); m.Lamps.Add(new PlanPoint(41, z)); }
            m.PoleLines.Add((new PlanPoint(-70, -5.2f), new PlanPoint(70, -5.2f)));
            m.PoleLines.Add((new PlanPoint(-34.8f, 48), new PlanPoint(-34.8f, 74)));

            Crate(m, ContainerKind.Junk, -25, 6, 0, 0.6f);
            Crate(m, ContainerKind.Junk, 44, -46, 30, 0.7f);
            Crate(m, ContainerKind.Weapons, 66, 45, 0, 0.6f);
            Crate(m, ContainerKind.Medical, -52, -42, 0, 0.6f);
            foreach (var (x, z) in new[]
            {
                (-48f, 1f), (-16f, 0f), (16f, -1f), (44f, 0f), (-39f, 26f), (-39f, -34f), (37f, 16f), (37f, -28f), (4f, 43f), (-24f, 43f),
                (18f, -42f), (-22f, -41f), (-52f, -40f), (56f, -36f), (56f, 50f), (-54f, 50f), (-52f, -54f), (52f, -56f), (12f, 70f), (-10f, 70f), (10f, -70f),
            }) m.EnemySpots.Add(new PlanPoint(x, z));

            m.Groves.Add(new PlanGrove(-74, 42, -44, 74, 12));
            m.Groves.Add(new PlanGrove(42, 42, 74, 74, 12));
            m.Groves.Add(new PlanGrove(-74, -74, -44, -36, 14));
            m.Groves.Add(new PlanGrove(42, -74, 74, -32, 13));
            m.Groves.Add(new PlanGrove(-12, -34, 12, -8, 9));
            m.Groves.Add(new PlanGrove(-34, 64, 32, 74, 9));
            m.Groves.Add(new PlanGrove(-34, -74, 32, -63, 9));
            m.Groves.Add(new PlanGrove(-74, 6, -64, 40, 5));
            m.Groves.Add(new PlanGrove(61, 6, 74, 40, 6));
            m.Groves.Add(new PlanGrove(-18, 9, 14, 38, 5));
        }
    }
}
