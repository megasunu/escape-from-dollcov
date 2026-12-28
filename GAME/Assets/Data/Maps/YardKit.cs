using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.SceneKit;

namespace Dollcov.Data
{
    /// <summary>건물 뒤에 딸린 마당. 도심지 바깥 줄의 건물마다 뒤뜰의 쓰임새가 다르다.</summary>
    static class YardKit
    {
        internal const int Kinds = 8;

        /// <summary>건물 뒤 마당 한 곳 (40 × 16m, 한가운데가 (x, z)). kind 는 0 부터 <see cref="Kinds"/> 앞까지.</summary>
        internal static void BackYard(MapPlan m, int kind, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 20, z - 8, x + 20, z + 8, false, kind == 4));   // 텃밭만 흙바닥
            m.NoTrees.Add(new PlanRoad(x - 20, z - 8, x + 20, z + 8));
            m.Lamps.Add(new PlanPoint(x + 19.3f, z - 7.4f));
            string name;
            switch (kind)
            {
                case 0:
                    // 분수 뜰: 네 귀퉁이의 꽃밭과 생울타리
                    name = "분수 뜰";
                    Mark(m, MarkLook.Tile, x - 5, z - 5, x + 5, z + 5);
                    Put(m, PlanProp.Fountain, 0, x, z); Put(m, PlanProp.Bench, 90, x - 6.4f, z, x + 6.4f, z);
                    foreach (float s in new[] { -1f, 1f }) foreach (float q in new[] { -1f, 1f })
                    {
                        Put(m, PlanProp.GardenBed, 0, x + s * 11, z + q * 3.6f, x + s * 15.4f, z + q * 3.6f);
                        Put(m, PlanProp.Hedge, 0, x + s * 11, z + q * 6.6f, x + s * 15.6f, z + q * 6.6f); Put(m, PlanProp.StoneLantern, 0, x + s * 5.8f, z + q * 5.8f);
                    }
                    Loot(m, ContainerKind.Junk, x + 18.6f, z, 0.6f); Foe(m, x - 13, z);
                    break;
                case 1:
                    // 농구장: 양 끝의 골대와 구경하는 의자
                    name = "농구장";
                    Mark(m, MarkLook.Green, x - 12, z - 6.4f, x + 12, z + 6.4f); Outline(m, MarkLook.White, x - 11.4f, z - 5.8f, x + 11.4f, z + 5.8f, 0.12f);
                    Mark(m, MarkLook.White, x - 0.06f, z - 5.8f, x + 0.06f, z + 5.8f); Outline(m, MarkLook.White, x - 1.8f, z - 1.8f, x + 1.8f, z + 1.8f, 0.1f);
                    foreach (float s in new[] { -1f, 1f }) Outline(m, MarkLook.White, x + (s < 0f ? -11.4f : 6.4f), z - 2.2f, x + (s < 0f ? -6.4f : 11.4f), z + 2.2f, 0.1f);
                    Put(m, PlanProp.Hoop, 90, x - 11.9f, z); Put(m, PlanProp.Hoop, 270, x + 11.9f, z);
                    Put(m, PlanProp.WireFence, 90, x - 13.6f, z - 4.4f, x - 13.6f, z + 4.4f, x + 13.6f, z - 4.4f, x + 13.6f, z + 4.4f);
                    Put(m, PlanProp.Bench, 180, x - 5, z + 7.2f, x + 5, z + 7.2f); Put(m, PlanProp.BikeRack, 0, x - 17, z + 4.6f); Put(m, PlanProp.Vending, 270, x + 18.6f, z + 4.4f);
                    Put(m, PlanProp.Boxes, 20, x - 3.4f, z - 2.6f); Put(m, PlanProp.Barrier, 60, x + 5, z + 2.4f);   // 뛰어놀던 바닥에 숨을 곳 둘
                    Loot(m, ContainerKind.Junk, x + 17, z - 5.6f, 0.6f); Foe(m, x + 1, z - 3.6f);
                    break;
                case 2:
                    // 벼룩시장: 마주 본 두 줄의 가게
                    name = "벼룩시장";
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = x - 14 + i * 9.2f;
                        if (i != 2) Put(m, PlanProp.Stall, 180, sx, z + 5); if (i != 1) Put(m, PlanProp.Stall, 0, sx + 1.4f, z - 5);
                        Put(m, i % 2 == 0 ? PlanProp.Boxes : PlanProp.Table, 0, sx + 2.7f, z + 5.4f);
                    }
                    Put(m, PlanProp.Table, 0, x + 4.6f, z + 4.6f); Put(m, PlanProp.DollRack, 0, x - 3.4f, z - 5.6f); Put(m, PlanProp.Mannequin, 200, x - 5.4f, z - 5, x - 1.4f, z - 5.2f);
                    Put(m, PlanProp.Barrier, 90, x - 19, z, x + 19, z); Put(m, PlanProp.StoneLantern, 0, x - 9.4f, z, x + 9.8f, z);
                    Loot(m, ContainerKind.Junk, x - 8.2f, z + 5.4f, 0.7f); Loot(m, ContainerKind.Medical, x + 8.6f, z - 6.4f, 0.5f); Foe(m, x, z);
                    break;
                case 3:
                    // 어린이 놀이터
                    name = "놀이터";
                    Mark(m, MarkLook.Sand, x - 15, z - 6.8f, x + 6, z + 6.8f);
                    Put(m, PlanProp.JungleGym, 0, x - 10, z + 2.4f); Put(m, PlanProp.Slide, 90, x - 3.4f, z + 3.4f); Put(m, PlanProp.Swing, 0, x - 5, z - 3.6f); Put(m, PlanProp.Seesaw, 24, x - 11, z - 3.4f); Put(m, PlanProp.Sandbox, 0, x + 3, z - 1.4f);
                    Put(m, PlanProp.PicketFence, 90, x + 8, z - 5.4f, x + 8, z + 5.4f); Put(m, PlanProp.PicnicTable, 0, x + 12, z + 3.2f, x + 15.6f, z - 3); Put(m, PlanProp.Bench, 90, x - 18, z + 2.4f, x - 18, z - 3);
                    Put(m, PlanProp.Mannequin, 150, x - 5, z - 1.4f); Put(m, PlanProp.Planter, 0, x + 18.6f, z + 6.4f, x + 18.6f, z - 6.4f);
                    Loot(m, ContainerKind.Junk, x + 3.6f, z + 5.6f, 0.6f); Foe(m, x + 11.4f, z - 1);
                    break;
                case 4:
                    // 이웃 텃밭
                    name = "이웃 텃밭";
                    for (int i = 0; i < 4; i++) foreach (float dz in new[] { -4.6f, 0f, 4.6f })
                        if (i != 1 || dz != 0f) Put(m, PlanProp.GardenBed, 0, x - 14.6f + i * 5.2f, z + dz);
                    Put(m, PlanProp.Scarecrow, 0, x - 9.4f, z); Put(m, PlanProp.Shed, 270, x + 15.6f, z + 4.4f); Put(m, PlanProp.ClothesLine, 90, x + 8.4f, z - 3.6f); Put(m, PlanProp.ClothesLine, 90, x + 10.6f, z - 3.6f);
                    Put(m, PlanProp.Well, 0, x + 9.6f, z + 4.6f); Put(m, PlanProp.PicnicTable, 0, x + 15.4f, z - 3.8f);
                    foreach (float dx in new[] { -17f, -12f, -2f, 3f }) Put(m, PlanProp.PicketFence, 0, x + dx, z + 7.6f);
                    Loot(m, ContainerKind.Junk, x + 15.6f, z + 1.4f, 0.7f); Foe(m, x + 12.6f, z + 0.4f);
                    break;
                case 5:
                    // 버려진 검문소: 모래주머니로 두른 천막과 발전기
                    name = "버려진 검문소";
                    Put(m, PlanProp.Tent, 180, x - 8, z + 4.4f, x - 3.6f, z + 4.4f); Put(m, PlanProp.Truck, 96, x + 9.6f, z + 4.4f); Put(m, PlanProp.Generator, 0, x + 1, z + 5.6f);
                    Put(m, PlanProp.Sandbags, 0, x - 12, z - 5.6f, x - 9.3f, z - 5.6f, x + 5.6f, z - 5.6f, x + 8.3f, z - 5.6f); Put(m, PlanProp.Sandbags, 90, x - 14.4f, z - 3, x + 15, z - 2);
                    Put(m, PlanProp.BarbedWire, 0, x - 17.6f, z - 6.6f, x + 13, z - 6.6f); Put(m, PlanProp.Barrier, 0, x - 1.6f, z - 6.4f); Put(m, PlanProp.Table, 0, x - 5.6f, z - 1); Put(m, PlanProp.StoneLantern, 0, x + 2.6f, z - 1.4f);
                    Put(m, PlanProp.PalletStack, 0, x + 17.6f, z + 5.4f); Put(m, PlanProp.Boxes, 12, x + 15.8f, z + 5.8f); Put(m, PlanProp.CableReel, 0, x - 15.6f, z + 5.8f);
                    Loot(m, ContainerKind.Weapons, x - 5.8f, z + 6.6f, 0.9f); Loot(m, ContainerKind.Medical, x - 11.4f, z + 4, 0.6f); Foe(m, x - 9, z - 2.6f, x + 7, z - 1.6f);
                    break;
                case 6:
                    // 사라진 이들을 기리는 자리: 돌기둥 둘레의 등불과 놓고 간 인형들
                    name = "기다리는 자리";
                    Mark(m, MarkLook.Tile, x - 8, z - 6, x + 8, z + 6); Mark(m, MarkLook.Carpet, x - 1.2f, z - 6, x + 1.2f, z - 1.6f);
                    Put(m, PlanProp.Obelisk, 0, x, z + 0.8f); Put(m, PlanProp.StoneLantern, 0, x - 3.4f, z - 2, x + 3.4f, z - 2, x - 3.4f, z + 4, x + 3.4f, z + 4);
                    Put(m, PlanProp.DollPile, 12, x - 6.4f, z + 1.2f); Put(m, PlanProp.Mannequin, 0, x + 5.6f, z, x + 6.8f, z + 1.4f, x + 5.4f, z + 2.4f);
                    foreach (float s in new[] { -1f, 1f }) { Put(m, PlanProp.Sign, 0, x + s * 12, z + 4, x + s * 15, z + 4); Put(m, PlanProp.Bench, 0, x + s * 13.4f, z - 1.4f); Put(m, PlanProp.Hedge, 0, x + s * 13.4f, z + 6.6f); Put(m, PlanProp.Planter, 0, x + s * 18.4f, z - 6, x + s * 18.4f, z + 5.6f); }
                    Loot(m, ContainerKind.Medical, x + 9.4f, z + 6.6f, 0.6f); Foe(m, x + 10, z - 4.6f);
                    break;
                default:
                    // 노천 찻집: 정자 둘레의 둥근 식탁
                    name = "노천 찻집";
                    Mark(m, MarkLook.Tile, x - 4.4f, z - 4.4f, x + 4.4f, z + 4.4f); Put(m, PlanProp.Gazebo, 0, x, z);
                    foreach (float s in new[] { -1f, 1f }) foreach (float q in new[] { -1f, 1f }) Put(m, PlanProp.CanopyPost, 0, x + s * 3, z + q * 3);
                    Put(m, PlanProp.Piano, 0, x, z + 1.8f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        foreach (float q in new[] { -1f, 1f }) { Put(m, PlanProp.PicnicTable, 0, x + s * 8.6f, z + q * 4, x + s * 13.4f, z + q * 4.4f); }
                        Put(m, PlanProp.Planter, 0, x + s * 17.6f, z - 6.4f, x + s * 17.6f, z, x + s * 17.6f, z + 6.4f); Put(m, PlanProp.StoneLantern, 0, x + s * 11, z);
                    }
                    Put(m, PlanProp.CashDesk, 0, x - 1.4f, z + 6.8f); Put(m, PlanProp.Vending, 0, x + 1, z + 6.8f);
                    Loot(m, ContainerKind.Junk, x + 3.4f, z + 6.8f, 0.7f); Foe(m, x - 6.4f, z - 1);
                    break;
            }
            m.Labels.Add(new PlanLabel(name, x, z));
        }

        /// <summary>
        /// 살림집 뒤뜰 (20 × 12m): 나무 울타리로 두르고 집마다 다른 살림을 놓는다. (x, z) 는 집 뒷벽의 한가운데, s 는 집에서 멀어지는 쪽(+1 북, -1 남).
        /// 울타리 가운데와 집 바로 뒤는 지나다니게 비운다.
        /// </summary>
        internal static void HomeYard(MapPlan m, int kind, float x, float z, float s)
        {
            float Z(float v) => z + s * v;
            float a = s > 0f ? 0f : 180f;   // 집을 등지고 바깥을 보는 방향의 반대
            m.NoTrees.Add(new PlanRoad(x - 10, System.Math.Min(Z(0.5f), Z(12)), x + 10, System.Math.Max(Z(0.5f), Z(12))));
            Put(m, PlanProp.PicketFence, 0, x - 8, Z(12), x - 4, Z(12), x + 4, Z(12), x + 8, Z(12));
            foreach (float e in new[] { -1f, 1f }) Put(m, PlanProp.PicketFence, 90, x + e * 10.2f, Z(9.8f), x + e * 10.2f, Z(5.8f));
            switch (kind % 6)
            {
                case 0:
                    // 빨래하고 장작 패던 집
                    Put(m, PlanProp.ClothesLine, 0, x - 6, Z(9.4f), x - 6, Z(7)); Put(m, PlanProp.LogPile, 0, x + 6.4f, Z(9.8f)); Put(m, PlanProp.LogPile, 0, x + 6.4f, Z(7.4f)); Put(m, PlanProp.Workbench, 0, x + 6, Z(4.6f));
                    Loot(m, ContainerKind.Junk, x - 8.4f, Z(4.4f), 0.6f);
                    break;
                case 1:
                    // 아이들이 놀던 집
                    Put(m, PlanProp.Snowman, 200, x - 7, Z(9)); Put(m, PlanProp.Snowman, 160, x - 5.2f, Z(9.4f)); Put(m, PlanProp.Swing, 0, x + 6, Z(8.8f)); Put(m, PlanProp.SnowPile, 0, x - 6.4f, Z(5)); Put(m, PlanProp.Mannequin, a, x + 6.8f, Z(6));
                    Loot(m, ContainerKind.Junk, x + 8.4f, Z(4), 0.6f);
                    break;
                case 2:
                    // 사냥꾼의 집: 창고와 눈 위를 달리는 차
                    Put(m, PlanProp.Shed, a, x - 7, Z(9)); Put(m, PlanProp.Snowmobile, 20, x + 5, Z(8.6f)); Put(m, PlanProp.Snowmobile, 350, x + 7.4f, Z(8.8f)); Put(m, PlanProp.FishRack, 0, x - 6.4f, Z(5.2f)); Put(m, PlanProp.HayBale, 0, x + 8.4f, Z(4.6f));
                    Loot(m, ContainerKind.Weapons, x - 4.4f, Z(9.6f), 0.6f);
                    break;
                case 3:
                    // 우물과 텃밭
                    Put(m, PlanProp.Well, 0, x + 6.4f, Z(8.6f)); Put(m, PlanProp.GardenBed, 0, x - 5.4f, Z(9.6f), x - 5.4f, Z(7.2f), x - 5.4f, Z(4.8f)); Put(m, PlanProp.Scarecrow, a, x - 8.4f, Z(8.4f)); Put(m, PlanProp.Boxes, 14, x + 8.2f, Z(5));
                    Loot(m, ContainerKind.Medical, x + 4, Z(10), 0.5f);
                    break;
                case 4:
                    // 이웃이 모여 앉던 불가
                    Put(m, PlanProp.Campfire, 0, x + 5.4f, Z(7.6f)); Put(m, PlanProp.Bench, 0, x + 5.4f, Z(10)); Put(m, PlanProp.Bench, 90, x + 8.2f, Z(7.6f)); Put(m, PlanProp.PicnicTable, 0, x - 6, Z(8.8f)); Put(m, PlanProp.StoneLantern, 0, x - 8.6f, Z(5));
                    Loot(m, ContainerKind.Junk, x - 3.6f, Z(10.2f), 0.6f);
                    break;
                default:
                    // 뒤뜰에 만든 작은 무덤들
                    Put(m, PlanProp.Grave, a, x - 8, Z(9.6f), x - 6, Z(9.6f), x - 4, Z(9.6f), x - 7, Z(7)); Put(m, PlanProp.StoneLantern, 0, x - 5, Z(7)); Put(m, PlanProp.Bench, 0, x + 6.4f, Z(9.4f)); Put(m, PlanProp.Planter, 0, x + 4.4f, Z(9.4f), x + 8.4f, Z(9.4f)); Put(m, PlanProp.BrokenWall, 0, x + 6, Z(5.4f));
                    Loot(m, ContainerKind.Medical, x - 8.4f, Z(4.6f), 0.6f);
                    break;
            }
            Foe(m, x, Z(8));
        }

        /// <summary>
        /// 별장 앞의 수영장 마당 (22 × 14m): 못의 모양과 놓고 간 살림이 집마다 다르다. (x, z) 는 마당의 북쪽 끝 한가운데이고 별장 문이 그쪽에 있다.
        /// </summary>
        internal static void PoolDeck(MapPlan m, int kind, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 11, z - 14, x + 11, z, false)); m.NoTrees.Add(new PlanRoad(x - 11, z - 14, x + 11, z));
            float f = kind / 5 % 2 == 0 ? 1f : -1f;   // 되풀이될 때는 좌우를 뒤집는다
            void Water(float x0, float z0, float x1, float z1) => m.Waters.Add(new PlanRoad(x + (f > 0f ? x0 : -x1), z + z0, x + (f > 0f ? x1 : -x0), z + z1));
            void P(PlanProp k, float yaw, float dx, float dz) => Put(m, k, f > 0f ? yaw : (360f - yaw) % 360f, x + f * dx, z + dz);
            switch (kind % 5)
            {
                case 0:
                    // 긴 못과 잔치 자리
                    Water(-6, -11, 6, -5.4f);
                    P(PlanProp.Bench, 90, -8.4f, -10); P(PlanProp.Bench, 90, -8.4f, -6.4f); P(PlanProp.Stall, 0, -8, -1.6f); P(PlanProp.Table, 0, 8.4f, -7); P(PlanProp.Table, 0, 8.4f, -10.6f);
                    P(PlanProp.Mannequin, 250, 9.6f, -8.8f); P(PlanProp.Mannequin, 200, 5.4f, -3.2f); P(PlanProp.Planter, 0, 10, -1);
                    Loot(m, ContainerKind.Junk, x + f * 8, z - 2.2f, 0.7f);
                    break;
                case 1:
                    // 물이 빠진 못: 바닥에 인형과 상자를 쌓아 몸을 숨기던 자리
                    Mark(m, MarkLook.Dark, x - 6, z - 11, x + 6, z - 5); Outline(m, MarkLook.Tile, x - 6.6f, z - 11.6f, x + 6.6f, z - 4.4f, 0.6f);
                    P(PlanProp.DollPile, 10, -3.4f, -8.4f); P(PlanProp.Boxes, 0, 0.6f, -9.6f); P(PlanProp.Boxes, 20, 4.8f, -9.4f); P(PlanProp.Sofa, 180, 3, -6.4f); P(PlanProp.Sandbags, 0, -3, -12.6f); P(PlanProp.Sandbags, 0, 3.4f, -12.6f);
                    P(PlanProp.Barrier, 90, 8.6f, -8); P(PlanProp.Bench, 90, -8.8f, -7.6f); P(PlanProp.Planter, 0, -9.6f, -1.2f); P(PlanProp.Planter, 0, 9.6f, -1.2f);
                    Loot(m, ContainerKind.Weapons, x + f * 1.4f, z - 7.4f, 0.8f);
                    break;
                case 2:
                    // 꺾인 못과 그늘 정자
                    Water(-8, -12, 2, -8); Water(-8, -8, -3.4f, -3.6f);
                    P(PlanProp.Gazebo, 0, 6.6f, -6.4f); foreach (float s in new[] { -1f, 1f }) foreach (float q in new[] { -1f, 1f }) P(PlanProp.CanopyPost, 0, 6.6f + s * 3, -6.4f + q * 3);
                    P(PlanProp.PicnicTable, 0, 6.6f, -6.4f); P(PlanProp.Bench, 90, 9.9f, -12); P(PlanProp.StoneLantern, 0, 3.6f, -11.8f); P(PlanProp.StoneLantern, 0, -9.6f, -2);
                    Loot(m, ContainerKind.Medical, x + f * 9.8f, z - 1.4f, 0.7f);
                    break;
                case 3:
                    // 바위를 두른 온수 못 둘
                    Water(-8, -10.6f, -2.6f, -6); Water(2.6f, -11.4f, 7.4f, -6.8f);
                    P(PlanProp.Rock, 20, 0, -11.6f); P(PlanProp.Screen, 90, -9.6f, -8.2f); P(PlanProp.Bench, 0, -5.4f, -4.2f); P(PlanProp.Bench, 0, 5, -5); P(PlanProp.StoneLantern, 0, 9.2f, -9); P(PlanProp.StoneLantern, 0, -9.4f, -12.4f);
                    P(PlanProp.Hedge, 90, 10.2f, -4.6f); P(PlanProp.Wardrobe, 0, -8.6f, -0.9f);
                    Loot(m, ContainerKind.Medical, x + f * 8.6f, z - 1, 0.7f);
                    break;
                default:
                    // 아이들 못: 얕은 못과 미끄럼틀, 모래 상자
                    Water(-8, -11.4f, 0, -5);
                    P(PlanProp.Slide, 90, 3.4f, -9.6f); P(PlanProp.Sandbox, 0, 7.6f, -5.4f); P(PlanProp.Swing, 0, 7.8f, -11.8f); P(PlanProp.Bench, 90, -9.8f, -8); P(PlanProp.PicnicTable, 0, -7, -2.4f); P(PlanProp.Mannequin, 100, 4.6f, -6.6f);
                    Loot(m, ContainerKind.Junk, x + f * 9.6f, z - 1.6f, 0.7f);
                    break;
            }
            Foe(m, x, z - 2.8f);
        }

        /// <summary>습지의 못 하나에 이야기를 얹는다: 낚시 마루, 가라앉은 차, 바위 섬, 통발 말리는 물가, 나루. 못은 이 함수가 만든다.</summary>
        internal static void StoryPond(MapPlan m, int kind, float x, float z, float w, float d, int seed)
        {
            float z0 = z - d * 0.5f, x0 = x - w * 0.5f;
            // 물가의 물건은 다른 것과 겹치지 않을 때만 놓는다
            void Shore(PlanProp k, float yaw, float px, float pz) { var (sw, _, sd) = PlanItem.SizeOf(k); if (Free(m, px, pz, System.Math.Max(sw, sd) * 0.5f)) Put(m, k, yaw, px, pz); }
            switch (kind % 5)
            {
                case 0:
                    // 낚시 마루: 남쪽 물가에서 가운데까지 뻗은 널길
                    Lake(m, x, z, w, d, seed, new[] { (x - 1.3f, z0 - 1.4f, x + 1.3f, z - 2f), (x - 4f, z - 2f, x + 4f, z + 2.6f) });
                    Put(m, PlanProp.Bench, 0, x - 1.6f, z + 1.8f); Put(m, PlanProp.StoneLantern, 0, x + 3.4f, z - 1.4f); Put(m, PlanProp.Boxes, 10, x + 3.2f, z + 1.8f); Put(m, PlanProp.Boat, 95, x + 0.4f, z + 5);
                    Loot(m, ContainerKind.Junk, x - 3.4f, z - 1.2f, 0.7f); Foe(m, x, z);
                    break;
                case 1:
                    // 길을 잃고 빠진 차와 떠내려온 짐
                    Lake(m, x, z, w, d, seed);
                    Put(m, PlanProp.Car, 60, x - 2, z - 1); Put(m, PlanProp.Boxes, 30, x + 3.4f, z + 2.4f); Put(m, PlanProp.DeadTree, 0, x - 7, z + 2);
                    Shore(PlanProp.Barrier, 20, x - 4, z0 - 2); Shore(PlanProp.RoadSign, 0, x + 2, z0 - 2);
                    break;
                case 2:
                    // 고목이 선 바위 섬
                    Lake(m, x, z, w, d, seed, null, new[] { (x + 2f, z, 4.4f, 3.4f) });
                    Put(m, PlanProp.Rock, 25, x + 2.6f, z); Put(m, PlanProp.DeadTree, 0, x - 0.4f, z + 0.6f); Put(m, PlanProp.Boat, 20, x - 6.4f, z - 1);
                    Shore(PlanProp.Bench, 180, x, z0 - 2.4f); Shore(PlanProp.StoneLantern, 0, x + 3, z0 - 2.4f);
                    break;
                case 3:
                    // 통발과 물고기를 말리던 물가
                    Lake(m, x, z, w, d, seed);
                    Put(m, PlanProp.StiltHut, 0, x, z); Put(m, PlanProp.Boat, 80, x + 1, z - 5.4f);
                    Shore(PlanProp.FishRack, 0, x - 5, z0 - 2.4f); Shore(PlanProp.FishRack, 0, x, z0 - 2.6f); Shore(PlanProp.Boxes, 0, x + 4, z0 - 2.4f); Shore(PlanProp.Campfire, 0, x + 7, z0 - 3);
                    break;
                default:
                    // 버려진 나루: 짧은 널마루와 물 위를 달리는 배
                    Lake(m, x, z, w, d, seed, new[] { (x0 - 1.4f, z - 1.4f, x - w * 0.12f, z + 1.4f) });
                    Put(m, PlanProp.Airboat, 95, x - w * 0.2f, z + 4.4f); Put(m, PlanProp.Boat, 84, x - w * 0.2f, z - 4); Put(m, PlanProp.StoneLantern, 0, x - w * 0.12f - 0.8f, z + 0.8f);
                    Shore(PlanProp.PalletStack, 0, x0 - 2.6f, z + 4); Shore(PlanProp.Boxes, 15, x0 - 2.6f, z - 4); Foe(m, x - w * 0.24f, z);
                    break;
            }
        }

        /// <summary>
        /// 오두막마다 살던 사람에 맞는 둘레를 꾸민다: 텃밭과 빨랫줄, 고기 말리는 틀, 벌통, 문 앞에 늘어선 인형, 짐 더미, 모래주머니.
        /// 집 앞길을 낸 뒤에 부른다. 문 앞과 길, 이미 놓인 것은 피하고, 자리가 없으면 그 물건만 뺀다.
        /// </summary>
        internal static void CabinYards(MapPlan m)
        {
            foreach (var b in m.Buildings.ToArray())
            {
                if (b.Look != PlanLook.Cabin || !b.Name.EndsWith("오두막")) continue;
                float cx = (b.X0 + b.X1) * 0.5f, cz = (b.Z0 + b.Z1) * 0.5f;
                var doors = new System.Collections.Generic.List<PlanPoint>();
                foreach (var w in b.Walls) if (w.Outer) foreach (var d in w.Doors) doors.Add(w.AlongX ? new PlanPoint(d.At, w.Line) : new PlanPoint(w.Line, d.At));
                float o = doors.Exists(d => d.X < b.X0 + 0.5f) ? 1f : -1f;   // 옆문이 없는 쪽
                void P(PlanProp k, float yaw, float dx, float dz)
                {
                    float x = cx + o * dx, z = cz + dz, turn = ((o < 0f ? 360f - yaw : yaw) + 360f) % 360f;
                    var (sw, _, sd) = PlanItem.SizeOf(k);
                    float r = System.Math.Max(sw, sd) * 0.5f; var at = new PlanPoint(x, z);
                    if (System.Math.Max(System.Math.Abs(x), System.Math.Abs(z)) > m.Half - 6f || doors.Exists(d => d.To(at) < r + 2f)) return;
                    if (m.Hits(x, z, r + 0.7f) || m.OnPath(x, z, r + 0.3f) || m.Roads.Exists(q => q.Contains(x, z, r + 0.4f)) || m.Keep.Exists(q => q.Contains(x, z, r))) return;
                    if (m.EnemySpots.Exists(e => e.To(at) < r + 1.2f) || m.EliteSpots.Exists(e => e.To(at) < r + 1.4f) || m.CacheSpots.Exists(e => e.To(at) < r + 3f) || m.RescueSpots.Exists(e => e.To(at) < r + 3f)) return;
                    if (m.Crates.Exists(c => new PlanPoint(c.X, c.Z).To(at) < r + 1.3f) || m.Lamps.Exists(l => l.To(at) < r + 1f) || m.Exits.Exists(e => e.At.To(at) < r + 6f) || m.Spawns.Exists(e => e.At.To(at) < r + 6f)) return;
                    Put(m, k, turn, x, z);
                }
                switch (WoodsPlan.CabinKind(b.X0, b.Z0))
                {
                    case 1:   // 사냥꾼
                        P(PlanProp.FishRack, 90, 8.2f, 1.6f); P(PlanProp.LogPile, 90, 8f, -3.4f); P(PlanProp.Campfire, 0, 4.4f, -8.6f); P(PlanProp.Bench, 0, 4.4f, -10.6f); P(PlanProp.Workbench, 0, -3, 6.6f); P(PlanProp.HayBale, 0, 3.4f, 7f);
                        break;
                    case 2:   // 약초꾼
                        P(PlanProp.GardenBed, 0, -3.6f, 7.2f); P(PlanProp.GardenBed, 0, 0.6f, 7.2f); P(PlanProp.GardenBed, 90, 8, 1.6f); P(PlanProp.Beehive, 0, 8, -2.4f); P(PlanProp.Beehive, 0, 8, -4.2f); P(PlanProp.Well, 0, 5, -8.4f); P(PlanProp.Planter, 0, 2.4f, -6);
                        break;
                    case 3:   // 인형 모으던 사람: 인형들이 문을 바라보고 서 있다
                        for (int i = 0; i < 5; i++) P(PlanProp.Mannequin, 200 - i * 20, -1 + i * 1.7f, -9.8f + System.Math.Abs(i - 2) * 0.7f);
                        P(PlanProp.DollPile, 80, 9, 0.6f); P(PlanProp.StoneLantern, 0, 7.6f, -6.6f); P(PlanProp.ClothesLine, 0, 0, 7);
                        break;
                    case 4:   // 창고
                        P(PlanProp.Boxes, 10, 7.4f, 2.6f); P(PlanProp.Boxes, 0, 7.4f, 0.8f); P(PlanProp.PalletStack, 0, 7.6f, -1.4f); P(PlanProp.Shed, 0, 1.6f, 7.6f); P(PlanProp.CableReel, 30, 4.6f, 7); P(PlanProp.Tractor, 20, 6, -9); P(PlanProp.LogPile, 0, -3.6f, 6.8f);
                        break;
                    case 5:   // 농성하던 집
                        P(PlanProp.Sandbags, 0, 1.4f, -8.4f); P(PlanProp.Sandbags, 0, 4.2f, -8.4f); P(PlanProp.Sandbags, 90, 7.8f, -3); P(PlanProp.BarbedWire, 0, 2.6f, -10.6f); P(PlanProp.BarbedWire, 90, 9.6f, 1); P(PlanProp.Barrier, 20, 6.6f, 7); P(PlanProp.BarbedWire, 0, 0, 7.4f);
                        break;
                    default:   // 살림집
                        P(PlanProp.ClothesLine, 90, 8.4f, 1); P(PlanProp.GardenBed, 0, -2.6f, 7.2f); P(PlanProp.GardenBed, 0, 1.6f, 7.2f); P(PlanProp.LogPile, 90, 7.4f, -4.4f); P(PlanProp.PicnicTable, 0, 4.6f, -8.4f); P(PlanProp.Bench, 180, 3, -5.8f);
                        break;
                }
                m.NoTrees.Add(new PlanRoad(b.X0 - 4.5f, b.Z0 - 6.5f, b.X1 + 4.5f, b.Z1 + 4f));
            }
        }
    }
}
