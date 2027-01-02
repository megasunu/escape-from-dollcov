using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    public partial class RaidWorld
    {
        InnerLightSite? m_LightSite;

        /// <summary>안벽을 다 만든 건물의 빛 자국을 마련한다. 가로등과 방의 등은 지도를 지으며 적어 둔 자리를 쓴다.</summary>
        internal InnerLight LightHouse(RaidLinings.House h, InnerWalls inner, InnerWallPaint paint)
        {
            if (m_LightSite == null)
            {
                var s = new InnerLightSite { Street = new List<(float, float, float)>(), Rooms = new List<(float, float, float)>() };
                foreach (var p in m_LampHeads) s.Street.Add((p.x, p.y, p.z));
                foreach (var p in m_RoomLamps) s.Rooms.Add((p.x, p.y, p.z));
                m_LightSite = s;
            }
            var site = m_LightSite.Value;
            site.Skylights = h.Flat;
            return new InnerLight(Map.Plan, inner, paint, m_GroundPaint.RoomsOf(h.Of), site);
        }
    }

    /// <summary>
    /// 건물 안의 빛 자국을 그린다: 건물마다 그물 하나, 재질은 지도 전체가 하나. 안이 보이는 건물만 그리고,
    /// 해가 조금씩 옮겨 가는 만큼 한 장면에 한 건물씩 그물을 고쳐 짠다. 진짜 등도 그림자도 충돌체도 없다.
    /// 무엇을 어디에 얹을지는 <see cref="InnerLight"/> 가 정한다.
    /// </summary>
    [DefaultExecutionOrder(1001)]
    public sealed class RaidInnerLight : MonoBehaviour
    {
        /// <summary>그물을 고쳐 짜는 시각의 간격(시간). 실제로는 3초 남짓이라 자국이 한 번에 몇 센티미터씩만 옮겨 간다.</summary>
        const float Step = 0.02f;

        sealed class Glow { public InnerLight Of; public MeshRenderer View; public Mesh Mesh; public int Key; }

        public RaidWorld World;
        public RaidLinings Linings;
        readonly Dictionary<RaidLinings.House, Glow> m_Made = new Dictionary<RaidLinings.House, Glow>();
        readonly List<RaidLinings.House> m_Gone = new List<RaidLinings.House>();
        readonly LightSheet m_Sheet = new LightSheet();
        readonly List<Vector3> m_V = new List<Vector3>();
        readonly List<Color> m_C = new List<Color>();
        Material m_Mat;
        HideoutSky m_Sky;
        int m_Key = int.MinValue;
        bool m_Linear;

        void Start()
        {
            var sh = Shader.Find("Dollcov/InnerLight");
            if (sh == null || !sh.isSupported) { enabled = false; return; }
            m_Mat = new Material(sh) { name = "건물 안의 빛 자국" };
            m_Linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        }

        void LateUpdate()
        {
            if (World == null || Linings == null) return;
            int key = Mathf.RoundToInt(World.Hour / Step) * 8 + (int)World.Weather;
            if (key != m_Key) { m_Key = key; m_Sky = new HideoutSky(World.Hour, World.Weather); }
            foreach (var p in m_Made) if (p.Key.Light != p.Value.Of) m_Gone.Add(p.Key);
            foreach (var h in m_Gone) { Drop(m_Made[h]); m_Made.Remove(h); }
            m_Gone.Clear();
            bool drawn = false;
            foreach (var h in Linings.Live)
            {
                if (h.Light == null) continue;
                m_Made.TryGetValue(h, out var g);
                if (h.Shown && (g == null || g.Key != m_Key) && !drawn)
                {
                    drawn = true;
                    if (g == null) m_Made[h] = g = Make(h);
                    Paint(g);
                }
                if (g != null && g.View.enabled != h.Shown) g.View.enabled = h.Shown;
            }
        }

        Glow Make(RaidLinings.House h)
        {
            var go = new GameObject("안의 빛");
            go.transform.SetParent(transform, false);
            go.transform.position = Vector3.zero;
            var g = new Glow { Of = h.Light, Mesh = new Mesh { name = "안의 빛" } };
            g.Mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = g.Mesh;
            var r = g.View = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m_Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return g;
        }

        void Paint(Glow g)
        {
            g.Key = m_Key;
            // 등이 켜지는 정도는 가로등(StreetLights)과 같다
            g.Of.Draw(m_Sky, Mathf.Clamp01((m_Sky.Dark - 0.25f) / 0.6f), m_Sheet);
            m_V.Clear(); m_C.Clear();
            foreach (var p in m_Sheet.Points) { m_V.Add(new Vector3(p.x, p.y, p.z)); m_C.Add(new Color(Lift(p.r), Lift(p.g), Lift(p.b), 1f)); }
            g.Mesh.Clear();
            g.Mesh.indexFormat = m_V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            g.Mesh.SetVertices(m_V);
            g.Mesh.SetColors(m_C);
            g.Mesh.SetTriangles(m_Sheet.Faces, 0);
            g.Mesh.RecalculateBounds();
        }

        /// <summary>밝히는 정도를 셰이더가 곱할 값으로. 정점 색은 저절로 바뀌지 않으므로 어느 색 공간에서든 같은 밝기로 맞춘다.</summary>
        float Lift(float k) => Mathf.Clamp01(0.5f * (m_Linear ? Mathf.Pow(1f + k, 2.2f) : 1f + k));

        static void Drop(Glow g)
        {
            if (g.Mesh != null) Destroy(g.Mesh);
            if (g.View != null) Destroy(g.View.gameObject);
        }

        void OnDestroy()
        {
            foreach (var g in m_Made.Values) Drop(g);
            if (m_Mat != null) Destroy(m_Mat);
        }
    }
}
