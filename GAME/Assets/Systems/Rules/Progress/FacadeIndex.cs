using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>설계도에서 바깥벽 한 토막의 둘레를 알아낸다: 문과 모서리, 칸막이가 닿는 자리, 벽 앞의 상자와 물건, 골목의 너비.</summary>
    public sealed class FacadeIndex
    {
        const float Strip = 16f;
        static FacadeIndex s_Last;
        static MapPlan s_For;

        readonly MapPlan m_Plan;
        readonly Dictionary<int, List<(float x, float z, float r, float h, bool crate)>> m_Things = new Dictionary<int, List<(float, float, float, float, bool)>>();

        /// <summary>같은 설계도면 앞서 만든 것을 돌려준다.</summary>
        public static FacadeIndex Of(MapPlan plan)
        {
            if (s_For != plan) { s_Last = new FacadeIndex(plan); s_For = plan; }
            return s_Last;
        }

        public FacadeIndex(MapPlan plan)
        {
            m_Plan = plan;
            foreach (var c in plan.Crates) Put(c.X, c.Z, 0.7f, 1.5f, true);
            foreach (var p in plan.CacheSpots) Put(p.X, p.Z, 0.7f, 1.5f, true);
            foreach (var p in plan.RescueSpots) Put(p.X, p.Z, 0.7f, 1.5f, true);
            foreach (var i in plan.Items)
            {
                var (w, h, d) = PlanItem.SizeOf(i.Kind);
                if (h >= 0.5f) Put(i.X, i.Z, Math.Max(w, d) * 0.5f, h, false);
            }
        }

        void Put(float x, float z, float r, float h, bool crate)
        {
            int k = (int)Math.Floor(x / Strip);
            if (!m_Things.TryGetValue(k, out var l)) m_Things[k] = l = new List<(float, float, float, float, bool)>();
            l.Add((x, z, r, h, crate));
        }

        /// <summary>side 는 게임에서 벽의 오른쪽이 밖이면 +1 (RaidWorld.BuildPlanBuilding 과 같다).</summary>
        public FacadeWall Wall(PlanBuilding b, PlanWall wall, float from, float to, float side, int windows, MapLayout place, bool snow)
        {
            float mid = (from + to) * 0.5f, len = to - from;
            var w = new FacadeWall { Of = b, Place = place, Snow = snow, Len = len, Height = b.Height, Windows = windows };
            bool doorFrom = from > Math.Min(wall.From, wall.To) + 0.01f, doorTo = to < Math.Max(wall.From, wall.To) - 0.01f;
            w.DoorLeft = side > 0f ? doorFrom : doorTo;
            w.DoorRight = side > 0f ? doorTo : doorFrom;
            // 바깥쪽: 벽의 줄에서 어느 쪽으로 나가는지
            float outward = wall.AlongX ? (wall.Line < (b.Z0 + b.Z1) * 0.5f ? -1f : 1f) : wall.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f;
            (float u, float off) Local(float x, float z) => wall.AlongX ? (side * (x - mid), (z - wall.Line) * outward) : (side * (z - mid), (x - wall.Line) * outward);
            foreach (var i in b.Walls)
            {
                if (i.Outer) continue;
                w.Blind.Add(i.AlongX ? Local(i.From, i.Line) : Local(i.Line, i.From));
                w.Blind.Add(i.AlongX ? Local(i.To, i.Line) : Local(i.Line, i.To));
            }
            float x0 = wall.AlongX ? from : wall.Line, x1 = wall.AlongX ? to : wall.Line;
            for (int k = (int)Math.Floor((x0 - 8f) / Strip); k <= (int)Math.Floor((x1 + 8f) / Strip); k++)
            {
                if (!m_Things.TryGetValue(k, out var l)) continue;
                foreach (var t in l)
                {
                    var (u, off) = Local(t.x, t.z);
                    if (off < 0f || off > t.r + (t.crate ? 1.6f : 0.6f) || Math.Abs(u) > len * 0.5f + t.r + 1f) continue;
                    // 상자 위로는 벽 끝까지 비우고, 다른 물건 뒤로는 그 물건의 키까지만 비운다
                    w.Taken.Add(new FacadeRect(u - t.r - (t.crate ? 0.5f : 0.05f), 0f, u + t.r + (t.crate ? 0.5f : 0.05f), t.crate ? b.Height : t.h + 0.05f));
                }
            }
            foreach (var o in m_Plan.Buildings)
            {
                if (o == b) continue;
                float gap = wall.AlongX ? (outward > 0f ? o.Z0 - wall.Line : wall.Line - o.Z1) : outward > 0f ? o.X0 - wall.Line : wall.Line - o.X1;
                bool faces = wall.AlongX ? o.X0 < to && o.X1 > from : o.Z0 < to && o.Z1 > from;
                if (faces && gap > -0.5f) w.Room = Math.Min(w.Room, Math.Max(0f, gap - PlanBuilding.WallThickness));
            }
            return w;
        }
    }
}
