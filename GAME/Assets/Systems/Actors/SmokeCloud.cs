using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>연막. 안을 지나는 시선을 가린다 (적은 연막 너머를 보지 못한다).</summary>
    public class SmokeCloud : MonoBehaviour
    {
        public static readonly List<SmokeCloud> Live = new List<SmokeCloud>();

        float m_Radius;
        float m_Born;
        float m_Duration;
        readonly List<Transform> m_Puffs = new List<Transform>();
        readonly List<Vector3> m_PuffOffsets = new List<Vector3>();
        Material m_Mat;

        /// <summary>지금 가리는 반지름 (처음 1.5초 동안 퍼지고 마지막 4초 동안 옅어진다).</summary>
        public float Radius
        {
            get
            {
                float age = Time.time - m_Born;
                float grow = Mathf.Clamp01(age / 1.5f);
                float fade = Mathf.Clamp01((m_Duration - age) / 4f);
                return m_Radius * grow * Mathf.Lerp(0.4f, 1f, fade);
            }
        }

        public static SmokeCloud Create(Vector3 pos, float radius, float duration)
        {
            var go = new GameObject("연막");
            go.transform.position = pos;
            if (RaidWorld.Current != null) go.transform.SetParent(RaidWorld.Current.transform, true);
            var s = go.AddComponent<SmokeCloud>();
            s.m_Radius = radius;
            s.m_Duration = duration;
            s.m_Born = Time.time;
            s.m_Mat = new Material(Mats.Unlit) { color = new Color(0.82f, 0.84f, 0.86f, 0.55f) };
            for (int i = 0; i < 9; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(puff.GetComponent<Collider>());
                puff.name = "연기";
                puff.transform.SetParent(go.transform, false);
                var r = puff.GetComponent<Renderer>();
                r.sharedMaterial = s.m_Mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var off = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.1f, 0.7f), Random.Range(-0.6f, 0.6f));
                s.m_Puffs.Add(puff.transform);
                s.m_PuffOffsets.Add(off);
            }
            Live.Add(s);
            Sfx.Play(Sfx.Swish, pos, 0.9f, 0.1f, 30f);
            return s;
        }

        void OnDestroy()
        {
            Live.Remove(this);
            if (m_Mat != null) Destroy(m_Mat);
        }

        void Update()
        {
            float age = Time.time - m_Born;
            if (age > m_Duration) { Destroy(gameObject); return; }
            float r = Radius;
            for (int i = 0; i < m_Puffs.Count; i++)
            {
                var off = m_PuffOffsets[i];
                float wob = 1f + Mathf.Sin(age * 0.8f + i) * 0.08f;
                m_Puffs[i].localPosition = off * r;
                m_Puffs[i].localScale = Vector3.one * r * 1.25f * wob;
            }
            var c = m_Mat.color;
            c.a = 0.55f * Mathf.Clamp01((m_Duration - age) / 4f);
            m_Mat.color = c;
        }

        /// <summary>a에서 b로 가는 시선이 연막에 가리는지.</summary>
        public static bool Blocks(Vector3 a, Vector3 b)
        {
            foreach (var s in Live)
            {
                if (s == null) continue;
                float r = s.Radius * 0.85f;
                if (r < 0.5f) continue;
                Vector3 c = s.transform.position + Vector3.up * r * 0.4f;
                Vector3 ab = b - a;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 0.0001f ? Mathf.Clamp01(Vector3.Dot(c - a, ab) / len2) : 0f;
                if ((a + ab * t - c).sqrMagnitude < r * r) return true;
            }
            return false;
        }
    }
}
