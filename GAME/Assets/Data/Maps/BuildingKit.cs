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
        /// L 현관(복도로 트이고 바깥문), B 침실, O 사무실, S 창고, K 부엌, R 식당·휴게실, C 진료실·실험실, M 기계실, P 격리실, T 매장, V 금고방(정예),
        /// W 화장실·욕실, G 놀이방, A 교실, H 작업방, D 재봉방.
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
            int seed = (int)Math.Abs(x * 3f + z * 5f);
            foreach (char c in name) seed += c;
            var b = new PlanBuilding(name, look, -w, -d, w, d, height);
            t.Buildings.Add(b);
            b.Outside(FrontDoors(south, w, bay), FrontDoors(north, w, bay), At(0), At(0));
            var nth = new System.Collections.Generic.Dictionary<char, int>();
            Row(t, b, south, w, bay, depth, true, rich, seed, nth);
            Row(t, b, north, w, bay, depth, false, rich, seed, nth);
            // 복도 깔개
            if (look == PlanLook.Hotel || look == PlanLook.Villa || look == PlanLook.Stone) { Mark(t, MarkLook.Carpet, -w + 0.5f, -0.62f, w - 0.5f, 0.62f); foreach (float s in new[] { -0.6f, 0.52f }) Mark(t, MarkLook.Yellow, -w + 0.6f, s, w - 0.6f, s + 0.08f); }
            else if (look == PlanLook.Hospital || look == PlanLook.Lab) Mark(t, MarkLook.Green, -w + 0.4f, -0.14f, w - 0.4f, 0.14f);
            else if (look == PlanLook.Office || look == PlanLook.Glass) Mark(t, MarkLook.Dark, -w + 0.5f, -0.6f, w - 0.5f, 0.6f);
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

        /// <summary>방 갈래마다 가구 배치가 몇 가지인지.</summary>
        static int Looks(char kind)
        {
            switch (kind)
            {
                case 'O': return 8;
                case 'B': case 'S': return 7;
                case 'C': return 6;
                case 'R': return 5;
                case 'T': return 4;
                default: return 3;
            }
        }

        static void Row(MapPlan t, PlanBuilding b, string row, float w, float bay, float depth, bool south, float rich, int seed,
            System.Collections.Generic.Dictionary<char, int> nth)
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
                // 같은 글자라도 배치가 다르다: 한 건물 안에서는 모든 갈래를 다 쓴 뒤에야 되풀이된다 (늘 같은 자리는 늘 같은 모습)
                int look = 0;
                // 두 칸을 튼 넓은 방은 서로의 가구가 길을 막지 않도록 기본 배치만 쓴다
                if (!joined && !(i + 1 < row.Length && char.IsLower(row[i + 1])))
                {
                    nth.TryGetValue(kind, out int n);
                    nth[kind] = n + 1;
                    look = (seed + n) % Looks(kind);
                }
                // 욕실은 온 바닥, 부엌은 조리대 앞에 타일을 깐다
                if (kind == 'W' || kind == 'K')
                {
                    float va = V(kind == 'W' ? 0.2f : D - 2.4f), vb = V(D - 0.2f);
                    Mark(t, MarkLook.Tile, x0 + 0.2f, Math.Min(va, vb), x0 + bay - 0.2f, Math.Max(va, vb));
                }
                // 두 칸을 튼 방의 한가운데: 깔개를 깐다. 상자가 그 곁에 있어 막는 물건은 두지 않는다
                if (joined && (kind == 'R' || kind == 'L'))
                {
                    float cz = V(mid);
                    Mark(t, MarkLook.Carpet, x0 - 2.1f, cz - 1.9f, x0 + 2.1f, cz + 1.9f); Outline(t, MarkLook.Yellow, x0 - 2.1f, cz - 1.9f, x0 + 2.1f, cz + 1.9f, 0.1f);
                }
                switch (kind)
                {
                    case 'L':
                        P(PlanProp.Planter, 0, 0.7f, D - 0.7f);
                        if (look == 0) { P(PlanProp.Planter, 0, B - 0.7f, D - 0.7f); P(PlanProp.Sofa, 90, B - 0.7f, mid); }
                        else if (look == 1) { P(PlanProp.CashDesk, 90, B - 0.8f, mid - 0.4f); P(PlanProp.GrandClock, 90, B - 0.45f, D - 1f); }
                        else { P(PlanProp.Bench, 90, B - 0.6f, mid + 0.6f); P(PlanProp.Vending, 90, B - 0.7f, 1.2f); }
                        if (joined) P(PlanProp.Table, 0, B * 0.5f, mid);
                        break;
                    case 'B':
                        if (look == 0)
                        {
                            P(PlanProp.Bed, 0, 2.2f, D - 1.3f); P(PlanProp.Bed, 0, 3.6f, D - 1.3f);
                            P(PlanProp.Wardrobe, 90, B - 0.5f, 1.2f);
                            P(PlanProp.Desk, 90, B - 0.6f, D - 1.05f);
                            P(PlanProp.Rug, 0, B * 0.5f, 2.6f);
                        }
                        else if (look == 1)
                        {
                            // 큰 침대 하나와 화장대, 요람
                            P(PlanProp.Bed, 90, B - 1.3f, mid + 0.4f); P(PlanProp.Bed, 90, B - 1.3f, mid - 0.62f);
                            P(PlanProp.Wardrobe, 0, 2.3f, D - 0.5f);
                            P(PlanProp.Crib, 0, 4.2f, D - 0.65f);
                            P(PlanProp.Planter, 0, B - 0.65f, D - 0.65f);
                            P(PlanProp.Rug, 90, 2.4f, 3.2f);
                        }
                        else if (look == 4)
                        {
                            // 책 읽던 사람의 침실
                            P(PlanProp.Bed, 0, 2.2f, D - 1.3f); P(PlanProp.Bookshelf, 0, 4.2f, D - 0.45f); P(PlanProp.Bookshelf, 90, B - 0.45f, mid); P(PlanProp.Sofa, 180, 4.2f, 0.8f); P(PlanProp.Rug, 0, 3.6f, 2.8f);
                        }
                        else if (look == 3)
                        {
                            // 인형을 모으던 사람의 방
                            P(PlanProp.Bed, 0, 2.2f, D - 1.3f);
                            P(PlanProp.DollRack, 90, B - 0.55f, D - 1.7f); P(PlanProp.DollRack, 90, B - 0.55f, 1.7f);
                            P(PlanProp.Mannequin, 0, 3.8f, D - 0.6f); P(PlanProp.Rug, 0, 3.4f, 2.8f);
                        }
                        else if (look == 5)
                        {
                            // 앓던 사람의 방
                            P(PlanProp.Bed, 0, 2.2f, D - 1.3f); P(PlanProp.Screen, 90, 3f, D - 1.3f); P(PlanProp.Wheelchair, 20, 3.9f, D - 1f);
                            P(PlanProp.Wardrobe, 90, B - 0.5f, mid + 0.4f); P(PlanProp.Sink, 90, B - 0.5f, 1.2f); P(PlanProp.Rug, 0, 3.4f, 2.8f);
                        }
                        else if (look == 6)
                        {
                            // 풍금 치던 사람의 방
                            P(PlanProp.Piano, 0, 2.6f, D - 0.6f); P(PlanProp.Bed, 90, B - 1.3f, D - 0.8f); P(PlanProp.GrandClock, 90, B - 0.4f, mid);
                            P(PlanProp.Sofa, 180, 4.6f, 0.8f); P(PlanProp.Rug, 0, 3.4f, 2.8f);
                        }
                        else
                        {
                            // 이층 침대 방
                            P(PlanProp.BunkBed, 0, 2f, D - 1.3f); P(PlanProp.BunkBed, 0, 4.2f, D - 1.3f);
                            P(PlanProp.Locker, 90, B - 0.5f, D - 1.4f);
                            P(PlanProp.Television, 90, B - 0.5f, 1.4f);
                            P(PlanProp.Table, 0, 4.2f, 2.3f);
                        }
                        C(i % 3 == 0 ? ContainerKind.Medical : ContainerKind.Junk, 0.75f, D - 0.8f, 0.45f);
                        break;
                    case 'O' when look == 4:
                    case 'S' when look == 4:
                        // 농성하던 방: 문을 겨눈 모래주머니 뒤에 잠자리와 먹을 것
                        P(PlanProp.Sandbags, 0, 4.2f, 2.3f); P(PlanProp.BunkBed, 0, 2.2f, D - 1.3f); P(PlanProp.Table, 0, 4.2f, D - 1.4f); P(PlanProp.Boxes, 0, B - 0.95f, D - 0.95f); P(PlanProp.Generator, 90, B - 0.75f, 3.8f);
                        C(ContainerKind.Weapons, 0.75f, D - 0.8f, 0.6f);
                        break;
                    case 'O':
                        if (look == 0)
                        {
                            P(PlanProp.Desk, 0, 2.6f, D - 0.65f); P(PlanProp.Desk, 0, 4.4f, D - 0.65f);
                            P(PlanProp.Bookshelf, 90, B - 0.45f, mid);
                            P(PlanProp.Table, 0, 3.4f, mid);
                        }
                        else if (look == 1)
                        {
                            // 책상이 마주 보는 사무실
                            P(PlanProp.Desk, 90, 3.3f, mid + 0.5f); P(PlanProp.Desk, 270, 4.12f, mid + 0.5f);
                            P(PlanProp.Bookshelf, 0, 2.6f, D - 0.45f); P(PlanProp.Bookshelf, 0, 4.5f, D - 0.45f);
                            P(PlanProp.Planter, 0, B - 0.65f, D - 0.65f);
                            P(PlanProp.Locker, 90, B - 0.5f, 1.7f);
                        }
                        else if (look == 3)
                        {
                            // 회의실: 붙여 놓은 탁자와 화면
                            P(PlanProp.Table, 0, 3.2f, mid); P(PlanProp.Table, 0, 4.6f, mid);
                            P(PlanProp.Television, 0, 3.9f, D - 0.5f); P(PlanProp.Planter, 0, B - 0.65f, D - 0.65f); P(PlanProp.Bookshelf, 90, B - 0.45f, 1.4f);
                        }
                        else if (look == 5)
                        {
                            // 기록 보관실: 줄지은 책장과 묶어 둔 서류
                            P(PlanProp.Bookshelf, 0, 2.6f, D - 0.45f); P(PlanProp.Bookshelf, 0, 4.5f, D - 0.45f);
                            P(PlanProp.Bookshelf, 0, 3.7f, mid + 0.7f); P(PlanProp.Bookshelf, 0, 3.7f, mid - 0.8f);
                            P(PlanProp.Boxes, 0, B - 0.85f, D - 1.8f); P(PlanProp.Desk, 90, B - 0.6f, 1.4f);
                        }
                        else if (look == 6)
                        {
                            // 무전실: 기계 장과 화면, 비상 발전기
                            P(PlanProp.ServerRack, 0, 2f, D - 0.7f); P(PlanProp.ServerRack, 0, 3f, D - 0.7f); P(PlanProp.Television, 0, 4.6f, D - 0.5f);
                            P(PlanProp.Desk, 90, B - 0.6f, mid); P(PlanProp.Generator, 0, 3.6f, 2.7f);
                        }
                        else if (look == 7)
                        {
                            // 밤새우던 사무실: 책상 곁의 긴 의자와 자판기
                            P(PlanProp.Desk, 0, 2.6f, D - 0.65f); P(PlanProp.Desk, 0, 4.4f, D - 0.65f);
                            P(PlanProp.Sofa, 90, B - 0.7f, mid - 0.1f); P(PlanProp.Vending, 90, B - 0.65f, 1.1f); P(PlanProp.Table, 0, 3.6f, mid - 0.2f);
                        }
                        else
                        {
                            // 소장실: 큰 책상과 손님 의자
                            P(PlanProp.Desk, 180, 3.6f, D - 1.9f);
                            P(PlanProp.Bookshelf, 0, 3.6f, D - 0.45f);
                            P(PlanProp.Sofa, 90, B - 0.7f, 2.2f);
                            P(PlanProp.GrandClock, 90, B - 0.45f, D - 1.4f);
                            P(PlanProp.Rug, 0, 3.4f, 2.6f);
                        }
                        C(i % 4 == 0 ? ContainerKind.Weapons : ContainerKind.Junk, 0.75f, D - 0.8f, 0.5f);
                        break;
                    case 'S':
                        if (look == 0) { P(PlanProp.Shelf, 0, 3.1f, D - 0.6f); P(PlanProp.Shelf, 0, B - 1.6f, 2.2f); P(PlanProp.Boxes, 0, B - 0.95f, D - 0.95f); }
                        else if (look == 1) { P(PlanProp.Shelf, 0, 3.1f, D - 0.6f); P(PlanProp.Boxes, 0, 3.7f, mid - 0.2f); P(PlanProp.PalletStack, 0, B - 1f, D - 1f); P(PlanProp.Boxes, 0, B - 0.95f, 1.2f); }
                        else if (look == 3) { P(PlanProp.PalletStack, 0, 2.8f, D - 1f); P(PlanProp.PalletStack, 0, 4.3f, D - 1f); P(PlanProp.Boxes, 0, B - 0.95f, D - 0.95f); P(PlanProp.Shelf, 0, 4.7f, 1.5f); }
                        else if (look == 5)
                        {
                            // 먹을 것을 쌓아 둔 곳간
                            P(PlanProp.Fridge, 0, 2f, D - 0.6f); P(PlanProp.Fridge, 0, 2.9f, D - 0.6f); P(PlanProp.Fridge, 0, 3.8f, D - 0.6f);
                            P(PlanProp.Boxes, 0, B - 0.95f, D - 0.95f); P(PlanProp.Shelf, 0, 4.6f, 1.6f);
                        }
                        else if (look == 6)
                        {
                            // 인형을 넣어 두던 창고
                            P(PlanProp.DollRack, 0, 3.1f, D - 0.6f); P(PlanProp.Boxes, 0, B - 0.95f, D - 0.95f);
                            P(PlanProp.Mannequin, 20, 3.4f, mid - 0.1f); P(PlanProp.Mannequin, 0, 4.2f, mid - 0.5f); P(PlanProp.DollRack, 0, 4.7f, 1.2f);
                        }
                        else { P(PlanProp.Shelf, 90, 3.3f, D - 1.5f); P(PlanProp.Workbench, 90, B - 0.7f, 1.6f); P(PlanProp.CableReel, 0, B - 1f, D - 0.9f); }
                        C(ContainerKind.Weapons, 0.75f, D - 0.8f, 0.6f);
                        C(ContainerKind.Junk, B - 0.8f, mid + 0.3f, 0.6f);
                        break;
                    case 'K':
                        P(PlanProp.Kitchen, 0, 1.95f, D - 0.6f); P(PlanProp.Kitchen, 0, 4.4f, D - 0.6f);
                        if (look == 1) { P(PlanProp.Kitchen, 90, B - 0.6f, mid - 0.4f); P(PlanProp.Fridge, 0, B - 0.57f, D - 0.6f); P(PlanProp.Kitchen, 0, 3.4f, mid); }
                        else
                        {
                            P(PlanProp.Fridge, 90, B - 0.6f, 1.2f);
                            P(look == 0 ? PlanProp.Fridge : PlanProp.Washer, 90, B - 0.6f, 2.1f);
                            P(look == 0 ? PlanProp.Table : PlanProp.Counter, 0, look == 0 ? 3.6f : 3.4f, mid + (look == 0 ? 0 : 0.2f));
                        }
                        C(ContainerKind.Junk, 0.75f, look == 2 ? 2f : mid + 0.4f, 0.6f);
                        break;
                    case 'R':
                        if (look == 1)
                        {
                            // 텔레비전 앞에 둘러앉는 휴게실
                            P(PlanProp.Television, 0, 3.4f, D - 0.5f); P(PlanProp.Rug, 0, 3.4f, mid + 0.4f);
                            P(PlanProp.Sofa, 180, 3.6f, mid - 0.7f); P(PlanProp.Sofa, 90, B - 0.7f, mid + 0.8f); P(PlanProp.Vending, 90, B - 0.7f, 1.2f);
                        }
                        else if (look == 2) { P(PlanProp.Billiard, 90, 3.7f, mid + 0.9f); P(PlanProp.Arcade, 0, B - 0.7f, D - 0.65f); P(PlanProp.Arcade, 0, B - 1.6f, D - 0.65f); P(PlanProp.Table, 0, B - 1.1f, 1.5f); }
                        else if (look == 3) { P(PlanProp.PicnicTable, 0, 2.4f, D - 1.5f); P(PlanProp.PicnicTable, 0, 5f, D - 1.5f); P(PlanProp.Vending, 90, B - 0.7f, 1.2f); P(PlanProp.Planter, 0, 4.4f, 0.8f); }
                        else if (look == 4)
                        {
                            // 풍금과 책이 있는 모임방
                            P(PlanProp.Piano, 0, 2.4f, D - 0.6f); P(PlanProp.Bookshelf, 0, 4.6f, D - 0.45f); P(PlanProp.Rug, 0, 3.4f, mid);
                            P(PlanProp.Sofa, 90, B - 0.7f, mid); P(PlanProp.Bench, 180, 4.4f, 0.7f);
                        }
                        else { P(PlanProp.Table, 0, 2f, D - 1.5f); P(PlanProp.Table, 0, 4.7f, D - 1.5f); P(PlanProp.Table, 0, 4.7f, 1.7f); }
                        if (i % 3 == 1) C(ContainerKind.Junk, 0.75f, mid, 0.5f);
                        break;
                    case 'C':
                        if (look == 1)
                        {
                            // 병상 진료실
                            P(PlanProp.Bed, 0, 2.3f, D - 1.3f); P(PlanProp.Screen, 90, 3.2f, D - 1.4f); P(PlanProp.Machine, 0, B - 1.15f, 2.75f);
                            P(PlanProp.Sink, 90, B - 0.6f, 1.3f); P(PlanProp.Desk, 0, 3.7f, 1.2f);
                        }
                        else if (look == 2)
                        {
                            // 표본 실험실
                            P(PlanProp.Shelf, 0, 2.6f, D - 0.6f); P(PlanProp.Capsule, 0, B - 0.9f, D - 0.9f);
                            P(PlanProp.Workbench, 0, 3.4f, mid); P(PlanProp.Aquarium, 90, B - 0.6f, 1.5f);
                        }
                        else if (look == 3)
                        {
                            // 재활실
                            P(PlanProp.Bed, 0, 2.1f, D - 1.3f); P(PlanProp.Wheelchair, 0, 3.2f, D - 0.9f); P(PlanProp.Wheelchair, 40, 4f, 2f);
                            P(PlanProp.Shelf, 90, B - 0.55f, mid); P(PlanProp.Sink, 90, B - 0.5f, 1f);
                        }
                        else if (look == 4)
                        {
                            // 여럿이 쓰던 병실: 가림막으로 나눈 침상
                            P(PlanProp.Bed, 0, 2f, D - 1.3f); P(PlanProp.Screen, 90, 2.9f, D - 1.3f); P(PlanProp.Bed, 0, B - 0.8f, D - 1.3f);
                            P(PlanProp.Bed, 90, B - 1.3f, 1.9f); P(PlanProp.Planter, 0, 3.6f, 0.6f);
                        }
                        else if (look == 5)
                        {
                            // 약을 짓던 방
                            P(PlanProp.Shelf, 0, 2.6f, D - 0.6f); P(PlanProp.Fridge, 90, B - 0.6f, D - 1f); P(PlanProp.Shelf, 90, B - 0.55f, mid - 0.4f); P(PlanProp.CashDesk, 0, 3.7f, 2.5f);
                        }
                        else
                        {
                            P(PlanProp.OpTable, 0, 3.3f, mid + 0.1f);
                            P(PlanProp.Machine, 0, 1.4f, D - 1f);
                            P(PlanProp.Fridge, 0, B - 0.75f, D - 0.6f);
                            P(PlanProp.Shelf, 90, B - 0.55f, mid - 0.6f);
                        }
                        C(ContainerKind.Medical, 4.4f, D - 0.75f, 0.7f, 1.1f);
                        break;
                    case 'M':
                        if (look == 0) { P(PlanProp.Machine, 0, 1.4f, D - 1f); P(PlanProp.Machine, 0, 4f, D - 1f); P(PlanProp.Tank, 0, B - 1.7f, 2.05f); }
                        else if (look == 1) { P(PlanProp.Generator, 0, 2f, D - 0.9f); P(PlanProp.Generator, 0, 4.6f, D - 0.9f); P(PlanProp.PowerBox, 90, B - 0.8f, mid - 0.6f); P(PlanProp.Machine, 0, 3.9f, mid - 0.2f); }
                        else { P(PlanProp.ServerRack, 0, 2f, D - 0.7f); P(PlanProp.ServerRack, 0, 3f, D - 0.7f); P(PlanProp.ServerRack, 0, 4f, D - 0.7f); P(PlanProp.ServerRack, 0, 5f, D - 0.7f); P(PlanProp.Desk, 90, B - 0.6f, 1.6f); P(PlanProp.Generator, 0, 3.8f, 2.7f); }
                        C(ContainerKind.Weapons, 0.75f, mid, 0.5f);
                        break;
                    case 'P':
                        P(PlanProp.Capsule, 0, 1.2f, D - 0.9f); P(PlanProp.Capsule, 0, 3.1f, D - 0.9f); P(PlanProp.Capsule, 0, 5f, D - 0.9f);
                        P(look == 1 ? PlanProp.ServerRack : PlanProp.Desk, 90, B - 0.6f, mid);
                        if (look == 2) P(PlanProp.OpTable, 90, 3.8f, 2f);
                        C(ContainerKind.Medical, 0.75f, mid - 0.2f, 0.7f, 1.2f);
                        break;
                    case 'T':
                        if (look == 1)
                        {
                            // 옷 가게
                            P(PlanProp.Mannequin, 0, 2f, D - 0.6f); P(PlanProp.Mannequin, 0, 2.9f, D - 0.6f); P(PlanProp.Mannequin, 0, 3.8f, D - 0.6f);
                            P(PlanProp.Wardrobe, 0, 3.8f, 2.6f); P(PlanProp.CashDesk, 90, B - 0.7f, mid); P(PlanProp.Wardrobe, 0, B - 1.1f, D - 0.5f);
                        }
                        else if (look == 2)
                        {
                            // 찬거리 가게
                            P(PlanProp.Fridge, 0, 1.9f, D - 0.6f); P(PlanProp.Fridge, 0, 2.8f, D - 0.6f); P(PlanProp.Shelf, 0, B - 1.6f, D - 0.6f);
                            P(PlanProp.Shelf, 0, 3.6f, mid); P(PlanProp.CashDesk, 90, B - 0.7f, 1.4f);
                        }
                        else if (look == 3)
                        {
                            // 장난감 가게
                            P(PlanProp.DollRack, 0, 2.9f, D - 0.6f); P(PlanProp.Mannequin, 0, 4.8f, D - 0.6f); P(PlanProp.Mannequin, 0, 5.7f, D - 0.6f);
                            P(PlanProp.Table, 0, 4f, mid + 0.2f); P(PlanProp.CashDesk, 90, B - 0.7f, 1.4f);
                        }
                        else { P(PlanProp.Shelf, 0, 3.2f, D - 0.6f); P(PlanProp.Shelf, 0, 4.4f, 2.3f); P(PlanProp.DollRack, 90, B - 0.55f, D - 1.7f); }
                        C(i % 2 == 0 ? ContainerKind.Medical : ContainerKind.Weapons, 0.75f, D - 0.8f, 0.6f);
                        break;
                    case 'W':
                        // 화장실과 욕실, 세탁
                        P(PlanProp.Toilet, 0, 1.7f, D - 0.6f); P(PlanProp.Screen, 90, 2.35f, D - 1.2f); P(PlanProp.Toilet, 0, 3f, D - 0.6f); P(PlanProp.Screen, 90, 3.65f, D - 1.2f);
                        P(PlanProp.Sink, 90, B - 0.5f, 1.1f);
                        if (look == 0) { P(PlanProp.Washer, 90, B - 0.55f, 2.4f); P(PlanProp.Washer, 90, B - 0.55f, 3.25f); }
                        else P(PlanProp.Bathtub, 0, B - 0.75f, D - 1.25f);
                        C(ContainerKind.Medical, 0.7f, D - 0.8f, 0.5f);
                        break;
                    case 'G':
                        // 놀이방: 피아노, 요람, 인형 선반
                        P(PlanProp.Piano, 0, 2.6f, D - 0.6f); P(PlanProp.DollRack, 90, B - 0.55f, D - 1.6f); P(PlanProp.Crib, 90, B - 0.65f, 1.3f);
                        P(PlanProp.Rug, 0, 3f, mid); if (look > 0) P(PlanProp.Table, 0, 3.6f, mid - 0.2f);
                        C(ContainerKind.Junk, 0.75f, D - 0.8f, 0.6f);
                        break;
                    case 'A':
                        // 교실: 줄 맞춘 책걸상
                        for (float av = 1.9f; av < D - 1.8f; av += 1.4f) for (float au = 3.2f; au < B - 0.6f; au += 1.25f) P(PlanProp.SchoolDesk, 180, au, av);
                        P(PlanProp.Desk, 180, 3.4f, D - 0.7f);
                        P(look == 1 ? PlanProp.Piano : look == 2 ? PlanProp.Television : PlanProp.Bookshelf, 0, B - 1.1f, D - (look == 1 ? 0.55f : 0.4f));
                        C(ContainerKind.Junk, 0.75f, D - 0.8f, 0.5f);
                        break;
                    case 'H':
                        // 작업방
                        P(PlanProp.Workbench, 0, 2.6f, D - 0.7f); P(PlanProp.Workbench, 90, B - 0.7f, mid); P(PlanProp.Machine, 0, B - 1.3f, D - 1f); P(look == 0 ? PlanProp.CableReel : PlanProp.PalletStack, 0, 3.8f, 2.2f);
                        C(ContainerKind.Weapons, 0.75f, D - 0.8f, 0.6f);
                        break;
                    case 'D':
                        // 인형 옷을 짓는 방
                        P(PlanProp.SewingTable, 0, 2.2f, D - 0.6f); P(PlanProp.SewingTable, 0, 3.8f, D - 0.6f); P(PlanProp.Mannequin, 0, 3.4f, mid - 0.2f); P(PlanProp.Mannequin, 0, 4.4f, mid + 0.2f);
                        P(PlanProp.DollRack, 90, B - 0.55f, 1.7f); P(PlanProp.Boxes, 0, B - 0.85f, D - 0.9f);
                        C(ContainerKind.Medical, 0.75f, D - 0.8f, 0.6f);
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
        internal enum Use { Market, Store, Chapel, Museum, Garage, Banquet, Library, Garden, Works, Hangar, Terminal, Fire, Buses, Army, Plows, Bazaar }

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
            Floor(t, use, hw, hd);
            var (sx, sz) = use == Use.Garage ? (4.4f, 7f) : use == Use.Fire ? (5f, 8.8f) : use == Use.Buses ? (5.2f, 10.6f) : use == Use.Army ? (5.2f, 8.8f) : use == Use.Plows ? (5.6f, 8.8f) : use == Use.Bazaar ? (5.4f, 4.4f) : use == Use.Market ? (6.2f, 2.9f) : use == Use.Library ? (5f, 2.9f) : use == Use.Works ? (6.6f, 4.4f)
                : use == Use.Chapel ? (4.6f, 2f) : use == Use.Garden ? (4.2f, 2.9f) : use == Use.Store ? (5.4f, 4.6f) : use == Use.Hangar ? (12f, 9f) : (4.8f, 4.4f);
            int n = 0;
            float clear = Math.Max(3.4f, sx * 0.5f + 1.2f);
            // 가운데에서 바깥으로 네 귀퉁이에 거울처럼 놓는다 (통로 폭 2.4m 이상)
            for (float ax = 1.9f + sx * 0.5f; ax < hw - 1f - sx * 0.35f; ax += sx)
                for (int row = 0; 1.7f + sz * (row + 0.5f) < hd - 1.4f - sz * 0.35f; row++, n++)
                    for (int q = 0; q < 4; q++)
                    {
                        float az = 1.7f + sz * (row + 0.5f), px = q % 2 == 0 ? -ax : ax, pz = q < 2 ? -az : az;
                        if (vault && px > vx - clear && pz > vz - 2.8f) continue;
                        if (use == Use.Chapel && pz > hd - 6.2f) continue;   // 앞쪽은 제단 자리
                        Furnish(t, use, px, pz, n + q, row, q);
                    }
            if (use == Use.Chapel) Altar(t, hw, hd, vault);
            WallSide(t, use, hw, hd, vault, (int)Math.Abs(x + z * 3f));
            Crate(t, ContainerKind.Weapons, -hw + 0.8f, hd - 0.8f, 0, 0.8f, rich);
            Crate(t, ContainerKind.Medical, -hw + 0.8f, -hd + 0.8f, 0, 0.7f, rich);
            Crate(t, ContainerKind.Junk, hw - 0.8f, -hd + 0.8f, 0, 0.8f, rich);
            if (!vault) Crate(t, ContainerKind.Junk, hw - 0.8f, hd - 0.8f, 0, 0.8f, rich);
            foreach (var (ex, ez) in new[] { (0f, 0f), (-hw * 0.6f, 0f), (hw * 0.6f, 0f), (0f, hd * 0.6f) }) t.EnemySpots.Add(new PlanPoint(ex, ez));
            t.Labels.Add(new PlanLabel(name, 0, 0));
            Stamp(m, t, x, z, turns);
        }

        /// <summary>예배당 앞쪽: 붉은 단 위의 석상과 강단, 풍금과 화분. 가운데는 북문으로 가는 길이라 비운다. 금고방이 있으면 오른쪽은 줄인다.</summary>
        static void Altar(MapPlan t, float hw, float hd, bool vault)
        {
            float right = vault ? hw - 8.4f : hw - 1.4f;
            Mark(t, MarkLook.Carpet, -hw + 1.4f, hd - 5f, -1.3f, hd - 0.5f); if (right > 2.6f) Mark(t, MarkLook.Carpet, 1.3f, hd - 5f, right, hd - 0.5f);
            Put(t, PlanProp.Statue, 0, -3.8f, hd - 2.4f); Put(t, PlanProp.Desk, 0, -2.9f, hd - 4.9f);
            Put(t, PlanProp.StoneLantern, 0, -5.8f, hd - 4.3f); Put(t, PlanProp.Piano, 0, -6.6f, hd - 1.1f);
            if (right > 5.4f) { Put(t, PlanProp.Statue, 0, 3.8f, hd - 2.4f); Put(t, PlanProp.StoneLantern, 0, 5.8f, hd - 4.3f); }
        }

        /// <summary>큰 건물의 벽가: 쓰임새에 맞는 물건을 벽에 붙여 놓는다. 문 앞과 귀퉁이 상자, 금고방은 비운다.</summary>
        static void WallSide(MapPlan t, Use use, float hw, float hd, bool vault, int seed)
        {
            PlanProp[] kit;
            switch (use)
            {
                case Use.Terminal: kit = new[] { PlanProp.Vending, PlanProp.PhoneBooth, PlanProp.Television, PlanProp.Vending, PlanProp.Planter }; break;
                case Use.Market: case Use.Bazaar: kit = new[] { PlanProp.Vending, PlanProp.Fridge, PlanProp.DollRack, PlanProp.Boxes }; break;
                case Use.Store: kit = new[] { PlanProp.Boxes, PlanProp.PowerBox, PlanProp.Locker, PlanProp.CableReel }; break;
                case Use.Banquet: kit = new[] { PlanProp.GrandClock, PlanProp.Planter, PlanProp.Bookshelf, PlanProp.Planter, PlanProp.Television }; break;
                case Use.Chapel: case Use.Museum: kit = new[] { PlanProp.Planter, PlanProp.GrandClock, PlanProp.Bookshelf, PlanProp.Planter }; break;
                case Use.Library: kit = new[] { PlanProp.Bookshelf, PlanProp.GrandClock, PlanProp.Planter }; break;
                case Use.Garden: kit = new[] { PlanProp.Planter, PlanProp.Sink, PlanProp.Planter, PlanProp.Planter }; break;
                default: kit = new[] { PlanProp.Workbench, PlanProp.Locker, PlanProp.ServerRack, PlanProp.PowerBox, PlanProp.Boxes }; break;
            }
            int n = seed;
            for (float along = 4.6f; along < hw - 2.6f; along += 4.4f)
                foreach (float side in new[] { -1f, 1f })
                    foreach (float wall in new[] { -1f, 1f })
                    {
                        var k = kit[n++ % kit.Length];
                        float x = side * along, deep = PlanItem.SizeOf(k).d * 0.5f, z = wall * (hd - 0.2f - deep);
                        if (vault && x > hw - 9.6f && wall > 0f) continue;
                        // 줄지어 놓은 물건과 벽 사이로 지나갈 틈이 없으면 두지 않는다
                        if (t.Items.Exists(i => { var q = PlanItem.SizeOf(i.Kind); float r = Math.Max(q.w, q.d) * 0.5f; return Math.Abs(i.X - x) < r + 1.4f && Math.Abs(i.Z - z) < (i.Yaw % 180f == 0f ? q.d : q.w) * 0.5f + deep + 1.15f; })) continue;
                        Put(t, k, wall > 0f ? 0 : 180, x, z);
                    }
        }

        /// <summary>큰 건물의 바닥: 가운데 십자 통로를 쓰임새에 맞게 칠하거나 깐다.</summary>
        static void Floor(MapPlan t, Use use, float hw, float hd)
        {
            const float ax = 1.75f, az = 1.55f, e = 0.16f;
            switch (use)
            {
                case Use.Market: case Use.Bazaar:
                    for (float x = -hw + e; x < hw - 1.6f; x += 3.2f) Mark(t, MarkLook.Tile, x, -az, Math.Min(x + 1.6f, hw - e), az);
                    for (float z = az; z < hd - 1.7f; z += 3.2f) foreach (float s in new[] { -1f, 1f }) Mark(t, MarkLook.Tile, -ax, Math.Min(s * z, s * (z + 1.6f)), ax, Math.Max(s * z, s * (z + 1.6f)));
                    Mark(t, MarkLook.Dark, -2f, -hd + 0.3f, 2f, -hd + 1.5f);
                    break;
                case Use.Terminal:
                    foreach (float s in new[] { -1f, 1f }) { Mark(t, MarkLook.Yellow, -hw + 0.5f, s * az - 0.08f, hw - 0.5f, s * az + 0.08f); for (float x = 8; x < hw - 3; x += 8) Mark(t, MarkLook.Dark, s * x - 1.2f, -az + 0.4f, s * x + 1.2f, az - 0.4f); }
                    Mark(t, MarkLook.Tile, -1.8f, -hd + e, 1.8f, hd - e); Mark(t, MarkLook.Dark, -2f, -hd + 0.3f, 2f, -hd + 1.6f);
                    break;
                case Use.Banquet: case Use.Chapel: case Use.Museum: case Use.Library:
                    Mark(t, use == Use.Library ? MarkLook.Green : MarkLook.Carpet, -1.3f, -hd + 0.4f, 1.3f, hd - 0.4f);
                    if (use != Use.Chapel) foreach (float s in new[] { -1f, 1f }) Mark(t, use == Use.Library ? MarkLook.Green : MarkLook.Carpet, Math.Min(s * 1.3f, s * (hw - 0.4f)), -1.1f, Math.Max(s * 1.3f, s * (hw - 0.4f)), 1.1f);
                    foreach (float s in new[] { -1.2f, 1.1f }) Mark(t, MarkLook.Yellow, s, -hd + 0.5f, s + 0.1f, hd - 0.5f);
                    break;
                case Use.Garden:
                    Mark(t, MarkLook.Tile, -1.1f, -hd + e, 1.1f, hd - e);
                    foreach (float s in new[] { -1f, 1f }) Mark(t, MarkLook.Tile, Math.Min(s * 1.1f, s * (hw - e)), -0.9f, Math.Max(s * 1.1f, s * (hw - e)), 0.9f);
                    break;
                default:
                    // 창고·공장·차고·격납고: 노란 통로 선, 문 앞은 비워 두라는 네모
                    foreach (float s in new[] { -1f, 1f })
                    {
                        foreach (float q in new[] { -1f, 1f })
                        {
                            Mark(t, MarkLook.Yellow, s * ax - 0.06f, Math.Min(q * az, q * (hd - 0.5f)), s * ax + 0.06f, Math.Max(q * az, q * (hd - 0.5f)));
                            Mark(t, MarkLook.Yellow, Math.Min(q * ax, q * (hw - 0.5f)), s * az - 0.06f, Math.Max(q * ax, q * (hw - 0.5f)), s * az + 0.06f);
                        }
                    }
                    for (int k = 0; k < 4; k++) Mark(t, MarkLook.White, -1.5f + k * 0.8f, -hd + 0.6f, -1.1f + k * 0.8f, -hd + 1.6f);
                    break;
            }
        }

        /// <summary>차 한 대를 세우는 칸의 양옆 흰 줄.</summary>
        static void Bay(MapPlan t, float x, float z, float half, float deep)
        {
            foreach (float s in new[] { -1f, 1f }) Mark(t, MarkLook.White, x + s * half - 0.05f, z - deep, x + s * half + 0.05f, z + deep);
        }

        /// <summary>칸 하나를 채운다. row 는 가운데 통로에서 몇째 줄인지, q 는 네 귀퉁이 가운데 어디인지 (0 남서, 1 남동, 2 북서, 3 북동).</summary>
        static void Furnish(MapPlan t, Use use, float x, float z, int n, int row, int q)
        {
            switch (use)
            {
                case Use.Market:
                    // 구역마다 파는 것이 다르다: 식료품, 냉장고, 옷, 장난감. 진열대를 둘씩 붙여 긴 줄을 만든다
                    if (row == 0 && n % 3 == 0) { Put(t, PlanProp.CashDesk, z > 0 ? 0 : 180, x - 1.3f, z); Put(t, PlanProp.CashDesk, z > 0 ? 0 : 180, x + 1.3f, z); }
                    else if (q == 1) { for (int k = 0; k < 4; k++) Put(t, PlanProp.Fridge, k % 2 * 180, x - 1.35f + k * 0.9f, z); }
                    else if (q == 2 && row % 2 == 0) { Put(t, PlanProp.Mannequin, 0, x - 2f, z); Put(t, PlanProp.Wardrobe, 0, x - 0.4f, z); Put(t, PlanProp.Mannequin, 0, x + 1.1f, z); Put(t, PlanProp.Mannequin, 0, x + 2f, z); }
                    else if (q == 3) { Put(t, PlanProp.DollRack, 0, x - 1.24f, z); Put(t, PlanProp.DollRack, 0, x + 1.24f, z); }
                    else { Put(t, PlanProp.Shelf, 0, x - 1.24f, z); Put(t, PlanProp.Shelf, 0, x + 1.24f, z); }
                    break;
                case Use.Store:
                    // 구역마다 쌓아 둔 것이 다르다: 선반 골목(서쪽 둘), 받침에 얹은 짐, 기계와 전선 타래
                    if (q == 1)
                    {
                        Put(t, PlanProp.PalletStack, 0, x - 1.5f, z - 0.8f, x, z - 0.8f, x - 1.5f, z + 0.8f);
                        if (n % 3 != 0) Put(t, PlanProp.PalletStack, 0, x + 1.5f, z - 0.8f); else Put(t, PlanProp.Boxes, 0, x + 1.5f, z + 0.8f);
                    }
                    else if (q == 3)
                    {
                        if (row % 2 == 0) { Put(t, PlanProp.Machine, 0, x - 1.1f, z); Put(t, PlanProp.Boxes, 0, x + 0.9f, z); }
                        else { Put(t, PlanProp.CableReel, 0, x - 1.2f, z); Put(t, PlanProp.Generator, 0, x + 0.9f, z); }
                    }
                    else
                    {
                        Put(t, PlanProp.Shelf, 0, x - 1.24f, z - 1f, x + 1.24f, z - 1f);
                        if (n % 4 == 1) { Put(t, PlanProp.Boxes, 0, x - 1.3f, z + 1f); Put(t, PlanProp.PalletStack, 0, x + 1f, z + 1f); }
                        else Put(t, PlanProp.Shelf, 180, x - 1.24f, z + 1f, x + 1.24f, z + 1f);
                    }
                    break;
                case Use.Chapel: Put(t, PlanProp.Bench, 180, x, z); break;   // 모두 제단(북쪽)을 바라본다
                case Use.Museum:
                    // 귀퉁이마다 전시실 하나: 석상, 표본 장치, 물고기, 인형 옷. 넷에 하나는 쉬어 가는 의자
                    if (n % 4 == 2) Put(t, PlanProp.Bench, 0, x, z);
                    else if (q == 0) Put(t, PlanProp.Statue, 0, x, z);
                    else if (q == 1) Put(t, PlanProp.Capsule, z > 0 ? 0 : 180, x, z);
                    else if (q == 2) Put(t, PlanProp.Aquarium, 0, x, z);
                    else { Put(t, PlanProp.Mannequin, 0, x - 0.7f, z); Put(t, PlanProp.Mannequin, 0, x + 0.7f, z); }
                    break;
                case Use.Garage:
                    // 세워 두는 칸마다 흰 줄. 비뚤게 선 차와 고치다 만 자리, 비어 있는 칸이 섞인다
                    Bay(t, x, z, 2f, 2.9f);
                    if (n % 7 == 5) { Put(t, PlanProp.Workbench, 0, x, z + 1.2f); Put(t, PlanProp.CableReel, 0, x, z - 1.4f); }
                    else if (n % 9 == 4) { Put(t, PlanProp.PalletStack, 0, x - 0.6f, z + 1.6f); Put(t, PlanProp.Boxes, 0, x + 0.7f, z - 1.2f); }
                    else Put(t, n % 4 == 3 ? PlanProp.Forklift : PlanProp.Car, n % 3 == 0 ? 180 : 0, x, z);
                    break;
                case Use.Bazaar:
                    // 천막 친 가게가 다닥다닥 붙은 장터: 푸성귀, 생선, 옷과 인형, 그릇과 헌 물건. 다섯에 하나는 먹고 가는 자리
                    if (n % 5 == 4) { Put(t, PlanProp.PicnicTable, 0, x - 0.4f, z); Put(t, PlanProp.StoneLantern, 0, x + 1.3f, z); }
                    else if (q == 1) { if (row % 2 == 0) { Put(t, PlanProp.Stall, 0, x, z); Put(t, PlanProp.Boxes, 8, x - 0.6f, z + 1.7f); } else { Put(t, PlanProp.FishRack, 0, x, z - 0.6f); Put(t, PlanProp.Aquarium, 0, x - 0.8f, z + 0.9f); } }
                    else if (q == 2) { Put(t, PlanProp.Stall, 180, x, z); if (row % 2 == 0) Put(t, PlanProp.Mannequin, 200, x - 0.9f, z + 1.4f, x + 0.8f, z + 1.4f); }
                    else if (q == 3) { if (row % 2 == 0) { Put(t, PlanProp.Table, 0, x - 0.8f, z, x + 0.8f, z); Put(t, PlanProp.DollRack, 0, x, z + 1.3f); } else Put(t, PlanProp.Stall, 180, x, z); }
                    else { Put(t, PlanProp.Stall, n % 2 * 180, x, z); if (n % 3 != 0) Put(t, PlanProp.Boxes, 350, x + 0.7f, z + 1.7f); }
                    break;
                case Use.Fire:
                    // 불자동차와 구급차가 문 쪽을 보고 서고, 빈칸에는 방화복 옷장과 물통
                    Bay(t, x, z, 2.3f, 4.1f);
                    if (q == 3) { Put(t, PlanProp.Locker, 0, x, z + 2.6f, x, z - 0.4f); Put(t, PlanProp.Bench, 0, x, z + 1.1f); Put(t, PlanProp.CableReel, 0, x, z - 2.8f); }
                    else Put(t, (n + q) % 3 == 2 ? PlanProp.Ambulance : PlanProp.FireTruck, z > 0f ? 180 : 0, x, z);
                    break;
                case Use.Buses:
                    // 버스가 나란히 서고, 한 칸은 고치던 자리
                    Bay(t, x, z, 2.5f, 5f);
                    if (n % 6 == 4) { Put(t, PlanProp.Workbench, 0, x, z + 3.6f); Put(t, PlanProp.PalletStack, 0, x - 1f, z + 0.6f); Put(t, PlanProp.Generator, 0, x, z - 2.4f); }
                    else Put(t, PlanProp.Bus, n % 5 == 1 ? 180 : 0, x, z);
                    break;
                case Use.Army:
                    // 짐차와 굴착기, 그 사이의 탄약 받침과 연장
                    Bay(t, x, z, 2.4f, 4f);
                    if (q == 1) { Put(t, PlanProp.PalletStack, 0, x - 0.8f, z + 2.4f, x + 0.8f, z + 2.4f); Put(t, PlanProp.Workbench, 0, x, z - 0.2f); Put(t, PlanProp.CableReel, 0, x, z - 2.6f); }
                    else Put(t, n % 4 == 3 ? PlanProp.Excavator : PlanProp.Truck, z > 0f ? 180 : 0, x, z);
                    break;
                case Use.Plows:
                    // 제설차 줄과 눈 위를 달리는 작은 차들
                    Bay(t, x, z, 2.6f, 4f);
                    if (q == 2) { Put(t, PlanProp.Snowmobile, 0, x - 1.3f, z + 1.8f, x + 1.3f, z + 1.8f, x - 1.3f, z - 1.8f); Put(t, PlanProp.Boxes, 0, x + 1.3f, z - 1.8f); }
                    else Put(t, PlanProp.SnowPlow, z > 0f ? 180 : 0, x, z);
                    break;
                case Use.Hangar:
                    // 비행기마다 노란 자리 표시, 날개 밑에는 고치다 만 연장과 부품
                    Outline(t, MarkLook.Yellow, x - 5.6f, z - 4.1f, x + 5.6f, z + 4.1f, 0.12f);
                    if (n % 5 < 3)
                    {
                        Put(t, PlanProp.SmallPlane, z > 0 ? 180 : 0, x, z);
                        if (n % 2 == 0) { Put(t, PlanProp.PalletStack, 0, x + 2.8f, z - 0.4f); Put(t, PlanProp.Workbench, 90, x - 3.6f, z + 0.4f); }
                        else { Put(t, PlanProp.LuggageCart, 0, x - 3.4f, z); Put(t, PlanProp.CableReel, 0, x + 3f, z + 0.6f); }
                    }
                    else if (n % 5 == 3) { Put(t, PlanProp.Workbench, 0, x - 1.6f, z); Put(t, PlanProp.CableReel, 0, x + 1.4f, z + 0.4f); Put(t, PlanProp.PalletStack, 0, x + 0.2f, z + 2.6f); }
                    else { Put(t, PlanProp.Generator, 0, x - 1.4f, z); Put(t, PlanProp.LuggageCart, 0, x + 1.4f, z); Put(t, PlanProp.Boxes, 0, x - 1.4f, z + 2.4f); }
                    break;
                case Use.Banquet:
                    // 남쪽은 의자를 갖춘 식탁, 북서쪽은 악기와 춤추던 인형, 북동쪽은 놀이 탁자. 기둥이 사이사이 선다
                    if (n % 4 == 3) { Put(t, PlanProp.Pillar, 0, x, z); Put(t, PlanProp.Planter, 0, x - 0.9f, z, x + 0.9f, z); }
                    else if (q == 2 && row % 2 == 0) { Put(t, PlanProp.Piano, 0, x, z); Put(t, PlanProp.Mannequin, 0, x - 1.5f, z - 0.6f, x + 1.4f, z - 0.9f); }
                    else if (q == 3 && row % 2 == 0) Put(t, PlanProp.Billiard, 90, x, z);
                    else { Put(t, PlanProp.Table, 0, x, z); Put(t, PlanProp.Bench, 0, x, z + 1.15f); Put(t, PlanProp.Bench, 180, x, z - 1.15f); }
                    break;
                case Use.Library:
                    // 문 가까이는 책 빌리는 곳, 남쪽과 북서쪽은 등을 맞댄 긴 책장, 북동쪽은 책상이 늘어선 열람실
                    if (row == 0 && n < 4 && q < 2) { Put(t, PlanProp.CashDesk, 180, x - 1f, z, x + 0.9f, z); }
                    else if (q == 3) { if (row % 2 == 0) Put(t, PlanProp.Desk, 0, x - 0.82f, z, x + 0.82f, z); else Put(t, PlanProp.Bench, 0, x, z); }
                    else if (q == 2 && row % 3 == 1) { Put(t, PlanProp.Desk, 0, x - 1.1f, z); Put(t, PlanProp.GrandClock, 0, x + 1.2f, z); }
                    else { Put(t, PlanProp.Bookshelf, 0, x - 0.91f, z + 0.21f, x + 0.91f, z + 0.21f); Put(t, PlanProp.Bookshelf, 180, x - 0.91f, z - 0.21f, x + 0.91f, z - 0.21f); }
                    break;
                case Use.Terminal:
                    // 남쪽은 탑승 수속대, 북쪽은 줄지은 대기 의자
                    if (z < 0f) { if (n % 5 == 4) { Put(t, PlanProp.Screen, 90, x, z); } else { Put(t, PlanProp.CashDesk, 180, x, z); Put(t, PlanProp.Boxes, 0, x, z + 1.3f); } }
                    else if (n % 7 == 6) Put(t, PlanProp.LuggageCart, 0, x, z);
                    else { Put(t, PlanProp.Bench, 0, x, z + 0.6f); Put(t, PlanProp.Bench, 180, x, z - 0.6f); }
                    break;
                case Use.Garden:
                    if (n % 7 == 5) { Put(t, PlanProp.Planter, 0, x - 1, z); Put(t, PlanProp.Planter, 0, x, z); Put(t, PlanProp.Planter, 0, x + 1, z); }
                    else Put(t, PlanProp.GardenBed, 0, x, z);
                    break;
                case Use.Works:
                    // 줄마다 하는 일이 다르다: 나르는 띠, 찍고 깎는 기계, 원료 통과 작업대. 띠는 길게 이어져 몸을 가려 준다
                    if (row % 3 == 0) { Put(t, PlanProp.Conveyor, 0, x, z); if (n % 3 == 0) Put(t, PlanProp.Boxes, 0, x, z + (z > 0 ? 1.5f : -1.5f)); }
                    else if (row % 3 == 1) { Put(t, PlanProp.Press, 0, x - 1.4f, z); Put(t, PlanProp.Machine, 0, x + 1.4f, z); }
                    else if (n % 2 == 0) { Put(t, PlanProp.Tank, 0, x - 1.4f, z); Put(t, PlanProp.ServerRack, 0, x + 1.3f, z); }
                    else { Put(t, PlanProp.Workbench, 0, x - 1.2f, z); Put(t, PlanProp.PalletStack, 0, x + 1.4f, z); }
                    break;
            }
        }

        // ── 바깥 시설 ──

        /// <summary>주차장: 차 대는 줄 rows 개. (x, z) 는 가운데.</summary>
        internal static void Parking(MapPlan m, Random rng, float x, float z, float w, float d)
        {
            m.Roads.Add(new PlanRoad(x - w * 0.5f, z - d * 0.5f, x + w * 0.5f, z + d * 0.5f));
            var spare = new Random((int)(x * 11f + z * 5f) & 0xffff);   // 줄과 차의 자리가 바뀌지 않게 난수를 따로 쓴다
            for (float pz = z - d * 0.5f + 3.4f; pz < z + d * 0.5f - 3f; pz += 10.5f)
                for (float px = x - w * 0.5f + 2.4f; px < x + w * 0.5f - 2f; px += 3.4f)
                {
                    if (rng.NextDouble() < 0.45) { m.Items.Add(new PlanItem(PlanProp.Car, px, pz, rng.Next(-3, 4) + (rng.Next(2) * 180))); continue; }
                    // 빈칸 넷에 하나쯤에는 버리고 간 것: 가방 더미, 막아 둔 가로대, 인형 더미, 살림을 차린 천막
                    var (kind, yaw, r) = spare.Next(36) switch
                    {
                        0 or 1 => (PlanProp.Boxes, 20, 0.4f), 2 or 3 => (PlanProp.Barrier, 0, 0.8f), 4 => (PlanProp.DollPile, 90, 1f), 5 => (PlanProp.Tent, 0, 0.9f),
                        6 => (PlanProp.LuggageCart, 8, 0.9f), 7 => (PlanProp.Dumpster, 90, 0.7f), 8 => (PlanProp.Sandbags, 0, 0.8f), _ => (PlanProp.Bed, 0, -1f),
                    };
                    if (r > 0f && Free(m, px, pz, r, true)) Put(m, kind, yaw, px, pz);
                }
        }

        /// <summary>컨테이너 적치장: 세로로 붙인 줄 사이마다 골목.</summary>
        internal static void Stacks(MapPlan m, Random rng, float x0, float z0, float x1, float z1)
        {
            // 빈칸의 하역 흔적은 난수를 따로 쓴다 (컨테이너 줄과 그 뒤의 자리가 바뀌지 않게)
            var spare = new Random((int)(x0 * 7f + z0 * 13f));
            // 세 줄 세 칸마다 골목 어귀에 등 하나: 밤에도 어느 골목인지 알아본다
            for (float z = z0 + 9.5f; z < z1 - 3f; z += 33f)
                for (float x = x0 + 12f; x < x1 - 6f; x += 37.5f) if (Free(m, x, z, 0.5f, true)) m.Lamps.Add(new PlanPoint(x, z));
            for (float z = z0 + 4f; z < z1 - 3f; z += 11f)
            {
                if (z + 11f < z1 - 3f) Mark(m, MarkLook.Yellow, x0, z + 5.42f, x1, z + 5.58f);   // 지게차가 다니던 길
                for (float x = x0 + 2f; x < x1 - 8f; x += 12.5f)
                {
                    int n = rng.Next(1, 4);
                    for (int i = 0; i < n; i++)
                        m.Items.Add(new PlanItem(rng.Next(3) == 0 ? PlanProp.ContainerStack : PlanProp.Container, x + i * 2.6f, z, 0));
                    if (n == 3) continue;
                    float ex = x + n * 2.6f + 0.5f;
                    void Odd(PlanProp k, float yaw, float dx, float dz, float r) { if (Free(m, ex + dx, z + dz, r, true)) Put(m, k, yaw, ex + dx, z + dz); }
                    switch (spare.Next(7))
                    {
                        case 0: Odd(PlanProp.PalletStack, 0, 0.4f, 1.8f, 0f); Odd(PlanProp.PalletStack, 8, 0.4f, -1.4f, 0f); break;
                        case 1: Odd(PlanProp.Forklift, 200, 0.8f, 0, 0.6f); break;
                        case 2: Odd(PlanProp.Boxes, 10, 0.6f, 1.4f, 0f); Odd(PlanProp.Boxes, 40, 0.9f, -0.8f, 0f); break;
                        case 3: Odd(PlanProp.Sandbags, 0, 1.2f, -2.4f, 0.6f); Odd(PlanProp.Campfire, 0, 1, 0.6f, 0f); break;   // 누가 숨어 지내던 틈
                        case 4: Odd(PlanProp.DollPile, 80, 1.6f, 0, 1f); break;
                        case 5: Odd(PlanProp.CableReel, 0, 0.6f, 1.6f, 0f); Odd(PlanProp.Generator, 90, 0.8f, -1.2f, 0.2f); break;
                    }
                }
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
