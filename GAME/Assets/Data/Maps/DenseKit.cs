using System;
using System.Collections.Generic;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.SceneKit;
using K = Dollcov.Core.Progress.PlanProp;

namespace Dollcov.Data
{
    /// <summary>
    /// 다 지은 지도의 남은 빈틈을 촘촘하게 채운다: 작은 건물(뒷마당 담까지), 무너진 집터, 엄폐용 담, 있던 건물의 울타리, 물건 더미.
    /// 설계도의 맨 끝에서 부르므로 앞서 놓은 것은 하나도 움직이지 않는다. 길·오솔길·문 앞·물·정해 둔 자리는 비운다.
    /// </summary>
    static class DenseKit
    {
        /// <summary>작은 건물 한 갈래: 이름과 겉모습, 벽에 붙여 놓을 가구, 상자.</summary>
        sealed class Hut
        {
            public readonly string Name; public readonly PlanLook Look; public readonly ContainerKind Best; public readonly K[] Kit;
            public Hut(string name, PlanLook look, ContainerKind best, params K[] kit) { Name = name; Look = look; Best = best; Kit = kit; }
        }

        /// <summary>구역의 갈래: 어떤 건물과 담, 물건 더미가 어울리는지.</summary>
        internal sealed class Style
        {
            internal object[] Huts;
            /// <summary>있던 건물과 새 건물의 뒷마당에 두르는 것 (길이 4m).</summary>
            internal K Fence;
            /// <summary>따로 선 엄폐용 담.</summary>
            internal K[] Walls;
            /// <summary>뒷마당과 집터에 놓는 것 (한 변 2.6m 까지).</summary>
            internal K[] Yard;
            /// <summary>나란히 놓는 물건 더미.</summary>
            internal K[][] Heaps;
            /// <summary>새 집의 문 옆 불빛: 참이면 돌등, 거짓이면 가로등.</summary>
            internal bool Lantern;
        }

        static Style Make(K fence, K[] walls, K[] yard, K[][] heaps, params Hut[] huts) => new Style { Fence = fence, Walls = walls, Yard = yard, Heaps = heaps, Huts = huts, Lantern = fence == K.Hedge || fence == K.PicketFence && Array.IndexOf(walls, K.LogPile) >= 0 };
        static K[] L(params K[] k) => k;

        internal static readonly Style Town = Make(K.PicketFence, L(K.GardenWall, K.BrokenWall, K.Hedge),
            L(K.ClothesLine, K.GardenBed, K.PicnicTable, K.Shed, K.Boxes, K.Planter, K.BikeRack, K.Bench, K.Swing),
            new[] { L(K.Dumpster, K.Boxes, K.Boxes), L(K.Mailbox, K.Vending, K.Bench), L(K.Shed, K.PalletStack, K.Boxes), L(K.GardenBed, K.GardenBed, K.Planter), L(K.Sofa, K.Wardrobe, K.Boxes, K.Television), L(K.PhoneBooth, K.BikeRack), L(K.PowerBox, K.Dumpster), L(K.PicnicTable, K.Planter, K.PicnicTable) },
            new Hut("구멍가게", PlanLook.Shop, ContainerKind.Junk, K.CashDesk, K.Shelf, K.Fridge, K.Shelf, K.Boxes, K.Vending),
            new Hut("노부부의 집", PlanLook.Cabin, ContainerKind.Junk, K.Bed, K.Bed, K.GrandClock, K.Kitchen, K.Sofa, K.Piano),
            new Hut("차고 딸린 작업실", PlanLook.Metal, ContainerKind.Weapons, K.Workbench, K.Generator, K.Locker, K.Boxes, K.Shelf, K.CableReel),
            new Hut("인형 놀이방", PlanLook.CreamHouse, ContainerKind.Junk, K.Crib, K.DollRack, K.Table, K.Mannequin, K.Television, K.Crib),
            new Hut("하숙집", PlanLook.Brick, ContainerKind.Medical, K.BunkBed, K.Locker, K.BunkBed, K.Desk, K.Sink, K.Wardrobe),
            new Hut("동네 이발소", PlanLook.Shop, ContainerKind.Medical, K.Sink, K.Sofa, K.CashDesk, K.Mannequin, K.Planter, K.Vending),
            new Hut("세탁소", PlanLook.Shop, ContainerKind.Junk, K.Washer, K.Washer, K.Sink, K.Shelf, K.Washer, K.Bench),
            new Hut("헌책방", PlanLook.GreenHouse, ContainerKind.Junk, K.Bookshelf, K.Bookshelf, K.Desk, K.Bookshelf, K.GrandClock, K.Boxes),
            new Hut("단칸집", PlanLook.CreamHouse, ContainerKind.Junk, K.Bed, K.Kitchen, K.Wardrobe, K.Table, K.Television, K.Fridge),
            new Hut("셋방", PlanLook.BlueHouse, ContainerKind.Medical, K.BunkBed, K.Kitchen, K.Locker, K.Sofa, K.Crib, K.Sink),
            new Hut("동네 관리실", PlanLook.Brick, ContainerKind.Weapons, K.Desk, K.Locker, K.Shelf, K.Television, K.Workbench, K.Bench));

        internal static readonly Style City = Make(K.GardenWall, L(K.BrokenWall, K.Barrier, K.Sandbags),
            L(K.Dumpster, K.Boxes, K.PalletStack, K.PowerBox, K.Planter, K.Vending, K.Bench, K.BikeRack),
            new[] { L(K.Dumpster, K.Dumpster, K.Boxes), L(K.PowerBox, K.Boxes, K.PalletStack), L(K.Vending, K.PhoneBooth, K.Bench), L(K.Planter, K.Bench, K.Planter), L(K.Stall, K.Boxes, K.Table), L(K.Sandbags, K.Sandbags, K.Generator), L(K.Mailbox, K.Bench, K.BikeRack), L(K.Sofa, K.Boxes, K.Television, K.Boxes) },
            new Hut("분식집", PlanLook.Shop, ContainerKind.Junk, K.Kitchen, K.Table, K.CashDesk, K.Fridge, K.Table, K.Vending),
            new Hut("구두 수선집", PlanLook.Shop, ContainerKind.Junk, K.Workbench, K.Shelf, K.Bench, K.SewingTable, K.CashDesk, K.Boxes),
            new Hut("전당포", PlanLook.Stone, ContainerKind.Weapons, K.CashDesk, K.Locker, K.GrandClock, K.Shelf, K.Television, K.Locker),
            new Hut("복덕방", PlanLook.Office, ContainerKind.Junk, K.Desk, K.Sofa, K.Bookshelf, K.Planter, K.Desk, K.Television),
            new Hut("오락실", PlanLook.Shop, ContainerKind.Junk, K.Arcade, K.Arcade, K.Vending, K.Arcade, K.Bench, K.Arcade),
            new Hut("쪽방", PlanLook.Brick, ContainerKind.Medical, K.BunkBed, K.Sink, K.Locker, K.Bed, K.Television, K.Boxes),
            new Hut("재봉소", PlanLook.Brick, ContainerKind.Junk, K.SewingTable, K.Mannequin, K.SewingTable, K.Shelf, K.Mannequin, K.Wardrobe),
            new Hut("사진관", PlanLook.Shop, ContainerKind.Junk, K.Screen, K.Sofa, K.CashDesk, K.Mannequin, K.Shelf, K.Planter),
            new Hut("꽃집", PlanLook.Glass, ContainerKind.Medical, K.Planter, K.Planter, K.CashDesk, K.Sink, K.Planter, K.Shelf),
            new Hut("전파사", PlanLook.Shop, ContainerKind.Junk, K.Television, K.Workbench, K.Television, K.Shelf, K.CashDesk, K.ServerRack),
            new Hut("골목 약국", PlanLook.Shop, ContainerKind.Medical, K.Shelf, K.CashDesk, K.Shelf, K.Fridge, K.Sink, K.Boxes),
            new Hut("인쇄소", PlanLook.Brick, ContainerKind.Junk, K.Machine, K.Desk, K.Shelf, K.Boxes, K.Machine, K.Bookshelf),
            new Hut("경비 사무소", PlanLook.Office, ContainerKind.Weapons, K.Desk, K.Locker, K.Television, K.Locker, K.BunkBed, K.Vending));

        internal static readonly Style Works = Make(K.WireFence, L(K.BrokenWall, K.Barrier, K.WireFence, K.Sandbags),
            L(K.PalletStack, K.Boxes, K.CableReel, K.Generator, K.PowerBox, K.Dumpster, K.StoneBlocks, K.Forklift),
            new[] { L(K.PalletStack, K.PalletStack, K.Boxes), L(K.CableReel, K.CableReel, K.PowerBox), L(K.Generator, K.Boxes, K.Barrier), L(K.PipeStack, K.PalletStack), L(K.Tank, K.PowerBox, K.Boxes), L(K.StoneBlocks, K.PalletStack), L(K.Dumpster, K.Boxes, K.Dumpster), L(K.Workbench, K.CableReel, K.PalletStack) },
            new Hut("직공 숙소", PlanLook.Brick, ContainerKind.Medical, K.BunkBed, K.BunkBed, K.Locker, K.Sink, K.Television, K.Table),
            new Hut("검수실", PlanLook.Office, ContainerKind.Junk, K.Desk, K.Machine, K.Shelf, K.Mannequin, K.DollRack, K.Desk),
            new Hut("기름 창고", PlanLook.Metal, ContainerKind.Junk, K.Tank, K.Boxes, K.Generator, K.PalletStack, K.Shelf, K.Locker),
            new Hut("세면장", PlanLook.Brick, ContainerKind.Medical, K.Sink, K.Sink, K.Toilet, K.Locker, K.Bathtub, K.Washer),
            new Hut("공구 창고", PlanLook.Metal, ContainerKind.Weapons, K.Workbench, K.Shelf, K.Locker, K.Boxes, K.PalletStack, K.CableReel),
            new Hut("계량소", PlanLook.Office, ContainerKind.Junk, K.Desk, K.Bookshelf, K.Television, K.Locker, K.Machine, K.Bench),
            new Hut("일꾼 휴게실", PlanLook.Brick, ContainerKind.Medical, K.Sofa, K.Vending, K.Kitchen, K.Table, K.Locker, K.Television),
            new Hut("부품 창고", PlanLook.Metal, ContainerKind.Junk, K.DollRack, K.Shelf, K.Boxes, K.DollRack, K.PalletStack, K.Shelf),
            new Hut("배전실", PlanLook.Office, ContainerKind.Junk, K.PowerBox, K.ServerRack, K.PowerBox, K.Generator, K.Locker, K.CableReel),
            new Hut("용접실", PlanLook.Factory, ContainerKind.Weapons, K.Workbench, K.Machine, K.PipeStack, K.Boxes, K.Locker, K.Generator));

        internal static readonly Style Wild = Make(K.PicketFence, L(K.BrokenWall, K.LogPile, K.StoneBlocks, K.FallenTree),
            L(K.LogPile, K.Boxes, K.Well, K.ClothesLine, K.HayBale, K.GardenBed, K.Beehive, K.Tent, K.PalletStack),
            new[] { L(K.LogPile, K.LogPile), L(K.HayBale, K.HayBale, K.Boxes), L(K.StoneBlocks, K.Rock), L(K.LogPile, K.Boxes, K.PalletStack), L(K.Rock, K.Rock), L(K.Tent, K.Boxes, K.LogPile), L(K.Beehive, K.Beehive, K.Beehive, K.Shed), L(K.Shed, K.LogPile) },
            new Hut("버섯꾼의 집", PlanLook.Cabin, ContainerKind.Medical, K.Kitchen, K.Shelf, K.Bed, K.Planter, K.Boxes, K.Table),
            new Hut("밀렵꾼 창고", PlanLook.Cabin, ContainerKind.Weapons, K.Locker, K.Shelf, K.BunkBed, K.Workbench, K.Boxes, K.Locker),
            new Hut("기도실", PlanLook.Stone, ContainerKind.Junk, K.Bench, K.Bookshelf, K.Planter, K.GrandClock, K.Bench, K.Statue),
            new Hut("나무꾼 움막", PlanLook.Cabin, ContainerKind.Weapons, K.Workbench, K.BunkBed, K.LogPile, K.Locker, K.Table, K.Boxes),
            new Hut("산지기 초소", PlanLook.Stone, ContainerKind.Weapons, K.Desk, K.Locker, K.Bed, K.Bookshelf, K.Generator, K.Bench),
            new Hut("약초 창고", PlanLook.Cabin, ContainerKind.Medical, K.Shelf, K.Planter, K.Shelf, K.Planter, K.Sink, K.Table),
            new Hut("낡은 돌집", PlanLook.Stone, ContainerKind.Junk, K.Bed, K.Kitchen, K.Wardrobe, K.GrandClock, K.Table, K.Piano),
            new Hut("인형 공방", PlanLook.Cabin, ContainerKind.Junk, K.SewingTable, K.DollRack, K.Mannequin, K.Workbench, K.DollRack, K.Mannequin));

        internal static readonly Style Garden = Make(K.Hedge, L(K.Hedge, K.GardenWall, K.BrokenWall),
            L(K.PicnicTable, K.Planter, K.GardenBed, K.Bench, K.StoneLantern, K.Statue, K.Boxes, K.Shed),
            new[] { L(K.Planter, K.Bench, K.Planter), L(K.GardenBed, K.GardenBed), L(K.PicnicTable, K.PicnicTable), L(K.Shed, K.Boxes, K.PalletStack), L(K.StoneLantern, K.Bench, K.StoneLantern), L(K.LuggageCart, K.Boxes, K.Boxes), L(K.Stall, K.Table, K.Boxes), L(K.Vending, K.Bench, K.Planter) },
            new Hut("안내소", PlanLook.Hotel, ContainerKind.Junk, K.Desk, K.Bookshelf, K.Planter, K.Television, K.Sofa, K.Vending),
            new Hut("직원 숙소", PlanLook.Hotel, ContainerKind.Medical, K.BunkBed, K.Wardrobe, K.Sink, K.Bed, K.Desk, K.Locker),
            new Hut("정원사 창고", PlanLook.Cabin, ContainerKind.Weapons, K.Workbench, K.Shelf, K.Planter, K.Locker, K.Boxes, K.PalletStack),
            new Hut("손님 찻집", PlanLook.Villa, ContainerKind.Medical, K.Kitchen, K.CashDesk, K.Sofa, K.Table, K.Planter, K.Fridge),
            new Hut("장비 대여소", PlanLook.Shop, ContainerKind.Junk, K.CashDesk, K.Shelf, K.Locker, K.Shelf, K.Bench, K.Boxes),
            new Hut("탈의실", PlanLook.Hotel, ContainerKind.Junk, K.Locker, K.Locker, K.Sink, K.Bench, K.Screen, K.Locker),
            new Hut("찜질방", PlanLook.Stone, ContainerKind.Medical, K.Bathtub, K.Bench, K.Sink, K.Bathtub, K.Planter, K.Bench),
            new Hut("놀이방", PlanLook.Villa, ContainerKind.Junk, K.Arcade, K.Arcade, K.Sofa, K.Piano, K.Vending, K.Television));

        internal static readonly Style Secret = Make(K.WireFence, L(K.BrokenWall, K.Barrier, K.Sandbags, K.WireFence),
            L(K.Boxes, K.Generator, K.PowerBox, K.PalletStack, K.Capsule, K.CableReel, K.Dumpster),
            new[] { L(K.Capsule, K.Capsule, K.PowerBox), L(K.Generator, K.CableReel, K.Boxes), L(K.Sandbags, K.Sandbags, K.Boxes), L(K.Tank, K.PowerBox), L(K.PalletStack, K.Boxes, K.PalletStack), L(K.Barrier, K.Barrier, K.Boxes) },
            new Hut("기록실", PlanLook.Lab, ContainerKind.Junk, K.Bookshelf, K.ServerRack, K.Desk, K.Bookshelf, K.Boxes, K.Screen),
            new Hut("시료 보관실", PlanLook.Lab, ContainerKind.Medical, K.Fridge, K.Shelf, K.Capsule, K.Fridge, K.Sink, K.Locker),
            new Hut("소독실", PlanLook.Hospital, ContainerKind.Medical, K.Sink, K.Screen, K.Locker, K.Bathtub, K.Shelf, K.Washer),
            new Hut("연구소 경비실", PlanLook.Office, ContainerKind.Weapons, K.Desk, K.Locker, K.Television, K.BunkBed, K.Locker, K.ServerRack),
            new Hut("발전실", PlanLook.Metal, ContainerKind.Junk, K.Generator, K.PowerBox, K.Machine, K.Generator, K.CableReel, K.Workbench));

        internal static readonly Style Cold = Make(K.WireFence, L(K.Sandbags, K.BrokenWall, K.Barrier, K.SnowPile),
            L(K.SnowPile, K.Boxes, K.Generator, K.PalletStack, K.Snowmobile, K.LogPile, K.Snowman, K.PowerBox),
            new[] { L(K.SnowPile, K.Boxes, K.SnowPile), L(K.PalletStack, K.Boxes, K.PalletStack), L(K.Generator, K.PowerBox), L(K.LogPile, K.SnowPile), L(K.Sandbags, K.Sandbags, K.Boxes), L(K.LuggageCart, K.Boxes, K.LuggageCart), L(K.CableReel, K.Generator, K.Boxes), L(K.Tank, K.SnowPile) },
            new Hut("탄약 창고", PlanLook.Metal, ContainerKind.Weapons, K.Locker, K.Shelf, K.Boxes, K.Locker, K.PalletStack, K.Workbench),
            new Hut("정비병 숙소", PlanLook.Brick, ContainerKind.Medical, K.BunkBed, K.Workbench, K.Locker, K.Kitchen, K.BunkBed, K.Sink),
            new Hut("관측병 초소", PlanLook.Lab, ContainerKind.Weapons, K.Desk, K.Television, K.Locker, K.Bookshelf, K.Bed, K.ServerRack),
            new Hut("제설 창고", PlanLook.Metal, ContainerKind.Junk, K.Workbench, K.Shelf, K.Snowmobile, K.PalletStack, K.Locker, K.Boxes),
            new Hut("난방실", PlanLook.Brick, ContainerKind.Junk, K.Tank, K.Machine, K.PowerBox, K.LogPile, K.Workbench, K.Locker),
            new Hut("초병 막사", PlanLook.Metal, ContainerKind.Weapons, K.BunkBed, K.BunkBed, K.Locker, K.Desk, K.Locker, K.Table),
            new Hut("무선 중계소", PlanLook.Lab, ContainerKind.Junk, K.ServerRack, K.Desk, K.ServerRack, K.Television, K.Generator, K.Bookshelf),
            new Hut("눈보라 대피소", PlanLook.Cabin, ContainerKind.Medical, K.BunkBed, K.Kitchen, K.LogPile, K.Sofa, K.Table, K.Shelf));

        internal static readonly Style Marsh = Make(K.PicketFence, L(K.BrokenWall, K.Sandbags, K.PicketFence, K.LogPile),
            L(K.FishRack, K.Boxes, K.PalletStack, K.ClothesLine, K.LogPile, K.Well, K.StoneLantern, K.Generator),
            new[] { L(K.FishRack, K.Boxes), L(K.Boat, K.Boxes), L(K.LogPile, K.PalletStack), L(K.Sandbags, K.Sandbags, K.Boxes), L(K.PalletStack, K.Boxes, K.FishRack), L(K.StoneBlocks, K.StoneLantern), L(K.Generator, K.Boxes, K.CableReel), L(K.DeadTree, K.FallenTree) },
            new Hut("배 목수의 집", PlanLook.Cabin, ContainerKind.Junk, K.Workbench, K.LogPile, K.Bed, K.Shelf, K.Boxes, K.Wardrobe),
            new Hut("물에 젖은 살림집", PlanLook.GreenHouse, ContainerKind.Medical, K.Bed, K.Bathtub, K.Kitchen, K.Wardrobe, K.Crib, K.Sofa),
            new Hut("미끼 가게", PlanLook.Shop, ContainerKind.Junk, K.Aquarium, K.CashDesk, K.Shelf, K.Fridge, K.Boxes, K.FishRack),
            new Hut("그물 창고", PlanLook.Cabin, ContainerKind.Junk, K.Shelf, K.Boxes, K.FishRack, K.Workbench, K.PalletStack, K.Locker),
            new Hut("뱃사공 집", PlanLook.Cabin, ContainerKind.Weapons, K.Bed, K.Kitchen, K.Table, K.Locker, K.Wardrobe, K.GrandClock),
            new Hut("훈연실", PlanLook.Stone, ContainerKind.Junk, K.FishRack, K.LogPile, K.Kitchen, K.Table, K.Boxes, K.Shelf),
            new Hut("수문 관리소", PlanLook.Brick, ContainerKind.Weapons, K.Machine, K.Desk, K.PowerBox, K.Locker, K.Bookshelf, K.Workbench),
            new Hut("습지 관측소", PlanLook.Lab, ContainerKind.Medical, K.Desk, K.Aquarium, K.Shelf, K.Aquarium, K.Sink, K.Bookshelf));

        /// <summary>네모 구역 하나를 채운다. 수는 많아야 그만큼이고, 들어갈 자리가 없으면 덜 놓는다.</summary>
        internal static void Thicken(MapPlan m, int seed, Style s, int huts, int ruins, int walls, int heaps, float x0 = -340, float z0 = -340, float x1 = 340, float z1 = 340)
        {
            var rng = new Random(seed);
            int old = m.Buildings.Count;
            var built = new List<PlanPoint>();
            var doors = new List<(float x, float z, int turns, float front, float hd)>();
            // 넓은 집부터 놓아 보고, 자리가 없으면 마당 없는 작은 집을 놓는다
            Spread(rng, huts, 9000, x0, z0, x1, z1, (x, z, n) =>
            {
                if (built.Exists(p => p.To(new PlanPoint(x, z)) < 26f)) return false;
                int turns = Facing(m, rng, x, z);
                bool yard = n % 3 != 2;
                float w = new[] { 7f, 11f, 8f, 9f, 11.6f }[rng.Next(5)], d = 6f + rng.Next(3) * 0.5f, back = yard ? 6f : 0f;
                if (!Clear(m, x, z, turns, -w * 0.5f, -d * 0.5f, w * 0.5f, d * 0.5f + back, 2.3f)) return false;
                var t = new MapPlan();
                float front = House(t, rng, s, (Hut)s.Huts[n % s.Huts.Length], w, d, yard);
                Stamp(m, t, x, z, turns);
                doors.Add((x, z, turns, front, d * 0.5f));
                built.Add(new PlanPoint(x, z));
                return true;
            });
            Spread(rng, ruins, 5000, x0, z0, x1, z1, (x, z, n) =>
            {
                int turns = rng.Next(4);
                if (built.Exists(p => p.To(new PlanPoint(x, z)) < 26f) || !Clear(m, x, z, turns, -6, -5.4f, 6, 5.4f, 1.4f)) return false;
                var t = new MapPlan();
                Shell(t, rng, s, m.Paved.Exists(q => q.Contains(x, z, 0f)));
                Stamp(m, t, x, z, turns);
                built.Add(new PlanPoint(x, z));
                return true;
            });
            for (int i = 0; i < old; i++)
            {
                var b = m.Buildings[i];
                float cx = (b.X0 + b.X1) * 0.5f, cz = (b.Z0 + b.Z1) * 0.5f;
                if (cx >= x0 && cx < x1 && cz >= z0 && cz < z1) FenceIn(m, rng, s.Fence, b);
            }
            Spread(rng, walls, 9000, x0, z0, x1, z1, (x, z, n) =>
            {
                var kind = s.Walls[rng.Next(s.Walls.Length)];
                var t = new MapPlan();
                var (hw, hd) = Cover(t, rng, kind, s);
                int turns = rng.Next(4);
                if (!Clear(m, x, z, turns, -hw, -hd, hw, hd, 1.2f)) return false;
                Stamp(m, t, x, z, turns);
                return true;
            });
            Spread(rng, heaps, 12000, x0, z0, x1, z1, (x, z, n) =>
            {
                var t = new MapPlan();
                var (hw, hd) = Heap(t, rng, s.Heaps[rng.Next(s.Heaps.Length)]);
                int turns = rng.Next(4);
                if (!Clear(m, x, z, turns, -hw, -hd, hw, hd, 1.2f)) return false;
                Stamp(m, t, x, z, turns);
                return true;
            });
            // 밤에 문을 알아보게: 가까이에 불빛이 없는 새 집은 정면 문 옆에 등을 세운다. 맨 끝에 놓으므로 앞의 자리는 바뀌지 않는다
            foreach (var q in doors) DoorLight(m, s, q.x, q.z, q.turns, q.front, q.hd);
        }

        /// <summary>돌등과 모닥불은 자리에 따라 넷에 하나가 꺼져 있다 (20cm 눈금, RaidWorld.SmallFires 와 같은 셈).</summary>
        static bool Unlit(int gx, int gz) => Math.Abs(gx * 7 + gz * 13) % 4 == 0;

        /// <summary>정면 문 옆, 드나드는 길을 막지 않는 빈 자리에 등 하나. 자리가 없거나 문 앞이 이미 밝으면 세우지 않는다.</summary>
        static void DoorLight(MapPlan m, Style s, float x, float z, int turns, float front, float hd)
        {
            float da = front, db = -hd - 1f;
            for (int i = 0; i < turns; i++) (da, db) = (db, -da);
            var door = new PlanPoint(x + da, z + db);
            if (m.Lamps.Exists(p => p.To(door) < 9f && Stands(m, p)) || m.Items.Exists(i => (i.Kind == K.StoneLantern || i.Kind == K.Campfire) && !Unlit((int)Math.Round(i.X * 5f), (int)Math.Round(i.Z * 5f)) && new PlanPoint(i.X, i.Z).To(door) < 6f)) return;
            foreach (float ahead in new[] { 2.8f, 3.6f })
                foreach (float side in new[] { 2.4f, -2.4f, 3.4f, -3.4f })
                {
                    float a = front + side, b = -hd - ahead;
                    for (int i = 0; i < turns; i++) (a, b) = (b, -a);
                    // 돌등은 20cm 눈금에 맞추고, 꺼진 자리면 한 눈금 옮긴다
                    int gx = (int)Math.Round((x + a) * 5f), gz = (int)Math.Round((z + b) * 5f);
                    if (Unlit(gx, gz)) gx++;
                    float px = gx * 0.2f, pz = gz * 0.2f;
                    if (!Free(m, px, pz, 0.4f) || !s.Lantern && !Stands(m, new PlanPoint(px, pz))) continue;
                    if (s.Lantern) Put(m, K.StoneLantern, 0, px, pz); else m.Lamps.Add(new PlanPoint(px, pz));
                    return;
                }
            // 길이나 물건이 바싹 붙어 앞에 자리가 없으면 벽에 붙여 세운다 (사람이 지나갈 틈은 등 앞으로 남는다)
            foreach (float side in new[] { 2.3f, -2.3f, 2.8f, -2.8f, 3.4f, -3.4f, 3.9f, -3.9f, 4.6f, -4.6f })
            {
                float a = front + side, b = -hd - 0.75f;
                for (int i = 0; i < turns; i++) (a, b) = (b, -a);
                int gx = (int)Math.Round((x + a) * 5f), gz = (int)Math.Round((z + b) * 5f);
                // 꺼진 자리면 벽을 따라 한 눈금 옮긴다
                if (Unlit(gx, gz)) { if (turns % 2 == 0) gx++; else gz++; }
                float px = gx * 0.2f, pz = gz * 0.2f;
                if (!AgainstWall(m, px, pz, s.Lantern ? 0.4f : 0.15f) || !s.Lantern && !Stands(m, new PlanPoint(px, pz))) continue;
                if (s.Lantern) Put(m, K.StoneLantern, 0, px, pz); else m.Lamps.Add(new PlanPoint(px, pz));
                return;
            }
        }

        /// <summary>게임이 그 자리에 가로등을 세우는지. 문·상자·적의 자리에 가까우면 설계도에 있어도 세우지 않는다 (RaidWorld.ClearNow 와 같은 셈에 5cm 여유).</summary>
        static bool Stands(MapPlan m, PlanPoint p)
        {
            bool Near(List<PlanPoint> l, float d) => l.Exists(q => q.To(p) < d);
            if (m.Indoors(p.X, p.Z, 0.6f) || Near(m.EnemySpots, 1.65f) || Near(m.EliteSpots, 1.65f) || m.Crates.Exists(c => new PlanPoint(c.X, c.Z).To(p) < 1.85f)) return false;
            foreach (var b in m.Buildings)
                foreach (var w in b.Walls)
                    foreach (var d in w.Doors) if ((w.AlongX ? new PlanPoint(d.At, w.Line) : new PlanPoint(w.Line, d.At)).To(p) < 3.25f) return false;
            return true;
        }

        /// <summary>벽에 붙인 등의 자리가 되는지: 길·물·비울 자리가 아니고, 어느 문도 가리지 않으며, 다른 물건과는 지나갈 틈이 남는다.</summary>
        static bool AgainstWall(MapPlan m, float x, float z, float r)
        {
            if (Math.Abs(x) > m.Half - 5f || Math.Abs(z) > m.Half - 5f || m.Indoors(x, z, 0.6f) || m.InWater(x, z, 1f) || m.HitsItem(x, z, r + 0.95f) || m.OnPath(x, z, r)) return false;
            if (m.Roads.Exists(q => q.Contains(x, z, r)) || m.Rails.Exists(q => q.Contains(x, z, r + 0.5f)) || m.Ice.Exists(q => q.Contains(x, z, r)) || m.Keep.Exists(q => q.Contains(x, z, r))) return false;
            var p = new PlanPoint(x, z);
            bool Near(List<PlanPoint> l, float d) => l.Exists(q => q.To(p) < d + r);
            if (Near(m.EnemySpots, 1f) || Near(m.EliteSpots, 1f) || Near(m.CacheSpots, 2f) || Near(m.RescueSpots, 2f) || Near(m.Lamps, 1f)) return false;
            if (m.Crates.Exists(c => new PlanPoint(c.X, c.Z).To(p) < 1.45f + 0.4f) || m.Exits.Exists(e => e.At.To(p) < 5f + r) || m.Spawns.Exists(q => q.At.To(p) < 5f + r)) return false;
            foreach (var b in m.Buildings)
                foreach (var w in b.Walls)
                    if (w.Outer) foreach (var d in w.Doors) if ((w.AlongX ? new PlanPoint(d.At, w.Line) : new PlanPoint(w.Line, d.At)).To(p) < 2.1f) return false;
            return true;
        }

        static readonly K[] s_CabinKit = { K.Shelf, K.Wardrobe, K.Table, K.Boxes, K.Bookshelf, K.Desk, K.GrandClock, K.Sofa, K.Workbench, K.Fridge, K.Television, K.Locker };
        static readonly K[] s_PowerKit = { K.PowerBox, K.Generator, K.ServerRack, K.CableReel, K.Locker, K.Boxes }, s_GuardKit = { K.Desk, K.Locker, K.Television, K.Bookshelf, K.Boxes, K.Bench };

        static readonly K[] s_PlainKit = { K.Shelf, K.Boxes, K.Table, K.Locker, K.Planter, K.Bench, K.Desk };

        /// <summary>
        /// 가구가 성긴 작은 건물의 빈 벽을 마저 채운다. 큰 가구가 안 들어가면 그 벽을 비워 두던 <see cref="House"/> 의 빈자리도 여기서 메운다.
        /// 맨 끝에 놓으므로 앞서 놓은 것의 자리는 하나도 바뀌지 않는다. 문 앞, 상자, 적의 자리는 비운다.
        /// </summary>
        internal static void FurnishGaps(MapPlan m, int seed)
        {
            var kits = new Dictionary<string, K[]> { { "변전소", s_PowerKit }, { "경비실", s_GuardKit } };
            foreach (var s in new[] { Town, City, Works, Wild, Garden, Secret, Cold, Marsh }) foreach (Hut h in s.Huts) kits[h.Name] = h.Kit;
            for (int index = 0; index < m.Buildings.Count; index++)
            {
                var b = m.Buildings[index];
                float area = (b.X1 - b.X0) * (b.Z1 - b.Z0);
                if (area > 130f || b.Look == PlanLook.Glasshouse) continue;
                if (!kits.TryGetValue(b.Name, out var kit)) { if (b.Look != PlanLook.Cabin) continue; kit = s_CabinKit; }
                var rng = new Random(seed + index * 31);
                bool In(float x, float z) => x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1;
                var hold = new List<(float x, float z, float r)>();
                foreach (var l in new[] { m.EnemySpots, m.EliteSpots }) foreach (var p in l) if (In(p.X, p.Z)) hold.Add((p.X, p.Z, 0.95f));
                foreach (var l in new[] { m.CacheSpots, m.RescueSpots }) foreach (var p in l) if (In(p.X, p.Z)) hold.Add((p.X, p.Z, 1.3f));
                foreach (var c in m.Crates) if (In(c.X, c.Z)) hold.Add((c.X, c.Z, 1.6f));
                var inside = m.Items.FindAll(i => In(i.X, i.Z) && PlanItem.SizeOf(i.Kind).h > 0f);
                // 같은 가구는 한 집에 둘까지만. 모자라면 어디에나 어울리는 것으로 채운다
                int Count(K k) => inside.FindAll(i => i.Kind == k).Count;
                int have = inside.Count, most = (int)(area * 0.15f), n = rng.Next(kit.Length);
                foreach (var w in b.Walls)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float mid = w.AlongX ? (b.Z0 + b.Z1) * 0.5f : (b.X0 + b.X1) * 0.5f, from = Math.Min(w.From, w.To), to = Math.Max(w.From, w.To);
                        if (w.Outer && (w.Line < mid) != (side > 0f)) continue;
                        for (float at = from + 0.3f + rng.Next(4) * 0.2f; at < to - 0.6f && have < most;)
                        {
                            float next = at + 0.35f;
                            for (int tries = 0; tries < kit.Length + s_PlainKit.Length; tries++)
                            {
                                var k = tries < kit.Length ? kit[(n + tries) % kit.Length] : s_PlainKit[(n + tries) % s_PlainKit.Length];
                                var (iw, _, id) = PlanItem.SizeOf(k);
                                if (id > 1.6f || at + iw > to - 0.3f || Count(k) >= 2) continue;
                                float along = at + iw * 0.5f, line = w.Line + side * (0.27f + id * 0.5f), x = w.AlongX ? along : line, z = w.AlongX ? line : along;
                                if (!Vacant(m, b, hold, x, z, w.AlongX ? iw * 0.5f : id * 0.5f, w.AlongX ? id * 0.5f : iw * 0.5f)) continue;
                                // 등을 벽에 대고 방을 본다 (앞은 -z)
                                Put(m, k, w.AlongX ? (side < 0f ? 0 : 180) : side > 0f ? 270 : 90, x, z);
                                inside.Add(m.Items[m.Items.Count - 1]);
                                have++; n += tries + 1;
                                next = at + iw + 0.15f + rng.Next(8) * 0.1f;
                                break;
                            }
                            at = next;
                        }
                    }
            }
        }

        /// <summary>방 안의 네모가 비어 있는지: 다른 물건, 칸막이, 문 앞, 비워 둘 자리.</summary>
        static bool Vacant(MapPlan m, PlanBuilding b, List<(float x, float z, float r)> hold, float x, float z, float rx, float rz)
        {
            if (x - rx < b.X0 + 0.2f || x + rx > b.X1 - 0.2f || z - rz < b.Z0 + 0.2f || z + rz > b.Z1 - 0.2f) return false;
            foreach (var q in hold) if (Math.Abs(q.x - x) < rx + q.r && Math.Abs(q.z - z) < rz + q.r) return false;
            foreach (var w in b.Walls)
            {
                float across = w.AlongX ? z : x, along = w.AlongX ? x : z, ra = w.AlongX ? rz : rx, rl = w.AlongX ? rx : rz;
                if (!w.Outer && Math.Abs(across - w.Line) < ra + 0.2f && along + rl > Math.Min(w.From, w.To) && along - rl < Math.Max(w.From, w.To)) return false;
                foreach (var d in w.Doors) if (Math.Abs(across - w.Line) < ra + 1.7f && Math.Abs(along - d.At) < rl + d.Width * 0.5f + 0.2f) return false;
            }
            int nx = (int)Math.Ceiling(rx * 2f / 0.2f), nz = (int)Math.Ceiling(rz * 2f / 0.2f);
            for (int i = 0; i <= nx; i++)
                for (int k = 0; k <= nz; k++)
                    if (m.HitsItem(x - rx + rx * 2f * i / nx, z - rz + rz * 2f * k / nz, 0.12f)) return false;
            return true;
        }

        static void Spread(Random rng, int count, int tries, float x0, float z0, float x1, float z1, Func<float, float, int, bool> put)
        {
            for (int n = 0; tries > 0 && n < count; tries--)
                if (put((float)Math.Round(x0 + rng.NextDouble() * (x1 - x0)), (float)Math.Round(z0 + rng.NextDouble() * (z1 - z0)), n)) n++;
        }

        /// <summary>정면이 가장 가까운 찻길을 보게 하는 방향. 길이 멀면 아무 쪽이나.</summary>
        static int Facing(MapPlan m, Random rng, float x, float z)
        {
            int any = rng.Next(4);
            float best = 40f;
            foreach (var r in m.Roads)
            {
                if (!r.Asphalt && !r.Dirt) continue;
                float dx = x < r.X0 ? r.X0 - x : x > r.X1 ? r.X1 - x : 0f, dz = z < r.Z0 ? r.Z0 - z : z > r.Z1 ? r.Z1 - z : 0f, d = Math.Max(Math.Abs(dx), Math.Abs(dz));
                if (d >= best) continue;
                best = d;
                any = Math.Abs(dx) > Math.Abs(dz) ? (dx < 0f ? 1 : 3) : (dz < 0f ? 0 : 2);
            }
            return any;
        }

        /// <summary>(x, z) 에 turns 만큼 돌려 놓을 네모가 비어 있는지. pad 는 벽·물건과 두는 틈이다 (사람이 지나갈 0.9m 보다 넓어야 막다른 틈이 안 생긴다).</summary>
        static bool Clear(MapPlan m, float x, float z, int turns, float a0, float b0, float a1, float b1, float pad)
        {
            for (int i = 0; i < turns; i++) (a0, b0, a1, b1) = (b0, -a1, b1, -a0);
            return Clear(m, x + a0, z + b0, x + a1, z + b1, pad);
        }

        static bool Clear(MapPlan m, float x0, float z0, float x1, float z1, float pad)
        {
            float lim = m.Half - 6f;
            if (x0 < -lim || z0 < -lim || x1 > lim || z1 > lim) return false;
            bool Over(float a0, float b0, float a1, float b1, float r) => a0 - r < x1 && a1 + r > x0 && b0 - r < z1 && b1 + r > z0;
            bool Road(PlanRoad q, float r) => Over(q.X0, q.Z0, q.X1, q.Z1, r);
            if (m.Roads.Exists(q => Road(q, 1.6f)) || m.Rails.Exists(q => Road(q, 1.4f)) || m.Ice.Exists(q => Road(q, 1f))) return false;
            if (m.Keep.Exists(q => Road(q, 0.5f)) || m.NoTrees.Exists(q => Road(q, 0.5f)) || m.Waters.Exists(q => Road(q, 1.4f))) return false;
            if (m.Buildings.Exists(b => Over(b.X0, b.Z0, b.X1, b.Z1, Math.Max(pad, 1.6f)))) return false;
            bool In(PlanPoint p, float r) => p.X > x0 - r && p.X < x1 + r && p.Z > z0 - r && p.Z < z1 + r;
            if (m.EnemySpots.Exists(p => In(p, 1f)) || m.EliteSpots.Exists(p => In(p, 1.2f)) || m.CacheSpots.Exists(p => In(p, 2.4f)) || m.RescueSpots.Exists(p => In(p, 2.4f)) || m.Lamps.Exists(p => In(p, 0.9f))) return false;
            if (m.Crates.Exists(c => In(new PlanPoint(c.X, c.Z), 1.6f)) || m.Exits.Exists(e => In(e.At, 7f)) || m.Spawns.Exists(s => In(s.At, 7f))) return false;
            // 문 앞은 멀찍이 비운다
            foreach (var b in m.Buildings)
            {
                if (!Over(b.X0, b.Z0, b.X1, b.Z1, 4f)) continue;
                foreach (var w in b.Walls)
                    if (w.Outer) foreach (var d in w.Doors) if (In(w.AlongX ? new PlanPoint(d.At, w.Line) : new PlanPoint(w.Line, d.At), 3f)) return false;
            }
            int nx = Math.Max(1, (int)Math.Ceiling((x1 - x0) / 0.9f)), nz = Math.Max(1, (int)Math.Ceiling((z1 - z0) / 0.9f));
            for (int i = 0; i <= nx; i++)
                for (int k = 0; k <= nz; k++)
                {
                    float x = x0 + (x1 - x0) * i / nx, z = z0 + (z1 - z0) * k / nz;
                    if (m.HitsItem(x, z, pad) || m.OnPath(x, z, 0.8f)) return false;
                }
            // 놀이터나 장터처럼 꾸며 둔 자리의 한가운데와 바닥에 그린 무늬 위에는 놓지 않는다
            return !m.Marks.Exists(q => Over(q.X0, q.Z0, q.X1, q.Z1, 0.6f)) && !m.Labels.Exists(l => !l.Major && In(l.At, 4.5f));
        }

        /// <summary>한 칸이나 두 칸짜리 작은 집. 정면은 남쪽이고, 마당은 뒤(북쪽)에 붙는다. 정면 문의 자리를 돌려준다.</summary>
        static float House(MapPlan t, Random rng, Style s, Hut hut, float w, float d, bool yard)
        {
            float hw = w * 0.5f, hd = d * 0.5f;
            bool two = w > 10f, side = rng.Next(2) == 0;
            float split = two ? -hw + w * 0.56f : hw;                                  // 칸막이 자리
            float front = two ? (-hw + split) * 0.5f : (float)(rng.Next(3) - 1);       // 정면 문
            float rear = two ? (split + hw) * 0.5f : front;                            // 뒷문: 두 칸이면 안쪽 방에 난다
            var b = new PlanBuilding(hut.Name, hut.Look, -hw, -hd, hw, hd, 3.2f)
                .Outside(At(new PlanDoor(front, 2.2f)), yard || two ? At(new PlanDoor(rear, 2f)) : null, !two && !yard && side ? At(new PlanDoor(0.4f, 2f)) : null);
            if (two) b.InnerZ(split, -hd, hd, new PlanDoor(-0.2f, 2f));
            t.Buildings.Add(b);
            // 비워 둘 자리: 문 앞, 상자, 적
            var taken = new List<(float x0, float z0, float x1, float z1)>();
            void Hold(float x, float z, float rx, float rz) => taken.Add((x - rx, z - rz, x + rx, z + rz));
            foreach (var q in b.Walls) foreach (var o in q.Doors) if (q.AlongX) Hold(o.At, q.Line, 1.25f, 1.7f); else Hold(q.Line, o.At, 1.7f, 1.2f);
            Hold(-hw + 0.95f, -hd + 0.95f, 0.75f, 0.75f);
            Crate(t, hut.Best, -hw + 0.95f, -hd + 0.95f, 0, 0.45f);
            int n = rng.Next(hut.Kit.Length);
            void Room(float a0, float a1)
            {
                float mid = (a0 + a1) * 0.5f;
                Hold(mid, 0, 0.9f, 0.9f);
                t.EnemySpots.Add(new PlanPoint(mid, 0));
                if (hut.Look != PlanLook.Metal && hut.Look != PlanLook.Factory && a1 - a0 > 5.8f) Mark(t, rng.Next(2) == 0 ? MarkLook.Carpet : MarkLook.Dark, mid - 1.5f, -1.1f, mid + 1.5f, 1.1f);
                // 벽 셋을 따라 가구를 붙인다: 뒤(북), 서, 동
                for (int wall = 0; wall < 3; wall++)
                    for (float at = 0.25f; ;)
                    {
                        var k = hut.Kit[n % hut.Kit.Length];
                        var (iw, _, id) = PlanItem.SizeOf(k);
                        float len = wall == 0 ? a1 - a0 : d;
                        if (at + iw > len - 0.25f) break;
                        float c = at + iw * 0.5f, deep = 0.27f + id * 0.5f, x, z, rx, rz;
                        if (wall == 0) { x = a0 + c; z = hd - deep; rx = iw * 0.5f; rz = id * 0.5f; }
                        else { x = wall == 1 ? a0 + deep : a1 - deep; z = hd - c; rx = id * 0.5f; rz = iw * 0.5f; }
                        if (id > 2.4f || taken.Exists(q => q.x0 < x + rx + 0.12f && q.x1 > x - rx - 0.12f && q.z0 < z + rz + 0.12f && q.z1 > z - rz - 0.12f)) { at += 0.35f; if (id > 2.4f) n++; continue; }
                        Put(t, k, wall == 0 ? 0 : wall == 1 ? 270 : 90, x, z);
                        taken.Add((x - rx, z - rz, x + rx, z + rz));
                        at += iw + 0.15f + rng.Next(8) * 0.1f;
                        n++;
                    }
            }
            Room(-hw, split);
            if (two) Room(split, hw);
            t.Labels.Add(new PlanLabel(hut.Name, 0, 0));
            if (!yard) return front;
            // 뒷마당: 담 세 줄 가운데 한 토막을 비워 드나든다
            int count = (int)(w / 4.1f), gate = rng.Next(count);
            for (int i = 0; i < count; i++)
                if (count > 1 && i != gate) Put(t, s.Fence, 0, (i - (count - 1) * 0.5f) * 4.1f, hd + 5.4f);
            if (count == 1) Put(t, s.Fence, 0, 0, hd + 5.4f);
            foreach (float q in new[] { -1f, 1f }) if (count > 1 || q < 0f) Put(t, s.Fence, 90, q * (hw - 0.45f), hd + 2.5f);
            foreach (float q in new[] { -1f, 1f })
            {
                var k = s.Yard[rng.Next(s.Yard.Length)];
                var (iw, _, id) = PlanItem.SizeOf(k);
                float x = q * (hw - 1.1f - Math.Min(iw, id) * 0.5f);
                if (Math.Abs(x - rear) < 1.3f + Math.Min(iw, id) * 0.5f || Math.Max(iw, id) > 4f) continue;
                Put(t, k, iw > id ? (q < 0f ? 270 : 90) : 0, x, hd + 2.8f);
            }
            return front;
        }

        /// <summary>무너진 집터: 벽 토막과 돌무더기. 바닥이 다 남은 집, 반만 남은 집, 흙바닥만 남은 집이 섞이고, 셋에 하나쯤은 누가 피운 모닥불이 있다. 남쪽 벽 절반은 늘 트여 있다.</summary>
        static void Shell(MapPlan t, Random rng, Style s, bool paved)
        {
            int look = rng.Next(3), fire = rng.Next(8);
            // 포장된 동네에서는 바닥을 겹쳐 깔지 않는다 (흙 네모가 포장 위에 뜬다)
            if (paved) { if (look == 2) look = 1; }
            else if (look == 0) Pad(t, -5.2f, -4.6f, 5.2f, 4.6f);
            else if (look == 1) { float e = rng.Next(2) == 0 ? -1f : 1f; Pad(t, Math.Min(e * 5.2f, 0f), -4.6f, Math.Max(e * 5.2f, 0f), 4.6f); }
            else Soil(t, -5f, -4.4f, 5f, 4.4f);
            int gone = look == 0 ? 0 : 1 + rng.Next(2);                                   // 무너져 없어진 뒷벽 (0 이면 둘 다 남음)
            foreach (float x in new[] { -2.65f, 2.65f }) if (gone != (x < 0f ? 1 : 2)) Put(t, K.BrokenWall, 0, x, 5);
            Put(t, K.BrokenWall, 0, rng.Next(2) == 0 ? -2.65f : 2.65f, -5);
            foreach (float x in new[] { -5.7f, 5.7f }) foreach (float z in new[] { -2.6f, 2.6f }) if (rng.Next(100) < (look == 2 ? 50 : 72)) Put(t, K.BrokenWall, 90, x, z);
            if (rng.Next(2) == 0) Put(t, K.BrokenWall, 90, 0.4f, 2);                      // 안쪽 칸막이
            int skip = rng.Next(4), at = 0;
            foreach (var (x, z) in new[] { (-3f, 2.6f), (3.2f, 2.6f), (-3.2f, -1.6f), (3.2f, -1.6f) })
            {
                if (at++ == skip) { Loot(t, ContainerKind.Junk, x, z, 0.6f); continue; }
                if (at - 1 == fire) { Put(t, K.Campfire, 0, x, z); continue; }
                var k = at == 2 ? K.StoneBlocks : s.Yard[rng.Next(s.Yard.Length)];
                var (iw, _, id) = PlanItem.SizeOf(k);
                if (iw <= 3.5f && id <= 2.7f) Put(t, k, 0, x, z);
            }
            Foe(t, 0, -2.4f);
            t.Labels.Add(new PlanLabel("허물어진 집", 0, 0));
        }

        /// <summary>엄폐용 담: 한 줄, 어긋난 두 줄, ㄱ자, ㄷ자. 차지하는 반쪽 크기를 돌려준다.</summary>
        static (float hw, float hd) Cover(MapPlan t, Random rng, K kind, Style s)
        {
            var (w, _, d) = PlanItem.SizeOf(kind);
            float h = w * 0.5f, e = d * 0.5f, reach = h + d + 0.3f;
            switch (rng.Next(4))
            {
                case 0: Put(t, kind, 0, -h - 0.1f, 0, h + 0.1f, 0); return (w + 0.1f, e);
                case 1: Put(t, kind, 0, -h * 0.8f, 1.2f + e, h * 0.8f, -1.2f - e); return (h * 1.8f, 1.2f + d);
                case 2:
                    Put(t, kind, 0, 0, reach - e); Put(t, kind, 90, -h - e - 0.1f, -d * 0.5f);
                    Heart(t, rng, s, h * 0.35f, 0f, h, reach - d);
                    return (h + d + 0.1f, reach);
                default:
                    Put(t, kind, 0, 0, reach - e); Put(t, kind, 90, -h - e - 0.1f, -d * 0.5f, h + e + 0.1f, -d * 0.5f);
                    Heart(t, rng, s, 0f, 0f, h, reach - d);
                    return (h + d + 0.1f, reach);
            }
        }

        /// <summary>담이 감싼 안쪽에 작은 물건 하나 (들어갈 만할 때만).</summary>
        static void Heart(MapPlan t, Random rng, Style s, float x, float z, float hw, float hd)
        {
            var k = s.Yard[rng.Next(s.Yard.Length)];
            var (iw, _, id) = PlanItem.SizeOf(k);
            if (iw * 0.5f + Math.Abs(x) < hw - 0.3f && id * 0.5f + 0.3f < hd) Put(t, k, 0, x, z);
        }

        /// <summary>물건 더미: 뒷줄에 나란히 놓고, 마지막 것은 가끔 앞으로 내놓는다.</summary>
        static (float hw, float hd) Heap(MapPlan t, Random rng, K[] kinds)
        {
            bool front = kinds.Length > 2 && rng.Next(2) == 0;
            int row = front ? kinds.Length - 1 : kinds.Length;
            float wide = 0f, deep = 0f;
            for (int i = 0; i < row; i++) { var q = PlanItem.SizeOf(kinds[i]); wide += q.w + 0.3f; deep = Math.Max(deep, q.d); }
            float at = -wide * 0.5f, ahead = 0f;
            var last = PlanItem.SizeOf(kinds[kinds.Length - 1]);
            if (front) { ahead = last.d + 0.3f; if (last.w > wide) { front = false; ahead = 0f; } }
            float hd = (deep + ahead) * 0.5f;
            for (int i = 0; i < row; i++)
            {
                var q = PlanItem.SizeOf(kinds[i]);
                Put(t, kinds[i], 0, at + 0.15f + q.w * 0.5f, hd - q.d * 0.5f);
                at += q.w + 0.3f;
            }
            if (front) Put(t, kinds[kinds.Length - 1], 0, (float)(rng.NextDouble() - 0.5) * (wide - last.w), -hd + last.d * 0.5f);
            return (wide * 0.5f, hd);
        }

        /// <summary>있던 건물의 바깥벽에서 3.4m 떨어져 울타리를 두른다. 네 귀퉁이와 문 앞은 트여 있고, 한 면을 통째로 건너뛰기도 한다.</summary>
        static void FenceIn(MapPlan m, Random rng, K kind, PlanBuilding b)
        {
            const float Off = 3.4f, Len = 4.15f;
            foreach (var w in b.Walls)
            {
                if (!w.Outer || rng.Next(100) < 30) continue;
                float mid = (w.AlongX ? b.Z0 + b.Z1 : b.X0 + b.X1) * 0.5f, line = w.Line + (w.Line < mid ? -Off : Off), h = PlanItem.SizeOf(kind).w * 0.5f, e = PlanItem.SizeOf(kind).d * 0.5f;
                int n = (int)((w.To - w.From) / Len);
                float at = (w.From + w.To) * 0.5f - (n - 1) * 0.5f * Len;
                for (int i = 0; i < n; i++, at += Len)
                {
                    if (rng.Next(100) < 14 || Array.Exists(w.Doors, q => Math.Abs(q.At - at) < h + 2f)) continue;
                    float x = w.AlongX ? at : line, z = w.AlongX ? line : at, rx = w.AlongX ? h : e, rz = w.AlongX ? e : h;
                    // 같은 줄의 앞 토막과는 맞닿아도 되므로 줄 방향으로는 조금 줄여서 본다
                    if (Clear(m, x - rx + (w.AlongX ? 1f : 0f), z - rz + (w.AlongX ? 0f : 1f), x + rx - (w.AlongX ? 1f : 0f), z + rz - (w.AlongX ? 0f : 1f), 1.05f))
                        Put(m, kind, w.AlongX ? 0 : 90, x, z);
                }
            }
        }
    }
}
