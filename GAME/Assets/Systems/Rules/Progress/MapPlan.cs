using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>건물 겉모습 갈래.</summary>
    public enum PlanLook { Hospital, Brick, Metal, Chapel, Factory, Office, CreamHouse, BlueHouse, GreenHouse, Manor, Shop, Cabin, Lab, Glasshouse, Hotel, Villa, Stone, Glass }

    /// <summary>고정 지도에 놓는 물건. 크기는 <see cref="PlanItem.SizeOf"/>.</summary>
    public enum PlanProp
    {
        Bed, Bench, Desk, Counter, Shelf, OpTable, Machine, Tank, Pillar,
        Car, Ambulance, Barrier, Container, Statue, Grave, Sign,
        Conveyor, Press, Kiln, Chimney, Boxcar, Forklift,
        Kitchen, Fridge, Wardrobe, Bookshelf, GardenWall, Hedge, Swing, Slide, Fountain, BusStop,
        Ship, Boat, Bollard, CraneLeg,
        /// <summary>두 층으로 쌓은 화물 컨테이너.</summary>
        ContainerStack,
        /// <summary>크레인의 몸체 (다리는 CraneLeg 로 따로 놓는다. 막지 않는다).</summary>
        Crane,
        Rock, WatchTower, LogPile, FallenTree, Tent, Campfire,
        /// <summary>인형을 가두는 격리 장치.</summary>
        Capsule,
        Locker, Table, Sofa, Screen, Wheelchair, DollRack, Planter, Boxes,
        /// <summary>바닥 깔개 (막지 않는다).</summary>
        Rug,
        // 거리·마당·들판에 놓는 것
        TrafficLight, RoadSign, Dumpster, Vending, PhoneBooth, Bus, Truck, Mailbox, Hydrant, Stall, Sandbags, BarbedWire,
        Billboard, PowerBox, Generator, WaterTower, RadioTower, PalletStack, PipeStack, Excavator, Tractor, HayBale, Shed, ClothesLine, GardenBed,
        Sandbox, Seesaw, JungleGym, Goalpost, Hoop, PicnicTable, Well, Scarecrow, BikeRack, StoneLantern, Flagpole, CableReel,
        /// <summary>나무 울타리와 철망 (걸어서는 못 넘지만 총알은 지나간다).</summary>
        PicketFence, WireFence,
        // 집 안에 놓는 것
        Toilet, Sink, Bathtub, Washer, Piano, Television, SchoolDesk, ServerRack, Billiard, Arcade, CashDesk, Mannequin, SewingTable, Crib, Aquarium, GrandClock, Workbench, BunkBed,
        // 비행장과 눈밭
        Airliner, PlaneWreck, PlaneTail, SmallPlane, Helicopter, BoardingStairs, LuggageCart, ControlTower, RadarDish, SnowPlow, Snowmobile, SnowPile, Snowman,
        // 멀리서도 알아보는 큰 지형지물
        Carousel, FerrisWheel, Lighthouse, Windmill, TennisNet, Locomotive, SlideTower, LiftPylon, Obelisk, CoalBunker,
        /// <summary>바위 언덕과 허물어진 벽: 평평한 땅의 시야를 끊는다.</summary>
        Cliff, BrokenWall, GravelHeap, StoneBlocks,
        // 늪지
        StiltHut, Airboat, DeadTree, FishRack,
        // 동네 시설. 지붕(FuelCanopy·Gazebo)은 막지 않고, 기둥은 CanopyPost 로 따로 놓는다
        FuelCanopy, FuelPump, CanopyPost, Gazebo, MovieScreen, Bleachers, FireTruck,
        /// <summary>오솔길 들머리의 나무 이정표. 앞(+z)이 오솔길 쪽이다.</summary>
        TrailSign,
        // 숲의 이야기가 있는 자리
        /// <summary>바위 언덕에 난 갱도 입구 (굴은 무너져 막혔다). 앞은 -z 쪽이다.</summary>
        MineMouth, MineCart, Beehive,
        /// <summary>하늘을 보고 쓰러진 거대한 인형. 머리는 -x 쪽이다.</summary>
        GiantDoll,
        /// <summary>땅속으로 내려가는 지하철 입구 (철문이 내려져 있다). 앞은 -z 쪽이다.</summary>
        SubwayStairs,
        /// <summary>곡마단의 줄무늬 천막 지붕. 막지 않으며 밑에 들어서면 숨는다. 기둥은 CanopyPost 로 따로 놓는다.</summary>
        BigTop,
        /// <summary>버려진 인형 더미: 머리와 팔다리, 해진 옷이 뒤엉켜 있다.</summary>
        DollPile,
        /// <summary>숲의 신목: 속이 빈 아름드리 고목. 줄기에 금줄이 감기고 가지마다 작은 인형이 매달려 있다.</summary>
        GreatTree,
        /// <summary>떨어진 열기구: 바람 빠진 줄무늬 풍선과 넘어진 바구니.</summary>
        FallenBalloon,
    }

    /// <summary>바닥에 칠하거나 깐 것: 흰 줄, 노란 줄, 붉은 깔개, 타일, 짙은 깔개, 풀색 바닥.</summary>
    public enum MarkLook
    {
        White, Yellow, Carpet, Tile, Dark, Green,
        /// <summary>바짝 깎은 잔디와 모래 웅덩이: 네모 안에 둥글게 그린다.</summary>
        Turf, Sand
    }

    /// <summary>바닥 표시 한 칸. 보기만 하는 것이라 아무것도 막지 않는다.</summary>
    public readonly struct PlanMark
    {
        public readonly MarkLook Look;
        public readonly float X0, Z0, X1, Z1;
        public PlanMark(MarkLook look, float x0, float z0, float x1, float z1) { Look = look; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
    }

    /// <summary>다리 하나. WalkX 면 동서로 건넌다. Stone 이면 돌난간 다리(찻길), Deck 이면 난간 없는 물 위 널마루, 둘 다 아니면 널빤지 다리.</summary>
    public readonly struct PlanBridge
    {
        public readonly float X0, Z0, X1, Z1;
        public readonly bool WalkX, Stone, Deck;
        public PlanBridge(float x0, float z0, float x1, float z1, bool walkX, bool stone, bool deck = false) { Deck = deck; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; WalkX = walkX; Stone = stone; }
    }

    /// <summary>벽에 난 문. At 은 벽이 뻗은 축의 세계 좌표.</summary>
    public readonly struct PlanDoor
    {
        public readonly float At, Width;
        public PlanDoor(float at, float width = 2.3f) { At = at; Width = width; }
        public static implicit operator PlanDoor(float at) => new PlanDoor(at);
    }

    /// <summary>축에 나란한 벽. AlongX 면 z=Line 에서 x 가 From~To, 아니면 x=Line 에서 z 가 From~To.</summary>
    public sealed class PlanWall
    {
        public bool AlongX, Outer;
        public float Line, From, To;
        public PlanDoor[] Doors = Array.Empty<PlanDoor>();

        List<(float from, float to)> m_Solids;
        PlanDoor[] m_SolidDoors;
        float m_SolidFrom, m_SolidTo;

        /// <summary>문을 뺀 막힌 구간들. 벽이나 문이 바뀌지 않았으면 앞서 구한 것을 그대로 준다 (받은 쪽에서 고치지 않는다).</summary>
        public List<(float from, float to)> Solids()
        {
            if (m_Solids != null && m_SolidDoors == Doors && m_SolidFrom == From && m_SolidTo == To) return m_Solids;
            var doors = new List<PlanDoor>(Doors);
            doors.Sort((a, b) => a.At.CompareTo(b.At));
            var l = new List<(float, float)>();
            float at = From;
            foreach (var d in doors)
            {
                l.Add((at, d.At - d.Width * 0.5f));
                at = d.At + d.Width * 0.5f;
            }
            l.Add((at, To));
            m_SolidDoors = Doors; m_SolidFrom = From; m_SolidTo = To;
            m_Solids = l;
            return l;
        }
    }

    public sealed class PlanBuilding
    {
        public const float WallThickness = 0.3f;

        public string Name;
        public PlanLook Look;
        public float X0, Z0, X1, Z1, Height = 3.2f;
        public readonly List<PlanWall> Walls = new List<PlanWall>();

        public PlanBuilding(string name, PlanLook look, float x0, float z0, float x1, float z1, float height)
        {
            Name = name; Look = look; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Height = height;
        }

        /// <summary>바깥벽 넷의 문 자리 (남·북은 x, 서·동은 z 좌표).</summary>
        public PlanBuilding Outside(PlanDoor[] south = null, PlanDoor[] north = null, PlanDoor[] west = null, PlanDoor[] east = null)
        {
            Add(true, true, Z0, X0, X1, south);
            Add(true, true, Z1, X0, X1, north);
            Add(false, true, X0, Z0, Z1, west);
            Add(false, true, X1, Z0, Z1, east);
            return this;
        }

        /// <summary>동서로 뻗은 칸막이.</summary>
        public PlanBuilding InnerX(float z, float x0, float x1, params PlanDoor[] doors) { Add(true, false, z, x0, x1, doors); return this; }
        /// <summary>남북으로 뻗은 칸막이.</summary>
        public PlanBuilding InnerZ(float x, float z0, float z1, params PlanDoor[] doors) { Add(false, false, x, z0, z1, doors); return this; }

        void Add(bool alongX, bool outer, float line, float from, float to, PlanDoor[] doors)
            => Walls.Add(new PlanWall { AlongX = alongX, Outer = outer, Line = line, From = from, To = to, Doors = doors ?? Array.Empty<PlanDoor>() });
    }

    public readonly struct PlanItem
    {
        public readonly PlanProp Kind;
        public readonly float X, Z, Yaw;
        public PlanItem(PlanProp kind, float x, float z, float yaw = 0f) { Kind = kind; X = x; Z = z; Yaw = yaw; }

        /// <summary>물건이 막는 크기: 너비(x)·높이·깊이(z), 방향 0 기준.</summary>
        public static (float w, float h, float d) SizeOf(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.Bed: return (1f, 0.7f, 2.1f);
                case PlanProp.Bench: return (2.4f, 0.85f, 0.6f);
                case PlanProp.Desk: return (1.6f, 0.8f, 0.8f);
                case PlanProp.Counter: return (6f, 1.1f, 0.8f);
                case PlanProp.Shelf: return (2.4f, 1.9f, 0.6f);
                case PlanProp.OpTable: return (1.1f, 0.95f, 2.2f);
                case PlanProp.Machine: return (2f, 1.5f, 1.4f);
                case PlanProp.Tank: return (2.6f, 2.8f, 2.6f);
                case PlanProp.Pillar: return (0.8f, 3.6f, 0.8f);
                case PlanProp.Car: return (1.9f, 1.55f, 4.3f);
                case PlanProp.Ambulance: return (2.2f, 2.5f, 5.2f);
                case PlanProp.Barrier: return (2.4f, 1.05f, 0.55f);
                case PlanProp.Container: return (2.45f, 2.6f, 6f);
                case PlanProp.Statue: return (2f, 3f, 2f);
                case PlanProp.Grave: return (0.9f, 0.9f, 0.3f);
                case PlanProp.Conveyor: return (6f, 1f, 0.9f);
                case PlanProp.Press: return (2.2f, 2.3f, 1.8f);
                case PlanProp.Kiln: return (3.2f, 2.5f, 3.2f);
                case PlanProp.Chimney: return (2.6f, 14f, 2.6f);
                case PlanProp.Boxcar: return (2.9f, 3.6f, 10f);
                case PlanProp.Forklift: return (1.3f, 2.1f, 2.6f);
                case PlanProp.Kitchen: return (2.4f, 0.95f, 0.7f);
                case PlanProp.Fridge: return (0.8f, 1.85f, 0.7f);
                case PlanProp.Wardrobe: return (1.6f, 2f, 0.6f);
                case PlanProp.Bookshelf: return (1.8f, 1.9f, 0.4f);
                case PlanProp.GardenWall: return (4f, 1.4f, 0.3f);
                case PlanProp.Hedge: return (3.8f, 1.2f, 0.9f);
                case PlanProp.Swing: return (3.4f, 2.3f, 1.4f);
                case PlanProp.Slide: return (1f, 2.2f, 4f);
                case PlanProp.Fountain: return (3f, 1.6f, 3f);
                case PlanProp.BusStop: return (3.6f, 2.5f, 1.4f);
                case PlanProp.Ship: return (44f, 9f, 10f);
                case PlanProp.Boat: return (2.4f, 1.2f, 6f);
                case PlanProp.Bollard: return (0.5f, 0.7f, 0.5f);
                case PlanProp.CraneLeg: return (0.8f, 12f, 0.8f);
                case PlanProp.ContainerStack: return (2.45f, 5.2f, 6f);
                case PlanProp.Crane: return (9f, 0f, 6f);
                case PlanProp.Rock: return (3.3f, 1.5f, 3.3f);
                case PlanProp.WatchTower: return (2.8f, 5.6f, 2.8f);
                case PlanProp.LogPile: return (4f, 1.3f, 1.7f);
                case PlanProp.FallenTree: return (6f, 0.9f, 0.9f);
                case PlanProp.Tent: return (2.6f, 1.7f, 3.4f);
                case PlanProp.Campfire: return (1.4f, 0.4f, 1.4f);
                case PlanProp.Capsule: return (1.3f, 2.3f, 1.2f);
                case PlanProp.Locker: return (1.8f, 1.9f, 0.5f);
                case PlanProp.Table: return (1.4f, 0.8f, 1.4f);
                case PlanProp.Sofa: return (2.2f, 0.85f, 0.9f);
                case PlanProp.Screen: return (2f, 1.75f, 0.12f);
                case PlanProp.Wheelchair: return (0.7f, 0.95f, 1f);
                case PlanProp.DollRack: return (2.4f, 1.9f, 0.6f);
                case PlanProp.Planter: return (0.7f, 1.1f, 0.7f);
                case PlanProp.Boxes: return (1.2f, 1.2f, 1.2f);
                case PlanProp.Rug: return (5f, 0f, 3f);
                case PlanProp.PicketFence: return (4f, 1.15f, 0.2f);
                case PlanProp.WireFence: return (4f, 1.65f, 0.2f);
                case PlanProp.TrafficLight: return (0.5f, 4.8f, 0.5f);
                case PlanProp.RoadSign: return (0.3f, 2.6f, 0.3f);
                case PlanProp.Dumpster: return (2.2f, 1.35f, 1.3f);
                case PlanProp.Vending: return (1.1f, 1.95f, 0.85f);
                case PlanProp.PhoneBooth: return (1.1f, 2.4f, 1.1f);
                case PlanProp.Bus: return (2.6f, 3, 9.6f);
                case PlanProp.Truck: return (2.4f, 3, 7.2f);
                case PlanProp.Mailbox: return (0.6f, 1.2f, 0.5f);
                case PlanProp.Hydrant: return (0.4f, 0.8f, 0.4f);
                case PlanProp.Stall: return (3, 2.5f, 1.8f);
                case PlanProp.Sandbags: return (2.6f, 1, 0.8f);
                case PlanProp.BarbedWire: return (3, 0.9f, 0.9f);
                case PlanProp.Billboard: return (5, 5, 0.5f);
                case PlanProp.PowerBox: return (1.6f, 1.8f, 1.1f);
                case PlanProp.Generator: return (2, 1.3f, 1.1f);
                case PlanProp.WaterTower: return (4, 9, 4);
                case PlanProp.RadioTower: return (3, 16, 3);
                case PlanProp.PalletStack: return (1.3f, 0.95f, 1.3f);
                case PlanProp.PipeStack: return (3.2f, 1.35f, 6);
                case PlanProp.Excavator: return (2.8f, 2.9f, 5.4f);
                case PlanProp.Tractor: return (1.9f, 2.2f, 3.6f);
                case PlanProp.HayBale: return (1.6f, 1.4f, 1.4f);
                case PlanProp.Shed: return (2.6f, 2.4f, 2.2f);
                case PlanProp.ClothesLine: return (4, 1.9f, 0.3f);
                case PlanProp.GardenBed: return (3, 0.45f, 1.4f);
                case PlanProp.Sandbox: return (3, 0.35f, 3);
                case PlanProp.Seesaw: return (3.2f, 0.9f, 0.5f);
                case PlanProp.JungleGym: return (2.6f, 2.3f, 2.6f);
                case PlanProp.Goalpost: return (5, 2.2f, 1.5f);
                case PlanProp.Hoop: return (0.4f, 3.6f, 0.4f);
                case PlanProp.PicnicTable: return (2, 0.8f, 1.8f);
                case PlanProp.Well: return (1.8f, 2.3f, 1.8f);
                case PlanProp.Scarecrow: return (0.4f, 2, 0.4f);
                case PlanProp.BikeRack: return (2.2f, 1, 1.8f);
                case PlanProp.StoneLantern: return (0.8f, 1.7f, 0.8f);
                case PlanProp.Flagpole: return (0.4f, 8, 0.4f);
                case PlanProp.CableReel: return (1.4f, 1.4f, 1);
                case PlanProp.Toilet: return (0.6f, 0.9f, 0.8f);
                case PlanProp.Sink: return (1.4f, 1.2f, 0.55f);
                case PlanProp.Bathtub: return (1, 0.65f, 2);
                case PlanProp.Washer: return (0.75f, 0.95f, 0.7f);
                case PlanProp.Piano: return (1.6f, 1.3f, 0.7f);
                case PlanProp.Television: return (1.6f, 1.2f, 0.5f);
                case PlanProp.SchoolDesk: return (0.8f, 0.8f, 1.1f);
                case PlanProp.ServerRack: return (0.9f, 2.1f, 0.9f);
                case PlanProp.Billiard: return (1.6f, 0.9f, 2.9f);
                case PlanProp.Arcade: return (0.8f, 1.8f, 0.85f);
                case PlanProp.CashDesk: return (1.8f, 1.1f, 0.8f);
                case PlanProp.Mannequin: return (0.6f, 1.8f, 0.6f);
                case PlanProp.SewingTable: return (1.4f, 1.1f, 0.75f);
                case PlanProp.Crib: return (1.3f, 1.1f, 0.8f);
                case PlanProp.Aquarium: return (1.6f, 1.5f, 0.55f);
                case PlanProp.GrandClock: return (0.6f, 2.1f, 0.4f);
                case PlanProp.Workbench: return (2.2f, 1.15f, 0.85f);
                case PlanProp.BunkBed: return (1, 1.8f, 2.1f);
                case PlanProp.Airliner: return (5.2f, 3.8f, 25);
                case PlanProp.PlaneWreck: return (4.2f, 3.6f, 11);
                case PlanProp.PlaneTail: return (3.6f, 5.4f, 7);
                case PlanProp.SmallPlane: return (1.6f, 1.9f, 6.6f);
                case PlanProp.Helicopter: return (2.2f, 2.6f, 7.4f);
                case PlanProp.BoardingStairs: return (1.6f, 2.6f, 4);
                case PlanProp.LuggageCart: return (1.5f, 1.3f, 3);
                case PlanProp.ControlTower: return (4.6f, 12, 4.6f);
                case PlanProp.RadarDish: return (3.2f, 7, 3.2f);
                case PlanProp.SnowPlow: return (3, 2.8f, 7.4f);
                case PlanProp.Snowmobile: return (1.1f, 1.2f, 2.6f);
                case PlanProp.SnowPile: return (2.6f, 0.95f, 1.8f);
                case PlanProp.Carousel: return (7.6f, 5.4f, 7.6f);
                case PlanProp.FerrisWheel: return (13, 15, 4);
                case PlanProp.Lighthouse: return (5, 15, 5);
                case PlanProp.Windmill: return (5, 10, 5);
                case PlanProp.TennisNet: return (11, 1, 0.3f);
                case PlanProp.Locomotive: return (2.9f, 4, 10);
                case PlanProp.SlideTower: return (4.4f, 6, 8.4f);
                case PlanProp.LiftPylon: return (1.4f, 8, 1.4f);
                case PlanProp.Obelisk: return (3, 9, 3);
                case PlanProp.CoalBunker: return (5, 6.6f, 7);
                case PlanProp.Cliff: return (8.4f, 4.4f, 5.4f);
                case PlanProp.FuelCanopy: return (11f, 0f, 7f);
                case PlanProp.Gazebo: return (7.4f, 0f, 7.4f);
                case PlanProp.CanopyPost: return (0.44f, 3.5f, 0.44f);
                case PlanProp.FuelPump: return (1.3f, 1.65f, 0.7f);
                case PlanProp.MovieScreen: return (16f, 9f, 1.4f);
                case PlanProp.Bleachers: return (8f, 1.5f, 2.8f);
                case PlanProp.FireTruck: return (2.6f, 2.9f, 7.8f);
                case PlanProp.TrailSign: return (0.4f, 2.2f, 0.4f);
                case PlanProp.MineMouth: return (9f, 4.6f, 6f);
                case PlanProp.DollPile: return (3.8f, 1.5f, 3.2f);
                case PlanProp.BigTop: return (18f, 0f, 18f);
                case PlanProp.SubwayStairs: return (3.4f, 1.15f, 6.4f);
                case PlanProp.MineCart: return (1.4f, 1.25f, 2.1f);
                case PlanProp.Beehive: return (0.75f, 1.2f, 0.75f);
                case PlanProp.FallenBalloon: return (11f, 2.2f, 6.4f);
                case PlanProp.GreatTree: return (4.4f, 11f, 4.4f);
                case PlanProp.GiantDoll: return (13f, 3.4f, 5f);
                case PlanProp.StiltHut: return (5.2f, 4f, 4.6f);
                case PlanProp.Airboat: return (2.3f, 2f, 4.6f);
                case PlanProp.DeadTree: return (0.8f, 5f, 0.8f);
                case PlanProp.FishRack: return (3.6f, 1.9f, 1.2f);
                case PlanProp.GravelHeap: return (6.4f, 2.5f, 5.6f);
                case PlanProp.StoneBlocks: return (3.4f, 2f, 2.2f);
                case PlanProp.BrokenWall: return (5, 2.4f, 0.5f);
                case PlanProp.Snowman: return (0.9f, 1.6f, 0.9f);
                default: return (1.8f, 3f, 0.3f);
            }
        }
    }

    public readonly struct PlanCrate
    {
        public readonly Loot.ContainerKind Kind;
        public readonly float X, Z, Yaw, Chance, Richness;
        public PlanCrate(Loot.ContainerKind kind, float x, float z, float yaw = 0f, float chance = 0.85f, float richness = 1f)
        { Kind = kind; X = x; Z = z; Yaw = yaw; Chance = chance; Richness = richness; }
    }

    public readonly struct PlanPoint
    {
        public readonly float X, Z;
        public PlanPoint(float x, float z) { X = x; Z = z; }
        public float To(PlanPoint o) => (float)Math.Sqrt((X - o.X) * (X - o.X) + (Z - o.Z) * (Z - o.Z));
    }

    public sealed class PlanExit
    {
        public string Id, Name;
        public PlanPoint At;
        /// <summary>통행료를 내야 한다 (금액은 위험도가 정한다).</summary>
        public bool Toll;
        public bool NoBackpack;
        public bool Conditional => Toll || NoBackpack;
    }

    /// <summary>출발 자리와, 그 자리에서 출발했을 때 열리는 탈출구.</summary>
    public sealed class PlanSpawn
    {
        public PlanPoint At;
        public string[] OpenExits;
    }

    /// <summary>바닥에 깐 길·주차장.</summary>
    public readonly struct PlanRoad
    {
        public readonly float X0, Z0, X1, Z1;
        /// <summary>참이면 아스팔트, 거짓이면 콘크리트.</summary>
        public readonly bool Asphalt;
        /// <summary>흙길 (Asphalt 보다 먼저 본다).</summary>
        public readonly bool Dirt;
        public PlanRoad(float x0, float z0, float x1, float z1, bool asphalt = true, bool dirt = false) { Dirt = dirt; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Asphalt = asphalt; }
        public bool Contains(float x, float z, float r) => x > X0 - r && x < X1 + r && z > Z0 - r && z < Z1 + r;
    }

    public readonly struct PlanGrove
    {
        public readonly float X0, Z0, X1, Z1;
        public readonly int Count;
        public PlanGrove(float x0, float z0, float x1, float z1, int count) { X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; Count = count; }
    }

    public readonly struct PlanLabel
    {
        public readonly string Text;
        public readonly PlanPoint At;
        /// <summary>참이면 구역 이름: 지도를 확대하지 않아도 보인다.</summary>
        public readonly bool Major;
        public PlanLabel(string text, float x, float z, bool major = false) { Text = text; At = new PlanPoint(x, z); Major = major; }
    }

    /// <summary>한 지도 안에서 겉모습이 다른 구역.</summary>
    public readonly struct PlanZone
    {
        public readonly MapLayout Layout;
        public readonly float X0, Z0, X1, Z1;
        public PlanZone(MapLayout layout, float x0, float z0, float x1, float z1) { Layout = layout; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
        public bool Contains(float x, float z) => x >= X0 && x < X1 && z >= Z0 && z < Z1;
    }

    /// <summary>
    /// 고정 지도의 설계도. 건물·길·엄폐물·나무·탈출구는 늘 같은 자리이고,
    /// 상자 속 물건과 적, 출발 자리, 보급고 자리만 판마다 달라진다. 좌표는 x 동쪽, z 북쪽 (미터, 가운데가 0).
    /// 엔진을 쓰지 않으므로 길이 막혔는지 규칙 검사로 확인할 수 있다.
    /// </summary>
    public sealed partial class MapPlan
    {
        /// <summary>나무 자리와 겉모습(색·잡동사니)을 정하는 씨앗. 바꾸면 모습이 달라진다.</summary>
        public int LookSeed = 1;
        /// <summary>지도 가운데에서 담장까지의 거리 (m). 큰 지도는 <see cref="LargeHalf"/>, 구역 조각은 75.</summary>
        public float Half = 75f;
        /// <summary>
        /// 출격 지도의 기본 크기: 한 변 700m. 장애물 없이 달려서(초속 5.9m) 끝에서 끝까지 약 2분 걸린다.
        /// </summary>
        public const float LargeHalf = 350f;
        /// <summary>겉모습·소품·소리가 다른 구역 (먼저 적은 것이 이긴다). 어느 구역도 아니면 지도의 Layout 을 따른다.</summary>
        public readonly List<PlanZone> Zones = new List<PlanZone>();
        public readonly List<PlanRoad> Roads = new List<PlanRoad>();
        /// <summary>나무가 나지 않는 풀밭·운동장.</summary>
        public readonly List<PlanRoad> NoTrees = new List<PlanRoad>();
        /// <summary>철로가 지나는 띠 (긴 쪽을 따라 놓는다. 막지 않는다).</summary>
        public readonly List<PlanRoad> Rails = new List<PlanRoad>();
        /// <summary>콘크리트로 포장한 넓은 땅 (길과 달리 물건을 놓을 수 있다).</summary>
        public readonly List<PlanRoad> Paved = new List<PlanRoad>();
        /// <summary>경기장·착륙장처럼 뿌리는 물건과 작은 장소를 들이지 않는 자리.</summary>
        public readonly List<PlanRoad> Keep = new List<PlanRoad>();
        /// <summary>바닥에 칠한 줄과 깔개.</summary>
        public readonly List<PlanMark> Marks = new List<PlanMark>();
        /// <summary>꽁꽁 언 호수. 걸어 다닐 수 있고 엄폐물이 없다.</summary>
        public readonly List<PlanRoad> Ice = new List<PlanRoad>();
        /// <summary>바다나 저수지. 걸어 들어갈 수 없지만 총알은 넘어간다.</summary>
        public readonly List<PlanRoad> Waters = new List<PlanRoad>();
        /// <summary>사람이 밟아 난 오솔길. 한 줄기는 <see cref="PathStep"/> 간격의 점들이다. 보기만 하며, 나무와 소품이 비켜 선다.</summary>
        public readonly List<List<PlanPoint>> Paths = new List<List<PlanPoint>>();
        /// <summary>오솔길 점 사이의 거리와 오솔길 너비의 절반 (m).</summary>
        public const float PathStep = 1.2f, PathHalf = 0.7f;
        /// <summary>강을 건너는 다리. 물이 끊긴 자리에 놓으며, 난간은 양옆 물이 이미 막고 있어 보기만 한다.</summary>
        public readonly List<PlanBridge> Bridges = new List<PlanBridge>();
        /// <summary>참이면 물이 남쪽 바다다: 남쪽 담장을 틔우고 수평선까지 물을 깐다.</summary>
        public bool OpenSea;
        /// <summary>전봇대 줄의 시작과 끝.</summary>
        public readonly List<(PlanPoint from, PlanPoint to)> PoleLines = new List<(PlanPoint, PlanPoint)>();
        /// <summary>밤에만 켜지는 실내 전등.</summary>
        public readonly List<PlanPoint> NightLamps = new List<PlanPoint>();
        public readonly List<PlanBuilding> Buildings = new List<PlanBuilding>();
        public readonly List<PlanItem> Items = new List<PlanItem>();
        public readonly List<PlanGrove> Groves = new List<PlanGrove>();
        public readonly List<PlanCrate> Crates = new List<PlanCrate>();
        public readonly List<PlanPoint> Lamps = new List<PlanPoint>();
        public readonly List<PlanPoint> EnemySpots = new List<PlanPoint>();
        /// <summary>금고를 지키는 정예 인형 자리들. 정예 수(<see cref="MapDefinition.Elites"/>)만큼 앞에서부터 쓴다.</summary>
        public readonly List<PlanPoint> EliteSpots = new List<PlanPoint>();
        /// <summary>잠긴 보급고가 놓일 수 있는 자리 (판마다 하나).</summary>
        public readonly List<PlanPoint> CacheSpots = new List<PlanPoint>();
        /// <summary>쓰러진 동료 인형 자리.</summary>
        public readonly List<PlanPoint> RescueSpots = new List<PlanPoint>();
        public readonly List<PlanExit> Exits = new List<PlanExit>();
        public readonly List<PlanSpawn> Spawns = new List<PlanSpawn>();
        /// <summary>지도 화면에 적는 장소 이름.</summary>
        public readonly List<PlanLabel> Labels = new List<PlanLabel>();

        public PlanExit Exit(string id) => Exits.Find(e => e.Id == id);

        /// <summary>(x, z) 가운데 반지름 r 인 자리가 벽이나 물건, 바다에 닿는지 (나무는 빼고).</summary>
        public bool Hits(float x, float z, float r) => HitsWall(x, z, r) || HitsItem(x, z, r) || InWater(x, z, r);

        public bool InWater(float x, float z, float r)
        {
            if (Waters.Count == 0) return false;
            var waters = r > CellPad ? Waters : CellAt(x, z)?.Waters;
            if (waters == null) return false;
            foreach (var w in waters) if (w.Contains(x, z, r)) return true;
            return false;
        }

        /// <summary>(x, z) 가 속한 구역의 겉모습. 구역이 없으면 def.</summary>
        public MapLayout LayoutAt(float x, float z, MapLayout def)
        {
            foreach (var q in Zones) if (q.Contains(x, z)) return q.Layout;
            return def;
        }

        // ── 칸별 찾아보기: 큰 지도에서 자리마다 모든 벽과 물건을 훑지 않도록 16m 칸에 나눠 담는다 ──

        const float CellSize = 16f;
        /// <summary>칸에 담을 때 두는 여유. 이보다 큰 반지름으로 물으면 전부 훑는다.</summary>
        const float CellPad = 4f;

        /// <summary>막는 물건 하나의 판정 값: 자리와 반쪽 크기, 방향. 물을 때마다 크기와 각도를 다시 구하지 않게 미리 담는다.</summary>
        readonly struct Solid
        {
            readonly float m_X, m_Z, m_W, m_D;
            readonly double m_Cos, m_Sin;

            public Solid(PlanItem i, float w, float d)
            {
                m_X = i.X; m_Z = i.Z; m_W = w * 0.5f; m_D = d * 0.5f;
                double a = i.Yaw * Math.PI / 180.0;
                m_Cos = Math.Cos(a); m_Sin = Math.Sin(a);
            }

            /// <summary>네모에 반지름 r 을 더한 둘레에 닿을 수 있는지와, 같은 물건을 두 번 줍지 않게 견주는 값 (<see cref="Nearby"/>).</summary>
            public bool Within(float x0, float z0, float x1, float z1, float r)
            {
                float far = m_W + m_D + r * 1.5f + 0.02f;
                return m_X > x0 - far && m_X < x1 + far && m_Z > z0 - far && m_Z < z1 + far;
            }
            public (float, float, float, float, double) Same => (m_X, m_Z, m_W, m_D, m_Cos + m_Sin * 3.0);

            public bool Hits(float x, float z, float r)
            {
                float dx = x - m_X, dz = z - m_Z;
                // 어느 방향으로 돌려도 닿지 않을 만큼 먼 물건은 바로 넘긴다
                float far = m_W + m_D + r * 1.5f + 0.01f;
                if (dx > far || dx < -far || dz > far || dz < -far) return false;
                // 방향만큼 거꾸로 돌려 물건 기준 좌표로 본다
                float lx = (float)(dx * m_Cos - dz * m_Sin), lz = (float)(dx * m_Sin + dz * m_Cos);
                return Math.Abs(lx) < m_W + r && Math.Abs(lz) < m_D + r;
            }
        }

        sealed class Cell
        {
            public readonly List<Solid> Items = new List<Solid>();
            public readonly List<PlanBuilding> Buildings = new List<PlanBuilding>();
            public readonly List<PlanRoad> Waters = new List<PlanRoad>();
        }

        Dictionary<long, Cell> m_Cells;
        int m_CellItems = -1, m_CellBuildings = -1, m_CellWaters = -1;

        static int CellOf(float v) => (int)Math.Floor(v / CellSize);
        static long KeyOf(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

        /// <summary>물건이나 건물, 물이 늘었으면 늘어난 것만 칸에 담는다 (설계도는 더하기만 한다).</summary>
        Cell CellAt(float x, float z)
        {
            if (m_Cells == null || m_CellItems > Items.Count || m_CellBuildings > Buildings.Count || m_CellWaters > Waters.Count)
            {
                m_Cells = new Dictionary<long, Cell>();
                m_CellItems = m_CellBuildings = m_CellWaters = 0;
            }
            for (; m_CellItems < Items.Count; m_CellItems++)
            {
                var i = Items[m_CellItems];
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                if (h <= 0f) continue;
                float reach = (float)Math.Sqrt(w * w + d * d) * 0.5f;
                var solid = new Solid(i, w, d);
                Fill(i.X - reach, i.Z - reach, i.X + reach, i.Z + reach, c => c.Items.Add(solid));
            }
            for (; m_CellBuildings < Buildings.Count; m_CellBuildings++)
            {
                var b = Buildings[m_CellBuildings];
                Fill(b.X0, b.Z0, b.X1, b.Z1, c => c.Buildings.Add(b));
            }
            for (; m_CellWaters < Waters.Count; m_CellWaters++)
            {
                var w = Waters[m_CellWaters];
                Fill(w.X0, w.Z0, w.X1, w.Z1, c => c.Waters.Add(w));
            }
            return m_Cells.TryGetValue(KeyOf(CellOf(x), CellOf(z)), out var cell) ? cell : null;
        }

        void Fill(float x0, float z0, float x1, float z1, Action<Cell> add)
        {
            for (int cx = CellOf(x0 - CellPad); cx <= CellOf(x1 + CellPad); cx++)
                for (int cz = CellOf(z0 - CellPad); cz <= CellOf(z1 + CellPad); cz++)
                {
                    if (!m_Cells.TryGetValue(KeyOf(cx, cz), out var c)) m_Cells[KeyOf(cx, cz)] = c = new Cell();
                    add(c);
                }
        }

        /// <summary>
        /// 네모 목록을 칸에 나눠 담아, 한 자리를 덮는 네모가 있는지 가까운 것만 보고 답한다. 답은 목록을 모두 훑은 것과 같다.
        /// </summary>
        sealed class RectCells
        {
            readonly Dictionary<long, List<PlanRoad>> m_At = new Dictionary<long, List<PlanRoad>>();
            int m_Seen;

            public bool Any(List<PlanRoad> all, float x, float z, float r)
            {
                if (all.Count == 0) return false;
                if (r > CellPad)
                {
                    foreach (var q in all) if (q.Contains(x, z, r)) return true;
                    return false;
                }
                if (m_Seen > all.Count) { m_At.Clear(); m_Seen = 0; }
                for (; m_Seen < all.Count; m_Seen++)
                {
                    var q = all[m_Seen];
                    for (int cx = CellOf(q.X0 - CellPad); cx <= CellOf(q.X1 + CellPad); cx++)
                        for (int cz = CellOf(q.Z0 - CellPad); cz <= CellOf(q.Z1 + CellPad); cz++)
                        {
                            if (!m_At.TryGetValue(KeyOf(cx, cz), out var l)) m_At[KeyOf(cx, cz)] = l = new List<PlanRoad>();
                            l.Add(q);
                        }
                }
                if (!m_At.TryGetValue(KeyOf(CellOf(x), CellOf(z)), out var near)) return false;
                foreach (var q in near) if (q.Contains(x, z, r)) return true;
                return false;
            }
        }

        RectCells m_RoadCells = new RectCells(), m_RailCells = new RectCells(), m_PavedCells = new RectCells(), m_IceCells = new RectCells(), m_KeepCells = new RectCells();

        /// <summary>(x, z) 가운데 반지름 r 인 자리가 길·철로·포장·얼음·비워 둔 자리에 닿는지. 네모를 더하기만 하는 목록이라 늘어난 것만 새로 담는다.</summary>
        public bool OnRoad(float x, float z, float r) => m_RoadCells.Any(Roads, x, z, r);
        public bool OnRail(float x, float z, float r) => m_RailCells.Any(Rails, x, z, r);
        public bool OnPaved(float x, float z, float r) => m_PavedCells.Any(Paved, x, z, r);
        public bool OnIce(float x, float z, float r) => m_IceCells.Any(Ice, x, z, r);
        public bool OnKeep(float x, float z, float r) => m_KeepCells.Any(Keep, x, z, r);

        Dictionary<long, List<PlanPoint>> m_PathCells;
        int m_PathsSeen;

        /// <summary>(x, z) 가운데 반지름 r 인 자리가 오솔길에 닿는지. r 은 칸 크기보다 작아야 한다.</summary>
        public bool OnPath(float x, float z, float r)
        {
            if (Paths.Count == 0) return false;
            if (m_PathCells == null || m_PathsSeen > Paths.Count) { m_PathCells = new Dictionary<long, List<PlanPoint>>(); m_PathsSeen = 0; }
            for (; m_PathsSeen < Paths.Count; m_PathsSeen++)
                foreach (var p in Paths[m_PathsSeen])
                {
                    long key = KeyOf(CellOf(p.X), CellOf(p.Z));
                    if (!m_PathCells.TryGetValue(key, out var l)) m_PathCells[key] = l = new List<PlanPoint>();
                    l.Add(p);
                }
            float reach = r + PathHalf;
            var at = new PlanPoint(x, z);
            for (int cx = CellOf(x - reach); cx <= CellOf(x + reach); cx++)
                for (int cz = CellOf(z - reach); cz <= CellOf(z + reach); cz++)
                    if (m_PathCells.TryGetValue(KeyOf(cx, cz), out var l))
                        foreach (var p in l) if (p.To(at) < reach) return true;
            return false;
        }

        public bool HitsWall(float x, float z, float r)
        {
            var cell = CellAt(x, z);
            var buildings = r > CellPad ? Buildings : cell?.Buildings;
            if (buildings == null) return false;
            const float t = PlanBuilding.WallThickness * 0.5f;
            foreach (var b in buildings)
            {
                // 건물 밖으로 충분히 떨어진 자리는 벽마다 재지 않는다
                if (x < b.X0 - r - 0.5f || x > b.X1 + r + 0.5f || z < b.Z0 - r - 0.5f || z > b.Z1 + r + 0.5f) continue;
                foreach (var w in b.Walls)
                {
                    float across = w.AlongX ? z : x, along = w.AlongX ? x : z;
                    if (Math.Abs(across - w.Line) >= t + r) continue;
                    foreach (var (from, to) in w.Solids())
                        if (along > from - r && along < to + r) return true;
                }
            }
            return false;
        }

        public bool HitsItem(float x, float z, float r)
        {
            if (r > CellPad)
            {
                foreach (var i in Items)
                {
                    var (w, h, d) = PlanItem.SizeOf(i.Kind);
                    if (h > 0f && new Solid(i, w, d).Hits(x, z, r)) return true;
                }
                return false;
            }
            var cell = CellAt(x, z);
            if (cell == null) return false;
            foreach (var i in cell.Items) if (i.Hits(x, z, r)) return true;
            return false;
        }

        public bool Indoors(float x, float z, float r)
        {
            var cell = CellAt(x, z);
            var buildings = r > CellPad ? Buildings : cell?.Buildings;
            if (buildings == null) return false;
            foreach (var b in buildings)
                if (x > b.X0 - r && x < b.X1 + r && z > b.Z0 - r && z < b.Z1 + r) return true;
            return false;
        }

        /// <summary>나무 자리. 같은 설계도면 늘 같은 자리가 나온다 (길·건물·탈출구·상자·적 자리는 피한다).</summary>
        public List<PlanPoint> Trees() => m_Trees ?? GrowTrees();

        List<PlanPoint> GrowTrees()
        {
            var rng = new Random(LookSeed);
            var keep = new List<(PlanPoint p, float r)>();
            foreach (var e in Exits) keep.Add((e.At, 6f));
            foreach (var s in Spawns) keep.Add((s.At, 4f));
            foreach (var p in EnemySpots) keep.Add((p, 2f));
            foreach (var p in CacheSpots) keep.Add((p, 2.5f));
            foreach (var p in RescueSpots) keep.Add((p, 2.5f));
            foreach (var c in Crates) keep.Add((new PlanPoint(c.X, c.Z), 2f));
            foreach (var l in Lamps) keep.Add((l, 2.5f));
            var trees = new List<PlanPoint>();
            // 가까운 나무와 비워 둘 자리만 보도록 8m 칸에 나눠 담는다
            const float T = 8f;
            var near = new Dictionary<long, List<(PlanPoint p, float r)>>();
            void Mark(PlanPoint p, float rad)
            {
                for (int cx = (int)Math.Floor((p.X - rad) / T); cx <= (int)Math.Floor((p.X + rad) / T); cx++)
                    for (int cz = (int)Math.Floor((p.Z - rad) / T); cz <= (int)Math.Floor((p.Z + rad) / T); cz++)
                    {
                        if (!near.TryGetValue(KeyOf(cx, cz), out var l)) near[KeyOf(cx, cz)] = l = new List<(PlanPoint, float)>();
                        l.Add((p, rad));
                    }
            }
            foreach (var k in keep) Mark(k.p, k.r);
            foreach (var g in Groves)
            {
                int left = g.Count;
                for (int tries = g.Count * 20; tries > 0 && left > 0; tries--)
                {
                    var p = new PlanPoint(g.X0 + (float)rng.NextDouble() * (g.X1 - g.X0), g.Z0 + (float)rng.NextDouble() * (g.Z1 - g.Z0));
                    if (Indoors(p.X, p.Z, 3f) || Hits(p.X, p.Z, 1.5f)) continue;
                    if (Roads.Exists(r => r.Contains(p.X, p.Z, 1.5f)) || Rails.Exists(r => r.Contains(p.X, p.Z, 1.5f))) continue;
                    if (NoTrees.Exists(r => r.Contains(p.X, p.Z, 0f)) || Keep.Exists(r => r.Contains(p.X, p.Z, 0.5f)) || Ice.Exists(r => r.Contains(p.X, p.Z, 1f))) continue;
                    if (OnPath(p.X, p.Z, 0.7f)) continue;
                    if (near.TryGetValue(KeyOf((int)Math.Floor(p.X / T), (int)Math.Floor(p.Z / T)), out var close) && close.Exists(k => k.p.To(p) < k.r)) continue;
                    trees.Add(p);
                    Mark(p, 3.2f);
                    left--;
                }
            }
            return trees;
        }
    }
}
