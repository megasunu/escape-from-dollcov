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
            m.Roads.Add(new PlanRoad(x - 20, z - 8, x + 20, z + 8, false));
            m.NoTrees.Add(new PlanRoad(x - 20, z - 8, x + 20, z + 8));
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
    }
}
