using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 무리의 진지와 정예의 은거지에 놓인 살림. 자리는 <see cref="CampRules"/>, 모양은 <see cref="CampPaint"/> 가 정한다.
    /// 그 판에 적이 나오는지와 상관없이 늘 같은 자리에 있다. 바닥의 것은 길과 바닥의 그물에, 벽의 것은 벽의 그물에 담겨
    /// 그리는 횟수를 늘리지 않는다. 충돌체가 없고 지도의 난수를 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        CampPaint m_CampPaint;

        CampRules CampSites => CampRules.Of(Map.Plan, Map.Layout, Map.Id);

        /// <summary>한 칸의 진지를 바닥 꾸밈의 붓에 담는다. 그 칸에 이미 있는 그물에 얹는다.</summary>
        IEnumerable<int> CampGround(Bounds box)
        {
            m_CampPaint ??= new CampPaint(Map.Plan, CampSites, Scars.Ground, Snowy)
            {
                Blocked = (x, z, r) => m_Props.Exists(q => (q.x - x) * (q.x - x) + (q.y - z) * (q.y - z) < (Mathf.Min(q.z, 1.1f) + r * 0.7f) * (Mathf.Min(q.z, 1.1f) + r * 0.7f)),
            };
            var into = GroundSurf.Dirt;
            foreach (var s in new[] { GroundSurf.Dirt, GroundSurf.Concrete, GroundSurf.Asphalt, GroundSurf.Wood }) if (m_GroundPen.Parts[(int)s].Any) { into = s; break; }
            return m_CampPaint.Draw(m_GroundPen, into, box.min.x, box.min.z, box.max.x, box.max.z);
        }

        /// <summary>진지 곁 바깥벽의 표식과 늘어뜨린 천. 벽의 흔적을 남긴 바로 뒤에 부른다.</summary>
        void CampWall(FacadeWall w, PlanWall line, float from, float to, float side, List<FacadeMark> marks, FacadePen pen, WallStyle st)
        {
            var l = CampSites.OnWall(w, line, from, to, side, marks);
            if (l.Count > 0) CampPaint.Wall(pen, l, new Tint(st.Body.r, st.Body.g, st.Body.b));
        }

        /// <summary>진지에는 긴 풀이 나지 않는다. 풀밭을 깔기 전에 부른다.</summary>
        void KeepCampsClear()
        {
            if (Map.Plan == null || !Surfaces.Available || !Application.isPlaying) return;
            foreach (var s in CampSites.Sites)
                if (!s.Indoors) foreach (var p in s.Pieces) m_Worn.Add(new Vector3(p.X, p.Radius + 0.35f, p.Z));
        }

        /// <summary>작은 살림이 진지의 것과 겹치지 않게 자리를 맡는다.</summary>
        void KeepCampsBusy()
        {
            foreach (var s in CampSites.Sites) foreach (var p in s.Pieces) Busy(p.X, p.Z, p.Radius * 0.85f);
        }
    }
}
