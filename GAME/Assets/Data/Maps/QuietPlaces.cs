using System.Collections.Generic;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;
using static Dollcov.Data.SceneKit;
using K = Dollcov.Core.Progress.PlanProp;

namespace Dollcov.Data
{
    /// <summary>
    /// 걸을 거리가 밋밋하던 빈 곳에 하나씩 놓은 작은 장소. <see cref="StoryScenes"/> 와 달리 저마다 한 지도에 한 번만 나오고, 자리도 손으로 정했다.
    /// 무슨 일이 있었는지는 글로 적지 않고 물건의 놓임새로만 보인다. 다른 것을 모두 놓은 뒤에 부르므로 이미 있던 것의 자리는 바뀌지 않는다.
    /// 물건은 적어 둔 크기 안에만 놓고, 상자와 적 자리는 한둘씩만 둔다.
    /// </summary>
    public static class QuietPlaces
    {
        /// <summary>놓은 장소 하나: 지도, 이름, 가운데 자리, 차지하는 크기 (돌린 뒤).</summary>
        public readonly struct Spot
        {
            public readonly string Map, Name;
            public readonly float X, Z, W, D;
            internal readonly Scene Scene;
            internal readonly int Turns;
            internal Spot(string map, Scene s, float x, float z, int turns)
            {
                Map = map; Name = s.Name; X = x; Z = z; Scene = s; Turns = turns;
                W = turns % 2 == 0 ? s.W : s.D; D = turns % 2 == 0 ? s.D : s.W;
            }
        }

        // ── 공업 항만 ──

        // 닫힌 배급대 앞에 아직도 줄을 선 인형들. 맨 끝의 하나는 돌아섰다
        static readonly Scene RationLine = new Scene("배급 자리", 16, 16, m =>
        {
            Put(m, K.Stall, 0, -3, 5.6f, 0.6f, 5.6f); Put(m, K.PalletStack, 0, 3.6f, 6, 5.2f, 6); Put(m, K.Boxes, 12, 3.8f, 4);
            Put(m, K.Barrier, 90, -4.4f, 2, -4.4f, -0.8f, -1, 2, -1, -0.8f);
            Put(m, K.Mannequin, 180, -2.6f, 2.8f, -2.8f, 1.3f, -2.5f, -0.3f, -2.7f, -2); Put(m, K.Mannequin, 40, -1.6f, -3.8f);
            Put(m, K.Truck, 84, 2.6f, -5.8f); Put(m, K.Sandbags, 90, 5.4f, 0.4f); Put(m, K.Table, 0, 3.2f, 0.8f); Put(m, K.Boxes, 30, -5.4f, -5.2f);
            Loot(m, ContainerKind.Junk, -6, 5.4f, 0.6f); Loot(m, ContainerKind.Medical, 3.4f, -1.6f, 0.5f); Foe(m, 1.4f, 2.6f, 0.8f, -2.8f);
        });
        // 부두에서 끌어 올린 차: 감아 올리던 줄과 기계, 젖은 자국, 옆에 가려 둔 둘
        static readonly Scene RaisedCar = new Scene("물에서 건진 차", 16, 14, m =>
        {
            Mark(m, MarkLook.Dark, -1.8f, -6, 1.8f, 2.6f); Put(m, K.Car, 8, 0, 0); Put(m, K.Machine, 0, 0, 5); Put(m, K.CableReel, 0, 2.6f, 5, -2.6f, 5.2f);
            Put(m, K.Barrier, 90, -3.2f, -1, 3.2f, -1.8f); Put(m, K.Screen, 90, 4, 0.6f); Put(m, K.Bed, 90, 5.8f, 1.4f, 5.8f, -0.2f); Put(m, K.Mannequin, 270, -4.8f, 1.2f); Put(m, K.Boxes, 20, -5.6f, -2.8f); Put(m, K.Boxes, 0, -4.2f, -4.4f);
            Put(m, K.Generator, 0, 5.6f, 4.8f); Put(m, K.PipeStack, 90, 4, -5);
            Loot(m, ContainerKind.Weapons, -6.4f, 3.6f, 0.5f); Foe(m, -1.8f, 3.4f);
        });
        // 바다를 보고 피운 세 줄 불과 깃대, 밤새 무전기를 지킨 탁자
        static readonly Scene SignalFires = new Scene("신호 불 자리", 16, 13, m =>
        {
            Put(m, K.Campfire, 0, -5, -3.6f, 0, -4.4f, 5, -3.6f); Put(m, K.Flagpole, 0, 0, -1.6f); Put(m, K.Mannequin, 0, -2.2f, -2, 2.4f, -1.6f);
            Put(m, K.Table, 0, -1.6f, 2); Put(m, K.Bench, 0, -1.6f, 3.6f); Put(m, K.Generator, 90, 1.2f, 2.4f); Put(m, K.Tent, 90, 5, 3.6f); Put(m, K.LogPile, 0, -5.2f, 4.6f); Put(m, K.Sandbags, 90, -6.6f, 0.4f); Put(m, K.BrokenWall, 90, 7.2f, -0.8f);
            Loot(m, ContainerKind.Junk, 2.4f, 5, 0.6f); Foe(m, -3.8f, 1, 4, 0.4f);
        });
        // 길가 사고: 짐차가 옆구리를 들이받고 짐이 한쪽으로 쏟아졌다
        static readonly Scene SideCrash = new Scene("길가 사고 자리", 15, 14, m =>
        {
            Mark(m, MarkLook.Dark, -6.6f, -1.2f, -2.6f, 0.2f); Put(m, K.Car, 62, -0.6f, 1.6f); Put(m, K.Truck, 348, 3.6f, 0.4f);
            Put(m, K.Boxes, 25, -1.4f, -2); Put(m, K.Boxes, 70, 0.4f, -3.4f); Put(m, K.Boxes, 10, -3.4f, -3.2f); Put(m, K.Crib, 30, -1.2f, -5); Put(m, K.Sofa, 200, -5, -4.8f); Put(m, K.Television, 160, 2.6f, -5.2f);
            Put(m, K.Barrier, 12, -5.4f, 4.4f, -2.4f, 5); Put(m, K.Mannequin, 210, -4.6f, 2); Put(m, K.Bench, 180, 1, 5.6f);
            Loot(m, ContainerKind.Junk, -6, -2.4f, 0.6f); Loot(m, ContainerKind.Medical, 0.2f, 4.2f, 0.45f); Foe(m, -3, -0.8f);
        });

        // ── 폐쇄 주거 구역 ──

        // 공중전화 앞에 놓인 짐과 끝나지 않은 차례
        static readonly Scene LastCalls = new Scene("공중전화 줄", 16, 12, m =>
        {
            Mark(m, MarkLook.Tile, -5.4f, -0.4f, 1.4f, 4.6f); Put(m, K.PhoneBooth, 0, -4, 3.6f, -2, 3.6f, 0, 3.6f);
            Put(m, K.Mannequin, 180, -4, 1.8f, -2, 2, -2.2f, 0.4f, -1.9f, -1.3f); Put(m, K.Mannequin, 90, 0.8f, 0.4f); Put(m, K.Boxes, 15, -3.6f, -0.4f); Put(m, K.Boxes, 40, 0, -2.4f);
            Put(m, K.Bench, 90, 2.6f, 2.4f); Put(m, K.Car, 78, 4, -3.4f); Put(m, K.Hedge, 0, -4.4f, -4.4f); Put(m, K.Mailbox, 0, 2, 4.6f); Put(m, K.GardenWall, 90, 6.8f, 2.4f); Put(m, K.Crib, 0, 4.6f, 1.2f);
            Loot(m, ContainerKind.Junk, 5, 4.4f, 0.6f); Foe(m, -5.6f, -1.4f);
        });
        // 살림으로 막은 길목: 옷장과 냉장고, 피아노까지 내다 쌓았고 뒤쪽에 밥을 짓던 불이 있다
        static readonly Scene HomeBarricade = new Scene("살림으로 쌓은 방벽", 16, 12, m =>
        {
            Put(m, K.Wardrobe, 4, -6.4f, -2.2f); Put(m, K.Fridge, 350, -5, -2.1f); Put(m, K.Sofa, 176, -3.2f, -2.4f); Put(m, K.Piano, 8, -1, -2.2f); Put(m, K.Bookshelf, 355, 2.6f, -2.3f); Put(m, K.Washer, 20, 4.2f, -2.1f); Put(m, K.Bathtub, 84, 6, -2.4f);
            Put(m, K.BarbedWire, 0, -4.6f, -4.8f, 0.6f, -4.8f, 4.6f, -4.8f); Put(m, K.Campfire, 0, -1, 2); Put(m, K.Bench, 180, -1, 3.8f); Put(m, K.Bed, 90, 4.4f, 3.6f); Put(m, K.Table, 0, -4.4f, 1.8f); Put(m, K.Mannequin, 0, -2.4f, -0.8f, 5, -0.6f); Put(m, K.Sandbags, 90, 7, 1.2f);
            Loot(m, ContainerKind.Weapons, -6, 4.2f, 0.55f); Loot(m, ContainerKind.Junk, 2, 4.4f, 0.5f); Foe(m, 1.4f, 0.4f);
        });
        // 인형을 고치던 천막: 재봉대와 걸어 둔 옷, 다 고친 줄과 손대지 못한 더미
        static readonly Scene MendingTent = new Scene("인형 고치던 천막", 13, 16, m =>
        {
            Put(m, K.Tent, 0, -3.4f, 5.4f, 0.4f, 5.4f); Put(m, K.SewingTable, 0, -3.2f, 1.8f); Put(m, K.Workbench, 0, 0, 1.8f); Put(m, K.DollRack, 90, 4.8f, 4); Put(m, K.OpTable, 90, -0.4f, -0.6f); Put(m, K.Screen, 90, 2.4f, 0);
            Put(m, K.Mannequin, 270, 4.8f, 1.4f, 4.8f, 0.2f, 4.8f, -1); Put(m, K.DollPile, 0, -3, -4.4f); Put(m, K.ClothesLine, 0, 2.8f, -3); Put(m, K.Boxes, 0, 4.4f, -5.4f); Put(m, K.StoneLantern, 0, 1, -6); Put(m, K.Bench, 90, -5.2f, 0);
            Loot(m, ContainerKind.Medical, 3.2f, 6.4f, 0.6f); Foe(m, 1.8f, -4.6f);
        });
        // 놀이 물건을 둘러 놓은 작은 무덤 셋
        static readonly Scene LittleGraves = new Scene("작은 무덤가", 15, 12, m =>
        {
            Soil(m, -3.4f, 0.4f, 3.4f, 3.4f); Put(m, K.Grave, 0, -2, 2.6f, 0, 2.6f, 2, 2.6f); Put(m, K.Planter, 0, -4.2f, 2.8f, 4.2f, 2.8f); Put(m, K.StoneLantern, 0, -3.2f, -0.6f, 3.2f, -0.6f);
            Put(m, K.Crib, 20, -5.6f, 0.4f); Put(m, K.Seesaw, 100, 5.8f, 0); Put(m, K.Mannequin, 180, -1, -0.8f, 1.1f, -1); Put(m, K.Bench, 180, 0, -3); Put(m, K.Hedge, 0, -3.8f, 4.9f, 0, 4.9f, 3.8f, 4.9f); Put(m, K.PicketFence, 0, -4.6f, -4.8f, 4.6f, -4.8f);
            Loot(m, ContainerKind.Junk, 6, 3.6f, 0.5f); Foe(m, -3.4f, -2.8f);
        });

        // ── 안개 숲 ──

        // 하늘에서 보라고 흰 천으로 놓은 가위표와 꺼진 불, 비어 있는 천막
        static readonly Scene SkyMark = new Scene("하늘에 보낸 표시", 18, 16, m =>
        {
            for (int i = -3; i <= 3; i++) { Mark(m, MarkLook.White, i * 1.3f - 0.7f - 2, i * 1.3f - 0.7f, i * 1.3f + 0.7f - 2, i * 1.3f + 0.7f); if (i != 0) Mark(m, MarkLook.White, i * 1.3f - 0.7f - 2, -i * 1.3f - 0.7f, i * 1.3f + 0.7f - 2, -i * 1.3f + 0.7f); }
            m.NoTrees.Add(new PlanRoad(-8.6f, -7.6f, 4.4f, 7.6f));
            Put(m, K.Campfire, 0, -2, 6.6f, -2, -6.4f); Put(m, K.Tent, 70, 6, 4); Put(m, K.Tent, 110, 6, -3.8f); Put(m, K.Boxes, 15, 4.4f, 0.4f); Put(m, K.Mannequin, 90, 3.8f, 2.2f); Put(m, K.FallenTree, 84, -8, 0); Put(m, K.LogPile, 0, 4, 6.8f); Put(m, K.StoneBlocks, 90, 7.2f, 0); Put(m, K.Sandbags, 0, 2, -6.4f);
            Loot(m, ContainerKind.Medical, 6.4f, -6.6f, 0.6f); Foe(m, 2.2f, 4.6f);
        });
        // 줄지어 멈춘 짐수레와 이불을 편 자리: 불 하나에 모여 밤을 지냈다
        static readonly Scene CartHalt = new Scene("피란 수레가 멈춘 자리", 16, 15, m =>
        {
            m.NoTrees.Add(new PlanRoad(-6.4f, -3, 6.4f, 4)); Put(m, K.Campfire, 0, 0, 0); Put(m, K.Rug, 90, -4.2f, 0.4f, 4.2f, 0.4f); Put(m, K.MineCart, 80, -5, 5.4f); Put(m, K.MineCart, 96, -1.4f, 5.6f); Put(m, K.MineCart, 60, 2.2f, 5.4f);
            Put(m, K.Boxes, 20, 4.8f, 5.6f); Put(m, K.Crib, 0, -1.8f, 2.6f); Put(m, K.Sofa, 20, 1.4f, -2.8f); Put(m, K.ClothesLine, 90, -6.8f, -1); Put(m, K.GrandClock, 15, -3.2f, -3.2f); Put(m, K.Mannequin, 90, 2.2f, 1.4f); Put(m, K.Mannequin, 300, -2, -1); Put(m, K.Wheelchair, 200, 4.4f, -2.2f); Put(m, K.LogPile, 0, -2.4f, -6); Put(m, K.Rock, 20, 5.2f, -5.4f);
            Loot(m, ContainerKind.Junk, 6.6f, 3, 0.6f); Foe(m, 1.2f, 3.2f, -5.2f, -4.4f);
        });
        // 급히 묻던 자리: 세운 돌 넷, 파 놓고 채우지 못한 구덩이 셋, 아직 내리지 못한 짐
        static readonly Scene OpenGraves = new Scene("파다 만 무덤", 17, 15, m =>
        {
            Soil(m, -6.6f, -1, 3, 5.6f); Put(m, K.Grave, 0, -5.2f, 4.8f, -2.9f, 4.8f, -0.6f, 4.8f, 1.7f, 4.8f);
            foreach (float x in new[] { -5.2f, -2.9f, -0.6f }) Mark(m, MarkLook.Dark, x - 0.6f, -0.4f, x + 0.6f, 1.7f);
            Put(m, K.Truck, 10, 5.6f, 0.4f); Put(m, K.DollPile, 20, 3.8f, -5.2f); Put(m, K.Screen, 0, -2.2f, -3); Put(m, K.Bed, 90, -2.4f, -4.4f); Put(m, K.Mannequin, 180, 1.6f, 0.6f); Put(m, K.StoneLantern, 0, -7.4f, 5.6f, -7.4f, -1.6f); Put(m, K.Boxes, 0, -6.4f, -4.4f);
            Loot(m, ContainerKind.Medical, 0.4f, -2, 0.5f); Foe(m, 1.4f, 2.6f);
        });
        // 수색대의 탁자: 펼친 판과 등불, 돌아오지 않은 이들의 천막
        static readonly Scene SearchParty = new Scene("수색대 자리", 17, 13, m =>
        {
            Put(m, K.Table, 0, -0.8f, 0.6f, 0.8f, 0.6f); Put(m, K.Screen, 0, -2, 3.2f, 0.4f, 3.2f); Put(m, K.Mannequin, 180, -0.4f, -1); Put(m, K.Mannequin, 90, 2.6f, 0.4f); Put(m, K.StoneLantern, 0, -3, 1, 4, 2.6f);
            Put(m, K.Tent, 30, -6, 3.6f); Put(m, K.Tent, 330, 6.4f, 4); Put(m, K.Tent, 90, -5.8f, -2.4f); Put(m, K.Generator, 0, 3.2f, 5); Put(m, K.BikeRack, 0, 5.4f, -3.4f); Put(m, K.TrailSign, 0, 0.8f, -5); Put(m, K.LogPile, 0, -2, -4.4f);
            Loot(m, ContainerKind.Weapons, -3.4f, 5.2f, 0.5f); Foe(m, 2.6f, -2.2f);
        });

        // ── 산속 리조트 ──

        // 전파 중계 오두막: 탑 하나와 헛간, 쓰러진 접시 쪽으로 끌다 만 전선
        static readonly Scene RelayHut = new Scene("전파 중계 오두막", 17, 15, m =>
        {
            Pad(m, -7, 0.4f, 1, 6); Put(m, K.RadioTower, 0, -5, 3.8f); Put(m, K.Shed, 0, -1.2f, 4.4f); Put(m, K.PowerBox, 90, 1.8f, 4.4f);
            Put(m, K.CableReel, 20, -1.8f, 1.6f); Put(m, K.CableReel, 70, 1.6f, -0.8f); Put(m, K.CableReel, 100, 4.6f, -2.4f); Put(m, K.Table, 0, -4.6f, -1.2f); Put(m, K.Television, 0, -4.6f, -2.9f); Put(m, K.Bench, 90, -6.8f, -1.2f);
            Put(m, K.Campfire, 0, -1.4f, -3); Put(m, K.Tent, 40, 5.6f, 2); Put(m, K.Sandbags, 0, -2.2f, -6, 0.8f, -6); Put(m, K.WireFence, 90, -8, 3.4f); Put(m, K.FallenTree, 4, 5.4f, -6);
            Loot(m, ContainerKind.Weapons, 4.2f, 5.8f, 0.55f); Foe(m, 0.2f, 0.6f);
        });
        // 길을 벗어난 관광버스: 짐칸을 비운 채 나무 사이에 섰고 손님들이 둘러앉았다
        static readonly Scene TourBus = new Scene("길 잃은 관광버스", 13, 17, m =>
        {
            Put(m, K.Bus, 12, -2.6f, 2); Put(m, K.Boxes, 20, 1.4f, 5.2f); Put(m, K.Boxes, 50, 3, 3.8f); Put(m, K.LuggageCart, 340, 4.8f, 5.8f); Put(m, K.Campfire, 0, 2.4f, -1.6f); Put(m, K.Bench, 0, 2.4f, 0.6f); Put(m, K.Bench, 90, 5, -1.6f);
            Put(m, K.Mannequin, 90, 4, -2.8f); Put(m, K.Mannequin, 180, 1.4f, -3.6f, 3, -3.8f); Put(m, K.TrailSign, 0, -4.6f, -5.4f); Put(m, K.Tent, 80, 1.2f, -6.4f); Put(m, K.Barrier, 20, -3, -7);
            Loot(m, ContainerKind.Junk, 5, 2.4f, 0.6f); Loot(m, ContainerKind.Medical, 4.8f, -6, 0.45f); Foe(m, 0.4f, -1);
        });
        // 물을 떠다 살피던 천막: 줄지은 물통과 어항, 덮어 둔 하나
        static readonly Scene WaterSampling = new Scene("물 살피던 천막", 17, 13, m =>
        {
            Pad(m, -6.4f, -2.4f, 3, 4.6f); Put(m, K.Aquarium, 0, -5.2f, 3.6f, -3.2f, 3.6f); Put(m, K.Table, 0, -0.8f, 3.4f); Put(m, K.ServerRack, 0, 1.2f, 3.6f); Put(m, K.Capsule, 90, -5.4f, 0.4f); Put(m, K.OpTable, 90, -2.2f, 0.4f); Put(m, K.Screen, 90, 0, 0.2f); Put(m, K.Mannequin, 0, -2.6f, 1.9f);
            Put(m, K.Tent, 90, 5.6f, 3.6f); Put(m, K.Generator, 0, 5, 0.4f); Put(m, K.Boat, 76, 3, -4.4f); Put(m, K.Boxes, 0, -4.6f, -4); Put(m, K.Barrier, 90, -7.4f, 1.4f, -7.4f, -2);
            Loot(m, ContainerKind.Medical, -2, -4, 0.6f); Foe(m, 2, -1);
        });
        // 연구소 마당에서 멈춘 대피 줄: 노란 선 위의 인형들과 들것, 문 닫힌 구급차
        static readonly Scene EvacLine = new Scene("멈춘 대피 줄", 14, 17, m =>
        {
            Outline(m, MarkLook.Yellow, -5, -7.6f, -2, 4, 0.14f); Put(m, K.Ambulance, 84, -2, 6.4f); Put(m, K.Mannequin, 180, -3.5f, 3, -3.6f, 1.2f, -3.3f, -0.6f, -3.5f, -2.5f); Put(m, K.Wheelchair, 180, -3.5f, -4.4f); Put(m, K.Mannequin, 200, -3.4f, -6.2f);
            Put(m, K.Barrier, 90, -6, 2.4f, -6, -1, -6, -4.4f); Put(m, K.Bed, 0, 0.4f, 1.6f, 2.2f, 1.6f); Put(m, K.Screen, 0, 1.2f, 3.4f); Put(m, K.LuggageCart, 20, 4.4f, -3.4f); Put(m, K.Boxes, 0, 1, -2.6f); Put(m, K.Capsule, 0, 5.4f, 3); Put(m, K.Sandbags, 0, 2, -6.8f);
            Loot(m, ContainerKind.Medical, 5, 0.4f, 0.6f); Foe(m, -0.8f, -4.8f);
        });

        // ── 도심지 ──

        // 공원 잔디에 급히 그린 내림 자리: 둘레에 등을 놓고 짐을 안은 채 기다렸다
        static readonly Scene LiftField = new Scene("구조를 기다리던 자리", 17, 14, m =>
        {
            Outline(m, MarkLook.White, -7, -4.6f, 2.2f, 4.6f, 0.3f); Mark(m, MarkLook.White, -4.4f, -2, -4, 2); Mark(m, MarkLook.White, -0.8f, -2, -0.4f, 2); Mark(m, MarkLook.White, -4, -0.2f, -0.8f, 0.2f);
            Put(m, K.StoneLantern, 0, -7.6f, 5.4f, 2.8f, 5.4f, -7.6f, -5.4f, 2.8f, -5.4f);
            Put(m, K.Mannequin, 90, 4, 1.6f, 4.1f, 0, 3.9f, -1.8f); Put(m, K.Bed, 0, 5.8f, 0.4f); Put(m, K.Boxes, 20, 5.6f, 2.8f); Put(m, K.Boxes, 50, 5.6f, -2.6f); Put(m, K.Sandbags, 0, 5.6f, 5, 5.6f, -5.2f); Put(m, K.Sandbags, 90, 7.6f, 0.8f); Put(m, K.Generator, 0, -2.4f, 6);
            Loot(m, ContainerKind.Medical, 7.2f, 3.4f, 0.5f); Foe(m, 1, -3.4f);
        });
        // 사람을 찾는 벽: 칸막이마다 붙은 것을 들여다보는 인형과 놓고 간 꽃, 등불
        static readonly Scene NameWall = new Scene("찾는 사람 벽", 13, 11, m =>
        {
            Put(m, K.Screen, 0, -4.4f, 2.6f, -2.2f, 2.8f, 0, 2.8f, 2.2f, 2.8f, 4.4f, 2.6f); Put(m, K.Planter, 0, -5.4f, 1.4f, -3.3f, 1.8f, 3.3f, 1.8f, 5.4f, 1.4f); Put(m, K.StoneLantern, 0, -1.2f, 1.6f, 1.2f, 1.6f);
            Put(m, K.Mannequin, 180, -2.2f, 0.4f, 0.2f, -0.2f, 2.6f, 0.2f); Put(m, K.Bench, 180, -2.6f, -2.6f); Put(m, K.Wheelchair, 180, 4.4f, -0.8f); Put(m, K.BrokenWall, 0, 0, 4.6f); Put(m, K.Boxes, 10, 2.6f, -3);
            Loot(m, ContainerKind.Junk, -5, -3.4f, 0.5f); Foe(m, 0.4f, -2);
        });
        // 털린 수송차: 순찰차가 앞을 막았고 돈 상자는 모두 비었다
        static readonly Scene RobbedVan = new Scene("털린 수송차", 16, 12, m =>
        {
            Put(m, K.Truck, 84, -2.4f, 1.6f); Put(m, K.Car, 20, 4.6f, 1.8f); Put(m, K.Car, 300, 3.4f, -3.4f); Put(m, K.CashDesk, 30, -7, 3.6f); Put(m, K.Locker, 75, -7, -0.4f); Put(m, K.Boxes, 20, -5, -2.4f); Put(m, K.Boxes, 60, -2.8f, -2.2f);
            Put(m, K.Barrier, 0, -4.8f, -4.8f, -1.8f, -4.8f); Put(m, K.Mannequin, 110, 1.9f, -0.6f); Put(m, K.Sandbags, 0, 1, 4.8f); Put(m, K.Barrier, 90, 7.2f, 0.2f);
            Loot(m, ContainerKind.Weapons, -2, 4.6f, 0.55f); Loot(m, ContainerKind.Junk, 0, -2.4f, 0.45f); Foe(m, -4.6f, -0.9f);
        });
        // 전시장 앞에 내다 놓은 전시품: 싸다 만 석상과 시계, 아직 비어 있는 짐차
        static readonly Scene PackedExhibits = new Scene("내다 놓은 전시품", 16, 11, m =>
        {
            Put(m, K.Truck, 90, 3.6f, 3.4f); Put(m, K.Statue, 200, -5.4f, 2.6f); Put(m, K.PalletStack, 0, -3.2f, 3.4f, -3.2f, 1.6f); Put(m, K.GrandClock, 0, -1.6f, 3.8f); Put(m, K.GrandClock, 20, -1.5f, 2.4f); Put(m, K.Statue, 20, 5.8f, -2.6f);
            Put(m, K.Piano, 190, 2.4f, -2.6f); Put(m, K.Boxes, 0, 0.2f, -3.6f); Put(m, K.Boxes, 30, -2, -3.4f); Put(m, K.Screen, 90, -3.6f, -2.6f); Put(m, K.Mannequin, 270, 0.4f, 0.8f, -6.6f, -3.6f); Put(m, K.Workbench, 0, -5.6f, -0.4f);
            Loot(m, ContainerKind.Junk, 4.2f, -3.8f, 0.6f); Foe(m, 1.6f, -0.6f);
        });

        // ── 눈 덮인 비행장 ──

        // 주기장 끝의 탑승 줄: 계단은 놓였는데 비행기가 없다
        static readonly Scene NoFlight = new Scene("떠난 비행기의 줄", 18, 15, m =>
        {
            Mark(m, MarkLook.Yellow, -7, 2.9f, 6, 3.1f); Put(m, K.BoardingStairs, 180, 5.6f, 4.6f); Put(m, K.Barrier, 0, -5, 4.4f, -1.6f, 4.4f, -5, 1.4f, -1.6f, 1.4f);
            Put(m, K.Mannequin, 270, 3.4f, 3, 1.8f, 2.9f, 0.2f, 3, -1.4f, 2.8f, -3.2f, 3, -5, 2.9f); Put(m, K.Mannequin, 180, 2.4f, -0.6f); Put(m, K.LuggageCart, 80, -5.4f, -1.4f, -1.4f, -1.6f); Put(m, K.Boxes, 20, 1, -2.6f); Put(m, K.Boxes, 50, -3.2f, -3.8f); Put(m, K.Wheelchair, 150, 3.8f, -2.2f);
            Put(m, K.Sandbags, 90, 7.8f, 0); Put(m, K.Sandbags, 0, 5.6f, -5.4f); Put(m, K.SnowPile, 0, -6, -5.4f, 1, -6);
            Loot(m, ContainerKind.Junk, 6, -3.2f, 0.6f); Loot(m, ContainerKind.Medical, -7.6f, 0.6f, 0.45f); Foe(m, 4.8f, 0.4f, -1, -4.2f);
        });
        // 눈에 묻힌 차들: 앞차에 막혀 멈춘 뒤 차 안의 것을 꺼내 불을 피웠다
        static readonly Scene BuriedCars = new Scene("눈에 묻힌 차", 13, 16, m =>
        {
            Put(m, K.Car, 3, -3.2f, 5); Put(m, K.Car, 356, -3.2f, -0.4f); Put(m, K.Car, 4, -3.2f, -5.6f); Put(m, K.SnowPile, 90, -5.5f, 4.4f, -5.5f, -0.8f, -5.5f, -5); Put(m, K.SnowPile, 90, -0.7f, 4.8f, -0.7f, -5.8f); Put(m, K.SnowPile, 0, 4.6f, 6);
            Put(m, K.Campfire, 0, 1.8f, 0); Put(m, K.Sofa, 90, 4.4f, 0.2f); Put(m, K.Boxes, 20, 1.6f, 2.6f); Put(m, K.Bench, 180, 1.8f, -2.2f); Put(m, K.Mannequin, 90, 3.6f, -2.2f); Put(m, K.Snowman, 0, 5, -5.4f);
            Loot(m, ContainerKind.Junk, 4.6f, 3.2f, 0.6f); Loot(m, ContainerKind.Medical, 2.6f, -5.4f, 0.45f); Foe(m, 0, -1);
        });
        // 끊어진 통신선을 잇던 자리: 줄을 따라 놓인 감개와 바람막이, 세워 둔 눈썰매차
        static readonly Scene LineRepair = new Scene("통신선 고치던 자리", 13, 16, m =>
        {
            Put(m, K.LiftPylon, 0, -3.6f, 6, -3.6f, -6); Mark(m, MarkLook.Dark, -3.66f, -5.2f, -3.54f, -1.4f); Mark(m, MarkLook.Dark, -3.66f, 1.2f, -3.54f, 5.2f); Put(m, K.CableReel, 0, -3.6f, 2.8f, -3.4f, -3);
            Put(m, K.Workbench, 90, -5, 0); Put(m, K.Screen, 0, -2.4f, 1.6f); Put(m, K.Mannequin, 90, -2, 0); Put(m, K.Snowmobile, 20, 2.4f, 3.4f); Put(m, K.Snowmobile, 200, 4.6f, 2.6f); Put(m, K.Tent, 70, 3.2f, -2.6f); Put(m, K.PowerBox, 0, 0, 6); Put(m, K.SnowPile, 0, 4, 6.4f, 0.4f, -6.2f); Put(m, K.Boxes, 0, 4.6f, -5.6f);
            Loot(m, ContainerKind.Weapons, 0, 2.6f, 0.55f); Foe(m, 0.4f, -1.4f);
        });
        // 서류를 태우던 자리: 기지에서 들고 나온 책상과 서류장, 불 셋
        static readonly Scene PaperFires = new Scene("서류 태우던 자리", 15, 12, m =>
        {
            Put(m, K.Campfire, 0, -3.6f, 0, 0, 0.8f, 3.6f, 0); Put(m, K.Bookshelf, 8, -5.6f, 3.4f); Put(m, K.Locker, 355, -3.2f, 3.6f); Put(m, K.Locker, 90, 6.2f, 2.8f); Put(m, K.Desk, 0, 0, 3.4f); Put(m, K.Boxes, 20, 2.2f, 3.6f); Put(m, K.Boxes, 50, -1.8f, -1.8f); Put(m, K.Desk, 200, 1.8f, -2.4f);
            Put(m, K.Mannequin, 0, 0, 2.3f); Put(m, K.Sandbags, 0, -4.4f, -4.4f, -1.2f, -4.4f, 3.4f, -4.6f); Put(m, K.ServerRack, 20, -6.2f, -1.4f); Put(m, K.Barrier, 90, 6.4f, -1.6f);
            Loot(m, ContainerKind.Weapons, 4.2f, 4.2f, 0.55f); Foe(m, 4.4f, -2);
        });

        // ── 가라앉은 습지 ──

        // 무너진 나루: 물 속에는 널을 잃은 말뚝과 기운 배만 남았고, 뭍에는 표 파는 움막과 배를 맞이하던 이가 그대로 있다.
        // 물에 선 것만 적어 둔 크기 밖(-z)으로 나간다
        static readonly Scene BrokenFerry = new Scene("무너진 나루", 17, 13, m =>
        {
            Put(m, K.Bollard, 0, -2, -5.4f, 2, -5.4f); Put(m, K.CanopyPost, 0, -1.4f, -11, 1.4f, -11.2f, -1.4f, -13.4f, 1.5f, -15.8f, -1.3f, -18); Put(m, K.Boat, 28, 5, -15); Put(m, K.LogPile, 12, 0.9f, -3.2f); Put(m, K.PalletStack, 25, 4.6f, -3.6f); Put(m, K.Boat, 70, -5, -3.6f); Put(m, K.Shed, 0, -5, 4.4f); Put(m, K.Bench, 0, -1.2f, 2.4f, 2, 2.4f); Put(m, K.TrailSign, 0, -2.9f, 1);
            Put(m, K.Mannequin, 0, 0.6f, -1.2f); Put(m, K.Boxes, 15, 4.4f, 2.6f); Put(m, K.FishRack, 0, 5, 5); Put(m, K.BrokenWall, 90, 7.4f, -0.6f); Put(m, K.StoneLantern, 0, 0.4f, 4.6f);
            Loot(m, ContainerKind.Junk, -2.4f, 4.8f, 0.6f); Foe(m, 3, 0.2f);
        });
        // 모래주머니로 둑을 쌓다 만 자리: 물을 퍼내던 기계와 관, 쌓지 못한 더미
        static readonly Scene HalfDike = new Scene("쌓다 만 둑", 17, 13, m =>
        {
            Put(m, K.Sandbags, 0, -6.6f, -4.4f, -3.9f, -4.4f, -1.2f, -4.4f); Put(m, K.Sandbags, 20, 2.4f, -3.8f); Put(m, K.Sandbags, 0, -5.2f, -3.3f); Put(m, K.PalletStack, 0, 5.4f, -3.6f, 6.8f, -2); Put(m, K.Generator, 0, -4.2f, 0.4f); Put(m, K.Machine, 0, -1.2f, 0.6f); Put(m, K.PipeStack, 90, 4, 1);
            Put(m, K.Mannequin, 0, 0.6f, -2.6f); Put(m, K.Mannequin, 300, 3.8f, -5.4f); Put(m, K.Truck, 96, -2.4f, 4.4f); Put(m, K.Tent, 90, 5.4f, 4.6f); Put(m, K.Bench, 90, -7, 1.6f);
            Loot(m, ContainerKind.Weapons, 2.4f, 4.8f, 0.5f); Foe(m, -2.8f, -1.6f);
        });
        // 물에서 건져 낸 교실: 줄 맞춰 말리는 책상과 널어 둔 것, 멈춘 벽시계
        static readonly Scene DryingClass = new Scene("건져 낸 교실", 13, 16, m =>
        {
            for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) if (i != 1 || k != 0) Put(m, K.SchoolDesk, i * 4 - k * 3, -3.4f + i * 2.2f, -2.8f + k * 2.2f);
            Put(m, K.Screen, 0, -2.2f, 4.2f, 0, 4.2f); Put(m, K.Desk, 0, 2.2f, 3.8f); Put(m, K.GrandClock, 0, 3.9f, 4); Put(m, K.Mannequin, 0, -1, 3.1f); Put(m, K.Mannequin, 180, -3.3f, -4.2f); Put(m, K.ClothesLine, 90, 4.4f, 0); Put(m, K.Bookshelf, 90, -5.6f, 3.4f, -5.6f, 1.2f); Put(m, K.Campfire, 0, 3, -4.6f); Put(m, K.Boxes, 20, -4.6f, -6.4f); Put(m, K.Boat, 84, 0, 6.6f);
            Loot(m, ContainerKind.Junk, 5, -6, 0.6f); Foe(m, 0.4f, -5);
        });
        // 진창에 빠진 구급차: 바퀴 밑에 통나무를 괴고 끌다 그만두었고, 환자는 길가에 내려놓았다
        static readonly Scene StuckAmbulance = new Scene("진창에 빠진 구급차", 13, 16, m =>
        {
            Soil(m, -3.6f, -4.6f, 2.4f, 6.6f); Put(m, K.Ambulance, 352, -0.8f, -1); Put(m, K.LogPile, 0, -0.6f, -5.2f); Put(m, K.FallenTree, 88, -3.4f, -0.6f); Put(m, K.Tractor, 6, -0.4f, 5); Put(m, K.CableReel, 0, 1.8f, 2.6f);
            Put(m, K.Bed, 0, 3.8f, 0.6f, 5.4f, 0.6f); Put(m, K.Screen, 0, 4.6f, 2.4f); Put(m, K.Wheelchair, 30, 3.2f, -2.4f); Put(m, K.Mannequin, 180, 4.6f, -1.2f); Put(m, K.Boxes, 15, 4.6f, -4.4f); Put(m, K.Bench, 90, -5.6f, 3); Put(m, K.StoneLantern, 0, 4, 5.6f);
            Loot(m, ContainerKind.Medical, 5.6f, 4, 0.6f); Foe(m, 1.6f, 0.2f);
        });

        static readonly Spot[] s_All =
        {
            new Spot("factory", RationLine, 25, -134, 0), new Spot("factory", RaisedCar, -88, -308, 0), new Spot("factory", SignalFires, 327, -311, 0), new Spot("factory", SideCrash, -142, 286, 0),
            new Spot("residential", LastCalls, 144, -242, 0), new Spot("residential", HomeBarricade, -332, -58, 0), new Spot("residential", MendingTent, -188, -314, 0), new Spot("residential", LittleGraves, -186, 72, 0),
            new Spot("woods", SkyMark, -184, 58, 0), new Spot("woods", CartHalt, 16, 176, 0), new Spot("woods", OpenGraves, -164, -74, 0), new Spot("woods", SearchParty, -14, -220, 0),
            new Spot("resort", RelayHut, 38, 120, 0), new Spot("resort", TourBus, 318, 136, 0), new Spot("resort", WaterSampling, -118, 26, 0), new Spot("resort", EvacLine, 52, 236, 0),
            new Spot("downtown", LiftField, 22, 2, 0), new Spot("downtown", NameWall, 36, 188, 1), new Spot("downtown", RobbedVan, 162, -292, 0), new Spot("downtown", PackedExhibits, 292, -274, 0),
            new Spot("airfield", NoFlight, 134, -40, 0), new Spot("airfield", BuriedCars, 48, -132, 0), new Spot("airfield", LineRepair, -256, 145, 0), new Spot("airfield", PaperFires, 56, 218, 0),
            new Spot("marsh", BrokenFerry, -86, 184.5f, 0), new Spot("marsh", HalfDike, 118, 0, 0), new Spot("marsh", DryingClass, 156, 268, 0), new Spot("marsh", StuckAmbulance, -214, -184, 0),
        };

        /// <summary>놓은 장소 모두 (검사와 도구가 본다).</summary>
        public static IReadOnlyList<Spot> All => s_All;

        /// <summary>한 지도의 작은 장소를 모두 놓는다. Create() 의 맨 끝, 길잡이 이름을 정하기 앞에서 부른다.</summary>
        internal static void Dress(MapPlan m, string map)
        {
            foreach (var s in s_All)
            {
                if (s.Map != map) continue;
                var t = new MapPlan();
                s.Scene.Build(t);
                t.Labels.Add(new PlanLabel(s.Name, 0, 0));
                Stamp(m, t, s.X, s.Z, s.Turns);
            }
        }
    }
}
