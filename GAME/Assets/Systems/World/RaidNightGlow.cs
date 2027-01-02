using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>밤의 작은 불빛(<see cref="NightGlow"/>)에 쓸 자리를 지도를 지으며 적어 둔다. 겉모습뿐이고 지도의 난수를 쓰지 않는다.</summary>
    public partial class RaidWorld
    {
        List<OverheadLine> m_NightLines;
        readonly List<(PlanWall wall, float mid, float side, FacadeMark mark, float skin)> m_NightSigns = new List<(PlanWall, float, float, FacadeMark, float)>();

        void NoteSigns(PlanWall line, float mid, float side, FacadeWall w, List<FacadeMark> marks, float skin)
        {
            if (w.Place != MapLayout.Downtown || !Application.isPlaying) return;
            foreach (var k in marks) if (k.Kind == FacadeKind.Sign) m_NightSigns.Add((line, mid, side, k, skin));
        }

        internal NightGlow NightLights()
        {
            var g = new NightGlow(Map.Plan, Weather, Snowy);
            if (m_NightLines != null) foreach (var l in m_NightLines) g.Line(l);
            if (m_CampPaint != null) foreach (var (x, y, z) in m_CampPaint.Lamps) g.Camp(x, y, z);
            foreach (var s in m_NightSigns) g.Sign(s.wall, s.mid, s.side, s.mark, s.skin);
            return g;
        }

        void HangNightGlow() { if (Map.Plan != null && Application.isPlaying) gameObject.AddComponent<NightGlowView>().World = this; }
    }

    /// <summary>작은 불빛을 그물 하나로 그린다 (밤에 두 번). 처음 어두워질 때 짓고, 낮에는 짓지도 그리지도 않는다.</summary>
    public sealed class NightGlowView : MonoBehaviour
    {
        internal RaidWorld World;
        Mesh m_Mesh;
        Material m_Mat;
        MeshRenderer m_View;
        float m_Next, m_Level;
        bool m_Built;

        void Update()
        {
            if (World == null || Time.time < m_Next) return;
            m_Next = Time.time + 0.25f;
            float level = NightGlow.LevelAt(World.Darkness);
            if (level > 0f && !m_Built) { m_Built = true; Build(); }
            if (m_View == null || Mathf.Abs(level - m_Level) < 0.004f && level > 0f == m_View.enabled) return;
            m_Level = level;
            m_Mat.SetFloat("_Mul", level);
            m_Mat.SetFloat("_Add", NightGlow.PoolAdd * level);
            m_View.enabled = level > 0f;
        }

        void Build()
        {
            var shader = Shader.Find("Dollcov/Glow");
            if (shader == null) return;
            var g = World.NightLights();
            World.NoteNeon(g.Neon);
            if (g.Faces == 0) return;
            int n = g.V.Count;
            var v = new List<Vector3>(n); var c = new List<Color32>(n); var uv = new List<Vector2>(n); var fault = new List<Vector2>(n); var sway = new List<Vector4>(n);
            for (int i = 0; i < n; i++)
            {
                v.Add(new Vector3(g.V[i].X, g.V[i].Y, g.V[i].Z));
                c.Add(new Color(g.C[i].X, g.C[i].Y, g.C[i].Z, 1f));
                uv.Add(new Vector2(g.Uv[i].X, g.Uv[i].Y));
                fault.Add(new Vector2(g.Fault[i].X, g.Fault[i].Y));
                sway.Add(new Vector4(g.Sway[i].X, g.Sway[i].Y, g.Sway[i].Z, g.Sway[i].W));
            }
            m_Mesh = new Mesh { name = "밤의 작은 불빛" };
            if (n > 65000) m_Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m_Mesh.SetVertices(v); m_Mesh.SetColors(c); m_Mesh.SetUVs(0, uv); m_Mesh.SetUVs(1, fault); m_Mesh.SetUVs(2, sway);
            m_Mesh.SetTriangles(g.T, 0);
            m_Mesh.RecalculateBounds();
            m_Mat = new Material(shader) { name = "밤의 작은 불빛" };
            var go = new GameObject("밤의 작은 불빛");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m_Mesh;
            m_View = go.AddComponent<MeshRenderer>();
            m_View.sharedMaterial = m_Mat;
            m_View.enabled = false;
            m_View.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_View.receiveShadows = false;
            m_View.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            m_View.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        void OnDestroy()
        {
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_Mat != null) Destroy(m_Mat);
        }
    }
}
