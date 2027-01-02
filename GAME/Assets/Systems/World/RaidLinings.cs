using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 건물 안의 벽·문·창 꾸밈: 벽지와 타일과 칠, 걸레받이와 몰딩, 문틀과 열린 문짝, 커튼과 가림막, 벽에 단 것, 벽 윗면.
    /// 무엇을 어디에 그릴지는 규칙(<see cref="InnerWalls"/>, <see cref="InnerWallPaint"/>)이 정하고 여기서는 그물에 담아 벽마다 하나씩 붙인다.
    /// 지도를 짓는 동안에는 벽을 적어 두기만 하고, 그물은 주인공이 다가가는 건물부터 조금씩 만든다(준비 시간이 늘지 않는다).
    /// 안이 보이는 건물만 그리며, 벽이 비치면(<see cref="Occluder"/>) 그 벽의 꾸밈도 똑같이 비친다. 충돌체는 없다.
    /// </summary>
    public partial class RaidWorld
    {
        readonly List<(GameObject wall, float side, float at)> m_HungNow = new List<(GameObject, float, float)>();
        RaidLinings m_Linings;
        RaidLinings.House m_Lined;

        /// <summary>HangInside 가 벽에 무엇을 걸었는지 적어 둔다 (같은 자리에 겹쳐 달지 않게).</summary>
        void TakeHung(GameObject wall, float side, float at) => m_HungNow.Add((wall, side, at));

        /// <summary>벽 한 토막을 세운 뒤에 부른다.</summary>
        void KeepInner(PlanBuilding b, PlanWall line, float from, float to, GameObject wall, bool lintel = false)
        {
            if (wall != null && Surfaces.Available && Application.isPlaying)
            {
                if (m_Lined == null || m_Lined.Of != b) m_Lined = new RaidLinings.House { Of = b };
                m_Lined.Walls.Add((line, from, lintel, wall.GetComponent<Occluder>()));
                // 벽의 오른쪽은 동서로 뻗은 벽에서는 남쪽, 남북으로 뻗은 벽에서는 동쪽이다
                foreach (var h in m_HungNow) if (h.wall == wall) m_Lined.Hung.Add((line, line.AlongX ? -h.side : h.side, (from + to) * 0.5f + h.at));
            }
            m_HungNow.Clear();
        }

        /// <summary>건물을 다 세운 뒤에 부른다.</summary>
        void KeepInnerRoof(PlanBuilding b, GameObject roof, WallStyle st, bool flat)
        {
            if (m_Lined == null || m_Lined.Of != b) return;
            m_Lined.Look = new InnerLook { BandH = st.BandH, Windows = st.Windows };
            m_Lined.Roof = roof.GetComponent<Occluder>(); m_Lined.Flat = flat;
            if (m_Linings == null)
            {
                m_Linings = gameObject.AddComponent<RaidLinings>(); m_Linings.World = this;
                var glow = gameObject.AddComponent<RaidInnerLight>(); glow.World = this; glow.Linings = m_Linings;
            }
            m_Linings.Houses.Add(m_Lined);
            m_Lined = null;
        }

        /// <summary>한 건물의 안벽을 벽 한 토막씩 만든다.</summary>
        internal IEnumerator<bool> LineHouse(RaidLinings.House h)
        {
            var mid = new Vector3((h.Of.X0 + h.Of.X1) * 0.5f, 0f, (h.Of.Z0 + h.Of.Z1) * 0.5f);
            var inner = new InnerWalls(Map.Plan, h.Of, m_GroundPaint, h.Look, LayoutAt(mid), h.Hung);
            yield return true;
            var paint = new InnerWallPaint(inner);
            var at = new Dictionary<(PlanWall, int, bool), Occluder>();
            foreach (var w in h.Walls) at[(w.line, Mathf.RoundToInt(w.from * 100f), w.lintel)] = w.hide;
            h.Root = new GameObject("안벽 꾸밈").transform;
            h.Root.SetParent(transform, false);
            foreach (var p in inner.Pieces)
            {
                if (!at.TryGetValue((p.Wall, Mathf.RoundToInt(p.From * 100f), p.Lintel), out var hide) || hide == null) continue;
                var pen = new LiningPen { M = new SurfMesh(), AlongX = p.Wall.AlongX };
                paint.Draw(p, pen);
                if (pen.M.VertexCount == 0) continue;
                var mesh = pen.M.Bake("안벽 꾸밈");
                m_Meshes.Add(mesh);
                var go = new GameObject("안벽 꾸밈");
                go.transform.SetParent(h.Root, false);
                go.transform.position = p.Wall.AlongX ? new Vector3(p.Mid, 0f, p.Wall.Line) : new Vector3(p.Wall.Line, 0f, p.Mid);
                Skin(go, mesh, Surf.Plaster);
                var r = go.GetComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.enabled = h.Shown;
                hide.Follow(r);
                h.Made.Add((r, hide));
                yield return true;
            }
            h.Light = LightHouse(h, inner, paint);
        }

        internal bool LiningReady => m_GroundPaint != null && Player != null;

        internal void DropLining(RaidLinings.House h)
        {
            foreach (var (r, _) in h.Made)
            {
                if (r == null) continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                m_Meshes.Remove(mesh); Destroy(mesh);
            }
            if (h.Root != null) Destroy(h.Root.gameObject);
            h.Made.Clear(); h.Root = null; h.Now = null; h.Done = false; h.Light = null;
        }

        /// <summary>벽 기준의 네모를 벽 그물의 좌표로 옮긴다.</summary>
        sealed class LiningPen : ILiningPen
        {
            public SurfMesh M;
            public bool AlongX;
            float m_Side = 1f;
            const float Half = PlanBuilding.WallThickness * 0.5f;
            static Color Paint(Tint t) => new Color(t.R, t.G, t.B);
            Vector3 At(WallPoint p) { float o = m_Side * (Half + p.O); return AlongX ? new Vector3(p.U, p.Y, o) : new Vector3(o, p.Y, p.U); }
            public void Turn(float side) => m_Side = side;
            public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex)
                => M.Blend(At(a), At(b), At(c), At(d), AlongX ? new Vector3(f.U, f.Y, m_Side * f.O) : new Vector3(m_Side * f.O, f.Y, f.U), Paint(ca), Paint(cb), Paint(cc), Paint(cd), tex);
        }
    }

    public sealed partial class SurfMesh
    {
        /// <summary>꼭짓점마다 색이 다른 네모. out 쪽을 바라보도록 감는 방향을 맞춘다.</summary>
        public void Blend(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color ca, Color cb, Color cc, Color cd, float tex)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, outward) < 0f) { (b, d) = (d, b); (cb, cd) = (cd, cb); n = -n; }
            bool tri = c == d || b == c;
            Room(4, tri ? 3 : 6);
            int i = m_Vn;
            Vert(a, n, Lin(ca, tex)); Vert(b, n, Lin(cb, tex)); Vert(c, n, Lin(cc, tex)); Vert(d, n, Lin(cd, tex));
            if (!tri) Face(i, i + 1, i + 2);
            else if (c == d) { Face(i, i + 1, i + 2); return; }
            Face(i, i + 2, i + 3);
        }
    }

    /// <summary>안벽 꾸밈을 주인공이 다가가는 건물부터 만들고, 안이 보이는 건물만 그리고, 멀어지면 버린다. 카메라가 벽을 숨긴 뒤에 돈다.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class RaidLinings : MonoBehaviour
    {
        /// <summary>이 거리에 들면 만들기 시작하고, 이만큼 멀어지면 버린다 (m).</summary>
        const float Grow = 30f, Drop = 75f;
        /// <summary>지붕이 덮인 건물은 문 사이로만 안이 보인다: 내려다볼 때는 문 앞에서만, 눈높이로 볼 때는 멀리서도 그린다.</summary>
        const float Porch = 5f, Peek = 26f;

        public sealed class House
        {
            public PlanBuilding Of;
            public InnerLook Look;
            public Occluder Roof;
            /// <summary>채광창이 있는 평지붕인지, 다 만든 뒤의 빛 자국 (<see cref="RaidInnerLight"/> 가 그린다).</summary>
            public bool Flat;
            public InnerLight Light;
            public readonly List<(PlanWall line, float from, bool lintel, Occluder hide)> Walls = new List<(PlanWall, float, bool, Occluder)>();
            public readonly List<(PlanWall wall, float side, float at)> Hung = new List<(PlanWall, float, float)>();
            public readonly List<(MeshRenderer view, Occluder hide)> Made = new List<(MeshRenderer, Occluder)>();
            public Transform Root;
            public IEnumerator<bool> Now;
            public bool Done, Shown;

            public float Away(Vector3 p)
            {
                float x = Mathf.Max(0f, Mathf.Max(Of.X0 - p.x, p.x - Of.X1)), z = Mathf.Max(0f, Mathf.Max(Of.Z0 - p.z, p.z - Of.Z1));
                return Mathf.Sqrt(x * x + z * z);
            }

            /// <summary>그 자리에서 어느 바깥문 안이 들여다보일 만한지 (문을 비스듬히 지나칠 때는 아니다).</summary>
            public bool Open(Vector3 p)
            {
                foreach (var w in Of.Walls)
                {
                    if (!w.Outer) continue;
                    float mid = w.AlongX ? (Of.Z0 + Of.Z1) * 0.5f : (Of.X0 + Of.X1) * 0.5f, off = ((w.AlongX ? p.z : p.x) - w.Line) * (w.Line > mid ? 1f : -1f);
                    if (off < 0f) continue;
                    foreach (var d in w.Doors) if (Mathf.Abs((w.AlongX ? p.x : p.z) - d.At) < d.Width * 0.5f + off * 2f) return true;
                }
                return false;
            }
        }

        public RaidWorld World;
        public readonly List<House> Houses = new List<House>();
        readonly List<House> m_Live = new List<House>();
        /// <summary>안벽을 만들었거나 만드는 중인 건물.</summary>
        internal List<House> Live => m_Live;
        readonly System.Diagnostics.Stopwatch m_Watch = new System.Diagnostics.Stopwatch();
        House m_Next;
        Camera m_Cam;
        float m_Look;

        void LateUpdate()
        {
            if (World == null || !World.LiningReady) return;
            var at = World.Player.transform.position;
            if (Time.unscaledTime >= m_Look) { m_Look = Time.unscaledTime + 0.25f; Choose(at); }
            if (m_Next != null) Build(at);
            if (m_Cam == null) m_Cam = Camera.main;
            bool low = m_Cam != null && m_Cam.transform.forward.y > -0.62f;
            foreach (var h in m_Live)
            {
                float away = h.Away(at);
                bool show = h.Roof == null || h.Roof.Clear || away < Porch || low && away < Peek && h.Open(at);
                if (show != h.Shown) { h.Shown = show; foreach (var (r, _) in h.Made) r.enabled = show; }
            }
        }

        /// <summary>가장 가까운, 아직 덜 만든 건물을 고르고 멀어진 건물 하나를 버린다.</summary>
        void Choose(Vector3 at)
        {
            m_Next = null;
            float best = Grow;
            foreach (var h in Houses)
            {
                if (h.Done) continue;
                float d = h.Away(at);
                if (d < best) { best = d; m_Next = h; }
            }
            for (int i = 0; i < m_Live.Count; i++)
            {
                if (m_Live[i].Away(at) < Drop) continue;
                World.DropLining(m_Live[i]);
                m_Live[i].Shown = false;
                m_Live.RemoveAt(i);
                break;
            }
        }

        void Build(Vector3 at)
        {
            var h = m_Next;
            if (h.Now == null) { h.Now = World.LineHouse(h); m_Live.Add(h); }
            // 벌써 안에 들어섰으면 몫을 늘린다
            double budget = h.Away(at) < 3f ? 10.0 : Mathf.Clamp(Time.unscaledDeltaTime * 1000f * 0.06f, 1f, 6f);
            m_Watch.Restart();
            do if (!h.Now.MoveNext()) { h.Done = true; h.Now = null; m_Next = null; m_Look = 0f; return; }
            while (m_Watch.Elapsed.TotalMilliseconds < budget);
        }
    }
}
