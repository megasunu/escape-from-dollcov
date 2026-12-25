using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 하부 유탄발사기가 쏜 유탄. 총알처럼 짧은 구간마다 광선으로 부딪힘을 보며 날아가고 (중력을 조금 받는다),
    /// 맞은 곳에서 터진다. 쏜 곳에서 ArmDistance 보다 가까이에서 맞으면 터지지 않고 떨어진다.
    /// </summary>
    public class LauncherShell : MonoBehaviour
    {
        Actor m_Owner;
        Vector3 m_Velocity, m_Start;
        float m_Damage, m_Radius, m_Arm, m_DieAt;
        bool m_Dud;
        static readonly RaycastHit[] s_Hits = new RaycastHit[64];
        /// <summary>날아가는 동안 받는 중력 비율.</summary>
        const float GravityScale = 0.25f;

        public static LauncherShell Fire(Actor owner, Vector3 from, Vector3 target, float speed, float damage, float radius, float armDistance, float spreadDeg)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "유탄";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 0.09f;
            go.GetComponent<Renderer>().sharedMaterial = Mats.Get(new Color(0.42f, 0.45f, 0.28f));
            if (RaidWorld.Current != null) go.transform.SetParent(RaidWorld.Current.transform, true);
            var s = go.AddComponent<LauncherShell>();
            Vector3 dir = target - from;
            if (dir.sqrMagnitude < 0.01f) dir = owner.transform.forward;
            dir.Normalize();
            dir = Quaternion.AngleAxis(Random.Range(-spreadDeg, spreadDeg), Vector3.up) * dir;
            // 멀리 쏠수록 살짝 위로 들어 떨어지는 만큼을 메운다
            float dist = Vector3.Distance(from, target);
            float lift = Mathf.Clamp(dist / speed, 0f, 2f) * 0.5f * Physics.gravity.magnitude * GravityScale / speed;
            s.m_Velocity = (dir + Vector3.up * lift).normalized * speed;
            s.m_Owner = owner;
            s.m_Start = from;
            s.m_Damage = damage;
            s.m_Radius = radius;
            s.m_Arm = armDistance;
            s.m_DieAt = Time.time + 6f;
            Sfx.Play(Sfx.Throw, from, 0.9f);
            return s;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Time.time > m_DieAt) { Destroy(gameObject); return; }
            Vector3 p = transform.position;
            if (m_Dud)
            {
                m_Velocity += Physics.gravity * dt;
                if (Physics.Raycast(p, m_Velocity.normalized, out var h, m_Velocity.magnitude * dt + 0.05f, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                {
                    transform.position = h.point + h.normal * 0.05f;
                    m_Velocity = Vector3.Reflect(m_Velocity, h.normal) * 0.3f;
                }
                else transform.position = p + m_Velocity * dt;
                return;
            }
            m_Velocity += Physics.gravity * GravityScale * dt;
            Vector3 step = m_Velocity * dt;
            int n = Physics.RaycastNonAlloc(p, step.normalized, s_Hits, step.magnitude, Layers.ShotMask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            RaycastHit hit = default;
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var h = s_Hits[i];
                var hb = h.collider.GetComponent<Hitbox>();
                if (hb != null) { if (hb.Owner == m_Owner || hb.Owner == null || hb.Owner.IsDead) continue; }
                else if (h.collider.isTrigger) continue;
                if (h.distance < best) { best = h.distance; hit = h; any = true; }
            }
            if (!any) { transform.position = p + step; return; }
            transform.position = hit.point;
            if (Vector3.Distance(m_Start, hit.point) < m_Arm)
            {
                // 너무 가까워 터지지 않음: 튕겨 떨어진다
                m_Dud = true;
                m_Velocity = Vector3.Reflect(m_Velocity, hit.normal) * 0.2f;
                m_DieAt = Time.time + 4f;
                Sfx.Play(Sfx.Empty, hit.point, 0.8f);
                return;
            }
            Grenade.Blast(m_Owner, hit.point + hit.normal * 0.15f, m_Damage, m_Radius);
            Destroy(gameObject);
        }
    }
}
