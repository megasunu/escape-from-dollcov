using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 인형들이 싸우고 지나간 흔적. 자리는 <see cref="ScarRules"/>, 모양은 <see cref="ScarPaint"/> 가 정한다.
    /// 바닥의 것은 길과 바닥의 그물(<see cref="LayGround"/>)에 함께 담겨 그 그리는 차례와 가까운 칸만 그리는 틀을 따르고,
    /// 벽의 것은 벽의 그물에 담겨 벽이 비치거나 숨을 때 함께 숨는다. 충돌체가 없고 지도의 난수를 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        ScarPaint m_ScarPaint;

        ScarRules Scars => ScarRules.Of(Map.Plan, Map.Layout, Map.Id);

        /// <summary>한 칸의 바닥에 남은 흔적을 바닥 꾸밈의 붓에 담는다.</summary>
        IEnumerable<int> ScarGround(Bounds box)
        {
            m_ScarPaint ??= new ScarPaint(Map.Plan, Scars, TintsOfGround(), Snowy);
            // 이 칸에 이미 있는 그물에 얹는다 (흙, 포장, 찻길의 차례로 고른다)
            var into = GroundSurf.Dirt;
            foreach (var s in new[] { GroundSurf.Dirt, GroundSurf.Concrete, GroundSurf.Asphalt, GroundSurf.Wood }) if (m_GroundPen.Parts[(int)s].Any) { into = s; break; }
            return m_ScarPaint.Draw(m_GroundPen, into, box.min.x, box.min.z, box.max.x, box.max.z);
        }

        /// <summary>벽 한 토막의 탄흔과 그을음. 벽 장식을 단 바로 뒤에 부른다 (pen 은 벽의 겉면에 맞춰 둔 것).</summary>
        void ScarWall(FacadeWall w, PlanWall line, float from, float to, float side, List<FacadeMark> marks, FacadePen pen, WallStyle st)
        {
            var scars = Scars.OnWall(w, line, from, to, side, marks);
            if (scars.Count > 0) ScarPaint.Wall(pen, scars, new Tint(st.Body.r, st.Body.g, st.Body.b), w.Of.Look);
        }

        /// <summary>구덩이와 불탄 자리에는 긴 풀이 나지 않는다. 풀밭을 깔기 전에 부른다.</summary>
        void KeepScarsClear()
        {
            if (Map.Plan == null || !Surfaces.Available || !Application.isPlaying) return;
            foreach (var s in Scars.Sites)
                if (Scars.Ground.TopAt(s.X, s.Z) == GroundPaint.Top.Bare)
                    m_Worn.Add(new Vector3(s.X, s.Kind == ScarKind.Blast || s.Kind == ScarKind.Burn ? 1.7f : 1.1f, s.Z));
        }
    }
}
