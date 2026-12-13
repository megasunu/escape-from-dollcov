using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>걸어 다니는 은신처에서 방 하나가 놓인 자리 (미터, 위에서 본 x·z 평면).</summary>
    public sealed class RoomPlot
    {
        public RoomDefinition Room;
        /// <summary>방 바닥의 가장 작은 x·z 모서리.</summary>
        public float X, Z;
        /// <summary>x 방향 너비, z 방향 깊이.</summary>
        public float W, D;
        /// <summary>복도 북쪽(+z)에 있는 방이면 참. 문은 복도 쪽 벽에 난다.</summary>
        public bool North;
        /// <summary>문 가운데의 x 좌표.</summary>
        public float DoorX => X + W * 0.5f;
        /// <summary>복도와 맞닿은 벽의 z 좌표.</summary>
        public float DoorZ => North ? Z : Z + D;
        /// <summary>문에서 방 안쪽을 향하는 z 방향 (+1 또는 -1).</summary>
        public float Inward => North ? 1f : -1f;

        public bool Contains(float x, float z) => x > X && x < X + W && z > Z && z < Z + D;
    }

    /// <summary>시설 자리 하나.</summary>
    public sealed class StationPlot
    {
        public StationType Type;
        public float X, Z;
        /// <summary>작업 마당 북쪽 벽에 붙어 있으면 참 (남쪽을 바라본다).</summary>
        public bool North;
    }

    /// <summary>층 하나의 배치.</summary>
    public sealed class FloorPlan
    {
        public Floor Floor;
        /// <summary>높이 순서: 지하 -1, 1층 0, 2층 1, 3층 2, 옥상 3.</summary>
        public int Level;
        public readonly List<RoomPlot> Rooms = new List<RoomPlot>();
        public readonly List<StationPlot> Stations = new List<StationPlot>();
        /// <summary>복도: x 는 계단이 끝나는 곳부터 끝까지, z 는 가운데 띠.</summary>
        public float CorridorX0, CorridorX1;
        /// <summary>작업 마당 (시설 자리). 없으면 HallX1 == HallX0.</summary>
        public float HallX0, HallX1;
        /// <summary>위·아래층 (없으면 null).</summary>
        public Floor? Up, Down;
        /// <summary>층 전체가 차지하는 범위.</summary>
        public float MinX, MaxX, MinZ, MaxZ;

        public bool HasHall => HallX1 > HallX0;

        public RoomPlot PlotOf(string roomId)
        {
            foreach (var r in Rooms) if (r.Room.Id == roomId) return r;
            return null;
        }

        public RoomPlot RoomAt(float x, float z)
        {
            foreach (var r in Rooms) if (r.Contains(x, z)) return r;
            return null;
        }
    }

    /// <summary>
    /// 은신처 층 배치. 방 목록만 보고 정하므로 방이 늘거나 모드로 바뀌어도 그대로 동작한다.
    /// 층마다 서쪽(x = 0) 끝에 계단이 있고, 동쪽으로 복도가 뻗으며, 방은 복도 양쪽에 차례로 붙는다.
    /// 시설은 가장 아래가 아닌 1층(없으면 첫 층) 복도 끝의 작업 마당에 줄지어 선다.
    /// </summary>
    public static class HideoutLayout
    {
        /// <summary>가구 칸 한 칸의 크기 (미터).</summary>
        public const float Cell = 1f;
        /// <summary>가구 칸과 벽 사이 걸어 다닐 수 있는 띠.</summary>
        public const float Pad = 0.8f;
        /// <summary>벽 두께 (이웃한 방 사이 틈).</summary>
        public const float Wall = 0.2f;
        public const float CorridorWidth = 2.6f;
        /// <summary>계단칸 길이 (x 방향).</summary>
        public const float StairLength = 4.6f;
        public const float DoorWidth = 1.4f;
        /// <summary>시설 사이 간격.</summary>
        public const float StationSpacing = 2.8f;
        /// <summary>작업 마당의 z 방향 깊이.</summary>
        public const float HallDepth = 8f;
        public const float FloorHeight = 3f;

        public static int LevelOf(Floor f)
        {
            switch (f)
            {
                case Floor.Basement: return -1;
                case Floor.Second: return 1;
                case Floor.Third: return 2;
                case Floor.Roof: return 3;
                default: return 0;
            }
        }

        /// <summary>방이 하나라도 있는 층 (1층은 늘 있다), 아래층부터.</summary>
        public static List<Floor> Floors(IReadOnlyList<RoomDefinition> rooms)
        {
            var set = new List<Floor> { Floor.Ground };
            foreach (var r in rooms) if (!set.Contains(r.Floor)) set.Add(r.Floor);
            set.Sort((a, b) => LevelOf(a).CompareTo(LevelOf(b)));
            return set;
        }

        /// <summary>층 하나의 배치. stations 는 1층에만 놓인다.</summary>
        public static FloorPlan Plan(Floor floor, IReadOnlyList<RoomDefinition> rooms, IReadOnlyList<StationType> stations)
        {
            var floors = Floors(rooms);
            int idx = floors.IndexOf(floor);
            var plan = new FloorPlan { Floor = floor, Level = LevelOf(floor) };
            if (idx < 0) { floors.Add(floor); floors.Sort((a, b) => LevelOf(a).CompareTo(LevelOf(b))); idx = floors.IndexOf(floor); }
            if (idx > 0) plan.Down = floors[idx - 1];
            if (idx < floors.Count - 1) plan.Up = floors[idx + 1];

            // 복도 양쪽에 차례로: 지금 덜 뻗은 쪽에 붙인다
            float half = CorridorWidth * 0.5f;
            float north = StairLength, south = StairLength;
            foreach (var r in rooms)
            {
                if (r.Floor != floor) continue;
                float w = System.Math.Max(1, r.Width) * Cell + 2 * Pad;
                float d = System.Math.Max(1, r.Height) * Cell + 2 * Pad;
                bool n = north <= south;
                var p = new RoomPlot { Room = r, W = w, D = d, North = n };
                if (n) { p.X = north; p.Z = half; north += w + Wall; }
                else { p.X = south; p.Z = -half - d; south += w + Wall; }
                plan.Rooms.Add(p);
            }
            float end = System.Math.Max(north, south);
            if (end < StairLength + 4f) end = StairLength + 4f;
            plan.CorridorX0 = StairLength;
            plan.CorridorX1 = end;

            float minZ = -half, maxZ = half;
            foreach (var p in plan.Rooms)
            {
                if (p.Z < minZ) minZ = p.Z;
                if (p.Z + p.D > maxZ) maxZ = p.Z + p.D;
            }

            plan.HallX0 = plan.HallX1 = end;
            if (floor == Floor.Ground && stations != null && stations.Count > 0)
            {
                int perSide = (stations.Count + 1) / 2;
                float len = System.Math.Max(6f, perSide * StationSpacing + 1.2f);
                plan.HallX0 = end;
                plan.HallX1 = end + len;
                float hz = HallDepth * 0.5f;
                for (int i = 0; i < stations.Count; i++)
                {
                    bool n = i % 2 == 0;
                    int col = i / 2;
                    plan.Stations.Add(new StationPlot
                    {
                        Type = stations[i], North = n,
                        X = end + 0.6f + StationSpacing * (col + 0.5f),
                        Z = n ? hz - 1f : -hz + 1f,
                    });
                }
                if (hz > maxZ) maxZ = hz;
                if (-hz < minZ) minZ = -hz;
            }
            plan.MinX = 0f;
            plan.MaxX = plan.HasHall ? plan.HallX1 : plan.CorridorX1;
            plan.MinZ = minZ;
            plan.MaxZ = maxZ;
            return plan;
        }

        /// <summary>
        /// 가구 칸 (gx, gy) 에서 w × h 칸을 차지한 물건의 바닥 가운데 (x, z).
        /// gx 는 +x 쪽으로, gy 는 방 안쪽 벽(복도 반대편)에서 문 쪽으로 늘어난다.
        /// </summary>
        public static void CellCenter(RoomPlot r, int gx, int gy, int w, int h, out float x, out float z)
        {
            x = r.X + Pad + (gx + w * 0.5f) * Cell;
            float back = r.North ? r.Z + r.D - Pad : r.Z + Pad;
            float off = (gy + h * 0.5f) * Cell;
            z = r.North ? back - off : back + off;
        }

        /// <summary>문 안쪽 걸어 다니는 띠 위, 문을 막지 않는 자리 (동료가 서는 곳).</summary>
        public static void StandSpot(RoomPlot r, int index, out float x, out float z)
        {
            float side = (DoorWidth * 0.5f + 0.5f) + 0.8f * (index / 2);
            x = r.DoorX + (index % 2 == 0 ? side : -side);
            float lo = r.X + 0.4f, hi = r.X + r.W - 0.4f;
            if (x < lo) x = lo;
            if (x > hi) x = hi;
            z = r.DoorZ + r.Inward * Pad * 0.5f;
        }

        /// <summary>시설 앞, 동료 인형이 서는 자리.</summary>
        public static void KeeperSpot(StationPlot s, out float x, out float z)
        {
            x = s.X + 1.0f;
            z = s.Z + (s.North ? -1.1f : 1.1f);
        }

        /// <summary>층에 들어설 때 서는 곳: 위에서 내려왔으면 올라가는 계단 앞, 아래에서 올라왔으면 내려가는 계단 앞, 처음이면 복도 입구.</summary>
        public static void Arrival(FloorPlan plan, Floor? from, out float x, out float z)
        {
            x = StairLength + 0.8f;
            z = 0f;
            if (from == null) return;
            bool cameFromBelow = LevelOf(from.Value) < plan.Level;
            z = cameFromBelow ? -CorridorWidth * 0.25f : CorridorWidth * 0.25f;
        }
    }
}
