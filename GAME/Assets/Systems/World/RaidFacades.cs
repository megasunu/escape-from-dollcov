using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 바깥벽의 살림과 세월: 간판, 배관, 사다리, 환풍구, 벽보와 낙서, 금과 벗겨진 칠, 담쟁이, 고드름 따위와 밤에 불 켜진 창.
    /// 무엇을 어디에 다는지는 <see cref="FacadeRules"/>, 모양은 <see cref="FacadeShapes"/> 가 정하고 여기서는 그물에 담기만 한다.
    /// 장식은 아직 굽지 않은 벽 그물(<see cref="OpenShell"/>)에 바로 담으므로 그리는 횟수가 늘지 않고, 벽이 숨을 때 함께 숨는다.
    /// 충돌체가 없고 제 난수만 쓴다.
    /// </summary>
    public partial class RaidWorld
    {
        PlanBuilding m_FacadeOf;
        FacadeState m_FacadeState;
        readonly List<(float z, FacadeRect rect)> m_FacadeTaken = new List<(float, FacadeRect)>();

        /// <summary>DressWall 이 창 사이에 다는 것의 자리를 적어 둔다 (z 는 벽 기준, roll 은 그것을 고른 수).</summary>
        void TakeSlot(PlanBuilding b, bool strip, float z, int roll)
        {
            float h = b.Height;
            void Take(float off, float y0, float y1, float half) => m_FacadeTaken.Add((z + off, new FacadeRect(-half, y0, half, y1)));
            if (b.Look == PlanLook.Stone || b.Look == PlanLook.Manor || b.Look == PlanLook.Chapel) Take(0f, 0f, h, 0.34f);
            else if (b.Look == PlanLook.Glass) Take(0f, 0f, h, 0.1f);
            else if (strip)
            {
                Take(0f, 0f, h, 0.14f);
                if (roll < 30) Take(0.9f, 1.25f, 2.1f, 0.5f); else if (roll < 50) Take(-0.7f, 1.1f, h, 0.3f); else if (roll < 66) Take(0f, 2.3f, 2.6f, 0.22f);
            }
            else if (h >= 3f && roll < (Homely(b.Look) ? 14 : 42)) { Take(0f, 2.08f, 2.86f, 0.5f); Take(0.5f, 0.28f, 2.3f, 0.06f); }
            else if (roll < 60) Take(0f, 0f, 1.75f, 0.22f);
            else if (roll < 74) Take(0f, 2.3f, 2.6f, 0.22f);
            else if (roll > 88 && !Snowy) Take(0f, 0f, h, 1f);
        }

        /// <summary>바깥벽 한 토막을 마저 꾸민다. DressWall 바로 뒤, 벽 그물을 굽기 전에 부른다.</summary>
        void FaceWall(GameObject wall, PlanBuilding b, PlanWall line, float from, float to, WallStyle st, float side)
        {
            if (b != m_FacadeOf) { m_FacadeOf = b; m_FacadeState = new FacadeState(); }
            if (wall == null || m_ShellMesh == null || m_Shell != wall) { m_FacadeTaken.Clear(); return; }
            var w = FacadeIndex.Of(Map.Plan).Wall(b, line, from, to, side, st.Windows, LayoutAt(wall.transform.position), Snowy);
            foreach (var (z, q) in m_FacadeTaken) w.Taken.Add(new FacadeRect(side * z + q.U0, q.Y0, side * z + q.U1, q.Y1));
            m_FacadeTaken.Clear();
            var pen = new FacadePen { M = m_ShellMesh, Side = side, Half = PlanBuilding.WallThickness * 0.5f, Foot = -b.Height * 0.5f };
            float skin = FaceHouse(wall, w, pen, line, st);
            var marks = FacadeRules.Lay(w, m_FacadeState);
            NoteWall(line, (from + to) * 0.5f, side, w, marks);
            NoteSigns(line, (from + to) * 0.5f, side, w, marks, skin);
            if (marks.Count > 0)
            {
                pen.Half += skin;
                var shapes = new FacadeShapes(pen, w, new Tint(st.Body.r, st.Body.g, st.Body.b)) { Live = StirMat != null };
                foreach (var m in marks) shapes.Draw(m);
                LiveWall(wall.transform, pen, marks, b);
                pen.Half -= skin;
            }
            pen.Half += skin;
            ScarWall(w, line, from, to, side, marks, pen, st);
            CampWall(w, line, from, to, side, marks, pen, st);
            pen.Half -= skin;
            var lit = FacadeRules.Glow(w, m_FacadeState);
            if (lit.Count > 0) WindowGlow.Add(transform, wall.transform, lit, pen, m_Meshes);
        }

        /// <summary>벽 기준의 장식을 벽 그물의 좌표로 옮긴다 (x 가 벽의 두께, z 가 벽을 따라가는 쪽).</summary>
        internal sealed class FacadePen : IFacadePen
        {
            public SurfMesh M;
            public float Side, Half, Foot;

            static Color Paint(Tint t) => new Color(t.R, t.G, t.B);
            public Vector3 At(WallPoint p) => new Vector3(Side * (Half + p.O), Foot + p.Y, Side * p.U);
            public void Box(WallPoint at, float wide, float high, float deep, Tint c, float tex)
            {
                var (back, bottom) = HouseRules.Buried(at, high, deep);
                M.BoxBut(At(at), new Vector3(deep, high, wide), Paint(c), tex, back ? (Side > 0f ? 1 : 0) : -1, bottom ? 3 : -1);
            }
            public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint facing, Tint col, float tex) => M.Quad(At(a), At(b), At(c), At(d), new Vector3(Side * facing.O, facing.Y, Side * facing.U), Paint(col), tex);
            public void Beam(WallPoint a, WallPoint b, float thick, Tint c)
            {
                Vector3 p = At(a), q = At(b);
                M.Box((p + q) * 0.5f, new Vector3(thick, thick, (q - p).magnitude), Quaternion.LookRotation(q - p), Paint(c), 0.2f);
            }
            public void Spike(WallPoint root, float length, float radius, Tint c)
                => M.Cyl(At(root) + Vector3.down * length * 0.5f, Quaternion.identity, length, 0.003f, radius, 5, Paint(c), 0f);
        }
    }

    /// <summary>
    /// 밤에 은은하게 비치는 창. 불 켜진 창이 있는 벽에만 얇은 그물을 하나 붙이고, 해 질 녘에 서서히 켠다.
    /// 조명이 아니라 유리 위에 옅은 빛을 더할 뿐이라 바닥이나 사람을 밝히지 않는다. 낮에는 그리지 않는다.
    /// </summary>
    public sealed class WindowGlow : MonoBehaviour
    {
        static readonly Color[] s_Tones = { new Color(1f, 0.72f, 0.4f), new Color(1f, 0.8f, 0.55f), new Color(1f, 0.6f, 0.3f), new Color(0.86f, 0.88f, 0.72f) };
        readonly List<MeshRenderer> m_Panes = new List<MeshRenderer>();
        Material m_Mat;
        readonly WindowDimmer m_Dim = new WindowDimmer();
        float m_Next;

        internal static void Add(Transform world, Transform wall, List<FacadeGlow> lit, RaidWorld.FacadePen pen, List<Mesh> meshes)
        {
            var me = world.GetComponent<WindowGlow>();
            if (me == null)
            {
                var shader = Shader.Find("Dollcov/Glow");
                if (shader == null) return;
                me = world.gameObject.AddComponent<WindowGlow>();
                me.m_Mat = new Material(shader) { name = "불 켜진 창" };
                me.m_Mat.SetFloat("_Mul", 0f);
                me.m_Mat.SetFloat("_Add", 0f);
            }
            if (me.m_Mat == null) return;
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var g in lit)
            {
                var tone = s_Tones[g.Tone % s_Tones.Length];
                // 양옆은 커튼에 가려 어둡고, 가운데 틈이 밝다. 한쪽만 걷힌 창도 있다
                float open = 0.3f + g.Tone % 7 * 0.05f, shift = (g.Tone % 5 - 2) * 0.08f;
                float a = Mathf.Clamp(0.5f + shift - open * 0.5f, 0.05f, 0.95f), b = Mathf.Clamp(0.5f + shift + open * 0.5f, 0.05f, 0.95f);
                Pane(g, 0f, a, 0.45f); Pane(g, a, b, 1f); Pane(g, b, 1f, 0.45f);

                void Pane(FacadeGlow q, float k0, float k1, float dim)
                {
                    int n = v.Count;
                    for (int i = 0; i < 4; i++)
                    {
                        float k = i < 2 ? k0 : k1, y = i == 0 || i == 3 ? 0f : 1f;
                        // 유리 겉면(1cm)에 바짝 붙여 창살과 깨진 유리보다 뒤에 둔다
                        v.Add(pen.At(new WallPoint(q.U + (k - 0.5f) * q.W, q.Y + (y - 0.5f) * q.H, 0.0115f)));
                        uv.Add(new Vector2(k - 0.5f, (y - 0.4f) * 0.9f));
                        var col = tone * (q.Power * dim);
                        // 정점 색은 저절로 바뀌지 않는다: 어느 색 공간에서든 같은 밝기로 은은하게
                        if (QualitySettings.activeColorSpace == ColorSpace.Linear) col = col.linear;
                        col.a = 1f;
                        c.Add(col);
                    }
                    t.Add(n); t.Add(n + 1); t.Add(n + 2); t.Add(n); t.Add(n + 2); t.Add(n + 3);
                }
            }
            var mesh = new Mesh { name = "불 켜진 창" };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            var go = new GameObject("불 켜진 창");
            go.transform.SetParent(wall, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = me.m_Mat;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            // 지도는 여러 장면에 나눠 짓는다: 밤에 시작하면 첫 창들이 켜진 뒤에도 창이 더 생긴다
            mr.enabled = me.m_Dim.On;
            me.m_Panes.Add(mr);
        }

        void Update()
        {
            if (Time.time < m_Next) return;
            m_Next = Time.time + 0.5f;
            var world = RaidWorld.Current;
            if (world == null || world.transform != transform) return;
            bool was = m_Dim.On;
            if (!m_Dim.Follow(world.Darkness)) return;
            m_Mat.SetFloat("_Add", m_Dim.Level);
            if (m_Dim.On != was) foreach (var r in m_Panes) if (r != null) r.enabled = m_Dim.On;
        }

        void OnDestroy() { if (m_Mat != null) Destroy(m_Mat); }
    }
}
