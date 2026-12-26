using System;
using System.Collections.Generic;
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
        /// <summary>
        /// 길가에 나란히 세워 둔 차들: 몇 대씩 붙어 서고 사이가 빈다. 넓은 길은 양쪽, 좁은 길은 한쪽만. 교차로와 탈출구 앞은 비운다.
        /// 상자와 적 자리, 가로등을 놓은 뒤, 흩뿌리기 전에 부른다.
        /// </summary>
        internal static void Curbside(MapPlan m, int seed, int chance)
        {
            var rng = new Random(seed);
            foreach (var r in m.Roads.ToArray())
            {
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0, wide = Math.Min(w, d), len = Math.Max(w, d);
                if (!r.Asphalt || r.Dirt || wide < 7f || wide > 14f || len < 60f) continue;
                bool alongX = w > d;
                int only = rng.Next(2);
                for (int side = 0; side < 2; side++)
                {
                    if (wide < 9f && side != only) continue;
                    float u = side == 0 ? 1.45f : wide - 1.45f, s = 12f;
                    while (s < len - 12f)
                    {
                        if (rng.Next(100) >= chance) { s += 6.2f + rng.Next(12); continue; }
                        for (int n = 1 + rng.Next(4); n > 0 && s < len - 12f; n--, s += 5.9f)
                        {
                            float x = alongX ? r.X0 + s : r.X0 + u, z = alongX ? r.Z0 + u : r.Z0 + s;
                            bool cross = false;
                            foreach (var q in m.Roads)
                                cross |= !(q.X0 == r.X0 && q.Z0 == r.Z0 && q.X1 == r.X1 && q.Z1 == r.Z1) && q.Contains(x, z, 6f) && (q.X1 - q.X0 > q.Z1 - q.Z0) != alongX;
                            if (cross || !Free(m, x, z, 1.5f, true)) continue;
                            Put(m, PlanProp.Car, ((alongX ? 90 : 0) + (side == 0 ? 180 : 0) + rng.Next(-3, 4) + 360) % 360, x, z);
                        }
                        s += 5f + rng.Next(14);
                    }
                }
            }
        }

        /// <summary>멈춰 선 차 행렬: 네 줄로 늘어선 차와 버스가 바리케이드 앞에 막혀 있다. 동서로 뻗은 길의 가운데 (x, z), 길 폭 wide 에 맞춰 두 줄이나 네 줄.</summary>
        internal static void Jam(MapPlan m, Random rng, float x, float z, float length, float wide)
        {
            var gaps = new List<PlanPoint>();
            foreach (float dz in wide > 10f ? new[] { -4.4f, -1.5f, 1.5f, 4.4f } : new[] { -2.1f, 2.1f })
                for (float s = -length * 0.5f + rng.Next(3); s < length * 0.5f - 5f; s += 5.8f + rng.Next(3))
                {
                    bool bus = rng.Next(12) == 0;
                    float cx = x + s + (bus ? 2.6f : 0f);
                    if (rng.Next(100) < 24) { gaps.Add(new PlanPoint(cx, z + dz)); continue; }
                    if (!Free(m, cx, z + dz, 0.4f, true)) continue;
                    Put(m, bus ? PlanProp.Bus : PlanProp.Car, 90 + rng.Next(-5, 6), cx, z + dz);
                    if (bus) s += 5.4f;
                }
            // 빈자리에는 버리고 간 짐
            foreach (var g in gaps)
                if (Free(m, g.X, g.Z, 0f, true)) { if (rng.Next(3) == 0) Loot(m, ContainerKind.Junk, g.X, g.Z, 0.8f); else Foe(m, g.X, g.Z); }
            for (int i = 0; i < (wide > 10f ? 4 : 2); i++) Put(m, i == 1 ? PlanProp.Sandbags : PlanProp.Barrier, 90 + rng.Next(-8, 9), x + length * 0.5f + 1f + i % 2 * 1.4f, z - (wide > 10f ? 4.2f : 1.6f) + i * 2.8f);
            m.Labels.Add(new PlanLabel("멈춘 차 행렬", x, z));
        }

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

        static void Pool(MapPlan m, float x0, float z0, float x1, float z1) => m.Waters.Add(new PlanRoad(x0, z0, x1, z1));

        /// <summary>동네 수영장: 헤엄치는 큰 못과 어린이 못, 미끄럼틀, 탈의실. 42 × 34m, 탈의실은 북쪽.</summary>
        internal static void SwimmingPool(MapPlan m, float x, float z)
        {
            m.Paved.Add(new PlanRoad(x - 20, z - 16, x + 20, z + 5, false)); m.NoTrees.Add(new PlanRoad(x - 21, z - 17, x + 21, z + 6)); m.Keep.Add(new PlanRoad(x - 20, z - 16, x + 20, z + 5));
            Pool(m, x - 15, z - 11, x + 4, z + 0.5f); Pool(m, x + 9, z - 9, x + 15, z - 3);
            foreach (float dx in new[] { -11.2f, -7.4f, -3.6f, 0.2f }) Mark(m, MarkLook.White, x + dx - 0.06f, z - 12.6f, x + dx + 0.06f, z - 11.4f);
            Rooms(m, "수영장 탈의실", PlanLook.Shop, x - 4, z + 12.8f, 0, "WTC", "WSO", rich: 1.1f);
            for (int i = 0; i < 4; i++) Put(m, PlanProp.Bench, 90, x - 17.6f, z - 10 + i * 3.4f);
            Put(m, PlanProp.PicnicTable, 0, x + 9, z + 1.6f, x + 14.6f, z + 1.6f); Put(m, PlanProp.Slide, 0, x + 18, z - 6); Put(m, PlanProp.Vending, 180, x + 12, z + 4); Put(m, PlanProp.Planter, 0, x - 19, z - 15, x + 19, z - 15, x - 19, z + 4, x + 19, z + 4);
            Put(m, PlanProp.WatchTower, 0, x + 6.6f, z - 13.6f);
            foreach (float dx in new[] { -18f, -13.8f, -9.6f, -5.4f, 5.4f, 9.6f, 13.8f, 18f }) Put(m, PlanProp.WireFence, 0, x + dx, z - 16.6f);
            foreach (float s in new[] { -1f, 1f }) foreach (float dz in new[] { -13f, -8.8f, -0.4f }) Put(m, PlanProp.WireFence, 90, x + s * 20.6f, z + dz);
            foreach (float dx in new[] { -16.6f, 17f }) m.Lamps.Add(new PlanPoint(x + dx, z + 3));
            Loot(m, ContainerKind.Medical, x + 6.4f, z - 1.4f, 0.9f); Loot(m, ContainerKind.Junk, x - 17.6f, z - 13.6f, 0.7f); Foe(m, x + 6.4f, z - 6, x - 6, z + 3, x, z - 14);
            m.Labels.Add(new PlanLabel("동네 수영장", x, z - 5));
        }

        /// <summary>야구장: 부채꼴 대신 모서리를 남쪽에 둔 마름모 안마당과 둥근 모래판, 선수 대기석, 뒷그물. 46 × 40m.</summary>
        internal static void Ballpark(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 24, z - 21, x + 24, z + 21)); m.Keep.Add(new PlanRoad(x - 18, z - 15, x + 18, z + 16));
            Mark(m, MarkLook.Sand, x - 15, z - 17, x + 15, z + 9); Mark(m, MarkLook.Turf, x - 8, z - 11, x + 8, z + 3); Mark(m, MarkLook.Sand, x - 1.8f, z - 5.6f, x + 1.8f, z - 2.4f);
            foreach (var (dx, dz) in new[] { (0f, -14f), (10.5f, -4f), (0f, 6f), (-10.5f, -4f) }) Mark(m, MarkLook.White, x + dx - 0.35f, z + dz - 0.35f, x + dx + 0.35f, z + dz + 0.35f);
            foreach (float dx in new[] { -4.1f, 0f, 4.1f }) Put(m, PlanProp.WireFence, 0, x + dx, z - 18.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                Put(m, PlanProp.Bleachers, s < 0 ? 270 : 90, x + s * 20.5f, z - 8); Put(m, PlanProp.Bench, s < 0 ? 270 : 90, x + s * 17.2f, z - 11.5f); Put(m, PlanProp.WireFence, 90, x + s * 7.4f, z - 17);
                m.Lamps.Add(new PlanPoint(x + s * 19, z + 15)); m.Lamps.Add(new PlanPoint(x + s * 19, z - 16));
            }
            Put(m, PlanProp.Billboard, 0, x, z + 19); Put(m, PlanProp.Sandbags, 20, x + 6, z + 11); Put(m, PlanProp.Barrier, 60, x - 9, z + 12); Put(m, PlanProp.Boxes, 0, x + 17, z - 14.4f);
            Loot(m, ContainerKind.Junk, x - 17, z - 14, 0.8f); Loot(m, ContainerKind.Weapons, x + 9, z + 18.6f, 0.6f); Foe(m, x, z - 7, x - 11, z + 4, x + 12, z + 8);
            m.Labels.Add(new PlanLabel("야구장", x, z));
        }

        /// <summary>버스 종점: 지붕 덮인 승강장 셋 사이로 버스가 서 있고 매표소가 붙어 있다. 버스 사이가 좁은 골목이 된다. 58 × 36m, 매표소는 북쪽.</summary>
        internal static void BusTerminal(MapPlan m, float x, float z)
        {
            m.Paved.Add(new PlanRoad(x - 27, z - 17, x + 27, z + 4, false)); m.NoTrees.Add(new PlanRoad(x - 28, z - 18, x + 28, z + 5)); m.Keep.Add(new PlanRoad(x - 27, z - 17, x + 27, z + 4));
            foreach (float dx in new[] { -16f, 0f, 16f })
            {
                // 승강장 하나: 지붕, 기둥 넷, 의자, 양옆의 버스 자리와 노란 줄
                Put(m, PlanProp.FuelCanopy, 90, x + dx, z - 5);
                foreach (float px in new[] { -2.2f, 2.2f }) Put(m, PlanProp.CanopyPost, 0, x + dx + px, z - 9.4f, x + dx + px, z - 0.6f);
                Put(m, PlanProp.Bench, 90, x + dx, z - 7.4f, x + dx, z - 2.4f); Mark(m, MarkLook.Tile, x + dx - 2.6f, z - 10.4f, x + dx + 2.6f, z + 0.4f);
                foreach (float s in new[] { -1f, 1f }) Mark(m, MarkLook.Yellow, x + dx + s * 2.9f - 0.08f, z - 11, x + dx + s * 2.9f + 0.08f, z + 1);
                Put(m, PlanProp.RoadSign, 0, x + dx, z - 11.6f);
            }
            Put(m, PlanProp.Bus, 0, x - 20.6f, z - 5, x - 4.6f, z - 4.4f, x + 11.4f, z - 5.6f); Put(m, PlanProp.Bus, 184, x - 11.2f, z - 6); Put(m, PlanProp.Bus, 78, x + 18, z - 14.4f);
            Rooms(m, "버스 매표소", PlanLook.Shop, x - 6, z + 12.6f, 0, "TLTO", "SKWS", rich: 1.1f);
            Put(m, PlanProp.Vending, 180, x + 9, z + 5.4f, x + 10.4f, z + 5.4f); Put(m, PlanProp.PhoneBooth, 0, x + 12.6f, z + 6); Put(m, PlanProp.Dumpster, 0, x + 22, z + 6.6f); Put(m, PlanProp.Billboard, 0, x + 17, z + 13);
            Put(m, PlanProp.Barrier, 0, x - 24, z - 15.6f); Put(m, PlanProp.Sandbags, 90, x + 24.6f, z - 4); Put(m, PlanProp.BikeRack, 0, x - 24, z + 6.6f); Put(m, PlanProp.Boxes, 0, x + 4.6f, z - 13);
            foreach (float dx in new[] { -25.6f, 25.6f }) { m.Lamps.Add(new PlanPoint(x + dx, z - 16)); m.Lamps.Add(new PlanPoint(x + dx, z + 3)); }
            Loot(m, ContainerKind.Junk, x - 16, z - 13, 0.8f); Loot(m, ContainerKind.Medical, x + 22, z + 1.6f, 0.7f); Loot(m, ContainerKind.Weapons, x + 21.6f, z + 11.6f, 0.6f); Foe(m, x - 8, z - 1, x + 7.4f, z - 6, x - 14, z - 14.4f, x + 21, z - 8);
            m.Labels.Add(new PlanLabel("버스 종점", x, z - 5));
        }

        /// <summary>정수장: 네모난 침전지 넷 사이로 좁은 둑길이 십자로 난다. 44 × 34m.</summary>
        internal static void WaterPlant(MapPlan m, float x, float z)
        {
            m.Paved.Add(new PlanRoad(x - 21, z - 16, x + 21, z + 5, false)); m.NoTrees.Add(new PlanRoad(x - 22, z - 17, x + 22, z + 6)); m.Keep.Add(new PlanRoad(x - 21, z - 16, x + 21, z + 5));
            foreach (float s in new[] { -1f, 1f }) { float a = Math.Min(x + s * 2f, x + s * 17f), b = Math.Max(x + s * 2f, x + s * 17f); Pool(m, a, z - 13, b, z - 7); Pool(m, a, z - 4, b, z + 2); }
            Rooms(m, "정수장 관리동", PlanLook.Metal, x - 5, z + 12.8f, 0, "MOL", "SKV", rich: 1.2f);
            Put(m, PlanProp.Tank, 0, x + 12, z + 10, x + 12, z + 15); Put(m, PlanProp.PowerBox, 0, x + 17.6f, z + 9); Put(m, PlanProp.PipeStack, 0, x - 18.8f, z + 11); Put(m, PlanProp.Machine, 0, x + 19.4f, z - 10);
            Put(m, PlanProp.Barrier, 90, x - 19.6f, z - 2); Put(m, PlanProp.CableReel, 0, x - 19.4f, z - 14.6f);
            foreach (float dx in new[] { -18f, -13.8f, -9.6f, -5.4f, 5.4f, 9.6f, 13.8f, 18f }) Put(m, PlanProp.WireFence, 0, x + dx, z - 16.8f);
            m.Lamps.Add(new PlanPoint(x - 19.6f, z + 3.6f)); m.Lamps.Add(new PlanPoint(x + 19.6f, z + 3.6f));
            Loot(m, ContainerKind.Weapons, x + 19.4f, z - 13.6f, 0.9f); Loot(m, ContainerKind.Medical, x + 7.4f, z + 9, 0.7f); Foe(m, x, z - 5.4f, x + 10, z - 5.4f, x - 12, z - 14.6f, x + 8, z + 4);
            m.Labels.Add(new PlanLabel("정수장", x, z - 5));
        }

        /// <summary>골재장: 자갈 더미 사이를 운반대가 가로지른다. 38 × 28m.</summary>
        internal static void GravelYard(MapPlan m, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 18, z - 13, x + 18, z + 13, false, true)); m.NoTrees.Add(new PlanRoad(x - 19, z - 14, x + 19, z + 14));
            Put(m, PlanProp.GravelHeap, 0, x - 13, z + 8, x - 5.6f, z + 8.4f, x - 13, z - 7.6f, x + 12.6f, z - 8); Put(m, PlanProp.GravelHeap, 90, x + 3, z + 8);
            for (int i = 0; i < 3; i++) Put(m, PlanProp.Conveyor, 0, x - 8 + i * 6.2f, z);
            Put(m, PlanProp.CoalBunker, 0, x + 12.6f, z + 7); Put(m, PlanProp.Excavator, 40, x - 3, z - 7.6f); Put(m, PlanProp.Truck, 90, x + 4.6f, z - 9.6f); Put(m, PlanProp.Generator, 0, x - 16, z); Put(m, PlanProp.PalletStack, 0, x + 16, z - 1);
            Loot(m, ContainerKind.Weapons, x + 8.4f, z + 10.6f, 0.8f); Loot(m, ContainerKind.Junk, x - 9, z - 11.4f, 0.7f); Foe(m, x, z + 3, x - 8.6f, z - 4, x + 13, z - 2.4f);
            m.Lamps.Add(new PlanPoint(x - 17, z - 12)); m.Lamps.Add(new PlanPoint(x + 17, z + 12)); m.Labels.Add(new PlanLabel("골재장", x, z));
        }

        /// <summary>승마장: 나무 울타리를 두른 모래 마당에 뛰어넘기 틀과 건초. 44 × 28m. 북쪽 울타리 가운데가 문이다.</summary>
        internal static void RidingArena(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 22, z - 14, x + 22, z + 14)); m.Keep.Add(new PlanRoad(x - 19, z - 11, x + 19, z + 11));
            Mark(m, MarkLook.Sand, x - 19, z - 11, x + 19, z + 11);
            for (int i = 0; i < 10; i++) { float dx = -18.45f + i * 4.1f; Put(m, PlanProp.PicketFence, 0, x + dx, z - 12.6f); if (i != 4 && i != 5) Put(m, PlanProp.PicketFence, 0, x + dx, z + 12.6f); }
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 6; i++) if (i != 2 || s > 0) Put(m, PlanProp.PicketFence, 90, x + s * 20.8f, z - 10.25f + i * 4.1f);
            Put(m, PlanProp.LogPile, 90, x - 11, z + 1); Put(m, PlanProp.FallenTree, 90, x - 3, z - 4); Put(m, PlanProp.FallenTree, 80, x + 6, z + 4); Put(m, PlanProp.Barrier, 90, x + 13, z - 3); Put(m, PlanProp.HayBale, 20, x - 16, z - 8, x + 16, z + 8); Put(m, PlanProp.HayBale, 100, x + 1, z + 8);
            foreach (float s in new[] { -1f, 1f }) { m.Lamps.Add(new PlanPoint(x + s * 20, z + 14)); Put(m, PlanProp.Bench, 180, x + s * 9, z - 14.4f); }
            Loot(m, ContainerKind.Medical, x + 18.6f, z - 10, 0.7f); Loot(m, ContainerKind.Junk, x - 18.4f, z + 9.6f, 0.7f); Foe(m, x, z, x - 15, z + 4, x + 10, z - 8);
            m.Labels.Add(new PlanLabel("승마장", x, z));
        }

        /// <summary>숲속 간이역: 끊긴 철길 한 토막에 기관차와 화차가 멈춰 섰고, 승강장과 작은 역사가 붙어 있다. 64 × 34m, 역사는 북쪽.</summary>
        internal static void ForestHalt(MapPlan m, float x, float z)
        {
            m.Rails.Add(new PlanRoad(x - 31, z - 12, x + 31, z - 8)); m.NoTrees.Add(new PlanRoad(x - 32, z - 15, x + 32, z + 1));
            Put(m, PlanProp.Locomotive, 90, x - 21, z - 10); Put(m, PlanProp.Boxcar, 90, x - 7.5f, z - 10, x + 4.5f, z - 10, x + 22, z - 10);
            m.Roads.Add(new PlanRoad(x - 20, z - 6, x + 20, z, false));
            foreach (float dx in new[] { -13f, 13f }) { Put(m, PlanProp.FuelCanopy, 0, x + dx, z - 3); foreach (float px in new[] { -4.6f, 4.6f }) Put(m, PlanProp.CanopyPost, 0, x + dx + px, z - 1.2f); Put(m, PlanProp.Bench, 0, x + dx, z - 1.4f); }
            Rooms(m, "숲속 간이역", PlanLook.Cabin, x, z + 9.4f, 0, "OLR", "SKB", rich: 1.2f);
            Put(m, PlanProp.Boxes, 0, x + 6, z - 4.8f, x + 24, z - 5); Put(m, PlanProp.WaterTower, 0, x - 26, z - 2); Put(m, PlanProp.LogPile, 90, x + 28, z - 2); Put(m, PlanProp.Barrier, 90, x + 30, z - 10); Put(m, PlanProp.Flagpole, 0, x + 17, z + 4); Put(m, PlanProp.PhoneBooth, 0, x - 15, z + 4); Put(m, PlanProp.StoneLantern, 0, x - 6, z - 0.7f, x + 6, z - 0.7f);
            foreach (float dx in new[] { -19f, 19f }) m.Lamps.Add(new PlanPoint(x + dx, z - 1));
            Loot(m, ContainerKind.Weapons, x + 13.6f, z - 7.4f + 2.6f, 0.8f); Loot(m, ContainerKind.Junk, x - 17.6f, z - 4.6f, 0.7f); Loot(m, ContainerKind.Medical, x + 13.4f, z - 13.8f, 0.7f); Foe(m, x, z - 3, x - 14, z - 14, x + 13, z - 7);
            m.Labels.Add(new PlanLabel("숲속 간이역", x, z - 4, true));
        }

        /// <summary>물논: 네모난 논 아홉 배미 사이로 좁은 논둑이 바둑판처럼 난다. 논둑 위에서는 숨을 곳이 허수아비와 볏단뿐이다. 50 × 38m.</summary>
        internal static void Paddies(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 25, z - 19, x + 25, z + 19)); m.Keep.Add(new PlanRoad(x - 24, z - 18, x + 24, z + 18));
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    float cx = x + (i - 1) * 16f, cz = z + (k - 1) * 12f;
                    if (i == 2 && k == 2) continue;                         // 북동쪽 한 배미는 타작마당
                    m.Waters.Add(new PlanRoad(cx - 6.2f, cz - 4.2f, cx + 6.2f, cz + 4.2f));
                }
            Put(m, PlanProp.Shed, 180, x + 18, z + 15); Put(m, PlanProp.HayBale, 20, x + 12, z + 14.6f, x + 12.4f, z + 9.6f, x + 21, z + 9.4f); Put(m, PlanProp.Tractor, 60, x + 16.6f, z + 10.4f);
            Put(m, PlanProp.Scarecrow, 0, x - 8, z - 6, x + 8, z + 6, x - 8, z + 6); Put(m, PlanProp.Boat, 90, x - 16, z - 0.4f); Put(m, PlanProp.PicketFence, 0, x - 20, z + 18.4f, x - 15.9f, z + 18.4f, x - 11.8f, z + 18.4f); Put(m, PlanProp.StoneLantern, 0, x + 8, z - 18.4f, x - 8, z - 18.4f, x - 23.4f, z + 6, x + 23.4f, z - 6, x + 9, z + 17);
            Loot(m, ContainerKind.Weapons, x + 21.6f, z + 14, 0.8f); Loot(m, ContainerKind.Junk, x - 23, z - 5.4f, 0.7f); Loot(m, ContainerKind.Medical, x + 23, z - 17, 0.6f); Foe(m, x + 8, z - 6, x - 8, z, x + 14.4f, z + 12.4f);
            m.Labels.Add(new PlanLabel("물논", x, z));
        }

        /// <summary>비행기 무덤: 부품을 떼어 내고 버린 동체와 꼬리날개가 눈밭에 늘어서 있다. 54 × 36m.</summary>
        internal static void Boneyard(MapPlan m, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 26, z - 2.6f, x + 26, z + 2.6f, false, true)); m.NoTrees.Add(new PlanRoad(x - 27, z - 18, x + 27, z + 18));
            Put(m, PlanProp.PlaneWreck, 8, x - 20, z + 10); Put(m, PlanProp.PlaneWreck, 352, x - 4, z - 10.4f); Put(m, PlanProp.PlaneWreck, 14, x + 20, z + 10.6f);
            Put(m, PlanProp.PlaneTail, 0, x - 11, z + 9); Put(m, PlanProp.PlaneTail, 186, x + 5, z - 9.4f); Put(m, PlanProp.PlaneTail, 92, x + 20, z - 9);
            Put(m, PlanProp.SmallPlane, 30, x + 2, z + 9.4f); Put(m, PlanProp.SmallPlane, 160, x - 20, z - 9); Put(m, PlanProp.Helicopter, 75, x + 11, z + 11);
            Put(m, PlanProp.PipeStack, 90, x - 12, z - 11); Put(m, PlanProp.CableReel, 0, x - 5.6f, z + 6, x + 12.4f, z - 6); Put(m, PlanProp.PalletStack, 0, x + 13, z - 13, x - 14.6f, z + 4.6f); Put(m, PlanProp.Workbench, 0, x - 2, z + 14); Put(m, PlanProp.Generator, 0, x + 24, z - 14);
            foreach (float dx in new[] { -22f, -17.9f, -13.8f, 13.8f, 17.9f, 22f }) Put(m, PlanProp.WireFence, 0, x + dx, z + 17.4f, x + dx, z - 17.4f);
            Loot(m, ContainerKind.Weapons, x - 15.6f, z + 13, 0.9f); Loot(m, ContainerKind.Weapons, x + 1, z - 13, 0.7f); Loot(m, ContainerKind.Medical, x + 14.6f, z + 6, 0.7f); Loot(m, ContainerKind.Junk, x + 23.6f, z + 4.4f, 0.7f);
            Foe(m, x - 8, z, x + 16, z, x, z + 5, x + 9, z - 13); m.Labels.Add(new PlanLabel("비행기 무덤", x, z));
        }

        /// <summary>버려진 갱도: 바위 언덕의 막힌 굴에서 짧은 철길이 나오고 광차가 멈춰 섰다. 44 × 32m, 굴은 북쪽에서 남쪽을 본다.</summary>
        internal static void MineHead(MapPlan m, float x, float z)
        {
            m.Rails.Add(new PlanRoad(x - 1.6f, z - 14, x + 1.6f, z + 6.6f)); m.NoTrees.Add(new PlanRoad(x - 14, z - 15, x + 14, z + 8));
            m.Roads.Add(new PlanRoad(x - 12, z - 6, x - 2.4f, z + 5, false, true)); m.Roads.Add(new PlanRoad(x + 2.4f, z - 11, x + 13, z + 3, false, true));
            Put(m, PlanProp.MineMouth, 0, x, z + 10); Put(m, PlanProp.Cliff, 0, x - 9.6f, z + 11, x + 18.4f, z + 9.6f); Put(m, PlanProp.Cliff, 180, x + 9.4f, z + 11.4f, x - 18.4f, z + 9);
            Put(m, PlanProp.MineCart, 0, x, z + 3.4f, x, z - 4, x, z - 6.6f); Put(m, PlanProp.MineCart, 64, x + 4.6f, z - 12.6f); Put(m, PlanProp.Barrier, 0, x, z - 13);
            Put(m, PlanProp.GravelHeap, 0, x + 8.6f, z - 6.6f); Put(m, PlanProp.GravelHeap, 90, x - 17, z - 9); Put(m, PlanProp.Shed, 90, x - 13.6f, z + 1.6f); Put(m, PlanProp.LogPile, 0, x - 7.6f, z + 4); Put(m, PlanProp.Workbench, 0, x - 9, z - 4.4f); Put(m, PlanProp.Generator, 0, x - 5, z - 4.6f);
            Put(m, PlanProp.StoneBlocks, 20, x + 15.4f, z + 2); Put(m, PlanProp.CableReel, 0, x + 6, z + 4.6f); Put(m, PlanProp.PalletStack, 0, x + 10, z + 1); Put(m, PlanProp.StoneLantern, 0, x - 3.6f, z + 5.4f, x + 3.6f, z + 5.4f);
            m.Lamps.Add(new PlanPoint(x - 4, z - 11));
            Loot(m, ContainerKind.Weapons, x + 6.6f, z + 1.4f, 0.9f); Loot(m, ContainerKind.Junk, x - 11.4f, z - 3, 0.8f); Loot(m, ContainerKind.Medical, x - 5, z + 1, 0.6f); Foe(m, x - 7, z, x + 4.6f, z - 2, x - 9, z - 10);
            m.Labels.Add(new PlanLabel("버려진 갱도", x, z));
        }

        /// <summary>기상 관측소: 철망을 두른 관측 마당에 큰 접시와 철탑, 작은 관리동. 40 × 26m, 관리동은 북쪽.</summary>
        internal static void WeatherPost(MapPlan m, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 15, z - 11, x + 15, z + 1, false)); m.NoTrees.Add(new PlanRoad(x - 17, z - 12, x + 17, z + 3));
            Rooms(m, "기상대", PlanLook.Metal, x, z + 10.6f, 0, "OLM", "SCK", rich: 1.2f);
            Put(m, PlanProp.RadarDish, 0, x - 11, z - 5); Put(m, PlanProp.RadioTower, 0, x + 11.6f, z - 7); Put(m, PlanProp.RadarDish, 120, x + 1, z - 7); Put(m, PlanProp.Beehive, 0, x - 4.6f, z - 4, x - 4.6f, z - 8); Put(m, PlanProp.Flagpole, 0, x + 6, z - 3);
            Put(m, PlanProp.Generator, 0, x + 12.4f, z - 0.6f); Put(m, PlanProp.PowerBox, 0, x + 6, z - 9); Put(m, PlanProp.Snowmobile, 30, x - 14, z + 5, x - 17, z + 6.6f); Put(m, PlanProp.SnowPile, 0, x + 14, z + 4.6f); Put(m, PlanProp.Boxes, 0, x - 12.4f, z + 0.4f);
            foreach (float dx in new[] { -13.5f, -9.4f, -5.3f, 5.3f, 9.4f, 13.5f }) Put(m, PlanProp.WireFence, 0, x + dx, z - 11.8f);
            foreach (float s in new[] { -1f, 1f }) Put(m, PlanProp.WireFence, 90, x + s * 15.8f, z - 9.4f, x + s * 15.8f, z - 5.3f);
            m.Lamps.Add(new PlanPoint(x - 14.4f, z - 0.4f)); m.Lamps.Add(new PlanPoint(x + 2, z - 1));
            Loot(m, ContainerKind.Weapons, x + 8.6f, z - 9.6f, 0.8f); Loot(m, ContainerKind.Medical, x - 14, z - 9.6f, 0.7f); Foe(m, x - 1.6f, z - 3, x + 8, z - 5.6f, x, z - 13.6f);
            m.Labels.Add(new PlanLabel("관측 마당", x, z - 6));
        }

        /// <summary>야외 예식장: 붉은 길 끝의 정자와 줄지은 의자, 손님상. 끝내 아무도 오지 않은 잔칫날 그대로다. 38 × 28m, 정자는 북쪽.</summary>
        internal static void WeddingLawn(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 18, z - 14, x + 18, z + 13)); m.Keep.Add(new PlanRoad(x - 9, z - 12, x + 9, z + 12));
            Mark(m, MarkLook.Turf, x - 18, z - 14, x + 18, z + 13); Mark(m, MarkLook.Carpet, x - 0.9f, z - 12, x + 0.9f, z + 4.6f); foreach (float s in new[] { -0.9f, 0.82f }) Mark(m, MarkLook.Yellow, x + s, z - 12, x + s + 0.08f, z + 4.6f);
            Put(m, PlanProp.Gazebo, 0, x, z + 8); for (int i = 0; i < 6; i++) { double a = Math.PI * (i / 3.0 + 1 / 6.0); Put(m, PlanProp.CanopyPost, 0, x + 3.1f * (float)Math.Cos(a), z + 8 + 3.1f * (float)Math.Sin(a)); }
            for (int i = 0; i < 5; i++) foreach (float s in new[] { -1f, 1f }) { if (i == 3 && s > 0) { Put(m, PlanProp.Bench, 34, x + 3.4f, z - 7.4f); continue; } Put(m, PlanProp.Bench, 0, x + s * 3f, z + 1.8f - i * 3f); if (i % 2 == 0) Put(m, PlanProp.Bench, 0, x + s * 6.2f, z + 1.8f - i * 3f); }
            foreach (float s in new[] { -1f, 1f }) { Put(m, PlanProp.Planter, 0, x + s * 1.7f, z + 3.8f, x + s * 1.7f, z - 11.8f); Put(m, PlanProp.StoneLantern, 0, x + s * 5.4f, z + 6); Put(m, PlanProp.Hedge, 90, x + s * 17.4f, z - 6, x + s * 17.4f, z + 5); }
            Put(m, PlanProp.Table, 0, x + 12, z - 7, x + 12, z - 1.6f, x + 12.4f, z + 4, x - 12, z + 4, x - 12.4f, z - 1.6f); Put(m, PlanProp.Piano, 200, x - 9.6f, z + 8); Put(m, PlanProp.Mannequin, 180, x - 0.7f, z + 8.6f, x + 0.7f, z + 8.6f); Put(m, PlanProp.Boxes, 0, x + 9.4f, z + 9.6f, x + 10.8f, z + 9.2f);
            m.Lamps.Add(new PlanPoint(x - 14, z - 12)); m.Lamps.Add(new PlanPoint(x + 14, z - 12));
            Loot(m, ContainerKind.Medical, x + 11, z + 11, 0.8f); Loot(m, ContainerKind.Weapons, x - 13, z - 7, 0.8f); Loot(m, ContainerKind.Junk, x + 5.4f, z + 11, 0.7f); Foe(m, x, z - 4, x - 9, z - 6, x + 9.4f, z + 1);
            m.Labels.Add(new PlanLabel("야외 예식장", x, z - 13.4f));
        }

        /// <summary>인형극 마당: 붉은 막을 친 무대 앞에 빈 의자가 줄지어 있고, 무대 위 인형들은 멈춘 그대로다. 34 × 26m, 무대는 북쪽.</summary>
        internal static void PuppetShow(MapPlan m, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 11, z - 9, x + 11, z + 10, false)); m.NoTrees.Add(new PlanRoad(x - 14, z - 11, x + 14, z + 12)); m.Keep.Add(new PlanRoad(x - 11, z - 9, x + 11, z + 10));
            Mark(m, MarkLook.Carpet, x - 6.4f, z + 4.4f, x + 6.4f, z + 8.6f); Outline(m, MarkLook.Yellow, x - 6.4f, z + 4.4f, x + 6.4f, z + 8.6f, 0.14f);
            Put(m, PlanProp.MovieScreen, 0, x, z + 9.6f); Put(m, PlanProp.Mannequin, 160, x - 4, z + 6.4f); Put(m, PlanProp.Mannequin, 190, x - 1.2f, z + 7); Put(m, PlanProp.Mannequin, 210, x + 3, z + 6.2f); Put(m, PlanProp.Piano, 90, x + 7.6f, z + 6.6f); Put(m, PlanProp.Boxes, 0, x - 8, z + 7);
            for (int i = 0; i < 4; i++) foreach (float s in new[] { -1f, 1f }) { if (i == 2 && s < 0) Put(m, PlanProp.Bench, 28, x - 2.6f, z - 4); else Put(m, PlanProp.Bench, 0, x + s * 2.6f, z + 1.4f - i * 2.7f); Put(m, PlanProp.Bench, 0, x + s * 6f, z + 1.4f - i * 2.7f); }
            Put(m, PlanProp.Stall, 90, x - 12.6f, z - 2); Put(m, PlanProp.Stall, 270, x + 12.6f, z - 2); Put(m, PlanProp.Planter, 0, x - 10, z + 3.6f, x + 10, z + 3.6f, x - 10, z - 8.4f, x + 10, z - 8.4f); Put(m, PlanProp.PicketFence, 0, x - 8, z - 10, x + 8, z - 10);
            foreach (float s in new[] { -1f, 1f }) m.Lamps.Add(new PlanPoint(x + s * 12, z + 5));
            Loot(m, ContainerKind.Medical, x, z + 5, 0.7f); Loot(m, ContainerKind.Junk, x - 9.4f, z - 4, 0.7f); Loot(m, ContainerKind.Weapons, x + 9.6f, z + 11.4f, 0.8f); Foe(m, x, z - 2, x + 9, z, x - 9, z + 4.8f);
            m.Labels.Add(new PlanLabel("인형극 마당", x, z - 11));
        }

        /// <summary>놀이 마당: 표 파는 곳과 노점, 오락기, 미끄럼 탑. 30 × 24m.</summary>
        internal static void FunFair(MapPlan m, float x, float z)
        {
            m.Roads.Add(new PlanRoad(x - 12, z - 9, x + 12, z + 9, false)); m.NoTrees.Add(new PlanRoad(x - 14, z - 11, x + 14, z + 11));
            for (int i = 0; i < 6; i++) for (int k = 0; k < 4; k++) if ((i + k) % 2 == 0) Mark(m, MarkLook.Tile, x - 11.4f + i * 3.8f, z - 8 + k * 4, x - 7.6f + i * 3.8f, z - 4 + k * 4);
            Put(m, PlanProp.SlideTower, 0, x + 8, z + 3); Put(m, PlanProp.Stall, 180, x - 9, z + 6.6f, x - 5, z + 6.6f, x - 1, z + 6.6f); Put(m, PlanProp.Stall, 0, x - 9, z - 6.6f, x - 5, z - 6.6f); Put(m, PlanProp.Arcade, 180, x + 0.4f, z - 7, x + 1.5f, z - 7, x + 2.6f, z - 7, x + 3.7f, z - 7);
            Put(m, PlanProp.PicnicTable, 20, x - 6, z); Put(m, PlanProp.PicnicTable, 0, x - 1.6f, z + 1.4f); Put(m, PlanProp.Vending, 180, x + 9.4f, z - 7); Put(m, PlanProp.PhoneBooth, 0, x + 11, z - 7); Put(m, PlanProp.Dumpster, 90, x - 11.6f, z); Put(m, PlanProp.Mannequin, 200, x + 2, z + 6.4f); Put(m, PlanProp.Billboard, 0, x - 3, z + 9.8f);
            m.Lamps.Add(new PlanPoint(x - 12.6f, z - 4)); m.Lamps.Add(new PlanPoint(x + 12.6f, z - 4)); m.Lamps.Add(new PlanPoint(x + 3.6f, z + 0.6f));
            Loot(m, ContainerKind.Junk, x - 7, z + 4, 0.7f); Loot(m, ContainerKind.Weapons, x + 11.4f, z + 8, 0.8f); Loot(m, ContainerKind.Medical, x + 6.4f, z - 7.4f, 0.7f); Foe(m, x + 2, z - 2, x - 9, z + 2, x + 4, z + 8);
            m.Labels.Add(new PlanLabel("놀이 마당", x, z));
        }

        /// <summary>떠돌이 곡마단: 줄무늬 천막 안의 모래판을 의자가 둥글게 둘러싸고, 바깥에 짐마차와 회전목마가 서 있다. 50 × 38m. 천막은 사방이 트여 있다.</summary>
        internal static void Circus(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 24, z - 18, x + 24, z + 18)); m.Keep.Add(new PlanRoad(x - 10, z - 8, x + 10, z + 12));
            float cz = z + 2f;
            PlanPoint Ring(float deg, float r) => new PlanPoint((float)Math.Round(x + Math.Sin(deg * Math.PI / 180) * r, 2), (float)Math.Round(cz + Math.Cos(deg * Math.PI / 180) * r, 2));
            Put(m, PlanProp.BigTop, 0, x, cz); Mark(m, MarkLook.Sand, x - 5.4f, cz - 5.4f, x + 5.4f, cz + 5.4f);
            for (int i = 0; i < 8; i++) { var p = Ring(22.5f + i * 45f, 8.5f); Put(m, PlanProp.CanopyPost, 0, p.X, p.Z); }
            foreach (float a in new[] { 28f, 62f, 118f, 152f, 208f, 242f, 298f, 332f }) { var p = Ring(a, 6.4f); Put(m, PlanProp.Bench, a, p.X, p.Z); }
            Put(m, PlanProp.CanopyPost, 0, x, cz - 1.4f, x, cz + 1.4f); Put(m, PlanProp.Mannequin, 200, x + 2, cz + 1); Put(m, PlanProp.Mannequin, 150, x - 2.2f, cz + 0.4f); Put(m, PlanProp.Mannequin, 20, x + 0.6f, cz - 3); Put(m, PlanProp.HayBale, 30, x - 2, cz - 2.4f);
            Put(m, PlanProp.Carousel, 0, x + 18, z - 9); Put(m, PlanProp.Stall, 0, x - 4, z - 12.4f); Put(m, PlanProp.Stall, 180, x + 5, z - 12.4f); Put(m, PlanProp.Billboard, 0, x, z - 16.4f);
            Put(m, PlanProp.Truck, 74, x - 17, z + 11); Put(m, PlanProp.Container, 0, x - 21, z + 1); Put(m, PlanProp.Container, 90, x - 15, z - 5); Put(m, PlanProp.Shed, 90, x + 14, z + 12); Put(m, PlanProp.Boxes, 0, x + 13, z + 8, x - 14.6f, z + 4, x + 21, z + 2); Put(m, PlanProp.HayBale, 0, x + 17, z + 5, x + 18.8f, z + 5.4f);
            Put(m, PlanProp.Tent, 100, x + 19, z + 13); Put(m, PlanProp.Campfire, 0, x - 15, z - 11); Put(m, PlanProp.Bench, 0, x - 15, z - 13.6f); Put(m, PlanProp.PicketFence, 0, x - 9.4f, z - 14.6f, x + 10, z - 14.6f); Put(m, PlanProp.StoneLantern, 0, x - 2, z - 9.2f, x + 2, z - 9.2f);
            m.Lamps.Add(new PlanPoint(x - 11.6f, z - 9)); m.Lamps.Add(new PlanPoint(x + 11.6f, z - 4));
            Loot(m, ContainerKind.Weapons, x - 18, z - 1.4f, 0.9f); Loot(m, ContainerKind.Medical, x + 12, z + 14.6f, 0.8f); Loot(m, ContainerKind.Junk, x + 3, cz - 2, 0.8f); Loot(m, ContainerKind.Weapons, x - 13, z + 13.4f, 0.7f);
            Foe(m, x + 4, cz, x - 4, cz - 1, x - 11, z, x + 12, z + 4, x + 9, z - 11, x - 18, z + 6); m.Labels.Add(new PlanLabel("떠돌이 곡마단", x, z - 10.6f));
        }

        /// <summary>잠긴 묘지: 물이 차오른 못 둘 사이로 묘비 줄이 이어지고, 북쪽에 돌 납골당이 있다. 46 × 34m.</summary>
        internal static void DrownedGraves(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 23, z - 17, x + 23, z + 6));
            Lake(m, x - 13.5f, z - 7.6f, 14, 12, 4401); Lake(m, x + 14, z - 3.4f, 13, 15, 4402);
            Rooms(m, "돌 납골당", PlanLook.Stone, x, z + 9.4f, 0, "SLS", "SRS", depth: 6.4f, rich: 1.4f);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) if ((i * 3 + k) % 7 != 4) Put(m, PlanProp.Grave, (i * 5 + k * 3) % 9 - 4, x - 4.2f + i * 2.8f, z - 3 - k * 3.4f);
            for (int k = 0; k < 4; k++) { Put(m, PlanProp.Grave, k * 4 - 6, x - 21.4f, z - 12 + k * 4); Put(m, PlanProp.Grave, 6 - k * 3, x + 22, z - 10 + k * 4); }
            Put(m, PlanProp.Statue, 0, x - 5.8f, z - 0.8f, x + 5.8f, z - 0.8f); Put(m, PlanProp.StoneLantern, 0, x - 2.4f, z - 0.4f, x + 2.4f, z - 0.4f, x - 6.4f, z - 15.4f, x + 7, z - 15.4f); Put(m, PlanProp.Obelisk, 0, x + 15, z - 14);
            Put(m, PlanProp.DeadTree, 0, x - 18, z + 1, x + 20, z + 6, x - 5.8f, z - 9); Put(m, PlanProp.BrokenWall, 0, x - 12, z - 16.4f, x + 1, z - 16.6f); Put(m, PlanProp.BrokenWall, 90, x - 23, z + 7, x + 23, z + 9); Put(m, PlanProp.Boat, 40, x + 17, z + 13);
            Loot(m, ContainerKind.Weapons, x - 14, z + 2, 0.9f); Loot(m, ContainerKind.Medical, x + 9, z - 13.6f, 0.8f); Loot(m, ContainerKind.Junk, x - 20.4f, z - 15, 0.7f); Foe(m, x, z - 1, x + 6, z - 9, x - 19.4f, z - 2, x + 16, z + 7.4f);
            m.Labels.Add(new PlanLabel("잠긴 묘지", x, z - 14.6f));
        }

        /// <summary>눈 축제 마당: 눈덩이로 쌓은 미로 가운데에 얼음 기둥이 서고, 둘레에 노점과 눈사람이 있다. 46 × 32m.</summary>
        internal static void SnowFair(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 22, z - 15, x + 22, z + 15)); m.Keep.Add(new PlanRoad(x - 12, z - 11, x + 12, z + 11));
            // 미로: 네모 둘을 겹치되 바깥은 남북으로, 안은 동서로 트였다. 눈벽은 허리 높이라 앉으면 가려지고 서면 보인다
            for (float d = -9.6f; d <= 9.7f; d += 2.74f) { if (Math.Abs(d) > 2f) Put(m, PlanProp.SnowPile, 0, x + d, z + 9.6f, x + d, z - 9.6f); if (Math.Abs(d) < 8.4f) Put(m, PlanProp.SnowPile, 90, x - 11f, z + d, x + 11f, z + d); }
            for (float d = -5.4f; d <= 5.5f; d += 2.7f) { Put(m, PlanProp.SnowPile, 0, x + d, z + 5.2f, x + d, z - 5.2f); if (Math.Abs(d) > 2f && Math.Abs(d) < 5f) Put(m, PlanProp.SnowPile, 90, x - 6.6f, z + d, x + 6.6f, z + d); }
            Put(m, PlanProp.Obelisk, 0, x, z); Put(m, PlanProp.Snowman, 180, x - 3.4f, z - 2, x + 3.4f, z - 2, x - 3.4f, z + 2.2f); Put(m, PlanProp.Snowman, 30, x - 14, z - 9, x + 14.4f, z + 7);
            Put(m, PlanProp.Stall, 90, x - 17, z + 5, x - 17, z - 1); Put(m, PlanProp.Stall, 270, x + 17, z + 1, x + 17, z - 5); Put(m, PlanProp.Bench, 0, x - 5, z + 13.6f, x + 5, z + 13.6f); Put(m, PlanProp.Snowmobile, 40, x + 18, z + 11); Put(m, PlanProp.Boxes, 0, x - 19.6f, z + 8.4f, x + 19.6f, z - 8.6f); Put(m, PlanProp.Campfire, 0, x - 17, z - 10); Put(m, PlanProp.StoneLantern, 0, x - 3, z - 13, x + 3, z - 13); Put(m, PlanProp.Billboard, 0, x + 12, z + 13.8f);
            m.Lamps.Add(new PlanPoint(x - 13.6f, z + 12)); m.Lamps.Add(new PlanPoint(x + 13.6f, z - 12.4f));
            Loot(m, ContainerKind.Weapons, x + 3.4f, z + 2.4f, 0.9f); Loot(m, ContainerKind.Medical, x - 8.8f, z + 7.2f, 0.8f); Loot(m, ContainerKind.Junk, x + 19.6f, z + 4, 0.7f); Foe(m, x, z - 3.4f, x - 8.8f, z, x + 8.8f, z - 2, x + 14.6f, z - 1);
            m.Labels.Add(new PlanLabel("눈 축제 마당", x, z - 13.6f));
        }

        /// <summary>노천탕: 바위를 두른 온천 못 셋과 갈아입는 집, 나무 울타리. 46 × 34m, 집은 북쪽.</summary>
        internal static void OpenSpring(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 22, z - 16, x + 22, z + 3)); m.Keep.Add(new PlanRoad(x - 20, z - 14, x + 20, z + 1));
            m.Roads.Add(new PlanRoad(x - 1.6f, z - 16, x + 1.6f, z + 1.6f, false)); Lake(m, x - 11.4f, z - 6.4f, 15, 12, 5501); Lake(m, x + 10, z - 9.4f, 13, 8, 5502); Lake(m, x + 12.4f, z - 0.6f, 9, 6, 5503);
            Rooms(m, "노천탕 갈아입는 집", PlanLook.Cabin, x, z + 10.4f, 0, "WLRB", "KWSB", rich: 1.2f);
            Put(m, PlanProp.Rock, 20, x - 18.4f, z - 13.8f, x + 18.4f, z - 13.6f); Put(m, PlanProp.StoneLantern, 0, x - 3, z - 13, x + 3, z - 14.4f, x - 3, z - 1, x + 3, z - 4.4f, x - 19, z - 2.6f, x + 18.6f, z - 5); Put(m, PlanProp.Bench, 90, x - 2.6f, z - 7); Put(m, PlanProp.PicnicTable, 0, x - 17, z + 3.4f); Put(m, PlanProp.Boxes, 0, x + 15, z + 5); Put(m, PlanProp.Planter, 0, x + 5.6f, z - 4.6f, x + 18, z + 3.6f);
            for (int i = 0; i < 10; i++) { float dx = -18.6f + i * 4.12f; if (i != 4 && i != 5) Put(m, PlanProp.PicketFence, 0, x + dx, z - 16.6f); }
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) Put(m, PlanProp.PicketFence, 90, x + s * 21.6f, z - 14.4f + i * 4.1f);
            m.Lamps.Add(new PlanPoint(x - 4, z - 15)); m.Lamps.Add(new PlanPoint(x + 15.6f, z + 3.4f));
            Loot(m, ContainerKind.Medical, x - 19.4f, z + 0.6f, 0.9f); Loot(m, ContainerKind.Weapons, x + 20, z - 9, 0.8f); Loot(m, ContainerKind.Junk, x + 4, z - 12.4f, 0.7f); Foe(m, x, z - 5, x - 17, z + 6, x + 5, z - 14.6f);
            m.Labels.Add(new PlanLabel("노천탕", x, z - 15.4f));
        }

        /// <summary>바위 제단: 바위 언덕 여섯이 둥글게 둘러선 안에 석상과 돌등, 바친 물건들이 있다. 들고나는 틈은 남쪽과 동서 셋뿐이다. 40 × 32m.</summary>
        internal static void SpiritRocks(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 9, z - 14, x + 9, z + 7)); m.Keep.Add(new PlanRoad(x - 8, z - 8, x + 8, z + 6));
            foreach (var (dx, dz, a) in new[] { (0f, 12f, 0f), (-10.4f, 8.6f, 322f), (10.4f, 8.6f, 38f), (-15.4f, -5.6f, 75f), (15.4f, -5.6f, 285f), (-8.6f, -14.4f, 20f), (9f, -14.4f, 160f) }) Put(m, PlanProp.Cliff, a, x + dx, z + dz);
            Mark(m, MarkLook.Sand, x - 6, z - 6, x + 6, z + 6); Put(m, PlanProp.Statue, 180, x, z + 4.6f); Put(m, PlanProp.Campfire, 0, x, z - 1);
            Put(m, PlanProp.StoneLantern, 0, x - 3, z + 3, x + 3, z + 3, x - 5.4f, z - 1.4f, x + 5.4f, z - 1.4f, x - 2.4f, z - 8.4f, x + 2.4f, z - 8.4f); Put(m, PlanProp.Mannequin, 0, x - 1.8f, z + 1.6f, x + 1.8f, z + 1.6f); Put(m, PlanProp.Mannequin, 40, x - 3.4f, z - 3); Put(m, PlanProp.Boxes, 0, x + 4.4f, z + 5.4f); Put(m, PlanProp.Bench, 180, x, z - 5.4f);
            Loot(m, ContainerKind.Weapons, x - 4.6f, z + 5, 1f); Loot(m, ContainerKind.Medical, x + 6.4f, z + 2.4f, 0.9f); Foe(m, x + 2.6f, z - 3, x - 5.6f, z + 1.6f, x, z - 13);
            m.Labels.Add(new PlanLabel("바위 제단", x, z - 10.4f));
        }

        /// <summary>목장: 나무 울타리를 두른 풀밭 둘 사이로 통로가 나고 북쪽에 큰 헛간이 있다. 울타리는 총알을 막지 못한다. 46 × 36m.</summary>
        internal static void Ranch(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 22, z - 17, x + 22, z + 5)); m.Keep.Add(new PlanRoad(x - 20, z - 14, x + 20, z + 1));
            m.Roads.Add(new PlanRoad(x - 2, z - 17, x + 2, z + 5, false, true));
            Big(m, "목장 헛간", PlanLook.Cabin, Use.Store, x, z + 11.4f, 0, 26, 12, 4.8f, false, 1.2f);
            foreach (float s in new[] { -1f, 1f })
            {
                float c = x + s * 12f;
                for (int i = 0; i < 4; i++) { float dx = -6.15f + i * 4.1f; Put(m, PlanProp.PicketFence, 0, c + dx, z - 15.4f); if (i != 1) Put(m, PlanProp.PicketFence, 0, c + dx, z + 2.4f); }
                for (int i = 0; i < 4; i++) { float dz = -13f + i * 4.1f; Put(m, PlanProp.PicketFence, 90, c + s * 8.6f, z + dz); if (i != 2) Put(m, PlanProp.PicketFence, 90, c - s * 8.6f, z + dz); }
            }
            Put(m, PlanProp.HayBale, 0, x - 15, z - 4, x - 13.4f, z - 4.2f, x - 9, z - 11, x + 14, z - 9, x + 9, z - 2); Put(m, PlanProp.HayBale, 80, x - 14.2f, z - 2.4f, x + 15.6f, z - 7.8f); Put(m, PlanProp.LogPile, 90, x + 16, z - 1.6f); Put(m, PlanProp.Well, 0, x - 17, z - 12); Put(m, PlanProp.Tractor, 24, x + 11, z - 12.4f);
            Put(m, PlanProp.Shed, 90, x - 18.6f, z + 8); Put(m, PlanProp.WaterTower, 0, x + 18.6f, z + 11); Put(m, PlanProp.Scarecrow, 0, x + 6, z - 6); Put(m, PlanProp.StoneLantern, 0, x - 2.8f, z - 16.6f, x + 2.8f, z - 16.6f); Put(m, PlanProp.PalletStack, 0, x + 15.4f, z + 6);
            m.Lamps.Add(new PlanPoint(x - 15, z + 4.4f)); Loot(m, ContainerKind.Weapons, x - 18, z + 5.4f, 0.9f); Loot(m, ContainerKind.Medical, x + 18, z - 13.6f, 0.8f); Loot(m, ContainerKind.Junk, x - 6, z - 13, 0.8f);
            Foe(m, x, z - 6, x - 11, z - 7, x + 12, z - 5, x + 16, z + 9); m.Labels.Add(new PlanLabel("목장", x, z - 16));
        }

        /// <summary>배 수리터: 받침에 올린 나룻배와 바람배 사이에 작업장이 있고, 옆 못에 널다리가 뻗었다. 44 × 30m.</summary>
        internal static void BoatYard(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 21, z - 14, x + 21, z + 3)); m.Roads.Add(new PlanRoad(x - 20, z - 9, x + 3, z + 1, false, true));
            Lake(m, x + 12.4f, z - 5, 15, 17, 6601, new[] { (x + 2.6f, z - 6f, x + 12f, z - 3.6f) });
            Rooms(m, "배 수리 작업장", PlanLook.Metal, x - 6, z + 9, 0, "HLS", "SHK", depth: 6.4f, rich: 1.3f);
            Put(m, PlanProp.Boat, 8, x - 17, z - 5); Put(m, PlanProp.Boat, 350, x - 12.6f, z - 4.4f); Put(m, PlanProp.Airboat, 20, x - 7.6f, z - 5.4f); Put(m, PlanProp.Airboat, 170, x - 2.4f, z - 6); Put(m, PlanProp.Boat, 80, x + 14, z - 9);
            Put(m, PlanProp.Workbench, 0, x - 14.8f, z - 10.6f); Put(m, PlanProp.FishRack, 0, x - 8, z - 11.4f, x - 2.4f, z - 11.6f); Put(m, PlanProp.CableReel, 0, x - 19.4f, z - 10); Put(m, PlanProp.LogPile, 0, x + 15, z + 7.4f); Put(m, PlanProp.StiltHut, 0, x + 16.4f, z + 12); Put(m, PlanProp.Tank, 0, x - 19, z + 8); Put(m, PlanProp.PalletStack, 0, x - 18.6f, z + 3.6f); Put(m, PlanProp.StoneLantern, 0, x + 1.8f, z - 7.6f, x + 1.8f, z - 2);
            m.Lamps.Add(new PlanPoint(x - 10, z - 1.4f)); Loot(m, ContainerKind.Weapons, x - 19, z - 0.6f, 0.9f); Loot(m, ContainerKind.Medical, x + 10.8f, z - 4.8f, 0.9f); Loot(m, ContainerKind.Junk, x - 5, z - 13, 0.7f);
            Foe(m, x - 10, z - 2.8f, x + 6, z - 4.8f, x - 17, z - 13, x + 8, z + 8); m.Labels.Add(new PlanLabel("배 수리터", x - 8, z - 9.4f));
        }

        /// <summary>
        /// 생울타리 미로: 칸 4.8m, 가로 8 세로 5. 가운데 분수까지 길이 이어지고, 남쪽과 북쪽에 들머리가 있다. 46 × 32m.
        /// 울타리는 허리 높이라 서면 서로 보이고 앉으면 가려진다. 막다른 길에 갇히지 않게 벽 넷 가운데 하나쯤을 더 텄다.
        /// </summary>
        internal static void HedgeMaze(MapPlan m, float x, float z, int seed)
        {
            const int W = 8, D = 5;
            const float S = 4.8f;
            m.NoTrees.Add(new PlanRoad(x - 21, z - 14, x + 21, z + 14)); m.Keep.Add(new PlanRoad(x - 19.4f, z - 12.4f, x + 19.4f, z + 12.4f));
            var rng = new Random(seed);
            var east = new bool[W, D]; var north = new bool[W, D];   // 터진 벽
            var seen = new bool[W, D]; var path = new Stack<(int a, int b)>();
            seen[0, 0] = true; path.Push((0, 0));
            while (path.Count > 0)
            {
                var (a, b) = path.Peek();
                var next = new List<(int a, int b)>();
                foreach (var (da, db) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (a + da >= 0 && a + da < W && b + db >= 0 && b + db < D && !seen[a + da, b + db]) next.Add((a + da, b + db));
                if (next.Count == 0) { path.Pop(); continue; }
                var n = next[rng.Next(next.Count)];
                if (n.a != a) east[Math.Min(a, n.a), b] = true; else north[a, Math.Min(b, n.b)] = true;
                seen[n.a, n.b] = true; path.Push(n);
            }
            float X(float a) => x + (a - W * 0.5f) * S;
            float Z(float b) => z + (b - D * 0.5f) * S;
            bool Heart(int a, int b) => a >= 3 && a <= 4 && b == 2;   // 가운데 두 칸은 분수 자리
            for (int a = 0; a < W; a++)
                for (int b = 0; b < D; b++)
                {
                    if (a < W - 1 && !east[a, b] && !(Heart(a, b) && Heart(a + 1, b)) && rng.Next(100) >= 24) Put(m, PlanProp.Hedge, 90, X(a + 1), Z(b + 0.5f));
                    if (b < D - 1 && !north[a, b] && rng.Next(100) >= 24) Put(m, PlanProp.Hedge, 0, X(a + 0.5f), Z(b + 1));
                }
            for (int a = 0; a < W; a++) { if (a != 2) Put(m, PlanProp.Hedge, 0, X(a + 0.5f), Z(0)); if (a != 5) Put(m, PlanProp.Hedge, 0, X(a + 0.5f), Z(D)); }
            for (int b = 0; b < D; b++) { if (b != 3) Put(m, PlanProp.Hedge, 90, X(0), Z(b + 0.5f)); if (b != 1) Put(m, PlanProp.Hedge, 90, X(W), Z(b + 0.5f)); }
            Put(m, PlanProp.Fountain, 0, x, z); Put(m, PlanProp.StoneLantern, 0, X(2.5f) - 1.4f, Z(0) - 1.6f, X(2.5f) + 1.4f, Z(0) - 1.6f, X(5.5f) - 1.4f, Z(D) + 1.6f, X(5.5f) + 1.4f, Z(D) + 1.6f);
            m.Lamps.Add(new PlanPoint(x - 20.4f, z - 13)); m.Lamps.Add(new PlanPoint(x + 20.4f, z + 13));
            Loot(m, ContainerKind.Weapons, X(0.5f), Z(4.5f), 1f); Loot(m, ContainerKind.Medical, X(7.5f), Z(0.5f), 0.9f); Loot(m, ContainerKind.Junk, X(6.5f), Z(3.5f), 0.8f);
            Foe(m, X(1.5f), Z(2.5f), X(5.5f), Z(1.5f), X(6.5f), Z(4.5f), x - 3, z + 0.4f); m.Labels.Add(new PlanLabel("생울타리 미로", X(2.5f), Z(0) - 2.4f));
        }

        /// <summary>안테나 밭: 높은 철탑 넷과 접시 셋이 줄지어 서고 철망이 두른다. 멀리서도 보인다. 46 × 24m.</summary>
        internal static void AntennaField(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 22, z - 15, x + 22, z + 4)); m.Roads.Add(new PlanRoad(x - 2, z - 15, x + 2, z + 3, false));
            Put(m, PlanProp.Shed, 0, x - 5, z + 5.4f); Put(m, PlanProp.Tent, 90, x + 5.4f, z + 5.4f);   // 북쪽 끝이 출발 자리라 큰 건물은 두지 않는다
            Put(m, PlanProp.RadioTower, 0, x - 15, z - 10, x - 8, z - 3, x + 8, z - 10, x + 15, z - 3); Put(m, PlanProp.RadarDish, 0, x - 15, z - 2); Put(m, PlanProp.RadarDish, 60, x - 7.4f, z - 10.4f); Put(m, PlanProp.RadarDish, 300, x + 8, z - 3);
            Put(m, PlanProp.PowerBox, 0, x - 11.4f, z - 6.4f, x + 11.6f, z - 6.6f); Put(m, PlanProp.Generator, 0, x + 15.4f, z - 9); Put(m, PlanProp.CableReel, 0, x - 11.6f, z - 11.8f, x + 4.4f, z - 6.4f); Put(m, PlanProp.Boxes, 0, x - 4.4f, z - 6.6f); Put(m, PlanProp.Snowmobile, 24, x - 15, z + 7); Put(m, PlanProp.SnowPile, 0, x + 15, z + 6); Put(m, PlanProp.Sandbags, 0, x - 4, z - 13, x + 4, z - 13);
            for (int i = 0; i < 10; i++) { float dx = -18.6f + i * 4.13f; if (i != 4 && i != 5) Put(m, PlanProp.WireFence, 0, x + dx, z - 15.4f); }
            foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 4; i++) Put(m, PlanProp.WireFence, 90, x + s * 21.4f, z - 13f + i * 4.1f); m.Lamps.Add(new PlanPoint(x + s * 3.2f, z - 9)); }
            Loot(m, ContainerKind.Weapons, x + 18.6f, z - 12.6f, 0.9f); Loot(m, ContainerKind.Medical, x - 18.6f, z - 5.6f, 0.8f); Loot(m, ContainerKind.Junk, x + 12, z, 0.7f); Foe(m, x, z - 4, x - 11.4f, z, x + 12, z - 12, x + 4.4f, z - 1);
            m.Labels.Add(new PlanLabel("안테나 밭", x, z - 14.2f));
        }

        /// <summary>쓰러진 거인 인형: 하늘을 보고 누운 거대한 인형 둘레에 고물 줍는 이들의 자리가 있다. 30 × 24m.</summary>
        internal static void FallenGiant(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 14, z - 11, x + 14, z + 11));
            Put(m, PlanProp.GiantDoll, 0, x, z + 2);
            Put(m, PlanProp.Tent, 200, x - 9, z - 6.4f); Put(m, PlanProp.Tent, 160, x - 4.4f, z - 8); Put(m, PlanProp.Campfire, 0, x - 5, z - 3.6f); Put(m, PlanProp.Workbench, 0, x + 4, z - 3); Put(m, PlanProp.Boxes, 0, x + 7, z - 3.6f, x - 11.6f, z - 3); Put(m, PlanProp.PalletStack, 0, x + 1, z - 5);
            Put(m, PlanProp.StoneLantern, 0, x - 8.4f, z + 5.4f, x + 8.4f, z + 5.4f, x + 8.6f, z - 1.4f); Put(m, PlanProp.StoneBlocks, 70, x + 11, z + 3); Put(m, PlanProp.LogPile, 12, x + 5, z - 8); Put(m, PlanProp.Bench, 0, x, z + 7.6f);
            Loot(m, ContainerKind.Weapons, x - 9.4f, z + 1, 0.9f); Loot(m, ContainerKind.Medical, x + 4, z + 6.4f, 0.8f); Loot(m, ContainerKind.Junk, x + 9.4f, z - 6, 0.7f); Foe(m, x - 1.6f, z - 3, x + 2, z - 7, x + 9, z + 8, x - 6, z + 8);
            m.Labels.Add(new PlanLabel("쓰러진 거인 인형", x, z + 2));
        }

        /// <summary>좌초한 화물선: 물이 빠진 진흙에 얹힌 배가 긴 벽이 된다. 앞은 고물 줍는 이들의 짐터. 56 × 30m, 짐터는 남쪽.</summary>
        internal static void Stranded(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 26, z - 14, x + 26, z + 13)); m.Roads.Add(new PlanRoad(x - 22, z - 8, x + 20, z + 1, false, true));
            Put(m, PlanProp.Ship, 0, x, z + 6);
            Put(m, PlanProp.Container, 90, x - 16, z - 3.4f); Put(m, PlanProp.Container, 74, x - 6, z - 5); Put(m, PlanProp.Container, 0, x + 12, z - 4); Put(m, PlanProp.PalletStack, 0, x - 11, z - 7, x + 8.4f, z - 6.4f); Put(m, PlanProp.Boxes, 0, x + 2, z - 3.4f, x + 3.6f, z - 4.2f); Put(m, PlanProp.CableReel, 0, x + 16, z - 6);
            Put(m, PlanProp.Tent, 180, x + 4, z - 10.4f); Put(m, PlanProp.Campfire, 0, x, z - 9); Put(m, PlanProp.Airboat, 70, x - 21, z - 10); Put(m, PlanProp.Boat, 20, x + 22, z - 9); Put(m, PlanProp.FishRack, 0, x - 5, z - 11); Put(m, PlanProp.StoneLantern, 0, x - 20, z - 1, x + 18.6f, z - 1);
            m.Lamps.Add(new PlanPoint(x - 1, z - 0.6f));
            Loot(m, ContainerKind.Weapons, x + 8, z - 2, 0.9f); Loot(m, ContainerKind.Junk, x - 12, z - 1, 0.8f); Loot(m, ContainerKind.Medical, x + 6.6f, z - 11.4f, 0.8f); Loot(m, ContainerKind.Junk, x + 24, z + 6, 0.7f); Foe(m, x - 1, z - 6, x + 15, z - 1.4f, x - 18, z - 7, x - 24.4f, z + 5);
            m.Labels.Add(new PlanLabel("좌초한 화물선", x, z));
        }

        /// <summary>
        /// 야전 병원: 운동장에 세운 구호 천막 두 줄과 그 사이의 침대 골목. 남쪽에 구급차, 동쪽에 헬기가 앉은 자리. 44 × 34m.
        /// </summary>
        internal static void FieldHospital(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 21, z - 16, x + 21, z + 16)); m.Keep.Add(new PlanRoad(x - 21, z - 16, x + 21, z + 16));
            m.Paved.Add(new PlanRoad(x - 20, z - 15, x + 6, z - 8.6f, false)); m.Paved.Add(new PlanRoad(x + 8, z - 2, x + 20, z + 10, false));
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 6; i++) Put(m, PlanProp.Tent, s < 0f ? 180 : 0, x - 18 + i * 4.2f, z + 3.4f + s * 5.2f);
            for (int i = 0; i < 5; i++) { Put(m, i % 2 == 0 ? PlanProp.Bed : PlanProp.OpTable, 90, x - 16 + i * 4.2f, z + (i % 2 == 0 ? 4.4f : 2.4f)); if (i % 2 == 0) Put(m, PlanProp.Screen, 90, x - 14.2f + i * 4.2f, z + 4.4f); }
            Put(m, PlanProp.Ambulance, 90, x - 15, z - 11.6f); Put(m, PlanProp.Ambulance, 78, x - 7.4f, z - 12); Put(m, PlanProp.Truck, 90, x + 1.6f, z - 11.6f);
            Put(m, PlanProp.Helicopter, 24, x + 14, z + 4); Outline(m, MarkLook.White, x + 9, z - 1, x + 19, z + 9, 0.2f);
            Put(m, PlanProp.WaterTower, 0, x + 17, z - 11); Put(m, PlanProp.Generator, 0, x + 11, z - 7); Put(m, PlanProp.CableReel, 0, x + 13.6f, z - 6.6f); Put(m, PlanProp.PalletStack, 0, x + 8, z - 10.6f, x + 9.8f, z - 10.6f); Put(m, PlanProp.Boxes, 0, x + 8, z - 5, x - 19.4f, z + 3.4f);
            Put(m, PlanProp.Sandbags, 0, x - 18, z - 15.4f, x - 10, z - 15.4f, x + 10, z + 13.4f, x + 16, z + 13.4f); Put(m, PlanProp.Barrier, 0, x - 3, z - 15.4f, x + 4, z - 15.4f); Put(m, PlanProp.Flagpole, 0, x + 6.6f, z + 1);
            Put(m, PlanProp.Wheelchair, 40, x - 11.4f, z + 0.6f); Put(m, PlanProp.Wheelchair, 300, x + 4.6f, z + 5.6f); Put(m, PlanProp.StoneLantern, 0, x - 20, z - 6, x + 5.4f, z - 6);
            m.Lamps.Add(new PlanPoint(x - 5, z + 13.4f)); m.Lamps.Add(new PlanPoint(x + 7, z - 13.6f));
            Loot(m, ContainerKind.Medical, x - 9.8f, z + 5, 1f); Loot(m, ContainerKind.Medical, x + 5, z + 2.4f, 0.9f); Loot(m, ContainerKind.Medical, x - 11.2f, z - 9.4f, 0.7f); Loot(m, ContainerKind.Weapons, x + 18.4f, z - 3.6f, 0.8f);
            Foe(m, x - 13.6f, z + 2, x - 1, z + 3.4f, x + 9, z + 3, x - 3, z - 9.4f); m.Labels.Add(new PlanLabel("야전 병원", x - 4, z - 6.6f));
        }

        /// <summary>인형들의 잔치 마당: 긴 식탁마다 옷걸이 인형이 둘러앉아 있고, 북쪽에 무대와 음식 가게가 선다. 40 × 26m.</summary>
        internal static void DollFeast(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 19, z - 13, x + 19, z + 13)); m.Keep.Add(new PlanRoad(x - 19, z - 12, x + 19, z + 12));
            m.Paved.Add(new PlanRoad(x - 13, z - 9.6f, x + 13, z + 4.6f, false));
            for (int row = 0; row < 3; row++)
            {
                float tz = z - 7.4f + row * 4.6f;
                foreach (float s in new[] { -1f, 1f })
                    for (int i = 0; i < 4; i++)
                    {
                        float tx = x + s * (2.7f + i * 1.42f);
                        Put(m, PlanProp.Table, 0, tx, tz);
                        int seat = (row * 5 + i * 3 + (s < 0f ? 1 : 0)) % 7;   // 비어 있는 자리도 있다
                        if (seat != 2 && seat != 5) Put(m, PlanProp.Mannequin, 0, tx, tz + 1.1f);
                        if (seat != 3 && seat != 0) Put(m, PlanProp.Mannequin, 180, tx, tz - 1.1f);
                    }
            }
            Mark(m, MarkLook.Carpet, x - 5, z + 6.4f, x + 5, z + 11.4f); Outline(m, MarkLook.Yellow, x - 5, z + 6.4f, x + 5, z + 11.4f, 0.12f);
            Put(m, PlanProp.Piano, 180, x - 2.8f, z + 10.4f); Put(m, PlanProp.Mannequin, 180, x, z + 9.4f, x + 1.6f, z + 10.2f, x + 3.2f, z + 9.4f);
            Put(m, PlanProp.Stall, 180, x - 11, z + 8, x - 7.4f, z + 8.6f, x + 7.6f, z + 8.6f, x + 11.2f, z + 8); Put(m, PlanProp.Boxes, 0, x - 13.6f, z + 8.6f, x + 13.8f, z + 8.4f);
            foreach (float s in new[] { -1f, 1f })
            {
                Put(m, PlanProp.StoneLantern, 0, x + s * 13.8f, z - 9.4f, x + s * 13.8f, z - 2.6f, x + s * 13.8f, z + 4.4f, x + s * 5.8f, z + 6);
                Put(m, PlanProp.Hedge, 90, x + s * 17.6f, z - 8, x + s * 17.6f, z - 3.8f, x + s * 17.6f, z + 0.4f); Put(m, PlanProp.Planter, 0, x + s * 1.6f, z - 11, x + s * 11, z - 11);
            }
            Put(m, PlanProp.StoneLantern, 0, x, z - 2.8f, x, z + 3.6f);   // 밤에도 식탁이 보이게 가운데 통로에
            Put(m, PlanProp.Campfire, 0, x - 15.6f, z + 4); Put(m, PlanProp.Workbench, 0, x + 15.8f, z + 4.6f);
            Loot(m, ContainerKind.Junk, x - 9.4f, z + 10.6f, 0.8f); Loot(m, ContainerKind.Medical, x + 9.4f, z + 10.6f, 0.8f); Loot(m, ContainerKind.Weapons, x, z + 11, 0.6f);
            Foe(m, x, z - 5, x - 15.6f, z - 6, x + 15.6f, z - 1, x, z + 5); m.Labels.Add(new PlanLabel("인형들의 잔치", x, z - 12));
        }

        /// <summary>늪에 빠진 열차: 끊긴 둑에서 미끄러진 기관차와 화차가 물에 반쯤 잠겼다. 남쪽 널길로만 가운데에 닿는다. 52 × 26m.</summary>
        internal static void SunkenTrain(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 25, z - 12, x + 25, z + 12)); m.Rails.Add(new PlanRoad(x - 25, z + 1.5f, x - 5, z + 5.5f));
            Lake(m, x + 9, z - 0.6f, 30, 20, 7703, new[] { (x + 2.8f, z - 12.4f, x + 5.2f, z - 5.4f), (x + 1f, z - 5.4f, x + 9f, z - 2.4f) });
            Put(m, PlanProp.Boxcar, 90, x - 19, z + 3.5f, x - 8.4f, z + 3.5f); Put(m, PlanProp.Boxcar, 102, x + 3.2f, z + 1.8f); Put(m, PlanProp.Locomotive, 116, x + 14, z - 1.6f);
            Put(m, PlanProp.Barrier, 0, x - 14, z + 8); Put(m, PlanProp.StoneBlocks, 0, x - 21, z + 8.4f); Put(m, PlanProp.LogPile, 10, x - 9, z + 8.6f); Put(m, PlanProp.Tent, 20, x - 18, z - 6); Put(m, PlanProp.Campfire, 0, x - 14.4f, z - 5); Put(m, PlanProp.Workbench, 0, x - 10, z - 2); Put(m, PlanProp.CableReel, 0, x - 13, z - 1.4f);
            Put(m, PlanProp.Boxes, 0, x - 20.6f, z - 2, x - 7.6f, z - 7.6f); Put(m, PlanProp.PalletStack, 0, x - 22.6f, z - 3.6f); Put(m, PlanProp.Airboat, 60, x - 2.4f, z - 10.6f); Put(m, PlanProp.StoneLantern, 0, x + 1.8f, z - 12.6f, x + 6.4f, z - 12.6f); Put(m, PlanProp.DeadTree, 0, x + 20, z + 9.6f, x - 3, z + 11);
            m.Lamps.Add(new PlanPoint(x - 6, z - 4)); Loot(m, ContainerKind.Weapons, x + 8, z - 4.4f, 1f); Loot(m, ContainerKind.Junk, x - 13.8f, z + 0.2f, 0.8f); Loot(m, ContainerKind.Medical, x - 21, z - 8, 0.8f);
            Foe(m, x + 3.6f, z - 4, x - 12.4f, z - 8, x - 16, z - 1.6f, x + 9, z + 11.4f); m.Labels.Add(new PlanLabel("늪에 빠진 열차", x, z - 7));
        }

        /// <summary>숲의 신목: 금줄 두른 고목을 돌등이 두르고, 남쪽 돌길을 따라 인형을 바치러 온 이들의 자리가 있다. 32 × 32m.</summary>
        internal static void GuardianTree(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 14, z - 15, x + 14, z + 13)); m.Keep.Add(new PlanRoad(x - 9, z - 8, x + 9, z + 10)); m.Roads.Add(new PlanRoad(x - 1.5f, z - 15, x + 1.5f, z - 4, false));
            Put(m, PlanProp.GreatTree, 0, x, z + 1);
            for (int i = 0; i < 10; i++) { if (i == 7) continue; double a = Math.PI * i / 5 + 0.1; Put(m, i % 2 == 0 ? PlanProp.StoneLantern : PlanProp.Rock, i * 40, x + 9.6f * (float)Math.Cos(a), z + 1 + 9.6f * (float)Math.Sin(a)); }
            foreach (float s in new[] { -1f, 1f })
            {
                Put(m, PlanProp.StoneLantern, 0, x + s * 2.6f, z - 13.6f, x + s * 2.6f, z - 9.4f); Put(m, PlanProp.Bench, s > 0f ? 270 : 90, x + s * 4.4f, z - 11.4f); Put(m, PlanProp.Mannequin, 0, x + s * 1.8f, z - 4.4f, x + s * 3.4f, z - 3.6f);
                Put(m, PlanProp.BrokenWall, 90, x + s * 13.4f, z - 6, x + s * 13.4f, z + 6);
            }
            Put(m, PlanProp.DollPile, 20, x - 4.7f, z + 1.6f); Put(m, PlanProp.Boxes, 0, x + 5, z + 0.4f); Put(m, PlanProp.Tent, 30, x + 10.4f, z - 12); Put(m, PlanProp.Campfire, 0, x + 7.6f, z - 10); Put(m, PlanProp.Stall, 180, x - 9.6f, z - 11); Put(m, PlanProp.StoneBlocks, 80, x - 11, z + 11);
            Loot(m, ContainerKind.Safe, x, z + 5, 0.8f); Loot(m, ContainerKind.Medical, x - 12, z - 4, 0.8f); Loot(m, ContainerKind.Junk, x + 11.2f, z + 9.6f, 0.7f); Loot(m, ContainerKind.Junk, x - 7.2f, z - 9, 0.6f);
            Foe(m, x, z - 7, x - 6, z + 6, x + 4.4f, z + 5.6f, x + 8.6f, z - 7.4f); m.Labels.Add(new PlanLabel("숲의 신목", x, z - 3.4f));
        }

        /// <summary>
        /// 연회장 뒤 정원: 가운데 분수에서 만나는 십자 돌길이 정원을 넷으로 나눈다. 장미밭, 조각 뜰, 찻자리, 음악 정자. 118 × 82m, 북쪽 끝은 숲길.
        /// </summary>
        internal static void FormalGarden(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 46, z - 36, x + 46, z + 32)); m.Keep.Add(new PlanRoad(x - 45, z - 34, x + 45, z + 31));
            m.Roads.Add(new PlanRoad(x - 1.7f, z - 39, x + 1.7f, z + 40, false)); m.Roads.Add(new PlanRoad(x - 57, z - 1.7f, x + 60, z + 1.7f, false)); m.Roads.Add(new PlanRoad(x - 62, z - 42.4f, x + 65, z - 39, false));
            m.Paved.Add(new PlanRoad(x - 7, z - 7, x + 7, z + 7, false)); Put(m, PlanProp.Fountain, 0, x, z);
            foreach (float s in new[] { -1f, 1f })
                foreach (float t in new[] { -1f, 1f })
                {
                    Put(m, PlanProp.StoneLantern, 0, x + s * 6, z + t * 6); Put(m, PlanProp.Bench, t > 0f ? 0 : 180, x + s * 4, z + t * 7.8f);
                    // 네 뜰을 두른 생울타리: 가운데와 모퉁이는 트여 있다
                    for (int i = 0; i < 7; i++) if (i != 3) Put(m, PlanProp.Hedge, 0, x + s * (11.4f + i * 4.6f), z + t * 5, x + s * (11.4f + i * 4.6f), z + t * 29.6f);
                    for (int i = 0; i < 4; i++) if (i != 1) Put(m, PlanProp.Hedge, 90, x + s * 6.4f, z + t * (11.4f + i * 4.6f), x + s * 43.6f, z + t * (9 + i * 4.8f));
                }
            // 북서: 장미밭
            for (int i = 0; i < 5; i++) for (int k = 0; k < 3; k++) if (i != 2 || k != 1) Put(m, PlanProp.GardenBed, 90, x - 36 + i * 5.4f, z + 11.4f + k * 6);
            Put(m, PlanProp.Statue, 0, x - 25.2f, z + 17.4f); Put(m, PlanProp.Beehive, 0, x - 40, z + 26, x - 38, z + 26.4f); Loot(m, ContainerKind.Medical, x - 11, z + 26, 0.8f);
            // 북동: 조각 뜰
            foreach (var (dx, dz) in new[] { (14f, 12f), (25f, 10f), (36f, 12f), (14f, 23f), (36f, 23f) }) Put(m, PlanProp.Statue, 0, x + dx, z + dz);
            Put(m, PlanProp.Obelisk, 0, x + 25, z + 18.4f); Put(m, PlanProp.Bench, 90, x + 19.4f, z + 18.4f, x + 30.6f, z + 18.4f); Loot(m, ContainerKind.Weapons, x + 25, z + 25.6f, 0.9f);
            // 남서: 찻자리
            for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) { float tx = x - 35 + i * 6.6f, tz = z - 11 - k * 6; if ((i + k * 2) % 5 == 3) { Put(m, PlanProp.Planter, 0, tx, tz); continue; } Put(m, PlanProp.Table, 0, tx, tz); Put(m, PlanProp.Bench, 0, tx, tz + 1.3f); if ((i + k) % 3 == 0) Put(m, PlanProp.Mannequin, 0, tx, tz - 1.2f); }
            Put(m, PlanProp.Stall, 0, x - 18, z - 26.4f, x - 30, z - 26.4f); Loot(m, ContainerKind.Junk, x - 24, z - 26.6f, 0.8f);
            // 남동: 음악 정자
            Bandstand(m, x + 25, z - 13.4f); Put(m, PlanProp.Piano, 180, x + 36, z - 12); Put(m, PlanProp.Planter, 0, x + 14, z - 11, x + 36, z - 22, x + 14, z - 23);
            Foe(m, x - 25.2f, z + 21, x + 21, z + 14, x - 21, z - 14, x + 17, z - 17, x, z + 12, x - 14, z); m.Labels.Add(new PlanLabel("연회장 뒤 정원", x, z + 9));
        }

        /// <summary>떨어진 열기구: 쓰러진 나무 사이의 풍선과 둘레에 흩어진 짐. 32 × 26m.</summary>
        internal static void BalloonCrash(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 14, z - 10, x + 14, z + 10)); m.Keep.Add(new PlanRoad(x - 9, z - 6, x + 9, z + 6));
            Put(m, PlanProp.FallenBalloon, 12, x, z); Put(m, PlanProp.FallenTree, 75, x - 9.6f, z + 1); Put(m, PlanProp.FallenTree, 100, x - 12, z - 3); Put(m, PlanProp.FallenTree, 20, x + 4, z + 8);
            Put(m, PlanProp.Boxes, 20, x + 8.4f, z + 2, x + 7, z - 5.4f, x + 10, z - 1.4f); Put(m, PlanProp.Tent, 200, x + 11.6f, z + 6); Put(m, PlanProp.Campfire, 0, x + 8, z + 5.6f); Put(m, PlanProp.Bed, 60, x - 4, z - 6.4f); Put(m, PlanProp.CableReel, 0, x + 2.6f, z - 6.2f); Put(m, PlanProp.StoneLantern, 0, x + 12, z + 1);
            Loot(m, ContainerKind.Weapons, x + 7.4f, z - 3, 0.9f); Loot(m, ContainerKind.Medical, x - 6.4f, z - 6, 0.8f); Loot(m, ContainerKind.Junk, x - 5, z + 6.4f, 0.8f); Foe(m, x + 6.4f, z + 3.6f, x + 1, z - 5, x - 8, z + 6, x + 11.4f, z - 5);
            m.Labels.Add(new PlanLabel("떨어진 열기구", x, z - 7.4f));
        }

        /// <summary>숲지기 마을: 기둥 위의 움막 다섯이 모닥불을 둘러싸고, 양끝에 망루가 선다. 40 × 34m.</summary>
        internal static void RangerHuts(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 16, z - 14, x + 16, z + 14)); m.Roads.Add(new PlanRoad(x - 6, z - 6, x + 6, z + 5, false, true));
            foreach (var (dx, dz, a) in new[] { (-11f, 7f, 0f), (0f, 10.4f, 0f), (11f, 7f, 0f), (-12f, -5f, 90f), (12f, -5f, 270f) }) Put(m, PlanProp.StiltHut, a, x + dx, z + dz);
            Put(m, PlanProp.WatchTower, 0, x - 16.4f, z + 13, x + 16.4f, z - 13); Put(m, PlanProp.Campfire, 0, x, z); Put(m, PlanProp.Bench, 0, x, z + 2.6f); Put(m, PlanProp.Bench, 90, x - 2.8f, z, x + 2.8f, z); Put(m, PlanProp.LogPile, 0, x - 4, z - 9, x + 1, z - 9.4f);
            Put(m, PlanProp.Workbench, 0, x + 6.4f, z - 9); Put(m, PlanProp.FishRack, 90, x - 7.4f, z - 1); Put(m, PlanProp.ClothesLine, 0, x + 6, z + 5.8f); Put(m, PlanProp.StoneLantern, 0, x - 5.4f, z + 5.6f, x + 7.4f, z - 1.4f); Put(m, PlanProp.PicketFence, 0, x - 9, z - 13, x + 6, z - 13, x + 10.2f, z - 13);
            Loot(m, ContainerKind.Weapons, x - 5.4f, z + 9.4f, 0.9f); Loot(m, ContainerKind.Medical, x + 5.4f, z + 9.6f, 0.8f); Loot(m, ContainerKind.Junk, x - 12, z + 1, 0.8f); Loot(m, ContainerKind.Junk, x + 12, z + 1, 0.7f); Foe(m, x + 1, z - 3, x - 6, z - 6, x + 8.6f, z + 2, x, z + 6);
            m.Labels.Add(new PlanLabel("숲지기 마을", x, z - 11));
        }

        /// <summary>원형 극장: 돌기둥이 늘어선 무대를 관람석이 부채꼴로 둘러싼다. 무대는 북쪽. 44 × 36m.</summary>
        internal static void RoundTheater(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 21, z - 17, x + 21, z + 17)); m.Keep.Add(new PlanRoad(x - 20, z - 16, x + 20, z + 16)); m.Paved.Add(new PlanRoad(x - 12, z + 4, x + 12, z + 14, false));
            Mark(m, MarkLook.Carpet, x - 7, z + 5.4f, x + 7, z + 11); Outline(m, MarkLook.Yellow, x - 7, z + 5.4f, x + 7, z + 11, 0.12f);
            for (int i = 0; i < 6; i++) if (i != 4) Put(m, PlanProp.Pillar, 0, x - 11 + i * 4.4f, z + 13); Put(m, PlanProp.BrokenWall, 0, x - 15.6f, z + 12.4f, x + 15.6f, z + 12.4f);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 5; i++)
                {
                    if (row == 1 && i == 1) continue;   // 무너져 트인 자리
                    double a = Math.PI * (1.5 + (i - 2) * 0.21); float r = 14.6f + row * 5.4f - (row == 0 ? 2.2f : 0f);
                    float px = x + r * 1.05f * (float)Math.Cos(a), pz = z + 5 + r * (float)Math.Sin(a);
                    if (row == 0 && (i == 0 || i == 4)) continue;
                    Put(m, PlanProp.Bleachers, 180f - (i - 2) * 12f * (float)1.8, px, pz);
                }
            Put(m, PlanProp.Mannequin, 180, x - 3, z + 8, x + 2, z + 9, x + 4.4f, z + 7); Put(m, PlanProp.Piano, 180, x - 5.4f, z + 9.8f); Put(m, PlanProp.StoneLantern, 0, x - 8.4f, z + 4, x + 8.4f, z + 4, x - 13, z - 2, x + 13, z - 2, x - 4.4f, z + 11.8f, x + 4.4f, z + 11.8f);
            Loot(m, ContainerKind.Weapons, x + 6, z + 13, 0.9f); Loot(m, ContainerKind.Medical, x - 9.8f, z + 7, 0.8f); Loot(m, ContainerKind.Junk, x + 17, z + 8, 0.7f); Foe(m, x, z + 4, x - 14, z + 6, x + 11, z + 8, x, z - 4.4f);
            m.Labels.Add(new PlanLabel("원형 극장", x, z + 1));
        }

        /// <summary>활터: 짚단 과녁 다섯과 허리 높이 사대. 과녁은 북쪽. 34 × 30m.</summary>
        internal static void ArcheryRange(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 16, z - 13, x + 16, z + 14)); m.Keep.Add(new PlanRoad(x - 14, z - 8, x + 14, z + 11));
            for (int i = 0; i < 5; i++) { float dx = -11 + i * 5.5f, dz = i % 2 == 0 ? 10 : 4; Put(m, PlanProp.HayBale, 0, x + dx, z + dz); Put(m, PlanProp.Mannequin, 180, x + dx, z + dz - 1.3f); Mark(m, MarkLook.White, x + dx - 0.06f, z - 6, x + dx + 0.06f, z + dz - 2); }
            for (int i = 0; i < 4; i++) Put(m, PlanProp.PicketFence, 0, x - 9.6f + i * 6.4f, z - 7);
            Put(m, PlanProp.HayBale, 0, x - 5.6f, z + 12.8f, x - 3.8f, z + 12.8f, x + 3.6f, z + 12.8f, x + 5.4f, z + 12.8f); Put(m, PlanProp.Bench, 180, x - 6, z - 10.4f, x + 1, z - 10.4f); Put(m, PlanProp.Shed, 0, x + 10, z - 10.6f); Put(m, PlanProp.Workbench, 0, x - 11.4f, z - 10.6f); Put(m, PlanProp.StoneLantern, 0, x - 14, z - 8, x + 14, z - 8);
            Loot(m, ContainerKind.Weapons, x - 14, z - 10.6f, 1f); Loot(m, ContainerKind.Junk, x + 13, z + 12, 0.7f); Loot(m, ContainerKind.Medical, x + 5.4f, z - 10.6f, 0.7f); Foe(m, x - 3, z - 9, x + 8, z - 4, x - 8, z + 7, x + 13, z + 3);
            m.Labels.Add(new PlanLabel("활터", x, z - 5));
        }

        /// <summary>폐차장: 비뚤게 쌓아 둔 차 사이로 골목이 갈라지고, 북쪽에 누름틀과 사무실 헛간이 있다. 36 × 32m.</summary>
        internal static void CarGraveyard(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 17, z - 15, x + 17, z + 15)); m.Roads.Add(new PlanRoad(x - 16, z - 14, x + 16, z + 8, false, true));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6; i++)
                {
                    int roll = (row * 7 + i * 5) % 11; float cx = x - 13 + i * 4.6f + (i > 2 ? 2f : 0f), cz = z - 10.4f + row * 6.6f;
                    if (roll == 4 || roll == 9) { Put(m, roll == 4 ? PlanProp.GravelHeap : PlanProp.PalletStack, 0, cx, cz); continue; }
                    Put(m, roll == 2 ? PlanProp.Ambulance : PlanProp.Car, new[] { -27, 14, -8, 24, 0, -18, 30, -4, 11, 0, -22 }[roll] + (roll % 2) * 180 + 360, cx, cz);
                }
            Put(m, PlanProp.Press, 0, x - 5, z + 10.6f); Put(m, PlanProp.Excavator, 60, x + 4, z + 10.4f); Put(m, PlanProp.Shed, 0, x + 12.4f, z + 12); Put(m, PlanProp.CableReel, 0, x + 9, z + 12); Put(m, PlanProp.Tank, 0, x - 14.6f, z + 9); Put(m, PlanProp.Bus, 88, x + 1, z + 14.2f);
            foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 5; i++) if (i != 3) Put(m, PlanProp.WireFence, 90, x + s * 17.6f, z - 13 + i * 4.1f); m.Lamps.Add(new PlanPoint(x + s * 16.6f, z + 9.4f)); }
            Loot(m, ContainerKind.Weapons, x + 15, z + 11.4f, 0.9f); Loot(m, ContainerKind.Junk, x - 1.4f, z + 11.4f, 0.9f); Loot(m, ContainerKind.Medical, x + 0.9f, z - 7, 0.7f); Foe(m, x + 16, z + 3, x + 8, z + 8, x - 10, z + 7, x + 16, z - 7);
            m.Labels.Add(new PlanLabel("폐차장", x, z + 6.6f));
        }

        /// <summary>항공 기념 마당: 받침 위의 옛 비행기들과 기념탑, 깃대 줄. 40 × 34m.</summary>
        internal static void PlaneMemorial(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 19, z - 16, x + 19, z + 16)); m.Roads.Add(new PlanRoad(x - 2, z - 16, x + 2, z + 14, false)); m.Roads.Add(new PlanRoad(x - 18, z - 1.8f, x + 18, z + 1.8f, false)); m.Paved.Add(new PlanRoad(x - 5, z - 5, x + 5, z + 5, false));
            Put(m, PlanProp.Obelisk, 0, x, z); Put(m, PlanProp.SmallPlane, 35, x - 11, z + 8.6f); Put(m, PlanProp.SmallPlane, 325, x + 11, z + 8.6f); Put(m, PlanProp.Helicopter, 145, x - 11, z - 8.6f); Put(m, PlanProp.PlaneTail, 215, x + 11, z - 8.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float t in new[] { -1f, 1f }) { Put(m, PlanProp.StoneLantern, 0, x + s * 4.4f, z + t * 4.4f); Put(m, PlanProp.Bench, t > 0f ? 0 : 180, x + s * 9, z + t * 3); Put(m, PlanProp.Hedge, 0, x + s * 7, z + t * 15, x + s * 14, z + t * 15); }
                Put(m, PlanProp.Flagpole, 0, x + s * 3, z + 13, x + s * 5, z + 13); Put(m, PlanProp.SnowPile, 0, x + s * 16.4f, z + 4.4f);
            }
            Loot(m, ContainerKind.Weapons, x - 16, z - 12, 0.9f); Loot(m, ContainerKind.Medical, x + 16.4f, z - 5, 0.8f); Loot(m, ContainerKind.Junk, x + 16, z + 12, 0.7f); Foe(m, x + 3.6f, z, x - 5, z + 8, x + 6, z - 12, x - 14, z);
            m.Labels.Add(new PlanLabel("항공 기념 마당", x, z - 6.6f));
        }

        /// <summary>연못 정자: 못 한가운데의 정자로 널길 하나가 이어진다. 36 × 30m, 들머리는 남쪽.</summary>
        internal static void PondPavilion(MapPlan m, float x, float z, int seed)
        {
            m.NoTrees.Add(new PlanRoad(x - 17, z - 14, x + 17, z + 13)); Lake(m, x, z + 1, 30, 22, seed, new[] { (x - 1.2f, z - 13f, x + 1.2f, z - 5f), (x - 4.4f, z - 5f, x + 4.4f, z + 5.4f) });
            Put(m, PlanProp.Gazebo, 0, x, z + 1.4f); for (int i = 0; i < 6; i++) { double a = Math.PI * (i / 3.0 + 1 / 6.0); Put(m, PlanProp.CanopyPost, 0, x + 3.1f * (float)Math.Cos(a), z + 1.4f + 3.1f * (float)Math.Sin(a)); }
            Put(m, PlanProp.Table, 0, x, z + 2.4f); Put(m, PlanProp.StoneLantern, 0, x - 2.4f, z - 12.4f, x + 2.4f, z - 12.4f, x - 3.9f, z - 4.5f, x + 3.9f, z - 4.5f); Put(m, PlanProp.Boat, 60, x - 10, z + 1); Put(m, PlanProp.DeadTree, 0, x + 10, z + 4, x + 8, z - 5); Put(m, PlanProp.Bench, 0, x - 6, z - 13, x + 6, z - 13);
            Loot(m, ContainerKind.Medical, x + 1.8f, z + 3.8f, 0.9f); Loot(m, ContainerKind.Weapons, x - 15.6f, z - 11, 0.7f); Foe(m, x, z, x + 5, z - 11, x - 10, z - 12); m.Labels.Add(new PlanLabel("연못 정자", x, z - 5));
        }

        /// <summary>허수아비 밭: 이랑 사이에 허수아비가 빽빽이 서서, 누가 사람인지 헷갈린다. 38 × 28m.</summary>
        internal static void ScarecrowField(MapPlan m, float x, float z)
        {
            m.NoTrees.Add(new PlanRoad(x - 18, z - 13, x + 18, z + 13)); m.Roads.Add(new PlanRoad(x - 16, z - 9, x + 16, z + 9, false, true));
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 6; i++)
                {
                    float cx = x - 13.4f + i * 5.3f, cz = z - 7 + row * 4.6f;
                    if ((row * 3 + i) % 7 != 5) Put(m, PlanProp.GardenBed, 0, cx, cz);
                    if ((row * 5 + i * 3) % 4 != 1) Put(m, PlanProp.Scarecrow, (row * 40 + i * 70) % 360, cx + 0.8f, cz + 1.7f);
                }
            for (int i = 0; i < 8; i++) { if (i != 3) Put(m, PlanProp.PicketFence, 0, x - 14.7f + i * 4.2f, z + 12); if (i != 5) Put(m, PlanProp.PicketFence, 0, x - 14.7f + i * 4.2f, z - 11.4f); }
            Put(m, PlanProp.Shed, 90, x - 17.6f, z + 7); Put(m, PlanProp.Well, 0, x + 17.6f, z - 7); Put(m, PlanProp.HayBale, 0, x + 17.4f, z + 5, x + 17.6f, z + 7); Put(m, PlanProp.StoneLantern, 0, x - 1.6f, z + 13, x - 17, z - 9);
            Loot(m, ContainerKind.Weapons, x - 17.4f, z + 4, 0.8f); Loot(m, ContainerKind.Medical, x + 17.4f, z + 9.4f, 0.8f); Loot(m, ContainerKind.Junk, x + 2, z + 10.6f, 0.7f); Foe(m, x - 10.6f, z + 0.4f, x + 5.2f, z - 9.4f, x + 17.4f, z);
            m.Labels.Add(new PlanLabel("허수아비 밭", x, z - 12.6f));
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
