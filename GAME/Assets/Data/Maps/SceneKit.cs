using System;
using System.Collections.Generic;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using K = Dollcov.Core.Progress.PlanProp;

namespace Dollcov.Data
{
    /// <summary>
    /// 큰 지도의 빈 땅을 채우는 작은 장소들: 농구장, 텃밭, 검문소, 공사장, 야영지 따위. 물건을 하나씩 흩뿌리는 대신
    /// 이야기가 있는 묶음으로 놓는다. 장소마다 차지하는 넓이가 정해져 있고, 다른 것과 겹치지 않는 자리에만 들어간다.
    /// </summary>
    static class SceneKit
    {
        internal sealed class Scene
        {
            public readonly string Name;
            public readonly float W, D;
            public readonly Action<MapPlan> Build;
            public Scene(string name, float w, float d, Action<MapPlan> build) { Name = name; W = w; D = d; Build = build; }
        }

        internal static void Pad(MapPlan m, float x0, float z0, float x1, float z1) => m.Roads.Add(new PlanRoad(x0, z0, x1, z1, false));
        internal static void Soil(MapPlan m, float x0, float z0, float x1, float z1) => m.Roads.Add(new PlanRoad(x0, z0, x1, z1, false, true));
        internal static void Loot(MapPlan m, ContainerKind k, float x, float z, float chance = 0.5f) => Crate(m, k, x, z, 0, chance * 0.6f);   // 집 안보다 드물게
        internal static void Foe(MapPlan m, params float[] xz) { for (int i = 0; i + 1 < xz.Length; i += 2) m.EnemySpots.Add(new PlanPoint(xz[i], xz[i + 1])); }

        // ── 동네 ──

        internal static readonly Scene Basketball = new Scene("농구장", 20, 13, m =>
        {
            Pad(m, -9, -5, 9, 5);
            Outline(m, MarkLook.White, -8.6f, -4.6f, 8.6f, 4.6f); Mark(m, MarkLook.White, -0.05f, -4.5f, 0.05f, 4.5f); Outline(m, MarkLook.White, -1.3f, -1.3f, 1.3f, 1.3f);
            foreach (float s in new[] { -1f, 1f }) { Mark(m, MarkLook.Green, Math.Min(s * 4.6f, s * 8.5f), -1.7f, Math.Max(s * 4.6f, s * 8.5f), 1.7f); Outline(m, MarkLook.White, Math.Min(s * 4.6f, s * 8.6f), -1.8f, Math.Max(s * 4.6f, s * 8.6f), 1.8f); }
            Put(m, K.Hoop, 270, -8.6f, 0); Put(m, K.Hoop, 90, 8.6f, 0);
            Put(m, K.Bench, 0, -4, 5.9f, 3, 5.9f); Put(m, K.BikeRack, 0, 7.5f, 5.4f); Put(m, K.WireFence, 0, -4, -5.8f, 0.1f, -5.8f, 4.2f, -5.8f);
            Loot(m, ContainerKind.Junk, -8.4f, 5.6f); Foe(m, 0, 0);
        });
        internal static readonly Scene Playground = new Scene("놀이터", 16, 15, m =>
        {
            Soil(m, -7, -6, 7, 6);
            Put(m, K.Swing, 0, -4, 3.6f); Put(m, K.Slide, 90, 0.6f, 4.6f); Put(m, K.JungleGym, 0, 4.8f, 2.6f); Put(m, K.Sandbox, 0, -4.4f, -2.6f); Put(m, K.Seesaw, 0, 3.8f, -2.4f);
            Put(m, K.Bench, 180, -4, -6.6f, 4, -6.6f); Put(m, K.PicketFence, 0, -4, 6.8f, 0.1f, 6.8f, 4.2f, 6.8f);
            Loot(m, ContainerKind.Junk, 0, -4.6f, 0.4f); Foe(m, 0, 0);
        });
        internal static readonly Scene Garden = new Scene("텃밭", 18, 14, m =>
        {
            Soil(m, -7.5f, -5, 4, 5);
            foreach (float x in new[] { -5.2f, -0.6f }) Put(m, K.GardenBed, 0, x, -3.2f, x, 0, x, 3.2f);
            Put(m, K.Shed, 90, 6.8f, 3.4f); Put(m, K.Well, 0, 6.4f, -2.6f); Put(m, K.Scarecrow, 15, 2.6f, 1.6f);
            Put(m, K.PicketFence, 0, -6, 6, -1.9f, 6, 2.2f, 6, -6, -6, 2.2f, -6); Put(m, K.PicketFence, 90, -8.2f, 3.8f, -8.2f, -0.3f);
            Loot(m, ContainerKind.Junk, 6.6f, 0.6f, 0.6f); Foe(m, 4.4f, -5.2f);
        });
        internal static readonly Scene Laundry = new Scene("빨래터", 14, 10, m =>
        {
            Pad(m, -5, -3.5f, 5, 3.5f);
            Put(m, K.ClothesLine, 0, -2, 2.4f, -2, 0.4f, -2, -1.6f); Put(m, K.Washer, 90, 4.3f, 2, 4.3f, 1.1f); Put(m, K.Bench, 0, 3, -2.6f); Put(m, K.Boxes, 0, 4.2f, -0.6f);
            Loot(m, ContainerKind.Medical, 1.6f, 2.8f, 0.4f); Foe(m, 1.5f, 0);
        });
        internal static readonly Scene Picnic = new Scene("소풍 자리", 14, 11, m =>
        {
            Put(m, K.PicnicTable, 0, -4, 2.6f, 3.6f, 2.4f); Put(m, K.PicnicTable, 25, -1, -2.4f); Put(m, K.Dumpster, 90, 6, -1.6f); Put(m, K.StoneLantern, 0, 0, 3.6f, -5.8f, -2.6f);
            Put(m, K.Hedge, 0, -4.4f, 4.9f, 4.4f, 4.9f); Loot(m, ContainerKind.Junk, 3.4f, -3.4f, 0.5f); Foe(m, 0, 0.4f);
        });
        internal static readonly Scene SmallPark = new Scene("쉼터", 18, 18, m =>
        {
            Pad(m, -8.5f, -1.2f, 8.5f, 1.2f); Pad(m, -1.2f, -8.5f, 1.2f, 8.5f); Pad(m, -3.6f, -3.6f, 3.6f, 3.6f);
            Put(m, K.Fountain, 0, 0, 0);
            Put(m, K.Hedge, 0, -5.8f, 4.4f, 5.8f, 4.4f, -5.8f, -4.4f, 5.8f, -4.4f); Put(m, K.Hedge, 90, -4.2f, 6.9f, 4.2f, 6.9f, -4.2f, -6.9f, 4.2f, -6.9f);
            Put(m, K.Bench, 0, -6, 2.1f, 6, 2.1f); Put(m, K.Bench, 180, -6, -2.1f, 6, -2.1f); Put(m, K.StoneLantern, 0, -2.2f, 5.8f, 2.2f, 5.8f, -2.2f, -5.8f, 2.2f, -5.8f);
            Loot(m, ContainerKind.Junk, 7, 7, 0.45f); Foe(m, 0, 4.6f);
        });
        internal static readonly Scene Soccer = new Scene("작은 축구장", 30, 20, m =>
        {
            m.NoTrees.Add(new PlanRoad(-14, -9, 14, 9));
            Outline(m, MarkLook.White, -12.4f, -7.8f, 12.4f, 7.8f, 0.12f); Mark(m, MarkLook.White, -0.06f, -7.7f, 0.06f, 7.7f); Outline(m, MarkLook.White, -12.4f, -3.6f, -9, 3.6f, 0.12f); Outline(m, MarkLook.White, 9, -3.6f, 12.4f, 3.6f, 0.12f);
            Put(m, K.Goalpost, 90, -12.6f, 0); Put(m, K.Goalpost, 270, 12.6f, 0);
            Put(m, K.Bench, 0, -6, 8.6f, 0, 8.6f, 6, 8.6f); Put(m, K.Flagpole, 0, 11, 8.6f); Put(m, K.WireFence, 90, -14.4f, 3, -14.4f, -3, 14.4f, 3, 14.4f, -3);
            Loot(m, ContainerKind.Junk, 9, 8.4f, 0.5f); Foe(m, -6, 0, 7, -3);
        });
        internal static readonly Scene Market = new Scene("벼룩시장", 18, 14, m =>
        {
            Pad(m, -8, -6, 8, 6);
            Put(m, K.Stall, 180, -5.6f, 4, -1.6f, 4, 2.4f, 4); Put(m, K.Stall, 0, -4.4f, -4, -0.4f, -4, 4.4f, -4);
            Put(m, K.Boxes, 0, 5.4f, 4, -7, -4); Put(m, K.PalletStack, 0, 6.8f, 2.4f); Put(m, K.Mailbox, 0, 7.2f, -1); Put(m, K.PicnicTable, 90, 0.4f, 0.2f);
            Loot(m, ContainerKind.Junk, 7.2f, 4.6f, 0.6f); Loot(m, ContainerKind.Medical, -7.2f, 1.4f, 0.45f); Foe(m, -4, 0, 4.4f, 0);
        });
        internal static readonly Scene Cafe = new Scene("길가 찻집", 14, 10, m =>
        {
            Pad(m, -6, -4, 6, 4);
            Put(m, K.Stall, 180, -4, 2.6f); Put(m, K.Table, 0, -4, -1.6f, -0.6f, -1.6f, 2.8f, -1.6f, 1.4f, 1.8f); Put(m, K.Planter, 0, -5.4f, -3.4f, 5.4f, -3.4f, 5.4f, 3.4f); Put(m, K.RoadSign, 0, 4, 3.4f);
            Loot(m, ContainerKind.Junk, -1.4f, 3.2f, 0.45f); Foe(m, 4.4f, 0.6f);
        });
        internal static readonly Scene BillboardStop = new Scene("광고판", 14, 9, m =>
        {
            Put(m, K.Billboard, 0, 0, 2.6f); Put(m, K.PhoneBooth, 0, -4.4f, 0.6f); Put(m, K.Vending, 0, 4.4f, 1.2f); Put(m, K.Bench, 0, 1.4f, -1.4f); Put(m, K.Dumpster, 0, -3.4f, -3); Put(m, K.PowerBox, 0, 5.4f, -2.6f);
            Loot(m, ContainerKind.Junk, 0.4f, 0.8f, 0.45f); Foe(m, -1, -2.6f);
        });
        internal static readonly Scene BusWreck = new Scene("버려진 버스", 16, 11, m =>
        {
            Put(m, K.Bus, 78, 0, 1); Put(m, K.Car, 140, -5.4f, -3); Put(m, K.Barrier, 10, 3.6f, -3.2f); Put(m, K.Boxes, 20, 0, -2.6f); Put(m, K.RoadSign, 30, 6.4f, -2.2f); Put(m, K.Sandbags, 90, 6.6f, 1.6f);
            Loot(m, ContainerKind.Weapons, -2, -3.4f, 0.55f); Loot(m, ContainerKind.Junk, 6.2f, 4, 0.5f); Foe(m, 1.6f, -4.2f);
        });
        internal static readonly Scene Checkpoint = new Scene("검문소", 18, 13, m =>
        {
            Put(m, K.Sandbags, 0, -3, 2.4f, 0, 2.4f, 3, 2.4f); Put(m, K.Sandbags, 90, -5, 0.6f, 5, 0.6f); Put(m, K.BarbedWire, 0, -5.4f, 5, -1.8f, 5, 1.8f, 5, 5.4f, 5);
            Put(m, K.Truck, 90, 0, -4); Put(m, K.Barrier, 90, 7.4f, -1, 7.4f, 2.4f); Put(m, K.Generator, 0, -6.6f, -3); Put(m, K.Flagpole, 0, 6.6f, -4.8f); Put(m, K.Table, 0, 2.2f, 0.4f);
            Loot(m, ContainerKind.Weapons, -3.6f, 0.8f, 0.7f); Loot(m, ContainerKind.Medical, -1.8f, 1, 0.5f); Foe(m, 0, 0, 0, -1.6f, -7, 1);
        });
        internal static readonly Scene AidPost = new Scene("구호소", 17, 13, m =>
        {
            Put(m, K.Tent, 0, -5.4f, 2.4f, -1.6f, 2.4f); Put(m, K.Ambulance, 90, 4, -3.4f); Put(m, K.Bed, 90, 2.2f, 3.6f, 2.2f, 1.8f); Put(m, K.Screen, 90, 4.2f, 2.6f); Put(m, K.OpTable, 0, 6.2f, 2.4f); Put(m, K.Boxes, 0, -6.4f, -2.4f); Put(m, K.Table, 0, -2.6f, -2.8f);
            Loot(m, ContainerKind.Medical, -4.4f, -2.8f, 0.8f); Loot(m, ContainerKind.Medical, 6.6f, 4.8f, 0.6f); Foe(m, 0, -0.6f);
        });

        // ── 도심지 뒷골목 ──

        internal static readonly Scene BackAlley = new Scene("뒷골목", 18, 11, m =>
        {
            Put(m, K.BrokenWall, 0, -6, 4.4f, -0.8f, 4.4f, 4.4f, 4.4f); Put(m, K.Dumpster, 0, -6.6f, 2.6f, -3.6f, 2.8f, 5.6f, 2.6f); Put(m, K.Boxes, 20, -1.2f, 2.8f, 7.6f, 0.4f); Put(m, K.PowerBox, 0, 2.2f, 3.2f);
            Put(m, K.GardenWall, 0, -5.4f, -4.4f, -1.2f, -4.4f, 6, -4.4f); Put(m, K.Vending, 180, 3, -3.6f); Put(m, K.PalletStack, 0, -6.4f, -2.8f); Mark(m, MarkLook.Dark, -8, -3.8f, 8, 3.8f);
            Loot(m, ContainerKind.Junk, 0.8f, 2.8f, 0.8f); Loot(m, ContainerKind.Weapons, -4, -3, 0.45f); Foe(m, 0, -0.6f, 5, -1);
        });
        internal static readonly Scene TentCity = new Scene("길 위의 천막촌", 19, 14, m =>
        {
            Put(m, K.Tent, 8, -7, 3.6f, -3.4f, 3.8f); Put(m, K.Tent, 352, 0.4f, 3.6f, 4, 3.8f); Put(m, K.Tent, 185, -6.4f, -3.8f); Put(m, K.Campfire, 0, -1.4f, -0.4f); Put(m, K.ClothesLine, 0, 5.6f, -4.8f); Put(m, K.Sofa, 90, 1.4f, -0.6f); Put(m, K.Table, 0, -4.4f, -0.4f);
            Put(m, K.Boxes, 0, 7.6f, 1, -1.8f, -4.8f); Put(m, K.Generator, 0, 7.6f, 4.4f); Put(m, K.CableReel, 0, 1.4f, -3);
            Loot(m, ContainerKind.Medical, -2.6f, -2.6f, 0.6f); Loot(m, ContainerKind.Junk, 5.2f, 0.4f, 0.7f); Foe(m, 3.4f, -1.6f, -7.2f, -0.6f);
        });
        internal static readonly Scene StreetFront = new Scene("시가전 자리", 20, 14, m =>
        {
            Put(m, K.Bus, 90, -2.6f, 3.4f); Put(m, K.Car, 70, 6, 3.6f); Put(m, K.Sandbags, 0, -6.4f, -1.4f, -3.4f, -1.4f, 3.4f, -1.4f); Put(m, K.Sandbags, 90, 7.4f, -1.6f); Put(m, K.BarbedWire, 0, -5, -4.6f, -1.2f, -4.6f, 2.6f, -4.6f, 6.4f, -4.6f); Put(m, K.Barrier, 20, 0.4f, -2.4f);
            Loot(m, ContainerKind.Weapons, 1, 0.4f, 0.7f); Loot(m, ContainerKind.Medical, -6.6f, 0.8f, 0.5f); Foe(m, -1.4f, 0, 5.2f, 0.2f);
        });
        internal static readonly Scene PocketGarden = new Scene("골목 쉼터", 15, 12, m =>
        {
            Mark(m, MarkLook.Tile, -6, -4.6f, 6, 4.6f); Put(m, K.Gazebo, 0, 0, 0.4f);
            for (int i = 0; i < 6; i++) { double a = Math.PI * (i / 3.0 + 1 / 6.0); Put(m, K.CanopyPost, 0, 3.1f * (float)Math.Cos(a), 0.4f + 3.1f * (float)Math.Sin(a)); }
            Put(m, K.Bench, 0, 0, 2); Put(m, K.Bench, 90, -5.4f, 0, 5.4f, 0); Put(m, K.Planter, 0, -5.4f, 4, 5.4f, 4, -5.4f, -3.8f, 5.4f, -3.8f); Put(m, K.StoneLantern, 0, -2.4f, -4, 2.4f, -4);
            Loot(m, ContainerKind.Junk, 0.8f, 0.2f, 0.6f); Foe(m, -0.8f, -0.4f);
        });

        internal static readonly Scene NewsStand = new Scene("신문 가판대", 10, 8, m =>
        {
            Mark(m, MarkLook.Tile, -4, -3, 4, 3); Put(m, K.Stall, 0, -1.6f, 1.6f); Put(m, K.PhoneBooth, 0, 2.8f, 2); Put(m, K.Bench, 0, 0, -2); Put(m, K.Mailbox, 0, 3.6f, -1.6f); Put(m, K.Boxes, 0, -3.6f, -1.6f);
            Loot(m, ContainerKind.Junk, 1.2f, 0, 0.5f);
        });
        internal static readonly Scene DeliveryBay = new Scene("짐 내리는 자리", 12, 9, m =>
        {
            Outline(m, MarkLook.Yellow, -5, -3.6f, 5, 3.6f); Put(m, K.Truck, 90, -0.6f, 1.2f); Put(m, K.PalletStack, 0, -3.6f, -2.2f, 3.8f, -2.4f); Put(m, K.Boxes, 0, 0, -2.4f);
            Loot(m, ContainerKind.Weapons, 1.9f, -2.4f, 0.4f); Foe(m, -1.8f, -1.6f);
        });

        // ── 군 기지 ──

        internal static readonly Scene ShootingRange = new Scene("사격장", 33, 21, m =>
        {
            m.Keep.Add(new PlanRoad(-14, -4, 14, 7)); Pad(m, -14, -8.5f, 14, -4.6f);
            for (int i = 0; i < 5; i++)
            {
                float x = -11.2f + i * 5.6f;
                Mark(m, MarkLook.Yellow, x - 2.8f, -4.6f, x - 2.68f, 7); Put(m, K.Mannequin, 180, x, i % 2 == 0 ? 6.4f : 3); Put(m, K.Sandbags, 0, x, -4);
            }
            Mark(m, MarkLook.Yellow, 14, -4.6f, 14.12f, 7); Mark(m, MarkLook.White, -14, -4.8f, 14, -4.66f);
            Put(m, K.StoneBlocks, 0, -13.6f, 9, -9.4f, 9.1f, -5.2f, 9, 5.4f, 9, 9.6f, 9.1f, 13.8f, 9);
            Put(m, K.WireFence, 90, -15.8f, -6, -15.8f, -1.8f, -15.8f, 2.4f, 15.8f, -6, 15.8f, -1.8f, 15.8f, 2.4f); Put(m, K.Table, 0, -6, -7.8f, 5.4f, -7.8f); Put(m, K.Boxes, 0, -12.6f, -8); Put(m, K.Flagpole, 0, 13.4f, -9.4f);
            Loot(m, ContainerKind.Weapons, -3, -7.6f, 1f); Loot(m, ContainerKind.Weapons, 9, -7.6f, 0.8f); Foe(m, 0, -6, 8.4f, -6, -12.6f, 0);
        });
        internal static readonly Scene DrillGround = new Scene("훈련장", 34, 17, m =>
        {
            Soil(m, -15.5f, -6.6f, 15.5f, 6.6f); m.NoTrees.Add(new PlanRoad(-16, -8, 16, 8));
            Put(m, K.BrokenWall, 90, -13, 3.6f, -13, -3.6f); Put(m, K.JungleGym, 0, -9.4f, 3); Put(m, K.LogPile, 90, -9.4f, -3.4f); Put(m, K.PipeStack, 0, -5.6f, 3); Put(m, K.BarbedWire, 0, -0.4f, 2, -0.4f, 4.4f, -0.4f, -2.4f, -0.4f, -4.8f); Put(m, K.GardenWall, 90, 3, 3.6f, 3, -3.6f);
            Put(m, K.Sandbags, 90, 6, 1.6f, 6, -4.4f); Put(m, K.CableReel, 0, 8.6f, 3.6f, 8.6f, -2.2f, 10.6f, 0.8f); Put(m, K.Barrier, 70, 12.6f, -3.6f); Put(m, K.Barrier, 100, 13, 3.4f);
            Loot(m, ContainerKind.Weapons, 14.2f, 0.4f, 0.8f); Loot(m, ContainerKind.Medical, -14.6f, 0, 0.6f); Foe(m, -4.6f, -4.4f, 4.6f, 0, 11, -5.6f);
        });
        internal static readonly Scene MotorPool = new Scene("군용차 대기소", 24, 15, m =>
        {
            Pad(m, -11, -6.5f, 11, 6.5f); foreach (float x in new[] { -8.8f, -4.4f, 0f, 4.4f }) Mark(m, MarkLook.White, x - 2.2f, -1.4f, x - 2.08f, 6);
            Put(m, K.Truck, 180, -8.8f, 2.2f, -4.4f, 2.4f, 4.4f, 2.2f); Put(m, K.Tank, 0, 9.4f, 4.4f); Put(m, K.Generator, 90, 9.6f, 0.6f); Put(m, K.PalletStack, 0, 0, 5); Put(m, K.Boxes, 0, -9.6f, -5); Put(m, K.Workbench, 0, 2, -5.4f); Put(m, K.Barrier, 0, 7.4f, -5.2f);
            Loot(m, ContainerKind.Weapons, 0, 1.6f, 0.8f); Loot(m, ContainerKind.Junk, 5, -5, 0.6f); Foe(m, -2, -3.8f, 7, -2);
        });
        internal static readonly Scene[] ArmyPool = { ShootingRange, DrillGround, MotorPool };

        // ── 공장·부두 ──


        internal static readonly Scene Construction = new Scene("공사장", 22, 17, m =>
        {
            Soil(m, -9.5f, -7, 9.5f, 7);
            Put(m, K.Excavator, 40, -4.4f, 1.4f); Put(m, K.PipeStack, 90, 4.6f, 4.6f); Put(m, K.CableReel, 0, 7.6f, -0.6f, 7.6f, -2.4f); Put(m, K.PalletStack, 0, 4.4f, -1, 4.6f, -3); Put(m, K.Generator, 0, 0.4f, -5.4f); Put(m, K.Sandbags, 0, -5, -5.6f);
            Put(m, K.WireFence, 0, -8, 7.8f, -3.9f, 7.8f, 0.2f, 7.8f, 4.3f, 7.8f, 8.4f, 7.8f); Put(m, K.WireFence, 90, -10.2f, 5, -10.2f, 0.9f, 10.4f, 5, 10.4f, 0.9f); Put(m, K.RoadSign, 0, -8.6f, -7.6f);
            Loot(m, ContainerKind.Weapons, 8, 2, 0.6f); Loot(m, ContainerKind.Junk, 2, -2.6f, 0.6f); Foe(m, 1, 1, -8, -3);
        });
        internal static readonly Scene PipeYard = new Scene("관 적치장", 18, 14, m =>
        {
            Pad(m, -8, -6, 8, 6);
            Put(m, K.PipeStack, 0, -5.8f, 2, -1.6f, 2); Put(m, K.PipeStack, 90, 4.6f, 3.4f, 4.6f, -0.4f); Put(m, K.Forklift, 150, -1.6f, -3.8f); Put(m, K.CableReel, 90, -6.6f, -4, -5, -4.2f); Put(m, K.Barrier, 0, 5.4f, -4.6f);
            Loot(m, ContainerKind.Junk, 2.4f, -4.6f, 0.6f); Foe(m, 1, -2.4f);
        });
        internal static readonly Scene PalletYard = new Scene("짐 부리는 터", 18, 13, m =>
        {
            Pad(m, -8, -5.5f, 8, 5.5f);
            Put(m, K.PalletStack, 0, -6.8f, 4, -5, 4.2f, -6.6f, 2, -0.6f, 4.2f, 1.2f, 4); Put(m, K.Boxes, 0, 3.4f, 4.2f, 5.2f, 4, 6.8f, 1); Put(m, K.Truck, 90, 1, 0.4f); Put(m, K.Forklift, 60, -5.2f, -2.6f); Put(m, K.Dumpster, 0, 6, -4.4f);
            Loot(m, ContainerKind.Weapons, -3.2f, 4.4f, 0.55f); Loot(m, ContainerKind.Junk, 3.4f, -4.4f, 0.55f); Foe(m, 0, -3);
        });
        internal static readonly Scene TruckPark = new Scene("화물차 대기소", 20, 13, m =>
        {
            Pad(m, -9, -5.5f, 9, 5.5f);
            Put(m, K.Truck, 0, -6.8f, 1, -2.8f, 1.2f); Put(m, K.Truck, 180, 1.4f, 0.8f); Put(m, K.Generator, 90, 5.4f, 3.4f); Put(m, K.CableReel, 0, 7.6f, 3.6f); Put(m, K.PowerBox, 0, 7.4f, 0.4f); Put(m, K.PhoneBooth, 0, 5, -4);
            Loot(m, ContainerKind.Weapons, -0.8f, 4.6f, 0.55f); Loot(m, ContainerKind.Junk, 7.8f, -4, 0.5f); Foe(m, 3.8f, -1, -4.8f, -4.4f);
        });
        internal static readonly Scene ScrapHeap = new Scene("고철 더미", 18, 19, m =>
        {
            Soil(m, -8, -6, 8, 6);
            Put(m, K.Car, 70, -5, 3.6f, 0.4f, 4.2f); Put(m, K.Car, 20, -6, -1.6f, 6.4f, 2.6f); Put(m, K.Bus, 95, 1.4f, -3.8f); Put(m, K.CableReel, 0, 3.4f, 1); Put(m, K.Tank, 0, -1.8f, 0.6f); Put(m, K.PipeStack, 90, 3.6f, 7.6f);
            Loot(m, ContainerKind.Junk, -3.6f, -0.8f, 0.7f); Loot(m, ContainerKind.Junk, 6.6f, -1, 0.6f); Foe(m, 1.2f, 1.6f);
        });
        internal static readonly Scene Substation = new Scene("변전 설비", 15, 13, m =>
        {
            Pad(m, -5, -4, 5, 4);
            Put(m, K.PowerBox, 0, -3.4f, 2, -0.8f, 2, 1.8f, 2); Put(m, K.PowerBox, 90, 3.8f, -0.8f); Put(m, K.Generator, 0, -2.6f, -1.8f);
            Put(m, K.WireFence, 0, -4.1f, 4.8f, 0, 4.8f, 4.1f, 4.8f, -4.1f, -4.8f, 4.1f, -4.8f); Put(m, K.WireFence, 90, -6.3f, 2.6f, -6.3f, -1.6f, 6.3f, 2.6f, 6.3f, -1.6f);
            Loot(m, ContainerKind.Weapons, 4.2f, 3.2f, 0.6f); Foe(m, 0.6f, -1.6f);
        });
        internal static readonly Scene WaterWorks = new Scene("급수탑", 16, 13, m =>
        {
            Soil(m, -6.5f, -5, 6.5f, 5);
            Put(m, K.WaterTower, 0, -2.4f, 1); Put(m, K.PowerBox, 0, 3, 3.4f); Put(m, K.PipeStack, 0, 5, -0.6f); Put(m, K.WireFence, 0, -4.4f, 5.6f, -0.3f, 5.6f, 3.8f, 5.6f); Put(m, K.WireFence, 90, -7, 3.2f, -7, -0.9f);
            Loot(m, ContainerKind.Junk, -5, -3.8f, 0.6f); Foe(m, 1.4f, -2.6f);
        });
        internal static readonly Scene RadioMast = new Scene("송신탑", 16, 13, m =>
        {
            Pad(m, -5.5f, -4.5f, 5.5f, 4.5f);
            Put(m, K.RadioTower, 0, -2.4f, 0.8f); Put(m, K.PowerBox, 90, 4, 2.6f); Put(m, K.Generator, 90, 4.2f, -0.6f); Put(m, K.Sandbags, 0, 1.6f, -3.6f); Put(m, K.WireFence, 0, -4, 5.4f, 0.1f, 5.4f, 4.2f, 5.4f); Put(m, K.WireFence, 90, -6.4f, 3, -6.4f, -1.1f);
            Loot(m, ContainerKind.Weapons, 1.4f, 3.4f, 0.6f); Foe(m, 1.2f, -0.6f);
        });

        // ── 들과 숲 ──

        internal static readonly Scene HunterCamp = new Scene("사냥꾼 야영지", 17, 15, m =>
        {
            Put(m, K.Campfire, 0, 0, 0); Put(m, K.Tent, 40, -5, 3.4f); Put(m, K.Tent, 320, 4.6f, 3.6f); Put(m, K.FallenTree, 0, 0, -2.8f); Put(m, K.LogPile, 90, -5.4f, -2.6f); Put(m, K.ClothesLine, 70, 5.6f, -2.4f); Put(m, K.Table, 0, 0.6f, 4.4f);
            Loot(m, ContainerKind.Weapons, -2, 5, 0.6f); Loot(m, ContainerKind.Junk, -3, -4.6f, 0.5f); Foe(m, 2.4f, 0.6f);
        });
        internal static readonly Scene LogYard = new Scene("벌목터", 20, 17, m =>
        {
            Soil(m, -8.5f, -6, 8.5f, 6);
            Put(m, K.LogPile, 0, -6, 4.4f, -1.4f, 4.4f, -6, 1.8f, -1.4f, 1.8f); Put(m, K.Tractor, 60, 5.4f, 3); Put(m, K.FallenTree, 25, 2.4f, -3.6f); Put(m, K.Workbench, 0, -6.4f, -4); Put(m, K.Truck, 90, -1.6f, -6.9f);
            Loot(m, ContainerKind.Junk, 7.2f, -1.6f, 0.6f); Foe(m, 1.8f, -0.4f, -4, -1.4f);
        });
        internal static readonly Scene Ruin = new Scene("무너진 집터", 17, 15, m =>
        {
            Pad(m, -5.5f, -4.5f, 5.5f, 4.5f);
            Put(m, K.GardenWall, 0, -3.8f, 4.7f, 0.4f, 4.7f, -3.6f, -4.7f); Put(m, K.GardenWall, 90, -5.9f, 2.4f, -5.9f, -2.4f, 5.9f, 2.4f); Put(m, K.Well, 0, 4.4f, -6); Put(m, K.Kitchen, 0, -3, 3.8f); Put(m, K.Bathtub, 70, 3.6f, 2.8f); Put(m, K.Bed, 90, -4, -0.4f); Put(m, K.Rock, 0, 1.6f, -3);
            Loot(m, ContainerKind.Junk, 0.8f, 3.6f, 0.65f); Loot(m, ContainerKind.Medical, -4.8f, -3.4f, 0.45f); Foe(m, 0, 0.6f);
        });
        internal static readonly Scene StandingStones = new Scene("선돌", 18, 18, m =>
        {
            for (int i = 0; i < 7; i++) { double a = i * Math.PI * 2 / 7; Put(m, K.Rock, i * 50, (float)Math.Round(Math.Cos(a) * 6.4, 1), (float)Math.Round(Math.Sin(a) * 6.4, 1)); }
            Put(m, K.Statue, 0, 0, 0); Put(m, K.StoneLantern, 0, 2.6f, 2.6f, -2.6f, -2.6f, 2.6f, -2.6f, -2.6f, 2.6f);
            Loot(m, ContainerKind.Medical, 0, 2.4f, 0.55f); Foe(m, 0, -3.4f);
        });
        internal static readonly Scene Outpost = new Scene("초소", 19, 15, m =>
        {
            Put(m, K.WatchTower, 0, -5, 3.4f); Put(m, K.Tent, 90, 0.4f, 4); Put(m, K.Sandbags, 0, -4, -3.4f, -1, -3.4f, 4, -3.4f); Put(m, K.Sandbags, 90, 6, -1.4f, 6, 1.6f); Put(m, K.BarbedWire, 0, -5.6f, -5.6f, -2, -5.6f, 1.6f, -5.6f, 5.2f, -5.6f); Put(m, K.Generator, 0, 5, 4.6f); Put(m, K.Table, 0, 2.6f, 0.4f);
            Loot(m, ContainerKind.Weapons, 4.4f, 1.8f, 0.7f); Loot(m, ContainerKind.Medical, -2.2f, 1.2f, 0.45f); Foe(m, 0, -1.4f, -5.6f, 0, 3.4f, 6);
        });
        internal static readonly Scene TruckWreck = new Scene("멈춘 화물차", 15, 12, m =>
        {
            Put(m, K.Truck, 200, 0, 1.6f); Put(m, K.Boxes, 30, 3, -1.4f, -3, 2.6f); Put(m, K.PalletStack, 20, 3.2f, 2.8f); Put(m, K.FallenTree, 80, -5, -1); Put(m, K.CableReel, 0, 1, -3.8f);
            Loot(m, ContainerKind.Weapons, -3.3f, -2.4f, 0.6f); Loot(m, ContainerKind.Junk, 4.8f, 0.6f, 0.5f); Foe(m, -1, -4);
        });
        internal static readonly Scene HayField = new Scene("건초 밭", 26, 18, m =>
        {
            m.NoTrees.Add(new PlanRoad(-12, -8, 12, 8));
            Put(m, K.HayBale, 10, -9, 5, -3, 5.6f, 3, 4.8f); Put(m, K.HayBale, 100, -8.4f, -1, -1.6f, -1.6f, 4.4f, -1); Put(m, K.HayBale, 60, -6, -6, 1, -6.4f); Put(m, K.Tractor, 110, 8.4f, 2); Put(m, K.Scarecrow, 0, 1, 1.8f); Put(m, K.Shed, 180, 9, -5); Put(m, K.PicketFence, 0, -9, 8, -4.9f, 8, -0.8f, 8, 5.4f, 8, 9.5f, 8);
            Loot(m, ContainerKind.Junk, 6.4f, -5.4f, 0.6f); Foe(m, -4, 2, 5.4f, 1.6f);
        });
        internal static readonly Scene Shrine = new Scene("돌등 사당", 13, 13, m =>
        {
            Pad(m, -1.4f, -6, 1.4f, 2); Put(m, K.Statue, 0, 0, 3.6f); Put(m, K.StoneLantern, 0, -2.2f, -4.6f, 2.2f, -4.6f, -2.2f, -1.6f, 2.2f, -1.6f, -2.2f, 1.4f, 2.2f, 1.4f);
            Put(m, K.Hedge, 90, -4.8f, 3, -4.8f, -1.2f, 4.8f, 3, 4.8f, -1.2f); Put(m, K.Hedge, 0, -2.4f, 5.7f, 2.4f, 5.7f);
            Loot(m, ContainerKind.Medical, 2.6f, 3.8f, 0.55f); Foe(m, 0, -2.6f);
        });
        internal static readonly Scene Graves = new Scene("작은 묘지", 16, 13, m =>
        {
            for (int i = 0; i < 4; i++) Put(m, K.Grave, 0, -4.8f + i * 3.2f, 2.6f, -4.8f + i * 3.2f, -0.6f); Put(m, K.Statue, 0, 0, -4); Put(m, K.PicketFence, 0, -4.2f, 5, -0.1f, 5, 4, 5); Put(m, K.PicketFence, 90, -6.8f, 2.8f, -6.8f, -1.3f, 6.8f, 2.8f, 6.8f, -1.3f); Put(m, K.StoneLantern, 0, -3.4f, -4, 3.4f, -4);
            Loot(m, ContainerKind.Junk, 5.4f, 4, 0.45f); Foe(m, 0, 1);
        });

        // ── 눈밭 ──

        internal static readonly Scene SnowmenYard = new Scene("눈사람 마당", 14, 12, m =>
        {
            Put(m, K.Snowman, 0, -3.4f, 2, 0, 3.4f, 3.6f, 1.8f); Put(m, K.Snowman, 40, -1.4f, -2.2f); Put(m, K.SnowPile, 20, 5, -2.4f); Put(m, K.SnowPile, 90, -5.6f, -1.6f); Put(m, K.Bench, 0, 2, -3.8f); Put(m, K.PicketFence, 0, -2.1f, 5.2f, 2.1f, 5.2f);
            Loot(m, ContainerKind.Junk, 1.6f, 0.4f, 0.55f); Foe(m, -0.4f, 0.4f);
        });
        internal static readonly Scene SledPark = new Scene("눈썰매차 대기소", 17, 12, m =>
        {
            Put(m, K.Snowmobile, 0, -6, 2.4f, -4, 2.6f, -2, 2.4f); Put(m, K.Snowmobile, 70, 3.4f, -2.6f); Put(m, K.Shed, 180, 5, 3.4f); Put(m, K.PalletStack, 0, 2, 3.6f); Put(m, K.Generator, 90, 7, -0.4f); Put(m, K.SnowPile, 10, -5, -3); Put(m, K.RoadSign, 0, 0.2f, 4.4f);
            Loot(m, ContainerKind.Weapons, 2.4f, 1.4f, 0.55f); Foe(m, 0, -0.6f);
        });
        internal static readonly Scene PlowPark = new Scene("제설차 자리", 17, 13, m =>
        {
            Pad(m, -7, -5, 7, 5);
            Put(m, K.SnowPlow, 0, -5, 0.4f); Put(m, K.SnowPlow, 180, -0.6f, 0.2f); Put(m, K.SnowPile, 0, 3f, 4, 6, 3.4f); Put(m, K.SnowPile, 90, 6.6f, 0.4f); Put(m, K.CableReel, 0, 3.4f, 0.4f); Put(m, K.Barrier, 0, 4.4f, -3.6f);
            Loot(m, ContainerKind.Junk, 2.4f, -1.8f, 0.6f); Foe(m, 2, 2);
        });
        internal static readonly Scene ColdCamp = new Scene("얼어붙은 야영지", 17, 14, m =>
        {
            Put(m, K.Campfire, 0, 0, 0); Put(m, K.Tent, 30, -5, 3); Put(m, K.Tent, 330, 4.8f, 3.2f); Put(m, K.Snowmobile, 120, -5, -2.8f); Put(m, K.LogPile, 0, 2.4f, -3.4f); Put(m, K.SnowPile, 0, 0, 5); Put(m, K.SnowPile, 80, 6.8f, -1.6f);
            Loot(m, ContainerKind.Weapons, -2, 3.4f, 0.55f); Loot(m, ContainerKind.Medical, 2.6f, 1.2f, 0.45f); Foe(m, -2, -1.4f);
        });
        internal static readonly Scene FlightLine = new Scene("비행기 세우는 곳", 24, 13, m =>
        {
            Pad(m, -11.5f, -6, 11.5f, 6);
            Put(m, K.SmallPlane, 0, -5.6f, 0.6f); Put(m, K.SmallPlane, 180, 5.6f, 0.4f); Put(m, K.LuggageCart, 20, 0, -1.6f); Put(m, K.Generator, 0, 0, 3.4f); Put(m, K.SnowPile, 0, 9.6f, -4); Put(m, K.Barrier, 90, -10.4f, -2.4f);
            Loot(m, ContainerKind.Weapons, 1.8f, 4.6f, 0.55f); Loot(m, ContainerKind.Junk, -2, 1.6f, 0.5f); Foe(m, 0.4f, 0.8f, -9, 3);
        });

        internal static readonly Scene FishCamp = new Scene("고기잡이 터", 20, 16, m =>
        {
            Soil(m, -8, -5, 8, 5);
            Put(m, K.FishRack, 0, -5, 5.6f, 0, 5.6f, 5, 5.6f); Put(m, K.Boat, 70, -4.6f, -4.4f); Put(m, K.Airboat, 200, 5.6f, -4); Put(m, K.Table, 0, 0.4f, 1.6f); Put(m, K.Campfire, 0, -5, 0.8f); Put(m, K.Boxes, 0, 6.6f, 1.8f); Put(m, K.Bench, 0, -5, 3.2f);
            Loot(m, ContainerKind.Junk, 3.2f, 1.8f, 0.7f); Loot(m, ContainerKind.Medical, -8.6f, 2, 0.4f); Foe(m, 1.4f, -1.6f, -7.4f, -0.6f);
        });
        internal static readonly Scene HutRow = new Scene("물가 덕집", 22, 15, m =>
        {
            Put(m, K.StiltHut, 0, -7, 2.6f, 7, 2.6f); Put(m, K.FishRack, 90, 0, 3); Put(m, K.Boat, 90, -5, -5.2f); Put(m, K.Boxes, 0, 1.4f, -1.6f, 9, -4.4f); Put(m, K.Campfire, 0, 4.2f, -4);
            Loot(m, ContainerKind.Weapons, -1.2f, 6, 0.4f); Loot(m, ContainerKind.Junk, 0.2f, -5.6f, 0.6f); Foe(m, 1.8f, -6.2f, -10, -3);
        });
        internal static readonly Scene Apiary = new Scene("양봉장", 16, 12, m =>
        {
            Put(m, K.Beehive, 0, -5.6f, 3.4f, -3.2f, 3.7f, -0.8f, 3.4f); Put(m, K.Beehive, 8, -4.4f, 0.8f, -2f, 1f, 0.4f, 0.7f); Put(m, K.Beehive, 350, -5.4f, -1.9f, -3f, -1.7f);
            Put(m, K.Shed, 90, 6, 3.2f); Put(m, K.Workbench, 90, 6.4f, -0.4f); Put(m, K.Boxes, 0, 4.4f, -3); Put(m, K.PicketFence, 0, -5, 5.2f, -0.9f, 5.2f, -5, -4.8f, -0.9f, -4.8f); Put(m, K.PicketFence, 90, -7.4f, 3, -7.4f, -1.1f);
            Loot(m, ContainerKind.Medical, 3.4f, 4.4f, 0.7f); Loot(m, ContainerKind.Junk, 6, -3.2f, 0.5f); Foe(m, 2.6f, -0.6f);
        });
        internal static readonly Scene RockDen = new Scene("바위 은신처", 18, 15, m =>
        {
            Put(m, K.Rock, 10, -5.6f, 4, 5.4f, 3.6f); Put(m, K.Rock, 35, -5.8f, -2.6f, 5.8f, -3); Put(m, K.FallenTree, 4, 0, 5.8f); Put(m, K.Campfire, 0, 0, 0.6f); Put(m, K.Boxes, 0, -2.4f, 3.4f, 2.6f, 3.6f); Put(m, K.LogPile, 0, 0, -5.4f); Put(m, K.CableReel, 0, 2.8f, -1.6f);
            Loot(m, ContainerKind.Weapons, 0, 3.6f, 0.7f); Loot(m, ContainerKind.Medical, -2.6f, -1.8f, 0.5f); Foe(m, 1.6f, -2.8f, -1.8f, 0.8f);
        });
        internal static readonly Scene OldWell = new Scene("옛 우물터", 16, 14, m =>
        {
            Put(m, K.Well, 0, 0, 0); Put(m, K.BrokenWall, 0, -4, 5.2f, 2.4f, 5.4f); Put(m, K.BrokenWall, 90, -6.6f, 0.4f); Put(m, K.StoneLantern, 0, -2.6f, -2.6f, 2.6f, -2.6f, 2.6f, 2.4f); Put(m, K.Bench, 90, 5.4f, 0); Put(m, K.StoneBlocks, 15, 4.6f, -4.6f); Put(m, K.Planter, 0, -5, -4.4f, -3.4f, -5);
            Loot(m, ContainerKind.Medical, -4.6f, 3, 0.6f); Loot(m, ContainerKind.Junk, 5.6f, 3, 0.5f); Foe(m, 0.4f, -3.6f);
        });
        internal static readonly Scene Trench = new Scene("숲 참호", 19, 14, m =>
        {
            Soil(m, -7, -2.4f, 7, 2.2f);
            Put(m, K.Sandbags, 0, -5.4f, 3.2f, -2.6f, 3.2f, 0.2f, 3.2f, 3, 3.2f, 5.8f, 3.2f); Put(m, K.Sandbags, 90, -7.8f, 0.6f, 7.8f, 0.6f); Put(m, K.BarbedWire, 0, -5, 5.8f, -1.4f, 5.8f, 2.2f, 5.8f, 5.8f, 5.8f); Put(m, K.Tent, 90, -4.6f, -4.8f); Put(m, K.Generator, 0, 0, -4.6f); Put(m, K.Table, 0, 2.6f, 0.4f); Put(m, K.Boxes, 0, 5.6f, -4.4f, -5.6f, 0.4f);
            Loot(m, ContainerKind.Weapons, 4.8f, 0.8f, 0.8f); Loot(m, ContainerKind.Medical, 3.2f, -4.4f, 0.5f); Foe(m, -2, 1.4f, 0.8f, -0.8f, -7.6f, -2.6f);
        });
        internal static readonly Scene Mushrooms = new Scene("버섯 말리는 곳", 16, 13, m =>
        {
            Put(m, K.FishRack, 0, -4.6f, 3.6f, -0.4f, 3.8f); Put(m, K.FishRack, 0, -4.4f, 0.8f); Put(m, K.Shed, 90, 5.6f, 2.6f); Put(m, K.PicnicTable, 0, 0.6f, 0); Put(m, K.GardenBed, 0, -4.4f, -3.2f, -0.6f, -3.4f); Put(m, K.LogPile, 90, 6, -2.6f); Put(m, K.Boxes, 0, 3, 3.8f); Put(m, K.StoneLantern, 0, 3, -4.4f);
            Loot(m, ContainerKind.Medical, 3.2f, 1.6f, 0.7f); Loot(m, ContainerKind.Junk, -6.8f, -1, 0.5f); Foe(m, -1.6f, -1.4f);
        });
        internal static readonly Scene DollScraps = new Scene("버려진 인형 무더기", 16, 12, m =>
        {
            Put(m, K.DollPile, 20, -4.4f, 2.6f); Put(m, K.DollPile, 90, 4.6f, -1.4f); Put(m, K.Dumpster, 0, 0.6f, 4.2f); Put(m, K.Boxes, 0, 3.4f, 3.6f, -1.4f, -3.8f); Put(m, K.PalletStack, 0, -5.4f, -2.8f); Put(m, K.Mannequin, 40, 0.4f, 0.8f, 6.4f, 2.4f);
            Loot(m, ContainerKind.Junk, 1.4f, -4, 0.7f); Loot(m, ContainerKind.Medical, -6.8f, -0.4f, 0.5f); Foe(m, -1.4f, -0.8f);
        });
        // ── 누가 하다 만 일 ──

        internal static readonly Scene MovingDay = new Scene("이삿짐", 18, 13, m =>
        {
            Put(m, K.Truck, 84, -4, 3.6f); Put(m, K.Sofa, 20, 2.4f, 3.8f); Put(m, K.Wardrobe, 0, 5.4f, 5); Put(m, K.Television, 340, 2, 0.8f); Put(m, K.Piano, 200, 5.8f, 1.6f); Put(m, K.Bed, 70, -2, -1.6f); Put(m, K.Boxes, 10, -6.4f, 0.4f, 0.8f, -2.6f, 7.4f, -1); Put(m, K.Washer, 0, 3.4f, -2.2f);
            Put(m, K.GrandClock, 0, 7.6f, 4.8f); Put(m, K.Crib, 30, -5.6f, -3); Put(m, K.Table, 0, 4.8f, -4.4f); Put(m, K.Planter, 0, 0.4f, -5);
            Loot(m, ContainerKind.Junk, -0.2f, 1.2f, 0.7f); Loot(m, ContainerKind.Medical, 7.4f, -3.6f, 0.5f); Foe(m, -3.6f, 0.4f, 2.4f, -4);
        });
        internal static readonly Scene YardCinema = new Scene("마당 영화관", 16, 14, m =>
        {
            m.NoTrees.Add(new PlanRoad(-7, -6, 7, 6));
            Put(m, K.BrokenWall, 0, 0, 5.8f); Put(m, K.Television, 0, 0, 4.6f); Put(m, K.Generator, 0, 5.4f, 4.6f); Put(m, K.CableReel, 0, 3, 4.8f);
            Put(m, K.Sofa, 180, -2.6f, 0.4f, 2.6f, 0.4f); Put(m, K.Bench, 180, -4.4f, -2.2f, 0, -2.4f, 4.4f, -2.2f); Put(m, K.Mannequin, 0, -5.8f, 1.4f, 5.6f, 0.6f, 1.6f, -3.6f); Put(m, K.StoneLantern, 0, -6.8f, 4, 6.8f, -4.6f); Put(m, K.Stall, 180, -4.4f, -5.2f);
            Loot(m, ContainerKind.Junk, -4.6f, 4.4f, 0.6f); Foe(m, 0, 2.4f, 4, -4.2f);
        });
        internal static readonly Scene ArcadeCorner = new Scene("길가 오락기", 13, 9, m =>
        {
            Mark(m, MarkLook.Dark, -5.4f, -3.2f, 5.4f, 3.4f); Put(m, K.Arcade, 0, -4, 2.8f, -2.8f, 2.8f, -1.6f, 2.8f, -0.4f, 2.8f); Put(m, K.Vending, 0, 1.6f, 2.8f); Put(m, K.Generator, 0, 4, 2.6f);
            Put(m, K.Bench, 180, -2.6f, -0.2f); Put(m, K.Billiard, 90, 3, -1); Put(m, K.Dumpster, 0, -4, -2.6f); Put(m, K.Planter, 0, 5.4f, 0.6f);
            Loot(m, ContainerKind.Junk, 0.4f, -2.6f, 0.6f); Foe(m, 0.2f, 0.8f);
        });
        internal static readonly Scene YardSchool = new Scene("인형들의 교실", 15, 13, m =>
        {
            Mark(m, MarkLook.Tile, -5.6f, -5, 5.6f, 5); Put(m, K.Screen, 0, -1.4f, 4.4f, 1.4f, 4.4f); Put(m, K.Desk, 0, 0, 2.8f); Put(m, K.Mannequin, 180, 2.2f, 3.2f);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) { Put(m, K.SchoolDesk, 0, -4.5f + i * 3, 0.4f - k * 2.2f); if ((i * 2 + k) % 3 != 1) Put(m, K.Mannequin, 0, -4.5f + i * 3 + 0.85f, 0.2f - k * 2.2f); }
            Put(m, K.Bookshelf, 90, -6.4f, 2.6f); Put(m, K.StoneLantern, 0, 6.4f, 4.4f, -6.4f, -4.8f);
            Loot(m, ContainerKind.Medical, -4, 4.2f, 0.6f); Foe(m, 0, 1.6f, 6.4f, -1);
        });
        internal static readonly Scene WeldYard = new Scene("용접 작업장", 18, 13, m =>
        {
            Pad(m, -8, -5.5f, 8, 5.5f); Put(m, K.PipeStack, 90, -4.7f, 3.6f); Put(m, K.Workbench, 0, 1.4f, 4.4f, 4.2f, 4.4f); Put(m, K.Tank, 0, 6.6f, 3.6f); Put(m, K.Car, 96, -4.6f, -1.6f); Put(m, K.Generator, 0, 0.6f, 1.4f); Put(m, K.CableReel, 0, 3, 1); Put(m, K.WireFence, 0, -4, -5, 0.4f, -5);
            Put(m, K.Press, 0, 5, -2.6f); Put(m, K.Boxes, 0, 0.6f, -2.2f); Put(m, K.PalletStack, 0, 7.2f, 0); Mark(m, MarkLook.Dark, -1, -1, 3.4f, 0.4f);
            Loot(m, ContainerKind.Weapons, -0.8f, 4.4f, 0.5f); Loot(m, ContainerKind.Junk, 2.2f, -4, 0.6f); Foe(m, 2, -0.6f, -7, 0.8f);
        });
        internal static readonly Scene BreakYard = new Scene("일꾼 쉼터", 14, 11, m =>
        {
            Pad(m, -6, -4.4f, 6, 4.4f); Put(m, K.Vending, 0, -4.8f, 3.6f, -3.4f, 3.6f); Put(m, K.PicnicTable, 0, -2.6f, 0, 1.4f, 0.4f); Put(m, K.Hoop, 0, 4.8f, 3.6f); Put(m, K.Locker, 0, 0, 3.8f); Put(m, K.Bench, 90, 5.4f, -1); Put(m, K.Dumpster, 0, -4.2f, -3.4f); Put(m, K.Planter, 0, 5.2f, -3.8f, -5.4f, 0.8f); Put(m, K.Hydrant, 0, 2.6f, -4);
            Loot(m, ContainerKind.Junk, 1.8f, 3.6f, 0.6f); Loot(m, ContainerKind.Medical, 0, -3.6f, 0.45f); Foe(m, 3.4f, 1.6f, -0.6f, -2);
        });
        internal static readonly Scene DrumLeak = new Scene("새는 저장통", 16, 13, m =>
        {
            Pad(m, -7, -5.5f, 7, 5.5f); Mark(m, MarkLook.Dark, -4.6f, -2, 3, 1.6f); Mark(m, MarkLook.Dark, -1.6f, -4.2f, 1.6f, -2); Outline(m, MarkLook.Yellow, -6.4f, -5, 6.4f, 5, 0.12f);
            Put(m, K.Tank, 0, -4, 3, 0, 3.2f); Put(m, K.PipeStack, 0, 4.8f, 1.2f); Put(m, K.Sandbags, 0, -4.6f, -3, 3.4f, -3.4f); Put(m, K.Barrier, 40, -5.8f, -0.6f); Put(m, K.PowerBox, 0, 1.4f, -0.2f); Put(m, K.Excavator, 100, 1.4f, -6);
            Loot(m, ContainerKind.Medical, 2.2f, 4.4f, 0.6f); Loot(m, ContainerKind.Junk, -6.2f, -4.4f, 0.5f); Foe(m, -2, 0, 5.6f, -3.2f);
        });

        // ── 물가와 눈밭의 일터 ──

        internal static readonly Scene RaftYard = new Scene("뗏목 만드는 곳", 18, 14, m =>
        {
            Soil(m, -7.4f, -5, 7.4f, 5); Put(m, K.LogPile, 0, -5, 4.4f, 0, 4.6f); Put(m, K.LogPile, 90, 7, 2); Put(m, K.Boat, 80, -3.6f, -0.4f); Put(m, K.Workbench, 0, 3, 1.6f); Put(m, K.Campfire, 0, 2.6f, -2); Put(m, K.FishRack, 0, -3, -4.6f); Put(m, K.StoneLantern, 0, 4.8f, 4.8f); Put(m, K.Boxes, 0, 5.4f, -3.4f);
            Loot(m, ContainerKind.Junk, 3.8f, 4.6f, 0.6f); Loot(m, ContainerKind.Weapons, 1.6f, -5, 0.45f); Foe(m, 0.8f, 0.4f, 4.4f, -1);
        });
        internal static readonly Scene HerbHut = new Scene("약초꾼의 움막", 16, 13, m =>
        {
            Put(m, K.Shed, 0, -5, 3.8f); Put(m, K.GardenBed, 0, 0, 3.8f, 3.8f, 3.8f, 0, 1.4f, 3.8f, 1.4f); Put(m, K.ClothesLine, 0, -4, 0); Put(m, K.Campfire, 0, -3.4f, -2.8f); Put(m, K.Table, 0, 0.2f, -1.6f); Put(m, K.PicketFence, 0, -5.2f, -5.4f, 5.2f, -5.4f); Put(m, K.PicketFence, 90, 7.4f, 2.6f, 7.4f, -1.8f); Put(m, K.Scarecrow, 0, 6.2f, 5); Put(m, K.StoneLantern, 0, 2, -5);
            Loot(m, ContainerKind.Medical, -6.8f, 1.4f, 0.8f); Loot(m, ContainerKind.Medical, 5.4f, -3.4f, 0.5f); Foe(m, -1.4f, -4, 2.8f, -2.6f);
        });
        internal static readonly Scene LanternRing = new Scene("등불 기도터", 14, 14, m =>
        {
            for (int i = 0; i < 8; i++) { double a = Math.PI * (i + 0.5) / 4; Put(m, K.StoneLantern, 0, 5.4f * (float)Math.Cos(a), 5.4f * (float)Math.Sin(a)); }
            Put(m, K.Statue, 0, 0, 1); Put(m, K.Bench, 0, -2.2f, -2.4f, 2.2f, -2.4f); Put(m, K.Mannequin, 0, -1, -1.2f, 1, -1.4f, 3, 0.2f); Put(m, K.Planter, 0, -1.8f, 2.4f, 1.8f, 2.4f);
            Loot(m, ContainerKind.Medical, 0, 3.4f, 0.6f); Foe(m, 0, -4, -3.6f, 1.4f);
        });
        internal static readonly Scene SnowFort = new Scene("눈싸움 요새", 20, 14, m =>
        {
            m.NoTrees.Add(new PlanRoad(-9, -6, 9, 6));   // 두 진지 사이가 서로 보여야 한다
            foreach (float s in new[] { -1f, 1f }) { Put(m, K.SnowPile, 90, s * 6, -2.8f, s * 6, 0, s * 6, 2.8f); Put(m, K.SnowPile, 0, s * 8.3f, 4.5f, s * 8.3f, -4.5f); Put(m, K.Snowman, s < 0f ? 90 : 270, s * 8, 1.4f); Put(m, K.Flagpole, 0, s * 8.6f, -1.6f); }
            Put(m, K.SnowPile, 20, -1.6f, 2.4f); Put(m, K.SnowPile, 340, 1.8f, -2.6f); Put(m, K.Boxes, 0, 0.6f, 5.4f);
            Loot(m, ContainerKind.Weapons, -7.6f, -2.2f, 0.6f); Loot(m, ContainerKind.Junk, 7.6f, 2.8f, 0.6f); Foe(m, -3.4f, 0, 3.6f, 0.6f);
        });
        internal static readonly Scene IceCutters = new Scene("얼음 캐는 곳", 18, 13, m =>
        {
            Put(m, K.StoneBlocks, 0, -5.4f, 4, -1, 4.2f); Put(m, K.StoneBlocks, 90, 6, 2.4f); Put(m, K.Snowmobile, 70, 1.8f, 0.8f); Put(m, K.PalletStack, 0, -6.6f, 0.4f, -4.8f, 0.6f); Put(m, K.Workbench, 0, 3.4f, 5); Put(m, K.Tent, 10, -5, -3.2f); Put(m, K.Campfire, 0, -1, -2.4f); Put(m, K.Generator, 0, 5.4f, -3.6f); Put(m, K.CableReel, 0, 3, -4);
            Loot(m, ContainerKind.Junk, -7.8f, 1.9f, 0.6f); Loot(m, ContainerKind.Medical, -2, -5, 0.5f); Foe(m, -1.6f, 0.8f, 2.4f, -1.8f);
        });

        internal static readonly Scene[] MarshPool = Join(StoryScenes.Marsh, new[] { RaftYard, HerbHut, LanternRing, FishCamp, HutRow, HunterCamp, Ruin, Outpost, Shrine, Graves, RadioMast, StandingStones, TruckWreck, LogYard, FishCamp, HutRow, Checkpoint, AidPost, OldWell, Trench, Mushrooms });
        internal static readonly Scene[] ColdPool = Join(StoryScenes.Cold, new[] { SnowFort, IceCutters, BreakYard, WeldYard, SnowmenYard, SledPark, PlowPark, ColdCamp, FlightLine, TruckWreck, Outpost, RadioMast, Checkpoint, AidPost, PalletYard, TruckPark, Substation, WaterWorks, Construction });
        internal static readonly Scene[] ColdWildPool = Join(StoryScenes.ColdWild, new[] { SnowFort, IceCutters, LanternRing, ColdCamp, SledPark, SnowmenYard, Ruin, Outpost, TruckWreck, Shrine, LogYard, RadioMast, StandingStones, Graves, RockDen, OldWell, Trench });
        internal static readonly Scene[] TownPool = Join(StoryScenes.Town, new[] { MovingDay, YardCinema, ArcadeCorner, YardSchool, Basketball, Playground, Garden, Laundry, Picnic, SmallPark, Soccer, Market, Cafe, BillboardStop, BusWreck, Checkpoint, AidPost, Construction, Shrine });
        internal static readonly Scene[] IndustryPool = Join(StoryScenes.Industry, new[] { WeldYard, BreakYard, DrumLeak, MovingDay, Construction, PipeYard, PalletYard, TruckPark, ScrapHeap, Substation, WaterWorks, RadioMast, Checkpoint, BusWreck, BillboardStop, Basketball, Garden, Laundry, DollScraps });
        internal static readonly Scene[] QuayPool = Join(StoryScenes.Industry, new[] { WeldYard, BreakYard, DrumLeak, PipeYard, PalletYard, TruckPark, ScrapHeap, Substation, Checkpoint, DollScraps });
        internal static readonly Scene[] WildPool = Join(StoryScenes.Wild, new[] { HerbHut, LanternRing, YardSchool, HunterCamp, LogYard, Ruin, StandingStones, Outpost, TruckWreck, HayField, Shrine, Graves, RadioMast, Apiary, RockDen, OldWell, Trench, Mushrooms, DollScraps });
        internal static readonly Scene[] GardenPool = Join(StoryScenes.Garden, new[] { LanternRing, YardCinema, Picnic, SmallPark, Cafe, Shrine, Playground, Garden, Soccer, Market, StandingStones, Apiary });
        internal static readonly Scene[] CityGapPool = Join(StoryScenes.CityGap, new[] { ArcadeCorner, NewsStand, DeliveryBay, PocketGarden, Cafe });
        internal static readonly Scene[] CityPool = Join(StoryScenes.City, new[] { MovingDay, YardCinema, YardSchool, BackAlley, TentCity, StreetFront, BackAlley, Market, BillboardStop, BusWreck, Checkpoint, AidPost, Basketball, SmallPark, Construction, Playground, Substation, TruckPark, DollScraps });

        static Scene[] Join(Scene[] a, Scene[] b) { var l = new List<Scene>(a); l.AddRange(b); return l.ToArray(); }

        /// <summary>네모가 비어 있는지: 건물(둘레 2.5m)·길·철로·물·물건·이미 정한 자리를 피한다.</summary>
        internal static bool Empty(MapPlan m, float x0, float z0, float x1, float z1)
        {
            float lim = m.Half - 6f;
            if (x0 < -lim || z0 < -lim || x1 > lim || z1 > lim) return false;
            bool Over(PlanRoad r, float pad) => r.X0 - pad < x1 && r.X1 + pad > x0 && r.Z0 - pad < z1 && r.Z1 + pad > z0;
            if (m.Roads.Exists(r => Over(r, 2.2f)) || m.Rails.Exists(r => Over(r, 1f)) || m.Waters.Exists(r => Over(r, 2f)) || m.Ice.Exists(r => Over(r, 2f)) || m.Keep.Exists(r => Over(r, 0.5f))) return false;
            if (m.Buildings.Exists(b => b.X0 - 2.6f < x1 && b.X1 + 2.6f > x0 && b.Z0 - 2.6f < z1 && b.Z1 + 2.6f > z0)) return false;
            bool In(PlanPoint p, float r) => p.X > x0 - r && p.X < x1 + r && p.Z > z0 - r && p.Z < z1 + r;
            if (m.EliteSpots.Exists(p => In(p, 1f)) || m.EnemySpots.Exists(p => In(p, 0.6f)) || m.CacheSpots.Exists(p => In(p, 2f)) || m.RescueSpots.Exists(p => In(p, 2f)) || m.Lamps.Exists(p => In(p, 0.8f))) return false;
            if (m.Crates.Exists(c => In(new PlanPoint(c.X, c.Z), 1.2f)) || m.Exits.Exists(e => In(e.At, 6f)) || m.Spawns.Exists(s => In(s.At, 6f))) return false;
            return !m.Items.Exists(i =>
            {
                var (w, _, d) = PlanItem.SizeOf(i.Kind);
                return In(new PlanPoint(i.X, i.Z), Math.Max(w, d) * 0.5f + 1f);
            });
        }

        /// <summary>
        /// 구역을 step 간격으로 훑으며 빈 자리마다 장소를 하나씩 놓는다 (chance 의 확률). 같은 장소가 가까이 되풀이되지 않게 고른다.
        /// </summary>
        internal static int Fill(MapPlan m, Random rng, Scene[] pool, float x0, float z0, float x1, float z1, float step = 24f, int chance = 80)
        {
            var used = new List<(Scene s, PlanPoint at)>();
            for (float z = z0 + step * 0.5f; z < z1; z += step)
                for (float x = x0 + step * 0.5f; x < x1; x += step)
                {
                    if (rng.Next(100) >= chance) continue;
                    for (int tries = 0; tries < 9; tries++)
                    {
                        var s = pool[rng.Next(pool.Length)];
                        if (s == DollScraps && used.FindAll(u => u.s == s).Count >= 4) continue;   // 자주 보이면 무뎌진다
                        if (tries < 6 && used.FindAll(u => u.s == s).Count >= 5) continue;   // 덜 쓴 장소부터
                        int turns = rng.Next(4), sway = (int)(step * 0.35f);
                        float cx = (int)x + rng.Next(-sway, sway + 1), cz = (int)z + rng.Next(-sway, sway + 1);
                        float hw = (turns % 2 == 0 ? s.W : s.D) * 0.5f, hd = (turns % 2 == 0 ? s.D : s.W) * 0.5f;
                        var at = new PlanPoint(cx, cz);
                        if (cx - hw < x0 || cx + hw > x1 || cz - hd < z0 || cz + hd > z1) continue;
                        if (used.Exists(u => u.s == s && u.at.To(at) < 130f) || !Empty(m, cx - hw, cz - hd, cx + hw, cz + hd)) continue;
                        Place(m, s, cx, cz, turns);
                        used.Add((s, at));
                        break;
                    }
                }
            return used.Count;
        }

        /// <summary>콘크리트 산책로 양옆의 등과 의자, 화분. 의자는 길을 바라본다. 장소를 채우기 전에 부른다.</summary>
        internal static void Promenade(MapPlan m, float gap = 30f)
        {
            foreach (var r in m.Roads.ToArray())
            {
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                if (r.Asphalt || r.Dirt || Math.Min(w, d) > 5f || Math.Max(w, d) < 60f) continue;
                bool alongX = w > d;
                float from = alongX ? r.X0 : r.Z0, to = alongX ? r.X1 : r.Z1, low = alongX ? r.Z0 : r.X0, high = alongX ? r.Z1 : r.X1;
                int n = 0;
                for (float s = from + 8f; s < to - 6f; s += gap * 0.5f, n++)
                {
                    float side = n % 4 < 2 ? 1f : -1f, edge = side > 0 ? high : low;
                    PlanPoint At(float along, float off) => alongX ? new PlanPoint(along, edge + side * off) : new PlanPoint(edge + side * off, along);
                    if (n % 2 == 0)
                    {
                        var l = At(s, 0.9f);
                        if (Free(m, l.X, l.Z, 0.5f)) m.Lamps.Add(l);
                        continue;
                    }
                    var b = At(s, 1.1f);
                    if (!Free(m, b.X, b.Z, 1f)) continue;
                    m.Items.Add(new PlanItem(K.Bench, b.X, b.Z, alongX ? (side > 0 ? 0 : 180) : (side > 0 ? 90 : 270)));
                    foreach (float o in new[] { -1.9f, 1.9f }) { var p = At(s + o, 1.2f); if (Free(m, p.X, p.Z, 0.1f)) m.Items.Add(new PlanItem(K.Planter, p.X, p.Z)); }
                }
            }
        }

        static readonly PlanProp[] s_TownStreet = { K.Hydrant, K.Mailbox, K.Bench, K.RoadSign, K.PhoneBooth, K.Dumpster, K.BikeRack, K.Vending, K.Hydrant, K.PowerBox, K.BusStop, K.Planter };
        static readonly PlanProp[] s_WorkStreet = { K.Hydrant, K.RoadSign, K.PowerBox, K.Dumpster, K.PalletStack, K.CableReel, K.RoadSign, K.Bench, K.PhoneBooth, K.Barrier };

        /// <summary>
        /// 큰길가의 물건: 네거리마다 신호등과 표지판, 길을 따라 우체통·소화전·공중전화 따위. 길을 바라보게 놓는다.
        /// </summary>
        internal static void StreetFurniture(MapPlan m, Random rng, bool town, float gap = 26f, bool lights = true)
        {
            var pool = town ? s_TownStreet : s_WorkStreet;
            bool Main(PlanRoad r)
            {
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                return r.Asphalt && !r.Dirt && Math.Min(w, d) >= 5.5f && Math.Min(w, d) <= 14f && Math.Max(w, d) >= 60f;
            }
            bool TryPut(PlanProp k, float x, float z, float yaw)
            {
                var (w, _, d) = PlanItem.SizeOf(k);
                if (!Free(m, x, z, Math.Max(w, d) * 0.5f)) return false;
                m.Items.Add(new PlanItem(k, x, z, yaw));
                return true;
            }
            var main = m.Roads.FindAll(Main);
            if (lights)
                foreach (var a in main)
                    foreach (var b in main)
                    {
                        // a 는 동서, b 는 남북으로 뻗은 길
                        if (a.X1 - a.X0 < a.Z1 - a.Z0 || b.X1 - b.X0 > b.Z1 - b.Z0) continue;
                        if (a.X0 >= b.X1 || a.X1 <= b.X0 || a.Z0 >= b.Z1 || a.Z1 <= b.Z0) continue;
                        TryPut(K.TrafficLight, b.X1 + 0.9f, a.Z1 + 0.9f, 0); TryPut(K.TrafficLight, b.X0 - 0.9f, a.Z0 - 0.9f, 180);
                        TryPut(K.RoadSign, b.X0 - 0.9f, a.Z1 + 0.9f, 270); TryPut(K.RoadSign, b.X1 + 0.9f, a.Z0 - 0.9f, 90);
                    }
            int n = rng.Next(pool.Length);
            foreach (var r in main)
            {
                bool alongX = r.X1 - r.X0 > r.Z1 - r.Z0;
                float from = alongX ? r.X0 : r.Z0, to = alongX ? r.X1 : r.Z1;
                for (float s = from + 9f; s < to - 9f; s += gap)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        if (rng.Next(100) < 30) continue;
                        var k = pool[n++ % pool.Length];
                        float deep = PlanItem.SizeOf(k).d * 0.5f, wide = PlanItem.SizeOf(k).w * 0.5f;
                        float line = side < 0 ? (alongX ? r.Z0 : r.X0) : (alongX ? r.Z1 : r.X1);
                        float at = (float)Math.Round(s + rng.Next(-8, 9), 1), off = (float)Math.Round(line + side * (Math.Max(deep, wide) + 0.35f), 2);
                        TryPut(k, alongX ? at : off, alongX ? off : at, alongX ? (side > 0 ? 0 : 180) : (side > 0 ? 90 : 270));
                    }
            }
        }

        /// <summary>
        /// 건물의 문에서 가장 가까운 길까지 곧은 보행로를 낸다. 물건·물·다른 건물에 걸리면 내지 않는다.
        /// 장소를 채우기 전에 불러야 보행로 위에 물건이 놓이지 않는다.
        /// </summary>
        internal static void Walkways(MapPlan m, bool dirt = false, float reach = 48f)
        {
            var roads = m.Roads.ToArray();
            foreach (var b in m.Buildings)
            {
                var best = default(PlanRoad);
                float bestLen = reach;
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    float side = w.AlongX ? (w.Line > (b.Z0 + b.Z1) * 0.5f ? 1f : -1f) : (w.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f);
                    foreach (var d in w.Doors)
                    {
                        float half = Math.Min(d.Width * 0.5f, 1.5f), len = 0f;
                        bool ok = false;
                        for (int i = 1; i <= (int)(reach * 2f); i++)
                        {
                            len = i * 0.5f;
                            float at = w.Line + side * len, x = w.AlongX ? d.At : at, z = w.AlongX ? at : d.At;
                            if (Math.Abs(x) > m.Half - 4f || Math.Abs(z) > m.Half - 4f) break;
                            if (Array.Exists(roads, r => r.Contains(x, z, 0f))) { ok = true; break; }
                            if (len > 0.6f && (m.Hits(x, z, half) || m.Indoors(x, z, half))) break;
                        }
                        if (!ok || len < 2f || len >= bestLen) continue;
                        bestLen = len;
                        float a = Math.Min(w.Line + side * 0.2f, w.Line + side * len), c = Math.Max(w.Line + side * 0.2f, w.Line + side * len);
                        best = w.AlongX ? new PlanRoad(d.At - half, a, d.At + half, c, false, dirt) : new PlanRoad(a, d.At - half, c, d.At + half, false, dirt);
                    }
                }
                if (bestLen < reach) m.Roads.Add(best);
            }
        }

        internal static void Place(MapPlan m, Scene s, float x, float z, int turns, float rich = 1f)
        {
            var t = new MapPlan();
            s.Build(t);
            t.Labels.Add(new PlanLabel(s.Name, 0, 0));
            Stamp(m, Vary(t, new Random((int)x * 7919 + (int)z * 104729 + s.Name.Length)), x, z, turns, true, rich);
        }

        /// <summary>장소의 주인공이라 빠지면 이야기가 사라지는 작은 물건.</summary>
        static readonly K[] s_Heart = { K.Campfire, K.Television, K.Piano, K.Arcade, K.SewingTable, K.Beehive, K.Scarecrow, K.Snowman, K.Grave, K.Hoop };

        /// <summary>자잘한 물건끼리 바꿔 놓을 짝. 발자국이 거의 같은 것끼리만 묶어 겹치지 않는다.</summary>
        static readonly K[][] s_Alike = { new[] { K.Boxes, K.PalletStack }, new[] { K.StoneLantern, K.Planter }, new[] { K.Vending, K.PhoneBooth }, new[] { K.Bench, K.Barrier } };

        /// <summary>
        /// 같은 장소가 지도에 여러 번 나와도 똑같아 보이지 않게 한다: 절반은 좌우를 뒤집고, 자잘한 물건은 가끔 빠지거나 비슷한 것으로 바뀐다.
        /// 물건을 새로 더하지는 않으므로 길을 막을 일이 없다. 난수는 자리로 정해 늘 같은 모습이다.
        /// </summary>
        static MapPlan Vary(MapPlan a, Random rng)
        {
            float f = rng.Next(2) == 0 ? -1f : 1f;
            PlanPoint P(PlanPoint p) => new PlanPoint(p.X * f, p.Z);
            PlanRoad R(PlanRoad r) => f > 0f ? r : new PlanRoad(-r.X1, r.Z0, -r.X0, r.Z1, r.Asphalt, r.Dirt);
            var t = new MapPlan();
            foreach (var i in a.Items)
            {
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                var kind = i.Kind;
                int roll = rng.Next(100);
                bool small = h > 0f && w * d < 2.3f;
                if (small && roll < 13 && Array.IndexOf(s_Heart, kind) < 0) continue;                                  // 누가 가져갔거나 부서져 없다
                if (small && roll < 38)
                    foreach (var pair in s_Alike)
                    {
                        int at = Array.IndexOf(pair, kind);
                        if (at >= 0) { kind = pair[1 - at]; break; }
                    }
                t.Items.Add(new PlanItem(kind, i.X * f, i.Z, f > 0f ? i.Yaw : (360f - i.Yaw) % 360f));
            }
            foreach (var r in a.Roads) t.Roads.Add(R(r));
            foreach (var r in a.Rails) t.Rails.Add(R(r));
            foreach (var r in a.Paved) t.Paved.Add(R(r));
            foreach (var r in a.Waters) t.Waters.Add(R(r));
            foreach (var r in a.Keep) t.Keep.Add(R(r));
            foreach (var r in a.NoTrees) t.NoTrees.Add(R(r));
            foreach (var k in a.Marks) t.Marks.Add(f > 0f ? k : new PlanMark(k.Look, -k.X1, k.Z0, -k.X0, k.Z1));
            foreach (var c in a.Crates) t.Crates.Add(new PlanCrate(c.Kind, c.X * f, c.Z, c.Yaw, c.Chance, c.Richness));
            foreach (var p in a.Lamps) t.Lamps.Add(P(p));
            foreach (var p in a.EnemySpots) t.EnemySpots.Add(P(p));
            foreach (var l in a.Labels) t.Labels.Add(new PlanLabel(l.Text, l.At.X * f, l.At.Z, l.Major));
            return t;
        }
    }
}
