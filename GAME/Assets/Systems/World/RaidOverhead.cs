using System.Collections.Generic;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 머리 위의 줄: 벽과 벽, 벽과 기둥, 나무와 나무 사이의 전깃줄과 빨래, 만국기, 등 줄. 자리는 <see cref="OverheadRules"/>, 모양은 <see cref="OverheadShapes"/>.
    /// 지도를 지으며 벽에서 이미 쓴 자리와 실제로 선 기둥만 적어 둔다. 겉모습뿐이다: 충돌체가 없고 지도의 난수를 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        OverheadRules m_Overhead;
        readonly List<PlanPoint> m_LinePosts = new List<PlanPoint>();

        /// <summary>길을 미리 지을 때는 보이지 않으니 건너뛴다.</summary>
        bool HangsOverhead => Map.Plan != null && Application.isPlaying && StirMat != null;

        void NotePost(Vector3 p) => m_LinePosts.Add(new PlanPoint(p.x, p.z));

        void NoteWall(PlanWall line, float mid, float side, FacadeWall w, List<FacadeMark> marks)
        {
            if (HangsOverhead) (m_Overhead ??= new OverheadRules(Map.Plan, Map.Layout)).Note(line, mid, side, w, marks);
        }

        /// <summary>벽과 기둥을 다 세운 뒤 줄의 자리를 정한다.</summary>
        void HangOverhead()
        {
            if (!HangsOverhead) return;
            m_Overhead ??= new OverheadRules(Map.Plan, Map.Layout);
            m_Overhead.Lay(m_LinePosts, Map.Plan.Trees());
            gameObject.AddComponent<OverheadView>().Hang(this, m_Overhead.Lines);
            m_NightLines = m_Overhead.Lines;
            m_Overhead = null;
        }
    }

    /// <summary>줄을 64m 칸마다 그물 하나로 합쳐, 다가갈 때 한 장면에 한 칸씩 짓는다. 주인공 둘레에서는 비쳐 보인다.</summary>
    public sealed class OverheadView : MonoBehaviour
    {
        /// <summary>그물을 짓는 거리와 그리는 거리 (m).</summary>
        const float Build = 100f, Show = 90f;

        sealed class Patch { public readonly List<OverheadLine> Lines = new List<OverheadLine>(); public Bounds Box; public MeshRenderer View; public Mesh Mesh; }

        RaidWorld m_World;
        Material m_Mat;
        readonly List<Patch> m_Cells = new List<Patch>();

        static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        internal void Hang(RaidWorld world, List<OverheadLine> lines)
        {
            m_World = world;
            m_Mat = new Material(RaidWorld.StirMat) { name = "머리 위의 줄" };
            m_Mat.EnableKeyword("_VEIL");
            var cells = new Dictionary<(int, int), Patch>();
            foreach (var l in lines)
            {
                var k = OverheadRules.CellOf(l);
                if (!cells.TryGetValue(k, out var c)) { cells[k] = c = new Patch { Box = new Bounds(U(l.A), Vector3.zero) }; m_Cells.Add(c); }
                c.Lines.Add(l);
                c.Box.Encapsulate(U(l.A)); c.Box.Encapsulate(U(l.B));
            }
        }

        void LateUpdate()
        {
            if (m_World == null || m_World.Player == null) return;
            var p = m_World.Player.transform.position;
            bool built = false;
            foreach (var c in m_Cells)
            {
                float far = c.Box.SqrDistance(p);
                if (c.View == null)
                {
                    if (built || far > Build * Build) continue;
                    built = true;
                    Make(c);
                }
                bool near = far < Show * Show;
                if (c.View.enabled != near) c.View.enabled = near;
            }
        }

        void Make(Patch c)
        {
            var m = new StirMesh();
            foreach (var l in c.Lines) OverheadShapes.Draw(m, l);
            c.Mesh = RaidWorld.StirBake(m, "머리 위의 줄");
            var go = new GameObject("머리 위의 줄");
            go.transform.SetParent(transform, false);
            c.View = RaidWorld.StirRenderer(go, c.Mesh, false);
            c.View.sharedMaterial = m_Mat;
        }

        void OnDestroy()
        {
            foreach (var c in m_Cells) if (c.Mesh != null) Destroy(c.Mesh);
            if (m_Mat != null) Destroy(m_Mat);
        }
    }
}
