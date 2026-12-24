using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>건물 겉모습 갈래.</summary>
    public enum PlanLook { Hospital, Brick, Metal, Chapel, Factory, Office, CreamHouse, BlueHouse, GreenHouse, Manor, Shop, Cabin, Lab, Glasshouse }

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

        /// <summary>문을 뺀 막힌 구간들.</summary>
        public List<(float from, float to)> Solids()
        {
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
        public PlanLabel(string text, float x, float z) { Text = text; At = new PlanPoint(x, z); }
    }

    /// <summary>
    /// 고정 지도의 설계도. 건물·길·엄폐물·나무·탈출구는 늘 같은 자리이고,
    /// 상자 속 물건과 적, 출발 자리, 보급고 자리만 판마다 달라진다. 좌표는 x 동쪽, z 북쪽 (미터, 가운데가 0).
    /// 엔진을 쓰지 않으므로 길이 막혔는지 규칙 검사로 확인할 수 있다.
    /// </summary>
    public sealed class MapPlan
    {
        /// <summary>나무 자리와 겉모습(색·잡동사니)을 정하는 씨앗. 바꾸면 모습이 달라진다.</summary>
        public int LookSeed = 1;
        public readonly List<PlanRoad> Roads = new List<PlanRoad>();
        /// <summary>철로가 지나는 띠 (긴 쪽을 따라 놓는다. 막지 않는다).</summary>
        public readonly List<PlanRoad> Rails = new List<PlanRoad>();
        /// <summary>콘크리트로 포장한 넓은 땅 (길과 달리 물건을 놓을 수 있다).</summary>
        public readonly List<PlanRoad> Paved = new List<PlanRoad>();
        /// <summary>바다나 저수지. 걸어 들어갈 수 없지만 총알은 넘어간다.</summary>
        public readonly List<PlanRoad> Waters = new List<PlanRoad>();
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
        public PlanPoint EliteSpot;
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

        public bool InWater(float x, float z, float r) => Waters.Exists(w => w.Contains(x, z, r));

        public bool HitsWall(float x, float z, float r)
        {
            const float t = PlanBuilding.WallThickness * 0.5f;
            foreach (var b in Buildings)
                foreach (var w in b.Walls)
                {
                    float across = w.AlongX ? z : x, along = w.AlongX ? x : z;
                    if (Math.Abs(across - w.Line) >= t + r) continue;
                    foreach (var (from, to) in w.Solids())
                        if (along > from - r && along < to + r) return true;
                }
            return false;
        }

        bool HitsItem(float x, float z, float r)
        {
            foreach (var i in Items)
            {
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                if (h <= 0f) continue;
                double a = i.Yaw * Math.PI / 180.0;
                float dx = x - i.X, dz = z - i.Z;
                // 방향만큼 거꾸로 돌려 물건 기준 좌표로 본다
                float lx = (float)(dx * Math.Cos(a) - dz * Math.Sin(a)), lz = (float)(dx * Math.Sin(a) + dz * Math.Cos(a));
                if (Math.Abs(lx) < w * 0.5f + r && Math.Abs(lz) < d * 0.5f + r) return true;
            }
            return false;
        }

        public bool Indoors(float x, float z, float r)
        {
            foreach (var b in Buildings)
                if (x > b.X0 - r && x < b.X1 + r && z > b.Z0 - r && z < b.Z1 + r) return true;
            return false;
        }

        /// <summary>나무 자리. 같은 설계도면 늘 같은 자리가 나온다 (길·건물·탈출구·상자·적 자리는 피한다).</summary>
        public List<PlanPoint> Trees()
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
            foreach (var g in Groves)
            {
                int left = g.Count;
                for (int tries = g.Count * 20; tries > 0 && left > 0; tries--)
                {
                    var p = new PlanPoint(g.X0 + (float)rng.NextDouble() * (g.X1 - g.X0), g.Z0 + (float)rng.NextDouble() * (g.Z1 - g.Z0));
                    if (Indoors(p.X, p.Z, 3f) || Hits(p.X, p.Z, 1.5f)) continue;
                    if (Roads.Exists(r => r.Contains(p.X, p.Z, 1.5f)) || Rails.Exists(r => r.Contains(p.X, p.Z, 1.5f))) continue;
                    if (keep.Exists(k => k.p.To(p) < k.r) || trees.Exists(t => t.To(p) < 3.2f)) continue;
                    trees.Add(p);
                    left--;
                }
            }
            return trees;
        }
    }
}
