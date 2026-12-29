using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.BuildingKit;
using static Dollcov.Data.SceneKit;

namespace Dollcov.Data
{
    /// <summary>외딴 곳의 새 장소: 동네 시설(<see cref="TownKit"/>)과 달리 저마다 한 번씩만 나오는 이야기 자리.</summary>
    static class SiteKit
    {
        static void Clear(MapPlan m, float x, float z, float w, float d)
        {
            var r = new PlanRoad(x - w * 0.5f, z - d * 0.5f, x + w * 0.5f, z + d * 0.5f);
            m.NoTrees.Add(r); m.Keep.Add(r);
        }

        /// <summary>
        /// 버려진 영화 촬영장: 숲 한가운데에 판자로 세운 가짜 거리. 북쪽은 간판 벽이 이어지고 남쪽은 촬영하던 쪽이라 트여 있다. 48 × 36m.
        /// </summary>
        internal static void FilmSet(MapPlan m, float x, float z)
        {
            Clear(m, x, z, 48, 36);
            m.Roads.Add(new PlanRoad(x - 21, z - 3, x + 21, z + 8.6f, false));
            for (int i = 0; i < 12; i++) Mark(m, MarkLook.White, x - 19.5f + i * 3.4f, z + 1.2f, x - 17.7f + i * 3.4f, z + 1.4f);
            // 가짜 건물의 앞면: 간판 벽과 그 사이의 틈. 뒤에는 버팀목과 분장 옷
            for (int i = 0; i < 6; i++) if (i != 3) Put(m, PlanProp.Billboard, 180, x - 17 + i * 6.6f, z + 9.6f);
            Put(m, PlanProp.Billboard, 90, x - 22, z + 3.6f); Put(m, PlanProp.Billboard, 270, x + 22, z + 3.6f);
            Put(m, PlanProp.PalletStack, 0, x - 14, z + 12.4f, x + 9.4f, z + 12.6f); Put(m, PlanProp.LogPile, 0, x - 7.4f, z + 12.6f); Put(m, PlanProp.Workbench, 0, x + 15.6f, z + 12.6f); Put(m, PlanProp.Boxes, 12, x + 5, z + 13);
            // 거리에 늘어놓은 소품과 멈춰 선 배우들
            Put(m, PlanProp.Car, 86, x - 9, z + 3.4f); Put(m, PlanProp.PhoneBooth, 0, x - 16.4f, z + 7); Put(m, PlanProp.Mailbox, 0, x - 4.6f, z + 7); Put(m, PlanProp.BusStop, 180, x + 9.4f, z + 6.6f); Put(m, PlanProp.Hydrant, 0, x + 15.4f, z + 6.8f); Put(m, PlanProp.TrafficLight, 0, x + 18.8f, z - 1.6f);
            Put(m, PlanProp.Mannequin, 180, x + 0.4f, z + 5.6f, x + 1.7f, z + 5, x + 5.6f, z + 3.4f); Put(m, PlanProp.Mannequin, 90, x - 13.6f, z + 1, x + 12.6f, z + 0.4f);
            // 촬영하던 쪽: 바닥에 깐 줄 위의 수레, 감독 자리, 조명
            foreach (float dz in new[] { -6.2f, -7.4f }) Mark(m, MarkLook.Dark, x - 14, z + dz - 0.08f, x + 12, z + dz + 0.08f);
            Put(m, PlanProp.MineCart, 90, x - 2, z - 6.8f); Put(m, PlanProp.Bench, 0, x + 3.6f, z - 10); Put(m, PlanProp.Table, 0, x + 6.6f, z - 10); Put(m, PlanProp.Television, 180, x + 0.2f, z - 10.2f);
            Put(m, PlanProp.StoneLantern, 0, x - 15.6f, z - 5, x + 14.4f, z - 5); m.Lamps.Add(new PlanPoint(x - 8.4f, z - 9)); m.Lamps.Add(new PlanPoint(x + 10.4f, z - 8.6f));
            // 분장 천막과 짐차
            Put(m, PlanProp.Tent, 0, x - 18.6f, z - 13, x - 14.6f, z - 13); Put(m, PlanProp.Wardrobe, 90, x - 11.6f, z - 13.4f); Put(m, PlanProp.Screen, 90, x - 10, z - 13.4f); Put(m, PlanProp.Mannequin, 40, x - 20.6f, z - 9, x - 19.2f, z - 8.4f);
            Put(m, PlanProp.Truck, 96, x + 16.4f, z - 13); Put(m, PlanProp.Generator, 0, x + 9.6f, z - 13.6f); Put(m, PlanProp.CableReel, 0, x + 6.8f, z - 13.6f);
            Loot(m, ContainerKind.Junk, x - 12, z - 10.6f, 0.9f); Loot(m, ContainerKind.Weapons, x + 2.4f, z + 12.4f, 0.8f); Loot(m, ContainerKind.Medical, x + 19.4f, z - 9, 0.7f);
            Foe(m, x + 2.6f, z + 0.6f, x - 17, z + 3.6f, x + 11, z - 5, x - 6, z - 10); m.Labels.Add(new PlanLabel("영화 촬영장", x - 3, z - 12.6f));
        }

        /// <summary>산악 승강장: 산을 오르내리던 줄이 멈춘 자리. 지붕 덮인 승강대에 객차가 매달린 채 서 있다. 52 × 36m.</summary>
        internal static void CableStation(MapPlan m, float x, float z)
        {
            Clear(m, x, z, 52, 36);
            m.Roads.Add(new PlanRoad(x - 12, z - 8, x + 12, z + 8, false));
            foreach (float dx in new[] { -5.6f, 5.6f })
            {
                Put(m, PlanProp.FuelCanopy, 0, x + dx, z + 2.6f);
                foreach (float px in new[] { -4.6f, 4.6f }) Put(m, PlanProp.CanopyPost, 0, x + dx + px, z - 0.4f, x + dx + px, z + 5.6f);
            }
            Mark(m, MarkLook.Yellow, x - 11.4f, z - 1.6f, x + 11.4f, z - 1.4f); Mark(m, MarkLook.Dark, x - 11, z + 1.4f, x + 11, z + 3.8f);
            // 멈춘 객차와 기둥 줄
            Put(m, PlanProp.Shed, 0, x - 6.6f, z + 2.6f, x + 3.4f, z + 2.6f); Put(m, PlanProp.Shed, 14, x + 17.6f, z + 3.4f); Put(m, PlanProp.LiftPylon, 90, x - 21, z + 2.6f, x - 14.4f, z + 2.6f, x + 14, z + 2.6f, x + 22.4f, z + 2.6f);
            Put(m, PlanProp.Machine, 0, x + 8, z + 2.4f); Put(m, PlanProp.PowerBox, 0, x - 1.6f, z + 6.8f); Put(m, PlanProp.CableReel, 0, x + 1.4f, z + 7, x + 9.8f, z + 7); Put(m, PlanProp.Workbench, 0, x + 5.4f, z + 7);
            // 줄 서던 자리
            for (int i = 0; i < 3; i++) Put(m, PlanProp.Barrier, 0, x - 8 + i * 3.4f, z - 3.6f);
            Put(m, PlanProp.Bench, 180, x + 5, z - 6.8f, x + 8.6f, z - 6.8f); Put(m, PlanProp.Vending, 180, x - 10.6f, z - 6.8f); Put(m, PlanProp.PhoneBooth, 0, x - 8.6f, z - 7);
            Rooms(m, "승강장 매표소", PlanLook.Cabin, x - 14, z + 18, 0, "TLO", "SKB", rich: 1.1f);
            Put(m, PlanProp.PicnicTable, 0, x + 10, z - 12, x + 14.6f, z - 11); Put(m, PlanProp.Billboard, 200, x - 17, z - 11); Put(m, PlanProp.StoneLantern, 0, x - 12.6f, z - 9.6f, x + 12.8f, z - 8.8f); Put(m, PlanProp.Rock, 15, x + 21, z - 10, x - 22.6f, z - 5);
            m.Lamps.Add(new PlanPoint(x - 3, z - 10)); m.Lamps.Add(new PlanPoint(x + 14.6f, z + 7));
            Loot(m, ContainerKind.Weapons, x + 11, z + 5.4f, 0.8f); Loot(m, ContainerKind.Junk, x + 17.4f, z - 13, 0.7f); Loot(m, ContainerKind.Medical, x - 11, z + 5.2f, 0.7f);
            Foe(m, x, z - 5.4f, x + 17, z - 3, x - 17.4f, z - 3, x - 1.6f, z + 2.6f); m.Labels.Add(new PlanLabel("산악 승강장", x + 6, z + 13));
        }

        /// <summary>숲에 떨어진 수송기: 나무를 쓸고 간 긴 흙자국 끝에 몸통이 눕고, 떨군 보급 상자가 흩어져 있다. 46 × 30m.</summary>
        internal static void CargoCrash(MapPlan m, float x, float z)
        {
            Clear(m, x, z, 46, 30);
            m.Roads.Add(new PlanRoad(x - 21, z - 4, x + 14, z + 3, false, true)); m.Roads.Add(new PlanRoad(x - 6, z - 7, x + 11, z - 4, false, true));
            Put(m, PlanProp.PlaneWreck, 84, x + 5, z - 1); Put(m, PlanProp.PlaneTail, 70, x - 14, z + 2); Put(m, PlanProp.PlaneWreck, 30, x + 16.4f, z + 7);
            Put(m, PlanProp.FallenTree, 80, x - 17, z - 8, x - 6, z + 8); Put(m, PlanProp.FallenTree, 20, x + 2, z + 10.6f, x + 17, z - 9);
            Put(m, PlanProp.Container, 64, x - 6, z - 10.4f); Put(m, PlanProp.PalletStack, 25, x - 1, z - 8.4f); Put(m, PlanProp.Boxes, 40, x + 1.6f, z - 9.6f, x - 10, z - 4.6f, x + 6, z + 5.4f); Put(m, PlanProp.Boxes, 10, x - 6.4f, z - 1);
            Put(m, PlanProp.Tent, 160, x - 1, z + 8.4f); Put(m, PlanProp.Campfire, 0, x + 6.4f, z + 9.4f); Put(m, PlanProp.StoneLantern, 0, x - 10.6f, z + 7, x + 11.6f, z - 8);
            Loot(m, ContainerKind.Weapons, x - 2.6f, z - 11, 1f); Loot(m, ContainerKind.Weapons, x + 10.4f, z + 5, 0.8f); Loot(m, ContainerKind.Medical, x + 1.8f, z + 7.6f, 0.8f); Loot(m, ContainerKind.Junk, x - 18.6f, z - 1, 0.7f);
            Foe(m, x - 3.4f, z + 3, x + 11, z + 9.6f, x - 13, z - 6.6f, x + 12.6f, z - 3); m.Labels.Add(new PlanLabel("추락한 수송기", x - 1, z + 12.4f));
        }

        /// <summary>숯 굽는 마을: 흙가마 넷과 쌓아 둔 통나무. 밤이면 가마터의 불빛이 보인다. 40 × 32m.</summary>
        internal static void CharcoalVillage(MapPlan m, float x, float z)
        {
            Clear(m, x, z, 40, 32);
            m.Roads.Add(new PlanRoad(x - 14, z - 8, x + 14, z + 6, false, true));
            for (int i = 0; i < 4; i++)
            {
                float kx = x - 11.4f + i * 7.6f;
                Put(m, PlanProp.Kiln, 180, kx, z + 8); Put(m, PlanProp.LogPile, 90, kx + 3.2f, z + 9);
                if (i % 2 == 0) Put(m, PlanProp.Campfire, 0, kx, z + 4); else Put(m, PlanProp.Boxes, i * 9, kx - 0.4f, z + 4.2f);
            }
            Put(m, PlanProp.LogPile, 0, x - 10, z - 1.4f, x - 5.4f, z - 1.4f, x - 10, z - 3.8f); Put(m, PlanProp.LogPile, 0, x + 8.6f, z - 0.4f, x + 8.6f, z - 2.8f);
            Put(m, PlanProp.Shed, 0, x - 15.6f, z - 11, x + 15.4f, z - 10.6f); Put(m, PlanProp.Tent, 14, x - 8, z - 11.6f); Put(m, PlanProp.Tractor, 70, x + 2, z - 10.4f); Put(m, PlanProp.MineCart, 60, x + 1.4f, z - 3.4f); Put(m, PlanProp.Workbench, 0, x + 9, z - 11.4f);
            Put(m, PlanProp.Bench, 0, x - 3.4f, z - 6.8f); Put(m, PlanProp.Well, 0, x + 16.6f, z + 1.6f); Put(m, PlanProp.StoneLantern, 0, x - 15.6f, z + 3.4f, x + 14.6f, z - 5.6f);
            Loot(m, ContainerKind.Junk, x - 12, z - 11.4f, 0.8f); Loot(m, ContainerKind.Weapons, x + 12.4f, z - 11.8f, 0.8f); Loot(m, ContainerKind.Medical, x + 17, z + 6, 0.6f);
            Foe(m, x, z + 1, x - 13.4f, z - 6.6f, x + 12.4f, z - 6.4f); m.Labels.Add(new PlanLabel("숯 굽는 마을", x, z - 13.4f));
        }

        /// <summary>선돌 마당: 둥글게 둘러선 큰 돌과 가운데 돌기둥. 돌 사이로 안팎을 드나들며 싸우게 된다. 지름 34m.</summary>
        internal static void StandingStones(MapPlan m, float x, float z)
        {
            Clear(m, x, z, 36, 36);
            Mark(m, MarkLook.Sand, x - 7, z - 7, x + 7, z + 7); Put(m, PlanProp.Obelisk, 0, x, z);
            for (int i = 0; i < 12; i++)
            {
                if (i == 9) continue;   // 남쪽은 들머리
                double a = i * System.Math.PI / 6; float c = (float)System.Math.Cos(a), s = (float)System.Math.Sin(a);
                Put(m, PlanProp.StoneBlocks, (90f - i * 30f + 720f) % 360f, x + c * 13.4f, z + s * 13.4f);
                if (i % 3 == 1) Put(m, PlanProp.StoneLantern, 0, x + c * 7.6f, z + s * 7.6f);
                if (i % 4 == 0) Put(m, PlanProp.Mannequin, (270f - i * 30f + 720f) % 360f, x + c * 5, z + s * 5);
            }
            Put(m, PlanProp.StoneLantern, 0, x - 2.6f, z - 14.4f, x + 2.6f, z - 14.4f); Put(m, PlanProp.Rock, 30, x - 8, z + 2.4f);
            Loot(m, ContainerKind.Weapons, x, z + 4, 0.9f); Loot(m, ContainerKind.Medical, x + 9.4f, z - 2.6f, 0.7f);
            Foe(m, x - 3.4f, z - 5, x + 5, z + 6.6f); m.Labels.Add(new PlanLabel("선돌 마당", x, z - 11));
        }

        /// <summary>떠내려온 마을: 큰물에 실려 온 짐칸 집들이 비뚤게 얹혀 있고, 살아남은 이들이 그 사이에 살림을 차렸다. 42 × 34m.</summary>
        internal static void DriftedHomes(MapPlan m, float x, float z)
        {
            Clear(m, x, z, 42, 34);
            m.Roads.Add(new PlanRoad(x - 9, z - 7, x + 9, z + 6, false, true));
            foreach (var (dx, dz, a) in new[] { (-14f, 8f, 70f), (-4f, 12f, 96f), (9f, 11f, 62f), (15.4f, 1f, 8f), (12f, -11f, 118f), (-13.6f, -9f, 40f) }) Put(m, PlanProp.Container, a, x + dx, z + dz);
            Put(m, PlanProp.Boat, 25, x - 16, z - 0.6f); Put(m, PlanProp.Truck, 100, x - 0.6f, z - 12.4f); Put(m, PlanProp.StiltHut, 0, x + 2.4f, z + 3.4f);
            Put(m, PlanProp.ClothesLine, 0, x - 6.6f, z + 6.6f, x - 6.6f, z + 4.4f); Put(m, PlanProp.Campfire, 0, x - 4, z - 2); Put(m, PlanProp.Sofa, 90, x - 7.4f, z - 2); Put(m, PlanProp.Bench, 0, x - 4, z - 4.6f); Put(m, PlanProp.Television, 270, x + 0.4f, z - 3.4f);
            Put(m, PlanProp.Table, 0, x + 6.6f, z - 3.4f); Put(m, PlanProp.Boxes, 22, x + 8.8f, z - 4.4f, x - 9.8f, z - 12); Put(m, PlanProp.FishRack, 0, x + 6, z - 7.6f); Put(m, PlanProp.StoneLantern, 0, x + 9.4f, z + 5, x - 9.6f, z + 1.6f);
            Loot(m, ContainerKind.Medical, x - 9.4f, z + 11.4f, 0.8f); Loot(m, ContainerKind.Weapons, x + 16, z + 6.4f, 0.8f); Loot(m, ContainerKind.Junk, x + 6.4f, z - 13.4f, 0.8f);
            Foe(m, x - 0.6f, z - 7.4f, x + 9, z + 1.6f, x - 11.6f, z - 3.4f); m.Labels.Add(new PlanLabel("떠내려온 마을", x - 2, z - 15.4f));
        }

        /// <summary>제빙 작업장: 날개의 얼음을 녹이던 자리. 비행기 하나를 물통과 짐차가 둘러싸고 있어 트인 주기장에서 몸을 숨길 만하다. 34 × 30m.</summary>
        internal static void DeicingBay(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 17, z - 15, x + 17, z + 15));
            Outline(m, MarkLook.Yellow, x - 9, z - 7, x + 9, z + 7, 0.3f); Mark(m, MarkLook.White, x - 0.15f, z - 12, x + 0.15f, z - 7);
            Put(m, PlanProp.SmallPlane, 12, x, z); Put(m, PlanProp.BoardingStairs, 250, x - 4, z - 4); Put(m, PlanProp.BoardingStairs, 110, x + 4.4f, z + 3.6f);
            Put(m, PlanProp.Tank, 0, x - 13, z + 8, x - 13, z + 4.4f); Put(m, PlanProp.Generator, 0, x - 12.6f, z + 0.6f); Put(m, PlanProp.PowerBox, 0, x - 12.6f, z - 2.4f); Put(m, PlanProp.CableReel, 0, x - 9.6f, z + 9.4f);
            Put(m, PlanProp.FireTruck, 160, x + 13, z + 5); Put(m, PlanProp.Truck, 14, x + 12.6f, z - 7); Put(m, PlanProp.LuggageCart, 80, x + 2, z + 10.8f); Put(m, PlanProp.SnowPile, 20, x - 4.4f, z + 11, x + 6.6f, z - 10.6f); Put(m, PlanProp.SnowPile, 80, x - 8, z - 10.8f);
            Put(m, PlanProp.Workbench, 0, x - 12.8f, z - 9.4f); Put(m, PlanProp.PalletStack, 0, x - 12.8f, z - 6.4f); m.Lamps.Add(new PlanPoint(x - 15.4f, z + 11)); m.Lamps.Add(new PlanPoint(x + 15.6f, z - 1));
            Loot(m, ContainerKind.Junk, x - 10.4f, z - 11.6f, 0.8f); Loot(m, ContainerKind.Weapons, x + 8.4f, z + 9.6f, 0.7f); Foe(m, x - 6.4f, z + 3, x + 6.8f, z - 4.6f); m.Labels.Add(new PlanLabel("제빙 작업장", x, z - 12.6f));
        }

        /// <summary>오염 제거소: 연구소를 드나들던 이들이 씻고 옷을 갈아입던 천막 줄. 남쪽 들머리에서 북쪽으로 칸칸이 지난다. 30 × 36m.</summary>
        internal static void DeconPost(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 15, z - 18, x + 15, z + 18));
            foreach (float dx in new[] { -2.2f, 2.1f }) Mark(m, MarkLook.Yellow, x + dx, z - 16, x + dx + 0.14f, z + 15);
            for (int i = 0; i < 4; i++)
            {
                float tz = z - 11 + i * 7.6f;
                Put(m, PlanProp.Tent, 90, x - 6, tz); Put(m, PlanProp.Tent, 270, x + 6, tz);
                Mark(m, i % 2 == 0 ? MarkLook.Green : MarkLook.Tile, x - 1.8f, tz - 1.8f, x + 1.8f, tz + 1.8f);
                if (i < 3) { Put(m, PlanProp.Screen, 0, x - 5.4f, tz + 3.8f, x + 5.4f, tz + 3.8f); }
            }
            Put(m, PlanProp.Sink, 90, x - 10.4f, z - 5, x - 10.4f, z - 3); Put(m, PlanProp.Bathtub, 0, x - 10.6f, z + 0.4f, x - 10.6f, z + 3.2f); Put(m, PlanProp.Locker, 90, x + 10.6f, z - 4.4f, x + 10.6f, z - 2.2f); Put(m, PlanProp.Bench, 90, x + 9.6f, z + 1.4f);
            Put(m, PlanProp.Capsule, 0, x + 10.8f, z + 6.6f, x + 10.8f, z + 8.6f, x + 10.8f, z + 10.6f); Put(m, PlanProp.Tank, 0, x - 11.6f, z + 8.4f); Put(m, PlanProp.Generator, 0, x - 11.4f, z + 12); Put(m, PlanProp.DollPile, 30, x + 11, z - 12.4f);
            Put(m, PlanProp.Barrier, 0, x - 4.4f, z - 16.6f, x + 4.4f, z - 16.6f); Put(m, PlanProp.WireFence, 90, x - 14.4f, z - 10, x - 14.4f, z - 5.9f, x + 14.4f, z - 4, x + 14.4f, z + 0.1f); Put(m, PlanProp.Ambulance, 8, x - 11, z - 12);
            m.Lamps.Add(new PlanPoint(x - 9, z + 15.6f)); m.Lamps.Add(new PlanPoint(x + 8.4f, z - 15.4f));
            Loot(m, ContainerKind.Medical, x + 12.8f, z + 3.4f, 1f); Loot(m, ContainerKind.Medical, x - 8.6f, z + 11, 0.8f); Loot(m, ContainerKind.Weapons, x + 8, z + 14.6f, 0.7f);
            Foe(m, x, z - 7.4f, x, z + 8, x + 12.6f, z - 7.4f); m.Labels.Add(new PlanLabel("오염 제거소", x, z - 13.4f));
        }

        /// <summary>표본 수송 마당: 인형을 가둔 장치를 받침에 얹어 짐차로 실어 내던 곳. 34 × 20m.</summary>
        internal static void SpecimenYard(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 17, z - 10, x + 17, z + 10));
            Outline(m, MarkLook.Yellow, x - 9, z - 7.6f, x + 9, z + 3.6f, 0.16f);
            for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++) if (i * 2 + k != 5) Put(m, PlanProp.Capsule, k * 180, x - 7 + i * 3.4f, z - 5 + k * 5.6f);
            Put(m, PlanProp.Truck, 2, x - 13.4f, z - 3); Put(m, PlanProp.Truck, 174, x + 13.6f, z - 2.4f); Put(m, PlanProp.Forklift, 60, x - 0.4f, z + 6.4f); Put(m, PlanProp.PalletStack, 0, x - 5, z + 6.6f, x - 6.7f, z + 6.8f, x + 6, z + 7); Put(m, PlanProp.Generator, 0, x + 9.4f, z + 7);
            Put(m, PlanProp.Mannequin, 160, x + 3.4f, z - 1.6f); Put(m, PlanProp.Boxes, 30, x - 12.6f, z + 6); Put(m, PlanProp.Sandbags, 0, x - 5, z - 9.4f, x + 5, z - 9.4f);
            m.Lamps.Add(new PlanPoint(x + 15.4f, z + 7.4f));
            Loot(m, ContainerKind.Medical, x + 11.8f, z + 4.6f, 0.9f); Loot(m, ContainerKind.Weapons, x - 9.6f, z + 7.6f, 0.8f); Foe(m, x - 2.4f, z - 1.8f, x + 7.8f, z + 1.8f); m.Labels.Add(new PlanLabel("표본 수송 마당", x, z - 1));
        }

        /// <summary>인형 시험장: 갓 조립한 인형을 줄 세워 걸려 보던 공장 마당. 줄 사이로 숨어 다닐 수 있지만 진짜 적과 헷갈린다. 44 × 16m.</summary>
        internal static void TestGround(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 22, z - 8, x + 22, z + 8));
            for (int i = 0; i < 6; i++)
            {
                float lx = x - 12 + i * 4;
                Mark(m, MarkLook.White, lx - 1.5f, z - 5.6f, lx - 1.38f, z + 5.6f); if (i == 5) Mark(m, MarkLook.White, lx + 2.4f, z - 5.6f, lx + 2.52f, z + 5.6f);
                for (int k = 0; k < 3; k++) if ((i * 5 + k * 3) % 7 != 2) Put(m, PlanProp.Mannequin, 180, lx + 0.5f, z - 4 + k * 3.4f + i % 2 * 0.8f);
            }
            Mark(m, MarkLook.Yellow, x - 13.5f, z - 6.2f, x + 10.6f, z - 5.9f); Mark(m, MarkLook.Carpet, x - 13.5f, z + 5.9f, x + 10.6f, z + 6.2f);
            Put(m, PlanProp.Desk, 90, x - 16.4f, z - 2); Put(m, PlanProp.ServerRack, 0, x - 16.6f, z + 1.4f); Put(m, PlanProp.Generator, 90, x - 19.4f, z + 3); Put(m, PlanProp.Screen, 90, x - 18.6f, z - 4);
            Put(m, PlanProp.DollPile, 20, x + 15.4f, z + 3.4f); Put(m, PlanProp.DollRack, 90, x + 14, z - 4.4f); Put(m, PlanProp.Forklift, 210, x + 18.6f, z - 3); Put(m, PlanProp.Boxes, 15, x + 19.4f, z + 5.4f);
            m.Lamps.Add(new PlanPoint(x - 20.4f, z - 6.6f)); m.Lamps.Add(new PlanPoint(x + 13, z + 6.8f));
            Loot(m, ContainerKind.Weapons, x - 17, z + 5.6f, 0.9f); Loot(m, ContainerKind.Junk, x + 16.6f, z - 6.2f, 0.8f); Foe(m, x - 9.6f, z + 1.4f, x + 6.4f, z - 1.6f, x + 12.4f, z); m.Labels.Add(new PlanLabel("인형 시험장", x, z));
        }

        /// <summary>쇳물 식히던 마당: 가마에서 나온 쇳덩이를 수레로 날라 쌓아 두었다. 낮은 쇳덩이 줄이 엄폐물이 된다. 40 × 22m.</summary>
        internal static void SlagYard(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 20, z - 11, x + 20, z + 11));
            Mark(m, MarkLook.Dark, x - 9, z - 6.4f, x + 13, z + 2);
            for (int i = 0; i < 4; i++) { Put(m, PlanProp.StoneBlocks, 0, x - 6.4f + i * 5.6f, z - 4.4f); if (i != 2) Put(m, PlanProp.StoneBlocks, 0, x - 6.4f + i * 5.6f, z - 0.2f); }
            Put(m, PlanProp.Kiln, 90, x - 15.4f, z - 6, x - 15.4f, z - 0.6f); Put(m, PlanProp.Conveyor, 90, x - 12, z - 3.4f); Put(m, PlanProp.MineCart, 90, x + 4.8f, z - 2.3f); Put(m, PlanProp.MineCart, 84, x - 10, z + 5.4f, x - 7, z + 5.6f, x - 3.8f, z + 5.2f);
            foreach (float dz in new[] { 4.8f, 6f }) Mark(m, MarkLook.Dark, x - 14, z + dz - 0.08f, x + 8, z + dz + 0.08f);   // 수레 길
            Put(m, PlanProp.GravelHeap, 30, x + 14, z + 6.4f); Put(m, PlanProp.PipeStack, 90, x + 4, z + 9.2f); Put(m, PlanProp.CableReel, 0, x - 16.6f, z + 4); Put(m, PlanProp.Boxes, 20, x - 17, z + 8);
            m.Lamps.Add(new PlanPoint(x + 17.4f, z - 1.4f)); m.Lamps.Add(new PlanPoint(x - 13, z + 8.8f));
            Loot(m, ContainerKind.Weapons, x + 17.4f, z - 6.6f, 0.8f); Loot(m, ContainerKind.Junk, x - 18.6f, z + 1.6f, 0.7f); Foe(m, x + 1.6f, z + 2.6f, x + 13.6f, z - 1.8f, x - 9, z + 8.4f); m.Labels.Add(new PlanLabel("쇳물 마당", x, z + 3.2f));
        }

        /// <summary>새우 말리는 마당: 건조대가 줄지어 서고 한쪽에서 골라 담던 자리. 44 × 24m.</summary>
        internal static void DryingYard(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 22, z - 11, x + 22, z + 12));
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 4; i++)
                {
                    if ((row * 3 + i) % 6 == 4) continue;
                    Put(m, PlanProp.FishRack, 0, x - 15 + i * 5.2f, z - 7.4f + row * 4.4f);
                }
            for (int i = 0; i < 3; i++) { Put(m, PlanProp.Table, 0, x + 7.6f + i * 3, z - 5); if (i != 1) Put(m, PlanProp.Boxes, i * 20, x + 7.8f + i * 3, z - 7.4f); }
            Mark(m, MarkLook.Tile, x + 5.6f, z - 6.8f, x + 15.6f, z - 3.2f); Put(m, PlanProp.Tank, 0, x + 18.4f, z + 8); Put(m, PlanProp.Sink, 90, x + 17.6f, z - 4.4f); Put(m, PlanProp.PalletStack, 0, x + 8, z + 2.4f, x + 9.7f, z + 2.4f, x + 8.8f, z + 4.2f); Put(m, PlanProp.Tractor, 60, x + 13.4f, z + 7.4f); Put(m, PlanProp.StoneLantern, 0, x + 6, z + 8.4f);
            m.Lamps.Add(new PlanPoint(x - 18.4f, z - 1)); m.Lamps.Add(new PlanPoint(x + 4.4f, z - 1.4f));
            Loot(m, ContainerKind.Junk, x + 5.4f, z + 5.6f, 0.8f); Loot(m, ContainerKind.Medical, x + 17.6f, z - 7.6f, 0.7f); Foe(m, x - 12.4f, z - 5.2f, x - 2, z + 3.6f, x + 12.6f, z + 0.4f); m.Labels.Add(new PlanLabel("새우 말리는 마당", x, z));
        }

        /// <summary>
        /// 물에 잠긴 마을의 광장 (48 × 53m, (x, z) 는 분수). 성당 문까지 등불 길이 곧게 나고, 남동쪽 구석은 물에 잠겨 널길로 건넌다.
        /// 북동 어시장, 북서 떠나는 배를 기다리는 줄, 남서 우물가 빨래터.
        /// </summary>
        internal static void DrownedSquare(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 23, z - 28, x + 25, z + 25));
            // 등불 길과 분수
            Mark(m, MarkLook.Tile, x - 2, z + 7, x + 2, z + 25.4f); Mark(m, MarkLook.Tile, x - 2, z - 27.6f, x + 2, z - 7);
            Mark(m, MarkLook.Tile, x - 7, z - 7, x + 7, z + 7); Outline(m, MarkLook.Dark, x - 7, z - 7, x + 7, z + 7, 0.16f);
            Put(m, PlanProp.Fountain, 0, x, z);
            foreach (float s in new[] { -1f, 1f })
            {
                Put(m, PlanProp.Bench, 180, x + s * 4.4f, z - 6); Put(m, PlanProp.Bench, 0, x + s * 4.4f, z + 6);
                Put(m, PlanProp.StoneLantern, 0, x + s * 3, z + 11, x + s * 3, z + 17, x + s * 3, z + 23, x + s * 3, z - 12, x + s * 3, z - 25.6f);
                Put(m, PlanProp.Planter, 0, x + s * 6.4f, z + 24, x + s * 8, z + 24);
                Put(m, PlanProp.Mannequin, 180, x + s * 1.2f, z + 20 + s * 0.6f);   // 성당 앞에서 비는 인형 둘
            }
            // 남동: 땅이 꺼져 물에 잠긴 구석 (포장을 깔지 않는다: 포장에 닿은 물에는 돌 턱이 둘러져 연못처럼 보인다). 물 높이를 새긴 표석만 섬처럼 남고, 좌판과 배가 떠 있다
            Lake(m, x + 14, z - 18, 18, 14, 4417, new[] { (x + 8.4f, z - 26.2f, x + 10.6f, z - 9.8f) }, new[] { (x + 17f, z - 18f, 3.2f, 2.8f) });
            Put(m, PlanProp.Obelisk, 0, x + 17, z - 18); Put(m, PlanProp.Stall, 24, x + 14, z - 13.2f); Put(m, PlanProp.Boat, 82, x + 15.4f, z - 22.8f);
            Put(m, PlanProp.Sandbags, 0, x + 14, z - 7.4f, x + 16.8f, z - 7.4f, x + 19.6f, z - 7.4f); Put(m, PlanProp.Sandbags, 90, x + 24, z - 13, x + 24, z - 16);   // 물을 막으려 쌓은 모래주머니
            // 북동: 어시장
            for (int i = 0; i < 3; i++) { Put(m, PlanProp.Stall, 180, x + 11 + i * 4.8f, z + 18.4f); if (i != 1) Put(m, PlanProp.Stall, 0, x + 11 + i * 4.8f, z + 11); }
            Mark(m, MarkLook.Dark, x + 9, z + 12.6f, x + 22.6f, z + 16.8f);
            Put(m, PlanProp.FishRack, 0, x + 15.8f, z + 10.6f); Put(m, PlanProp.Boxes, 10, x + 23.4f, z + 18.6f); Put(m, PlanProp.PalletStack, 0, x + 23.4f, z + 11); Put(m, PlanProp.Table, 0, x + 13.4f, z + 21.8f);
            Put(m, PlanProp.Mannequin, 20, x + 12.4f, z + 14.8f); Put(m, PlanProp.Mannequin, 200, x + 20.2f, z + 14.2f); Put(m, PlanProp.Barrier, 70, x + 16.4f, z + 14.8f); Put(m, PlanProp.Flagpole, 0, x + 21, z + 22);
            Put(m, PlanProp.StoneLantern, 0, x + 9.2f, z + 14.8f, x + 22.2f, z + 15.8f, x - 11.6f, z + 16.8f);   // 어시장의 둘은 늘 켜지는 자리다 (RaidWorld.SmallFires: 넷에 하나는 꺼진다)
            // 북서: 떠나는 배를 기다리는 줄. 짐을 든 채 그대로 굳었다
            Put(m, PlanProp.Airboat, 90, x - 17, z + 20); Put(m, PlanProp.Desk, 90, x - 11.6f, z + 19); Put(m, PlanProp.Mannequin, 90, x - 12.8f, z + 19);
            for (int i = 0; i < 6; i++) if (i != 3) Put(m, PlanProp.Mannequin, 0, x - 10 + (i % 2) * 0.3f, z + 18 - i * 1.7f);   // 한 자리는 비어 있다
            foreach (float s in new[] { 0f, 4.2f }) Put(m, PlanProp.PicketFence, 90, x - 8.6f, z + 16.4f - s);
            Put(m, PlanProp.Boxes, 25, x - 12, z + 14.4f); Put(m, PlanProp.PalletStack, 0, x - 14, z + 12); Put(m, PlanProp.Crib, 0, x - 11.8f, z + 11); Put(m, PlanProp.TrailSign, 270, x - 13.4f, z + 21.6f);
            // 남서: 우물가 빨래터
            Mark(m, MarkLook.Tile, x - 20, z - 23.6f, x - 13, z - 16.6f); Put(m, PlanProp.Well, 0, x - 16.6f, z - 20);
            Put(m, PlanProp.ClothesLine, 0, x - 9.4f, z - 13, x - 9.4f, z - 15.6f, x - 16.6f, z - 13); Put(m, PlanProp.Sink, 90, x - 11.6f, z - 20); Put(m, PlanProp.Washer, 90, x - 11.6f, z - 21.8f);
            Put(m, PlanProp.Bench, 270, x - 21.2f, z - 20); Put(m, PlanProp.Mannequin, 60, x - 14, z - 18.2f); Put(m, PlanProp.Boxes, 0, x - 8, z - 22);
            Put(m, PlanProp.Sandbags, 0, x - 20, z - 26.4f, x - 17.2f, z - 26.4f, x - 10, z - 26.4f, x - 7.2f, z - 26.4f);
            foreach (var (dx, dz) in new[] { (-21f, 23f), (23f, 23f), (-21.6f, -23.6f), (23.4f, -26f), (-8f, 7.6f), (8f, -7.6f) }) m.Lamps.Add(new PlanPoint(x + dx, z + dz));
            Loot(m, ContainerKind.Junk, x + 16.4f, z + 21.8f, 0.8f); Loot(m, ContainerKind.Medical, x - 15.6f, z + 14.4f, 0.8f); Loot(m, ContainerKind.Junk, x - 9.8f, z - 19, 0.7f); Loot(m, ContainerKind.Weapons, x + 22.6f, z - 10.6f, 0.7f);
            Foe(m, x + 18, z + 13.6f, x - 15, z + 8, x - 12, z - 6, x + 12, z - 2, x + 4, z - 20);
            m.Labels.Add(new PlanLabel("어시장", x + 16, z + 16)); m.Labels.Add(new PlanLabel("배 기다리는 줄", x - 15, z + 10)); m.Labels.Add(new PlanLabel("우물가", x - 15, z - 16));
        }
    }
}
