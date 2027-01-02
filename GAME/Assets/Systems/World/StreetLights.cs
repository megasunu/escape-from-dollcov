using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 어두워지면 켜지는 가로등과 건물 안 전등. 모든 가로등 밑에 빛 웅덩이(바닥에 깐 둥근 빛)와 등 둘레 빛무리를
    /// 그물 하나로 합쳐 한 번에 그리고, 진짜 점 조명은 주인공 가까운 몇 개에만 켠다
    /// (점 조명은 닿는 물체를 다시 그려야 해서 브라우저판에서 비싸다). 벽과 물건은 빛 지도(StreetLights.Wash.cs)로 밝힌다.
    /// 낮에는 아무것도 그리지 않는다.
    /// </summary>
    public partial class StreetLights : MonoBehaviour
    {
        static readonly Color Warm = new Color(1f, 0.8f, 0.52f);
        static readonly Color Fire = new Color(1f, 0.56f, 0.24f);
        const float PoolRadius = NightGlow.StreetRadius;
        const float CheckEvery = 0.25f;

        readonly List<Vector3> m_Heads = new List<Vector3>();
        Light[] m_Lights;
        Mesh m_Mesh;
        Material m_PoolMat, m_HaloMat;
        float m_NextCheck;
        static Shader s_Shader;
        static bool s_Tried;

        /// <summary>건물 안 전등: 자리와 닿는 거리(w).</summary>
        readonly List<Vector4> m_Rooms = new List<Vector4>();
        Light[] m_RoomLights;
        /// <summary>돌등과 모닥불: 자리와 빛 웅덩이의 반지름 (모닥불은 음수).</summary>
        readonly List<Vector4> m_Fires = new List<Vector4>();
        Light m_FireLight;
        bool m_Flicker;
        MeshRenderer m_Renderer;
        /// <summary>불빛 세기 (0 꺼짐, 1 한밤).</summary>
        float m_Level = -1f;
        const float PoolMul = NightGlow.StreetPool, PoolAdd = NightGlow.StreetAdd, HaloAdd = NightGlow.StreetHalo, HeadLight = 1.3f, RoomLight = 1.2f;

        /// <summary>가로등 머리(전구)와 건물 안 전등 자리 목록으로 만든다. 셰이더가 없으면 점 조명만 쓴다.</summary>
        public static StreetLights Create(Transform parent, List<Vector3> heads, List<Vector4> rooms, List<Vector4> fires = null)
        {
            var go = new GameObject("가로등 불빛");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<StreetLights>();
            s.m_Heads.AddRange(heads);
            s.m_Rooms.AddRange(rooms);
            if (fires != null) s.m_Fires.AddRange(fires);
            s.BuildMesh();
            s.MakeLights();
            return s;
        }

        void BuildMesh()
        {
            if (!s_Tried) { s_Tried = true; s_Shader = Shader.Find("Dollcov/Glow"); }
            if (s_Shader == null || m_Heads.Count + m_Fires.Count == 0) return;
            var v = new List<Vector3>();
            var c = new List<Color32>();
            var uv = new List<Vector2>();
            var fault = new List<Vector2>();
            var pool = new List<int>();
            var halo = new List<int>();
            foreach (var h in m_Heads)
            {
                // 바닥 높이: 전구 바로 밑 (기둥에서 떨어져 있어 기둥 충돌체에 걸리지 않는다)
                float y = 0f;
                if (Physics.Raycast(new Vector3(h.x, h.y - 2.5f, h.z), Vector3.down, out var hit, 8f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                    y = hit.point.y;
                Disc(v, c, uv, pool, new Vector3(h.x, y + 0.07f, h.z), PoolRadius, A(Warm, 1f));
                // (길과 인도의 꾸밈은 0.065 까지 올라온다)
                // 등 밑의 빛무리 (위에서 비스듬히 내려다보면 등이 환하게 보인다)
                Disc(v, c, uv, halo, new Vector3(h.x, h.y - 0.12f, h.z), 1.1f, A(Warm, 1f));
                // 고장 난 등은 웅덩이와 빛무리가 함께 깜박인다 (셰이더가 셈한다)
                for (float bad = LivingRules.Faulty(h.x, h.z); fault.Count < v.Count;) fault.Add(new Vector2(bad, 0f));
            }
            foreach (var f in m_Fires)
            {
                var tint = A(f.w < 0f ? Fire : Warm, 1f);
                // 널마루(0.1m) 위에서도 묻히지 않는 높이
                Disc(v, c, uv, pool, new Vector3(f.x, 0.125f, f.z), Mathf.Abs(f.w), tint);
                Disc(v, c, uv, halo, new Vector3(f.x, f.y + 0.1f, f.z), f.w < 0f ? 0.95f : 0.6f, tint);
            }
            while (fault.Count < v.Count) fault.Add(Vector2.zero);
            m_Mesh = new Mesh { name = "가로등 빛 웅덩이" };
            if (v.Count > 65000) m_Mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m_Mesh.SetVertices(v);
            m_Mesh.SetColors(c);
            m_Mesh.SetUVs(0, uv);
            m_Mesh.SetUVs(1, fault);
            m_Mesh.subMeshCount = 2;
            m_Mesh.SetTriangles(pool, 0);
            m_Mesh.SetTriangles(halo, 1);
            m_Mesh.RecalculateBounds();

            m_PoolMat = new Material(s_Shader) { name = "빛 웅덩이" };
            m_PoolMat.SetFloat("_Mul", PoolMul);
            m_PoolMat.SetFloat("_Add", PoolAdd);
            m_HaloMat = new Material(s_Shader) { name = "등 빛무리" };
            m_HaloMat.SetFloat("_Mul", 0f);
            m_HaloMat.SetFloat("_Add", HaloAdd);
            var mf = gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = m_Mesh;
            var mr = m_Renderer = gameObject.AddComponent<MeshRenderer>();
            mr.enabled = false;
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
            for (int i = 0; i < n; i++) m_Lights[i] = MakeLight("가로등 조명", Warm);
            if (n > 0 && m_Fires.Count > 0) { m_FireLight = MakeLight("돌등·모닥불", Fire); m_FireLight.range = 6.5f; }
            // 건물 안 전등은 지붕 아래라 둘이면 주인공이 있는 건물과 옆 건물이 밝다
            m_RoomLights = new Light[GameSettings.Graphics == 0 ? 1 : 2];
            for (int i = 0; i < m_RoomLights.Length; i++) m_RoomLights[i] = MakeLight("전등", new Color(1f, 0.75f, 0.45f));
        }

        Light MakeLight(string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = 9f;
            l.intensity = 0f;
            l.shadows = LightShadows.None;
            // 화소 조명 자리가 모자라 정점 조명으로 밀리면 넓은 도로 그물 전체가 네모나게 밝아진다. 개수가 적으니 늘 화소 단위로
            l.renderMode = LightRenderMode.ForcePixel;
            l.enabled = false;
            return l;
        }

        /// <summary>해 질 녘에 서서히 켜지고 동틀 녘에 서서히 꺼진다.</summary>
        void SetLevel(float level)
        {
            if (Mathf.Abs(level - m_Level) < 0.004f && (level > 0f || m_Level == 0f)) return;
            m_Level = level;
            ShowWash();
            if (m_Renderer != null) m_Renderer.enabled = level > 0f;
            if (m_PoolMat != null)
            {
                m_PoolMat.SetFloat("_Mul", PoolMul * level * m_PoolSoft);
                m_PoolMat.SetFloat("_Add", PoolAdd * level * m_PoolSoft);
                m_HaloMat.SetFloat("_Add", HaloAdd * level);
            }
            foreach (var l in m_Lights) l.intensity = HeadLight * level;
            foreach (var l in m_RoomLights) l.intensity = RoomLight * level;
        }

        readonly List<int> m_Near = new List<int>();

        void Update()
        {
            if (m_WashSteps != null) PaintWash(WashBudget);
            // 모닥불은 일렁인다
            if (m_Flicker && m_FireLight != null) m_FireLight.intensity = HeadLight * m_Level * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 5f, 0.3f));
            // 고장 난 가로등에 켠 진짜 조명도 같은 때에 끊긴다
            if (m_Level > 0f && m_Lights != null)
                foreach (var l in m_Lights)
                    if (l.enabled) l.intensity = HeadLight * m_Level * LivingRules.Flicker(Time.timeSinceLevelLoad, LivingRules.Faulty(l.transform.position.x, l.transform.position.z));
            if (m_Lights == null || Time.time < m_NextCheck) return;
            m_NextCheck = Time.time + CheckEvery;
            var world = RaidWorld.Current;
            var player = world != null ? world.Player : null;
            if (player == null) return;
            // 하늘이 꽤 어두워진 뒤에 켜지기 시작한다
            SetLevel(Mathf.Clamp01((world.Darkness - 0.25f) / 0.6f));
            if (m_Wash == null && world.Darkness > 0.02f) StartWash();
            if (m_Level <= 0f)
            {
                foreach (var l in m_Lights) l.enabled = false;
                foreach (var l in m_RoomLights) l.enabled = false;
                if (m_FireLight != null) m_FireLight.enabled = m_Flicker = false;
                return;
            }
            LightRooms(player.transform.position);
            LightFire(player.transform.position);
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
                    var at = m_Heads[m_Near[i]] + Vector3.down * 0.4f;
                    at.y = Mathf.Min(at.y, 6.1f);   // 항구의 높은 투광등도 빛이 땅에 닿게
                    l.transform.position = at;
                    l.enabled = true;
                }
                else l.enabled = false;
            }
        }

        /// <summary>가장 가까운 돌등이나 모닥불 하나에만 진짜 조명을 켠다.</summary>
        void LightFire(Vector3 me)
        {
            if (m_FireLight == null) return;
            int best = -1;
            float bestD = 22f * 22f;
            for (int i = 0; i < m_Fires.Count; i++)
            {
                float dx = m_Fires[i].x - me.x, dz = m_Fires[i].z - me.z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = i; }
            }
            m_FireLight.enabled = best >= 0;
            m_Flicker = best >= 0 && m_Fires[best].w < 0f;
            if (best < 0) return;
            var f = m_Fires[best];
            m_FireLight.transform.position = new Vector3(f.x, f.y + 0.7f, f.z);
            m_FireLight.color = f.w < 0f ? Fire : Warm;
            if (!m_Flicker) m_FireLight.intensity = HeadLight * 0.7f * m_Level;
        }

        /// <summary>가까운 건물 안 전등부터 켠다.</summary>
        void LightRooms(Vector3 me)
        {
            int taken = -1;
            for (int k = 0; k < m_RoomLights.Length; k++)
            {
                int best = -1;
                float bestD = 34f * 34f;
                for (int i = 0; i < m_Rooms.Count; i++)
                {
                    if (i == taken) continue;
                    float dx = m_Rooms[i].x - me.x, dz = m_Rooms[i].z - me.z, d = dx * dx + dz * dz;
                    if (d < bestD) { bestD = d; best = i; }
                }
                var l = m_RoomLights[k];
                l.enabled = best >= 0;
                if (best < 0) continue;
                l.transform.position = m_Rooms[best];
                l.range = m_Rooms[best].w;
                taken = best;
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
            DropWash();
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_PoolMat != null) Destroy(m_PoolMat);
            if (m_HaloMat != null) Destroy(m_HaloMat);
        }
    }
}
