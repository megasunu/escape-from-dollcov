using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 밤 지도의 가로등 불빛. 모든 가로등 밑에 빛 웅덩이(바닥에 깐 둥근 빛)와 등 둘레 빛무리를
    /// 그물 하나로 합쳐 한 번에 그리고, 진짜 점 조명은 주인공 가까운 몇 개에만 켠다
    /// (점 조명은 닿는 물체를 다시 그려야 해서 브라우저판에서 비싸다).
    /// </summary>
    public class StreetLights : MonoBehaviour
    {
        static readonly Color Warm = new Color(1f, 0.8f, 0.52f);
        const float PoolRadius = 6.5f;
        const float CheckEvery = 0.25f;

        readonly List<Vector3> m_Heads = new List<Vector3>();
        Light[] m_Lights;
        Mesh m_Mesh;
        Material m_PoolMat, m_HaloMat;
        float m_NextCheck;
        static Shader s_Shader;
        static bool s_Tried;

        /// <summary>가로등 머리(전구) 자리 목록으로 만든다. 셰이더가 없으면 점 조명만 쓴다.</summary>
        public static StreetLights Create(Transform parent, List<Vector3> heads)
        {
            var go = new GameObject("가로등 불빛");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<StreetLights>();
            s.m_Heads.AddRange(heads);
            s.BuildMesh();
            s.MakeLights();
            return s;
        }

        void BuildMesh()
        {
            if (!s_Tried) { s_Tried = true; s_Shader = Shader.Find("Dollcov/Glow"); }
            if (s_Shader == null || m_Heads.Count == 0) return;
            var v = new List<Vector3>();
            var c = new List<Color32>();
            var uv = new List<Vector2>();
            var pool = new List<int>();
            var halo = new List<int>();
            foreach (var h in m_Heads)
            {
                // 바닥 높이: 전구 바로 밑 (기둥에서 떨어져 있어 기둥 충돌체에 걸리지 않는다)
                float y = 0f;
                if (Physics.Raycast(new Vector3(h.x, h.y - 2.5f, h.z), Vector3.down, out var hit, 8f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                    y = hit.point.y;
                Disc(v, c, uv, pool, new Vector3(h.x, y + 0.03f, h.z), PoolRadius, A(Warm, 1f));
                // 등 밑의 빛무리 (위에서 비스듬히 내려다보면 등이 환하게 보인다)
                Disc(v, c, uv, halo, new Vector3(h.x, h.y - 0.12f, h.z), 1.1f, A(Warm, 1f));
            }
            m_Mesh = new Mesh { name = "가로등 빛 웅덩이" };
            if (v.Count > 65000) m_Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m_Mesh.SetVertices(v);
            m_Mesh.SetColors(c);
            m_Mesh.SetUVs(0, uv);
            m_Mesh.subMeshCount = 2;
            m_Mesh.SetTriangles(pool, 0);
            m_Mesh.SetTriangles(halo, 1);
            m_Mesh.RecalculateBounds();

            m_PoolMat = new Material(s_Shader) { name = "빛 웅덩이" };
            m_PoolMat.SetFloat("_Mul", 1.5f);
            m_PoolMat.SetFloat("_Add", 0.09f);
            m_HaloMat = new Material(s_Shader) { name = "등 빛무리" };
            m_HaloMat.SetFloat("_Mul", 0f);
            m_HaloMat.SetFloat("_Add", 0.9f);
            var mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = m_Mesh;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { m_PoolMat, m_HaloMat };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        static Color32 A(Color c, float a) { c.a = a; return c; }

        static void Disc(List<Vector3> v, List<Color32> c, List<Vector2> uv, List<int> t, Vector3 p, float r, Color32 col)
        {
            int b = v.Count;
            v.Add(p + new Vector3(-r, 0, -r)); uv.Add(new Vector2(-1, -1));
            v.Add(p + new Vector3(-r, 0, r)); uv.Add(new Vector2(-1, 1));
            v.Add(p + new Vector3(r, 0, r)); uv.Add(new Vector2(1, 1));
            v.Add(p + new Vector3(r, 0, -r)); uv.Add(new Vector2(1, -1));
            for (int i = 0; i < 4; i++) c.Add(col);
            t.Add(b); t.Add(b + 1); t.Add(b + 2);
            t.Add(b); t.Add(b + 2); t.Add(b + 3);
        }

        void MakeLights()
        {
            // 화질 낮음: 빛 웅덩이만. 보통 2개, 높음 3개
            int n = GameSettings.Graphics == 0 ? 0 : GameSettings.Graphics == 1 ? 2 : 3;
            if (s_Shader == null) n = Mathf.Max(n, 2); // 웅덩이를 못 그리면 점 조명이라도
            m_Lights = new Light[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("가로등 조명");
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = Warm;
                l.range = 9f;
                l.intensity = 1.3f;
                l.shadows = LightShadows.None;
                // 화소 조명 자리가 모자라 정점 조명으로 밀리면 넓은 도로 그물 전체가 네모나게 밝아진다. 개수가 적으니 늘 화소 단위로
                l.renderMode = LightRenderMode.ForcePixel;
                l.enabled = false;
                m_Lights[i] = l;
            }
        }

        readonly List<int> m_Near = new List<int>();

        void Update()
        {
            if (m_Lights == null || m_Lights.Length == 0 || Time.time < m_NextCheck) return;
            m_NextCheck = Time.time + CheckEvery;
            var world = RaidWorld.Current;
            var player = world != null ? world.Player : null;
            if (player == null) return;
            // 주인공에게 가까운 등부터 (멀리 있는 등은 빛 웅덩이로 충분하다)
            Vector3 me = player.transform.position;
            m_Near.Clear();
            for (int i = 0; i < m_Heads.Count; i++)
            {
                var d = m_Heads[i] - me; d.y = 0f;
                if (d.sqrMagnitude < 28f * 28f) m_Near.Add(i);
            }
            m_Me = me;
            m_Near.Sort(m_ByDist ??= (a, b) => Dist(a, m_Me).CompareTo(Dist(b, m_Me)));
            for (int i = 0; i < m_Lights.Length; i++)
            {
                var l = m_Lights[i];
                if (i < m_Near.Count)
                {
                    l.transform.position = m_Heads[m_Near[i]] + Vector3.down * 0.4f;
                    l.enabled = true;
                }
                else l.enabled = false;
            }
        }

        // 정렬 비교 함수는 한 번만 만든다 (매번 만들면 닫힘 함수가 쓰레기로 남는다)
        Vector3 m_Me;
        System.Comparison<int> m_ByDist;

        float Dist(int i, Vector3 me)
        {
            var d = m_Heads[i] - me; d.y = 0f;
            return d.sqrMagnitude;
        }

        void OnDestroy()
        {
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_PoolMat != null) Destroy(m_PoolMat);
            if (m_HaloMat != null) Destroy(m_HaloMat);
        }
    }
}
