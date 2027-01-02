using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>탈출 지점.</summary>
    public class ExtractionPoint : MonoBehaviour
    {
        public string DisplayName;
        public float Radius = 3.5f;
        public bool Active;
        /// <summary>탈출할 때 내야 하는 돈 (0이면 없음).</summary>
        public int Cost;
        /// <summary>배낭을 메고는 지나갈 수 없다.</summary>
        public bool NoBackpack;
        GameObject m_Beacon, m_Pole;
        ExitView m_View;

        /// <summary>이름에 맞는 모습(<see cref="ExitView"/>)을 단다. 예전의 기둥은 막는 자리만 남고 깃발은 새 그림이 대신한다.</summary>
        internal void Dress(ExitView view)
        {
            m_View = view;
            m_Pole.GetComponent<Renderer>().enabled = false;
            m_Beacon.SetActive(false);
            view.Show(Active);
        }

        public bool Conditional => Cost > 0 || NoBackpack;

        /// <summary>조건 설명 (없으면 빈 문자열).</summary>
        public string ConditionText => m_CondText ??= Core.Progress.Extraction.ConditionText(Cost, NoBackpack);
        string m_CondText;

        /// <summary>지금 이 대원이 이곳으로 나갈 수 없는 까닭 (나갈 수 있으면 null).</summary>
        public string BlockReason(PlayerController p, long money)
            => Core.Progress.Extraction.BlockReason(Cost, NoBackpack, p.Loadout.Get(Core.Profile.EquipSlot.Backpack) != null, money);

        public static ExtractionPoint Create(Transform parent, Vector3 pos, string name)
        {
            var go = new GameObject("탈출 지점 " + name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var e = go.AddComponent<ExtractionPoint>();
            e.DisplayName = name;
            e.MakeRing();
            e.m_Pole = Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(e.Radius - 0.3f, 1.5f, 0), new Vector3(0.12f, 1.5f, 0.12f), new Color(0.8f, 0.8f, 0.8f), true, "깃대");
            e.m_Beacon = Prim.Box(go.transform, new Vector3(e.Radius - 0.3f + 0.35f, 2.7f, 0), new Vector3(0.6f, 0.4f, 0.03f), new Color(0.2f, 0.9f, 0.3f), false, "깃발");
            var lightGo = new GameObject("불빛");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0, 2f, 0);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.3f, 1f, 0.4f);
            l.range = 9f;
            l.intensity = 1.5f;
            // 화소 조명이면 넓은 땅 그물 전체를 한 번 더 그려야 해서(지점마다) 브라우저판에서 비싸다.
            // 가까운 물체·인형만 정점 단위로 물들이고, 바닥의 둥근 빛은 빛 웅덩이(Dollcov/Glow)로 그린다
            l.renderMode = LightRenderMode.ForceVertex;
            l.shadows = LightShadows.None;
            e.MakePool();
            return e;
        }

        MeshRenderer m_Ring;
        static Mesh s_RingMesh;

        /// <summary>탈출 구역 둘레에 칠한 끊어진 고리. 안쪽은 비워 땅이 그대로 보인다. 빛깔은 SetActive 가 정한다.</summary>
        void MakeRing()
        {
            if (s_RingMesh == null)
            {
                const int Dashes = 16, Cuts = 4;
                const float Wide = 0.2f;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                for (int d = 0; d < Dashes; d++)
                    for (int c = 0; c <= Cuts; c++)
                    {
                        float a = (d + 0.66f * c / Cuts) * Mathf.PI * 2f / Dashes;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        int k = v.Count;
                        v.Add(dir * (Radius - Wide)); v.Add(dir * Radius); n.Add(Vector3.up); n.Add(Vector3.up);
                        if (c < Cuts) t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                    }
                s_RingMesh = new Mesh { name = "탈출 구역 고리", hideFlags = HideFlags.DontSave };
                s_RingMesh.SetVertices(v); s_RingMesh.SetNormals(n); s_RingMesh.SetTriangles(t, 0); s_RingMesh.RecalculateBounds();
            }
            var go = new GameObject("탈출 구역");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 0.045f, 0);
            go.AddComponent<MeshFilter>().sharedMesh = s_RingMesh;
            m_Ring = go.AddComponent<MeshRenderer>();
            m_Ring.sharedMaterial = Mats.Get(new Color(0.2f, 0.6f, 0.3f));
            m_Ring.shadowCastingMode = ShadowCastingMode.Off;
        }

        MeshRenderer m_Pool;
        Mesh m_PoolMesh;
        static Material s_PoolMat;
        static bool s_PoolTried;

        /// <summary>탈출 지점 바닥의 빛 웅덩이 (네모 하나, 가운데에서 멀수록 옅다). 셰이더가 없으면 만들지 않는다.</summary>
        void MakePool()
        {
            if (!s_PoolTried)
            {
                s_PoolTried = true;
                var sh = Shader.Find("Dollcov/Glow");
                if (sh != null)
                {
                    s_PoolMat = new Material(sh) { name = "탈출 지점 빛", hideFlags = HideFlags.DontSave };
                    s_PoolMat.SetFloat("_Mul", 1.1f);
                    s_PoolMat.SetFloat("_Add", 0.06f);
                }
            }
            if (s_PoolMat == null) return;
            var go = new GameObject("빛 웅덩이");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, 0.05f, 0);
            const float r = 7f;
            m_PoolMesh = new Mesh { name = "탈출 지점 빛" };
            m_PoolMesh.SetVertices(new[] { new Vector3(-r, 0, -r), new Vector3(-r, 0, r), new Vector3(r, 0, r), new Vector3(r, 0, -r) });
            m_PoolMesh.SetUVs(0, new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) });
            m_PoolMesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m_PoolMesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m_PoolMesh;
            m_Pool = go.AddComponent<MeshRenderer>();
            m_Pool.sharedMaterial = s_PoolMat;
            m_Pool.shadowCastingMode = ShadowCastingMode.Off;
            m_Pool.receiveShadows = false;
            m_Pool.lightProbeUsage = LightProbeUsage.Off;
            m_Pool.reflectionProbeUsage = ReflectionProbeUsage.Off;
            m_Pool.enabled = false;
        }

        void SetPoolColor(Color c)
        {
            if (m_PoolMesh == null) return;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            var col = (Color32)c;
            m_PoolMesh.SetColors(new[] { col, col, col, col });
        }

        void OnDestroy()
        {
            if (m_PoolMesh != null) Destroy(m_PoolMesh);
        }

        public void SetActive(bool active)
        {
            Active = active;
            if (m_View != null) m_View.Show(active);
            var col = !active ? new Color(0.6f, 0.2f, 0.2f) : Conditional ? new Color(1f, 0.8f, 0.2f) : new Color(0.2f, 0.9f, 0.3f);
            if (m_Beacon != null) m_Beacon.GetComponent<Renderer>().sharedMaterial = Mats.Get(col);
            if (m_Ring != null) m_Ring.sharedMaterial = Mats.Get(active ? col : new Color(0.4f, 0.15f, 0.13f));
            var l = GetComponentInChildren<Light>();
            if (l != null) { l.enabled = active; if (Conditional) l.color = new Color(1f, 0.85f, 0.35f); }
            if (m_Pool != null)
            {
                m_Pool.enabled = active;
                if (l != null) SetPoolColor(l.color);
            }
        }

        public bool Inside(Vector3 p)
        {
            var d = p - transform.position;
            d.y = 0;
            return d.magnitude <= Radius;
        }
    }
}
