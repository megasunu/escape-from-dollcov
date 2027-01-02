using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 마당 담과 허물어진 벽을 그물에 담는 곳. 어떤 담인지는 <see cref="YardWalls"/>, 모양은 <see cref="YardWallForms"/> 에 있다.
    /// 몸은 소품 그물에 칸마다 합치고, 풀과 기댄 물건 같은 잔손질은 작은 살림의 그물에 섞어 주인공 둘레에서만 그린다. 충돌체는 부르는 쪽이 예전 그대로 놓는다.
    /// </summary>
    public partial class RaidWorld
    {
        YardWalls m_YardWalls;
        /// <summary>담 하나를 담았다가 소품이나 살림의 그물로 옮기는 그릇. 담마다 새로 만들지 않는다.</summary>
        readonly LandMesh m_WallMesh = new LandMesh();

        YardWall YardWallOf(PlanItem i)
        {
            if (Map.Plan == null) return new YardWall { Zone = Map.Layout, Look = YardWalls.LooksOf(Map.Layout)[0], Left = YardEnd.Free, Right = YardEnd.Free };
            return (m_YardWalls ??= new YardWalls(Map.Plan, Map.Layout, Scars))[i];
        }

        /// <summary>담의 겉면 (총알 소리와 파편).</summary>
        Surf YardWallSurf(PlanItem i)
        {
            var look = YardWallOf(i).Look;
            return YardWallForms.Soft(look) ? Surf.Dirt : s_LandSurfs[(int)YardWallForms.SurfOf(look)];
        }

        void BuildYardWall(PlanItem i, Fr f)
        {
            if (!Surfaces.Available)
            {
                // 질감 셰이더가 없으면 소품 그물이 그물을 받지 못한다
                m_Kit.Box(f.W(0, 0.69f, 0), new Vector3(4f, 1.38f, 0.28f), f.R, m_Look.Concrete, Surf.Concrete);
                return;
            }
            var wall = YardWallOf(i); var m = m_WallMesh.Clear();
            if (m_YardWalls != null) m_YardWalls.Body(i, m); else YardWallForms.Body(wall, m);
            Pour(m, f.P, f.R);
        }

        /// <summary>가까이에서만 보이는 잔손질. 작은 살림의 칸을 만들 때 부른다.</summary>
        void TrimYardWall(PlanItem i)
        {
            if (i.Kind != PlanProp.GardenWall) return;
            var p = new Vector3(i.X, 0f, i.Z);
            var wall = YardWallOf(i); var m = m_WallMesh.Clear();
            if (m_YardWalls != null) m_YardWalls.Trim(i, m); else YardWallForms.Trim(wall, m);
            m_Bits.At(p);
            if (m[LandSurf.Plaster] != null) m_Bits.Into(Surf.Plaster, 0f)?.Add(m[LandSurf.Plaster], p, Quaternion.Euler(0, i.Yaw, 0));
        }

        /// <summary>허물어진 벽: 모습이 같은 것끼리 그물을 나눠 쓰고, 멀면 간단한 그물로 바꾼다.</summary>
        void HangRuin(Transform g, Fr f, int v)
        {
            var zone = LayoutAt(f.P);
            HangLand(((int)PlanProp.BrokenWall * 16 + (int)zone) * 8 + v, "허물어진 벽", (m, far) => YardWallForms.Ruin(zone, v, m, far), g, Vector3.zero, f.P, 2.5f);
        }
    }
}
