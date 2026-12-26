using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.BuildingKit;
using static Dollcov.Data.SceneKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 여러 지도에서 함께 쓰는 동네 시설: 주유소, 소방서, 자동차 극장, 관중석이 있는 운동장, 야외 음악당.
    /// 장소를 무작위로 채우기 전에 불러야 그 자리가 비워진다.
    /// </summary>
    static class TownKit
    {
        /// <summary>주유소: 지붕 덮인 주유기 두 줄과 매점. 지붕 밑은 트여 있어 가로질러 다닐 수 있다. 40 × 28m, 매점은 북쪽(shopSouth 면 남쪽).</summary>
        internal static void GasStation(MapPlan m, float x, float z, bool shopSouth = false)
        {
            float s = shopSouth ? -1f : 1f, c = z - s * 5f;
            m.Roads.Add(new PlanRoad(x - 19, z - 14, x + 19, z + 14));
            foreach (float dx in new[] { -6.5f, 6.5f })
            {
                Put(m, PlanProp.FuelCanopy, 0, x + dx, c);
                foreach (float px in new[] { -4.6f, 4.6f }) Put(m, PlanProp.CanopyPost, 0, x + dx + px, c - 2.6f, x + dx + px, c + 2.6f);
                Put(m, PlanProp.FuelPump, 0, x + dx, c - 1.7f, x + dx, c + 1.7f);
            }
            Put(m, PlanProp.Car, 90, x - 6.5f, c + 5.4f); Put(m, PlanProp.Truck, 90, x + 11f, c - 6.4f);
            Rooms(m, "주유소 매점", PlanLook.Shop, x - 6, z + s * 21.5f, shopSouth ? 0 : 2, "TL", "SO", rich: 1.2f);
            Put(m, PlanProp.Billboard, 0, x + 13, z + s * 17); Put(m, PlanProp.Tank, 0, x + 15, z + s * 10.6f);
            Put(m, PlanProp.Vending, 0, x + 4, z + s * 12.6f); Put(m, PlanProp.Dumpster, 0, x + 8.5f, z + s * 12.4f);
            m.Lamps.Add(new PlanPoint(x - 18, z - 13)); m.Lamps.Add(new PlanPoint(x + 18, z - 13));
            Loot(m, ContainerKind.Junk, x - 13, z + s * 10, 0.7f); Foe(m, x, c, x - 14, c + s * 5);
            m.Labels.Add(new PlanLabel("주유소", x, z));
        }

        /// <summary>소방서: 차고와 숙직실, 앞마당에 불자동차. 남쪽이 앞이다. 60 × 44m.</summary>
        internal static void FireStation(MapPlan m, float x, float z)
        {
            m.Paved.Add(new PlanRoad(x - 28, z - 22, x + 16, z - 1, false)); m.NoTrees.Add(new PlanRoad(x - 29, z - 23, x + 17, z));
            Big(m, "소방서 차고", PlanLook.Brick, Use.Garage, x - 8, z + 11, 0, 38, 22, 5.6f, true, 1.2f);
            Rooms(m, "소방서 숙직실", PlanLook.Brick, x + 26, z + 9, 1, "OLB", "KBS", rich: 1.2f);
            Put(m, PlanProp.FireTruck, 0, x - 20, z - 10, x - 12, z - 10); Put(m, PlanProp.FireTruck, 70, x + 6, z - 14);
            Put(m, PlanProp.WatchTower, 0, x + 26, z - 12); Put(m, PlanProp.Hydrant, 0, x - 26, z - 20, x + 14, z - 20); Put(m, PlanProp.Flagpole, 0, x + 12, z - 4);
            Put(m, PlanProp.Barrier, 0, x - 4, z - 19); Put(m, PlanProp.Boxes, 0, x - 5.5f, z - 5);
            Loot(m, ContainerKind.Medical, x - 1, z - 8, 0.7f); Foe(m, x - 16, z - 17, x + 1, z - 11);
            m.Labels.Add(new PlanLabel("소방서", x, z - 8));
        }

        /// <summary>자동차 극장: 커다란 흰 막 앞에 버려진 차들이 줄지어 섰다. 막은 북쪽 끝. 64 × 50m.</summary>
        internal static void DriveIn(MapPlan m, Random rng, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 31, z - 22, x + 31, z + 18));
            Put(m, PlanProp.MovieScreen, 0, x, z + 22);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 9; i++)
                {
                    // 주차선은 길 꾸미기(DressLot)가 3.4m × 10.5m 간격으로 긋는다: 한 칸씩 걸러 그 사이에 세운다
                    float cx = x - 28.6f + i * 6.8f, cz = z + 12.9f - row * 10.5f;
                    int roll = rng.Next(100);
                    if (roll < 56) Put(m, PlanProp.Car, rng.Next(-7, 8), cx, cz);
                    else if (roll < 66) Put(m, PlanProp.Barrier, rng.Next(0, 90), cx, cz);
                    if (roll % 5 == 0) Foe(m, cx + 3.4f, cz - 5f);
                }
            Rooms(m, "영사실과 매점", PlanLook.Shop, x, z - 31, 0, "TOT", "SMK", rich: 1.2f);
            Put(m, PlanProp.PicnicTable, 0, x + 18, z - 27, x + 24, z - 29); Put(m, PlanProp.Vending, 0, x - 17, z - 25);
            foreach (float dx in new[] { -30f, 30f }) { m.Lamps.Add(new PlanPoint(x + dx, z - 21)); m.Lamps.Add(new PlanPoint(x + dx, z + 17)); }
            Loot(m, ContainerKind.Weapons, x + 11, z + 21, 0.5f); Loot(m, ContainerKind.Junk, x - 20, z - 27, 0.6f);
            m.Labels.Add(new PlanLabel("자동차 극장", x, z));
        }

        /// <summary>관중석이 있는 운동장. 58 × 42m.</summary>
        internal static void Stadium(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 31, z - 23, x + 31, z + 23)); m.Keep.Add(new PlanRoad(x - 24, z - 14, x + 24, z + 14));
            Outline(m, MarkLook.White, x - 22, z - 12.5f, x + 22, z + 12.5f, 0.14f); Mark(m, MarkLook.White, x - 0.07f, z - 12.4f, x + 0.07f, z + 12.4f);
            Outline(m, MarkLook.White, x - 22, z - 5.5f, x - 16, z + 5.5f, 0.14f); Outline(m, MarkLook.White, x + 16, z - 5.5f, x + 22, z + 5.5f, 0.14f);
            Outline(m, MarkLook.White, x - 2.6f, z - 2.6f, x + 2.6f, z + 2.6f, 0.14f);
            Put(m, PlanProp.Goalpost, 90, x - 22.4f, z); Put(m, PlanProp.Goalpost, 270, x + 22.4f, z);
            foreach (float dx in new[] { -14f, -4.7f, 4.7f, 14f }) { Put(m, PlanProp.Bleachers, 0, x + dx, z + 17); Put(m, PlanProp.Bleachers, 180, x + dx, z - 17); }
            foreach (float dx in new[] { -27f, 27f }) { m.Lamps.Add(new PlanPoint(x + dx, z - 16)); m.Lamps.Add(new PlanPoint(x + dx, z + 16)); Put(m, PlanProp.WireFence, 90, x + dx, z - 6, x + dx, z + 6); }
            Put(m, PlanProp.Barrier, 20, x - 9, z + 3); Put(m, PlanProp.Barrier, 70, x + 8, z - 4); Put(m, PlanProp.Sandbags, 0, x + 1, z + 7);
            Loot(m, ContainerKind.Junk, x - 21, z + 17.4f, 0.7f); Loot(m, ContainerKind.Medical, x + 21, z - 17.4f, 0.6f); Foe(m, x - 12, z - 6, x + 12, z + 6, x, z - 9);
            m.Labels.Add(new PlanLabel("운동장", x, z));
        }

        /// <summary>야외 음악당: 여섯 기둥 정자와 둘러앉은 의자. 20 × 18m.</summary>
        internal static void Bandstand(MapPlan m, float x, float z)
        {
            m.Paved.Add(new PlanRoad(x - 6, z - 10.5f, x + 6, z - 4.2f, false)); m.NoTrees.Add(new PlanRoad(x - 9, z - 11, x + 9, z + 5));
            Put(m, PlanProp.Gazebo, 0, x, z);
            for (int i = 0; i < 6; i++) { double a = Math.PI * (i / 3.0 + 1 / 6.0); Put(m, PlanProp.CanopyPost, 0, x + 3.1f * (float)Math.Cos(a), z + 3.1f * (float)Math.Sin(a)); }
            Put(m, PlanProp.Bench, 0, x - 4, z - 7, x, z - 7, x + 4, z - 7, x - 4, z - 9, x + 4, z - 9);
            Put(m, PlanProp.StoneLantern, 0, x - 7, z - 5, x + 7, z - 5);
            Loot(m, ContainerKind.Junk, x + 0.6f, z + 0.9f, 0.6f); Foe(m, x - 1, z - 1);
            m.Labels.Add(new PlanLabel("야외 음악당", x, z));
        }
    }
}
