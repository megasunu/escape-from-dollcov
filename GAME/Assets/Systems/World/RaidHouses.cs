using System;
using Dollcov.Core.Progress;
using UnityEngine;
// RaidWorld 에 같은 이름의 함수(손으로 짓지 않은 지도의 집)가 있어 다른 이름으로 부른다
using HouseSort = Dollcov.Core.Progress.HouseStyle;

namespace Dollcov.Game
{
    /// <summary>
    /// 보통 집과 작은 건물의 바깥: 지도마다 다른 벽의 결과 모서리, 창 둘레, 현관, 처마 끝, 벽에 기댄 것.
    /// 무엇을 어디에 두는지는 <see cref="HouseRules"/>, 모양은 <see cref="HouseShapes"/> 가 정하고 여기서는 그물에 담기만 한다.
    /// 벽·문 위·지붕의 그물에 바로 담으므로 그리는 횟수가 늘지 않고 벽이나 지붕이 숨을 때 함께 숨는다. 충돌체가 없고 지도의 난수를 쓰지 않는다.
    /// 작은 조각은 그물의 끝에 모아, 멀리서는 그것을 뺀 그물로 바꿔 건다 (<see cref="LookSwap"/>).
    /// </summary>
    public partial class RaidWorld
    {
        sealed class HouseJob
        {
            public HouseSort Style;
            public HousePaint Paint;
            public MapLayout Place;
            public int Order;
            /// <summary>모서리마다 예전의 배수관을 그대로 다는지.</summary>
            public bool Spouts => Style == HouseSort.Town || Style == HouseSort.Corner || Style == HouseSort.Barrack;
        }

        /// <summary>지금 짓는 작은 집. 큰 건물이면 null.</summary>
        HouseJob m_House;
        /// <summary>지금 열린 그물의 끝에 담을 작은 조각들 (그물을 굽기 바로 전에 부른다).</summary>
        Action m_HouseFine;
        float m_HouseReach;

        static Color Ink(Tint t) => new Color(t.R, t.G, t.B);
        static Surf SurfOf(HouseSkin s)
        {
            switch (s)
            {
                case HouseSkin.Brick: return Surf.Brick;
                case HouseSkin.Wood: return Surf.Wood;
                case HouseSkin.Metal: return Surf.Metal;
                case HouseSkin.Concrete: return Surf.Concrete;
                case HouseSkin.Rock: return Surf.Rock;
                case HouseSkin.RoofTile: return Surf.RoofTile;
                case HouseSkin.Bark: return Surf.Bark;
                default: return Surf.Plaster;
            }
        }

        /// <summary>작은 집이면 갈래를 정하고 바깥벽과 지붕의 칠을 바꾼다. 칸막이와 바닥, 지붕의 꼴은 그대로다.</summary>
        void StyleHouse(PlanBuilding b, Vector3 center, ref HouseLook look)
        {
            m_House = null;
            if (!Surfaces.Available) return;
            var place = LayoutAt(center);
            var style = HouseRules.StyleOf(b, place, Map.Layout);
            if (style == HouseSort.None) return;
            var p = HouseRules.PaintOf(b, style, place);
            m_House = new HouseJob { Style = style, Paint = p, Place = place };
            look.Wall = new WallStyle { Surf = SurfOf(p.Wall), Body = Ink(p.Body), Band = Ink(p.Band), BandH = look.Wall.BandH, Trim = Ink(p.Trim), Frame = Ink(p.Frame), Windows = look.Wall.Windows };
            var r = look.Roof;
            if (r.Metal) { var edge = style == HouseSort.Works || style == HouseSort.Corner || style == HouseSort.Stone ? p.Body : p.Trim; look.Roof = new RoofStyle { Metal = true, Surf = r.Surf, Color = Color.Lerp(r.Color, Ink(p.Tile), 0.35f), Eave = Ink(p.Body * 0.7f), Edge = Ink(edge) }; }
            else look.Roof = new RoofStyle { Surf = SurfOf(p.Roof), Color = Ink(p.Tile), Eave = Ink(p.Tile * 0.55f), Edge = Ink(p.Tile * 0.72f) };
        }

        /// <summary>같은 모양을 두 번 흘려 큰 조각은 지금, 작은 조각은 굽기 전에 담는다.</summary>
        void Pour(FacadePen pen, float reach, Action<HouseShapes> draw, bool along = false, Action<HouseShapes> fine = null)
        {
            draw(new HouseShapes(new HouseSieve(pen, false)).Along(along));
            m_HouseReach = reach;
            m_HouseFine += () =>
            {
                draw(new HouseShapes(new HouseSieve(pen, true)).Along(along));
                fine?.Invoke(new HouseShapes(pen).Along(along));
            };
        }

        /// <summary>바깥벽 한 토막. 벽 장식을 얹을 겉면이 얼마나 나왔는지 돌려준다.</summary>
        float FaceHouse(GameObject wall, FacadeWall w, FacadePen pen, PlanWall line, WallStyle st)
        {
            if (m_House == null) return 0f;
            var f = HouseRules.Lay(w, m_House.Style, m_House.Paint, st.BandH, m_House.Order++);
            // 장식을 얹느라 붓의 겉면이 잠시 옮겨지므로 제 붓을 쓴다
            Pour(new FacadePen { M = pen.M, Side = pen.Side, Half = pen.Half, Foot = pen.Foot }, w.Len * 0.5f, s => s.Coarse(f), line.AlongX, s => s.Fine(f));
            return HouseRules.Relief(m_House.Style);
        }

        void PorchHouse(GameObject lintel, PlanBuilding b, float width, float side)
        {
            if (m_ShellMesh == null || m_Shell != lintel) return;
            var job = m_House;
            int seed = FacadeRules.SeedOf(b, 4100 + job.Order++);
            float mid = 2.5f + (b.Height - 2.5f) * 0.5f;
            Pour(new FacadePen { M = m_ShellMesh, Side = side, Half = PlanBuilding.WallThickness * 0.5f, Foot = -mid }, width, s => s.Porch(b, job.Style, job.Paint, width, job.Place, seed));
        }

        /// <summary>지붕판 네 변의 끝. w 와 d 는 처마까지의 크기다.</summary>
        void EaveHouse(GameObject roof, PlanBuilding b, HouseLook look, float w, float d)
        {
            if (m_House == null || m_ShellMesh == null || m_Shell != roof) return;
            var job = m_House;
            bool flat = look.Roof.Metal;
            for (int k = 0; k < 4; k++)
            {
                int seed = FacadeRules.SeedOf(b, 4200 + k);
                var pen = new EavePen { M = m_ShellMesh, Turn = Quaternion.Euler(0f, k * 90f, 0f), Edge = (k % 2 == 0 ? d : w) * 0.5f };
                float len = k % 2 == 0 ? w : d;
                var big = new HouseShapes(new HouseSieve(pen, false)); var small = new HouseShapes(new HouseSieve(pen, true));
                big.Eave(job.Style, job.Paint, len, flat, Snowy, seed);
                m_HouseFine += () => small.Eave(job.Style, job.Paint, len, flat, Snowy, seed);
            }
            m_HouseReach = Mathf.Max(w, d) * 0.5f;
        }

        /// <summary>작은 조각을 마저 담고, 그것이 빠진 먼 그물을 돌려준다 (작은 집이 아니면 null).</summary>
        Mesh HouseFar()
        {
            if (m_HouseFine == null) return null;
            int v = m_ShellMesh.VertexCount, t = m_ShellMesh.IndexCount;
            var fine = m_HouseFine;
            m_HouseFine = null;
            fine();
            if (!Application.isPlaying || m_ShellMesh.IndexCount - t < 60) return null;
            var far = m_ShellMesh.BakeFirst("먼 " + m_ShellName, v, t);
            far.UploadMeshData(true);
            m_Meshes.Add(far);
            return far;
        }

        void SwapHouse(Mesh far)
        {
            if (far == null) return;
            if (m_Looks == null) { m_Looks = gameObject.AddComponent<LookSwap>(); m_Looks.World = this; }
            m_Looks.Add(m_Shell.GetComponent<MeshFilter>(), m_Shell.transform.position, m_HouseReach, far);
        }

        /// <summary>처마 끝의 좌표(처마를 따라, 지붕판 윗면에서의 높이, 바깥으로)를 지붕 그물의 좌표로 옮긴다.</summary>
        sealed class EavePen : IFacadePen
        {
            /// <summary>지붕판 윗면의 높이 (MakeRoof 의 두께 0.3 의 절반).</summary>
            const float Top = 0.15f;
            public SurfMesh M;
            public Quaternion Turn;
            public float Edge;

            Vector3 At(WallPoint p) => Turn * new Vector3(p.U, Top + p.Y, Edge + p.O);
            public void Box(WallPoint at, float wide, float high, float deep, Tint c, float tex) => M.Box(At(at), new Vector3(wide, high, deep), Turn, Ink(c), tex);
            public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint col, float tex) => M.Quad(At(a), At(b), At(c), At(d), Turn * new Vector3(f.U, f.Y, f.O), Ink(col), tex);
            public void Beam(WallPoint a, WallPoint b, float thick, Tint c) { Vector3 p = At(a), q = At(b); M.Box((p + q) * 0.5f, new Vector3(thick, thick, (q - p).magnitude), Quaternion.LookRotation(q - p), Ink(c), 0.2f); }
            public void Spike(WallPoint root, float length, float radius, Tint c) => M.Cyl(At(root) + Vector3.down * length * 0.5f, Quaternion.identity, length, 0.003f, radius, 5, Ink(c), 0f);
        }
    }

    public sealed partial class SurfMesh
    {
        public int IndexCount => m_Tn;

        /// <summary>두 면(<see cref="s_Dirs"/> 의 차례, 없으면 -1)을 뺀 상자.</summary>
        public void BoxBut(Vector3 center, Vector3 size, Color color, float tex, int a, int b)
        {
            var col = Lin(color, tex);
            Room(24, 36);
            for (int k = 0; k < 6; k++)
            {
                if (k == a || k == b) continue;
                int i = m_Vn;
                for (int c = k * 4; c < k * 4 + 4; c++) { var p = s_Corners[c]; Vert(new Vector3(center.x + p.x * size.x, center.y + p.y * size.y, center.z + p.z * size.z), s_Dirs[k], col); }
                Face(i, i + 1, i + 2); Face(i, i + 2, i + 3);
            }
        }

        /// <summary>앞에서부터 정점 v 개와 꼭짓점 t 개만 담은 그물.</summary>
        public Mesh BakeFirst(string name, int v, int t)
        {
            var m = new Mesh { name = name };
            if (v > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(m_V, 0, v);
            m.SetNormals(m_N, 0, v);
            m.SetColors(m_C, 0, v);
            m.SetTriangles(m_T, 0, t, 0, false);
            m.RecalculateBounds();
            return m;
        }
    }
}
