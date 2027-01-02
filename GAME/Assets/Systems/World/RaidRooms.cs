using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 50~200제곱미터인 방의 바닥과 벽 앞. 자리는 <see cref="RoomDress"/>, 모양은 <see cref="CampPaint"/> 의 Rooms 가 정한다.
    /// 길과 바닥의 그물에 담겨 그리는 횟수가 늘지 않고, 주인공이 다가가는 칸의 건물부터 방 하나씩 나눠 셈한다. 충돌체가 없고 지도의 난수를 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        RoomDress m_RoomDress;
        CampPaint m_RoomPaint;
        readonly HashSet<PlanBuilding> m_RoomsKept = new HashSet<PlanBuilding>();

        /// <summary>건물의 방 꾸밈을 정하고 작은 살림이 그 위에 놓이지 않게 자리를 맡는다. 먼저 놓인 살림과 겹치는 것은 뺀다.</summary>
        IEnumerable<int> KeepRooms(PlanBuilding b)
        {
            if (m_RoomsKept.Contains(b)) yield break;
            m_RoomDress ??= new RoomDress(Map.Plan, Map.Layout, Map.Id, Painter, CampSites, Scars);
            foreach (int k in m_RoomDress.Lay(b)) yield return k;
            foreach (var s in m_RoomDress.Of(b))
            {
                s.Pieces.RemoveAll(p => !p.Flat && (IsBusy(p.X, p.Z, p.Radius * 0.55f) || m_Props.Exists(q => { float r = Mathf.Min(q.z, 1.1f) + p.Radius * 0.7f; return (q.x - p.X) * (q.x - p.X) + (q.y - p.Z) * (q.y - p.Z) < r * r; })));
                foreach (var p in s.Pieces) if (!p.Flat) Busy(p.X, p.Z, p.Radius * 0.85f);
                yield return 1;
            }
            m_RoomsKept.Add(b);
        }

        /// <summary>한 칸에 드는 방의 꾸밈을 바닥 꾸밈의 붓에 담는다.</summary>
        IEnumerable<int> RoomGround(Bounds box)
        {
            foreach (var b in Map.Plan.Buildings)
            {
                if (b.X0 >= box.max.x || b.X1 <= box.min.x || b.Z0 >= box.max.z || b.Z1 <= box.min.z) continue;
                foreach (int k in KeepRooms(b)) yield return k;
                // 지붕 밑에는 눈이 쌓이지 않는다
                m_RoomPaint ??= new CampPaint(Map.Plan, CampSites, Scars.Ground, false);
                foreach (int k in m_RoomPaint.Rooms(m_GroundPen, m_RoomDress.Of(b), box.min.x, box.min.z, box.max.x, box.max.z)) yield return k;
            }
        }
    }
}
