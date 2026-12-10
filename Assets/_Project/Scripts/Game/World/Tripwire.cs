using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>두 말뚝 사이에 걸린 가는 철사. 밟고 지나가면 잠시 뒤 터진다.</summary>
    public class Tripwire : MonoBehaviour
    {
        public static readonly List<Tripwire> Live = new List<Tripwire>();

        Vector3 m_A, m_B;
        float m_ArmedAt = -1f;
        bool m_Done;
        float m_NextWarn;

        public static Tripwire Create(Transform parent, Vector3 a, Vector3 b)
        {
            var go = new GameObject("철사 덫");
            go.transform.SetParent(parent, false);
            go.transform.position = (a + b) * 0.5f;
            var w = go.AddComponent<Tripwire>();
            w.m_A = a; w.m_B = b;
            var stake = new Color(0.35f, 0.3f, 0.25f);
            foreach (var p in new[] { a, b })
            {
                var s = Prim.Make(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(0.05f, 0.18f, 0.05f), stake, false, "말뚝");
                s.transform.position = p + Vector3.up * 0.18f;
            }
            // 철사 (잘 안 보이게 가늘고 어둡게)
            var wire = Prim.Box(go.transform, Vector3.zero, new Vector3(0.012f, 0.012f, Vector3.Distance(a, b)), new Color(0.55f, 0.55f, 0.5f), false, "철사");
            wire.transform.position = (a + b) * 0.5f + Vector3.up * 0.22f;
            wire.transform.rotation = Quaternion.LookRotation(b - a);
            wire.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // 한쪽 말뚝에 매달린 수류탄
            var g = Prim.Make(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 0.16f, new Color(0.25f, 0.32f, 0.2f), false, "수류탄");
            g.transform.position = a + Vector3.up * 0.12f + (b - a).normalized * 0.12f;
            Live.Add(w);
            return w;
        }

        void OnDestroy() => Live.Remove(this);

        /// <summary>대상이 철사를 건드렸는지 확인한다.</summary>
        public void Check(Vector3 pos, bool careful)
        {
            if (m_Done || m_ArmedAt > 0f) return;
            Vector3 ab = m_B - m_A; ab.y = 0;
            Vector3 ap = pos - m_A; ap.y = 0;
            float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            if ((ap - ab * t).sqrMagnitude < 0.3f * 0.3f)
            {
                // 앉은 채로 조심히 넘으면 건드리지 않는다
                if (careful)
                {
                    if (Time.time > m_NextWarn) { m_NextWarn = Time.time + 3f; Notice.Show("발밑에 철사가 있습니다 — 조심히 넘어갑니다", new Color(1f, 0.85f, 0.5f), 2f); }
                    return;
                }
                m_ArmedAt = Time.time + 0.45f;
                Sfx.Play(Sfx.Empty, transform.position, 1f, 0.05f, 25f);
                Notice.Show("철사를 건드렸습니다!", new Color(1f, 0.5f, 0.3f), 1.5f);
            }
        }

        void Update()
        {
            if (m_Done || m_ArmedAt < 0f || Time.time < m_ArmedAt) return;
            m_Done = true;
            Grenade.Blast(null, m_A + Vector3.up * 0.3f, 120f, 5f);
            Destroy(gameObject);
        }
    }
}
