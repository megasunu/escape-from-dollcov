using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 발을 진짜 바닥에 붙이기. 길찾기 바닥은 큰 지도에서 0.22m 칸으로 짓기 때문에 높이가 한 칸까지 떠 있어,
    /// 적이 공중에 뜬 채 서 있거나 웅크린 것처럼 보였다. 가까운 적만 발밑을 재어 그 차이만큼 몸을 내린다.
    /// </summary>
    public partial class EnemyAI
    {
        const float GroundRange = 60f, GroundUp = 0.45f, GroundDown = 0.4f;
        static readonly RaycastHit[] s_GroundHits = new RaycastHit[12];
        float m_NextGround, m_GroundGap;
        Vector3 m_GroundAt = new Vector3(0f, -999f, 0f);

        void StickToGround(float dt)
        {
            if (!m_Agent.enabled || !m_Agent.isOnNavMesh) return;
            if (Time.time >= m_NextGround)
            {
                m_NextGround = Time.time + 0.1f;
                var player = RaidWorld.Current != null ? RaidWorld.Current.Player : null;
                if (player == null || (player.transform.position - transform.position).sqrMagnitude > GroundRange * GroundRange) return;
                // 길찾기 바닥의 높이 (이미 내린 만큼은 되돌려 잰다)
                var nav = transform.position - Vector3.up * m_Agent.baseOffset;
                if ((nav - m_GroundAt).sqrMagnitude > 0.0016f)
                {
                    m_GroundAt = nav;
                    int n = Physics.RaycastNonAlloc(nav + Vector3.up * GroundUp, Vector3.down, s_GroundHits, GroundUp + GroundDown, Layers.ShotMask, QueryTriggerInteraction.Ignore);
                    float best = float.MaxValue;
                    for (int i = 0; i < n; i++)
                        if (s_GroundHits[i].distance < best && s_GroundHits[i].collider.GetComponent<Hitbox>() == null) best = s_GroundHits[i].distance;
                    // 발밑에 아무것도 없으면 (충돌체 없는 바닥) 그대로 둔다
                    m_GroundGap = best < float.MaxValue ? Mathf.Clamp(GroundUp - best, -0.3f, 0.12f) : 0f;
                }
            }
            if (m_Agent.baseOffset != m_GroundGap) m_Agent.baseOffset = Mathf.MoveTowards(m_Agent.baseOffset, m_GroundGap, dt * 1.5f);
        }
    }
}
