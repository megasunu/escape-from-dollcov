using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.SceneKit;
using K = Dollcov.Core.Progress.PlanProp;

namespace Dollcov.Data
{
    /// <summary>빈 땅을 채우는 작은 장소의 두 번째 묶음. 규칙은 <see cref="SceneKit"/> 과 같다: 물건은 적어 둔 크기 안에만 놓는다.</summary>
    static class StoryScenes
    {
        // ── 동네와 도심 ──

        internal static readonly Scene DollCourt = new Scene("인형 재판정", 16, 14, m =>
        {
            Mark(m, MarkLook.Carpet, -1.1f, -5.6f, 1.1f, 2); Put(m, K.Desk, 0, -1.7f, 4.6f, 0, 4.6f, 1.7f, 4.6f); Put(m, K.Mannequin, 180, 0, 5.8f, -1.8f, 5.8f); Put(m, K.Mannequin, 0, 0, 2);
            foreach (float s in new[] { -1f, 1f }) { Put(m, K.Bench, 180, s * 3.4f, -1, s * 3.4f, -3, s * 3.4f, -5); Put(m, K.Mannequin, 0, s * 3, -2, s * 4.4f, -4); Put(m, K.StoneLantern, 0, s * 6.6f, 4.4f); }
            Put(m, K.Screen, 90, -5.4f, 2); Loot(m, ContainerKind.Junk, 5, 1.6f, 0.6f); Loot(m, ContainerKind.Weapons, -4.4f, 5.4f, 0.45f); Foe(m, 0, -3.6f, 6.4f, -1);
        });
        internal static readonly Scene StreetBarber = new Scene("길가 이발소", 13, 10, m =>
        {
            Mark(m, MarkLook.Tile, -4.6f, -2.6f, 4.6f, 3); Put(m, K.Sink, 0, -3, 3.4f, -1.2f, 3.4f, 0.6f, 3.4f); Put(m, K.Sofa, 180, -3, 0.8f); Put(m, K.Mannequin, 0, 0, 1.6f, 1.4f, 1.2f); Put(m, K.CashDesk, 90, 4.4f, 1.6f); Put(m, K.Bench, 0, -1.6f, -3.4f); Put(m, K.Planter, 0, 1, -3.4f, -5.2f, 2); Put(m, K.Stall, 180, 3.6f, -2.6f);
            Loot(m, ContainerKind.Medical, 2.8f, 3.4f, 0.6f); Foe(m, -0.6f, -1);
        });
        internal static readonly Scene BikeShop = new Scene("자전거 고치는 곳", 14, 11, m =>
        {
            Put(m, K.BikeRack, 0, -4.6f, 3, -1.8f, 3); Put(m, K.Workbench, 0, 1.6f, 4.2f); Put(m, K.Stall, 90, 5, 1); Put(m, K.BikeRack, 74, -3.6f, -1.4f); Put(m, K.Boxes, 0, 4.4f, 4.2f); Put(m, K.Bench, 0, 0, -3.8f); Put(m, K.CableReel, 0, 3.4f, -3.4f); Put(m, K.StoneLantern, 0, -5.8f, -3.8f);
            Loot(m, ContainerKind.Junk, 1, 1.4f, 0.7f); Foe(m, 0.6f, -1);
        });
        internal static readonly Scene StreetBand = new Scene("거리 연주 자리", 14, 11, m =>
        {
            Mark(m, MarkLook.Carpet, -3.4f, 0.6f, 3.4f, 4.6f); Put(m, K.Piano, 180, -2, 3.4f); Put(m, K.Mannequin, 180, 0.4f, 3, 1.8f, 3.6f, -2, 2.3f); Put(m, K.Generator, 0, 5, 3.8f); Put(m, K.Bench, 180, -3, -1.4f, 0.6f, -1.6f, -1.4f, -3.6f); Put(m, K.Mannequin, 0, 3.4f, -1.8f, 4.2f, -3); Put(m, K.StoneLantern, 0, -5.4f, 1, 5.4f, 0.6f);
            Loot(m, ContainerKind.Junk, -5, 3.8f, 0.6f); Foe(m, 0, -0.2f);
        });
        internal static readonly Scene BookFair = new Scene("헌책 장터", 16, 12, m =>
        {
            Put(m, K.Bookshelf, 0, -5.4f, 4.4f, -3.4f, 4.4f, 0.4f, 4.4f, 2.4f, 4.4f); Put(m, K.Table, 0, -4.4f, 1, -1.4f, 1.2f, 1.6f, 1); Put(m, K.Stall, 270, 5.4f, 1.6f); Put(m, K.Bookshelf, 90, -7, 0.4f); Put(m, K.Boxes, 14, -3, -2, 3.4f, -1.8f); Put(m, K.Bench, 0, -0.2f, -4.4f); Put(m, K.StoneLantern, 0, 4.8f, -4); Put(m, K.Rug, 0, -5, -4);
            Loot(m, ContainerKind.Junk, -1.4f, 4.2f, 0.7f); Loot(m, ContainerKind.Medical, 6, -1.6f, 0.4f); Foe(m, 0.4f, -0.8f);
        });

        internal static readonly Scene PhotoSpot = new Scene("사진 찍던 자리", 12, 9, m =>
        {
            Put(m, K.Screen, 0, -1.4f, 3.2f, 0.8f, 3.2f); Put(m, K.Bench, 0, -0.4f, 1.8f); Put(m, K.Mannequin, 180, -2.4f, 1.8f, 1.8f, 1.6f); Put(m, K.Mannequin, 0, 0, -1.8f); Put(m, K.StoneLantern, 0, -3.8f, -0.4f, 3.8f, -0.6f); Put(m, K.Boxes, 0, 4, 2.6f); Put(m, K.Planter, 0, -4.4f, 2.8f, -2, -3, 2, -3);
            Loot(m, ContainerKind.Junk, 4.4f, -2.8f, 0.5f); Foe(m, 1.4f, -0.2f);
        });
        internal static readonly Scene ToyCart = new Scene("장난감 수레", 11, 9, m =>
        {
            Put(m, K.Stall, 0, -1.6f, 2.2f); Put(m, K.DollRack, 90, 2.4f, 1.4f); Put(m, K.Mannequin, 160, -3.8f, 0.4f, 0.4f, -0.4f); Put(m, K.Sandbox, 0, -2, -2.2f); Put(m, K.Seesaw, 80, 1.8f, -2.2f); Put(m, K.Boxes, 0, 4.2f, 3); Put(m, K.Planter, 0, 4.4f, -3);
            Loot(m, ContainerKind.Junk, -4.4f, 3.2f, 0.6f); Foe(m, 3.8f, -0.8f);
        });

        // ── 일터 ──

        internal static readonly Scene CableWorks = new Scene("전선 감는 터", 18, 13, m =>
        {
            Pad(m, -8, -5.5f, 8, 5.5f); for (int i = 0; i < 5; i++) if (i != 2) Put(m, K.CableReel, i * 7, -6.4f + i * 2.2f, 4); Put(m, K.CableReel, 90, -6.6f, 1.2f); Put(m, K.Truck, 84, -1.6f, -3.4f); Put(m, K.PowerBox, 0, 6, 4); Put(m, K.Generator, 0, 6, 1.4f); Put(m, K.PipeStack, 90, 0.4f, 0.8f); Put(m, K.Boxes, 0, 5.8f, -3.6f);
            Loot(m, ContainerKind.Weapons, 7, -1, 0.5f); Loot(m, ContainerKind.Junk, -6.8f, -4.4f, 0.6f); Foe(m, -4.6f, -0.8f, 4.2f, -1.6f);
        });
        internal static readonly Scene DollWorkshop = new Scene("인형 고치는 작업대", 16, 12, m =>
        {
            Pad(m, -7, -5, 7, 5); Put(m, K.Workbench, 0, -4.4f, 4, -1.8f, 4); Put(m, K.Capsule, 0, 1.4f, 3.8f, 3.2f, 3.8f); Put(m, K.OpTable, 90, -2.8f, 0.8f); Put(m, K.Mannequin, 30, 0.4f, 1); Put(m, K.Mannequin, 200, 5.6f, 1.2f, 6, -0.6f); Put(m, K.Press, 0, 4.4f, -3.2f); Put(m, K.DollPile, 0, -4.6f, -3); Put(m, K.ServerRack, 0, 5.6f, 3.8f); Put(m, K.Boxes, 0, 0.2f, -3.6f);
            Loot(m, ContainerKind.Medical, -6.2f, 1.4f, 0.6f); Loot(m, ContainerKind.Junk, 2.2f, -4, 0.5f); Foe(m, 1.8f, -0.8f);
        });
        internal static readonly Scene PartsDealer = new Scene("부품 장수", 15, 12, m =>
        {
            Put(m, K.Truck, 90, -2.4f, 4.2f); Put(m, K.Stall, 180, -3.8f, 0.4f, 0, 0.4f); Put(m, K.Shelf, 90, 5.6f, 2.8f); Put(m, K.PalletStack, 0, 3.2f, 4.2f); Put(m, K.Boxes, 0, 3, 0.2f, -6.2f, -1.8f); Put(m, K.Locker, 90, 5.8f, -0.6f); Put(m, K.Barrier, 0, -2, -4); Put(m, K.StoneLantern, 0, 1, -4);
            Loot(m, ContainerKind.Weapons, 3.6f, 2.2f, 0.6f); Loot(m, ContainerKind.Junk, 4.4f, -4, 0.6f); Foe(m, 0.4f, -2);
        });
        internal static readonly Scene Hearth = new Scene("떠돌이의 모닥불", 13, 12, m =>
        {
            Put(m, K.Campfire, 0, 0, 0); Put(m, K.Sofa, 180, 0, 2.6f); Put(m, K.Bench, 90, -3, 0); Put(m, K.Boxes, 0, 3, 0.6f); Put(m, K.Tent, 20, -4, 4); Put(m, K.Tent, 340, 4.2f, 4); Put(m, K.ClothesLine, 0, -1, -4.4f); Put(m, K.Dumpster, 0, 4.4f, -3.4f); Put(m, K.Television, 0, 0.6f, -2.4f);
            Loot(m, ContainerKind.Junk, -4.6f, -2.6f, 0.7f); Loot(m, ContainerKind.Medical, 1.6f, 4.8f, 0.5f); Foe(m, 1.8f, -1);
        });

        // ── 숲과 물가 ──

        internal static readonly Scene SpiritPosts = new Scene("허수아비 들머리", 14, 12, m =>
        {
            foreach (float s in new[] { -1f, 1f }) { Put(m, K.Scarecrow, 180, s * 2, -3, s * 2.2f, -0.6f, s * 2, 1.8f); Put(m, K.StoneLantern, 0, s * 4, -3.8f, s * 4.4f, 2.6f); Put(m, K.StoneBlocks, s < 0f ? 80 : 100, s * 5.4f, -0.6f); }
            Put(m, K.Statue, 180, 0, 4.2f); Put(m, K.Planter, 0, -1.6f, 4.6f, 1.6f, 4.6f);
            Loot(m, ContainerKind.Medical, 3, 4.8f, 0.6f); Foe(m, 0, 0.6f);
        });
        internal static readonly Scene Lookout = new Scene("망루 초소", 16, 14, m =>
        {
            Put(m, K.WatchTower, 0, -3, 3); Put(m, K.Sandbags, 0, -4.6f, -2.4f, -1.8f, -2.4f, 1, -2.4f); Put(m, K.Sandbags, 90, 3.4f, 0.4f); Put(m, K.BarbedWire, 0, -4, -5, -0.6f, -5, 2.8f, -5); Put(m, K.Table, 0, 0.8f, 2.4f); Put(m, K.Tent, 90, 5.4f, 4.4f); Put(m, K.Campfire, 0, 1.4f, 5.4f); Put(m, K.Generator, 0, -6.4f, 0.4f); Put(m, K.Flagpole, 0, 6, 0);
            Loot(m, ContainerKind.Weapons, -6.4f, 4.4f, 0.8f); Loot(m, ContainerKind.Junk, 5.8f, -2.6f, 0.5f); Foe(m, -1, 0, 5, 1.6f);
        });
        internal static readonly Scene NetMenders = new Scene("그물 깁는 곳", 17, 12, m =>
        {
            Soil(m, -7, -4.6f, 7, 4.6f); Put(m, K.FishRack, 0, -5, 3.8f, -0.8f, 4); Put(m, K.Boat, 78, 1.8f, 0.2f); Put(m, K.SewingTable, 0, -4.6f, 0.8f); Put(m, K.Bench, 0, -4.6f, -0.8f); Put(m, K.ClothesLine, 0, -1, -3.8f); Put(m, K.Shed, 270, 6.4f, 4); Put(m, K.Boxes, 0, 3.4f, -3.4f); Put(m, K.StoneLantern, 0, 6.6f, -3.8f);
            Loot(m, ContainerKind.Junk, -7, 1.6f, 0.6f); Loot(m, ContainerKind.Weapons, 5, -2, 0.45f); Foe(m, -1.8f, -1.6f);
        });
        internal static readonly Scene EmptyPen = new Scene("빈 가축 우리", 18, 14, m =>
        {
            Soil(m, -7.6f, -4.4f, 2.4f, 4.4f); Put(m, K.PicketFence, 0, -5.8f, 4.8f, -1.6f, 4.8f, -5.8f, -4.8f, 0.6f, -4.8f); Put(m, K.PicketFence, 90, -8.2f, 2.4f, -8.2f, -2.4f, 2.9f, -2.4f);
            Put(m, K.HayBale, 0, -6.4f, 3, -4.6f, 3.2f); Put(m, K.Sink, 0, -5, -3.4f); Put(m, K.Mannequin, 90, -2, 0.4f, -4.4f, -0.6f); Put(m, K.Shed, 270, 6.6f, 3.6f); Put(m, K.Tractor, 24, 6, -2.6f); Put(m, K.Well, 0, 3.4f, 5); Put(m, K.HayBale, 90, 5.8f, 1);
            Loot(m, ContainerKind.Junk, 0.6f, -2.8f, 0.7f); Loot(m, ContainerKind.Medical, 4, -5.4f, 0.4f); Foe(m, 0, 2, 4.2f, -0.6f);
        });

        // ── 눈밭 ──

        internal static readonly Scene SledStop = new Scene("썰매 정거장", 18, 13, m =>
        {
            Put(m, K.Shed, 0, -6, 4); Put(m, K.Snowmobile, 10, -2.8f, 3.2f, -0.8f, 3.4f); Put(m, K.HayBale, 0, 2, 4.4f, 3.9f, 4.4f); Put(m, K.SnowPile, 0, 6.6f, 3.6f, -6.4f, -4); Put(m, K.Bench, 0, -4.6f, -0.6f); Put(m, K.Campfire, 0, -1.4f, -1.4f); Put(m, K.LogPile, 0, 2.8f, -4); Put(m, K.Snowmobile, 78, 4.4f, 0); Put(m, K.TrailSign, 0, 7.4f, -2.4f); Put(m, K.StoneLantern, 0, -7.2f, 1);
            Loot(m, ContainerKind.Junk, -3.6f, -3.8f, 0.6f); Loot(m, ContainerKind.Weapons, 1.8f, 2.2f, 0.45f); Foe(m, 1, -0.6f, -7, -1);
        });
        internal static readonly Scene WarmTent = new Scene("몸 녹이는 천막", 16, 13, m =>
        {
            Put(m, K.Tent, 90, -4.4f, 3.4f); Put(m, K.Tent, 270, 4.4f, 3.4f); Put(m, K.Campfire, 0, 0, 2.4f); Put(m, K.Campfire, 0, -0.4f, -2.6f); Put(m, K.Bench, 0, 0, 5); Put(m, K.Bench, 90, -3, -2.6f, 2.4f, -2.6f); Put(m, K.Generator, 0, 6, -0.6f); Put(m, K.Bed, 90, -5.4f, 0.4f); Put(m, K.Boxes, 0, 5.4f, -3.4f); Put(m, K.SnowPile, 0, -5.6f, -4.6f, 1.8f, -5.2f); Put(m, K.Snowman, 200, -7, -2);
            Loot(m, ContainerKind.Medical, 3.2f, 0.4f, 0.7f); Loot(m, ContainerKind.Junk, 7, 1.6f, 0.4f); Foe(m, -1.4f, 0);
        });

        internal static readonly Scene[] Town = { PhotoSpot, ToyCart, DollCourt, StreetBarber, BikeShop, StreetBand, BookFair, PartsDealer, EmptyPen };
        internal static readonly Scene[] City = { DollCourt, BookFair, Hearth };
        internal static readonly Scene[] CityGap = { PhotoSpot, ToyCart, StreetBarber, BikeShop, StreetBand, Hearth };
        internal static readonly Scene[] Garden = { PhotoSpot, ToyCart, BikeShop, StreetBand, BookFair, EmptyPen };
        internal static readonly Scene[] Industry = { CableWorks, DollWorkshop, PartsDealer, Hearth };
        internal static readonly Scene[] Wild = { SpiritPosts, Lookout, EmptyPen, Hearth, DollCourt };
        internal static readonly Scene[] Marsh = { NetMenders, SpiritPosts, Lookout, EmptyPen, Hearth };
        internal static readonly Scene[] Cold = { SledStop, WarmTent, CableWorks, Lookout };
        internal static readonly Scene[] ColdWild = { SledStop, WarmTent, SpiritPosts, Lookout };
    }
}
