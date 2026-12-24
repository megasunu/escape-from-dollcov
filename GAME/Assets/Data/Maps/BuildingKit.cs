using System;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;
using static Dollcov.Data.PlanKit;

namespace Dollcov.Data
{
    /// <summary>
    /// 큰 지도를 채우는 건물 틀. 방 갈래를 글자로 적으면 벽·문·가구·상자·적 자리까지 한꺼번에 놓는다.
    /// 어느 틀이든 (x, z) 는 건물 한가운데이고, turns 는 정면(남쪽)을 시계 방향으로 90도씩 돌리는 횟수다 (1 = 서쪽, 2 = 북쪽, 3 = 동쪽).
    /// </summary>
    static class BuildingKit
    {
        const float Hall = 3.2f;

        /// <summary>
        /// 가운데 복도 양옆으로 방이 늘어선 건물. 글자 하나가 방 한 칸이다.
        /// L 현관(복도로 트이고 바깥문), B 침실, O 사무실, S 창고, K 부엌, R 식당·휴게실, C 진료실·실험실, M 기계실, P 격리실, T 매장, V 금고방(정예).
        /// 소문자는 앞 칸과 이어진 넓은 방.
        /// </summary>
        /// <param name="south">정면 쪽 방 (서쪽부터)</param>
        /// <param name="north">뒤쪽 방 (서쪽부터, 글자 수가 같아야 한다)</param>
        internal static void Rooms(MapPlan m, string name, PlanLook look, float x, float z, int turns, string south, string north,
            float bay = 6.6f, float depth = 6.4f, float height = 4f, float rich = 1f)
        {
            if (south.Length != north.Length) throw new ArgumentException(name + ": 앞뒤 방 수가 다름");
            var t = new MapPlan();
            float w = south.Length * bay * 0.5f, d = depth + Hall * 0.5f;
            var b = new PlanBuilding(name, look, -w, -d, w, d, height);
            t.Buildings.Add(b);
            b.Outside(FrontDoors(south, w, bay), FrontDoors(north, w, bay), At(0), At(0));
            Row(t, b, south, w, bay, depth, true, rich);
            Row(t, b, north, w, bay, depth, false, rich);
            for (float s = -w + bay * 1.5f; s < w; s += bay * 3f) t.EnemySpots.Add(new PlanPoint(s, 0));
            t.Labels.Add(new PlanLabel(name, 0, 0));
            Stamp(m, t, x, z, turns);
        }

        static PlanDoor[] FrontDoors(string row, float w, float bay)
        {
            var l = new System.Collections.Generic.List<PlanDoor>();
            for (int i = 0; i < row.Length; i++) if (row[i] == 'L') l.Add(new PlanDoor(-w + (i + 0.5f) * bay, 3f));
            return l.ToArray();
        }

        static void Row(MapPlan t, PlanBuilding b, string row, float w, float bay, float depth, bool south, float rich)
        {
            float side = south ? -1f : 1f, wall = side * Hall * 0.5f;
            float z0 = Math.Min(wall, wall + side * depth), z1 = Math.Max(wall, wall + side * depth);
            for (int i = 0; i < row.Length; i++)
            {
                float x0 = -w + i * bay;
                bool joined = char.IsLower(row[i]);
                bool flip = i % 2 == 1;
                char kind = char.ToUpperInvariant(row[i]);
                float U(float u) => x0 + (flip ? bay - u : u);
                float V(float v) => wall + side * v;
                if (i > 0 && !joined) b.InnerZ(x0, z0, z1);
                if (kind != 'L') b.InnerX(wall, x0, x0 + bay, joined ? Array.Empty<PlanDoor>() : At(new PlanDoor(U(1.9f), 2f)));

                void P(PlanProp k, float yaw, float u, float v)
                {
                    if (flip) yaw = -yaw;
                    if (south) yaw = 180f - yaw;
                    t.Items.Add(new PlanItem(k, U(u), V(v), (yaw % 360f + 360f) % 360f));
                }
                void C(ContainerKind k, float u, float v, float chance, float more = 1f) => Crate(t, k, U(u), V(v), 0, chance, rich * more);
                float B = bay, D = depth, mid = depth * 0.5f;
                switch (kind)
                {
                    case 'L':
                        P(PlanProp.Planter, 0, 0.7f, D - 0.7f); P(PlanProp.Planter, 0, B - 0.7f, D - 0.7f);
                        P(PlanProp.Sofa, 90, B - 0.7f, mid);
                        if (joined) P(PlanProp.Table, 0, B * 0.5f, mid);
                        break;
                    case 'B':
                        P(PlanProp.Bed, 0, 2.2f, D - 1.3f); P(PlanProp.Bed, 0, 3.6f, D - 1.3f);
                        P(PlanProp.Wardrobe, 90, B - 0.5f, 1.2f);
                        P(PlanProp.Desk, 90, B - 0.6f, D - 1.05f);
                        P(PlanProp.Rug, 0, B * 0.5f, 2.6f);
                        C(i % 3 == 0 ? ContainerKind.Medical : ContainerKind.Junk, 0.75f, D - 0.8f, 0.45f);
                        break;
                    case 'O':
                        P(PlanProp.Desk, 0, 2.6f, D - 0.65f); P(PlanProp.Desk, 0, 4.4f, D - 0.65f);
                        P(PlanProp.Bookshelf, 90, B - 0.45f, mid);
                        P(PlanProp.Table, 0, 3.4f, mid);
                        C(i % 4 == 0 ? ContainerKind.Weapons : ContainerKind.Junk, 0.75f, D - 0.8f, 0.5f);
                        break;
                    case 'S':
                        P(PlanProp.Shelf, 0, 3.1f, D - 0.6f);
                        P(PlanProp.Shelf, 0, B - 1.6f, 2.2f);
                        P(PlanProp.Boxes, 0, B - 0.95f, D - 0.95f);
                        C(ContainerKind.Weapons, 0.75f, D - 0.8f, 0.6f);
                        C(ContainerKind.Junk, B - 0.8f, mid + 0.3f, 0.6f);
                        break;
                    case 'K':
                        P(PlanProp.Kitchen, 0, 1.95f, D - 0.6f); P(PlanProp.Kitchen, 0, 4.4f, D - 0.6f);
                        P(PlanProp.Fridge, 90, B - 0.6f, 1.2f); P(PlanProp.Fridge, 90, B - 0.6f, 2.1f);
                        P(PlanProp.Table, 0, 3.6f, mid);
                        C(ContainerKind.Junk, 0.75f, mid + 0.4f, 0.6f);
                        break;
                    case 'R':
                        P(PlanProp.Table, 0, 2f, D - 1.5f); P(PlanProp.Table, 0, 4.7f, D - 1.5f); P(PlanProp.Table, 0, 4.7f, 1.7f);
                        if (i % 3 == 1) C(ContainerKind.Junk, 0.75f, mid, 0.5f);
                        break;
                    case 'C':
                        P(PlanProp.OpTable, 0, 3.3f, mid + 0.1f);
                        P(PlanProp.Machine, 0, 1.4f, D - 1f);
                        P(PlanProp.Fridge, 0, B - 0.75f, D - 0.6f);
                        P(PlanProp.Shelf, 90, B - 0.55f, mid - 0.6f);
                        C(ContainerKind.Medical, 4.4f, D - 0.75f, 0.7f, 1.1f);
                        break;
                    case 'M':
                        P(PlanProp.Machine, 0, 1.4f, D - 1f); P(PlanProp.Machine, 0, 4f, D - 1f);
                        P(PlanProp.Tank, 0, B - 1.7f, 2.05f);
                        C(ContainerKind.Weapons, 0.75f, mid, 0.5f);
                        break;
                    case 'P':
                        P(PlanProp.Capsule, 0, 1.2f, D - 0.9f); P(PlanProp.Capsule, 0, 3.1f, D - 0.9f); P(PlanProp.Capsule, 0, 5f, D - 0.9f);
                        P(PlanProp.Desk, 90, B - 0.6f, mid);
                        C(ContainerKind.Medical, 0.75f, mid - 0.2f, 0.7f, 1.2f);
                        break;
                    case 'T':
                        P(PlanProp.Shelf, 0, 3.2f, D - 0.6f); P(PlanProp.Shelf, 0, 4.4f, 2.3f);
                        P(PlanProp.DollRack, 90, B - 0.55f, D - 1.7f);
                        C(i % 2 == 0 ? ContainerKind.Medical : ContainerKind.Weapons, 0.75f, D - 0.8f, 0.6f);
                        break;
                    case 'V':
                        P(PlanProp.Bookshelf, 90, B - 0.45f, mid - 0.4f);
                        P(PlanProp.Desk, 0, 1.3f, D - 0.65f);
                        C(ContainerKind.Safe, 3.4f, D - 0.8f, 1f, 1.5f);
                        C(ContainerKind.Weapons, B - 0.8f, D - 0.8f, 1f, 1.2f);
                        t.EliteSpots.Add(new PlanPoint(U(3f), V(mid)));
                        break;
                    default: throw new ArgumentException("모르는 방 글자 " + row[i]);
                }
                if (!joined && kind != 'V' && i % 2 == 0) t.EnemySpots.Add(new PlanPoint(U(1.9f), V(2f)));
            }
        }

        /// <summary>큰 방 하나짜리 건물의 쓰임새.</summary>
        internal enum Use { Market, Store, Chapel, Museum, Garage, Banquet, Library, Garden, Works }

        /// <summary>
        /// 넓은 방 하나로 된 건물 (w x d, 정면 남쪽). 가운데 십자 통로를 비우고 쓰임새에 맞는 물건을 격자로 놓는다.
        /// vault 면 북동쪽 구석을 금고방으로 막고 정예를 둔다.
        /// </summary>
        internal static void Big(MapPlan m, string name, PlanLook look, Use use, float x, float z, int turns, float w, float d,
            float height = 4.6f, bool vault = false, float rich = 1f)
        {
            var t = new MapPlan();
            float hw = w * 0.5f, hd = d * 0.5f;
            var b = new PlanBuilding(name, look, -hw, -hd, hw, hd, height)
                .Outside(At(new PlanDoor(0, 4f)), At(new PlanDoor(0, 3f)), At(new PlanDoor(0, 2.6f)), At(new PlanDoor(0, 2.6f)));
            t.Buildings.Add(b);
            float vx = hw - 7f, vz = hd - 6f;
            if (vault)
            {
                b.InnerZ(vx, vz, hd).InnerX(vz, vx, hw, vx + 2f);
                Put(t, PlanProp.Bookshelf, 90, hw - 0.5f, vz + 2.4f);
                Put(t, PlanProp.Desk, 0, vx + 1.4f, hd - 0.7f);
                Crate(t, ContainerKind.Safe, vx + 3.6f, hd - 0.85f, 0, 1f, 1.5f * rich);
                Crate(t, ContainerKind.Weapons, hw - 0.9f, hd - 0.85f, 0, 1f, 1.2f * rich);
                t.EliteSpots.Add(new PlanPoint(vx + 3.2f, vz + 2.8f));
            }
            var (sx, sz) = use == Use.Garage ? (4.4f, 7f) : use == Use.Market || use == Use.Library ? (4.4f, 2.9f)
                : use == Use.Chapel ? (4.6f, 2f) : use == Use.Garden ? (2.6f, 2.4f) : use == Use.Store ? (5.4f, 4.6f) : (4.8f, 4.4f);
            int n = 0;
            // 가운데에서 바깥으로 네 귀퉁이에 거울처럼 놓는다 (통로 폭 2.4m 이상)
            for (float ax = 1.9f + sx * 0.5f; ax < hw - 1f - sx * 0.35f; ax += sx)
                for (float az = 1.7f + sz * 0.5f; az < hd - 1.4f - sz * 0.35f; az += sz, n++)
                    for (int q = 0; q < 4; q++)
                    {
                        float px = q % 2 == 0 ? -ax : ax, pz = q < 2 ? -az : az;
                        if (vault && px > vx - 3.4f && pz > vz - 2.8f) continue;
                        Furnish(t, use, px, pz, n + q);
                    }
            Crate(t, ContainerKind.Weapons, -hw + 0.8f, hd - 0.8f, 0, 0.8f, rich);
            Crate(t, ContainerKind.Medical, -hw + 0.8f, -hd + 0.8f, 0, 0.7f, rich);
            Crate(t, ContainerKind.Junk, hw - 0.8f, -hd + 0.8f, 0, 0.8f, rich);
            if (!vault) Crate(t, ContainerKind.Junk, hw - 0.8f, hd - 0.8f, 0, 0.8f, rich);
            foreach (var (ex, ez) in new[] { (0f, 0f), (-hw * 0.6f, 0f), (hw * 0.6f, 0f), (0f, hd * 0.6f) }) t.EnemySpots.Add(new PlanPoint(ex, ez));
            t.Labels.Add(new PlanLabel(name, 0, 0));
            Stamp(m, t, x, z, turns);
        }

        static void Furnish(MapPlan t, Use use, float x, float z, int n)
        {
            switch (use)
            {
                case Use.Market: Put(t, n % 5 == 4 ? PlanProp.DollRack : PlanProp.Shelf, 0, x, z); break;
                case Use.Store:
                    if (n % 4 == 0) Put(t, PlanProp.Machine, 0, x, z);
                    else if (n % 4 == 1) { Put(t, PlanProp.Boxes, 0, x - 0.7f, z); Put(t, PlanProp.Boxes, 0, x + 0.7f, z); }
                    else Put(t, PlanProp.Shelf, 0, x, z);
                    break;
                case Use.Chapel: Put(t, PlanProp.Bench, z > 0 ? 0 : 180, x, z); break;
                case Use.Museum:
                    if (n % 3 == 0) Put(t, PlanProp.Statue, 0, x, z);
                    else if (n % 3 == 1) Put(t, PlanProp.Capsule, 0, x, z);
                    else Put(t, PlanProp.Bench, 0, x, z);
                    break;
                case Use.Garage: Put(t, n % 4 == 3 ? PlanProp.Forklift : PlanProp.Car, 0, x, z); break;
                case Use.Banquet: Put(t, n % 4 == 3 ? PlanProp.Pillar : PlanProp.Table, 0, x, z); break;
                case Use.Library: Put(t, n % 4 == 2 ? PlanProp.Desk : PlanProp.Bookshelf, 0, x, z); break;
                case Use.Garden: Put(t, PlanProp.Planter, 0, x, z); break;
                case Use.Works:
                    if (n % 4 == 0) Put(t, PlanProp.Press, 0, x, z);
                    else if (n % 4 == 1) Put(t, PlanProp.Tank, 0, x, z);
                    else Put(t, PlanProp.Machine, 0, x, z);
                    break;
            }
        }

        // ── 바깥 시설 ──

        /// <summary>주차장: 차 대는 줄 rows 개. (x, z) 는 가운데.</summary>
        internal static void Parking(MapPlan m, Random rng, float x, float z, float w, float d)
        {
            m.Roads.Add(new PlanRoad(x - w * 0.5f, z - d * 0.5f, x + w * 0.5f, z + d * 0.5f));
            for (float pz = z - d * 0.5f + 3.4f; pz < z + d * 0.5f - 3f; pz += 10.5f)
                for (float px = x - w * 0.5f + 2.4f; px < x + w * 0.5f - 2f; px += 3.4f)
                    if (rng.NextDouble() < 0.45) m.Items.Add(new PlanItem(PlanProp.Car, px, pz, rng.Next(-3, 4) + (rng.Next(2) * 180)));
        }

        /// <summary>컨테이너 적치장: 세로로 붙인 줄 사이마다 골목.</summary>
        internal static void Stacks(MapPlan m, Random rng, float x0, float z0, float x1, float z1)
        {
            for (float z = z0 + 4f; z < z1 - 3f; z += 11f)
                for (float x = x0 + 2f; x < x1 - 8f; x += 12.5f)
                {
                    int n = rng.Next(1, 4);
                    for (int i = 0; i < n; i++)
                        m.Items.Add(new PlanItem(rng.Next(3) == 0 ? PlanProp.ContainerStack : PlanProp.Container, x + i * 2.6f, z, 0));
                }
        }

        /// <summary>연료 탱크 단지.</summary>
        internal static void Tanks(MapPlan m, float x, float z, int cols, int rows)
        {
            m.Paved.Add(new PlanRoad(x - 3, z - 3, x + (cols - 1) * 6f + 3, z + (rows - 1) * 6f + 3, false));
            for (int i = 0; i < cols; i++)
                for (int k = 0; k < rows; k++) Put(m, PlanProp.Tank, 0, x + i * 6f, z + k * 6f);
        }
    }
}
