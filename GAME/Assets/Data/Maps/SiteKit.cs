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
    }
}
