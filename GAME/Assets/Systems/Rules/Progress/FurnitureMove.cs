using System;
using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 걸어 다니는 은신처에서 가구와 유물을 집어 옮기는 규칙. 자리는 거처 화면과 같은 방 격자(칸과 돌림)를 그대로 쓴다.
    /// 옮기는 동안에도 물건은 격자의 제자리에 남아 있고, 놓을 때 한 번에 바뀐다 (도중에 꺼져도 잃지 않는다).
    /// </summary>
    public static class FurnitureMove
    {
        public enum Result
        {
            Ok,
            /// <summary>되찾은 방 안이 아니거나 방에 들어가지 않는다 (벽).</summary>
            OutOfRoom,
            /// <summary>다른 가구와 겹친다.</summary>
            Overlap,
            /// <summary>문 앞을 막는다.</summary>
            BlocksDoor,
            /// <summary>걸어갈 수 있던 자리가 끊긴다.</summary>
            BlocksPath,
            /// <summary>사람이 서 있다.</summary>
            Occupied,
        }

        public static readonly string[] ResultText =
        {
            "놓을 수 있습니다", "방 안에만 놓을 수 있습니다", "다른 가구와 겹칩니다", "문 앞을 막습니다", "지나갈 길을 막습니다", "누가 서 있는 자리입니다",
        };

        /// <summary>집을 수 있는 거리 (가구 자리의 가장자리까지).</summary>
        public const float Reach = 0.9f;
        /// <summary>문 가운데에서 옆으로 이만큼, 안쪽으로 이만큼은 비워 둔다.</summary>
        public const float DoorSide = 0.45f, DoorDeep = 1.5f;
        /// <summary>가구 모양은 칸보다 사방이 이만큼 작다.</summary>
        const float Inset = 0.06f;
        const float Cell = 0.1f;
        const float Body = RoamArea.Body;

        /// <summary>가구가 차지한 칸의 네모 (미터).</summary>
        public static RoamRect Footprint(RoomPlot r, int gx, int gy, int w, int h)
        {
            HideoutLayout.CellCenter(r, gx, gy, w, h, out float x, out float z);
            float hw = w * HideoutLayout.Cell * 0.5f, hd = h * HideoutLayout.Cell * 0.5f;
            return new RoamRect(x - hw, z - hd, x + hw, z + hd);
        }

        public static RoamRect Footprint(RoomPlot r, ItemInstance it) => Footprint(r, it.X, it.Y, it.Width, it.Height);

        static RoamRect Shape(RoamRect f) => new RoamRect(f.X0 + Inset, f.Z0 + Inset, f.X1 - Inset, f.Z1 - Inset);

        static void SizeOf(ItemDefinition d, bool rotated, out int w, out int h)
        {
            w = rotated ? d.Height : d.Width;
            h = rotated ? d.Width : d.Height;
        }

        /// <summary>가구가 바라보는 쪽: 그대로면 문 쪽, 돌렸으면 옆 벽을 등지고 방 가운데 쪽.</summary>
        public static void Facing(RoomPlot r, float centerX, bool rotated, out float dx, out float dz)
        {
            dx = !rotated ? 0f : centerX <= r.DoorX + 0.001f ? 1f : -1f;
            dz = rotated ? 0f : -r.Inward;
        }

        /// <summary>(x, z) 에서 (dirX, dirZ) 를 보고 섰을 때 집을 물건 (없으면 null). 발밑의 깔개는 앞에 다른 것이 없을 때만 고른다.</summary>
        public static ItemInstance Pick(RoomPlot r, GridInventory grid, float x, float z, float dirX, float dirZ)
        {
            if (grid == null) return null;
            ItemInstance best = null;
            float bestScore = float.MaxValue;
            foreach (var it in grid.Items)
            {
                if (!DwellingLogic.Placeable(it.Def)) continue;
                var f = Footprint(r, it);
                float dx = Math.Max(f.X0, Math.Min(f.X1, x)) - x, dz = Math.Max(f.Z0, Math.Min(f.Z1, z)) - z;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > Reach) continue;
                float score = 2f;
                if (d > 0.001f)
                {
                    float cos = (dx * dirX + dz * dirZ) / d;
                    if (cos < 0.5f) continue;
                    score = d + 1f - cos;
                }
                if (score < bestScore) { bestScore = score; best = it; }
            }
            return best;
        }

        /// <summary>들고 선 사람 앞의 놓일 칸. 방 가장자리에서는 방 안의 가장 가까운 칸으로 당긴다.</summary>
        public static void Target(RoomPlot r, ItemDefinition d, bool rotated, float x, float z, float dirX, float dirZ, out int gx, out int gy)
        {
            SizeOf(d, rotated, out int w, out int h);
            Ahead(w, h, x, z, dirX, dirZ, out float cx, out float cz);
            float back = r.North ? r.Z + r.D - HideoutLayout.Pad : r.Z + HideoutLayout.Pad;
            float off = r.North ? back - cz : cz - back;
            gx = Clamp((cx - r.X - HideoutLayout.Pad) / HideoutLayout.Cell - w * 0.5f, r.Room.Width - w);
            gy = Clamp(off / HideoutLayout.Cell - h * 0.5f, r.Room.Height - h);
        }

        /// <summary>몸에 닿지 않게 앞으로 내민 가구의 가운데 (w·h 는 칸 수).</summary>
        public static void Ahead(int w, int h, float x, float z, float dirX, float dirZ, out float cx, out float cz)
        {
            float half = (Math.Abs(dirX) * w + Math.Abs(dirZ) * h) * HideoutLayout.Cell * 0.5f;
            // 칸에 맞추며 반 칸까지 당겨져도 발밑에 놓이지 않을 만큼 띄운다
            float reach = Body + 0.5f + half;
            cx = x + dirX * reach;
            cz = z + dirZ * reach;
        }

        static int Clamp(float v, int max) => Math.Max(0, Math.Min(max, (int)Math.Floor(v + 0.5f)));

        /// <summary>
        /// 이 칸에 놓을 수 있는지 (사람은 따지지 않는다). grid 는 방의 격자 (아직 없으면 null).
        /// 원래 있던 칸에 그대로 내려놓는 것은 언제나 된다: 거처 화면에서 문 앞에 둔 옛 배치도 그대로 쓴다.
        /// </summary>
        public static Result Check(RoomPlot r, GridInventory grid, ItemInstance item, int gx, int gy, bool rotated)
        {
            SizeOf(item.Def, rotated, out int w, out int h);
            if (!DwellingLogic.Placeable(item.Def) || gx < 0 || gy < 0 || gx + w > r.Room.Width || gy + h > r.Room.Height) return Result.OutOfRoom;
            if (grid != null)
            {
                if (item.Owner == grid && item.X == gx && item.Y == gy && item.Rotated == rotated) return Result.Ok;
                if (!grid.CanPlace(item, gx, gy, rotated)) return Result.Overlap;
            }
            if (RoamArea.IsRug(item.Def)) return Result.Ok;
            var f = Shape(Footprint(r, gx, gy, w, h));
            float a = r.DoorZ, b = r.DoorZ + r.Inward * DoorDeep;
            if (f.X0 < r.DoorX + DoorSide && f.X1 > r.DoorX - DoorSide && f.Z0 < Math.Max(a, b) && f.Z1 > Math.Min(a, b)) return Result.BlocksDoor;

            // 문에서 걸어갈 수 있던 자리는 새 가구가 차지한 곳만 빼고 모두 그대로 이어져야 한다
            var walk = new Walk(r, grid, item);
            var before = walk.Reach(null);
            var after = walk.Reach(f);
            for (int c = 0; c < before.Length; c++)
                if (before[c] && !after[c] && walk.Clear(c, f)) return Result.BlocksPath;
            return Result.Ok;
        }

        /// <summary>그 칸에 놓으면 (x, z) 에 선 사람의 몸과 겹치는지. 깔개는 밟고 서 있어도 된다.</summary>
        public static bool Touches(RoomPlot r, ItemDefinition d, int gx, int gy, bool rotated, float x, float z)
        {
            if (RoamArea.IsRug(d)) return false;
            SizeOf(d, rotated, out int w, out int h);
            return Shape(Footprint(r, gx, gy, w, h)).Dist2(x, z) < Body * Body;
        }

        /// <summary>격자에 옮겨 놓는다 (다른 방의 격자여도 된다). 놓을 수 없으면 아무것도 바꾸지 않는다.</summary>
        public static Result Place(RoomPlot r, GridInventory grid, ItemInstance item, int gx, int gy, bool rotated)
        {
            var res = Check(r, grid, item, gx, gy, rotated);
            if (res != Result.Ok) return res;
            return grid.TryPlace(item, gx, gy, rotated) ? Result.Ok : Result.Overlap;
        }

        /// <summary>들었던 가구를 제자리에 되돌렸을 때 그 안에 서 있으면, 문에서 걸어올 수 있는 가장 가까운 자리로 비켜 선다. 비킬 일이 없으면 거짓.</summary>
        public static bool StepOut(RoomPlot r, GridInventory grid, ref float x, ref float z)
        {
            if (!r.Contains(x, z)) return false;
            var walk = new Walk(r, grid, null);
            bool stuck = false;
            foreach (var s in walk.Solids) if (s.Dist2(x, z) < Body * Body) { stuck = true; break; }
            var reach = walk.Reach(null);
            if (!stuck && walk.Near(reach, x, z, 0.3f) >= 0) return false;
            int c = walk.Near(reach, x, z, 100f);
            if (c < 0) return false;
            x = walk.CX(c);
            z = walk.CZ(c);
            return true;
        }

        /// <summary>방 안을 0.1미터 칸으로 나눈, 사람 몸이 설 수 있는 자리.</summary>
        sealed class Walk
        {
            /// <summary>충돌 여유까지 친 몸 반지름.</summary>
            const float R = Body + 0.02f;
            public readonly List<RoamRect> Solids = new List<RoamRect>();
            readonly float m_X0, m_Z0;
            readonly int m_W, m_H;
            readonly bool[] m_Open;
            readonly RoomPlot m_Room;

            public Walk(RoomPlot r, GridInventory grid, ItemInstance without)
            {
                m_Room = r;
                if (grid != null)
                    foreach (var it in grid.Items)
                        if (it != without && !RoamArea.IsRug(it.Def)) Solids.Add(Shape(Footprint(r, it)));
                const float edge = RoamArea.RoomWall + R;
                m_X0 = r.X + edge;
                m_Z0 = r.Z + edge;
                m_W = Math.Max(1, (int)((r.W - 2 * edge) / Cell + 0.001f) + 1);
                m_H = Math.Max(1, (int)((r.D - 2 * edge) / Cell + 0.001f) + 1);
                m_Open = new bool[m_W * m_H];
                for (int c = 0; c < m_Open.Length; c++)
                {
                    m_Open[c] = true;
                    foreach (var s in Solids) if (!Clear(c, s)) { m_Open[c] = false; break; }
                }
            }

            public float CX(int c) => m_X0 + c % m_W * Cell;
            public float CZ(int c) => m_Z0 + c / m_W * Cell;
            public bool Clear(int c, RoamRect s) => s.Dist2(CX(c), CZ(c)) >= R * R;

            public int Near(bool[] ok, float x, float z, float within)
            {
                int best = -1;
                float bd = within * within;
                for (int c = 0; c < ok.Length; c++)
                {
                    if (!ok[c]) continue;
                    float dx = CX(c) - x, dz = CZ(c) - z, d = dx * dx + dz * dz;
                    if (d < bd) { bd = d; best = c; }
                }
                return best;
            }

            /// <summary>문 안쪽에서 걸어갈 수 있는 칸. extra 는 더 놓아 볼 가구.</summary>
            public bool[] Reach(RoamRect? extra)
            {
                var open = m_Open;
                if (extra != null)
                {
                    open = (bool[])m_Open.Clone();
                    for (int c = 0; c < open.Length; c++) if (open[c] && !Clear(c, extra.Value)) open[c] = false;
                }
                var seen = new bool[open.Length];
                int seed = Near(open, m_Room.DoorX, m_Room.DoorZ + m_Room.Inward * 0.45f, 0.3f);
                if (seed < 0) return seen;
                var queue = new int[open.Length];
                int head = 0, tail = 0;
                queue[tail++] = seed;
                seen[seed] = true;
                while (head < tail)
                {
                    int c = queue[head++], i = c % m_W;
                    for (int d = 0; d < 4; d++)
                    {
                        int k = d == 0 ? (i > 0 ? c - 1 : -1) : d == 1 ? (i < m_W - 1 ? c + 1 : -1) : d == 2 ? c - m_W : c + m_W;
                        if (k < 0 || k >= open.Length || !open[k] || seen[k]) continue;
                        seen[k] = true;
                        queue[tail++] = k;
                    }
                }
                return seen;
            }
        }
    }
}
