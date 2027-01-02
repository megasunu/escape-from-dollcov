using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 길과 바닥의 가까운 모습: 갈라지고 때운 찻길, 맨홀과 배수구, 바랜 선, 보도블록, 바퀴 자국, 방마다 다른 바닥재.
    /// 무엇을 어디에 얼마나 높이 놓을지는 <see cref="GroundPaint"/> 가 정하고 여기서는 그물에 담기만 한다.
    /// 50m 칸마다 겉면 종류별 그물 하나로 합쳐, 작은 살림(RaidClutter)과 같은 틀로 주인공이 다가가는 칸부터 만든다.
    /// 충돌체와 발소리의 재질은 밑에 깔린 바닥의 것 그대로다.
    /// </summary>
    public partial class RaidWorld
    {
        static readonly Surf[] s_GroundSurfs = { Surf.Asphalt, Surf.Concrete, Surf.Dirt, Surf.Wood };

        static readonly int s_GroundThin = Shader.PropertyToID("_GroundThin");

        /// <summary>전역 값이라 지도를 떠나면 비운다: 은신처와 다음 지도가 앞 지도의 포장 빛깔을 물려받지 않게.</summary>
        void ClearThin() { if (Current == this || Current == null) Shader.SetGlobalVector(s_GroundThin, Vector4.zero); }

        GroundPaint m_GroundPaint;
        GroundPen m_GroundPen;

        sealed class GroundPen : IGroundPen
        {
            public readonly FieldMesh[] Parts = { new FieldMesh(), new FieldMesh(), new FieldMesh(), new FieldMesh() };
            public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex)
                => Parts[(int)s].Vert(new Vector3(x, y, z), new Vector3(nx, ny, nz), new Color(c.R, c.G, c.B), tex);
            public void Face(GroundSurf s, int a, int b, int c) => Parts[(int)s].Face(a, b, c);
        }

        /// <summary>땅과 땅의 경계에 얹는 풀과 흙 띠: 들판의 땅 빛깔과 같은 그물에 담아 그리는 횟수를 늘리지 않는다.</summary>
        sealed class FringePen : IGroundPen
        {
            public FieldMesh To;
            public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex) => To.Vert(new Vector3(x, y, z), new Vector3(nx, ny, nz), new Color(c.R, c.G, c.B), tex);
            public void Face(GroundSurf s, int a, int b, int c) => To.Face(a, b, c);
        }
        readonly FringePen m_FringePen = new FringePen();

        GroundPaint Painter => m_GroundPaint ??= new GroundPaint(Map.Plan, Map.Layout, TintsOfGround());

        /// <summary>한 칸의 경계 띠를 땅 빛깔 그물에 더한다.</summary>
        IEnumerable<float> LayFringe(ClutterStore store, int cell)
        {
            var box = PropKit.CellBounds(cell);
            m_FringePen.To = store.Field;
            foreach (int _ in Painter.Fringe(m_FringePen, box.min.x, box.min.z, box.max.x, box.max.z)) yield return 0.95f;
        }

        GroundTints TintsOfGround()
        {
            Tint T(Color c) => new Tint(c.r, c.g, c.b);
            return new GroundTints { Grass = T(m_Look.Grass), Asphalt = T(m_Look.Asphalt), Dirt = T(m_Look.Dirt), Concrete = T(m_Look.Concrete), Pier = T(m_Look.Pier) };
        }

        /// <summary>한 칸의 길과 바닥 (진행 정도 0~1).</summary>
        IEnumerable<float> LayGround(int cell, Transform root)
        {
            if (m_GroundPen == null)
            {
                m_GroundPen = new GroundPen();
                // 포장의 가는 줄눈은 멀어질수록 이 바탕빛으로 옅어진다 (DollcovSurface 의 _GroundThin)
                var far = QualitySettings.activeColorSpace == ColorSpace.Linear ? m_Look.Pier.linear : m_Look.Pier;
                Shader.SetGlobalVector(s_GroundThin, new Vector4(far.r, far.g, far.b, 1f));
                yield return 0.05f;
            }
            var box = PropKit.CellBounds(cell);
            foreach (int _ in Painter.Draw(m_GroundPen, box.min.x, box.min.z, box.max.x, box.max.z)) yield return 0.5f;
            foreach (int _ in ScarGround(box)) yield return 0.7f;
            foreach (int _ in CampGround(box)) yield return 0.75f;
            foreach (int _ in RoomGround(box)) yield return 0.77f;
            foreach (var (x, z) in m_GroundPaint.Lids) LiveLid(x, z);
            m_GroundPaint.Lids.Clear();
            for (int i = 0; i < s_GroundSurfs.Length; i++)
            {
                var mesh = m_GroundPen.Parts[i].Bake("길과 바닥", true);
                if (mesh == null) continue;
                m_Meshes.Add(mesh);
                PropKit.Hang(mesh, root, s_GroundSurfs[i], false, false, 2);
                yield return 0.8f;
            }
        }
    }
}
